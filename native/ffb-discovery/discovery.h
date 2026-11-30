#pragma once
#include <stdint.h>
#include <wchar.h>
#ifdef VL_FFB_BUILD
#define VL_API __declspec(dllexport)
#else
#define VL_API __declspec(dllimport)
#endif
struct VlFfbDevice {
    uint8_t instance[16], product[16];
    uint32_t flags, axes, buttons, actuators, effects, effectMask;
    int32_t capabilityResult, objectResult, effectResult;
    wchar_t name[260], productName[260];
};
// A dry-run value record, never an effect handle or a motor command.
struct VlFfbPlan {
    uint32_t axisId, durationUs;
    int32_t magnitude, direction;
};
// Virtual only: no physical device selector.
struct VlFfbVirtualStatus {
    uint32_t state,reason;
    int32_t result;
    uint32_t cleanupErrors;
    uint64_t lastWritten;
    double normalized;
};
extern "C" {
VL_API uint32_t __cdecl vl_ffb_virtual_abi();
VL_API uint32_t __cdecl vl_ffb_virtual_size();
VL_API int32_t __cdecl vl_ffb_virtual_open(uint64_t* token);
VL_API int32_t __cdecl vl_ffb_virtual_submit(uint64_t token,uint64_t tick,double normalized);
VL_API int32_t __cdecl vl_ffb_virtual_poll(uint64_t token,VlFfbVirtualStatus* status);
VL_API int32_t __cdecl vl_ffb_virtual_close(uint64_t token);
VL_API uint32_t __cdecl vl_ffb_plan_size();
VL_API int32_t __cdecl vl_ffb_plan_constant(uint32_t axisId,double normalized,uint32_t durationMs,VlFfbPlan* plan);
VL_API int32_t __cdecl vl_ffb_prepare(const uint8_t* instance,const uint8_t* product,double normalized,
                                     uint32_t durationMs,VlFfbPlan* plan);
VL_API uint32_t __cdecl vl_ffb_abi();
VL_API uint32_t __cdecl vl_ffb_record_size();
VL_API int32_t __cdecl vl_ffb_scan(VlFfbDevice* records, uint32_t capacity,
                                  uint32_t* count, uint32_t* truncated);
}
