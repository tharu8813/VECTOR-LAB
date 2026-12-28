using System;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The people of the town who were run into: how badly they are hurt, how they get on with it,
    // and what they have to say about it.
    public sealed partial class CityLife
    {
        // The weight of the car that is drawn at a place.
        public double MassAt(TrafficVector at){foreach(var car in Cars){Pose(car,Alpha,out var p,out _,out _);if((p-at).SquareLength<.01)return Kilograms(car);}return CarMass;}
        public sealed partial class Person
        {
            // Null for everybody who is well.
            public Wounds Hurt;
            // The leg they limp on, 1 for the right one.
            public int Lame=>Look%2==0?1:-1;
            internal double Fit;
            // Where the car came from that did it.
            internal TrafficVector Blames;
            internal bool Angry;
        }
        // Nobody in the town is hurt worse than this.
        public const double Least=12;
        private double driven=CarMass;
        public int Hurting{get{int n=0;foreach(var p in People)if(p.Hurt!=null)n++;return n;}}
        private static void Hurts(Person p,double speed,double mass,TrafficVector by)
        {
            if(p.Hurt==null){p.Hurt=new Wounds();p.Fit=p.Pace;}var grade=p.Hurt.Strike(Wounds.Loss(speed,mass),Least,true);
            p.Angry=grade<=Wounds.Grade.Light&&by.SquareLength>0;p.Blames=by;
        }
        // For checks and pictures: as if a car had done it.
        public void Strike(Person p,double speed,double mass)
        {
            var f=TrafficVector.FromAngle(p.Heading);if(p.Act!=Act.None)End(p);Hurts(p,speed,mass,p.Position-f*2);p.Doing=Doing.Down;p.Since=0;Fallen++;p.Velocity=f*Math.Min(7,speed*.75);Tumble(p,default,p.Velocity);Register(p,true);
        }
        private static void Heals(Person p)
        {
            if(p.Hurt==null)return;if(p.Hurt.Step(Dt,p.Act==Act.Sit)){p.Pace=p.Fit*Wounds.Slow(p.Hurt.Limp);return;}Well(p);
        }
        // Better, or treated somewhere out of sight.
        private static void Well(Person p){if(p.Hurt==null)return;p.Hurt=null;p.Pace=p.Fit;p.Angry=false;}
        // Up again: off the road by the shortest way. Who is only bruised turns round there and says what they think.
        private static Goal Off(Person p)
        {
            var goal=new Goal{P=Pavement(p.Position),OnRoad=true};if(!p.Angry||p.Friend!=null||p.Ride!=null)return goal;
            p.Angry=false;goal.Do=Act.Stare;goal.Facing=(p.Blames-goal.P).Angle;goal.Stay=4.6;return goal;
        }
        private static TrafficVector Lame(Person p,TrafficVector wish)
        {
            // Not even a car makes them jump as they would otherwise.
            double limp=p.Hurt.Limp,most=3.6-2.3*limp,v=wish.Length;if(v>most)wish=wish*(most/v);return wish*Wounds.Uneven(p.Stride,limp,p.Lame);
        }
    }
}
