using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PowertrainChassisChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            var model=new PowertrainChassis();
            Require(model.NodeCount==33&&model.BeamCount==127&&model.BendCount==9&&model.CrushCount==8,"Powertrain topology");
            double mass=0;int mounts=0;var pairs=new HashSet<long>();
            for(int i=0;i<model.NodeCount;i++){mass+=model.Node(i).Mass;Require(!model.Node(i).Fixed,"Unexpected support");}
            Near(mass,1500,.001,"Mass redistribution");
            for(int i=0;i<model.BeamCount;i++)
            {var b=model.Beam(i);Require(pairs.Add(Key(b.A,b.B)),"Duplicate beam");if(model.IsMount(i))mounts++;}
            for(int i=0;i<model.CrushCount;i++)
            {var c=model.Crush(i);Require(pairs.Add(Key(c.A,c.B)),"Parallel crush path");}
            Require(mounts==8,"Mount count");
            var free=model.CreateSolver();
            var com=model.CenterOfMass(free);
            Near(com.y,.77912,1e-5,"COM height");
            Near(com.z,.224,1e-5,"COM longitudinal offset");
            Near(model.EngineApproach(free),0,1e-5,"Initial approach");
            // Compare against independent point-mass inertia sum.
            double inertia=0;
            for(int i=0;i<model.NodeCount;i++)
            {
                var n=model.Node(i);double x=n.Position.x-com.x,y=n.Position.y-com.y;
                inertia+=n.Mass*(x*x+y*y);
            }
            Near(model.MomentOfInertia(free,Vector3.forward),inertia,.01,"Roll inertia");
            free.ApplyImpulse(PowertrainChassis.Engine,Vector3.forward*140);
            for(int i=0;i<48;i++)free.Step(Step,128,Vector3.zero);
            Near(free.Momentum().z,140,.2,"Mount transfers impulse");
            Require(free.Velocity(14).z>.01&&free.AxialDampingLoss>10&&model.BrokenMounts(free)==0,"Free mount response");
            Require(Math.Abs(free.EnergyBalanceResidual())<2,"Free mount energy ledger");

            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var low=Impact(model,3,Path.Combine(dir,"powertrain-front-3.csv"));
            var high=Impact(model,4,Path.Combine(dir,"powertrain-front-4.csv"));
            Near(low.Approach,.024816,.007,"Low engine approach");
            Near(high.Approach,.046940,.009,"High engine approach");
            Require(high.Approach>low.Approach+.008&&high.Crush>low.Crush*1.5,"Speed sensitivity");
            Near(high.Crush,9845.39,350,"High crush work");
            MountFracture(model);
            Debug.Log($"VECTOR LAB POWERTRAIN CHASSIS PASS | engine approach {low.Approach:F4}/{high.Approach:F4} m | roll inertia {inertia:F2}");
        }
        private static (double Approach,double Crush) Impact(PowertrainChassis model,float speed,string path)
        {
            var s=model.CreateSolver(true);model.Launch(s,speed);
            double initial=.5*1500*speed*speed,peak=0,residual=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,engine_approach_m,max_intact_mount_strain,broken_mounts,com_z_m,mechanical_j,crush_work_j,damping_j,plastic_j,fracture_j,contact_loss_j,ledger_residual_j,external_impulse_z_ns");
                for(int i=0;i<=48;i++)
                {
                    double approach=model.EngineApproach(s),error=s.EnergyBalanceResidual();
                    peak=Math.Max(peak,approach);residual=Math.Max(residual,Math.Abs(error));
                    Require((s.Momentum()-Vector3.forward*(1500*speed)-s.ExternalContactImpulse).magnitude<20,"Powertrain momentum ledger");
                    Require(s.MaximumContactPenetration()<1e-4f,"Powertrain penetration");
                    for(int j=0;j<s.BeamCount;j++)Require(!s.IsBroken(j),"Unexpected low-speed fracture");
                    csv.WriteLine(FormattableString.Invariant($"{i*Step:R},{approach:R},{model.MaxMountStrain(s):R},{model.BrokenMounts(s)},{model.CenterOfMass(s).z:R},{s.MechanicalEnergy():R},{s.CrushAbsorbedWork():R},{s.AxialDampingLoss:R},{s.AxialPlasticLoss:R},{s.FractureEnergyLoss:R},{s.TotalContactKineticLoss:R},{error:R},{s.ExternalContactImpulse.z:R}"));
                    if(i<48)s.Step(Step,128,Vector3.zero);
                }
            }
            Require(s.ContactImpulseCount>0&&s.StaticConstraintCount>0&&residual<initial*.015,"Powertrain contact/energy envelope");
            double work=s.CrushAbsorbedWork();s.Reset();
            Require(model.BrokenMounts(s)==0&&Math.Abs(model.EngineApproach(s))<1e-5&&
                s.CrushAbsorbedWork()==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Powertrain reset");
            return(peak,work);
        }
        // Isolate a production research mount spec and verify its existing
        // axial strain fracture law, without claiming full-chassis detachment.
        private static void MountFracture(PowertrainChassis model)
        {
            int index=0;while(!model.IsMount(index))index++;
            var b=model.Beam(index);
            float length=Vector3.Distance(model.Node(b.A).Position,model.Node(b.B).Position);
            var s=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,20,true),
                new NodeBeamSolver.NodeSpec(Vector3.right*length,140)},
                new[]{new NodeBeamSolver.BeamSpec(0,1,b.Stiffness,b.Damping,b.YieldStrain,b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain)},trackEnergy:true);
            s.ApplyImpulse(1,Vector3.right*(140*30));
            for(int i=0;i<12;i++)s.Step(Step,128,Vector3.zero);
            Require(s.IsBroken(0)&&s.FractureEnergyLoss>1000,"Isolated mount fracture");
            Require(Math.Abs(s.EnergyBalanceResidual())<200,"Mount fracture ledger");
            s.Reset();Require(!s.IsBroken(0)&&s.FractureEnergyLoss==0,"Mount fracture reset");
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
