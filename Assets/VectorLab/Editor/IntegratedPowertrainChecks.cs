using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class IntegratedPowertrainChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly double Work,Compression,Gap,Mount,Residual,FasciaImpulse,FasciaLoss,WallImpulse;
            public readonly long FasciaHits;
            public readonly int Broken;
            public Result(double work,double compression,double gap,double mount,double residual,
                double fasciaImpulse,double fasciaLoss,double wallImpulse,long fasciaHits,int broken)
            {Work=work;Compression=compression;Gap=gap;Mount=mount;Residual=residual;FasciaImpulse=fasciaImpulse;FasciaLoss=fasciaLoss;WallImpulse=wallImpulse;FasciaHits=fasciaHits;Broken=broken;}
        }
        internal static void Run()
        {
            var m=new IntegratedPowertrainChassis();var body=new FrontPanelChassis();
            Require(m.NodeCount==106&&m.BeamCount==454&&m.BendCount==45&&m.CrushCount==8,"Integrated topology");
            double[] mass=new double[5];int mounts=0,attachments=0;var pairs=new HashSet<long>();
            for(int i=0;i<m.NodeCount;i++)
            {
                var n=m.Node(i);Require(!n.Fixed&&n.Mass>0,"Mobile mass");
                mass[i<43?0:i<88?1:i<90?2:i<98?3:4]+=n.Mass;
                if(i<88)Near(n.Mass,body.Node(i).Mass*(i<43?IntegratedPowertrainChassis.SkeletonScale:1),.00001,"Mass redistribution");
            }
            Near(mass[0],1192.5,.002,"Skeleton mass");Near(mass[1],67.5,.001,"Skin mass");
            Near(mass[2],40,.001,"Subframe mass");Near(mass[3],140,.001,"Engine mass");Near(mass[4],60,.001,"Transmission mass");
            Near(mass[0]+mass[1]+mass[2]+mass[3]+mass[4],1500,.002,"Vehicle mass");
            for(int i=0;i<m.BeamCount;i++)
            {
                var b=m.Beam(i);Require(pairs.Add(Key(b.A,b.B)),"Duplicate beam");
                if(i<body.BeamCount)
                {
                    var q=body.Beam(i);
                    Require(b.A==q.A&&b.B==q.B&&b.Stiffness==q.Stiffness&&b.Damping==q.Damping&&
                        b.BreakStrain==q.BreakStrain&&b.YieldStrain==q.YieldStrain&&
                        b.PlasticRate==q.PlasticRate&&b.MaxPlasticStrain==q.MaxPlasticStrain&&b.TensionOnly==q.TensionOnly,"Body beams changed");
                }
                if(m.IsMount(i))mounts++;if(m.IsEngineAttachment(i))attachments++;
            }
            for(int i=0;i<m.CrushCount;i++)
            {
                var b=m.Crush(i);var q=body.Crush(i);
                Require(pairs.Add(Key(b.A,b.B))&&b.A==q.A&&b.B==q.B&&b.Elastic==q.Elastic&&b.Yield==q.Yield&&
                    b.Hardening==q.Hardening&&b.Stroke==q.Stroke&&b.DenseStart==q.DenseStart&&
                    b.DenseHardening==q.DenseHardening&&b.TensionStiffness==q.TensionStiffness,"Crush retained");
            }
            Require(mounts==8&&attachments==8,"Powertrain attachment counts");
            var s=m.CreateSolver();
            Require(s.FaceContactCount==268&&s.FacePatchCount==53,"Internal skin/firewall topology");
            Near(m.EngineReferenceGap(s),.19,.00001,"Initial firewall gap");
            Near(m.ComponentCenter(s,true).z,1.65,.00001,"Engine center");
            Near(m.ComponentCenter(s,false).z,.65,.00001,"Transmission center");
            Require(m.ReleaseEngine(s)==8&&m.ReleaseEngine(s)==0&&m.EngineAttachmentCount(s)==0,"Engine release");
            for(int i=0;i<m.BeamCount;i++)Require(s.IsBroken(i)==m.IsEngineAttachment(i),"Engine isolation");
            for(int i=90;i<98;i++)s.ApplyImpulse(i,Vector3.forward*m.Node(i).Mass);
            for(int i=0;i<12;i++)s.Step(Step,128,Vector3.zero);
            Require((m.ComponentMomentum(s,true)-Vector3.forward*140).magnitude<.05&&
                m.ComponentMomentum(s,false).magnitude<.01&&Math.Abs(s.EnergyBalanceResidual())<.1,"Released engine momentum");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&s.FractureEnergyLoss==0&&s.FaceContactImpulseCount==0,"Release reset");
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            CheckHood(m,dir);
            CheckUnderbody(m,dir);
            CheckNaturalImpact(m,dir);
            CheckCombinedImpact(m,dir);
            CheckDirectionalImpact(m,dir);
            CheckLongitudinalContact(m,dir);
            CheckMountedFascia(m,dir);
            CheckAsymmetricImpact(m,dir);
            var low=Wall(m,3,128,Path.Combine(dir,"integrated-powertrain-wall-3.csv"));
            var high=Wall(m,4,128,Path.Combine(dir,"integrated-powertrain-wall-4.csv"));
            var fine=Wall(m,4,256,Path.Combine(dir,"integrated-powertrain-wall-4-fine.csv"));
            Require(high.Work>low.Work&&high.Compression>low.Compression,"Impact severity");
            Near(high.Work,fine.Work,Math.Max(150,high.Work*.05),"Crush refinement");
            Near(high.Compression,fine.Compression,.02,"Compression refinement");
            Near(high.Gap,fine.Gap,.015,"Engine gap refinement");
            Near(high.Mount,fine.Mount,.015,"Mount strain refinement");
            Debug.Log($"VECTOR LAB INTEGRATED POWERTRAIN PASS | 106 nodes / 454 beams | work {low.Work:F2}/{high.Work:F2} J | gap {low.Gap:F5}/{high.Gap:F5} m | ledger {high.Residual:P3}/{fine.Residual:P3}");
        }
        private static Result Wall(IntegratedPowertrainChassis m,float speed,int substeps,string path,bool combined=false,bool fascia=false,bool allowNaturalFracture=false)
        {
            Require(!fascia||combined,"Fascia mounted fixture requires other internal contacts");
            var s=m.CreateSolver(frontalWall:true,engineHood:combined,engineUnderbody:combined,engineFascia:fascia);
            Require(s.FaceContactCount==(combined?364:268)+(fascia?64:0),"Wall face topology");
            Require(m.EngineAttachmentCount(s)==8,"Initially mounted frontal powertrain");
            for(int i=0;i<m.NodeCount;i++)s.ApplyImpulse(i,Vector3.forward*(speed*m.Node(i).Mass));
            Vector3 p0=s.Momentum();double energy=s.AppliedImpulseWork;
            double peak=0,raw=0,compression=0,minGap=m.EngineReferenceGap(s),mount=0,first=-1;
            int broken=0;var seen=new bool[s.BeamCount];
            using(var csv=new StreamWriter(path))
            using(var faces=new StreamWriter(Path.ChangeExtension(path,"faces.csv")))
            {
                faces.WriteLine("time_s,family,impulses,sum_normal_impulse_ns,query_impulse_x_ns,query_impulse_y_ns,query_impulse_z_ns,kinetic_loss_j");
                csv.WriteLine("time_s,crush_j,compression_m,engine_gap_m,mount_strain,engine_momentum_z_ns,transmission_momentum_z_ns,engine_face_hits,face_hits,wall_impulse_z_ns,ledger_j,raw_j,momentum_error_ns,penetration_m,broken_beams,engine_attachments,fracture_j");
                for(int frame=0;frame<=36;frame++)
                {
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/energy);raw=Math.Max(raw,Math.Abs(r)/energy);
                    minGap=Math.Min(minGap,m.EngineReferenceGap(s));mount=Math.Max(mount,m.MaxMountStrain(s));
                    for(int i=0;i<s.CrushCount;i++)compression=Math.Max(compression,s.CrushCompression(i));
                    for(int i=0;i<s.BeamCount;i++)
                    {
                        if(!s.IsBroken(i)||seen[i])continue;
                        seen[i]=true;broken++;
                        var failure=s.Failure(i);
                        Require(allowNaturalFracture&&first>=0&&failure.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                            Math.Abs(failure.Strain)>=m.Beam(i).BreakStrain-1e-6,"Unexpected frontal fracture");
                    }
                    double error=(s.Momentum()-p0-s.ExternalContactImpulse).magnitude,penetration=s.MaximumContactPenetration();
                    Require(error<3&&penetration<.002,"Integrated wall momentum/contact");
                    if(first<0&&s.ContactImpulseCount>0)first=s.ElapsedTime;
                    WriteFaceFamilies(s,faces);
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{s.CrushAbsorbedWork():R},{compression:R},{m.EngineReferenceGap(s):R},{m.MaxMountStrain(s):R},{m.ComponentMomentum(s,true).z:R},{m.ComponentMomentum(s,false).z:R},{m.EngineFaceHits(s)},{s.FaceContactImpulseCount},{s.ExternalContactImpulse.z:R},{e:R},{r:R},{error:R},{penetration:R},{broken},{m.EngineAttachmentCount(s)},{s.FractureEnergyLoss:R}"));
                    if(frame<36)s.Step(Step,substeps,Vector3.zero);
                }
            }
            double work=s.CrushAbsorbedWork(),fasciaImpulse=0,fasciaLoss=0,wallImpulse=-s.ExternalContactImpulse.z;
            long fasciaHits=0;
            for(int i=0;i<s.FaceContactCount;i++)
            {
                var spec=s.FaceContactSpec(i);
                if(spec.Node<IntegratedPowertrainChassis.EngineStart||spec.Node>=IntegratedPowertrainChassis.TransmissionStart||spec.Patch!=3)continue;
                fasciaHits+=s.FaceImpulseCount(i);fasciaImpulse+=s.FaceImpulseMagnitude(i);fasciaLoss+=s.FaceKineticLoss(i);
            }
            Require(fascia||(fasciaHits==0&&fasciaImpulse==0&&fasciaLoss==0),"Disabled fascia attribution");
            double fracture=0;for(int i=0;i<s.BeamCount;i++)fracture+=s.Failure(i).EnergyLoss;
            Near(fracture,s.FractureEnergyLoss,.05,"Frontal fracture energy closure");
            Debug.Log($"VECTOR LAB INTEGRATED POWERTRAIN WALL | {speed:F0} m/s {substeps} combined {combined} fascia {fascia} | work {work:F2} J | compression {compression:F5} m | gap {minGap:F5} m | mount {mount:P3} | engine face hits {m.EngineFaceHits(s)} fascia hits {fasciaHits} impulse {fasciaImpulse:F4} Ns loss {fasciaLoss:F4} J wall impulse {wallImpulse:F2} Ns broken {broken} | ledger {peak:P3} | raw {raw:P3}");
            Near(first,.15/speed,Step+.001,"First wall contact");
            Require(work>100&&work<energy&&mount>.0001&&minGap>-.02&&peak<.05&&raw<.05,"Integrated wall envelope");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&s.FaceContactImpulseCount==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Integrated reset");
            return new Result(work,compression,minGap,mount,peak,fasciaImpulse,fasciaLoss,wallImpulse,fasciaHits,broken);
        }
        // Released engine moving upward against the actual deformable hood.
        // Keep other face pairs disabled in the matched open/guarded cases.
        private static void CheckHood(IntegratedPowertrainChassis m,string dir)
        {
            var both=m.CreateSolver(engineHood:true);
            Require(both.FaceContactCount==332&&both.FacePatchCount==61,"Independent firewall/hood patch groups");
            var open=Hood(m,false,128,Path.Combine(dir,"engine-hood-open.csv"));
            var guarded=Hood(m,true,128,Path.Combine(dir,"engine-hood-guarded.csv"));
            var fine=Hood(m,true,256,Path.Combine(dir,"engine-hood-fine.csv"));
            Require(Math.Abs(open)<.05&&guarded>1&&fine>1,"Hood momentum transfer");
            Near(guarded,fine,Math.Max(5,Math.Abs(guarded)*.1),"Hood impulse refinement");
            Debug.Log($"VECTOR LAB ENGINE HOOD PASS | transfer {open:F4}/{guarded:F4}/{fine:F4} Ns");
        }
        private static double Hood(IntegratedPowertrainChassis m,bool enabled,int substeps,string path)
        {
            var s=m.CreateSolver(skinContact:false,firewall:false,engineHood:enabled);
            Require(s.FaceContactCount==(enabled?64:0)&&s.FacePatchCount==(enabled?8:0),"Hood-only topology");
            Require(m.ReleaseEngine(s)==8,"Hood fixture release");
            for(int i=IntegratedPowertrainChassis.EngineStart;i<IntegratedPowertrainChassis.TransmissionStart;i++)
                s.ApplyImpulse(i,Vector3.up*(3*m.Node(i).Mass));
            Vector3 p0=s.Momentum();
            double energy=s.AppliedImpulseWork,peak=0,raw=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,engine_center_y_m,hood_center_y_m,engine_momentum_y_ns,engine_face_hits,ledger_j,raw_j,momentum_error_ns,penetration_m");
                for(int frame=0;frame<=30;frame++)
                {
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/energy);raw=Math.Max(raw,Math.Abs(r)/energy);
                    double error=(s.Momentum()-p0).magnitude,penetration=s.MaximumContactPenetration();
                    Require(error<1&&penetration<.002,"Hood momentum/contact");
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{m.ComponentCenter(s,true).y:R},{s.Position(FrontPanelChassis.Start(FrontPanelChassis.Panel.Hood)+4).y:R},{m.ComponentMomentum(s,true).y:R},{m.EngineFaceHits(s)},{e:R},{r:R},{error:R},{penetration:R}"));
                    if(frame<30)s.Step(Step,substeps,Vector3.zero);
                }
            }
            Require((enabled?m.EngineFaceHits(s)>0:m.EngineFaceHits(s)==0)&&peak<.05&&raw<.05,"Hood contact/energy envelope");
            double transfer=p0.y-m.ComponentMomentum(s,true).y;
            Debug.Log($"VECTOR LAB ENGINE HOOD | enabled {enabled} {substeps} | hits {m.EngineFaceHits(s)} | transfer {transfer:F4} Ns | ledger {peak:P3} | raw {raw:P3}");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&m.EngineFaceHits(s)==0,"Hood reset");
            return transfer;
        }
        private static void CheckUnderbody(IntegratedPowertrainChassis m,string dir)
        {
            var combined=m.CreateSolver(engineHood:true,engineUnderbody:true);
            Require(combined.FaceContactCount==364&&combined.FacePatchCount==69,"Independent underbody patch groups");
            var open=Underbody(m,false,128,Path.Combine(dir,"engine-underbody-open.csv"));
            var guarded=Underbody(m,true,128,Path.Combine(dir,"engine-underbody-guarded.csv"));
            var fine=Underbody(m,true,256,Path.Combine(dir,"engine-underbody-fine.csv"));
            Require(Math.Abs(open)<.05&&guarded>1&&fine>1,"Underbody momentum transfer");
            Near(guarded,fine,Math.Max(5,Math.Abs(guarded)*.1),"Underbody impulse refinement");
            Debug.Log($"VECTOR LAB ENGINE UNDERBODY PASS | transfer {open:F4}/{guarded:F4}/{fine:F4} Ns");
        }
        private static double Underbody(IntegratedPowertrainChassis m,bool enabled,int substeps,string path)
        {
            var s=m.CreateSolver(skinContact:false,firewall:false,engineUnderbody:enabled);
            Require(s.FaceContactCount==(enabled?32:0)&&s.FacePatchCount==(enabled?8:0),"Underbody-only topology");
            Require(m.ReleaseEngine(s)==8,"Underbody fixture release");
            for(int i=IntegratedPowertrainChassis.EngineStart;i<IntegratedPowertrainChassis.TransmissionStart;i++)
                s.ApplyImpulse(i,Vector3.down*(2*m.Node(i).Mass));
            Vector3 p0=s.Momentum();
            double energy=s.AppliedImpulseWork,peak=0,raw=0,subframeMotion=0;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,engine_center_y_m,subframe_left_y_m,subframe_right_y_m,engine_momentum_y_ns,engine_face_hits,ledger_j,raw_j,momentum_error_ns,penetration_m");
                for(int frame=0;frame<=24;frame++)
                {
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/energy);raw=Math.Max(raw,Math.Abs(r)/energy);
                    double error=(s.Momentum()-p0).magnitude,penetration=s.MaximumContactPenetration();
                    Require(error<1&&penetration<.002,"Underbody momentum/contact");
                    foreach(int i in new[]{IntegratedPowertrainChassis.LeftSubframe,IntegratedPowertrainChassis.RightSubframe})
                        subframeMotion=Math.Max(subframeMotion,Math.Abs(s.Position(i).y-m.Node(i).Position.y));
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{m.ComponentCenter(s,true).y:R},{s.Position(IntegratedPowertrainChassis.LeftSubframe).y:R},{s.Position(IntegratedPowertrainChassis.RightSubframe).y:R},{m.ComponentMomentum(s,true).y:R},{m.EngineFaceHits(s)},{e:R},{r:R},{error:R},{penetration:R}"));
                    if(frame<24)s.Step(Step,substeps,Vector3.zero);
                }
            }
            Require((enabled?m.EngineFaceHits(s)>0&&subframeMotion>.0001:m.EngineFaceHits(s)==0&&subframeMotion<.00001)&&peak<.05&&raw<.05,"Underbody contact/energy envelope");
            double transfer=m.ComponentMomentum(s,true).y-p0.y;
            Debug.Log($"VECTOR LAB ENGINE UNDERBODY | enabled {enabled} {substeps} | hits {m.EngineFaceHits(s)} | transfer {transfer:F4} Ns | subframe {subframeMotion:F6} m | ledger {peak:P3} | raw {raw:P3}");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&m.EngineFaceHits(s)==0,"Underbody reset");
            return transfer;
        }
        private readonly struct ImpactResult
        {
            public readonly int Mounts,Attachments,OtherBroken;
            public readonly long EngineHits,FaceHits;
            public readonly double Hit,Failure,Fracture,Impulse,PeakResidual;
            public ImpactResult(int mounts,int attachments,int other,double hit,double failure,double fracture,double impulse,double residual,long engineHits,long faceHits)
            {Mounts=mounts;Attachments=attachments;OtherBroken=other;Hit=hit;Failure=failure;Fracture=fracture;Impulse=impulse;PeakResidual=residual;EngineHits=engineHits;FaceHits=faceHits;}
        }
        private static void CheckNaturalImpact(IntegratedPowertrainChassis m,string dir)
        {
            var control=NaturalImpact(m,20,false,128,Path.Combine(dir,"integrated-underbody-free.csv"));
            var low=NaturalImpact(m,10,true,128,Path.Combine(dir,"integrated-underbody-strike-10.csv"));
            var high=NaturalImpact(m,20,true,128,Path.Combine(dir,"integrated-underbody-strike-20.csv"));
            var fine=NaturalImpact(m,20,true,256,Path.Combine(dir,"integrated-underbody-strike-20-fine.csv"));
            Require(control.Mounts==0&&control.Attachments==8&&control.OtherBroken==0&&control.Hit<0&&control.Fracture==0,"Free translation control");
            Require(low.Hit>0&&high.Hit>0&&fine.Hit>0,"Obstacle engagement");
            Near(low.Hit,.006,Step+.001,"10 m/s initial clearance");
            Near(high.Hit,.003,Step+.001,"20 m/s initial clearance");
            Require(high.Mounts>0&&high.Mounts>low.Mounts&&high.Attachments<8&&high.Failure>=high.Hit,"Natural impact mount failure");
            Require(fine.Mounts==high.Mounts&&fine.Attachments==high.Attachments,"Natural failure topology refinement");
            Near(high.Failure,fine.Failure,.005,"First mount failure refinement");
            Near(high.Impulse,fine.Impulse,Math.Max(200,Math.Abs(high.Impulse)*.1),"Obstacle impulse refinement");
            Require(high.Fracture>low.Fracture&&high.Impulse>low.Impulse,"Impact severity");
            Debug.Log($"VECTOR LAB INTEGRATED NATURAL IMPACT PASS | mount failures {low.Mounts}/{high.Mounts}/{fine.Mounts} | first {high.Failure:F6}/{fine.Failure:F6} s");
        }
        private static void CheckCombinedImpact(IntegratedPowertrainChassis m,string dir)
        {
            // Same mounted vehicle and obstacle; enable all defined internal
            // face pairs without changing the material or external clearance.
            var free=NaturalImpact(m,20,false,128,Path.Combine(dir,"integrated-combined-free.csv"),true);
            var low=NaturalImpact(m,10,true,128,Path.Combine(dir,"integrated-combined-10.csv"),true);
            var high=NaturalImpact(m,20,true,128,Path.Combine(dir,"integrated-combined-20.csv"),true);
            var fine=NaturalImpact(m,20,true,256,Path.Combine(dir,"integrated-combined-20-fine.csv"),true);
            Require(free.Mounts==0&&free.Attachments==8&&free.OtherBroken==0&&free.FaceHits==0&&free.Hit<0,"Combined free control");
            Near(low.Hit,.006,Step+.001,"Combined 10 m/s first contact");
            Near(high.Hit,.003,Step+.001,"Combined 20 m/s first contact");
            Require(high.EngineHits>0&&fine.EngineHits>0&&high.Impulse>low.Impulse,"Combined engine face engagement");
            Require(high.Mounts==fine.Mounts&&high.Attachments==fine.Attachments&&high.OtherBroken==fine.OtherBroken,"Combined failure topology refinement");
            if(high.Mounts>0)
            {
                Require(high.Failure>=high.Hit&&fine.Failure>=fine.Hit,"Combined contact before fracture");
                Near(high.Failure,fine.Failure,.005,"Combined first failure refinement");
            }
            Near(high.Impulse,fine.Impulse,Math.Max(200,Math.Abs(high.Impulse)*.1),"Combined obstacle impulse refinement");
            Debug.Log($"VECTOR LAB INTEGRATED COMBINED IMPACT PASS | mounts {low.Mounts}/{high.Mounts}/{fine.Mounts} | engine hits {low.EngineHits}/{high.EngineHits}/{fine.EngineHits}");
        }
        private static ImpactResult NaturalImpact(IntegratedPowertrainChassis m,float speed,bool obstacle,int substeps,string path,bool combined=false)
        {
            // Baseline isolates obstacle-driven strain; combined mode adds
            // every currently defined internal face family.
            var s=m.CreateSolver(skinContact:combined,firewall:combined,engineHood:combined,
                engineUnderbody:combined,localizedUnderbodyObstacle:obstacle);
            Require(s.FaceContactCount==(combined?364:0)&&s.FacePatchCount==(combined?69:0),"Impact contact topology");
            Require(m.EngineAttachmentCount(s)==8,"Initially mounted engine");
            for(int i=0;i<m.NodeCount;i++)s.ApplyImpulse(i,Vector3.down*(speed*m.Node(i).Mass));
            Vector3 p0=s.Momentum();
            double energy=s.AppliedImpulseWork,peak=0,raw=0,hit=-1,failure=-1;
            int mounts=0,other=0;
            var seen=new bool[s.BeamCount];
            using(var csv=new StreamWriter(path))
            using(var events=new StreamWriter(Path.ChangeExtension(path,"events.csv")))
            using(var faces=new StreamWriter(Path.ChangeExtension(path,"faces.csv")))
            {
                faces.WriteLine("time_s,family,impulses,sum_normal_impulse_ns,query_impulse_x_ns,query_impulse_y_ns,query_impulse_z_ns,kinetic_loss_j");
                csv.WriteLine("time_s,broken_engine_mounts,engine_attachments,other_broken,engine_y_m,engine_p_y_ns,obstacle_impulse_y_ns,fracture_j,contact_loss_j,ledger_j,raw_j,momentum_error_ns,penetration_m,engine_face_hits,all_face_hits,face_loss_j");
                events.WriteLine("time_s,beam,a,b,is_engine_mount,cause,strain,force_n,energy_j");
                for(int frame=0;frame<=8;frame++)
                {
                    for(int i=0;i<s.BeamCount;i++)
                    {
                        if(!s.IsBroken(i)||seen[i])continue;
                        seen[i]=true;
                        var b=m.Beam(i);var e=s.Failure(i);
                        bool mount=m.IsMount(i)&&m.IsEngineAttachment(i);
                        Require(obstacle&&e.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                            Math.Abs(e.Strain)>=b.BreakStrain-1e-6,"Natural strain-driven fracture only");
                        if(mount){mounts++;failure=failure<0?e.Time:Math.Min(failure,e.Time);}else other++;
                        events.WriteLine(FormattableString.Invariant($"{e.Time:R},{i},{b.A},{b.B},{mount},{e.Cause},{e.Strain:R},{e.AxialForce:R},{e.EnergyLoss:R}"));
                    }
                    WriteFaceFamilies(s,faces);
                    Vector3 impact=Vector3.zero,support=Vector3.zero;long hits=0;
                    for(int i=0;i<s.NodeCount;i++)
                    {impact+=s.NodeStaticImpulse(i);support+=s.NodeConstraintImpulse(i);hits+=s.NodeStaticHitCount(i);}
                    Require(hits==s.ContactImpulseCount&&(impact-s.ContactImpulse).magnitude<3&&
                        (support-s.StaticConstraintImpulse).magnitude<3,"Static impulse accounting");
                    double e0=s.EnergyBalanceResidual(),r=e0+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e0)/energy);raw=Math.Max(raw,Math.Abs(r)/energy);
                    double error=(s.Momentum()-p0-s.ExternalContactImpulse).magnitude,penetration=s.MaximumContactPenetration();
                    Require(error<20&&penetration<.003,"Natural impact momentum/contact");
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{mounts},{m.EngineAttachmentCount(s)},{other},{m.ComponentCenter(s,true).y:R},{m.ComponentMomentum(s,true).y:R},{s.ExternalContactImpulse.y:R},{s.FractureEnergyLoss:R},{s.TotalContactKineticLoss:R},{e0:R},{r:R},{error:R},{penetration:R},{m.EngineFaceHits(s)},{s.FaceContactImpulseCount},{s.FaceContactKineticLoss:R}"));
                    if(frame<8)
                        for(int sub=0;sub<substeps;sub++)
                        {
                            s.Step(Step/substeps,1,Vector3.zero);
                            if(hit<0&&s.BoxContactImpulseCount>0)hit=s.ElapsedTime;
                        }
                }
            }
            Require(peak<.02&&raw<.02&&s.AppliedLoadWork==0&&s.GravityWork==0,"Natural impact energy envelope");
            double sum=0;for(int i=0;i<s.BeamCount;i++)sum+=s.Failure(i).EnergyLoss;
            Near(sum,s.FractureEnergyLoss,.05,"Natural fracture energy ledger");
            var result=new ImpactResult(mounts,m.EngineAttachmentCount(s),other,hit,failure,s.FractureEnergyLoss,s.ExternalContactImpulse.y,peak,m.EngineFaceHits(s),s.FaceContactImpulseCount);
            Debug.Log($"VECTOR LAB INTEGRATED NATURAL IMPACT | {speed:F0} m/s obstacle {obstacle} combined {combined} {substeps} | mounts {mounts} attachments {result.Attachments} other {other} | hit {hit:F6} failure {failure:F6} | fracture {result.Fracture:F2} J impulse {result.Impulse:F2} Ns | engine hits {result.EngineHits} face hits {result.FaceHits} | ledger {peak:P3} raw {raw:P3}");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&s.FractureEnergyLoss==0&&s.ContactImpulseCount==0&&s.FaceContactImpulseCount==0&&m.EngineFaceHits(s)==0&&
                Math.Abs(s.EnergyBalanceResidual())<1e-6,"Natural impact reset");
            for(int i=0;i<s.FaceContactCount;i++)Require(s.FaceImpulseCount(i)==0&&s.FaceImpulseMagnitude(i)==0&&s.FaceKineticLoss(i)==0&&s.FaceQueryImpulse(i)==Vector3.zero,"Per-face reset");
            return result;
        }
        // Patch IDs are local to each query node. Skin queries are
        // distinguished by node range, not by patch ID alone.
        private static void WriteFaceFamilies(NodeBeamSolver s,StreamWriter csv)
        {
            var hits=new long[5];var magnitude=new double[5];var loss=new double[5];
            var impulse=new Vector3[5];var queryHits=new long[s.NodeCount];
            for(int i=0;i<s.FaceContactCount;i++)
            {
                var spec=s.FaceContactSpec(i);
                int family=spec.Node>=IntegratedPowertrainChassis.EngineStart&&spec.Node<IntegratedPowertrainChassis.TransmissionStart?spec.Patch+1:0;
                Require(family>=0&&family<5,"Known face family");
                hits[family]+=s.FaceImpulseCount(i);queryHits[spec.Node]+=s.FaceImpulseCount(i);
                magnitude[family]+=s.FaceImpulseMagnitude(i);loss[family]+=s.FaceKineticLoss(i);
                impulse[family]+=s.FaceQueryImpulse(i);
                Require(s.FaceImpulseMagnitude(i)>=0&&s.FaceKineticLoss(i)>=0,"Nonnegative face diagnostics");
            }
            long total=0;double totalLoss=0;
            for(int i=0;i<5;i++)
            {
                total+=hits[i];totalLoss+=loss[i];
                Require(impulse[i].magnitude<=magnitude[i]+.02,"Face impulse magnitude bound");
                csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{new[]{"skin","firewall","hood","underbody","fascia"}[i]},{hits[i]},{magnitude[i]:R},{impulse[i].x:R},{impulse[i].y:R},{impulse[i].z:R},{loss[i]:R}"));
            }
            Require(total==s.FaceContactImpulseCount,"Per-face impulse count closure");
            Near(totalLoss,s.FaceContactKineticLoss,Math.Max(1e-6,totalLoss*1e-10),"Per-face kinetic loss closure");
            for(int i=0;i<s.NodeCount;i++)Require(queryHits[i]==s.NodeFaceImpulseCount(i),"Per-node face count closure");
        }
        private readonly struct SideResult
        {
            public readonly double Inward,Width,EngineOffset,Impulse,Residual;
            public readonly int Broken;
            public SideResult(double inward,double width,double offset,double impulse,double residual,int broken)
            {Inward=inward;Width=width;EngineOffset=offset;Impulse=impulse;Residual=residual;Broken=broken;}
        }
        private static void CheckDirectionalImpact(IntegratedPowertrainChassis m,string dir)
        {
            var front=Wall(m,4,128,Path.Combine(dir,"integrated-combined-wall-4.csv"),true);
            var frontFine=Wall(m,4,256,Path.Combine(dir,"integrated-combined-wall-4-fine.csv"),true);
            Near(front.Work,frontFine.Work,Math.Max(150,front.Work*.05),"Combined front work refinement");
            Near(front.Gap,frontFine.Gap,.015,"Combined front gap refinement");
            var open=SideImpact(m,-1,3,128,false,Path.Combine(dir,"integrated-side-left-open.csv"));
            var left=SideImpact(m,-1,3,128,true,Path.Combine(dir,"integrated-side-left.csv"));
            var right=SideImpact(m,1,3,128,true,Path.Combine(dir,"integrated-side-right.csv"));
            var fine=SideImpact(m,-1,3,256,true,Path.Combine(dir,"integrated-side-left-fine.csv"));
            Require(left.Inward>0&&right.Inward>0&&left.Width>0&&left.EngineOffset>.0001,"Side deformation and engine motion");
            Near(left.Inward,right.Inward,.01,"Mirrored side intrusion");
            Near(left.Width,right.Width,.01,"Mirrored width loss");
            Near(left.EngineOffset,right.EngineOffset,.01,"Mirrored engine offset");
            Near(left.Impulse,right.Impulse,Math.Max(100,left.Impulse*.05),"Mirrored obstacle impulse");
            Near(left.Inward,fine.Inward,.01,"Side intrusion refinement");
            Near(left.EngineOffset,fine.EngineOffset,.01,"Side engine offset refinement");
            Near(left.Impulse,fine.Impulse,Math.Max(100,left.Impulse*.05),"Side impulse refinement");
            Require(left.Broken==right.Broken&&left.Broken==fine.Broken,"Side fracture count consistency");
            Debug.Log($"VECTOR LAB INTEGRATED DIRECTIONAL IMPACT PASS | side intrusion open/guarded {open.Inward:F5}/{left.Inward:F5} m | engine offset {left.EngineOffset:F5} m");
        }
        private static SideResult SideImpact(IntegratedPowertrainChassis m,int side,float speed,int substeps,bool combined,string path)
        {
            var s=m.CreateSolver(skinContact:combined,firewall:combined,engineHood:combined,engineUnderbody:combined,sideObstacle:side);
            Require(s.FaceContactCount==(combined?364:0),"Side contact topology");
            for(int i=0;i<m.NodeCount;i++)s.ApplyImpulse(i,Vector3.right*(side*speed*m.Node(i).Mass));
            Vector3 p0=s.Momentum();double initial=s.AppliedImpulseWork;
            double inward=0,width=0,offset=0,peak=0,raw=0,first=-1;
            // Relative to the midpoint of the two mobile subframe nodes.
            Vector3 initialOffset=m.ComponentCenter(s,true)-(s.Position(88)+s.Position(89))*.5f;
            int broken=0;
            using(var csv=new StreamWriter(path))
            using(var faces=new StreamWriter(Path.ChangeExtension(path,"faces.csv")))
            {
                csv.WriteLine("time_s,intrusion_m,width_loss_m,engine_relative_lateral_m,wall_impulse_ns,mount_strain,broken_beams,ledger_j,raw_j,momentum_error_ns,penetration_m");
                faces.WriteLine("time_s,family,impulses,sum_normal_impulse_ns,query_impulse_x_ns,query_impulse_y_ns,query_impulse_z_ns,kinetic_loss_j");
                for(int frame=0;frame<=36;frame++)
                {
                    var shape=CabinDeformationMetrics.MeasureSide(s.Position,5,side<0);
                    Vector3 relative=m.ComponentCenter(s,true)-(s.Position(88)+s.Position(89))*.5f;
                    double lateral=Math.Abs(relative.x-initialOffset.x);
                    inward=Math.Max(inward,shape.Inward);width=Math.Max(width,shape.WidthLoss);offset=Math.Max(offset,lateral);
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(r)/initial);
                    double error=(s.Momentum()-p0-s.ExternalContactImpulse).magnitude,penetration=s.MaximumContactPenetration();
                    Require(error<3&&penetration<.002,"Integrated side momentum/contact");
                    broken=0;for(int i=0;i<s.BeamCount;i++)if(s.IsBroken(i))broken++;
                    if(first<0&&s.BoxContactImpulseCount>0)first=s.ElapsedTime;
                    WriteFaceFamilies(s,faces);
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{shape.Inward:R},{shape.WidthLoss:R},{lateral:R},{-side*s.ExternalContactImpulse.x:R},{m.MaxMountStrain(s):R},{broken},{e:R},{r:R},{error:R},{penetration:R}"));
                    if(frame<36)s.Step(Step,substeps,Vector3.zero);
                }
            }
            Near(first,.15/speed,Step+.001,"Side first contact");
            double impulse=-side*s.ExternalContactImpulse.x;
            Require(impulse>0&&peak<.05&&raw<.05,"Integrated side energy/contact envelope");
            Debug.Log($"VECTOR LAB INTEGRATED SIDE | side {side} combined {combined} {substeps} | inward {inward:F5} m width {width:F5} m engine offset {offset:F5} m | impulse {impulse:F2} Ns broken {broken} | ledger {peak:P3} raw {raw:P3}");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&s.ContactImpulseCount==0&&s.FaceContactImpulseCount==0,"Side reset");
            return new SideResult(inward,width,offset,impulse,peak,broken);
        }
        private static void CheckLongitudinalContact(IntegratedPowertrainChassis m,string dir)
        {
            var all=m.CreateSolver(engineHood:true,engineUnderbody:true,engineFascia:true);
            Require(all.FaceContactCount==428&&all.FacePatchCount==77,"Fascia patch topology");
            var open=LongitudinalContact(m,false,128,Path.Combine(dir,"integrated-engine-fascia-open.csv"));
            var guarded=LongitudinalContact(m,true,128,Path.Combine(dir,"integrated-engine-fascia.csv"));
            var fine=LongitudinalContact(m,true,256,Path.Combine(dir,"integrated-engine-fascia-fine.csv"));
            Require(Math.Abs(open)<.05&&guarded>1&&fine>1,"Fascia load transfer");
            Near(guarded,fine,Math.Max(5,Math.Abs(guarded)*.1),"Fascia impulse refinement");
            Debug.Log($"VECTOR LAB INTEGRATED FASCIA PASS | transfer {open:F4}/{guarded:F4}/{fine:F4} Ns");
        }
        private static double LongitudinalContact(IntegratedPowertrainChassis m,bool enabled,int substeps,string path)
        {
            // Isolate the new forward contact path, rather than silently
            // changing the previously verified combined configurations.
            var s=m.CreateSolver(skinContact:false,firewall:false,engineFascia:enabled);
            Require(s.FaceContactCount==(enabled?64:0)&&s.FacePatchCount==(enabled?8:0),"Fascia-only topology");
            Require(m.ReleaseEngine(s)==8,"Fascia fixture release");
            for(int i=IntegratedPowertrainChassis.EngineStart;i<IntegratedPowertrainChassis.TransmissionStart;i++)
                s.ApplyImpulse(i,Vector3.forward*(3*m.Node(i).Mass));
            Vector3 p0=s.Momentum();double energy=s.AppliedImpulseWork;
            double peak=0,raw=0,first=-1,fasciaMotion=0;
            int center=FrontPanelChassis.Start(FrontPanelChassis.Panel.Bumper)+4;
            using(var csv=new StreamWriter(path))
            using(var faces=new StreamWriter(Path.ChangeExtension(path,"faces.csv")))
            {
                csv.WriteLine("time_s,engine_center_z_m,fascia_center_z_m,engine_momentum_z_ns,face_hits,ledger_j,raw_j,momentum_error_ns,penetration_m");
                faces.WriteLine("time_s,family,impulses,sum_normal_impulse_ns,query_impulse_x_ns,query_impulse_y_ns,query_impulse_z_ns,kinetic_loss_j");
                for(int frame=0;frame<=30;frame++)
                {
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/energy);raw=Math.Max(raw,Math.Abs(r)/energy);
                    double error=(s.Momentum()-p0).magnitude,penetration=s.MaximumContactPenetration();
                    Require(error<1&&penetration<.002,"Fascia momentum/contact");
                    fasciaMotion=Math.Max(fasciaMotion,Math.Abs(s.Position(center).z-m.Node(center).Position.z));
                    if(first<0&&s.FaceContactImpulseCount>0)first=s.ElapsedTime;
                    WriteFaceFamilies(s,faces);
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{m.ComponentCenter(s,true).z:R},{s.Position(center).z:R},{m.ComponentMomentum(s,true).z:R},{s.FaceContactImpulseCount},{e:R},{r:R},{error:R},{penetration:R}"));
                    if(frame<30)s.Step(Step,substeps,Vector3.zero);
                }
            }
            double transfer=p0.z-m.ComponentMomentum(s,true).z;
            Require(peak<.05&&raw<.05,"Fascia energy envelope");
            if(enabled)
            {
                Near(first,.37/3,Step+.001,"Fascia initial contact timing");
                Require(s.FaceContactImpulseCount>0&&fasciaMotion>.0001,"Fascia engagement");
                Vector3 query=Vector3.zero;for(int i=0;i<s.FaceContactCount;i++)query+=s.FaceQueryImpulse(i);
                Near(query.z,-transfer,.1,"Fascia engine momentum attribution");
            }
            else Require(first<0&&s.FaceContactImpulseCount==0&&fasciaMotion<.00001,"Fascia open control");
            Debug.Log($"VECTOR LAB INTEGRATED FASCIA | enabled {enabled} {substeps} | transfer {transfer:F4} Ns hits {s.FaceContactImpulseCount} | first {first:F6} s motion {fasciaMotion:F5} m | ledger {peak:P3} raw {raw:P3}");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&s.FaceContactImpulseCount==0,"Fascia reset");
            return transfer;
        }
        private static void CheckMountedFascia(IntegratedPowertrainChassis m,string dir)
        {
            // Matched front impacts: new contact is the only configuration
            // difference. Do not infer engagement from topology alone.
            foreach(float speed in new[]{4f,6f})
            {
                bool severe=speed>4;
                string stem=Path.Combine(dir,$"integrated-mounted-fascia-{speed:F0}");
                var open=Wall(m,speed,128,stem+"-open.csv",true,false,severe);
                var guarded=Wall(m,speed,128,stem+"-guarded.csv",true,true,severe);
                var fine=Wall(m,speed,256,stem+"-fine.csv",true,true,severe);
                Require(guarded.Broken==fine.Broken,"Mounted fascia fracture count refinement");
                Near(guarded.Work,fine.Work,Math.Max(150,guarded.Work*.05),"Mounted fascia crush refinement");
                Near(guarded.Compression,fine.Compression,.02,"Mounted fascia compression refinement");
                Near(guarded.Gap,fine.Gap,.015,"Mounted fascia gap refinement");
                Near(guarded.WallImpulse,fine.WallImpulse,Math.Max(100,guarded.WallImpulse*.05),"Mounted fascia wall impulse refinement");
                Require((guarded.FasciaHits>0)==(fine.FasciaHits>0),"Mounted fascia engagement consistency");
                Near(guarded.FasciaImpulse,fine.FasciaImpulse,Math.Max(5,guarded.FasciaImpulse*.1),"Mounted fascia normal impulse refinement");
                Debug.Log($"VECTOR LAB MOUNTED FASCIA | {speed:F0} m/s | open/guarded work {open.Work:F2}/{guarded.Work:F2} J | hits {guarded.FasciaHits}/{fine.FasciaHits} | impulse {guarded.FasciaImpulse:F4}/{fine.FasciaImpulse:F4} Ns | loss {guarded.FasciaLoss:F4}/{fine.FasciaLoss:F4} J");
            }
            Debug.Log("VECTOR LAB MOUNTED FASCIA PASS | matched frontal configurations and refinement");
        }
        private readonly struct AsymmetricResult
        {
            public readonly double Yaw,Work,Impulse,Gap;
            public readonly int Broken;
            public AsymmetricResult(double yaw,double work,double impulse,double gap,int broken)
            {Yaw=yaw;Work=work;Impulse=impulse;Gap=gap;Broken=broken;}
        }
        private static void CheckAsymmetricImpact(IntegratedPowertrainChassis m,string dir)
        {
            foreach(bool oblique in new[]{true,false})
            {
                string stem=Path.Combine(dir,oblique?"integrated-oblique":"integrated-offset");
                var left=AsymmetricImpact(m,oblique,-1,128,stem+"-left.csv");
                var right=AsymmetricImpact(m,oblique,1,128,stem+"-right.csv");
                var fine=AsymmetricImpact(m,oblique,-1,256,stem+"-left-fine.csv");
                Require(Math.Abs(left.Yaw)>.001&&left.Yaw*right.Yaw<0,"Asymmetric yaw response");
                Near(left.Yaw,-right.Yaw,.02,"Mirrored yaw");
                Near(left.Yaw,fine.Yaw,.02,"Yaw refinement");
                Near(left.Work,right.Work,Math.Max(150,left.Work*.05),"Mirrored crush work");
                Near(left.Work,fine.Work,Math.Max(150,left.Work*.05),"Asymmetric work refinement");
                Near(left.Impulse,right.Impulse,Math.Max(100,left.Impulse*.05),"Mirrored obstacle impulse");
                Near(left.Impulse,fine.Impulse,Math.Max(100,left.Impulse*.05),"Asymmetric impulse refinement");
                Near(left.Gap,right.Gap,.015,"Mirrored engine gap");
                Near(left.Gap,fine.Gap,.015,"Asymmetric gap refinement");
                Require(left.Broken==right.Broken&&left.Broken==fine.Broken,"Asymmetric fracture count consistency");
            }
            Debug.Log("VECTOR LAB INTEGRATED ASYMMETRIC PASS | mirrored oblique and partial overlap");
        }
        private static AsymmetricResult AsymmetricImpact(IntegratedPowertrainChassis m,bool oblique,int side,int substeps,string path)
        {
            const float speed=3;
            var s=m.CreateSolver(engineHood:true,engineUnderbody:true,engineFascia:true,
                obliqueWall:oblique?side:0,offsetFront:oblique?0:side);
            Require(s.FaceContactCount==428&&s.FacePatchCount==77&&m.EngineAttachmentCount(s)==8,"Asymmetric topology");
            for(int i=0;i<m.NodeCount;i++)s.ApplyImpulse(i,Vector3.forward*(speed*m.Node(i).Mass));
            Vector3 p0=s.Momentum();double initial=s.AppliedImpulseWork;
            double yaw=0,first=-1,peak=0,raw=0,gap=m.EngineReferenceGap(s);
            int broken=0;var seen=new bool[s.BeamCount];
            using(var csv=new StreamWriter(path))
            using(var faces=new StreamWriter(Path.ChangeExtension(path,"faces.csv")))
            {
                csv.WriteLine("time_s,cabin_axis_yaw_rad,engine_gap_m,crush_work_j,impulse_x_ns,impulse_z_ns,broken_beams,engine_attachments,ledger_j,raw_j,momentum_error_ns,penetration_m");
                faces.WriteLine("time_s,family,impulses,sum_normal_impulse_ns,query_impulse_x_ns,query_impulse_y_ns,query_impulse_z_ns,kinetic_loss_j");
                for(int frame=0;frame<=36;frame++)
                {
                    Vector3 a=Vector3.zero,b=Vector3.zero;
                    for(int i=0;i<4;i++){a+=s.Position(28+i)*.25f;b+=s.Position(14+i)*.25f;}
                    Vector3 axis=a-b;
                    double angle=Math.Atan2(axis.x,axis.z);
                    if(Math.Abs(angle)>Math.Abs(yaw))yaw=angle;
                    gap=Math.Min(gap,m.EngineReferenceGap(s));
                    if(first<0&&s.ContactImpulseCount>0)first=s.ElapsedTime;
                    for(int i=0;i<s.BeamCount;i++)
                    {
                        if(!s.IsBroken(i)||seen[i])continue;
                        seen[i]=true;broken++;
                        var failure=s.Failure(i);
                        Require(first>=0&&failure.Cause==NodeBeamSolver.FailureCause.StrainLimit&&
                            Math.Abs(failure.Strain)>=m.Beam(i).BreakStrain-1e-6,"Asymmetric natural fracture");
                    }
                    double e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    peak=Math.Max(peak,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(r)/initial);
                    double error=(s.Momentum()-p0-s.ExternalContactImpulse).magnitude,penetration=s.MaximumContactPenetration();
                    Require(error<3&&penetration<.002,"Asymmetric momentum/contact envelope");
                    WriteFaceFamilies(s,faces);
                    csv.WriteLine(FormattableString.Invariant($"{s.ElapsedTime:R},{angle:R},{m.EngineReferenceGap(s):R},{s.CrushAbsorbedWork():R},{s.ExternalContactImpulse.x:R},{s.ExternalContactImpulse.z:R},{broken},{m.EngineAttachmentCount(s)},{e:R},{r:R},{error:R},{penetration:R}"));
                    if(frame<36)s.Step(Step,substeps,Vector3.zero);
                }
            }
            Near(first,.15/(speed*(oblique?.9396926208:1)),Step+.001,"Asymmetric first contact");
            double work=s.CrushAbsorbedWork(),impulse=s.ExternalContactImpulse.magnitude;
            Require(work>0&&impulse>0&&peak<.05&&raw<.05&&gap>-.02,"Asymmetric energy/geometry envelope");
            double fracture=0;for(int i=0;i<s.BeamCount;i++)fracture+=s.Failure(i).EnergyLoss;
            Near(fracture,s.FractureEnergyLoss,.05,"Asymmetric fracture energy closure");
            Debug.Log($"VECTOR LAB INTEGRATED ASYMMETRIC | oblique {oblique} side {side} {substeps} | yaw {yaw:F6} rad work {work:F2} J gap {gap:F5} m impulse {impulse:F2} Ns broken {broken} | ledger {peak:P3} raw {raw:P3}");
            s.Reset();Require(m.EngineAttachmentCount(s)==8&&s.ContactImpulseCount==0&&s.FaceContactImpulseCount==0&&s.FractureEnergyLoss==0,"Asymmetric reset");
            return new AsymmetricResult(yaw,work,impulse,gap,broken);
        }
        private static long Key(int a,int b)=>((long)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
