# Development roadmap

## Unity PC simulation

Unity 6000.3.24f1, Built-in Render Pipeline and PhysX WheelCollider. The first scene uses a 1,500 kg RWD sedan, automatic shifts, and a 120 Hz physics step. The scene generator consumes `Assets/VectorLab/Sedan.json`, a copy of the procedural sedan geometry in `src/assets/sedan.js` with material groups and outward-facing winding.

### Baseline measurements

| Scenario | Web v0.2 | Initial Unity | Current Unity |
| --- | ---: | ---: | ---: |
| 5 s of full throttle from rest | 41.4 km/h | 42.7 km/h | 42.7 km/h |
| 80 km/h, dry, ABS enabled | 38.79 m | 41.69 m | 23.77 m |
| 80 km/h, wet, ABS enabled | 55.59 m | 72.74 m | 46.86 m |
| 80 km/h, wet, ABS disabled | — | 72.74 m | 72.74 m |
| Speed after 5 s without input from 80 km/h, dry | — | — | 72.54 km/h |
| Mean radius at 36 km/h target, dry, steering input 0.35 right | — | — | 16.82 m |

Tests use simulation steps and a level surface, with full brake applied at launch for braking measurements. Brake distance ends below 0.35 m/s. Unity settles the suspension before applying launch velocity, and the web prototype applies its smoothed brake input. The original Unity trace showed zero wheel RPM through most of the braking event even with ABS enabled. The revised controller releases service brake torque above peak slip and ramps it back in after the wheel recovers. The wet regression requires ABS-on distance below 85% of ABS-off distance for this straight-line test.

Player and batch CSVs record the chassis and tire state from the previous physics solve and the newly commanded wheel torques in each row. A zero `grounded` flag leaves force and slip blank. Reset settling steps are excluded from recordings, and `time_s` counts recorded steps.

### Split-grip braking

The fixed boundary runs through the braking lane. The left tires start on wet (0.58) and the right tires on dry (1.02). Each run starts at 80 km/h with zero steering input. Distance is the traveled path to the 0.35 m/s cutoff.

| Driver aid | Distance | Peak heading change | Peak lateral displacement |
| --- | ---: | ---: | ---: |
| ABS off | 46.11 m | 14.97° | 6.04 m |
| ABS only | 30.50 m | 23.53° | 4.27 m |
| ABS with yaw assist | 33.07 m | 13.12° | 3.15 m |

The assist records heading at brake application. Heading error and yaw rate determine which side's service brake torque to reduce after ABS modulation. It is enabled by default in the split-grip scenario and disengages during intentional steering, handbrake use or low-speed braking. This is a simulation controller for straight-line braking, and the test does not establish lane containment or validate production stability control.

### Reference vehicle

