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
extern "C" {
VL_API uint32_t __cdecl vl_ffb_plan_size();
VL_API int32_t __cdecl vl_ffb_plan_constant(uint32_t axisId,double normalized,uint32_t durationMs,VlFfbPlan* plan);
VL_API int32_t __cdecl vl_ffb_prepare(const uint8_t* instance,const uint8_t* product,double normalized,
                                     uint32_t durationMs,VlFfbPlan* plan);
VL_API uint32_t __cdecl vl_ffb_abi();
VL_API uint32_t __cdecl vl_ffb_record_size();
VL_API int32_t __cdecl vl_ffb_scan(VlFfbDevice* records, uint32_t capacity,
                                  uint32_t* count, uint32_t* truncated);
}
