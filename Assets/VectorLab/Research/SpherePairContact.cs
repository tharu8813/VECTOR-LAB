using System;
using UnityEngine;

namespace VectorLab.Research
{
    public sealed class SelfContactSettings
    {
        public float Restitution { get; }
        public float BounceThreshold { get; }
        public int Iterations { get; }
        public bool UseSpatialHash { get; }
        public SelfContactSettings(float restitution = 0f, float bounceThreshold = .2f, int iterations = 4, bool useSpatialHash = true)
        {
            if (!Finite(restitution) || restitution < 0 || restitution > 1 ||
                !Finite(bounceThreshold) || bounceThreshold < 0 || iterations < 1 || iterations > 16)
                throw new ArgumentException("Invalid self-contact settings.");
            Restitution = restitution; BounceThreshold = bounceThreshold; Iterations = iterations;
            UseSpatialHash = useSpatialHash;
        }
        private static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
    }

    // Discrete frictionless sphere-sphere contact for translational point masses.
    public static class SpherePairContact
    {
        public readonly struct Result
        {
            public readonly Vector3 PositionA, PositionB, VelocityA, VelocityB, ImpulseOnB;
            public readonly double KineticLoss;
            public readonly float Correction;
            public Result(Vector3 a, Vector3 b, Vector3 va, Vector3 vb, Vector3 impulse, double loss, float correction)
            {
                PositionA = a; PositionB = b; VelocityA = va; VelocityB = vb;
                ImpulseOnB = impulse; KineticLoss = loss; Correction = correction;
            }
        }

        public static Result Resolve(Vector3 a, Vector3 b, Vector3 va, Vector3 vb,
            float ra, float rb, float ma, float mb, bool fixedA, bool fixedB, SelfContactSettings settings, bool allowRestitution = true)
        {
            if (settings == null || !Finite(a) || !Finite(b) || !Finite(va) || !Finite(vb) ||
                !Positive(ra) || !Positive(rb) || !Positive(ma) || !Positive(mb) ||
                !Positive(ra + rb))
                throw new ArgumentException("Invalid sphere contact state.");
            Vector3 difference = b - a;
            float distance = difference.magnitude, radius = ra + rb;
            if (!Finite(distance)) throw new InvalidOperationException("Nonfinite sphere separation.");
            if (distance > radius || (fixedA && fixedB))
                return new Result(a, b, va, vb, Vector3.zero, 0, 0);
            if (distance < 1e-7f)
                throw new InvalidOperationException("Coincident contact nodes; reset required.");
            return ResolveKnownContact(a,b,va,vb,ra,rb,ma,mb,fixedA,fixedB,settings,difference/distance,allowRestitution);
        }

        // Called at the known swept time of impact, avoiding an endpoint
        // overlap test that could miss contact due to float rounding.
        internal static Result ResolveKnownContact(Vector3 a, Vector3 b, Vector3 va, Vector3 vb,
            float ra, float rb, float ma, float mb, bool fixedA, bool fixedB,
            SelfContactSettings settings, Vector3 normal, bool allowRestitution)
        {
            double wa = fixedA ? 0 : 1.0 / ma, wb = fixedB ? 0 : 1.0 / mb, w = wa + wb;
            float penetration = Mathf.Max(0, ra + rb - Vector3.Dot(b-a,normal));
            a -= normal * (float)(penetration * wa / w);
            b += normal * (float)(penetration * wb / w);
            float vn = Vector3.Dot(vb - va, normal);
            if (vn >= 0)
                return new Result(a, b, va, vb, Vector3.zero, 0, penetration);
            double e = allowRestitution && -vn >= settings.BounceThreshold ? settings.Restitution : 0;
            double j = -(1 + e) * vn / w;
            Vector3 impulse = normal * (float)j;
            va -= normal * (float)(j * wa);
            vb += normal * (float)(j * wb);
            double loss = .5 * (double)vn * vn / w * (1 - e * e);
            if (!Finite(a) || !Finite(b) || !Finite(va) || !Finite(vb) || !Finite(impulse))
                throw new InvalidOperationException("Nonfinite sphere response; reset required.");
            return new Result(a, b, va, vb, impulse, loss, penetration);
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
        private static bool Positive(float v) => Finite(v) && v > 0;
        private static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    }
}
