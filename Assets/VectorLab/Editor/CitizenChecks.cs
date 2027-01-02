using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // Watches everybody in the town the way somebody in the street would, and counts what no person does.
    public static class CitizenChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Citizens: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Underpasses()
        {
            SpatialCity.Use(SpatialCity.Plan.Seoul);
            try
            {
                SpatialCityScenery.EnsureLaid();
                int checkedLinks=0;
                foreach(var link in SpatialCity.Links)
                {
                    if(!SpatialCityScenery.UnderpassSpan(link.AlongZ,link.At,0,out double start,out double end)
                        ||start<link.Begin||end>link.End)continue;
                    checkedLinks++;
                    foreach(int dir in new[]{-1,1})
                    {
                        double foot=0,lowest=0;
                        for(double distance=0;distance<=end-start;distance+=.2)
                        {
                            double along=dir>0?start+distance:end-distance,across=link.At+dir*1.6;
                            double x=link.AlongZ?across:along,z=link.AlongZ?along:across;
                            double road=SpatialCity.TrafficHeight(x,0,z,out _,out _);
                            double next=SpatialCity.Height(x,foot,z,out _,out _);
                            Require(Math.Abs(next-foot)<.1&&Math.Abs(road-next)<.001,"Continuous tunnel floor in both directions");
                            foot=next;lowest=Math.Min(lowest,foot);
                            if(Math.Abs(along-(start+end)*.5)<1)
                                Require(road< -5&&SpatialCity.Height(x,0,z,out _,out _)>0,"Separate road and park");
                        }
                        Require(lowest< -5&&Math.Abs(foot)<.01,"Ramp returns to grade");
                    }
                }
                Require(checkedLinks>0,"Seoul has underpasses");
                Debug.Log("Underpasses checked in both directions: "+checkedLinks);
            }
            finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
        private sealed class Seen
        {
            public Crosswalk On,Last;public bool Forward;public double Left=-1e9,Turned,Bends,Calm;public double Way,Sign,Stops;public bool Went;public TrafficVector At;public int Road;
        }
        private sealed class Count
        {
            public int N;public string Where="";public void Add(string at){N++;if(N<=5)Where+=" ["+at+"]";}
            public override string ToString()=>N+(Verbose?Where:"");
        }
        private static readonly bool Verbose=Environment.GetEnvironmentVariable("VECTOR_LAB_WATCH")=="1";
        private static string Live(int seed,int minutes,int cars,int people,double hour)
        {
            var life=new CityLife(cars,people,seed);life.Player.Position=new TrafficVector(4000,4000);life.Hour=hour;int n=life.People.Count;var seen=new Seen[n];for(int i=0;i<n;i++)seen[i]=new Seen();
            Count stutter=new Count(),back=new Count(),road=new Count(),shake=new Count(),spin=new Count(),pair=new Count(),wheel=new Count(),press=new Count(),through=new Count(),table=new Count(),edge=new Count();
            double walked=0,paired=0,rode=0,waited=0,alone=0,sat=0;int crossed=0;var spread=new List<double>();
            for(int i=0;i<40*60*minutes;i++)
            {
                life.Step();if(i<400)continue;double now=life.World.Time;var cells=new Dictionary<(int,int),List<int>>();
                if(i%8==0)for(int k=0;k<n;k++){var p=life.People[k];if(p.Within||p.Ride!=null||p.Doing==CityLife.Doing.Aboard||p.Act==CityLife.Act.Away)continue;var key=((int)Math.Floor(p.Position.X/3),(int)Math.Floor(p.Position.Z/3));if(!cells.TryGetValue(key,out var l))cells.Add(key,l=new List<int>());l.Add(k);}
                for(int k=0;k<n;k++)
                {
                    var p=life.People[k];var s=seen[k];if(p.Within||p.Ride!=null||p.Doing==CityLife.Doing.Aboard||p.Act==CityLife.Act.Away||p.Doing==CityLife.Doing.Down||p.Doing==CityLife.Doing.Rise){s.On=null;s.Sign=0;s.Bends=0;s.Turned=0;s.Way=p.Heading;continue;}
                    // Over a crossing and straight back again.
                    Crosswalk on=p.On;double curb=SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _);
                    string goal=p.Path.Count==0?"none":F($"{p.Path[0].P.X:F1}/{p.Path[0].P.Z:F1} curb {SpatialCity.Curb(p.Path[0].P.X,p.Path[0].P.Z,out _,out _):F2} road {p.Path[0].OnRoad} gate {p.Path[0].Gate} do {p.Path[0].Do}");
                    string who=F($"{k} {p.Aim} {p.Act} {p.Doing}{(p.Friend!=null?" second":p.With!=null?" first":"")}{(p.Bike!=null?" bike":"")}{(p.Runner?" run":"")} {p.Position.X:F1}/{p.Position.Z:F1} v {p.Velocity.Length:F2} depth {p.Depth:F1} curb {curb:F2} block {p.Block} corner {p.Corner} hub {p.Hub}:{p.HubId}:{p.HubLane:F1} tour {p.Tours} goal {goal} t{now:F0}");
                    if(curb<=.1)on=null;else if(on==null)foreach(var w in life.World.Network.Crosswalks){var r=p.Position-w.A;if(r.SquareLength>1600)continue;double u=TrafficVector.Dot(r,w.Way),v=Math.Abs(TrafficVector.Cross(w.Way,r));if(u>-1&&u<w.Length+1&&v<w.HalfWidth+1.6){on=w;break;}}
                    if(on!=null&&s.On==null){bool forward=(p.Position-on.A).SquareLength<(p.Position-on.B).SquareLength;bool reversed=on==s.Last&&forward!=s.Forward&&now-s.Left<60;if(reversed&&p.Came==on&&now-p.CameAt<60)back.Add(F($"{who} crossed back {now-p.CameAt:F1}s after leaving"));else crossed++;s.Forward=forward;s.Last=on;}
                    if(on==null&&s.On!=null)s.Left=now;s.On=on;
                    // On the road where nobody crosses.
                    if(curb>.25&&p.Depth<.25&&on==null&&p.Doing!=CityLife.Doing.Dodge){if(++s.Road==40)road.Add(who);}else s.Road=0;
                    bool goes=p.Velocity.Length>(s.Went?.2:.5);if(goes!=s.Went){s.Went=goes;s.Stops++;if(s.Stops>5){stutter.Add(who);s.Stops=0;}}s.Stops*=1-CityLife.Dt/4;
                    if(i%8!=0){double d0=Math.IEEERemainder(p.Heading-p.HeadingBefore,2*Math.PI);s.Turned+=d0;s.Turned*=1-CityLife.Dt/3;if(Math.Abs(s.Turned)>6){spin.Add(who);s.Turned=0;}if(Math.Abs(d0)>.012){double sign=Math.Sign(d0);if(s.Sign!=0&&sign!=s.Sign)s.Bends++;s.Sign=sign;}s.Bends*=1-CityLife.Dt/2;if(s.Bends>7){shake.Add(who);s.Bends=0;}continue;}
                    const double each=CityLife.Dt*8;bool moves=p.Velocity.Length>.3;if(moves){walked+=each;if(p.Bike!=null&&p.Bike.On)rode+=each;if(p.Doing==CityLife.Doing.Walk&&curb<0&&curb>-.45)alone+=each;}
                    if(p.Friend!=null&&!p.Friend.Within&&p.Haunt==null){paired+=each;if((p.Position-p.Friend.Position).Length<.42)pair.Add(who);}
                    double near=9;var cell=((int)Math.Floor(p.Position.X/3),(int)Math.Floor(p.Position.Z/3));
                    for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)if(cells.TryGetValue((cell.Item1+a,cell.Item2+b),out var l))foreach(int o in l)if(o!=k&&Math.Abs(life.People[o].Depth-p.Depth)<.9){double d=(life.People[o].Position-p.Position).Length;if(d<near)near=d;}
                    if(near<.40)through.Add(who);if(p.Bike!=null&&p.Bike.On&&p.Velocity.Length>1.2&&near<.62)wheel.Add(who);
                    if(p.Doing==CityLife.Doing.Wait){waited+=each;spread.Add(near);if(near<.45)press.Add(who);}
                }
                if(i%40==0)foreach(var w in life.Shared()){sat++;table.Add(w);}
            }
            spread.Sort();double middle=spread.Count>0?spread[spread.Count/2]:0,minutes_=walked/60;
            string text=F($"{n} people at {hour:F0} h for {minutes} min, {minutes_:F0} min of walking, {crossed} crossings: {back} straight back, {road} on the road, {shake} shaking, {spin} spinning, {stutter} stop and go, {pair} pairs in one another, {through} walk through somebody, {wheel} touched by a bicycle in {rode/60:F0} min, {press} press at the kerb (nearest one {middle:F2} m, {waited/60:F0} min), {table} strangers at one table, {100*alone/Math.Max(1,walked):F1} % on the kerb stone, {life.Fallen} fell");
            Debug.Log("CITIZENS | "+text);
            // Before these rules a town like this had 26 straight back, 848 shaking, 552 pairs in one another, 45 touched by a bicycle, 2200 pressing at the kerb and 16 at a strange table.
            Require(back.N<=1+crossed/300,"Nobody turns round and crosses back: "+text);Require(road.N==0,"Nobody walks on the road: "+text);Require(shake.N<=n/20&&spin.N<=2,"Bodies are calm: "+text);Require(stutter.N<=n/40,"They keep their pace: "+text);
            Require(pair.N<=n/60&&through.N<=n/40,"Everybody has room: "+text);Require(wheel.N<=n/50,"Bicycles keep clear: "+text);Require(press.N<=n/40&&middle>1,"They spread at the kerb: "+text);Require(table.N==0,"Parties sit by themselves: "+text);Require(alone<=walked*.006,"Off the kerb stone: "+text);return text;
        }
        public static void Town()
        {
            var a=new CityLife.Person{Look=2};var b=new CityLife.Person{Look=3,Partner=a};a.Partner=b;
            bool spokeA=false,spokeB=false,paused=false;
            for(int i=0;i<480;i++)
            {
                bool x=a.Speaks(i*CityLife.Dt),y=b.Speaks(i*CityLife.Dt);
                Require(!(x&&y),"Partners take turns");
                spokeA|=x;spokeB|=y;paused|=!x&&!y;
            }
            Require(spokeA&&spokeB&&paused,"Both speak with a pause between turns");
            Debug.Log("VECTOR LAB CITIZENS PASS | "+Live(5,4,60,300,12));
        }
        public static void Seoul(){SpatialCity.Use(SpatialCity.Plan.Seoul);try{Debug.Log("VECTOR LAB CITIZENS PASS | "+Live(9,3,60,620,18.5));}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
    }
}
