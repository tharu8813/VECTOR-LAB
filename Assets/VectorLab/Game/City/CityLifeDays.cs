using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What people of the town are out for: a meal, a drink in the evening, shopping, the doctor, the train, a run in the park,
    // or somebody they are to meet. They walk there over the crossings, go in, use what is there, and come out again.
    public sealed partial class CityLife
    {
        public enum Aim { None, Meal, Coffee, Pub, Groceries, Shopping, Doctor, Bank, Metro, Bench, Meet, Run, Home, Work,
            // Through a park; to somebody they know; to look at another street; to a car.
            Stroll, Visit, Sight, Car }
        public enum Load { None, Bag, Box, Pack, Cup }
        // A bicycle, ridden or left somewhere.
        public sealed class Bike{public bool On=true;public TrafficVector At;public double Heading;}
        public sealed partial class Person
        {
            public Aim Aim;
            public Load Load;
            // Inside a house, and how far above the pavement they are: less than 0 on the stairs of a station.
            public bool Within;
            public double Depth,DepthBefore;
            // Until when drink shows in their walk.
            public double Merry=-1;
            public bool Runner;
            public Bike Bike;
            internal Haunt Haunt;
            internal readonly List<int> Kept=new List<int>();
            internal readonly List<Stop_> Stops=new List<Stop_>();
            internal Task<List<List<TrafficVector>>> Ways;
            // The one they are to meet.
            internal Person Mate;
            internal Haunt Goes;
            internal double NextAim;
            // Where they sit in a house.
            internal TrafficVector Chair;
            internal double Raise;
            public bool Eats;
        }
        internal struct Stop_{public int Thing,Row;public Act Do;public double Stay;public bool Eats;}
        // One of the places people go to.
        internal sealed class Haunt
        {
            public SpatialCityVenues.Site Site;public SpatialCityPlaces.Place Shop;public Aim Aim;public int Block,Side;public TrafficVector Door,In,Along;public volatile Field Way;public volatile Indoor House;public int[] Used;
            // For every thing the table it belongs to, as the number of that thing; -1 for seats without one.
            public int[] Table;
            public readonly Dictionary<(int,int),List<TrafficVector>> Known=new Dictionary<(int,int),List<TrafficVector>>();
        }
        private readonly List<Haunt> haunts=new List<Haunt>();
        private TrafficRandom days;
        // How often each of these was carried through.
        public readonly int[] Done=new int[18];
        public int Laden{get;private set;}
        public int Pairs{get;private set;}
        public int Tipplers{get;private set;}
        // Those who went down to the trains, for whoever draws the platform.
        public readonly List<(SpatialCityVenues.Site Site,int Look)> WentDown=new List<(SpatialCityVenues.Site,int)>();
        private bool Evening=>Hour>=17.5||Hour<3.5;
        public bool Tipsy(Person p)=>p.Merry>World.Time;
        private bool Running(Person p)=>p.Runner&&p.Hurt==null&&!p.Within&&p.Aim==Aim.Run&&p.Act==Act.None;
        public const double RidePace=3.7;
        private double PaceOf(Person p)
        {
            if(p.Bike!=null&&p.Bike.On&&p.Hurt==null)return RidePace+p.Look%5*.16;if(p.Trip!=null&&p.Trip.Runs)return 3.6;if(Running(p))return 2.45+p.Look%7*.09;
            double v=p.Pace;if(Tipsy(p))v*=.74;if(p.Load==Load.Box)v*=.88;if(wetness>.3&&!p.Within&&p.Hurt==null)v*=1+.1*wetness;if(p.Within)v=Math.Min(v,p.Pace*.8);return v;
        }

        private static Aim AimOf(SpatialCityVenues.Sort s)
        {
            switch(s)
            {
                case SpatialCityVenues.Sort.Hyper:case SpatialCityVenues.Sort.Market:return Aim.Groceries;case SpatialCityVenues.Sort.Hospital:return Aim.Doctor;case SpatialCityVenues.Sort.Bank:return Aim.Bank;case SpatialCityVenues.Sort.Metro:return Aim.Metro;case SpatialCityVenues.Sort.Fashion:return Aim.Shopping;
                case SpatialCityVenues.Sort.Burger:case SpatialCityVenues.Sort.Terrace:case SpatialCityVenues.Sort.Korean:return Aim.Meal;case SpatialCityVenues.Sort.Cafe:case SpatialCityVenues.Sort.Rooftop:case SpatialCityVenues.Sort.Books:return Aim.Coffee;default:return Aim.None;
            }
        }
        private static Aim AimOf(ShopRooms.Fit f)
        {
            switch(f)
            {
                case ShopRooms.Fit.Food:case ShopRooms.Fit.Snacks:case ShopRooms.Fit.Sushi:return Aim.Meal;
                case ShopRooms.Fit.Cafe:case ShopRooms.Fit.Bakery:return Aim.Coffee;
                case ShopRooms.Fit.Pub:return Aim.Pub;
                case ShopRooms.Fit.Convenience:case ShopRooms.Fit.Mart:return Aim.Groceries;
                case ShopRooms.Fit.Books:case ShopRooms.Fit.Clothes:case ShopRooms.Fit.Flowers:case ShopRooms.Fit.Pharmacy:case ShopRooms.Fit.Optician:
                case ShopRooms.Fit.Stationery:case ShopRooms.Fit.Pet:case ShopRooms.Fit.Electronics:case ShopRooms.Fit.Gym:case ShopRooms.Fit.Photo:
                case ShopRooms.Fit.Music:case ShopRooms.Fit.Hardware:case ShopRooms.Fit.Hair:case ShopRooms.Fit.Laundry:case ShopRooms.Fit.Desk:return Aim.Shopping;
                default:return Aim.None;
            }
        }
        private static TrafficVector Flat(Vector3 v)=>new TrafficVector(v.x,v.z);
        private void LayDays(int seed)
        {
            days=new TrafficRandom(seed+900);LayRoutes();LayGreens();
            foreach(var s in SpatialCityVenues.All)
            {
                var aim=AimOf(s.Sort);if(aim==Aim.None||s.Far)continue;var gap=s.Design.Doors[s.Design.Doors.Length>2?2:0];
                var stairs=s.Sunk?SpatialCityEntrances.Exit(s,1):null;
                haunts.Add(new Haunt{Site=s,Aim=aim,Block=s.Block,Side=s.Side==2?0:s.Side==1?1:s.Side==3?2:3,
                    Door=Flat(stairs?.At(0,-1)??s.At(gap.X,-1.05f)),In=Flat(stairs?.At(0,.4f)??s.At(gap.X,.75f)),Along=Flat(stairs?.Right??s.Right)});if(s.Loose&&SideOf(s.Block,haunts[haunts.Count-1].Door,1e3,out int beside))haunts[haunts.Count-1].Side=beside;
            }
            foreach(var q in SpatialCityPlaces.All)
            {
                if(q.Kind!=SpatialCityPlaces.Kind.Shop||q.Room==null||q.Block<0)continue;var aim=AimOf(q.Room.Fit);if(aim==Aim.None||!SideOf(q.Block,Flat(q.At),7,out int side))continue;
                haunts.Add(new Haunt{Shop=q,Aim=aim,Block=q.Block,Side=side,Door=Flat(q.At),In=Flat(q.At)+Flat(q.Way)*1.75,Along=Flat(q.Way).Left});
            }
            foreach(var p in People){p.NextAim=World.Time+days.Range(0,55);if(p.Friend!=null||p.With!=null||p.Doing==Doing.Aboard)continue;double t=days.Next();if(t<.11){if(!CityLooks.Suit(p.Look))p.Runner=true;}else if(t<.18)p.Bike=new Bike();else if(t<.30)p.Load=days.Next()<.5?Load.Pack:days.Next()<.6?Load.Cup:Load.Bag;}
            LayHomes(seed);Prepare();
        }
        internal Field WayTo(Haunt h)=>h.Way??=Lay(h.Door,h.Block,h.Side);
        private static Indoor HouseOf(Haunt h){if(h.House==null)lock(h.Known)Open(h);return h.House;}
        private static void Open(Haunt h){if(h.House!=null)return;var house=h.Site!=null?new Indoor(h.Site):new Indoor(h.Shop);h.Used=new int[house.Things.Count];h.Table=Tables(house);h.House=house;}
        // Which seats stand at one table: each at the nearest one before it.
        private static int[] Tables(Indoor house)
        {
            var things=house.Things;var of=new int[things.Count];for(int i=0;i<of.Length;i++)
            {
                of[i]=-1;var s=things[i];if(s.What!=ShopRooms.Use.Seat)continue;float best=1.3f*1.3f;for(int k=0;k<things.Count;k++){var t=things[k];if(t.What!=ShopRooms.Use.Table||t.Room!=s.Room)continue;var d=t.At-s.At;if(Math.Abs(d.y)>1.3f)continue;d.y=0;if(d.sqrMagnitude<best&&Vector3.Dot(d,s.Way)>0){best=d.sqrMagnitude;of[i]=k;}}
            }
            // Some have no board of their own in the plan: two who sit face to face share what is between them.
            for(int i=0;i<of.Length;i++){if(of[i]>=0||things[i].What!=ShopRooms.Use.Seat)continue;for(int k=0;k<of.Length;k++){var t=things[k];if(k==i||t.What!=ShopRooms.Use.Seat||t.Room!=things[i].Room||of[k]>=0&&of[k]<of.Length&&things[of[k]].What==ShopRooms.Use.Table)continue;var d=t.At-things[i].At;if(Math.Abs(d.y)>.3f)continue;d.y=0;if(d.magnitude<1.9f&&Vector3.Dot(things[i].Way,t.Way)<-.7f&&Vector3.Dot(d.normalized,things[i].Way)>.7f){of[i]=of[k]=Math.Min(i,k);break;}}}
            return of;
        }
        // Somebody of another party has that table, or the player.
        private bool Occupied(Haunt h,int seat,Person p)
        {
            if(footOut&&(Flat(h.House.Things[seat].At)-footAt).SquareLength<1)return true;
            // In narrow rooms chairs of two tables stand back to back in one place: only one of them can be used.
            var things=h.House.Things;for(int i=0;i<h.Used.Length;i++)if(i!=seat&&h.Used[i]>0&&things[i].What==ShopRooms.Use.Seat&&things[i].Room==things[seat].Room&&(things[i].At-things[seat].At).sqrMagnitude<.45f*.45f)return true;
            int table=h.Table[seat];if(table<0)return false;
            for(int i=0;i<h.Table.Length;i++){if(h.Table[i]!=table)continue;if(footOut&&(Flat(h.House.Things[i].At)-footAt).SquareLength<.6)return true;if(h.Used[i]>0&&!p.Kept.Contains(i)&&!(p.Friend!=null&&p.Friend.Kept.Contains(i)))return true;}return false;
        }
        private volatile bool prepareCancelled;
        public void StopBackgroundWork() => prepareCancelled = true;
        // Rooms and ways take a while to work out. That is done beside the game, before anybody wants to go there; what comes out does not depend on when.
        private void Prepare()
        {
            var plan=SpatialCity.Current;
            var green=greens.ToArray();var all=haunts.ToArray();var doors=homes.ToArray();var desks=works.ToArray();Task.Run(()=>
            {
                bool Cancelled()=>prepareCancelled||SpatialCity.Current!=plan;
                try
                {
                    foreach(var g in green){if(Cancelled())return;Land(g);}
                    foreach(var h in all){if(Cancelled())return;WayTo(h);if(Cancelled())return;lock(h.Known)Open(h);}
                    foreach(var h in doors){if(Cancelled())return;WayTo(h);}
                    foreach(var h in desks){if(Cancelled())return;WayTo(h);}
                }
                // The town may have switched meanwhile; ignore expected cancellation on plan switch, log unexpected failures.
                catch(Exception e)
                {
                    if(Cancelled())return;
#if UNITY_5_3_OR_NEWER
                    UnityEngine.Debug.LogWarning("VECTOR LAB CITY PREPARE | "+e.GetType().Name+": "+e.Message);
#else
                    System.Diagnostics.Debug.WriteLine("VECTOR LAB CITY PREPARE | "+e.GetType().Name+": "+e.Message);
#endif
                }
            });
        }

        // For customers who are drawn only: the shop at a place, its rooms, and a way through them.
        internal Haunt HauntAt(Vector3 at)
        {
            foreach(var h in haunts){if(h.Site!=null){if(at.x>h.Site.X0&&at.x<h.Site.X1&&at.z>h.Site.Z0&&at.z<h.Site.Z1)return h;}else{var b=h.Shop.House;if(at.x>b.X0&&at.x<b.X1&&at.z>b.Z0&&at.z<b.Z1&&(h.Shop.At-at).sqrMagnitude<18*18){var r=h.Shop.Room;var d=at-r.Corner;float a=Vector3.Dot(d,r.Turn(Vector3.right));if(a>-.1f&&a<r.Hi-r.Lo+.1f)return h;}}}
            return null;
        }
        internal static Indoor RoomsOf(Haunt h)=>HouseOf(h);
        internal static Task<List<Vector3>> WayIn(Haunt h,int room,Vector3 from,Vector3 to)=>Task.Run(()=>{lock(h.Known)return h.House.Route(room,from,to);});

        // ---- What they feel like ----

        private Aim Wish(Person p)
        {
            if(p.Hurt!=null&&p.Hurt.Limp>.15)return Aim.Doctor;double h=Hour;bool two=p.With!=null,laden=p.Load!=Load.None&&p.Load!=Load.Cup,wet=wetness>.15;
            double total=0;var pick=Aim.None;void May(Aim a,double weight){if(weight<=0)return;if(a==p.Last)weight*=.2;else if(p.Last==Aim.Meal&&a==Aim.Coffee)weight*=2.4;else if(p.Last==Aim.Shopping&&a==Aim.Coffee)weight*=1.7;total+=weight;if(days.Next()*total<weight)pick=a;}
            if(Pausing(p))May(Aim.Meal,9);
            May(Aim.Meal,h>=11.5&&h<14||h>=17.5&&h<21.5?6.2:h>=7?2.2:.5);
            May(Aim.Coffee,h>=7&&h<10?4.8:h>=12&&h<16?4.2:h>=16&&h<22.5?(wet?4.2:3.2):0);
            May(Aim.Pub,Tipsy(p)||p.Bike!=null?0:h>=19||h<2.5?8.2:h>=17.5||h<3.5?4.2:0);
            if(two)return pick;
            May(Aim.Groceries,laden?0:h>=8&&h<22?(h>=16&&h<20?4.5:3.5):.6);
            May(Aim.Shopping,!laden&&h>=9.5&&h<22?(h>=13&&h<20?4.2:3.2)*(wet?1.25:1):.3);
            May(Aim.Doctor,h>=8.5&&h<19.5?1.0:.1);
            May(Aim.Bank,h>=9&&h<16.5?1.1:0);
            if(p.Bike==null)
            {
                May(Aim.Metro,h>=6.5&&h<9.5||h>=17&&h<20?4.0:h>=5?(wet?3.2:2.6):0);
                double social=.65+.7*p.Side;
                May(Aim.Meet,(h>=10&&h<21.5?(wet?1.4:2.5):.3)*social);
                May(Aim.Bench,wet?0:(h>=8&&h<20.5?3.2:.5)*(2-social));
            }
            return pick;
        }
        private Haunt Pick(Aim aim,TrafficVector from,double reach,Func<Haunt,double> way)
        {
            Haunt pick=null;double total=0;foreach(var h in haunts)
            {
                if(h.Aim!=aim)continue;double d=(h.Door-from).Length;if(d>reach||d<6)continue;
                // Spread visitors across all street shops and avoid piling up in one shop.
                int busy=0;if(h.Used!=null)for(int i=0;i<h.Used.Length;i++)busy+=h.Used[i];
                double weight=(h.Site!=null?1.8:1.3)/(30+d)/(1+busy*.5);total+=weight;if(days.Next()*total<weight)pick=h;
            }
            return pick!=null&&way(pick)<reach*2.2?pick:null;
        }
        // At a corner: off to somewhere, if there is something they want. False when they just walk on.
        private bool Intend(Person p,bool corner)
        {
            if(p.Friend!=null||p.Ride!=null||haunts.Count==0)return false;if(p.Runner&&wetness<.5&&Hour>=5.5&&Hour<23.5&&p.Hurt==null&&Runs(p,corner))return true;
            if(BusRuns.Count>0&&Hour>=5.5&&rides.Next()<.13&&ToBus(p,corner))return true;
            if(World.Time>=p.NextAim||days.Next()<.72){p.NextAim=World.Time+days.Range(10,32);if(Errand(p,corner))return true;}return Wanders(p,corner);
        }
        private bool Errand(Person p,bool corner)
        {
            var aim=Wish(p);if(aim==Aim.None)return false;if(aim==Aim.Bench)return ToStroll(p,corner,true);if(aim==Aim.Meet)return ToMeet(p,corner);
            var h=Pick(aim,p.Position,aim==Aim.Doctor||aim==Aim.Metro?420:260,q=>Far_(p,WayTo(q),corner));if(h==null||!Reserve(p,h))return false;
            if(!Leads(p,WayTo(h),corner)){p.Path.Clear();if(p.With!=null)Free(p.With);Free(p);return false;}p.Aim=aim;Visit(p,h);p.Path.Add(new Goal{P=OutOf(p,h),Home=true});return true;
        }
        private bool Runs(Person p,bool corner)
        {
            // Into the nearest park, or once in a while on to another one.
            Field best=null;double least=560;bool other=days.Next()<.4;foreach(var g in greens)
            {
                if(g.Block.Use==SpatialCity.District.Estate||(Middle(g.Block)-p.Position).Length>600||other&&g.Block.Id==p.Block)continue;for(int s=0;s<4;s++){var f=Mid(g,s);double d=Far_(p,f,corner);if(d<least){least=d;best=f;}}
            }
            if(best==null)return false;if(!Leads(p,best,corner)){p.Path.Clear();return false;}p.Aim=Aim.Run;p.Bend=days.Next()<.5?1:-1;p.Walks=7+days.Index(9);p.Path.Add(new Goal{P=best.At,Roam=true});return true;
        }
        // The door, with the bicycle left beside it.
        private void Visit(Person p,Haunt h)
        {
            var rack=Rack(p,h);if(p.Bike!=null)p.Path.Add(new Goal{P=rack,Do=Act.Lock,Facing=h.Along.Angle,Stay=1.6});
            p.Path.Add(new Goal{P=h.Door,Do=Act.Enter});p.Path.Add(new Goal{P=h.Door,Into=-1});if(p.Bike!=null)p.Path.Add(new Goal{P=rack,Do=Act.Lock,Facing=h.Along.Angle,Stay=1.4});
        }

        // ---- What they will do there ----

        // A free one of these on the ground floor, near another one when that is asked for.
        private int Take(Person p,Haunt h,ShopRooms.Use what,int beside=-1,Predicate<Indoor.Thing> which=null)
        {
            var things=h.House.Things;int pick=-1,seen=0;double best=double.MaxValue;bool shared=what==ShopRooms.Use.Staff||what==ShopRooms.Use.Checkout||what==ShopRooms.Use.Reception;
            for(int i=0;i<things.Count;i++)
            {
                var t=things[i];if(t.Room!=0||t.What!=what||t.Taken||h.Used[i]>=(shared?3:1)||which!=null&&!which(t)||what==ShopRooms.Use.Seat&&Occupied(h,i,p))continue;
                if(beside>=0){double d=(t.At-things[beside].At).sqrMagnitude;if(Vector3.Dot(t.Way,things[beside].Way)>-.5f)d+=3;if(h.Table[beside]>=0?h.Table[i]!=h.Table[beside]:h.Table[i]>=0)d+=400;if(d<best){best=d;pick=i;}}else if(days.Index(++seen)==0)pick=i;
            }
            if(pick>=0){h.Used[pick]++;p.Kept.Add(pick);}return pick;
        }
        private bool Add(Person p,Haunt h,ShopRooms.Use what,double from,double to,Act act=Act.Browse,int beside=-1,bool eats=false)
        {
            int i=Take(p,h,what,beside);if(i<0)return false;p.Stops.Add(new Stop_{Thing=i,Row=h.Used[i]-1,Do=act,Stay=days.Range(from,to),Eats=eats});return true;
        }
        // Chooses what they will use, so that nobody else takes it meanwhile, and has the ways through the rooms worked out.
        private bool Reserve(Person p,Haunt h)
        {
            var q=p.With;if(h.Aim==Aim.Metro){if(q!=null)return false;p.Haunt=h;return true;}
            HouseOf(h);Free(p);bool two=q!=null;p.Haunt=h;if(two){Free(q);q.Haunt=h;q.Path.Clear();}double stay;int seat;
            bool Order(){return Add(p,h,ShopRooms.Use.Kiosk,7,14,Act.Serve)||Add(p,h,ShopRooms.Use.Staff,5,10,Act.Serve)||Add(p,h,ShopRooms.Use.Checkout,5,10,Act.Serve);}
            bool Pay(){return days.Next()<.3&&Add(p,h,ShopRooms.Use.SelfCheckout,8,15,Act.Serve)||Add(p,h,ShopRooms.Use.Checkout,5,10,Act.Serve)||Add(p,h,ShopRooms.Use.Kiosk,6,12,Act.Serve)||Add(p,h,ShopRooms.Use.Staff,4,9,Act.Serve);}
            bool ok=false;switch(h.Aim)
            {
                case Aim.Meal:case Aim.Coffee:case Aim.Pub:
                    if(h.Aim!=Aim.Pub)Order();seat=p.Stops.Count;stay=h.Aim==Aim.Pub?days.Range(30,75):h.Aim==Aim.Meal?days.Range(24,62):days.Range(20,55);
                    ok=Add(p,h,ShopRooms.Use.Seat,stay,stay+.1,Act.Table,-1,true);if(ok&&two)ok=Add(q,h,ShopRooms.Use.Seat,stay+5,stay+7,Act.Table,p.Stops[seat].Thing,true);
                    // No seat for one: something to take along.
                    if(!ok&&!two)ok=p.Stops.Count>0;break;
                case Aim.Groceries:case Aim.Shopping:
                    for(int k=0,n=1+days.Index(h.Site!=null?4:3);k<n;k++)ok|=Add(p,h,ShopRooms.Use.Rack,4,9);
                    if(h.Aim==Aim.Shopping&&h.Shop!=null&&days.Next()<.35)ok|=Add(p,h,ShopRooms.Use.Seat,8,16,Act.Table,-1,false);
                    ok|=Pay();break;
                case Aim.Doctor:
                    ok=Add(p,h,ShopRooms.Use.Reception,5,9,Act.Serve);ok|=Add(p,h,ShopRooms.Use.Seat,12,32,Act.Table);ok|=Add(p,h,ShopRooms.Use.Doctor,14,26,Act.Serve);Add(p,h,ShopRooms.Use.Medicine,4,8,Act.Serve);break;
                case Aim.Bank:
                    if(days.Next()<.35)ok=Add(p,h,ShopRooms.Use.Atm,8,16,Act.Serve);if(!ok){ok=Add(p,h,ShopRooms.Use.Ticket,3,5,Act.Serve);ok|=Add(p,h,ShopRooms.Use.Seat,10,30,Act.Table);ok|=Add(p,h,ShopRooms.Use.Teller,14,30,Act.Serve);}break;
            }
            if(!ok){Free(p);if(two)Free(q);return false;}Work(p,h);if(two)Work(q,h);return true;
        }
        private void Free(Person p){if(p.Haunt?.Used!=null)foreach(int i in p.Kept)p.Haunt.Used[i]--;p.Kept.Clear();p.Stops.Clear();p.Haunt=null;p.Ways=null;}
        // Where somebody stands for a thing, and the way they look then.
        private static Vector3 Before(Indoor.Thing t,int row,out Vector3 way)
        {way=t.What==ShopRooms.Use.Staff?t.Way*-1:t.Way;return t.What==ShopRooms.Use.Staff?t.At+t.Way*(1.35f+row*.75f):t.What==ShopRooms.Use.Seat?t.At:t.At-way*(row*.75f);}
        // The search through a hall takes a while, so it runs beside the game. Its result does not depend on when it is done.
        private static void Work(Person p,Haunt h)
        {
            var stops=p.Stops.ToArray();p.Ways=Task.Run(()=>
            {
                var all=new List<List<TrafficVector>>();lock(h.Known)
                {
                    List<TrafficVector> Leg(int a,int b)
                    {
                        if(h.Known.TryGetValue((a,b),out var known))return known;Vector3 At(int k){if(k>=0)return Before(h.House.Things[k/4],k%4,out _);return h.House.Rooms[0].Corner+new Vector3((float)h.In.X-h.House.Rooms[0].Corner.x,0,(float)h.In.Z-h.House.Rooms[0].Corner.z);}
                        var way=h.House.Route(0,At(a),At(b));List<TrafficVector> list=null;if(way!=null){list=new List<TrafficVector>();foreach(var v in way)list.Add(Flat(v));}h.Known.Add((a,b),list);return list;
                    }
                    int at=-1;foreach(var s in stops){int k=s.Thing*4+Math.Min(3,s.Row);var leg=Leg(at,k);all.Add(leg);if(leg!=null)at=k;}all.Add(at<0?null:Leg(at,-1));
                }
                return all;
            });
        }
        // At the door: all that they do inside goes before the way home.
        private void GoIn(Person p)
        {
            var h=p.Haunt;if(h==null)return;var list=new List<Goal>{new Goal{P=h.In,Into=1}};if(h.Aim==Aim.Metro){Down(p,list);p.Path.InsertRange(0,list);return;}if(h.Aim==Aim.Home||h.Aim==Aim.Work){Through(h,list);p.Path.InsertRange(0,list);return;}
            if(p.Ways==null||p.Ways.IsFaulted){Free(p);return;}
            var ways=p.Ways.Result;for(int i=0;i<p.Stops.Count;i++)
            {
                if(ways[i]==null)continue;var s=p.Stops[i];var t=h.House.Things[s.Thing];Before(t,s.Row,out var way);foreach(var v in ways[i])list.Add(new Goal{P=v,Inside=true});
                var last=list[list.Count-1];last.Do=s.Do;last.Stay=s.Stay;last.Facing=Math.Atan2(way.z,way.x);last.Eats=s.Eats;if(s.Do==Act.Table){last.Chair=Flat(t.At)+Flat(t.Way)*.05;last.Raise=t.At.y-h.House.Rooms[0].Corner.y;}list[list.Count-1]=last;
            }
            var back=ways[ways.Count-1];if(back!=null)foreach(var v in back)list.Add(new Goal{P=v,Inside=true});list.Add(new Goal{P=h.In,Inside=true});p.Path.InsertRange(0,list);
        }
        private void Enter(Person p)
        {
            GoIn(p);var q=p.With;if(q!=null&&q.Haunt==p.Haunt&&q.Haunt!=null&&!q.Within){q.Path.Clear();q.Path.Add(new Goal{P=q.Haunt.Door,Into=-1});q.Path.Add(new Goal{P=q.Haunt.Door+q.Haunt.Along*1.2,Home=true});GoIn(q);q.Path.Insert(0,new Goal{P=q.Haunt.Door});}
        }
        // Through the door, one way or the other.
        private void Pass(Person p,int into)
        {
            p.Within=into>0;if(into>0)return;var aim=p.Haunt?.Aim??Aim.None;p.Depth=0;Free(p);if(aim==Aim.None||aim==Aim.Home||aim==Aim.Work)return;Done[(int)aim]++;p.Last=aim;double t=days.Next();var was=p.Load;
            switch(aim)
            {
                case Aim.Groceries:p.Load=p.Ride!=null||p.Bike!=null||t<.45?Load.Bag:t<.68?Load.Box:t<.92?Load.Pack:Load.None;break;case Aim.Shopping:if(t<.7)p.Load=Load.Bag;break;case Aim.Coffee:if(t<.4&&p.Bike==null&&p.Load==Load.None)p.Load=Load.Cup;break;case Aim.Meal:if(t<.12&&p.Load==Load.None)p.Load=Load.Bag;break;
                case Aim.Pub:if(t<.8||p.Look%2==0){p.Merry=World.Time+days.Range(120,300);Tipplers++;}break;case Aim.Doctor:Well(p);break;
            }
            // Nobody carries the shopping about all day.
            if((p.Load==Load.Box||p.Load==Load.Pack||p.Load==Load.Bag)&&p.Load!=was&&p.Home!=null&&p.Friend==null&&p.With==null&&p.Ride==null&&days.Next()<.7){p.Drop=World.Time+600;p.NextDue=0;}
            p.Carries=p.Load!=Load.None;if(p.Load!=was&&p.Load!=Load.None)Laden++;
        }
        // All plans dropped, when they are taken elsewhere out of sight.
        private void Quit(Person p)
        {
            Free(p);if(p.Within||p.Act==Act.Table||p.Act==Act.Away||p.Act==Act.Await){p.Act=Act.None;p.Seat=p.SeatBefore=0;}p.Within=false;p.Depth=p.DepthBefore=0;p.Aim=Aim.None;p.Load=Load.None;p.Carries=false;p.Merry=-1;p.Goes=null;p.Eats=false;p.Guest=p.Drop=-1;p.Nook=null;if(p.Bike!=null)p.Bike.On=true;
            if(p.Mate!=null){if(p.Mate.Mate==p)p.Mate.Mate=null;p.Mate=null;}
        }
        // The end of an errand: on along the street, together again with whoever came along.
        private void Home(Person p)
        {
            if(p.Friend!=null){p.Path.Clear();p.Aim=Aim.None;return;}
            if(p.With!=null&&p.With.Haunt!=null&&p.Since<1e8){p.Act=Act.Await;p.ActUntil=World.Time+25;p.Facing=(p.With.Haunt.Door-p.Position).Angle;p.Path.Clear();return;}
            p.Aim=Aim.None;p.NextAim=Math.Max(World.Time,Math.Min(p.NextAim,World.Time+9))+days.Range(8,60);
            // Friends who live apart say goodbye some time.
            if(p.With!=null&&!p.With.Within&&p.With.Home!=p.Home&&days.Next()<.4){var q=p.With;Part(q);q.NextAim=World.Time+3;}
            p.Path.Clear();if(!Due(p,false)&&!Intend(p,false))Settle(p);
        }

        // ---- Two who meet ----

        private bool ToMeet(Person p,bool corner)
        {
            var aim=Evening&&days.Next()<.6?Aim.Pub:days.Next()<.5?Aim.Meal:Aim.Coffee;var h=Pick(aim,p.Position,220,q=>Far_(p,WayTo(q),corner));if(h==null)return false;var f=WayTo(h);
            Person mate=null;double least=200;foreach(var q in People){if(q==p||q.Friend!=null||q.With!=null||q.Mate!=null||q.Ride!=null||q.Bike!=null||q.Runner||q.Cab!=null||q.Tours||q.Hub||q.Within||q.Doing!=Doing.Walk||!Easy(q)||q.Hurt!=null||q.Drop>World.Time)continue;double d=(q.Position-h.Door).Length;if(d<least&&Far_(q,f,false)<350){least=d;mate=q;}}
            if(mate==null)return false;mate.Path.Clear();foreach(var q in new[]{p,mate}){q.Goes=h;q.Aim=Aim.Meet;if(!Leads(q,f,q==p&&corner))q.Path.Clear();q.Path.Add(new Goal{P=h.Door+h.Along*(q==p?-1.5:-2.5),Do=Act.Await,Facing=(h.Way.At-h.In).Angle,Stay=80});}
            p.Mate=mate;mate.Mate=p;return true;
        }
        // One of them is there. When the other one waits already they greet each other.
        private void Meets(Person p)
        {
            var q=p.Mate;if(q==null){p.ActUntil=World.Time+4;return;}if(q.Act!=Act.Await)return;
            p.Act=q.Act=Act.Chat;p.Partner=q;q.Partner=p;p.ActUntil=q.ActUntil=World.Time+days.Range(5,9);Chats++;
        }
        // The greeting is over: in they go.
        private void Pair(Person p)
        {
            var q=p.Mate;p.Mate=null;var h=p.Goes;p.Goes=null;if(q==null){Home(p);return;}q.Mate=null;q.Goes=null;p.With=q;q.Friend=p;q.Path.Clear();q.Aim=Aim.None;Pairs++;Done[(int)Aim.Meet]++;p.Path.Clear();
            if(h==null||!Reserve(p,h)){Home(p);return;}p.Aim=h.Aim;Visit(p,h);p.Path.Add(new Goal{P=OutOf(p,h),Home=true});
        }

        // ---- The underground ----

        // Down the steps to the passage, where MetroLife takes over while the player is there to see it.
        private void Down(Person p,List<Goal> list)
        {
            var e=SpatialCityEntrances.Exit(p.Haunt.Site,1);
            list.Add(new Goal{P=Flat(e.At(0,SpatialCityEntrances.End-.35f)),Inside=true,Do=Act.Away,Stay=days.Range(30,110)});
            if(p.Ride!=null)Up(list,p.Haunt.Site);
        }
        private static void Up(List<Goal> list,SpatialCityVenues.Site s)
        {
            list.Add(new Goal{P=Flat(SpatialCityEntrances.Exit(s,1).At(0,.4f)),Inside=true});
        }
        // Up again, at another station for those who came on foot.
        private void Arrives(Person p)
        {
            // Not out of nothing where the player looks.
            if(p.Ride==null&&footOut)foreach(var e in SpatialCityEntrances.All)if(e.Number==1&&(new TrafficVector(e.X,e.Z)-footAt).SquareLength<16*16){p.ActUntil=World.Time+5;return;}
            p.Act=Act.None;if(p.Ride!=null)return;int n=0;Haunt to=null;foreach(var h in haunts)if(h.Aim==Aim.Metro&&(h!=p.Haunt||haunts.Count<2)&&days.Index(++n)==0)to=h;to??=p.Haunt;
            p.Haunt=to;p.Position=p.Before=Flat(SpatialCityEntrances.Exit(to.Site,1).At(0,SpatialCityEntrances.End-.35f));p.Heading=p.HeadingBefore=Flat(SpatialCityEntrances.Exit(to.Site,1).Into*-1).Angle;p.Velocity=default;p.Path.Clear();Up(p.Path,to.Site);p.Path.Add(new Goal{P=to.Door,Into=-1});p.Path.Add(new Goal{P=Line(to.Block,to.Side,to.Door,p.Side),Home=true});p.Within=true;Sink(p);p.DepthBefore=p.Depth;
        }
        // Somebody who came out of the station in front of the player goes on in the street.
        public void ComeUp(TrafficVector at,double heading,int look)
        {
            Person pick=null;
            foreach(var p in People)if(p.Act==Act.Away&&p.Ride==null&&!p.Upstairs){pick=p;break;}
            if(pick==null)
            {
                double farthest=140*140;
                foreach(var p in People)
                {
                    if(p.Ride!=null||p.Hub||p.Tours||p.With!=null||p.Friend!=null||p.Mate!=null||p.Trip!=null||p.Cab!=null||p.Seat>0)continue;
                    if(p.Upstairs){pick=p;break;}
                    double dFoot=footOut?(p.Position-footAt).SquareLength:double.PositiveInfinity,dCar=(p.Position-Player.Position).SquareLength;
                    double near=Math.Min(dFoot,dCar);if(near>farthest){farthest=near;pick=p;}
                }
            }
            if(pick==null)return;
            pick.Act=Act.None;pick.Within=false;pick.Depth=pick.DepthBefore=0;Quit(pick);
            pick.Look=look;pick.Position=pick.Before=at;pick.Heading=pick.HeadingBefore=heading;pick.Velocity=TrafficVector.FromAngle(heading)*pick.Pace;pick.NextAim=World.Time+days.Range(20,60);Settle(pick);
        }
        // How far down the stairs they are.
        private static void Sink(Person p)=>p.Depth=Below(p,p.Position.X,p.Position.Z);
        private static double Below(Person p,double x,double z)
        {
            var s=p.Haunt?.Site;if(!p.Within||s==null||!s.Sunk)return 0;var e=SpatialCityEntrances.Exit(s,1);
            e.Local(x,z,out _,out float ahead);
            return -SpatialCityEntrances.Deep*TrafficMath.Clamp((ahead-SpatialCityEntrances.From)/(SpatialCityEntrances.To-SpatialCityEntrances.From),0,1);
        }

        // The floor somebody has under the feet at that place, over the pavement.
        public double Floor(Person p,double x,double z)=>p.Tours?p.InLift?0:Raised(p,x,z):p.Hub?p.Depth:!p.Within?0:.02+(p.Act==Act.Table?p.Depth:Below(p,x,z));
        // Somebody goes through that door right now; and the shop somebody is on the way into or out of.
        public bool Passes(SpatialCityVenues.Site site,Vector3 door,double reach)
        {var at=Flat(door);foreach(var p in People)if(p.Haunt!=null&&p.Haunt.Site==site&&(p.Position-at).SquareLength<reach*reach&&p.Act!=Act.Away&&p.Act!=Act.Table&&p.Act!=Act.Lock)return true;return false;}
        public int ShopOf(Person p)=>p.Haunt?.Shop!=null?p.Haunt.Shop.Id:-1;

        // ---- One step at a table and at a door ----

        private void AtTable(Person p,bool over)
        {
            double k=p.Seat*p.Seat*(3-2*p.Seat);var way=TrafficVector.FromAngle(p.Facing);var front=p.Chair+way*.22;
            if(p.Seat<=0&&!over)
            {
                // Between the chair and the table first.
                var to=front-p.Position;double d=to.Length;if(d>.05){double v=Math.Min(.75,.15+d*2);p.Velocity=to*(v/d);if(d>.25)Turn(p,to.Angle);else Turn(p,p.Facing);p.Position+=p.Velocity*Dt;p.Stride+=v*Dt/TownPeople.Cycle(v);return;}
                if(footOut&&(footAt-p.Chair).Length<.55){End(p);return;}p.Velocity=default;Turn(p,p.Facing);if(Math.Abs(Math.IEEERemainder(p.Facing-p.Heading,2*Math.PI))>.12)return;
            }
            p.Velocity=default;Turn(p,p.Facing);p.Seat=TrafficMath.Clamp(p.Seat+(over?-Dt/1.2:Dt/1.05),0,1);k=p.Seat*p.Seat*(3-2*p.Seat);p.Position=front+(p.Chair-front)*k;p.Depth=p.Raise*k;
            var q=p.Friend??p.With;double t=World.Time/4.1+p.Look*.41;int part=(int)Math.Floor(t);p.GazeWish=q!=null&&q.Act==Act.Table?t-part<.7?Bearing(p,q.Position):0:t-part<.5?((part*5+p.Look)%5-2)*.3:0;
            if(over&&p.Seat<=0){p.Depth=0;End(p);}
        }
        // For checks: somebody stands in a wall or a shelf.
        public bool InWall(Person p){var h=p.Haunt?.House;return h!=null&&!h.Free(p.Position.X,p.Position.Z,h.Rooms[0].Corner.y,.05)&&(p.Position-p.Haunt.In).Length>1.2&&(p.Position-p.Chair).Length>1.1;}
        // For checks: tables with people who do not belong together, who eats there and where.
        internal List<string> Shared()
        {
            var list=new List<string>();for(int i=0;i<People.Count;i++){var p=People[i];if(p.Act!=Act.Table||!p.Eats||p.Haunt==null)continue;for(int k=i+1;k<People.Count;k++){var q=People[k];if(q.Act!=Act.Table||!q.Eats||q.Haunt!=p.Haunt||q==p.Friend||q==p.With)continue;int own=TableOf(p);if(own>=0&&own==TableOf(q)||(p.Chair-q.Chair).SquareLength<.1)list.Add(FormattableString.Invariant($"{i} and {k} at {p.Chair.X:F1}/{p.Chair.Z:F1}"));}}
            return list;
        }
        private static int TableOf(Person p)
        {int table=-1;double near=1;foreach(int i in p.Kept){var t=p.Haunt.House.Things[i];double d=(Flat(t.At)-p.Chair).SquareLength;if(t.What==ShopRooms.Use.Seat&&d<near){near=d;table=p.Haunt.Table[i];}}return table;}
        private static bool OneTable(Haunt h,TrafficVector a,TrafficVector b)
        {
            // Small tables stand back to back: the seat says which one it is.
            int Of(TrafficVector at){int seat=-1;double near=.5*.5;for(int i=0;i<h.Table.Length;i++){if(h.House.Things[i].What!=ShopRooms.Use.Seat||h.House.Things[i].Room!=0)continue;double d=(Flat(h.House.Things[i].At)-at).SquareLength;if(d<near){near=d;seat=i;}}return seat<0?-1:h.Table[seat];}
            int table=Of(a);return table>=0&&table==Of(b);
        }
        // What the player may not sit down on.
        public bool SeatTaken(Vector3 at)
        {foreach(var p in People)if(p.Act==Act.Table&&((p.Chair-Flat(at)).SquareLength<.12||p.Eats&&p.Haunt?.House!=null&&OneTable(p.Haunt,p.Chair,Flat(at))))return true;return false;}
    }
}
