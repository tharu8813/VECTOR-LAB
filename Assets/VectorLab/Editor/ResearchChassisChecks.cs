using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class ResearchChassisChecks
    {
        private const float Step=1f/120f;
        private const int Substeps=32;
        private static readonly ResearchChassis.Zone Front=ResearchChassis.Zone.FrontCrush;
        private static readonly ResearchChassis.Zone Rear=ResearchChassis.Zone.RearCrush;

        internal static void Run()
        {
            var model=new ResearchChassis(retained:false);
            Require(model.NodeCount==20&&model.BeamCount==62&&model.CrushCount==8&&model.TotalMass==1500,
                "Chassis topology or mass mismatch.");
            var pairs=new HashSet<long>();
            for(int i=0;i<model.BeamCount;i++)
            {
                var b=model.Beam(i);
                Require(pairs.Add(Key(b.A,b.B)),"Duplicate structural beam");
            }
            for(int i=0;i<model.CrushCount;i++)
            {
                var c=model.Crush(i);
                Require(pairs.Add(Key(c.A,c.B)),"Parallel axial/crush path");
            }
            var free=model.CreateSolver();
            model.Launch(free,4);
            for(int i=0;i<12;i++) free.Step(Step,Substeps,Vector3.zero);
            Near(free.Momentum().z,6000,1,"Free momentum");
            Near(free.MechanicalEnergy(),12000,2,"Free translation energy");
            Require(free.CrushAbsorbedWork()<.01&&model.CabinMaxAbsStrain(free)<1e-4,"Free translation damaged body");
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var front=Impact(model,false,4,Path.Combine(dir,"chassis-front-4.csv"));
            var rear=Impact(model,true,4,Path.Combine(dir,"chassis-rear-4.csv"));
            var faster=Impact(model,false,6,Path.Combine(dir,"chassis-front-6.csv"));
            Near(model.MeanPermanentCrush(front,Front),.23499,.004,"Front reference crush");
            Near(model.MeanPermanentCrush(rear,Rear),model.MeanPermanentCrush(front,Front),.002,"Mirror crush");
            Near(model.ZoneCrushWork(front,Front),model.ZoneCrushWork(rear,Rear),50,"Mirror absorbed work");
            Require(model.ZoneCrushWork(front,Rear)<10&&model.ZoneCrushWork(rear,Front)<10,
                "Opposite crush zone unexpectedly yielded.");
            Require(model.MeanPermanentCrush(faster,Front)>model.MeanPermanentCrush(front,Front)+.12,
                "Higher-speed impact did not increase crush.");
            faster.Reset();
            Require(faster.CrushAbsorbedWork()==0&&faster.TotalContactKineticLoss==0&&
                faster.MechanicalEnergy()<1e-6,"Chassis reset");
            Debug.Log($"VECTOR LAB RESEARCH CHASSIS PASS | front {model.MeanPermanentCrush(front,Front):F3} m | {model.ZoneCrushWork(front,Front):F1} J");
        }

        private static NodeBeamSolver Impact(ResearchChassis model,bool rear,float speed,string path)
        {
            var solver=model.CreateSolver(true,rear);
            model.Launch(solver,speed,rear);
            double initial=.5*model.TotalMass*speed*speed;
            float initialMomentum=(rear?-1:1)*model.TotalMass*speed;
            double prior=0,peakError=0,peakStrain=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,front_crush_m,rear_crush_m,front_work_j,rear_work_j,cabin_max_abs_strain,mechanical_j,contact_loss_j,external_impulse_z_ns,energy_residual_j");
                for(int i=0;i<=96;i++)
                {
                    double work=solver.CrushAbsorbedWork();
                    double residual=solver.MechanicalEnergy()+work+solver.TotalContactKineticLoss-initial;
                    peakError=Math.Max(peakError,Math.Abs(residual)/initial);
                    peakStrain=Math.Max(peakStrain,model.CabinMaxAbsStrain(solver));
                    Require(work>=prior-1e-6,"Nonmonotonic crush work");prior=work;
                    Near(solver.Momentum().z,initialMomentum+solver.ExternalContactImpulse.z,5,"Wall momentum ledger");
                    for(int j=0;j<solver.BeamCount;j++)
                        Require(!solver.IsBroken(j),"Unexpected structural fracture in low-speed fixture");
                    csv.WriteLine(FormattableString.Invariant($"{i*Step:R},{model.MeanPermanentCrush(solver,Front):R},{model.MeanPermanentCrush(solver,Rear):R},{model.ZoneCrushWork(solver,Front):R},{model.ZoneCrushWork(solver,Rear):R},{model.CabinMaxAbsStrain(solver):R},{solver.MechanicalEnergy():R},{solver.TotalContactKineticLoss:R},{solver.ExternalContactImpulse.z:R},{residual:R}"));
                    if(i<96) solver.Step(Step,Substeps,Vector3.zero);
                }
            }
            Require(peakError<.04&&peakStrain<.01,"Low-speed chassis energy or strain envelope");
            Require(solver.ContactImpulseCount>0&&solver.CrushAbsorbedWork()>initial*.7,"Crush impact not exercised");
            return solver;
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tolerance,string message)
        { Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}"); }
        private static void Require(bool ok,string message)
        { if(!ok) throw new InvalidOperationException(message); }
    }
}
