#pragma once
#include "zero_lifecycle.h"
#include <algorithm>
#include <chrono>
#include <cmath>
#include <condition_variable>
#include <mutex>
#include <thread>

namespace vlffb {
// Only the worker thread may call these methods. Physical driver duration
// and stop behavior must be qualified separately; this is not a hard real-time
// or device-side watchdog. No exported API instantiates this worker.
struct TorqueBackend : ZeroBackend {
    virtual bool permitted() noexcept=0;
    virtual int32_t writeFinite(double normalized,uint32_t durationMs) noexcept=0;
};
class TorqueWorker {
public:
    enum class Status { Starting, Ready, Stopped, Fault };
    enum class Reason { None, UserStop, Setup, Invalid, Expired, Permission, Write, Cleanup };
    struct Snapshot {
        Status status=Status::Starting;
        Reason reason=Reason::None;
        int32_t result=0;
        uint32_t cleanupErrors=0;
        uint64_t lastWritten=0;
    };
private:
    using Clock=std::chrono::steady_clock;
    using Ms=std::chrono::milliseconds;
    struct Command {uint64_t tick=0;double value=0;Clock::time_point expiry{};};
    TorqueBackend& backend;
    mutable std::mutex mutex;
    std::condition_variable cv;
    Snapshot state;
    Command latest;
    uint64_t accepted=0;
    bool stopRequested=false;
    Reason stopReason=Reason::UserStop;
    std::thread thread;
    void run() noexcept {
        ZeroLifecycle session(backend);
        Reason reason=Reason::None;
        int32_t result=0;
        if(!session.prepare()){reason=Reason::Setup;result=session.result();}
        else {
            auto deadline=Clock::now()+Ms(100);
            uint64_t written=0;
            {
                std::lock_guard<std::mutex> lock(mutex);
                if(!stopRequested){state.status=Status::Ready;cv.notify_all();}
            }
            while(reason==Reason::None){
                Command next;
                {
                    std::unique_lock<std::mutex> lock(mutex);
                    cv.wait_until(lock,std::min(deadline,Clock::now()+Ms(5)),
                        [&]{return stopRequested||latest.tick>written;});
                    if(stopRequested){reason=stopReason;break;}
                    auto now=Clock::now();
                    if(now>=deadline){reason=Reason::Expired;break;}
                    if(latest.tick>written){
                        next=latest;
                        if(now>=next.expiry){reason=Reason::Expired;break;}
                    }
                }
                if(!backend.permitted()){reason=Reason::Permission;break;}
                if(next.tick!=0){
                    // No replay or lease extension: use only time remaining from
                    // submission, and never issue a command after observed stop.
                    {
                        std::lock_guard<std::mutex> lock(mutex);
                        if(stopRequested){reason=stopReason;break;}
                        if(latest.tick!=next.tick)continue;
                    }
                    auto now=Clock::now();
                    auto remaining=std::chrono::duration_cast<Ms>(next.expiry-now).count();
                    if(now>=deadline||remaining<1){reason=Reason::Expired;break;}
                    result=backend.writeFinite(next.value,static_cast<uint32_t>(std::min<int64_t>(100,remaining)));
                    if(result<0){reason=Reason::Write;break;}
                    written=next.tick;deadline=next.expiry;
                    {
                        std::lock_guard<std::mutex> lock(mutex);
                        state.lastWritten=written;cv.notify_all();
                    }
                }
            }
        }
        // Reject submissions as soon as teardown begins, not only after
        // the backend has returned from cleanup.
        {
            std::lock_guard<std::mutex> lock(mutex);
            stopRequested=true;
        }
        session.close();
        {
            std::lock_guard<std::mutex> lock(mutex);
            state.cleanupErrors=session.cleanupErrors();
            state.reason=state.cleanupErrors&&reason==Reason::UserStop?Reason::Cleanup:reason;
            state.result=result;
            state.status=reason==Reason::UserStop&&!state.cleanupErrors?Status::Stopped:Status::Fault;
            cv.notify_all();
        }
    }
public:
    explicit TorqueWorker(TorqueBackend& b):backend(b),thread([this]{run();}){}
    ~TorqueWorker(){requestStop();if(thread.joinable())thread.join();}
    TorqueWorker(const TorqueWorker&)=delete;
    TorqueWorker& operator=(const TorqueWorker&)=delete;
    Snapshot snapshot() const {std::lock_guard<std::mutex> lock(mutex);return state;}
    // Nonblocking mailbox, latest fresh sample wins. Tick 0 is reserved.
    bool submit(uint64_t tick,double normalized,uint32_t durationMs) {
        std::lock_guard<std::mutex> lock(mutex);
        if(state.status!=Status::Ready||stopRequested)return false;
        if(!tick||!std::isfinite(normalized)||normalized<-.25||normalized>.25||!durationMs||durationMs>100||tick<accepted){
            stopRequested=true;stopReason=Reason::Invalid;cv.notify_all();return false;
        }
        if(tick==accepted)return false;
        accepted=tick;latest={tick,normalized,Clock::now()+Ms(durationMs)};cv.notify_all();return true;
    }
    void requestStop(){
        std::lock_guard<std::mutex> lock(mutex);
        if(!stopRequested){stopRequested=true;stopReason=Reason::UserStop;}
        cv.notify_all();
    }
    // Used by test/control owner, not the frame loop. Never blocks indefinitely
    // on a state wait; destructor join can still wait on a stalled driver.
    bool waitFor(Status expected,Ms timeout){
        std::unique_lock<std::mutex> lock(mutex);
        return cv.wait_for(lock,timeout,[&]{return state.status==expected;});
    }
    bool waitWritten(uint64_t tick,Ms timeout){
        std::unique_lock<std::mutex> lock(mutex);
        cv.wait_for(lock,timeout,[&]{return state.lastWritten>=tick||state.status==Status::Fault||state.status==Status::Stopped;});
        return state.lastWritten>=tick;
    }
};
}
