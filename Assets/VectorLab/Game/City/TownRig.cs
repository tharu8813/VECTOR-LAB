using System;
using System.Threading;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The body of a car of the traffic: the same soft body, tyres, engine and brakes as the
    // player's car, driven with the same pedals and wheel. Only what the driver wants comes
    // from the traffic. Steps on a worker thread; everything here is read between two ticks.
    // The feet and hands of a driver: from what the traffic wants to the pedals and the wheel of a real car.
    public sealed class DriverFeet
    {
        private double sum,before;
        public double Measured{get;private set;}
        // A new car, going that fast.
        public void Begin(double speed){sum=Measured=0;before=speed;}
        public void Rest()=>sum=0;
        // Once a tick after the car has moved.
        public void Feel(double speed,double dt){Measured+=((speed-before)/dt-Measured)*.12;before=speed;}
        public (float Gas,float Brake,float Steer) Press(TrafficControl u,double speed,VehicleLimits limits,CarSpec spec,double dt,bool handbrake=false)
        {
            double v=Math.Max(0,speed),wanted=TrafficMath.Clamp(u.Throttle,0,1)*limits.DriveLimit(v)-TrafficMath.Clamp(u.Brake,0,1)*limits.Brake-(u.Throttle>0?limits.Resistance(v):0);
            float gas=0,brake=0;
            if(handbrake){sum=0;brake=v<.4?0:.5f;}
            else if(u.Brake>0&&v<.35){sum=0;brake=.35f;}
            else
            {
                // Feels what the car does with it and corrects the foot; pause integral windup during brief shift torque cuts.
                if(!(wanted>.2&&Measured<-.5))sum=TrafficMath.Clamp(sum+(wanted-Measured)*dt*.25,-.25,.35);
                double can=TrafficMath.Clamp(spec.PowerPerMass*.8/Math.Max(v,1),1.2,spec.PullForce*1.1);
                if(wanted>-.45)gas=(float)TrafficMath.Clamp((wanted+.25)/can+sum,0,1);
                else brake=(float)TrafficMath.Clamp((-wanted-.3)/spec.BrakeForce-sum,0,1);
            }
            double degrees=-TrafficMath.Clamp(u.Steer,-1,1)*BicycleModel.MaxSteer*180/Math.PI,most=Math.Max(1,RefinedDrivingHandling.RoadSteeringLimit((float)v,spec.TireGrip,spec.SteeringLock));
            return (gas,brake,(float)TrafficMath.Clamp(degrees/most,-1,1));
        }
        // As far as the wheel goes for that share of the lock of a plain car, at walking pace.
        public static float WheelFor(double steer,CarSpec spec)=>(float)TrafficMath.Clamp(-TrafficMath.Clamp(steer,-1,1)*BicycleModel.MaxSteer*180/Math.PI/Math.Max(1,spec.SteeringLock),-1,1);
    }
    public sealed class TownRig
    {
        public const float Dt=RefinedSpatialDrivingSession.Dt;
        // Half the length and width of the frame, whatever is drawn round it.
        public const float HalfLength=2.42f,HalfWidth=.95f;
        // A node that moved this far against the cabin has left a mark, m.
        public const float Mark=.02f;
        public readonly RefinedSpatialDrivingSession Session;
        public readonly RefinedFrontChassis Model;
        private readonly CarBodySkin keys;
        private readonly RefinedComponentGraph parts;
        private RefinedSpatialDrivingSession.Input input;
        // The places on the outline that tell how far it is pushed in: front, rear, left, right.
        private static readonly Vector3[] Outline=
        {
            new Vector3(-.6f,.55f,2.3f),new Vector3(0,.55f,2.3f),new Vector3(.6f,.55f,2.3f),new Vector3(-.6f,.55f,-2.3f),new Vector3(0,.55f,-2.3f),new Vector3(.6f,.55f,-2.3f),
            new Vector3(-.85f,.6f,1),new Vector3(-.85f,.6f,0),new Vector3(-.85f,.6f,-1),new Vector3(.85f,.6f,1),new Vector3(.85f,.6f,0),new Vector3(.85f,.6f,-1)
        };
        public struct Wheel{public Vector3 Place;public SpatialWheelPose Pose;public float Steer,Spin;public bool Off;}
        public struct State{public Vector3 Origin;public CarBodySkin.Turn Frame;public Wheel W0,W1,W2,W3;public Wheel this[int i]=>i==0?W0:i==1?W1:i==2?W2:W3;}
        // Of the last tick and the one before, for the picture between them.
        public State Now,Before;
        public readonly Vector3[] RestHubs=new Vector3[4];
        // How far the outline is pushed in, m: front, rear, left, right.
        public readonly float[] Pushed=new float[4];
        public bool Bent { get; private set; }
        // Changes with every tick in which the body moved against itself, for whoever draws it.
        public int Shape { get; private set; }
        public Exception Failure { get; private set; }
        // Whose body it is; null while it is being made ready.
        public CityLife.Car Car;
        private volatile bool ready;
        public bool Ready=>ready&&Car==null&&Failure==null;
        private readonly DriverFeet feet=new DriverFeet();private double yawBefore;
        public double YawRate { get; private set; }
        // Work of the last tick, ms.
        public double StepMs { get; private set; }
        public double Speed { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 Center { get; private set; }
        public double Heading { get; private set; }
        public double Acceleration=>feet.Measured;
        public bool EngineDead=>Session.Harm!=null&&Session.Harm.Stopped;
        public float Up=>Now.Frame.Y.y;
        // Whether somebody could still drive it away.
        public bool Drivable=>!EngineDead&&Session.Rig.DetachedWheelCount==0&&Session.Rig.BrokenGuideCount==0&&Up>.7f;

        public TownRig(RefinedSpatialRoad road,SpatialObstacleField field)
        {
            Session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,obstacleField:field,movingSlots:6,experimentalAbs:true,experimentalTcs:true,car:CarSpec.Gourami);
            Session.Rig.Solver.TrackProjectionEnergy=false;Session.Rig.SteadyBody=Session.Rig.HubsBend=true;Session.Harm=new EngineHarm();Session.CrashStop=new SpatialCrashStop();
            Session.Powertrain.RoadManners=true;Session.RoadHandling=true;Session.Powertrain.ReverseLimit=8;Session.Powertrain.ForwardSpeedLimit=70;
            Model=Session.Rig.Model;parts=new RefinedComponentGraph(Model,Session.Rig.Solver);
            var up=new Vector3[Outline.Length];for(int i=0;i<up.Length;i++)up[i]=new Vector3(0,1,0);keys=new CarBodySkin(Model,(Vector3[])Outline.Clone(),up){Small=true};
            Settle();
        }
        // Whole again and standing on its springs, ready to be put on the road.
        public void Settle()
        {
            ready=false;Failure=null;Car=null;
            try
            {
                Session.Become(CarSpec.Gourami);Session.EaseSprings(CarSpec.Gourami,1);Session.Reset();for(int t=0;t<150;t++)Session.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f));
                Bent=false;Array.Clear(Pushed,0,4);feet.Begin(0);Read();for(int i=0;i<4;i++)RestHubs[i]=keys.Frame.Back(Now[i].Place-Now.Origin);Before=Now;ready=true;
            }
            catch(Exception e){Failure=e;}
        }
        // From the frame a car's shape is drawn in.
        public Vector3 World(Vector3 local)=>Now.Origin+Now.Frame.Apply(local);
        public void Put(CityLife.Car car,double x,double y,double z,double heading,double speed)
        {
            Wake();Car=car;ready=false;Session.Become(CarCatalog.All[car.Model].Spec);Session.Put(new Vector3((float)x,(float)y,(float)z),heading,(float)speed);
            feet.Begin(speed);Array.Clear(Pushed,0,4);Read();Before=Now;YawRate=0;yawBefore=Heading;input=default;
        }
        // A wreck that only trembles on the spot is not worth the work of a moving car. With the handbrake on and no more than a centimetre
        // of way in a second it lies still as it is, until something pushes it or drives up to it or somebody wants to drive it.
        public bool Asleep { get; private set; }
        private const float StillWay=.01f;private const int StillTicks=120;
        private Vector3 stillAt;private int still;
        public void Wake(){Asleep=false;still=0;}
        // What the driver does with the pedals and the wheel to get what they want, m/s2 and share of the full lock to the left.
        public void Drive(TrafficControl u,bool handbrake=false)
        {
            if(!handbrake)Wake();var f=feet.Press(u,Speed,Car!=null?Car.Body.Limits:VehicleLimits.Plain,Session.Car,Dt,handbrake);
            input=new RefinedSpatialDrivingSession.Input(f.Gas,0f,f.Brake,f.Steer,parkingBrake:handbrake);
        }
        // Hands on the wheel but the feet in panic: what a driver does who was just hit.
        public void Brake(float pedal){Wake();feet.Rest();input=new RefinedSpatialDrivingSession.Input(0f,0f,pedal,input.Steer*.9f);}
        // As far as the wheel goes for that share of the lock of a plain car, at walking pace.
        public float WheelFor(double steer)=>DriverFeet.WheelFor(steer,Session.Car);
        // The other way, to get free of something.
        public void Back(float pedal,float steer){Wake();feet.Rest();input=new RefinedSpatialDrivingSession.Input(0f,pedal,0f,steer);}
        public void Off(){Session.Powertrain.EngineOn=false;}
        public void On(){Session.Powertrain.EngineOn=!EngineDead;}
        // On a worker thread.
        public void Step()
        {
            if(Failure!=null)return;if(Asleep){Before=Now;StepMs=0;return;}long from=System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                Session.EaseSprings(Session.Car,.02f);Session.Step(input);Before=Now;Read();
                feet.Feel(Session.ForwardSpeed,Dt);
                YawRate+=(Math.IEEERemainder(Heading-yawBefore,2*Math.PI)/Dt-YawRate)*.35;yawBefore=Heading;
                if(!input.ParkingBrake||(Center-stillAt).sqrMagnitude>StillWay*StillWay){stillAt=Center;still=0;}
                else if(++still>StillTicks)
                {
                    var solver=Session.Rig.Solver;var pace=Velocity;for(int i=0;i<Model.NodeCount;i++)solver.ApplyImpulse(i,pace*-Model.Node(i).Mass);
                    Asleep=true;Before=Now;Velocity=default;Speed=YawRate=0;feet.Begin(0);
                }
            }
            catch(Exception e){Failure=e;}
            StepMs=(System.Diagnostics.Stopwatch.GetTimestamp()-from)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        private void Read()
        {
            var rig=Session.Rig;Speed=Session.ForwardSpeed;Velocity=rig.Solver.Momentum()/rig.SprungMass;Center=Session.Center;var h=Session.Heading;Heading=Math.Atan2(h.z,h.x);
            if(keys.Follow(rig.Solver.Position,parts))
            {
                Shape++;
                for(int side=0;side<4;side++)
                {
                    float most=0;for(int k=0;k<3;k++){int i=side*3+k;var move=keys.Vertices[i]-Outline[i];float into=side==0?-move.z:side==1?move.z:side==2?move.x:-move.x;most+=Math.Max(-.05f,into)/3;}
                    Pushed[side]=Math.Min(1.4f,most);
                }
                if(!Bent)for(int i=0;i<Model.NodeCount&&!Bent;i++)Bent=keys.Moves[i].sqrMagnitude>Mark*Mark*4;
            }
            Wheel Look(int i)
            {
                var c=(RefinedSuspensionSupport.Corner)i;bool off=rig.IsWheelDetached(c);float spin=Now[i].Spin+(float)(rig.AngularSpeed(c)*Dt*180/Math.PI);
                return new Wheel{Place=rig.HubPosition(c),Pose=rig.WheelPose(c),Steer=i<2&&!off?Session.Steering:0,Spin=spin%360,Off=off};
            }
            Now=new State{Origin=keys.Origin,Frame=keys.Frame,W0=Look(0),W1=Look(1),W2=Look(2),W3=Look(3)};
        }
        // A push from another car at a place on its outline, spread over the nodes there as a bumper would.
        public void Push(Vector3 at,Vector3 impulse)
        {
            if(Failure!=null)return;Wake();var solver=Session.Rig.Solver;float total=0;
            float reach=1f+.35f*Math.Min(1.6f,impulse.magnitude/1500);
            for(int pass=0;pass<2;pass++)
            {
                if(pass==1&&total<=0){for(int i=0;i<Model.NodeCount;i++)solver.ApplyImpulse(i,impulse*(Model.Node(i).Mass/Session.Rig.SprungMass));Follow();return;}
                for(int i=0;i<Model.NodeCount;i++)
                {
                    var d=solver.Position(i)-at;d.y*=.6f;float q=1-d.sqrMagnitude/(reach*reach);if(q<=0)continue;float w=q*Model.Node(i).Mass;
                    if(pass==0)total+=w;else solver.ApplyImpulse(i,impulse*(w/total));
                }
            }
            Follow();
        }
        // Its speed right after a push, so that nobody meets it as it was before.
        public void Follow(){Velocity=Session.Rig.Solver.Momentum()/Session.Rig.SprungMass;}
        // Moves of the nodes against the cabin, for a finer skin: copies the pose of this tick.
        public void CopyNodes(Vector3[] into){for(int i=0;i<into.Length;i++)into[i]=Session.Rig.Solver.Position(i);}
        public RefinedComponentGraph Parts=>parts;

        // Every body steps beside the player's own car, each on its own thread.
        public sealed class Crew
        {
            private readonly CountdownEvent left=new CountdownEvent(1);
            private readonly WaitCallback work;
            private bool busy;
            public Crew(){work=o=>{try{((TownRig)o).Step();}finally{left.Signal();}};}
            public void Begin(System.Collections.Generic.List<TownRig> rigs)
            {
                left.Reset(1);busy=true;
                foreach(var rig in rigs){left.AddCount();ThreadPool.UnsafeQueueUserWorkItem(work,rig);}
            }
            public void Finish(){if(!busy)return;busy=false;left.Signal();left.Wait();}
        }
    }
}
