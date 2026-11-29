using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class CombinedContactChecks
    {
        private const float Step = 1f / 120f;
        private const int Substeps = 8;

        internal static void Run()
        {
            string dir = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(dir);
            var coarse = Stack(2, Path.Combine(dir, "contact-stack-2.csv"));
            var fine = Stack(16, Path.Combine(dir, "contact-stack-16.csv"));
            Require(fine.Peak < 2e-6 && fine.Peak < coarse.Peak,
                "Shared contact refinement did not reduce stack overlap.");
            Require(fine.Speed < .0001 && fine.Speed < coarse.Speed,
                "Shared contact refinement did not reduce residual stack velocity.");
            var wall = Wall(16, Path.Combine(dir, "contact-wall.csv"));
            Require(wall.ContactImpulseCount > 0 && wall.SelfContactImpulseCount > 0,
                "Wall fixture did not exercise both contact types.");
            Near(wall.ExternalContactImpulse.x, 6, .002, "Wall impulse");
            Near(wall.TotalContactKineticLoss, 9, .002, "Wall energy loss");
            Near(wall.MechanicalEnergy(), 0, .001, "Wall residual kinetic energy");
            wall.Reset();
            Require(wall.ContactImpulseCount == 0 && wall.SelfContactImpulseCount == 0 &&
                wall.TotalContactKineticLoss == 0 && wall.ExternalContactImpulse == Vector3.zero,
                "Combined contact reset failed.");

            // Direct regression of the inelastic stabilization option.
            var bounce = new StaticPlaneContact(Vector3.up, 0, 1);
            var first = bounce.Resolve(Vector3.zero, Vector3.down * 3, 2, 0);
            var repeat = bounce.Resolve(Vector3.zero, Vector3.down * 3, 2, 0, false);
            Require(first.Velocity.y == 3 && repeat.Velocity.y == 0 && repeat.KineticLoss == 9,
                "Stabilization repeated restitution.");
            var pair = SpherePairContact.Resolve(Vector3.zero, Vector3.right*.4f, Vector3.right,
                Vector3.left, .2f,.2f,2,2,false,false,new SelfContactSettings(1),false);
            Require(pair.VelocityA == Vector3.zero && pair.VelocityB == Vector3.zero &&
                Math.Abs(pair.KineticLoss - 2) < 1e-6, "Pair stabilization repeated restitution.");
            Debug.Log($"VECTOR LAB COMBINED CONTACT PASS | stack residual {fine.Peak:E3} m | wall impulse and energy balance");
        }

        private static NodeBeamSolver Fixture(Vector3 normal, float second, int iterations) =>
            new NodeBeamSolver(new[] {
                new NodeBeamSolver.NodeSpec(normal*.2f,2,false,.2f),
                new NodeBeamSolver.NodeSpec(normal*second,2,false,.2f)
            }, Array.Empty<NodeBeamSolver.BeamSpec>(),
                contactPlanes: new[] { new StaticPlaneContact(normal,0,0) },
                selfContactSettings: new SelfContactSettings(0, iterations: iterations));

        private static (double Peak, double Speed) Stack(int iterations, string path)
        {
            var solver = Fixture(Vector3.up,.6f,iterations);
            double peak = 0;
            using (var csv = new StreamWriter(path))
            {
                Header(csv);
                for (int i = 1; i <= 120; i++)
                {
                    solver.Step(Step,Substeps,Vector3.down*9.81f);
                    double time = i * (double)Step;
                    peak = Math.Max(peak,solver.MaximumContactPenetration());
                    Near(solver.Momentum().y, solver.ExternalContactImpulse.y - 4*9.81*time,
                        .01, "Stack momentum balance");
                    Require(solver.Position(0).y >= .2f-1e-6f, "Stack crossed plane.");
                    Sample(csv,solver,time,Vector3.up);
                }
            }
            Near(solver.ExternalContactImpulse.y, 39.24, .02, "Stack support impulse");
            return (peak, solver.Velocity(1).magnitude);
        }

        private static NodeBeamSolver Wall(int iterations, string path)
        {
            var solver = Fixture(Vector3.right,.65f,iterations);
            solver.ApplyImpulse(1,Vector3.left*6);
            using (var csv = new StreamWriter(path))
            {
                Header(csv);
                for (int i = 1; i <= 120; i++)
                {
                    solver.Step(Step,Substeps,Vector3.zero);
                    Near(solver.Momentum().x, -6 + solver.ExternalContactImpulse.x,.002,"Wall momentum balance");
                    Near(solver.MechanicalEnergy()+solver.TotalContactKineticLoss,9,.002,"Wall energy balance");
                    Require(solver.Position(0).x >= .2f-1e-6f &&
                        solver.MaximumContactPenetration() < 2e-6f,"Wall overlap residual");
                    Sample(csv,solver,i*(double)Step,Vector3.right);
                }
            }
            return solver;
        }

        private static void Header(StreamWriter csv) =>
            csv.WriteLine("time_s,front_m,rear_m,front_speed_m_s,rear_speed_m_s,penetration_m,external_impulse_ns,plane_loss_j,self_loss_j");
        private static void Sample(StreamWriter csv, NodeBeamSolver s,double t,Vector3 axis) =>
            csv.WriteLine(FormattableString.Invariant($"{t:R},{Vector3.Dot(s.Position(0),axis):R},{Vector3.Dot(s.Position(1),axis):R},{Vector3.Dot(s.Velocity(0),axis):R},{Vector3.Dot(s.Velocity(1),axis):R},{s.MaximumContactPenetration():R},{Vector3.Dot(s.ExternalContactImpulse,axis):R},{s.ContactKineticLoss:R},{s.SelfContactKineticLoss:R}"));
        private static void Near(double a,double b,double tolerance,string message)
        { Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}"); }
        private static void Require(bool ok,string message)
        { if (!ok) throw new InvalidOperationException(message); }
    }
}
