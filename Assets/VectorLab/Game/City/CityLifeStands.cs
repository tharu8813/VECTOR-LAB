using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The taxis at the stands. A free one drives up and joins behind; the first in the row takes whoever comes and drives off, and the
    // others move up. The player gets into the first one like everybody, or it comes to them when they call.
    public sealed partial class CityLife
    {
        public sealed class Standing
        {
            public TaxiStands.Stand At;public int Lane;public readonly double[] S=new double[TaxiStands.Places];internal double Off;
            // Who has which place, the first in front, also while they still drive in.
            public readonly Car[] In=new Car[TaxiStands.Places];internal double Since,Asks;
            public int Waiting{get{int n=0;foreach(var c in In)if(c!=null&&Stands(c))n++;return n;}}
        }
        public sealed partial class Car{/* The stand it waits at or is on the way to, and its place there: -1 while it is not there yet. */internal Standing Stand;internal int Place=-1;internal double StandBy;}
        public readonly List<Standing> TaxiRows=new List<Standing>();
        // Those that cannot be used, for the check.
        public string StandsLost{get;private set;}="";
        private TrafficRandom stands;
        // How many drove off with somebody from a stand, how many joined one.
        public int FromStands{get;private set;}
        public int ToStands{get;private set;}

        private void LayStands(int seed)
        {
            stands=new TrafficRandom(seed+2300);foreach(var at in TaxiStands.All)
            {
                var r=new Standing{At=at,Lane=-1};bool good=true;for(int i=0;i<r.S.Length;i++){good&=LaneBeside(at.Row[i],at.Way,5,out int lane,out double s,out double lateral)&&(i==0||lane==r.Lane);r.Lane=lane;r.S[i]=s;r.Off+=(lateral+.2)/r.S.Length;}
                if(!good||r.S[r.S.Length-1]<18||World.Network.Lanes[r.Lane].Length-r.S[0]<12.5||World.Network.Lanes[r.Lane].Right>=0){StandsLost+=FormattableString.Invariant($"\n{at.English}: {good} lane {r.Lane} at {r.S[0]:F0} to {r.S[r.S.Length-1]:F0} of {(r.Lane<0?0:World.Network.Lanes[r.Lane].Length):F0}");continue;}TaxiRows.Add(r);if(spotsOf.TryGetValue(r.Lane,out var spots))foreach(var spot in spots)if(spot.S>r.S[r.S.Length-1]-9&&spot.S<r.S[0]+9)spot.Owned=true;
            }
            // Some are there already, but most are in the streets.
            int all=0,left;foreach(var c in Cars)if(Vacant(c)&&c.Body.Driver.Errand==null)all++;left=all*2/5;for(int i=0;i<3;i++)foreach(var r in TaxiRows)
            {
                if(left<=0||i==2&&stands.Next()<.5)continue;foreach(var c in Cars)if(Vacant(c)&&c.Body.Driver.Errand==null){Seat_(c,r,i);c.Body.Driver.Stands(ToStand(r,i,true));c.Before=c.Body.Position;c.HeadingBefore=c.Body.Heading;left--;break;}
            }
        }
        private static void Seat_(Car car,Standing r,int i){car.Stand=r;car.Place=i;r.In[i]=car;}
        private static void Unseat_(Car car){if(car.Stand!=null&&car.Place>=0&&car.Stand.In[car.Place]==car)car.Stand.In[car.Place]=null;car.Stand=null;car.Place=-1;}
        // Into that place: from the lane, or from the place behind it; and from there back to the lane, past the free bay ahead.
        private TrafficErrand ToStand(Standing r,int i,bool near)
        {
            var l=World.Network.Lanes[r.Lane];double s=r.S[i],begin=near?s-3:s-11.8,end=Math.Min(s+12.2,l.Length-1);var into=new List<TrafficVector>(Over(l,begin,s-1.2,near?r.Off:0,r.Off));into.Add(l.PointAt(s)+l.DirectionAt(s).Left*r.Off);
            var from=new List<TrafficVector>{into[into.Count-1]};from.AddRange(Over(l,s+.8,end,r.Off,0));return new TrafficErrand{Lane=r.Lane,LeaveAt=begin,BackAt=end,Stay=1e9,Limit=3.2,In=into.ToArray(),Out=from.ToArray(),Purpose="Rank",Asked=true};
        }
        // Nobody who does not belong there stands on it, such as the player with their car.
        private bool Clear_(Standing r,int i,Car but){foreach(var v in World.Vehicles)if(v!=but.Body&&!v.Walker&&(v.Position-r.At.Row[i]).SquareLength<4.6*4.6)return false;return true;}
        // The first of a row when somebody can get in; also at the tower.
        private static bool Offers(Car car)=>car!=null&&car.Fare==null&&!car.Called&&!car.Loose&&Stands(car)&&car.Body.Driver.Errand.Until>1e8;
        private void Rows_()
        {
            foreach(var r in TaxiRows)
            {
                for(int i=0;i<r.In.Length;i++)
                {
                    var car=r.In[i];if(car==null)continue;var e=car.Body.Driver?.Errand;if(car.Loose||e==null||e.Now==TrafficErrand.Phase.Out){if(!car.Loose&&(car.Called||car.Fare!=null))FromStands++;Unseat_(car);r.Since=World.Time;continue;}
                    if(i==0||r.In[i-1]!=null||!Offers(car)||!Clear_(r,i-1,car))continue;var to=ToStand(r,i-1,true);var l=World.Network.Lanes[r.Lane];var line=new List<TrafficVector>{car.Body.Position};line.AddRange(Over(l,r.S[i]+1,r.S[i-1]-1,r.Off,r.Off));line.Add(to.In[to.In.Length-1]);
                    e.Out=to.Out;e.BackAt=to.BackAt;car.Body.Driver.MovesUp(line.ToArray());r.In[i]=null;Seat_(car,r,i-1);
                }
                // Somebody comes and takes the first one, but not from under the nose of the player.
                var first=r.In[0];if(!Offers(first)){r.Since=World.Time;}else if(World.Time>r.Since+5&&stands.Next()<.02&&(You-first.Body.Position).Length>9)Takes_(r,first);
                // Another one is on its way as soon as there is room behind.
                if(World.Time<r.Asks)continue;r.Asks=World.Time+2;int n=0;foreach(var c in Cars)if(c.Stand==r)n++;if(n>=TaxiStands.Places-1)continue;double at=r.S[r.S.Length-1]-12;
                var next=Nearest(r.Lane,at,World.Network.Lanes[r.Lane].PointAt(at));if(next==null)continue;next.Stand=r;next.Place=-1;next.StandBy=World.Time+260;next.Body.Driver.Head(r.Lane);
            }
        }
        private void Takes_(Standing r,Car car)
        {
            var e=car.Body.Driver.Errand;var stop=e.In[e.In.Length-1];if(!Waits_(car,stop,r.At.Way,out var wait))return;Person who=null;double best=90;crowd.Query(wait,90,close);
            foreach(int id in close){var p=People[id];double d=(p.Position-wait).Length;if(d<best&&d>2&&p.Block==r.At.Block&&Hails_(p)&&OnFoot_(p.Position,wait)){best=d;who=p;}}
            if(who==null)return;int to=Somewhere(wait,220,900,r.Lane);if(to<0)return;Take(who,car,to);Hail_(who,wait,stop,r.At.Way);
        }
        // A free taxi on the way to a stand: into the place behind the last one there.
        private void Joins_(Car car)
        {
            var r=car.Stand;var b=car.Body;var d=b.Driver;if(World.Time>car.StandBy){Off();return;}if(b.Lane!=r.Lane){if(d.FixedDestination!=r.Lane)d.Head(r.Lane);return;}
            if(!d.Free)return;int at=r.In.Length;while(at>0&&r.In[at-1]==null)at--;if(at>=r.In.Length||b.LaneDistance>r.S[at]-12.4){Off();return;}if(r.S[at]-b.LaneDistance>45)return;
            // Behind something that should not be there, if there is room.
            while(at<r.In.Length&&!Clear_(r,at,car))at++;if(at>=r.In.Length){Off();return;}if(d.Send(ToStand(r,at,false))){Seat_(car,r,at);ToStands++;}
            void Off(){Unseat_(car);d.Head(-1);}
        }

        // ---- The player ----

        private IEnumerable<Car> Firsts(){foreach(var r in TaxiRows)yield return r.In[0];yield return Front();}
        // The first taxi of a row beside which they stand.
        public Car StandCab(TrafficVector at){if(Cab!=null)return null;foreach(var c in Firsts())if(Offers(c)&&(c.Body.Position-at).SquareLength<4.5*4.5)return c;return null;}
        // One that waits behind another there: the first one is to be taken.
        public bool StandsBehind(TrafficVector at){if(Cab!=null)return false;foreach(var r in TaxiRows)for(int i=1;i<r.In.Length;i++)if(r.In[i]!=null&&Offers(r.In[i])&&(r.In[i].Body.Position-at).SquareLength<3*3)return true;return false;}
        private bool InRow(Car car)=>(car.Stand!=null&&car.Place>=0||car.Rank>=0)&&Stands(car);
        // They talk to the driver of that one: it waits for them, and stays where it is when they walk off.
        public void TakeCab(Car car){if(Cab!=null||!Offers(car))return;Cab=new Trip_{Car=car,At=You,Since=World.Time,Now=Ride.Waits,Took=true,Lane=car.Body.Lane,S=car.Body.LaneDistance,Turned=car.Body.Driver.Turned};car.Called=true;}
    }
}
