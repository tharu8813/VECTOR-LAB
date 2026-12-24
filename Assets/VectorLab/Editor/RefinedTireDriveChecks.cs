using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedTireDriveChecks
    {
        private const float Dt=1f/120;
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static void CheckPowertrain()
        {
            var p=new RefinedDrivingPowertrain();
            var c=new RefinedTireDrive.Command[4];
            void Step(double speed,double rpm,bool gas=true,bool reverse=false,bool brake=false)
            {
                p.Step(Dt,speed,rpm,rpm,gas,reverse,brake,20,c);
                for(int i=0;i<4;i++)c[i].Validate();
                Require(p.EngineRpm>=RefinedDrivingPowertrain.IdleRpm-1e-8&&
                    p.EngineRpm<=RefinedDrivingPowertrain.RedlineRpm+1e-8,"Engine RPM bounds");
                Require(c[0].DriveTorque==0&&c[1].DriveTorque==0&&c[0].SteerDegrees==20&&
                    c[1].SteerDegrees==20&&c[2].SteerDegrees==0&&c[3].SteerDegrees==0&&
                    c[2].DriveTorque==c[3].DriveTorque,"Rear drive/front steering contract");
                Require(Math.Abs(c[2].DriveTorque)<=RefinedDrivingPowertrain.MaxWheelTorque&&
                    (!p.Shifting||c[2].DriveTorque==0),"Shift torque interruption");
            }
            Step(0,0);Require(p.Gear==1&&p.WheelTorque>0&&p.EngineRpm>RefinedDrivingPowertrain.IdleRpm,"Launch");
            Step(13,400);Require(p.Gear==2&&p.Shifting&&p.WheelTorque==0,"Automatic upshift");
            for(int i=0;i<30;i++)Step(13,400);
            Require(p.Gear==2&&!p.Shifting&&p.WheelTorque>0,"Shift recovery");
            Step(2,40,false);Require(p.Gear==1&&p.Shifting,"Automatic downshift");
            p.Reset();Step(5,200,false,true);
            Require(p.Gear==1&&p.BrakeTorque>0&&p.WheelTorque==0,"Reverse request while moving");
            Step(0,0,false,true);Require(p.Gear==-1&&p.Shifting,"Reverse selection");
            for(int i=0;i<30;i++)Step(0,0,false,true);
            Require(p.WheelTorque<0&&!p.Shifting,"Reverse drive");
            Step(-2,-60,true);Require(p.BrakeTorque>0&&p.WheelTorque==0&&p.Gear==-1,"Forward request while reversing");
            Step(0,0,true,true);Require(p.BrakeTorque>0&&p.WheelTorque==0,"Conflicting pedals");
            Step(0,0,false,true,true);Require(p.BrakeTorque>0&&p.WheelTorque==0,"Service brake override");
            p.Reset();Step(18,400);Require(p.WheelTorque==0,"Forward speed torque fade");
            p.Reset();
            // Real rear-drive commands go through the same rig as the Unity
            // preview, not the effective-mass wheel coupon.
            var rig=RefinedUnsprungSuspension.CreateMassNeutral();
            int substeps=Math.Max(112,rig.MinimumSubsteps(Dt));
            var road=new float[4];
            double speed=0;
            for(int i=0;i<120;i++)
            {
                p.Step(Dt,speed,rig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearLeft),
                    rig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearRight),true,false,false,0,c);
                rig.StepDriven(Dt,substeps,road,c);
                speed=rig.Solver.Momentum().z/rig.SprungMass;
            }
            Require(speed>.5&&p.EngineRpm>RefinedDrivingPowertrain.IdleRpm,"Integrated rear drive launch");
            double launched=speed;
            for(int i=0;i<120;i++)
            {
                p.Step(Dt,speed,rig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearLeft),
                    rig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearRight),false,false,true,0,c);
                rig.StepDriven(Dt,substeps,road,c);
                speed=rig.Solver.Momentum().z/rig.SprungMass;
            }
            Require(Math.Abs(speed)<launched*.4,"Integrated service brake");
            p.Reset();Require(p.Gear==1&&p.EngineRpm==RefinedDrivingPowertrain.IdleRpm&&p.WheelTorque==0,"Powertrain reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB DRIVING POWERTRAIN PASS | automatic shift/reverse/brake | rear drive launch {launched:F4} m/s | after brake {speed:F4} m/s"));
        }
        private static void CheckDrivingVisualGeometry()
        {
            var wheel=RefinedDrivingVisualGeometry.CreateWheel();
            Require(wheel.Groups.Length==3&&wheel.Vertices.Length>400,"Wheel material groups");
            float radius=0,width=0;
            foreach(var v in wheel.Vertices)
            {
                Require(Finite(v.x)&&Finite(v.y)&&Finite(v.z),"Finite wheel vertex");
                radius=Math.Max(radius,(float)Math.Sqrt(v.y*v.y+v.z*v.z));
                width=Math.Max(width,Math.Abs(v.x));
            }
            Require(Math.Abs(radius-RefinedUnsprungSuspension.Radius)<1e-6f&&
                Math.Abs(width-RefinedDrivingVisualGeometry.TireHalfWidth)<1e-6f,"Wheel physical radius and cosmetic width");
            int triangles=0;
            foreach(var group in wheel.Groups)
            {
                Require(group.Length>0&&group.Length%3==0,"Wheel triangle group");
                for(int i=0;i<group.Length;i+=3)
                {
                    int a=group[i],b=group[i+1],c=group[i+2];
                    Require(a>=0&&b>=0&&c>=0&&a<wheel.Vertices.Length&&b<wheel.Vertices.Length&&c<wheel.Vertices.Length,"Wheel index range");
                    var normal=Vector3.Cross(wheel.Vertices[b]-wheel.Vertices[a],wheel.Vertices[c]-wheel.Vertices[a]);
                    Require(normal.sqrMagnitude>1e-12f,"Degenerate wheel triangle");
                    triangles++;
                }
            }
            // Check outward winding on the tread and both sidewalls.
            var tire=wheel.Groups[0];int n=RefinedDrivingVisualGeometry.Segments;
            Vector3 Normal(int offset)
            {
                Vector3 a=wheel.Vertices[tire[offset]],b=wheel.Vertices[tire[offset+1]],c=wheel.Vertices[tire[offset+2]];
                return Vector3.Cross(b-a,c-a);
            }
            Require(Normal(0).x<0&&Normal(3*n*6).y>0&&Normal(6*n*6).x>0,"Tire outward winding");
            float Map(float z)=>RefinedDrivingVisualGeometry.AlignBodyVertex(new Vector3(0,0,z)).z;
            Require(Math.Abs(Map(1.24f)-1.65f)<1e-6f&&Math.Abs(Map(-1.24f)+1.65f)<1e-6f&&
                Math.Abs(Map(2.266f)-2.266f)<1e-6f,"Wheel arch and body length alignment");
            float previous=Map(-2.3f);
            for(int i=1;i<=460;i++)
            {
                float z=-2.3f+i*.01f,next=Map(z);
                Require(next>previous&&Math.Abs(next+Map(-z))<1e-6f,"Continuous symmetric body mapping");
                previous=next;
            }
            Debug.Log($"VECTOR LAB DRIVE VISUAL GEOMETRY PASS | {wheel.Vertices.Length} wheel vertices | {triangles} triangles | aligned axle openings");
        }
        private static void CheckDrivingTracks()
        {
            var model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
            for(int i=0;i<5;i++)
            {
                var track=new RefinedDrivingTrack((RefinedDrivingTrack.Mode)i);
                Require(track.Markings.Length>=5&&track.Contains(Vector3.zero)&&
                    !track.Contains(new Vector3(41,0,0))&&!track.Contains(new Vector3(0,0,126)),"Track bounds");
                foreach(var mark in track.Markings)
                    Require(mark.Size.x>0&&mark.Size.z>0&&track.Contains(mark.Center)&&
                        Math.Abs(mark.Center.x)+mark.Size.x*.5f<=RefinedDrivingTrack.HalfWidth+.001f&&
                        mark.Center.z-mark.Size.z*.5f>=RefinedDrivingTrack.MinZ-.001f&&
                        mark.Center.z+mark.Size.z*.5f<=RefinedDrivingTrack.MaxZ+.001f,"Paint within pad");
                var rig=new RefinedUnsprungSuspension(model,track.Obstacles);
                Require(rig.Solver.BoxCount==(i>=3?1:0),"Only crash scenarios have solid obstacles");
                if(i>=3)
                {
                    var box=rig.Solver.BoxGeometry(0);
                    Require(box.Min.Equals(track.Obstacles[0].Min)&&box.Max.Equals(track.Obstacles[0].Max)&&
                        box.Min.z==38&&box.Min.x==(i==3?-5:0),"Exact crash wall geometry");
                }
                var c=new RefinedTireDrive.Command[4];
                int steps=Math.Max(112,rig.MinimumSubsteps(Dt));
                var tick=rig.StepDriven(Dt,steps,new float[4],c);
                Require(Finite(tick.GroundImpulse)&&rig.Solver.ElapsedTime>0,"Track solver integration tick");
            }
            var runway=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway);
            Require(runway.Obstacles.Length==0&&runway.Strips.Length==8&&runway.Contains(new Vector3(0,0,3000))&&
                !runway.Contains(new Vector3(0,0,3061))&&!runway.Contains(new Vector3(101,0,0)),"Runway bounds");
            foreach(var strip in runway.Strips)
                Require(runway.Contains(strip.Center-strip.Size*.5f)&&runway.Contains(strip.Center+strip.Size*.5f)&&
                    strip.Center.y+strip.Size.y*.5f<=1e-6f,"Runway surface within bounds");
            foreach(var mark in runway.Markings)
                Require(runway.Contains(mark.Center-mark.Size*.5f)&&runway.Contains(mark.Center+mark.Size*.5f),"Runway paint within bounds");
            // Several obstacles are supported only by the spatial vehicle.
            var area=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea);
            foreach(var mark in area.Markings)
                Require(mark.Size.x>0&&mark.Size.z>0&&area.Contains(mark.Center),"Crash area paint within pad");
            foreach(var box in area.Obstacles)
                Require(area.Contains(box.Min)&&area.Contains(box.Max)&&box.Min.y==0&&box.StaticFriction==0,"Crash area obstacle within pad");
            var session=new RefinedSpatialDrivingSession(breakable:true,obstacles:area.Obstacles);
            session.Step(new RefinedSpatialDrivingSession.Input(gas:true));
            Require(area.Obstacles.Length==6&&session.Rig.ObstacleCount==6&&session.LastTick.ObstacleHubHits==0&&
                session.LastTick.ObstacleBodyImpulse.sqrMagnitude==0,"Crash area starts clear");
            Debug.Log("VECTOR LAB DRIVING TRACK PASS | five scenario layouts and crash area | bounds | exact obstacles | solver integration");
        }
        private static void CheckDrivingHud()
        {
            var data=new RefinedDrivingHudData(10,3250,3,20,100,4,-13,.75);
            Require(data.SpeedKmh==36&&data.Rpm==3250&&data.Gear=="3","HUD speed RPM gear");
            Require(Math.Abs(data.RpmFraction-.5)<1e-9&&Math.Abs(data.BrokenFraction-.2)<1e-9&&
                Math.Abs(data.SteeringFraction+.5)<1e-9&&data.Detached==4&&data.SimulationRate==.75,"HUD physical data");
            data=new RefinedDrivingHudData(-5,9000,-1,120,100,-5,60,2);
            Require(data.SpeedKmh==18&&data.Gear=="R"&&data.RpmFraction==1&&
                data.Broken==100&&data.BrokenFraction==1&&data.Detached==0&&data.SteeringFraction==1,"HUD reverse and range clamps");
            data=new RefinedDrivingHudData(double.NaN,double.PositiveInfinity,0,1,0,0,double.NaN,double.NaN);
            Require(data.SpeedKmh==0&&data.Rpm==0&&data.Gear=="-"&&data.RpmFraction==0&&
                data.BrokenFraction==0&&data.SteeringFraction==0&&data.SimulationRate==0,"HUD unavailable data");
            Debug.Log("VECTOR LAB DRIVING HUD DATA PASS | speed RPM gear | damage fraction | bounded gauges");
        }
        private static void CheckDrivingHandling()
        {
            Require(RefinedDrivingHandling.SteeringLimit(0)==26&&RefinedDrivingHandling.SteeringLimit(18)==11,
                "Low/high speed steering limits");
            float last=26;
            for(int i=0;i<=40;i++)
            {
                float speed=i*.5f,limit=RefinedDrivingHandling.SteeringLimit(speed);
                Require(limit<=last+1e-6f&&limit>=11&&limit==RefinedDrivingHandling.SteeringLimit(-speed),"Monotonic symmetric steering limits");
                last=limit;
            }
            float left=0,right=0;
            for(int i=0;i<120;i++)
            {
                left=RefinedDrivingHandling.SteeringStep(left,-1,18,Dt);
                right=RefinedDrivingHandling.SteeringStep(right,1,18,Dt);
                Require(Math.Abs(left+right)<1e-6f&&right<=11.00001f,"Mirrored steering");
            }
            Require(Math.Abs(right-11)<1e-5f,"High speed steering converges");
            for(int i=0;i<12;i++)right=RefinedDrivingHandling.SteeringStep(right,0,18,Dt);
            Require(Math.Abs(right)<1e-6f,"Steering return to center");
            var center=new Vector3(2,1,5);
            var slow=RefinedDrivingHandling.CameraTarget(center,Vector3.forward,0,RefinedDrivingHandling.CameraMode.Chase);
            var fast=RefinedDrivingHandling.CameraTarget(center,Vector3.forward,18,RefinedDrivingHandling.CameraMode.Chase);
            var near=RefinedDrivingHandling.CameraTarget(center,Vector3.forward,0,RefinedDrivingHandling.CameraMode.Near);
            var top=RefinedDrivingHandling.CameraTarget(center,Vector3.forward,0,RefinedDrivingHandling.CameraMode.Overhead);
            var turn=RefinedDrivingHandling.CameraTarget(center,Vector3.right,0,RefinedDrivingHandling.CameraMode.Chase);
            var fallback=RefinedDrivingHandling.CameraTarget(center,Vector3.zero,0,RefinedDrivingHandling.CameraMode.Chase);
            Require(fast.Position.z<slow.Position.z&&fast.Fov>slow.Fov&&fast.Look.z>slow.Look.z,"Speed-dependent chase framing");
            Require(near.Position.z>slow.Position.z&&top.Position.y>slow.Position.y,"Distinct camera modes");
            Require(turn.Position.x<center.x&&turn.Look.x>center.x&&Math.Abs(turn.Position.z-center.z)<1e-6f&&
                fallback.Position.Equals(slow.Position),"Heading-relative and fallback camera");
            float whole=RefinedDrivingHandling.Blend(6,1f/30),half=RefinedDrivingHandling.Blend(6,1f/60);
            Require(Math.Abs(whole-(1-(1-half)*(1-half)))<1e-6f,"Frame-rate-independent smoothing");
            Debug.Log("VECTOR LAB DRIVING HANDLING PASS | symmetric steering | camera profiles | smoothing");
        }
        private static void CheckDrivingSound()
        {
            Require(Math.Abs(RefinedDrivingSound.EnginePitch(2400)-1)<1e-6&&
                RefinedDrivingSound.EnginePitch(850)<1&&RefinedDrivingSound.EnginePitch(6500)>2&&
                RefinedDrivingSound.EnginePitch(1e9)==3,"RPM pitch mapping");
            Require(RefinedDrivingSound.EngineGain(750,false)>RefinedDrivingSound.EngineGain(0,false)&&
                RefinedDrivingSound.EngineGain(750,true)<RefinedDrivingSound.EngineGain(750,false),"Load and shift gain");
            Require(RefinedDrivingSound.TireGain(0,Dt,8)==0&&RefinedDrivingSound.TireGain(100,Dt,0)==0&&
                RefinedDrivingSound.TireGain(100,Dt,8)>RefinedDrivingSound.TireGain(10,Dt,8),"Tire dissipation gain");
            Require(RefinedDrivingSound.ImpactGain(20)==0&&RefinedDrivingSound.ImpactGain(200)>0&&
                RefinedDrivingSound.ImpactGain(2400)>RefinedDrivingSound.ImpactGain(200),"Impulse gain");
            Require(RefinedDrivingSound.TireGain(double.NaN,Dt,5)==0&&RefinedDrivingSound.ImpactGain(double.NaN)==0,"Invalid gain input");
            foreach(RefinedDrivingSound.Kind kind in Enum.GetValues(typeof(RefinedDrivingSound.Kind)))
            {
                var pcm=RefinedDrivingSound.Generate(kind);
                var repeat=RefinedDrivingSound.Generate(kind);
                int expected=kind==RefinedDrivingSound.Kind.Engine||kind==RefinedDrivingSound.Kind.Tire?24000:
                    kind==RefinedDrivingSound.Kind.Impact?14400:4800;
                Require(pcm.Length==expected&&repeat.Length==expected,"PCM duration");
                double energy=0;
                for(int i=0;i<pcm.Length;i++)
                {
                    Require(Finite(pcm[i])&&Math.Abs(pcm[i])<=1&&pcm[i]==repeat[i],"PCM bounds and determinism");
                    energy+=pcm[i]*pcm[i];
                }
                Require(energy>1,"Audible PCM");
                Require(Math.Abs(pcm[0]-pcm[pcm.Length-1])<.1f,"PCM seam");
            }
            Debug.Log("VECTOR LAB DRIVING SOUND PASS | four deterministic PCM clips | bounded pitch and gain");
        }
        private static void CheckCoupledGuardCache()
        {
            var rig=RefinedUnsprungSuspension.CreateMassNeutral();
            int expected=rig.Solver.MinimumMaterialSubsteps(Dt/4)*4;
            int minimum=rig.MinimumSubsteps(Dt);
            long count=rig.MaterialGuardEvaluations;
            Require(minimum==expected&&count==1,"Cached material guard initial value");
            for(int i=0;i<10;i++)Require(rig.MinimumSubsteps(Dt)==minimum,"Repeat material guard");
            var road=new float[4];var commands=new RefinedTireDrive.Command[4];
            int substeps=Math.Max(112,minimum);
            rig.StepDriven(Dt,substeps,road,commands);
            Require(rig.MaterialGuardEvaluations==count,"Coupled tick reused guard");
            float half=Dt*.5f;
            Require(rig.MinimumSubsteps(half)==rig.Solver.MinimumMaterialSubsteps(half/4)*4&&
                rig.MaterialGuardEvaluations==count+1,"Different duration refreshes guard");
            rig.Reset();
            Require(rig.MinimumSubsteps(Dt)==minimum&&rig.MaterialGuardEvaluations==count+2,"Duration restored after reset");
            bool rejected=false;
            try{rig.StepDriven(Dt,4,road,commands);}catch(ArgumentException){rejected=true;}
            Require(rejected&&rig.Solver.ElapsedTime==0,"Cached guard must still reject unsafe resolution");
            Debug.Log("VECTOR LAB COUPLED GUARD CACHE PASS | exact duration | invalid resolution rejected");
        }
        private static void CheckChassisGroundContact()
        {
            var model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
            var rig=new RefinedUnsprungSuspension(model,Array.Empty<StaticBoxContact>(),drivingGround:true);
            var solver=rig.Solver;
            Require(solver.PlaneCount==1&&solver.BoxCount==0&&solver.PlaneGeometry(0).Normal.Equals(Vector3.up)&&
                solver.PlaneGeometry(0).Offset==0&&solver.PlaneGeometry(0).KineticFriction>0,"Driving ground configuration");
            // A detached body is not necessary to test first contact: drop
            // the real deformable chassis with the wheel support absent.
            for(int i=0;i<model.NodeCount;i++)
                solver.ApplyImpulse(i,new Vector3(1,-1,0)*model.Node(i).Mass);
            int steps=Math.Max(112,rig.MinimumSubsteps(Dt));
            for(int tick=0;tick<60&&solver.PlaneContactImpulseCount==0;tick++)
                solver.Step(Dt,steps,Vector3.down*9.81f);
            Require(solver.PlaneContactImpulseCount>0&&solver.BoxContactImpulseCount==0&&
                solver.PlaneContactImpulse.y>0&&solver.PlaneContactImpulse.x<0&&solver.ContactFrictionLoss>0,
                "Real chassis ground impact and friction");
            for(int i=0;i<model.NodeCount;i++)
                Require(solver.PlaneGeometry(0).Clearance(solver.Position(i),model.Node(i).Radius)>=-.0001f,
                    "Ground projection prevents node penetration");
            Require(Finite(solver.EnergyBalanceResidual())&&
                (solver.ContactImpulse-solver.PlaneContactImpulse).sqrMagnitude<1e-8f,"Ground ledger separation");
            rig.Reset();
            Require(solver.PlaneContactImpulseCount==0&&solver.BoxContactImpulseCount==0&&solver.PlaneContactImpulse.sqrMagnitude==0&&
                solver.BoxContactImpulse.sqrMagnitude==0&&solver.ElapsedTime==0,"Ground reset");
            var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Frontal);
            var mixed=new RefinedUnsprungSuspension(model,track.Obstacles,drivingGround:true);
            Require(mixed.Solver.PlaneCount==1&&mixed.Solver.BoxCount==1,"Ground and wall coexist");
            mixed.StepDriven(Dt,Math.Max(112,mixed.MinimumSubsteps(Dt)),new float[4],new RefinedTireDrive.Command[4]);
            Require(mixed.Solver.ElapsedTime>0&&mixed.Solver.BoxContactImpulseCount==0,"Mixed contact initialization");
            Debug.Log("VECTOR LAB CHASSIS GROUND PASS | actual chassis drop | friction | clearance | separate ledger | reset | wall coexistence");
        }
        private static void CheckSpatialSuspension()
        {
            var spatial=new RefinedSpatialSuspension();
            var solver=spatial.Solver;
            var road=new float[4];
            int substeps=Math.Max(112,solver.MinimumMaterialSubsteps(Dt/4)*4);
            Require(Math.Abs(spatial.TotalMass-1500)<.02f,"Spatial mass neutral");
            var corner=RefinedSuspensionSupport.Corner.FrontLeft;
            var rest=spatial.HubPosition(corner);
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                var sample=spatial.Evaluate(c,0);
                Require(sample.Attached&&sample.Axis.y>.9999f&&sample.Compression>0&&
                    Math.Abs(sample.GroundForce-sample.ForceOnBody.y-RefinedSpatialSuspension.WheelMass*9.81f)<.5f,
                    "Spatial rest preload");
            }
            double maxError=0;
            void Advance()
            {
                var before=spatial.Momentum();
                var tick=spatial.Step(Dt,substeps,road);
                var error=(spatial.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse).magnitude;
                Require(Finite(error)&&error<2,"Spatial coupled linear momentum");
                maxError=Math.Max(maxError,error);
            }
            for(int i=0;i<12;i++)Advance();
            Require(Math.Abs(spatial.HubPosition(corner).y-rest.y)<.04f,"Spatial rest support");
            spatial.Reset();
            spatial.ApplyHubImpulse(corner,new Vector3(4,0,3));
            Require((spatial.Momentum()-new Vector3(4,0,3)).sqrMagnitude<1e-6f,"Independent XYZ hub mass");
            for(int i=0;i<6;i++)Advance();
            var displaced=spatial.HubPosition(corner);
            var strut=spatial.Evaluate(corner,0);
            Require(displaced.x>rest.x&&displaced.z>rest.z,"Independent horizontal hub travel");
            Require(Math.Abs(strut.Axis.x)>.001f&&Math.Abs(strut.Axis.z)>.001f&&
                Math.Abs(strut.ForceOnBody.x)>.01f&&Math.Abs(strut.ForceOnBody.z)>.01f,"Three-dimensional strut force");
            Require(Vector3.Cross(strut.Mount-strut.Hub,strut.ForceOnBody).magnitude<.01f,
                "Central strut force has no artificial couple");
            var raised=spatial.Evaluate(corner,.03f);
            Require(raised.GroundForce>strut.GroundForce,"Raised road normal support");
            spatial.Reset();
            Require(spatial.HubPosition(corner).Equals(rest)&&spatial.HubVelocity(corner).sqrMagnitude==0&&
                spatial.Momentum().sqrMagnitude==0&&solver.ElapsedTime==0,"Spatial reset");
            bool rejected=false;
            try{spatial.Step(Dt,4,road);}catch(ArgumentException){rejected=true;}
            Require(rejected&&solver.ElapsedTime==0,"Spatial guard");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL SUSPENSION PASS | independent XYZ hubs | central force | max momentum residual {maxError:F6} Ns"));
        }
        private static void CheckSpatialGuideLinks()
        {
            var guided=new RefinedSpatialSuspension(guided:true);
            var free=new RefinedSpatialSuspension();
            var corner=RefinedSuspensionSupport.Corner.FrontLeft;
            var road=new float[4];
            int steps=Math.Max(112,guided.Solver.MinimumMaterialSubsteps(Dt/4)*4);
            Require(guided.Guided&&!free.Guided,"Opt-in guide mode");
            for(int i=0;i<4;i++)
            for(int slot=0;slot<2;slot++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                var g=guided.EvaluateGuide(c,slot);
                Require(g.Attached&&g.RestLength>.1f&&Math.Abs(g.Extension)<1e-6f&&
                    g.ForceOnHub.sqrMagnitude<1e-6f&&!free.EvaluateGuide(c,slot).Attached,"Unloaded guide rest geometry");
            }
            var impulse=new Vector3(-20,0,15);
            guided.ApplyHubImpulse(corner,impulse);free.ApplyHubImpulse(corner,impulse);
            var velocity=guided.HubVelocity(corner);
            var force=Vector3.zero;
            for(int slot=0;slot<2;slot++)
            {
                var g=guided.EvaluateGuide(corner,slot);
                Require(Vector3.Cross(g.Anchor-g.Hub,g.ForceOnHub).magnitude<.01f,"Guide central force");
                force+=g.ForceOnHub;
            }
            Require(Vector3.Dot(force,velocity)<0,"Guide damping opposes relative axial motion");
            float HorizontalOffset(RefinedSpatialSuspension rig)
            {
                var sample=rig.Evaluate(corner,0);
                var offset=sample.Hub-sample.Mount;offset.y=0;
                return offset.magnitude;
            }
            double maxError=0;
            float guidedPeak=0,freePeak=0;
            bool transferred=false;
            for(int i=0;i<24;i++)
            {
                var before=guided.Momentum();
                var tick=guided.Step(Dt,steps,road);
                var error=(guided.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse).magnitude;
                Require(Finite(error)&&error<2,"Guide internal impulse balance");
                maxError=Math.Max(maxError,error);
                transferred|=tick.GuideImpulseOnBody.sqrMagnitude>1e-6f;
                var baseline=free.Step(Dt,steps,road);
                Require(baseline.GuideImpulseOnBody.sqrMagnitude==0,"Free baseline no guide force");
                guidedPeak=Math.Max(guidedPeak,HorizontalOffset(guided));
                freePeak=Math.Max(freePeak,HorizontalOffset(free));
            }
            Require(transferred&&freePeak>.001f&&guidedPeak<freePeak,"Guide links limit relative hub excursion");
            guided.Reset();
            Require(guided.EvaluateGuide(corner,0).ForceOnHub.sqrMagnitude<1e-6f&&guided.Momentum().sqrMagnitude==0,
                "Guide reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL GUIDE PASS | guided peak {guidedPeak:F6} m | free peak {freePeak:F6} m | max momentum residual {maxError:F6} Ns"));
        }
        private static void CheckSpatialAttitude()
        {
            // Exact synthetic reference geometry: verify sign and yaw invariance
            // independently of the uncalibrated chassis dynamics.
            foreach(float yaw in new[]{0f,45f,120f})
            foreach(float pitch in new[]{-12f,0f,12f})
            foreach(float roll in new[]{-8f,0f,8f})
            {
                var q=Quaternion.AngleAxis(yaw,Vector3.up)*Quaternion.AngleAxis(-pitch,Vector3.right)*
                    Quaternion.AngleAxis(roll,Vector3.forward);
                var forward=q*Vector3.forward;var right=q*Vector3.right;
                var center=new Vector3(2,3,-4);
                var attitude=RefinedSpatialSuspension.MeasureAttitude(center+forward,center-forward,center+right,center-right);
                Require(Math.Abs(attitude.PitchDegrees-pitch)<.001f&&Math.Abs(attitude.RollDegrees-roll)<.001f,
                    "Body attitude sign and yaw invariance");
                Require(Math.Abs(Vector3.Dot(attitude.Forward,attitude.Right))<1e-5f&&
                    Vector3.Dot(attitude.Up,q*Vector3.up)>.9999f,"Orthonormal body frame");
            }
            var empty=new RefinedSpatialSuspension.WheelLoads();
            Require(empty.FrontFraction==0&&empty.RightFraction==0,"Zero load ratios");
            var loads=new RefinedSpatialSuspension.WheelLoads(100,200,300,400);
            Require(loads.Total==1000&&loads.Front==300&&loads.Right==600&&Math.Abs(loads.FrontFraction-.3f)<1e-6f&&
                Math.Abs(loads.RightFraction-.6f)<1e-6f,"Corner load aggregation");
            Debug.Log("VECTOR LAB SPATIAL ATTITUDE PASS | 27 reference poses | corner load aggregation");
        }
        private static void CheckSpatialTireDrive()
        {
            var rig=new RefinedSpatialSuspension(guided:true);
            var solver=rig.Solver;
            int steps=Math.Max(112,solver.MinimumMaterialSubsteps(Dt/4)*4);
            var road=new float[4];var commands=new RefinedTireDrive.Command[4];
            var front=RefinedSuspensionSupport.Corner.FrontLeft;
            double maxError=0,maxAngular=0;
            var initial=rig.InstantaneousLoads(road);
            Require(Math.Abs(initial.Total-rig.TotalMass*9.81f)<2,"Initial total wheel load");
            float maxFrontChange=0,maxSideChange=0,maxPitch=0,maxRoll=0;
            Directory.CreateDirectory("Logs/ResearchHarness");
            using var loadsCsv=new StreamWriter("Logs/ResearchHarness/refined-spatial-load-transfer.csv");
            loadsCsv.WriteLine("scenario,tick,fl_n,fr_n,rl_n,rr_n,total_n,front_fraction,right_fraction,pitch_deg,roll_deg,forward_m_s,lateral_m_s,ax_m_s2,az_m_s2");
            string scenario="launch";int sampleIndex=0;
            void Set(double torque,double brake=0,double surface=1,double steer=0)
            {
                for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(torque,brake,surface,steer);
            }
            RefinedSpatialSuspension.Tick Advance()
            {
                var before=rig.Momentum();
                var tick=rig.StepDriven(Dt,steps,road,commands);
                var error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse).magnitude;
                Require(Finite(error)&&error<2,"Spatial tire external impulse balance");
                Require(Finite(tick.DriveWork)&&Finite(tick.TireLoss)&&Finite(tick.BrakeLoss)&&
                    tick.TireLoss>=-1e-6&&tick.BrakeLoss>=-1e-6&&tick.MaxAngularResidual<1e-8,"Spatial tire energy and spin audit");
                maxError=Math.Max(maxError,error);maxAngular=Math.Max(maxAngular,tick.MaxAngularResidual);
                var loads=tick.MeanLoads;var attitude=rig.Attitude();
                Require(Finite(loads.Total)&&loads.FrontLeft>=0&&loads.FrontRight>=0&&loads.RearLeft>=0&&loads.RearRight>=0&&
                    Math.Abs(loads.Total*Dt-tick.GroundImpulse.y)<.01f,"Mean load matches applied ground impulse");
                Require(Finite(attitude.PitchDegrees)&&Finite(attitude.RollDegrees)&&loads.FrontFraction>=0&&
                    loads.FrontFraction<=1&&loads.RightFraction>=0&&loads.RightFraction<=1,"Finite body attitude and load fractions");
                if(scenario=="launch"||scenario=="brake")
                {
                    maxFrontChange=Math.Max(maxFrontChange,Math.Abs(loads.FrontFraction-initial.FrontFraction));
                    maxPitch=Math.Max(maxPitch,Math.Abs(attitude.PitchDegrees));
                }
                if(scenario=="left"||scenario=="right")
                {
                    maxSideChange=Math.Max(maxSideChange,Math.Abs(loads.RightFraction-initial.RightFraction));
                    maxRoll=Math.Max(maxRoll,Math.Abs(attitude.RollDegrees));
                }
                var v=rig.Momentum()/rig.TotalMass;
                var acceleration=(rig.Momentum()-before)/(rig.TotalMass*Dt);
                loadsCsv.WriteLine(FormattableString.Invariant($"{scenario},{++sampleIndex},{loads.FrontLeft:R},{loads.FrontRight:R},{loads.RearLeft:R},{loads.RearRight:R},{loads.Total:R},{loads.FrontFraction:R},{loads.RightFraction:R},{attitude.PitchDegrees:R},{attitude.RollDegrees:R},{Vector3.Dot(v,attitude.Forward):R},{Vector3.Dot(v,attitude.Right):R},{acceleration.x:R},{acceleration.z:R}"));
                return tick;
            }
            var arm=rig.ContactPoint(front)-rig.HubPosition(front);
            Require(Math.Abs(arm.y+RefinedUnsprungSuspension.Radius)<1e-6f&&arm.x==0&&arm.z==0,
                "Effective rolling contact arm");
            Set(150);commands[3]=new RefinedTireDrive.Command(0,-1);
            bool rejected=false;
            try{rig.StepDriven(Dt,steps,road,commands);}catch(ArgumentException){rejected=true;}
            Require(rejected&&solver.ElapsedTime==0&&rig.AngularSpeed(front)==0,"Invalid spatial command has no side effects");
            Set(150);
            double work=0;
            for(int i=0;i<48;i++)work+=Advance().DriveWork;
            float forward=rig.Momentum().z;
            Require(work>0&&forward>10&&solver.Momentum().z>1&&rig.AngularSpeed(front)>0,
                "Hub traction transfers to deformable chassis through guide links");
            scenario="brake";sampleIndex=0;Set(0,600);
            for(int i=0;i<72;i++)Advance();
            Require(Math.Abs(rig.Momentum().z)<forward&&Math.Abs(rig.AngularSpeed(front))<2,"Spatial braking");
            scenario="reverse";sampleIndex=0;rig.Reset();Set(-150);
            for(int i=0;i<24;i++)Advance();
            Require(rig.Momentum().z< -5&&rig.AngularSpeed(front)<0,"Spatial reverse");
            scenario="frictionless";sampleIndex=0;rig.Reset();Set(150,0,0);
            for(int i=0;i<6;i++)Require(Advance().TireImpulse.sqrMagnitude==0,"Frictionless hub");
            Require(rig.AngularSpeed(front)>0&&Math.Abs(rig.Momentum().z)<.01f,"Free wheel spin without traction");
            scenario="airborne";sampleIndex=0;rig.Reset();Set(150);
            for(int i=0;i<4;i++)road[i]=-1;
            for(int i=0;i<6;i++){var t=Advance();Require(t.TireImpulse.sqrMagnitude==0&&t.MeanLoads.Total==0,"Airborne hub and zero load");}
            Require(rig.AngularSpeed(front)>0,"Airborne spin");
            Array.Clear(road,0,4);
            float Turn(double angle)
            {
                scenario=angle<0?"left":"right";sampleIndex=0;
                rig.Reset();Set(150,0,1,angle);
                float first=Advance().TireImpulse.x;
                for(int i=1;i<48;i++)Advance();
                return first;
            }
            Require(Turn(25)>0&&Turn(-25)<0,"Mirrored steering traction");
            Require(maxFrontChange>1e-5f&&maxSideChange>1e-5f&&maxPitch>1e-5f&&maxRoll>1e-5f,"Measurable dynamic load and attitude response");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL LOAD TRANSFER | front fraction delta {maxFrontChange:F6} | right fraction delta {maxSideChange:F6} | pitch {maxPitch:F4} deg | roll {maxRoll:F4} deg | diagnostic, not calibrated"));
            rig.Reset();
            Require(rig.AngularSpeed(front)==0&&rig.Momentum().sqrMagnitude==0&&solver.ElapsedTime==0,"Driven spatial reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL TIRE PASS | launch momentum {forward:F4} Ns | max momentum residual {maxError:F6} Ns | axle residual {maxAngular:E3} Nms"));
        }
        private static void CheckSpatialRolloverFoundation()
        {
            var upright=new RefinedSpatialSuspension(guided:true);
            var torque=new Vector3(3,-4,5);
            var before=upright.Solver.AngularMomentum(Vector3.zero);
            upright.ApplyBodyAngularImpulse(torque);
            Require(upright.Momentum().magnitude<.001f&&
                (upright.Solver.AngularMomentum(Vector3.zero)-before-torque).magnitude<.002f,
                "Three-axis force couple: pure angular impulse");
            upright.Reset();
            Require(upright.Momentum().sqrMagnitude==0,"Torque reset");
            // A rigidly transformed starting pose preserves all original
            // link lengths. Actual free fall and node contact occur in the solver.
            var rig=new RefinedSpatialSuspension(guided:true,groundContact:true,initialRollDegrees:180,initialClearance:.025f);
            var solver=rig.Solver;
            var road=new float[4];
            var initial=rig.Attitude();
            Require(initial.Up.y<-.999f&&Math.Abs(initial.RollDegrees)>179.9f&&solver.PlaneCount==1,"Inverted initial pose");
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                Require(rig.Evaluate(c,0).Axis.y<-.999f,"Hub pose follows body inversion");
                for(int slot=0;slot<2;slot++)
                    Require(Math.Abs(rig.EvaluateGuide(c,slot).Extension)<1e-5f,"Rotated guide rest length");
            }
            int steps=Math.Max(112,solver.MinimumMaterialSubsteps(Dt/4)*4);
            double maxError=0;
            float contact=0;
            int ticks=0;
            while(solver.PlaneContactImpulseCount==0&&ticks<36)
            {
                var p=rig.Momentum();
                var tick=rig.Step(Dt,steps,road);ticks++;
                var error=(rig.Momentum()-p-tick.GroundImpulse-tick.GravityImpulse-tick.BodyContactImpulse).magnitude;
                Require(Finite(error)&&error<2,"Inverted drop external impulse balance");
                maxError=Math.Max(maxError,error);
                contact+=tick.BodyContactImpulse.y;
            }
            Require(solver.PlaneContactImpulseCount>0&&contact>0&&solver.BoxContactImpulseCount==0,
                "Actual inverted chassis ground impact");
            var model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
            for(int i=0;i<model.NodeCount;i++)
                Require(solver.PlaneGeometry(0).Clearance(solver.Position(i),model.Node(i).Radius)>=-.0001f,
                    "Inverted ground nonpenetration");
            rig.Reset();
            Require(solver.ElapsedTime==0&&solver.PlaneContactImpulseCount==0&&rig.Momentum().sqrMagnitude==0&&
                rig.Attitude().Up.y<-.999f,"Inverted pose reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL ROLLOVER FOUNDATION PASS | force couple | inverted drop {ticks} ticks | contact {contact:F4} Ns | residual {maxError:F6} Ns"));
        }
        private static void CheckSpatialRoad()
        {
            var grade=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,.03f);
            var bank=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Bank,.08f);
            var ripple=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Ripple,.08f,8);
            var point=new Vector3(.7f,1,1.2f);
            var g=grade.At(point);var b=bank.At(point);var w=ripple.At(point);
            Require(Math.Abs(g.Point.y-.036f)<1e-6f&&g.Normal.z<0&&g.Normal.x==0&&
                Math.Abs(b.Point.y-.056f)<1e-6f&&b.Normal.x<0&&b.Normal.z==0,"Road grade and bank geometry");
            float d=.001f;
            float dx=(ripple.At(point+Vector3.right*d).Point.y-ripple.At(point-Vector3.right*d).Point.y)/(2*d);
            float dz=(ripple.At(point+Vector3.forward*d).Point.y-ripple.At(point-Vector3.forward*d).Point.y)/(2*d);
            Require((w.Normal-new Vector3(-dx,1,-dz).normalized).magnitude<.001f&&
                (ripple.At(point+Vector3.forward*8).Normal-w.Normal).magnitude<1e-5f,"Ripple analytic normal and periodicity");
            var rig=new RefinedSpatialSuspension(guided:true);
            int steps=Math.Max(112,rig.Solver.MinimumMaterialSubsteps(Dt/4)*4);
            var commands=new RefinedTireDrive.Command[4];
            for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(150,0,1,10);
            var flat=new RefinedSpatialRoad();
            var legacy=rig.StepDriven(Dt,steps,new float[4],commands);
            var legacyMomentum=rig.Momentum();
            rig.Reset();
            var modern=rig.StepOnRoad(Dt,steps,flat,commands);
            Require((modern.GroundImpulse-legacy.GroundImpulse).magnitude<.001f&&
                (modern.TireImpulse-legacy.TireImpulse).magnitude<.001f&&
                (rig.Momentum()-legacyMomentum).magnitude<.001f,"Flat road equivalence");
            double maxError=0;
            foreach(var road in new[]{grade,bank,ripple})
            {
                rig.Reset();float totalNormal=0;Vector3 totalTire=Vector3.zero;
                for(int i=0;i<24;i++)
                {
                    var before=rig.Momentum();
                    var tick=rig.StepOnRoad(Dt,steps,road,commands);
                    var error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse).magnitude;
                    Require(Finite(error)&&error<2&&tick.TireLoss>=-1e-6&&tick.MaxAngularResidual<1e-8,
                        "Road impulse and contact audit");
                    maxError=Math.Max(maxError,error);
                    totalNormal+=tick.GroundImpulse.y;totalTire+=tick.TireImpulse;
                    if(road.Shape!=RefinedSpatialRoad.Profile.Ripple)
                    {
                        var n=road.At(Vector3.zero).Normal;
                        Require(Vector3.Cross(tick.GroundImpulse,n).magnitude<.001f&&
                            Math.Abs(Vector3.Dot(tick.TireImpulse,n))<.001f,"Normal and tangent separation");
                        Require(Math.Abs(tick.MeanLoads.Total*Dt-tick.GroundImpulse.magnitude)<.01f,"Slope normal load ledger");
                    }
                }
                Require(totalNormal>0&&totalTire.magnitude>0,"Road support and traction");
            }
            rig.Reset();
            var ice=new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,.03f,grip:0);
            var noGrip=rig.StepOnRoad(Dt,steps,ice,commands);
            Require(noGrip.TireImpulse.sqrMagnitude==0&&noGrip.GroundImpulse.z<0&&
                rig.AngularSpeed(RefinedSuspensionSupport.Corner.FrontLeft)>0,"Frictionless incline still has normal reaction");
            var bodyGround=new RefinedSpatialSuspension(guided:true,groundContact:true);
            bool rejected=false;
            try{bodyGround.StepOnRoad(Dt,steps,grade);}catch(ArgumentException){rejected=true;}
            Require(rejected&&bodyGround.Solver.ElapsedTime==0,"Reject mixed flat body and curved wheel terrain");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL ROAD PASS | flat equivalence | grade bank ripple | zero grip | max momentum residual {maxError:F6} Ns"));
        }
        private static void CheckSpatialWheelFailure()
        {
            var rig=new RefinedSpatialSuspension(guided:true,breakable:true);
            var solver=rig.Solver;
            int steps=Math.Max(112,solver.MinimumMaterialSubsteps(Dt/4)*4);
            var corner=RefinedSuspensionSupport.Corner.FrontLeft;
            var road=new float[4];var commands=new RefinedTireDrive.Command[4];
            double maxError=0;
            RefinedSpatialSuspension.Tick Advance()
            {
                var before=rig.Momentum();
                var tick=rig.StepDriven(Dt,steps,road,commands);
                var error=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                Require(Finite(error)&&error<2,"Wheel failure momentum balance");
                maxError=Math.Max(maxError,error);
                return tick;
            }
            for(int i=0;i<12;i++)Advance();
            Require(rig.BrokenGuideCount==0&&rig.DetachedWheelCount==0,"Ordinary rest does not break guides");
            rig.Reset();
            // Physically pull the hub outward until the strain threshold is crossed.
            rig.ApplyHubImpulse(corner,new Vector3(-600,0,0));
            for(int i=0;i<24&&rig.BrokenGuideCount==0;i++)Advance();
            int failed=0;
            for(int slot=0;slot<2;slot++)
            {
                var failure=rig.Failure(corner,slot);
                if(failure.Cause==RefinedSpatialSuspension.FailureCause.Overstrain)
                {
                    failed++;
                    Require(Math.Abs(failure.Strain)>=RefinedSpatialSuspension.GuideBreakStrain&&
                        failure.Time>=0&&failure.Time<=solver.ElapsedTime,"Physical overstrain failure record");
                    Require(!rig.EvaluateGuide(corner,slot).Attached&&rig.EvaluateGuide(corner,slot).ForceOnHub.sqrMagnitude==0,
                        "Broken guide cannot transmit force");
                }
            }
            Require(failed>0,"Actual overload breaks a guide");
            rig.Reset();
            commands[0]=new RefinedTireDrive.Command(150,0,0);
            Advance();
            Require(rig.AngularSpeed(corner)>0,"Powered wheel before release");
            var position=rig.HubPosition(corner);var velocity=rig.HubVelocity(corner);
            var spin=rig.AngularSpeed(corner);var momentum=rig.Momentum();
            Require(rig.BreakGuide(corner,0)&&!rig.IsWheelDetached(corner)&&rig.BrokenGuideCount==1&&
                rig.EvaluateGuide(corner,1).Attached,"One guide fails without releasing whole hub");
            Require(!rig.BreakGuide(corner,0)&&rig.BrokenGuideCount==1,"Repeated failure is idempotent");
            Require(rig.BreakGuide(corner,1)&&rig.IsWheelDetached(corner)&&rig.DetachedWheelCount==1&&rig.BrokenGuideCount==2,
                "Second guide failure releases hub");
            Require(rig.HubPosition(corner).Equals(position)&&rig.HubVelocity(corner).Equals(velocity)&&
                rig.AngularSpeed(corner)==spin&&rig.Momentum().Equals(momentum),"Release adds no artificial impulse or spin");
            Require(!rig.Evaluate(corner,0).Attached&&rig.Evaluate(corner,0).ForceOnBody.sqrMagnitude==0&&
                !rig.EvaluateGuide(corner,1).Attached,"Detached strut and guides inactive");
            for(int i=0;i<4;i++)road[i]=-2;
            commands[0]=new RefinedTireDrive.Command(500,500,1,25);
            var airborne=Advance();
            Require(airborne.DriveWork==0&&airborne.BrakeLoss==0&&airborne.TireImpulse.sqrMagnitude==0&&
                rig.AngularSpeed(corner)==spin,"Detached hub ignores engine and brake commands");
            Require((rig.HubVelocity(corner)-velocity-Vector3.down*(9.81f*Dt)).magnitude<1e-5f,
                "Detached airborne hub moves under gravity");
            Array.Clear(road,0,4);
            var rolling=Advance();
            Require(rolling.DriveWork==0&&rolling.BrakeLoss==0&&rolling.TireImpulse.sqrMagnitude>0,
                "Released spinning wheel retains road traction");
            Require(Math.Abs(rig.TotalMass-1500)<.02f,"Wheel separation preserves system mass");
            rig.Reset();
            Require(rig.BrokenGuideCount==0&&rig.DetachedWheelCount==0&&rig.EvaluateGuide(corner,0).Attached&&
                rig.AngularSpeed(corner)==0&&rig.Failure(corner,0).Cause==RefinedSpatialSuspension.FailureCause.None,"Wheel damage reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL WHEEL FAILURE PASS | physical overstrain | commanded release | independent rolling | max momentum residual {maxError:F6} Ns"));
        }
        private static void CheckSpatialDifferential()
        {
            var open=new RefinedAxleDifferential();
            var limited=new RefinedAxleDifferential(RefinedAxleDifferential.Mode.LimitedSlip,200);
            var locked=new RefinedAxleDifferential(RefinedAxleDifferential.Mode.Locked);
            double inertia=RefinedWheelRotation.DefaultInertia,h=Dt/4;
            foreach(double torque in new[]{-600.0,0,600.0})
            {
                var split=open.Distribute(torque,true,true);
                Require(split.Left==torque*.5&&split.Right==torque*.5&&split.Rejected==0,"Open equal torque split");
                var broken=open.Distribute(torque,true,false);
                Require(broken.Left==0&&broken.Right==0&&broken.Rejected==torque,"Disconnected axle input rejection");
            }
            var free=open.Couple(20,0,inertia,h);
            var clutch=limited.Couple(20,0,inertia,h);
            var solid=locked.Couple(20,0,inertia,h);
            Require(free.LeftSpeed==20&&free.RightSpeed==0&&free.Loss==0,"Open permits differential speed");
            Require(clutch.LeftSpeed<20&&clutch.RightSpeed>0&&clutch.LeftSpeed>clutch.RightSpeed&&
                Math.Abs(clutch.LeftImpulse)<=200*h+1e-10&&clutch.Loss>0,"Limited slip bounded passive clutch");
            Require(Math.Abs(solid.LeftSpeed-10)<1e-10&&Math.Abs(solid.RightSpeed-10)<1e-10&&solid.Loss>0,"Locked shaft common speed");
            foreach(var x in new[]{clutch,solid})
            {
                double before=.5*inertia*400,after=.5*inertia*(x.LeftSpeed*x.LeftSpeed+x.RightSpeed*x.RightSpeed);
                Require(Math.Abs(before-after-x.Loss)<1e-8&&Math.Abs(x.Residual)<1e-8,"Clutch energy and angular balance");
            }
            var opposite=limited.Couple(-20,0,inertia,h);
            Require(Math.Abs(opposite.LeftSpeed+clutch.LeftSpeed)<1e-10&&Math.Abs(opposite.RightSpeed+clutch.RightSpeed)<1e-10&&
                Math.Abs(opposite.Loss-clutch.Loss)<1e-10,"Reverse clutch symmetry");
            var disconnected=locked.Couple(20,0,inertia,h,false);
            Require(disconnected.LeftSpeed==20&&disconnected.RightSpeed==0&&disconnected.Loss==0,"Disconnected clutch inactive");

            var rig=new RefinedSpatialSuspension(guided:true,breakable:true);
            int steps=Math.Max(112,rig.Solver.MinimumMaterialSubsteps(Dt/4)*4);
            var road=new float[4];var commands=new RefinedTireDrive.Command[4];
            var left=RefinedSuspensionSupport.Corner.RearLeft;
            var right=RefinedSuspensionSupport.Corner.RearRight;
            commands[2]=new RefinedTireDrive.Command(150,0,0);
            commands[3]=new RefinedTireDrive.Command(150);
            double maxError=0;
            RefinedSpatialSuspension.Tick Advance(RefinedAxleDifferential differential)
            {
                var before=rig.Momentum();
                var t=rig.StepRearAxle(Dt,steps,road,commands,differential);
                double error=(rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                Require(Finite(error)&&error<2&&t.DifferentialLoss>=0&&t.MaxDifferentialResidual<1e-8&&
                    t.MaxAngularResidual<1e-8,"Coupled axle momentum and clutch audit");
                maxError=Math.Max(maxError,error);
                return t;
            }
            double RunMode(RefinedAxleDifferential differential)
            {
                rig.Reset();double loss=0;
                for(int i=0;i<12;i++)
                {
                    var t=Advance(differential);
                    Require(Math.Abs(t.RearInputAngularImpulse-300*Dt)<1e-5&&t.RejectedAxleAngularImpulse==0,
                        "Rear axle input ledger");
                    loss+=t.DifferentialLoss;
                }
                Require(Math.Abs(rig.RearCarrierRpm-(rig.Rpm(left)+rig.Rpm(right))*.5)<1e-8,"Carrier speed mean");
                Require(differential.Kind==RefinedAxleDifferential.Mode.Open?loss==0:loss>0,"Clutch loss in split grip");
                return Math.Abs(rig.AngularSpeed(left)-rig.AngularSpeed(right));
            }
            double openGap=RunMode(open),limitedGap=RunMode(limited),lockedGap=RunMode(locked);
            Require(openGap>.01&&limitedGap<openGap&&lockedGap<1e-8,"Split grip differential speed response");
            rig.Reset();
            rig.BreakGuide(left,0);rig.BreakGuide(left,1);
            var failed=Advance(locked);
            Require(failed.RearInputAngularImpulse==0&&Math.Abs(failed.RejectedAxleAngularImpulse-300*Dt)<1e-5&&
                failed.DriveWork==0&&failed.DifferentialLoss==0,"Detached shaft rejects axle drive and coupling");
            rig.Reset();
            Require(rig.RearCarrierRpm==0&&rig.DetachedWheelCount==0,"Differential reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL DIFFERENTIAL PASS | open gap {openGap:F4} | LSD gap {limitedGap:F4} | locked gap {lockedGap:F4} rad/s | max momentum residual {maxError:F6} Ns"));
        }
        // The batch face-sweep prefilter must not change a single bit of state:
        // same positions, velocities, fractures and face impulse records.
        internal static void RequireSameSolverState(NodeBeamSolver a,NodeBeamSolver b,string label)
        {
            for(int i=0;i<a.NodeCount;i++)
            {
                Vector3 x=a.Position(i),y=b.Position(i),u=a.Velocity(i),w=b.Velocity(i);
                Require(x.x==y.x&&x.y==y.y&&x.z==y.z&&u.x==w.x&&u.y==w.y&&u.z==w.z,label+" node state");
            }
            for(int i=0;i<a.BeamCount;i++)Require(a.IsBroken(i)==b.IsBroken(i),label+" fracture");
            for(int i=0;i<a.FaceContactCount;i++)
                Require(a.FaceImpulseCount(i)==b.FaceImpulseCount(i)&&a.FaceImpulseMagnitude(i)==b.FaceImpulseMagnitude(i),label+" face impulses");
        }
        public static void CheckFaceSweepPrefilter(IFaceSweepPrefilter prefilter,string name)
        {
            // 1. Integrated driving: launch, steering and braking.
            var plain=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var fast=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            // The near-face list replaces the prefilter; plain keeps it, so both are compared.
            fast.Rig.Solver.CullFaceContacts=false;fast.Rig.Solver.FaceSweepPrefilter=prefilter;
            for(int t=0;t<180;t++)
            {
                var input=t<90?new RefinedSpatialDrivingSession.Input(gas:true):
                    t<140?new RefinedSpatialDrivingSession.Input(gas:true,steer:.7f):new RefinedSpatialDrivingSession.Input(brake:true);
                plain.Step(input);fast.Step(input);
                RequireSameSolverState(plain.Rig.Solver,fast.Rig.Solver,name+" driving");
                for(int c=0;c<4;c++)
                {
                    var corner=(RefinedSuspensionSupport.Corner)c;
                    Require(plain.Rig.HubPosition(corner).Equals(fast.Rig.HubPosition(corner))&&
                        plain.Rig.AngularSpeed(corner)==fast.Rig.AngularSpeed(corner),name+" driving hubs");
                }
            }
            long drivingSkips=fast.Rig.Solver.FaceSweepPrefilterSkippedGroups;
            Require(drivingSkips>0&&fast.Rig.Solver.FaceSweepPrefilterEvaluations>0,name+" driving prefilter active");
            // 2. Frontal wall crash at 6 m/s: many face responses invalidate the
            // flags mid-sweep and the per-group path must take over.
            var model=new RefinedFrontChassis(refineCabinSkin:true);
            var reference=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearch,frontalWall:true);
            var crash=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearch,frontalWall:true);
            crash.FaceSweepPrefilter=prefilter;
            foreach(var solver in new[]{reference,crash})
                for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,Vector3.forward*6*model.Node(i).Mass);
            long responses=0;
            for(int frame=0;frame<20;frame++)
            {
                reference.Step(1f/120,256,Vector3.zero);crash.Step(1f/120,256,Vector3.zero);
                RequireSameSolverState(reference,crash,name+" crash");
            }
            for(int i=0;i<crash.FaceContactCount;i++)responses+=crash.FaceImpulseCount(i);
            Require(responses>0&&crash.FaceSweepPrefilterSkippedGroups>0,name+" crash exercised face responses and prefilter");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB FACE SWEEP PREFILTER PASS | {name} | bit-identical driving 180 ticks and 6 m/s wall crash | skipped groups {drivingSkips}/{crash.FaceSweepPrefilterSkippedGroups} | crash face impulses {responses}"));
        }
        private static void CheckSpatialDrivingSession()
        {
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var rig=session.Rig;
            Require(rig.GroundContact&&rig.Guided&&session.Substeps>=112,"Integrated flat driving configuration");
            double maxError=0;
            var timings=new System.Collections.Generic.List<double>();
            Directory.CreateDirectory("Logs/ResearchHarness");
            using var csv=new StreamWriter("Logs/ResearchHarness/refined-spatial-driving-session.csv");
            csv.WriteLine("scenario,tick,speed_m_s,gear,rpm,steering_deg,roll_deg,pitch_deg,fl_n,fr_n,rl_n,rr_n,drive_j,tire_loss_j,brake_loss_j,differential_loss_j,broken_guides,detached_wheels,momentum_residual_ns,step_ms");
            RefinedSpatialSuspension.Tick Advance(RefinedSpatialDrivingSession s,RefinedSpatialDrivingSession.Input input,string name)
            {
                var before=s.Rig.Momentum();
                long start=System.Diagnostics.Stopwatch.GetTimestamp();
                var t=s.Step(input);
                double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                timings.Add(ms);
                double error=(s.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                Require(Finite(error)&&error<2&&Finite(t.DriveWork)&&t.TireLoss>=-1e-6&&t.BrakeLoss>=-1e-6&&
                    t.DifferentialLoss>=0&&t.MaxAngularResidual<1e-8&&t.MaxDifferentialResidual<1e-8,
                    "Integrated driving impulse and energy audit");
                Require(Finite(s.ForwardSpeed)&&Math.Abs(s.Steering)<=26.001&&
                    s.Powertrain.EngineRpm>=RefinedDrivingPowertrain.IdleRpm-1e-6&&
                    s.Powertrain.EngineRpm<=RefinedDrivingPowertrain.RedlineRpm+1e-6,"Integrated driving state bounds");
                maxError=Math.Max(maxError,error);
                var a=s.Rig.Attitude();var l=t.MeanLoads;
                csv.WriteLine(FormattableString.Invariant($"{name},{s.Ticks},{s.ForwardSpeed:R},{s.Powertrain.Gear},{s.Powertrain.EngineRpm:R},{s.Steering:R},{a.RollDegrees:R},{a.PitchDegrees:R},{l.FrontLeft:R},{l.FrontRight:R},{l.RearLeft:R},{l.RearRight:R},{t.DriveWork:R},{t.TireLoss:R},{t.BrakeLoss:R},{t.DifferentialLoss:R},{s.Rig.BrokenGuideCount},{s.Rig.DetachedWheelCount},{error:R},{ms:F6}"));
                return t;
            }
            bool rejected=false;
            try{session.Step(new RefinedSpatialDrivingSession.Input(steer:float.NaN));}catch(ArgumentException){rejected=true;}
            Require(rejected&&session.Ticks==0&&rig.Solver.ElapsedTime==0&&session.Powertrain.EngineRpm==RefinedDrivingPowertrain.IdleRpm,
                "Invalid input rejected before state changes");
            var gas=new RefinedSpatialDrivingSession.Input(gas:true);
            double Launch()
            {
                double work=0;
                for(int i=0;i<72;i++)work+=Advance(session,gas,"launch").DriveWork;
                Require(work>0&&session.ForwardSpeed>.2f&&session.Center.z>0&&session.Powertrain.Gear>=1,"Automatic spatial launch");
                return work;
            }
            double launchWork=Launch();float launchSpeed=session.ForwardSpeed;
            var launched=rig.Momentum();var center=session.Center;
            session.Reset();
            Require(session.Ticks==0&&session.Steering==0&&session.Powertrain.Gear==1&&rig.Momentum().sqrMagnitude==0,"Full driving session reset");
            double repeat=Launch();
            Require((rig.Momentum()-launched).magnitude<.01f&&(session.Center-center).magnitude<.0001f&&
                Math.Abs(repeat-launchWork)<.01,"Deterministic launch after reset");
            double brakeLoss=0;
            for(int i=0;i<120;i++)brakeLoss+=Advance(session,new RefinedSpatialDrivingSession.Input(brake:true),"brake").BrakeLoss;
            Require(brakeLoss>0&&Math.Abs(session.ForwardSpeed)<launchSpeed,"Automatic spatial brake");
            session.Reset();
            for(int i=0;i<84;i++)Advance(session,new RefinedSpatialDrivingSession.Input(reverse:true),"reverse");
            Require(session.Powertrain.Gear==-1&&session.ForwardSpeed<-.1f,"Automatic spatial reverse");
            session.Reset();
            for(int i=0;i<48;i++)Advance(session,new RefinedSpatialDrivingSession.Input(gas:true,steer:1),"steer");
            Require(session.Steering>20&&Math.Abs(session.Heading.x)>.0001f,"Input steering through actual chassis");
            // Long-horizon support: the strut top must stay above the hub so the
            // body neither falls through the wheels at idle nor stalls under throttle.
            session.Reset();
            double idleBodyContact=0;
            for(int i=0;i<240;i++)idleBodyContact+=Advance(session,new RefinedSpatialDrivingSession.Input(),"idle").BodyContactImpulse.magnitude;
            float weight=rig.TotalMass*9.81f,idleLoad=session.LastTick.MeanLoads.Total;
            Require(idleBodyContact==0&&Math.Abs(idleLoad-weight)<.05f*weight&&Math.Abs(session.ForwardSpeed)<.05f,
                "Sustained idle wheel support without body ground contact");
            // Driving supports: the front subframe and engine carry 1 g without
            // sagging onto the underbody (previously ~12 cm sag and constant contact).
            var solver=rig.Solver;
            float subframeSag=0;
            foreach(int node in new[]{88,89})subframeSag=Math.Max(subframeSag,rig.Model.Node(node).Position.y-solver.Position(node).y);
            float bodyDrop=0,transmissionDrop=0;
            foreach(int node in new[]{14,15,28,29})bodyDrop+=(rig.Model.Node(node).Position.y-solver.Position(node).y)/4;
            for(int node=98;node<106;node++)transmissionDrop+=(rig.Model.Node(node).Position.y-solver.Position(node).y)/8;
            Require(Math.Abs(transmissionDrop-bodyDrop)<.02f,"Driving supports hold the transmission at idle: "+(transmissionDrop-bodyDrop));
            long idleFaceImpulses=0;
            for(int i=0;i<solver.FaceContactCount;i++)idleFaceImpulses+=solver.FaceImpulseCount(i);
            Require(rig.Model.DrivingSupports&&subframeSag<.02f&&idleFaceImpulses==0,
                "Driving supports hold subframe and engine without internal contact at idle");
            session.Reset();
            double cruiseBodyContact=0;
            for(int i=0;i<360;i++)cruiseBodyContact+=Advance(session,gas,"cruise").BodyContactImpulse.magnitude;
            Require(cruiseBodyContact==0&&session.ForwardSpeed>5&&session.Center.z>10,"Sustained spatial acceleration");
            float cruiseSpeed=session.ForwardSpeed;
            // Cornering from cruise: stiff driving guide links keep the outer hubs
            // under the body (at research stiffness they tucked ~0.77 m inward
            // and the car fell onto its side).
            float turnLateral=0,turnRoll=0;double turnBodyContact=0;
            for(int i=0;i<240;i++)
            {
                var tick=Advance(session,new RefinedSpatialDrivingSession.Input(gas:true,steer:.6f),"turn");
                turnBodyContact+=tick.BodyContactImpulse.magnitude;
                var attitude=rig.Attitude();turnRoll=Math.Max(turnRoll,Math.Abs(attitude.RollDegrees));
                for(int c=0;c<4;c++)
                {
                    var strut=rig.Evaluate((RefinedSuspensionSupport.Corner)c,0);
                    turnLateral=Math.Max(turnLateral,Math.Abs(Vector3.Dot(strut.Hub-strut.Mount,attitude.Right)));
                }
            }
            Require(rig.GuideStiffnessScale==RefinedSpatialDrivingSession.DrivingGuideStiffnessScale&&
                turnLateral<.03f&&turnBodyContact==0&&turnRoll>1&&turnRoll<8,"Cornering keeps hubs under the body");
            var terrain=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,
                new RefinedSpatialRoad(RefinedSpatialRoad.Profile.Grade,.01f));
            Require(!terrain.Rig.GroundContact,"Terrain excludes unrelated flat body plane");
            double terrainWork=0;
            for(int i=0;i<36;i++)terrainWork+=Advance(terrain,gas,"grade").DriveWork;
            Require(terrainWork>0&&terrain.LastTick.GroundImpulse.z<0&&terrain.Rig.Solver.ElapsedTime>0,
                "Combined terrain automatic powertrain and differential");
            var damage=new RefinedSpatialDrivingSession(breakable:true);
            var rear=RefinedSuspensionSupport.Corner.RearLeft;
            damage.Rig.BreakGuide(rear,0);damage.Rig.BreakGuide(rear,1);
            var blocked=Advance(damage,gas,"detached");
            Require(damage.Rig.DetachedWheelCount==1&&blocked.RearInputAngularImpulse==0&&
                blocked.RejectedAxleAngularImpulse>0&&blocked.DriveWork==0,"Integrated broken axle rejects automatic drive");
            damage.Reset();
            Require(damage.Rig.DetachedWheelCount==0&&damage.Ticks==0&&damage.Powertrain.WheelTorque==0,"Integrated damage reset");
            timings.Sort();
            double p95=timings[Math.Max(0,(int)Math.Ceiling(timings.Count*.95)-1)];
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL SESSION PASS | {timings.Count} ticks | launch {launchSpeed:F4} m/s | 3 s cruise {cruiseSpeed:F3} m/s | idle subframe sag {subframeSag*1000:F1} mm | turn hub lateral {turnLateral*1000:F1} mm roll {turnRoll:F2} deg | momentum residual {maxError:F6} Ns | p95 {p95:F3} ms | diagnostic, not Unity FPS"));
        }
        private static void CheckSpatialContactOptimization()
        {
            // Same process, same inputs, same solver configuration except the
            // contact shortcut. Timing is diagnostic, never a flaky CI threshold.
            var baseline=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,optimizeContacts:false);
            var optimized=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var a=baseline.Rig.Solver;var b=optimized.Rig.Solver;
            Require(baseline.Substeps==optimized.Substeps&&b.SkipUnchangedContactSweeps&&!a.SkipUnchangedContactSweeps,
                "Identical spatial resolution");
            double referenceMs=0,optimizedMs=0;
            void EqualState(RefinedSpatialSuspension left,RefinedSpatialSuspension right)
            {
                var x=left.Solver;var y=right.Solver;
                for(int i=0;i<x.NodeCount;i++)
                    Require(x.Position(i).Equals(y.Position(i))&&x.Velocity(i).Equals(y.Velocity(i)),"Exact contact shortcut node state");
                for(int i=0;i<x.BeamCount;i++)
                    Require(x.IsBroken(i)==y.IsBroken(i)&&x.RestLength(i)==y.RestLength(i),"Exact contact shortcut material state");
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    Require(left.HubPosition(c).Equals(right.HubPosition(c))&&left.HubVelocity(c).Equals(right.HubVelocity(c))&&
                        left.AngularSpeed(c)==right.AngularSpeed(c),"Exact contact shortcut hub state");
                }
                Require(x.ContactImpulse.Equals(y.ContactImpulse)&&x.ContactImpulseCount==y.ContactImpulseCount&&
                    x.FaceContactImpulseCount==y.FaceContactImpulseCount&&x.ContactCorrectionDistance==y.ContactCorrectionDistance&&
                    x.FaceContactCorrectionDistance==y.FaceContactCorrectionDistance&&x.TotalContactKineticLoss==y.TotalContactKineticLoss&&
                    x.ContactProjectionEnergy==y.ContactProjectionEnergy&&x.AxialDampingLoss==y.AxialDampingLoss&&
                    x.FractureEnergyLoss==y.FractureEnergyLoss,"Exact contact shortcut energy and impulse ledger");
            }
            for(int i=0;i<96;i++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:i<72,brake:i>=72,steer:i>=36&&i<72?.5f:0);
                // Alternate ordering to reduce systematic timing bias.
                for(int j=0;j<2;j++)
                {
                    bool fast=(i+j)%2==1;
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    (fast?optimized:baseline).Step(input);
                    double ms=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    if(fast)optimizedMs+=ms;else referenceMs+=ms;
                }
                EqualState(baseline.Rig,optimized.Rig);
            }
            // A separate profiled replay keeps Stopwatch instrumentation out of
            // the unprofiled timing comparison above. Check exact final parity
            // against both original trajectories and per-tick parity between modes.
            var profiledReference=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,optimizeContacts:false);
            var profiledOptimized=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var sessions=new[]{profiledReference,profiledOptimized};
            var stageNames=Enum.GetValues(typeof(NodeBeamSolver.ProfileStage));
            Require(stageNames.Length==15,"Spatial profile stage contract");
            var cumulative=new long[2,stageNames.Length];
            var totals=new long[2,stageNames.Length];
            var elapsed=new long[2];
            var samples=new double[2,96];
            double ToMs(long ticks)=>ticks*1000.0/System.Diagnostics.Stopwatch.Frequency;
            Directory.CreateDirectory("Logs/ResearchHarness");
            using(var profileCsv=new StreamWriter("Logs/ResearchHarness/refined-spatial-contact-stage-profile.csv"))
            {
                profileCsv.Write("mode,scenario,tick,session_ms,unattributed_ms");
                foreach(NodeBeamSolver.ProfileStage stage in stageNames)profileCsv.Write(","+stage+"_ms");
                profileCsv.WriteLine();
                for(int mode=0;mode<2;mode++)sessions[mode].Rig.Solver.StageProfilingEnabled=true;
                for(int i=0;i<96;i++)
                {
                    var input=new RefinedSpatialDrivingSession.Input(gas:i<72,brake:i>=72,steer:i>=36&&i<72?.5f:0);
                    string scenario=i<36?"launch":i<72?"steer":"brake";
                    for(int j=0;j<2;j++)
                    {
                        int mode=(i+j)%2;
                        var s=sessions[mode];var solver=s.Rig.Solver;
                        long start=System.Diagnostics.Stopwatch.GetTimestamp();
                        s.Step(input);
                        long duration=System.Diagnostics.Stopwatch.GetTimestamp()-start;
                        samples[mode,i]=ToMs(duration);elapsed[mode]+=duration;
                        var delta=new long[stageNames.Length];
                        for(int k=0;k<delta.Length;k++)
                        {
                            long current=solver.ProfileTicks((NodeBeamSolver.ProfileStage)k);
                            delta[k]=current-cumulative[mode,k];
                            Require(delta[k]>=0,"Monotonic spatial stage timer");
                            cumulative[mode,k]=current;totals[mode,k]+=delta[k];
                        }
                        long top=0,contact=0,material=0;
                        for(int k=0;k<6;k++)top+=delta[k];
                        for(int k=6;k<9;k++)contact+=delta[k];
                        for(int k=9;k<delta.Length;k++)material+=delta[k];
                        Require(top<=duration&&contact<=delta[(int)NodeBeamSolver.ProfileStage.Contact]&&
                            material<=delta[(int)NodeBeamSolver.ProfileStage.Material],"Spatial profile nested timing accounting");
                        profileCsv.Write(FormattableString.Invariant($"{(mode==0?"reference":"optimized")},{scenario},{i+1},{ToMs(duration):F6},{ToMs(duration-top):F6}"));
                        foreach(long ticks in delta)profileCsv.Write(FormattableString.Invariant($",{ToMs(ticks):F6}"));
                        profileCsv.WriteLine();
                    }
                    EqualState(profiledReference.Rig,profiledOptimized.Rig);
                }
            }
            EqualState(baseline.Rig,profiledReference.Rig);
            EqualState(optimized.Rig,profiledOptimized.Rig);
            for(int mode=0;mode<2;mode++)
            {
                var solver=sessions[mode].Rig.Solver;
                Require(totals[mode,(int)NodeBeamSolver.ProfileStage.Material]>0&&
                    totals[mode,(int)NodeBeamSolver.ProfileStage.Contact]>0,"Spatial stage timers exercised");
                var sorted=new double[96];
                for(int i=0;i<96;i++)sorted[i]=samples[mode,i];
                Array.Sort(sorted);
                double p95=sorted[(int)Math.Ceiling(sorted.Length*.95)-1];
                Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL STAGE PROFILE | {(mode==0?"reference":"optimized")} | profiled mean {ToMs(elapsed[mode])/96:F3} ms | p95 {p95:F3} ms | material {ToMs(totals[mode,0])/96:F3} | resting {ToMs(totals[mode,1])/96:F3} | travel {ToMs(totals[mode,2])/96:F3} | drift {ToMs(totals[mode,3])/96:F3} | contact {ToMs(totals[mode,4])/96:F3} | ledger {ToMs(totals[mode,5])/96:F3} ms | diagnostic only"));
                sessions[mode].Reset();
                foreach(NodeBeamSolver.ProfileStage stage in stageNames)
                    Require(solver.ProfileTicks(stage)==0,"Spatial stage timers reset");
            }
            Require(optimized.Rig.MaterialGuardEvaluations==1&&baseline.Rig.MaterialGuardEvaluations==1,"Fixed-duration material guard cached");
            Require(b.DiscreteFaceGeometryQueries<=a.DiscreteFaceGeometryQueries&&b.PatchBoundsValidationFaces<=a.PatchBoundsValidationFaces,
                "No extra contact geometry queries");
            long skipped=b.UnchangedContactSweepsSkipped;
            long originalQueries=a.DiscreteFaceGeometryQueries,fastQueries=b.DiscreteFaceGeometryQueries;
            // Separate inverted drop with real active chassis-plane contact.
            var dropA=new RefinedSpatialSuspension(guided:true,groundContact:true,initialRollDegrees:180,initialClearance:.025f);
            var dropB=new RefinedSpatialSuspension(guided:true,groundContact:true,initialRollDegrees:180,initialClearance:.025f);
            dropB.Solver.SkipUnchangedContactSweeps=true;
            var road=new float[4];
            for(int i=0;i<36&&dropA.Solver.PlaneContactImpulseCount==0;i++)
            {
                dropA.Step(Dt,baseline.Substeps,road);dropB.Step(Dt,baseline.Substeps,road);
                EqualState(dropA,dropB);
            }
            Require(dropB.Solver.PlaneContactImpulseCount>0,"Optimization retains actual inverted ground contact");
            // Verify a genuinely separated configuration exercises the shortcut.
            var clear=new RefinedSpatialSuspension(guided:true,groundContact:true,initialClearance:1);
            clear.Solver.SkipUnchangedContactSweeps=true;
            clear.Step(Dt,baseline.Substeps,road);
            var nodes=new[]{new NodeBeamSolver.NodeSpec(new Vector3(.2f,1,.2f),1,radius:.1f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,1,true),new NodeBeamSolver.NodeSpec(Vector3.right,1,true),
                new NodeBeamSolver.NodeSpec(Vector3.forward,1,true)};
            var faces=new[]{new NodeFaceContact.Spec(0,1,2,3)};
            var isolated=new NodeBeamSolver(nodes,Array.Empty<NodeBeamSolver.BeamSpec>(),surfaceContacts:faces);
            isolated.SkipUnchangedContactSweeps=true;
            isolated.Step(Dt,1,Vector3.zero);
            Require(isolated.UnchangedContactSweepsSkipped==3&&isolated.DiscreteFaceGeometryQueries==1,
                "Separated face skips exactly three redundant passes");
            bool rejected=false;
            try{clear.Step(Dt*.5f,4,road);}catch(ArgumentException){rejected=true;}
            Require(rejected&&clear.MaterialGuardEvaluations==2,"Changed duration rechecks material guard");
            optimized.Reset();
            Require(b.UnchangedContactSweepsSkipped==0,"Sweep diagnostic reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SPATIAL OPTIMIZATION PASS | exact state and ledgers | skipped {skipped} sweeps | face queries {originalQueries} -> {fastQueries} | mean {referenceMs/96:F3} -> {optimizedMs/96:F3} ms | diagnostic"));
        }
        public static void Run()
        {
            CheckFaceSweepPrefilter(ManagedFaceSweepPrefilter.Instance,"managed");
            CheckSpatialContactOptimization();
            CheckSpatialDrivingSession();
            CheckSpatialDifferential();
            CheckSpatialWheelFailure();
            CheckSpatialRoad();
            CheckSpatialRolloverFoundation();
            CheckSpatialAttitude();
            CheckSpatialTireDrive();
            CheckSpatialGuideLinks();
            CheckSpatialSuspension();
            CheckChassisGroundContact();
            CheckCoupledGuardCache();
            CheckDrivingSound();
            CheckDrivingHandling();
            CheckDrivingHud();
            CheckDrivingTracks();
            CheckDrivingVisualGeometry();
            CheckPowertrain();
            var rig=RefinedUnsprungSuspension.CreateMassNeutral();
            var solver=rig.Solver;
            int substeps=Math.Max(112,rig.MinimumSubsteps(Dt));
            var road=new float[4];var commands=new RefinedTireDrive.Command[4];
            var front=RefinedSuspensionSupport.Corner.FrontLeft;
            double maxMomentum=0,maxAngular=0;
            int ticks=0;
            Directory.CreateDirectory("Logs/ResearchHarness");
            using var csv=new StreamWriter("Logs/ResearchHarness/refined-tire-drive.csv");
            csv.WriteLine("scenario,tick,forward_m_s,lateral_m_s,front_left_rpm,ground_impulse_x_ns,ground_impulse_z_ns,drive_work_j,tire_loss_j,brake_loss_j,momentum_error_ns");
            using var timing=new StreamWriter("Logs/ResearchHarness/refined-tire-drive-timing.csv");
            timing.WriteLine("scenario,ticks,substeps,mean_ms,p95_ms,max_ms,within_120hz_budget");
            double frequency=System.Diagnostics.Stopwatch.Frequency;
            Vector3 Velocity()=>solver.Momentum()/rig.SprungMass;
            void Set(double torque,double brake=0,double grip=1)
            {for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(torque,brake,grip);}
            void Advance(string scenario,int frames)
            {
                var durations=new double[frames];
                double total=0;
                for(int f=0;f<frames;f++)
                {
                    var before=solver.Momentum();double wheelBefore=rig.WheelMomentum();
                    long start=System.Diagnostics.Stopwatch.GetTimestamp();
                    var tick=rig.StepDriven(Dt,substeps,road,commands);
                    durations[f]=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/frequency;
                    total+=durations[f];
                    var delta=solver.Momentum()-before;
                    double ey=delta.y+rig.WheelMomentum()-wheelBefore-tick.GroundImpulse-tick.GravityImpulse;
                    double ex=delta.x-tick.HorizontalImpulse.x,ez=delta.z-tick.HorizontalImpulse.z;
                    double error=Math.Sqrt(ex*ex+ey*ey+ez*ez);
                    Require(Finite(error)&&error<2,"Coupled external impulse balance");
                    Require(Finite(tick.DriveWork)&&Finite(tick.TireLoss)&&Finite(tick.BrakeLoss)&&
                        tick.TireLoss>=-1e-6&&tick.BrakeLoss>=-1e-6&&tick.MaxAngularResidual<1e-8,"Coupled tire dissipation/rotation");
                    maxMomentum=Math.Max(maxMomentum,error);maxAngular=Math.Max(maxAngular,tick.MaxAngularResidual);
                    var v=Velocity();
                    csv.WriteLine(FormattableString.Invariant($"{scenario},{f+1},{v.z:R},{v.x:R},{rig.Drive.Rpm(front):R},{tick.HorizontalImpulse.x:R},{tick.HorizontalImpulse.z:R},{tick.DriveWork:R},{tick.TireLoss:R},{tick.BrakeLoss:R},{error:R}"));
                    ticks++;
                    if(scenario=="frictionless"||scenario=="airborne")Require(tick.HorizontalImpulse.sqrMagnitude==0,"Unexpected no-grip impulse");
                }
                Array.Sort(durations);
                double p95=durations[Math.Max(0,(int)Math.Ceiling(frames*.95)-1)],max=durations[frames-1];
                bool budget=p95<=1000.0/120;
                timing.WriteLine(FormattableString.Invariant($"{scenario},{frames},{substeps},{total/frames:F6},{p95:F6},{max:F6},{budget}"));
                Debug.Log(FormattableString.Invariant($"VECTOR LAB COUPLED TIMING | {scenario} | {frames} ticks | {substeps} substeps | p95 {p95:F3} ms | budget {budget}"));
            }
            Set(200);commands[3]=new RefinedTireDrive.Command(0,-1);
            bool rejected=false;
            try{rig.StepDriven(Dt,substeps,road,commands);}catch(ArgumentException){rejected=true;}
            Require(rejected&&solver.ElapsedTime==0&&rig.Drive.AngularSpeed(front)==0,"Invalid commands mutated state");
            Set(200);Advance("forward",120);
            double forward=Velocity().z;
            Require(forward>.5&&rig.Drive.AngularSpeed(front)>0,"Forward traction");
            Set(0,600);Advance("braking",120);
            Require(Math.Abs(Velocity().z)<forward*.3&&Math.Abs(rig.Drive.AngularSpeed(front))<2,"Ground braking");
            rig.Reset();Set(-200);Advance("reverse",120);
            Require(Velocity().z<-.5&&rig.Drive.AngularSpeed(front)<0,"Reverse traction");
            rig.Reset();Set(200,0,0);Advance("frictionless",30);
            Require(Math.Abs(Velocity().z)<.01&&rig.Drive.AngularSpeed(front)>0,"Frictionless wheel spin");
            rig.Reset();for(int i=0;i<4;i++)road[i]=-1;
            Set(200);Advance("airborne",12);
            Require(Math.Abs(Velocity().z)<.01&&rig.Drive.AngularSpeed(front)>0,"Airborne spin");
            rig.Reset();Array.Clear(road,0,road.Length);
            var model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
            // Impart pure lateral velocity to the physical chassis, not a coupon mass.
            for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,Vector3.right*(model.Node(i).Mass*2));
            Set(0);Advance("lateral-slip",120);
            Require(Math.Abs(Velocity().x)<1,"Lateral slip dissipation");
            rig.Reset();
            // Steering sign from mirrored front-wheel drive impulses, with
            // actual deformable mount velocities and no fabricated yaw torque.
            double Turn(double angle)
            {
                rig.Reset();
                for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(i<2?200:0,0,1,i<2?angle:0);
                double side=0;
                for(int i=0;i<12;i++)side+=rig.StepDriven(Dt,substeps,road,commands).HorizontalImpulse.x;
                return side;
            }
            double right=Turn(25),left=Turn(-25);
            Require(right>0&&left<0,"Steering impulse direction");
            var arena=new RefinedUnsprungSuspension(model,new[]{
                new StaticBoxContact(new Vector3(-5,0,20),new Vector3(5,2,21))});
            Require(arena.Solver.BoxCount==1&&arena.Solver.BoxGeometry(0).Min.z==20,"Driving obstacle geometry");
            rig.Reset();Require(solver.ElapsedTime==0&&solver.Momentum().sqrMagnitude==0&&rig.Drive.AngularSpeed(front)==0,"Driven reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB TIRE DRIVE PASS | {ticks} ticks | forward {forward:F6} m/s | max momentum error {maxMomentum:F6} Ns | angular residual {maxAngular:E3} Nms"));
        }
    }
}
