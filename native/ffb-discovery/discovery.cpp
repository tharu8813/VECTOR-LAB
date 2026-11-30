#define DIRECTINPUT_VERSION 0x0800
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <dinput.h>
#include <cstring>
#include <cmath>
#include <type_traits>
#include "discovery.h"
#include "directinput_zero.h"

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
// Shared fresh identity and capability validation; no acquisition.
HRESULT open_verified(const GUID& selected,const GUID& expectedProduct,
    ComPtr<IDirectInput8W>& input,ComPtr<IDirectInputDevice8W>& device,DWORD& axis) noexcept {
    GUID empty{};
    if(IsEqualGUID(selected,empty)||IsEqualGUID(expectedProduct,empty))return E_INVALIDARG;
    HRESULT hr=DirectInput8Create(GetModuleHandleW(nullptr),DIRECTINPUT_VERSION,IID_IDirectInput8W,
                                 reinterpret_cast<void**>(&input.value),nullptr);
    if(FAILED(hr))return hr;
    hr=input.value->GetDeviceStatus(selected);
    if(hr!=DI_OK)return FAILED(hr)?hr:E_FAIL;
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
    axis=actuators.id;
    return S_OK;
}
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
    ComPtr<IDirectInputDevice8W> device;
    DWORD axis=0;
    HRESULT hr=open_verified(selected,expectedProduct,input,device,axis);
    if(FAILED(hr))return hr;
    return vl_ffb_plan_constant(axis,normalized,durationMs,plan);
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

namespace vlffb {
// Compiled, but deliberately unreachable from all exported functions.
// Even zero-effect acquisition may interact with a driver's own autocenter.
bool DirectInputZeroBackend::foreground() const noexcept {
    DWORD process=0;
    if(!window_||!IsWindow(window_)||!GetWindowThreadProcessId(window_,&process)||
       process!=GetCurrentProcessId())return false;
    return GetAncestor(window_,GA_ROOT)==window_&&GetForegroundWindow()==window_;
}
DirectInputZeroBackend::~DirectInputZeroBackend(){
    // Emergency best effort if caller failed to use ZeroLifecycle.
    if(effect_){stop();unload();releaseEffect();}
    if(device_){unacquire();releaseDevice();}
}
int32_t DirectInputZeroBackend::open() noexcept {
    if(device_||input_||!foreground())return E_FAIL;
    ComPtr<IDirectInput8W> input;
    ComPtr<IDirectInputDevice8W> device;
    DWORD axis=0;
    HRESULT hr=open_verified(instance_,product_,input,device,axis);
    if(FAILED(hr))return hr;
    input_=input.value;input.value=nullptr;
    device_=device.value;device.value=nullptr;
    axis_=axis;return S_OK;
}
int32_t DirectInputZeroBackend::configure() noexcept {
    if(!device_||!foreground())return E_FAIL;
    HRESULT hr=device_->SetDataFormat(&c_dfDIJoystick2);
    if(FAILED(hr))return hr;
    return device_->SetCooperativeLevel(window_,DISCL_FOREGROUND|DISCL_EXCLUSIVE);
}
int32_t DirectInputZeroBackend::acquire() noexcept {
    if(!device_||!foreground()||!input_||input_->GetDeviceStatus(instance_)!=DI_OK)return E_FAIL;
    return device_->Acquire();
}
int32_t DirectInputZeroBackend::createZero() noexcept {
    if(!device_||effect_||!foreground()||!input_||input_->GetDeviceStatus(instance_)!=DI_OK)return E_FAIL;
    ConstantDescription zero(axis_,0,100);
    zero.effect.dwGain=0; // Two independent zero-valued effect fields.
    // Preparation only; never Start here. No autocenter/global gain changes.
    return device_->CreateEffect(GUID_ConstantForce,&zero.effect,&effect_,nullptr);
}
bool DirectInputZeroBackend::permitted() noexcept {
    return device_&&effect_&&input_&&foreground()&&input_->GetDeviceStatus(instance_)==DI_OK;
}
int32_t DirectInputZeroBackend::writeFinite(double normalized,uint32_t durationMs) noexcept {
    // Internal only: not exported, not instantiated by gameplay. Hardware
    // qualification must establish that finite duration and stop really work.
    if(!valid_command(normalized,durationMs)||!permitted())return E_FAIL;
    if(normalized==0)return stop();
    ConstantDescription command(axis_,normalized,durationMs);
    HRESULT hr=effect_->SetParameters(&command.effect,
        DIEP_DURATION|DIEP_GAIN|DIEP_TYPESPECIFICPARAMS|DIEP_START);
    // A positive warning (e.g. truncated parameters) is not accepted for torque.
    return hr==DI_OK?S_OK:FAILED(hr)?hr:E_FAIL;
}
int32_t DirectInputZeroBackend::stop() noexcept {
    return effect_?effect_->Stop():S_OK;
}
int32_t DirectInputZeroBackend::unload() noexcept {
    return effect_?effect_->Unload():S_OK;
}
void DirectInputZeroBackend::releaseEffect() noexcept {
    if(effect_){effect_->Release();effect_=nullptr;}
}
int32_t DirectInputZeroBackend::unacquire() noexcept {
    return device_?device_->Unacquire():S_OK;
}
void DirectInputZeroBackend::releaseDevice() noexcept {
    if(device_){device_->Release();device_=nullptr;}
    if(input_){input_->Release();input_=nullptr;}
    axis_=0;
}
}
