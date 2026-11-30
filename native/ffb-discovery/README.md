# Windows FFB discovery (read only)

Run on Windows x64 with Visual Studio C++ tools and the Windows SDK:

```powershell
cmake -S native/ffb-discovery -B build/ffb-discovery -A x64
cmake --build build/ffb-discovery --config Release
ctest --test-dir build/ffb-discovery -C Release --output-on-failure
```

For local Unity testing, copy Release/VectorLabFfbDiscovery.dll into Assets/Plugins/x86_64, set plugin import compatibility to Windows x86_64 editor/player, and open F1 > FFB device scan. The binary is not committed; the CI artifact can also be used. No automatic physical device selection, motor commands, or effect creation. Device GUIDs and Unity joystick slots are not interchangeable. Device queries may fail or return partial data, and CI without attached wheels cannot demonstrate hardware support. Product GUID/name is not a verified manufacturer identity. Scan is synchronous and only invoked manually while paused.

API references: Microsoft DirectInput EnumDevices, EnumObjects, EnumEffects, GetCapabilities. ABI v1: 1108-byte record, Windows UTF-16, two GUIDs, fixed-width counters and per-query HRESULT. Effect mask: 1 constant, 2 ramp, 4 periodic, 8 condition, 16 custom. A failed query means unknown capability, not absence. Physical transport requires separate validated independent timeout/stop behavior.
