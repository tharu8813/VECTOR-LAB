# Node-beam research (isolated prototype)

This is an experimental solver, not a replacement for SedanDynamics or the collision/deformation system. No scene/prefab, wheel, powertrain, mesh, or existing crash behavior is changed.

- Nodes: point masses with position and velocity, optional fixed anchors.
- Beams: equal/opposite axial spring and damping forces; force = k(length-restLength)+c(relative axial speed).
- Strain: relative to original length. Above elastic yield, rest length relaxes toward the current length at a bounded rate, modeling permanent tensile/compressive deformation.
- Fracture: absolute total strain threshold; broken beams stop transmitting force.
- Integrator: semi-implicit Euler, explicit substeps, conservative stiffness/damping guard. SI units: m, kg, s, N, N/m, N*s/m; rates in 1/s, strain dimensionless. No automatic timestep selection.
- Diagnostics: momentum and kinetic + elastic energy (not a full energy budget). Fixed supports exchange momentum with the environment. Plastic work, damping heat and fracture energy are not explicitly conserved or tracked.

The editor check exercises free two-node momentum, undamped energy error, damping, permanent extension/compression, fixed anchors, break and reset, and rejection of too-large timestep. Fixtures are synthetic; passing them would not establish crash realism.

## Run (Unity 6000.3.24f1, Windows)

Close the Unity editor for this project before batch invocation. From repository root:

```powershell
.\scripts\verify-unity.ps1
.\scripts\verify-unity.ps1 -BuildImpact
```

Or invoke VectorLab.NodeBeamChecks.Run with the existing Unity batch flags. Success requires the actual marker VECTOR LAB NODE BEAM PASS. No Unity execution result is available for this research change yet. Node/web CI cannot validate C# or Unity.

## S03: braced three-dimensional lattice

A 2 × 1 × 3 cell test fixture uses 24 nodes and 128 unique axial beams (edges, face diagonals, body diagonals). Cell spacing is 0.5 m, mass 2 kg per node, stiffness 2,000 N/m per beam. The optional six fixed rear nodes anchor the z=0 face. This is a synthetic lattice, not a model of steel or a production chassis; diagonal springs provide geometric shear resistance but do not implement a bending or torsion constitutive law.

The editor check now includes a free elastic lattice, a damped anchored corner impulse (4, 1, -2 N·s), 8/16/32 substeps at 120 Hz, convergence of final node positions, and reset. CSV traces are written under Logs/NodeBeamChecks. The existing NODE BEAM PASS marker is emitted only after lattice checks pass.

