using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PanelledDenseChassisChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly double Dent,Transfer,Residual,Raw;
            public Result(double dent,double transfer,double residual,double raw)
            {Dent=dent;Transfer=transfer;Residual=residual;Raw=raw;}
        }
        internal static void Run()
        {
            var m=new PanelledDenseChassis();
            var original=new DenseCabinChassis(referenceMatched:true);
            Require(m.NodeCount==52&&m.BeamCount==217&&m.BendCount==21&&m.CrushCount==8&&
                m.SkinBeamStart==173&&m.MountStart==193&&m.TriangleCount==8,"Panelled topology");
            double mass=0,skin=0;Vector3 moment=Vector3.zero,oldMoment=Vector3.zero;
            for(int i=0;i<m.NodeCount;i++)
            {
                var n=m.Node(i);mass+=n.Mass;moment+=n.Mass*n.Position;
                Require(n.Mass>0&&!n.Fixed,"Free assembly mass");
                if(i>=PanelledDenseChassis.SkinStart)skin+=n.Mass;
            }
            for(int i=0;i<original.NodeCount;i++)
                oldMoment+=original.Node(i).Mass*original.Node(i).Position;
            Near(mass,1500,.001,"Vehicle mass");Near(skin,13.5,.0001,"Panel mass");
            Require((moment-oldMoment-Vector3.up*(13.5f*PanelledDenseChassis.RoofOffset)).magnitude<.01,
                "Panel mass transfer first moment");
            for(int i=0;i<9;i++)
            {
                int donor=PanelledDenseChassis.RoofNode(i);
                Near(original.Node(donor).Mass-m.Node(donor).Mass,1.5,.00001,"Roof mass donor");
                Require((m.Node(donor).Position+Vector3.up*PanelledDenseChassis.RoofOffset-
                    m.Node(PanelledDenseChassis.SkinStart+i).Position).magnitude<1e-6,"Skin placement");
            }
            var pairs=new HashSet<long>();
            for(int i=0;i<m.BeamCount;i++)
            {
                var b=m.Beam(i);Require(pairs.Add(Key(b.A,b.B)),"Duplicate beam");
                bool a=b.A>=PanelledDenseChassis.SkinStart,c=b.B>=PanelledDenseChassis.SkinStart;
                Require(i<m.SkinBeamStart?!a&&!c:i<m.MountStart?a&&c:a!=c,"Skin attachment partition");
            }
            for(int i=0;i<m.CrushCount;i++)
            {
                var q=m.Crush(i);var old=original.Crush(i);
                Require(pairs.Add(Key(q.A,q.B))&&q.A==old.A&&q.B==old.B&&q.Elastic==old.Elastic&&
                    q.Yield==old.Yield&&q.Stroke==old.Stroke&&q.Hardening==old.Hardening&&
                    q.DenseStart==old.DenseStart&&q.DenseHardening==old.DenseHardening&&
                    q.TensionStiffness==old.TensionStiffness,"Unchanged crush topology and parameters");
            }
            var free=m.CreateSolver();
            Vector3 v=new Vector3(.2f,-.1f,.4f);
            for(int i=0;i<m.NodeCount;i++)free.ApplyImpulse(i,v*m.Node(i).Mass);
            for(int i=0;i<12;i++)free.Step(Step,128,Vector3.zero);
            Require((free.Momentum()-v*1500).magnitude<.1&&Math.Abs(m.Dent(free))<.001,"Free translation");
            free.Reset();
            Require(m.ReleasePanel(free)==24&&m.ReleasePanel(free)==0,"Commanded panel isolation");
            for(int i=0;i<m.BeamCount;i++)Require(free.IsBroken(i)==(i>=m.MountStart),"Release partition");
            for(int i=PanelledDenseChassis.SkinStart;i<m.NodeCount;i++)
                free.ApplyImpulse(i,Vector3.up*m.Node(i).Mass);
            for(int i=0;i<12;i++)free.Step(Step,128,Vector3.zero);
            Require(m.ChassisMomentum(free).magnitude<.01&&
                (m.PanelMomentum(free)-Vector3.up*13.5f).magnitude<.01,"Detached component momentum");
            free.Reset();Require(m.IntactMounts(free)==24,"Release reset");

            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var open=Impact(m,6,128,false,Path.Combine(dir,"panelled-chassis-open.csv"));
            var low=Impact(m,3,128,true,Path.Combine(dir,"panelled-chassis-3.csv"));
            var high=Impact(m,6,128,true,Path.Combine(dir,"panelled-chassis-6.csv"));
            var fine=Impact(m,6,256,true,Path.Combine(dir,"panelled-chassis-6-fine.csv"));
            Require(open.Dent<1e-6&&open.Transfer<.001,"Open control");
            Require(low.Dent>.005&&low.Transfer>.5&&high.Dent>low.Dent+.005&&high.Transfer>low.Transfer,
                "Panel/chassis load transfer and severity");
            Near(high.Dent,fine.Dent,.005,"Integrated dent refinement");
            Near(high.Transfer,fine.Transfer,1,"Integrated momentum transfer refinement");
            Debug.Log($"VECTOR LAB PANELLED CHASSIS PASS | 52 nodes / 217 beams | dent {low.Dent:F5}/{high.Dent:F5} m | chassis momentum {low.Transfer:F3}/{high.Transfer:F3} N*s | ledger {high.Residual:P3}/{fine.Residual:P3}");
        }

        private static Result Impact(PanelledDenseChassis m,float speed,int substeps,bool contact,string path)
        {
            var s=m.CreateSolver(true,contact);
            Require(s.NodeCount==53&&s.FaceContactCount==(contact?8:0)&&s.FacePatchCount==(contact?1:0),"Striker topology");
            s.ApplyImpulse(PanelledDenseChassis.StrikerIndex,Vector3.down*(speed*PanelCoupon.StrikerMass));
            double initial=s.AppliedImpulseWork,peak=0,transfer=0,residual=0,raw=0,first=-1;
            Vector3 initialMomentum=s.Momentum();
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,dent_m,chassis_momentum_ns,panel_momentum_ns,striker_y_m,skin_rest_change_m,plastic_j,fracture_j,contact_loss_j,projection_j,ledger_j,raw_j,momentum_error_ns,penetration_m");
                for(int frame=0;frame<=60;frame++)
                {
                    double t=frame*(double)Step,e=s.EnergyBalanceResidual(),p=(s.Momentum()-initialMomentum).magnitude;
                    double chassis=m.ChassisMomentum(s).magnitude;
                    peak=Math.Max(peak,m.Dent(s));transfer=Math.Max(transfer,chassis);
                    residual=Math.Max(residual,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(e+s.ContactProjectionEnergy)/initial);
                    float penetration=s.MaximumContactPenetration();
                    if(first<0&&s.FaceContactImpulseCount>0)first=t;
                    Require(p<.1&&s.ExternalContactImpulse.magnitude<1e-6&&penetration<.001,"Internal contact momentum/penetration");
                    for(int i=0;i<s.BeamCount;i++)Require(!s.IsBroken(i),"Unexpected integrated fracture");
                    csv.WriteLine(FormattableString.Invariant($"{t:R},{m.Dent(s):R},{chassis:R},{m.PanelMomentum(s).magnitude:R},{s.Position(PanelledDenseChassis.StrikerIndex).y:R},{m.PanelRestChange(s):R},{s.AxialPlasticLoss:R},{s.FractureEnergyLoss:R},{s.FaceContactKineticLoss:R},{s.ContactProjectionEnergy:R},{e:R},{e+s.ContactProjectionEnergy:R},{p:R},{penetration:R}"));
                    if(frame<60)s.Step(Step,substeps,Vector3.zero);
                }
            }
            if(contact)
            {
                Near(first,.2/speed,Step+.001,"Integrated first contact");
                Require(s.FaceContactKineticLoss>0&&s.FaceContactImpulseCount>0&&m.IntactMounts(s)==24,"Integrated contact");
            }
            else Require(s.FaceContactImpulseCount==0,"Open contact");
            Require(residual<.03&&raw<.03,"Integrated energy envelope");
            Debug.Log($"VECTOR LAB PANELLED IMPACT | {speed:F0} m/s {substeps} | contact {contact} | dent {peak:F5} m | transfer {transfer:F3} N*s | plastic {s.AxialPlasticLoss:F3} J | ledger {residual:P3} | raw {raw:P3}");
            s.Reset();Require(m.IntactMounts(s)==24&&s.Momentum()==Vector3.zero&&
                m.PanelRestChange(s)==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Integrated reset");
            return new Result(peak,transfer,residual,raw);
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
