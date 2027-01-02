using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The four bus lines of the city, each once round over the wide roads, and the places where they stop. A stop is looked for
    // on the pavement that is there already: room for a shelter, for the doors of the bus, and nothing in front of anybody's shop.
    public static class BusStops
    {
        // Off for a city without any buses, for comparisons.
        public static bool Running=true;
        // From the middle of a bus ahead to its front door, and to the one behind.
        public const double Front=4.71,Rear=-2.07;
        // The shelter reaches from here to there along the kerb, seen from the front door.
        public const float Left=-4.6f,Right=-.55f;
        public const int Seats=3;
        // The old town, the middle with the new boulevard, along both boulevards to the great station and the palace, and round the new centre.
        private const double Corner=155,Turned=150;
        // The last lane over to the kerb is often changed on the stretch of the stop itself: a signal, the change, and only then in. Farther on where there is a place.
        private const double Room=44;
        public sealed class Stop
        {
            public int Id,Lane,Block,Side;
            // Where the middle of the bus stands on that lane, how far beside its line, and the kerb at the front door.
            public double S,Off;public TrafficVector Kerb,Way,In;
            // Outside of the city, where nobody but the player waits; there it has a name of its own. How high its pavement lies.
            public bool Outer;public string Korean,English;public double Ground=SpatialCity.CurbHeight;
            // From the kerb to the back of the shelter.
            public double Back;
            public SpatialCityVenues.Site Near;public SpatialCitySights.Sight Sight;
            // Named after what one sees from it; the station has one on either side of its middle.
            public string Name(bool ko)=>Korean!=null?ko?Korean:English:Sight!=null?Sight.Id=="Terminal"?ko?Kerb.X<Sight.X?"서율역 서편":"서율역 동편":Kerb.X<Sight.X?"Seoyul Station West":"Seoyul Station East":Sight.Name(ko):Near!=null?SpatialCityNames.Of(Near,ko):(ko?"정류장 ":"Stop ")+(Id+1);
            public readonly List<int> Lines=new List<int>();
            // Places to wait: seats first, then those under the roof, then outside.
            public readonly List<Spot> Spots=new List<Spot>();
            public TrafficVector At(double along,double inland)=>Kerb+Way*along+In*inland;
            public TrafficVector Middle=>At((Left+Right)*.5,Back*.6);
            public void Local(TrafficVector p,out double along,out double inland){var d=p-Kerb;along=TrafficVector.Dot(d,Way);inland=TrafficVector.Dot(d,In);}
            // Somebody who stands here waits for a bus.
            public bool Holds(TrafficVector p,double more=0){Local(p,out double a,out double w);return a>Left-2.6-more&&a<4.4+more&&w>-.2&&w<Back+.4+more;}
        }
        public enum Kind { Seat, Under, Outside }
        public readonly struct Spot{public readonly TrafficVector At;public readonly Kind Kind;public Spot(TrafficVector at,Kind kind){At=at;Kind=kind;}}
        public sealed class Line
        {
            // Metres a second with lights and stops.
            public double Pace=CityLife.BusPace;
            public int Id;public string Number;public readonly List<Stop> Stops=new List<Stop>();
            // Once round, from the first stop back to it, and how far along it each stop lies.
            public readonly List<TrafficVector> Path=new List<TrafficVector>();public readonly List<double> Along=new List<double>();public double[] At;public double Length;
            public double Between(int from,int to){double d=At[to]-At[from];return d<=0?d+Length:d;}
            public int Index(Stop s)=>Stops.IndexOf(s);
        }
        private sealed class Plan{public Line[] Lines=Array.Empty<Line>();public Stop[] Stops=Array.Empty<Stop>();public StaticBoxContact[] Solids=Array.Empty<StaticBoxContact>();public SpatialCity.Block[] Of;}
        private static Plan plan;
        private static Plan Now{get{lock(TownLock.Key()){if(plan==null||plan.Of!=SpatialCity.Blocks)plan=Lay();return plan;}}}
        public static Line[] Lines=>Now.Lines;
        public static Stop[] All=>Now.Stops;
        // What stands there: the glass behind the bench, the bench, the ends, the post with the number of the line.
        public static StaticBoxContact[] Solids=>Now.Solids;

        private static readonly (string Number,double X0,double X1,double Z0,double Z1)[] rounds={("101",-315,490,-155,300),("202",385,1640,-155,300),("303",278,2340,-155,110),("404",1640,2340,-155,110)};
        private static Plan Lay()
        {
            var p=new Plan{Of=SpatialCity.Blocks};if(!Running||!SpatialCity.Seoul)return p;var net=CityLife.Streets();var router=new LaneRouter(net);var field=SpatialCityScenery.CreateBare();var reached=CityLife.Reached();var stops=new List<Stop>();var lines=new List<Line>();var solids=new List<StaticBoxContact>();
            foreach(var r in rounds)
            {
                var line=new Line{Id=lines.Count,Number=r.Number};var found=new List<(Stop Stop,double At)>();double round=2*(r.X1-r.X0+r.Z1-r.Z0),begun=0;
                // Against the clock, so that the turns at the corners are the wide ones.
                Side(r.X0,r.X1,r.Z0,true,1);Side(r.Z0,r.Z1,r.X1,false,1);Side(r.X0,r.X1,r.Z1,true,-1);Side(r.Z0,r.Z1,r.X0,false,-1);
                // From one to the next without a way round other blocks: whoever stands at the kerb needs some way to get over to the lane for the turn.
                List<int> best=null;var chain=new List<int>();for(int first=0;first<found.Count&&first<4;first++){chain.Clear();chain.Add(first);if(On(first)&&(best==null||chain.Count>best.Count))best=new List<int>(chain);}
                if(best==null)continue;
                foreach(int k in best){var s=found[k].Stop;if(!stops.Contains(s)){s.Id=stops.Count;stops.Add(s);Build(s,solids);}line.Stops.Add(s);}Round(line);lines.Add(line);foreach(var s in line.Stops)s.Lines.Add(line.Id);
                double Ahead(int from,int to){double d=found[to].At-found[from].At;return d<=0?d+round:d;}
                bool Straight(int from,int to)
                {
                    var way=new List<int>();var x=found[from].Stop;var y=found[to].Stop;if(double.IsInfinity(router.Find(x.Lane,y.Lane,way)))return false;double far=y.S-x.S;for(int k=0;k+1<way.Count;k++){var l=net.Lanes[way[k]];if(l.Left!=way[k+1]&&l.Right!=way[k+1])far+=l.Length;}
                    return Math.Abs(far-Ahead(from,to))<60;
                }
                bool On(int from)
                {
                    double gone=0;for(int k=1;k<chain.Count;k++)gone+=Ahead(chain[k-1],chain[k]);
                    // Round again at the first one?
                    if(chain.Count>3&&round-gone<1400&&round-gone>=165&&Straight(from,chain[0])){bool more=false;for(int k=from+1;k<found.Count;k++)if(Ahead(from,k)>=165&&round-gone-Ahead(from,k)>=165)more=true;if(!more)return true;}
                    for(int k=from+1;k<found.Count;k++)
                    {
                        double d=Ahead(from,k);if(d<165)continue;if(d>1400||round-gone-d<165)break;if(!Straight(from,k))continue;chain.Add(k);if(On(k))return true;chain.RemoveAt(chain.Count-1);
                    }
                    return chain.Count>3&&round-gone>=165&&Straight(from,chain[0]);
                }
                // How many lanes a bus has to get over to the kerb that has turned in on the inner one.
                int Aside(RoadLane l){int n=0;while(l.Left>=0){l=net.Lanes[l.Left];n++;}return n;}
                void Side(double from,double to,double at,bool alongX,int way)
                {
                    foreach(var l in net.Lanes)
                    {
                        if(l.IsConnector||l.Right>=0)continue;var d=l.StartDirection;if((alongX?d.X:d.Z)*way<.99)continue;var m=l.PointAt(l.Length*.5);double along=alongX?m.X:m.Z,off=(alongX?m.Z:m.X)-at;if(along<=from||along>=to||Math.Abs(off)>=24)continue;
                        // Not right before the corner: from the kerb over to the lane for the turn takes a while, and so does the way back to the kerb after it.
                        if((way>0?to-along:along-from)<Corner||(way>0?along-from:to-along)<Math.Max(Turned,Aside(l)*50))continue;
                        var s=stops.Find(q=>q.Lane==l.Id)??Find(l,field,reached);if(s!=null)found.Add((s,begun+(way>0?along-from:to-along)));
                    }
                    begun+=to-from;found.Sort((x,y)=>x.At.CompareTo(y.At));
                }
            }
            foreach(var (number,pace,calls) in outside)
            {
                if(!OuterLand.Here)break;var line=new Line{Id=lines.Count,Number=number,Pace=pace};foreach(var c in calls)
                {
                    var s=c.Korean==null?Known(c.X,c.Z,c.Dx):stops.Find(q=>q.Korean==c.Korean)??Outer(net,c);if(s==null||line.Stops.Contains(s))continue;if(!stops.Contains(s)){s.Id=stops.Count;stops.Add(s);Build(s,solids);}line.Stops.Add(s);
                }
                if(line.Stops.Count<4)continue;Round(line);lines.Add(line);foreach(var s in line.Stops)s.Lines.Add(line.Id);
            }
            p.Lines=lines.ToArray();p.Stops=stops.ToArray();p.Solids=solids.ToArray();return p;
            // The stop of another line nearest to that place on that side of the boulevard.
            Stop Known(double x,double z,double dx){Stop best=null;double least=170;foreach(var s in stops){if(s.Outer||s.Way.X*dx<.9||Math.Abs(s.Kerb.Z-z)>40)continue;double d=Math.Abs(s.Kerb.X-x);if(d<least){least=d;best=s;}}return best;}
            void Round(Line line)
            {
                int n=line.Stops.Count;line.At=new double[n];double far=0;void Add(TrafficVector q){int k=line.Path.Count;if(k>0){double d=(q-line.Path[k-1]).Length;if(d<.05)return;far+=d;}line.Path.Add(q);line.Along.Add(far);}
                var way=new List<int>();for(int i=0;i<n;i++)
                {
                    var a=line.Stops[i];var b=line.Stops[(i+1)%n];var l=net.Lanes[a.Lane];Add(l.PointAt(a.S));line.At[i]=far;if(double.IsInfinity(router.Find(a.Lane,b.Lane,way,true,true,900,900)))router.Find(a.Lane,b.Lane,way);
                    for(int k=0;k<way.Count;k++)
                    {
                        l=net.Lanes[way[k]];bool aside=k>0&&(net.Lanes[way[k-1]].Left==l.Id||net.Lanes[way[k-1]].Right==l.Id);if(aside&&k<way.Count-1)continue;double from=k==0?a.S:aside?Math.Min(l.Length-1,b.S*.5):0,to=k==way.Count-1?b.S:l.Length;
                        foreach(var q in l.Points){double s=l.Project(q,out _);if(s>from+.1&&s<to-.1)Add(q);}Add(l.PointAt(to));
                    }
                }
                line.Length=far;
            }
        }
        // The lines that leave the city: the village bus to the country in the east, the airport bus over the long bridge. Without a name
        // it is a stop of the city near that place, else a place beside a road outside and the way the bus drives there.
        private static (double X,double Z,double Dx,double Dz,string Korean,string English) C(double x,double z,double dx,double dz,string korean=null,string english=null)=>(x,z,dx,dz,korean,english);
        private static readonly (string Number,double Pace,(double X,double Z,double Dx,double Dz,string Korean,string English)[] Calls)[] outside=
        {
            ("51",9.8,new[]{
                C(1718,-165,1,0),C(2199,-165,1,0),
                C(3400,110,1,0,"들녘 입구","Field Road"),
                C(3680,1280,.5,-.85,"햇살마을","Sunny Village"),
                C(3920,520,.5,-.85,"햇살저수지","Haetsal Reservoir"),
                C(4860,540,0,1,"레이싱 서킷","Racing Circuit"),
                C(4180,-350,0,-1,"청류강변","Cheongryu Riverside"),
                C(3720,-1940,1,.45,"솔밭마을","Pine Village"),
                C(1880,-1470,0,-1,"주행·충돌 시험장","Proving Ground"),
                C(1880,-760,0,1,"청룡신도시","Cheongryong New Town"),
                C(2048,127,-1,0),C(1808,127,-1,0)
            }),
            ("601",15,new[]{
                C(2048,127,-1,0),C(1808,127,-1,0),C(1447,127,-1,0),C(432,127,-1,0),
                C(-5120+OuterLand.AirportShiftX,420+OuterLand.AirportShiftZ,-1,0,"인만공항 주차장","Airport Car Park"),
                C(-5262+OuterLand.AirportShiftX,150+OuterLand.AirportShiftZ,0,-1,"인만공항 북측","Inman Airport North"),
                C(-5262+OuterLand.AirportShiftX,-150+OuterLand.AirportShiftZ,0,-1,"인만공항 남측","Inman Airport South"),
                C(-159,-165,1,0),C(341,-165,1,0),C(848,-165,1,0),C(1242,-165,1,0),C(1718,-165,1,0),C(2199,-165,1,0)
            }),
        };
        private static Stop Outer(RoadNetwork net,(double X,double Z,double Dx,double Dz,string Korean,string English) c)
        {
            var at=new TrafficVector(c.X,c.Z);var to=new TrafficVector(c.Dx,c.Dz).Normalized;RoadLane best=null;double least=60,s=0;foreach(var l in net.Lanes)
            {if(l.IsConnector||l.Right>=0||l.Loops||!l.Near(at,60))continue;double q=TrafficMath.Clamp(l.Project(at,out _),30,l.Length-24);if(q<30)continue;double d=(l.PointAt(q)-at).Length;if(d<least&&TrafficVector.Dot(l.DirectionAt(q),to)>.6){least=d;best=l;s=q;}}
            if(best==null)return null;var p=best.PointAt(s);var way=best.DirectionAt(s);var into=way.Left*-1;double room=0;while(room<6&&OuterLand.Kerb(p.X+into.X*room,p.Z+into.Z*room,out _,out _)<0)room+=.05;
            var stop=new Stop{Outer=true,Korean=c.Korean,English=c.English,Lane=best.Id,S=s,Off=-Math.Max(0,room-BusModel.Half-.30),Kerb=p+into*room+way*Front,Way=way,In=into,Back=2.7,Block=-1};var foot=stop.Middle;stop.Ground=OuterLand.Rise(foot.X,foot.Z);
            for(int i=0;i<Seats;i++)stop.Spots.Add(new Spot(stop.At(Left+.75+i*.78,stop.Back-.93),Kind.Seat));foreach(var (a,w) in new[]{(Right-.45,1.15),(Right-1.3,1.05),(Left+.5,1.0)})stop.Spots.Add(new Spot(stop.At(a,w),Kind.Under));foreach(double a in new[]{.75,1.6,2.45,3.3})stop.Spots.Add(new Spot(stop.At(a,1.1),Kind.Outside));return stop;
        }
        // The place on that lane nearest to its middle where a stop fits.
        private static Stop Find(RoadLane l,SpatialObstacleField field,bool[] reached)
        {
            foreach(double room_ in l.Left>=0?new[]{Room,28}:new[]{28d})for(double step=0;step<l.Length*.5;step+=.5)foreach(int side in new[]{1,-1})
            {
                double s=l.Length*.5+step*side;if(s<room_||s>l.Length-13)continue;var at=l.PointAt(s);var way=l.DirectionAt(s);double room=SpatialCity.Curb(at.X,at.Z,out double gx,out double gz);if(room<1.35||room>3)continue;var into=new TrafficVector(-gx,-gz);if(Math.Abs(TrafficVector.Dot(into,way))>.02)continue;
                var kerb=at+into*room+way*Front;var b=SpatialCity.BlockAt(kerb.X+into.X*2,kerb.Z+into.Z*2);if(b==null||b.Walk<2.9||!reached[b.Id])continue;
                // Trees and boxes stand along the kerb: the shelter may lie before them or behind.
                foreach(double back in new[]{Math.Min(3.1,b.Walk-.2),b.Walk-.3,2.5})
                {
                    if(back>5.8||back<2.4||back>b.Walk-.15)continue;var stop=new Stop{Lane=l.Id,S=s,Off=-Math.Max(0,room-BusModel.Half-.30),Kerb=kerb,Way=way,In=into,Back=back,Block=b.Id};if(Fits(stop,b,field)&&SideOf(stop,b)){stop.Sight=SpatialCitySights.At(kerb.X,kerb.Z);return stop;}
                }
            }
            return null;
        }
        private static bool SideOf(Stop s,SpatialCity.Block b){double x=s.Kerb.X,z=s.Kerb.Z;s.Side=Math.Abs(s.In.Z)>.5?s.In.Z>0?0:2:s.In.X<0?1:3;return x>b.X0-1&&x<b.X1+1&&z>b.Z0-1&&z<b.Z1+1;}
        private static bool Fits(Stop s,SpatialCity.Block b,SpatialObstacleField field)
        {
            var hits=new int[8];bool Free(double a,double w,float r)
            {
                var p=s.At(a,w);if(SpatialCity.Curb(p.X,p.Z,out _,out _)>-.3||SpatialCityStation.Driven(p.X,p.Z)||SpatialCityStation.Of(p.X,p.Z,.5)>=0||SpatialCityParking.Of(p.X,p.Z,.5)>=0||SpatialCityVenues.Of((float)p.X,(float)p.Z,.1f)>=0)return false;
                int n=field.Select(p.X,p.Z,r,hits);for(int i=0;i<n;i++)if(field.Box(hits[i]).Max.y>.3f&&field.Box(hits[i]).Min.y<2.6f)return false;return true;
            }
            // The shelter, and before both doors.
            for(double a=Left-.1;a<=Right+.15;a+=.4)for(double w=s.Back-1.75;w<=s.Back+.05;w+=.35)if(!Free(a,w,.25f))return false;
            foreach(double door in new[]{0,Rear-Front})for(double a=door-.45;a<=door+.46;a+=.3)for(double w=.45;w<1.7;w+=.3)if(!Free(a,w,.25f))return false;
            foreach(var e in SpatialCityEntrances.All)if((new TrafficVector(e.X,e.Z)-s.At(-2,2)).Length<13)return false;for(double a=Rear-Front-1;a<=1;a+=1)for(double w=.4;w<=s.Back;w+=.8){var q=s.At(a,w);if(SpatialCityEntrances.Before(q.X,q.Z))return false;}
            bool Before(double x,double z){s.Local(new TrafficVector(x,z),out double a,out double w);return a>Left-1.6&&a<Right+1.6&&w>-1&&w<s.Back+3.4;}
            // Where cars or fire engines come out of a building neither the shelter nor the standing bus is in their way.
            foreach(var v in SpatialCityVenues.All)foreach(var g in v.Design.Doors)if(!g.Glass)
            {
                var o=v.At(g.X,-.6f);var way=v.At(g.X,-1.6f)-o;for(int k=0;k<40;k++){var q=o+way*(k*.5f);if(SpatialCity.Curb(q.x,q.z,out _,out _)>.6)break;s.Local(new TrafficVector(q.x,q.z),out double x,out double w);if(x>Math.Min(Left,Rear-Front-2)-g.Half-.8&&x<1.4+g.Half+.8&&w>-1&&w<s.Back+1)return false;}
            }
            foreach(var q in SpatialCityPlaces.All)if(q.Block==b.Id&&Before(q.At.x,q.At.z))return false;
            double near=150;foreach(var v in SpatialCityVenues.All)
            {
                if(!v.Sunk)foreach(var g in v.Design.Doors){var d=v.At(g.X,-.5f);if(Before(d.x,d.z))return false;}
                double away=(new TrafficVector((v.X0+v.X1)*.5,(v.Z0+v.Z1)*.5)-s.Kerb).Length-(v.Sort==SpatialCityVenues.Sort.Metro?40:0);if(away<near){near=away;s.Near=v;}
            }
            for(int i=0;i<Seats;i++)s.Spots.Add(new Spot(s.At(Left+.75+i*.78,s.Back-.93),Kind.Seat));
            // Under the roof beside the bench, and in front of it, one behind the other.
            foreach(var (a,w) in new[]{(Right-.45,1.15),(Right-.55,1.95),(Right-1.3,1.05),(Left+.5,1.0)})if(w<s.Back-.3)s.Spots.Add(new Spot(s.At(a,w),Kind.Under));
            foreach(var (a,w) in new[]{(.75,1.15),(1.6,.95),(2.45,1.2),(3.3,1.0),(4.1,1.25),(1.2,2.0),(2.1,2.1),(3.0,2.0)})if(w<b.Walk-.4&&Free(a,w,.32f)&&!Door(s.At(a,w),b.Id))s.Spots.Add(new Spot(s.At(a,w),Kind.Outside));
            if(s.Spots.Count<Seats+6){s.Spots.Clear();return false;}return true;
        }
        private static bool Door(TrafficVector at,int block){foreach(var q in SpatialCityPlaces.All)if(q.Block==block&&q.Kind==SpatialCityPlaces.Kind.Shop&&(new TrafficVector(q.At.x,q.At.z)-at).SquareLength<2)return true;return false;}
        private static StaticBoxContact Box(Stop s,double a0,double a1,double w0,double w1,float y0,float y1)
        {var p=s.At(a0,w0);var q=s.At(a1,w1);return new StaticBoxContact(new Vector3((float)Math.Min(p.X,q.X),y0,(float)Math.Min(p.Z,q.Z)),new Vector3((float)Math.Max(p.X,q.X),y1,(float)Math.Max(p.Z,q.Z)));}
        public const float High=2.55f,Bench=.46f,Post=.62f;
        // Where the post with the sign stands, along the kerb.
        public const double Sign=.95;
        private static void Build(Stop s,List<StaticBoxContact> list)
        {
            float y=(float)s.Ground;if(s.Outer)
            {
                // Beside roads that lie at any angle its boxes are turned.
                void Turned(double a0,double a1,double w0,double w1,float y0,float y1){var m=s.At((a0+a1)*.5,(w0+w1)*.5);list.Add(StaticBoxContact.Turned(new Vector3((float)m.X,(y0+y1)*.5f,(float)m.Z),new Vector3((float)(a1-a0)*.5f,(y1-y0)*.5f,(float)(w1-w0)*.5f),new Vector3((float)s.Way.X,0,(float)s.Way.Z)));}
                Turned(Left,Right,s.Back-.05,s.Back+.05,y,y+High);Turned(Left+.35,Left+.35+Seats*.78,s.Back-.62,s.Back-.22,y,y+Bench);
                // Left side has a full glass windscreen; right side is open with only a slim support post.
                Turned(Left-.05,Left+.05,s.Back-1.05,s.Back+.05,y,y+High);Turned(Right-.05,Right+.05,s.Back-.12,s.Back+.05,y,y+High);
                Turned(Sign-.05,Sign+.05,Post-.05,Post+.05,y,y+2.9f);return;
            }
            list.Add(Box(s,Left,Right,s.Back-.05,s.Back+.05,y,y+High));list.Add(Box(s,Left+.35,Left+.35+Seats*.78,s.Back-.62,s.Back-.22,y,y+Bench));
            list.Add(Box(s,Left-.05,Left+.05,s.Back-1.05,s.Back+.05,y,y+High));list.Add(Box(s,Right-.05,Right+.05,s.Back-.12,s.Back+.05,y,y+High));
            list.Add(Box(s,Sign-.05,Sign+.05,Post-.05,Post+.05,y,y+2.9f));
        }
    }
}
