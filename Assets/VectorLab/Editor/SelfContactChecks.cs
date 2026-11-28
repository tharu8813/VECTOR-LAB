using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class SelfContactChecks
    {
        private const float Step = 1f / 120f;
        private static readonly SelfContactSettings Settings = new SelfContactSettings(.5f);

        internal static void Run()
        {
            var coarse = PairRun(8);
            var fine = PairRun(32);
            // Collision at .15035 s deliberately falls between both grids.
            // At an exact grid-aligned collision, correction is roundoff
            // dominated and a strict monotonic comparison is meaningless.
            Require(coarse>0&&fine<coarse&&fine<.002,
                $"Pair correction did not converge: coarse={coarse:R}, fine={fine:R}");
            Near(coarse,4*(145*(double)Step/8-.15035),.00005,"Coarse overshoot");
            Near(fine,4*(578*(double)Step/32-.15035),.00005,"Fine overshoot");
            var fixedPair = Pair(true);
            fixedPair.ApplyImpulse(1, Vector3.left * 9);
            for (int i = 0; i < 120; i++) fixedPair.Step(Step, 8, Vector3.zero);
            Require(fixedPair.Position(0) == Vector3.left * .5f && fixedPair.Velocity(0) == Vector3.zero,
                "Fixed node moved.");
            Near(fixedPair.Velocity(1).x, 1.5, .001, "Fixed rebound");
            Near(fixedPair.SelfContactSupportImpulse.x, 13.5, .001, "Support impulse");
            Near(fixedPair.SelfContactKineticLoss, 10.125, .001, "Fixed loss");

            var linked = new NodeBeamSolver(new[] {
                new NodeBeamSolver.NodeSpec(Vector3.zero,2,false,.4f),
                new NodeBeamSolver.NodeSpec(Vector3.right*.6f,2,false,.4f)
            }, new[] { new NodeBeamSolver.BeamSpec(0,1,100,0,.3f,.9f,0,0) },
                selfContactSettings: Settings);
            linked.Step(Step, 8, Vector3.zero);
            Require(linked.SelfContactImpulseCount == 0 && linked.SelfContactCorrectionDistance == 0,
                "Connected nodes produced self-contact.");

            var fracture = new NodeBeamSolver(new[] {
                new NodeBeamSolver.NodeSpec(Vector3.zero,2,true,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.right*.6f,2,false,.2f)
            }, new[] { new NodeBeamSolver.BeamSpec(0,1,100,0,.02f,.1f,0,0) },
                selfContactSettings: Settings);
            fracture.ApplyImpulse(1, Vector3.left * 4);
            for (int i = 0; i < 60; i++) fracture.Step(Step, 8, Vector3.zero);
            Require(fracture.IsBroken(0) && fracture.SelfContactImpulseCount == 1 &&
                fracture.Velocity(1).x > 0, "Fracture did not enable pair contact.");
            fracture.Reset();
            Require(!fracture.IsBroken(0) && fracture.SelfContactImpulseCount == 0 &&
                fracture.SelfContactKineticLoss == 0 && fracture.SelfContactCorrectionDistance == 0 &&
                fracture.SelfContactSupportImpulse == Vector3.zero, "Self-contact reset failed.");

            var separating = SpherePairContact.Resolve(Vector3.zero, Vector3.right*.3f, Vector3.left, Vector3.right,
                .2f,.2f,2,3,false,false,Settings);
            Require(separating.ImpulseOnB == Vector3.zero && separating.KineticLoss == 0 &&
                Vector3.Distance(separating.PositionA,separating.PositionB) >= .39999f, "Separating overlap response failed.");
            bool rejected = false;
            try { new NodeBeamSolver(new[] { new NodeBeamSolver.NodeSpec(Vector3.zero,2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.right*.1f,2,false,.2f) },
                Array.Empty<NodeBeamSolver.BeamSpec>(), selfContactSettings: Settings); }
            catch (ArgumentException) { rejected = true; }
            Require(rejected, "Initial unconnected overlap accepted.");
            rejected = false;
            try { var fast = Pair(false); fast.ApplyImpulse(0, Vector3.right*1000); fast.Step(Step,1,Vector3.zero); }
            catch (InvalidOperationException) { rejected = true; }
            Require(rejected, "Excessive self-contact travel accepted.");
            LocalProjectionChecks();
            Debug.Log($"VECTOR LAB SELF CONTACT PASS | coarse/fine correction {coarse:F6}/{fine:F6} m | pair momentum and energy balance");
        }

        private static void LocalProjectionChecks()
        {
            foreach(string mode in new[]{"plane","box","self"})
            {
                NodeBeamSolver Make(bool local)=>new NodeBeamSolver(new[]{
                    new NodeBeamSolver.NodeSpec(Vector3.left*.5f,2,false,.3f),
                    new NodeBeamSolver.NodeSpec(Vector3.right*.5f,2,false,.3f),
                    new NodeBeamSolver.NodeSpec(Vector3.zero,3),
                    new NodeBeamSolver.NodeSpec(Vector3.right*5,2),
                    new NodeBeamSolver.NodeSpec(Vector3.right*6,2)},
                    new[]{new NodeBeamSolver.BeamSpec(0,2,30,0,.1f,.9f,0,0),
                        new NodeBeamSolver.BeamSpec(2,1,30,0,.1f,.9f,0,0),
                        new NodeBeamSolver.BeamSpec(3,4,30,0,.1f,.9f,0,0)},
                    bendSpecs:new[]{new NodeBeamSolver.BendSpec(0,1,2)},
                    contactPlanes:mode=="plane"?new[]{new StaticPlaneContact(Vector3.right,-.9f,.5f)}:null,
                    contactBoxes:mode=="box"?new[]{new StaticBoxContact(new Vector3(-1.4f,-1,-1),new Vector3(-.9f,1,1),.5f)}:null,
                    selfContactSettings:mode=="self"?Settings:null,
                    trackEnergy:true,localStaticSelfProjectionEnergy:local);
                var a=Make(false);var b=Make(true);
                foreach(var s in new[]{a,b})
                {
                    s.ApplyImpulse(0,(mode=="self"?Vector3.right:Vector3.left)*4);
                    if(mode=="self")s.ApplyImpulse(1,Vector3.left*4);
                    s.ApplyImpulse(4,Vector3.right);
                }
                double difference=0;
                for(int frame=0;frame<18;frame++)
                {
                    a.Step(Step,64,Vector3.zero);b.Step(Step,64,Vector3.zero);
                    for(int i=0;i<a.NodeCount;i++)
                    {
                        var x=a.Position(i);var y=b.Position(i);var v=a.Velocity(i);var w=b.Velocity(i);
                        Require(x.x==y.x&&x.y==y.y&&x.z==y.z&&v.x==w.x&&v.y==w.y&&v.z==w.z,
                            "Local static/self exact state");
                    }
                    difference=Math.Max(difference,Math.Abs(a.ContactProjectionEnergy-b.ContactProjectionEnergy));
                    Near(a.EnergyBalanceResidual(),b.EnergyBalanceResidual(),1e-8,"Local static/self ledger");
                    Require(a.FrozenPotentialEvaluations==b.FrozenPotentialEvaluations+
                        b.LocalStaticPotentialEvaluations+b.LocalSelfPotentialEvaluations,"Local static/self evaluation closure");
                    Require(a.ContactImpulseCount==b.ContactImpulseCount&&a.SelfContactImpulseCount==b.SelfContactImpulseCount&&
                        a.TotalContactKineticLoss==b.TotalContactKineticLoss,"Local static/self contact ledger");
                }
                Require(difference<1e-8,"Local static/self projection");
                if(mode=="self")
                    Require(b.SelfContactImpulseCount>0&&b.LocalSelfPotentialEvaluations>0&&
                        b.LocalSelfPotentialTerms==3*b.LocalSelfPotentialEvaluations&&b.LocalStaticPotentialEvaluations==0,
                        "Self shared bend counted once");
                else
                    Require(b.ContactImpulseCount>0&&b.LocalStaticPotentialEvaluations>0&&
                        b.LocalStaticPotentialTerms==2*b.LocalStaticPotentialEvaluations&&b.LocalSelfPotentialEvaluations==0,
                        "Static incident terms");
                Debug.Log($"VECTOR LAB LOCAL STATIC SELF PASS | {mode} | static {b.LocalStaticPotentialEvaluations}/{b.LocalStaticPotentialTerms} self {b.LocalSelfPotentialEvaluations}/{b.LocalSelfPotentialTerms} | difference {difference:R} J");
                b.Reset();Require(b.LocalStaticPotentialEvaluations==0&&b.LocalSelfPotentialEvaluations==0&&
                    b.LocalStaticPotentialTerms==0&&b.LocalSelfPotentialTerms==0,"Local static/self reset");
            }
        }

        private static double PairRun(int substeps)
        {
            var solver = Pair(false,.0014f);
            solver.ApplyImpulse(0, Vector3.right*6);
            solver.ApplyImpulse(1, Vector3.left*3);
            for (int i = 0; i < 120; i++)
            {
                solver.Step(Step, substeps, Vector3.zero);
                Near(solver.Momentum().x, 3, .001, "Pair momentum");
                Near(solver.MechanicalEnergy() + solver.SelfContactKineticLoss, 10.5, .001, "Pair energy balance");
                Require(Vector3.Distance(solver.Position(0), solver.Position(1)) >= .39999f, "Pair overlap.");
            }
            Near(solver.Velocity(0).x, -.6, .001, "Unequal mass A rebound");
            Near(solver.Velocity(1).x, 1.4, .001, "Unequal mass B rebound");
            Near(solver.SelfContactKineticLoss, 7.2, .001, "Pair kinetic loss");
            Require(solver.SelfContactImpulseCount == 1 && solver.SelfContactSupportImpulse == Vector3.zero,
                "Pair impulse accounting.");
            return solver.SelfContactCorrectionDistance;
        }

        private static NodeBeamSolver Pair(bool anchor,float offset=0) => new NodeBeamSolver(new[] {
            new NodeBeamSolver.NodeSpec(Vector3.left*.5f,2,anchor,.2f),
            new NodeBeamSolver.NodeSpec(Vector3.right*(.5f+offset),3,false,.2f)
        }, Array.Empty<NodeBeamSolver.BeamSpec>(), selfContactSettings: Settings);

        private static void Near(double a, double b, double tolerance, string message)
        { Require(Math.Abs(a-b) <= tolerance, $"{message}: {a:R} vs {b:R}"); }
        private static void Require(bool value, string message)
        { if (!value) throw new InvalidOperationException(message); }
    }
}
