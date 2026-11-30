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
extern "C" {
VL_API uint32_t __cdecl vl_ffb_abi();
VL_API uint32_t __cdecl vl_ffb_record_size();
VL_API int32_t __cdecl vl_ffb_scan(VlFfbDevice* records, uint32_t capacity,
                                  uint32_t* count, uint32_t* truncated);
}
