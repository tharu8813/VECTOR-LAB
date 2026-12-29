using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Those who are at work or on an errand of their own in the street: how they walk where they are sent, get out of a car and
    // back in, the driver who fetches the car of the player, and somebody who goes for somebody else. What the crew of a tow
    // truck does is in CityLifeTowing.
    public sealed partial class CityLife
    {
        // What the hands are doing, for whoever draws them.
        public enum Duty { None, Works, Calls, Protests }
        public sealed partial class Person
        {
            // The truck they belong to by their work.
            public Unit Crew;public Duty Duty;
            // Where they are sent, how near is near enough, how fast.
            internal bool Sent;internal TrafficVector Goto;internal double Reach,Hastes;
            // Drives or drove for the player.
            internal bool Hired;
        }
        // Somebody was hurt: by the player, or by somebody else in the street. Those who stand about notice.
        public void Harms(Person by,Person to,bool car){if(days==null||to.Crew!=null)return;Happens(to.Position,by==null,to,null);}

        // ---- people under orders ----

        // One step of somebody who is on duty, on an errand for the player, or stands and watches. True when that was all.
        private bool Ordered(Person p)
        {
            if(p.Crew==null&&!p.Hired&&p.Watches==null)return false;
            if(p.Doing==Doing.Aboard)
            {
                p.Position=p.Before=Away(160+p.Look%20);var car=p.Hired?p.Ride:p.Crew?.Car;if(car==null||p.Boarding<0||p.Boarding==0&&!p.Leaving)return true;bool wheel=car.Out==p;
                p.Boarding+=(p.Leaving?1:-1)*Dt*CarBoarding.Pace(p.Boarding);
                if(p.Leaving&&p.Boarding>=CarBoarding.End)
                {
                    p.Boarding=p.BoardingBefore=-1;p.Leaving=false;p.Doing=Doing.Walk;p.Position=p.Before=wheel?Door(car):Rear(car);p.Heading=p.HeadingBefore=car.Body.Heading;p.Facing=p.Heading;p.Velocity=default;p.Sent=false;p.Path.Clear();if(!wheel)car.Fare=null;Register(p,true);
                }
                else if(!p.Leaving&&p.Boarding<=0){if(wheel){p.Boarding=p.BoardingBefore=-1;car.Out=null;}else p.Boarding=p.BoardingBefore=0;}
                return true;
            }
            if(Lies(p))return false;
            var before=p.Velocity;if(!p.Within&&Struck(p)){if(p.Doing==Doing.Down){Tumble(p,before,p.Blames.SquareLength>0?default:p.Velocity);p.Duty=Duty.None;}return true;}
            p.Since+=Dt;p.GazeWish=0;p.Act=Act.None;if(p.Seat>0)p.Seat=Math.Max(0,p.Seat-Dt/.6);
            if(p.Watches!=null&&p.Crew==null&&!p.Hired&&!p.Sent)p.Facing=(p.Watches.At-p.Position).Angle;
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
            crowd.Query(p.Position,1.2,close);foreach(int id in close){var o=People[id];if(o==p||o.Within||p==rowdy&&o==target)continue;var gap=p.Position-o.Position;double d=gap.Length;if(d<1&&d>1e-3&&!Lies(o)){wish+=gap*((1-d)*1.1/d);if(TrafficVector.Dot(gap,wish)<0)wish+=wish.Normalized.Left*(-.6*(1-d));}}
            if(Threat(p,out var away)){p.Doing=Doing.Dodge;wish=away;}
            p.Pushed=TrafficMath.Clamp(p.Pushed-Dt,0,6);var own=p.Crew?.Car??p.Ride;bool near=left<2.4;
            Around(Player,p,ref wish,near?.5:.75);standing.Query(p.Position,Reach_,close);foreach(int id in close)if(!(near&&Cars[id]!=own&&last))Around(Cars[id].Body,p,ref wish,Cars[id]==own?.46:.6);
            // They give way to a car that comes to a stop beside them.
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
            double end=-car.Body.Length*.5-1.1,wide=car.Body.Width*.5+.75;bool towed=car.Unit?.Load!=null;if(ahead>car.Body.Length*.4||towed)end=-end;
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
        // So far from that place, on the side they come from.
        private static TrafficVector Beside_(TrafficVector at,TrafficVector from,double gap){var d=from-at;double l=d.Length;return l<gap?from:at+d*(gap/l);}

        // ---- somebody goes for somebody ----

        public int Assaults{get;private set;}
        private Person rowdy,target;private double rowUntil,runs,nextRow=300;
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
            var a=rowdy;var b=target;if(Lies(a)||Lies(b)||b.Within||World.Time>rowUntil){Drops_();return;}var gap=b.Position-a.Position;double l=gap.Length;
            if(l<1.2)
            {
                a.Velocity=default;Assaults++;Hurts(b,5.2,75,a.Position);b.Angry=false;if(!Bump(b,gap*(2.6/Math.Max(l,.1)),a.Position)){b.Doing=Doing.Down;b.Since=0;b.Velocity=gap*(1.6/Math.Max(l,.1));b.Heading=gap.Angle;}b.Angry=false;Harms(a,b,false);runs=World.Time+40;foreach(var q in People)if((q.Position-b.Position).Length<20)q.Startle(b.Position,World.Time);Drops_();return;
            }
            if(Now(20)||!a.Sent)Sends(a,b.Position,2.4,.5);
        }
        // Away from there before anybody can hold them, a street further, and on with their day.
        private IEnumerable<int> Flees(Person p,TrafficVector from)
        {
            for(int turn=0;turn<2&&!Lies(p)&&p.Doing!=Doing.Aboard;turn++)
            {
                // Along the pavement they are on: straight to the corner beyond the houses they would only run against a wall.
                double best=-1e9;int pick=0;for(int c=0;c<4;c++){var at=CornerPoint(p.Block,c,p.Side);double d=(at-from).Length-(at-p.Position).Length*.5;if(Math.Min(Math.Abs(at.X-p.Position.X),Math.Abs(at.Z-p.Position.Z))>8)d-=1e6;if(d>best){best=d;pick=c;}}foreach(var _ in Goes_(p,CornerPoint(p.Block,pick,p.Side),turn==0?2.9:1.6,.9,45))yield return 0;from=p.Position;
            }
            p.Hired=false;p.Sent=false;p.Path.Clear();if(!Lies(p)&&p.Doing!=Doing.Aboard)Settle(p);
        }
        private void Drops_(){var a=rowdy;rowdy=target=null;if(a==null)return;a.Sent=false;if(World.Time<runs&&!Lies(a)){runs=-1;doings.Add(Flees(a,a.Position).GetEnumerator());return;}a.Hired=false;a.Path.Clear();if(!Lies(a)&&a.Doing!=Doing.Aboard)Settle(a);}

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
        // Somewhere else, on the way.
        public bool RedirectCab(TrafficVector goal)
        {
            var c=Cab;if(c==null||c.Now!=Ride.Rides)return false;c.Goal=goal;c.Lane=-1;c.Shut.Clear();c.Misses=0;c.Closest=c.Way=1e9;c.Since=World.Time;c.Car.Body.Works=false;var d=c.Car.Body.Driver;if(d==null)return true;d.GiveUp();var e=d.Errand;
            // It was about to stop, or stands already: on again.
            if(e!=null){e.Stay=1;if(e.Now==TrafficErrand.Phase.Stay)e.Until=World.Time+.5;}return true;
        }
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
            if(Units.Count>0){Rows();Aftermath();}if(hands!=null&&!hands.MoveNext())hands=null;
            if(valet!=null&&!valet.Hired&&Now(40)&&Valet==null&&hands==null&&valet.Doing==Doing.Walk&&Unseen(valet.Position,110)&&OutOfSight(valet.Position)){Unplan(valet);valet.Hired=true;valet.Ride=Own;valet.Doing=Doing.Aboard;valet.Boarding=valet.BoardingBefore=-1;valet.Position=valet.Before=Away(158);Register(valet,false);}
            if(!Now(10))return;
            foreach(var t in new[]{Cab,Valet})
            {
                if(t==null)continue;var car=t.Car;if(car.Loose){if(t==Cab){Cab=null;t.Now=Ride.Gone;car.Called=false;}else if(car.Rest>4&&World.Resume(car.Body)){car.Loose=false;t.Lane=-1;}continue;}
                if(t.Now==Ride.Rides){t.Metres+=(car.Body.Position-t.Last).Length;t.Last=car.Body.Position;}
                if(t.Now==Ride.Waits){if(t==Cab){if((car.Body.Position-You).Length<45)t.Until=Math.Max(t.Until,World.Time+90);else if(World.Time>t.Until)LeaveCab();}continue;}if(t.Now==Ride.There)continue;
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
                if(t.Lane<0)continue;if(!PullsIn(t,true,out bool missed)){if(missed)t.Lane=-1;car.Body.Works=false;continue;}car.Body.Works=!car.Body.Aside;
                if(t==Cab){t.Now=t.Now==Ride.Rides?Ride.There:Ride.Waits;t.Until=World.Time+240;}else{t.Now=Ride.There;hands=GivesBack(t).GetEnumerator();}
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
