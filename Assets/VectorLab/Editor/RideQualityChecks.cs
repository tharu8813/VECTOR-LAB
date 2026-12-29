#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Many rides in a called taxi and an hour of the buses, as a passenger would judge them: how long one waits, where one is let
    // out, how close to the kerb, how long it stands about, and how evenly the buses of a line come.
    public static class RideQualityChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Rides: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static readonly int Other=int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int o)?o:0;
        private static readonly bool Loud=Environment.GetEnvironmentVariable("VECTOR_LAB_LOUD")!=null;
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}
        private static TrafficVector Kerb(double x,double z){var p=new TrafficVector(x,z);for(int i=0;i<200&&SpatialCity.Curb(p.X,p.Z,out double ox,out double oz)>-1.6;i++)p-=new TrafficVector(ox,oz)*.3;return p;}
        // Metres of road between the side of the car and the nearest kerb, at the worse end of it.
        public static double Gap(TrafficVehicle b)
        {
            double best=1e9;foreach(int side in new[]{-1,1}){double worst=-1e9;foreach(double along in new[]{-.35,.35}){var p=b.Position+b.Forward*(b.Length*along)+b.Forward.Left*(side*b.Width*.5);worst=Math.Max(worst,SpatialCity.Curb(p.X,p.Z,out _,out _));}best=Math.Min(best,worst);}return best;
        }
        // Whether one has to cross a street on the straight way from the car to there.
        private static bool Across(TrafficVehicle b,TrafficVector to)
        {
            var side=b.Forward.Left;var a=b.Position+side*(b.Width*.5+1.6);var c=b.Position-side*(b.Width*.5+1.6);var from=SpatialCity.Curb(a.X,a.Z,out _,out _)<SpatialCity.Curb(c.X,c.Z,out _,out _)?a:c;var way=to-from;double far=way.Length;double road=0;for(double s=0;s<far;s+=.5){var p=from+way*(s/Math.Max(far,.1));if(SpatialCity.Curb(p.X,p.Z,out _,out _)>.2)road+=.5;}return road>3;
        }
        private static double Mean(List<double> l){double s=0;foreach(double v in l)s+=v;return s/Math.Max(1,l.Count);}
        private static double At(List<double> l,double q){if(l.Count==0)return 0;var c=new List<double>(l);c.Sort();return c[Math.Min(c.Count-1,(int)(q*c.Count))];}

        public static void Taxis()=>Taxis(41);
        public static void TaxisToo()=>Taxis(57);
        private static void Taxis(int seed)=>Seoul(()=>
        {
            var life=new CityLife(150,260,seed+Other){Hour=14};life.Player.Position=new TrafficVector(45,-20);var dice=new TrafficRandom(seed*7+Other);var w=life.World;var lanes=new List<RoadLane>();
            foreach(var l in w.Network.Lanes)if(!l.IsConnector&&!l.Loops&&l.Right<0&&l.Length>60&&l.PointAt(30).Length<900&&Math.Abs(SpatialCity.Height(l.PointAt(30).X,l.PointAt(30).Z,out _,out _))<1)lanes.Add(l);
            TrafficVector Somewhere(TrafficVector from,double least,double most){for(int k=0;k<4000;k++){var l=lanes[dice.Index(lanes.Count)];var p=l.PointAt(dice.Range(20,l.Length-20));var on=Kerb(p.X,p.Z);double d=(on-from).Length;if(d>=least&&d<=most&&SpatialCity.BlockAt(on.X,on.Z)!=null)return on;}return from;}
            var waits=new List<double>();var rides=new List<double>();var stands=new List<double>();var speeds=new List<double>();var far=new List<double>();var gaps=new List<double>();var walks=new List<double>();var up=new List<double>();int inRoad=0,across=0,none=0,lost=0,near=0,bus=0,done=0,calls=0;string worst="";double fastest=0;
            var me=Somewhere(new TrafficVector(0,-40),0,300);void Run(double seconds,Func<bool> until){for(int k=0;k<seconds/CityLife.Dt&&!until();k++){if(Now_)life.InBus(me);else life.OnFoot(me,default);life.Step();while(life.Notes.Count>0)life.Notes.Dequeue();}}
            Now_=false;Run(20,()=>false);
            for(int n=0;n<10;n++)
            {
                calls++;double t=w.Time;var cab=life.CallCab(me);if(cab==null){none++;me=Somewhere(me,100,500);Run(20,()=>false);continue;}
                Run(420,()=>cab.Now!=CityLife.Ride.Comes);if(cab.Now!=CityLife.Ride.Waits){lost++;if(Loud)Console.WriteLine(F($"never came to {me.X:F0}:{me.Z:F0}: {cab.Now} at {cab.Car.Body.Position.X:F0}:{cab.Car.Body.Position.Z:F0} {cab.Car.Body.Wait} loose {cab.Car.Loose} misses {cab.Misses}"));life.LeaveCab();me=Somewhere(me,100,500);continue;}
                waits.Add(w.Time-t);up.Add(Gap(cab.Car.Body));if(Gap(cab.Car.Body)>1.2)inRoad++;walks.Add((cab.Car.Body.Position-me).Length);
                // Every fourth is told to stop on the way, every fifth is skipped.
                var goal=Somewhere(me,250,900);Now_=true;me=cab.Car.Body.Position;life.BoardCab(goal);t=w.Time;double stood=0;var start=me;int kind=n%5==4?2:n%4==3?1:0;bool asked=false;double begun=w.Time;var was=cab.Car.Body.Position;double metres=0,told=0;string tale="",last="";double first=-1,leaves=-1;
                Run(700,()=>{me=cab.Car.Body.Position;metres+=(me-was).Length;was=me;if(leaves<0&&cab.Car.Body.Speed>3)leaves=w.Time-begun;if(first<0&&(me-goal).Length<90)first=w.Time-begun;fastest=Math.Max(fastest,cab.Car.Body.Speed);if(Loud&&(cab.Place+cab.Misses!=last||w.Time>told)){last=cab.Place+cab.Misses;told=w.Time+30;tale+=F($"\n    {w.Time-begun:F0} s at {me.X:F0}:{me.Z:F0} on {cab.Car.Body.Lane} for {cab.Place} misses {cab.Misses} turned {cab.Car.Body.Driver.Turned} to {cab.Car.Body.Driver.Destination} fixed {cab.Car.Body.Driver.FixedDestination} next {cab.Car.Body.NextConnector} {cab.Car.Body.Wait} {cab.Car.Body.Speed:F0}");}if(cab.Car.Body.Speed<.3&&w.Time>t+4)stood+=CityLife.Dt;if(!asked&&kind>0&&w.Time>begun+25){asked=true;if(kind==1){life.StopCab();goal=me;}else{life.HurryCab();metres=0;}}return cab.Now!=CityLife.Ride.Rides;});
                Now_=false;if(cab.Now!=CityLife.Ride.There){lost++;if(Loud)Console.WriteLine(F($"never arrived at {goal.X:F0}:{goal.Z:F0}: {cab.Now} at {me.X:F0}:{me.Z:F0} {cab.Car.Body.Wait}")+tale);life.LeaveCab();me=Kerb(me.X,me.Z);continue;}
                var b=cab.Car.Body;double gap=Gap(b);done++;gaps.Add(gap);if(Loud&&kind==0)Console.WriteLine(F($"PARTS leaves {leaves:F0} first near {first:F0} out {w.Time-begun:F0} misses {cab.Misses} turned {cab.Car.Body.Driver.Turned} metres {metres:F0} straight {(start-goal).Length:F0} stood {stood:F0}"));if(kind==0){rides.Add(w.Time-t);stands.Add(stood);speeds.Add(metres/(w.Time-t)*3.6);}if(kind!=1)far.Add((b.Position-goal).Length);if(gap>1.2){inRoad++;}if(kind!=1&&Across(b,goal))across++;foreach(var s in BusStops.All)if((s.Kerb-b.Position).Length<11)bus++;
                var l=w.Network.Lanes[b.Lane];if(l.Length-b.LaneDistance<12||b.LaneDistance<9)near++;if(Loud)Console.WriteLine(F($"{(kind==0?"ride":kind==1?"stop":"skip")} {w.Time-t:F0} s, stood {stood:F0}, gap {gap:F2}, {(b.Position-goal).Length:F0} m off, at {b.Position.X:F0}:{b.Position.Z:F0} for {goal.X:F0}:{goal.Z:F0}")+(w.Time-t>240?tale:""));if(gap>1.2)worst+=F($" {(kind==0?"ride":kind==1?"stop":"skip")} {gap:F1} m at {b.Position.X:F0}:{b.Position.Z:F0};");
                life.LeaveCab();me=Kerb(b.Position.X,b.Position.Z);Run(15,()=>false);
            }
            string all=F($"{done} of {calls} rides, {none} without a taxi, {lost} lost; wait {Mean(waits):F0} s (90 % {At(waits,.9):F0}), {Mean(walks):F0} m to the car; ride {Mean(rides):F0} s at {Mean(speeds):F1} km/h (fastest {fastest*3.6:F0}), stood {Mean(stands):F0} s; out {Mean(far):F0} m from the goal (90 % {At(far,.9):F0}), {across} across a street, gap to the kerb {Mean(gaps):F2} m (most {At(gaps,1):F2}), {inRoad} stops in the road, {near} at a crossing, {bus} at a bus stop; {w.Collisions} touches {w.FirstCollision}, {life.Fallen} people fell;{worst}");
            Console.WriteLine("SUM TAXI "+all);Require(done>=calls-2-none&&done>=7,"Too many never got there: "+all);Require(inRoad==0&&At(gaps,1)<1.2,"Let out in the road: "+all);Require(bus==0,"At a bus stop: "+all);Require(across<=3,"Let out on the wrong side: "+all);Require(w.Collisions==0&&life.Fallen==0,"Somebody is hit: "+all);
        });
        private static bool Now_;

        public static void Buses()=>Seoul(()=>
        {
            var life=new CityLife(150,700,23+Other){Hour=14};life.Player.Position=new TrafficVector(45,-20);var w=life.World;var gaps=new List<double>();var evens=new List<double>();var brakes=new List<double>();var stops=new List<double>();double cross=0,offLane=0,most=0,jerk=0;var stood=new Dictionary<CityLife.BusRun,bool>();var was=new Dictionary<CityLife.BusRun,(double V,double A)>();int hard=0;var time=new double[5];double path=0;var over=new Dictionary<CityLife.BusRun,double>();var swings=new List<double>();
            var length=new double[BusStops.Lines.Length];foreach(var line in BusStops.Lines)for(int i=0;i<line.Stops.Count;i++)length[line.Id]+=line.Between(i,(i+1)%line.Stops.Count);
            for(int k=0;k<1800/CityLife.Dt;k++)
            {
                life.Step();foreach(var run in life.BusRuns)
                {
                    var b=run.Car.Body;if(run.Car.Loose)continue;if(run.Standing)time[0]+=CityLife.Dt;else if(run.Pulls)time[1]+=CityLife.Dt;else if(b.Speed<.3&&b.Wait==WaitReason.Signal)time[2]+=CityLife.Dt;else if(b.Speed<.3)time[3]+=CityLife.Dt;else time[4]+=CityLife.Dt;path+=b.Speed*CityLife.Dt;stood.TryGetValue(run,out bool before);if(run.Standing&&!before){double worst=-9;foreach(double z in new[]{BusStops.Front,BusStops.Rear}){var p=CityLife.At(run.Car,b.Width*.5,z);worst=Math.Max(worst,SpatialCity.Curb(p.X,p.Z,out _,out _));}gaps.Add(worst);}stood[run]=run.Standing;
                    was.TryGetValue(run,out var o);double a=(b.Speed-o.V)/CityLife.Dt;if(k>20&&Math.Abs(a)<30){double s=o.A+(a-o.A)*.06;if(s<-2.6&&o.A>=-2.6){hard++;if(Loud){var q=b.WaitFor>=0?w.Vehicles[b.WaitFor]:null;Console.WriteLine(F($"BRAKE {w.Time:F0} {b.Speed:F1} m/s {b.Driver.Errand?.Now} danger {b.Driver.Emergency} changing {b.Driver.Changing} {b.Wait} walker {q?.Walker} lane {w.Network.Lanes[b.Lane].Length-b.LaneDistance:F0} left connector {w.Network.Lanes[b.Lane].IsConnector} factor {b.Driver.Personality.SpeedFactor:F2} from stop {(b.Position-run.Stop.Kerb).Length:F0} light {(b.NextConnector>=0?w.Arbiter.Color(b.NextConnector).ToString():"")}"));}}most=Math.Min(most,s);was[run]=(b.Speed,s);}else was[run]=(b.Speed,0);
                    if(b.Driver?.Errand!=null&&b.Speed>.2){double at=9;foreach(int v in new[]{-1,1}){var p=b.Position+b.Forward*(b.Length*.5)+b.Forward.Left*(v*b.Width*.5);at=Math.Min(at,SpatialCity.Curb(p.X,p.Z,out _,out _));}over.TryGetValue(run,out double deep);over[run]=Math.Max(deep,-at);}else if(over.TryGetValue(run,out double deep_)){swings.Add(deep_);if(Loud&&deep_>.2)Console.WriteLine(F($"SWING {deep_:F2} at {run.Stop.Kerb.X:F0}:{run.Stop.Kerb.Z:F0}"));over.Remove(run);}
                    if(b.Lane>=0){var l=w.Network.Lanes[b.Lane];if(l.IsConnector){if(b.Speed<.2)cross+=CityLife.Dt;l.Project(b.Position,out double off);offLane=Math.Max(offLane,Math.Abs(off));}}
                }
                if(k%400==0&&k*CityLife.Dt>300)foreach(var line in BusStops.Lines){var r=life.BusRuns.FindAll(x=>x.Line==line);if(r.Count!=2||r[0].Car.Loose||r[1].Car.Loose)continue;double d=Ahead(line,r[0],r[1])/length[line.Id];d-=Math.Floor(d);evens.Add(Math.Min(d,1-d)*2);}
            }
            int together=evens.FindAll(x=>x<.25).Count;string all=F($"{life.BusStopsMade} stops, {life.BusStopsMissed} missed, {life.BusStopsSkipped} nobody wanted; doors {Mean(gaps):F2} m from the kerb (90 % {At(gaps,.9):F2}, most {At(gaps,1):F2}); apart {Mean(evens)*100:F0} % of even, {100.0*together/Math.Max(1,evens.Count):F0} % of the time bunched; {hard} hard brakes, most {-most:F1} m/s2; {cross:F0} s on crossings, {offLane:F2} m off the line in turns; nose over the kerb by {At(swings,.9):F2} m (90 %), most {At(swings,1):F2}, {swings.FindAll(x=>x>.3).Count} of {swings.Count} more than .3; {life.BusRides} rides, {life.BusCaught} caught, {life.BusLost} lost; {w.Collisions} touches {w.FirstCollision}");
            Console.WriteLine("SUM BUS "+all);if(Loud)Console.WriteLine(F($"TIMES standing {time[0]/144:F1} % pulls {time[1]/144:F1} signal {time[2]/144:F1} waits {time[3]/144:F1} drives {time[4]/144:F1} metres {path/8:F0}"));if(Loud)foreach(var r in life.BusRuns)Console.WriteLine("LOST "+r.Lost);Require(life.BusStopsMade>40&&life.BusStopsMissed*12<=life.BusStopsMade,"Stops are missed: "+all);Require(At(swings,1)<.8,"Up on the pavement: "+all);Require(At(gaps,.95)<.45,"Too far from the kerb: "+all);Require(hard<=20,"Those who stand are thrown about: "+all);Require(together*2<evens.Count,"The buses of a line come together: "+all);Require(cross<20&&offLane<1,"In the way at the crossings: "+all);Require(w.Collisions==0,"Somebody is hit: "+all);
        });
        // Along the line from one bus to the other.
        private static double Ahead(BusStops.Line line,CityLife.BusRun a,CityLife.BusRun b)
        {double To(CityLife.BusRun r)=>(r.Car.Body.Position-r.Stop.Kerb).Length*(r.Standing?0:1);double d=0;for(int i=a.Next;i!=b.Next;i=(i+1)%line.Stops.Count)d+=line.Between(i,(i+1)%line.Stops.Count);return d+To(a)-To(b);}
    }
}
#endif
