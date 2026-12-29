using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What the crews do where they were called to. The police direct the traffic past a crash and take along whoever hurt
    // somebody, the ambulance sees to the hurt and brings them to the hospital, the fire engine makes the wrecks safe, and the
    // truck takes them away. Everybody walks, gets in and out and drives like all the others of the town.
    public sealed partial class CityLife
    {
        // What the hands are doing, for whoever draws them.
        public enum Duty { None, Directs, Treats, Cuffs, Works, Pushes, Calls, Protests }
        public sealed partial class Person
        {
            // The car they belong to by their work; and the crew that has them with it.
            public Unit Crew;public Unit Led;
            public Duty Duty;public bool Cuffed,OnCot;
            // They wait for an ambulance until then; and they are kept behind that door until then.
            internal double WaitsUntil=-1,HeldUntil=-1;internal TrafficVector HeldAt;
            // Where they are sent, how near is near enough, how fast.
            internal bool Sent;internal TrafficVector Goto;internal double Reach,Hastes;
            // Drives or drove for the player.
            internal bool Hired;
        }
        // Somebody did that to somebody: By is null when it was the player.
        public sealed class Harm{public Person By,To;public TrafficVector At;public double When;public bool Done,ByCar;}
        public readonly List<Harm> Harmed=new List<Harm>();
        public void Harms(Person by,Person to,bool car)
        {
            if(Units.Count==0||to.Led!=null&&by==null&&to.Crew==null)return;foreach(var h in Harmed)if(!h.Done&&h.By==by&&h.To==to&&World.Time<h.When+20)return;Harmed.Add(new Harm{By=by,To=to,At=to.Position,When=World.Time,ByCar=car});Happens(to.Position,by==null,to,null);if(Harmed.Count>60)Harmed.RemoveAt(0);
        }
        // Whom the police have with them, and whether the player sits in the car already. The game puts them there.
        public Unit PlayerHeld{get;private set;}public bool PlayerSeated;
        public void PlayerFrees(){PlayerHeld=null;PlayerSeated=false;}
        // As far as a cable of the truck reaches.
        public const double Crane=26;

        // ---- who is here and what is wrong ----

        private bool Injured(Person p,TrafficVector at)=>p.Crew==null&&p.Led==null&&!p.Within&&!p.Tours&&p.Doing!=Doing.Aboard&&p.HeldUntil<0&&p.Hurt!=null&&(Lies(p)||p.Hurt.Now>Wounds.Grade.None)&&(p.Position-at).SquareLength<Near_*Near_;
        private bool Wrecked(Car car,TrafficVector at,double reach)=>car.Loose&&!car.Parked&&car.Unit==null&&car.On==null&&car.Bus==null&&!car.Called&&car!=Own&&car.Rest>1.5&&(car.Crumpled||car.Rig!=null&&car.Rig.Bent||car.Trouble==Trouble.Waiting||car.Dents.Count>0)&&(car.Body.Position-at).Length<reach&&car.Trouble!=Trouble.Backing;
        private Car Wreck_(Unit u)
        {
            // Of several the one that is nearest to the truck, once it is there; whoever is nearer to it than a colleague on the way may have it.
            if(u.Case==null)return null;var here=u.Car.Body.Position;bool there=(here-u.Case.At).Length<70;Car best=null;double least=1e9;
            foreach(var car in Cars){if(!Wrecked(car,u.Case.At,Near_+15))continue;var at=car.Body.Position;double d=(at-(there?here:u.Case.At)).Length;if(d>=least)continue;bool other=false;foreach(var o in Units)other|=o!=u&&o.Hook==car&&!(there&&o.Now==Unit.Part.Out&&(o.Car.Body.Position-at).Length>(here-at).Length+1);if(other)continue;least=d;best=car;}u.Hook=best;return best;
        }
        // While help is on its way the hurt stay where they are.
        private void Keeps_(Case c)
        {
            bool comes=c.Wanted.Contains(Service.Ambulance);foreach(var u in c.Units)comes|=u.Service==Service.Ambulance;if(!comes)return;foreach(var p in People)if(p.Ride==null&&p.Cab==null&&Injured(p,c.At))p.WaitsUntil=World.Time+6;
        }

        // ---- people under orders ----

        // One step of somebody who is on duty, led by a crew, waits for the ambulance or is locked up. True when that was all.
        private bool Ordered(Person p)
        {
            if(p.HeldUntil>=0)
            {
                p.Position=p.Before=p.HeldAt;p.Velocity=default;Register(p,false);if(World.Time<p.HeldUntil||(p.HeldAt-You).Length<40)return true;p.HeldUntil=-1;p.Act=Act.None;p.Cuffed=false;p.Within=false;p.Doing=Doing.Walk;Settle(p);return true;
            }
            bool waits=World.Time<p.WaitsUntil;if(p.Crew==null&&p.Led==null&&!waits&&!p.Hired&&p.Watches==null)return false;
            if(waits&&p.Crew==null&&p.Led==null&&!p.Hired&&(p.Act!=Act.None||p.Within||p.Doing==Doing.Aboard||p.Trip!=null))return false;
            if(p.Doing==Doing.Aboard)
            {
                p.Position=p.Before=Away(160+p.Look%20);var car=p.Hired?p.Ride:(p.Crew??p.Led)?.Car;if(car==null||p.Boarding<0||p.Boarding==0&&!p.Leaving)return true;bool wheel=car.Out==p;
                p.Boarding+=(p.Leaving?1:-1)*Dt*CarBoarding.Pace(p.Boarding);
                if(p.Leaving&&p.Boarding>=CarBoarding.End)
                {
                    p.Boarding=p.BoardingBefore=-1;p.Leaving=false;p.Doing=Doing.Walk;p.Position=p.Before=wheel?Door(car):Rear(car);p.Heading=p.HeadingBefore=car.Body.Heading;p.Facing=p.Heading;p.Velocity=default;p.Sent=false;p.Path.Clear();if(!wheel)car.Fare=null;Register(p,true);
                }
                else if(!p.Leaving&&p.Boarding<=0){if(wheel){p.Boarding=p.BoardingBefore=-1;car.Out=null;}else p.Boarding=p.BoardingBefore=0;}
                return true;
            }
            if(p.OnCot){var cot=p.Led?.Cot;if(cot==null){p.OnCot=false;return false;}p.Doing=Doing.Down;p.Body=null;p.Lying=1;p.Position=cot.At-TrafficVector.FromAngle(cot.Heading)*.85;p.Heading=cot.Heading;p.Velocity=default;Register(p,false);return true;}
            if(Lies(p)){if(p.Crew==null&&(waits||p.Led!=null)&&p.Doing==Doing.Down&&p.Hurt!=null&&p.Hurt.Now>=Wounds.Grade.Middle)p.Since=Math.Min(p.Since,1);p.Since+=0;return false;}
            var before=p.Velocity;if(!p.Within&&Struck(p)){if(p.Doing==Doing.Down){Tumble(p,before,p.Blames.SquareLength>0?default:p.Velocity);p.Duty=Duty.None;}return true;}
            p.Since+=Dt;p.GazeWish=0;p.Act=Act.None;if(p.Seat>0)p.Seat=Math.Max(0,p.Seat-Dt/.6);
            if(p.Watches!=null&&p.Crew==null&&p.Led==null&&!p.Hired){if(!p.Sent)p.Facing=(p.Watches.At-p.Position).Angle;}
            else if(p.Crew==null&&p.Led==null&&!p.Hired)
            {
                // Off the road first, then on their feet beside it.
                if(!p.Sent&&InStreet(p)){Sends(p,Pavement(p.Position),1.3,.5);}
                if(!p.Sent)p.Facing=(You-p.Position).Angle;
            }
            Walks_(p);return true;
        }
        private void Sends(Person p,TrafficVector to,double pace=1.6,double reach=.5)
        {p.Sent=true;p.Goto=to;p.Hastes=pace;p.Reach=reach;p.Path.Clear();Plots(p,to);p.LeastAt=World.Time;p.Least=1e9;p.Nears=default;}
        // Straight there, or along the streets when a house stands between.
        private void Plots(Person p,TrafficVector to)
        {
            bool clear=true;var way=to-p.Position;double far=way.Length;for(double s=1.5;s<far-1.5&&clear;s+=1.2)
            {var at=p.Position+way*(s/far);int n=solids.Select(at.X,at.Z,.3f,stand);for(int i=0;i<n;i++){var b=solids.Box(stand[i]);if(b.Max.y>1.2f&&b.Min.y<1.5f&&Math.Max(b.Max.x-b.Min.x,b.Max.z-b.Min.z)>3.5f&&FootWorld.Touch(b,at,.3,out _,out _))clear=false;}}
            if(!clear&&Stood(to,out var on,out int block,out int side)){line_.Clear();if(WalkLine(p.Position,to,Lay(on,block,side),line_))for(int i=1;i<line_.Count-1;i++)p.Path.Add(new Goal{P=line_[i],OnRoad=true});}
            p.Path.Add(new Goal{P=to,OnRoad=true});
        }
        private readonly List<TrafficVector> line_=new List<TrafficVector>();
        private void Walks_(Person p)
        {
            if(p.Path.Count==0)p.Sent=false;if(!p.Sent){Walkers(p,default);if(p.Velocity.Length<.3)Turn(p,p.Facing);if(!p.Within)Register(p,OnWay(p.Position)||InStreet(p));p.Doing=Doing.Walk;return;}
            var goal=p.Path[0];var to=goal.P-p.Position;double left=to.Length;bool last=p.Path.Count==1;
            if(left<(last?p.Reach:.8)||last&&Lost(p)>9&&left<4||Lost(p)>14){p.Path.RemoveAt(0);p.LeastAt=World.Time;p.Least=1e9;if(p.Path.Count==0){p.Sent=false;p.Facing=p.Heading;}return;}
            var wish=to*(Math.Min(p.Hastes,last?.35+left*1.8:9)/Math.Max(left,1e-3));p.Doing=p.Within||!InStreet(p)?Doing.Walk:Doing.Cross;
            if(p.Within){Walkers(p,wish);p.Position+=default(TrafficVector);Register(p,false);return;}
            LookRound(p);Nearer(p,goal,left,false);
            crowd.Query(p.Position,1.2,close);foreach(int id in close){var o=People[id];if(o==p||o.Within||o.OnCot||p==rowdy&&o==target||o.Led!=null&&o.Led==(p.Crew??p.Led)||o.Crew!=null&&o.Crew==p.Led)continue;var gap=p.Position-o.Position;double d=gap.Length;if(d<1&&d>1e-3&&!Lies(o)){wish+=gap*((1-d)*1.1/d);if(TrafficVector.Dot(gap,wish)<0)wish+=wish.Normalized.Left*(-.6*(1-d));}}
            if(Threat(p,out var away)){p.Doing=Doing.Dodge;wish=away;}
            p.Pushed=TrafficMath.Clamp(p.Pushed-Dt,0,6);var own=p.Crew?.Car??p.Led?.Car??p.Ride;bool near=left<2.4;
            Around(Player,p,ref wish,near?.5:.75);standing.Query(p.Position,Reach_,close);foreach(int id in close)if(!(near&&Cars[id]!=own&&last))Around(Cars[id].Body,p,ref wish,Cars[id]==own?.46:.6);
            // Slowly, with somebody to lead, they give way to a car that comes to a stop beside them.
            foreach(int id in close)if(Cars[id]!=own)Apart(Cars[id].Body,p,ref wish,.56);
            Round(p,ref wish,goal,left,true);Walkers(p,wish);Firm(p,goal);standing.Query(p.Position,Reach_,close);foreach(int id in close)Beside(Cars[id].Body,p,Cars[id]==own?.6:1.6);Register(p,InStreet(p)||p.Doing==Doing.Dodge||OnWay(p.Position));
        }

        // ---- parts of their work ----

        private IEnumerable<int> Pause(double seconds){for(double t=World.Time+seconds;World.Time<t;)yield return 0;}
        // On their way until they are there or have given up.
        private IEnumerable<int> Goes_(Person p,TrafficVector to,double pace=1.7,double reach=.5,double most=70)
        {Sends(p,to,pace,reach);for(double t=World.Time+most;p.Sent&&World.Time<t;)yield return 0;p.Sent=false;p.Path.Clear();}
        private IEnumerable<int> Exits(Person p,Car car)
        {
            for(double t=World.Time+12;World.Time<t&&!Clear(car,4);)yield return 0;p.Ride=car;car.Out=p;p.Doing=Doing.Aboard;p.Leaving=true;p.Boarding=p.BoardingBefore=0;while(p.Doing==Doing.Aboard)yield return 0;
        }
        // From the side of the pavement round the back of the car to the one of the road, or the other way.
        private IEnumerable<int> Sides(Person p,Car car,bool wheel,double pace)
        {
            var f=TrafficVector.FromAngle(car.Body.Heading);double side=TrafficVector.Dot(p.Position-car.Body.Position,f.Left),ahead=TrafficVector.Dot(p.Position-car.Body.Position,f);if(wheel?side>car.Body.Width*.5:side<-car.Body.Width*.5)yield break;
            double end=-car.Body.Length*.5-1.1,wide=car.Body.Width*.5+.75;bool towed=false;foreach(var u in Units)towed|=u.Car==car&&u.Load!=null;if(ahead>car.Body.Length*.4||towed)end=-end;
            if(Math.Abs(ahead)<Math.Abs(end)-.3)foreach(var _ in Goes_(p,At(car,wheel?wide:-wide,end),pace,.6,14))yield return 0;
            // Nobody steps out behind a car without a look at who comes.
            if(wheel&&car.Body.Aside)for(double t=World.Time+20;World.Time<t&&!Clear(car,5);)yield return 0;foreach(var _ in Goes_(p,At(car,wheel?-car.Body.Width*.5-.5:wide,end),pace,.35,14))yield return 0;
        }
        private IEnumerable<int> Enters(Person p,Car car,bool wheel=true,double pace=1.7)
        {
            var side=TrafficVector.FromAngle(car.Body.Heading).Left;if((p.Position-car.Body.Position).Length>9)foreach(var _ in Goes_(p,At(car,wheel?-car.Body.Width*.5-.9:car.Body.Width*.5+.9,-car.Body.Length*.5-1.4),pace,2.2,80))yield return 0;
            foreach(var _ in Sides(p,car,wheel,pace))yield return 0;foreach(var _ in Goes_(p,wheel?Door(car):Rear(car),pace,.25,14))yield return 0;
            for(double t=World.Time+4;World.Time<t;)
            {
                if(p.Doing==Doing.Down||p.Doing==Doing.Rise){t=World.Time+4;yield return 0;continue;}
                var to=(wheel?Door(car):Rear(car))-p.Position;double d=to.Length;p.Velocity=default;p.Facing=car.Body.Heading;p.Position+=d>Dt*1.1?to*(Dt*1.1/d):to;if(d<.02&&Math.Abs(Math.IEEERemainder(p.Heading-car.Body.Heading,2*Math.PI))<.04)break;yield return 0;
            }
            Register(p,false);p.Sent=false;p.Path.Clear();p.Doing=Doing.Aboard;p.Duty=Duty.None;p.Leaving=false;p.Boarding=p.BoardingBefore=CarBoarding.End;p.Position=p.Before=Away(160+p.Look%20);if(wheel)car.Out=p;else car.Fare=new Ride_{Who=p,Now=Ride_.Part.Rides,Since=World.Time};
            while(p.Boarding>0)yield return 0;
        }
        private IEnumerable<int> Comes_(Person p,Car car){if(car.Fare==null||car.Fare.Who!=p)car.Fare=new Ride_{Who=p,Now=Ride_.Part.Rides};p.Leaving=true;p.Boarding=p.BoardingBefore=0;while(p.Doing==Doing.Aboard)yield return 0;}
        private void Leads(Unit u,Person p){if(p.Act!=Act.None)End(p);Unplan(p);if(p.Friend!=null){p.Friend.With=null;p.Friend=null;}if(p.With!=null){p.With.Friend=null;p.With=null;}if(p.Partner!=null){p.Partner.Partner=null;p.Partner=null;}p.Aids=null;p.Bike=null;p.Hired=false;p.Watches=null;p.Duty=Duty.None;p.Led=u;p.Sent=false;p.WaitsUntil=-1;p.Facing=p.Heading;p.On=null;p.Arrived=-1;}
        private void Lets(Person p){p.Led=null;p.OnCot=false;p.Cuffed=false;p.WaitsUntil=-1;p.Doing=Doing.Walk;p.Sent=false;p.Path.Clear();p.Within=false;Settle(p);}
        // Through that door for so long.
        private IEnumerable<int> Inside_(Person p,SpatialCityVenues.Site house,double seconds)
        {
            var out_=new TrafficVector(house.Out.x,house.Out.z);var door=new TrafficVector(house.Door.x,house.Door.z);p.Within=true;p.Path.Clear();p.Path.Add(new Goal{P=door-out_*2.4,Inside=true});p.Sent=true;p.Reach=.4;p.Hastes=1.3;p.LeastAt=World.Time;p.Least=1e9;for(double t=World.Time+7;p.Sent&&World.Time<t;)yield return 0;
            p.Led=null;p.Sent=false;p.Path.Clear();p.HeldAt=door+out_*.4;p.HeldUntil=World.Time+seconds;p.Act=Act.Away;p.Velocity=default;Register(p,false);
        }
        private bool Upright(Person p)=>!Lies(p);

        // ---- police ----

        private Harm Blamed(Case c,TrafficVector from)
        {
            Harm best=null;foreach(var h in Harmed)
            {
                if(h.Done||(h.At-c.At).Length>70)continue;if(h.By==null){if(PlayerHeld!=null||(You-from).Length>60||best!=null)continue;best=h;continue;}
                if(h.By.Led!=null||h.By.HeldUntil>=0||h.By.Within||h.By.Doing==Doing.Aboard||(h.By.Position-from).Length>85)continue;best=h;
            }
            return best;
        }
        // Whoever did it has gone, but somebody saw which way.
        private Harm Runaway(Case c)
        {
            foreach(var h in Harmed)
            {
                if(h.Done||(h.At-c.At).Length>70)continue;bool other=false;foreach(var u in Units)other|=u.Chase!=null&&(u.Chase==h||h.By==null&&u.Chase.By==null);if(other)continue;if(h.By==null){if(PlayerHeld==null&&(You-c.At).Length<900)return h;continue;}
                if(h.By.Led==null&&h.By.HeldUntil<0&&!h.By.Within&&h.By.Doing!=Doing.Aboard&&(h.By.Position-c.At).Length<700)return h;
            }
            return null;
        }
        internal bool Sought(Person p){foreach(var h in Harmed)if(!h.Done&&h.By==p)return true;return false;}
        private bool Blocks(Case c)
        {
            foreach(var car in Cars)if((Wrecked(car,c.At,Near_)||car.On!=null&&!car.On.Car.Body.Aside&&car.On.Case==c)&&SpatialCity.Curb(car.Body.Position.X,car.Body.Position.Z,out _,out _)>.4)return true;
            foreach(var p in People)if(p.Crew==null&&Lies(p)&&!p.OnCot&&(p.Position-c.At).Length<Near_&&InStreet(p))return true;return false;
        }
        private TrafficVector Trouble_(Case c)
        {foreach(var car in Cars)if(Wrecked(car,c.At,Near_))return car.Body.Position;foreach(var p in People)if(Injured(p,c.At)&&InStreet(p))return p.Position;return c.At;}
        // The others that are needed here are sent for.
        private void Reports(Case c)
        {
            bool hurt=false,wreck=false;foreach(var p in People)hurt|=Injured(p,c.At)&&(Lies(p)||p.Hurt.Now>Wounds.Grade.Light);foreach(var car in Cars)wreck|=Wrecked(car,c.At,Near_);
            if(hurt&&!c.Asked.Contains(Service.Ambulance))Wants(c,Service.Ambulance);if(wreck&&!c.Asked.Contains(Service.Tow)){Wants(c,Service.Tow);Wants(c,Service.Tow);}if((wreck||hurt&&Blocks(c))&&!c.Asked.Contains(Service.Police))Wants(c,Service.Police);
        }
        private IEnumerable<int> Police(Unit u)
        {
            var p=u.Crew;var c=u.Case;foreach(var _ in Exits(p,u.Car))yield return 0;Reports(c);bool did=false;
            if(u.Chase!=null){var h_=Blamed(c,p.Position);if(h_!=null)foreach(var _ in Arrests(u,h_))yield return 0;if(u.Rider==null&&PlayerHeld!=u&&World.Time<u.ChaseUntil&&!u.Chase.Done)u.Chase=null;foreach(var _ in Enters(p,u.Car))yield return 0;yield break;}
            if((c.At-u.Car.Body.Position).Length>Onfoot){Say(u,Word.TooFar);foreach(var _ in Pause(6))yield return 0;foreach(var _ in Enters(p,u.Car))yield return 0;yield break;}
            for(double end=World.Time+420;World.Time<end;)
            {
                var h=Blamed(c,p.Position);if(u.Chase!=null&&h==null)yield return 0;
                if(h!=null&&u.Rider==null&&PlayerHeld!=u){did=true;foreach(var _ in Arrests(u,h))yield return 0;if(u.Rider!=null||PlayerHeld==u)break;continue;}
                if(!c.Directed&&Blocks(c))
                {
                    did=c.Directed=true;var wreck=Trouble_(c);int lane=NearLane(wreck);var way=lane<0?TrafficVector.FromAngle(u.Car.Body.Heading):World.Network.Lanes[lane].DirectionAt(World.Network.Lanes[lane].Project(wreck,out double _x));
                    // Before the place, at the edge of the road, where those who come can see them.
                    var on=wreck-way*8;var kerb=Pavement(on);var gap=kerb-on;double off=gap.Length;var stand_=off>.2?kerb-gap*(Math.Min(1.0,off)/off):kerb;foreach(var _ in Goes_(p,stand_,2.6,.7))yield return 0;Say(u,Word.Directs);
                    u.FlagAt=wreck;u.FlagWay=way;u.Directs=true;p.Duty=Duty.Directs;p.Facing=(way*-1).Angle;double next=World.Time+16;bool one=lane>=0&&World.Network.Lanes[lane].Left<0&&World.Network.Lanes[lane].Right<0;u.Holds=one;
                    for(double t=World.Time+300;World.Time<t;)
                    {
                        if(Now(20)){Reports(c);bool more=Blocks(c);if(!more)break;if(Runaway(c)!=null&&!c.Wanted.Contains(Service.Police)&&!c.Units.Exists(o=>o.Service==Service.Police&&o!=u))c.Wanted.Add(Service.Police);if(Blamed(c,p.Position)!=null&&c.Units.FindAll(o=>o.Service==Service.Police).Count<2&&(You-p.Position).Length<30)break;}
                        if(World.Time>next){next=World.Time+16;u.FlagWay=u.FlagWay*-1;p.Facing=(u.FlagWay*-1).Angle;}yield return 0;
                    }
                    u.Directs=false;p.Duty=Duty.None;c.Directed=false;continue;
                }
                if(!did)
                {
                    did=true;foreach(var _ in Goes_(p,Beside_(c.At,p.Position,1.6),2.1,.8,110))yield return 0;
                    bool hurt=false;foreach(var q in People)hurt|=Injured(q,c.At);for(int k=0;k<3;k++){p.Facing=p.Heading+(k%2==0?1.3:-2.2);foreach(var _ in Pause(1.7))yield return 0;}if(!hurt&&Blamed(c,p.Position)==null&&Runaway(c)==null&&!Blocks(c)){Say(u,Word.Nothing);foreach(var _ in Pause(3))yield return 0;break;}if(Runaway(c)!=null)break;continue;
                }
                // Stays until the hurt are taken care of.
                bool left=false;foreach(var q in People)left|=Injured(q,c.At)&&q.Hurt.Now>Wounds.Grade.Light;if(!left||!c.Wanted.Contains(Service.Ambulance)&&!c.Units.Exists(o=>o.Service==Service.Ambulance))break;foreach(var _ in Pause(1))yield return 0;
            }
            foreach(var _ in Enters(p,u.Car))yield return 0;
        }
        // So far from that place, on the side they come from.
        private static TrafficVector Beside_(TrafficVector at,TrafficVector from,double gap){var d=from-at;double l=d.Length;return l<gap?from:at+d*(gap/l);}
        private int NearLane(TrafficVector at){int found=-1;double least=6;foreach(var l in World.Network.Lanes){if(l.IsConnector||!l.Near(at,6))continue;l.Project(at,out double lateral);if(Math.Abs(lateral)<least){least=Math.Abs(lateral);found=l.Id;}}return found;}
        private IEnumerable<int> Arrests(Unit u,Harm h)
        {
            var p=u.Crew;var a=h.By;
            if(a==null){foreach(var _ in Player_(u,h))yield return 0;yield break;}
            double next=0;for(double t=World.Time+75;;)
            {
                if(World.Time>t||a.Within||a.Doing==Doing.Aboard||a.Cab!=null)yield break;
                double d=(a.Position-p.Position).Length;if(d<1.5&&Upright(a))break;if(World.Time>next||!p.Sent){next=World.Time+1;Sends(p,a.Position+a.Velocity*.5,3.5,1.1);}yield return 0;
            }
            p.Sent=false;Leads(u,a);u.Rider=a;a.Facing=(a.Position-p.Position).Angle;p.Facing=a.Facing;foreach(var _ in Pause(1))yield return 0;p.Duty=Duty.Cuffs;foreach(var _ in Pause(2.6))yield return 0;p.Duty=Duty.None;a.Cuffed=true;h.Done=true;foreach(var o in Harmed)if(o.By==a)o.Done=true;u.Case.Taken++;Say(u,Word.Arrested);
            foreach(var _ in Together_(u,a))yield return 0;
        }
        // Both to the car, the one in custody into the back.
        private IEnumerable<int> Together_(Unit u,Person a)
        {
            var p=u.Crew;var into=Enters(a,u.Car,false,1.5).GetEnumerator();double next=0;while(into.MoveNext())
            {
                if(a.Doing!=Doing.Aboard&&World.Time>next){next=World.Time+.5;var back=a.Position-TrafficVector.FromAngle(a.Heading)*.95+TrafficVector.FromAngle(a.Heading).Left*.25;if((back-p.Position).Length>.5)Sends(p,back,2,.35);}yield return 0;
            }
        }
        private IEnumerable<int> Player_(Unit u,Harm h)
        {
            var p=u.Crew;bool asked=false;double next=0,still=0;for(double t=World.Time+60;;)
            {
                bool walks=footOut;var at=walks?footAt:Player.Position+Player.Forward.Left*(Player.Width*.5+.9);double d=(at-p.Position).Length;
                if(World.Time>t||(You-u.Car.Body.Position).Length>110||!walks&&Player.Speed>7&&d>25)yield break;
                if(walks&&d<1.7)break;if(!walks&&d<2.2&&!asked){asked=true;Say(u,Word.StepOut);t=World.Time+40;}
                if(World.Time>next&&(d>1.3||walks)){next=World.Time+.8;Sends(p,at,3.4,1.2);}else if(!p.Sent)p.Facing=(You-p.Position).Angle;still+=Dt;yield return 0;
            }
            p.Sent=false;p.Facing=(footAt-p.Position).Angle;foreach(var o in Harmed)if(o.By==null)o.Done=true;PlayerHeld=u;PlayerSeated=false;u.Case.Taken++;Say(u,Word.HoldsPlayer);
            for(double t=World.Time+45;PlayerHeld==u&&!PlayerSeated;){if(World.Time>t){PlayerFrees();Say(u,Word.Fled);yield break;}if((footAt-p.Position).Length>1.6&&World.Time>next){next=World.Time+.6;Sends(p,Beside_(footAt,p.Position,1.1),1.9,.4);}yield return 0;}
        }

        // ---- ambulance ----

        private Person Patient(Unit u)
        {
            Person best=null;double worst=1e9;foreach(var p in People){if(!Injured(p,u.Case.At))continue;double s=p.Hurt.Health+(p.Position-u.Crew.Position).Length*.5;if(s<worst){worst=s;best=p;}}return best;
        }
        private IEnumerable<int> Medic(Unit u)
        {
            var p=u.Crew;var c=u.Case;foreach(var _ in Exits(p,u.Car))yield return 0;Reports(c);bool did=false;
            if(c.OwnHurt)
            {
                c.OwnHurt=false;double next=0;for(double t=World.Time+50;World.Time<t&&footOut;){double d=(footAt-p.Position).Length;if(d<1.3){p.Sent=false;break;}if(World.Time>next){next=World.Time+1;Sends(p,footAt,2.8,1);}yield return 0;}
                if(footOut&&(footAt-p.Position).Length<2){did=true;p.Facing=(footAt-p.Position).Angle;p.Duty=Duty.Treats;foreach(var _ in Pause(4))yield return 0;p.Duty=Duty.None;c.Helped++;Say(u,Word.TreatsPlayer);}
            }
            for(double end=World.Time+260;World.Time<end&&u.Rider==null;)
            {
                var q=Patient(u);if(q==null)break;did=true;q.WaitsUntil=World.Time+30;Leads(u,q);
                for(double t=World.Time+60,next=0;World.Time<t;){var at=Lies(q)?Nearest(q,p.Position)+TrafficVector.FromAngle(q.Heading).Left*.55:q.Position;if((at-p.Position).Length<1.15){p.Sent=false;break;}if(World.Time>next){next=World.Time+1.5;Sends(p,at,2.8,1);}yield return 0;}
                p.Facing=(q.Position+(Lies(q)?TrafficVector.FromAngle(q.Heading)*.9:default)-p.Position).Angle;p.Duty=Duty.Treats;foreach(var _ in Pause(Lies(q)?6:4))yield return 0;p.Duty=Duty.None;c.Helped++;
                if(q.Hurt==null||q.Hurt.Now<=Wounds.Grade.Light&&!Lies(q)){Well(q);Say(u,Word.Treated);Lets(q);continue;}
                u.Rider=q;Say(u,Word.Carries);
                if(Lies(q)){foreach(var _ in Carried(u,q))yield return 0;}
                else foreach(var _ in Together_(u,q))yield return 0;
            }
            if(!did)
            {
                foreach(var _ in Goes_(p,Beside_(c.At,p.Position,1.6),2.1,.8))yield return 0;foreach(var _ in Pause(4))yield return 0;Say(u,Word.Nothing);
            }
            foreach(var _ in Enters(p,u.Car))yield return 0;
            // Others who are hurt need another one.
            if(u.Rider!=null)foreach(var q in People)if(Injured(q,c.At)&&q.Hurt.Now>Wounds.Grade.Light){Wants(c,Service.Ambulance);break;}
        }
        private IEnumerable<int> Doors(Unit u,double to){while(Math.Abs(u.Rear-to)>1e-3){u.Rear+=TrafficMath.Clamp(to-u.Rear,-Dt/.9,Dt/.9);yield return 0;}}
        // The stretcher before them as they walk.
        private void Pushes(Unit u){var p=u.Crew;var f=TrafficVector.FromAngle(p.Heading);var want=p.Position+f*1.55;var gap=want-u.Cot.At;double d=gap.Length,most=3.2*Dt;u.Cot.At+=d>most?gap*(most/d):gap;double turn=Math.IEEERemainder(p.Heading-u.Cot.Heading,2*Math.PI);u.Cot.Heading+=TrafficMath.Clamp(turn,-2.4*Dt,2.4*Dt);}
        private IEnumerable<int> Rolls(Unit u,TrafficVector to,double pace,double reach){var p=u.Crew;Sends(p,to,pace,reach);p.Duty=Duty.Pushes;for(double t=World.Time+70;p.Sent&&World.Time<t;){Pushes(u);yield return 0;}p.Sent=false;}
        private IEnumerable<int> Slides_(Unit u,bool out_)
        {
            var car=u.Car;var inside=At(car,0,-car.Body.Length*.5+1.35);var outside=At(car,0,-car.Body.Length*.5-1.25);double from=World.Time,turned=u.Cot.Heading;var was=u.Cot.At;for(;;){double k=Math.Min(1,(World.Time-from)/2.2);u.Cot.Out=true;u.Cot.At=TrafficVector.Lerp(out_?inside:was,out_?outside:inside,k);u.Cot.Heading=out_?car.Body.Heading:turned+Math.IEEERemainder(car.Body.Heading-turned,2*Math.PI)*Math.Min(1,k*2);if(k>=1)break;yield return 0;}
        }
        private IEnumerable<int> Carried(Unit u,Person q)
        {
            var p=u.Crew;var car=u.Car;var behind=At(car,.95,-car.Body.Length*.5-.7);foreach(var _ in Goes_(p,behind,2.6,.6))yield return 0;p.Facing=car.Body.Heading;u.Cot.At=u.Cot.Before=At(car,0,-car.Body.Length*.5+1.35);u.Cot.Heading=u.Cot.HeadingBefore=car.Body.Heading;
            foreach(var _ in Doors(u,1))yield return 0;foreach(var _ in Slides_(u,true))yield return 0;foreach(var _ in Goes_(p,At(car,0,-car.Body.Length*.5-2.9),1.4,.4,6))yield return 0;
            var side=TrafficVector.FromAngle(q.Heading);foreach(var _ in Rolls(u,Beside_(q.Position+side*.9,p.Position,2.1),1.9,.5))yield return 0;
            // Over onto it.
            q.Body=null;q.Lying=1;q.Doing=Doing.Down;var from=q.Position;double way=q.Heading;p.Duty=Duty.Treats;for(double t=World.Time;;){double k=Math.Min(1,(World.Time-t)/1.6);k=k*k*(3-2*k);q.Position=TrafficVector.Lerp(from,u.Cot.At-TrafficVector.FromAngle(u.Cot.Heading)*.85,k);q.Heading=way+Math.IEEERemainder(u.Cot.Heading-way,2*Math.PI)*k;q.Since=0;q.Raised=k;if(k>=1)break;yield return 0;}
            q.OnCot=true;q.Raised=1;foreach(var _ in Pause(.8))yield return 0;
            foreach(var _ in Rolls(u,At(car,0,-car.Body.Length*.5-3.1),1.7,.5))yield return 0;p.Duty=Duty.Pushes;foreach(var _ in Slides_(u,false))yield return 0;p.Duty=Duty.None;foreach(var _ in Doors(u,0))yield return 0;
            u.Cot.Out=false;q.OnCot=false;q.Raised=0;q.Lying=0;q.Doing=Doing.Aboard;q.Boarding=q.BoardingBefore=-1;q.Leaving=false;q.Position=q.Before=Away(160+q.Look%20);Register(q,false);
        }

        // ---- fire engine ----

        private IEnumerable<int> FireCrew(Unit u)
        {
            var p=u.Crew;var c=u.Case;foreach(var _ in Exits(p,u.Car))yield return 0;Reports(c);bool did=false;var seen=new HashSet<Car>();
            for(double end=World.Time+150;World.Time<end;)
            {
                Car w=null;double least=1e9;foreach(var car in Cars){if(seen.Contains(car)||!Wrecked(car,c.At,Near_))continue;double d=(car.Body.Position-p.Position).Length;if(d<least){least=d;w=car;}}if(w==null)break;seen.Add(w);
                var front=At(w,0,w.Body.Length*.5+.75);foreach(var _ in Goes_(p,front,2.4,.6,50))yield return 0;if((p.Position-w.Body.Position).Length>6)continue;p.Facing=(w.Body.Position-p.Position).Angle;p.Duty=Duty.Works;foreach(var _ in Pause(7))yield return 0;p.Duty=Duty.None;w.Secured=true;c.Secured++;did=true;
            }
            // First aid until the ambulance is there.
            var q=Patient(u);if(q!=null){did=true;foreach(var _ in Goes_(p,Beside_(q.Position,p.Position,.9),2.6,.5))yield return 0;p.Facing=(q.Position-p.Position).Angle;p.Duty=Duty.Treats;foreach(var _ in Pause(6))yield return 0;p.Duty=Duty.None;if(q.Hurt!=null&&q.Hurt.Now<Wounds.Grade.Middle)Well(q);c.Helped++;}
            if(did)Say(u,Word.Secured);else{foreach(var _ in Goes_(p,Beside_(c.At,p.Position,1.6),2.1,.8))yield return 0;foreach(var _ in Pause(4))yield return 0;Say(u,Word.Nothing);}
            foreach(var _ in Enters(p,u.Car))yield return 0;
        }

        // ---- tow truck ----

        // The car of the player as the town sees it while somebody else has it: on the truck, or on its way with a driver.
        public Car Own{get;private set;}
        public bool OwnBusy{get;private set;}
        private void LayOwn()
        {
            int lane=-1;foreach(var l in World.Network.Lanes)if(!l.IsConnector&&!l.Loops&&l.Length>60){lane=l.Id;break;}var v=World.AddCar(lane,20,0,new DriverPersonality{SpeedFactor=.98,CrossingMargin=2.2});Own=new Car{Body=v,Kind=Kind.Saloon,Model=TownFleet.Saloon,Who=211,Alone=true,Called=true};while(CityLooks.Suit(Own.Who))Own.Who++;Cars.Add(Own);Hides_();
            valet=new Person{Side=.5,Pace=1.5,Look=Own.Who,Margin=1.5,Doing=Doing.Aboard,Even=true,Hired=true,Ride=Own};valet.Position=valet.Before=Away(158);People.Add(valet);
        }
        private Person valet;
        private void Hides_(){OwnBusy=false;World.Release(Own.Body);Own.Loose=true;Own.Hidden=true;Own.On=null;Own.Body.Speed=0;Own.Velocity=default;Own.Body.Position=Own.Before=Away(157);Own.Rest=0;Own.Fare=null;Own.Body.Towed=false;}
        // The truck has come for the car of the player, which stands like that. False when it cannot get at it.
        public bool Hands(Unit u,int model,TrafficVector at,double heading)
        {
            if(Own==null||OwnBusy)return false;Mend(Own);OwnBusy=true;Own.Model=model;var k=TownFleet.Models[model];Own.Body.Length=k.Length;Own.Body.Width=k.Width;Own.Hidden=false;Own.Loose=true;Own.Rest=0;Own.Ground=SpatialCityHill.Rise(at.X,at.Z);Own.Body.Position=Own.Before=at;Own.Body.Heading=Own.HeadingBefore=heading;Own.Velocity=default;Own.Left=true;u.Hook=Own;return true;
        }
        // The game has it back.
        public void Returned(){if(Own!=null)Hides_();}
        private static TrafficVector Hitch(Unit u)=>At(u.Car,0,-u.Car.Body.Length*.5-.55);
        // Behind the truck on its rear wheels, as it follows it.
        private void Trails(Unit u)
        {
            var w=u.Load;var hitch=Hitch(u);var gap=hitch-w.Body.Position;double half=w.Body.Length*.5,l=gap.Length;var way=l>1e-3?gap*(1/l):TrafficVector.FromAngle(w.Body.Heading);w.Before=w.Body.Position;w.HeadingBefore=w.Body.Heading;w.Body.Position=hitch-way*half;w.Body.Heading=way.Angle;w.Body.Speed=u.Car.Body.Speed;w.WheelTurn=(float)((w.WheelTurn+u.Car.Body.Speed*Dt/.33)%(2*Math.PI));w.Ground=SpatialCityHill.Rise(w.Body.Position.X,w.Body.Position.Z);
        }
        private List<TrafficVector> Cable(Unit u,Car w)
        {
            var from=w.Body.Position;var line=new List<TrafficVector>{from};double ahead=TrafficVector.Dot(from-u.Car.Body.Position,u.Car.Body.Forward);
            // When the truck came up behind it: past its side.
            if(ahead>-w.Body.Length*.5){double over=-(u.Car.Body.Width+w.Body.Width)*.5-.55;line.Add(At(u.Car,over,Math.Max(ahead,2)));line.Add(At(u.Car,over,-u.Car.Body.Length*.5-w.Body.Length*.5-.6));}
            line.Add(Hitch(u)-TrafficVector.FromAngle(u.Car.Body.Heading)*(w.Body.Length*.5));return line;
        }
        // Nobody of the traffic stands where the cable will pull it along.
        private bool Open_(Unit u,Car w)
        {
            var line=Cable(u,w);foreach(var o in World.Vehicles)
            {
                if(o.Walker||o==u.Car.Body||o==w.Body||o.External||o.Aside)continue;double room=(o.Width+w.Body.Width)*.5+.2;
                for(int i=1;i<line.Count;i++){var way=line[i]-line[i-1];double l=way.Length;if(l<.1)continue;way=way*(1/l);var at=o.Position-line[i-1];double s=TrafficVector.Dot(at,way);if(Math.Abs(TrafficVector.Dot(at,way.Left))<room&&s>-o.Length*.5&&s<l+(o.Length+w.Body.Length)*.5)return false;}
            }
            return true;
        }
        private IEnumerable<int> Tows(Unit u)
        {
            var p=u.Crew;var c=u.Case;Car w=null;if(c.OwnCar){Say(u,Word.TakesOwn);u.Hook=null;for(double t=World.Time+4;World.Time<t&&u.Hook!=Own;)yield return 0;if(u.Hook==Own){w=Own;c.OwnCar=false;}}
            w??=Wreck_(u);if(w!=null&&(w.Body.Position-Hitch(u)).Length>Crane+w.Body.Length){Say(u,Word.TooFar);if(w==Own)Say(u,Word.OwnReady);w=null;c.Asked.Add(Service.Tow);}
            foreach(var _ in Exits(p,u.Car))yield return 0;Reports(c);
            if(w==null){foreach(var _ in Goes_(p,Beside_(c.At,p.Position,2.5),1.9,.8,25))yield return 0;foreach(var _ in Pause(3))yield return 0;Say(u,Word.Nothing);foreach(var _ in Enters(p,u.Car))yield return 0;yield break;}
            // Nobody may lie before it.
            for(double t=World.Time+90;World.Time<t;){bool hurt=false;foreach(var q in People)hurt|=Lies(q)&&(q.Position-w.Body.Position).Length<5;if(!hurt)break;yield return 0;}
            foreach(var _ in Goes_(p,At(u.Car,u.Car.Body.Width*.5+.5,-u.Car.Body.Length*.5-.5),1.7,.4,20))yield return 0;p.Facing=(w.Body.Position-p.Position).Angle;p.Duty=Duty.Works;foreach(var _ in Pause(2.5))yield return 0;
            // Nor may somebody stand between them: they drive on first.
            for(double t=World.Time+90;World.Time<t&&!Open_(u,w);)foreach(var _ in Pause(.5))yield return 0;
            if(w!=Own&&!Cars.Contains(w)||w.On!=null){p.Duty=Duty.None;foreach(var _ in Enters(p,u.Car))yield return 0;yield break;}
            // The cable pulls it up to the truck.
            Retire(w);w.Trouble=Trouble.None;w.On=u;w.Shifted=true;w.Loose=true;w.Velocity=default;w.Spin=0;w.Body.Towed=true;w.Left=true;u.Load=w;var from=w.Body.Position;double was=w.Body.Heading,to=u.Car.Body.Heading;var place=Hitch(u)-TrafficVector.FromAngle(to)*(w.Body.Length*.5);double far=(place-from).Length,lasts=Math.Max(4,far/1.5+Math.Abs(Math.IEEERemainder(to-was,2*Math.PI))*1.2);
            var line=Cable(u,w);double all=0;for(int i=1;i<line.Count;i++)all+=(line[i]-line[i-1]).Length;lasts=Math.Max(lasts,all/1.4);
            TrafficVector Along(double s){for(int i=1;i<line.Count;i++){double l=(line[i]-line[i-1]).Length;if(s<=l||i==line.Count-1)return TrafficVector.Lerp(line[i-1],line[i],l<1e-6?1:Math.Min(1,s/l));s-=l;}return place;}
            for(double t=World.Time;;){double k=Math.Min(1,(World.Time-t)/lasts);k=k*k*(3-2*k);w.Before=w.Body.Position;w.HeadingBefore=w.Body.Heading;w.Body.Position=Along(all*k);w.Body.Heading=was+Math.IEEERemainder(to-was,2*Math.PI)*Math.Min(1,k*2.5);u.Pulled=1-k;if(k>=1)break;yield return 0;}
            u.Hitched=true;for(;u.Lift<1;u.Lift=Math.Min(1,u.Lift+Dt/3))yield return 0;p.Duty=Duty.None;c.Towed++;u.Car.Body.Room=0;Say(u,Word.Loaded);foreach(var _ in Enters(p,u.Car))yield return 0;
        }
        private IEnumerable<int> SetsDownLoad(Unit u)
        {
            var p=u.Crew;var w=u.Load;foreach(var _ in Exits(p,u.Car))yield return 0;foreach(var _ in Goes_(p,At(u.Car,u.Car.Body.Width*.5+.5,-u.Car.Body.Length*.5-.5),1.6,.5,20))yield return 0;p.Facing=(w.Body.Position-p.Position).Angle;p.Duty=Duty.Works;
            for(;u.Lift>0;u.Lift=Math.Max(0,u.Lift-Dt/3))yield return 0;foreach(var _ in Pause(1.5))yield return 0;p.Duty=Duty.None;w.On=null;w.Body.Towed=false;w.Rest=0;w.Body.Speed=0;w.Before=w.Body.Position;w.HeadingBefore=w.Body.Heading;u.Load=null;u.Hook=null;u.Hitched=false;if(w==Own)Say(u,Word.OwnReady);foreach(var _ in Enters(p,u.Car))yield return 0;
        }

        // ---- home with somebody ----

        private IEnumerable<int> Delivers(Unit u)
        {
            var p=u.Crew;var q=u.Rider;if(PlayerHeld==u){Say(u,Word.Delivered);for(double t=World.Time+30;PlayerHeld==u&&World.Time<t;)yield return 0;PlayerFrees();yield break;}
            var door=new TrafficVector(u.House.Door.x,u.House.Door.z)+new TrafficVector(u.House.Out.x,u.House.Out.z)*.8;
            foreach(var _ in Exits(p,u.Car))yield return 0;
            if(u.Car.Fare?.Who!=q)
            {
                // Out again behind, on their feet by now.
                foreach(var _ in Goes_(p,At(u.Car,.95,-u.Car.Body.Length*.5-.7),1.8,.6,20))yield return 0;p.Facing=u.Car.Body.Heading;foreach(var _ in Doors(u,1))yield return 0;q.Hurt?.Treat(70);q.Doing=Doing.Walk;q.Lying=0;q.Position=q.Before=At(u.Car,0,-u.Car.Body.Length*.5-.55);q.Heading=q.HeadingBefore=u.Car.Body.Heading+Math.PI;q.Facing=q.Heading;q.Boarding=-1;foreach(var _ in Goes_(q,At(u.Car,.3,-u.Car.Body.Length*.5-1.6),1,.4,5))yield return 0;foreach(var _ in Doors(u,0))yield return 0;
            }
            else{foreach(var _ in Sides(p,u.Car,false,1.7))yield return 0;foreach(var _ in Comes_(q,u.Car))yield return 0;}
            double next=0;Sends(q,door,1.4,.6);for(double t=World.Time+120;q.Sent&&World.Time<t;){if(World.Time>next){next=World.Time+.5;var back=q.Position-TrafficVector.FromAngle(q.Heading)*.95+TrafficVector.FromAngle(q.Heading).Left*.3;if((back-p.Position).Length>.5)Sends(p,back,2,.35);}if(Lies(q))t+=Dt;yield return 0;}
            p.Sent=false;foreach(var _ in Inside_(q,u.House,u.Service==Service.Police?900:240))yield return 0;Well(q);u.Rider=null;Say(u,Word.Delivered);foreach(var _ in Enters(p,u.Car))yield return 0;
        }

        // ---- the traffic past it ----

        private void Flags_()
        {
            World.Flags.Clear();foreach(var u in Units)
            {
                if(u.Load!=null&&u.Hitched)Trails(u);if(u.Load!=null){u.Load.Rest=0;u.Load.Velocity=default;}if(u.Directs&&u.Holds)World.Flags.Add(new TrafficWorld.Flag{At=u.FlagAt,Way=u.FlagWay});
            }
        }

        // ---- somebody goes for somebody ----

        public int Assaults{get;private set;}
        private Person rowdy,target;private double rowUntil,nextRow=300;
        // That one goes up to the other and knocks them down.
        public bool Attacks(Person by,Person to)
        {
            if(rowdy!=null||by==to||!Hails_(by)&&by.Hurt==null||to.Within||to.Doing!=Doing.Walk||to.Crew!=null||by.Crew!=null)return false;Unplan(by);if(to.Act!=Act.None)End(to);rowdy=by;target=to;rowUntil=World.Time+25;by.Hired=true;by.Sent=false;return true;
        }
        private void Rows()
        {
            if(rowdy==null)
            {
                // Rarely, and only where the player may see it.
                if(!Now(200)||World.Time<nextRow)return;nextRow=World.Time+duty.Range(260,620);foreach(var p in People)
                {
                    double d=(p.Position-You).Length;if(d<18||d>70||!Hails_(p)||OnWay(p.Position)||InStreet(p))continue;crowd.Query(p.Position,9,close);foreach(int id in close){var q=People[id];if(q!=p&&Hails_(q)&&!InStreet(q)&&q.Block==p.Block&&(q.Position-p.Position).Length<9&&Attacks(p,q))return;}
                }
                return;
            }
            var a=rowdy;var b=target;if(a.Led!=null||Lies(a)||Lies(b)||b.Within||World.Time>rowUntil){Drops_();return;}var gap=b.Position-a.Position;double l=gap.Length;
            if(l<1.2)
            {
                a.Velocity=default;Assaults++;Hurts(b,5.2,75,a.Position);b.Angry=false;if(!Bump(b,gap*(2.6/Math.Max(l,.1)),a.Position)){b.Doing=Doing.Down;b.Since=0;b.Velocity=gap*(1.6/Math.Max(l,.1));b.Heading=gap.Angle;}b.Angry=false;Harms(a,b,false);foreach(var q in People)if((q.Position-b.Position).Length<20)q.Startle(b.Position,World.Time);Drops_();return;
            }
            if(Now(20)||!a.Sent)Sends(a,b.Position,2.4,.5);
        }
        // Away from there, not running all the time, and then somewhere they feel safe.
        private IEnumerable<int> Flees(Person p,TrafficVector from)
        {
            double until=World.Time+540;int block=p.Block,corner=-1;var gone=0.0;while(World.Time<until&&Sought(p)&&p.Led==null)
            {
                if(Lies(p)||p.Doing==Doing.Aboard){yield return 0;continue;}
                if(gone<130){double best=-1;int pick=0;for(int c=0;c<4;c++){if(c==corner)continue;var at=CornerPoint(block,c,p.Side);double d=(at-from).Length-(at-p.Position).Length*.5+(c==(corner+2)%4&&corner>=0?-60:0);if(d>best){best=d;pick=c;}}corner=pick;var was=p.Position;foreach(var _ in Goes_(p,CornerPoint(block,pick,p.Side),gone<40?2.9:1.5,.9,90)){if(p.Led!=null)yield break;yield return 0;}gone+=Math.Max(8,(p.Position-was).Length);}
                else{p.Facing=(from-p.Position).Angle;foreach(var _ in Pause(1)){if(p.Led!=null)yield break;yield return 0;}}
            }
            if(p.Led!=null)yield break;p.Hired=false;p.Sent=false;p.Path.Clear();if(!Lies(p))Settle(p);
        }
        private void Drops_(){var a=rowdy;rowdy=target=null;if(a==null)return;if(Sought(a)){a.Sent=false;doings.Add(Flees(a,a.Position).GetEnumerator());return;}a.Hired=false;a.Sent=false;a.Path.Clear();if(a.Led==null&&!Lies(a)&&a.Doing!=Doing.Aboard)Settle(a);}

        // ---- a taxi for the player, and their own car brought to them ----

        public enum Ride { Comes, Waits, Rides, There, Gone }
        public sealed class Trip_:Bound{public Ride Now;public TrafficVector At,Goal;internal double Until;public double Metres;internal TrafficVector Last;internal double Closest=1e9,Way=1e9,Asks,Pace=-1;}
        public Trip_ Cab{get;private set;}public Trip_ Valet{get;private set;}
        // The nearest free taxi; null when there is none.
        public Trip_ CallCab(TrafficVector at)
        {
            if(Cab!=null)return Cab;var free=new List<(double D,Car Car)>();foreach(var car in Cars)if(Vacant(car)&&car.Body.Driver.Errand==null&&car.Body.Lane>=0&&(World.Network.Lanes[car.Body.Lane].IsConnector||World.Network.Lanes[car.Body.Lane].Length-car.Body.LaneDistance>45)&&Unseen(car.Body.Position,25))free.Add(((car.Body.Position-at).Length,car));free.Sort((a,b)=>a.D!=b.D?a.D.CompareTo(b.D):a.Car.Body.Id.CompareTo(b.Car.Body.Id));
            // The one that is there first by the way it has to drive.
            Trip_ best=null;double least=1e9;for(int i=0;i<free.Count&&i<8;i++)
            {
                var cab=new Trip_{Car=free[i].Car,At=at,Since=World.Time};if(!Finds(cab,at,60,1.5)&&!FindsRoad(cab,at,70,0)&&!Finds(cab,at,220))continue;var b=cab.Car.Body;double t=b.Lane==cab.Lane?1:World.Router.Find(b.Lane,cab.Lane,way_,true);t+=(World.Network.Lanes[cab.Lane].PointAt(cab.S)-at).Length*.7;if(t<least){least=t;best=cab;}
            }
            if(best==null)return null;best.Car.Called=true;Cab=best;return best;
        }
        public bool BoardCab(TrafficVector goal){var c=Cab;if(c==null||c.Now!=Ride.Waits)return false;c.Goal=goal;c.Now=Ride.Rides;c.Lane=-1;c.Shut.Clear();c.Last=c.Car.Body.Position;c.Since=World.Time;Sets_(c.Car,1.6);return true;}
        // Paid and out, or not wanted any more.
        public void LeaveCab(){var c=Cab;if(c==null)return;Cab=null;c.Now=Ride.Gone;c.Car.Called=false;c.Car.Body.Works=false;var d=c.Car.Body.Driver;if(d==null)return;if(c.Pace>0)d.Personality.SpeedFactor=c.Pace;d.Head(-1);Sets_(c.Car,2.5);}
        // The player would rather be there at once: the picture is dark meanwhile.
        public bool HurryCab()
        {
            var c=Cab;if(c?.Now!=Ride.Rides||c.Car.Loose||c.Car.Body.Driver==null)return false;var b=c.Car.Body;
            bool Room(TrafficVector at){foreach(var o in World.Vehicles)if(o!=b&&!o.Walker&&(o.Position-at).Length<6.3)return false;return true;}
            // At the kerb, else in the lane; when others stand there already, the next place.
            for(int tries=0;tries<12;tries++)
            {
                if(c.Lane<0&&!Finds(c,c.Goal,70)&&!FindsRoad(c,c.Goal,90,0)&&!Finds(c,c.Goal,260)){c.Lane=-1;return false;}
                var l=World.Network.Lanes[c.Lane];TrafficErrand way=null;double was=b.LaneDistance,pace=b.Speed,off=30;b.LaneDistance=b.Speed=0;foreach(var h in Halts(c.Car,l)){double d=Math.Abs(h.Middle-c.S);if(d<off&&Room(h.Stop)){off=d;way=WayTo(h);}}b.LaneDistance=was;b.Speed=pace;
                for(int k=0;k<9&&way==null;k++){double s=c.S+(k%2==0?k:-k-1)*4;if(s>12&&s<l.Length-13&&Room(l.PointAt(s)))way=InLane(l,s);}
                if(way!=null){/* A body would pull it back to where it was. */Retire(c.Car);way.Asked=true;b.Driver.Stands(way);c.Car.Before=b.Position;c.Car.HeadingBefore=b.Heading;return true;}
                c.Shut.Add((c.Lane,(int)(c.S/8)));c.Lane=-1;
            }
            return false;
        }
        // Stops at the next place.
        public void StopCab(){var c=Cab;if(c?.Now!=Ride.Rides)return;c.Goal=c.Car.Body.Position+c.Car.Body.Forward*45;c.Lane=-1;}
        // Their own car, which stands like that, to them. False when nobody can drive it out of there.
        public bool Fetches_(int model,TrafficVector from,double heading,TrafficVector to)
        {
            CannotFetch="busy";if(Own==null||OwnBusy||Valet!=null)return false;CannotFetch="no lane";var b=Own.Body;double eyes=(from-You).Length;bool unseen=eyes>45&&OutOfSight(from)||eyes>260;int pick=-1;double s=0,off=0,least=unseen?60:7;
            foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Length<50||!l.Near(from,least))continue;double at=l.Project(from,out double lateral);var place=l.PointAt(at);double d=(place-from).Length;if(d>=least||!unseen&&(at<8||at>l.Length-22))continue;
                if(!unseen&&TrafficVector.Dot(l.DirectionAt(at),TrafficVector.FromAngle(heading))<.8)continue;least=d;pick=l.Id;s=TrafficMath.Clamp(at,8,l.Length-22);off=lateral;
            }
            if(pick<0)return false;CannotFetch="no room";var lane=World.Network.Lanes[pick];var k=TownFleet.Models[model];if(unseen){bool found=false;for(int i=0;i<12&&!found;i++){double t=TrafficMath.Clamp(s+(i%2==0?i:-i)*4,8,lane.Length-22);bool free=true;foreach(var o in World.Vehicles)if(o!=b&&o!=Player&&!o.Walker&&(o.Position-lane.PointAt(t)).Length<9)free=false;if(free){s=t;found=true;}}if(!found)return false;}
            Mend(Own);Own.Model=model;b.Length=k.Length;b.Width=k.Width;Own.Loose=Own.Left=false;Own.Hidden=false;OwnBusy=true;World.Return(b,pick,s);var who=b.Driver.Personality;who.SpeedFactor=1;who.CrossingMargin=2.2;Own.Who=valet.Look;
            if(!unseen){var way=new List<TrafficVector>{from};way.AddRange(Over(lane,Math.Min(s+3,lane.Length-14),Math.Min(s+13,lane.Length-6),off,0));b.Driver.Stands(new TrafficErrand{Lane=pick,LeaveAt=s-1,BackAt=Math.Min(s+13,lane.Length-6),Stay=1.5,Limit=3,In=new[]{from-TrafficVector.FromAngle(heading)*.5,from},Out=way.ToArray(),Purpose="Stop",Asked=true});}
            Own.Before=b.Position;Own.HeadingBefore=b.Heading;Valet=new Trip_{Car=Own,At=to,Since=World.Time};valet.Ride=Own;valet.Hired=true;valet.Doing=Doing.Aboard;valet.Boarding=-1;return true;
        }
        public string CannotFetch="";
        private IEnumerator<int> hands;
        private void Trips__()
        {
            Rows();Aftermath();if(hands!=null&&!hands.MoveNext())hands=null;
            if(valet!=null&&!valet.Hired&&Now(40)&&Valet==null&&hands==null&&valet.Doing==Doing.Walk&&Unseen(valet.Position,110)&&OutOfSight(valet.Position)&&valet.Led==null){Unplan(valet);valet.Hired=true;valet.Ride=Own;valet.Doing=Doing.Aboard;valet.Boarding=valet.BoardingBefore=-1;valet.Position=valet.Before=Away(158);Register(valet,false);}
            if(!Now(10))return;
            foreach(var t in new[]{Cab,Valet})
            {
                if(t==null)continue;var car=t.Car;if(car.Loose){if(t==Cab){Cab=null;t.Now=Ride.Gone;car.Called=false;}else if(car.Rest>4&&World.Resume(car.Body)){car.Loose=false;t.Lane=-1;}continue;}
                if(t.Now==Ride.Rides){t.Metres+=(car.Body.Position-t.Last).Length;t.Last=car.Body.Position;}
                if(t.Now==Ride.Waits){if(t==Cab&&World.Time>t.Until)LeaveCab();continue;}if(t.Now==Ride.There)continue;
                var goal=t.Now==Ride.Rides?t.Goal:t.At;if(t.Lane<0){if(!Finds(t,goal,60,1.5)&&!(t==Valet&&Finds(t,goal,100,1.5))&&!FindsRoad(t,goal,70,0)&&!Finds(t,goal,260)){t.Shut.Clear();continue;}car.Body.Driver.Head(t.Lane);t.Closest=t.Way=1e9;t.Asks=World.Time;}
                if(car.Body.Driver.Errand==null)
                {
                    // Slowly over the last bit, to get over to the kerb in time.
                    var who=car.Body.Driver.Personality;if(t.Pace<0)t.Pace=who.SpeedFactor;who.SpeedFactor=t.Pace*((World.Network.Lanes[t.Lane].PointAt(t.S)-car.Body.Position).Length<110?.62:1);
                    // The turn is missed and it is a long way round: another place may be nearer now. Far off, where nobody sees it, it starts again from closer by.
                    if(World.Time>=t.Asks&&car.Body.Lane>=0&&car.Body.Lane!=t.Lane)
                    {
                        t.Asks=World.Time+3;double way=World.Router.Find(car.Body.Lane,t.Lane,way_,true);if(t.Now==Ride.Comes&&way>(t==Cab?40:20)&&Nearer_(car,goal,t.Lane,way*.7,t==Cab?130:75)||way>t.Way+30){if(way>t.Way+30)t.Misses++;t.Lane=-1;car.Body.Works=false;continue;}t.Way=Math.Min(t.Way,way);
                    }
                    // Driven past in another lane: from here another place is nearer than once round the block.
                    double off=(World.Network.Lanes[t.Lane].PointAt(t.S)-car.Body.Position).Length;t.Closest=Math.Min(t.Closest,off);if(t.Closest<60&&off>t.Closest+45){t.Shut.Add((t.Lane,(int)(t.S/8)));t.Misses++;t.Lane=-1;car.Body.Works=false;continue;}
                    // Who did not get to the kerb stops where they are; with the car of the player only in the lane on the outside.
                    double walk=62+Math.Min(t.Misses,2)*16;if((t.Misses>0||World.Time>t.Since+50)&&(car.Body.Position-goal).Length<walk&&car.Body.Driver.Free&&car.Body.Lane>=0&&(car.Body.Lane!=t.Lane||car.Body.LaneDistance>t.S-14)){var here=World.Network.Lanes[car.Body.Lane];double s=car.Body.LaneDistance+car.Body.Speed*car.Body.Speed/5+15.5;if(!here.IsConnector&&(t==Cab||here.Right<0)&&s<here.Length-13&&(here.PointAt(s)-goal).Length<walk)car.Body.Driver.Send(InLane(here,s));}
                }
                // Behind something that does not move, such as the car of the player in the street, and near enough: here.
                if(t==Cab&&car.Body.Driver.Errand?.Now!=TrafficErrand.Phase.Stay&&car.Body.Speed<.2&&car.Body.StoppedTime>25&&(car.Body.Position-goal).Length<45)StopsHere(t);
                if(!PullsIn(t,true,out bool missed)){if(missed)t.Lane=-1;car.Body.Works=false;continue;}car.Body.Works=!car.Body.Aside;
                if(t==Cab){t.Now=t.Now==Ride.Rides?Ride.There:Ride.Waits;t.Until=World.Time+100;}else{t.Now=Ride.There;hands=GivesBack(t).GetEnumerator();}
            }
        }
        // Out, and off along the street; from then on the car is the player's again.
        private IEnumerable<int> GivesBack(Trip_ t)
        {
            foreach(var _ in Exits(valet,Own))yield return 0;Own.Out=null;Own.Left=true;foreach(var _ in Goes_(valet,At(Own,-Own.Body.Width*.5-.8,-Own.Body.Length*.5-1.5),1.5,.5,8))yield return 0;foreach(var _ in Goes_(valet,Pavement(At(Own,Own.Body.Width*.5+1.5,-Own.Body.Length*.5-2)),1.5,.6,10))yield return 0;
            valet.Hired=false;valet.Ride=null;valet.Sent=false;Settle(valet);Valet=null;t.Now=Ride.Gone;OwnThere=true;
        }
        // It stands there with nobody in it: the game takes it over and says so with Returned.
        public bool OwnThere;
    }
}
