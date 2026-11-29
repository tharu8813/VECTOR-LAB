using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PlaneFrictionChecks
    {
        private const float Step = 1f / 120f;
        private const int Substeps = 8;
        private const float Gravity = 9.81f;

        internal static void Run()
        {
            var plane = new StaticPlaneContact(Vector3.up, 0, .5f, staticFriction: .6f, kineticFriction: .4f);
            var stuck = plane.Resolve(Vector3.zero, new Vector3(3,-4,0), 2, 0);
            Require(stuck.Sticking && (stuck.Velocity - Vector3.up * 2).magnitude < 1e-5f, "Static impulse failed.");
            Near(stuck.FrictionImpulse.x, -6, 1e-5, "Static impulse");
            Near(stuck.KineticLoss, 21, 1e-5, "Static impact energy");
            var slide = plane.Resolve(Vector3.zero, new Vector3(3,-4,4), 2, 0);
            Require(!slide.Sticking && (slide.Velocity - new Vector3(1.56f,2,2.08f)).magnitude < 1e-5f,
                "Vector kinetic impulse failed.");
            Near(slide.FrictionImpulse.magnitude, 4.8, 1e-5, "Coulomb bound");
            Near(slide.FrictionKineticLoss, 18.24, 1e-5, "Tangential energy loss");
            Near(slide.KineticLoss, 30.24, 1e-5, "Combined energy loss");
            var separating = plane.Resolve(Vector3.zero, new Vector3(3,1,0), 2, 0);
            Require(separating.Impulse == Vector3.zero && separating.FrictionKineticLoss == 0, "Friction without normal impulse.");
            bool rejected = false;
            try { new StaticPlaneContact(Vector3.up, 0, 0, staticFriction: .2f, kineticFriction: .4f); }
            catch (ArgumentException) { rejected = true; }
            Require(rejected, "Invalid friction coefficients accepted.");

            string dir = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(dir);
            var coarse = Sliding(8, Path.Combine(dir, "friction-slide-8.csv"));
            var fine = Sliding(32, Path.Combine(dir, "friction-slide-32.csv"));
            double theory = 16 / (2 * .4 * Gravity);
            Require(Math.Abs(fine - theory) < .005 && Math.Abs(fine - theory) < Math.Abs(coarse - theory),
                "Sliding distance convergence failed.");

            var gentle = Incline(20, 8);
            var gentleFine = Incline(20, 32);
            var steep = Incline(40, 8);
            Near(gentle.Velocity, 0, 1e-4, "Static incline speed");
            Near(gentleFine.Velocity, 0, 1e-4, "Refined static incline speed");
            Require(Math.Abs(gentleFine.Distance) < Math.Abs(gentle.Distance) * .4,
                "Static positional creep did not decrease with timestep.");
            double angle = 40 * Math.PI / 180;
            Near(steep.Velocity, Gravity * (Math.Sin(angle) - .4 * Math.Cos(angle)), .005, "Sliding incline speed");
            Debug.Log($"VECTOR LAB FRICTION PASS | sliding distance {fine:F5} m | 40 deg speed {steep.Velocity:F5} m/s");
        }

        private static NodeBeamSolver Node(Vector3 normal)
        {
            var plane = new StaticPlaneContact(normal, 0, 0, staticFriction: .6f, kineticFriction: .4f);
            return new NodeBeamSolver(new[] { new NodeBeamSolver.NodeSpec(normal * .1f, 2, false, .1f) },
                Array.Empty<NodeBeamSolver.BeamSpec>(), contactPlanes: new[] { plane });
        }

        private static double Sliding(int substeps, string path)
        {
            var solver = Node(Vector3.up);
            solver.ApplyImpulse(0, Vector3.right * 8);
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,distance_m,speed_m_s,friction_impulse_x_ns,friction_loss_j,normal_loss_j");
                for (int i = 0; i <= 240; i++)
                {
                    csv.WriteLine(FormattableString.Invariant($"{i * Step:R},{solver.Position(0).x:R},{solver.Velocity(0).x:R},{solver.ContactFrictionImpulse.x:R},{solver.ContactFrictionLoss:R},{solver.ContactKineticLoss - solver.ContactFrictionLoss:R}"));
                    Require(solver.Velocity(0).x >= -1e-5f, "Friction reversed slip.");
                    Near(solver.Momentum().x, 8 + solver.ContactFrictionImpulse.x, .005, "Tangential momentum balance");
                    Near(solver.MechanicalEnergy() + solver.ContactFrictionLoss, 16, .01, "Tangential energy balance");
                    if (i < 240) solver.Step(Step, substeps, Vector3.down * Gravity);
                }
            }
            Near(solver.Velocity(0).x, 0, 1e-5, "Slide did not stop");
            Near(solver.ContactFrictionLoss, 16, .01, "Sliding loss");
            double distance = solver.Position(0).x;
            solver.Reset();
            Require(solver.ContactFrictionLoss == 0 && solver.ContactFrictionImpulse == Vector3.zero, "Friction reset failed.");
            return distance;
        }

        private static (double Velocity, double Distance) Incline(float degrees, int substeps)
        {
            float angle = degrees * Mathf.Deg2Rad;
            Vector3 normal = new Vector3(-Mathf.Sin(angle), Mathf.Cos(angle), 0);
            Vector3 downhill = new Vector3(-Mathf.Cos(angle), -Mathf.Sin(angle), 0);
            var solver = Node(normal);
            Vector3 initial = solver.Position(0);
            for (int i = 0; i < 120; i++) solver.Step(Step, substeps, Vector3.down * Gravity);
            return (Vector3.Dot(solver.Velocity(0), downhill), Vector3.Dot(solver.Position(0) - initial, downhill));
        }

        private static void Near(double actual, double expected, double tolerance, string message)
        { Require(Math.Abs(actual - expected) <= tolerance, $"{message}: {actual:R} vs {expected:R}"); }
        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
