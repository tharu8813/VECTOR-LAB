using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Research only: SI units, axial springs, no vehicle/PhysX coupling.
    // The owner supplies a fixed step and explicitly selected substep count.
    public sealed class NodeBeamSolver
    {
        public readonly struct NodeSpec
        {
            public readonly Vector3 Position;
            public readonly float Mass;
            public readonly bool Fixed;
            public NodeSpec(Vector3 position, float mass, bool fixedNode = false)
            { Position = position; Mass = mass; Fixed = fixedNode; }
        }

        public readonly struct BeamSpec
        {
            public readonly int A, B;
            public readonly float Stiffness, Damping, YieldStrain, BreakStrain, PlasticRate, MaxPlasticStrain;
            public BeamSpec(int a, int b, float stiffness, float damping, float yieldStrain,
                float breakStrain, float plasticRate, float maxPlasticStrain)
            {
                A = a; B = b; Stiffness = stiffness; Damping = damping; YieldStrain = yieldStrain;
                BreakStrain = breakStrain; PlasticRate = plasticRate; MaxPlasticStrain = maxPlasticStrain;
            }
        }

        private readonly NodeSpec[] nodes;
        private readonly BeamSpec[] beams;
        private readonly Vector3[] positions, velocities, forces, appliedLoads, initialDirections;
        private readonly float[] originalLengths, restLengths;
        private readonly bool[] broken;
        private readonly float maxFrequencySquared, maxDampingRate;

        public int NodeCount => nodes.Length;
        public int BeamCount => beams.Length;
        public Vector3 Position(int i) => positions[i];
        public Vector3 Velocity(int i) => velocities[i];
        public float OriginalLength(int i) => originalLengths[i];
        public float RestLength(int i) => restLengths[i];
        public bool IsBroken(int i) => broken[i];

        public NodeBeamSolver(NodeSpec[] nodeSpecs, BeamSpec[] beamSpecs)
        {
            if (nodeSpecs == null || nodeSpecs.Length == 0 || beamSpecs == null)
                throw new ArgumentException("Nodes and beam list are required.");
            nodes = (NodeSpec[])nodeSpecs.Clone();
            beams = (BeamSpec[])beamSpecs.Clone();
            positions = new Vector3[nodes.Length]; velocities = new Vector3[nodes.Length];
            forces = new Vector3[nodes.Length]; appliedLoads = new Vector3[nodes.Length]; initialDirections = new Vector3[beams.Length];
            originalLengths = new float[beams.Length]; restLengths = new float[beams.Length];
            broken = new bool[beams.Length];
            var stiffnessSum = new float[nodes.Length];
            var dampingSum = new float[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
                if (!Finite(nodes[i].Position) || !Finite(nodes[i].Mass) || nodes[i].Mass <= 0f)
                    throw new ArgumentException("Node position and positive mass must be finite.");
            for (int i = 0; i < beams.Length; i++)
            {
                var b = beams[i];
                if (b.A < 0 || b.A >= nodes.Length || b.B < 0 || b.B >= nodes.Length || b.A == b.B ||
                    !Finite(b.Stiffness) || b.Stiffness <= 0f || !Finite(b.Damping) || b.Damping < 0f ||
                    !Finite(b.YieldStrain) || b.YieldStrain <= 0f ||
                    !Finite(b.BreakStrain) || b.BreakStrain <= b.YieldStrain ||
                    !Finite(b.PlasticRate) || b.PlasticRate < 0f ||
                    !Finite(b.MaxPlasticStrain) || b.MaxPlasticStrain < 0f || b.MaxPlasticStrain >= 1f)
                    throw new ArgumentException("Invalid beam indices or material parameters.");
                Vector3 delta = nodes[b.B].Position - nodes[b.A].Position;
                originalLengths[i] = delta.magnitude;
                if (!Finite(originalLengths[i]) || originalLengths[i] < 1e-5f)
                    throw new ArgumentException("Beam needs a nonzero finite length.");
                initialDirections[i] = delta / originalLengths[i];
                stiffnessSum[b.A] += b.Stiffness; stiffnessSum[b.B] += b.Stiffness;
                dampingSum[b.A] += b.Damping; dampingSum[b.B] += b.Damping;
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].Fixed) continue;
                maxFrequencySquared = Mathf.Max(maxFrequencySquared, 2f * stiffnessSum[i] / nodes[i].Mass);
                maxDampingRate = Mathf.Max(maxDampingRate, 2f * dampingSum[i] / nodes[i].Mass);
            }
            if (!Finite(maxFrequencySquared) || !Finite(maxDampingRate))
                throw new ArgumentException("Material rates overflow.");
            Reset();
        }

        public void Reset()
        {
            for (int i = 0; i < nodes.Length; i++) positions[i] = nodes[i].Position;
            Array.Clear(velocities, 0, velocities.Length);
            Array.Clear(forces, 0, forces.Length);
            Array.Clear(appliedLoads, 0, appliedLoads.Length);
            Array.Clear(broken, 0, broken.Length);
            Array.Copy(originalLengths, restLengths, originalLengths.Length);
        }

        // Instantaneous change of linear momentum, in N*s.
        public void ApplyImpulse(int i, Vector3 impulse)
        {
            if (!Finite(impulse)) throw new ArgumentException("Impulse must be finite.");
            if (!nodes[i].Fixed) velocities[i] += impulse / nodes[i].Mass;
        }

        // Persistent world-space force in newtons, held through every substep.
        // Set to zero to unload; fixed supports do not move.
        public void SetLoad(int i, Vector3 load)
        {
            if (!Finite(load)) throw new ArgumentException("Load must be finite.");
            appliedLoads[i] = load;
        }

        public void Step(float seconds, int substeps, Vector3 gravity)
        {
            if (!Finite(seconds) || seconds <= 0f || substeps < 1 || substeps > 1024 || !Finite(gravity))
                throw new ArgumentException("Invalid step.");
            float h = seconds / substeps;
            // Conservative explicit-integration guard, not a proof of nonlinear stability.
            if (h * Mathf.Sqrt(maxFrequencySquared) > .25f || h * maxDampingRate > .25f)
                throw new ArgumentException("Substep too large for configured stiffness/damping.");
            for (int s = 0; s < substeps; s++) Integrate(h, gravity);
        }

        private void Integrate(float h, Vector3 gravity)
        {
            for (int i = 0; i < nodes.Length; i++) forces[i] = nodes[i].Mass * gravity + appliedLoads[i];
            for (int i = 0; i < beams.Length; i++)
            {
                if (broken[i]) continue;
                var b = beams[i];
                Vector3 delta = positions[b.B] - positions[b.A];
                float length = delta.magnitude;
                Vector3 axis = length > 1e-7f ? delta / length : initialDirections[i];
                float totalStrain = (length - originalLengths[i]) / originalLengths[i];
                if (Mathf.Abs(totalStrain) >= b.BreakStrain)
                { broken[i] = true; continue; }

                float elasticStrain = (length - restLengths[i]) / originalLengths[i];
                float excess = Mathf.Abs(elasticStrain) - b.YieldStrain;
                if (excess > 0f && b.PlasticRate > 0f)
                {
                    // Relax only excess elastic strain; permanent rest-length change is bounded.
                    float blend = 1f - Mathf.Exp(-b.PlasticRate * h);
                    float change = Mathf.Sign(elasticStrain) * excess * originalLengths[i] * blend;
                    float limit = b.MaxPlasticStrain * originalLengths[i];
                    restLengths[i] = Mathf.Clamp(restLengths[i] + change, originalLengths[i] - limit,
                        originalLengths[i] + limit);
                }
                float relativeSpeed = Vector3.Dot(velocities[b.B] - velocities[b.A], axis);
                Vector3 force = axis * (b.Stiffness * (length - restLengths[i]) + b.Damping * relativeSpeed);
                forces[b.A] += force; forces[b.B] -= force;
            }
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].Fixed) continue;
                velocities[i] += forces[i] * (h / nodes[i].Mass);
                positions[i] += velocities[i] * h;
                if (!Finite(positions[i]) || !Finite(velocities[i]))
                    throw new InvalidOperationException("Non-finite integration state; reset required.");
            }
        }

        public Vector3 Momentum()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < nodes.Length; i++) sum += nodes[i].Mass * velocities[i];
            return sum;
        }

        // Mechanical kinetic + elastic spring energy only; excludes gravity potential
        // and heat, plastic work and energy released at fracture.
        public double MechanicalEnergy()
        {
            double sum = 0;
            for (int i = 0; i < nodes.Length; i++) sum += .5 * nodes[i].Mass * velocities[i].sqrMagnitude;
            for (int i = 0; i < beams.Length; i++)
            {
                if (broken[i]) continue;
                var b = beams[i];
                double extension = Vector3.Distance(positions[b.A], positions[b.B]) - restLengths[i];
                sum += .5 * b.Stiffness * extension * extension;
            }
            return sum;
        }

        private static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        private static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    }
}
