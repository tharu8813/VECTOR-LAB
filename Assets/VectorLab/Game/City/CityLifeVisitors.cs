using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Those who have come up to the tower: they stroll about the square and the terrace, sit on the benches, go in, look at what
    // the shop has, ride up with the lift, stand at the windows, and some day take a taxi down again. Nobody stands there for ever.
    public sealed partial class CityLife
    {
        // Something to do up there, for one of them at a time.
        internal sealed class Spot_{public int Zone;public TrafficVector P;public double Facing,From,To;public Act Do;public Person By;}
        public sealed partial class Person
        {
            public bool Tours,InLift;
            // Outside the round road, on the square, in the hall, on the deck.
            public int Zone;
            // The height they stand at.
            public double High;
            internal Spot_ Spot;
            internal int Sees,Berth;
            // 0 on foot, 1 waits for the lift, 2 goes in, 3 rides, 4 comes out.
            internal int Lifts;
            internal double Moved,Closest;
        }
        // The squares one can walk on, as a grid.
        private sealed class Walkable
        {
            public double X0,Z0,Step;public int W,H;public byte[] Cost;private double[] least;private int[] from;private int[] round;private int run;private readonly List<(double F,int At)> heap=new List<(double,int)>();
            public Walkable(double x0,double z0,double x1,double z1,double step,Func<double,double,int> cost){X0=x0;Z0=z0;Step=step;W=(int)((x1-x0)/step)+1;H=(int)((z1-z0)/step)+1;Cost=new byte[W*H];for(int k=0;k<H;k++)for(int i=0;i<W;i++)Cost[i+k*W]=(byte)cost(x0+i*step,z0+k*step);}
            private int Cell(TrafficVector p){int i=(int)Math.Round((p.X-X0)/Step),k=(int)Math.Round((p.Z-Z0)/Step);return i<0||k<0||i>=W||k>=H?-1:i+k*W;}
            private TrafficVector At(int c)=>new TrafficVector(X0+c%W*Step,Z0+c/W*Step);
            public bool Free(TrafficVector p){int c=Cell(p);return c>=0&&Cost[c]>0;}
            private int Near(TrafficVector p)
            {
                int c=Cell(p);if(c>=0&&Cost[c]>0)return c;int ci=(int)Math.Round((p.X-X0)/Step),ck=(int)Math.Round((p.Z-Z0)/Step),best=-1;double least_=1e9;int reach=(int)(3/Step);
                for(int k=Math.Max(0,ck-reach);k<=Math.Min(H-1,ck+reach);k++)for(int i=Math.Max(0,ci-reach);i<=Math.Min(W-1,ci+reach);i++){if(Cost[i+k*W]==0)continue;double d=(i-ci)*(i-ci)+(k-ck)*(k-ck);if(d<least_){least_=d;best=i+k*W;}}return best;
            }
            private void Push(double f,int at){heap.Add((f,at));int i=heap.Count-1;while(i>0){int u=(i-1)/2;if(heap[u].F<=heap[i].F)break;(heap[u],heap[i])=(heap[i],heap[u]);i=u;}}
            private int Pop(){int at=heap[0].At,n=heap.Count-1;heap[0]=heap[n];heap.RemoveAt(n);for(int i=0;;){int a=2*i+1;if(a>=n)break;if(a+1<n&&heap[a+1].F<heap[a].F)a++;if(heap[i].F<=heap[a].F)break;(heap[a],heap[i])=(heap[i],heap[a]);i=a;}return at;}
            // Bends of the way, without its beginning; null when there is none.
            public List<TrafficVector> Find(TrafficVector a,TrafficVector b)
            {
                least??=new double[Cost.Length];from??=new int[Cost.Length];round??=new int[Cost.Length];int s=Near(a),g=Near(b);if(s<0||g<0)return null;run++;heap.Clear();var goal=At(g);round[s]=run;least[s]=0;from[s]=-1;Push(0,s);bool found=false;
                while(heap.Count>0)
                {
                    int c=Pop();if(c==g){found=true;break;}double so=least[c];int ci=c%W,ck=c/W;
                    for(int dk=-1;dk<=1;dk++)for(int di=-1;di<=1;di++)
                    {
                        if(di==0&&dk==0)continue;int i=ci+di,k=ck+dk;if(i<0||k<0||i>=W||k>=H)continue;int n=i+k*W;if(Cost[n]==0||di!=0&&dk!=0&&(Cost[ci+k*W]==0||Cost[i+ck*W]==0))continue;
                        double d=so+(di!=0&&dk!=0?1.4142:1)*Step*Cost[n];if(round[n]==run&&least[n]<=d+1e-9)continue;round[n]=run;least[n]=d;from[n]=c;Push(d+(At(n)-goal).Length,n);
                    }
                }
                if(!found)return null;var cells=new List<int>();for(int c=g;c>=0;c=from[c])cells.Add(c);cells.Reverse();var list=new List<TrafficVector>();int at=0;
                while(at<cells.Count-1){int far=at+1;for(int k=Math.Min(cells.Count-1,at+90);k>at+1;k-=k-at>12?4:1)if(Clear(cells[at],cells[k])){far=k;break;}list.Add(At(cells[far]));at=far;}
                if(list.Count==0)list.Add(goal);if(Cell(b)==g)list[list.Count-1]=b;return list;
            }
            private bool Clear(int a,int b){var p=At(a);var q=At(b);int most=Math.Max(Cost[a],Cost[b]),n=(int)((q-p).Length/(Step*.5))+1;for(int i=0;i<=n;i++){int c=Cell(TrafficVector.Lerp(p,q,i/(double)n));if(c<0||Cost[c]==0||Cost[c]>most)return false;}return true;}
        }
        private sealed class Ground_{public Walkable Out,Hall,Deck;}
        public const int Visiting=30;
        private static TrafficVector Peak=>new TrafficVector(SpatialCityHill.PeakX,SpatialCityHill.PeakZ);
        private TrafficRandom strolls;
        private readonly List<Person> guests=new List<Person>();
        private readonly List<Spot_> sights=new List<Spot_>();
        private readonly List<Crosswalk> overs=new List<Crosswalk>();
        private Task<Ground_> ground;
        private bool awake;
        // Up there by day and in the evening, fewer at night.
        private int Wanted{get{double h=Hour;return h>=9.5&&h<22?Visiting:h>=22&&h<24||h>=7&&h<9.5?Visiting/2:Visiting/6;}}
        // Those who are there, and those on their way up.
        private int Guests{get{int n=guests.Count;foreach(var c in Cars)if(c.Fare!=null&&c.Fare.Top)n++;return n;}}
        public IReadOnlyList<Person> Visitors_=>guests;
        public int Ascents{get;private set;}
        public int Seen_{get;private set;}
        // Where the player's feet are; and until when the game itself moves the lift.
        public double FootHigh;
        public double LiftDriven=-1;
        // Somebody stands in its door.
        public bool LiftHeld{get;private set;}
        private static TrafficVector Tower(double a,double b)=>Flat(SpatialCityTower.At((float)a,(float)b));
        private static double Up(double level)=>SpatialCityTower.Top.y+level;

        private void LayVisitors(int seed,int people)
        {
            calls=new TrafficRandom(seed+1700);if(!SpatialCityHill.Here)return;strolls=new TrafficRandom(seed+1900);
            foreach(double w in new[]{Math.PI+.30,SpatialCityPeak.TerraceTurn}){var way=TrafficVector.FromAngle(w);overs.Add(World.Network.AddCrosswalk(Peak+way*(SpatialCityHill.Island-.75),Peak+way*(SpatialCityHill.Round+.75),2,false));crosswalks.Add(-overs.Count,overs[overs.Count-1]);}
            LaySights();if(people<=0)return;
            for(int i=0;i<Visiting;i++){var p=new Person{Side=strolls.Next(),Pace=strolls.Range(1.0,1.4),Look=7000+i*13,Stride=strolls.Next(),Margin=strolls.Range(1.2,2.2),Tours=true,Sees=strolls.Index(9)};Sleeps(p);People.Add(p);guests.Add(p);}
        }
        private void LaySights()
        {
            void Add(int zone,TrafficVector p,double facing,Act act,double from,double to)=>sights.Add(new Spot_{Zone=zone,P=p,Facing=facing,Do=act,From=from,To=to});
            var end=SpatialCityHill.Points[SpatialCityHill.Points.Length-1];double gate=Math.Atan2(-end.Dz,-end.Dx);var terrace=new TrafficVector(SpatialCityPeak.TerraceX,SpatialCityPeak.TerraceZ);
            for(int i=1;i<14;i+=2){double a=gate+i*Math.PI/7;bool walk=false;foreach(double w in new[]{Math.PI+.30,SpatialCityPeak.TerraceTurn})walk|=Math.Abs(Math.IEEERemainder(a-w,2*Math.PI))<.14;if(walk)continue;var m=Peak+TrafficVector.FromAngle(a)*(19.4+.56);foreach(int s in new[]{-1,1})Add(1,m+TrafficVector.FromAngle(a).Left*(s*.42),a,Act.Sit,25,80);}
            for(int k=-4;k<=4;k++){double a=SpatialCityPeak.TerraceTurn+k*.27;Add(0,terrace+TrafficVector.FromAngle(a)*(SpatialCityPeak.TerraceWide-1),a,Act.View,14,50);}
            foreach(int k in new[]{-1,0,1})Add(0,terrace+TrafficVector.FromAngle(SpatialCityPeak.TerraceTurn+k*2)*1.7,SpatialCityPeak.TerraceTurn+k*.8,Act.View,12,34);
            for(int k=0;k<6;k++){double a=gate+.55+k*1.02;Add(1,Peak+TrafficVector.FromAngle(a)*21.3,a+Math.PI,Act.View,7,18);}
            double Way(double a,double b)=>(Tower(a,b)-Tower(0,0)).Angle;
            foreach(var t in SpatialCityTower.Things)
            {
                if(t.Taken)continue;bool deck=t.At.y>Up(30);int zone=deck?3:2;var at=Flat(t.At);var way=Flat(t.Way);
                if(t.What==ShopRooms.Use.Seat)Add(zone,at+way*.58,way.Angle,Act.Sit,20,70);else if(t.What==ShopRooms.Use.Telescope)Add(3,at,way.Angle,Act.View,12,30);else if(t.What==ShopRooms.Use.Staff)Add(zone,at+way*1.85,way.Angle+Math.PI,Act.Serve,8,18);
            }
            // Along the windows, before the shelves, and round the model of the tower.
            for(int i=0;i<16;i++){double a=i*Math.PI/8;Add(3,Tower(Math.Sin(a)*9.75,-Math.Cos(a)*9.75),Way(Math.Sin(a),-Math.Cos(a)),Act.View,15,45);}
            foreach(var (a,b) in new[]{(-5.9,-.45),(-5.0,-.45),(-7.9,1.75),(-7.1,1.75)})Add(2,Tower(a,b),Way(0,1),Act.Browse,8,22);foreach(var (a,b,f) in new[]{(0.0,5.4,0.0),(1.75,7.2,Math.PI*.5),(-1.75,7.2,-Math.PI*.5)})Add(2,Tower(a,b),Way(-Math.Sin(f),Math.Cos(f)),Act.View,8,20);
        }
        private Task<Ground_> Survey()
        {
            // Those that stand there with nobody in them; taxis come and go.
            var parked=new List<Car>();foreach(var c in Cars)if(c.Owned&&(c.Home-Peak).Length<120)parked.Add(c);var walls=new List<StaticBoxContact>[2];
            for(int f=0;f<2;f++){walls[f]=new List<StaticBoxContact>();float y=(float)Up(f==0?SpatialCityTower.Low:SpatialCityTower.High);SpatialCityTower.Solids(SpatialCityHill.PeakX,SpatialCityHill.PeakZ,16,y,walls[f]);walls[f].RemoveAll(b=>b.Min.y>y+1.8f);}
            return Task.Run(()=>
            {
                var near=new int[64];int Outdoors(double x,double z)
                {
                    var p=new TrafficVector(x,z);double r=(p-Peak).Length;if(r<SpatialCityTower.StepOut+.7||r>SpatialCityHill.Island-.35&&r<SpatialCityHill.Round-.05)return 0;bool road=false;
                    if(r>30){if(SpatialCityPeak.Paved(x,z)>-.75)return 0;road=SpatialCityHill.Edge(x,z,out _,out _)<.1;}
                    int n=solids.Select(x,z,.3f,near);for(int i=0;i<n;i++){var b=solids.Box(near[i]);if(b.Max.y>SpatialCityHill.Top+.45&&b.Min.y<SpatialCityHill.Top+1.8&&FootWorld.Touch(b,p,.3,out _,out _))return 0;}
                    foreach(var c in parked){var d=p-c.Home;if(d.SquareLength>12)continue;var f=TrafficVector.FromAngle(c.HomeHeading);if(Math.Abs(TrafficVector.Dot(d,f))<c.Body.Length*.5+.35&&Math.Abs(TrafficVector.Cross(f,d))<c.Body.Width*.5+.32)return 0;}
                    return road?3:1;
                }
                Walkable Floor(int f)=>new Walkable(Peak.X-11.5,Peak.Z-11.5,Peak.X+11.5,Peak.Z+11.5,.2,(x,z)=>
                {
                    var p=new TrafficVector(x,z);double r=(p-Peak).Length;if(r>(f==0?11.0:10.25))return 0;SpatialCityTower.Local(x,z,out float a,out float b);if(Math.Abs(a)<SpatialCityTower.Core+.3&&Math.Abs(b)<SpatialCityTower.Core+.3)return 0;foreach(var w in walls[f])if(FootWorld.Touch(w,p,.28,out _,out _))return 0;return 1;
                });
                double west=SpatialCityPeak.LotX-SpatialCityPeak.LotHalfX-3.5;return new Ground_{Out=new Walkable(west,Math.Min(SpatialCityPeak.TerraceZ-10.5,SpatialCityPeak.LotZ-29),Peak.X+41,SpatialCityPeak.LotZ+41,.4,Outdoors),Hall=Floor(0),Deck=Floor(1)};
            });
        }
        private Walkable GroundOf(int zone)=>zone<2?ground.Result.Out:zone==2?ground.Result.Hall:ground.Result.Deck;

        // ---- there and not there ----

        private void Sleeps(Person p){if(p.Slot>=0)Register(p,false);Clears(p);p.Doing=Doing.Aboard;p.Position=p.Before=Away(140);p.Velocity=default;}
        private void Clears(Person p){if(p.Spot!=null){if(p.Spot.By==p)p.Spot.By=null;p.Spot=null;}p.Path.Clear();p.Act=Act.None;p.Seat=p.SeatBefore=0;p.Lifts=0;p.InLift=p.Within=false;p.On=null;p.Arrived=-1;p.Lying=0;p.Eats=false;}
        // They leave the hill.
        private void Leaves(Person p){if(!p.Tours)return;Clears(p);p.Tours=false;p.Depth=p.DepthBefore=0;guests.Remove(p);}
        // Just set down up there.
        private void Joins(Person p)
        {
            Quit(p);p.Tours=true;p.Zone=0;p.Spot=null;p.Lifts=0;p.Sees=5+strolls.Index(6);if(!guests.Contains(p))guests.Add(p);Stands_(p);p.DepthBefore=p.Depth;p.Moved=World.Time;p.Closest=1e9;if(!awake)Sleeps(p);
        }
        private void Placed(Person p)
        {
            Spot_ s=null;for(int tries=0;tries<40&&s==null;tries++){var q=sights[strolls.Index(sights.Count)];if(q.By==null&&!(q.Zone<2&&wetness>.15)&&GroundOf(q.Zone).Find(q.P,q.Zone<2?q.Zone==0?overs[0].B:overs[0].A:Tower(0,-3.4)) !=null)s=q;}if(s==null)return;
            Clears(p);p.Spot=s;s.By=p;p.Zone=s.Zone;p.Doing=Doing.Walk;p.Position=p.Before=s.P;p.Heading=p.HeadingBefore=s.Facing;Stands_(p);p.DepthBefore=p.Depth;p.Moved=World.Time;Begin(p,new Goal{P=s.P,Do=s.Do,Facing=s.Facing,Stay=strolls.Range(2,s.To)});
        }
        private void Visitors()
        {
            if(strolls==null)return;double far=(You-Peak).Length;if(ground==null&&far<900)ground=Survey();
            if(!awake&&far<480&&ground!=null&&ground.IsCompleted&&!ground.IsFaulted){awake=true;int n=0;foreach(var p in guests)if(p.Cab==null&&n++<Wanted)Placed(p);}
            else if(awake&&far>560){awake=false;foreach(var p in guests.ToArray()){if(p.Cab!=null)Release(p.Cab);Sleeps(p);}}
            LiftHeld=false;if(awake)foreach(var p in guests)if(p.Lifts==2||p.Lifts==4){SpatialCityTower.Local(p.Position.X,p.Position.Z,out float a,out float b);LiftHeld|=Math.Abs(a)<SpatialCityTower.Gap+.3f&&b<-SpatialCityTower.Car+.35f&&b>-SpatialCityTower.Core-.6f;}
            if(awake&&World.Time>LiftDriven)
            {
                SpatialCityTower.Lift.Step(Dt,LiftHeld);
                foreach(var rider in guests)if(rider.InLift)Stands_(rider);
            }
            if(!Now(40))return;
            if(!awake)
            {
                // Nobody looks: now and then somebody drives down all the same.
                var car=Front();if(car!=null&&guests.Count>0&&calls.Next()<.012){var p=guests[0];int to=Somewhere(new TrafficVector(0,300),0,900);if(to>=0){Take(p,car,to);Leaves(p);p.Doing=Doing.Aboard;p.Boarding=p.BoardingBefore=.01;p.Leaving=false;car.Fare.Now=Ride_.Part.Boards;}}return;
            }
            // By the hour more or fewer, but only where nobody sees them come and go.
            int there=0;Person rests=null;foreach(var p in guests)if(p.Doing==Doing.Aboard){if(p.Cab==null)rests=p;}else there++;bool Unseen_(TrafficVector at)=>(at-You).Length>70&&OutOfSight(at,0);
            if(there<Wanted&&rests!=null){if((You-Peak).Length>70)Placed(rests);}else if(there>Wanted)foreach(var p in guests)if(p.Doing==Doing.Walk&&p.Cab==null&&p.Lifts==0&&Unseen_(p.Position)){Sleeps(p);break;}
        }

        // ---- on their way ----

        private void Stands_(Person p)
        {
            SpatialCityTower.Local(p.Position.X,p.Position.Z,out float a,out float b);double here=SpatialCity.Height(p.Position.X,p.Position.Z,out _,out _);p.High=here+Raised(p,p.Position.X,p.Position.Z);if(p.InLift)p.High=Up(SpatialCityTower.Low+SpatialCityTower.Lift.Rise);p.Depth=p.High-here;p.Within=p.Zone>=2||a*a+b*b<12.9f*12.9f;
        }
        // Above the ground of the hill, at that place on their floor.
        private static double Raised(Person p,double x,double z)
        {
            double dx=x-SpatialCityHill.PeakX,dz=z-SpatialCityHill.PeakZ;if(dx*dx+dz*dz>SpatialCityTower.StepOut*SpatialCityTower.StepOut)return 0;double floor=SpatialCityTower.Floor(x,Up(p.Zone==3?SpatialCityTower.High:SpatialCityTower.Low*.5),z,out _,out _);if(p.Zone==3)floor=Up(SpatialCityTower.High);else if(Math.Abs(floor-Up(SpatialCityTower.Low*.5))>1)floor=Up(SpatialCityTower.Low);
            return double.IsNaN(floor)?0:floor-SpatialCity.Height(x,z,out _,out _);
        }
        private void Strolls(Person p)
        {
            if(p.Lifts>0){Lifts_(p);return;}
            if(p.Path.Count==0){Onward(p);if(p.Path.Count==0){Walkers(p,default);Register(p,false);return;}}
            var goal=p.Path[0];var to=goal.P-p.Position;double left=to.Length;if(left<p.Closest-.05){p.Closest=left;p.Moved=World.Time;}
            if(goal.Gate&&(left<.4||p.Arrived>=0))
            {
                if(!Decide(p,goal))
                {
                    p.Doing=Doing.Wait;p.Moved=World.Time;Walkers(p,default);Turn(p,(p.Path[1].P-p.Position).Angle);Register(p,true,true);
                    if(!p.Within&&Threat(p,out var step)){p.Doing=Doing.Dodge;Walkers(p,step);Firm(p,default);Stands_(p);}
                    return;
                }
                p.Path.RemoveAt(0);p.Closest=1e9;p.Moved=World.Time;p.Doing=Doing.Cross;Register(p,true);return;
            }
            bool last=goal.Do!=Act.None;if(left<(last?.12:goal.Gate?.4:.3)||World.Time>p.Moved+7&&left<1.2)
            {
                p.Path.RemoveAt(0);p.Closest=1e9;p.Moved=World.Time;if(goal.OnRoad)p.On=null;if(goal.Into>=100)p.Zone=goal.Into-100;p.Doing=p.Path.Count>0&&p.Path[0].OnRoad?Doing.Cross:Doing.Walk;if(last){Seen_++;Begin(p,goal);}Register(p,p.Doing==Doing.Cross);return;
            }
            // Held up for long: something else then.
            if(World.Time>p.Moved+14&&!goal.OnRoad){p.Moved=World.Time;p.Closest=1e9;if(p.Cab!=null)Release(p.Cab);Drops(p);p.Path.Clear();return;}
            p.Doing=goal.OnRoad?Doing.Cross:Doing.Walk;
            if(p.Zone<2&&!p.Within)
            {
                LookRound(p);
                if(Threat(p,out var away))
                {
                    p.Doing=Doing.Dodge;Around(Player,p,ref away);Walkers(p,away);Firm(p,default);Beside(Player,p);Stands_(p);Register(p,true);return;
                }
            }
            double pace=PaceOf(p);if(last)pace=Math.Min(pace,.35+left*1.6);var wish=to*(1/Math.Max(left,1e-6))*pace;if(goal.OnRoad){wish*=1.15;if(p.On!=null&&Hold(p))wish=default;}
            if(p.Zone<2&&!p.Within)Around(Player,p,ref wish);
            var aside=Aside(p,wish);
            if(p.Path.Count>0&&goal.Into==0&&!goal.OnRoad&&GroundOf(p.Zone).Free(p.Position))
            {
                var stepTo=wish+aside;
                if(stepTo.SquareLength>1e-6&&!GroundOf(p.Zone).Free(p.Position+stepTo.Normalized*.32))
                {
                    if(aside.SquareLength>1e-6&&GroundOf(p.Zone).Free(p.Position+aside.Normalized*.32))wish*=.3;
                    else if(wish.SquareLength>1e-6&&GroundOf(p.Zone).Free(p.Position+wish.Normalized*.32))aside=default;
                    else {wish*=.25;aside=default;}
                }
            }
            Walkers(p,wish+aside);
            if(!goal.OnRoad&&goal.Into==0)SeparateTower(p);
            if(p.Zone<2&&!p.Within)Beside(Player,p);Stands_(p);Register(p,goal.OnRoad);
        }
        // Past the others on the same floor, and past the player.
        private TrafficVector Aside(Person p,TrafficVector wish)
        {
            var aside=default(TrafficVector);var dir=wish.SquareLength>1e-6?wish.Normalized:TrafficVector.FromAngle(p.Heading);
            void Past(TrafficVector at,double room)
            {
                var gap=p.Position-at;double d=gap.Length;if(d>room||d<1e-3)return;
                aside+=gap*((room-d)*1.85/d);
                if(TrafficVector.Dot(gap,dir)<0)
                {
                    double side=TrafficVector.Cross(dir,gap)>=0?1:-1;
                    aside+=dir.Left*(side*.95*(room-d));
                }
            }
            crowd.Query(p.Position,1.25,close);foreach(int id in close){var o=People[id];if(o==p||o.Doing==Doing.Aboard||o.Tours&&Math.Abs(o.High-p.High)>1.2)continue;Past(o.Position,1.02);}
            if(footOut&&Math.Abs(FootHigh-p.High)<1.2)Past(footAt,1.15);
            double a=aside.Length;return a>1.15?aside*(1.15/a):aside;
        }
        // Keeps tower visitors from walking through each other or pinning the player.
        private void SeparateTower(Person p)
        {
            if(p.Doing==Doing.Aboard||p.Seat>.2)return;
            var push=default(TrafficVector);
            double minPeer=p.InLift?.50:.62;
            crowd.Query(p.Position,.95,close);
            foreach(int id in close)
            {
                var o=People[id];
                if(o==p||o.Doing==Doing.Aboard||o.Tours&&Math.Abs(o.High-p.High)>1.2)continue;
                var gap=p.Position-o.Position;double d=gap.Length;
                if(d>=minPeer)continue;
                var away=d>1e-4?gap*(1/d):TrafficVector.FromAngle(p.Look*.73);
                push+=away*Math.Min((minPeer-d)*.55,.07);
            }
            if(footOut&&Math.Abs(FootHigh-p.High)<1.2)
            {
                double minPlayer=p.InLift?.72:.66;
                var gap=p.Position-footAt;double d=gap.Length;
                if(d<minPlayer&&d>1e-4)push+=gap*(Math.Min((minPlayer-d)*.8,.10)/d);
            }
            double len=push.Length;if(len<1e-4)return;
            if(len>.12)push*=.12/len;
            var next=p.Position+push;
            if(p.InLift)
            {
                SpatialCityTower.Local(next.X,next.Z,out float a,out float b);
                const float lim=SpatialCityTower.Car-.38f;
                a=Mathf.Clamp(a,-lim,lim);b=Mathf.Clamp(b,-lim,lim);
                p.Position=Tower(a,b);
            }
            else if(ground!=null&&ground.IsCompleted&&!ground.IsFaulted&&GroundOf(p.Zone).Free(next))
            {
                p.Position=next;
            }
        }
        private void Drops(Person p){if(p.Spot!=null&&p.Spot.By==p)p.Spot.By=null;p.Spot=null;}
        // The next stretch towards what they want, or something new to want.
        private void Onward(Person p)
        {
            p.Moved=World.Time;p.Closest=1e9;
            if(p.Spot!=null&&p.Zone==p.Spot.Zone&&(p.Position-p.Spot.P).Length<.7&&p.Cab==null)Drops(p);
            if(p.Spot==null)
            {
                p.Sees--;if(p.Sees<0&&p.Zone<2&&wetness<.8)
                {
                    var car=Front();int to=car==null?-1:Somewhere(new TrafficVector(0,300),0,900);if(to>=0){Take(p,car,to);var f=TrafficVector.FromAngle(car.Body.Heading);p.Spot=new Spot_{Zone=0,P=Rear(car)-f.Left*.75,Facing=car.Body.Heading,Do=Act.View,From=1,To=2,By=p};}
                }
                if(p.Spot==null){p.Spot=Choose_(p);if(p.Spot==null)return;p.Spot.By=p;}
            }
            int z=p.Zone,goal=p.Spot.Zone;bool ok;
            if(z==goal)
            {
                var target=p.Spot.P;double facing=p.Spot.Facing;
                if(p.Spot.Do==Act.View||p.Spot.Do==Act.Browse)
                {
                    var dir=TrafficVector.FromAngle(facing);
                    double lat=(p.Side-.5)*.64,fwd=((p.Look%7)-3)*.05;
                    var varied=target+dir.Left*lat+dir*fwd;
                    if(GroundOf(z).Free(varied))target=varied;
                    facing+=((p.Look%9)-4)*.045;
                }
                ok=Walk_(p,target);if(ok)p.Path[p.Path.Count-1]=new Goal{P=target,Do=p.Spot.Do,Facing=facing,Stay=strolls.Range(p.Spot.From,p.Spot.To)};
            }
            else if(z<2&&goal<2)
            {
                Crosswalk over=null;double best=1e9;foreach(var w in overs){double d=(w.A-(z==1?p.Position:p.Spot.P)).Length+(w.B-(z==1?p.Spot.P:p.Position)).Length;if(d<best){best=d;over=w;}}Over_(over);
            }
            else if(z==0)Over_((overs[0].B-p.Position).SquareLength<(overs[1].B-p.Position).SquareLength?overs[0]:overs[1]);
            else if(z==1){ok=Walk_(p,Tower(Lane_(p)*1.2,-15.7));if(ok){p.Path.Add(new Goal{P=Tower(Lane_(p),-12.4)});p.Path.Add(new Goal{P=Tower(Lane_(p),-10.2),Into=102});}}
            else if(goal<2&&z==2){ok=Walk_(p,Tower(Lane_(p),-10.2));if(ok){p.Path.Add(new Goal{P=Tower(Lane_(p),-12.4),Into=101});p.Path.Add(new Goal{P=Tower(Lane_(p)*1.2,-15.7),Into=101});}}
            else{ok=Walk_(p,Wait_(p));if(ok){p.Lifts=1;p.Since=0;}}
            if(!ok){if(p.Cab!=null)Release(p.Cab);Drops(p);}
            void Over_(Crosswalk w){var a=z==1?w.A:w.B;var b=z==1?w.B:w.A;var across=w.Way.Left*((p.Look%5-2)*.45);ok=Walk_(p,a+across);if(!ok)return;p.Path[p.Path.Count-1]=new Goal{P=a+across,Gate=true,Over=w};p.Path.Add(new Goal{P=b+across,OnRoad=true,Into=z==1?100:101});}
        }
        private static double Lane_(Person p)=>(p.Side-.5)*1.1;
        private bool Walk_(Person p,TrafficVector to)
        {var way=GroundOf(p.Zone).Find(p.Position,to);if(way==null)return false;foreach(var q in way)p.Path.Add(new Goal{P=q});return true;}
        private Spot_ Choose_(Person p)
        {
            for(int tries=0;tries<14;tries++)
            {
                double t=strolls.Next();bool wet=wetness>.15;int zone=p.Zone<2?t<(wet?0:.32)?0:t<(wet?0:.55)?1:t<.70?2:3:p.Zone==2?t<.38?2:t<(wet?1:.76)?3:t<.88?0:1:t<.70?3:t<(wet?1:.80)?2:t<.92?0:1;
                Spot_ pick=null;int n=0;foreach(var s in sights)if(s.Zone==zone&&s.By==null&&(s.P-p.Position).Length>1&&(!footOut||(s.P-footAt).Length>1.2)&&strolls.Index(++n)==0)pick=s;if(pick!=null)return pick;
            }
            return null;
        }

        // ---- with the lift ----

        // Before its doors, a little to the side of those who come out, with organic personal variation.
        private TrafficVector Wait_(Person p)
        {
            int n=0;foreach(var q in guests)if(q!=p&&q.Lifts==1&&q.Zone==p.Zone)n++;
            double jA=(p.Side-.5)*.64,jB=(((p.Look%7)-3)/3.0)*.26;
            double side=(n%2==0?-1:1)*(1.05+.42*(n/2))+jA,back=-SpatialCityTower.Core-1.30-.34*(n/2)+jB;
            var varied=Tower(side,back);
            if(ground!=null&&ground.IsCompleted&&!ground.IsFaulted&&GroundOf(p.Zone).Free(varied))return varied;
            return Tower((n%2==0?-1:1)*(1.05+.45*(n/2)),-SpatialCityTower.Core-1.25-.3*(n/2));
        }
        private static readonly (double A,double B)[] Berths={(-.78,.72),(.78,.72),(-.78,-.18),(.78,-.18)};
        private static (double A,double B) BerthOf(Person p,int i)
        {
            var base_=Berths[i];
            double jA=(p.Side-.5)*.30,jB=(((p.Look%7)-3)/3.0)*.18;
            const double lim=SpatialCityTower.Car-.44;
            return (TrafficMath.Clamp(base_.A+jA,-lim,lim),TrafficMath.Clamp(base_.B+jB,-lim,lim));
        }
        private bool PlayerInLift(Person p,out float pa,out float pb)
        {
            pa=pb=0;
            if(!footOut||Math.Abs(FootHigh-p.High)>1.5)return false;
            SpatialCityTower.Local(footAt.X,footAt.Z,out pa,out pb);
            return Math.Abs(pa)<SpatialCityTower.Core&&pb>-SpatialCityTower.Core&&pb<SpatialCityTower.Core;
        }
        private void Lifts_(Person p)
        {
            var lift=SpatialCityTower.Lift;int here=p.Zone-2;SpatialCityTower.Local(p.Position.X,p.Position.Z,out float a,out float b);var out_=Tower(0,-1).Angle_(Tower(0,0));p.Doing=Doing.Walk;var wish=default(TrafficVector);
            TrafficVector To(double x,double z,double pace=1.05){var d=Tower(x,z)-p.Position;double l=d.Length;return l<.02?default:d*(Math.Min(pace,l*3)/l);}
            if(p.Lifts==1)
            {
                if(p.Path.Count>0)
                {
                    var goal=p.Path[0].P-p.Position;double l=goal.Length;if(l<.25||World.Time>p.Moved+9){p.Path.RemoveAt(0);p.Moved=World.Time;}else wish=goal*(PaceOf(p)/l);Walkers(p,wish+Aside(p,wish)*.7);SeparateTower(p);
                }
                else
                {
                    Walkers(p,default,false);
                    double faceOff=((p.Look%7)-3)*.07;
                    Turn(p,(Tower(0,-SpatialCityTower.Core)-p.Position).Angle+faceOff);
                    SeparateTower(p);
                    bool comes=false;int full=0;foreach(var q in guests){comes|=q.Lifts==4;if(q.Lifts==2||q.Lifts==3)full++;}
                    int cap=PlayerInLift(p,out _,out _)?2:3;
                    if(lift.Here==here&&lift.Door>.85&&!comes&&full<cap)
                    {
                        if(p.Since<=0)p.Since=World.Time+.12+.42*p.Side;
                        if(World.Time>=p.Since&&Takes(p)){p.Lifts=2;p.Moved=World.Time;p.Since=0;}
                    }
                    else
                    {
                        p.Since=0;
                        if(lift.Here>=0&&lift.Door<=0&&lift.Goal==lift.Here&&(full==0||lift.Here==here)&&World.Time>p.Moved+1.2){lift.Press(here);p.Moved=World.Time;}
                    }
                }
            }
            else if(p.Lifts==2)
            {
                var berth=BerthOf(p,p.Berth);if(b<-SpatialCityTower.Core-.25&&lift.Door<.6){p.Lifts=1;p.Moved=World.Time;p.Path.Clear();}
                double doorLane=(p.Side-.5)*.34;
                bool lines=Math.Abs(a-doorLane)<.28;
                wish=b<-SpatialCityTower.Core-.3&&!lines?To(doorLane,-SpatialCityTower.Core-.55):b<-SpatialCityTower.Car+.15?To(doorLane,-SpatialCityTower.Car+.42):To(berth.A,berth.B,.82);
                bool playerIn=PlayerInLift(p,out float pa,out float pb);
                if(playerIn&&b>-SpatialCityTower.Car+.25&&(p.Position-footAt).Length<1.05&&World.Time>p.Moved+1.8)
                {
                    p.Lifts=3;p.Moved=World.Time;
                }
                else if(wish.Length<.05&&!lines||b>-SpatialCityTower.Car&&(Tower(berth.A,berth.B)-p.Position).Length<.12)
                {
                    p.Lifts=3;p.Moved=World.Time;
                }
                Walkers(p,wish+Aside(p,wish)*.45);SpatialCityTower.Local(p.Position.X,p.Position.Z,out a,out b);p.InLift=b>-SpatialCityTower.Core;
                SeparateTower(p);
            }
            else if(p.Lifts==3)
            {
                var yieldVel=default(TrafficVector);
                if(PlayerInLift(p,out float pa,out float pb))
                {
                    // Never trap the player in a corner: step aside toward the opposite side of the cabin.
                    double da=a-pa,db=b-pb,dist=Math.Sqrt(da*da+db*db);
                    bool blocksExit=pb>-0.25&&b<pb+.15&&Math.Abs(a-pa)<.92;
                    if(dist<1.12||blocksExit)
                    {
                        double targetA=pa<=0?.78:-.78;
                        double targetB=pb>0?-.32:.62;
                        yieldVel=To(targetA,targetB,.75);
                    }
                }
                if(yieldVel.SquareLength>.01)
                {
                    Walkers(p,yieldVel);
                    SpatialCityTower.Local(p.Position.X,p.Position.Z,out a,out b);
                    const float lim=SpatialCityTower.Car-.38f;
                    a=Mathf.Clamp(a,-lim,lim);b=Mathf.Clamp(b,-lim,lim);
                    p.Position=Tower(a,b);
                }
                else
                {
                    Walkers(p,default,false);
                    Turn(p,out_+((p.Look%7)-3)*.08);
                }
                SeparateTower(p);
                int to=p.Spot==null||p.Spot.Zone<3?0:1;if(p.Spot==null)to=1-here;
                if(lift.Here==to&&lift.Passes){bool first=true;foreach(var q in guests)if(q.Lifts==4||q.Lifts==3&&q!=p&&Berths[q.Berth].B<Berths[p.Berth].B)first=false;if(first){p.Lifts=4;p.Moved=World.Time;p.Zone=to+2;Ascents++;}}
                else if(lift.Here>=0&&lift.Goal==lift.Here&&lift.Here!=to&&World.Time>p.Moved+1.6){bool more=false;foreach(var q in guests)more|=q.Lifts==2||q.Lifts==4;if(!more){if(lift.Door>=1||lift.Door<=0)lift.Press(to);p.Moved=World.Time;}}
            }
            else
            {
                double exitLane=(p.Side-.5)*.38;
                wish=b>-SpatialCityTower.Car+.45?To(exitLane,-SpatialCityTower.Car+.38):To(exitLane*1.8,-SpatialCityTower.Core-1.5);
                Walkers(p,wish+Aside(p,wish)*(b<-SpatialCityTower.Core-.4?.6:.35));
                SpatialCityTower.Local(p.Position.X,p.Position.Z,out a,out b);if(b<-SpatialCityTower.Core)p.InLift=false;
                SeparateTower(p);
                if(b<-SpatialCityTower.Core-1.1){p.Lifts=0;p.InLift=false;p.Path.Clear();p.Moved=World.Time;p.Closest=1e9;}
            }
            Stands_(p);Register(p,false);
        }
        private bool Takes(Person p)
        {
            bool playerIn=PlayerInLift(p,out float pa,out float pb);
            int best=-1;double bestScore=-1e9;
            for(int i=0;i<Berths.Length;i++)
            {
                var berth=BerthOf(p,i);var pos=Tower(berth.A,berth.B);
                bool taken=false;
                foreach(var q in guests)taken|=q!=p&&(q.Lifts==2||q.Lifts==3)&&q.Berth==i;
                if(taken)continue;
                if(playerIn)
                {
                    double dPlayer=(pos-footAt).Length;
                    bool blocksExit=pb>-0.25&&berth.B<pb+.15&&Math.Abs(berth.A-pa)<.92;
                    if(dPlayer<1.08||blocksExit)continue;
                    double score=dPlayer+(Math.Sign(berth.A)!=Math.Sign(pa)?.6:0);
                    if(score>bestScore){bestScore=score;best=i;}
                }
                else
                {
                    double score=((i+p.Look)%Berths.Length)*.15+berth.B*.25;
                    if(score>bestScore){bestScore=score;best=i;}
                }
            }
            if(best<0)return false;
            p.Berth=best;return true;
        }
    }
    internal static class TowerWays{public static double Angle_(this TrafficVector to,TrafficVector from)=>(to-from).Angle;}
}
