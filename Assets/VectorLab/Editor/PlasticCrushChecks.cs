using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PlasticCrushChecks
    {
        private static PlasticCrushElement Element() =>
            new PlasticCrushElement(1e6, 10000, 20000, .15, 300000, .35);

        internal static void Run()
        {
            var element = Element();
            element.SetCompression(.005);
            Near(element.Force, 5000, 1e-8, "Elastic response");
            Near(element.PermanentCompression, 0, 0, "Elastic regime");
            element.SetCompression(.112);
            Near(element.PermanentCompression, .1, 1e-12, "Plastic return");
            Near(element.Force, 12000, 1e-7, "Hardening response");
            Near(element.AbsorbedWork, 1100, 1e-7, "Absorbed work");
            Near(element.ElasticEnergy, 72, 1e-7, "Recoverable energy");
            element.SetCompression(.1);
            Near(element.Force, 0, 1e-7, "Unloaded force");
            element.SetCompression(.05);
            Near(element.Force, 0, 0, "No tensile force");
            element.SetCompression(.112);
            Near(element.AbsorbedWork, 1100, 1e-7, "Reload does not double-count work");
            element.SetCompression(.229);
            Near(element.PermanentCompression, .2, 1e-12, "Densification return");
            Near(element.Force, 29000, 1e-7, "Densification response");
            Near(element.AbsorbedWork, 2775, 1e-7, "Densification work");
            Near(element.ElasticEnergy, 420.5, 1e-7, "Densification stored energy");

            // Independent trapezoidal integration of measured force-displacement.
            element.Reset();
            double integrated = 0, previousX = 0, previousF = 0;
            for (int i = 1; i <= 25000; i++)
            {
                double x = i * .00001;
                element.SetCompression(x);
                integrated += .5 * (previousF + element.Force) * (x - previousX);
                previousX = x; previousF = element.Force;
            }
            Near(integrated, element.AbsorbedWork + element.ElasticEnergy, .001, "Loading work balance");
            double absorbed = element.AbsorbedWork, unloadedTo = element.PermanentCompression;
            for (int i = 1; i <= 10000; i++)
            {
                double x = .25 + (unloadedTo - .25) * i / 10000;
                element.SetCompression(x);
                integrated += .5 * (previousF + element.Force) * (x - previousX);
                previousX = x; previousF = element.Force;
            }
            Near(integrated, absorbed, .001, "Unloading work balance");
            Near(element.AbsorbedWork, absorbed, 1e-8, "Irreversibility");
            bool rejected = false;
            try { element.SetCompression(.36); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Require(rejected && element.PermanentCompression == unloadedTo, "Stroke rejection must preserve state.");
            element.Reset();
            Require(element.AbsorbedWork == 0 && element.ElasticEnergy == 0 && element.PermanentCompression == 0,
                "Crush reset failed.");

            string dir = "Logs/NodeBeamChecks";
            Directory.CreateDirectory(dir);
            var low = Impact(5, Path.Combine(dir, "crush-impact-5.csv"));
            var high = Impact(8, Path.Combine(dir, "crush-impact-8.csv"));
            Require(high.Permanent > low.Permanent && high.Absorbed > low.Absorbed &&
                low.Permanent < .15 && high.Permanent > .15, "Impact did not exercise both crush regimes.");
            Debug.Log($"VECTOR LAB CRUSH PASS | 5 m/s absorbed {low.Absorbed:F2} J | 8 m/s absorbed {high.Absorbed:F2} J");
        }

        // One-dimensional mass hitting a fixed crush element; not a car or
        // a PhysX contact. Stop on separation; semi-implicit time integration.
        private static (double Permanent, double Absorbed) Impact(double launch, string path)
        {
            const double dt = 1.0 / (120 * 64), mass = 100;
            var e = Element();
            double x = 0, v = launch, initial = .5 * mass * v * v, peakError = 0;
            using (var csv = new StreamWriter(path))
            {
                csv.WriteLine("time_s,compression_m,velocity_m_s,force_n,permanent_m,absorbed_j,elastic_j,kinetic_j,balance_error_j");
                csv.WriteLine(FormattableString.Invariant($"0,0,{v:R},0,0,0,0,{initial:R},0"));
                for (int i = 1; i <= 3 * 120 * 64; i++)
                {
                    v -= dt * e.Force / mass;
                    x += dt * v;
                    e.SetCompression(Math.Max(0, x));
                    double kinetic = .5 * mass * v * v;
                    double error = kinetic + e.ElasticEnergy + e.AbsorbedWork - initial;
                    peakError = Math.Max(peakError, Math.Abs(error));
                    csv.WriteLine(FormattableString.Invariant($"{i * dt:R},{e.Compression:R},{v:R},{e.Force:R},{e.PermanentCompression:R},{e.AbsorbedWork:R},{e.ElasticEnergy:R},{kinetic:R},{error:R}"));
                    if (v < 0 && e.Force == 0)
                    {
                        Require(peakError / initial < .005 && Math.Abs(error) / initial < .001,
                            "Impact energy balance outside tolerance.");
                        Require(e.AbsorbedWork > 0 && e.AbsorbedWork < initial, "Invalid absorbed work.");
                        return (e.PermanentCompression, e.AbsorbedWork);
                    }
                }
            }
            throw new InvalidOperationException("Impact did not separate within test window.");
        }

        private static void Near(double actual, double expected, double tolerance, string message)
        { Require(Math.Abs(actual - expected) <= tolerance, $"{message}: {actual:R} vs {expected:R}"); }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
