using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Immovable infinite half-space. Normal points into the permitted region.
    // Offset is signed distance from origin along the normalized normal, in m.
    // Discrete post-step projection + normal impulse and optional Coulomb friction.
    public sealed class StaticPlaneContact
    {
        public Vector3 Normal { get; }
        public float Offset { get; }
        public float Restitution { get; }
        public float BounceThreshold { get; }
        public float StaticFriction { get; }
        public float KineticFriction { get; }

        public StaticPlaneContact(Vector3 normal, float offset, float restitution, float bounceThreshold = .2f,
            float staticFriction = 0f, float kineticFriction = 0f)
        {
            float length = normal.magnitude;
            if (!Finite(length) || length < 1e-6f || !Finite(offset) ||
                !Finite(restitution) || restitution < 0f || restitution > 1f ||
                !Finite(bounceThreshold) || bounceThreshold < 0f ||
                !Finite(staticFriction) || !Finite(kineticFriction) || kineticFriction < 0f ||
                staticFriction < kineticFriction)
                throw new ArgumentException("Invalid static contact plane.");
            Normal = normal / length;
            Offset = offset; Restitution = restitution; BounceThreshold = bounceThreshold;
            StaticFriction = staticFriction; KineticFriction = kineticFriction;
        }

        public float Clearance(Vector3 position, float radius) =>
            Vector3.Dot(Normal, position) - Offset - radius;

        // Same clearance and input predicate as Resolve; separated
        // contacts return the identity result without touching the ledger.
        internal bool RejectSeparated(Vector3 position,Vector3 velocity,float mass,float radius)
        {
            float clearance=Clearance(position,radius);
            return clearance>0f&&Finite(clearance)&&Finite(velocity.x)&&Finite(velocity.y)&&Finite(velocity.z)&&
                Finite(mass)&&mass>0f&&Finite(radius)&&radius>=0f;
        }

        public readonly struct Result
        {
            public readonly Vector3 Position, Velocity, Impulse;
            public readonly double KineticLoss;
            public readonly float Correction;
            public readonly Vector3 FrictionImpulse;
            public readonly double FrictionKineticLoss;
            public readonly bool Sticking;
            public Result(Vector3 position, Vector3 velocity, Vector3 impulse, double loss, float correction,
                Vector3 frictionImpulse = default, double frictionLoss = 0, bool sticking = false)
            {
                Position = position; Velocity = velocity; Impulse = impulse; KineticLoss = loss; Correction = correction;
                FrictionImpulse = frictionImpulse; FrictionKineticLoss = frictionLoss; Sticking = sticking;
            }
        }

        public Result Resolve(Vector3 position, Vector3 velocity, float mass, float radius, bool allowRestitution = true)
        {
            float clearance = Clearance(position, radius);
            if (!Finite(clearance) || !Finite(velocity.x) || !Finite(velocity.y) || !Finite(velocity.z) ||
                !Finite(mass) || mass <= 0f || !Finite(radius) || radius < 0f)
                throw new ArgumentException("Invalid node contact state.");
            return ResolveNormal(position, velocity, mass, clearance, Normal, Restitution,
                BounceThreshold, StaticFriction, KineticFriction, allowRestitution);
        }

        // Shared response for static obstacle contacts, using a unit outward normal.
        internal static Result ResolveNormal(Vector3 position, Vector3 velocity, float mass,
            float clearance, Vector3 normal, float restitution, float bounceThreshold,
            float staticFriction, float kineticFriction, bool allowRestitution)
        {
            if (clearance > 0f) return new Result(position, velocity, Vector3.zero, 0, 0);
            float correction = -clearance;
            position += normal * correction;
            float vn = Vector3.Dot(velocity, normal);
            if (vn >= 0f) return new Result(position, velocity, Vector3.zero, 0, correction);
            float e = allowRestitution && -vn >= bounceThreshold ? restitution : 0f;
            Vector3 delta = -(1f + e) * vn * normal;
            // Loss from impulses only, not from position correction.
            double loss = .5 * mass * vn * (double)vn * (1.0 - (double)e * e);
            Vector3 tangent = velocity - vn * normal;
            float speed = tangent.magnitude;
            // Coulomb impulse cone: cancel slip if inside static limit;
            // otherwise oppose slip by kinetic coefficient times normal impulse.
            double normalDelta = -(1.0 + e) * vn;
            double slipDelta = 0;
            bool sticking = false;
            if (speed > 0f && staticFriction > 0f)
            {
                sticking = speed <= staticFriction * normalDelta;
                slipDelta = sticking ? speed : Math.Min(speed, kineticFriction * normalDelta);
            }
            Vector3 frictionDelta = slipDelta == 0 ? Vector3.zero : tangent * (float)(-slipDelta / speed);
            double frictionLoss = .5 * mass * slipDelta * (2.0 * speed - slipDelta);
            return new Result(position, velocity + delta + frictionDelta, mass * (delta + frictionDelta),
                loss + frictionLoss, correction, mass * frictionDelta, frictionLoss, sticking);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
