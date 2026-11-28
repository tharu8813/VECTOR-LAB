using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class NodeBeamLoadChecks
    {
        private const float Step = 1f / 120f;
        // Degree 17, damping 35 Ns/m, mass 2 kg: bound 595/s.
        // 16 substeps exceeds the solver's .25 damping limit.
        private const int Substeps = 32;

        internal static void Run()
        {
            string dir = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(dir);
            var bend = LoadLattice(false, 1f, Path.Combine(dir, "bending.csv"));
            var twist = LoadLattice(true, 1f, Path.Combine(dir, "torsion-positive.csv"));
            var reverse = LoadLattice(true, -1f, Path.Combine(dir, "torsion-negative.csv"));
            Require(bend.LoadedDeflection > .025f && bend.LoadedDeflection < .065f &&
                Mathf.Abs(bend.UnloadedDeflection) < .008f, "Cantilever bending or recovery failed.");
            Require(twist.LoadedAngle > .7f && twist.LoadedAngle < 2f &&
                Mathf.Abs(twist.UnloadedAngle) < .15f, "Torsion or recovery failed.");
            Require(Mathf.Abs(twist.LoadedAngle + reverse.LoadedAngle) < .03f &&
                Mathf.Abs(reverse.UnloadedAngle) < .15f, "Reverse torque symmetry failed.");

            float low = Arch(.2f, Path.Combine(dir, "arch-low.csv"));
            float high = Arch(3f, Path.Combine(dir, "arch-high.csv"));
            Require(low > .025f && high < -.06f, "Shallow arch snap-through envelope failed.");

            var reset = NodeBeamLattice.Create(1, 1, 1, .5f, 2f, 2000f, 35f, true);
            reset.SetLoad(4, Vector3.up * 20f);
            reset.Reset();
            reset.Step(Step, Substeps, Vector3.zero);
            Require(reset.Velocity(4) == Vector3.zero, "Reset retained an external force.");
            Debug.Log($"VECTOR LAB LOAD PASS | bend {bend.LoadedDeflection:F5} m | twist {twist.LoadedAngle:F3} deg | " +
                $"reverse {reverse.LoadedAngle:F3} deg | arch minimum low/high {low:F5}/{high:F5} m");
        }

        private static (float LoadedDeflection, float UnloadedDeflection, float LoadedAngle, float UnloadedAngle)
            LoadLattice(bool torsion, float sign, string path)
        {
            var solver = NodeBeamLattice.Create(2, 1, 3, .5f, 2f, 2000f, 35f, true);
            float loadedDeflection = 0f, loadedAngle = 0f, unloadedDeflection = 0f, unloadedAngle = 0f;
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,load_fraction,force_y_n,moment_z_nm,tip_mean_dy_m,tip_twist_deg,mechanical_energy_j");
                for (int t = 0; t <= 960; t++)
                {
                    float scale = t < 240 ? t / 240f : t < 480 ? 1f : t < 720 ? (720 - t) / 240f : 0f;
                    float deflection = 0f;
                    for (int y = 0; y < 2; y++)
                    for (int x = 0; x < 3; x++)
                    {
                        int i = NodeBeamLattice.Index(x, y, 3, 2, 1);
                        deflection += solver.Position(i).y - y * .5f;
                        float load = torsion ? (x - 1) * 5f : 20f / 6f;
                        solver.SetLoad(i, Vector3.up * (sign * scale * load));
                    }
                    deflection /= 6f;
                    Vector3 line = solver.Position(NodeBeamLattice.Index(2, 0, 3, 2, 1)) -
                        solver.Position(NodeBeamLattice.Index(0, 0, 3, 2, 1));
                    float angle = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
                    float force = torsion ? 0f : 20f * sign * scale;
                    // Nominal couple about the undeformed centerline, not instantaneous deformed moment.
                    float moment = torsion ? 10f * sign * scale : 0f;
                    csv.WriteLine(FormattableString.Invariant($"{t * Step:R},{scale:R},{force:R},{moment:R},{deflection:R},{angle:R},{solver.MechanicalEnergy():R}"));
                    if (t == 480) { loadedDeflection = deflection; loadedAngle = angle; }
                    if (t == 960) { unloadedDeflection = deflection; unloadedAngle = angle; break; }
                    solver.Step(Step, Substeps, Vector3.zero);
                }
            }
            for (int i = 0; i < solver.BeamCount; i++)
                Require(!solver.IsBroken(i) && solver.RestLength(i) == solver.OriginalLength(i), "Elastic load fixture damaged.");
            return (loadedDeflection, unloadedDeflection, loadedAngle, unloadedAngle);
        }

        // Two pin-jointed axial members: geometric snap-through, not Euler column buckling.
        private static float Arch(float load, string path)
        {
            var solver = new NodeBeamSolver(new[] {
                new NodeBeamSolver.NodeSpec(new Vector3(-.5f, 0, 0), 2f, true),
                new NodeBeamSolver.NodeSpec(new Vector3(.5f, 0, 0), 2f, true),
                new NodeBeamSolver.NodeSpec(new Vector3(0, .05f, 0), 2f)
            }, new[] {
                new NodeBeamSolver.BeamSpec(2, 0, 2000f, 40f, .3f, .9f, 0f, 0f),
                new NodeBeamSolver.BeamSpec(2, 1, 2000f, 40f, .3f, .9f, 0f, 0f)
            });
            float minimum = .05f;
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,downward_force_n,apex_height_m,mechanical_energy_j");
                csv.WriteLine(FormattableString.Invariant($"0,0,{solver.Position(2).y:R},0"));
                for (int t = 0; t < 480; t++)
                {
                    float force = load * Mathf.Min(1f, t / 120f);
                    solver.SetLoad(2, Vector3.down * force);
                    solver.Step(Step, Substeps, Vector3.zero);
                    minimum = Mathf.Min(minimum, solver.Position(2).y);
                    csv.WriteLine(FormattableString.Invariant($"{(t + 1) * Step:R},{force:R},{solver.Position(2).y:R},{solver.MechanicalEnergy():R}"));
                }
            }
            Require(!solver.IsBroken(0) && !solver.IsBroken(1), "Snap-through must not require fracture.");
            return minimum;
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
