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

## Internal torque worker (not exported)

A single native worker owns setup, finite writes and teardown, receives a latest-only monotonic tick mailbox, and checks permission and expiry independently of Unity at a nominal 5 ms poll interval. Commands are limited to ±0.25 and at most 100 ms from submission; duplicate ticks cannot renew a lease. Remaining duration is rounded down before a call. Stop, invalid input, stale data, foreground/device loss and write failures terminate the session; setup/cleanup errors are reported, with no automatic rearm. DirectInput internal finite-write code uses DIEP_START and rejects non-DI_OK write results. Zero commands call Stop. No export, Unity call site or physical worker instantiation exists. Tests use a fake transport and do not claim actual motor safety. The worker shares the process and can be delayed by OS scheduling or blocked driver calls; teardown join can block. A stop arriving during an in-flight driver call cannot cancel it. Actual device-side duration enforcement, emergency cutoff, polarity, torque limits, driver autocenter and device qualification are still mandatory before enabling hardware. ABI v2 unchanged.

## Unity native virtual bridge (separate ABI v1)

The exported virtual-only open/submit/poll/close functions instantiate the native worker with a non-actuating backend. Single session, generation token rejects stale handles, 32-byte status record and separate ABI version. No physical backend or GUID argument exists in this API. F1 > FFB device scan allows session-only virtual profile selection by GUID pair, polarity and gain 0–25%; after resuming with neutral input armed, N toggles native virtual output (V is the managed virtual sink). Only ticks after activation are sent. F9 logs native state and normalized value. Pause/reset/quit/input loss closes the virtual worker. Profile is not persisted or proof of physical calibration. Native CTest exercises token, duplicate/invalid commands, expiry and close. Windows managed interop smoke exercises the same DLL. No Unity runtime or real device qualification is implied. Explicit close is required before DLL unload; no physical resources are acquired.

## Saved virtual profiles and qualification report

Up to 16 instance/product GUID pairs with virtual gain and polarity are stored in a versioned preference string. Changes and removals are drafts until Apply & save. Invalid, duplicate or future-version records reject the whole store; capacity never silently evicts. Startup loads preferences only, never selects or arms output. Select a profile from a fresh discovery snapshot and apply before using N. The copyable qualification report separates read-only discovery and software descriptor results from actual steering-axis/polarity, measured torque, driver expiry, physical emergency cutoff, disconnect/freeze/stall and Unity hardware tests, which remain unverified. It cannot authorize hardware. Clear all profiles in draft is available even when devices are absent. No actual hardware path was added.

## Virtual lifecycle stress and unload hardening

The virtual DLL pins its module for the process lifetime at first successful open so a forgotten session cannot execute unloaded code. Explicit close joins the worker; a later explicit open can reclaim a terminal orphan, never a live session. This intentionally prevents DLL hot replacement until Unity exits. Managed close errors retain the token for retry (no writes while close is pending); stale generation is treated as already released. Worker teardown rejects new submissions before cleanup. CTest stresses 128 open/close cycles with concurrent polling, stale tokens, 200 alternating fresh commands, duplicate rejection, expiry without submissions, and terminal orphan recovery. Windows handle counts are diagnostic, not proof of zero memory leaks. Managed smoke adds 64 close/reopen cycles. Unity focus, pause and disable paths explicitly stop output. No physical device or Unity player execution is tested.

## Opt-in packaged Unity player verification

On Windows with Unity 6000.3.24f1, Windows Build Support (including the selected scripting backend), active Unity license, CMake and MSVC x64 installed, close other Unity instances and run from the repository:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/verify-spatial-player.ps1 -FfbSmoke
```

This extends the existing spatial release build and full driving check. It builds and tests the DLL, stages it in a temporary imported asset folder for Windows x64 only, removes the temporary asset after building, checks the packaged DLL SHA-256, and starts the actual built player in batch mode with the explicit FFB check. The smoke checks analog physics ticks, bounded physical-model sample, isolated PlayerPrefs roundtrip, virtual DLL writes and expiry, repeated open, pause/reset cleanup. It does not drive a physical wheel, bypass the gameplay focus gate in normal play, or exercise visual GUI interaction. Existing installed FFB plugin causes an explicit failure rather than overwrite. Local Unity run is required; hosted CI still validates native and .NET harness only. The build's existing scripting-backend override remains available; the script uses the project default unless overridden.

## Manual Unity CI (dedicated runner)

A separate workflow, **Unity Windows player verification (manual)**, runs only for trusted main after explicit confirmation on a self-hosted Windows x64 runner labeled `vectorlab-unity`. Use a dedicated isolated runner with an active Unity 6000.3.24f1 license, Windows modules for the chosen backend, CMake and MSVC. Do not register a personal everyday machine or enable untrusted PR jobs on that runner. The optional repository variable VECTOR_LAB_UNITY_EDITOR overrides the default editor path. Select Mono or IL2CPP. The normal hosted CI parses the verification PowerShell without launching Unity. Each real run writes a JSON evidence file with commit, requested backend, per-stage results and DLL SHA-256, including on failure; physical and GUI tests remain false. This workflow has not been dispatched and runner availability is unverified. Local invocation remains available with `-FfbSmoke -Backend IL2CPP` or Mono.

## Hosted managed smoke timing

CI #594 (main) reported virtual reason 4 (expired) before the managed test observed the live command; the adjacent PR run #595 passed. The exact scheduler/JIT delay is not proven. The managed smoke uses separate monotonic readiness, command and expiry deadlines, records elapsed times and the last written tick, and permits up to three fresh explicit sessions only after clean zero-output expiry before observation. Any other error fails immediately; at least one live nonzero command with the expected tick/value followed by a clean zero-output expiry remains mandatory. All attempts failing observation still fail CI. Native 100 ms leases, native CTest, production Unity output, and hardware prohibition are unchanged. The 64-cycle managed close/reopen test remains required.
