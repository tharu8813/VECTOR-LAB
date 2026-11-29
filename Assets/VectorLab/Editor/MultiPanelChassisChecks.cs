using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;
using Panel=VectorLab.Research.MultiPanelChassis.Panel;

namespace VectorLab
{
    internal static class MultiPanelChassisChecks
    {
        private const float Step=1f/120;
        private static readonly Panel[] Panels={Panel.Roof,Panel.Left,Panel.Right};
        private readonly struct Result
        {
            public readonly double Dent,Gap,Transfer,Residual;
            public readonly long Inner,Outer;
            public Result(double dent,double gap,double transfer,double residual,long inner,long outer)
            {Dent=dent;Gap=gap;Transfer=transfer;Residual=residual;Inner=inner;Outer=outer;}
        }
        internal static void Run()
        {
            var m=new MultiPanelChassis();var roof=new PanelledDenseChassis();
            Require(m.NodeCount==70&&m.BeamCount==305&&m.BendCount==33&&m.CrushCount==8,"Multi-panel counts");
            double mass=0,skin=0;Vector3 moment=Vector3.zero,reference=Vector3.zero;
            for(int i=0;i<m.NodeCount;i++)
            {
                var n=m.Node(i);mass+=n.Mass;moment+=n.Mass*n.Position;
                Require(n.Mass>0&&!n.Fixed,"Free positive mass");
                if(i>=43)skin+=n.Mass;
            }
            for(int i=0;i<roof.NodeCount;i++)reference+=roof.Node(i).Mass*roof.Node(i).Position;
            Near(mass,1500,.001,"Total mass");Near(skin,40.5,.001,"Skin mass");
            Require((moment-reference).magnitude<.01,"Side mass transfer symmetry");
            var pairs=new HashSet<long>();
            for(int i=0;i<m.BeamCount;i++)
            {
                var b=m.Beam(i);
                Require(pairs.Add(((long)Math.Min(b.A,b.B)<<32)|(uint)Math.Max(b.A,b.B)),"Duplicate link");
            }
            foreach(var p in Panels)
            {
                for(int i=0;i<9;i++)Require((m.Node(MultiPanelChassis.Start(p)+i).Position-
                    m.Node(MultiPanelChassis.Donor(p,i)).Position-MultiPanelChassis.Outward(p)*MultiPanelChassis.Offset).magnitude<1e-6,
                    "Skin donor offset");
                for(int j=0;j<8;j++)
                {
                    Vector3 a=m.Node(m.TriangleIndex(p,j*3)).Position,b=m.Node(m.TriangleIndex(p,j*3+1)).Position,
                        c=m.Node(m.TriangleIndex(p,j*3+2)).Position;
                    Require(Vector3.Dot(Vector3.Cross(b-a,c-a),MultiPanelChassis.Outward(p))>0,"Outward triangle winding");
                }
            }
            var s=m.CreateSolver();
            Require(s.FaceContactCount==216&&s.FacePatchCount==27,"Three internal patches");
            foreach(var p in Panels)Near(m.CenterGap(s,p),.18,.00001,"Initial gap");
            Require(m.Release(s,Panel.Left)==24&&m.Release(s,Panel.Left)==0,"Selective release");
            foreach(var p in Panels)Require(m.IntactMounts(s,p)==(p==Panel.Left?0:24),"Independent attachments");
            s.Reset();
            foreach(var p in Panels)Require(m.IntactMounts(s,p)==24,"Release reset");
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var open=Impact(m,Panel.Left,false,128,Path.Combine(dir,"multi-panel-open.csv"));
            var left=Impact(m,Panel.Left,true,128,Path.Combine(dir,"multi-panel-left.csv"));
            var right=Impact(m,Panel.Right,true,128,Path.Combine(dir,"multi-panel-right.csv"));
            var fine=Impact(m,Panel.Left,true,256,Path.Combine(dir,"multi-panel-left-fine.csv"));
            Require(open.Dent<1e-6&&open.Transfer<.001&&open.Inner==0&&open.Outer==0,"Open side control");
            foreach(var x in new[]{left,right,fine})Require(x.Dent>.01&&x.Transfer>1&&x.Outer>0,"Side load transfer");
            Near(left.Dent,right.Dent,.008,"Side mirror dent");
            Near(left.Gap,right.Gap,.008,"Side mirror gap");
            Near(left.Transfer,right.Transfer,2,"Side mirror transfer");
            Near(left.Dent,fine.Dent,.005,"Side refinement");
            Near(left.Gap,fine.Gap,.005,"Gap refinement");
            var released=Released(m,Path.Combine(dir,"multi-panel-released.csv"));
            Require(released.Inner>0&&released.Gap>0&&released.Transfer>1,"Released side internal contact");
            Debug.Log($"VECTOR LAB MULTI PANEL PASS | 70 nodes / 305 beams | side dent {left.Dent:F5}/{right.Dent:F5} m | released gap {released.Gap:F5} m");
        }
        private static Result Impact(MultiPanelChassis m,Panel p,bool exterior,int substeps,string path)
        {
            var s=m.CreateSolver(p,exterior);
            Require(s.FaceContactCount==(exterior?224:216)&&s.FacePatchCount==(exterior?28:27),"Combined topology");
            s.ApplyImpulse(MultiPanelChassis.StrikerIndex,-MultiPanelChassis.Outward(p)*(3*PanelCoupon.StrikerMass));
            return Sample(m,s,p,true,false,36,substeps,path);
        }
        private static Result Released(MultiPanelChassis m,string path)
        {
            var s=m.CreateSolver();Require(m.Release(s,Panel.Left)==24,"Released test setup");
            for(int i=MultiPanelChassis.Start(Panel.Left);i<MultiPanelChassis.Start(Panel.Left)+9;i++)
                s.ApplyImpulse(i,-MultiPanelChassis.Outward(Panel.Left)*(2*m.Node(i).Mass));
            return Sample(m,s,Panel.Left,false,true,18,128,path);
        }
        private static Result Sample(MultiPanelChassis m,NodeBeamSolver s,Panel p,bool striker,bool released,
            int frames,int substeps,string path)
        {
            double initial=s.AppliedImpulseWork,peak=0,gap=m.CenterGap(s,p),transfer=0,residual=0,raw=0;
            Vector3 momentum=s.Momentum();
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,dent_m,center_gap_m,skeleton_momentum_ns,roof_hits,left_hits,right_hits,striker_hits,ledger_j,raw_j,momentum_error_ns,penetration_m");
                for(int frame=0;frame<=frames;frame++)
                {
                    double dent=m.Dent(s,p),currentGap=m.CenterGap(s,p),chassis=m.SkeletonMomentum(s).magnitude;
                    peak=Math.Max(peak,dent);gap=Math.Min(gap,currentGap);transfer=Math.Max(transfer,chassis);
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    residual=Math.Max(residual,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(r)/initial);
                    long roof=m.InternalHits(s,Panel.Roof),left=m.InternalHits(s,Panel.Left),right=m.InternalHits(s,Panel.Right);
                    long outer=striker?s.NodeFaceImpulseCount(MultiPanelChassis.StrikerIndex):0;
                    double pe=(s.Momentum()-momentum).magnitude,penetration=s.MaximumContactPenetration();
                    Require(roof+left+right+outer==s.FaceContactImpulseCount,"Contact count identity");
                    Require(pe<.15&&penetration<.002&&s.ExternalContactImpulse.magnitude<1e-6,"Internal contact envelope");
                    foreach(var panel in Panels)Require(m.IntactMounts(s,panel)==(released&&panel==p?0:24),"Independent mount state");
                    for(int i=0;i<m.BeamCount;i++)
                        Require(!s.IsBroken(i)||(released&&i>=MultiPanelChassis.MountStart(p)&&
                            i<MultiPanelChassis.BeamStart(p)+44),"Unexpected fracture");
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{dent:R},{currentGap:R},{chassis:R},{roof},{left},{right},{outer},{e:R},{r:R},{pe:R},{penetration:R}"));
                    if(frame<frames)s.Step(Step,substeps,Vector3.zero);
                }
            }
            long inner=m.InternalHits(s,p),hits=striker?s.NodeFaceImpulseCount(MultiPanelChassis.StrikerIndex):0;
            Require(residual<.05&&raw<.05,"Multi-panel energy envelope");
            Debug.Log($"VECTOR LAB MULTI PANEL | {p} | striker {striker} | {substeps} | dent {peak:F5} m | gap {gap:F5} m | transfer {transfer:F3} N*s | hits {inner}/{hits} | ledger {residual:P3} | raw {raw:P3}");
            s.Reset();
            foreach(var panel in Panels)Require(m.IntactMounts(s,panel)==24&&m.InternalHits(s,panel)==0,"Panel reset");
            Require(s.FaceContactImpulseCount==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Contact reset");
            return new Result(peak,gap,transfer,residual,inner,hits);
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
