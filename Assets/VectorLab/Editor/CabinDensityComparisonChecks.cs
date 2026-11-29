using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class CabinDensityComparisonChecks
    {
        internal static void Run()
        {
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var coarse=new CabinLinearResponse(false);var dense=new CabinLinearResponse(true);
            var matched=new CabinLinearResponse(true,true);
            var modes=new[]{CabinLinearResponse.LoadCase.Axial,CabinLinearResponse.LoadCase.Bending,CabinLinearResponse.LoadCase.Torsion};
            double[] oldK={3101495.47,265967.20,852497.57},newK={2707605.58,209360.45,959207.76};
            using(var csv=new StreamWriter(Path.Combine(dir,"cabin-density-stiffness.csv")))
            {
                csv.WriteLine("mode,load,coarse_stiffness,dense_stiffness,ratio,coarse_displacement,dense_displacement,coarse_force_residual,dense_force_residual,matched_stiffness,matched_ratio,matched_residual");
                for(int i=0;i<modes.Length;i++)
                {
                    var a=coarse.Solve(modes[i],100);var b=dense.Solve(modes[i],100);
                    Near(a.Stiffness,oldK[i],oldK[i]*.015,"Coarse independent tangent reference");
                    Near(b.Stiffness,newK[i],newK[i]*.015,"Dense independent tangent reference");
                    var fitted=matched.Solve(modes[i],100);
                    Near(fitted.Stiffness,a.Stiffness,a.Stiffness*.005,"Matched tangent tolerance");
                    Require(Math.Abs(fitted.Stiffness/a.Stiffness-1)<Math.Abs(b.Stiffness/a.Stiffness-1),"Calibration improvement");
                    foreach(var x in new[]{a,b,fitted})
                    {
                        Require(x.Residual<1e-5&&x.MaxDisplacement<.003,"Linear solve residual/small displacement");
                        Near(x.Energy,50*x.Displacement,1e-7,"Work energy identity");
                    }
                    var doubled=dense.Solve(modes[i],200);
                    Near(doubled.Displacement,2*b.Displacement,1e-9,"Linear load scaling");
                    Near(doubled.Energy,4*b.Energy,1e-7,"Quadratic energy scaling");
                    csv.WriteLine(FormattableString.Invariant($"{modes[i]},100,{a.Stiffness:R},{b.Stiffness:R},{b.Stiffness/a.Stiffness:R},{a.Displacement:R},{b.Displacement:R},{a.Residual:R},{b.Residual:R},{fitted.Stiffness:R},{fitted.Stiffness/a.Stiffness:R},{fitted.Residual:R}"));
                    Debug.Log($"VECTOR LAB CABIN TANGENT | {modes[i]} | {a.Stiffness:F2} -> {b.Stiffness:F2} | ratio {b.Stiffness/a.Stiffness:F4} | matched {fitted.Stiffness:F2} ratio {fitted.Stiffness/a.Stiffness:F4}");
                }
            }
            using(var csv=new StreamWriter(Path.Combine(dir,"cabin-density-impact.csv")))
            {
                csv.WriteLine("model,speed_m_s,substeps,crush_work_j,peak_crush_m,cabin_strain,relative_residual,peak_momentum_error_ns");
                foreach(float speed in new[]{3f,4f})
                {
                    var baseline=Impact(false,speed,csv);
                    Impact(true,speed,csv);
                    var calibrated=Impact(true,speed,csv,true);
                    Require(Math.Abs(calibrated.work-baseline.work)<baseline.work*.05,
                        "Reference-matched frontal crush work difference");
                    Require(Math.Abs(calibrated.compression-baseline.compression)<.02,
                        "Reference-matched frontal compression difference");
                }
            }
            Debug.Log("VECTOR LAB CABIN DENSITY COMPARISON PASS | linear tangent and matched frontal fixtures");
        }

        private static (double work,double compression) Impact(bool dense,float speed,StreamWriter csv,bool referenceMatched=false)
        {
            var a=new RefinedChassis();var b=new DenseCabinChassis(referenceMatched);
            string label=referenceMatched?"dense-matched":dense?"dense":"coarse";
            int count=dense?b.NodeCount:a.NodeCount;
            int nb=dense?b.BeamCount:a.BeamCount,nd=dense?b.BendCount:a.BendCount,nc=dense?b.CrushCount:a.CrushCount;
            var nodes=new NodeBeamSolver.NodeSpec[count];var beams=new NodeBeamSolver.BeamSpec[nb];
            var bends=new NodeBeamSolver.BendSpec[nd];var crush=new NodeBeamSolver.CrushSpec[nc];
            for(int i=0;i<count;i++)nodes[i]=dense?b.Node(i):a.Node(i);
            for(int i=0;i<nb;i++)beams[i]=dense?b.Beam(i):a.Beam(i);
            for(int i=0;i<nd;i++)bends[i]=dense?b.Bend(i):a.Bend(i);
            for(int i=0;i<nc;i++)crush[i]=dense?b.Crush(i):a.Crush(i);
            var s=new NodeBeamSolver(nodes,beams,bendSpecs:bends,compressionSpecs:crush,
                contactPlanes:new[]{new StaticPlaneContact(Vector3.back,-2.35f,0)},
                selfContactSettings:new SelfContactSettings(iterations:4),trackEnergy:true,constrainRestingContact:true);
            for(int i=0;i<count;i++)s.ApplyImpulse(i,Vector3.forward*(speed*nodes[i].Mass));
            Vector3 momentum=s.Momentum();double energy=s.AppliedImpulseWork;
            double peak=0,compression=0,strain=0,pError=0;
            int cabin=dense?35:21;
            for(int frame=0;frame<=24;frame++)
            {
                peak=Math.Max(peak,Math.Abs(s.EnergyBalanceResidual())/energy);
                pError=Math.Max(pError,(s.Momentum()-momentum-s.ExternalContactImpulse).magnitude);
                for(int i=0;i<nc;i++)compression=Math.Max(compression,s.CrushCompression(i));
                for(int i=0;i<nb;i++)
                {
                    Require(!s.IsBroken(i),"Unexpected matched-impact fracture");
                    if(beams[i].A<cabin&&beams[i].B<cabin)
                        strain=Math.Max(strain,Math.Abs(Vector3.Distance(s.Position(beams[i].A),s.Position(beams[i].B))/s.OriginalLength(i)-1));
                }
                Require(s.MaximumContactPenetration()<.001,"Matched impact penetration");
                if(frame<24)s.Step(1f/120,128,Vector3.zero);
            }
            Require(peak<.03&&pError<2&&s.ContactImpulseCount>0&&s.CrushAbsorbedWork()>1000&&
                s.CrushAbsorbedWork()<energy,"Matched impact energy/momentum envelope");
            csv.WriteLine(FormattableString.Invariant($"{label},{speed:R},128,{s.CrushAbsorbedWork():R},{compression:R},{strain:R},{peak:R},{pError:R}"));
            Debug.Log($"VECTOR LAB CABIN MATCHED IMPACT | {label} {speed:F0} m/s | crush {s.CrushAbsorbedWork():F2} J | compression {compression:F5} m | cabin strain {strain:P3} | residual {peak:P3}");
            return(s.CrushAbsorbedWork(),compression);
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
