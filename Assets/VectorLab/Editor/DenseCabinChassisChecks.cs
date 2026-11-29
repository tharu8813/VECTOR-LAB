using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class DenseCabinChassisChecks
    {
        private const float Frame=1f/120;
        internal static void Run()
        {
            var m=new DenseCabinChassis();var source=new RefinedChassis();
            Require(m.NodeCount==43&&m.BeamCount==173&&m.BendCount==15&&m.CrushCount==8,"Dense topology counts");
            double mass=0;Vector3 firstMoment=Vector3.zero,oldMoment=Vector3.zero;
            for(int i=0;i<m.NodeCount;i++)
            {
                var n=m.Node(i);mass+=n.Mass;firstMoment+=n.Position*n.Mass;
                Require(n.Mass>0&&!n.Fixed,"Dense free positive masses");
            }
            for(int i=0;i<source.NodeCount;i++)oldMoment+=source.Node(i).Position*source.Node(i).Mass;
            Near(mass,1500,.001,"Mass");
            Require((firstMoment-oldMoment).magnitude<.01,"First moment preserved");
            var keys=new HashSet<long>();
            for(int i=0;i<m.BeamCount;i++)
            {
                var b=m.Beam(i);
                Require(keys.Add(Key(b.A,b.B)),"Duplicate dense beam");
            }
            for(int i=0;i<m.CrushCount;i++)
            {
                var q=m.Crush(i);var old=source.Crush(i);
                Require(keys.Add(Key(q.A,q.B))&&q.Elastic==old.Elastic&&q.Yield==old.Yield&&
                    q.Hardening==old.Hardening&&q.Stroke==old.Stroke&&q.DenseStart==old.DenseStart&&
                    q.DenseHardening==old.DenseHardening&&q.TensionStiffness==old.TensionStiffness,"Crush retained");
                Near(Vector3.Distance(m.Node(q.A).Position,m.Node(q.B).Position),
                    Vector3.Distance(source.Node(old.A).Position,source.Node(old.B).Position),1e-6,"Crush geometry");
            }
            var free=m.CreateSolver();
            var launch=new Vector3(.3f,-.2f,1);
            m.Launch(free,launch);
            for(int i=0;i<12;i++)free.Step(Frame,128,Vector3.zero);
            Require((free.Momentum()-launch*1500).magnitude<.1,"Rigid translation momentum");
            for(int i=0;i<m.NodeCount;i++)
                Require((free.Position(i)-m.Node(i).Position-launch*.1f).magnitude<.001,"Rigid translation geometry");
            free.Reset();
            Require(free.Momentum()==Vector3.zero&&Math.Abs(free.EnergyBalanceResidual())<1e-6,"Reset");

            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var coarse=Impact(m,128,Path.Combine(dir,"dense-cabin-wall-128.csv"));
            var fine=Impact(m,256,Path.Combine(dir,"dense-cabin-wall-256.csv"));
            Require(Math.Abs(coarse.work-fine.work)<150,"Crush work refinement");
            Require(Math.Abs(coarse.travel-fine.travel)<.01,"Front displacement refinement");
            Debug.Log($"VECTOR LAB DENSE CABIN PASS | 43 nodes / 173 beams | crush {coarse.work:F2}/{fine.work:F2} J | residual {coarse.error:P3}/{fine.error:P3}");
        }
        private static (double work,double travel,double error) Impact(DenseCabinChassis m,int substeps,string path)
        {
            var s=m.CreateSolver(true);m.Launch(s,Vector3.forward*3);
            double initial=s.AppliedImpulseWork,peak=0,travel=0;
            Vector3 momentum=s.Momentum();
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,front_crush_m,crush_work_j,energy_residual_j,momentum_error_ns,max_penetration_m");
                for(int i=0;i<=24;i++)
                {
                    double compression=0;
                    for(int j=0;j<m.CrushCount;j++)compression=Math.Max(compression,s.CrushCompression(j));
                    travel=Math.Max(travel,compression);
                    double residual=s.EnergyBalanceResidual();
                    peak=Math.Max(peak,Math.Abs(residual)/initial);
                    double pError=(s.Momentum()-momentum-s.ExternalContactImpulse).magnitude;
                    double penetration=s.MaximumContactPenetration();
                    Require(pError<2&&penetration<.001,"Dense impact contact envelope");
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{compression:R},{s.CrushAbsorbedWork():R},{residual:R},{pError:R},{penetration:R}"));
                    if(i<24)s.Step(Frame,substeps,Vector3.zero);
                }
            }
            Require(s.ContactImpulseCount>0&&s.CrushAbsorbedWork()>1000&&s.CrushAbsorbedWork()<initial&&
                peak<.03,"Dense frontal energy envelope");
            for(int i=0;i<s.BeamCount;i++)Require(!s.IsBroken(i),"Unexpected fracture at 3 m/s");
            for(int ring=0;ring<5;ring++)for(int j=0;j<6;j+=2)
            {
                Vector3 a=s.Position(ring*7+j),b=s.Position(ring*7+j+1);
                Require(Math.Abs(a.x+b.x)<.005&&Math.Abs(a.y-b.y)<.005&&Math.Abs(a.z-b.z)<.005,"Dense mirror symmetry");
            }
            return(s.CrushAbsorbedWork(),travel,peak);
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
