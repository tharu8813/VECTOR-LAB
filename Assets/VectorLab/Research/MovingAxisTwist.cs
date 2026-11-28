using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Four-point geometric twist potential. The two spokes are projected onto
    // the plane normal to the current spine, not a fixed world axis.
    public static class MovingAxisTwist
    {
        public readonly struct Result
        {
            public readonly float Angle;
            public readonly double Energy;
            public readonly Vector3 ForceA, ForceB, ForceC, ForceD;
            public Result(float angle, double energy, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            { Angle = angle; Energy = energy; ForceA = a; ForceB = b; ForceC = c; ForceD = d; }
        }

        public static Result Evaluate(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            float stiffness, float minimumLength)
        {
            if (!Finite(stiffness) || stiffness <= 0f || !Finite(minimumLength) || minimumLength <= 0f)
                throw new ArgumentException("Invalid twist properties.");
            Vector3 spine = b - a, r = c - a, s = d - b;
            float length = spine.magnitude;
            if (!Finite(length) || length < minimumLength)
                throw new InvalidOperationException("Twist spine collapsed.");
            Vector3 e = spine / length;
            float er = Vector3.Dot(e, r), es = Vector3.Dot(e, s);
            Vector3 p = r - er * e, q = s - es * e;
            float lp = p.magnitude, lq = q.magnitude;
            if (!Finite(lp) || !Finite(lq) || lp < minimumLength || lq < minimumLength ||
                Mathf.Abs(er) > lp || Mathf.Abs(es) > lq)
                throw new InvalidOperationException("Twist spoke left projection envelope.");
            Vector3 u = p / lp, v = q / lq;
            float cosine = Mathf.Clamp(Vector3.Dot(u, v), -1f, 1f);
            float angle = Mathf.Atan2(Vector3.Dot(e, Vector3.Cross(u, v)), cosine);
            double energy = .5 * stiffness * (u - v).sqrMagnitude;

            // Analytic gradient of U=k(1-u dot v), including the derivative
            // of the moving spine axis. Omitting that derivative breaks torque balance.
            Vector3 gp = -stiffness / lp * (v - cosine * u);
            Vector3 gq = -stiffness / lq * (u - cosine * v);
            Vector3 gr = Project(gp, e), gs = Project(gq, e);
            Vector3 de = -er * gp - r * Vector3.Dot(e, gp) - es * gq - s * Vector3.Dot(e, gq);
            Vector3 ge = Project(de, e) / length;
            return new Result(angle, energy, gr + ge, gs - ge, -gr, -gs);
        }

        private static Vector3 Project(Vector3 v, Vector3 unit) => v - Vector3.Dot(v, unit) * unit;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
