#include "zero_lifecycle.h"
#include <cstdio>
#include <cstring>
using namespace vlffb;

struct Fake final:ZeroBackend {
    char trace[128]{};
    size_t count=0;
    char fail=0;
    uint32_t cleanup=0;
    void mark(char c) noexcept {if(count+1<sizeof(trace)){trace[count++]=c;trace[count]=0;}}
    int32_t step(char c) noexcept {mark(c);return c==fail?-7:0;}
    int32_t open() noexcept override{return step('O');}
    int32_t configure() noexcept override{return step('C');}
    int32_t acquire() noexcept override{return step('A');}
    int32_t createZero() noexcept override{return step('Z');}
    int32_t stop() noexcept override{mark('S');return cleanup&StopError?-1:0;}
    int32_t unload() noexcept override{mark('U');return cleanup&UnloadError?-1:0;}
    void releaseEffect() noexcept override{mark('E');}
    int32_t unacquire() noexcept override{mark('N');return cleanup&UnacquireError?-1:0;}
    void releaseDevice() noexcept override{mark('D');}
    bool matches(const char* s) const noexcept{return std::strcmp(trace,s)==0;}
};
int main(){
    {
        Fake f;
        ZeroLifecycle session(f);
        if(!session.prepare()||session.state()!=State::Prepared||!f.matches("OCAZ"))return 1;
        if(session.prepare()||!f.matches("OCAZ"))return 2;
        session.close();session.close();
        if(session.state()!=State::Off||!f.matches("OCAZSUEND"))return 3;
        if(!session.prepare())return 4;
        session.close();
        if(!f.matches("OCAZSUENDOCAZSUEND"))return 5;
    }
    struct Case{char fail;Stage stage;const char* trace;};
    const Case cases[]={{'O',Stage::Open,"OD"},{'C',Stage::Configure,"OCD"},
        {'A',Stage::Acquire,"OCAND"},{'Z',Stage::CreateZero,"OCAZSUEND"}};
    for(const auto& c:cases){
        Fake f;f.fail=c.fail;
        ZeroLifecycle session(f);
        if(session.prepare()||session.state()!=State::Fault||session.failure()!=c.stage||
            session.result()!=-7||!f.matches(c.trace)||session.cleanupErrors()!=0)return 6;
        session.close();
        if(session.prepare()||!f.matches(c.trace))return 7;
    }
    for(uint32_t mask=1;mask<8;mask++){
        Fake f;f.cleanup=mask;
        ZeroLifecycle session(f);
        if(!session.prepare())return 8;
        session.close();
        if(session.state()!=State::Fault||session.cleanupErrors()!=mask||!f.matches("OCAZSUEND"))return 9;
        if(session.prepare())return 10;
    }
    {
        Fake f;f.fail='Z';f.cleanup=StopError|UnacquireError;
        ZeroLifecycle session(f);
        if(session.prepare()||session.failure()!=Stage::CreateZero||session.result()!=-7||
            session.cleanupErrors()!=5||!f.matches("OCAZSUEND"))return 11;
    }
    {
        Fake f;
        {ZeroLifecycle session(f);if(!session.prepare())return 12;}
        if(!f.matches("OCAZSUEND"))return 13;
    }
    std::puts("VECTOR LAB ZERO LIFECYCLE PASS (fake backend, no hardware)");
    return 0;
}
