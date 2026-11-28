using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PanelCouponChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly double Peak,Remaining,Plastic,Rest,Residual;
            public Result(double peak,double remaining,double plastic,double rest,double residual)
            {Peak=peak;Remaining=remaining;Plastic=plastic;Rest=rest;Residual=residual;}
        }
        internal static void Run()
        {
            var m=new PanelCoupon();
            Require(m.NodeCount==17&&m.BeamCount==44&&m.MountStart==20&&m.BendCount==6&&m.TriangleCount==8,"Panel topology");
            double mass=0;var pairs=new HashSet<long>();
            for(int i=0;i<m.NodeCount;i++)
            {
                Require(m.Node(i).Fixed==(i>=PanelCoupon.AnchorStart),"Panel anchors");
                if(!m.Node(i).Fixed)mass+=m.Node(i).Mass;
            }
            Near(mass,m.PanelMass,1e-6,"Panel mass");
            for(int i=0;i<m.BeamCount;i++)
            {
                var b=m.Beam(i);
                Require(pairs.Add(((long)Math.Min(b.A,b.B)<<32)|(uint)Math.Max(b.A,b.B)),"Duplicate panel beam");
                Require(b.A<PanelCoupon.PanelNodes&&(b.B>=PanelCoupon.AnchorStart)==(i>=m.MountStart),"Panel/mount partition");
            }
            double area=0;
            for(int i=0;i<m.TriangleCount;i++)
            {
                int a=m.TriangleIndex(3*i),b=m.TriangleIndex(3*i+1),c=m.TriangleIndex(3*i+2);
                Require(a<9&&b<9&&c<9,"Triangle uses anchor");
                Vector3 n=Vector3.Cross(m.Node(b).Position-m.Node(a).Position,m.Node(c).Position-m.Node(a).Position);
                Require(n.y>0,"Triangle winding");area+=.5*n.magnitude;
            }
            Near(area,.36,1e-6,"Panel area");
            var rotation=Quaternion.Euler(17,31,49);var shift=new Vector3(2,-3,5);
            Near(PanelCoupon.MeasureDent(i=>rotation*m.Node(i).Position+shift),0,1e-5,"Rigid dent");
            Near(PanelCoupon.MeasureDent(i=>rotation*(m.Node(i).Position+
                (i==PanelCoupon.Center?Vector3.down*.05f:Vector3.zero))+shift),.05,1e-5,"Known dent");

            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var light=Press(m,300,64,Path.Combine(dir,"panel-300.csv"));
            var heavy=Press(m,1200,64,Path.Combine(dir,"panel-1200.csv"));
            var fine=Press(m,1200,128,Path.Combine(dir,"panel-1200-fine.csv"));
            var elastic=Press(new PanelCoupon(false),1200,64,Path.Combine(dir,"panel-elastic-1200.csv"));
            Near(light.Peak,.04781,.005,"Light deflection");
            Near(heavy.Peak,.10077,.008,"Heavy deflection");
            Near(heavy.Remaining,.05471,.01,"Unloaded dent");
            Near(heavy.Plastic,23.59,3,"Plastic work");
            Require(light.Plastic==0&&light.Rest==0&&elastic.Plastic==0&&elastic.Rest==0,"Elastic response");
            Require(heavy.Rest>.008&&heavy.Remaining>Math.Abs(elastic.Remaining)+.02,"Permanent panel deformation");
            Near(heavy.Peak,fine.Peak,.002,"Dent refinement");
            Near(heavy.Remaining,fine.Remaining,.002,"Unloaded refinement");
            Near(heavy.Plastic,fine.Plastic,.5,"Plastic work refinement");

            // Commanded release only: no material failure claim.
            var detached=m.CreateSolver();
            Require(m.Release(detached)==24&&m.Release(detached)==0&&m.IntactMounts(detached)==0,"Release count");
            for(int i=0;i<m.BeamCount;i++)
                Require(detached.IsBroken(i)==(i>=m.MountStart),"Release damaged panel");
            Vector3 velocity=new Vector3(.2f,1,.3f);
            for(int i=0;i<PanelCoupon.PanelNodes;i++)detached.ApplyImpulse(i,velocity*m.Node(i).Mass);
            for(int i=0;i<12;i++)detached.Step(Step,64,Vector3.zero);
            for(int i=0;i<PanelCoupon.PanelNodes;i++)
                Require((detached.Position(i)-m.Node(i).Position-velocity*.1f).magnitude<.001,"Detached translation");
            Require((detached.Momentum()-velocity*m.PanelMass).magnitude<.01,"Detached momentum");
            detached.Reset();Require(m.IntactMounts(detached)==24,"Release reset");
            Debug.Log($"VECTOR LAB PANEL COUPON PASS | peak {heavy.Peak:F5} m | remaining {heavy.Remaining:F5} m | plastic {heavy.Plastic:F3} J | 24 mounts");
        }
        private static Result Press(PanelCoupon m,float load,int substeps,string path)
        {
            var s=m.CreateSolver();double peak=0,remaining=0,residual=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,load_n,dent_m,permanent_length_change_m,mechanical_j,load_work_j,plastic_j,damping_j,ledger_residual_j");
                for(int frame=0;frame<=240;frame++)
                {
                    float time=frame*Step;
                    remaining=m.Dent(s);peak=Math.Max(peak,remaining);
                    residual=Math.Max(residual,Math.Abs(s.EnergyBalanceResidual()));
                    csv.WriteLine(FormattableString.Invariant($"{time:R},{load*Ramp(time):R},{remaining:R},{m.MaxPermanentLengthChange(s):R},{s.MechanicalEnergy():R},{s.AppliedLoadWork:R},{s.AxialPlasticLoss:R},{s.AxialDampingLoss:R},{s.EnergyBalanceResidual():R}"));
                    Require(m.IntactMounts(s)==24,"Unexpected mount failure");
                    for(int i=0;i<m.MountStart;i++)Require(!s.IsBroken(i),"Unexpected panel fracture");
                    for(int i=PanelCoupon.AnchorStart;i<m.NodeCount;i++)Require(s.Position(i)==m.Node(i).Position,"Anchor moved");
                    if(frame==240)break;
                    for(int sub=0;sub<substeps;sub++)
                    {
                        s.SetLoad(PanelCoupon.Center,Vector3.down*(load*Ramp(time+sub*Step/substeps)));
                        s.Step(Step/substeps,1,Vector3.zero);
                    }
                }
            }
            Require(residual<.5&&s.AxialDampingLoss>0,"Panel energy envelope");
            var result=new Result(peak,remaining,s.AxialPlasticLoss,m.MaxPermanentLengthChange(s),residual);
            s.Reset();Require(m.MaxPermanentLengthChange(s)==0&&m.IntactMounts(s)==24&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Panel reset");
            return result;
        }
        private static float Ramp(float t)=>t<.25f?t/.25f:t<.5f?1:t<.75f?(.75f-t)/.25f:0;
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
