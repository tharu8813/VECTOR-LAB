using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class RoofSkinContactChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly double MinGap,FinalGap,Transfer,Residual,Raw;
            public readonly long InternalHits,StrikerHits;
            public Result(double gap,double final,double transfer,double residual,double raw,long inner,long outer)
            {MinGap=gap;FinalGap=final;Transfer=transfer;Residual=residual;Raw=raw;InternalHits=inner;StrikerHits=outer;}
        }
        internal static void Run()
        {
            var m=new PanelledDenseChassis();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var open=Released(m,false,128,Path.Combine(dir,"roof-skin-open.csv"));
            var guarded=Released(m,true,128,Path.Combine(dir,"roof-skin-guarded.csv"));
            var fine=Released(m,true,256,Path.Combine(dir,"roof-skin-guarded-fine.csv"));
            Require(open.FinalGap<-.10&&open.InternalHits==0&&open.Transfer<.01,"Open roof crossing control");
            Require(guarded.InternalHits>0&&fine.InternalHits>0&&guarded.MinGap>0&&fine.MinGap>0&&
                guarded.Transfer>1&&fine.Transfer>1,"Mobile roof contact and separation");
            Near(guarded.MinGap,fine.MinGap,.008,"Roof gap refinement");
            Near(guarded.Transfer,fine.Transfer,2,"Roof transfer refinement");
            var strike=Striker(m,128,Path.Combine(dir,"roof-skin-striker.csv"));
            var strikeFine=Striker(m,256,Path.Combine(dir,"roof-skin-striker-fine.csv"));
            Require(strike.StrikerHits>0&&strikeFine.StrikerHits>0,"Exterior contact retained");
            // Internal engagement depends on deformation; the released
            // fixture above is the strict internal-contact exercise.
            Near(strike.MinGap,strikeFine.MinGap,.012,"Combined contact gap refinement");
            Debug.Log($"VECTOR LAB ROOF SKIN CONTACT PASS | open gap {open.FinalGap:F5} m | guarded min {guarded.MinGap:F5}/{fine.MinGap:F5} m | internal hits {guarded.InternalHits}/{fine.InternalHits} | striker/internal {strike.StrikerHits}/{strike.InternalHits}");
        }
        private static Result Released(PanelledDenseChassis m,bool internalContact,int substeps,string path)
        {
            var s=m.CreateSolver(internalRoofContact:internalContact);
            Require(s.FaceContactCount==(internalContact?72:0)&&s.FacePatchCount==(internalContact?9:0),"Internal topology");
            Require(m.ReleasePanel(s)==24,"Release test preparation");
            for(int i=PanelledDenseChassis.SkinStart;i<m.NodeCount;i++)
                s.ApplyImpulse(i,Vector3.down*(2*m.Node(i).Mass));
            return Sample(m,s,18,substeps,internalContact,false,path);
        }
        private static Result Striker(PanelledDenseChassis m,int substeps,string path)
        {
            var s=m.CreateSolver(striker:true,internalRoofContact:true);
            Require(s.FaceContactCount==80&&s.FacePatchCount==10,"Combined roof topology");
            s.ApplyImpulse(PanelledDenseChassis.StrikerIndex,Vector3.down*(6*PanelCoupon.StrikerMass));
            return Sample(m,s,60,substeps,true,true,path);
        }
        private static Result Sample(PanelledDenseChassis m,NodeBeamSolver s,int frames,int substeps,
            bool internalContact,bool striker,string path)
        {
            double initial=s.AppliedImpulseWork,minimum=m.CenterRoofGap(s),transfer=0,residual=0,raw=0;
            Vector3 p0=s.Momentum();
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,center_roof_gap_m,dent_m,internal_impulses,striker_impulses,chassis_momentum_ns,ledger_j,raw_j,penetration_m,momentum_error_ns");
                for(int frame=0;frame<=frames;frame++)
                {
                    double gap=m.CenterRoofGap(s),chassis=m.ChassisMomentum(s).magnitude;
                    minimum=Math.Min(minimum,gap);transfer=Math.Max(transfer,chassis);
                    double e=s.EnergyBalanceResidual(),unadjusted=e+s.ContactProjectionEnergy;
                    residual=Math.Max(residual,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(unadjusted)/initial);
                    long inside=m.InternalRoofImpulseCount(s),outside=striker?s.NodeFaceImpulseCount(PanelledDenseChassis.StrikerIndex):0;
                    double penetration=s.MaximumContactPenetration(),pError=(s.Momentum()-p0).magnitude;
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{gap:R},{m.Dent(s):R},{inside},{outside},{chassis:R},{e:R},{unadjusted:R},{penetration:R},{pError:R}"));
                    Require(inside+outside==s.FaceContactImpulseCount,"Per-node face accounting");
                    Require(pError<.15&&s.ExternalContactImpulse.magnitude<1e-6&&penetration<.002,"Internal contact envelope");
                    for(int i=0;i<m.MountStart;i++)Require(!s.IsBroken(i),"Unexpected skin/skeleton fracture");
                    Require(m.IntactMounts(s)==(striker?24:0),"Unexpected mount transition");
                    if(frame<frames)s.Step(Step,substeps,Vector3.zero);
                }
            }
            long inner=m.InternalRoofImpulseCount(s),outer=striker?s.NodeFaceImpulseCount(PanelledDenseChassis.StrikerIndex):0;
            double final=m.CenterRoofGap(s);
            Debug.Log($"VECTOR LAB ROOF SKIN | striker {striker} | internal {internalContact} | {substeps} | min/final gap {minimum:F5}/{final:F5} m | hits {inner}/{outer} | transfer {transfer:F3} N*s | ledger {residual:P3} | raw {raw:P3}");
            Require(residual<.05&&raw<.05,"Roof contact energy envelope");
            if(!internalContact)Require(inner==0,"Disabled internal contact");
            s.Reset();
            Require(s.FaceContactImpulseCount==0&&m.InternalRoofImpulseCount(s)==0&&m.IntactMounts(s)==24&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Roof contact reset");
            for(int i=0;i<s.NodeCount;i++)Require(s.NodeFaceImpulseCount(i)==0,"Per-node reset");
            return new Result(minimum,final,transfer,residual,raw,inner,outer);
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
