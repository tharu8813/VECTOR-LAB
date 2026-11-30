#include "torque_worker.h"
#include <atomic>
#include <cstdio>
using namespace vlffb;
using namespace std::chrono_literals;
struct Fake final:TorqueBackend {
    std::atomic<bool> allowed{true},failWrite{false},failStop{false},failSetup{false};
    std::atomic<int> writes{0},stops{0},released{0};
    std::atomic<double> value{0};
    std::atomic<uint32_t> duration{0};
    int32_t open() noexcept override{return failSetup?-9:0;}
    int32_t configure() noexcept override{return 0;}
    int32_t acquire() noexcept override{return 0;}
    int32_t createZero() noexcept override{return 0;}
    bool permitted() noexcept override{return allowed;}
    int32_t writeFinite(double v,uint32_t ms) noexcept override{
        if(ms==0||ms>100||v<-.25||v>.25)return -4;
        value=v;duration=ms;++writes;return failWrite?-7:0;
    }
    int32_t stop() noexcept override{value=0;++stops;return failStop?-8:0;}
    int32_t unload() noexcept override{return 0;}
    void releaseEffect() noexcept override{}
    int32_t unacquire() noexcept override{return 0;}
    void releaseDevice() noexcept override{++released;}
};
int main(){
    using S=TorqueWorker::Status;using R=TorqueWorker::Reason;
    {
        Fake f;TorqueWorker w(f);
        if(!w.waitFor(S::Ready,2s)||!w.submit(1,.125,100)||!w.waitWritten(1,2s))return 1;
        if(f.value!=.125||f.duration==0||f.duration>100||f.writes!=1)return 2;
        if(w.submit(1,.25,100))return 3;
        // No further game-loop calls: worker must detect timeout itself.
        if(!w.waitFor(S::Fault,2s)||w.snapshot().reason!=R::Expired||f.value!=0||f.stops!=1||f.released!=1||f.writes!=1)return 4;
        if(w.submit(2,0,100))return 5;
    }
    {
        Fake f;TorqueWorker w(f);
        if(!w.waitFor(S::Ready,2s)||!w.submit(1,-.25,100)||!w.waitWritten(1,2s))return 6;
        w.requestStop();
        if(!w.waitFor(S::Stopped,2s)||w.snapshot().reason!=R::UserStop||f.value!=0||f.released!=1)return 7;
    }
    {
        Fake f;TorqueWorker w(f);
        if(!w.waitFor(S::Ready,2s))return 8;
        f.allowed=false;
        if(!w.waitFor(S::Fault,2s)||w.snapshot().reason!=R::Permission||f.released!=1)return 9;
    }
    {
        Fake f;f.failWrite=true;TorqueWorker w(f);
        if(!w.waitFor(S::Ready,2s)||!w.submit(1,.1,100))return 10;
        if(!w.waitFor(S::Fault,2s)||w.snapshot().reason!=R::Write||w.snapshot().result!=-7||f.value!=0)return 11;
    }
    {
        Fake f;f.failStop=true;TorqueWorker w(f);
        if(!w.waitFor(S::Ready,2s))return 12;
        w.requestStop();
        if(!w.waitFor(S::Fault,2s)||w.snapshot().reason!=R::Cleanup||w.snapshot().cleanupErrors!=StopError||f.released!=1)return 13;
    }
    {
        Fake f;TorqueWorker w(f);
        if(!w.waitFor(S::Ready,2s)||w.submit(1,.26,100))return 14;
        if(!w.waitFor(S::Fault,2s)||w.snapshot().reason!=R::Invalid||f.writes!=0)return 15;
    }
    {
        Fake f;f.failSetup=true;TorqueWorker w(f);
        if(!w.waitFor(S::Fault,2s)||w.snapshot().reason!=R::Setup||w.snapshot().result!=-9||f.released!=1)return 16;
    }
    {
        Fake f;
        {TorqueWorker w(f);if(!w.waitFor(S::Ready,2s))return 17;}
        if(f.stops!=1||f.released!=1)return 18;
    }
    std::puts("VECTOR LAB TORQUE WORKER PASS (fake backend only)");
    return 0;
}
