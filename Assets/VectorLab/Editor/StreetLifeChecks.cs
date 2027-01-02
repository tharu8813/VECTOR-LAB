using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Game.Traffic;

namespace VectorLab
{
    // Drivers and people on foot watch each other at crossings. All seeds are fixed. The numbers
    // compare the game with itself: nothing here is measured on real streets.
    public static class StreetLifeChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Street life: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static readonly TrafficVector Nowhere=new TrafficVector(4000,4000);
        private static StreamWriter Csv(string name,string header)
        {Directory.CreateDirectory("Logs/ResearchHarness");var w=new StreamWriter("Logs/ResearchHarness/"+name+".csv");w.WriteLine(header);return w;}
        private static CityLife Empty(int seed){var life=new CityLife(0,0,seed,false);life.Player.Position=Nowhere;life.Player.Speed=0;return life;}

        // A crossing without signals over the road with parked cars in the west, and the lane that leads to it going +x.
        // The arm lies on the side from which the cars come.
        private static SpatialCity.Crossing Place(CityLife life,out Crosswalk at,out RoadLane lane)
        {
            var c=SpatialCity.CrossingAt(2,2);at=life.CrosswalkAt(c,2);lane=null;Require(at!=null&&!at.Signalled,"The crossing is there");
            foreach(var l in life.World.Network.Lanes)
                if(!l.IsConnector&&l.EndDirection.X>.9&&(l.End-new TrafficVector(c.X-c.Stop,c.Z)).Length<4)lane=l;
            Require(lane!=null,"A lane leads to it");return c;
        }
        // Straight on over the junction.
        private static int Beyond(CityLife life,RoadLane lane)
        {foreach(int k in lane.Successors)if(life.World.Network.Lanes[k].Turn==TurnKind.Straight)return life.World.Network.Lanes[k].Successors[0];throw new InvalidOperationException("Street life: no way on");}

