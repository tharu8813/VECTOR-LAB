#include "discovery.h"
#include <cstdio>
#include <limits>
int main(){
    if(vl_ffb_abi()!=2||vl_ffb_record_size()!=sizeof(VlFfbDevice)||vl_ffb_plan_size()!=sizeof(VlFfbPlan))return 1;
    VlFfbPlan plan{};
    // DIDFT_ABSAXIS with object instance 0.
    constexpr uint32_t axis=2;
    if(vl_ffb_plan_constant(axis,-.25,100,&plan)<0||plan.axisId!=axis||plan.magnitude!=-2500||
       plan.direction!=10000||plan.durationUs!=100000)return 6;
    if(vl_ffb_plan_constant(axis,.125,1,&plan)<0||plan.magnitude!=1250||plan.durationUs!=1000)return 7;
    if(vl_ffb_plan_constant(axis,0,100,&plan)<0||plan.magnitude!=0)return 8;
    if(vl_ffb_plan_constant(axis,.251,100,&plan)>=0||plan.magnitude||plan.durationUs)return 9;
    if(vl_ffb_plan_constant(axis,0,101,&plan)>=0||vl_ffb_plan_constant(axis,0,0,&plan)>=0||
       vl_ffb_plan_constant(0,0,100,&plan)>=0||
       vl_ffb_plan_constant(axis,std::numeric_limits<double>::quiet_NaN(),100,&plan)>=0||
       vl_ffb_plan_constant(axis,0,100,nullptr)>=0)return 10;
    uint8_t empty[16]{};
    if(vl_ffb_prepare(empty,empty,0,100,&plan)>=0||plan.durationUs)return 11;
    uint32_t count=99,truncated=99;
    if(vl_ffb_scan(nullptr,0,&count,&truncated)>=0||count||truncated)return 2;
    VlFfbDevice records[64]{};
    const auto result=vl_ffb_scan(records,64,&count,&truncated);
    if(count>64||truncated>1)return 3;
    if(result<0){
        if(count||truncated)return 4;
        std::printf("Discovery unavailable on runner: 0x%08x\n",static_cast<unsigned>(result));
    }else{
        for(uint32_t i=0;i<count;i++)if(records[i].name[259]||records[i].productName[259])return 5;
        std::printf("Discovery succeeded: %u device(s), truncated=%u\n",count,truncated);
    }
    return 0;
}
