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
        public static void Run(){Track();Times();Life();SpatialCity.Use(SpatialCity.Plan.Seoul);try{Track();Times();Life();}finally{SpatialCity.Use(SpatialCity.Plan.Town);}}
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
                for(int stop=0;stop<3;stop++){double since=t.Since(stop,time),wait=MetroLine.Wait(since,t.Round);Require(wait>=0&&wait<t.Round&&MetroLine.Boards(t.Since(stop,time+wait)),F($"{wait:F1} s to wait at {time:F1} s"));}
            }
            Require(stood.Count==t.Trains*3,"Every train calls at every stop");
            // The cars stand where the doors of the platform are.
            foreach(var site in t.Stops)for(int c=1;c<3;c++){var car=t.Car(t.Mark[t.Stop(site)],c);var want=site.At(site.HallWide*.5f+(c-1.5f)*MetroLine.Car,site.HallDeep-MetroLine.Half-.2f,site.LevelY(1));Require((car.At-want).magnitude<.02f&&Vector3.Dot(car.Way,site.Right)>.9999f&&Vector3.Dot(car.Side,site.Into)>.9999f,F($"Car {c} at {MetroLine.Name(t.Stop(site),false)}: {car.At} for {want}"));}
            Debug.Log(F($"METRO TIMES {SpatialCity.Current}: up to {fast*3.6:F0} km/h, once round in {t.Loop:F0} s"));
        }
        // A quarter of an hour among the passengers.
        private static void Life()
        {
            var t=MetroTrack.Current;var life=new MetroLife(t,0);var houses=new Indoor[3];for(int i=0;i<3;i++){houses[i]=new Indoor(t.Stops[i]);houses[i].ShutDoors(false);}var last=new Dictionary<MetroLife.Rider,(bool,double,double,double)>();double longest=0,close=99;int inside=0,looks=0,most=0;string bad="";var walls=new Dictionary<string,int>();
            const double dt=1/60.0;for(int k=0;k<15*60*60;k++)
            {
                double time=k*dt;life.Step(dt,time);
                foreach(var p in life.People)
                {
                    if(p.Now==MetroLife.State.Gone){last.Remove(p);continue;}if(last.TryGetValue(p,out var q)&&q.Item1==p.Aboard){double step=Math.Sqrt((p.X-q.Item2)*(p.X-q.Item2)+(p.Z-q.Item3)*(p.Z-q.Item3));longest=Math.Max(longest,step);}
                    else if(last.ContainsKey(p)){int stop=p.Aboard?t.Stop(t.Stops[p.Stop]):p.Stop;Require(MetroLine.Open(t.Since(stop,time))>.7,F($"Through shut doors at {time:F1} s: {MetroLine.Open(t.Since(stop,time)):F2}"));}
                    last[p]=(p.Aboard,p.X,p.Z,0);if(k%30!=0)continue;
                    if(p.Aboard){Require(Math.Abs(p.X)<MetroLine.Car*.5-.3&&p.Z<MetroLine.Half-.1&&p.Z>-MetroLine.Half-.4,F($"In the car: {p.X:F2} {p.Z:F2} {p.Now}"));continue;}
                    // Nobody walks through walls, benches or pillars.
                    looks++;var house=houses[p.Stop];float up=life.Height(p,p.X,p.Z);var at=t.Stops[p.Stop].At((float)p.X,(float)p.Z,t.Stops[p.Stop].LevelY(1)+up);if(p.Z<.2)continue;foreach(var b in Solid(house,at)){inside++;string where=F($"{p.Now} {p.Level} {Math.Round(p.X)} {Math.Round(p.Z)}");walls[where]=walls.TryGetValue(where,out int n)?n+1:1;break;}
                }
                if(k%30==0){int riding=0;foreach(var p in life.People)if(p.Aboard&&p.Goal>=0)riding++;most=Math.Max(most,riding);for(int i=0;i<life.People.Count;i++)for(int j=0;j<i;j++){var a=life.People[i];var c=life.People[j];if(a.Seat>.9&&c.Seat>.9&&a.Aboard&&c.Aboard&&a.Train==c.Train&&a.Car==c.Car)close=Math.Min(close,Math.Sqrt((a.X-c.X)*(a.X-c.X)+(a.Z-c.Z)*(a.Z-c.Z)));}}
            }
            int fewest=99,movers=0;foreach(var p in life.People)if(p.Goal>=0){movers++;fewest=Math.Min(fewest,p.Trips);}foreach(var w in walls)bad+=" ["+w.Key+"] "+w.Value;
            string log=F($"{movers} people, {life.Boarded} got on, {life.Left} off, {life.Missed} too late, at least {fewest} trips each, up to {most} riding, longest step {longest*100:F1} cm, {inside} of {looks} looks in something solid{bad}");Debug.Log(F($"METRO PEOPLE {SpatialCity.Current}: {log}"));
            Require(fewest>=2&&life.Boarded>movers*3,"All of them travel: "+log);Require(longest<.06,"Nobody jumps: "+log);Require(inside<looks*.004,"Nobody walks through things: "+log);Require(close>.35,F($"One to a seat: {close:F2} m"));
        }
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
            for(int i=0;i<3;i++)log+=F($" | {MetroLine.Name(i,false)} {t.Stops[i].Middle.x:F0} {t.Stops[i].Middle.z:F0} {(t.Mark[(i+1)%3]-t.Mark[i]+t.Length)%t.Length:F0} m in {t.Run[i]:F0} s");
            // No tunnel runs through a station that is not its own.
            foreach(var s in t.Stops)for(int i=0;i<n;i++){if(p[i].x<s.X0-2.5f||p[i].x>s.X1+2.5f||p[i].z<s.Z0-2.5f||p[i].z>s.Z1+2.5f)continue;double along=Math.Abs(Math.IEEERemainder(i*t.Length/n-t.Mark[t.Stop(s)],t.Length));if(along<MetroTrack.Straight)continue;float floor=s.At(0,0,s.LevelY(1)).y;Require(p[i].y<floor-5.6f,F($"The track cuts through {MetroLine.Name(t.Stop(s),false)} at {p[i]}, {along:F0} m along"));}
            Debug.Log(F($"METRO {SpatialCity.Current}: {t.Length:F0} m, {t.Trains} trains every {t.Round:F1} s, {steep*100:F1} % steep, bends of {1/bend:F0} m, {-low:F1} m deep, {near:F1} m over itself{log}"));
            Require(steep<.085&&1/bend>40,"Trains can go there");Require(near>5.6,F($"Two tunnels in one place: {near:F1} m{log}"));
        }
    }
}
