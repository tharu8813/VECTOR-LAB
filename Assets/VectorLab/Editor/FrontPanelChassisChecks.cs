using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;
using Panel=VectorLab.Research.FrontPanelChassis.Panel;

namespace VectorLab
{
    internal static class FrontPanelChassisChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly double Dent,Gap,Transfer;
            public readonly long Inner,Outer;
            public Result(double dent,double gap,double transfer,long inner,long outer)
            {Dent=dent;Gap=gap;Transfer=transfer;Inner=inner;Outer=outer;}
        }
        internal static void Run()
        {
            var m=new FrontPanelChassis();var baseline=new MultiPanelChassis();
            Require(m.NodeCount==88&&m.BeamCount==377&&m.BendCount==45&&m.CrushCount==8,"Front topology");
            double mass=0,skin=0;Vector3 moment=Vector3.zero,old=Vector3.zero;
            for(int i=0;i<m.NodeCount;i++)
            {
                var n=m.Node(i);mass+=n.Mass;moment+=n.Position*n.Mass;
                Require(!n.Fixed&&n.Mass>0,"Mobile mass");
                if(i>=43)skin+=n.Mass;
            }
            for(int i=0;i<baseline.NodeCount;i++)old+=baseline.Node(i).Position*baseline.Node(i).Mass;
            Near(mass,1500,.001,"Mass");Near(skin,67.5,.001,"Skin mass");
            Require((moment-old-(Vector3.up+Vector3.forward)*(13.5f*FrontPanelChassis.Offset)).magnitude<.02,"Front mass first moment");
            var pairs=new HashSet<long>();
            for(int i=0;i<m.BeamCount;i++){var b=m.Beam(i);Require(pairs.Add(Key(b.A,b.B)),"Duplicate beam");}
            for(int i=0;i<m.CrushCount;i++)
            {
                var b=m.Crush(i);var a=baseline.Crush(i);
                Require(pairs.Add(Key(b.A,b.B))&&a.A==b.A&&a.B==b.B&&a.Elastic==b.Elastic&&a.Yield==b.Yield&&
                    a.Hardening==b.Hardening&&a.DenseStart==b.DenseStart&&a.DenseHardening==b.DenseHardening&&
                    a.Stroke==b.Stroke&&a.TensionStiffness==b.TensionStiffness,"Crush retained");
            }
            var s=m.CreateSolver();
            Require(s.FaceContactCount==252&&s.FacePatchCount==45,"Internal topology");
            foreach(var p in new[]{Panel.Hood,Panel.Bumper})
            {
                Near(m.CenterGap(s,p),.18,.00001,"Initial gap");
                for(int i=0;i<8;i++)
                {
                    Vector3 a=m.Node(m.TriangleIndex(p,i*3)).Position,b=m.Node(m.TriangleIndex(p,i*3+1)).Position,
                        c=m.Node(m.TriangleIndex(p,i*3+2)).Position;
                    Require(Vector3.Dot(Vector3.Cross(b-a,c-a),FrontPanelChassis.Outward(p))>0,"Outward winding");
                }
            }
            Require(m.Release(s,Panel.Hood)==16&&m.Release(s,Panel.Hood)==0&&m.IntactMounts(s,Panel.Bumper)==16,"Selective release");
            s.Reset();Require(m.IntactMounts(s,Panel.Hood)==16,"Release reset");
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            foreach(var p in new[]{Panel.Hood,Panel.Bumper})
            {
                var open=Impact(m,p,false,128,Path.Combine(dir,$"front-{p}-open.csv"));
                var hit=Impact(m,p,true,128,Path.Combine(dir,$"front-{p}-hit.csv"));
                var fine=Impact(m,p,true,256,Path.Combine(dir,$"front-{p}-fine.csv"));
                Require(open.Dent<1e-6&&open.Transfer<.001&&open.Outer==0,"Open control");
                Require(hit.Dent>.005&&hit.Transfer>1&&hit.Outer>0&&fine.Outer>0,"Front strike response");
                Near(hit.Dent,fine.Dent,.006,"Front dent refinement");
                Near(hit.Gap,fine.Gap,.006,"Front gap refinement");
                var released=m.CreateSolver();
                Require(m.Release(released,p)==16,"Detached preparation");
                for(int i=FrontPanelChassis.Start(p);i<FrontPanelChassis.Start(p)+9;i++)
                    released.ApplyImpulse(i,-FrontPanelChassis.Outward(p)*(2*m.Node(i).Mass));
                var guarded=Sample(m,released,p,false,true,18,128,Path.Combine(dir,$"front-{p}-released.csv"));
                Require(guarded.Inner>0&&guarded.Gap>0&&guarded.Transfer>1,"Detached internal contact");
            }
            Debug.Log("VECTOR LAB FRONT PANEL PASS | 88 nodes / 377 beams | hood and fascia");
        }
        private static Result Impact(FrontPanelChassis m,Panel p,bool exterior,int substeps,string path)
        {
            var s=m.CreateSolver(p,exterior);
            Require(s.FaceContactCount==(exterior?260:252)&&s.FacePatchCount==(exterior?46:45),"Striker topology");
            s.ApplyImpulse(FrontPanelChassis.StrikerIndex,-FrontPanelChassis.Outward(p)*(3*PanelCoupon.StrikerMass));
            return Sample(m,s,p,true,false,36,substeps,path);
        }
        private static Result Sample(FrontPanelChassis m,NodeBeamSolver s,Panel p,bool striker,bool released,int frames,int substeps,string path)
        {
            double initial=s.AppliedImpulseWork,peak=0,min=m.CenterGap(s,p),transfer=0,residual=0,raw=0;
            Vector3 momentum=s.Momentum();
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,dent_m,gap_m,chassis_momentum_ns,hood_hits,bumper_hits,striker_hits,ledger_j,raw_j,momentum_error_ns,penetration_m");
                for(int frame=0;frame<=frames;frame++)
                {
                    double dent=m.Dent(s,p),gap=m.CenterGap(s,p),chassis=m.SkeletonMomentum(s).magnitude;
                    peak=Math.Max(peak,dent);min=Math.Min(min,gap);transfer=Math.Max(transfer,chassis);
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    residual=Math.Max(residual,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(r)/initial);
                    double pe=(s.Momentum()-momentum).magnitude,penetration=s.MaximumContactPenetration();
                    Require(pe<.15&&penetration<.002&&s.ExternalContactImpulse.magnitude<1e-6,"Front contact envelope");
                    for(int i=0;i<m.BeamCount;i++)Require(!s.IsBroken(i)||(released&&
                        i>=FrontPanelChassis.MountStart(p)&&i<FrontPanelChassis.BeamStart(p)+36),"Unexpected fracture");
                    foreach(var q in new[]{Panel.Hood,Panel.Bumper})
                        Require(m.IntactMounts(s,q)==(released&&p==q?0:16),"Independent mount state");
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{dent:R},{gap:R},{chassis:R},{m.InternalHits(s,Panel.Hood)},{m.InternalHits(s,Panel.Bumper)},{(striker?s.NodeFaceImpulseCount(FrontPanelChassis.StrikerIndex):0)},{e:R},{r:R},{pe:R},{penetration:R}"));
                    if(frame<frames)s.Step(Step,substeps,Vector3.zero);
                }
            }
            long inner=m.InternalHits(s,p),outer=striker?s.NodeFaceImpulseCount(FrontPanelChassis.StrikerIndex):0;
            Debug.Log($"VECTOR LAB FRONT PANEL | {p} | striker {striker} | {substeps} | dent {peak:F5} m | gap {min:F5} m | transfer {transfer:F3} N*s | hits {inner}/{outer} | ledger {residual:P3} | raw {raw:P3}");
            Require(residual<.05&&raw<.05,"Front energy envelope");
            s.Reset();Require(m.IntactMounts(s,Panel.Hood)==16&&m.IntactMounts(s,Panel.Bumper)==16&&
                s.FaceContactImpulseCount==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Front reset");
            return new Result(peak,min,transfer,inner,outer);
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
