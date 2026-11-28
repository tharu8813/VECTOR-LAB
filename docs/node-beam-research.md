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

## Next gates

1. Execute the editor checks in the pinned Unity version and record logs.
2. Execute the lattice fixtures; add controlled load/unload curves, shear/bending response and strain-rate effects.
3. Add node contact, friction and self-collision, with measured impulse/energy accounting.
4. Bind visual mesh to nodes and validate frame/crumple-zone geometry against measured material and crash-test data.
5. Only then evaluate coupling to the existing vehicle rigidbody or replacing its chassis simulation. Avoid double-counting collision forces.

Current limits: no bending/torsion constitutive law, buckling, volumetric elements, node contacts, self-collision, material calibration, mesh skinning or vehicle integration. Do not use this prototype for safety engineering.
