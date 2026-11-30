#define DIRECTINPUT_VERSION 0x0800
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <dinput.h>
#include <cstring>
#include <type_traits>
#include "discovery.h"

static_assert(sizeof(wchar_t)==2 && sizeof(GUID)==16);
static_assert(sizeof(VlFfbDevice)==1108);
static_assert(std::is_standard_layout_v<VlFfbDevice>);

namespace {
template<class T> struct ComPtr {
    T* value=nullptr;
    ~ComPtr(){if(value)value->Release();}
    ComPtr()=default;
    ComPtr(const ComPtr&)=delete;
    ComPtr& operator=(const ComPtr&)=delete;
};
struct Scan {
    IDirectInput8W* input;
    VlFfbDevice* records;
    uint32_t capacity,count=0,truncated=0;
};
BOOL CALLBACK object_callback(const DIDEVICEOBJECTINSTANCEW* object, void* context) {
    auto& record=*static_cast<VlFfbDevice*>(context);
    if(object->dwFlags&DIDOI_FFACTUATOR)++record.actuators;
    return DIENUM_CONTINUE;
}
BOOL CALLBACK effect_callback(const DIEFFECTINFOW* effect,void* context) {
    auto& record=*static_cast<VlFfbDevice*>(context);
    ++record.effects;
    if(IsEqualGUID(effect->guid,GUID_ConstantForce))record.effectMask|=1;
    if(IsEqualGUID(effect->guid,GUID_RampForce))record.effectMask|=2;
    switch(DIEFT_GETTYPE(effect->dwEffType)) {
        case DIEFT_PERIODIC:record.effectMask|=4;break;
        case DIEFT_CONDITION:record.effectMask|=8;break;
        case DIEFT_CUSTOMFORCE:record.effectMask|=16;break;
    }
    return DIENUM_CONTINUE;
}
BOOL CALLBACK device_callback(const DIDEVICEINSTANCEW* device,void* context) {
    auto& scan=*static_cast<Scan*>(context);
    if(scan.count>=scan.capacity){scan.truncated=1;return DIENUM_STOP;}
    auto& record=scan.records[scan.count++];
    record={};
    std::memcpy(record.instance,&device->guidInstance,16);
    std::memcpy(record.product,&device->guidProduct,16);
    wcsncpy_s(record.name,device->tszInstanceName,_TRUNCATE);
    wcsncpy_s(record.productName,device->tszProductName,_TRUNCATE);
    record.capabilityResult=record.objectResult=record.effectResult=E_FAIL;
    ComPtr<IDirectInputDevice8W> controller;
    HRESULT hr=scan.input->CreateDevice(device->guidInstance,&controller.value,nullptr);
    if(FAILED(hr)){record.capabilityResult=record.objectResult=record.effectResult=hr;return DIENUM_CONTINUE;}
    DIDEVCAPS caps{};caps.dwSize=sizeof(caps);
    record.capabilityResult=controller.value->GetCapabilities(&caps);
    if(SUCCEEDED(record.capabilityResult)){
        record.flags=caps.dwFlags;record.axes=caps.dwAxes;record.buttons=caps.dwButtons;
    }
    // No Acquire, cooperative-level change, effect creation, or actuator command.
    record.objectResult=controller.value->EnumObjects(object_callback,&record,DIDFT_ALL);
    record.effectResult=controller.value->EnumEffects(effect_callback,&record,DIEFT_ALL);
    return DIENUM_CONTINUE;
}
}
uint32_t __cdecl vl_ffb_abi(){return 1;}
uint32_t __cdecl vl_ffb_record_size(){return sizeof(VlFfbDevice);}
int32_t __cdecl vl_ffb_scan(VlFfbDevice* records,uint32_t capacity,uint32_t* count,uint32_t* truncated){
    if(count)*count=0;if(truncated)*truncated=0;
    if(!records||!count||!truncated||capacity==0||capacity>64)return E_INVALIDARG;
    ComPtr<IDirectInput8W> input;
    HRESULT hr=DirectInput8Create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,
                                 reinterpret_cast<void**>(&input.value),nullptr);
    if(FAILED(hr))return hr;
    Scan scan{input.value,records,capacity};
    hr=input.value->EnumDevices(DI8DEVCLASS_GAMECTRL,device_callback,&scan,DIEDFL_ATTACHEDONLY|DIEDFL_FORCEFEEDBACK);
    if(SUCCEEDED(hr)){*count=scan.count;*truncated=scan.truncated;}
    return hr;
}
