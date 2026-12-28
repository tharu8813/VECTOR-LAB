using System;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Somebody lies in the street: nobody walks over them, whoever is out with them stays, and one of the strangers comes to see.
    public sealed partial class CityLife
    {
        public sealed partial class Person
        {
            // The stranger they look after, and until when.
            internal Person Aids;
            internal double AidsUntil;
            // Somebody has been asked to look after them, or has come along with them.
            internal bool Asked;
        }
        public int Cares{get;private set;}
        private static bool Lies(Person p)=>p.Doing==Doing.Down||p.Doing==Doing.Rise;
        // They lie face down, the feet where they stood. The part of them that is nearest to that place.
        private static TrafficVector Nearest(Person lies,TrafficVector to)
        {var way=TrafficVector.FromAngle(lies.Heading);return lies.Position+way*TrafficMath.Clamp(TrafficVector.Dot(to-lies.Position,way),0,1.6*Math.Min(1,lies.Lying));}
        // Round them in good time, on the side on which they pass anyway.
        private void Avoid(Person p,ref TrafficVector wish)
        {
            double pace=wish.Length;if(fallen==0||pace<.2)return;var way=wish*(1/pace);crowd.Query(p.Position,4.2,close);
            foreach(int id in close)
            {
                var q=People[id];if(q==p||q.Within||!Lies(q))continue;var at=Nearest(q,p.Position+way*1.2);var r=at-p.Position;double ahead=TrafficVector.Dot(r,way),side=TrafficVector.Dot(r,way.Left);
                if(ahead<-.3||ahead>3||Math.Abs(side)>.95)continue;
                // Towards the end that is nearer, feet or head.
                var body=TrafficVector.FromAngle(q.Heading);var middle=q.Position+body*.8-p.Position;double off=TrafficVector.Dot(middle,way.Left);
                wish+=way.Left*((off>=0?-1:1)*pace*(1.15-Math.Abs(side))*(1-Math.Max(0,ahead)/3.6));
            }
            double v=wish.Length;if(v>pace)wish*=pace/v;
        }
        private int fallen;
        // Once in a step: how many lie, and who goes to somebody who has just fallen.
        private void Helpers()
        {
            fallen=0;foreach(var p in People)
            {
                if(!Lies(p)){p.Asked=false;continue;}fallen++;if(p.Asked||p.Crew!=null||p.Led!=null||p.Within||p.Doing!=Doing.Down||p.Since<.6)continue;p.Asked=true;
                if(p.Ride==null&&(p.With!=null&&!p.With.Within&&!Lies(p.With)||p.Friend!=null&&!p.Friend.Within&&!Lies(p.Friend)))continue;
                Person best=null;double least=11;foreach(var q in People)
                {
                    double d=(q.Position-p.Position).Length;if(d>16||q==p||q.Within||q.Tours||q.Cab!=null||q.Doing!=Doing.Walk||q.Act!=Act.None)continue;q.Startle(p.Position,World.Time);
                    if(d<least&&q.Friend==null&&q.With==null&&q.Mate==null&&q.Ride==null&&q.Bike==null&&q.Hurt==null&&q.Aids==null&&q.Crew==null&&q.Led==null&&!q.Hired&&q.WaitsUntil<World.Time&&!Tipsy(q)&&!OnWay(q.Position)&&(q.Path.Count==0||!q.Path[0].OnRoad)&&SpatialCity.Curb(q.Position.X,q.Position.Z,out _,out _)<-.4){least=d;best=q;}
                }
                if(best!=null){best.Aids=p;best.AidsUntil=World.Time+16;}
            }
        }
        // Goes to the one who lies there and stays until they are up again. False when there is nobody to look after.
        private bool Attends(Person p)
        {
            var q=p.Aids;if(q!=null&&(World.Time>p.AidsUntil||!Lies(q)||(q.Position-p.Position).Length>18)){p.Aids=q=null;}
            if(q==null&&p.With!=null&&Lies(p.With))q=p.With;if(q==null&&p.Friend!=null&&Lies(p.Friend))q=p.Friend;
            if(q==null||p.Within||q.Within||p.Doing==Doing.Cross||p.Path.Count>0&&p.Path[0].OnRoad||Threat(p,out _)||(q.Position-p.Position).Length>18)return false;
            double edge=SpatialCity.Curb(p.Position.X,p.Position.Z,out double ox,out double oz);if(edge>-.2)return false;
            LookRound(p);var body=TrafficVector.FromAngle(q.Heading);var at=q.Position+body*1.1;var near=Nearest(q,p.Position)-p.Position;double gap=near.Length;var wish=default(TrafficVector);
            // As far as an arm reaches, but never onto the road.
            if(gap>1.0){wish=near*(1/gap)*Math.Min(1.7,(gap-.9)*2);var goal=new Goal{P=p.Position+near};Avoid(p,ref wish);Foresee(p,ref wish);Round(p,ref wish,goal,Math.Max(1.4,gap),false);var road=new TrafficVector(ox,oz);double onto=TrafficVector.Dot(wish,road),most=Math.Max(0,-(edge+.5)*2);if(onto>most)wish-=road*(onto-most);}
            else if(gap<.6&&gap>1e-3)wish=near*(-.5/gap);
            p.Doing=Doing.Walk;p.Rests=false;p.LeastAt=World.Time;Walkers(p,wish);Elbows(p);Firm(p,new Goal{P=at});if(p.Velocity.Length<.35)Turn(p,(at-p.Position).Angle);p.GazeWish=0;
            if(gap<1.6&&World.Time>p.SpeaksUntil){Cares++;p.SpeaksUntil=World.Time+3;}
            Register(p,OnWay(p.Position));return true;
        }
        // The player comes towards them, or stands in their way: seen like anybody else.
        private void Yield(Person p,TrafficVector way,double pace,ref double shy)
        {
            var r=footAt-p.Position;double ahead=TrafficVector.Dot(r,way);if(ahead<.1||r.SquareLength>30)return;var v=footPace-way*pace;double vv=v.SquareLength;if(vv<.04)return;
            double t=-TrafficVector.Dot(r,v)/vv;if(t<=0||t>2.8)return;double room=footPace.Length>2.5?1.25:.95;var miss=r+v*t;double d=miss.Length;if(d>=room)return;double side=TrafficVector.Dot(miss,way.Left);
            shy+=(Math.Abs(side)<.12?-1:side>0?-1:1)*(room-d)*(.6+1.8*(1-t/2.8));
        }
        private TrafficVector footPace;
        // On the way past a shop: into it, and on along the street after that.
        private bool Drops(Person p,Haunt h,TrafficVector before)
        {
            if(p.Aim!=Aim.None&&p.Aim!=Aim.Sight||p.Mate!=null||p.Hurt!=null||p.Load!=Load.None||!Reserve(p,h))return false;
            p.Aim=h.Aim;p.Path.Clear();p.Path.Add(new Goal{P=before});Visit(p,h);p.Path.Add(new Goal{P=Line(h.Block,h.Side,h.Door,p.Side),Home=true});Visits++;return true;
        }
        // A place in a shop beside the way in, so that nobody stands in the door.
        private TrafficVector OffDoor(SpatialCityPlaces.Place shop)
        {
            var into=new TrafficVector(shop.In.x,shop.In.z);var h=haunts.Find(x=>x.Shop==shop);if(h==null)return into;var house=HouseOf(h);float floor=house.Rooms[0].Corner.y;var way=new TrafficVector(shop.Way.x,shop.Way.z);
            foreach(double ahead in new[]{.2,.6,1.1})foreach(double side in new[]{1.1,-1.1,.85,-.85})
            {
                bool free=true;for(int k=1;k<=4&&free;k++){var at=into+(way*ahead+way.Left*side)*(k*.25);free=house.Free(at.X,at.Z,floor,.22f);}
                if(free)return into+way*ahead+way.Left*side;
            }
            return into;
        }
        // Out again: whoever waits for somebody does it beside the door.
        private static TrafficVector OutOf(Person p,Haunt h){var at=Line(h.Block,h.Side,h.Door,p.Side);return p.With==null||h.Aim==Aim.Metro?at:at+h.Along*1.6;}
        // The other one is still in the house: they wait beside its door.
        private void Waits(Person p,Person f)
        {
            var h=f.Haunt;var wish=default(TrafficVector);if(h!=null&&h.Aim!=Aim.Metro){var to=h.Door+h.Along*1.5-p.Position;double d=to.Length;if(d>.35&&d<6)wish=to*(Math.Min(1.1,d*1.5)/d);}
            LookRound(p);Walkers(p,wish);Elbows(p);Firm(p,new Goal{P=p.Position});if(p.Velocity.Length<.15)Turn(p,(f.Position-p.Position).Angle);p.Doing=Doing.Walk;Register(p,false);
        }
        private bool AtDoor(TrafficVector at,int block){if(placesOf.TryGetValue(block,out var list))foreach(var q in list)if(q.Kind==SpatialCityPlaces.Kind.Shop&&(new TrafficVector(q.At.x,q.At.z)-at).SquareLength<3.2)return true;return false;}
        // One after the other through a door: whoever is nearer to it goes first.
        private bool LetsPass(Person p,in Goal goal)
        {
            var h=p.Haunt;if(h==null||h.Aim==Aim.Metro||goal.Do!=Act.Enter&&goal.Into==0&&!goal.P.Equals(h.Door)&&!goal.P.Equals(h.In))return false;double own=(goal.P-p.Position).Length;if(own>1.6)return false;
            crowd.Query(p.Position,1.2,close);foreach(int id in close)
            {
                var q=People[id];if(q==p||q.Haunt!=h||q.Act!=Act.None||q.Path.Count==0||(q.Position-p.Position).Length>.85)continue;var to=q.Path[0];if((to.P-h.Door).SquareLength>9)continue;
                // Those who come out go before those who want to go in.
                bool same=q.Within==p.Within;double other=(goal.P-q.Position).Length;if(same?other<own-1e-6||Math.Abs(other-own)<=1e-6&&q.Look<p.Look:q.Within)return true;
            }
            return false;
        }
        // Between shelves and tables two still do not stand in one place.
        private void Elbowroom(Person p)
        {
            var house=p.Haunt?.House;if(house==null||p.Act==Act.Table||p.Seat>0)return;crowd.Query(p.Position,.6,close);var push=default(TrafficVector);
            foreach(int id in close){var q=People[id];if(q==p||!q.Within||q.Seat>0||q.Act==Act.Away||Math.Abs(q.Depth-p.Depth)>1)continue;var gap=p.Position-q.Position;double d=gap.Length;if(d<.46)push+=d>1e-3?gap*((.46-d)/d):TrafficVector.FromAngle(p.Look);}
            double v=push.Length;if(v<1e-4)return;push*=Math.Min(1,.8*Dt/v);float floor=house.Rooms[0].Corner.y;
            // Along the shelf when there is no room straight away from the other one.
            foreach(var to in new[]{push,push.Left,push.Left*-1})if(house.Free((p.Position+to).X,(p.Position+to).Z,floor,.16f)){p.Position+=to;return;}
        }
    }
}