The 2019 BMW 330i RWD is a comparison vehicle in the same sedan class. BMW lists 1,625 kg curb weight, a 2.85 m wheelbase, approximately 50:50 weight distribution, and an eight-speed automatic. The instrumented Car and Driver example weighed 1,670 kg and used Michelin Pilot Sport 4S tires (225/40R19 front and 255/35R19 rear). It reached 60 mph in 5.4 s and stopped from 70 mph in 45.72 m. [BMW specifications](https://www.press.bmwgroup.com/usa/article/detail/T0285572EN_US/the-all-new-2019-bmw-3-series) · [Car and Driver instrumented test](https://www.caranddriver.com/reviews/a28858952/2019-bmw-330i-by-the-numbers/)

The fictional Unity sedan stopped from 70 mph in 46.17 m after the ABS fix. It uses different mass, tires, gearing, and brake application, so the proximity of these results is a point comparison. Matched tire and surface data are needed before fitting the dry or wet friction curves.

### Next development

1. Collect matched tire and surface measurements, including wet braking and coast-down traces. Use them to fit the grip curves and road-load terms.
2. Add slalom timing and repeat split-grip yaw checks at other speeds and surface combinations. The existing steady-turn run measures mean radius from the last three seconds of a six-second run.
3. Add wheel/pedal input, force feedback, manual transmission and vehicle audio. Validate collision forces before prototyping a deformable chassis solver.

### Collision damage prototype

Body deformation uses the collision contact footprint and impulse. For a frontal hit against a box collider, the footprint also checks which parts of the bumper are close to the barrier. The bumper and adjoining fenders crush along that span and the hood rises behind it. Large front-corner hits add a bounded steering offset.

The reference video distinguishes visual deformation, mechanical damage and node-based soft bodies in its description and chapters. [Vehicle damage video](https://www.youtube.com/watch?v=6qnQvPNGEcM)

Windows development-player checks use actual wall collisions at three launch speeds. Deformation is measured on the first qualifying impact, with front intrusion split by left, center and right. Positive hood lift is also checked. Offset tests strike the left front.

| Launch speed | Frontal intrusion L / C / R | Frontal hood lift | Offset intrusion L / C / R | Offset steering bias |
| --- | ---: | ---: | ---: | ---: |
| 40 km/h | 14.99 / 15.78 / 14.99 cm | 5.36 cm | 14.88 / 15.36 / 0.01 cm | −2.19° |
| 60 km/h | 29.91 / 31.49 / 29.91 cm | 10.69 cm | 31.06 / 32.06 / 0.02 cm | −4.58° |
| 80 km/h | 39.81 / 41.90 / 39.81 cm | 14.20 cm | 39.89 / 41.18 / 0.03 cm | −5.00° |

The current model caps total vertex displacement at 42 cm. Frontal tests retained zero steering bias, and the 80 km/h offset test reached the existing steering bias limit.

Wheel damage accumulates as a function of impact intensity and contact proximity to each suspension mount. It reduces spring rate and damping. A puncture gradually reduces pressure, grip and effective tire radius, and the rendered tire follows the smaller radius. In the 80 km/h offset regression, after two seconds the front-left tire was at 36% pressure and 25.18 kN/m spring rate. The front-right remained at 100% and 33.00 kN/m. Rear wheels stayed undamaged. In the full frontal regression, both front tires reached 36%. The 40 km/h fixture produced suspension damage without puncturing the front tires. Reset restores pressure, radius, grip, spring and damping. These thresholds are simulation settings.

Side and rear impacts use a contact footprint along the body surface. In all six side and rear test runs, the far body zone had zero measured deformation. The front engine bay and the rear drivetrain are separate damage zones. Engine damage scales engine torque. Rear drivetrain damage scales torque transfer and lengthens the automatic shift torque cut.

| Launch speed | Side intrusion | Rear intrusion | Rear torque transfer | Rear shift duration |
| --- | ---: | ---: | ---: | ---: |
| 40 km/h | 15.84 cm | 15.51 cm | 88% | 0.33 s |
| 60 km/h | 32.95 cm | 31.52 cm | 67% | 0.52 s |
| 80 km/h | 42.00 cm | 41.89 cm | 54% | 0.65 s |

The road tests cover full-width and offset front, left-side and rear wall impacts. A qualifying end impact at or above 26 kN·s detaches the corresponding lower bumper panel from the damaged body mesh. The detached mesh has its own rigidbody and collides with the environment. It ignores the vehicle that shed it. In the current fixture both bumpers stayed attached at 40 and 60 km/h launch speeds. At 80 km/h the corresponding front or rear bumper detached and moved independently. The side wall test detached neither bumper. Reset restores the removed triangles and clears detached parts.

When accumulated damage at a wheel reaches 0.72, its WheelCollider is disabled and a separate rolling wheel rigidbody is spawned. The damaged car loses support, grip and braking on that corner, and detached rear wheels no longer contribute to engine RPM coupling. In the 80 km/h side fixture, only the struck front-left and rear-left wheels detached and both displaced more than 2.5 m in the first 0.5 s. The 40 and 60 km/h side fixtures retained their wheels. Tire debris uses a spherical collision approximation. Reset restores the attached visuals, wheel colliders and suspension, and removes the debris.

Each door has a separately detachable outer panel. A lateral impact at or above 30 kN·s can detach the panels whose spans are supported by the contact footprint. The panel retains its deformed shape and gets an independent rigidbody. In the 80 km/h side fixture both left door skins detached and both right doors remained attached. The 40 and 60 km/h fixtures kept all four. Local test impacts removed individual skins, repeated hits generated no duplicate, and reset restored body triangles and cleared the debris.

After sufficient crush, a six-section compound collider replaces the original lower hull box. Each section follows the retreat of the corresponding outer mesh surface. The original roof collider is kept, and openings from detached door skins are represented by the section envelope. Reset restores the original lower box.

| 80 km/h launch damage | Verification result |
| --- | --- |
| Frontal | Both front faces retreated 34.9 cm. A controlled subsequent wall pass traveled 34.7 cm farther before contact. |
| Front-left offset | Left/right faces retreated 27.4/0.3 cm. Aligned wall recontact occurred 27.4 cm later. |
| Side | The struck center side face retreated 32.4 cm. |
| Rear | The rear face retreated 34.9 cm. |

Window frames remain attached. Hinge motion, a deformable chassis solver and validation against real crash data remain separate milestones.

### Node-beam research foundation

An isolated axial node-beam solver and editor batch fixture are now staged. It models elastic/damped force, bounded plastic rest-length change and strain-based fracture. It is not connected to the existing sedan or PhysX collisions. Unity execution and numeric validation are pending; the existing impact regression remains the baseline. S03 adds a synthetic 24-node / 128-beam braced 3D lattice, corner impulse, momentum and substep convergence tests plus CSV output. Unity execution remains pending; no real chassis or mesh binding is implemented. S04a adds controlled nodal load/unload, geometric bending/torsion and shallow-arch snap-through fixtures. These are axial-network responses; independent angular/section stiffness and calibrated column buckling are still pending. S04b-1 adds optional straight angular bending joints, energy and angular momentum checks, and fracture-linked deactivation. Independent torsion, section properties and calibrated buckling remain pending. S04b-2 adds circular section/material property calculations and an independent fixed-axis torsional chain with analytic shaft and conservation checks. No moving-axis coupling or calibrated buckling yet. S04c-1 adds an isolated displacement-controlled pinned-column first-mode Euler buckling/postbuckling benchmark with refinement and load/recovery checks. No local shell collapse, vehicle integration or calibration. S04c-2 adds a standalone compression-only plastic crush element, hardening/densification, unloading and independent work/impact energy checks. No geometric collapse, fracture or vehicle coupling yet. S04d-1 integrates independent compression-only crush links with the 3D axial node solver, checks asymmetric and free-frame response, energy accounting and duplicate paths. Moving-axis torsion, contact and actual chassis coupling remain pending. S04d-2 adds optional four-node moving-axis geometric twist with analytic gradient, rigid-motion invariance, conservation and fracture checks. Material-calibrated rod coupling and contact remain pending. S05a adds optional static orthogonal plane contact, per-node radius, normal impulse/restitution and external impulse/kinetic loss diagnostics with wall-to-beam checks. Friction, self-contact, finite obstacles and Unity validation remain pending. S05b adds optional static/kinetic Coulomb impulses, friction impulse and loss diagnostics, sliding distance and incline checks. Static positional creep and sequential multi-plane friction remain limitations. S05c-1 adds opt-in discrete sphere self-contact with intact-link exclusion, fracture reactivation, inverse-mass correction and impulse/loss checks. Plane+self contact, broadphase, CCD and surface contacts remain pending. S05c-2 enables shared plane/pair contact sweeps with bounded restitution, penetration and combined impulse/loss diagnostics, stack and wall checks. Spatial broadphase, finite geometry and CCD remain pending. S05c-3 adds default uniform spatial hash broadphase, sparse link filtering, deterministic candidate ordering, all-pairs reference mode and up to 8192 nodes under a candidate budget. Unity timing, finite geometry and CCD remain pending. S05d-1 adds finite static axis-aligned box contact, closest-point face/edge/corner geometry, shared restitution/friction and combined self-contact sweeps. CCD, rotated/moving geometry and Unity validation remain pending. S05d-2 adds optional swept sphere/static box and plane contact with rounded-corner TOI, remaining-time drift and bounded event diagnostics. Swept self-contact, dynamic geometry, Unity execution and profiling remain pending. S05d-3a adds opt-in global-event moving sphere pair CCD, known-normal response and bounded drift. Unified static/pair CCD, swept broadphase and Unity validation remain pending. S05d-3b unifies static and pair CCD on one global event clock with stable tie order and a shared event budget, preserving static-only mode. Swept broadphase optimization and Unity validation remain pending. S05d-4 adds swept AABB sweep-and-prune with deterministic candidates, retained all-pairs reference and 8192-node optimized cap. Proceed to S06 synthetic chassis/crumple-zone fixtures; actual Unity validation and performance remain open gates. S06a-1 adds a synthetic 1500 kg five-ring sedan skeleton with 20 nodes, 62 tagged axial beams, eight crush links, zone diagnostics and mirrored wall impact fixtures. Compression-only retention and lateral load paths are incomplete; S06a-2 addresses them before offset/side tests. S06a-2 adds optional tensile retention relative to shortened crush rest length and tension-only diagonal ties, retained chassis default with legacy comparison, axial/lateral fixtures. Offset impact and calibrated shear/failure remain pending. S06b-1 adds mirrored synthetic offset frontal rigid-box impacts with side-specific crush/work, cabin centerline yaw and CSV momentum/energy diagnostics. Side-impact and intrusion fixtures are next; Unity validation remains open. S06c-1 adds mirrored narrow side-box impact fixtures, local B-ring intrusion/width closure and COM diagnostics, rigid-transform tests and timestep-refinement checks. Local pillar/roof deformation and contact energy accounting remain next; Unity validation remains open. S06d-1 adds a separate 21-node floor-supported cabin coupon with split pillars/roof, 73 axial beams, nine elastic bend joints, axial plastic deformation and load/unload fixtures. Whole-vehicle rollover, contact energy accounting and Unity validation remain pending. S06d-2a adds an opt-in diagnostic energy ledger for external work, axial damping/plasticity/fracture, contact loss and signed projection potential change; residual remains explicit. Apply ledger to side/cabin fixtures and validate Unity before rollover integration. S06d-2b applies energy tracking to side and cabin fixtures, classifies repeated resting normal loss without double counting, and adds discrete/CCD comparison. Constraint-aware integration and Unity validation remain open before rollover. S06d-2c adds opt-in frictionless single-obstacle resting normal force reaction, external impulse bookkeeping and side-energy comparison. General friction/multiple-contact constraints remain open; next free-body roof impact fixture and Unity verification. S06d-3a adds rotated free-body coarse-chassis roof drop, initial spin, gravity/ground momentum and energy ledgers, pillar shortening and mirror/height fixtures. Refined movable cabin, real rollover initiation and Unity validation remain pending. S06d-3b integrates the free refined cabin with retained end rings/crush paths (29 nodes, 109 beams, nine bends, 1500 kg), local roof sag and plastic/elastic drop comparisons. Engine bay/underbody next; actual rollover and Unity validation remain open. S06e-1 adds separate lumped engine/transmission/subframe nodes, mass redistribution, breakable damped mounts, COM/inertia, relative engine approach and frontal/isolated mount fixtures. Multi-node casing and underbody contact next; Unity validation remains open. S06e-2a adds 47-node multi-corner powertrain casing chassis, isolated spin reference and localized underbody block strike checks (discrete/CCD). Explicit firewall contact and component detachment validation remain open before high-density structure. S06e-2b1 adds opt-in moving triangle interior contact and 16 explicit engine/firewall pairs, mass-weighted impulse transfer and isolated patch checks. Edge/vertex/CCD and full mount-failure impact remain pending. S06e-2b2 adds closest triangle edge/vertex contacts, explicit nearest-feature patches for shared seams, and analytical boundary tests. Continuous moving surface collision and integrated mount-failure tests remain pending. S06e-2b3a adds standalone double-precision moving sphere/triangle conservative-advancement queries with explicit uncertainty and analytical fixtures. Global CCD response integration remains pending. S06e-2b3b adds opt-in unified face CCD clock with static/pair precedence, impulse response and explicit fail-closed uncertainty, analytical combined fixtures and firewall opt-in. Full assembly tests and Unity validation remain open. S06e-3a adds energy-accounted commanded axial release, engine attachment counting and full-assembly open/firewall comparison after controlled detachment. Natural fracture and Unity verification remain open. S06e-3b1 adds per-beam failure cause/time/strain/force/energy records and fixed-anchor extraction of the actual engine casing/mount paths, with natural tensile failure sequence fixtures. Free-assembly natural failure and Unity verification remain open. S06e-3b2 adds zero-net-force synthetic free-assembly pull, natural attachment/mount failure comparison and event/energy CSV; actual collision-driven fracture and Unity validation remain open. S06e-3c1 adds per-node static impulse diagnostics and controlled localized underbody impact with natural mount fracture and free-motion control; longitudinal firewall coupling and Unity validation remain open. S06e-3c2 adds full-wall and localized longitudinal engine block/firewall comparisons and a separate strict 2% energy gate. Independent results expose persistent contact residual of ~8–10%; fix this before density expansion. Unity validation remains open. S06e-3c3a adds opt-in projected Gauss-Seidel coupled static/face resting reactions and sandwich fixture, retains legacy longitudinal baselines and evaluates candidate at unchanged 2% energy gate. Full-assembly and Unity results pending. S06e-3c3b adds experimental pre-drift velocity PGS, signed kinetic loss/support ledger and discrete stage energy audit; strict 2% gate remains and compares both candidates. Full assembly and Unity results pending. S06e-3c3c1 adds standalone C# source-compilation/numerical diagnostic CI with explicit strict 2% gate and always-uploaded logs, plus optional strict Unity verification. Not Unity validation; use failures to guide stability fixes. S06e-3c3c2 records actual C# failure of the 2% gate, drift-stage dominance and a predictive near-resting force candidate. 128/256 gate unchanged; 512/1024 convergence diagnostic only. S06e-3c3c3 records measured 4 m/s C# strict gate pass (1.7306% / .8990% at 128/256); adds positive-clearance predictive regression and 6/8 m/s diagnostics. Broader envelope and Unity validation remain open. S06e-3c4a records measured 6/8 m/s predictive energy results below 2%, corrects the tangency test's drift/final velocity distinction, and makes the 4/6/8 m/s predictive envelope strict in .NET CI. Unity still pending. S06e-3c4b1 records all six predictive strict envelope passes and expands standalone CI to the full registered research fixture suite (core + 41), per-fixture reporting and strict longitudinal gate. Full-suite and Unity results pending. S06e-3c4b2 records 39/42 registered C# checks passing; fixes unsafe lattice fixture timesteps and grid-aligned self-contact convergence fixture without changing physics or guards. Full-suite rerun and Unity validation pending. S06e-3c4b3 confirms 42/42 existing C# checks passed at edd247a. S06f-1 introduces separate 43-node/173-beam five-ring cabin with conserved mass and original crush links, frontal refinement fixture pending. Actual Unity validation remains open. S06f-2a records 43/43 C# regression pass and adds rear-clamped cabin linear tangent comparison plus matched 3/4 m/s frontal fixtures. Independent reference predicts changed axial/bending/torsional stiffness; no calibration or Unity validation yet. S06f-2b records 44/44 C# pass and adds opt-in five-group directional stiffness reference matching, predicted <.13% tangent mismatch, strict .5% tangent and matched frontal checks pending. No default/material calibration or Unity validation claim. S06f-2c confirms 44/44 C# pass and matched tangent <.13%; adds three-model side/roof comparisons at common and additional stations, mirror and substep refinement. New results and actual Unity pending. S06f-2c confirms 45/45 C# pass including local side/roof and refinement; S06f-3a adds separate deformable panel coupon, triangle topology, plastic dent and commanded mounting release checks. New CI and Unity pending. S06f-3b records 46/46 C# pass and adds moving spherical striker against eight deformable panel triangles, open/elastic controls and speed/refinement checks. New results and Unity pending. S06f-3c1 confirms 47/47 C# pass for surface collision; adds opt-in weak mount thresholds and natural partial/full release tests driven by striker contact, fracture event ledger and post-release momentum. New CI and Unity pending. S06f-3d1 records 48/48 C# pass and introduces separate 52-node/217-beam mobile roof panel chassis, 1500 kg mass budget, internal striker contact and release/momentum checks. Integrated results, surrounding geometry contact and Unity validation pending. S06f-3d2a records 49/49 C# pass; adds opt-in 72 skin-to-roof node-face contacts, separate query-node impulse counts and open/guarded crossing controls plus combined striker diagnostics. New CI and Unity pending. S06f-3d2b records 50/50 C# pass and adds six mobile-assembly natural attachment failure cases with internal contact retained, event ledger and refinement. New fixture and Unity pending. S06f-3d3a records 51/51 C# pass, including natural localized roof release; adds three independently mounted roof/side skin patches, 70 nodes/305 beams, 1500 kg mass budget, mirrored side impact and selective release checks. New CI and Unity pending. See [research notes](node-beam-research.md).

## Web prototype history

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
