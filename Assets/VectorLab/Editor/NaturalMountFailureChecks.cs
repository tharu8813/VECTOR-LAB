using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class NaturalMountFailureChecks
    {
        private const float H=1f/120/128;
        internal static void Run()
        {
            var model=new EngineMountCoupon();
            Require(model.NodeCount==16&&model.BeamCount==36,"Extracted engine coupon topology");
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var low=Pull(model,100000,Path.Combine(dir,"mount-pull-100kn.csv"));
            var high=Pull(model,200000,Path.Combine(dir,"mount-pull-200kn.csv"));
            Require(low.Count==8&&low.Release<0&&low.Fracture==0,"100 kN retention");
            Require(high.Count==0&&high.Release>0,"200 kN natural release");
            Near(high.Release,.047396,.002,"Release time");
            Near(high.Fracture,45492.64,1200,"Fracture energy");
            Require(high.PeakForce>50000&&high.Error<150&&low.Error<50,"Load and energy envelope");
            Debug.Log($"VECTOR LAB NATURAL MOUNT FAILURE PASS | release {high.Release:F6} s | fracture {high.Fracture:F1} J");
        }
        private static (int Count,double Release,double Fracture,double PeakForce,double Error) Pull(
            EngineMountCoupon model,float load,string path)
        {
            var s=model.CreateSolver();var logged=new bool[model.BeamCount];
            double release=-1,error=0,peak=0;
            using(var csv=new StreamWriter(path))
            using(var events=new StreamWriter(Path.ChangeExtension(path,"events.csv")))
            {
                csv.WriteLine("time_s,load_n,attachments,local_beam,source_beam,axial_force_n,strain,broken,load_work_j,damping_j,fracture_j,ledger_residual_j");
                events.WriteLine("time_s,local_beam,source_beam,cause,strain,force_n,energy_j");
                for(int k=0;k<36*128;k++)
                {
                    float applied=release<0?load*Mathf.Min(1,(float)s.ElapsedTime/.02f):0;
                    model.SetPull(s,applied);
                    s.Step(H,1,Vector3.zero);
                    int remaining=model.Attachments(s);
                    bool changed=false;
                    for(int i=0;i<model.BeamCount;i++)
                    {
                        if(!model.IsAttachment(i))
                        {Require(!s.IsBroken(i),"Engine casing fractured");continue;}
                        peak=Math.Max(peak,Math.Abs(s.BeamAxialForce(i)));
                        if(s.IsBroken(i)&&!logged[i])
                        {
                            logged[i]=true;changed=true;
                            var failure=s.Failure(i);
                            Require(failure.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                                Math.Abs(failure.Strain)>=model.Beam(i).BreakStrain-1e-6&&failure.EnergyLoss>0,"Natural failure metadata");
                            events.WriteLine(FormattableString.Invariant($"{failure.Time:R},{i},{model.SourceIndex(i)},{failure.Cause},{failure.Strain:R},{failure.AxialForce:R},{failure.EnergyLoss:R}"));
                        }
                    }
                    if(remaining==0&&release<0)release=s.ElapsedTime-H;
                    if(changed||(k+1)%128==0)
                    {
                        error=Math.Max(error,Math.Abs(s.EnergyBalanceResidual()));
                        for(int i=0;i<model.BeamCount;i++)if(model.IsAttachment(i))
                        {
                            var b=model.Beam(i);float strain=Vector3.Distance(s.Position(b.A),s.Position(b.B))/s.OriginalLength(i)-1;
                            csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{applied:R},{remaining},{i},{model.SourceIndex(i)},{s.BeamAxialForce(i):R},{strain:R},{s.IsBroken(i)},{s.AppliedLoadWork:R},{s.AxialDampingLoss:R},{s.FractureEnergyLoss:R},{s.EnergyBalanceResidual():R}"));
                        }
                    }
                    if(release>=0&&s.ElapsedTime>release+.02)break;
                }
            }
            if(load==200000)
            {
                // Symmetric pairs need not break on identical float substeps.
                Near(s.Failure(34).Time,.036654,.002,"First upper coupling failure");
                Near(s.Failure(30).Time,.038086,.002,"Front mount failure");
                Near(s.Failure(32).Time,.042057,.002,"Lower coupling failure");
                Near(s.Failure(28).Time,.047396,.002,"Rear mount failure");
                Require(s.Failure(34).Time<s.Failure(30).Time&&s.Failure(30).Time<s.Failure(32).Time&&
                    s.Failure(32).Time<s.Failure(28).Time,"Failure sequence");
            }
            double sum=0;for(int i=0;i<model.BeamCount;i++)sum+=s.Failure(i).EnergyLoss;
            Near(sum,s.FractureEnergyLoss,.01,"Per-beam fracture ledger");
            var result=(model.Attachments(s),release,s.FractureEnergyLoss,peak,error);
            s.Reset();
            Require(model.Attachments(s)==8&&s.ElapsedTime==0&&s.FractureEnergyLoss==0&&
                s.Failure(28).Cause==NodeBeamSolver.FailureCause.None,"Failure reset");
            // Distinguish explicit release from strain failure.
            s.BreakBeam(28);Require(s.Failure(28).Cause==NodeBeamSolver.FailureCause.Commanded,"Commanded metadata");
            return result;
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
