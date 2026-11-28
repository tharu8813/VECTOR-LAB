using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class NodeBeamBendChecks
    {
        private const float Step = 1f / 120f;
        private const int Substeps = 16;

        internal static void Run()
        {
            var plain = Chain(0f, true);
            var stiff = Chain(40f, true);
            float plainPeak = Peak(plain), stiffPeak = Peak(stiff);
            Require(plainPeak > .7f && stiffPeak > .15f && stiffPeak < .3f &&
                stiffPeak < plainPeak * .4f, "Bending stiffness response failed.");

            var free = Chain(40f, false);
            free.ApplyImpulse(2, Vector3.up * 2f);
            Vector3 p = free.Momentum(), angular = free.AngularMomentum(Vector3.zero);
            double initial = free.MechanicalEnergy(), error = 0;
            for (int i = 0; i < 120; i++)
            {
                free.Step(Step, Substeps, Vector3.zero);
                Require((free.Momentum() - p).magnitude < .01f, "Bending changed free linear momentum.");
                Require((free.AngularMomentum(Vector3.zero) - angular).magnitude < .01f,
                    "Bending changed free angular momentum.");
                error = Math.Max(error, Math.Abs(free.MechanicalEnergy() - initial) / initial);
            }
            Require(error < .03, "Bending energy drift exceeded 3 percent.");

            var fracture = Chain(40f, true, .08f);
            fracture.ApplyImpulse(2, Vector3.right * 20f);
            for (int i = 0; i < 120 && fracture.BendActive(0); i++)
                fracture.Step(Step, Substeps, Vector3.zero);
            Require(fracture.IsBroken(1) && !fracture.BendActive(0) && fracture.BendingEnergy() == 0,
                "Fractured beam left bending joint active.");
            fracture.Reset();
            Require(fracture.BendActive(0) && fracture.BendingEnergy() < 1e-8, "Bending reset failed.");

            bool rejected = false;
            try { Chain(40f, true, .9f, true); } catch (ArgumentException) { rejected = true; }
            Require(rejected, "Non-straight initial geometry was accepted.");
            Debug.Log($"VECTOR LAB BEND PASS | pin {plainPeak:F5} m | joint {stiffPeak:F5} m | free energy error {error:P3}");
        }

        private static float Peak(NodeBeamSolver solver)
        {
            solver.ApplyImpulse(2, Vector3.up * 2f);
            float peak = 0f;
            for (int i = 0; i < 120; i++)
            {
                solver.Step(Step, Substeps, Vector3.zero);
                peak = Mathf.Max(peak, Mathf.Abs(solver.Position(2).y));
            }
            return peak;
        }

        private static NodeBeamSolver Chain(float stiffness, bool anchor, float fracture = .9f, bool curved = false)
        {
            var nodes = new[] {
                new NodeBeamSolver.NodeSpec(Vector3.left, 2f, anchor),
                new NodeBeamSolver.NodeSpec(Vector3.zero, 2f, anchor),
                new NodeBeamSolver.NodeSpec(Vector3.right + (curved ? Vector3.up * .1f : Vector3.zero), 2f)
            };
            var beams = new[] {
                new NodeBeamSolver.BeamSpec(0, 1, 2000f, 0f, .02f, fracture, 0f, 0f),
                new NodeBeamSolver.BeamSpec(1, 2, 2000f, 0f, .02f, fracture, 0f, 0f)
            };
            return new NodeBeamSolver(nodes, beams, stiffness == 0f ? null :
                new[] { new NodeBeamSolver.BendSpec(0, 1, stiffness) });
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
