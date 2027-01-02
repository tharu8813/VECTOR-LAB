using System;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player out of the car: walking, running, bumping into things, being
    // knocked down and getting up. Steps with the drive, 120 times a second.
    public sealed partial class FootPlayer
    {
        public const double Dt=1/120.0,Radius=.27,Tall=1.75,Climb=.3;
        // Metres per second: a brisk walk and a fast run.
        public const double Walk=2,Run=5.8;
        // A car this fast on its way into somebody knocks them over, as it does the people of the town.
        public const double KnockSpeed=1.2,Lies=2.2,FallTime=.68,RiseTime=2.5;
        // A body has weight: it takes a step to get going, two to stop from a run, and wide bends at speed.
        public const double WalkStart=3.2,RunStart=5,WalkStop=3.6,RunStop=5.6,TurnRate=5.2,Grip=8;
        public enum Doing { Upright, Down, Rise }
        public TrafficVector Position,Before,Velocity;
        public double Heading,HeadingBefore,Stride,StrideBefore,Lying,LyingBefore,Speed,SpeedBefore,Since;
        public Doing State { get; private set; }
        // Turning, radians per second to the left; what pushes the body forwards and to the left; and where the eyes go, radians to the left.
        public double Spin { get; private set; }
        public double Drive { get; private set; }
        public double Bend { get; private set; }
        public double Gaze { get; private set; }
        private double effort;
        // The recorded first and last steps, for a player who is seen.
        public FootSteps Steps;
        private bool bumped;
        public int Falls { get; private set; }
        // How fast the last thing was that knocked them over.
        public double Blow { get; private set; }
        public double BlowMass { get; private set; }=1400;
        // How lame they are, 0 to 1; whether they can run; how long they stay down; and whether they do not come to by themselves.
        public double Limp,Stays=Lies;
        public bool Lame,Out;
        // ---- In the air ----
        // Off the ground with that speed, after a moment with bent knees: half a metre high, two thirds of a second long.
        public const double Gravity=9.81,JumpSpeed=3.1,Coil=.08;
        // Metres of the soles above the ground, and how far the knees are bent before and after.
        public double Lift,LiftBefore;
        public double Dip { get; private set; }
        public bool InAir=>Lift>0;
        public int Landings { get; private set; }
        private double rises,coil,landed=9,hard;
        // Which way they look when the view is their own: they walk sideways and backwards then, and turn on the spot after the eyes.
        public double? Face;
        private bool turns;
        // False when they cannot now.
        public bool Jump()
        {
            if(State!=Doing.Upright||InAir||coil>0||landed<.2||Lame||Limp>.3)return false;coil=Coil;return true;
        }
        // Awake again, on their feet.
        public void Wake(){Body=null;Out=false;State=Doing.Upright;Lying=LyingBefore=0;Since=0;Velocity=default;Stays=Lies;}
        public FootPlayer(TrafficVector at,double heading){Position=Before=at;Heading=HeadingBefore=heading;}
        // The wish is a direction on the map; its length, up to 1, is how briskly.
        public void Step(TrafficVector wish,bool run,FootWorld world)
        {
            Before=Position;HeadingBefore=Heading;StrideBefore=Stride;LyingBefore=Lying;SpeedBefore=Speed;LiftBefore=Lift;Since+=Dt;if(Body!=null){Steps?.Release();Fall(world);return;}if(State!=Doing.Upright||InAir||coil>0)Steps?.Release();
            double floor=InAir?world.Ground(Position.X,Position.Z):0;
            if(State==Doing.Upright){if(InAir)Fly(wish,run);else if(Face.HasValue)Follow(wish,run,world);else Go(wish,run,world);}
            else if(State==Doing.Down)
            {
                Lying=Math.Min(1,Lying+Dt/FallTime);double v=Velocity.Length,brake=5*Dt;Velocity=v>brake?Velocity*(1-brake/v):default;
                // Nobody gets up under a car.
                if(!Out&&Since>Stays&&(Since>12+Stays-Lies||!Covered(world))){State=Doing.Rise;Since=0;}
            }
            else{Velocity=default;Spin=0;Lying=Math.Max(0,Lying-Dt/RiseTime);if(Lying==0){State=Doing.Upright;Since=0;}}
            Position+=Velocity*Dt;
            var start=Before;Collide(world);
            Position=new TrafficVector(TrafficMath.Clamp(Position.X,world.MinX,world.MaxX),TrafficMath.Clamp(Position.Z,world.MinZ,world.MaxZ));
            if(world.Open!=null&&!world.Open(Position.X,Position.Z)&&world.Open(Before.X,Before.Z)){Position=Before;Velocity=default;}
            Rise(world,floor);
            // The legs follow the way really made, not the wish.
            double moved=State==Doing.Upright?Math.Min((Position-start).Length/Dt,Velocity.Length+.3):0;
            // Along a wall one goes on, against it one stands.
            if(State!=Doing.Upright)effort=0;else if(bumped)effort=Math.Min(effort,moved*1.5+.2);
            Speed+=TrafficMath.Clamp(moved-Speed,-14*Dt,14*Dt);
            // Hardly any steps in the air, and backwards the round goes the other way.
            if(State==Doing.Upright)Stride+=Speed*Dt/FootPose.Cycle(Speed)*(InAir?.25:Face.HasValue&&TrafficVector.Dot(Velocity,TrafficVector.FromAngle(Heading))<-.1?-1:1);
        }
        // Up and down, over whatever ground passes below.
        private void Rise(FootWorld world,double floor)
        {
            landed+=Dt;
            if(coil>0){coil-=Dt;Dip=.10*(1-Math.Max(0,coil)/Coil);if(coil>0)return;coil=0;rises=JumpSpeed;Lift=1e-6;return;}
            if(!InAir)
            {
                // The knees give way under the landing and stretch again.
                double t=landed<.07?landed/.07:Math.Max(0,1-(landed-.07)/.28);Dip=Math.Min(.18,hard*.045)*t*t*(3-2*t);return;
            }
            double step=world.Ground(Position.X,Position.Z)-floor;if(step<1.2&&step>-40)Lift-=step;
            rises-=Gravity*Dt;Lift+=rises*Dt;Dip=rises>0?.10*Math.Max(0,1-Lift/.12):0;if(Lift>0)return;
            Lift=0;hard=-rises;rises=0;landed=0;Landings++;if(State!=Doing.Upright)return;Velocity*=.85;effort*=.85;
        }
        // Nothing to push against: one goes on as one took off and can only help a little.
        private void Fly(TrafficVector wish,bool run)
        {
            double asked=Math.Min(1,wish.Length),pace=Velocity.Length;if(asked>.05)
            {
                var change=wish*(1/wish.Length*Math.Max(pace,1.2)*asked)-Velocity;double most=3.2*Dt,far=change.Length;Velocity+=far>most?change*(most/far):change;
            }
            double off=Face.HasValue?Math.IEEERemainder(Face.Value-Heading,2*Math.PI):asked>.05?Math.IEEERemainder(wish.Angle-Heading,2*Math.PI):0;Turn(off,Face.HasValue?9:2.4);
            effort=Math.Max(0,TrafficVector.Dot(Velocity,TrafficVector.FromAngle(Heading)));bumped=false;Drive-=Drive*6*Dt;Bend-=Bend*7*Dt;Gaze-=Gaze*6*Dt;
        }
        private void Turn(double off,double most){double spin=TrafficMath.Clamp(off*12,-most,most);Spin+=TrafficMath.Clamp(spin-Spin,-60*Dt,60*Dt);Heading=Math.IEEERemainder(Heading+Spin*Dt,2*Math.PI);}
        // The body goes where the eyes look, the feet any way.
        private void Follow(TrafficVector wish,bool run,FootWorld world)
        {
            run&=!Lame;Steps?.Release();double asked=Math.Min(1,wish.Length),off=Math.IEEERemainder(Face.Value-Heading,2*Math.PI),pace=Velocity.Length;var goal=default(TrafficVector);
            if(asked>.05)
            {
                // Slower sideways, slowest backwards, and nobody sprints that way.
                double c=Math.Cos(Math.IEEERemainder(wish.Angle-Face.Value,2*Math.PI)),share=c>0?.74+.26*c:.74+.18*c,most=!run?Walk:c>.5?Run:Walk*1.5;
                world.Slope(Position.X,Position.Z,out double dx,out double dz);var way=wish.Normalized;double fast=most*share*asked*TrafficMath.Clamp(1-1.1*Math.Max(0,dx*way.X+dz*way.Z),.4,1);
                if(Limp>0)fast*=Wounds.Slow(Limp)*Wounds.Uneven(Stride,Limp,1);goal=way*fast;
            }
            // Standing, the feet stay until the eyes have gone too far round.
            if(asked>.05||pace>.3||Math.Abs(off)>.9)turns=true;else if(Math.Abs(off)<.05)turns=false;Turn(turns?off:0,pace>.3||asked>.05?9:5.2);
            var change=goal-Velocity;double far=change.Length,gain=(goal.Length<pace-.1?pace>Walk+.2?RunStop:WalkStop:run?RunStart:WalkStart)+2.5*Math.Min(1,pace),step=gain*Dt;Velocity=far>step?Velocity+change*(step/far):goal;
            var ahead=TrafficVector.FromAngle(Heading);double was=effort;effort=Math.Max(0,TrafficVector.Dot(Velocity,ahead));bumped=false;Drive+=((effort-was)/Dt-Drive)*6*Dt;Bend-=Bend*7*Dt;Gaze+=(TrafficMath.Clamp(turns?0:off,-1.1,1.1)-Gaze)*6*Dt;
        }
        private void Go(TrafficVector wish,bool run,FootWorld world)
        {
            run&=!Lame;double asked=Math.Min(1,wish.Length),target=0,off=0,pace=Velocity.Length;
            if(asked>.05)
            {
                double way=wish.Angle;off=Math.IEEERemainder(way-Heading,2*Math.PI);
                // First turn, then go: nobody walks sideways.
                target=(run?Run:Walk)*asked*Math.Max(0,Math.Cos(off));
                world.Slope(Position.X,Position.Z,out double dx,out double dz);var f=TrafficVector.FromAngle(Heading);
                target*=TrafficMath.Clamp(1-1.1*Math.Max(0,dx*f.X+dz*f.Z),.4,1);if(Limp>0)target*=Wounds.Slow(Limp)*Wounds.Uneven(Stride,Limp,1);
            }
            bool led=false;double forward=0,round=double.NaN;if(Limp>.3)Steps?.Release();else if(Steps!=null)led=Steps.Guide(this,asked,off,run,target,effort,bumped,out forward,out round);
            // The faster, the wider the bend; nimble pivot when turning from a standstill.
            double pivot=pace<.9?TurnRate+(7.6-TurnRate)*(1-pace/.9):TurnRate;
            double most=Math.Min(pivot,Grip/Math.Max(.5,pace)),spin=TrafficMath.Clamp(off*7.5,-most,most);
            if(led&&!double.IsNaN(round))Spin=round;else Spin+=TrafficMath.Clamp(spin-Spin,-26*Dt,26*Dt);Heading=Math.IEEERemainder(Heading+Spin*Dt,2*Math.PI);
            var ahead=TrafficVector.FromAngle(Heading);double along=effort,was=along;var aside=bumped?default:Velocity-ahead*TrafficVector.Dot(Velocity,ahead);double slip=aside.Length,hold=9*Dt;
            double gain=(run?RunStart:WalkStart)*(1-.35*Math.Min(1,along/Run)),brake=along>Walk+.2?RunStop:WalkStop;
            bumped=false;along=led?forward:along+TrafficMath.Clamp(target-along,-brake*Dt,gain*Dt);effort=along;Velocity=ahead*along+(slip>hold?aside*(1-hold/slip):default);
            Drive+=((along-was)/Dt-Drive)*6*Dt;Bend+=(Spin*pace-Bend)*7*Dt;Gaze+=(TrafficMath.Clamp(off,-1.1,1.1)-Gaze)*6*Dt;
        }
        private bool Covered(FootWorld world)
        {foreach(var h in world.Hulls)if(FootWorld.Touch(h,Position,.05,out _,out _))return true;return false;}
        private void Push(TrafficVector normal,double depth)
        {
            Position+=normal*depth;bumped=true;double into=TrafficVector.Dot(Velocity,normal);if(into<0)Velocity-=normal*into;
        }
        // What the player's own car weighs, which may roll against them.
        public double OwnMass=1400;
        private void Collide(FootWorld world)
        {
            if(State!=Doing.Down)
            {
                foreach(var h in world.Hulls)
                {
                    if(!FootWorld.Touch(h,Position,Radius,out var normal,out _))continue;
                    var v=h.SpeedAt(Position);double into=TrafficVector.Dot(v,normal);
                    // Struck by it, or caught by the side of a fast one.
                    if(into<KnockSpeed&&v.Length<6)continue;
                    double speed=v.Length;Knock(v*Math.Min(.75,7/Math.Max(1e-3,speed))+normal*1.2,speed,h.Own?OwnMass:world.Life?.MassAt(h.At)??1400,true,world);break;
                }
                if(State!=Doing.Down&&world.Life!=null&&world.Life.Poles.Fallen.Count>0&&world.Life.Poles.Hits(Position,out var blow))Knock(blow,blow.Length*2,120,false,world);
            }
            // In the air one passes over what is low. Who comes down on something slides off it instead of leaping aside.
            double y=world.Ground(Position.X,Position.Z)+Lift;bool over=InAir||landed<.5;
            for(int pass=0;pass<4;pass++)
            {
                bool any=false;
                if(State!=Doing.Down)
                {
                    foreach(var h in world.Hulls)if(FootWorld.Touch(h,Position,Radius,out var normal,out double depth)){Push(normal,depth);any=true;}
                    if(world.Life!=null&&pass==0)foreach(var other in world.Life.People)
                    {
                        if(other.Lying>.3||other.Tours&&Math.Abs(other.High-y+Lift)>1.2)continue;var gap=Position-other.Position;double d=gap.Length;if(d>=.5||d<1e-6)continue;if(State==Doing.Upright&&!InAir)Barge(other,world.Life);
                        Push(gap*(1/d),Math.Min(.5-d,.03));
                    }
                }
                // Walls last: they never give way.
                foreach(var b in world.Solids(Position,Radius,y))if(FootWorld.Touch(b,Position,Radius,out var normal,out double depth)){bool low=over&&b.Max.y<y+Climb+.35;Push(normal,low?Math.Min(depth,.06):depth);any=true;}
                if(!any)break;
            }
        }
        public void Knock(TrafficVector velocity,double speed,double mass=1400,bool car=false,FootWorld world=null)
        {
            Embody(velocity,speed,car,world);State=Doing.Down;Since=0;coil=0;Falls++;Blow=speed;BlowMass=mass;Stays=Lies;Velocity=velocity;if(Body==null&&velocity.Length>.3)Heading=velocity.Angle;
        }

        // ---- The car's doors ----

        // Almost standing.
        public const double LeaveSpeed=.7,EnterReach=1.1;
        // Beside a door, 1 for the driver's on the left and -1 for the other.
        public static TrafficVector Door(FootWorld.Hull car,int side)=>car.At+car.Forward*.15+car.Forward.Left*(side*(car.HalfWidth+Radius+.13));
        // Where the player comes out: beside the own door, else the other one, else wherever there is room along the car.
        public static bool TryLeave(FootWorld world,out FootPlayer player)
        {
            player=null;var car=world.Car;if(car.Velocity.Length>LeaveSpeed)return false;
            foreach(double along in new[]{0,-1.2,1.4,-2.2})foreach(int side in new[]{1,-1})
            {var p=Door(car,side)+car.Forward*along;if(world.Free(p)){player=new FootPlayer(p,car.Heading);return true;}}
            var back=car.At-car.Forward*(car.HalfLength+Radius+.15);
            if(!world.Free(back))return false;player=new FootPlayer(back,car.Heading);return true;
        }
        // At the driver's door, or at the other one when that is blocked.
        public bool CanEnter(FootWorld world)
        {
            var car=world.Car;if(State!=Doing.Upright||car.Velocity.Length>LeaveSpeed||world.OtherStorey)return false;
            if((Position-Door(car,1)).Length<EnterReach)return true;
            if(world.Free(Door(car,1)))return false;
            if((Position-Door(car,-1)).Length<EnterReach)return true;
            return !world.Free(Door(car,-1))&&FootWorld.Touch(car,Position,Radius+.6,out _,out _);
        }
    }
}
