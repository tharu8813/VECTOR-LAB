using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The drivers of the traffic are people: they park, get out, see to something and walk back to their own car.
    public sealed partial class CityLife
    {
        // So many can be out of their cars at once.
        public static int MostOut=>SpatialCity.Seoul?80:32;
        public sealed partial class Car
        {
            // Who sits at the wheel, as a look, and that person while they are out of the seat.
            public int Who;
            public Person Out;
            // Somebody beside them.
            public bool Company=>!Alone&&Who%5<2&&Kind!=Kind.Van&&Kind!=Kind.Taxi&&Kind!=Kind.Bus;
            // Nobody leaves a taxi alone in the street: its driver waits in it.
            public bool Manned=>!Left&&(!Owned||Kind==Kind.Taxi&&!Crumpled);
            public bool Empty=>!Manned||Out!=null&&Out.Boarding<0;
        }
        public sealed partial class Person
        {
            // The car they came in.
            public Car Ride;
            // Seconds into the way out of the car, 0 at the wheel, CarBoarding.End beside it; less than 0 when not at it.
            public double Boarding=-1,BoardingBefore=-1;
            public bool Leaving,Returning;
            // Neither tall nor short: as they were made, so that they fit behind the wheel.
            public bool Even;
            internal TrafficVector Left;
            internal double Lost,Roams=130;
            // Just out of the car, still at its door.
            internal bool AtDoor;
        }
        private TrafficRandom trips;
        public int Trips{get;private set;}
        public int Returns{get;private set;}
        private void LayDrivers(int seed)
        {
            trips=new TrafficRandom(seed+500);for(int i=0;i<Cars.Count;i++)Cars[i].Who=i*37+11;
            for(int i=0;i<MostOut;i++){var p=new Person{Side=trips.Next(),Pace=trips.Range(1.2,1.6),Look=i,Stride=trips.Next(),Margin=1.5,Doing=Doing.Aboard,Even=true};Aboard(p,i);People.Add(p);}
        }
        private void Aboard(Person p,int number){Quit(p);p.Hired=false;p.Roams=130;p.Doing=Doing.Aboard;p.Ride=null;p.Boarding=p.BoardingBefore=-1;p.Quits=p.AtDoor=false;p.Leaving=p.Returning=p.Carries=p.Buys=p.Fetches=false;p.Velocity=default;p.Path.Clear();p.Act=Act.None;p.Seat=p.SeatBefore=0;p.Lying=0;p.Position=p.Before=Away(80+number);p.On=null;}
        private void Aboard(Person p){if(p.Slot>=0)Register(p,false);Leave(p);if(p.Ride!=null)p.Ride.Out=null;Aboard(p,People.IndexOf(p)%40);}

        // A place in the frame of the car, x to the right and z ahead.
        public static TrafficVector At(Car car,double x,double z){var f=TrafficVector.FromAngle(car.Body.Heading);return car.Body.Position+f*z-f.Left*x;}
        // Where the driver stands beside the open door.
        public static TrafficVector Door(Car car){var s=TownFleet.Seat(car.Model);return At(car,CarBoarding.Beside.x+s.x,CarBoarding.Beside.z+s.z);}

        private void Drivers()
        {
            foreach(var car in Cars)
            {
                if(car.Out!=null||car.Loose||car.Body.Driver==null||car.Bus!=null||car.Unit!=null||car.Called)continue;var e=car.Body.Driver.Errand;
                if(e==null||e.Now!=TrafficErrand.Phase.Stay||e.Asked||World.Time<e.Until-e.Stay+1.2)continue;
                if(!Clear(car,9))continue;e.Asked=true;if(trips.Next()<(Equals(e.Purpose,"Kerb")?.15:0)||car.Crumpled)continue;
                Person p=null;foreach(var q in People)if(Spare(q)){p=q;break;}
                if(p==null)continue;
                p.Look=car.Who;p.Ride=car;car.Out=p;p.Left=car.Body.Position;p.Leaving=true;p.Returning=false;p.Boarding=p.BoardingBefore=0;p.Lost=0;p.Path.Clear();e.Until=double.PositiveInfinity;
                if(MayLeave(car,e)&&trips.Next()<.5&&WalksOff(p,e))continue;
                if(!Errands(p,e)){Aboard(p);e.Until=World.Time+e.Stay;continue;}
                Trips++;
            }
        }
        // Nobody opens the door into the traffic. So many seconds are needed: to get out and round the end of the car
        // it takes longer than from there to the door.
        private bool Clear(Car car,double seconds=5)
        {
            var f=TrafficVector.FromAngle(car.Body.Heading);
            bool Comes(TrafficVehicle o){var to=o.Position-car.Body.Position;double ahead=TrafficVector.Dot(to,f),left=TrafficVector.Dot(to,f.Left);return o!=car.Body&&o.Speed>1&&left>0&&left<4.6&&ahead<3&&ahead>-6-Math.Max(o.Speed,seconds>5?7:0)*seconds&&TrafficVector.Dot(o.Forward,f)>.3;}
            if(Comes(Player))return false;foreach(var o in Cars)if(!o.Parked&&Comes(o.Body))return false;return true;
        }
        // Round the end of the car to its other side. Further back when somebody stands close behind.
        private void Round(Person p,Car car,double x,bool back)
        {
            double end=-car.Body.Length*.5-.95,wide=car.Body.Width*.5+.52;
            var list=new List<Goal>{new Goal{P=At(car,-wide,end+.3),OnRoad=true},new Goal{P=At(car,0,end),OnRoad=true},new Goal{P=At(car,x,end+.2),OnRoad=true}};
            if(back)list.Reverse();p.Path.AddRange(list);if(back)p.Path.Add(new Goal{P=Door(car),OnRoad=true,Board=true});
        }
        // What this driver came for. False when there is nothing here.
        private bool Errands(Person p,TrafficErrand e)
        {
            var car=p.Ride;double wide=car.Body.Width*.5;
            if(Equals(e.Purpose,"Fuel"))
            {
                // The pump is on the right: at the filler, until the tank is full, then to pay and back.
                Round(p,car,wide+.55,false);var facing=TrafficVector.FromAngle(car.Body.Heading).Left.Angle;
                // While it runs some see to the oil and the water; nobody waits longer for the pump because of that.
                bool looks=Opens(car)&&trips.Next()<.45&&FreeAhead(car);
                p.Path.Add(new Goal{P=At(car,wide+.5,-car.Body.Length*.5+1.0),OnRoad=true,Do=Act.Window,Facing=facing,Stay=looks?trips.Range(5,9):trips.Range(16,32)});
                if(looks){UnderBonnet(p,car,false);p.Path.Add(new Goal{P=Door(car),OnRoad=true,Board=true});}else Round(p,car,wide+.55,true);return true;
            }
            // From an open car park ahead out of the row and through the gap in the hedge to the street.
            bool yard=Equals(e.Purpose,"Park");int lot=yard?SpatialCityParking.Of(car.Body.Position.X,car.Body.Position.Z):-1;if(yard&&lot<0)return false;
            var gate=default(TrafficVector);var aisle=default(TrafficVector);if(yard){var s=SpatialCityParking.Sites[lot];gate=new TrafficVector(s.X1+1.2,s.Middle);aisle=new TrafficVector(s.X1-3.6,s.Middle);}
            var beside=At(car,-wide-.45,car.Body.Length*.5+.9);
            var kerb=yard?gate:Pavement(At(car,wide+1.8,-car.Body.Length*.5));var b=SpatialCity.BlockAt(kerb.X,kerb.Z);if(b==null)return false;
            // The side of the block they stand at.
            double best=double.MaxValue;TrafficVector a0=default,way=default;double length=0;int along=0;
            for(int c=0;c<4;c++)
            {
                var a=CornerPoint(b.Id,c,p.Side);var to=CornerPoint(b.Id,(c+1)%4,p.Side)-a;double l=to.Length;if(l<8)continue;var w=to*(1/l);double s=TrafficVector.Dot(kerb-a,w),off=Math.Abs(TrafficVector.Cross(w,kerb-a));
                if(s<1||s>l-1||off>=best)continue;best=off;a0=a;way=w;length=l;along=c;
            }
            if(best>9)return false;double here=TrafficVector.Dot(kerb-a0,way);
            if(days!=null&&trips.Next()<(yard?.75:.6)&&Afar(p,car,yard,b.Id,along,a0+way*here,kerb,beside,aisle))return true;
            SpatialCityPlaces.Place pick=null;int seen=0;
            if(placesOf.TryGetValue(b.Id,out var list))foreach(var q in list)
            {
                var r=new TrafficVector(q.At.x,q.At.z)-a0;double s=TrafficVector.Dot(r,way);if(s<1||s>length-1||Math.Abs(TrafficVector.Cross(way,r))>5||Math.Abs(s-here)>70||occupied.Contains(q.Id))continue;
                if(q.Kind==SpatialCityPlaces.Kind.Bench)continue;int weight=q.Kind==SpatialCityPlaces.Kind.Shop?4:1;seen+=weight;if(trips.Next()*seen<weight)pick=q;
            }
            if(pick==null)return false;
            if(yard){p.Path.Add(new Goal{P=beside,OnRoad=true});p.Path.Add(new Goal{P=aisle,OnRoad=true});}else
            {
                if(Opens(car)&&trips.Next()<.12&&FreeAhead(car))UnderBonnet(p,car,true);int first=p.Path.Count;Round(p,car,wide+.95,false);
                // Something from the boot goes along with them.
                if(Opens(car)&&trips.Next()<.22){p.Fetches=true;car.Load=true;p.Path.Insert(first+1,AtBoot(car,trips.Range(5,8)));}
            }
            var from=a0+way*here;p.Path.Add(new Goal{P=kerb,OnRoad=true});p.Path.Add(new Goal{P=from});
            var at=new TrafficVector(pick.At.x,pick.At.z);var line=a0+way*TrafficVector.Dot(at-a0,way);p.Path.Add(new Goal{P=line});
            bool shop=pick.Kind==SpatialCityPlaces.Kind.Shop;double stay=shop?trips.Range(14,45):trips.Range(7,13);
            p.Path.Add(new Goal{P=at,Do=shop?Act.None:Act.Drink,Place=pick,Stay=stay});
            if(shop){var into=new TrafficVector(pick.In.x,pick.In.z);p.Path.Add(new Goal{P=into});p.Path.Add(new Goal{P=OffDoor(pick),Do=Act.Shop,Place=pick,Stay=stay});p.Path.Add(new Goal{P=into});p.Path.Add(new Goal{P=at});}
            p.Path.Add(new Goal{P=line});p.Path.Add(new Goal{P=from});p.Path.Add(new Goal{P=kerb});if(yard){p.Path.Add(new Goal{P=aisle,OnRoad=true});p.Path.Add(new Goal{P=beside,OnRoad=true});p.Path.Add(new Goal{P=Door(car),OnRoad=true,Board=true});}else
            {
                int first=p.Path.Count;Round(p,car,wide+.95,true);
                // What they bought goes into the boot.
                if(shop&&Opens(car)&&trips.Next()<.6){p.Buys=true;p.Path.Insert(first+1,AtBoot(car,trips.Range(5.5,9)));}
            }
            occupied.Add(pick.Id);p.Taken=pick.Id;return true;
        }
        // Further off, over the streets: to eat, to the doctor, to the train and the like, and the same way back to the car.
        private bool Afar(Person p,Car car,bool yard,int block,int side,TrafficVector from,TrafficVector kerb,TrafficVector beside,TrafficVector aisle)
        {
            var aim=Wish(p);if(aim==Aim.Pub||aim==Aim.Bench||aim==Aim.Meet||aim==Aim.None)aim=Aim.Meal;var home=Lay(from,block,side);
            var h=Pick(aim,from,230,q=>{if(q.Block==block&&q.Side==side)return 0;return Math.Min(home.Far[q.Block*4+q.Side],home.Far[q.Block*4+(q.Side+1)%4]);});if(h==null||!Reserve(p,h))return false;
            double wide=car.Body.Width*.5;p.Path.Clear();if(yard){p.Path.Add(new Goal{P=beside,OnRoad=true});p.Path.Add(new Goal{P=aisle,OnRoad=true});}else Round(p,car,wide+.95,false);
            p.Path.Add(new Goal{P=kerb,OnRoad=true});p.Path.Add(new Goal{P=from});if(!Toward(p,p.Path,block,side,from,WayTo(h))){p.Path.Clear();Free(p);return false;}
            Visit(p,h);var line=Line(h.Block,h.Side,h.Door,p.Side);p.Path.Add(new Goal{P=line});if(!Toward(p,p.Path,h.Block,h.Side,line,home)){p.Path.Clear();Free(p);return false;}
            p.Path.Add(new Goal{P=from});p.Path.Add(new Goal{P=kerb});if(yard){p.Path.Add(new Goal{P=aisle,OnRoad=true});p.Path.Add(new Goal{P=beside,OnRoad=true});p.Path.Add(new Goal{P=Door(car),OnRoad=true,Board=true});}
            else{int first=p.Path.Count;Round(p,car,wide+.95,true);if((aim==Aim.Groceries||aim==Aim.Shopping)&&Opens(car)&&trips.Next()<.7)p.Path.Insert(first+1,AtBoot(car,trips.Range(5.5,9)));}
            p.Aim=aim;p.Roams=420;Far++;return true;
        }
        // How often a driver walked further than to the next shop.
        public int Far{get;private set;}
        // One step in or out of the car, or on the last steps to its door. True while it keeps them.
        private bool Rides(Person p)
        {
            if(p.Doing!=Doing.Aboard&&p.Ride==null)return false;var car=p.Ride;if(car==null)return true;
            var e=car.Body.Driver?.Errand;
            if(p.Doing==Doing.Aboard)
            {
                // Struck while the door is open: they stay in, or are out already.
                if(car.Loose&&p.Boarding<1.2){Aboard(p);return true;}
                p.Boarding+=(p.Leaving?1:-1)*Dt*CarBoarding.Pace(p.Boarding);
                if(p.Leaving&&p.Boarding>=CarBoarding.End)
                {
                    p.Boarding=p.BoardingBefore=-1;p.Leaving=false;p.AtDoor=true;p.Doing=Doing.Cross;p.Position=p.Before=Door(car);p.Heading=p.HeadingBefore=car.Body.Heading;p.Velocity=default;Register(p,true);return true;
                }
                if(!p.Leaving&&p.Boarding<=0){Returns++;Takes_(p,car);Aboard(p);if(e!=null)e.Until=World.Time+trips.Range(2.6,5);}
                return true;
            }
            // The car was pushed away, or taken away: to where it is now, or on along the street without it.
            if(!p.Within&&p.Act!=Act.Away&&(car.Body.Position-p.Left).Length>.8&&car.Body.Speed<.1&&p.Doing!=Doing.Down&&p.Doing!=Doing.Rise)
            {
                p.Left=car.Body.Position;if(p.Act!=Act.None)End(p);Free(p);p.Path.Clear();p.Path.Add(new Goal{P=At(car,-car.Body.Width*.5-.95,-car.Body.Length*.5-.6),OnRoad=true});p.Path.Add(new Goal{P=Door(car),OnRoad=true,Board=true});
            }
            if(p.Quits&&p.Path.Count==0&&p.Act==Act.None){Gone(p);return true;}
            p.Lost=car.Loose||(p.Position-car.Body.Position).Length>p.Roams||p.Path.Count==0&&p.Act==Act.None?p.Lost+Dt:Math.Max(0,p.Lost-Dt*.1);
            if((p.Lost>45||p.Path.Count==0)&&(p.Position-Player.Position).Length>180){Takes_(p,car);Aboard(p);if(e!=null)e.Until=World.Time+3;return true;}
            if(p.Path.Count==0){p.Path.Add(new Goal{P=Door(car),OnRoad=true,Board=true});}
            // Out of the car: a look back along the road before they walk past its side.
            if(p.AtDoor){if(p.Doing==Doing.Cross&&!Clear(car)&&!Threat(p,out _)){p.Velocity=default;p.GazeWish=1.1;Register(p,true);return true;}p.AtDoor=false;}
            // From behind the car round to its door: only when nobody comes.
            if(p.Path.Count==3&&p.Path[2].Board&&p.Doing!=Doing.Down&&(p.Path[0].P-p.Position).Length<.7&&!Clear(car)){p.Velocity=default;return true;}
            var goal=p.Path[0];if(!goal.Board||p.Act!=Act.None||p.Doing==Doing.Down||p.Doing==Doing.Rise)return false;
            var left=goal.P-p.Position;double d=left.Length;if(d>.5||car.Body.Speed>.1)return false;
            // Into place beside the door, facing ahead.
            p.Doing=Doing.Cross;p.Velocity=default;p.Position+=d>Dt*.9?left*(Dt*.9/d):left;Turn(p,car.Body.Heading);Register(p,true);
            if(d<.02&&Math.Abs(Math.IEEERemainder(p.Heading-car.Body.Heading,2*Math.PI))<.03)
            {Register(p,false);p.Path.Clear();p.Doing=Doing.Aboard;p.Boarding=p.BoardingBefore=CarBoarding.End;p.Leaving=false;p.Position=p.Before=Away(80);}
            return true;
        }
    }
}
