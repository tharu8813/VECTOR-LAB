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
            var t=MetroTrack.Current;var before=new double[t.Trains];for(int i=0;i<t.Trains;i++)before[i]=t.Train(i,-.05,out _,out _,out _);double fast=0;var stood=new HashSet<(int,int)>();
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
            foreach(var site in t.Stops)for(int c=0;c<MetroLine.Cars;c++){var car=t.Car(t.Mark[t.Stop(site)],c);var want=site.At(site.PlatformWide*.5f+(c-(MetroLine.Cars-1)*.5f)*MetroLine.Car,site.HallDeep-MetroLine.Edge*.5f,site.LevelY(1));Require((car.At-want).magnitude<.02f&&Vector3.Dot(car.Way,site.Right)>.9999f&&Vector3.Dot(car.Side,site.Into)>.9999f,F($"Car {c} at {MetroLine.Name(t.Stop(site),false)}: {car.At} for {want}"));}
            Debug.Log(F($"METRO TIMES {SpatialCity.Current}: up to {fast*3.6:F0} km/h, once round in {t.Loop:F0} s"));
        }
        // A quarter of an hour among the passengers.
        private static void Life()
        {
            var t=MetroTrack.Current;var clock=System.Diagnostics.Stopwatch.StartNew();var life=new MetroLife(t,0);double ready=clock.Elapsed.TotalMilliseconds;var houses=new Indoor[t.Stops.Length];for(int i=0;i<t.Stops.Length;i++){houses[i]=new Indoor(t.Stops[i]);houses[i].ShutDoors(false);}var last=new Dictionary<MetroLife.Rider,(bool,double,double,double)>();double longest=0,close=99;int inside=0,looks=0,most=0;string bad="";var walls=new Dictionary<string,int>();string leap="";int hall=0,below=0,many=0,sits=0,stands=0,talks=0,waits=0;clock.Restart();
            const double dt=1/60.0;for(int k=0;k<Math.Max(900,t.Loop*3)*60;k++)
            {
                double time=k*dt;life.Step(dt,time);
                foreach(var p in life.People)
                {
                    if(p.Now==MetroLife.State.Gone){last.Remove(p);continue;}if(last.TryGetValue(p,out var q)&&q.Item1==p.Aboard){double step=Math.Sqrt((p.X-q.Item2)*(p.X-q.Item2)+(p.Z-q.Item3)*(p.Z-q.Item3));if(step>longest){longest=step;leap=F($"{p.Now} {p.At} {p.Level} {p.X:F1} {p.Z:F1} seat {p.Seat:F1}");}}
                    else if(last.ContainsKey(p)){int stop=p.Aboard?t.Stop(t.Stops[p.Stop]):p.Stop;Require(MetroLine.Open(t.Since(stop,time))>.7,F($"Through shut doors at {time:F1} s: {MetroLine.Open(t.Since(stop,time)):F2}"));}
                    last[p]=(p.Aboard,p.X,p.Z,0);if(k%30!=0)continue;
                    if(p.Aboard){Require(Math.Abs(p.X)<MetroLine.Car*.5-.3&&p.Z<MetroLine.Half-.1&&p.Z>-MetroLine.Half-.4,F($"In the car: {p.X:F2} {p.Z:F2} {p.Now}"));continue;}
                    // Nobody walks through walls, benches or pillars.
                    if(p.Level==0&&!p.OnStairs)hall++;else below++;if(p.Now==MetroLife.State.Wait||p.Now==MetroLife.State.Queue){waits++;if(p.Seat>.9)sits++;else if(p.Speed<.05)stands++;if(p.Chats)talks++;}
                    // Whoever sits, or stands in a closet, is where the furniture is.
                    if(p.Seat>0)continue;looks++;var house=houses[p.Stop];float up=life.Height(p,p.X,p.Z);var at=t.Stops[p.Stop].At((float)p.X,(float)p.Z,t.Stops[p.Stop].LevelY(1)+up);if(p.Z<.2)
                    {
                        // On the way from the street and back they keep to the stairs and the passages.
                        var way=SpatialCityEntrances.Of(t.Stops[p.Stop]);bool on=way.Holds(at.x,at.z,.05f)||p.Z>-.1&&p.X>SpatialCityEntrances.OpenFrom-.1&&p.X<SpatialCityEntrances.OpenTo+.1;foreach(var e in way.Exits){e.Local(at.x,at.z,out float side,out float ahead);on|=Math.Abs(side)<SpatialCityEntrances.Half&&ahead<SpatialCityEntrances.End+.1f;}
                        if(!on){inside++;string where=F($"passage {p.Now} {Math.Round(p.X)} {Math.Round(p.Z)}");walls[where]=walls.TryGetValue(where,out int m)?m+1:1;}continue;
                    }foreach(var b in Solid(house,at)){inside++;string where=F($"{p.Now} {p.Level} {Math.Round(p.X)} {Math.Round(p.Z)}");walls[where]=walls.TryGetValue(where,out int n)?n+1:1;break;}
                }
                if(k%30==0){int riding=0;foreach(var p in life.People)if(p.Aboard&&p.Goal>=0)riding++;most=Math.Max(most,riding);for(int i=0;i<life.People.Count;i++)for(int j=0;j<i;j++){var a=life.People[i];var c=life.People[j];if(a.Seat>.9&&c.Seat>.9&&a.Aboard&&c.Aboard&&a.Train==c.Train&&a.Car==c.Car)close=Math.Min(close,Math.Sqrt((a.X-c.X)*(a.X-c.X)+(a.Z-c.Z)*(a.Z-c.Z)));}}
            }
            many=Math.Max(1,(int)(Math.Max(900,t.Loop*3)*2));string does="";foreach(MetroLife.Does d in Enum.GetValues(typeof(MetroLife.Does)))if(life.Done.TryGetValue(d,out int often))does+=F($" {d} {often},");string life_=F($"in a station {hall/(double)many/t.Stops.Length:F1} in the hall and {below/(double)many/t.Stops.Length:F1} below at a time; of those who wait {100.0*sits/Math.Max(1,waits):F0} % sit, {100.0*stands/Math.Max(1,waits):F0} % stand, {100.0*talks/Math.Max(1,waits):F0} % talk;{does} {life.Lines} ways not found; ready in {ready:F0} ms, a second takes {clock.Elapsed.TotalMilliseconds/(many*.5):F2} ms");int fewest=99,movers=0;foreach(var p in life.People)if(p.Goal>=0){movers++;fewest=Math.Min(fewest,p.Trips);}foreach(var w in walls)bad+=" ["+w.Key+"] "+w.Value;
            string log=F($"{movers} people, {life.Boarded} got on, {life.Left} off, {life.Missed} too late, at least {fewest} trips each, up to {most} riding, longest step {longest*100:F1} cm ({leap}), {inside} of {looks} looks in something solid{bad} | {life_}");Debug.Log(F($"METRO PEOPLE {SpatialCity.Current}: {log}"));
            // All that a station is for, and the train is waited for on the benches as well as on their feet, by some with a friend.
            for(var d=MetroLife.Does.Ticket;d<=MetroLife.Does.Stands;d++)Require(life.Done.TryGetValue(d,out int how)&&how>=10,F($"{d} is done: ")+log);Require(sits>waits*.06&&stands>waits*.12&&talks>waits*.06,"They sit, stand and talk while they wait: "+log);Require(life.Lines<12,"They find their ways: "+log);
            // What they do in between takes its time.
            Require(fewest>=1&&life.Boarded>movers*1.3,"All of them travel: "+log);Require(longest<.06,"Nobody jumps: "+log);Require(inside<looks*.004,"Nobody walks through things: "+log);Require(close>.35,F($"One to a seat: {close:F2} m"));
        }
        // Where the player stands there is something to see: the hall stays lively for as long as they are in it.
        private static void Lively()
        {
            var t=MetroTrack.Current;var life=new MetroLife(t,0,7,null,0){PlayerIn=true,PlayerStop=0,PlayerLevel=0,PlayerX=13,PlayerZ=5};string log="";double all=0;int least=99,most=0,n=0;const double dt=1/30.0;var busy=new Dictionary<MetroLife.Does,double>();double shut=0;
            for(int k=0;k<600*30;k++)
            {
                life.Step(dt,k*dt);if(k%30!=0)continue;int hall=0,at=0;foreach(var p in life.People)if(!p.Aboard&&p.Now!=MetroLife.State.Gone&&p.Stop==0&&p.Level==0&&!p.OnStairs&&p.Z>0){hall++;if(p.At!=MetroLife.Does.Nothing){at++;busy[p.At]=busy.TryGetValue(p.At,out double b)?b+1:1;}}
                for(int c=0;c<6;c++)if(life.Closed(0,c))shut++;n++;all+=hall;least=Math.Min(least,hall);most=Math.Max(most,hall);if(k%1800==0)log+=" "+hall+"/"+at;
            }
            string does="";does=F($"doors shut {shut/n:F2},");foreach(var b in busy)does+=F($" {b.Key} {b.Value/n:F1}");log=F($"{all/n:F1} in the hall, {least} to {most};{log};{does}");Debug.Log(F($"METRO HALL {SpatialCity.Current}: {log}"));Require(all/n>=14&&least>=5&&most<=40&&shut/n>.4,"The hall of the player is lively: "+log);
        }
        // The cars themselves: no two faces in one plane, which would flicker; shade where it belongs; a seat for every place.
        public static void Train()
        {
            string bad="",log="";int faces=0;
            for(int car=0;car<MetroLine.Cars;car++)
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();var t=new MetroTrain(car);var shape=t.Build();var whole=new MapBuilder();whole.Append(shape);whole.Append(MetroTrain.Boards(car,0));for(int leaf=0;leaf<2;leaf++)whole.Append(new MetroTrain(car,leaf).Build());
                var m=whole.ToMesh();faces+=m.High.Length/3;string same=Flickers(m,out int n);if(n>0)bad+=F($"\nCar {car}: {n} faces in one plane:{same}");log+=F($" car {car}: {m.High.Length/3} triangles in {clock.ElapsedMilliseconds} ms;");
                foreach(var u in m.Uv)Require(!float.IsNaN(u.z)&&u.z>=0&&u.z<2.5f,"Light of "+u.z);
                float floor=t.LightAt(new Vector3(0,0,0),Vector3.up),under=t.LightAt(new Vector3(0,0,-1.2f),Vector3.up),wall=t.LightAt(new Vector3(-1.2f,1.4f,-MetroLine.Inside),Vector3.forward),seat=t.LightAt(new Vector3(0,.44f,-1.2f),Vector3.up),top=t.LightAt(new Vector3(0,MetroLine.High-.035f,0),Vector3.down);
                Require(under<floor*.5f&&seat>under*1.6f&&floor<.9f&&wall<.95f&&top<floor,F($"Light: floor {floor:F2}, under a seat {under:F2}, on it {seat:F2}, wall {wall:F2}, ceiling {top:F2}"));if(car==1)log+=F($" light floor {floor:F2}, under a seat {under:F2}, on it {seat:F2}, wall {wall:F2}, ceiling {top:F2};");
            }
            foreach(bool below in new[]{true,false}){var s=MetroTrack.Current.Stops[0];foreach(var h in s.Halls){if(h.Level==1!=below)continue;var room=h.Fill();var m=new MapBuilder();m.Append(room.Mesh);m.Append(room.Boards);string same=Flickers(m.ToMesh(),out int n);log+=F($" {h.Fit}: {n} in one plane;");if(n>0)bad+=F($"\n{h.Fit}: {n} faces in one plane:{same}");}}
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
            var t=MetroTrack.Current;var far=new FootWorld.Hull{At=new Game.Traffic.TrafficVector(9000,9000),HalfLength=2,HalfWidth=1};var car=new Indoor(t,0,0);var r=car.Rooms[0];var from=r.At(r.W*.5f,r.D*.5f);var p=new FootPlayer(new Game.Traffic.TrafficVector(from.x,from.z),Math.Atan2(r.Right.z,r.Right.x));int now=0,passed=0;double y=r.Corner.y;
            foreach(int way in new[]{1,-1,1})
            {
                for(int i=0;i<120*45;i++)
                {
                    var world=new FootWorld((a,b)=>{double f=car.Floor(a,y,b);Require(!double.IsNaN(f),F($"No floor at {a} {b} in car {now}"));return f;}){House=car,Below=true};world.Gather(p.Position,far);p.Step(new Game.Traffic.TrafficVector(r.Right.x,r.Right.z)*way,false,world);
                    r.Local(p.Position.X,p.Position.Z,out float a,out float b);Require(b>.1f&&b<r.D-.1f,F($"Through the wall of car {now}: {a:F2} {b:F2}"));int next=MetroLine.Next(now,a);if(next!=now){now=next;passed++;car=new Indoor(t,0,now);r=car.Rooms[0];}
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
            Debug.Log(F($"VECTOR LAB METRO WALK PASS | {passed} times from car to car, {least*100:F0} cm between two cars at the least, {-out_*100:F0} cm to the tunnel"));Require(least>.03,F($"Two cars touch: {least:F2}"));Require(out_<-.02,F($"A car runs into the tunnel: {out_:F2}"));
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
            var was=SpatialCity.Current;try{foreach(var plan in new[]{SpatialCity.Plan.Town,SpatialCity.Plan.Seoul}){SpatialCity.Use(plan);var t=MetroTrack.Current;double room=t.Round-MetroLine.Called(t.Round);Require(called<room+2.5,F($"{plan}: a train is announced for {called:F1} s, {room:F1} s before it stands"));foreach(double run in t.Run)Require(run>MetroLine.Told+2,F($"Only {run:F0} s to the next stop"));}}finally{SpatialCity.Use(was);}
            log+=F($" | a train is announced in {called:F1} s, a stop in {told:F1} s, in {MetroLine.Tongues.Length} languages");
        }
        // For listening and for pictures of them, when a folder is named.
        private static void Keep(string name,float[] data,int channels,int rate){string folder=Environment.GetEnvironmentVariable("VECTOR_LAB_SOUNDS");if(!string.IsNullOrEmpty(folder))System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+".wav"),WaveFile.Encode(data,data.Length,channels,rate));}
        private static readonly List<StaticBoxContact> found=new List<StaticBoxContact>();
        private static List<StaticBoxContact> Solid(Indoor house,Vector3 at)
        {found.Clear();var near=new List<StaticBoxContact>();house.Solids(at.x,at.z,.1f,at.y,near);foreach(var b in near)if(FootWorld.Touch(b,new Game.Traffic.TrafficVector(at.x,at.z),.08,out _,out _))found.Add(b);return found;}
        private static void Track()
        {
            var t=MetroTrack.Current;Require(t!=null,"A ring in "+SpatialCity.Current);int n=(int)(t.Length*2);var p=new Vector3[n];for(int i=0;i<n;i++)p[i]=t.At(i*t.Length/n);double steep=0,bend=0,low=0,near=99;string log="";
            for(int i=0;i<n;i++)
            {
                var a=p[i];var b=p[(i+1)%n];var c=p[(i+6)%n];var d=p[(i+7)%n];var u=b-a;var v=d-c;Require(u.magnitude<.75f&&u.magnitude>.3f,F($"The track is broken at {a}: {u.magnitude:F2}"));steep=Math.Max(steep,Math.Abs(u.y)/u.magnitude);low=Math.Min(low,a.y);
                bend=Math.Max(bend,Math.Acos(Math.Min(1,(u.x*v.x+u.z*v.z)/Math.Sqrt((u.x*u.x+u.z*u.z)*(v.x*v.x+v.z*v.z))))/3);
                // Where it meets itself one tunnel passes below the other.
                for(int k=i+60;k<n&&k<i+n-60;k+=2){double dx=a.x-p[k].x,dz=a.z-p[k].z,flat=Math.Sqrt(dx*dx+dz*dz);if(flat<4.8){double gap=Math.Abs(a.y-p[k].y);if(gap<near){near=gap;log=F($" ({a} under {p[k]})");}}}
            }
            for(int i=0;i<t.Stops.Length;i++)log+=F($" | {MetroLine.Name(i,false)} {t.Stops[i].Middle.x:F0} {t.Stops[i].Middle.z:F0} {(t.Mark[(i+1)%t.Stops.Length]-t.Mark[i]+t.Length)%t.Length:F0} m in {t.Run[i]:F0} s");
            // No tunnel runs through a station that is not its own.
            foreach(var s in t.Stops)for(int i=0;i<n;i++){var c0=s.At(0,0);var c1=s.At(s.PlatformWide,s.HallDeep);if(p[i].x<Math.Min(c0.x,c1.x)-2.5f||p[i].x>Math.Max(c0.x,c1.x)+2.5f||p[i].z<Math.Min(c0.z,c1.z)-2.5f||p[i].z>Math.Max(c0.z,c1.z)+2.5f)continue;double along=Math.Abs(Math.IEEERemainder(i*t.Length/n-t.Mark[t.Stop(s)],t.Length));if(along<MetroTrack.Straight)continue;float floor=s.At(0,0,s.LevelY(1)).y;Require(p[i].y<floor-5.6f,F($"The track cuts through {MetroLine.Name(t.Stop(s),false)} at {p[i]}, {along:F0} m along"));}
            Debug.Log(F($"METRO {SpatialCity.Current}: {t.Length:F0} m, {t.Trains} trains every {t.Round:F1} s, {steep*100:F1} % steep, bends of {1/bend:F0} m, {-low:F1} m deep, {near:F1} m over itself{log}"));
            Require(steep<.085&&1/bend>40,"Trains can go there");Require(near>5.6,F($"Two tunnels in one place: {near:F1} m{log}"));
        }
    }
}
