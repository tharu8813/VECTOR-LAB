using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class RefinedCabinChecks
    {
        private const float Step=1f/120f;
        private const int Substeps=64;
        private readonly struct Result
        {
            public readonly double Peak,Residual,PillarPlastic,RoofPlastic,Kinetic;
            public Result(double peak,double residual,double pillar,double roof,double kinetic)
            {Peak=peak;Residual=residual;PillarPlastic=pillar;RoofPlastic=roof;Kinetic=kinetic;}
        }

        internal static void Run()
        {
            var model=new RefinedCabin();
            Require(model.NodeCount==21&&model.BeamCount==73&&model.BendCount==9,"Cabin topology");
            float mass=0;int supports=0;var pairs=new HashSet<long>();
            for(int i=0;i<model.NodeCount;i++){mass+=model.Node(i).Mass;if(model.Node(i).Fixed)supports++;}
            Require(mass==1200&&supports==6,"Cabin mass/supports");
            for(int i=0;i<model.BeamCount;i++)
            {
                var b=model.Beam(i);
                Require(pairs.Add(((long)Math.Min(b.A,b.B)<<32)|(uint)Math.Max(b.A,b.B)),"Duplicate cabin beam");
            }
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var light=Load(model,false,true,5000,Path.Combine(dir,"cabin-side-left-5kn.csv"));
            var left=Load(model,false,true,10000,Path.Combine(dir,"cabin-side-left-10kn.csv"));
            var right=Load(model,false,false,10000,Path.Combine(dir,"cabin-side-right-10kn.csv"));
            var roof=Load(model,true,true,10000,Path.Combine(dir,"cabin-roof-10kn.csv"));
            Near(light.Peak,.1142,.012,"Light pillar deflection");
            Near(left.Peak,.1778,.015,"Pillar peak");
            Near(left.Residual,.1162,.02,"Pillar residual");
            Near(left.PillarPlastic,.0200,.005,"Pillar plastic length");
            Require(left.Peak>light.Peak+.04&&left.Residual>light.Residual+.04,"Load dependence");
            Near(left.Peak,right.Peak,.003,"Pillar mirror peak");
            Near(left.Residual,right.Residual,.004,"Pillar mirror residual");
            Near(roof.Peak,.2223,.02,"Roof peak");
            Near(roof.Residual,.0625,.025,"Roof residual");
            Require(roof.RoofPlastic>.002&&roof.Residual>.025,"Roof yielding not exercised");
            Debug.Log($"VECTOR LAB REFINED CABIN PASS | pillar {left.Peak:F4}/{left.Residual:F4} m | roof {roof.Peak:F4}/{roof.Residual:F4} m");
        }

        private static Result Load(RefinedCabin model,bool roof,bool left,float force,string path)
        {
            var s=model.CreateSolver(trackEnergy:true);
            int target=roof?RefinedCabin.RoofMiddle(1):RefinedCabin.PillarMiddle(1,left);
            Vector3 direction=roof?Vector3.down:left?Vector3.right:Vector3.left;
            double peak=0,residual=0,peakLedger=0,peakWork=0;
            // 0-.25 s ramp, .25-.5 hold, .5-.75 unload, then settle to 2 s.
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,applied_force_n,target_deflection_m,pillar_rest_change_m,roof_rest_change_m,kinetic_j,mechanical_j,load_work_j,damping_loss_j,plastic_loss_j,fracture_loss_j,ledger_residual_j");
                for(int frame=0;frame<=240;frame++)
                {
                    float t=frame*Step;
                    float scale=t<.25f?t/.25f:t<.5f?1:t<.75f?(.75f-t)/.25f:0;
                    residual=roof?model.RoofDrop(s,1):model.InwardDisplacement(s,1,left);
                    peak=Math.Max(peak,residual);
                    peakLedger=Math.Max(peakLedger,Math.Abs(s.EnergyBalanceResidual()));
                    peakWork=Math.Max(peakWork,Math.Abs(s.AppliedLoadWork));
                    for(int i=0;i<model.NodeCount;i++)
                        if(model.Node(i).Fixed) Require(s.Position(i)==model.Node(i).Position,"Floor support moved");
                    for(int i=0;i<model.BeamCount;i++) Require(!s.IsBroken(i),"Unexpected cabin fracture");
                    csv.WriteLine(FormattableString.Invariant($"{t:R},{force*scale:R},{residual:R},{model.MaxPermanentLengthChange(s,RefinedCabin.Region.Pillar):R},{model.MaxPermanentLengthChange(s,RefinedCabin.Region.Roof):R},{model.KineticEnergy(s):R},{s.MechanicalEnergy():R},{s.AppliedLoadWork:R},{s.AxialDampingLoss:R},{s.AxialPlasticLoss:R},{s.FractureEnergyLoss:R},{s.EnergyBalanceResidual():R}"));
                    if(frame<240)
                    {
                        // Vary load inside the frame, matching the reference ramp.
                        for(int sub=0;sub<Substeps;sub++)
                        {
                            float time=t+sub*Step/Substeps;
                            float factor=time<.25f?time/.25f:time<.5f?1:time<.75f?(.75f-time)/.25f:0;
                            s.SetLoad(target,direction*(force*factor));
                            s.Step(Step/Substeps,1,Vector3.zero);
                        }
                    }
                }
            }
            double pillar=model.MaxPermanentLengthChange(s,RefinedCabin.Region.Pillar);
            double roofPlastic=model.MaxPermanentLengthChange(s,RefinedCabin.Region.Roof);
            double kinetic=model.KineticEnergy(s);
            Require(kinetic<10&&residual>0&&peak>residual,"Unloaded deformation/settling envelope");
            Require(s.AppliedLoadWork>0&&s.AxialDampingLoss>0&&s.AxialPlasticLoss>0&&s.FractureEnergyLoss==0&&
                peakLedger<Math.Max(2,peakWork*.02),"Cabin energy ledger envelope");
            s.Reset();
            Require(model.MaxPermanentLengthChange(s,RefinedCabin.Region.Pillar)==0&&
                model.MaxPermanentLengthChange(s,RefinedCabin.Region.Roof)==0&&s.MechanicalEnergy()<1e-6,"Cabin reset");
            return new Result(peak,residual,pillar,roofPlastic,kinetic);
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
