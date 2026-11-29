using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class NodeBeamLatticeChecks
    {
        private const float Step = 1f / 120f;
        private const int Steps = 120;
        private static readonly Vector3 Impulse = new Vector3(4f, 1f, -2f);
        private static readonly int Target = NodeBeamLattice.Index(2, 1, 3, 2, 1);

        private static NodeBeamSolver Fixture(bool anchor, float damping)
            => NodeBeamLattice.Create(2, 1, 3, .5f, 2f, 2000f, damping, anchor);

        internal static void Run()
        {
            var free = Fixture(false, 0f);
            Require(free.NodeCount == 24 && free.BeamCount == 128, "Lattice topology mismatch.");
            free.ApplyImpulse(Target, Impulse);
            double initial = free.MechanicalEnergy(), peakError = 0;
            for (int i = 0; i < Steps; i++)
            {
                free.Step(Step, 16, Vector3.zero);
                Require((free.Momentum() - Impulse).magnitude < .01f, "Free lattice lost momentum.");
                peakError = Math.Max(peakError, Math.Abs(free.MechanicalEnergy() - initial) / initial);
            }
            Require(peakError < .04, "Lattice elastic energy drift exceeded 4 percent.");
            for (int i = 0; i < free.BeamCount; i++)
                Require(!free.IsBroken(i) && free.RestLength(i) == free.OriginalLength(i), "Elastic fixture yielded or fractured.");

            string directory = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(directory);
            // Maximum degree is 17, so the damping bound is 306/s.
            // 8 substeps violates h*rate <= .25; retain the guard.
            bool rejected=false;
            try { Fixture(true,18f).Step(Step,8,Vector3.zero); }
            catch(ArgumentException) { rejected=true; }
            Require(rejected,"Unsafe lattice damping timestep accepted.");
            var coarse = Anchored(16, Path.Combine(directory, "lattice-16.csv"));
            var medium = Anchored(32, Path.Combine(directory, "lattice-32.csv"));
            var fine = Anchored(64, Path.Combine(directory, "lattice-64.csv"));
            float coarseError = RmsDistance(coarse, medium);
            float fineError = RmsDistance(medium, fine);
            Require(coarseError < .002f && fineError <= coarseError * 1.1f + .00001f,
                "Lattice substep convergence failed.");

            fine.Reset();
            for (int i = 0; i < fine.NodeCount; i++)
            {
                int x = i % 3, y = (i / 3) % 2, z = i / 6;
                Require(fine.Position(i) == new Vector3(x, y, z) * .5f &&
                    fine.Velocity(i) == Vector3.zero, "Lattice reset failed.");
            }
            Debug.Log($"VECTOR LAB LATTICE PASS | 24 nodes / 128 beams | free energy error {peakError:P3} | " +
                $"RMS 16/32 {coarseError:E3} m | 32/64 {fineError:E3} m");
        }

        private static NodeBeamSolver Anchored(int substeps, string path)
        {
            var solver = Fixture(true, 18f);
            Vector3 start = solver.Position(Target);
            solver.ApplyImpulse(Target, Impulse);
            double initial = solver.MechanicalEnergy();
            float peakDisplacement = 0f;
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,substeps,tip_dx_m,tip_dy_m,tip_dz_m,mechanical_energy_j");
                for (int i = 0; i <= Steps; i++)
                {
                    if (i > 0) solver.Step(Step, substeps, Vector3.zero);
                    Vector3 d = solver.Position(Target) - start;
                    peakDisplacement = Mathf.Max(peakDisplacement, d.magnitude);
                    csv.WriteLine(FormattableString.Invariant($"{i * Step:R},{substeps},{d.x:R},{d.y:R},{d.z:R},{solver.MechanicalEnergy():R}"));
                    for (int j = 0; j < 6; j++)
                        Require(solver.Position(j) == new Vector3(j % 3, j / 3, 0) * .5f, "Rear anchor moved.");
                }
            }
            Require(peakDisplacement > .02f && peakDisplacement < .1f, "Unexpected impulse response.");
            Require(solver.MechanicalEnergy() < initial * .2, "Anchored damping failed.");
            for (int i = 0; i < solver.BeamCount; i++)
                Require(!solver.IsBroken(i) && solver.RestLength(i) == solver.OriginalLength(i), "Elastic lattice yielded or fractured.");
            return solver;
        }

        private static float RmsDistance(NodeBeamSolver a, NodeBeamSolver b)
        {
            double sum = 0;
            for (int i = 0; i < a.NodeCount; i++) sum += (a.Position(i) - b.Position(i)).sqrMagnitude;
            return (float)Math.Sqrt(sum / a.NodeCount);
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