Independent JavaScript double-precision reproduction of the same elastic fixture (not compiled C# or Unity evidence): 24 nodes, 128 beams; free peak energy error 0.884%; final damped energy about 8.04% of initial; peak corner displacement 0.04763–0.04795 m; RMS difference 8/16 about 6.27e-6 m, 16/32 about 3.11e-6 m. These values are sanity checks, not reference material data. Unity checks remain pending.

## S04a: controlled load/unload and geometric instability

Persistent nodal forces are now explicitly specified in world-space newtons and held over every substep until replaced or reset. The load tests use the existing axial spring network, not an added bending/torsion beam constitutive law. At 120 Hz with 16 substeps, a 20 N distributed tip load bends an anchored lattice; a balanced ±10 N side pair generates a nominal 10 N·m torque with zero net force, and the reversed couple checks symmetry. The load ramps over 2 s, holds 2 s, unloads over 2 s, and recovers for 2 s. Tip twist uses the projected front cross-section edge angle. CSV traces record loads, deflection, angle and mechanical energy (external work is not included).

A two-bar shallow arch under a ramped vertical load exercises geometric snap-through: 0.2 N should remain on the original side; 3 N should invert without fracture. This is not a calibrated Euler-buckling column or a crash rail.

Independent JavaScript double-precision sanity check (not Unity/C# execution): loaded tip deflection 0.04069 m, after unloading 0.00317 m; twist +1.2415 / -1.2415 deg, residual magnitude 0.00792 deg; minimum arch height about +0.04124 / -0.12232 m (substep minima in reference calculation; C# records outer-step samples). The marker VECTOR LAB LOAD PASS is required before NODE BEAM PASS. Unity checks remain pending.

## S04b-1: straight angular bending joints

Optional BendSpec joins two initially straight axial beams sharing one node. The elastic potential is U = k(1 + dot(u,v)), where u and v point outward from the shared node. Near straight, this is approximately half k times squared angle deviation, so k is the small-angle rotational stiffness in N·m/rad². The analytic negative gradient applies balanced forces to all three nodes. The potential is rotation-invariant, with no acos singularity at the rest angle. It is a simplified straight-joint model: no angular damping, plastic hinge, independent twist, arbitrary rest angle, or full beam-section constitutive model. At a fully folded angle the restoring moment vanishes; this is not suitable for severe folds without further modeling.

The solver includes bending potential in mechanical energy, exposes angular momentum, rejects duplicate/non-straight joints and deactivates a joint if either parent beam fractures. It adds a conservative initial stiffness estimate and rejects active joint lengths below half of original; neither is a nonlinear stability guarantee. Existing axial-only fixtures use no joints and are unchanged.

Synthetic 3-node checks use two 1 m beams, 2 kg nodes, 2,000 N/m axial stiffness, 40 N·m/rad² optional bending stiffness, 120 Hz and 16 substeps. Compare pinned vs bending-enabled peak end deflection after a 2 N·s transverse impulse, free linear/angular momentum and energy, fracture deactivation and reset, invalid geometry. Independent JavaScript double-precision reproduction of the elastic cases: peak 0.84043 m without bending vs 0.22204 m with bending; free peak absolute relative energy error 0.0477%; free momentum (0,2,0) N·s and angular momentum z=2 kg·m²/s preserved to floating-point roundoff. This is not C# or Unity execution evidence. VECTOR LAB BEND PASS is required before NODE BEAM PASS.

## S04b-2: circular section properties and fixed-axis torsion

CircularSection calculates A, I, J=2I, G=E/[2(1+nu)], axial EA/L, rotational bending EI/L, torsional GJ/L, mass rho*A*L and polar mass inertia rho*J*L for solid or concentric hollow circular sections. EI/L is a rotational stiffness scale, not a general beam-element stiffness matrix. Circular J is not applicable to arbitrary rectangular/open sections. All units are SI. The material is linear elastic, homogeneous and isotropic.

FixedAxisTorsion is a separate scalar rotational chain with unwrapped angular coordinates, station inertias, fixed supports, equal/opposite segment torques, optional angular damping, persistent torque/impulse inputs, energy and angular momentum diagnostics, reset and conservative substep guard. It is not coupled to moving 3D nodes, bending, mesh, contact, torsional yield or fracture. Station inertia in the test is deliberately synthetic (.05 kg*m² per station), not calculated from tube mass.

Fixture: illustrative E=210 GPa, nu=.30, rho=7850 kg/m³, outer radius .02 m, inner .018 m, two .5 m sections. Independent JavaScript double-precision sanity check: A=2.3876104e-4 m², I=4.32157485e-8 m⁴, J=8.64314971e-8 m⁴, EA/L=1.00279638e8 N/m, EI/L=18150.6144 N*m/rad, GJ/L=13962.0111 N*m/rad. Under ±20 N*m the analytic series shaft twist is ±0.0028649168 rad (±0.16415 deg), matched by the separate numeric reproduction after 4 s. At 120 Hz / 64 substeps free peak sampled energy error was 2.77%, angular momentum .1 kg*m²/s conserved to roundoff; damped free energy converged to 0.0333333 J. These are not Unity/C# execution results or actual material calibration. TORSION PASS is required before NODE BEAM PASS.

## S04c-1: displacement-controlled pinned column

PinnedColumnBuckling is an isolated planar first-sine-mode model, not a general deformable column mesh. With N intervals, h=L/N and lambda=4 sin²(pi/(2N)), the transverse shape is q sin(pi*i/N); its discrete slope factor g=lambda*N/(2h), bending stiffness b=EI*lambda²*N/(2h³), axial stiffness K=EA/L and modal mass rho*A*L/2. Prescribed shortening d produces compressive reaction P=K(d-g*q²/2). Elastic potential is b*q²/2+K(d-g*q²/2)²/2; the modal force is (P*g-b)*q minus viscous damping. The discrete critical reaction is b/g, converging toward the pinned-pinned Euler load pi² EI/L². An exactly straight initial mode stays straight even above critical load, so the fixture supplies a small signed perturbation. The model is limited to 0–1% prescribed shortening and conservative transverse slope <=0.1, with an explicit tangent stiffness guard. Energy comparisons are at fixed shortening only (external work during loading not tracked).

Illustrative circular tube (E=210 GPa, density 7850 kg/m³, radius 20/18 mm, L=3 m). Independent JavaScript double-precision reproduction, not compiled C# or Unity execution:
- Euler 9952.188 N; N=8/16/32/64 discrete loads 9824.948/9920.255/9944.197/9950.190 N.
- At 0.8 times critical shortening, a 1 mm seed decays. At 1.5 times, settled amplitude +/-0.0190263 m; at twice, +0.0269072 m. Reaction approaches the discrete critical load.
- Model uses 120 Hz / 64 substeps, 15 N*s/m modal damping. Added editor checks cover refinement, postbuckling branch, sign symmetry, elastic unloading, reset, timestep rejection, fixed endpoints, energy envelope and CSV traces. COLUMN PASS is required before NODE BEAM PASS. Unity execution is pending.

This is global elastic Euler buckling and reduced-order postbuckling, not local thin-wall folding, material yielding, fracture, or vehicle crash calibration. Real crumple zones require section geometry, material curves, contact and more deformation modes.

## S04c-2: irreversible compression and energy absorption

PlasticCrushElement is a standalone 1D compression-only phenomenological element, not a shell or the pinned column. Prescribed compression x gives force max(0,k(x-p)), with irreversible shortening p. The yield envelope is Y(p)=Y0+H*p+Hd*max(0,p-pd). A closed-form return to the piecewise-linear envelope prevents further yield overrun. On unloading p stays constant and the element cannot pull the impactor. Work classified as absorbed is the integral of the envelope from zero to p: Y0*p+H*p²/2+Hd*max(0,p-pd)²/2. Recoverable elastic energy is F²/(2k). This convention counts hardening work as irreversible and does not separate heat or stored microstructural energy. Out-of-range stroke is rejected rather than silently clamped. No fracture, strain-rate dependence, lateral geometry or coupling to the car.

Fixture (synthetic): k=1 MN/m, Y0=10 kN, H=20 kN/m, densification begins at p=.15 m with extra 300 kN/m, stroke .35 m. At x=.112 m, p=.1 m, F=12 kN, absorbed 1100 J and elastic 72 J. At x=.229 m, p=.2 m, F=29 kN, absorbed 2775 J and elastic 420.5 J. Trapezoidal force/displacement integration independently checks loading and unloading work. One-dimensional 100 kg impactor at 5 and 8 m/s is stepped at 120 Hz / 64 substeps until separation, with energy balance checked and CSV output.

Independent JavaScript double-precision reproduction (not Unity execution): 5 m/s initial 1250 J, permanent shortening .106343 m, absorbed 1176.522 J, rebound speed 1.213 m/s, maximum absolute balance error 3.241 J; 8 m/s initial 3200 J, permanent shortening .200121 m, absorbed 2778.506 J, rebound speed 2.904 m/s, max error 5.714 J. CRUSH PASS is now required before NODE BEAM PASS. Unity compilation and execution remain pending. These values are synthetic, not measured crush characteristics of a vehicle.

## S04d-1: compression elements in a 3D nodal frame

Optional CrushSpec connects two 3D nodes with an independent PlasticCrushElement. Compression is the positive reduction of current endpoint separation from its initial value. Forces are equal/opposite along the current link axis; the element cannot pull. Each link owns its plastic state and is updated after the position integration, so energy and force diagnostics refer to the current geometry. MechanicalEnergy includes recoverable crush energy; CrushAbsorbedWork separately exposes irreversible work. Axial/crush overlap and duplicate crush pairs are rejected, maximum stroke must leave nonzero separation, and the elastic stiffness contributes to the timestep guard. Exceeding the stroke aborts the step and requires reset; no automatic bottom-out or fracture. Existing callers have no crush links by default.

Synthetic fixture: two braced square faces, 8 nodes of 25 kg, 12 axial braces and 4 compression-only rails, one meter apart. Each rail has one quarter of the 1D fixture force parameters; there is no angular joint or section spin in this fixture. At 120 Hz / 64 substeps, 0.2 s window, independent JavaScript double-precision reproduction (not Unity results): symmetric anchored impact at 5 m/s yields 0.106343 m permanent shortening per rail and 1176.522 J absorbed (matches 1D); asymmetric anchored 6/4 m/s gives 0.149085/0.068855 m by side and 1224.533 J absorbed; free moving frame with asymmetric 6/4 m/s front and 2 m/s rear opposite motion gives 0.133975/0.077367 m and 1176.385 J absorbed. Peak outer-step relative energy balance errors 0.2382/0.2288/0.2607%. Free linear momentum preserved in reference reproduction. Editor checks also require free angular momentum, reset, no duplicate axial paths, elastic braces, monotonic work, CSV output and fixed anchors. FRAME PASS required before NODE BEAM PASS. Unity execution pending.

This is partial integration: axial, optional bending and crush links can share a nodal solver, but the fixed-axis torsion and pinned-column modal benchmarks remain standalone. Compression-only rails can separate or extend without tension; they do not model welds, folded sheet geometry, contact or a complete vehicle structure.

## S04d-2: moving-axis geometric twist

Optional TwistSpec references three axial beams forming a four-node spine and two perpendicular, initially parallel marker spokes. Project both spokes normal to the current spine; normalize to u,v. Potential U=k(1-u dot v) has small-angle tangent k, and signed angle uses atan2(e dot (u cross v), u dot v). Analytic negative gradient includes the moving-axis derivative and acts on all four nodes. Rigid translation and rotation do not create twist. A broken parent beam disables the joint; reset restores it. A conservative initial stiffness contribution and projection envelope reject near-degenerate geometry. This is a periodic elastic geometric potential, not unwrapped Cosserat rod spin: zero restoring torque at 180 degrees, no independent rotational inertia, angular damping, torsional plasticity, or arbitrary initial twist. Marker masses provide the rotational inertia; they can be configured only as ordinary nodes.

Independent double-precision JavaScript reproduction: skewed four-point force vs centered finite-difference energy gradient maximum discrepancy 1.2e-8 N; resultant force and torque near roundoff. Synthetic anchored chain (1 m spine, .5 m spokes, 2 kg nodes, axial 2000 N/m, 1 N*s tip impulse, 120 Hz / 32 substeps) peak angle 0.998026 rad without twist vs 0.111758 rad with 40 N*m/rad²; free four-node peak energy error 0.0592%, linear and angular momentum conserved to roundoff. Unity editor checks also cover rigid transform invariance/covariance, fracture deactivation and reset. MOVING TWIST PASS required before NODE BEAM PASS; Unity execution pending.

The nodal solver now supports axial, bending, compression and geometric twist elements together, but the modal column benchmark and fixed-axis torsional benchmark remain separate. No combined material-calibrated chassis fixture or contact model yet.

## S05a: static plane node contact

Optional per-node radius and up to three mutually orthogonal infinite static planes (normal points inward, offset in m along normalized normal). After each explicit substep, project penetrated node centers to radius clearance; incoming normal velocity becomes -e*vn, with e=0 below the bounce speed threshold. Tangential velocity is unchanged. Contact runs before crush-state synchronization. Fixed nodes are not integrated and initial penetration is rejected. Contact diagnostics accumulate external linear impulse, normal kinetic loss, correction distance and impulse count; projection can change spring/gravity energy, so kinetic loss is not a complete energy ledger. This is discrete half-space contact, not CCD for finite geometry or a coupled contact constraint solver. No friction, moving bodies, node-node, beam/surface contact, arbitrary nonorthogonal corners or PhysX integration.

Editor checks: oblique fast node wall hit (2 kg, vn=-100 m/s, tangent 3 m/s, e=.5, impulse 300 N*s, loss 7500 J), resting support under gravity with low-speed bounce suppression, two-plane corner, invalid initial overlap, reset, and two-node elastic beam striking wall. The latter uses 2 kg nodes, 1 m beam, 2000 N/m, 5 m/s, radius .1 m, e=0, 120 Hz, 8 vs 32 substeps, .5 s. Independent JavaScript double-precision reproduction: peak substep compression .158114/.158113 m; peak sampled relative energy residual 3.167%/.792%; accumulated position correction .01354/.003125 m; external impulse about 30 N*s, momentum balance to roundoff. The Unity fixture samples compression at outer steps and uses tolerances; results are not Unity execution evidence. PLANE PASS required before NODE BEAM PASS.

## S05b: Coulomb plane friction

StaticPlaneContact accepts optional static/kinetic coefficients (default zero, 0 <= kinetic <= static). For incoming normal contact, the normal impulse magnitude is Jn; the desired tangential stopping impulse is m*|vt|. If it lies within mu_s*Jn, cancel tangential velocity; otherwise apply kinetic impulse up to mu_k*Jn opposite slip, clamped against reversal. No friction without a compressive normal impulse. Total contact impulse and kinetic loss include friction, with separate tangential impulse and friction loss diagnostics. Friction loss is the exact translational kinetic change of the tangential impulse, not a full heat or external-work ledger.

This is velocity-level stick/slip for point masses without spin; static contact does not constrain tangential position. Because drift is integrated before the contact impulse, static incline creep is nonzero and decreases with timestep. Multi-plane contacts are sequential and friction can depend on ordering; no coupled friction cone solve, rolling resistance or tire model.

Editor checks: oblique static/kinetic impulses in 3D, Coulomb bound, energy loss, separating contact, invalid coefficient ordering, sliding distance at 8/32 substeps, momentum/energy ledger, reset, 20/40 degree inclines. Synthetic 2 kg node, initial horizontal speed 4 m/s, mu_s=.6, mu_k=.4, gravity 9.81 m/s²: ideal sliding stop distance 2.038736 m; 20 degree incline stays at zero tangential velocity and 40 degree incline reaches about 3.299788 m/s after 1 s in independent double-precision reproduction. Small positional creep on 20 degree incline is expected. FRICTION PASS required before NODE BEAM PASS; Unity execution pending.

## S05c-1: discrete sphere self-contact

Optional SelfContactSettings enables frictionless node-node contact for positive-radius nodes. Candidate pairs are precomputed (quadratic, at most 512 nodes); fixed-fixed pairs and permanent crush-link pairs are excluded, and axial neighbors are excluded while any connecting beam is intact. Broken beams allow contact again. Inverse-mass-weighted penetration correction and equal/opposite normal impulses use the current center direction; restitution is suppressed below the bounce threshold. Fixed supports receive the opposite reaction, with net support impulse reported separately. Kinetic loss, correction distance, impulse count and reset are tracked separately from plane diagnostics. Four sequential sweeps by default, configurable 1–16. Reject initially overlapping unconnected nodes and coincident centers; reject per-substep drift beyond half a participating node's radius. This is not continuous collision detection and can still miss grazing events or leave residual overlap in dense networks. Positional correction may change elastic energy and angular momentum; only central impulses conserve pair angular momentum at fixed positions. Combined self/plane contact is explicitly rejected until a shared contact iteration exists. No friction, beam/triangle contacts or spatial broadphase yet.

Independent JavaScript double-precision two-node reproduction (2/3 kg, radii .2 m, incoming +3/-1 m/s, e=.5): outgoing -.6/+1.4 m/s, momentum 3 N*s, kinetic energy 10.5 -> 3.3 J, loss 7.2 J. Correction distance 4.167 mm at 8 substeps and 1.042 mm at 32 substeps (120 Hz). Unity fixtures cover pair conservation, fixed support reaction, intact-neighbor exclusion, fracture reactivation, separating overlap, reset, invalid initial overlap and excessive travel. SELF CONTACT PASS required before NODE BEAM PASS; no compiled Unity results yet.

## S05c-2: shared plane and self-contact sweeps

Both optional contact systems can now be enabled simultaneously. After all nodes drift, apply an initial plane sweep, then alternate one sphere-pair sweep with a plane recheck for the configured self-contact iteration count. Combined mode allows restitution on the initial plane and first pair sweep only; later sweeps are inelastic stabilization, including newly induced contacts. Plane-only and pair-only modes retain their previous impulse behavior. The final plane recheck prioritizes the hard external boundary; residual pair overlap can remain. MaximumContactPenetration measures current geometric residual; ExternalContactImpulse combines plane impulse and fixed-node self-contact reaction, and TotalContactKineticLoss combines impulse losses without counting internal pair impulse as external. These diagnostics exclude spring/gravity energy changes from projection. Sequential order, restitution approximation, static creep, self-contact friction absence and lack of continuous collision detection remain.

Independent double-precision JavaScript reference: two 2 kg nodes of .2 m radius stacked vertically under 9.81 m/s² for 1 s, 120 Hz/8 substeps, inelastic contacts. Peak substep penetration for 2/4/16 sweeps approximately 4.731/.757/.000162 micrometers, residual upper-node downward speed .003406/.000681/.000000156 m/s; support impulse tends to 39.24 N*s. Very small double-precision residuals are not achievable guarantees in Unity float. Two nodes on a wall normal, front at .2 m and rear at .65 m, rear launched at -3 m/s: final external impulse 6 N*s, combined kinetic loss 9 J, both nodes stop in reference. Editor checks use float-appropriate tolerances and CSV traces, plus restitution suppression and reset. COMBINED CONTACT PASS required before NODE BEAM PASS; Unity compilation/execution pending.

## S05c-3: spatial contact broadphase

Default self-contact now rebuilds a uniform spatial hash each sweep, using largest sphere diameter as cell width and checking the same and 26 adjacent cells. Cell coordinates use floor (including negatives); sorted unique pair keys preserve deterministic lexicographic ordering. The grid and candidate storage are reused; link exclusions remain fracture-aware via sparse maps, and initial overlap and penetration diagnostics use fresh candidates. Optional useSpatialHash=false retains the all-pairs reference mode (512 node cap). Spatial mode accepts up to 8192 nodes with a 2 million candidate guard and bounded cell coordinates. LastSelfCandidateCount and TotalSelfCandidateChecks count raw broadphase pairs before topology filtering, not actual contacts or timings. Contacts induced by projection outside the initial candidate snapshot may be deferred to the next sweep. Dense buckets or very unequal radii can still approach quadratic work; no real-time performance guarantee or CCD.

Independent JavaScript grid count reproduction (regular cubic lattice, radius .125 m, spacing .25 m): 512 nodes 5,068 candidates vs 130,816 all-pairs; 4096 nodes 46,620 vs 8,386,560; 8000 nodes 93,556 vs 31,996,000. Editor fixtures compare against brute force overlap sets on moving mixed-radius clouds, deterministic uniqueness, 3-node stack state/energy vs all-pairs reference, exact grid counts, and sparse 4096-node solver step. SPATIAL CONTACT PASS required before NODE BEAM PASS. Unity execution/performance measurements remain pending.

## S05d-1: finite static box obstacles

Optional StaticBoxContact supports up to 32 axis-aligned solid boxes. Sphere-to-box clearance uses the nearest point outside and the nearest face inside (deterministic tie order). Edge and corner normals follow the radial separation, not an inflated AABB approximation. The plane normal impulse and Coulomb friction response is shared without allocation. Box contact contributes to existing external impulse, kinetic loss and penetration diagnostics, plus a separate box impulse count. Static boxes participate in repeated self-contact sweeps; multiple static surfaces without self-contact receive three inelastic rechecks after the first pass. Initial node overlap is rejected. Sequential projection can leave residual overlap and change structural energy. Discrete endpoint contact only: fast nodes may cross thin boxes or emerge on the wrong side. No rotated/moving boxes, arbitrary meshes, CCD or PhysX coupling.

Editor fixtures: 2 kg node at 4 m/s normal impact, restitution .5, expected rebound 2 m/s, impulse magnitude 12 N*s, loss 12 J; face/edge/corner contact, inside recovery, corner miss, friction (4 m/s tangent, -2 m/s normal, mu_k=.4, e=0 yields tangent 3.2 m/s and friction loss 5.76 J), finite bypass, combined box/self-contact wall fixture (6 N*s, 9 J), initial overlap rejection and reset. BOX CONTACT PASS required before NODE BEAM PASS. Unity compilation/execution pending.

## Next gates

1. Execute the editor checks in the pinned Unity version and record logs.
2. Execute lattice and load fixtures; integrate circular section properties with bending joints, material-calibrated torsion and bending, multi-mode/local buckling, geometric plastic collapse, material calibration and strain-rate effects with independent reference benchmarks.
3. Execute spatial/combined contact fixtures; profile broadphase in Unity, validate static boxes, add continuous collision and improved energy accounting.
4. Bind visual mesh to nodes and validate frame/crumple-zone geometry against measured material and crash-test data.
5. Only then evaluate coupling to the existing vehicle rigidbody or replacing its chassis simulation. Avoid double-counting collision forces.

Current limits: no coupled 3D section-based bending/torsion constitutive law, calibrated column buckling, volumetric elements, general coupled contact/friction, beam/surface self-collision, material calibration, mesh skinning or vehicle integration. Do not use this prototype for safety engineering.
