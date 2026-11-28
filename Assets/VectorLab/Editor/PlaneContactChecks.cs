using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PlaneContactChecks
    {
        private const float Step = 1f / 120f;

        internal static void Run()
        {
            var wall = new StaticPlaneContact(Vector3.right, 0, .5f);
            var shot = Single(new Vector3(1, 0, 0), new[] { wall });
            shot.ApplyImpulse(0, new Vector3(-200, 6, 0));
            shot.Step(Step, 8, Vector3.zero);
            shot.Step(Step, 8, Vector3.zero);
            Require(shot.Position(0).x >= .1f - 1e-6f && shot.ContactImpulseCount == 1, "Fast wall contact failed.");
            Require((shot.Velocity(0) - new Vector3(50,3,0)).magnitude < .001f, "Oblique rebound mismatch.");
            Require((shot.ContactImpulse - Vector3.right * 300).magnitude < .001f, "Normal impulse mismatch.");
            Require(Math.Abs(shot.ContactKineticLoss - 7500) < .01, "Normal kinetic loss mismatch.");
            shot.Reset();
            Require(shot.ContactImpulseCount == 0 && shot.ContactKineticLoss == 0 &&
                shot.ContactCorrectionDistance == 0 && shot.ContactImpulse == Vector3.zero, "Contact reset failed.");

            var floor = new StaticPlaneContact(Vector3.up, 0, .5f);
            var resting = Single(new Vector3(0,.1f,0), new[] { floor });
            for (int i = 0; i < 120; i++) resting.Step(Step, 8, Vector3.down * 9.81f);
            Require(Mathf.Abs(resting.Position(0).y - .1f) < 1e-6f &&
                resting.Velocity(0).magnitude < 1e-5f, "Resting contact chatter or drift.");
            Require(Mathf.Abs(resting.ContactImpulse.y - 19.62f) < .005f, "Support impulse mismatch.");

            var corner = Single(new Vector3(.1f,.1f,0), new[] { wall, floor });
            corner.ApplyImpulse(0, new Vector3(-4,-6,8));
            corner.Step(Step, 8, Vector3.zero);
            Require((corner.Velocity(0) - new Vector3(1,1.5f,4)).magnitude < .001f, "Orthogonal corner contact failed.");

            string dir = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(dir);
            var coarse = BeamWall(8, Path.Combine(dir, "wall-beam-8.csv"));
            var fine = BeamWall(32, Path.Combine(dir, "wall-beam-32.csv"));
            Require(coarse.Peak > .15f && fine.Peak > .15f && Math.Abs(coarse.Peak - fine.Peak) < .005,
                "Wall impulse did not compress the connected beam.");
            Require(fine.Error < .015 && fine.Error < coarse.Error && fine.Correction < coarse.Correction,
                "Contact timestep refinement failed.");

            bool rejected = false;
            try { Single(Vector3.zero, new[] { floor }); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Initial penetration accepted.");
            rejected = false;
            try { Single(Vector3.one, new[] { floor, new StaticPlaneContact(new Vector3(1,1,0),0,0) }); }
            catch (ArgumentException) { rejected = true; }
            Require(rejected, "Unsupported nonorthogonal planes accepted.");
            Debug.Log($"VECTOR LAB PLANE PASS | beam compression {fine.Peak:F5} m | relative energy residual {fine.Error:P3}");
        }

        private static NodeBeamSolver Single(Vector3 position, StaticPlaneContact[] planes) =>
            new NodeBeamSolver(new[] { new NodeBeamSolver.NodeSpec(position, 2, false, .1f) },
                Array.Empty<NodeBeamSolver.BeamSpec>(), contactPlanes: planes);

        private static (double Peak, double Error, double Correction) BeamWall(int substeps, string path)
        {
            var solver = new NodeBeamSolver(new[] {
                new NodeBeamSolver.NodeSpec(Vector3.right * .3f, 2, false, .1f),
                new NodeBeamSolver.NodeSpec(Vector3.right * 1.3f, 2, false, .1f)
            }, new[] { new NodeBeamSolver.BeamSpec(0,1,2000,0,.3f,.9f,0,0) },
                contactPlanes: new[] { new StaticPlaneContact(Vector3.right,0,0) });
            solver.ApplyImpulse(0, Vector3.left * 10);
            solver.ApplyImpulse(1, Vector3.left * 10);
            Vector3 initialMomentum = solver.Momentum();
            double initial = solver.MechanicalEnergy(), peak = 0, error = 0;
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,front_x_m,rear_x_m,beam_compression_m,contact_impulse_x_ns,kinetic_loss_j,mechanical_j,energy_residual_j,correction_m");
                for (int i = 0; i <= 60; i++)
                {
                    double compression = solver.OriginalLength(0) - Vector3.Distance(solver.Position(0), solver.Position(1));
                    peak = Math.Max(peak, compression);
                    double residual = solver.MechanicalEnergy() + solver.ContactKineticLoss - initial;
                    error = Math.Max(error, Math.Abs(residual) / initial);
                    Require((solver.Momentum() - initialMomentum - solver.ContactImpulse).magnitude < .01f,
                        "Wall impulse did not account for momentum change.");
                    Require(solver.Position(0).x >= .1f - 1e-6f && solver.Position(1).x >= .1f - 1e-6f,
                        "Wall penetration.");
                    Require(!solver.IsBroken(0), "Elastic wall fixture fractured.");
                    csv.WriteLine(FormattableString.Invariant($"{i * Step:R},{solver.Position(0).x:R},{solver.Position(1).x:R},{compression:R},{solver.ContactImpulse.x:R},{solver.ContactKineticLoss:R},{solver.MechanicalEnergy():R},{residual:R},{solver.ContactCorrectionDistance:R}"));
                    if (i < 60) solver.Step(Step, substeps, Vector3.zero);
                }
            }
            return (peak, error, solver.ContactCorrectionDistance);
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
