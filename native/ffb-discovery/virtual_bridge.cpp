#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include "discovery.h"
#include "torque_worker.h"
#include <mutex>
#include <chrono>
static_assert(sizeof(VlFfbVirtualStatus)==32);
namespace {
using namespace vlffb;
using Clock=std::chrono::steady_clock;
class VirtualBackend final:public TorqueBackend {
    std::mutex mutex;
    double command=0;
    Clock::time_point expires{};
public:
    int32_t open() noexcept override{return 0;}
    int32_t configure() noexcept override{return 0;}
    int32_t acquire() noexcept override{return 0;}
    int32_t createZero() noexcept override{return 0;}
    bool permitted() noexcept override{return true;}
    int32_t writeFinite(double value,uint32_t ms) noexcept override {
        std::lock_guard<std::mutex> lock(mutex);
        command=value;expires=Clock::now()+std::chrono::milliseconds(ms);return 0;
    }
    double current() {
        std::lock_guard<std::mutex> lock(mutex);
        return Clock::now()<expires?command:0;
    }
    int32_t stop() noexcept override{
        std::lock_guard<std::mutex> lock(mutex);
        command=0;expires={};return 0;
    }
    int32_t unload() noexcept override{return 0;}
    void releaseEffect() noexcept override{}
    int32_t unacquire() noexcept override{return 0;}
    void releaseDevice() noexcept override{}
};
struct Session {
    VirtualBackend backend;
    TorqueWorker worker;
    explicit Session():worker(backend){}
};
// Explicit close owns join. Never join a live thread under DLL loader lock.
// A forgotten virtual-only session expires and can be reclaimed on explicit open.
std::mutex gate;
Session* session=nullptr;
uint64_t generation=0;
bool modulePinned=false;
// Prevent unloading worker code during editor domain reload or a forgotten
// virtual session. Pin is process-lifetime; no loader-lock join.
bool pinModule(){
    if(modulePinned)return true;
    HMODULE module=nullptr;
    modulePinned=GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS|GET_MODULE_HANDLE_EX_FLAG_PIN,
        reinterpret_cast<LPCWSTR>(&gate),&module)!=FALSE;
    return modulePinned;
}
bool valid(uint64_t token){return session&&token&&token==generation;}
}
uint32_t __cdecl vl_ffb_virtual_abi(){return 1;}
uint32_t __cdecl vl_ffb_virtual_size(){return sizeof(VlFfbVirtualStatus);}
int32_t __cdecl vl_ffb_virtual_open(uint64_t* token){
    if(!token)return -1;
    *token=0;
    try{
        std::lock_guard<std::mutex> lock(gate);
        if(generation==UINT64_MAX)return -2;
        if(session){
            const auto state=session->worker.snapshot().status;
            if(state!=TorqueWorker::Status::Fault&&state!=TorqueWorker::Status::Stopped)return -2;
            // Explicit open may reclaim an already terminal orphan, never a live worker.
            delete session;session=nullptr;
        }
        if(!pinModule())return -3;
        session=new Session();*token=++generation;return 0;
    }catch(...){return -3;}
}
int32_t __cdecl vl_ffb_virtual_submit(uint64_t token,uint64_t tick,double normalized){
    try{
        std::lock_guard<std::mutex> lock(gate);
        if(!valid(token))return -1;
        return session->worker.submit(tick,normalized,100)?0:1;
    }catch(...){return -3;}
}
int32_t __cdecl vl_ffb_virtual_poll(uint64_t token,VlFfbVirtualStatus* status){
    if(!status)return -1;
    *status={};
    try{
        std::lock_guard<std::mutex> lock(gate);
        if(!valid(token))return -1;
        auto s=session->worker.snapshot();
        *status={static_cast<uint32_t>(s.status),static_cast<uint32_t>(s.reason),s.result,s.cleanupErrors,s.lastWritten,session->backend.current()};
        return 0;
    }catch(...){return -3;}
}
int32_t __cdecl vl_ffb_virtual_close(uint64_t token){
    try{
        std::lock_guard<std::mutex> lock(gate);
        if(!valid(token))return -1;
        session->worker.requestStop();delete session;session=nullptr;return 0;
    }catch(...){return -3;}
}
