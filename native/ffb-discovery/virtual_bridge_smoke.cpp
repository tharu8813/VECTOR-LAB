#include "discovery.h"
#include <chrono>
#include <thread>
using namespace std::chrono_literals;
bool wait(uint64_t token,uint32_t state,uint64_t tick,VlFfbVirtualStatus& s){
    for(int i=0;i<1000;i++){
        if(vl_ffb_virtual_poll(token,&s))return false;
        if(s.state==state&&s.lastWritten>=tick)return true;
        if(s.state==3&&state!=3)return false;
        std::this_thread::sleep_for(1ms);
    }
    return false;
}
int main(){
    if(vl_ffb_virtual_abi()!=1||vl_ffb_virtual_size()!=sizeof(VlFfbVirtualStatus))return 1;
    uint64_t t=0,other=99;VlFfbVirtualStatus s{};
    if(vl_ffb_virtual_open(&t)||!t||!vl_ffb_virtual_open(&other)||other)return 2;
    if(!wait(t,1,0,s)||vl_ffb_virtual_submit(t,1,-.125)||!wait(t,1,1,s)||s.normalized!=-.125)return 3;
    if(vl_ffb_virtual_submit(t,1,.25)!=1||!wait(t,3,1,s)||s.reason!=4||s.normalized!=0)return 4;
    if(vl_ffb_virtual_close(t)||!vl_ffb_virtual_poll(t,&s))return 5;
    if(vl_ffb_virtual_open(&other)||other==t||!wait(other,1,0,s))return 6;
    if(!vl_ffb_virtual_submit(t,2,.1)||vl_ffb_virtual_submit(other,1,.3)!=1||!wait(other,3,0,s)||s.reason!=3)return 7;
    if(vl_ffb_virtual_close(other))return 8;
    return 0;
}
