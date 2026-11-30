#include "discovery.h"
#include <cstdio>
int main(){
    if(vl_ffb_abi()!=1||vl_ffb_record_size()!=sizeof(VlFfbDevice))return 1;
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
