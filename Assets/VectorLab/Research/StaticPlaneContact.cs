using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Immovable infinite half-space. Normal points into the permitted region.
    // Offset is signed distance from origin along the normalized normal, in m.
    // Discrete post-step projection + normal impulse, no tangential friction.
    public sealed class StaticPlaneContact
    {
        public Vector3 Normal { get; }
        public float Offset { get; }
        public float Restitution { get; }
        public float BounceThreshold { get; }

        public StaticPlaneContact(Vector3 normal, float offset, float restitution, float bounceThreshold = .2f)
        {
            float length = normal.magnitude;
            if (!Finite(length) || length < 1e-6f || !Finite(offset) ||
                !Finite(restitution) || restitution < 0f || restitution > 1f ||
                !Finite(bounceThreshold) || bounceThreshold < 0f)
                throw new ArgumentException("Invalid static contact plane.");
            Normal = normal / length;
            Offset = offset; Restitution = restitution; BounceThreshold = bounceThreshold;
        }

        public float Clearance(Vector3 position, float radius) =>
            Vector3.Dot(Normal, position) - Offset - radius;

        public readonly struct Result
        {
            public readonly Vector3 Position, Velocity, Impulse;
            public readonly double KineticLoss;
            public readonly float Correction;
            public Result(Vector3 position, Vector3 velocity, Vector3 impulse, double loss, float correction)
            { Position = position; Velocity = velocity; Impulse = impulse; KineticLoss = loss; Correction = correction; }
        }

        public Result Resolve(Vector3 position, Vector3 velocity, float mass, float radius)
        {
            float clearance = Clearance(position, radius);
            if (!Finite(clearance) || !Finite(velocity.x) || !Finite(velocity.y) || !Finite(velocity.z) ||
                !Finite(mass) || mass <= 0f || !Finite(radius) || radius < 0f)
                throw new ArgumentException("Invalid node contact state.");
            if (clearance > 0f) return new Result(position, velocity, Vector3.zero, 0, 0);
            float correction = -clearance;
            position += Normal * correction;
            float vn = Vector3.Dot(velocity, Normal);
            if (vn >= 0f) return new Result(position, velocity, Vector3.zero, 0, correction);
            float e = -vn >= BounceThreshold ? Restitution : 0f;
            Vector3 delta = -(1f + e) * vn * Normal;
            // Kinetic loss from normal impulse only, not from position correction.
            double loss = .5 * mass * vn * (double)vn * (1.0 - (double)e * e);
            return new Result(position, velocity + delta, mass * delta, loss, correction);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
