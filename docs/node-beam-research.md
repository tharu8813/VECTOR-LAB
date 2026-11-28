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

## Next gates

1. Execute the editor checks in the pinned Unity version and record logs.
2. Add multi-node triangulated lattice, load/unload curves, shear/bending response, strain-rate effects and timestep convergence fixtures.
3. Add node contact, friction and self-collision, with measured impulse/energy accounting.
4. Bind visual mesh to nodes and validate frame/crumple-zone geometry against measured material and crash-test data.
5. Only then evaluate coupling to the existing vehicle rigidbody or replacing its chassis simulation. Avoid double-counting collision forces.

Current limits: no bending/torsion constitutive law, buckling, volumetric elements, node contacts, self-collision, material calibration, mesh skinning or vehicle integration. Do not use this prototype for safety engineering.
