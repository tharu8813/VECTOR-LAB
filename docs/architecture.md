# Architecture

## Current foundation
Native ES modules + Node 24 toolchain. No bundler or frontend framework yet. Existing Canvas renderer and 120 Hz simulation remain in main.js to avoid an unvalidated behavior rewrite. The extracted math, vehicle settings and model parsers have no DOM dependency. The GLB orientation flag is passed explicitly from UI.

## Target dependency direction
UI/input -> application orchestration -> simulation commands -> physics state -> immutable snapshots -> renderer/HUD.
Physics must not import DOM, rendering, audio or wall-clock APIs. All forces and impulses use SI units (m, kg, s, N, N·m), +Y up and +Z vehicle forward, with radians internally and RPM only at display/config boundaries where explicitly named. Render interpolation is independent of physics steps. Separate deterministic input replay and seeded randomness from rendering. Keep 120 Hz as the existing baseline, measure stability before changing.

Target modules: simulation/clock, world, rigid-body, contacts; vehicle/powertrain, transmission, tire, suspension, damage; rendering/scene, camera, assets; input, telemetry, audio and UI. Extract in small PRs with baseline tests before touching formulas.

WebGL/Three.js is a proposed rendering upgrade; compare browser support, performance and licensing before selecting a version. Native/WebAssembly physics or worker isolation is a later profiling decision, not an existing implementation. Soft-body solver requires separate benchmarks, stable time integration, material calibration and collision validation.

## Quality gate
Every PR: npm ci, npm run verify. Browser smoke and reproducible vehicle scenarios are required before claiming behavior parity; unit tests alone do not validate driving. Never mark unmeasured simulation claims as verified. Record sample rates, initial conditions and numeric tolerances. Keep public assets legally redistributable and documented.
