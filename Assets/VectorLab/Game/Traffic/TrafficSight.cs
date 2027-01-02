using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // Free view between two eyes or things. The map knows what stands in between.
    // self and other never hide each other.
    public interface ITrafficSight
    {
        bool Clear(TrafficVector from,double fromHeight,TrafficVector to,double toHeight,TrafficVehicle self,TrafficVehicle other);
    }

    // What one driver knows of those who follow no plan: people and the player. Whoever is
    // hidden is not known; whoever has just come into view is noticed a little later; whoever
    // went out of view is remembered where they were last seen.
    public sealed class DriverSight
    {
        // Guesses, not measured: how long a last sight counts, and how long it is carried on.
        public const double Remember=4,CarryOn=1,LookEvery=.1,PersonHeight=1.5,CarHeight=1.1;
        public sealed class Sighting
        {
            public TrafficVehicle Target;
            public readonly TrafficVehicle Known=new TrafficVehicle();
            public double First,Last,Next;
            public bool Visible,Noticed;
            public TrafficVector Left;
        }
        private readonly TrafficWorld world;
        private readonly TrafficVehicle car;
        private readonly double notice;
        private readonly List<Sighting> all=new List<Sighting>();
        public DriverSight(TrafficWorld world,TrafficVehicle car,double notice){this.world=world;this.car=car;this.notice=notice;}
        public TrafficVector Eye=>car.Position+car.Forward*.3+car.Forward.Left*.35;
        public Sighting Of(TrafficVehicle other){foreach(var s in all)if(s.Target==other)return s;return null;}
        public void Tidy(){for(int i=all.Count-1;i>=0;i--)if(world.Time-all[i].Last>Remember&&world.Time-all[i].Next>1)all.RemoveAt(i);}

        // The other as the driver knows it, null when they know nothing of it.
        public TrafficVehicle Know(TrafficVehicle other)
        {
            var sight=world.Sight;if(sight==null)return other;
            var d=other.Position-car.Position;
            // Mirrors and ears tell what comes along behind.
            if(TrafficVector.Dot(d,car.Forward)<-1&&!other.Walker)return other;
            double now=world.Time;var s=Of(other);
            if(s==null){s=new Sighting{Target=other,Last=double.NegativeInfinity};all.Add(s);}
            // Another person has taken the place of the one who was seen.
            else if(s.Noticed&&s.Visible&&(other.Position-s.Known.Position).Length>4){s.Noticed=s.Visible=false;s.Last=double.NegativeInfinity;s.Next=0;}
            if(now>=s.Next)
            {
                s.Next=now+LookEvery;double high=other.Walker?PersonHeight:CarHeight;
                bool seen=sight.Clear(Eye,car.Eye,other.Position,high,car,other)||!other.Walker&&sight.Clear(Eye,car.Eye,other.Position+other.Forward*(other.Length*.5),.8,car,other);
                if(seen&&!s.Visible&&now-s.Last>1.5){s.First=now;s.Noticed=false;}
                s.Visible=seen;
            }
            if(s.Visible)
            {
                s.Last=now;if(!s.Noticed&&now-s.First<notice)return null;
                s.Noticed=true;Copy(other,s.Known);s.Left=other.Position;return s.Known;
            }
            double ago=now-s.Last;if(!s.Noticed||ago>Remember){s.Noticed=false;return null;}
            s.Known.Position=s.Left+s.Known.Velocity*Math.Min(ago,CarryOn);
            // The place is in plain view and empty: they went elsewhere.
            if(ago>=CarryOn&&s.Next==now+LookEvery&&sight.Clear(Eye,car.Eye,s.Known.Position,PersonHeight,car,other)){s.Noticed=false;return null;}
            return s.Known;
        }
        private static void Copy(TrafficVehicle a,TrafficVehicle b)
        {
            b.Id=a.Id;b.External=true;b.Walker=a.Walker;b.Waiting=a.Waiting;b.Length=a.Length;b.Width=a.Width;b.Position=a.Position;
            b.Heading=a.Heading;b.Speed=a.Speed;b.Acceleration=a.Acceleration;b.YawRate=a.YawRate;b.Lane=a.Lane;b.LaneDistance=a.LaneDistance;
            b.Backs=a.Backs;b.Works=a.Works;b.Room=a.Room;b.Drags=a.Drags;b.StoppedTime=a.StoppedTime;
        }
    }

    public enum StreetChoice
    {
        // Drivers.
        SlowForHidden,Yield,PassFirst,Brake,GoOn,
        // People.
        Look,StepOut,StartInGap,StartCarYields,StartNothingComes,WaitForCar,HoldOnRoad,Hurry
    }
    // Why somebody did something: what they saw, whether something was hidden,
    // how long until they would have met, and the choice.
    public struct StreetDecision
    {
        public double Time;
        public bool Driver;
        // Number of the driver's car or of the person; and of the car or walker they saw, -1 for nobody.
        public int Who,Seen,Crosswalk;
        public bool Hidden;
        // Seconds until they would meet, infinite when they would not; metres between them.
        public double Meeting,Distance;
        public StreetChoice Choice;
        public TrafficVector At;
    }
    // The last decisions of the whole town.
    public sealed class StreetRecord
    {
        private readonly StreetDecision[] ring=new StreetDecision[2048];
        public long Total{get;private set;}
        public readonly long[] Count=new long[Enum.GetValues(typeof(StreetChoice)).Length];
        public long Oldest=>Math.Max(0,Total-ring.Length);
        public StreetDecision this[long i]=>ring[i%ring.Length];
        public void Add(in StreetDecision d){ring[Total++%ring.Length]=d;Count[(int)d.Choice]++;}
        public const string Header="time_s,who,number,choice,seen,hidden,meeting_s,distance_m,crosswalk,x,z";
        public static string Line(in StreetDecision d)=>FormattableString.Invariant(
            $"{d.Time:F3},{(d.Driver?"driver":"person")},{d.Who},{d.Choice},{d.Seen},{(d.Hidden?1:0)},{(double.IsInfinity(d.Meeting)?"":d.Meeting.ToString("F2",System.Globalization.CultureInfo.InvariantCulture))},{d.Distance:F1},{d.Crosswalk},{d.At.X:F1},{d.At.Z:F1}");
    }
}
