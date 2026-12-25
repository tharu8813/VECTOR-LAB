using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Crash the breakable driving vehicle into a solid obstacle, then ask a
    // plain driver to get away and drive on. The driver only uses pedals and
    // steering; no pose, velocity or damage is touched after the impact.
    internal static class SpatialCrashDriveChecks
    {
        internal enum Obstacle { Front, LeftPole, RightPole, LeftWall, RightWall }
        internal sealed class Result
        {
            public Obstacle Kind;public float Command;public bool Physical;public string Error;
            public double ImpactSpeed,ReboundSpeed,PeakG,BodyImpulse,HubImpulse,HubLoss;
            // Permanent geometry after the car has come to rest.
            public double Crush,Plastic,Deformation;
            public int Broken,Guides,Detached;
            public double Backed,RegainedSpeed,Distance,SteerTrim,HeadingError,FloorLoad;
            public double MomentumResidual,EnergyResidual,EnergyRaw,ImpactEnergy;
            public double EngineFactor=1,TransferFactor=1;
            // Fixed before the speed scan: all wheels on, a clear road speed
            // and a useful distance in the six seconds after getting away.
            public bool DrivesOn=>Error==null&&Detached==0&&RegainedSpeed>=5&&Distance>=20;
            public string Row()=>FormattableString.Invariant($"{Kind},{(Physical?"physical":"basic")},{Command:F1},{ImpactSpeed:F2},{ReboundSpeed:F2},{PeakG:F1},{BodyImpulse:F0},{HubImpulse:F0},{Deformation:F3},{Crush:F3},{Plastic:F3},{Broken},{Guides},{Detached},{Backed:F2},{RegainedSpeed:F2},{Distance:F1},{SteerTrim:F2},{HeadingError:F1},{FloorLoad:F0},{MomentumResidual:F3},{EnergyResidual/Math.Max(1,ImpactEnergy):F4},{EnergyRaw/Math.Max(1,ImpactEnergy):F4},{DrivesOn}");
            public const string Header="obstacle,powertrain,command_mps,impact_mps,rebound_mps,peak_g,body_Ns,hub_Ns,deformation_m,crush_m,plastic_m,broken_beams,broken_guides,detached_wheels,backed_m,regained_mps,distance_m,steer_trim,heading_error_deg,floor_load_N,momentum_residual_Ns,energy_residual_fraction,energy_raw_fraction,drives_on";
        }
        private const float Dt=RefinedSpatialDrivingSession.Dt,G=9.81f;
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        private static RefinedSuspensionSupport.Corner Corner(int i)=>(RefinedSuspensionSupport.Corner)i;

        private static RefinedSpatialDrivingSession Create(StaticBoxContact[] obstacles,bool physical=false,RefinedSpatialRoad road=null)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,
                experimentalPhysicalPowertrain:physical,experimentalStructuralPowertrain:physical,obstacles:obstacles);
            // As in the game.
            s.Rig.HubsBend=true;return s;
        }

        // Wall across the nose, narrow pole at the doors, or a long side wall.
        private static StaticBoxContact Box(Obstacle kind,float gap)
        {
            var model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale,drivingSupports:true);
            float front=float.NegativeInfinity,side=float.NegativeInfinity;
            for(int i=0;i<model.NodeCount;i++)
            {
                var n=model.Node(i);
                front=Math.Max(front,n.Position.z+n.Radius);side=Math.Max(side,Math.Abs(n.Position.x)+n.Radius);
            }
            if(kind==Obstacle.Front)return new StaticBoxContact(new Vector3(-3,0,front+gap),new Vector3(3,2,front+gap+1));
            bool pole=kind==Obstacle.LeftPole||kind==Obstacle.RightPole,left=kind==Obstacle.LeftPole||kind==Obstacle.LeftWall;
            float near=side+gap,far=near+(pole?.5f:1),half=pole?.22f:6;
            return new StaticBoxContact(new Vector3(left?-far:near,0,-half),new Vector3(left?-near:far,2,half));
        }
        private static void Launch(RefinedSpatialDrivingSession s,Vector3 velocity)
        {
            for(int i=0;i<s.Rig.Solver.NodeCount;i++)s.Rig.Solver.ApplyImpulse(i,velocity*s.Rig.Model.Node(i).Mass);
            for(int i=0;i<4;i++)s.Rig.ApplyHubImpulse(Corner(i),velocity*RefinedSpatialSuspension.WheelMass);
        }
        private static int BrokenBeams(NodeBeamSolver solver)
        {int count=0;for(int i=0;i<solver.BeamCount;i++)if(solver.IsBroken(i))count++;return count;}
        private static double PeakCrush(NodeBeamSolver solver)
        {double peak=0;for(int i=0;i<solver.CrushCount;i++)peak=Math.Max(peak,solver.CrushPermanentCompression(i));return peak;}
        // Largest change of distance between any two body nodes still on the
        // car. Independent of pose; includes the small elastic sag at rest.
        // Averaged over the samples: loose panels still shake by centimeters
        // here, so a single instant depends on their phase.
        private static void AddDistances(RefinedSpatialDrivingSession s,double[,] sum)
        {
            int n=s.Rig.Model.NodeCount;var solver=s.Rig.Solver;
            for(int a=0;a<n;a++)for(int b=a+1;b<n;b++)sum[a,b]+=(solver.Position(a)-solver.Position(b)).magnitude;
        }
        private static double Deformation(RefinedSpatialDrivingSession s,double[,] sum,int samples)
        {
            var solver=s.Rig.Solver;var model=s.Rig.Model;var graph=new RefinedComponentGraph(model,solver);double peak=0;
            for(int a=0;a<model.NodeCount;a++)
            {
                if(!graph.IsAttached(a))continue;
                for(int b=a+1;b<model.NodeCount;b++)
                    if(graph.IsAttached(b))peak=Math.Max(peak,Math.Abs(sum[a,b]/samples-
                        (model.Node(a).Position-model.Node(b).Position).magnitude));
            }
            return peak;
        }

        internal static Result Simulate(Obstacle kind,float speed,bool physical=false,int driveTicks=720)
        {
            var result=new Result{Kind=kind,Command=speed,Physical=physical};
            bool front=kind==Obstacle.Front;
            bool left=kind==Obstacle.LeftPole||kind==Obstacle.LeftWall;
            // The frontal run-up is really driven. Side hits are a sideways
            // slide of the whole car, started just before the obstacle.
            float runup=front?Math.Max(1,speed*speed/5+.5f*speed):.05f;
            var s=Create(new[]{Box(kind,runup)},physical);var solver=s.Rig.Solver;
            Vector3 body=Vector3.zero,hub=Vector3.zero;double baseline=0;
            RefinedSpatialSuspension.Tick Step(RefinedSpatialDrivingSession.Input input)
            {
                var before=s.Rig.Momentum();
                var t=s.Step(input);
                var change=s.Rig.Momentum()-before;
                double error=(change-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude;
                Require(!double.IsNaN(error)&&!double.IsInfinity(error),"Finite crash state");
                result.MomentumResidual=Math.Max(result.MomentumResidual,error);
                Require(t.TireLoss>=-1e-6&&t.BrakeLoss>=-1e-6&&t.ObstacleHubLoss>=0&&t.MaxAngularResidual<1e-6,"Tire, brake and wheel contact are passive");
                Require(!physical||Math.Abs(t.EngineEnergyResidual)<1e-4,"Engine ledger through the crash");
                body+=t.ObstacleBodyImpulse;hub+=t.ObstacleHubImpulse;result.HubLoss+=t.ObstacleHubLoss;
                result.PeakG=Math.Max(result.PeakG,(t.ObstacleBodyImpulse+t.ObstacleHubImpulse).magnitude/(s.Rig.TotalMass*Dt*G));
                return t;
            }
            RefinedSpatialDrivingSession.Input coast=default,brake=new RefinedSpatialDrivingSession.Input(brake:true);
            bool Touched()=>body.sqrMagnitude+hub.sqrMagnitude>0;
            Vector3 direction=front?Vector3.forward:left?Vector3.left:Vector3.right;
            float Along()=>Vector3.Dot(s.Rig.Momentum(),direction)/s.Rig.TotalMass;
            try
            {
                for(int i=0;i<60;i++)Step(coast);
                if(front)
                {
                    for(int i=0;i<2400&&!Touched();i++)
                    {
                        result.ImpactSpeed=Along();baseline=solver.EnergyBalanceResidual();
                        Step(s.ForwardSpeed<speed?new RefinedSpatialDrivingSession.Input(gas:true):coast);
                    }
                }
                else
                {
                    Launch(s,direction*speed);
                    for(int i=0;i<60&&!Touched();i++){result.ImpactSpeed=Along();baseline=solver.EnergyBalanceResidual();Step(coast);}
                }
                Require(Touched(),"Obstacle reached");
                result.ImpactEnergy=.5*s.Rig.TotalMass*result.ImpactSpeed*result.ImpactSpeed;
                double projection=solver.ContactProjectionEnergy;
                for(int i=0;i<60;i++){Step(coast);result.ReboundSpeed=Math.Min(result.ReboundSpeed,Along());}
                const int samples=30;var distances=new double[s.Rig.Model.NodeCount,s.Rig.Model.NodeCount];
                for(int i=0;i<60;i++){Step(brake);if(i>=60-samples)AddDistances(s,distances);}
                Require(Vector3.Dot(body+hub,direction)<0,"Obstacle pushes the car back");
                result.EnergyResidual=solver.EnergyBalanceResidual()-baseline;
                result.EnergyRaw=result.EnergyResidual+solver.ContactProjectionEnergy-projection;
                result.Deformation=Deformation(s,distances,samples);

                // Get away: back off from the wall, or steer off the side.
                var crashed=s.Center;
                if(front)
                {
                    for(int i=0;i<480&&(s.Center-crashed).magnitude<7;i++)Step(new RefinedSpatialDrivingSession.Input(reverse:true));
                    for(int i=0;i<120&&Math.Abs(s.ForwardSpeed)>.2f;i++)Step(brake);
                    result.Backed=(s.Center-crashed).magnitude;
                }
                var course=front?Vector3.right:new Vector3(left?.34f:-.34f,0,.94f);
                // Heading PID. The integral is the steering a driver holds
                // against a bent car; it stops while the wheel is at the lock.
                float previous=0,held=0;bool started=false;var start=s.Center;
                float Error()
                {
                    var h=s.Heading;
                    return (float)Math.Atan2(course.x*h.z-course.z*h.x,course.x*h.x+course.z*h.z);
                }
                double trim=0,floor=0;int trimTicks=0;var last=start;
                for(int i=0;i<driveTicks;i++)
                {
                    float error=Error(),rate=started?(error-previous)/Dt:0;previous=error;started=true;
                    float demand=2.5f*error+.25f*rate+held,steer=Mathf.Clamp(demand,-1,1);
                    if(demand==steer&&Math.Abs(error)<.5f)held+=1.5f*error*Dt;
                    var t=Step(new RefinedSpatialDrivingSession.Input(s.ForwardSpeed<10?1f:.2f,0,0,steer));
                    result.RegainedSpeed=Math.Max(result.RegainedSpeed,s.ForwardSpeed);
                    result.Distance+=(s.Center-last).magnitude;last=s.Center;
                    if(i>=driveTicks-120){trim+=steer;trimTicks++;floor+=(t.BodyContactImpulse-t.ObstacleBodyImpulse).y/Dt;}
                }
                result.SteerTrim=trim/trimTicks;result.FloorLoad=floor/trimTicks;result.HeadingError=Error()*180/Math.PI;
            }
            catch(InvalidOperationException e){result.Error=e.Message;}
            result.BodyImpulse=body.magnitude;result.HubImpulse=hub.magnitude;
            result.Crush=PeakCrush(solver);result.Broken=BrokenBeams(solver);
            for(int i=0;i<solver.BeamCount;i++)
            {
                var b=s.Rig.Model.Beam(i);
                double rest=(s.Rig.Model.Node(b.A).Position-s.Rig.Model.Node(b.B).Position).magnitude;
                if(!solver.IsBroken(i))result.Plastic=Math.Max(result.Plastic,Math.Abs(solver.RestLength(i)-rest));
            }
            result.Guides=s.Rig.BrokenGuideCount;result.Detached=s.Rig.DetachedWheelCount;
            if(physical)
            {
                var structure=s.Rig.StructuralPowertrain.Value;
                result.EngineFactor=structure.EngineFactor;result.TransferFactor=structure.TransferFactor;
            }
            return result;
        }

        internal static void Run()
        {
            WheelContact();Parity();CullParity();Guards();
            var cases=new List<(Obstacle Kind,float Speed,bool Physical,bool Moderate)>
            {
                (Obstacle.Front,5,false,true),(Obstacle.Front,8,false,true),(Obstacle.Front,11,false,true),
                (Obstacle.Front,8,true,true),(Obstacle.Front,15,false,false),
                (Obstacle.LeftPole,3,false,true),(Obstacle.LeftPole,5,false,true),(Obstacle.LeftPole,8,false,true),
                (Obstacle.RightPole,3,false,true),(Obstacle.RightPole,5,false,true),(Obstacle.RightPole,8,false,true),
                (Obstacle.RightPole,11,false,false),
                (Obstacle.LeftWall,11,false,true),(Obstacle.RightWall,11,false,true)
            };
            // Independent sessions; the order of the results is fixed.
            var results=new Result[cases.Count];
            Parallel.For(0,cases.Count,new ParallelOptions{MaxDegreeOfParallelism=4},
                i=>results[i]=Simulate(cases[i].Kind,cases[i].Speed,cases[i].Physical,cases[i].Moderate?720:240));
            Directory.CreateDirectory("Logs/ResearchHarness");
            using(var csv=new StreamWriter("Logs/ResearchHarness/spatial-crash-drive.csv"))
            {
                csv.WriteLine(Result.Header);
                foreach(var r in results)csv.WriteLine(r.Row());
            }
            Debug.Log("VECTOR LAB CRASH DRIVE | "+Result.Header);
            foreach(var r in results)Debug.Log("VECTOR LAB CRASH DRIVE | "+r.Row()+(r.Error==null?"":" | "+r.Error));
            for(int i=0;i<results.Length;i++)
            {
                var r=results[i];string name=FormattableString.Invariant($" {r.Kind} {r.Command:F0} m/s");
                Require(r.Error==null,"Crash simulation"+name+": "+r.Error);
                Require(Math.Abs(r.ImpactSpeed-r.Command)<.35,"Impact speed"+name);
                Require(r.ReboundSpeed>-.5*r.ImpactSpeed,"Inelastic obstacle rebound"+name);
                Require(r.Deformation>.02&&(r.Crush>0||r.Plastic>.005),"Permanent deformation"+name);
                Require(r.MomentumResidual<(cases[i].Moderate?.2:2),"Crash momentum"+name);
                // Frontal energy error is first order in the substep and is
                // bounded by StepConvergence instead.
                Require(r.Kind==Obstacle.Front&&r.Command>5||
                    Math.Abs(r.EnergyResidual)<.05*r.ImpactEnergy&&Math.Abs(r.EnergyRaw)<.15*r.ImpactEnergy,"Crash energy"+name);
                if(cases[i].Moderate)
                    Require(r.DrivesOn&&r.Guides==0&&(r.Kind!=Obstacle.Front||r.Backed>=5)&&Math.Abs(r.HeadingError)<15,"Drive on after"+name);
            }
            Require(results[0].Deformation<results[1].Deformation&&results[1].Deformation<results[2].Deformation,"Frontal damage grows with speed");
            Require(results[9].Deformation<results[11].Deformation,"Side damage grows with speed");
            for(int i=5;i<8;i++)
                Require(Math.Abs(results[i].Deformation-results[i+3].Deformation)<.02&&results[i].Broken==results[i+3].Broken&&
                    Math.Abs(results[i].RegainedSpeed-results[i+3].RegainedSpeed)<.5,"Left and right side impacts mirror");
            // The nose keeps frontal hits away from the wheels; a wall along the side reaches them.
            Require(results[12].HubImpulse>0,"Wheels meet the obstacle");
            Require(results[3].EngineFactor>0&&results[3].TransferFactor>0,"Physical powertrain survives a moderate frontal");
            StepConvergence();ResetAndRoad();
            Debug.Log("VECTOR LAB SPATIAL CRASH DRIVE PASS | frontal 5/8/11 m/s, pole 3/5/8 m/s left and right, side wall 11 m/s drive on | severe 15 m/s frontal and 11 m/s pole recorded | momentum, energy, convergence, reset");
        }

        private static void WheelContact()
        {
            var box=new StaticBoxContact(new Vector3(-1,0,1),new Vector3(1,2,2));
            const float radius=.33f,mass=40;var axis=Vector3.right;
            Require(Math.Abs(SpatialWheelObstacleContact.Clearance(box,new Vector3(0,.33f,0),axis,radius)-.67f)<1e-5f,"Head-on tire radius");
            Require(Math.Abs(SpatialWheelObstacleContact.Clearance(box,new Vector3(-2,.33f,1.5f),axis,radius)-.88f)<1e-5f,"Broadside tire half width");
            var hit=SpatialWheelObstacleContact.Resolve(box,new Vector3(0,.33f,.7f),new Vector3(2,0,5),mass,axis,radius);
            Require(Math.Abs(hit.Position.z-.67f)<1e-5f&&hit.Velocity.z==0&&hit.Velocity.x==2&&Math.Abs(hit.Impulse.z+200)<1e-3f&&
                Math.Abs(hit.KineticLoss-500)<1e-3,"Frictionless inelastic wheel impact");
            var leaving=SpatialWheelObstacleContact.Resolve(box,new Vector3(0,.33f,.7f),Vector3.back,mass,axis,radius);
            Require(leaving.Impulse.sqrMagnitude==0&&leaving.Velocity.z==-1,"Leaving wheel keeps its velocity");
            var inside=SpatialWheelObstacleContact.Resolve(box,new Vector3(0,1,1.1f),Vector3.forward,mass,axis,radius);
            Require(Math.Abs(inside.Position.z-.67f)<1e-5f&&inside.Velocity.z==0,"Embedded hub exits the nearest face");
        }
        private static void Parity()
        {
            // Off, empty, and never-reached obstacles give the same bits.
            var off=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true);
            var empty=Create(Array.Empty<StaticBoxContact>());
            var far=Create(new[]{new StaticBoxContact(new Vector3(-1,0,50),new Vector3(1,2,51)),new StaticBoxContact(new Vector3(20,0,-1),new Vector3(21,2,1))});
            Require(off.Rig.ObstacleCount==0&&empty.Rig.ObstacleCount==0&&off.Rig.Solver.BoxCount==0&&far.Rig.Solver.BoxCount==2,"Obstacles are opt-in");
            for(int i=0;i<72;i++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:i<48,brake:i>=48,steer:i>=24&&i<48?.5f:0);
                off.Step(input);empty.Step(input);far.Step(input);
                SpatialBenchmarkPlan.RequireAxialParity(off,empty);SpatialBenchmarkPlan.RequireAxialParity(off,far);
            }
        }
        // Culling pairs may only save time: a pole, a wall and a road session
        // crash bit for bit like the full test of every node.
        private static void CullParity()
        {
            var area=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea).Obstacles;
            Parallel.For(0,4,k=>
            {
                // The last trial has no obstacles: slam the body onto the floor.
                var kind=k==0?Obstacle.Front:k==1?Obstacle.LeftPole:Obstacle.RightWall;
                var boxes=new List<StaticBoxContact>(area){Box(kind,.1f)};
                // The area's own wall and poles stay out of the way of these launches.
                RefinedSpatialDrivingSession Make(bool cull)
                {
                    var s=Create(k==3?null:boxes.ToArray(),road:k==2?new RefinedSpatialRoad(useBodyTerrainContact:true):null);
                    Require(s.Rig.Solver.CullStaticPairs,"Culling is the default");
                    s.Rig.Solver.CullStaticPairs=cull;
                    Launch(s,(k==0?Vector3.forward:k==1?Vector3.left:k==2?Vector3.right:Vector3.down)*8);
                    return s;
                }
                var fast=Make(true);var full=Make(false);
                for(int i=0;i<60;i++)
                {
                    var input=new RefinedSpatialDrivingSession.Input(gas:i<30,brake:i>=30);
                    fast.Step(input);full.Step(input);
                    SpatialBenchmarkPlan.RequireAxialParity(fast,full);
                }
                var a=fast.Rig.Solver;var b=full.Rig.Solver;
                Require(k==3?a.PlaneContactImpulseCount>0:a.BoxContactImpulseCount>0,"Parity trial makes contact");
                Require(a.BoxContactImpulseCount==b.BoxContactImpulseCount&&a.PlaneContactImpulseCount==b.PlaneContactImpulseCount&&
                    a.PlaneContactImpulse.Equals(b.PlaneContactImpulse)&&a.StaticPlaneExactQueries==b.StaticPlaneExactQueries&&
                    a.BoxContactImpulse.Equals(b.BoxContactImpulse)&&a.StaticConstraintImpulse.Equals(b.StaticConstraintImpulse)&&
                    a.StaticBoxExactQueries==b.StaticBoxExactQueries&&(k==3?a.StaticPlaneSeparatedRejected<b.StaticPlaneSeparatedRejected:a.StaticBoxBoundsRejected*20<b.StaticBoxBoundsRejected)&&
                    a.StaticPairBuilds>0&&a.StaticPairBuilds*5<60*fast.Substeps,"Culled contact is identical and cheaper");
            });
        }
        private static void Guards()
        {
            void Rejected(StaticBoxContact box,string what)
            {
                bool threw=false;try{Create(new[]{box});}catch(ArgumentException){threw=true;}
                Require(threw,what);
            }
            Rejected(null,"Null obstacle");
            Rejected(new StaticBoxContact(new Vector3(-1,0,0),new Vector3(1,2,1)),"Obstacle inside the body");
            var hub=Create(null).Rig.HubPosition(RefinedSuspensionSupport.Corner.FrontLeft);
            Rejected(new StaticBoxContact(new Vector3(hub.x-.05f,0,hub.z-.05f),new Vector3(hub.x+.05f,.05f,hub.z+.05f)),"Obstacle inside a tire");
            Rejected(new StaticBoxContact(new Vector3(-1,0,50),new Vector3(1,2,51),staticFriction:.5f,kineticFriction:.4f),"Obstacle friction is unsupported");
        }
        // The contact projection injects potential energy proportional to the
        // substep. Halve the step from the same launch: the ledger error must
        // extrapolate to zero and the crash itself must not change.
        private static void StepConvergence()
        {
            const float speed=11;
            var residual=new double[2];var raw=new double[2];var crush=new double[2];var absorbed=new double[2];
            var rebound=new float[2];var broken=new int[2];double energy=0;
            Parallel.For(0,2,k=>
            {
                var s=Create(new[]{Box(Obstacle.Front,.15f)});var solver=s.Rig.Solver;
                Launch(s,Vector3.forward*speed);double start=solver.EnergyBalanceResidual();
                var ground=new float[4];var commands=new RefinedTireDrive.Command[4];
                for(int i=0;i<4;i++)commands[i]=new RefinedTireDrive.Command(0,0,1,0);
                for(int i=0;i<60;i++)s.Rig.StepRearAxle(Dt,s.Substeps*(k+1),ground,commands,s.Differential);
                residual[k]=solver.EnergyBalanceResidual()-start;raw[k]=residual[k]+solver.ContactProjectionEnergy;
                crush[k]=PeakCrush(solver);absorbed[k]=solver.CrushAbsorbedWork();rebound[k]=s.ForwardSpeed;broken[k]=BrokenBeams(solver);
                if(k==0)energy=.5*s.Rig.TotalMass*speed*speed;
            });
            double limitResidual=2*residual[1]-residual[0],limitRaw=2*raw[1]-raw[0];
            Debug.Log(FormattableString.Invariant($"VECTOR LAB CRASH STEP CONVERGENCE | {speed} m/s | residual {residual[0]/energy:F4} -> {residual[1]/energy:F4} limit {limitResidual/energy:F5} | raw {raw[0]/energy:F4} -> {raw[1]/energy:F4} limit {limitRaw/energy:F5} | crush {crush[0]:F4} {crush[1]:F4} | absorbed {absorbed[0]:F0} {absorbed[1]:F0} J | rebound {rebound[0]:F3} {rebound[1]:F3}"));
            Require(Math.Abs(limitResidual)<.02*energy&&Math.Abs(limitRaw)<.02*energy,"Crash ledger converges to zero error");
            Require(Math.Abs(crush[1]-crush[0])<.01&&Math.Abs(absorbed[1]-absorbed[0])<.02*absorbed[0]&&
                Math.Abs(rebound[1]-rebound[0])<.1&&broken[0]==broken[1],"Crash outcome is independent of the substep");
        }
        private static void ResetAndRoad()
        {
            var s=Create(new[]{Box(Obstacle.LeftPole,.15f)});
            var fresh=Create(new[]{Box(Obstacle.LeftPole,.15f)});
            double Bent()
            {
                double most=0;var m=s.Rig.Model;
                for(int i=0;i<s.Rig.Solver.BeamCount;i++)
                    most=Math.Max(most,Math.Abs(s.Rig.Solver.RestLength(i)-(m.Node(m.Beam(i).A).Position-m.Node(m.Beam(i).B).Position).magnitude));
                return most;
            }
            Launch(s,Vector3.left*8);for(int i=0;i<36;i++)s.Step(default);
            Require(BrokenBeams(s.Rig.Solver)>0&&Bent()>.01,"Reset fixture is damaged");
            s.Reset();
            Require(BrokenBeams(s.Rig.Solver)==0&&PeakCrush(s.Rig.Solver)==0&&Bent()<1e-5&&s.Rig.BrokenGuideCount==0,"Reset repairs the car");
            Launch(s,Vector3.left*8);Launch(fresh,Vector3.left*8);
            for(int i=0;i<24;i++){s.Step(default);fresh.Step(default);SpatialBenchmarkPlan.RequireAxialParity(s,fresh);}
            // Road sessions have no floor plane; the terrain adapter carries
            // the body and must coexist with an obstacle.
            var road=Create(new[]{Box(Obstacle.Front,.15f)},road:new RefinedSpatialRoad(useBodyTerrainContact:true));
            Launch(road,Vector3.forward*8);Vector3 obstacle=Vector3.zero;
            for(int i=0;i<60;i++)
            {
                var before=road.Rig.Momentum();var t=road.Step(default);obstacle+=t.ObstacleBodyImpulse+t.ObstacleHubImpulse;
                Require((road.Rig.Momentum()-before-t.GroundImpulse-t.GravityImpulse-t.TireImpulse-t.BodyContactImpulse).magnitude<.2f,"Road crash momentum");
            }
            Require(obstacle.z<0&&road.ForwardSpeed<0&&road.Rig.DetachedWheelCount==0,"Road session obstacle");
        }
    }
}