        private struct Run{public double Seen,Slowed,Closest,Waited,Speed,Done,Slowest;public bool Hit,Knew;public List<TrafficVector> Way;}
        // One car comes along, somebody steps up from the near kerb. With a truck in the last bay or without.
        private static Run Cross(int seed,bool truck,bool walker,bool log=false)
        {
            var dice=new TrafficRandom(seed);var life=Empty(seed);var c=Place(life,out var at,out var lane);
            double start=lane.Length-dice.Range(45,62),speed=dice.Range(8.5,11);var who=DriverPersonality.Random(dice);
            if(truck)life.Leave(CityLife.Kind.Van,new TrafficVector(lane.End.X-4-3,c.Z-(c.HalfZ-1.15)),0);
            var car=life.SendCar(lane.Id,start,speed,who,Beyond(life,lane));
            // From the kerb on the side of the car, at a moment that would bring them together.
            CityLife.Person p=null;double send=dice.Range(0,3.5);var r=new Run{Seen=-1,Slowed=-1,Closest=99,Speed=-1,Done=-1,Slowest=99,Way=new List<TrafficVector>()};double began=-1;double top=0;
            bool near=at.A.Z<at.B.Z;
            for(int i=0;i<40*40;i++)
            {
                double t=life.World.Time;if(walker&&p==null&&t>=send)p=life.Send(c,2,near,1.5);
                life.Step();r.Way.Add(car.Body.Position);top=Math.Max(top,car.Body.Speed);
                double left=at.A.X-car.Body.Position.X-car.Body.Length*.5-at.HalfWidth;
                if(r.Slowed<0&&car.Body.Speed<top-1&&left>0)r.Slowed=t;if(left>0)r.Slowest=Math.Min(r.Slowest,car.Body.Speed);
                if(r.Speed<0&&left<=0)r.Speed=car.Body.Speed;
                if(p==null)continue;
                if(p.Slot>=0)
                {
                    foreach(var v in life.World.Vehicles)
                    {
                        if(!v.Walker||(v.Position-p.Position).Length>.3)continue;var s=car.Body.Driver.Sight.Of(v);
                        bool clear=life.Sight.Clear(car.Body.Driver.Sight.Eye,car.Body.Eye,p.Position,DriverSight.PersonHeight,car.Body,null);
                        if(s!=null&&s.Noticed&&r.Seen<0){r.Seen=t;if(!clear&&!s.Visible)r.Knew=true;}
                    }
                }
                if(p.Doing==CityLife.Doing.Wait&&began<0)began=t;
                var d=p.Position-car.Body.Position;var f=car.Body.Forward;double along=Math.Max(0,Math.Abs(TrafficVector.Dot(d,f))-car.Body.Length*.5),side=Math.Max(0,Math.Abs(TrafficVector.Cross(f,d))-car.Body.Width*.5);
                r.Closest=Math.Min(r.Closest,Math.Sqrt(along*along+side*side));if(along<=0&&side<=0)r.Hit=true;
                if(p.Doing==CityLife.Doing.Cross&&r.Waited==0&&began>=0&&p.On!=null&&p.Path.Count==1)r.Waited=t-began;
                if(r.Done<0&&p.On==null&&began>=0)r.Done=t;
            }
            if(log)for(long i=life.Record.Oldest;i<life.Record.Total;i++)Debug.Log("  "+StreetRecord.Line(life.Record[i]));
            return r;
        }
        private static double Middle(List<double> a){a.Sort();return a.Count==0?double.NaN:a[a.Count/2];}
        // The row "hidden crossing": first sight, start of braking, smallest gap and time waited.
        public static void Hidden()
        {
            const int runs=40;var behind=new Run[runs+1];var all=new List<double>[2,5];for(int k=0;k<2;k++)for(int q=0;q<5;q++)all[k,q]=new List<double>();int hits=0,stuck=0;double longest=0,least=99;string where="";
            using(var csv=Csv("street-hidden","seed,truck,first_sight_s,braking_from_s,smallest_gap_m,waited_s,speed_at_crossing_mps,across_at_s"))
                for(int seed=1;seed<=runs;seed++)for(int k=0;k<2;k++)
                {
                    var r=Cross(seed,k==1,true);if(k==1)behind[seed]=r;csv.WriteLine(F($"{seed},{k},{r.Seen:F3},{r.Slowed:F3},{r.Closest:F3},{r.Waited:F3},{r.Speed:F3},{r.Done:F3}"));
                    if(r.Hit){hits++;where+=" "+seed+"/"+k;}if(r.Done<0){stuck++;where+=" stuck "+seed+"/"+k;}Require(!r.Knew,"Noticed only what is in view, seed "+seed);
                    if(r.Seen>=0)all[k,0].Add(r.Seen);if(r.Slowed>=0)all[k,1].Add(r.Slowed);all[k,2].Add(r.Closest);all[k,3].Add(r.Waited);if(r.Speed>=0)all[k,4].Add(r.Speed);longest=Math.Max(longest,r.Waited);least=Math.Min(least,r.Closest);
                }
            // Nobody there: the car still slows for the truck, and not for a kerb in plain view.
            var open=new List<double>();var hidden=new List<double>();
            // As long as somebody is hidden the car drives exactly as if nobody were there.
            int compared=0;
            for(int seed=1;seed<=runs;seed++)
            {
                var with=behind[seed];var without=Cross(seed,true,false);hidden.Add(without.Slowest);open.Add(Cross(seed,false,false).Slowest);double until=with.Seen<0?0:with.Seen;
                for(int i=0;i<(int)(until/CityLife.Dt)-1&&i<with.Way.Count;i++){Require((with.Way[i]-without.Way[i]).Length==0,F($"Seed {seed} reacts at {i*CityLife.Dt:F2} s to somebody first seen at {until:F2} s"));compared++;}
            }
            string all_=F($"{runs} starts each. Clear / behind a truck: first sight {Middle(all[0,0]):F1} / {Middle(all[1,0]):F1} s, braking from {Middle(all[0,1]):F1} / {Middle(all[1,1]):F1} s, smallest gap {Middle(all[0,2]):F1} / {Middle(all[1,2]):F1} m (least {least:F1}), waited {Middle(all[0,3]):F1} / {Middle(all[1,3]):F1} s (longest {longest:F1}); slowest with nobody there {Middle(open)*3.6:F0} / {Middle(hidden)*3.6:F0} km/h; {hits} hit, {stuck} stuck{where}; {compared} equal steps before the first sight");
            Require(hits==0&&stuck==0&&longest<25,"Nobody is hit and nobody waits for ever: "+all_);
            Require(Middle(all[1,0])>Middle(all[0,0])+.3,"The truck hides people: "+all_);
            Require(Middle(hidden)<Middle(open)-1.5&&Middle(hidden)<7,"Slower where the kerb cannot be seen: "+all_);
            Debug.Log("VECTOR LAB STREET HIDDEN PASS | "+all_);
        }

