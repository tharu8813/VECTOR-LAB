using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class CrushFrameChecks
    {
        private const float Step = 1f / 120f;
        private const int Substeps = 64;

        internal static void Run()
        {
            string directory = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(directory);
            var symmetric = RunFrame(false, false, Path.Combine(directory, "frame-symmetric.csv"));
            var offset = RunFrame(true, false, Path.Combine(directory, "frame-asymmetric.csv"));
            var free = RunFrame(true, true, Path.Combine(directory, "frame-free.csv"));
            Require(Math.Abs(symmetric.CrushPermanentCompression(0) - .1063433) < .001,
                "Symmetric 3D frame differs from the equivalent 1D fixture.");
            for (int i = 1; i < 4; i++)
                Require(Math.Abs(symmetric.CrushPermanentCompression(i) - symmetric.CrushPermanentCompression(0)) < .0001,
                    "Symmetric frame lost symmetry.");
            Require(offset.CrushPermanentCompression(0) > offset.CrushPermanentCompression(1) + .05 &&
                offset.CrushPermanentCompression(2) > offset.CrushPermanentCompression(3) + .05,
                "Asymmetric impulse did not localize permanent shortening.");
            Require(free.CrushPermanentCompression(0) > free.CrushPermanentCompression(1) + .03,
                "Free frame failed asymmetric load response.");
            double work = offset.CrushAbsorbedWork();
            free.Reset();
            Require(free.CrushAbsorbedWork() == 0 && free.MechanicalEnergy() < 1e-6 &&
                free.CrushPermanentCompression(0) == 0 && free.CrushForce(0) == 0, "Frame reset failed.");
            bool rejected = false;
            try { Frame(false, true); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Overlapping axial/crush link accepted.");
            Debug.Log($"VECTOR LAB FRAME PASS | symmetric absorbed {symmetric.CrushAbsorbedWork():F2} J | asymmetric absorbed {work:F2} J");
        }

        private static NodeBeamSolver RunFrame(bool asymmetric, bool free, string path)
        {
            var solver = Frame(free);
            for (int i = 0; i < 4; i++)
            {
                if (free) solver.ApplyImpulse(i, Vector3.forward * 50f);
                float speed = asymmetric ? (i % 2 == 0 ? 6f : 4f) : 5f;
                solver.ApplyImpulse(i + 4, Vector3.back * (25f * speed));
            }
            double initial = solver.MechanicalEnergy(), peakError = 0, priorWork = 0;
            Vector3 momentum = solver.Momentum(), angular = solver.AngularMomentum(Vector3.zero);
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,rail0_permanent_m,rail1_permanent_m,rail2_permanent_m,rail3_permanent_m,mechanical_j,absorbed_j,error_j");
                for (int i = 0; i <= 24; i++)
                {
                    double work = solver.CrushAbsorbedWork(), mechanical = solver.MechanicalEnergy();
                    double error = mechanical + work - initial;
                    peakError = Math.Max(peakError, Math.Abs(error) / initial);
                    Require(work >= priorWork && work < initial, "Invalid accumulated crush work.");
                    priorWork = work;
                    csv.WriteLine(FormattableString.Invariant($"{i * Step:R},{solver.CrushPermanentCompression(0):R},{solver.CrushPermanentCompression(1):R},{solver.CrushPermanentCompression(2):R},{solver.CrushPermanentCompression(3):R},{mechanical:R},{work:R},{error:R}"));
                    if (free)
                    {
                        Require((solver.Momentum() - momentum).magnitude < .1f, "Free frame momentum drift.");
                        Require((solver.AngularMomentum(Vector3.zero) - angular).magnitude < .1f, "Free frame angular momentum drift.");
                    }
                    else
                    {
                        for (int j = 0; j < 4; j++)
                            Require(solver.Position(j) == new Vector3((j % 2) * .5f, (j / 2) * .5f, 0), "Anchor moved.");
                    }
                    for (int j = 0; j < solver.BeamCount; j++)
                        Require(!solver.IsBroken(j) && solver.RestLength(j) == solver.OriginalLength(j), "Elastic brace damaged.");
                    if (i < 24) solver.Step(Step, Substeps, Vector3.zero);
                }
            }
            Require(peakError < .01, "Frame energy balance exceeded one percent.");
            Require(solver.CrushAbsorbedWork() > initial * .6, "Insufficient synthetic crush response.");
            return solver;
        }

        private static NodeBeamSolver Frame(bool free, bool duplicate = false)
        {
            var nodes = new NodeBeamSolver.NodeSpec[8];
            var beams = new List<NodeBeamSolver.BeamSpec>();
            var crush = new NodeBeamSolver.CrushSpec[4];
            for (int z = 0; z < 2; z++)
            {
                for (int i = 0; i < 4; i++)
                    nodes[z * 4 + i] = new NodeBeamSolver.NodeSpec(new Vector3((i % 2) * .5f, (i / 2) * .5f, z), 25f, !free && z == 0);
                for (int a = 0; a < 4; a++)
                for (int b = a + 1; b < 4; b++)
                    beams.Add(new NodeBeamSolver.BeamSpec(z * 4 + a, z * 4 + b, 20000f, 0f, .3f, .9f, 0f, 0f));
            }
            for (int i = 0; i < 4; i++)
                crush[i] = new NodeBeamSolver.CrushSpec(i, i + 4, 250000f, 2500f, 5000f, .15f, 75000f, .35f);
            if (duplicate) beams.Add(new NodeBeamSolver.BeamSpec(0, 4, 20000f, 0, .3f, .9f, 0, 0));
            return new NodeBeamSolver(nodes, beams.ToArray(), null, crush);
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
