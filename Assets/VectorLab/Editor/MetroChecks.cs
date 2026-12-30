using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The underground: a track one can really ride on, trains that keep their times, and people who get on and off.
    public static class MetroChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Metro: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Run(){Track();Times();SpatialCity.Use(SpatialCity.Plan.Seoul);try{Track();Times();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        public static void People(){Life();Lively();SpatialCity.Use(SpatialCity.Plan.Seoul);try{Life();Lively();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
        // Every train keeps to the track and to its times, and its doors open only where it stands.
        private static void Times()
        {
            foreach(var each in MetroTrack.All)Times(each);}
        private static void Times(MetroTrack t)
        {
            var before=new double[t.Trains];for(int i=0;i<t.Trains;i++)before[i]=t.Train(i,-.05,out _,out _,out _);double fast=0;var stood=new HashSet<(int,int)>();
            for(double time=0;time<t.Loop+1;time+=.05)
            {
                for(int i=0;i<t.Trains;i++)
                {
                    double s=t.Train(i,time,out int stop,out double since,out double speed),went=Math.IEEERemainder(s-before[i],t.Length);before[i]=s;Require(went>=-1e-6&&Math.Abs(went-speed*.05)<.05,F($"Train {i} rolls evenly at {time:F2} s: {went:F3} m at {speed:F2} m/s"));fast=Math.Max(fast,speed);
                    if(since<MetroLine.Stands){Require(speed==0&&Math.Abs(s-t.Mark[stop])<1e-6,"It stands at its mark");stood.Add((i,stop));if(since>.1)Require(t.Last(stop,time)==i&&Math.Abs(t.Since(stop,time)-since)<1e-6,F($"The platform knows its train: {t.Last(stop,time)} for {i}, {t.Since(stop,time):F2} for {since:F2}"));}else Require(MetroLine.Open(since)==0,"Doors open on the way");
                    for(int k=0;k<i;k++)Require(Math.Abs(Math.IEEERemainder(s-before[k],t.Length))>70,F($"Two trains too close at {time:F1} s"));
                }
                for(int stop=0;stop<t.Stops.Length;stop++){double since=t.Since(stop,time),wait=MetroLine.Wait(since,t.Round);Require(wait>=0&&wait<t.Round&&MetroLine.Boards(t.Since(stop,time+wait)),F($"{wait:F1} s to wait at {time:F1} s"));}
            }
            Require(stood.Count==t.Trains*t.Stops.Length,"Every train calls at every stop");
            // Nobody is shut in: every door of every car opens onto the platform.
            for(int c=0;c<MetroLine.Cars;c++)for(int k=0;k<MetroLine.CarDoors;k++){Require(MetroLine.AtPlatform(c,k),F($"Door {k} of car {c} opens onto a wall"));float x=(c-(MetroLine.Cars-1)*.5f)*MetroLine.Car+MetroLine.DoorAt(k);int d=c*MetroLine.CarDoors+k;Require(Math.Abs(x-MetroLine.Door(d))<.01f&&Math.Abs(x)+MetroLine.DoorHalf<MetroLine.Platform*.5f,F($"Door {k} of car {c} at {x:F2}"));}
            // The cars stand where the doors of the platform are.
            foreach(var call in t.Calls)for(int c=0;c<MetroLine.Cars;c++){var car=t.Car(t.Mark[call.Index],c);var want=call.At(call.W*.5f+(c-(MetroLine.Cars-1)*.5f)*MetroLine.Car,call.D-MetroLine.Edge*.5f);Require((car.At-want).magnitude<.02f&&Vector3.Dot(car.Way,call.Right)>.9999f&&Vector3.Dot(car.Side,call.Into)>.9999f,F($"Car {c} at {MetroLine.Name(call.Station,false)}: {car.At} for {want}"));}
            Debug.Log(F($"METRO TIMES {SpatialCity.Current} line {t.Line+1} {MetroLine.Way(t.Way,false)}: {t.Trains} trains, one every {t.Round:F0} s, up to {fast*3.6:F0} km/h, once round in {t.Loop:F0} s"));
        }
        // A quarter of an hour among the passengers.
        private static void Life()
        {
            var clock=System.Diagnostics.Stopwatch.StartNew();var life=new MetroLife(MetroTrack.All,0);double ready=clock.Elapsed.TotalMilliseconds;int stations=life.Stations.Length;double loop=0;foreach(var one in life.Tracks)loop=Math.Max(loop,one.Loop);double runs=Math.Max(900,loop*2);var rode=new HashSet<(int,int)>();var houses=new Indoor[stations];for(int i=0;i<stations;i++){houses[i]=new Indoor(life.Stations[i]);houses[i].ShutEdges(false);}var last=new Dictionary<MetroLife.Rider,(bool,double,double,double)>();double longest=0,close=99;int inside=0,looks=0,most=0;string bad="";var walls=new Dictionary<string,int>();string leap="";int hall=0,below=0,many=0,sits=0,stands=0,talks=0,waits=0;clock.Restart();
            const double dt=1/60.0;for(int k=0;k<runs*60;k++)
            {
                double time=k*dt;life.Step(dt,time);
                foreach(var p in life.People)
                {
                    if(p.Now==MetroLife.State.Gone){last.Remove(p);continue;}if(last.TryGetValue(p,out var q)&&q.Item1==p.Aboard){double step=Math.Sqrt((p.X-q.Item2)*(p.X-q.Item2)+(p.Z-q.Item3)*(p.Z-q.Item3));if(step>longest){longest=step;leap=F($"{p.Now} {p.At} {p.Level} {p.X:F1} {p.Z:F1} seat {p.Seat:F1}");}}
                    else if(last.ContainsKey(p)){if(p.Aboard)rode.Add((p.Call.Id,0));else rode.Add((p.Now==MetroLife.State.Gone?-1:p.Call.Id,1));if(p.Aboard)Require(MetroLine.Open(p.Call.Since(time))>.7,F($"Through shut doors at {time:F1} s: {MetroLine.Open(p.Call.Since(time)):F2}"));}
                    last[p]=(p.Aboard,p.X,p.Z,0);if(k%30!=0)continue;
                    if(p.Aboard){Require(Math.Abs(p.X)<MetroLine.Car*.5-.3&&p.Z<MetroLine.Half-.1&&p.Z>-MetroLine.Half-.4,F($"In the car: {p.X:F2} {p.Z:F2} {p.Now}"));continue;}
                    // Nobody walks through walls, benches or pillars.
                    if(p.Level==0&&!p.OnStairs)hall++;else below++;if(p.Now==MetroLife.State.Wait||p.Now==MetroLife.State.Queue){waits++;if(p.Seat>.9)sits++;else if(p.Speed<.05)stands++;if(p.Chats)talks++;}
                    // Whoever sits, or stands in a closet, is where the furniture is.
                    if(p.Seat>0)continue;looks++;var house=houses[p.Stop];float up=life.Height(p,p.X,p.Z);var at=life.Stations[p.Stop].At((float)p.X,(float)p.Z,up);if(p.Level==0&&!p.OnStairs&&p.Z<.2)
                    {
                        // On the way from the street and back they keep to the stairs and the passages.
                        var way=SpatialCityEntrances.Of(life.Stations[p.Stop]);bool on=way.Holds(at.x,at.z,.05f)||p.Z>-.1&&p.X>SpatialCityEntrances.OpenFrom-.1&&p.X<SpatialCityEntrances.OpenTo+.1;foreach(var e in way.Exits){e.Local(at.x,at.z,out float side,out float ahead);on|=Math.Abs(side)<SpatialCityEntrances.Half&&ahead<SpatialCityEntrances.End+.1f;}
                        if(!on){inside++;string where=F($"passage {p.Now} {Math.Round(p.X)} {Math.Round(p.Z)}");walls[where]=walls.TryGetValue(where,out int m)?m+1:1;}continue;
                    }foreach(var b in Solid(house,at)){inside++;string where=F($"{p.Now} {p.Level} {Math.Round(p.X)} {Math.Round(p.Z)}");walls[where]=walls.TryGetValue(where,out int n)?n+1:1;break;}
                }
                if(k%30==0){int riding=0;foreach(var p in life.People)if(p.Aboard&&p.Goal>=0)riding++;most=Math.Max(most,riding);for(int i=0;i<life.People.Count;i++)for(int j=0;j<i;j++){var a=life.People[i];var c=life.People[j];if(a.Seat>.9&&c.Seat>.9&&a.Aboard&&c.Aboard&&a.Train==c.Train&&a.Car==c.Car)close=Math.Min(close,Math.Sqrt((a.X-c.X)*(a.X-c.X)+(a.Z-c.Z)*(a.Z-c.Z)));}}
            }
            many=Math.Max(1,(int)(runs*2));string does="";foreach(MetroLife.Does d in Enum.GetValues(typeof(MetroLife.Does)))if(life.Done.TryGetValue(d,out int often))does+=F($" {d} {often},");string life_=F($"in a station {hall/(double)many/stations:F1} in the hall and {below/(double)many/stations:F1} below at a time; of those who wait {100.0*sits/Math.Max(1,waits):F0} % sit, {100.0*stands/Math.Max(1,waits):F0} % stand, {100.0*talks/Math.Max(1,waits):F0} % talk;{does} {life.Lines} ways not found; ready in {ready:F0} ms, a second takes {clock.Elapsed.TotalMilliseconds/(many*.5):F2} ms");int fewest=99,movers=0;foreach(var p in life.People)if(p.Goal>=0){movers++;fewest=Math.Min(fewest,p.Trips);}foreach(var w in walls)bad+=" ["+w.Key+"] "+w.Value;
            string log=F($"{movers} people, {life.Changed} changed lines, {life.Boarded} got on, {life.Left} off, {life.Missed} too late, at least {fewest} trips each, up to {most} riding, longest step {longest*100:F1} cm ({leap}), {inside} of {looks} looks in something solid{bad} | {life_}");Debug.Log(F($"METRO PEOPLE {SpatialCity.Current}: {log}"));
            // All that a station is for, and the train is waited for on the benches as well as on their feet, by some with a friend.
            for(var d=MetroLife.Does.Ticket;d<=MetroLife.Does.Stands;d++)Require(life.Done.TryGetValue(d,out int how)&&how>=10,F($"{d} is done: ")+log);Require(sits>waits*.06&&stands>waits*.12&&talks>waits*.06,"They sit, stand and talk while they wait: "+log);Require(life.Lines<12,"They find their ways: "+log);
            // In both directions at every station.
            foreach(var one in life.Tracks)foreach(var call in one.Calls){string there=F($"{MetroLine.Name(call.Station,false)}, line {one.Line+1}, {MetroLine.Way(one.Way,false)}: ");Require(rode.Contains((call.Id,0)),there+"nobody gets on");Require(rode.Contains((call.Id,1)),there+"nobody gets off");}Require(!SpatialCity.Seoul||life.Changed>3,"Some change from one line to the other: "+life.Changed);
            // What they do in between takes its time.
            Require(fewest>=1&&life.Boarded>movers*1.3,"All of them travel: "+log);Require(longest<.06,"Nobody jumps: "+log);Require(inside<looks*.004,"Nobody walks through things: "+log);Require(close>.35,F($"One to a seat: {close:F2} m"));
        }
        // Where the player stands there is something to see: the hall stays lively for as long as they are in it.
        private static void Lively()
        {
            // Three times ten minutes: how often a door is shut comes out between 0.3 and 1.3 for a single one.
            string log="";double all=0;int least=99,most=0,n=0;const double dt=1/30.0;var busy=new Dictionary<MetroLife.Does,double>();double shut=0;
            foreach(int seed in new[]{7,8,9}){var life=new MetroLife(MetroTrack.All,0,seed,null,0){PlayerIn=true,PlayerStop=0,PlayerLevel=0,PlayerX=13,PlayerZ=5};for(int k=0;k<600*30;k++)
            {
                life.Step(dt,k*dt);if(k%30!=0)continue;int hall=0,at=0;foreach(var p in life.People)if(!p.Aboard&&p.Now!=MetroLife.State.Gone&&p.Stop==0&&p.Level==0&&!p.OnStairs&&p.Z>0){hall++;if(p.At!=MetroLife.Does.Nothing){at++;busy[p.At]=busy.TryGetValue(p.At,out double b)?b+1:1;}}
                for(int c=0;c<6;c++)if(life.Closed(0,c))shut++;n++;all+=hall;least=Math.Min(least,hall);most=Math.Max(most,hall);if(k%1800==0)log+=" "+hall+"/"+at;
            }}
            string does="";does=F($"doors shut {shut/n:F2},");foreach(var b in busy)does+=F($" {b.Key} {b.Value/n:F1}");log=F($"{all/n:F1} in the hall, {least} to {most};{log};{does}");Debug.Log(F($"METRO HALL {SpatialCity.Current}: {log}"));Require(all/n>=14&&least>=5&&most<=50&&shut/n>.4,"The hall of the player is lively: "+log);
        }
        // The cars themselves: no two faces in one plane, which would flicker; shade where it belongs; a seat for every place.
        public static void Train()
        {
            string bad="",log="";int faces=0;
            for(int car=0;car<MetroLine.Cars;car++)
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();var t=new MetroTrain(car);var shape=t.Build();var whole=new MapBuilder();whole.Append(shape);whole.Append(MetroTrain.Boards(car,MetroTrack.Current,0));for(int leaf=0;leaf<2;leaf++)whole.Append(new MetroTrain(car,leaf).Build());
                var m=whole.ToMesh();faces+=m.High.Length/3;string same=Flickers(m,out int n);if(n>0)bad+=F($"\nCar {car}: {n} faces in one plane:{same}");log+=F($" car {car}: {m.High.Length/3} triangles in {clock.ElapsedMilliseconds} ms;");
                foreach(var u in m.Uv)Require(!float.IsNaN(u.z)&&u.z>=0&&u.z<2.5f,"Light of "+u.z);
                float floor=t.LightAt(new Vector3(0,0,0),Vector3.up),under=t.LightAt(new Vector3(0,0,-1.2f),Vector3.up),wall=t.LightAt(new Vector3(-1.2f,1.4f,-MetroLine.Inside),Vector3.forward),seat=t.LightAt(new Vector3(0,.44f,-1.2f),Vector3.up),top=t.LightAt(new Vector3(0,MetroLine.High-.035f,0),Vector3.down);
                Require(under<floor*.5f&&seat>under*1.6f&&floor<.9f&&wall<.95f&&top<floor,F($"Light: floor {floor:F2}, under a seat {under:F2}, on it {seat:F2}, wall {wall:F2}, ceiling {top:F2}"));if(car==1)log+=F($" light floor {floor:F2}, under a seat {under:F2}, on it {seat:F2}, wall {wall:F2}, ceiling {top:F2};");
            }
            foreach(var s in MetroTrack.Current.Stops){foreach(var h in s.Halls){var room=h.Fill();var m=new MapBuilder();m.Append(room.Mesh);m.Append(room.Boards);string same=Flickers(m.ToMesh(),out int n);log+=F($" {MetroLine.Name(s.Number,false)} {h.Fit}: {n} in one plane;");if(n>0)bad+=F($"\n{MetroLine.Name(s.Number,false)} {h.Fit} {h.Level}: {n} faces in one plane:{same}");}}
            var fold=MetroTrain.Bellows(out var share);Require(share.Length==fold.Vertices.Length&&share.Length>100,"Folds between the cars");
            foreach(var s in MetroLine.Seats)Require(Math.Abs(s.X)<MetroLine.Car*.5f-.5f,"A seat in the wall");Debug.Log("VECTOR LAB METRO TRAIN |"+log);Require(bad=="",bad);
        }
        // Faces that lie in one plane, look the same way and cover one another in part.
        private static string Flickers(SpatialDrivingRoadPreset.SurfaceMesh m,out int count)
        {
            var planes=new Dictionary<(int,int),List<(float A0,float A1,float B0,float B1,float At,Vector3 Uv)>>();count=0;string text="";
            for(int i=0;i+3<m.Vertices.Length;i++)
            {
                // Quads are laid down four corners at a time.
                var n=m.Normals[i];int axis=Math.Abs(n.x)>.9999f?0:Math.Abs(n.y)>.9999f?1:Math.Abs(n.z)>.9999f?2:-1;if(axis<0||(m.Normals[i+3]-n).sqrMagnitude>1e-8f||(m.Normals[i+1]-n).sqrMagnitude>1e-8f)continue;Vector3 a=m.Vertices[i],b=m.Vertices[i+1],c=m.Vertices[i+2],d=m.Vertices[i+3];if((a+c-b-d).sqrMagnitude>1e-6f||Math.Abs(a[axis]-c[axis])>1e-4f)continue;
                int p=(axis+1)%3,q=(axis+2)%3;float a0=Math.Min(a[p],Math.Min(b[p],c[p])),a1=Math.Max(a[p],Math.Max(b[p],c[p])),b0=Math.Min(a[q],Math.Min(b[q],c[q])),b1=Math.Max(a[q],Math.Max(b[q],c[q]));if((a1-a0)*(b1-b0)<1e-6f)continue;i+=3;
                float at=a[axis];int way=axis*2+(n[axis]>0?1:0),cell=(int)Math.Floor(at/.0008f);bool hit=false;for(int k=-1;k<=1&&!hit;k++)if(planes.TryGetValue((way,cell+k),out var list))foreach(var o in list)
                {
                    float w=Math.Min(a1,o.A1)-Math.Max(a0,o.A0),h=Math.Min(b1,o.B1)-Math.Max(b0,o.B0);if(Math.Abs(o.At-at)>.0008f||w<.002f||h<.002f||w*h<2e-5f)continue;
                    if(Same(o.Uv,m.Uv[i-3]))continue;count++;if(count<60)text+=F($"\n  {"xyz"[axis]}={at:F3} {"xyz"[p]} {Math.Max(a0,o.A0):F2}..{Math.Min(a1,o.A1):F2} {"xyz"[q]} {Math.Max(b0,o.B0):F2}..{Math.Min(b1,o.B1):F2} pictures {Ink(o.Uv)} {Ink(m.Uv[i-3])}");hit=true;break;
                }
                if(!planes.TryGetValue((way,cell),out var own))planes.Add((way,cell),own=new List<(float,float,float,float,float,Vector3)>());own.Add((a0,a1,b0,b1,at,m.Uv[i-3]));
            }
            return text;
        }
        // Two of one plain colour may lie on each other: nobody sees which is in front.
        private static bool Same(Vector3 a,Vector3 b)=>Ink(a)==Ink(b)&&Ink(a).StartsWith("ink")&&Math.Abs(a.z-b.z)<.5f;
        private static string Ink(Vector3 u){int c=(int)(u.x*8)+8*(int)((1-u.y)*8);return c==63?"ink "+((int)((u.x*8-7)*8)+8*(int)(((1-u.y)*8-7)*8)):"cell "+c;}
        // From one end of the train to the other on foot, through the folds between the cars; and not out of its ends or shut doors.
        public static void Walk()
        {
            var t=MetroTrack.Current;var far=new FootWorld.Hull{At=new Game.Traffic.TrafficVector(9000,9000),HalfLength=2,HalfWidth=1};var car=new Indoor(t.Calls[0],0);var r=car.Rooms[0];var from=r.At(r.W*.5f,r.D*.5f);var p=new FootPlayer(new Game.Traffic.TrafficVector(from.x,from.z),Math.Atan2(r.Right.z,r.Right.x));int now=0,passed=0;double y=r.Corner.y;
            foreach(int way in new[]{1,-1,1})
            {
                for(int i=0;i<120*45;i++)
                {
                    var world=new FootWorld((a,b)=>{double f=car.Floor(a,y,b);Require(!double.IsNaN(f),F($"No floor at {a} {b} in car {now}"));return f;}){House=car,Below=true};world.Gather(p.Position,far);p.Step(new Game.Traffic.TrafficVector(r.Right.x,r.Right.z)*way,false,world);
                    r.Local(p.Position.X,p.Position.Z,out float a,out float b);Require(b>.1f&&b<r.D-.1f,F($"Through the wall of car {now}: {a:F2} {b:F2}"));int next=MetroLine.Next(now,a);if(next!=now){now=next;passed++;car=new Indoor(t.Calls[0],now);r=car.Rooms[0];}
                }
                Require(now==(way>0?MetroLine.Cars-1:0),F($"Stuck in car {now} on the way {way}"));r.Local(p.Position.X,p.Position.Z,out float e,out _);Require(way>0?e<r.W-.4f:e>.4f,F($"Out of the end of the train: {e:F2}"));
            }
            Require(passed==(MetroLine.Cars-1)*3,"Cars changed "+passed);
            // In the bends the ends of two cars never meet, and the cars stay clear of the tunnel.
            double least=9,out_=-9;for(double s=0;s<t.Length;s+=1.5)for(int c=0;c<MetroLine.Cars;c++)
            {
                var a=t.Car(s,c);if(c>0){var b=t.Car(s,c-1);foreach(float z in new[]{-MetroLine.Half,MetroLine.Half})least=Math.Min(least,Vector3.Dot(a.Point(new Vector3(-MetroLine.Car*.5f+MetroLine.Gap,1,z))-b.Point(new Vector3(MetroLine.Car*.5f-MetroLine.Gap,1,z)),b.Way));}
                foreach(float x in new[]{-MetroLine.Car*.5f+MetroLine.Gap,-5,0,5,MetroLine.Car*.5f-MetroLine.Gap})foreach(float z in new[]{-MetroLine.Half,MetroLine.Half}){double at=s+(c-(MetroLine.Cars-1)*.5)*MetroLine.Car+x;double off=99;for(double d=-1;d<=1;d+=.5){var m=t.At(at+d)-a.Point(new Vector3(x,0,z));off=Math.Min(off,Math.Sqrt(m.x*m.x+m.z*m.z));}double wide=MetroLine.Edge*.5+.72*Widens(t,at);out_=Math.Max(out_,off-wide);}
            }
            Debug.Log(F($"VECTOR LAB METRO WALK PASS | {passed} times from car to car, {least*100:F0} cm between two cars at the least, {-out_*100:F0} cm to the tunnel"));Require(least>.03,F($"Two cars touch: {least:F2}"));Require(out_<-.02,F($"A car runs into the tunnel: {out_:F2}"));Aboard();
        }
        // Through every door of every edge on foot: over the sill one still belongs to that storey, which is how the game knows who gets on.
        // The view of somebody with the back to the tracks, turned all round: it stays before the glass, where the floor is.
        public static void View()
        {
            var was=SpatialCity.Current;int looks=0;float nearest=99;try
            {
                foreach(var plan in new[]{SpatialCity.Plan.Town,SpatialCity.Plan.Seoul})
                {
                    SpatialCity.Use(plan);var houses=new Dictionary<SpatialCityVenues.Site,Indoor>();foreach(var track in MetroTrack.All)foreach(var c in track.Calls)
                    {
                        if(!houses.TryGetValue(c.Site,out var house))houses[c.Site]=house=new Indoor(c.Site);float y=c.At(0,0).y;foreach(float along in new[]{4f,c.W*.5f,c.W-4})foreach(float zoom in new[]{1f,2f})
                        {
                            var at=c.At(along,c.Edge-.6f);var cam=new FootCamera{Hold=1e6f};cam.Magnify(zoom>1?-7:0);cam.Yaw=0;
                            for(int k=0;k<72;k++)
                            {
                                cam.Turn(5,k%9==0?-20:k%9==4?20:0);cam.Step(.016f,at,0,0,(a,b)=>house.Sight(a,b,.22f),(a,b)=>{double g=house.Floor(a,y,b);return double.IsNaN(g)?99:g;});var d=cam.Eye-c.At(0,0);float b_=d.x*c.Into.x+d.z*c.Into.z;nearest=Math.Min(nearest,c.Edge-b_);looks++;
                                Require(b_<c.Edge&&cam.Eye.y-y<3.6f,F($"The view goes to {b_:F2} of {c.Edge:F2}, {cam.Eye.y-y:F2} m up, at {MetroLine.Name(c.Station,false)} in {plan}"));
                            }
                        }
                    }
                }
            }
            finally{SpatialCity.Use(was);}
            Debug.Log(F($"VECTOR LAB METRO VIEW PASS | {looks} looks, at least {nearest:F2} m before the glass"));
        }
        // With the door shut nobody gets there.
        private static void Aboard()
        {
            var was=SpatialCity.Current;int through=0;try
            {
                foreach(var plan in new[]{SpatialCity.Plan.Town,SpatialCity.Plan.Seoul})
                {
                    SpatialCity.Use(plan);var houses=new Dictionary<SpatialCityVenues.Site,Indoor>();var far=new FootWorld.Hull{At=new Game.Traffic.TrafficVector(9000,9000),HalfLength=2,HalfWidth=1};
                    foreach(var track in MetroTrack.All)foreach(var c in track.Calls)
                    {
                        if(!houses.TryGetValue(c.Site,out var house))houses[c.Site]=house=new Indoor(c.Site);var into=new Game.Traffic.TrafficVector(c.Into.x,c.Into.z).Normalized;double y=c.At(0,0).y;
                        foreach(bool open in new[]{true,false})for(int k=0;k<MetroLine.Doors;k++)
                        {
                            house.ShutDoors(c.Level,c.Back,!open);var from=c.At(c.W*.5f+MetroLine.Door(k),c.Edge-1.1f);var p=new FootPlayer(new Game.Traffic.TrafficVector(from.x,from.z),into.Angle);bool on=false;var world=new FootWorld((a,b)=>{double g=house.Floor(a,y,b);return double.IsNaN(g)?y:g;}){House=house,Below=true};
                            for(int i=0;i<120*3&&!on;i++){world.Gather(p.Position,far);p.Step(into,false,world);var d=new Vector3((float)p.Position.X,0,(float)p.Position.Z)-c.At(0,0);on=Vector3.Dot(new Vector3(d.x,0,d.z),c.Into)>c.Edge+.12f&&house.RoomAt(p.Position.X,y,p.Position.Z)==c.Level;}
                            Require(on==open,F($"Door {k} of {MetroLine.Name(c.Station,false)}, line {track.Line+1} way {track.Way} in {plan}, {(open?"open: nobody gets on":"shut: somebody gets through")}"));if(on)through++;
                        }
                        house.ShutDoors(c.Level,c.Back,true);
                    }
                }
            }
            finally{SpatialCity.Use(was);}
            Debug.Log("VECTOR LAB METRO DOORS PASS | on through "+through+" doors on foot, both ways on every line");
        }
        private static double Widens(MetroTrack t,double s){double most=9e9;foreach(double m in t.Mark)most=Math.Min(most,Math.Abs(Math.IEEERemainder(s-m,t.Length))-MetroTrack.Hall);return Math.Max(0,Math.Min(1,most/9));}
        // Nothing is silent, clips or ends with a click; the motors sing only while they work, and what is far away is faint.
        public static void Sounds()
        {
            string log="";double Loud(float[] d,int from=0,int to=-1){double sum=0;if(to<0)to=d.Length;for(int i=from;i<to;i++){Require(!float.IsNaN(d[i])&&Math.Abs(d[i])<=1,"A sound out of bounds");sum+=d[i]*d[i];}return Math.Sqrt(sum/Math.Max(1,to-from));}
            foreach(TrainSounds.Noise n in Enum.GetValues(typeof(TrainSounds.Noise))){var d=TrainSounds.Create(n);double l=Loud(d);Require(l>.01&&Math.Abs(d[d.Length-1])<.01&&Math.Abs(d[0])<.05,F($"Sound {n}: {l:F3}"));log+=F($" {n} {l:F3}");Keep(n.ToString(),d,1,TrainSounds.Rate);}
            // A ride from one stop to the next as the game sets it, in the car and on the platform.
            const int rate=48000,block=512;var t=MetroTrack.Current;foreach(bool ride in new[]{true,false})
            {
                var synth=new TrainSynth(rate);double from=ride?MetroLine.Stands-3:t.Round-14,all=ride?t.Run[0]+6:14+MetroLine.Stands+12;var data=new float[(int)(all*rate/block)*block*2];var part=new float[block*2];var clock=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i*block*2<data.Length;i++){double time=t.Due[0]+from+i*block/(double)rate;MetroLine.Hears(t,time,0,ride?0:-1,synth);synth.Loud=1;synth.Hall=ride?0:1;synth.Fill(part,2);Array.Copy(part,0,data,i*block*2,part.Length);}
                double cost=clock.Elapsed.TotalSeconds/all;double At(double a,double b)=>Loud(data,(int)(a*rate)*2,(int)(b*rate)*2);Keep(ride?"ride":"platform",data,2,rate);
                if(ride){double stands=At(0,2.5),fast=At(all*.5-3,all*.5+3);Require(fast>stands*2.5&&stands>.002&&fast<.5,F($"Standing {stands:F3}, fast {fast:F3}"));log+=F($" | standing {stands:F3}, fast {fast:F3}, {cost*100:F1} % of a core");}
                else{double early=At(0,2),near=At(10.5,13.5),after=At(all-3,all-.5);Require(near>early*2&&near>after*1.3,F($"Before {early:F3}, coming in {near:F3}, gone {after:F3}"));log+=F($" | before {early:F3}, coming in {near:F3}, gone {after:F3}");}
                Require(cost<.2,F($"The sound card waits: {cost*100:F0} % of a core"));
            }
            for(double f=0;f<110;f+=.5)Require(TrainSynth.Switches(f)>200&&TrainSynth.Switches(f)<900,"The inverter at "+f);
            // The loudspeakers leave the pitch of a voice as it is.
            var said=new float[22050];for(int i=0;i<said.Length;i++)said[i]=(float)(Math.Sin(i*2*Math.PI*400/22050)*.4);foreach(bool hall in new[]{true,false}){var shaped=TrainVoice.Shape(said,22050,hall);int turns=0;for(int i=2001;i<20000;i++)if(shaped[i-1]<0&&shaped[i]>=0)turns++;double pitch=turns*22050.0/18000;Require(Math.Abs(pitch-400)<12,F($"The voice of the train: {pitch:F0} Hz"));Require(Loud(shaped)>.02,"It speaks");}
            Voices(ref log);Debug.Log("VECTOR LAB METRO SOUNDS PASS |"+log);
        }
        // Every announcement is there in four languages, and all four are said before the train stands or the doors open.
        private static void Voices(ref string log)
        {
            double Seconds(string name)
            {
                // The last page of an Ogg file tells its samples, the first one how many there are in a second.
                string path="Assets/VectorLab/Game/City/Resources/"+MetroLine.Voices+name+".ogg";Require(System.IO.File.Exists(path),"No recording "+name);var d=System.IO.File.ReadAllBytes(path);int last=-1;for(int i=0;i+14<d.Length;i++)if(d[i]=='O'&&d[i+1]=='g'&&d[i+2]=='g'&&d[i+3]=='S')last=i;int head=28;Require(last>0&&d[head]==1&&d[head+1]=='v',"No Vorbis in "+name);
                double all=BitConverter.ToInt64(d,last+6)/(double)BitConverter.ToInt32(d,head+12);Require(all>.8&&all<9,F($"{name} takes {all:F1} s"));return all;
            }
            double called=0,told=0;for(int s=0;s<MetroLine.Count;s++)
            {
                double a=MetroLine.Melody,b=0;foreach(string tongue in MetroLine.Tongues){a+=Seconds(MetroLine.Said("comes",s,tongue))+TrainVoice.Tail(true);b+=Seconds(MetroLine.Said("this",s,tongue))+TrainVoice.Tail(false)+MetroLine.Breath;Seconds(MetroLine.Said("next",s,tongue));}called=Math.Max(called,a);told=Math.Max(told,b);
            }
            Require(told<=MetroLine.Told,F($"The name of a stop takes {told:F1} s"));double shuts=0;foreach(string tongue in new[]{"ko","en"})shuts+=Seconds(MetroLine.Said("shuts",0,tongue))+TrainVoice.Tail(true);Require(shuts<5,F($"The doors wait for {shuts:F1} s of words"));
            var was=SpatialCity.Current;try{foreach(var plan in new[]{SpatialCity.Plan.Town,SpatialCity.Plan.Seoul}){SpatialCity.Use(plan);double room=99;foreach(var each in MetroTrack.All)room=Math.Min(room,each.Round-MetroLine.Called(each.Round));Require(called<room+2.5,F($"{plan}: a train is announced for {called:F1} s, {room:F1} s before it stands"));foreach(var each in MetroTrack.All)foreach(double run in each.Run)Require(run>MetroLine.Told+2,F($"Only {run:F0} s to the next stop"));}}finally{SpatialCity.Use(was);}
            log+=F($" | a train is announced in {called:F1} s, a stop in {told:F1} s, in {MetroLine.Tongues.Length} languages");
        }
        // For listening and for pictures of them, when a folder is named.
        private static void Keep(string name,float[] data,int channels,int rate){string folder=Environment.GetEnvironmentVariable("VECTOR_LAB_SOUNDS");if(!string.IsNullOrEmpty(folder))System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+".wav"),WaveFile.Encode(data,data.Length,channels,rate));}
        private static readonly List<StaticBoxContact> found=new List<StaticBoxContact>();
        private static List<StaticBoxContact> Solid(Indoor house,Vector3 at)
        {found.Clear();var near=new List<StaticBoxContact>();house.Solids(at.x,at.z,.1f,at.y,near);foreach(var b in near)if(FootWorld.Touch(b,new Game.Traffic.TrafficVector(at.x,at.z),.08,out _,out _))found.Add(b);return found;}
        // Both directions of every line: whole, not steep, not too tight, clear of each other and of the stations.
        private static void Track()
        {
            var all=MetroTrack.All;Require(all.Length==(SpatialCity.Seoul?3:2),F($"{all.Length} tracks in {SpatialCity.Current}"));var paths=new Vector3[all.Length][];string log="";
            for(int l=0;l<all.Length;l++)
            {
                var t=all[l];int n=(int)(t.Length*2);var p=paths[l]=new Vector3[n];for(int i=0;i<n;i++)p[i]=t.At(i*t.Length/n);double steep=0,bend=0,low=0;
                for(int i=0;i<n;i++)
                {
                    var a=p[i];var b=p[(i+1)%n];var c=p[(i+6)%n];var d=p[(i+7)%n];var u=b-a;var v=d-c;Require(u.magnitude<.75f&&u.magnitude>.3f,F($"The track is broken at {a}: {u.magnitude:F2}"));steep=Math.Max(steep,Math.Abs(u.y)/u.magnitude);low=Math.Min(low,a.y);
                    bend=Math.Max(bend,Math.Acos(Math.Min(1,(u.x*v.x+u.z*v.z)/Math.Sqrt((u.x*u.x+u.z*u.z)*(v.x*v.x+v.z*v.z))))/3);
                }
                log+=F($"\n  line {t.Line+1} {MetroLine.Way(t.Way,false)}: {t.Length:F0} m, {t.Trains} trains every {t.Round:F1} s, {steep*100:F1} % steep, bends of {1/bend:F0} m, {-low:F1} m deep");
                foreach(var c in t.Calls)log+=F($" | {MetroLine.Name(c.Station,false)} {c.Middle.x:F0} {c.Middle.z:F0} {(t.Mark[(c.Index+1)%t.Calls.Length]-t.Mark[c.Index]+t.Length)%t.Length:F0} m in {t.Run[c.Index]:F0} s");Require(steep<.085&&1/bend>40,"Trains can go there: "+log);
                // No tunnel runs through a station that is not its own.
                foreach(var way in SpatialCityEntrances.Ways){var s=way.Station;bool own=t.Stop(s)>=0;for(int i=0;i<n;i++){var d=p[i]-s.Corner;float x=d.x*s.Right.x+d.z*s.Right.z,z=d.x*s.Into.x+d.z*s.Into.z;if(x<-2.5f||x>s.PlatformWide+2.5f||z<-MetroLine.Edge-2.5f||z>s.HallDeep+2.5f)continue;bool atOwn=false;if(own)foreach(var c in t.Calls)if(c.Site==s&&(Math.Abs(Math.IEEERemainder(i*t.Length/n-t.Mark[c.Index],t.Length))<MetroTrack.Straight||Math.Abs(p[i].y-c.Y)<.5f)){atOwn=true;break;}if(atOwn)continue;float floor=s.At(0,0,s.LevelY(s.Halls.Length-1)).y;Require(p[i].y+MetroTrack.Roof<floor-MetroLine.Track,F($"Line {t.Line+1} cuts through {MetroLine.Name(s.Number,false)} at {p[i]}"));}}
            }
            // Where two of them meet, or one meets itself, one tunnel passes below the other.
            double near=99;string where="";for(int l=0;l<all.Length;l++)
            {
                var cells=new Dictionary<(int,int),List<int>>();var p=paths[l];for(int i=0;i<p.Length;i+=2){var c=((int)Math.Floor(p[i].x/6),(int)Math.Floor(p[i].z/6));if(!cells.TryGetValue(c,out var list))cells.Add(c,list=new List<int>());list.Add(i);}
                for(int m=l;m<all.Length;m++){var q=paths[m];for(int k=0;k<q.Length;k+=2)for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++)if(cells.TryGetValue(((int)Math.Floor(q[k].x/6)+u,(int)Math.Floor(q[k].z/6)+v),out var list))foreach(int i in list){if(m==l&&(Math.Abs(i-k)<60||Math.Abs(i-k)>p.Length-60))continue;double dx=q[k].x-p[i].x,dz=q[k].z-p[i].z;if(dx*dx+dz*dz>=4.9*4.9)continue;double gap=Math.Abs(q[k].y-p[i].y);if(gap<near){near=gap;where=F($"line {all[l].Line+1} {all[l].Way} at {p[i]} and line {all[m].Line+1} {all[m].Way} at {q[k]}");}}}
            }
            Debug.Log(F($"METRO {SpatialCity.Current}: {near:F1} m over each other at the least ({where}){log}"));Require(near>MetroTrack.Roof+MetroLine.Track,F($"Two tunnels in one place: {near:F1} m, {where}{log}"));
            // Both ways at every station, and all that belongs to a line is told apart.
            var forms=new HashSet<MetroLine.Form>();var routes=MetroLine.Routes;for(int s=0;s<MetroLine.Here;s++){var ways=new HashSet<(int,int)>();foreach(var t in all)foreach(var c in t.Calls)if(c.Station==s)ways.Add((t.Line,c.Way));forms.Add(MetroLine.FormOf(s));int want=0;for(int l=0;l<routes.Length;l++){int idx=Array.FindIndex(routes[l],q=>q.Stop==s);if(idx>=0)want+=MetroLine.Linear(l)&&(idx==0||idx==routes[l].Length-1)?1:2;}Require(ways.Count==want,F($"{MetroLine.Name(s,false)} has {ways.Count} edges (expected {want})"));foreach(var (line,way) in ways){int idx=Array.FindIndex(routes[line],q=>q.Stop==s);if(!MetroLine.Linear(line)||idx>0&&idx<routes[line].Length-1)Require(ways.Contains((line,1-way)),MetroLine.Name(s,false)+" has one direction only");}}Require(forms.Count>=(SpatialCity.Seoul?3:2),"Stations of one form only");
        }
        // How the stations look: no two alike.
        public static void Designs()
        {
            SpatialCity.Use(SpatialCity.Plan.Seoul);try
            {
                var seen=new Dictionary<string,string>();foreach(var way in SpatialCityEntrances.Ways){var s=way.Station;string name=MetroLine.Name(s.Number,false);string look=MetroLine.FormOf(s.Number)+" "+ShopRooms.StationLook(s.Number);Require(!seen.TryGetValue(look,out string other),name+" looks like "+other);seen.Add(look,name);
                    foreach(var h in s.Halls){var room=h.Fill();float light=0;var m=room.Mesh.ToMesh();foreach(var u in m.Uv)light+=u.z;Require(m.Vertices.Length>4000&&light/m.Uv.Length>.3f,name+" is dark or empty");}}
                Debug.Log("VECTOR LAB METRO DESIGNS PASS | "+seen.Count+" stations: "+string.Join("; ",seen.Values));
            }
            finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
    }
}