        private struct Meet{public double Started,Passed,Entered,Gap;public bool Hit;public StreetChoice Choice;public double Left,Right;}
        // The player drives up to the crossing: stops for them, or keeps going, or stops and sounds the horn.
        private static Meet Player(int seed,int way)
        {
            var dice=new TrafficRandom(seed);var life=Empty(seed);var c=Place(life,out var at,out var lane);double z=lane.End.Z,x=at.A.X-at.HalfWidth-2.4-dice.Range(38,48),v=dice.Range(8,11),line=at.A.X-at.HalfWidth-2.4-1.5;
            var p=life.Send(c,2,at.A.Z<at.B.Z,1);p.Position=p.Before;var r=new Meet{Started=-1,Passed=-1,Entered=-1,Gap=99};
            for(int i=0;i<40*22;i++)
            {
                double a=0;if(way!=1){double d=line-x;a=v*v/(2*Math.Max(.05,d))>2.2||v<.6?-Math.Min(6,v*v/(2*Math.Max(.05,d))):0;if(d<.2)a=-6;}
                double next=Math.Max(0,v+a*CityLife.Dt);x+=(v+next)*.5*CityLife.Dt;life.Player.Acceleration=(next-v)/CityLife.Dt;v=next;
                life.Player.Position=new TrafficVector(x,z);life.Player.Heading=0;life.Player.Speed=v;if(way==2&&(i==60||i==120))life.Honk();
                bool waiting=p.Doing==CityLife.Doing.Wait;life.Step();r.Left=Math.Max(r.Left,p.Gaze);r.Right=Math.Min(r.Right,p.Gaze);double t=life.World.Time;
                if(r.Passed<0&&x>p.Position.X+2.4)r.Passed=t;if(r.Entered<0&&Math.Abs(p.Position.Z-z)<1.3)r.Entered=t;
                if(r.Started<0&&waiting&&p.Path.Count==1){r.Started=t;for(long k=life.Record.Oldest;k<life.Record.Total;k++)if(!life.Record[k].Driver&&life.Record[k].Choice>=StreetChoice.StartInGap&&life.Record[k].Choice<=StreetChoice.StartNothingComes)r.Choice=life.Record[k].Choice;}
                var off=p.Position-life.Player.Position;r.Gap=Math.Min(r.Gap,Math.Max(Math.Abs(off.X)-2.4,Math.Abs(off.Z)-.95));if(p.Doing==CityLife.Doing.Down)r.Hit=true;
            }
            return r;
        }
        public static void PlayerYields()
        {
            const int runs=30;int hits=0,yielded=0,after=0,before=0,same=0,both=0;var start=new List<double>();var past=new List<double>();double gap=99;string log="";
            using(var csv=Csv("street-player","seed,player,person_starts_s,player_past_s,smallest_gap_m,choice"))
                for(int seed=1;seed<=runs;seed++)
                {
                    var stops=Player(seed,0);var goes=Player(seed,1);var horn=Player(seed,2);int n=0;
                    foreach(var r in new[]{stops,goes,horn}){csv.WriteLine(F($"{seed},{(n==0?"stops":n==1?"goes on":"stops and sounds the horn")},{r.Started:F3},{r.Passed:F3},{r.Gap:F3},{r.Choice}"));n++;if(r.Hit){hits++;log+=" hit "+seed+"/"+n;}gap=Math.Min(gap,r.Gap);if(r.Left>.8&&r.Right<-.6)both++;}
                    if(stops.Started>=0){start.Add(stops.Started);if(stops.Choice==StreetChoice.StartCarYields)yielded++;}else log+=" never "+seed;
                    if(goes.Entered>goes.Passed)after++;else if(goes.Entered>=0)before++;
                    past.Add(goes.Entered-goes.Passed);if(Math.Abs(horn.Started-stops.Started)<1e-9)same++;
                }
            string all=F($"{runs} starts: the player stops and they go at {Middle(start):F1} s, {yielded} times because the car yields; the player goes on and {after} let the car pass and enter its lane {Middle(past):F1} s after it, {before} went before it; smallest gap {gap:F1} m, {hits} hit; the horn changed nothing in {same}; {both} of {runs*3} looked both ways{log}");
            Require(hits==0&&start.Count==runs&&gap>.5,"Everybody gets across unharmed: "+all);
            Require(yielded>=runs*2/3&&after>=runs*2/3,"They tell a car that stops from one that does not: "+all);
            Require(same==runs&&both>=runs*3*.95,"The horn is no order, and they look left and right: "+all);
            Debug.Log("VECTOR LAB STREET PLAYER PASS | "+all);
        }

