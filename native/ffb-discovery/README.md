# Windows FFB discovery (read only)

Run on Windows x64 with Visual Studio C++ tools and the Windows SDK:

```powershell
cmake -S native/ffb-discovery -B build/ffb-discovery -A x64
cmake --build build/ffb-discovery --config Release
ctest --test-dir build/ffb-discovery -C Release --output-on-failure
```

For local Unity testing, copy Release/VectorLabFfbDiscovery.dll into Assets/Plugins/x86_64, set plugin import compatibility to Windows x86_64 editor/player, and open F1 > FFB device scan. The binary is not committed; the CI artifact can also be used. No automatic physical device selection, motor commands, or effect creation. Device GUIDs and Unity joystick slots are not interchangeable. Device queries may fail or return partial data, and CI without attached wheels cannot demonstrate hardware support. Product GUID/name is not a verified manufacturer identity. Scan is synchronous and only invoked manually while paused.

API references: Microsoft DirectInput EnumDevices, EnumObjects, EnumEffects, GetCapabilities. ABI v1: 1108-byte record, Windows UTF-16, two GUIDs, fixed-width counters and per-query HRESULT. Effect mask: 1 constant, 2 ramp, 4 periodic, 8 condition, 16 custom. A failed query means unknown capability, not absence. Physical transport requires separate validated independent timeout/stop behavior.

## Constant-force preparation (ABI v2)

The selected instance and product GUIDs are rechecked against a live attached device, followed by capabilities, exactly one force-feedback axis, and standard Constant Force support. The DLL constructs a local SDK description with a signed magnitude limited to ±2500 nominal units, a finite duration of 1–100 ms, and no trigger. It returns a plain 16-byte plan, not a handle. F1 > FFB device scan > Prepare dry run exercises the exact selected GUID pair. There is deliberately no CreateEffect, Acquire, SetCooperativeLevel, Start, SetParameters or actuator command. No driver-side lease has been demonstrated. One actuator does not prove steering identity or correct polarity. Never interpret normalized units as measured Nm. Rebuild the ABI v2 DLL; old ABI v1 binaries are rejected.

Microsoft references: [DIEFFECT](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ee416616(v=vs.85)), [DICONSTANTFORCE](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ee416604(v=vs.85)).

## Internal zero-effect lifecycle (no exported entry point)

The native build now compiles an internal DirectInput backend with fresh GUID verification, current-process foreground top-level window validation, joystick data format, exclusive foreground cooperative level, acquisition, and a zero-magnitude/zero-gain finite Constant Force effect. The lifecycle has **no Start or Write operation**, and neither the C ABI nor Unity invokes it. Cleanup order is stop, unload, release effect, unacquire, release device and DirectInput. Failed operations still trigger best-effort cleanup; stage HRESULT and cleanup error bits remain visible, and faults prevent implicit retries. Single-thread ownership; backend must outlive lifecycle. CTest uses only a fake backend to test every setup-stage failure, cleanup failures and RAII. No physical acquisition was tested. Even acquisition can trigger driver-provided centering; do not expose it to gameplay until actual hardware qualification, independent command expiry, polarity and emergency stop are verified. ABI remains v2.
