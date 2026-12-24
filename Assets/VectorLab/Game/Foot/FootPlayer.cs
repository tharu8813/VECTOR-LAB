using System;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The player out of the car: walking, running, bumping into things, being
    // knocked down and getting up. Steps with the drive, 120 times a second.
    public sealed class FootPlayer
    {
        public const double Dt=1/120.0,Radius=.27,Tall=1.75,Climb=.3;
        // Metres per second: an easy walk and a steady run.
        public const double Walk=1.45,Run=4;
        // A car this fast on its way into somebody knocks them over, as it does the people of the town.
        public const double KnockSpeed=1.2,Lies=2.6,FallTime=.35,RiseTime=1.4;
        public enum Doing { Upright, Down, Rise }
        public TrafficVector Position,Before,Velocity;
        public double Heading,HeadingBefore,Stride,StrideBefore,Lying,LyingBefore,Speed,SpeedBefore,Since;
        public Doing State { get; private set; }
        public int Falls { get; private set; }
        // How fast the last thing was that knocked them over.
        public double Blow { get; private set; }
        public FootPlayer(TrafficVector at,double heading){Position=Before=at;Heading=HeadingBefore=heading;}
        // The wish is a direction on the map; its length, up to 1, is how briskly.
        public void Step(TrafficVector wish,bool run,FootWorld world)
        {
            Before=Position;HeadingBefore=Heading;StrideBefore=Stride;LyingBefore=Lying;SpeedBefore=Speed;Since+=Dt;
            if(State==Doing.Upright)Go(wish,run,world);
            else if(State==Doing.Down)
            {
                Lying=Math.Min(1,Lying+Dt/FallTime);double v=Velocity.Length,brake=5*Dt;Velocity=v>brake?Velocity*(1-brake/v):default;
                // Nobody gets up under a car.
                if(Since>Lies&&(Since>12||!Covered(world))){State=Doing.Rise;Since=0;}
            }
            else{Velocity=default;Lying=Math.Max(0,Lying-Dt/RiseTime);if(Lying==0){State=Doing.Upright;Since=0;}}
            Position+=Velocity*Dt;
            var start=Before;Collide(world);
            Position=new TrafficVector(TrafficMath.Clamp(Position.X,world.MinX,world.MaxX),TrafficMath.Clamp(Position.Z,world.MinZ,world.MaxZ));
            // The legs follow the way really made, not the wish.
            double moved=State==Doing.Upright?Math.Min((Position-start).Length/Dt,Velocity.Length+.3):0;
            Speed+=TrafficMath.Clamp(moved-Speed,-14*Dt,14*Dt);
            if(State==Doing.Upright)Stride+=Speed*Dt/FootPose.Cycle(Speed);
        }
        private void Go(TrafficVector wish,bool run,FootWorld world)
        {
            double asked=Math.Min(1,wish.Length),target=0;
            if(asked>.05)
            {
                double way=wish.Angle,off=Math.IEEERemainder(way-Heading,2*Math.PI),turn=(run?7.5:9)*Dt;
                Heading=Math.IEEERemainder(Heading+TrafficMath.Clamp(off,-turn,turn),2*Math.PI);
                // First turn, then go: nobody walks sideways.
                target=(run?Run:Walk)*asked*Math.Max(0,Math.Cos(off));
                world.Slope(Position.X,Position.Z,out double dx,out double dz);var f=TrafficVector.FromAngle(Heading);
                target*=TrafficMath.Clamp(1-1.1*Math.Max(0,dx*f.X+dz*f.Z),.4,1);
            }
            var change=TrafficVector.FromAngle(Heading)*target-Velocity;double most=(target<Velocity.Length-.2?9:run?6:7)*Dt,c=change.Length;
            Velocity+=c>most?change*(most/c):change;
        }
        private bool Covered(FootWorld world)
        {foreach(var h in world.Hulls)if(FootWorld.Touch(h,Position,.05,out _,out _))return true;return false;}
        private void Push(TrafficVector normal,double depth)
        {
            Position+=normal*depth;double into=TrafficVector.Dot(Velocity,normal);if(into<0)Velocity-=normal*into;
        }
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
                    double speed=v.Length;Knock(v*Math.Min(.75,7/Math.Max(1e-3,speed))+normal*1.2,speed);break;
                }
                if(State!=Doing.Down&&world.Life!=null&&world.Life.Poles.Fallen.Count>0&&world.Life.Poles.Hits(Position,out var blow))Knock(blow,blow.Length*2);
            }
            double y=world.Ground(Position.X,Position.Z);
            for(int pass=0;pass<4;pass++)
            {
                bool any=false;
                if(State!=Doing.Down)
                {
                    foreach(var h in world.Hulls)if(FootWorld.Touch(h,Position,Radius,out var normal,out double depth)){Push(normal,depth);any=true;}
                    if(world.Life!=null&&pass==0)foreach(var other in world.Life.People)
                    {
                        if(other.Lying>.3)continue;var gap=Position-other.Position;double d=gap.Length;if(d>=.5||d<1e-6)continue;
                        Push(gap*(1/d),Math.Min(.5-d,.03));
                    }
                }
                // Walls last: they never give way.
                foreach(var b in world.Solids(Position,Radius,y))if(FootWorld.Touch(b,Position,Radius,out var normal,out double depth)){Push(normal,depth);any=true;}
                if(!any)break;
            }
        }
        public void Knock(TrafficVector velocity,double speed)
        {
            State=Doing.Down;Since=0;Falls++;Blow=speed;Velocity=velocity;if(velocity.Length>.3)Heading=velocity.Angle;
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
            var car=world.Car;if(State!=Doing.Upright||car.Velocity.Length>LeaveSpeed)return false;
            if((Position-Door(car,1)).Length<EnterReach)return true;
            if(world.Free(Door(car,1)))return false;
            if((Position-Door(car,-1)).Length<EnterReach)return true;
            return !world.Free(Door(car,-1))&&FootWorld.Touch(car,Position,Radius+.6,out _,out _);
        }
    }
}
