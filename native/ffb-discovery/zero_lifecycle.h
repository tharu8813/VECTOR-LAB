#pragma once
#include <cstdint>

namespace vlffb {
// Internal zero-effect preparation only. No Start/Write interface.
enum class Stage : uint32_t { None, Open, Configure, Acquire, CreateZero };
enum class State : uint32_t { Off, Prepared, Fault };
enum CleanupError : uint32_t { StopError=1, UnloadError=2, UnacquireError=4 };
struct ZeroBackend {
    virtual ~ZeroBackend()=default;
    virtual int32_t open() noexcept=0;
    virtual int32_t configure() noexcept=0;
    virtual int32_t acquire() noexcept=0;
    virtual int32_t createZero() noexcept=0;
    virtual int32_t stop() noexcept=0;
    virtual int32_t unload() noexcept=0;
    virtual void releaseEffect() noexcept=0;
    virtual int32_t unacquire() noexcept=0;
    virtual void releaseDevice() noexcept=0;
};

// Backend must outlive the session. Single-thread, no implicit retry.
// Cleanup is attempted for partially successful operations as well.
class ZeroLifecycle {
    ZeroBackend& backend;
    State state_=State::Off;
    Stage failure_=Stage::None;
    int32_t result_=0;
    uint32_t cleanup_=0;
    bool opened=false,acquireAttempted=false,createAttempted=false;
    void cleanup() noexcept {
        if(createAttempted){
            if(backend.stop()<0)cleanup_|=StopError;
            if(backend.unload()<0)cleanup_|=UnloadError;
            backend.releaseEffect();createAttempted=false;
        }
        if(acquireAttempted){
            if(backend.unacquire()<0)cleanup_|=UnacquireError;
            acquireAttempted=false;
        }
        if(opened){backend.releaseDevice();opened=false;}
    }
    bool accept(Stage stage,int32_t result) noexcept {
        if(result>=0)return true;
        failure_=stage;result_=result;state_=State::Fault;cleanup();return false;
    }
public:
    explicit ZeroLifecycle(ZeroBackend& b) noexcept:backend(b){}
    ~ZeroLifecycle(){close();}
    ZeroLifecycle(const ZeroLifecycle&)=delete;
    ZeroLifecycle& operator=(const ZeroLifecycle&)=delete;
    State state() const noexcept{return state_;}
    Stage failure() const noexcept{return failure_;}
    int32_t result() const noexcept{return result_;}
    uint32_t cleanupErrors() const noexcept{return cleanup_;}
    bool prepare() noexcept {
        if(state_!=State::Off)return false;
        opened=true;
        if(!accept(Stage::Open,backend.open()))return false;
        if(!accept(Stage::Configure,backend.configure()))return false;
        acquireAttempted=true;
        if(!accept(Stage::Acquire,backend.acquire()))return false;
        createAttempted=true;
        if(!accept(Stage::CreateZero,backend.createZero()))return false;
        state_=State::Prepared;return true;
    }
    void close() noexcept {
        cleanup();
        if(cleanup_)state_=State::Fault;
        else if(state_!=State::Fault)state_=State::Off;
    }
};
}