        // Somebody stands at the kerb and never goes: the car waits, then drives on. And two cars and two people sort themselves out.
        public static void Standoff()
        {
            int stopped=0,went=0,past=0;var wait=new List<double>();double longest=0;const int runs=30;
            for(int seed=1;seed<=runs;seed++)
            {
                var life=Empty(seed);var dice=new TrafficRandom(seed);Place(life,out var at,out var lane);var car=life.SendCar(lane.Id,lane.Length-55,9,DriverPersonality.Random(dice),Beyond(life,lane));
                double stood=0;bool gone=false;var kerb=at.A.Z<at.B.Z?at.A:at.B;
                for(int i=0;i<40*40&&!gone;i++){life.OnFoot(kerb,default);life.Step();if(car.Body.Speed<.3)stood+=CityLife.Dt;gone=car.Body.Position.X>at.A.X+6;}
                if(stood>.5){stopped++;wait.Add(stood);longest=Math.Max(longest,stood);if(gone)went++;}else if(gone)past++;
            }
            int crossed=0,through=0,hits=0;double slowest=0;
            for(int seed=1;seed<=runs;seed++)
            {
                var life=Empty(seed);var dice=new TrafficRandom(seed+50);var c=Place(life,out var at,out var lane);RoadLane back=null;
                foreach(var l in life.World.Network.Lanes)if(!l.IsConnector&&l.EndDirection.X<-.9&&(l.End-new TrafficVector(c.X+c.Stop,c.Z)).Length<4)back=l;
                var cars=new[]{life.SendCar(lane.Id,lane.Length-dice.Range(30,55),9,DriverPersonality.Random(dice),Beyond(life,lane)),life.SendCar(back.Id,back.Length-dice.Range(30,55),9,DriverPersonality.Random(dice),Beyond(life,back))};
                var people=new[]{life.Send(c,2,true,dice.Range(1,3)),life.Send(c,2,false,dice.Range(1,3))};var done=new bool[4];var been=new bool[2];double last=0;
                for(int i=0;i<40*50;i++)
                {
                    life.Step();foreach(var p in people)if(p.Doing==CityLife.Doing.Down)hits++;
                    for(int k=0;k<2;k++)been[k]|=people[k].Doing==CityLife.Doing.Cross;
                    for(int k=0;k<4;k++)if(!done[k]&&(k<2?(k==0?cars[0].Body.Position.X>at.A.X+6:cars[1].Body.Position.X<at.A.X-6):been[k-2]&&people[k-2].On!=at)){done[k]=true;last=life.World.Time;}
                }
                crossed+=(done[2]?1:0)+(done[3]?1:0);through+=(done[0]?1:0)+(done[1]?1:0);slowest=Math.Max(slowest,last);hits+=life.World.Collisions;
            }
            string all=F($"{stopped} of {runs} drivers stop for somebody who only stands there, {went} of them drive on after {Middle(wait):F1} s (longest {longest:F1}), {past} pass at once; two cars and two people: {through} of {runs*2} cars and {crossed} of {runs*2} people get through, the last after {slowest:F0} s, {hits} touched");
            Require(stopped>=runs/3&&went==stopped&&went+past==runs&&longest<12,"No one waits for ever: "+all);Require(through==runs*2&&crossed==runs*2&&hits==0&&slowest<45,"A standoff ends: "+all);
            Debug.Log("VECTOR LAB STREET STANDOFF PASS | "+all);
        }

