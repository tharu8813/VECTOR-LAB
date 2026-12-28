using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Nobody walks for nothing: whoever has no errand strolls through a park, calls on somebody, or goes to look at another
    // part of the town. Across the green they go as they like, over the grass and between the trees.
    public sealed partial class CityLife
    {
        public sealed partial class Person
        {
            // How many places in the park they still want to see, and which way round a runner goes.
            internal int Walks,Bend=1;
            // Until when they stay with whoever they call on, and until when they want to bring home what they carry.
            internal double Guest=-1,Drop=-1;
            // What they did last.
            internal Aim Last;
            // Where two who talk stand, out of the way of the others.
            public TrafficVector? Nook;
        }
        public int Strolls_{get;private set;}
        public int Calls_{get;private set;}
        public int Joined{get;private set;}

        // ---- ways that begin anywhere ----

        // Out for nothing in particular, so that something else can come up.
        private static bool Easy(Person p)=>p.Haunt==null&&p.Mate==null&&p.Taken<0&&p.Act==Act.None&&p.Path.Count>0&&p.Path[0].Plain&&(p.Aim==Aim.Sight||p.Aim==Aim.None&&p.Path.Count==1);
        // Out in the street and not there yet: would rather ride than walk on.
        private static bool Willing(Person p)
        {
            if(Easy(p))return true;if(p.Haunt==null||p.Within||p.Mate!=null||p.Taken>=0||p.Act!=Act.None||p.Path.Count==0||!p.Path[0].Plain||p.Aim==Aim.Work||p.Aim==Aim.Home&&p.Drop<0)return false;
            foreach(var g in p.Path)if(g.Do==Act.Enter)return true;return false;
        }
        private void Unplan(Person p){Free(p);Leave(p);p.Path.Clear();p.Aim=Aim.None;p.Guest=p.Drop=-1;}
        // The corner by which somebody who stands beside a block sets out.
        private bool Starts(Person p,Field f,out int block,out int side,out int corner,out double far)
        {
            side=corner=block=-1;far=double.PositiveInfinity;var on=Pavement(p.Position);var b=SpatialCity.BlockAt(on.X,on.Z);if(b==null||!SideOf(b.Id,on,1e3,out side))return false;block=b.Id;
            if(block==f.Block&&side==f.Side){far=(f.At-on).Length;return true;}
            foreach(int c in new[]{side,(side+1)%4}){double d=(CornerPoint(block,c,.5)-on).Length+f.Far[block*4+c];if(d<far){far=d;corner=c;}}
            return corner>=0;
        }
        // How far it is; no way at all where they would have to turn back over the crossing they have just used.
        private double Far_(Person p,Field f,bool corner)
        {
            if(corner)return Backwards(p,f)?double.PositiveInfinity:f.Far[p.Block*4+p.Corner];if(!Starts(p,f,out int block,out _,out int c,out double far))return double.PositiveInfinity;if(c<0)return far;
            var (was,at,from)=(p.Block,p.Corner,p.From);p.Block=block;p.Corner=c;p.From=-1;bool back=Backwards(p,f);(p.Block,p.Corner,p.From)=(was,at,from);return back?double.PositiveInfinity:far;
        }
        private bool Leads(Person p,Field f,bool corner)
        {
            if(corner){Toward(p,p.Path,p.Block,p.Corner,f);return true;}if(!Starts(p,f,out int block,out int side,out int c,out _))return false;
            var on=Pavement(p.Position);p.Block=block;if(c>=0)p.Corner=c;p.From=-1;p.On=null;if((on-p.Position).Length>.5)p.Path.Add(new Goal{P=on,OnRoad=true});return Toward(p,p.Path,block,side,on,f);
        }
        // Those who still walk along without knowing where to think of something.
        private void Thinks(Person p)
        {
            if(p.Trip!=null||p.Aim!=Aim.None||days==null||haunts.Count==0||(steps+p.Look)%120!=0||p.Friend!=null||p.Ride!=null||p.Cab!=null||p.Within||p.Mate!=null||p.Aids!=null||p.Hurt!=null||p.Doing!=Doing.Walk||p.Path.Count!=1||!p.Path[0].Plain||SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>-.5||p.With!=null&&(p.With.Within||p.With.Haunt!=null))return;
            var was=p.Path[0];var (block,corner,way,from)=(p.Block,p.Corner,p.Way,p.From);p.Path.Clear();if(Due(p,false)||Intend(p,false))return;(p.Block,p.Corner,p.Way,p.From)=(block,corner,way,from);p.Path.Clear();p.Path.Add(was);
        }

        // ---- without an errand ----

        private bool Wanders(Person p,bool corner)
        {
            double t=days.Next(),h=Hour;if(p.Bike==null)
            {
                if(t<.44&&wetness<.3&&(h>=6||h<1)&&ToStroll(p,corner,false))return true;
                if(t>.86&&p.With==null&&h>=9&&h<22&&ToCall(p,corner))return true;
            }
            return ToSight(p,corner);
        }
        // To another street, to have a look there.
        private bool ToSight(Person p,bool corner)
        {
            if(haunts.Count==0)return false;bool wheels=p.Bike!=null;
            for(int tries=0;tries<12;tries++)
            {
                var h=haunts[days.Index(haunts.Count)];double d=(h.Door-p.Position).Length;if(d>(wheels?700:340)||d<(tries<8?wheels?220:90:30))continue;var f=WayTo(h);double far=Far_(p,f,corner);if(far>900)continue;
                if(!Leads(p,f,corner)){p.Path.Clear();continue;}p.Aim=Aim.Sight;var into=(h.In-h.Door).Normalized;var before=h.Door+h.Along*((p.Look&1)==0?1.8:-1.8)-into*.35;
                if(!wheels&&h.Aim!=Aim.Metro&&Stands(before)&&!AtDoor(before,h.Block)&&days.Next()<.75){p.Path.Add(new Goal{P=before,Do=Act.Window,Facing=into.Angle,Stay=days.Range(4,11)});}
                p.Path.Add(new Goal{P=Line(h.Block,h.Side,h.Door,p.Side),Home=true});return true;
            }
            return false;
        }
        // To somebody they know, up to the flat, and out again after a while.
        private bool ToCall(Person p,bool corner)
        {
            for(int tries=0;tries<8&&homes.Count>1;tries++)
            {
                var h=homes[days.Index(homes.Count)];double d=(h.Door-p.Position).Length;if(h==p.Home||d<40||d>380||Far_(p,WayTo(h),corner)>620)continue;if(!Leads(p,WayTo(h),corner)){p.Path.Clear();continue;}
                Free(p);p.Haunt=h;p.Aim=Aim.Visit;p.Guest=double.PositiveInfinity;Visit(p,h);p.Path.Add(new Goal{P=OutOf(p,h),Home=true});return true;
            }
            return false;
        }

        // ---- on the grass ----

        // Where one can walk in a park or between blocks of flats.
        private Walkable Land(Green g)
        {
            if(g.Land!=null)return g.Land;lock(g)
            {
                if(g.Land!=null)return g.Land;var b=g.Block;var near=new int[48];return g.Land=new Walkable(b.X0+.6,b.Z0+.6,b.X1-.6,b.Z1-.6,.6,(x,z)=>
                {
                    if(SpatialCity.Curb(x,z,out _,out _)>-.8||SpatialCityVenues.Of(x,z,.6)>=0||SpatialCityStation.Of(x,z,.5)>=0||SpatialCityParking.Of(x,z,.5)>=0||SpatialCityStation.Way(x,z)>0)return 0;
                    int n=solids.Select(x,z,.45f,near);for(int i=0;i<n;i++){var s=solids.Box(near[i]);if(s.Max.y>.3f&&s.Min.y<1.9f&&FootWorld.Touch(s,new TrafficVector(x,z),.4,out _,out _))return 0;}return 1;
                });
            }
        }
        private bool Across(Person p,Green g,TrafficVector from,TrafficVector to,List<Goal> path)
        {
            var way=Land(g).Find(from,to);if(way==null)return false;foreach(var q in way)path.Add(new Goal{P=q});return true;
        }
        private bool ToStroll(Person p,bool corner,bool bench)
        {
            Green best=null;Field into=null;double total=0;foreach(var g in greens)
            {
                double d=(Middle(g.Block)-p.Position).Length;if(d>480||bench&&g.Benches.Count==0||g.Block.Use==SpatialCity.District.Estate&&(bench||d>200))continue;
                double weight=(g.Whole?2.4:g.Block.Use==SpatialCity.District.Garden?1.4:.5)/(80+d);total+=weight;if(days.Next()*total<weight)best=g;
            }
            if(best==null)return false;double least=700;for(int s=0;s<4;s++){var f=Mid(best,s);double d=Far_(p,f,corner);if(d<least){least=d;into=f;}}
            if(into==null)return false;if(!Leads(p,into,corner)){p.Path.Clear();return false;}
            p.Aim=bench?Aim.Bench:Aim.Stroll;p.Walks=bench?1+days.Index(3):3+days.Index(5);p.Path.Add(new Goal{P=into.At,Roam=true});Strolls_++;return true;
        }
        // At one place in the park: on to the next one, or out into the street.
        private void Roams(Person p)
        {
            var g=GreenOf(SpatialCity.BlockAt(p.Position.X,p.Position.Z)?.Id??-1);if(g==null){Home(p);return;}p.Block=g.Block.Id;p.From=-1;bool runs=p.Aim==Aim.Run;
            if(p.Walks-->0&&(wetness<.3||runs)&&(p.Home==null||Place(p,Plans(p))==null))for(int tries=0;tries<6;tries++)
            {
                if(runs){if(!Lap(p,g,out var lap)||!Across(p,g,p.Position,lap,p.Path))continue;p.Path.Add(new Goal{P=p.Path[p.Path.Count-1].P,Roam=true});return;}
                if(p.With==null&&wetness<=.15&&days.Next()<(p.Aim==Aim.Bench?.95:.3))
                {
                    SpatialCityPlaces.Place seat=null;int seen=0;foreach(var q in g.Benches)if(!occupied.Contains(q.Id)&&days.Index(++seen)==0)seat=q;
                    if(seat!=null)
                    {
                        var at=new TrafficVector(seat.At.x,seat.At.z);var front=at+new TrafficVector(seat.Way.x,seat.Way.z)*.9;if(!Across(p,g,p.Position,front,p.Path)){p.Path.Clear();continue;}
                        p.Path.Add(new Goal{P=at,Do=Act.Sit,Place=seat,Stay=days.Range(25,85)});p.Path.Add(new Goal{P=front,Roam=true});occupied.Add(seat.Id);p.Taken=seat.Id;return;
                    }
                }
                var b=g.Block;double edge=b.Walk+1;var to=new TrafficVector(days.Range(b.X0+edge,b.X1-edge),days.Range(b.Z0+edge,b.Z1-edge));double d=(to-p.Position).Length;if(d<9||d>80||!Land(g).Free(to)||!Across(p,g,p.Position,to,p.Path))continue;
                // The water in the middle, or whatever lies that way.
                if(days.Next()<.55){var m=Middle(b)-to;p.Path.Add(new Goal{P=to,Do=Act.View,Facing=m.Length<26?m.Angle:days.Range(-Math.PI,Math.PI),Stay=days.Range(5,18)});}p.Path.Add(new Goal{P=to,Roam=true});return;
            }
            p.Path.Clear();if(runs)Done[(int)Aim.Run]++;else Done[(int)p.Aim]++;for(int first=days.Index(4),k=0;k<4;k++)
            {
                var f=Mid(g,(first+k)%4);if((f.At-p.Position).Length<6||!Across(p,g,p.Position,f.At,p.Path))continue;p.Path.Add(new Goal{P=f.At,Home=true});return;
            }
            Home(p);
        }
        // Round the park, never twice on the same line.
        private bool Lap(Person p,Green g,out TrafficVector to)
        {
            var m=Middle(g.Block);var from=p.Position-m;double x=(g.Block.X1-g.Block.X0)*.5-g.Block.Walk-1,z=(g.Block.Z1-g.Block.Z0)*.5-g.Block.Walk-1,a=Math.Atan2(from.Z/z,from.X/x)+p.Bend*days.Range(.55,1.1),r=days.Range(.62,1.12);to=m+new TrafficVector(Math.Cos(a)*x*r,Math.Sin(a)*z*r);
            to=new TrafficVector(TrafficMath.Clamp(to.X,m.X-x,m.X+x),TrafficMath.Clamp(to.Z,m.Z-z,m.Z+z));return Land(g).Free(to)&&(to-p.Position).Length>5;
        }

        // ---- two who meet by chance ----

        // Beside the wall or on the grass, where nobody has to walk round them.
        private void Aside(Person p,Person q)
        {
            p.Nook=q.Nook=null;var mid=(p.Position+q.Position)*.5;var b=SpatialCity.BlockAt(mid.X,mid.Z);if(b==null)return;double inset=-SpatialCity.Curb(mid.X,mid.Z,out double gx,out double gz);var road=new TrafficVector(gx,gz);var along=road.Left;
            bool green=b.Use==SpatialCity.District.Park||b.Use==SpatialCity.District.Garden;double best=double.MaxValue;crowd.Query(mid,7,close);
            for(int k=-4;k<=4;k++)foreach(double want in green?new[]{b.Walk+1.2,b.Walk+2.2,b.Walk-.6}:new[]{b.Walk-.65,b.Walk-.95,1.3,1.6})
            {
                if(want<1.1)continue;var at=mid+along*(k*.9)-road*(want-inset);var side=along*.5;if(!Stands(at)||!Stands(at+side)||!Stands(at-side)||AtDoor(at,b.Id)||(at-mid).Length>5.5)continue;
                double cost=(at-mid).Length*.4+(want<b.Walk-1.15?2:0);foreach(int id in close){var o=People[id];if(o!=p&&o!=q&&!o.Within)cost+=Math.Max(0,1.6-(o.Position-at).Length)*2;}
                if(cost<best){best=cost;p.Nook=q.Nook=at;}
            }
        }
        // After a talk some go on together: to eat, to the park, or just along the street.
        private bool Join_(Person p,Person q)
        {
            bool Can(Person who)=>Alone_(who)&&who.Drop<World.Time&&(Willing(who)||who.Aim==Aim.Stroll&&who.Taken<0)&&(who.Home==null||Place(who,Plans(who))==null);
            if(!Can(p)||!Can(q)||(p.Position-q.Position).Length>3)return false;Unplan(p);Unplan(q);p.With=q;q.Friend=p;q.Flank=double.NaN;q.Rests=false;p.NextAim=World.Time;Joined++;if(!Intend(p,false))Settle(p);return true;
        }
    }
}
