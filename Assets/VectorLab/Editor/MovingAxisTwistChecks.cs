using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class MovingAxisTwistChecks
    {
        private const float Step = 1f / 120f;

        internal static void Run()
        {
            var points = new[] { new Vector3(.1f,.2f,.3f), new Vector3(.3f,.4f,1.4f),
                new Vector3(.7f,.1f,.5f), new Vector3(.4f,.9f,1.5f) };
            var original = Evaluate(points);
            var forces = Forces(original);
            Vector3 net = Vector3.zero, torque = Vector3.zero;
            float maxGradientError = 0f;
            for (int i = 0; i < 4; i++)
            {
                net += forces[i]; torque += Vector3.Cross(points[i], forces[i]);
                for (int axis = 0; axis < 3; axis++)
                {
                    var plus = (Vector3[])points.Clone();
                    var minus = (Vector3[])points.Clone();
                    Vector3 offset = Vector3.zero; offset[axis] = .001f;
                    plus[i] += offset; minus[i] -= offset;
                    double derivative = (Evaluate(plus).Energy - Evaluate(minus).Energy) / .002;
                    maxGradientError = Mathf.Max(maxGradientError, (float)Math.Abs(derivative + forces[i][axis]));
                }
            }
            Require(net.magnitude < .001f && torque.magnitude < .001f, "Twist force/torque balance failed.");
            Require(maxGradientError < .04f, "Twist gradient mismatch.");
            Quaternion rotation = Quaternion.Euler(32f, -61f, 19f);
            var moved = Array.ConvertAll(points, p => rotation * p + new Vector3(2, -3, 1));
            var transformed = Evaluate(moved);
            Require(Math.Abs(original.Energy - transformed.Energy) < .001 &&
                Mathf.Abs(original.Angle - transformed.Angle) < .0001f, "Rigid motion changed twist.");
            var transformedForces = Forces(transformed);
            for (int i = 0; i < 4; i++)
                Require((transformedForces[i] - rotation * forces[i]).magnitude < .001f, "Twist force is not objective.");

            var plain = Chain(true, false);
            var stiff = Chain(true, true);
            float plainPeak = Peak(plain), stiffPeak = Peak(stiff);
            Require(plainPeak > .9f && stiffPeak > .08f && stiffPeak < .15f, "Twist stiffness response failed.");
            var free = Chain(false, true);
            free.ApplyImpulse(3, Vector3.up);
            Vector3 p0 = free.Momentum(), l0 = free.AngularMomentum(Vector3.zero);
            double e0 = free.MechanicalEnergy(), peakError = 0;
            for (int i = 0; i < 120; i++)
            {
                free.Step(Step, 32, Vector3.zero);
                Require((free.Momentum() - p0).magnitude < .01f &&
                    (free.AngularMomentum(Vector3.zero) - l0).magnitude < .01f, "Free twist momentum drift.");
                peakError = Math.Max(peakError, Math.Abs(free.MechanicalEnergy() / e0 - 1));
            }
            Require(peakError < .02, "Free twist energy drift.");
            var broken = Chain(true, true, .08f);
            broken.ApplyImpulse(3, Vector3.right * 20f);
            for (int i = 0; i < 120 && broken.TwistActive(0); i++) broken.Step(Step, 32, Vector3.zero);
            Require(broken.IsBroken(2) && !broken.TwistActive(0) && broken.TwistEnergy() == 0, "Twist survived spoke fracture.");
            broken.Reset();
            Require(broken.TwistActive(0) && broken.TwistEnergy() < 1e-8, "Twist reset failed.");
            Debug.Log($"VECTOR LAB MOVING TWIST PASS | free {plainPeak:F5} rad | stiff {stiffPeak:F5} rad | energy error {peakError:P3}");
        }

        private static MovingAxisTwist.Result Evaluate(Vector3[] p) =>
            MovingAxisTwist.Evaluate(p[0], p[1], p[2], p[3], 40, .1f);
        private static Vector3[] Forces(MovingAxisTwist.Result r) =>
            new[] { r.ForceA, r.ForceB, r.ForceC, r.ForceD };

        private static NodeBeamSolver Chain(bool anchored, bool twist, float fracture = .9f)
        {
            var nodes = new[] { new NodeBeamSolver.NodeSpec(Vector3.zero, 2, anchored),
                new NodeBeamSolver.NodeSpec(Vector3.forward, 2, anchored),
                new NodeBeamSolver.NodeSpec(Vector3.right * .5f, 2, anchored),
                new NodeBeamSolver.NodeSpec(Vector3.forward + Vector3.right * .5f, 2) };
            var beams = new[] { new NodeBeamSolver.BeamSpec(0,1,2000,0,.02f,fracture,0,0),
                new NodeBeamSolver.BeamSpec(0,2,2000,0,.02f,fracture,0,0),
                new NodeBeamSolver.BeamSpec(1,3,2000,0,.02f,fracture,0,0) };
            return new NodeBeamSolver(nodes, beams, null, null,
                twist ? new[] { new NodeBeamSolver.TwistSpec(0,1,2,40) } : null);
        }

        private static float Peak(NodeBeamSolver solver)
        {
            solver.ApplyImpulse(3, Vector3.up);
            float peak = 0;
            for (int i = 0; i < 120; i++)
            {
                solver.Step(Step, 32, Vector3.zero);
                float angle = Mathf.Abs(Mathf.Atan2(solver.Position(3).y, solver.Position(3).x));
                peak = Mathf.Max(peak, angle);
            }
            return peak;
        }
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
