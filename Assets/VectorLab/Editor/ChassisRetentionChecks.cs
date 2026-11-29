using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class ChassisRetentionChecks
    {
        private const float Step=1f/120f;
        private const int Substeps=32;
        private static readonly ResearchChassis.Zone Front=ResearchChassis.Zone.FrontCrush;
        internal static void Run()
        {
            var legacy=new ResearchChassis(false);
            var model=new ResearchChassis();
            Require(model.Retained&&model.BeamCount==86&&model.CrushCount==8&&model.TotalMass==1500,"Retention topology");
            int ties=0;
            for(int i=0;i<model.BeamCount;i++) if(model.Beam(i).TensionOnly) ties++;
            Require(ties==24,"Diagonal tie count");
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var prior=Impact(legacy,Path.Combine(dir,"retention-legacy.csv"));
            var next=Impact(model,Path.Combine(dir,"retention-enabled.csv"));
            Require(prior.Gap>.4&&next.Gap<.02&&next.Gap<prior.Gap*.1,"Retention extension did not decrease");
            Require(Math.Abs(next.Work-prior.Work)<100,"Retention bypassed axial crush");
            var loose=SideImpulse(legacy);
            var held=SideImpulse(model);
            Require(Math.Abs(loose.Front-loose.Cabin)>1.4&&Math.Abs(held.Front-held.Cabin)<.3&&held.Cabin>.2,
                "Lateral impulse not transferred");
            TestTie();
            Debug.Log($"VECTOR LAB CHASSIS RETENTION PASS | extension {prior.Gap:F4} -> {next.Gap:F4} m | work {next.Work:F1} J");
        }
        private static (double Gap,double Work) Impact(ResearchChassis model,string path)
        {
            var solver=model.CreateSolver(true);
            model.Launch(solver,4);
            double gap=0,peakError=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,maximum_extension_m,front_absorbed_j,mechanical_j,contact_loss_j");
                for(int i=0;i<=96;i++)
                {
                    double current=0;
                    for(int j=0;j<solver.CrushCount;j++) current=Math.Max(current,solver.CrushRetentionExtension(j));
                    gap=Math.Max(gap,current);
                    double work=solver.CrushAbsorbedWork();
                    peakError=Math.Max(peakError,Math.Abs(solver.MechanicalEnergy()+work+solver.TotalContactKineticLoss-12000)/12000);
                    Require(Math.Abs(solver.Momentum().z-6000-solver.ExternalContactImpulse.z)<5,"Retention momentum ledger");
                    csv.WriteLine(FormattableString.Invariant($"{i*Step:R},{current:R},{model.ZoneCrushWork(solver,Front):R},{solver.MechanicalEnergy():R},{solver.TotalContactKineticLoss:R}"));
                    if(i<96) solver.Step(Step,Substeps,Vector3.zero);
                }
            }
            Require(peakError<.04,"Retention energy envelope");
            double absorbed=model.ZoneCrushWork(solver,Front);
            solver.Reset();
            Require(solver.CrushTensionForce(0)==0&&solver.CrushAbsorbedWork()==0&&solver.MechanicalEnergy()<1e-6,"Retention reset");
            return(gap,absorbed);
        }
        private static (double Front,double Cabin) SideImpulse(ResearchChassis model)
        {
            var s=model.CreateSolver();
            for(int i=16;i<20;i++) s.ApplyImpulse(i,Vector3.right*75);
            for(int i=0;i<96;i++)
            {
                s.Step(Step,Substeps,Vector3.zero);
                Require((s.Momentum()-Vector3.right*300).magnitude<1,"Lateral momentum drift");
                Require(Math.Abs(s.MechanicalEnergy()+s.CrushAbsorbedWork()+s.TotalContactKineticLoss-300)<6,
                    "Lateral energy envelope");
            }
            double front=0,cabin=0;
            for(int i=0;i<4;i++) {front+=s.Position(16+i).x/4.0;cabin+=s.Position(12+i).x/4.0;}
            return(front,cabin);
        }
        private static void TestTie()
        {
            var nodes=new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,2,true),new NodeBeamSolver.NodeSpec(Vector3.right,2)};
            var tie=new NodeBeamSolver(nodes,new[]{new NodeBeamSolver.BeamSpec(0,1,1000,0,.1f,.3f,0,0,true)});
            tie.ApplyImpulse(1,Vector3.left*2);
            for(int i=0;i<48;i++) tie.Step(Step,8,Vector3.zero);
            Require(Math.Abs(tie.Velocity(1).x+1)<1e-5&& !tie.IsBroken(0),"Slack tie carries compression or breaks");
            tie.Reset();tie.ApplyImpulse(1,Vector3.right*2);
            for(int i=0;i<12;i++) tie.Step(Step,8,Vector3.zero);
            Require(tie.Velocity(1).x<0&&!tie.IsBroken(0),"Tension tie failed to restore");
        }
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