        // The player on foot steps out from behind a truck, and at a crossing in plain view.
        public static void OnFoot()
        {
            int runs=30,hits=0,stops=0,blind=0;var gaps=new List<double>();string where="";
            for(int seed=1;seed<=runs;seed++)for(int k=0;k<2;k++)
            {
                var life=Empty(seed);var dice=new TrafficRandom(seed);var c=Place(life,out var at,out var lane);if(k==1)life.Leave(CityLife.Kind.Van,new TrafficVector(lane.End.X-7,c.Z-(c.HalfZ-1.15)),0);
                var car=life.SendCar(lane.Id,lane.Length-dice.Range(45,60),9,DriverPersonality.Random(dice),Beyond(life,lane));bool near=at.A.Z<at.B.Z;var kerb=near?at.A:at.B;var way=near?at.Way:at.Way*-1;
                double out_=0,close=99;bool stop=false;double go=dice.Range(10,20);
                for(int i=0;i<40*25;i++)
                {
                    // They walk out when the car is that far off, without looking.
                    if(out_>0||at.A.X-car.Body.Position.X<go+2)out_+=1.4*CityLife.Dt;var p=kerb+way*Math.Min(out_,at.Length);life.OnFoot(p,out_>0&&out_<at.Length?way*1.4:default);life.Step();
                    if(car.Body.Speed<.4)stop=true;var d=p-car.Body.Position;double gap=Math.Max(Math.Abs(d.X)-car.Body.Length*.5,Math.Abs(d.Z)-car.Body.Width*.5);close=Math.Min(close,gap);
                    if(at.A.X-car.Body.Position.X<-8&&out_>=at.Length)break;
                }
                if(close<.1){hits++;where+=F($" {seed}/{k} from {go:F0} m");}gaps.Add(close);if(stop)stops++;if(k==1&&!stop)blind++;
            }
            string all=F($"{runs*2} times the player walks out 10 to 20 m before a car: {stops} cars stop, smallest gap {Middle(gaps):F1} m in the middle, {hits} hit{where}");
            Require(hits==0&&stops>=runs*2*.6,"Drivers mind the player on foot: "+all);
            Debug.Log("VECTOR LAB STREET ON FOOT PASS | "+all);
        }

        // Hold a pedestrian at the kerb after the initial permission to go.
        private static void DelayedDeparture()
        {
            var life=Empty(42);
            foreach(var c in SpatialCity.Crossings)for(int arm=0;arm<4;arm++)
            {
                var at=life.CrosswalkAt(c,arm);if(at==null||!at.Signalled)continue;
                var p=life.Send(c,arm,true,1);
                bool released=false,blocked=false;
                for(int i=0;i<40*240;i++)
                {
                    if(released&&!blocked){p.Position=p.Before=at.A;p.Velocity=default;}
                    bool closed=life.WalkSignal(c,arm%2==0)!=CityLife.Walk.Go;
                    life.Step();
                    if(!released){released=p.Path.Count==1&&p.Doing==CityLife.Doing.Cross;continue;}
                    if(!blocked&&closed)
                    {
                        Require(p.Path.Count>=2&&p.Path[0].Gate,"Delayed walker must recheck the light");
                        blocked=true;
                    }
                    if(blocked&&TrafficVector.Dot(p.Position-at.A,at.Way)>at.Length*.75)return;
                }
                throw new InvalidOperationException("Delayed walker did not resume on the next green");
            }
            throw new InvalidOperationException("No signal for delayed departure check");
        }

