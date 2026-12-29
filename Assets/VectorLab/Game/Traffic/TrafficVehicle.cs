using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // What a driver may do to a car. Steer is -1 (right) to 1 (left).
    public struct TrafficControl
    {
        public double Steer,Throttle,Brake;
        // In reverse gear: the throttle takes the car backwards.
        public bool Back;
        public TrafficControl(double steer,double throttle,double brake){Steer=steer;Throttle=throttle;Brake=brake;Back=false;}
    }

    public enum WaitReason { None, Leader, Occupied, Priority, ExitFull, Signal }

    // What the car itself can do, whoever drives it. The plain one is an ordinary saloon.
    public sealed class VehicleLimits
    {
        public static readonly VehicleLimits Plain=new VehicleLimits();
        public double Grip=BicycleModel.Grip,Brake=BicycleModel.MaxBrake,Drive=BicycleModel.MaxDrive; // m/s2
        public double PowerPerMass=BicycleModel.PowerPerMass; // W/kg at the wheels
        public double Drag=BicycleModel.Drag; // 1/m
        public double Lag=BicycleModel.PedalLag; // s until it answers the pedal
        public double DriveLimit(double speed)=>Math.Min(Drive,PowerPerMass/Math.Max(speed,1));
        public double Resistance(double speed)=>speed>.01?BicycleModel.Rolling+Drag*speed*speed:0;
    }

    // Body state plus the lane bookkeeping other drivers read. In the game the body
    // state comes from the rigid body instead of BicycleModel.
    public sealed class TrafficVehicle
    {
        public int Id;
        public double Length=4.6,Width=1.85,Wheelbase=2.7;
        // How far the front wheels turn: those of a bus turn farther.
        public double MaxSteer=BicycleModel.MaxSteer;
        public VehicleLimits Limits=VehicleLimits.Plain;
        public TrafficVector Position; // body centre
        public double Heading,Speed,Acceleration,YawRate,SteerAngle;
        // Rolls backwards; Speed stays the amount.
        public bool Backs;
        public TrafficControl Control;
        // External cars (the player) move by themselves and have no route.
        public bool External;
        // Has a body of its own that moves by the same pedals and wheel; the world only reads where it is.
        public bool Bodied;
        // Somebody on foot: never on a lane, but every driver stops for them.
        public bool Walker;
        // On foot at the kerb of a crossing, not on the road yet.
        public bool Waiting;
        // Has somewhere to be, such as a tow truck that was called: it stops at a red light, looks, and goes when nobody comes.
        public bool Hurries;
        // Comes to a stand where it is.
        public bool Halts;
        // Something has happened: hard on the brake, and they stay there.
        public bool Stops;
        // Metres of what hangs behind it.
        public double Drags;
        // Stands in the road because it has work there: one may drive round it.
        public bool Works;
        // Hangs behind another one and goes where that goes.
        public bool Towed;
        // The one it hangs behind.
        public TrafficVehicle Behind;
        // On duty or called: takes no lane from which the way to where they are expected is much longer.
        public bool Bound;
        // What others leave free behind it on top of the usual gap: a tow truck needs a place for what it takes along.
        public double Room;
        // Height of the driver's eyes.
        public double Eye=1.2;
        public TrafficDriver Driver;
        public TrafficVector Forward
        {
            get
            {
                // Zero is left out: it has two signs, and the sine keeps them.
                if(Heading==facingFor&&Heading!=0)return facing;
                facingFor=Heading;return facing=TrafficVector.FromAngle(Heading);
            }
        }
        private double facingFor=double.NaN;private TrafficVector facing;
        public TrafficVector Velocity=>Forward*(Backs?-Speed:Speed);

        // Lane the car is on or is moving into, and the distance of its centre along it.
        public int Lane=-1;
        public double LaneDistance,LaneOffset;
        public int Indicator; // 1 left, -1 right
        // Of somebody on foot: the car they get out of and into. To stand at its door is no accident.
        public TrafficVehicle Own;
        // Off its lane: at the kerb or at a pump. Those on the lane need not wait for it.
        public bool Aside;
        // The horn sounds until then; how often it has.
        public double HornUntil=-1;
        public int Horns;
        // Connector this car may use now, -1 when it must stop at the line.
        public int Claim=-1;
        public int NextConnector=-1;

        public double StoppedTime;
        public int WaitFor=-1;
        public WaitReason Wait;
        // Until this time the car may go first among cars that all wait for each other.
        public double GrantUntil=-1;

        public void HalfExtents(TrafficVector direction,out double along,out double across)
        {
            TrafficVector f=Forward;
            double c=Math.Abs(TrafficVector.Dot(f,direction)),s=Math.Abs(TrafficVector.Cross(f,direction));
            along=(Length*c+Width*s)*.5;across=(Width*c+Length*s)*.5;
        }

        // Separating axis test on the two rectangles.
        public static bool Overlap(TrafficVehicle a,TrafficVehicle b)
        {
            TrafficVector d=b.Position-a.Position;
            double reach=(a.Length+a.Width+b.Length+b.Width)*.5;if(d.SquareLength>reach*reach)return false;
            return !Separated(a,b,d,a.Forward)&&!Separated(a,b,d,a.Forward.Left)&&!Separated(a,b,d,b.Forward)&&!Separated(a,b,d,b.Forward.Left);
        }
        private static bool Separated(TrafficVehicle a,TrafficVehicle b,TrafficVector d,TrafficVector axis)
        {
            a.HalfExtents(axis,out double x,out _);b.HalfExtents(axis,out double y,out _);
            return Math.Abs(TrafficVector.Dot(d,axis))>x+y;
        }
    }

    // Light test car: a kinematic bicycle with a tyre grip limit, a power limit,
    // a steering rate and brake build-up time.
    public static class BicycleModel
    {
        public const double MaxSteer=.62,SteerRate=1.1,Grip=.9*9.81,MaxBrake=8.5,MaxDrive=4.5,PowerPerMass=75;
        public const double PedalLag=.08,Rolling=.12,Drag=.0004;

        public static double DriveLimit(double speed)=>VehicleLimits.Plain.DriveLimit(speed);
        public static double Resistance(double speed)=>VehicleLimits.Plain.Resistance(speed);

        public static void Step(TrafficVehicle car,double dt)
        {
            var u=car.Control;var can=car.Limits;
            double steer=TrafficMath.Clamp(u.Steer,-1,1)*car.MaxSteer;
            car.SteerAngle+=TrafficMath.Clamp(steer-car.SteerAngle,-SteerRate*dt,SteerRate*dt);
            // Into the other gear only while it stands; until then the pedal is the brake.
            bool shift=u.Back!=car.Backs;if(shift&&car.Speed<.06){car.Backs=u.Back;shift=false;car.Acceleration=0;}double way=car.Backs?-1:1;
            double v=car.Speed,curvature=Math.Tan(car.SteerAngle)/car.Wheelbase;
            // The body centre is midway between the axles.
            double slip=Math.Atan(.5*car.Wheelbase*curvature);
            double lateral=TrafficMath.Clamp(v*v*curvature,-can.Grip,can.Grip);
            double yaw=v>.01?lateral/v*way:0;
            double wanted=TrafficMath.Clamp(u.Throttle,0,1)*can.DriveLimit(v)-TrafficMath.Clamp(shift?1:u.Brake,0,1)*can.Brake-can.Resistance(v);if(shift)wanted=-can.Brake*.5;
            double limit=Math.Sqrt(Math.Max(0,can.Grip*can.Grip-lateral*lateral));
            wanted=TrafficMath.Clamp(wanted,-limit,limit);
            car.Acceleration+=(wanted-car.Acceleration)*Math.Min(1,dt/can.Lag);
            double next=Math.Max(0,v+car.Acceleration*dt);
            if(next<=0&&car.Acceleration<0)car.Acceleration=0;
            double mean=(v+next)*.5;
            // Heading is the body's; the centre travels at heading + slip.
            double middle=car.Heading+yaw*dt*.5+(v>.01?slip:0);
            car.Position+=TrafficVector.FromAngle(middle)*(mean*dt*way);
            car.Heading=Math.IEEERemainder(car.Heading+yaw*dt,2*Math.PI);
            car.YawRate=yaw;car.Speed=next;
        }
    }
}
