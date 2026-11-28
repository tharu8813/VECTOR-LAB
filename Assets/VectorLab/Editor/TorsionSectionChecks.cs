using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class TorsionSectionChecks
    {
        private const double Step = 1.0 / 120.0;
        private const int Substeps = 64;

        internal static void Run()
        {
            var tube = new CircularSection(.02, .018, 210e9, .3, 7850);
            var solid = new CircularSection(.02, 0, 210e9, .3, 7850);
            Near(tube.Area, Math.PI * (.02 * .02 - .018 * .018), 1e-14, "Annulus area");
            Near(tube.PolarMoment, Math.PI / 2 * (Math.Pow(.02, 4) - Math.Pow(.018, 4)), 1e-17, "Annulus J");
            Near(solid.SecondMoment, Math.PI / 4 * Math.Pow(.02, 4), 1e-17, "Solid I");
            Near(tube.Mass(.5), tube.Area * .5 * 7850, 1e-10, "Mass");
            Near(tube.SpinInertia(.5), tube.PolarMoment * .5 * 7850, 1e-12, "Spin inertia");
            double k = tube.TorsionStiffness(.5);
            Require(k < solid.TorsionStiffness(.5), "Hollow section must be less stiff at fixed outer radius.");
            Near(tube.TorsionStiffness(1), k / 2, 1e-8, "Length scaling");
            Near(tube.AxialStiffness(.5), 210e9 * tube.Area / .5, 1e-5, "EA/L");
            Near(tube.BendStiffness(.5), 210e9 * tube.SecondMoment / .5, 1e-8, "EI/L");

            double expected = 40 / k;
            foreach (double sign in new[] { -1.0, 1.0 })
            {
                var anchored = Chain(k, 2, true);
                anchored.SetTorque(2, 20 * sign);
                for (int i = 0; i < 480; i++) anchored.Step(Step, Substeps);
                Near(anchored.Angle(2), sign * expected, 1e-6, "Series shaft analytic angle");
                Near(anchored.Angle(0), 0, 0, "Fixed station");
                Near(anchored.SegmentTorque(0), sign * 20, .01, "Torque transmission");
                Near(anchored.SegmentTorque(1), sign * 20, .01, "Torque transmission");
                anchored.Reset();
                anchored.Step(Step, Substeps);
                Near(anchored.MechanicalEnergy(), 0, 0, "Reset including external torque");
            }

            var free = Chain(k, 0, false);
            free.ApplyAngularImpulse(2, .1);
            double initial = free.MechanicalEnergy(), peak = 0;
            for (int i = 0; i < 120; i++)
            {
                free.Step(Step, Substeps);
                Near(free.AngularMomentum(), .1, 1e-9, "Free angular momentum");
                peak = Math.Max(peak, Math.Abs(free.MechanicalEnergy() - initial) / initial);
            }
            Require(peak < .05, "Torsion energy drift exceeded 5 percent.");

            var damped = Chain(k, 2, false);
            damped.ApplyAngularImpulse(2, .1);
            for (int i = 0; i < 480; i++) damped.Step(Step, Substeps);
            Near(damped.AngularMomentum(), .1, 1e-9, "Damped angular momentum");
            Near(damped.MechanicalEnergy(), .1 * .1 / (2 * .15), 1e-7, "Rigid spin energy");

            bool rejected = false;
            try { free.Step(1, 1); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Unsafe torsion timestep accepted.");
            rejected = false;
            try { new CircularSection(.02, .02, 210e9, .3, 7850); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Zero-wall section accepted.");
            Debug.Log($"VECTOR LAB TORSION PASS | GJ/L {k:F3} N*m/rad | analytic twist {expected:F8} rad | energy error {peak:P3}");
        }

        private static FixedAxisTorsion Chain(double k, double damping, bool anchor) =>
            new FixedAxisTorsion(new[] { .05, .05, .05 }, new[] { anchor, false, false },
                new[] { k, k }, new[] { damping, damping });

        private static void Near(double actual, double expected, double tolerance, string message)
        { Require(Math.Abs(actual - expected) <= tolerance, $"{message}: {actual:R} vs {expected:R}"); }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
