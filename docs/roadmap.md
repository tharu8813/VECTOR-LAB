# Development roadmap

## P0 — Development foundation
- [x] Archive original HTML
- [x] Split HTML, CSS, JS and pure math/model modules
- [x] Node development server, build, syntax check and unit-test scripts
- [x] CI configuration (execution success must be checked separately)
- [ ] Browser baseline regression and scenario fixtures
- [ ] Verify Windows and Chromium execution

## P1 — Architecture migration (no new features)
- [ ] Extract DOM-free world state and fixed-step simulation
- [ ] Move powertrain/RPM, tires, suspension and collision into separate modules
- [ ] Command/snapshot boundary, deterministic replay, telemetry and automated numeric regression
- [ ] Separate UI, audio and rendering; retain previous behavior

## P2 — Rendering and vehicle asset pipeline
- [ ] Evaluate Three.js/WebGL and GLTF PBR material support
- [ ] Local licensed realistic vehicle asset, independent wheel/panel nodes and units
- [ ] Render and memory budgets; context loss recovery

## P3 — Physics research
- [ ] Validate rigid-body momentum/energy, tire slip and braking with reference measurements
- [ ] Prototype node-beam solver offline; validate stiffness, damping, deformation and fracture
- [ ] Integrate only after stability/performance gates; add crash validation and part failure models

## P4 — Release
- [ ] Browser automation, repeatable benchmarks, accessibility, docs and static deployment
- [ ] Compare against real vehicle data; disclose all approximations

No phase after P0 is complete.
