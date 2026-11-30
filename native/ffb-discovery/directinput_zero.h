#pragma once
// Internal C++ declarations only. No C ABI export or Unity entry point.
#include <windows.h>
#include <dinput.h>
#include "torque_worker.h"

namespace vlffb {
class DirectInputZeroBackend final : public TorqueBackend {
    GUID instance_,product_;
    HWND window_;
    IDirectInput8W* input_=nullptr;
    IDirectInputDevice8W* device_=nullptr;
    IDirectInputEffect* effect_=nullptr;
    DWORD axis_=0;
    bool foreground() const noexcept;
public:
    DirectInputZeroBackend(const GUID& instance,const GUID& product,HWND window) noexcept
        :instance_(instance),product_(product),window_(window){}
    ~DirectInputZeroBackend() override;
    DirectInputZeroBackend(const DirectInputZeroBackend&)=delete;
    DirectInputZeroBackend& operator=(const DirectInputZeroBackend&)=delete;
    int32_t open() noexcept override;
    int32_t configure() noexcept override;
    int32_t acquire() noexcept override;
    int32_t createZero() noexcept override;
    bool permitted() noexcept override;
    int32_t writeFinite(double normalized,uint32_t durationMs) noexcept override;
    int32_t stop() noexcept override;
    int32_t unload() noexcept override;
    void releaseEffect() noexcept override;
    int32_t unacquire() noexcept override;
    void releaseDevice() noexcept override;
};
}
