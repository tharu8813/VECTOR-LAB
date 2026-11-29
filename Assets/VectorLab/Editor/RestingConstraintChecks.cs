using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class RestingConstraintChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            foreach(bool box in new[]{false,true})
            foreach(bool ccd in new[]{false,true})
            {
                var s=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(new Vector3(0,.1f,0),2,false,.1f)},
                    Array.Empty<NodeBeamSolver.BeamSpec>(),
                    contactPlanes:box?null:new[]{new StaticPlaneContact(Vector3.up,0,.5f)},
                    contactBoxes:box?new[]{new StaticBoxContact(new Vector3(-1,-1,-1),new Vector3(1,0,1),.5f)}:null,
                    continuousStaticContact:ccd,trackEnergy:true,constrainRestingContact:true);
                for(int i=0;i<120;i++)s.Step(Step,8,Vector3.down*10);
                Near(s.Position(0).y,.1,1e-6,"Supported height");
                Near(s.Velocity(0).y,0,1e-6,"Supported speed");
                Near(s.ExternalContactImpulse.y,20,.01,"Support reaction impulse");
                Near(s.StaticConstraintImpulse.y,20,.01,"Separate constraint impulse");
                Require(s.StaticConstraintCount==960&&s.ContactImpulseCount==0,"Repeated artificial impacts");
                Require(s.TotalContactKineticLoss==0&&Math.Abs(s.StaticConstraintWork)<1e-8&&
                    Math.Abs(s.EnergyBalanceResidual())<1e-6,"Ideal support energy");
                s.SetLoad(0,Vector3.up*40);
                s.Step(Step,8,Vector3.down*10);
                Require(s.Position(0).y>.1f&&s.Velocity(0).y>0,"Support must release");
                s.Reset();
                Require(s.StaticConstraintCount==0&&s.StaticConstraintImpulse==Vector3.zero&&
                    s.StaticConstraintWork==0,"Support reset");
                s.ApplyImpulse(0,Vector3.down*2);
                s.Step(Step,8,Vector3.zero);
                Near(s.Velocity(0).y,.5,.0001,"Incoming impact retains restitution");
                Require(s.ContactImpulseCount>0&&s.StaticConstraintCount==0,"Impact not misclassified");
            }
            // Finite face edge: free tangential travel, then gravity acts once clear.
            var edge=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(new Vector3(.9f,.1f,0),2,false,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactBoxes:new[]{
                    new StaticBoxContact(new Vector3(-1,-1,-1),new Vector3(1,0,1))},
                trackEnergy:true,constrainRestingContact:true);
            edge.ApplyImpulse(0,Vector3.right*4);
            for(int i=0;i<36;i++)edge.Step(Step,8,Vector3.down*10);
            Require(edge.Position(0).x>1.4f&&edge.Position(0).y<0&&edge.Velocity(0).y<0,"Finite support edge release");
            bool rejected=false;
            try {new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.up,1)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactPlanes:new[]{new StaticPlaneContact(Vector3.up,0,0,staticFriction:.5f)},
                constrainRestingContact:true);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Unsupported friction rejected");

            var model=new ResearchChassis();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var legacy=Impact(model,false,32,Path.Combine(dir,"constraint-side-legacy-32.csv"));
            var supported=Impact(model,true,32,Path.Combine(dir,"constraint-side-supported-32.csv"));
            var fine=Impact(model,true,128,Path.Combine(dir,"constraint-side-supported-128.csv"));
            Near(supported.Intrusion,legacy.Intrusion,.003,"Side geometry unchanged");
            Require(supported.Raw<.015&&supported.Raw<legacy.Raw*.25&&supported.Ledger<.015,
                "Constraint side energy improvement");
            Require(fine.Raw<supported.Raw*.65&&fine.Ledger<.008,"Constraint refinement");
            Require(supported.Loss<legacy.Loss*.8&&Math.Abs(supported.Projection)<Math.Abs(legacy.Projection)*.1,
                "Constraint artificial contact reduction");
            Debug.Log($"VECTOR LAB RESTING CONSTRAINT PASS | raw energy error {legacy.Raw:P3} -> {supported.Raw:P3} | fine {fine.Raw:P3}");
        }

        private static (double Raw,double Ledger,double Intrusion,double Loss,double Projection) Impact(
            ResearchChassis model,bool constrained,int substeps,string path)
        {
            var s=model.CreateSideImpactSolver(true,trackEnergy:true,constrainResting:constrained);
            model.LaunchSide(s,4,true);
            double raw=0,ledger=0,intrusion=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,intrusion_m,raw_residual_j,ledger_residual_j,contact_loss_j,resting_loss_j,projection_j,constraint_impulse_x_ns,constraint_work_j,constraint_count");
                for(int i=0;i<=48;i++)
                {
                    double e=s.MechanicalEnergy()+s.CrushAbsorbedWork()+s.TotalContactKineticLoss-12000;
                    double l=s.EnergyBalanceResidual();
                    float shape=model.MeasureSideDeformation(s,true).PeakInward;
                    raw=Math.Max(raw,Math.Abs(e)/12000);ledger=Math.Max(ledger,Math.Abs(l)/12000);
                    intrusion=Math.Max(intrusion,shape);
                    Require((s.Momentum()-Vector3.left*6000-s.ExternalContactImpulse).magnitude<12,"Constraint momentum ledger");
                    Require(s.MaximumContactPenetration()<1e-4f,"Constraint penetration");
                    csv.WriteLine(FormattableString.Invariant($"{i*Step:R},{shape:R},{e:R},{l:R},{s.TotalContactKineticLoss:R},{s.RestingConstraintNormalLoss:R},{s.ContactProjectionEnergy:R},{s.StaticConstraintImpulse.x:R},{s.StaticConstraintWork:R},{s.StaticConstraintCount}"));
                    if(i<48)s.Step(Step,substeps,Vector3.zero);
                }
            }
            if(constrained) Require(s.StaticConstraintCount>0&&s.StaticConstraintImpulse.x>5000&&
                Math.Abs(s.StaticConstraintWork)<1,"Side support reaction");
            return(raw,ledger,intrusion,s.TotalContactKineticLoss,s.ContactProjectionEnergy);
        }
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