        // The whole town for six minutes, somewhere in the middle of it.
        public static void People()
        {
            DelayedDeparture();
            var life=new CityLife(100,260,21);life.Player.Position=Nowhere;int together=0,starts=0,mute=0,apart=0;var state=new CityLife.Doing[life.People.Count];var left=new double[life.People.Count];var right=new double[life.People.Count];var on=new Crosswalk[life.People.Count];
            var tick=new Dictionary<int,int>();double fastest=0;int still=0;
            for(int i=0;i<40*360;i++)
            {
                life.Step();
                for(int k=0;k<life.People.Count;k++)
                {
                    var p=life.People[k];fastest=Math.Max(fastest,Math.Abs(p.Gaze-p.GazeBefore)/CityLife.Dt);Require(Math.Abs(p.Gaze)<1.4,"A neck turns only so far");
                    if(p.Doing==CityLife.Doing.Wait){left[k]=Math.Max(left[k],p.Gaze);right[k]=Math.Min(right[k],p.Gaze);on[k]=p.On??on[k];}
                    if(state[k]==CityLife.Doing.Wait&&p.Doing==CityLife.Doing.Cross&&p.Path.Count>0&&!p.Path[0].Gate)
                    {
                        starts++;int c=on[k].Id;if(tick.TryGetValue(c,out int at)){if(i==at)together++;if(i-at<=20)apart++;}tick[c]=i;
                        if(!on[k].Signalled&&(left[k]<.5||right[k]>-.4))mute++;left[k]=right[k]=0;
                    }
                    if(p.Doing==CityLife.Doing.Wait&&life.World.Time-p.Since>1e9)still++;state[k]=p.Doing;
                }
            }
            var n=life.Record.Count;string kinds="";for(int k=0;k<n.Length;k++)kinds+=(StreetChoice)k+" "+n[k]+", ";
            using(var csv=Csv("street-decisions",StreetRecord.Header))for(long i=life.Record.Oldest;i<life.Record.Total;i++)csv.WriteLine(StreetRecord.Line(life.Record[i]));
            string all=F($"{starts} starts from the kerb, {together} in the same step at one crossing, {apart} within half a second; {mute} crossed a road without signals and did not look both ways; {life.World.Collisions} touches ({life.World.FirstCollision}), {life.World.DeadlocksUnresolved} jams, {life.Fallen} fell, mean {life.World.MeanSpeed*3.6:F0} km/h; {kinds}head {fastest:F1} rad/s");
            Require(starts>300&&together==0&&mute==0,"Everybody makes up their own mind: "+all);Require(life.World.Collisions==0&&life.World.DeadlocksUnresolved==0&&life.Fallen==0,"Nobody is touched: "+all);
            foreach(var k in new[]{StreetChoice.SlowForHidden,StreetChoice.Yield,StreetChoice.PassFirst,StreetChoice.Look,StreetChoice.StepOut,StreetChoice.StartInGap,StreetChoice.StartCarYields,StreetChoice.StartNothingComes,StreetChoice.WaitForCar})Require(n[(int)k]>0,"Happens in town: "+k+" | "+all);
            // The same seed gives the same town.
            var a=new CityLife(60,120,5);var b=new CityLife(60,120,5);for(int i=0;i<2400;i++){a.Step();b.Step();}
            Require(a.Record.Total==b.Record.Total&&a.Record.Total>0,"The same decisions");for(int i=0;i<a.People.Count;i++)Require((a.People[i].Position-b.People[i].Position).Length==0,"The same people");
            // The head turns to the side they look at, and the chest hardly.
            var figures=TownPeople.Parse(File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var local=new TownPeople.Turn[TownPeople.Bones];double turned=0;
            foreach(var f in figures.People)
            {
                Vector3 Nose(double g,TownPeople.Bone bone){figures.Pose(f,0,0,0,0,local,out var hip);TownPeople.Reach(f,local,hip,bone,out var was);TownPeople.Glance(local,g);TownPeople.Reach(f,local,hip,bone,out var turn);return turn*(was.Back*Vector3.forward);}
                var l=Nose(1,TownPeople.Bone.Head);var r=Nose(-1,TownPeople.Bone.Head);var chest=Nose(1,TownPeople.Bone.Spine2);Require(l.x<-.7f&&r.x>.7f&&Math.Abs(l.y)<.3f&&chest.x>-.2f,F($"{f.Name} looks left {l} and right {r}"));turned+=Math.Atan2(-l.x,l.z)/figures.People.Length;
            }
            Debug.Log("VECTOR LAB STREET PEOPLE PASS | "+all+F($", asked 1.00 rad and turned {turned:F2}"));
        }

        // The player drives through the town past wrecks: nothing jumps where they or their mirrors could see it.
        private static bool AtCar(CityLife life,TrafficVector p){foreach(var c in life.Cars)if((c.Body.Position-p).Length<3)return true;return false;}
        public static void Unseen()
        {
            int moved=0,cars=0;double nearest=1e9;var shown=0;string where="";
            for(int seed=1;seed<=3;seed++)
            {
                var life=new CityLife(100,260,seed);var lane=life.World.Network.Lanes[0];foreach(var l in life.World.Network.Lanes)if(!l.IsConnector&&Math.Abs(l.Start.X)<12&&Math.Abs(l.StartDirection.Z)>.9&&l.Length>lane.Length)lane=l;
                double s=5;var dice=new TrafficRandom(seed);
                // Some cars left where they crashed, all along the way.
                for(int k=0;k<24;k++){var car=life.Cars[k*4];if(car.Owned)continue;life.Stand(k*4,car.Body.Position.X,car.Body.Position.Z,car.Body.Heading+.6);}
                for(int i=0;i<40*150;i++)
                {
                    s+=11*CityLife.Dt;if(s>=lane.Length){s-=lane.Length;lane=life.World.Network.Lanes[lane.Successors[dice.Index(lane.Successors.Count)]];}
                    life.Player.Position=lane.PointAt(s);life.Player.Heading=lane.DirectionAt(s).Angle;life.Player.Speed=0;
                    var before=new TrafficVector[life.Cars.Count];for(int k=0;k<before.Length;k++)before[k]=life.Cars[k].Body.Position;var feet=new TrafficVector[life.People.Count];for(int k=0;k<feet.Length;k++)feet[k]=life.People[k].Position;
                    // Drivers step out of their cars and into them.
                    var inside=new bool[feet.Length];for(int k=0;k<feet.Length;k++)inside[k]=life.People[k].Doing==CityLife.Doing.Aboard;
                    // Down in the metro nobody sees them go, nor come: they start at the foot of the stairs.
                    var below=new bool[feet.Length];for(int k=0;k<feet.Length;k++)below[k]=life.People[k].Act==CityLife.Act.Away;
                    life.Step();
                    for(int k=0;k<before.Length;k++)
                    {
                        if((life.Cars[k].Body.Position-before[k]).Length<2)continue;cars++;
                        foreach(var p in new[]{before[k],life.Cars[k].Body.Position}){nearest=Math.Min(nearest,(p-life.Player.Position).Length);if(!life.OutOfSight(p,0)){shown++;where+=F($" {p.X:F0}/{p.Z:F0}");}}
                    }
                    for(int k=0;k<feet.Length;k++)
                    {if((life.People[k].Position-feet[k]).Length<1)continue;moved++;if(below[k]&&life.People[k].Within&&life.People[k].Depth<-2)continue;bool door=inside[k]||life.People[k].Doing==CityLife.Doing.Aboard;foreach(var p in below[k]?new[]{life.People[k].Position}:new[]{feet[k],life.People[k].Position})if((p-life.Player.Position).Length<172&&!(door&&AtCar(life,p))){shown++;where+=F($" person {k} {life.People[k].Doing} {feet[k].X:F0}/{feet[k].Z:F0} to {life.People[k].Position.X:F0}/{life.People[k].Position.Z:F0}, {(p-life.Player.Position).Length:F0} m");}}
                }
            }
            string all=F($"{cars} cars and {moved} people were put elsewhere, {shown} of them in view{where}; the nearest car {nearest:F0} m away");
            Require(shown==0&&cars>3&&moved>50,"Nothing vanishes before their eyes: "+all);
            Debug.Log("VECTOR LAB STREET UNSEEN PASS | "+all);
        }
    }
}
