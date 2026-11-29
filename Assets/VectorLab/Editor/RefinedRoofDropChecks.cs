using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class RefinedRoofDropChecks
    {
        private const float Step=1f/120;
        private static readonly Vector3 Gravity=Vector3.down*9.81f;
        private readonly struct Result
        {
            public readonly double Sag,Height,ResidualHeight,Plastic,RestChange,Residual;
            public Result(double sag,double height,double remaining,double plastic,double rest,double residual)
            {Sag=sag;Height=height;ResidualHeight=remaining;Plastic=plastic;RestChange=rest;Residual=residual;}
        }
        internal static void Run()
        {
            var model=new RefinedChassis();
            Require(model.NodeCount==29&&model.BeamCount==109&&model.BendCount==9&&model.CrushCount==8,"Refined topology");
            double mass=0;var pairs=new HashSet<long>();
            for(int i=0;i<model.NodeCount;i++)
            {mass+=model.Node(i).Mass;Require(!model.Node(i).Fixed,"Refined cabin support leaked");}
            Near(mass,1500,1e-6,"Refined mass");
            for(int i=0;i<model.BeamCount;i++){var b=model.Beam(i);Require(pairs.Add(Key(b.A,b.B)),"Duplicate beam");}
            for(int i=0;i<model.CrushCount;i++){var c=model.Crush(i);Require(pairs.Add(Key(c.A,c.B)),"Parallel crush path");}
            var rot=Quaternion.Euler(23,37,-82);var offset=new Vector3(5,-2,8);
            var rigid=RefinedChassis.MeasureGeometry(i=>rot*model.Node(i).Position+offset);
            Near(rigid.InwardSag,0,1e-5,"Rigid sag invariance");
            Near(rigid.HeightLoss,0,1e-5,"Rigid height invariance");
            var distorted=RefinedChassis.MeasureGeometry(i=>rot*(model.Node(i).Position+
                (i==13?Vector3.down*.1f:Vector3.zero))+offset);
            Near(distorted.InwardSag,.1,1e-5,"Known roof sag");
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var low=Drop(model,180,.2f,Path.Combine(dir,"refined-roof-20cm.csv"));
            var high=Drop(model,180,.5f,Path.Combine(dir,"refined-roof-50cm.csv"));
            var left=Drop(model,150,.2f,Path.Combine(dir,"refined-roof-left.csv"));
            var right=Drop(model,-150,.2f,Path.Combine(dir,"refined-roof-right.csv"));
            var elastic=Drop(new RefinedChassis(false),180,.5f,Path.Combine(dir,"refined-roof-elastic-50cm.csv"));
            Near(low.Sag,.02627,.008,"Low roof sag");
            Near(high.Sag,.04625,.01,"High roof sag");
            Near(left.Sag,.06372,.012,"Tilted roof sag");
            Near(left.Sag,right.Sag,.006,"Mirror sag");
            Near(left.Height,right.Height,.004,"Mirror height loss");
            Require(high.Sag>low.Sag+.01&&high.Plastic>low.Plastic*2,"Drop severity response");
            Require(high.Plastic>200&&high.RestChange>.001&&high.ResidualHeight>.0005,"Irreversible local deformation");
            Require(elastic.Plastic==0&&elastic.RestChange==0,"Elastic comparison yielded");
            Require(high.ResidualHeight>elastic.ResidualHeight+.0003,"Plastic residual height response");
            Debug.Log($"VECTOR LAB REFINED ROOF DROP PASS | sag {low.Sag:F4}/{high.Sag:F4}/{left.Sag:F4} m | plastic {high.Plastic:F1} J");
        }
        private static Result Drop(RefinedChassis model,float angle,float clearance,string path)
        {
            var s=model.CreateRoofDrop(angle,clearance);
            double peakSag=0,peakHeight=0,peakResidual=0,remaining=0,first=-1;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,com_y_m,local_sag_m,pillar_height_loss_m,max_local_rest_change_m,mechanical_j,gravity_work_j,axial_plastic_j,damping_j,crush_work_j,contact_loss_j,projection_j,ledger_residual_j,ground_impulse_y_ns");
                for(int i=0;i<=120;i++)
                {
                    double time=i*(double)Step;
                    var shape=model.MeasureRoof(s);
                    peakSag=Math.Max(peakSag,shape.InwardSag);remaining=shape.HeightLoss;
                    peakHeight=Math.Max(peakHeight,remaining);
                    double residual=s.EnergyBalanceResidual();
                    peakResidual=Math.Max(peakResidual,Math.Abs(residual));
                    if(first<0&&s.ContactImpulseCount>0)first=time;
                    Require((s.Momentum()-Gravity*(1500*(float)time)-s.ExternalContactImpulse).magnitude<25,"Refined drop momentum");
                    Require(s.MaximumContactPenetration()<1e-4f,"Refined drop penetration");
                    for(int j=0;j<s.BeamCount;j++)Require(!s.IsBroken(j),"Unexpected low-height fracture");
                    csv.WriteLine(FormattableString.Invariant($"{time:R},{model.CenterOfMass(s).y:R},{shape.InwardSag:R},{shape.HeightLoss:R},{model.MaxLocalPlasticLengthChange(s):R},{s.MechanicalEnergy():R},{s.GravityWork:R},{s.AxialPlasticLoss:R},{s.AxialDampingLoss:R},{s.CrushAbsorbedWork():R},{s.TotalContactKineticLoss:R},{s.ContactProjectionEnergy:R},{residual:R},{s.ExternalContactImpulse.y:R}"));
                    if(i<120)s.Step(Step,128,Gravity);
                }
            }
            Near(first,Math.Sqrt(2*clearance/9.81),Step+.001,"Refined first contact");
            Require(s.ContactImpulseCount>0&&s.StaticConstraintCount>0&&s.AxialDampingLoss>0&&peakResidual<100,"Refined drop ledger");
            var result=new Result(peakSag,peakHeight,remaining,s.AxialPlasticLoss,model.MaxLocalPlasticLengthChange(s),peakResidual);
            s.Reset();
            Require(s.AxialPlasticLoss==0&&s.AxialDampingLoss==0&&model.MaxLocalPlasticLengthChange(s)==0&&
                s.TotalContactKineticLoss==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Refined drop reset");
            return result;
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
