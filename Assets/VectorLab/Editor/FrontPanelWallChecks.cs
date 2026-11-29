using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;
using Panel=VectorLab.Research.FrontPanelChassis.Panel;

namespace VectorLab
{
    internal static class FrontPanelWallChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly double Work,Compression,Strain,Residual,Raw,First,BumperImpulse,TotalImpulse;
            public Result(double work,double compression,double strain,double residual,double raw,double first,double bumper,double total)
            {Work=work;Compression=compression;Strain=strain;Residual=residual;Raw=raw;First=first;BumperImpulse=bumper;TotalImpulse=total;}
        }
        internal static void Run()
        {
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var dense=new DenseCabinChassis(referenceMatched:true);
            var full=new FrontPanelChassis();
            using(var summary=new StreamWriter(Path.Combine(dir,"front-wall-summary.csv")))
            {
                summary.WriteLine("model,speed_m_s,substeps,crush_work_j,peak_compression_m,peak_cabin_strain,peak_adjusted_relative,peak_raw_relative,first_contact_s,bumper_wall_impulse_ns,total_wall_impulse_ns");
                foreach(float speed in new[]{3f,4f})
                {
                    var bare=RunCase(dense,full,"bare",speed,128,dir,summary);
                    var clad=RunCase(dense,full,"clad",speed,128,dir,summary);
                    var fine=RunCase(dense,full,"clad",speed,256,dir,summary);
                    Near(clad.Work,fine.Work,Math.Max(150,clad.Work*.05),"Clad crush work refinement");
                    Near(clad.Compression,fine.Compression,.02,"Clad compression refinement");
                    Require(clad.BumperImpulse>10&&fine.BumperImpulse>10,"Bumper must receive wall impulse");
                    Debug.Log($"VECTOR LAB FRONT WALL COMPARISON | {speed:F0} m/s | clad/bare work {clad.Work/bare.Work:F4} | compression {clad.Compression/bare.Compression:F4} | cabin strain {clad.Strain/bare.Strain:F4}");
                }
                // Same clothed geometry and external radii, internal
                // contacts disabled. Diagnostic only; not a pass-through
                // prevention claim for this control.
                RunCase(dense,full,"clad-open",4,128,dir,summary);
            }
            Debug.Log("VECTOR LAB FRONT WALL PASS | equal leading clearance, external impulse partition and refinement");
        }
        private static NodeBeamSolver Bare(DenseCabinChassis m)
        {
            var nodes=new NodeBeamSolver.NodeSpec[m.NodeCount];var beams=new NodeBeamSolver.BeamSpec[m.BeamCount];
            var bends=new NodeBeamSolver.BendSpec[m.BendCount];var crush=new NodeBeamSolver.CrushSpec[m.CrushCount];
            for(int i=0;i<nodes.Length;i++)nodes[i]=m.Node(i);
            for(int i=0;i<beams.Length;i++)beams[i]=m.Beam(i);
            for(int i=0;i<bends.Length;i++)bends[i]=m.Bend(i);
            for(int i=0;i<crush.Length;i++)crush[i]=m.Crush(i);
            float leading=float.NegativeInfinity;
            foreach(var n in nodes)leading=Mathf.Max(leading,n.Position.z+n.Radius);
            return new NodeBeamSolver(nodes,beams,bendSpecs:bends,compressionSpecs:crush,
                contactPlanes:new[]{new StaticPlaneContact(Vector3.back,-(leading+.15f),0)},
                trackEnergy:true,constrainRestingContact:true);
        }
        private static Result RunCase(DenseCabinChassis dense,FrontPanelChassis full,string mode,
            float speed,int substeps,string dir,StreamWriter summary)
        {
            bool bare=mode=="bare",guarded=mode=="clad";
            var s=bare?Bare(dense):full.CreateSolver(internalContact:guarded,frontalWall:true);
            Require(s.FaceContactCount==(guarded?252:0),"Wall face topology");
            for(int i=0;i<s.NodeCount;i++)
                s.ApplyImpulse(i,Vector3.forward*(speed*(bare?dense.Node(i).Mass:full.Node(i).Mass)));
            double energy=s.AppliedImpulseWork,peak=0,raw=0,compression=0,strain=0,first=-1;
            double hoodDent=0,bumperDent=0,minBumperGap=.18;
            Vector3 p0=s.Momentum();
            double bumperImpulse=0,totalImpulse=0;
            using(var csv=new StreamWriter(Path.Combine(dir,$"front-wall-{mode}-{speed:F0}-{substeps}.csv")))
            {
                csv.WriteLine("time_s,crush_work_j,peak_compression_m,cabin_strain,hood_dent_m,bumper_dent_m,bumper_gap_m,bumper_wall_ns,other_skin_wall_ns,skeleton_wall_ns,external_wall_ns,face_hits,plastic_j,fracture_j,ledger_j,raw_j,momentum_error_ns,penetration_m");
                // 0.30 s from launch gives >=0.25 s after first contact.
                for(int frame=0;frame<=36;frame++)
                {
                    double e=s.EnergyBalanceResidual(),unadjusted=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/energy);raw=Math.Max(raw,Math.Abs(unadjusted)/energy);
                    double error=(s.Momentum()-p0-s.ExternalContactImpulse).magnitude;
                    double penetration=s.MaximumContactPenetration();
                    for(int i=0;i<s.CrushCount;i++)compression=Math.Max(compression,s.CrushCompression(i));
                    for(int i=0;i<s.BeamCount;i++)
                    {
                        var b=bare?dense.Beam(i):full.Beam(i);
                        if(b.A<35&&b.B<35)
                            strain=Math.Max(strain,Math.Abs(Vector3.Distance(s.Position(b.A),s.Position(b.B))/s.OriginalLength(i)-1));
                        Require(!s.IsBroken(i),"Unexpected low-speed frontal fracture");
                    }
                    if(!bare)
                    {
                        hoodDent=Math.Max(hoodDent,full.Dent(s,Panel.Hood));
                        bumperDent=Math.Max(bumperDent,full.Dent(s,Panel.Bumper));
                        minBumperGap=Math.Min(minBumperGap,full.CenterGap(s,Panel.Bumper));
                    }
                    double other=0,skeleton=0;bumperImpulse=0;
                    for(int i=0;i<s.NodeCount;i++)
                    {
                        double impulse=-(s.NodeStaticImpulse(i)+s.NodeConstraintImpulse(i)).z;
                        if(i<43)skeleton+=impulse;
                        else if(i>=FrontPanelChassis.Start(Panel.Bumper))bumperImpulse+=impulse;
                        else other+=impulse;
                    }
                    totalImpulse=-s.ExternalContactImpulse.z;
                    Require(Math.Abs(skeleton+other+bumperImpulse-totalImpulse)<2,"Wall impulse partition");
                    if(first<0&&s.ContactImpulseCount>0)first=s.ElapsedTime;
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{s.CrushAbsorbedWork():R},{compression:R},{strain:R},{hoodDent:R},{bumperDent:R},{minBumperGap:R},{bumperImpulse:R},{other:R},{skeleton:R},{totalImpulse:R},{s.FaceContactImpulseCount},{s.AxialPlasticLoss:R},{s.FractureEnergyLoss:R},{e:R},{unadjusted:R},{error:R},{penetration:R}"));
                    Require(error<3&&penetration<.002,"Wall momentum/penetration envelope");
                    if(frame<36)s.Step(Step,substeps,Vector3.zero);
                }
            }
            double work=s.CrushAbsorbedWork();
            summary.WriteLine(FormattableString.Invariant($"{mode},{speed:R},{substeps},{work:R},{compression:R},{strain:R},{peak:R},{raw:R},{first:R},{bumperImpulse:R},{totalImpulse:R}"));
            summary.Flush();
            Debug.Log($"VECTOR LAB FRONT WALL | {mode} | {speed:F0} m/s {substeps} | work {work:F2} J | compression {compression:F5} m | strain {strain:P3} | bumper impulse {bumperImpulse:F2}/{totalImpulse:F2} N*s | gap {minBumperGap:F5} m | ledger {peak:P3} | raw {raw:P3}");
            Near(first,.15/speed,Step+.001,"Leading contact timing");
            Require(peak<.05&&raw<.05&&work>100&&work<energy&&totalImpulse>100,"Wall energy/contact envelope");
            if(!bare)Require(bumperImpulse>0,"Front panel wall contact");
            var result=new Result(work,compression,strain,peak,raw,first,bumperImpulse,totalImpulse);
            s.Reset();Require(s.ContactImpulseCount==0&&s.FaceContactImpulseCount==0&&
                s.ExternalContactImpulse==Vector3.zero&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Wall reset");
            return result;
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
