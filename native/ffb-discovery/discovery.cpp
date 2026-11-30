#define DIRECTINPUT_VERSION 0x0800
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <dinput.h>
#include <cstring>
#include <cmath>
#include <type_traits>
#include "discovery.h"

static_assert(sizeof(wchar_t)==2 && sizeof(GUID)==16);
static_assert(sizeof(VlFfbDevice)==1108);
static_assert(sizeof(VlFfbPlan)==16 && std::is_standard_layout_v<VlFfbPlan>);
static_assert(std::is_standard_layout_v<VlFfbDevice>);

namespace {
template<class T> struct ComPtr {
    T* value=nullptr;
    ~ComPtr(){if(value)value->Release();}
    ComPtr()=default;
    ComPtr(const ComPtr&)=delete;
    ComPtr& operator=(const ComPtr&)=delete;
};
struct ActuatorScan { DWORD id=0;uint32_t count=0; };
BOOL CALLBACK actuator_callback(const DIDEVICEOBJECTINSTANCEW* object,void* context) {
    auto& scan=*static_cast<ActuatorScan*>(context);
    if((object->dwFlags&DIDOI_FFACTUATOR)&&(object->dwType&DIDFT_AXIS)){
        scan.id=object->dwType;++scan.count;
    }
    return DIENUM_CONTINUE;
}
bool valid_command(double normalized,uint32_t durationMs) {
    return std::isfinite(normalized)&&normalized>=-.25&&normalized<=.25&&durationMs>0&&durationMs<=100;
}
// The SDK pointers are valid only for this local description. Never hand it
// to a driver until real-device lifecycle and watchdog tests exist.
struct ConstantDescription {
    DWORD axis;
    LONG direction=DI_FFNOMINALMAX;
    DICONSTANTFORCE force{};
    DIEFFECT effect{};
    ConstantDescription(DWORD id,double normalized,uint32_t durationMs):axis(id) {
        force.lMagnitude=static_cast<LONG>(std::lround(normalized*DI_FFNOMINALMAX));
        effect.dwSize=sizeof(effect);
        effect.dwFlags=DIEFF_CARTESIAN|DIEFF_OBJECTIDS;
        effect.dwDuration=durationMs*1000;
        effect.dwGain=DI_FFNOMINALMAX;
        effect.dwTriggerButton=DIEB_NOTRIGGER;
        effect.cAxes=1;
        effect.rgdwAxes=&axis;
        effect.rglDirection=&direction;
        effect.cbTypeSpecificParams=sizeof(force);
        effect.lpvTypeSpecificParams=&force;
    }
    ConstantDescription(const ConstantDescription&)=delete;
    ConstantDescription& operator=(const ConstantDescription&)=delete;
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
uint32_t __cdecl vl_ffb_abi(){return 2;}
uint32_t __cdecl vl_ffb_plan_size(){return sizeof(VlFfbPlan);}
int32_t __cdecl vl_ffb_plan_constant(uint32_t axisId,double normalized,uint32_t durationMs,VlFfbPlan* plan){
    if(!plan)return E_INVALIDARG;
    *plan={};
    if(!valid_command(normalized,durationMs)||!(axisId&DIDFT_AXIS))return E_INVALIDARG;
    ConstantDescription d(axisId,normalized,durationMs);
    *plan={*d.effect.rgdwAxes,d.effect.dwDuration,d.force.lMagnitude,*d.effect.rglDirection};
    return S_OK;
}
int32_t __cdecl vl_ffb_prepare(const uint8_t* instance,const uint8_t* product,double normalized,
                              uint32_t durationMs,VlFfbPlan* plan){
    if(!plan)return E_INVALIDARG;
    *plan={};
    if(!instance||!product||!valid_command(normalized,durationMs))return E_INVALIDARG;
    GUID selected{},expectedProduct{},empty{};
    std::memcpy(&selected,instance,16);std::memcpy(&expectedProduct,product,16);
    if(IsEqualGUID(selected,empty)||IsEqualGUID(expectedProduct,empty))return E_INVALIDARG;
    ComPtr<IDirectInput8W> input;
    HRESULT hr=DirectInput8Create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,
                                 reinterpret_cast<void**>(&input.value),nullptr);
    if(FAILED(hr))return hr;
    hr=input.value->GetDeviceStatus(selected);
    if(hr!=DI_OK)return FAILED(hr)?hr:E_FAIL;
    ComPtr<IDirectInputDevice8W> device;
    hr=input.value->CreateDevice(selected,&device.value,nullptr);
    if(FAILED(hr))return hr;
    DIDEVICEINSTANCEW actual{};actual.dwSize=sizeof(actual);
    hr=device.value->GetDeviceInfo(&actual);
    if(FAILED(hr))return hr;
    if(!IsEqualGUID(actual.guidInstance,selected)||!IsEqualGUID(actual.guidProduct,expectedProduct))return E_FAIL;
    DIDEVCAPS caps{};caps.dwSize=sizeof(caps);
    hr=device.value->GetCapabilities(&caps);
    if(FAILED(hr))return hr;
    if(!(caps.dwFlags&DIDC_FORCEFEEDBACK))return E_FAIL;
    ActuatorScan actuators;
    hr=device.value->EnumObjects(actuator_callback,&actuators,DIDFT_AXIS);
    if(FAILED(hr))return hr;
    // Do not guess which of several actuators is the steering wheel.
    if(actuators.count!=1)return E_FAIL;
    DIEFFECTINFOW effect{};effect.dwSize=sizeof(effect);
    hr=device.value->GetEffectInfo(&effect,GUID_ConstantForce);
    if(FAILED(hr))return hr;
    if(!IsEqualGUID(effect.guid,GUID_ConstantForce)||DIEFT_GETTYPE(effect.dwEffType)!=DIEFT_CONSTANTFORCE)return E_FAIL;
    // Recheck attachment before returning the ephemeral description.
    hr=input.value->GetDeviceStatus(selected);
    if(hr!=DI_OK)return FAILED(hr)?hr:E_FAIL;
    return vl_ffb_plan_constant(actuators.id,normalized,durationMs,plan);
}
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
