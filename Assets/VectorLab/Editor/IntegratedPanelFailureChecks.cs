using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Natural attachment failure in a completely mobile assembly.
    // Uniform inward impulse is an isolation fixture, not a crash pulse.
    internal static class IntegratedPanelFailureChecks
    {
        private const float Step=1f/120;
        private const float Weak=.001f;
        private readonly struct Result
        {
            public readonly int Broken;
            public readonly long Inner,Outer;
            public readonly double First,Last,FirstInner,MinGap,Transfer,Fracture;
            public Result(int broken,long inner,long outer,double first,double last,double firstInner,double gap,double transfer,double fracture)
            {Broken=broken;Inner=inner;Outer=outer;First=first;Last=last;FirstInner=firstInner;MinGap=gap;Transfer=transfer;Fracture=fracture;}
        }

        internal static void Run()
        {
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var normal=RunCase(.6f,false,true,128,Path.Combine(dir,"integrated-mount-normal.csv"));
            var open=RunCase(Weak,true,false,128,Path.Combine(dir,"integrated-mount-open.csv"));
            var released=RunCase(Weak,false,true,128,Path.Combine(dir,"integrated-mount-inward.csv"));
            var fine=RunCase(Weak,false,true,256,Path.Combine(dir,"integrated-mount-inward-fine.csv"));
            var striker=RunCase(Weak,true,true,128,Path.Combine(dir,"integrated-mount-striker.csv"));
            var strikerFine=RunCase(Weak,true,true,256,Path.Combine(dir,"integrated-mount-striker-fine.csv"));
            Require(normal.Broken==0&&open.Broken==0&&open.Outer==0&&open.Inner==0,"Intact and open controls");
            foreach(var x in new[]{released,fine})
            {
                Require(x.Broken==24&&x.First>=0&&x.Last>=x.First&&x.FirstInner>=x.Last,
                    "Natural release before internal contact");
                Require(x.Inner>0&&x.MinGap>0&&x.Transfer>1&&x.Fracture>0,"Post-release roof contact");
            }
            Near(released.Last,fine.Last,.003,"Natural release refinement");
            Near(released.MinGap,fine.MinGap,.008,"Released roof gap refinement");
            Near(released.Transfer,fine.Transfer,2,"Released transfer refinement");
            foreach(var x in new[]{striker,strikerFine})
                Require(x.Broken>0&&x.Outer>0&&x.Fracture>0,"Contact-driven natural failure");
            Near(striker.First,strikerFine.First,.004,"Striker first failure refinement");
            // Do not demand identical failure count or detachment for
            // the localized striker: fracture is a discontinuous event.
            Debug.Log($"VECTOR LAB INTEGRATED PANEL FAILURE PASS | inward broken {released.Broken}/{fine.Broken} | last {released.Last:F6}/{fine.Last:F6} s | striker broken {striker.Broken}/{strikerFine.Broken} | internal hits {released.Inner}/{fine.Inner}");
        }

        private static Result RunCase(float threshold,bool striker,bool exterior,int substeps,string path)
        {
            var m=new PanelledDenseChassis(threshold);
            var s=m.CreateSolver(striker:striker,contact:exterior,internalRoofContact:true);
            if(striker)
                s.ApplyImpulse(PanelledDenseChassis.StrikerIndex,Vector3.down*(6*PanelCoupon.StrikerMass));
            else
                for(int i=PanelledDenseChassis.SkinStart;i<m.NodeCount;i++)
                    s.ApplyImpulse(i,Vector3.down*(2*m.Node(i).Mass));
            double initial=s.AppliedImpulseWork,peak=0,raw=0,min=m.CenterRoofGap(s),transfer=0;
            double firstInner=-1,firstOuter=-1,releaseSample=-1;
            int previous=24;Vector3 momentum=s.Momentum();
            int frames=striker?60:24;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,intact_mounts,center_gap_m,internal_hits,striker_hits,chassis_momentum_ns,panel_momentum_ns,fracture_j,ledger_j,raw_j,momentum_error_ns,penetration_m");
                for(int frame=0;frame<=frames;frame++)
                {
                    int intact=m.IntactMounts(s);
                    Require(intact<=previous,"Mount count increased");previous=intact;
                    long inner=m.InternalRoofImpulseCount(s),outer=striker?s.NodeFaceImpulseCount(PanelledDenseChassis.StrikerIndex):0;
                    double t=s.ElapsedTime,gap=m.CenterRoofGap(s),chassis=m.ChassisMomentum(s).magnitude;
                    if(inner>0&&firstInner<0)firstInner=t;
                    if(outer>0&&firstOuter<0)firstOuter=t;
                    if(intact==0&&releaseSample<0)releaseSample=t;
                    min=Math.Min(min,gap);transfer=Math.Max(transfer,chassis);
                    double e=s.EnergyBalanceResidual(),unadjusted=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(unadjusted)/initial);
                    double p=(s.Momentum()-momentum).magnitude,penetration=s.MaximumContactPenetration();
                    csv.WriteLine(FormattableString.Invariant($"{t:R},{intact},{gap:R},{inner},{outer},{chassis:R},{m.PanelMomentum(s).magnitude:R},{s.FractureEnergyLoss:R},{e:R},{unadjusted:R},{p:R},{penetration:R}"));
                    Require(p<.15&&penetration<.002&&s.ExternalContactImpulse.magnitude<1e-6,"Integrated failure momentum/contact");
                    Require(inner+outer==s.FaceContactImpulseCount,"Face count identity");
                    for(int i=0;i<m.MountStart;i++)Require(!s.IsBroken(i),"Unexpected skin/skeleton fracture");
                    if(frame<frames)s.Step(Step,substeps,Vector3.zero);
                }
            }
            int broken=24-m.IntactMounts(s);double first=-1,last=-1,fracture=0;
            using(var events=new StreamWriter(Path.ChangeExtension(path,"events.csv")))
            {
                events.WriteLine("beam,time_s,strain,force_n,energy_j,cause");
                for(int i=m.MountStart;i<m.BeamCount;i++)
                {
                    var f=s.Failure(i);
                    if(!s.IsBroken(i)){Require(f.Cause==NodeBeamSolver.FailureCause.None,"Intact metadata");continue;}
                    Require(f.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                        Math.Abs(f.Strain)+1e-7>=m.Beam(i).BreakStrain&&f.EnergyLoss>0,"Natural mount event");
                    if(striker)Require(exterior&&f.Time>=.2/6-.001,"Striker failure before contact");
                    first=first<0?f.Time:Math.Min(first,f.Time);last=Math.Max(last,f.Time);fracture+=f.EnergyLoss;
                    events.WriteLine(FormattableString.Invariant($"{i},{f.Time:R},{f.Strain:R},{f.AxialForce:R},{f.EnergyLoss:R},{f.Cause}"));
                }
            }
            Require(Math.Abs(fracture-s.FractureEnergyLoss)<.001,"Integrated fracture ledger");
            if(broken==24)Require(releaseSample>=last-1e-6&&releaseSample-last<=Step+.001,"Release sampling");
            else Require(releaseSample<0,"Partial assembly marked released");
            if(striker&&exterior)Require(firstOuter>0,"Striker contact missing");
            Require(peak<.05&&raw<.05,"Integrated failure energy envelope");
            long internalHits=m.InternalRoofImpulseCount(s),strikerHits=striker?s.NodeFaceImpulseCount(PanelledDenseChassis.StrikerIndex):0;
            Debug.Log($"VECTOR LAB INTEGRATED MOUNT | threshold {threshold:P3} | striker {striker} | exterior {exterior} | {substeps} | broken {broken} | first/last {first:F6}/{last:F6} s | inner first {firstInner:F6} s | hits {internalHits}/{strikerHits} | min gap {min:F5} m | transfer {transfer:F3} N*s | fracture {fracture:F5} J | ledger {peak:P3} | raw {raw:P3}");
            var result=new Result(broken,internalHits,strikerHits,first,last,firstInner,min,transfer,fracture);
            s.Reset();
            Require(m.IntactMounts(s)==24&&s.FractureEnergyLoss==0&&s.FaceContactImpulseCount==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Integrated failure reset");
            for(int i=m.MountStart;i<m.BeamCount;i++)
                Require(s.Failure(i).Cause==NodeBeamSolver.FailureCause.None,"Reset event");
            return result;
        }
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
