using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class ColumnBucklingChecks
    {
        private const double Step = 1.0 / 120;
        private const int Substeps = 64;

        private static PinnedColumnBuckling Column(int intervals) =>
            new PinnedColumnBuckling(new CircularSection(.02, .018, 210e9, .3, 7850), 3, intervals, 15);

        internal static void Run()
        {
            var coarse = Column(8);
            var middle = Column(16);
            var fine = Column(32);
            var finer = Column(64);
            Require(coarse.CriticalLoad < middle.CriticalLoad && middle.CriticalLoad < fine.CriticalLoad &&
                fine.CriticalLoad < finer.CriticalLoad && finer.CriticalLoad < finer.EulerLoad,
                "Discrete critical load did not converge from below.");
            Require(Math.Abs(fine.CriticalLoad / fine.EulerLoad - 1) < .001, "Euler reference error exceeded 0.1 percent.");
            string dir = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(dir);
            var below = RunCase(.8, .001, Path.Combine(dir, "column-subcritical.csv"));
            var above = RunCase(1.5, .001, Path.Combine(dir, "column-supercritical.csv"));
            var reverse = RunCase(1.5, -.001, Path.Combine(dir, "column-supercritical-reverse.csv"));
            var higher = RunCase(2, .001, Path.Combine(dir, "column-higher-shortening.csv"));
            Require(Math.Abs(below.Amplitude) < 1e-6, "Subcritical perturbation did not decay.");
            Require(above.Amplitude > .01 && Math.Abs(above.Amplitude - above.EquilibriumAmplitude) < 1e-6,
                "Postbuckling equilibrium mismatch.");
            Require(Math.Abs(reverse.Amplitude + above.Amplitude) < 1e-8, "Buckling sign symmetry failed.");
            Require(higher.Amplitude > above.Amplitude && Math.Abs(higher.AxialReaction / fine.CriticalLoad - 1) < .001 &&
                Math.Abs(above.AxialReaction / fine.CriticalLoad - 1) < .001, "Postbuckling load plateau mismatch.");

            double settledAmplitude = above.Amplitude;
            above.SetShortening(0);
            for (int i = 0; i < 960; i++) above.Step(Step, Substeps);
            Require(Math.Abs(above.Amplitude) < 1e-6, "Elastic unloading did not recover.");
            above.Reset();
            Require(above.MechanicalEnergy() == 0 && above.Shortening == 0, "Column reset failed.");
            bool rejected = false;
            try { above.Step(1, 1); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Unsafe timestep accepted.");
            Debug.Log($"VECTOR LAB COLUMN PASS | Euler {fine.EulerLoad:F3} N | discrete {fine.CriticalLoad:F3} N | " +
                $"supercritical amplitude {settledAmplitude:F6} m | higher {higher.Amplitude:F6} m");
        }

        private static PinnedColumnBuckling RunCase(double multiple, double seed, string path)
        {
            var solver = Column(32);
            solver.Reset(seed);
            solver.SetShortening(solver.CriticalShortening * multiple);
            double previousEnergy = solver.MechanicalEnergy();
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,shortening_m,amplitude_m,velocity_m_s,axial_reaction_n,mechanical_energy_j");
                for (int i = 0; i <= 960; i++)
                {
                    double energy = solver.MechanicalEnergy();
                    csv.WriteLine(FormattableString.Invariant($"{i * Step:R},{solver.Shortening:R},{solver.Amplitude:R},{solver.Velocity:R},{solver.AxialReaction:R},{energy:R}"));
                    Require(energy <= previousEnergy + .001, "Unexpected energy increase at fixed shortening.");
                    previousEnergy = energy;
                    Require(solver.TransversePosition(0) == 0 && solver.TransversePosition(solver.Intervals) == 0,
                        "Pinned endpoints moved.");
                    if (i < 960) solver.Step(Step, Substeps);
                }
            }
            Require(Math.Abs(solver.Velocity) < 1e-5, "Column did not settle.");
            return solver;
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
