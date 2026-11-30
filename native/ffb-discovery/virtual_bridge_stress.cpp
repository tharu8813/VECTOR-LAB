#include "discovery.h"
#include <windows.h>
#include <chrono>
#include <thread>
#include <atomic>
#include <cstdio>
using namespace std::chrono_literals;
using Clock=std::chrono::steady_clock;
bool waitState(uint64_t token,uint32_t wanted,uint64_t tick,VlFfbVirtualStatus& s){
    auto end=Clock::now()+2s;
    do{
        if(vl_ffb_virtual_poll(token,&s))return false;
        if(s.state==wanted&&s.lastWritten>=tick)return true;
        if(s.state==3&&wanted!=3)return false;
        std::this_thread::sleep_for(1ms);
    }while(Clock::now()<end);
    return false;
}
int main(){
    uint64_t token=0,previous=0;
    VlFfbVirtualStatus s{};
    // Warm up DLL/thread runtime before diagnostic handle baseline.
    if(vl_ffb_virtual_open(&token)||vl_ffb_virtual_close(token))return 1;
    previous=token;
    DWORD handlesBefore=0,handlesAfter=0;
    GetProcessHandleCount(GetCurrentProcess(),&handlesBefore);
    for(int i=0;i<128;i++){
        if(vl_ffb_virtual_open(&token)||token<=previous)return 2;
        if(vl_ffb_virtual_submit(previous,1,0)>=0||vl_ffb_virtual_close(previous)>=0)return 3;
        // Close during startup or readiness; no driver calls in this test.
        if(i%2==0&&!waitState(token,1,0,s))return 4;
        std::atomic<bool> quit{false},bad{false};
        std::thread reader([&]{
            while(!quit){
                VlFfbVirtualStatus snapshot{};
                int rc=vl_ffb_virtual_poll(token,&snapshot);
                if(rc==0&&(snapshot.state>3||!(snapshot.normalized>=-.25&&snapshot.normalized<=.25)))bad=true;
                else if(rc!=0&&rc!=-1)bad=true;
                std::this_thread::yield();
            }
        });
        int closed=vl_ffb_virtual_close(token);
        quit=true;reader.join();
        if(closed||bad||vl_ffb_virtual_poll(token,&s)>=0)return 5;
        previous=token;
    }
    GetProcessHandleCount(GetCurrentProcess(),&handlesAfter);
    std::printf("Process handles after 128 virtual sessions: before=%lu after=%lu (diagnostic only)\n",handlesBefore,handlesAfter);
    // Sustained fresh commands, then intentionally stop feeding the worker.
    if(vl_ffb_virtual_open(&token)||!waitState(token,1,0,s))return 6;
    for(uint64_t tick=1;tick<=200;tick++){
        if(vl_ffb_virtual_submit(token,tick,(tick%2==0)?.125:-.125))return 7;
        if(vl_ffb_virtual_submit(token,tick,0)!=1)return 8;
        std::this_thread::sleep_for(5ms);
    }
    if(!waitState(token,1,200,s)||s.normalized!=.125)return 9;
    if(!waitState(token,3,200,s)||s.reason!=4||s.normalized!=0)return 10;
    if(vl_ffb_virtual_submit(token,201,0)!=1)return 11;
    // Recover a terminal orphan by explicit new open; stale token stays invalid.
    previous=token;
    if(vl_ffb_virtual_open(&token)||token<=previous||vl_ffb_virtual_poll(previous,&s)>=0||
        vl_ffb_virtual_close(previous)>=0||!waitState(token,1,0,s))return 12;
    if(vl_ffb_virtual_close(token))return 13;
    std::puts("VECTOR LAB VIRTUAL BRIDGE STRESS PASS");
    return 0;
}
