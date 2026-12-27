using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Taxis: somebody at the kerb puts an arm up, one pulls in, they get in behind, and where they wanted to go they get out
    // and the taxi drives on without them. At the top of Namsan taxis wait in a row for those who come from the tower.
    public sealed partial class CityLife
    {
        // One ride, from the arm that goes up to the door that falls shut.
        public sealed class Ride_
        {
            public enum Part { Comes, Boards, Rides, Alights }
            public Person Who;public Part Now;internal int To=-1;internal bool Top;internal double Since;internal int Missed;
        }
        public sealed partial class Car
        {
            public Ride_ Fare;
            // On the way up to wait there; and which place in the row it has, 0 in front.
            internal bool Up;internal int Rank=-1;
            internal bool Hired=>Fare!=null||Up||Rank>=0;
        }
        public sealed partial class Person{public Car Cab;}
        // The seat behind the one beside the driver, from that one.
        public const float RearSeat=-.98f;
        public int Hails{get;private set;}
        public int Fares{get;private set;}
        private TrafficRandom calls;
        private int loop=-1;
        private readonly Car[] rank=new Car[4];
        private double[] rankAt;
        private double rankOut;

        // Beside the rear door on the side of the kerb.
        public static TrafficVector Rear(Car car){var s=TownFleet.Seat(car.Model);return At(car,-CarBoarding.Beside.x-s.x,CarBoarding.Beside.z+s.z+RearSeat);}
        private void LayRank(TrafficRandom dice)
        {
            foreach(var l in World.Network.Lanes)if(l.Loops)loop=l.Id;if(loop<0)return;var round=World.Network.Lanes[loop];var places=SpatialCityPeak.Rank();rankAt=new double[rank.Length];
            for(int i=0;i<rank.Length;i++){rankAt[i]=round.Project(new TrafficVector(places[i].X,places[i].Z),out double lateral);rankOut+=lateral/rank.Length;}
            int start=round.Successors[0];for(int i=0;i<3;i++)
            {
                var v=World.AddCar(start,20+i*20,0,DriverPersonality.Random(dice));var car=new Car{Body=v,Kind=Kind.Taxi,Model=TownFleet.Taxi,Colour=dice.Index(8)};v.Length=TownFleet.Models[car.Model].Length;v.Width=TownFleet.Models[car.Model].Width;
                v.Driver.Stands(ToRank(i,true));car.Before=v.Position;car.HeadingBefore=v.Heading;car.Rank=i;rank[i]=car;Cars.Add(car);Suit(car);
            }
        }
        // Into that place: from the lane, or from the place behind it.
        private TrafficErrand ToRank(int i,bool near)
        {
            var l=World.Network.Lanes[loop];double s=rankAt[i],begin=near?s-3:s-17,end=s+17;var into=new List<TrafficVector>(Over(l,begin,s-1,near?rankOut:0,rankOut));into.Add(l.PointAt(s)+l.DirectionAt(s).Left*rankOut);
            var from=new List<TrafficVector>{into[into.Count-1]};from.AddRange(Over(l,s+.8,end,rankOut,0));return new TrafficErrand{Lane=loop,LeaveAt=begin,BackAt=end,Stay=1e9,Limit=3.2,In=into.ToArray(),Out=from.ToArray(),Purpose="Rank",Asked=true};
        }
        private static bool Stands(Car car)=>car.Body.Driver?.Errand!=null&&car.Body.Driver.Errand.Now==TrafficErrand.Phase.Stay&&car.Body.Speed<.05;
        private bool Vacant(Car car)=>car.Kind==Kind.Taxi&&!car.Owned&&!car.Loose&&!car.Hired&&car.Out==null&&!car.Crumpled&&car.Body.Driver!=null;

        private void Taxis()
        {
            if(!Now(10)||calls==null)return;int busy=0,waits=0,up=0;foreach(var car in Cars)
            {
                if(car.Kind!=Kind.Taxi||car.Owned)continue;if(car.Loose){car.Up=false;if(car.Rank>=0){rank[car.Rank]=null;car.Rank=-1;}}
                if(car.Fare!=null){busy++;if(car.Fare.Now==Ride_.Part.Comes)waits++;if(car.Fare.Top)up++;}else if(car.Up)up++;if(!car.Loose)Drives(car);
            }
            int full=0;foreach(var car in rank)if(car!=null)full++;
            if(loop>=0)Row();
            int most=SpatialCity.Seoul?18:7;if(busy>=most||waits>=5)return;
            for(int first=calls.Index(Math.Max(1,Cars.Count)),k=0;k<Cars.Count;k++)
            {
                var car=Cars[(first+k)%Cars.Count];if(!Vacant(car)||!car.Body.Driver.Free||car.Body.Speed<2.5)continue;
                // Too few wait at the tower: up there without anybody.
                if(loop>=0&&full+up<2){car.Up=true;car.Body.Driver.Head(World.Network.Lanes[loop].Successors[0]);return;}
                if(Hailed(car,full+up))return;
            }
        }
        // Somebody near a free place at the kerb ahead who would rather ride.
        private bool Hailed(Car car,int above)
        {
            if(!spotsOf.TryGetValue(car.Body.Lane,out var list))return false;var lane=World.Network.Lanes[car.Body.Lane];
            for(int i=0;i+2<list.Count;i++)
            {
                if(!Fits(car,lane,list,i)||calls.Next()<.35)continue;var spot=list[i+1];var way=lane.DirectionAt(spot.S);var stop=lane.PointAt(spot.S)+way.Left*(spot.Lateral+.2);var s=TownFleet.Seat(car.Model);
                var door=stop+way*(CarBoarding.Beside.z+s.z+RearSeat)-way.Left*(-CarBoarding.Beside.x-s.x);var wait=Pavement(door);
                if((wait-door).Length>3||!Stands(wait))continue;var block=SpatialCity.BlockAt(wait.X,wait.Z);if(block==null)continue;
                Person who=null;double best=26;crowd.Query(wait,26,close);foreach(int id in close){var p=People[id];double d=(p.Position-wait).Length;if(d<best&&d>2&&p.Block==block.Id&&Hails_(p)&&OnFoot_(p.Position,wait)){best=d;who=p;}}
                if(who==null)continue;int to=-1;bool top=false;
                if(loop>=0&&above<rank.Length&&Guests<Wanted&&calls.Next()<.4){top=true;to=World.Network.Lanes[loop].Successors[0];}else to=Somewhere(wait,220,900);if(to<0)return false;
                var e=ToSpot(lane,list,i,double.PositiveInfinity);e.Asked=true;if(!car.Body.Driver.Send(e))continue;list[i].By=list[i+1].By=list[i+2].By=car;
                car.Fare=new Ride_{Who=who,To=to,Top=top,Since=World.Time};who.Cab=car;who.Path.Clear();who.Path.Add(new Goal{P=wait,Do=Act.Hail,Facing=(stop-way*9-wait).Angle,Stay=1e9});Hails++;return true;
            }
            return false;
        }
        private static bool Hails_(Person p)=>p.Cab==null&&!p.Tours&&!p.Even&&!p.Within&&p.Doing==Doing.Walk&&p.Act==Act.None&&p.Friend==null&&p.With==null&&p.Mate==null&&p.Bike==null&&!p.Runner&&p.Hurt==null&&p.Haunt==null&&p.Ride==null&&p.Aim==Aim.None&&p.Load==Load.None&&p.Path.Count==1&&p.Path[0].Plain;
        // Along the pavement without a street between.
        private static bool OnFoot_(TrafficVector a,TrafficVector b){for(int i=0;i<=8;i++){var p=TrafficVector.Lerp(a,b,i/8.0);if(SpatialCity.Curb(p.X,p.Z,out _,out _)>-.3)return false;}return true;}
        // A lane that far away with room to stand beside it.
        private int Somewhere(TrafficVector from,double least,double most)
        {
            if(spots.Count==0)return -1;
            for(int tries=0;tries<60;tries++){var s=spots[calls.Index(spots.Count)];var l=World.Network.Lanes[s.Lane];double d=(l.PointAt(s.S)-from).Length;if(d<least||d>most||!spotsOf.TryGetValue(s.Lane,out var list)||list.Count<4)continue;for(int i=0;i+2<list.Count;i++)if(!list[i].Owned&&!list[i+1].Owned&&!list[i+2].Owned&&list[i+2].S-list[i].S<=13.5&&list[i].S>24)return s.Lane;}
            return -1;
        }
        // With somebody in it: to where they want to go, and in at the kerb there.
        private void Drives(Car car)
        {
            var f=car.Fare;var driver=car.Body.Driver;if(driver==null)return;
            if(f!=null&&f.Now==Ride_.Part.Comes&&driver.Errand==null){Release(car);return;}
            bool top=f!=null?f.Top&&f.Now==Ride_.Part.Rides:car.Up;if(f!=null&&f.Now!=Ride_.Part.Rides)return;
            if(f!=null&&Stands(car)&&World.Time>f.Since+1&&driver.Errand.Until>World.Time+60)
            {f.Now=Ride_.Part.Alights;f.Who.Leaving=true;f.Who.Boarding=f.Who.BoardingBefore=0;f.Since=World.Time;return;}
            if(car.Rank>=0||driver.Errand!=null)return;
            if(top)
            {
                if(car.Body.Lane!=loop){if(driver.FixedDestination!=World.Network.Lanes[loop].Successors[0])driver.Head(World.Network.Lanes[loop].Successors[0]);return;}
                int at=rank.Length;while(at>0&&rank[at-1]==null)at--;if(at>=rank.Length||!driver.Free){return;}
                if(driver.Send(ToRank(at,false))){rank[at]=car;car.Rank=at;car.Up=false;}return;
            }
            if(f==null)return;
            var lane=World.Network.Lanes[car.Body.Lane];bool there=car.Body.Lane==f.To||f.Missed>1&&(lane.PointAt(lane.Length*.5)-World.Network.Lanes[f.To].PointAt(20)).Length<260;
            if(there&&driver.Free&&spotsOf.TryGetValue(lane.Id,out var list))for(int i=0;i+2<list.Count;i++)
            {
                if(!Fits(car,lane,list,i))continue;var e=ToSpot(lane,list,i,double.PositiveInfinity);e.Asked=true;if(!driver.Send(e))continue;list[i].By=list[i+1].By=list[i+2].By=car;return;
            }
            if(car.Body.Lane==f.To)f.Missed|=1<<8;else{if(f.Missed>=1<<8){f.Missed=(f.Missed&255)+1;int next=Somewhere(car.Body.Position,60,420);if(next>=0)f.To=next;driver.Head(f.To);}else if(driver.FixedDestination!=f.To)driver.Head(f.To);}
        }
        // Those behind move up as soon as the first has gone.
        private void Row()
        {
            for(int i=0;i<rank.Length;i++)
            {
                var car=rank[i];if(car==null)continue;var e=car.Body.Driver?.Errand;if(e==null||e.Now==TrafficErrand.Phase.Out){car.Rank=-1;rank[i]=null;continue;}
                if(i==0||rank[i-1]!=null||!Stands(car)||car.Fare!=null)continue;var to=ToRank(i-1,true);var line=new List<TrafficVector>{car.Body.Position};line.AddRange(Over(World.Network.Lanes[loop],rankAt[i]+1,rankAt[i-1]-1,rankOut,rankOut));line.Add(to.In[to.In.Length-1]);
                e.Out=to.Out;e.BackAt=to.BackAt;car.Body.Driver.MovesUp(line.ToArray());car.Rank=i-1;rank[i-1]=car;rank[i]=null;
            }
        }
        // The first in the row, when it is free.
        private Car Front(){var car=loop>=0?rank[0]:null;return car!=null&&car.Fare==null&&Stands(car)?car:null;}
        private void Take(Person p,Car car,int to){car.Fare=new Ride_{Who=p,To=to,Since=World.Time};p.Cab=car;}
        // Nothing comes of it: both go their own ways.
        private void Release(Car car)
        {
            var f=car.Fare;if(f==null)return;var p=f.Who;car.Fare=null;var e=car.Body.Driver?.Errand;if(car.Rank<0&&e!=null)e.Until=World.Time+1;car.Body.Driver?.Head(-1);p.Cab=null;
            if(p.Doing==Doing.Aboard)SetDown(p,car);else if(p.Tours){p.Path.Clear();p.Spot=null;}else{if(p.Act==Act.Hail)End(p);p.Path.Clear();}
        }
        // On their feet beside the car, and on along the street, or up to the tower.
        private void SetDown(Person p,Car car)
        {
            p.Boarding=p.BoardingBefore=-1;p.Leaving=false;p.Doing=Doing.Walk;p.Position=p.Before=Rear(car);p.Heading=p.HeadingBefore=car.Body.Heading;p.Velocity=default;p.Path.Clear();p.Act=Act.None;p.On=null;p.Arrived=-1;p.Stood=null;p.Came=null;p.From=-1;
            if(SpatialCityHill.Here&&(p.Position-Peak).Length<120){Joins(p);return;}
            var on=Pavement(p.Position);var b=SpatialCity.BlockAt(on.X,on.Z);if(b==null){Set(p);return;}
            p.Block=b.Id;double best=double.MaxValue;for(int c=0;c<4;c++){double d=(CornerPoint(b.Id,c,p.Side)-on).Length;if(d<best){best=d;p.Corner=c;}}p.Way=1;p.NextAim=World.Time+calls.Range(4,30);
            var f=TrafficVector.FromAngle(car.Body.Heading);p.Path.Add(new Goal{P=on-f.Left*.5,OnRoad=SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>-.3});p.Path.Add(new Goal{P=CornerPoint(b.Id,p.Corner,p.Side)});if(p.Home!=null)Moves(p);
        }
        // One step of somebody with a taxi. False while they still walk like everybody.
        private bool Cabs(Person p)
        {
            var car=p.Cab;var f=car.Fare;if(f==null||f.Who!=p){p.Cab=null;return false;}var e=car.Body.Driver?.Errand;
            if(f.Now==Ride_.Part.Comes)
            {
                if(car.Loose||e==null||e.Now==TrafficErrand.Phase.Out||p.Doing==Doing.Down||p.Doing==Doing.Rise||World.Time>f.Since+120){Release(car);return false;}
                if(!Stands(car))return false;var door=Rear(car);var to=door-p.Position;double d=to.Length;if(p.Tours?p.Spot==null||p.Zone!=0||p.Path.Count>1||d>2.6:d>3.4)return false;
                if(p.Act!=Act.None)End(p);p.Path.Clear();p.Doing=Doing.Walk;p.Since+=Dt;Register(p,false);
                if(d>.3){Walkers(p,to*(1.15/d));return true;}
                p.Velocity=default;p.Position+=d>Dt*.9?to*(Dt*.9/d):to;Turn(p,car.Body.Heading);if(d>.02||Math.Abs(Math.IEEERemainder(p.Heading-car.Body.Heading,2*Math.PI))>.03)return true;
                Leaves(p);p.Doing=Doing.Aboard;p.Leaving=false;p.Boarding=p.BoardingBefore=CarBoarding.End;p.Position=p.Before=Away(120);p.On=null;f.Now=Ride_.Part.Boards;return true;
            }
            p.Position=p.Before=Away(120);if(car.Loose)
            {
                // After a crash they get out as soon as it stands.
                if(car.Rest>3||f.Now!=Ride_.Part.Rides)Release(car);return true;
            }
            if(f.Now==Ride_.Part.Boards)
            {
                p.Boarding-=Dt*CarBoarding.Pace(p.Boarding);if(p.Boarding>0)return true;p.Boarding=p.BoardingBefore=0;f.Now=Ride_.Part.Rides;f.Since=World.Time;if(e!=null)e.Until=World.Time+calls.Range(1.4,3);car.Body.Driver?.Head(f.To);
            }
            else if(f.Now==Ride_.Part.Alights)
            {
                p.Boarding+=Dt*CarBoarding.Pace(p.Boarding);if(p.Boarding<CarBoarding.End)return true;car.Fare=null;p.Cab=null;SetDown(p,car);Fares++;if(car.Rank<0){if(e!=null)e.Until=World.Time+calls.Range(1.5,4);car.Body.Driver?.Head(-1);}
            }
            return true;
        }
        // For checks and pictures: what goes on with that taxi.
        public bool Waits(Car car)=>car.Rank>=0&&Stands(car);
        // The arm is up while the taxi is still on its way and not too far.
        public bool Waves(Person p)=>p.Act==Act.Hail&&p.Cab!=null&&!Stands(p.Cab)&&(p.Cab.Body.Position-p.Position).Length<60;
    }
}
