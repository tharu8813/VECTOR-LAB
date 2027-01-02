using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Everybody lives somewhere, and some work somewhere. They come out of the door of their house in the morning and
    // go in again at night, each at hours of their own, so the streets are full at noon and nearly empty before dawn.
    public sealed partial class CityLife
    {
        public sealed partial class Person
        {
            internal Haunt Home,Work;
            // Hours of the day. Those who work: when that begins and ends, their break, and when they are home again.
            // The others: when they go out and come back, and an hour at home between.
            internal double Starts,Ends,Pause,Rest,Back;
            internal double NextDue;
            // In their house or at work: upstairs, where nobody sees them.
            public bool Upstairs=>Act==Act.Away&&Haunt!=null&&(Haunt.Aim==Aim.Home||Haunt.Aim==Aim.Work);
            public bool Employed=>Work!=null;
            // The doors they come from in the morning and go to.
            public TrafficVector? HomeDoor=>Home?.Door;
            public TrafficVector? WorkDoor=>Work?.Door;
        }
        private readonly List<Haunt> homes=new List<Haunt>(),works=new List<Haunt>();
        private TrafficRandom hours;
        private double hour=15,pace;
        private double hourAt;
        private bool housed;
        // The share of the people who are out of doors by their own plans.
        public double Abroad{get;private set;}=1;
        // The time of the day, which the game sets.
        public double Hour
        {
            get=>hour;
            set
            {
                double jump=Math.Abs(Math.IEEERemainder(value-hour,24));hour=value;if(!housed)return;
                // The clock was set: whoever nobody sees is where they are at that time.
                if(World.Time==0||jump>.4){hourAt=value;pace=0;Rehouse(World.Time==0); ResetStaffClock();}
            }
        }
        private void LayHomes(int seed)
        {
            hours=new TrafficRandom(seed+1300);
            foreach(var q in SpatialCityPlaces.All)
            {
                if(q.Kind!=SpatialCityPlaces.Kind.Shop||q.Room==null||q.Room.Fit!=ShopRooms.Fit.Lobby||q.Block<0||!SideOf(q.Block,Flat(q.At),7,out int side))continue;
                var use=SpatialCity.Blocks[q.Block].Use;bool office=use==SpatialCity.District.Offices||use==SpatialCity.District.Centre&&q.Id%3==0;
                (office?works:homes).Add(new Haunt{Shop=q,Aim=office?Aim.Work:Aim.Home,Block=q.Block,Side=side,Door=Flat(q.At),In=Flat(q.At)+Flat(q.Way)*1.75,Along=Flat(q.Way).Left});
            }
            if(homes.Count==0)return;
            foreach(var p in People)
            {
                if(p.Even)continue;
                if(p.Friend!=null){p.Home=p.Friend.Home;continue;}
                p.Home=homes[hours.Index(homes.Count)];double t=hours.Next();
                if(t<.4&&p.With==null&&!p.Runner){p.Work=Near(works,p.Home.Door,50,280);}
                if(p.Work!=null)
                {
                    // Most begin about nine, a few work at night.
                    bool night=t<.03;p.Starts=night?hours.Range(21,22.5):8+hours.Next()+hours.Next();p.Ends=p.Starts+hours.Range(8.4,9.6);p.Pause=hours.Next()<.78?p.Starts+(night?4.5:0)+(night?0:12-p.Starts+hours.Range(-.2,.7)):-1;
                    double late=hours.Next();p.Back=p.Ends+.4+4.6*late*late;
                }
                else
                {
                    double early=hours.Next(),late=hours.Next();p.Starts=6.4+4*early*Math.Sqrt(early);p.Back=late>.87?hours.Range(24.5,28.6):18.4+5.6*late;p.Rest=hours.Range(10,20);
                }
            }
            housed=true;hourAt=hour;Rehouse(true);
        }
        private Haunt Near(List<Haunt> from,TrafficVector at,double least,double most)
        {
            Haunt pick=null,next=null;int n=0;double best=double.MaxValue;foreach(var h in from){double d=(h.Door-at).Length;if(d>=least&&d<=most&&hours.Index(++n)==0)pick=h;if(d<best&&d>=least){best=d;next=h;}}
            return pick??(best<500?next:null);
        }
        private static double After(double h,double from){double d=(h-from)%24;return d<0?d+24:d;}
        // Where they are by their own plans: at home, at work, or None: out and about. Nobody keeps to the minute, so
        // that people come and go even while the clock stands still.
        private Aim Plans(Person p)
        {
            if(p.Friend!=null)p=p.Friend;if(p.Home==null)return Aim.None;if(p.Drop>World.Time)return Aim.Home;double h=hour+.42*Math.Sin(World.Time/140+p.Look*1.7);
            if(p.Work!=null)
            {
                // The faster the clock, the earlier they set out for the same way.
                double lead=.7+Math.Min(1.8,pace*130),day=After(h,p.Starts-lead);if(day<p.Ends-p.Starts+lead)
                {
                    // Something to eat before or at noon.
                    if(day<.35&&p.Look%2==0||p.Pause>=0&&After(h,p.Pause)<.95)return Aim.None;return Aim.Work;
                }
                return After(h,p.Ends)<p.Back-p.Ends?Aim.None:Aim.Home;
            }
            if(After(h,p.Starts)>p.Back-p.Starts||After(h,p.Rest)<.9)return Aim.Home;return Aim.None;
        }
        private bool Pausing(Person p)=>p.Work!=null&&p.Pause>=0&&After(hour,p.Pause-.4)<1.4;
        // Before the lift at the back of the hall.
        private static TrafficVector Lift(Haunt h){var r=h.Shop.Room;return Flat(r.At((r.Hi-r.Lo)*.5f,r.Depth-.6f));}
        private Haunt Place(Person p,Aim aim)=>aim==Aim.Work?p.Work:aim==Aim.Home?p.Home:null;

        // ---- in and out ----

        // At a corner, or at a door they have come out of: is it time to go to work, or home?
        private bool Due(Person p,bool corner)
        {
            if(!housed||p.Friend!=null||p.Ride!=null||p.Mate!=null||p.Home==null||World.Time<p.NextDue||p.With!=null&&Lies(p.With))return false;var h=Place(p,Plans(p));if(h==null)return false;
            p.NextDue=World.Time+15;// With the shopping not straight back over the crossing they have just used.
            if(p.Drop>World.Time&&double.IsPositiveInfinity(Far_(p,WayTo(h),corner)))return false;int block=p.Block,side=-1;double far;var on=Pavement(p.Position);
            if(!corner){var b=SpatialCity.BlockAt(on.X,on.Z);if(b==null||!SideOf(b.Id,on,1e3,out side))return false;block=b.Id;}
            double Far(Haunt to){var f=WayTo(to);return corner?f.Far[block*4+p.Corner]:Math.Min(f.Far[block*4+side],f.Far[block*4+(side+1)%4]);}
            far=Far(h);if(far>620){Moves(p);h=Place(p,Plans(p));if(h==null||Far(h)>620)return false;}
            // Those who have only met on the way say goodbye here.
            var q=p.With;if(q!=null&&q.Home!=p.Home){Part(q);q.NextAim=World.Time+3;q=null;}
            Free(p);p.Path.Clear();p.Haunt=h;p.Aim=h.Aim;if(q!=null){Free(q);q.Haunt=h;q.Path.Clear();}
            if(corner)Toward(p,p.Path,p.Block,p.Corner,WayTo(h));else
            {
                p.Block=block;p.From=-1;p.On=null;if((on-p.Position).Length>.5)p.Path.Add(new Goal{P=on,OnRoad=true});
                if(!Toward(p,p.Path,block,side,on,WayTo(h))){p.Path.Clear();Free(p);if(q!=null)Free(q);p.Aim=Aim.None;return false;}
            }
            Visit(p,h);p.Path.Add(new Goal{P=OutOf(p,h),Home=true});return true;
        }
        // Another house near the place where they are now; they are somebody from there then.
        private void Moves(Person p)
        {
            var at=p.Position;p.Home=Near(homes,at,30,260)??p.Home;if(p.With!=null)p.With.Home=p.Home;if(p.Work!=null)p.Work=Near(works,p.Home.Door,50,280)??p.Work;
        }
        // Through the hall to the lift, and later out again.
        private static void Through(Haunt h,List<Goal> list)
        {
            var lift=Lift(h);list.Add(new Goal{P=lift,Inside=true,Do=Act.Away,Facing=Flat(h.Shop.Way).Angle,Stay=1e9});list.Add(new Goal{P=h.In,Inside=true});
        }
        private void Indoors(Person p)
        {
            p.Velocity=default;if((steps+p.Look)%20!=0)return;var f=p.Friend;
            if(f!=null){if(f.Upstairs||f.Haunt==p.Haunt&&f.Within&&(f.Position-p.Position).Length<1.1)return;}else if(p.Aim==Aim.Visit?World.Time<p.Guest:Plans(p)==p.Haunt.Aim)return;
            // Not two out of one lift at once.
            foreach(var q in People)if(q.Haunt==p.Haunt&&q!=p&&q.Within&&!q.Upstairs&&(q.Position-p.Position).Length<1.1)return;
            p.Act=Act.None;p.Doing=Doing.Walk;p.Since=0;p.NextDue=0;p.NextAim=World.Time+hours.Range(0,9);p.Heading=p.HeadingBefore=Flat(p.Haunt.Shop.Way).Angle+Math.PI;p.Merry=-1;Well(p);
        }
        // Without the way there: they are upstairs already.
        private void PutIn(Person p,Haunt h)
        {
            var q=p.With;foreach(var who in q!=null?new[]{p,q}:new[]{p})
            {
                if(who.Partner!=null){var o=who.Partner;who.Partner=null;if(o.Partner==who){o.Partner=null;o.Act=Act.None;}}
                Leave(who);if(who.Slot>=0)Register(who,false);who.Act=Act.None;Quit(who);Well(who);who.Seat=who.SeatBefore=0;who.On=null;who.Arrived=-1;who.Stood=null;who.Doing=Doing.Walk;who.Velocity=default;who.Path.Clear();
                who.Haunt=h;who.Aim=h.Aim;who.Within=true;who.Position=who.Before=Lift(h);who.Act=Act.Away;who.ActUntil=double.PositiveInfinity;who.Path.Add(new Goal{P=h.In,Inside=true});who.Path.Add(new Goal{P=h.Door,Into=-1});who.Block=h.Block;
            }
            if(p.Bike!=null){var rack=Rack(p,h);p.Bike.On=false;p.Bike.At=rack;p.Bike.Heading=h.Along.Angle;p.Path.Add(new Goal{P=rack,Do=Act.Lock,Facing=h.Along.Angle,Stay=1.4});}
            p.Path.Add(new Goal{P=OutOf(p,h),Home=true});q?.Path.Add(new Goal{P=h.Door+h.Along*1.2,Home=true});
        }
        private static TrafficVector Rack(Person p,Haunt h)=>h.Door+h.Along*(1.7+p.Look%3*.55);
        private bool Hidden(Person p,bool all)=>all||(p.Position-You).Length>60&&OutOfSight(p.Position);
        private void Rehouse(bool all)
        {
            foreach(var p in People)
            {
                if(p.Staff!=null||p.Tours||p.Hub||p.Cab!=null||p.Friend!=null||p.Home==null||p.Ride!=null||p.Doing==Doing.Aboard||p.Act==Act.Away&&!p.Upstairs)continue;var h=Place(p,Plans(p));if(h!=null&&p.Haunt==h&&p.Upstairs||h==null&&!p.Upstairs)continue;
                if(h!=null){if(Hidden(p,all)&&(p.With==null||Hidden(p.With,all)))PutIn(p,h);continue;}
                // Out already, somewhere in the streets round their house.
                if(!all&&!Hidden(p,false))continue;var q=p.With;int block=p.Haunt.Block;Quit(p);p.Block=block;if(hours.Next()<.6){var b=over[block*4+hours.Index(4)];if(b!=null&&b.Count>0)p.Block=b[hours.Index(b.Count)].To/4;}
                Set(p);p.NextAim=World.Time+hours.Range(0,30);if(!Hidden(p,all))PutIn(p,p.Home);else if(q!=null)Join(q);
            }
            Tide();
        }
        // Once a second: how many are out, and with a fast clock those far away who are late are there at once.
        private void Tides()
        {
            if(!housed||steps%40!=0)return;double gone=Math.IEEERemainder(hour-hourAt,24);hourAt=hour;pace+=(Math.Abs(gone)-pace)*.2;Tide();if(pace<.003)return;
            for(int i=steps/40%6;i<People.Count;i+=6)
            {
                var p=People[i];if(p.Staff!=null||p.Tours||p.Hub||p.Cab!=null||p.Home==null||p.Friend!=null||p.Ride!=null||p.Within||p.Doing!=Doing.Walk||p.Act!=Act.None||p.Mate!=null||p.With!=null&&(p.With.Within||p.With.Doing!=Doing.Walk||p.With.Home!=p.Home)||p.Hurt!=null)continue;
                var h=Place(p,Plans(p));if(h!=null&&(p.Position-You).Length>Seen+70&&(h.Door-You).Length>Seen&&(p.Position-h.Door).Length>40)PutIn(p,h);
            }
        }
        private void Tide(){int n=0,all=0;foreach(var p in People){if(p.Staff!=null||p.Home==null||p.Doing==Doing.Aboard)continue;all++;if(Plans(p)==Aim.None)n++;}Abroad=all>0?n/(double)all:1;}
    }
}
