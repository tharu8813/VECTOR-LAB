#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The tow trucks, the taxi and the driver who brings the car: whoever is called comes along the
    // streets, does what there is to do, and drives home. Nothing of it appears or vanishes on the way.
    public static class DispatchChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Dispatch: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        // Some scenes need somebody who happens to be about. A day without them says nothing about what is checked: the next one is taken, four at the most. What goes wrong once the scene is there still fails at once.
        private sealed class NotThatDay:Exception{public NotThatDay(string what):base("Dispatch: "+what){}}
        private static void Chance(bool ok,string what){if(!ok)throw new NotThatDay(what);}
        private static void Days(int first,Action<int> run)=>Seoul(()=>{string all="";for(int k=0;k<4;k++)try{run(first+k*7);return;}catch(NotThatDay e){all+=" | day "+(first+k*7)+" "+e.Message;}throw new InvalidOperationException("Dispatch: not on any of four days"+all);});
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}

        // A town with somebody on foot in it, and everything the crews report.
        private sealed class Day
        {
            public readonly CityLife Life;public readonly List<(double At,CityLife.Word Word)> Told=new List<(double,CityLife.Word)>();public TrafficVector Me;public bool Rides;public double Jump,Walk;public string Hit="",Jumped="",Strode="";
            public static readonly int Other=int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int o)?o:0;public static readonly bool Loud=Environment.GetEnvironmentVariable("VECTOR_LAB_LOUD")!=null;private readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();private readonly Dictionary<object,TrafficVector> was=new Dictionary<object,TrafficVector>();
            public Day(int seed,TrafficVector me,int people=260){Life=new CityLife(150,people,seed+Other){Hour=14};Life.Player.Position=new TrafficVector(45,-20);Me=me;if(Loud)foreach(var u in Life.Units)Console.WriteLine(F($"Truck at {u.Car.Body.Position.X:F0}:{u.Car.Body.Position.Z:F0}, lane {u.Car.Body.Lane}, {u.Away:F0} m from its house"));Require(Life.Units.Count==2&&Life.Units.TrueForAll(u=>u.Away<120),F($"{Life.Units.Count} vehicles on duty: ")+string.Join(", ",Life.Units.ConvertAll(u=>F($"truck {u.Car.Body.Position.X:F0}:{u.Car.Body.Position.Z:F0}, {u.Away:F0} m from its house"))));}
            public void Step()
            {
                if(Rides)Life.InBus(Me);else Life.OnFoot(Me,default);Life.Step();while(Life.Notes.Count>0){var n=Life.Notes.Dequeue();Told.Add((Life.World.Time,n.Word));if(Loud)Console.WriteLine(F($"{Life.World.Time:F0}s {n.Word}"));}if(Loud&&(int)(Life.World.Time/20)!=(int)((Life.World.Time-CityLife.Dt)/20))Console.WriteLine(F($"{watch.Elapsed.TotalSeconds:F0} s real, ")+Story);
                if(Life.World.Collisions>0&&Hit==""){foreach(var c in Life.Cars)if(Life.World.FirstCollision.Contains(F($"cars {c.Body.Id}/"))||Life.World.FirstCollision.Contains(F($"/{c.Body.Id} ")))Hit+=F($" [{c.Kind} {c.Body.Id} parked {c.Parked} loose {c.Loose} own {c==Life.Own} owned {c.Owned} home {c.Home.X:F1}:{c.Home.Z:F1}]");}if(Life.World.Collisions>0&&!Hit.Contains("body"))foreach(var p in Life.People)foreach(var o in Life.World.Vehicles)if(o.Walker&&(o.Position-p.Position).Length<.01&&Life.World.FirstCollision.Contains(F($"cars {o.Id}/")))Hit+=F($" body {p.Doing} {p.Act} crew {p.Crew?.Number} own {o.Own?.Id} sent {p.Sent} hired {p.Hired} watches {p.Watches!=null} within {p.Within} at {p.Position.X:F1}:{p.Position.Z:F1};");if(Life.World.Collisions>0&&Hit.Length<300)foreach(var p in Life.People)if(!p.Within&&p.Doing!=CityLife.Doing.Aboard)foreach(var o in Life.World.Vehicles)if(!o.Walker&&(o.Position-p.Position).Length<o.Length*.5+.7&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>0)Hit+=F($" {p.Doing} {p.Act} {p.Duty} crew {p.Crew?.Number} ride {p.Ride?.Kind} cab {p.Cab!=null} sent {p.Sent} hired {p.Hired} at {p.Position.X:F1}:{p.Position.Z:F1};");
                foreach(var u in Life.Units)
                {
                    Moves(u,u.Car.Body.Position,ref Jump,ref Jumped,"truck");if(u.Load!=null)Moves((u,"load"),u.Load.Body.Position,ref Jump,ref Jumped,"towed car");else was.Remove((u,"load"));
                    {var p=u.Crew;if(p.Doing==CityLife.Doing.Aboard||p.Act==CityLife.Act.Away)was.Remove(p);else Moves(p,p.Position,ref Walk,ref Strode,"crew");}
                }
            }
            private void Moves(object who,TrafficVector at,ref double most,ref string what,string name){if((at-Me).Length>165){was.Remove(who);return;}if(was.TryGetValue(who,out var from)){double v=(at-from).Length/CityLife.Dt;if(v>most){most=v;what=F($"{name} {v:F1} m/s at {Life.World.Time:F0} s");}}was[who]=at;}
            public bool Until(double seconds,Func<bool> done){for(int k=0;k<seconds/CityLife.Dt;k++){Step();if(done())return true;}return false;}
            public bool Heard(CityLife.Word word)=>Told.Exists(t=>t.Word==word);
            public string Story{get{string s="";foreach(var t in Told)s+=F($"{t.At:F0}s {t.Word}, ");foreach(var u in Life.Units)s+=F($"[truck {u.Number} {u.Now} {(u.Now==CityLife.Unit.Part.Base?"":F($"to {u.Car.Body.Driver.Destination} fixed {u.Car.Body.Driver.FixedDestination} for {u.Place} from {u.Car.Body.Lane} {u.Car.Body.Driver.Errand?.Now} "))}misses {u.Misses} at {u.Car.Body.Position.X:F0}:{u.Car.Body.Position.Z:F0} {u.Car.Body.Speed:F1} m/s {u.Car.Body.Wait}{Behind(u.Car.Body)}{(u.Car.Loose?" loose":"")} crew {u.Crew.Doing} {u.Crew.Duty}] ");return s;}}
            private string Behind(TrafficVehicle b){if(b.WaitFor<0||b.External)return "";var o=Life.World.Vehicles[b.WaitFor];return F($" for {b.StoppedTime:F0} s behind {(o.Walker?"a walker":o.External?"a loose one":o.Driver.Errand!=null?"a stop "+o.Driver.Errand.Now:"a car")} {o.StoppedTime:F0} s {(o.Position-b.Position).Length:F0} m, {Life.World.Network.Lanes[b.Lane].Length-b.LaneDistance:F0} m left passing {b.Driver.Passing}{b.Driver.Changing}");}
            public void Fine(string what){Require(Jump<26,"A jump: "+Jumped+" | "+Story);Require(Walk<7.5,"A person jumps: "+Strode+" | "+Story);Require(Life.World.Collisions==0,Life.World.FirstCollision+Hit+" | "+Story);Console.WriteLine("VECTOR LAB DISPATCH "+what+" PASS | "+Story+F($"fastest {Jumped}; {Strode}"));}
            public bool Home{get{foreach(var u in Life.Units)if(u.Now!=CityLife.Unit.Part.Base)return false;return true;}}
            // A piece of a street near them, and they beside it.
            public int Street(out double s)
            {
                int lane=-1;double least=1e9;s=0;foreach(var l in Life.World.Network.Lanes){if(l.IsConnector||l.Loops||l.Length<62)continue;double far=(l.PointAt(l.Length*.62)-Me).Length;if(far<least){least=far;lane=l.Id;s=l.Length*.62;}}
                if(lane>=0){var p=Life.World.Network.Lanes[lane].PointAt(s);Me=Kerb(p.X,p.Z);}return lane;
            }
            public CityLife.Person Somebody(double reach,CityLife.Person not=null)
            {CityLife.Person best=null;foreach(var p in Life.People){double d=(p.Position-Me).Length;if(p!=not&&p.Doing==CityLife.Doing.Walk&&p.Act==CityLife.Act.None&&p.Friend==null&&p.With==null&&p.Ride==null&&p.Cab==null&&p.Trip==null&&p.Hurt==null&&p.Bike==null&&!p.Within&&p.Crew==null&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)<-.6&&d<reach){reach=d;best=p;}}return best;}
        }
        private const double Boom=CityLife.Boom;private static readonly TrafficVector Here=new TrafficVector(12,-40);
        private static TrafficVector Kerb(double x,double z){var p=new TrafficVector(x,z);for(int i=0;i<200&&SpatialCity.Curb(p.X,p.Z,out double ox,out double oz)>-1.6;i++)p-=new TrafficVector(ox,oz)*.3;return p;}

        // Called for nothing: both have a look and go home.
        public static void Nothing()=>Seoul(()=>
        {
            var d=new Day(3,Kerb(Here.X,Here.Z));d.Until(20,()=>false);Require(d.Life.Call(d.Me)!=null,"No answer");Require(d.Until(400,()=>d.Heard(CityLife.Word.Nothing)),"It never came: "+d.Story);Require(d.Until(500,()=>d.Home),"Not home: "+d.Story);d.Fine("FALSE ALARM");
        });
        // Two that ran into each other stand in the lane. Both trucks come, and the street is free again.
        public static void Crash()=>Seoul(()=>
        {
            var d=new Day(6,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var w=d.Life.World;int lane=d.Street(out double s);Require(lane>=0,"No street");var road=w.Network.Lanes[lane];var spot=road.PointAt(s);var way=road.DirectionAt(s);int first=-1,second=-1;
            for(int i=0;i<d.Life.Cars.Count;i++){var c=d.Life.Cars[i];if(c.Owned||c.Unit!=null||c.Bus!=null||c==d.Life.Own||c.Loose||c.Fare!=null||(c.Body.Position-spot).Length<150)continue;if(first<0)first=i;else{second=i;break;}}
            Require(d.Until(240,()=>{foreach(var o in w.Vehicles)if(!o.Walker&&!o.Aside&&(o.Position-spot).Length<13)return false;return true;}),"The street never clears");
            d.Life.Stand(first,spot.X,spot.Z,way.Angle);var next=spot+way*4.9;d.Life.Stand(second,next.X,next.Z,way.Angle+.4);var wrecks=new[]{d.Life.Cars[first],d.Life.Cars[second]};foreach(var c in wrecks)c.Dents.Add((new UnityEngine.Vector3(0,.6f,2),new UnityEngine.Vector3(0,0,-9000)));
            d.Until(4,()=>false);Require(d.Life.Call(spot)!=null,"No answer");Require(d.Until(700,()=>wrecks[0].On!=null||wrecks[1].On!=null),"Not towed: "+d.Story);
            Require(d.Until(1800,()=>{foreach(var c in wrecks)if((c.Body.Position-spot).Length<60||c.On!=null)return false;return true;}),"One is still there: "+d.Story);Require(d.Until(500,()=>d.Home),"Not home: "+d.Story);d.Fine("CRASH");
        });
        // A bad accident of the player: people come and look, one sends for the truck, and whoever was hurt gets up again and goes their way. Nobody waits for help that never comes.
        public static void Gather()=>Days(19,day=>
        {
            var d=new Day(day,Kerb(Here.X,Here.Z),900);d.Until(20,()=>false);var life=d.Life;int lane=-1,most=-1;double s=0;foreach(var l in life.World.Network.Lanes){if(l.IsConnector||l.Loops||l.Length<60)continue;var m=l.PointAt(l.Length*.6);if((m-d.Me).Length>330)continue;int n=0;foreach(var q in life.People)if(!q.Within&&q.Doing==CityLife.Doing.Walk&&(q.Position-m).Length<40)n++;if(n>most){most=n;lane=l.Id;s=l.Length*.6;}}
            var road=life.World.Network.Lanes[lane];var spot=road.PointAt(s);var way=road.DirectionAt(s);d.Me=Kerb(spot.X,spot.Z);int pick=-1;
            for(int i=0;i<life.Cars.Count&&pick<0;i++){var c=life.Cars[i];if(!c.Owned&&!c.Left&&c.Stand==null&&c.Unit==null&&c.Bus==null&&c!=life.Own&&!c.Loose&&c.Fare==null&&(c.Body.Position-spot).Length>150)pick=i;}
            Require(d.Until(200,()=>{foreach(var o in life.World.Vehicles)if(!o.Walker&&o!=life.Player&&!o.Aside&&(o.Position-spot).Length<11&&Math.Abs(road.Project(o.Position,out double off)-s)<11&&Math.Abs(off)<2)return false;return true;}),"The street never clears");
            life.Player.Position=spot-way*7;life.Player.Heading=way.Angle;life.Stand(pick,spot.X,spot.Z,way.Angle);var wreck=life.Cars[pick];wreck.Dents.Add((new UnityEngine.Vector3(0,.6f,-2),new UnityEngine.Vector3(0,0,14000)));wreck.Trouble=CityLife.Trouble.Waiting;
            var p=d.Somebody(60);Chance(p!=null,"Nobody about");life.Strike(p,9.5,1400);life.Harms(null,p,true);
            Chance(d.Until(60,()=>life.Gathered>=3),F($"Only {life.Gathered} came to look, {life.Incidents.Count} incidents ")+string.Join("; ",life.Incidents.ConvertAll(life.Bystanders)));Chance(d.Until(60,()=>life.CallsForTruck>0),"Nobody sends for the truck");
            Require(d.Until(240,()=>p.Doing!=CityLife.Doing.Down&&p.Doing!=CityLife.Doing.Rise&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)<.3),"The hurt one still lies there: "+p.Doing);life.Player.Position=new TrafficVector(4000,4000);
            Require(d.Until(600,()=>d.Heard(CityLife.Word.Loaded)),"The wreck is still there: "+d.Story);Require(d.Until(900,()=>d.Home),"Not home: "+d.Story);
            foreach(var q in life.People)Require(q.Watches==null||life.Incidents.Contains(q.Watches),"Somebody stares for ever");d.Fine(F($"GATHER {life.Gathered} came, {life.CallsForTruck} called"));
        });
        // One goes for another in the street and runs away. Both are back at their day before long.
        public static void Assault()=>Days(6,day=>
        {
            var d=new Day(day,Kerb(Here.X,Here.Z),520);d.Until(20,()=>false);var a=d.Somebody(170);CityLife.Person b=null;for(int i=0;i<120&&b==null;i++){d.Until(1,()=>false);foreach(var q in d.Life.People){if((q.Position-d.Me).Length>250)continue;var me=d.Me;d.Me=q.Position;a=d.Somebody(1);b=a==null?null:d.Somebody(9,a);d.Me=me;if(b!=null&&d.Life.Attacks(a,b))break;b=null;}}Chance(b!=null,"No quarrel");Chance(d.Until(60,()=>d.Life.Assaults>0),"Nobody was knocked down");
            var spot=b.Position;d.Me=Kerb(spot.X,spot.Z);d.Until(25,()=>false);double ran=(a.Position-spot).Length;Require(ran>18,F($"The attacker is only {ran:F0} m away"));Require(d.Until(240,()=>!a.Hired&&b.Doing!=CityLife.Doing.Down&&b.Doing!=CityLife.Doing.Rise&&b.Watches==null),F($"They never go on with their day: {a.Doing} {a.Hired}, {b.Doing} {b.Act}"));Require(d.Life.Cases.Count==0,"Somebody was called");d.Fine("ASSAULT "+F($"ran {ran:F0} m"));
        });
        // Only a dent: the other driver gets out. Paid they drive on; without the money they complain, and drive on as well.
        public static void Settles()=>Protest(true);
        public static void Refuses()=>Protest(false);
        private static void Protest(bool pays)=>Seoul(()=>
        {
            var d=new Day(10,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var life=d.Life;CityLife.Car hit=null;
            Require(d.Until(150,()=>{foreach(var c in life.Cars)if(!c.Loose&&!c.Owned&&c.Unit==null&&c.Bus==null&&c.Fare==null&&c.Body.Driver!=null&&c.Body.Driver.Errand==null&&(c.Body.Position-d.Me).Length<260&&!life.World.Network.Lanes[c.Body.Lane].IsConnector&&c.Body.LaneDistance>18&&life.World.Network.Lanes[c.Body.Lane].Length-c.Body.LaneDistance>18){hit=c;foreach(var o in life.World.Vehicles)if(o!=c.Body&&!o.Walker&&!o.Aside&&TrafficVector.Dot(o.Forward,c.Body.Forward)>.5&&(o.Position-c.Body.Position).Length<12){hit=null;break;}if(hit!=null)return true;}return false;}),"No car comes by");
            int at=life.Cars.IndexOf(hit);var spot=hit.Body.Position;life.Stand(at,spot.X,spot.Z,hit.Body.Heading);life.Player.Position=spot-hit.Body.Forward*6.2;life.Player.Heading=hit.Body.Heading;hit.Dents.Add((new UnityEngine.Vector3(0,.6f,-2),new UnityEngine.Vector3(0,0,1500)));hit.Trouble=CityLife.Trouble.Standing;d.Me=Kerb(life.Player.Position.X,life.Player.Position.Z);
            Require(d.Until(60,()=>life.Claim!=null),F($"Nobody complains: {life.Incidents.Count} incidents, car {hit.Trouble} rest {hit.Rest:F1} loose {hit.Loose} ")+string.Join("; ",life.Incidents.ConvertAll(life.Bystanders)));var claim=life.Claim;Require(claim.Won>=80000&&claim.Won<=900000,"Asks for "+claim.Won);d.Until(3,()=>false);life.Answers(claim,pays);
            if(pays){Require(d.Until(90,()=>!hit.Loose&&hit.Out==null),"They do not drive on: "+hit.Trouble);Require(life.CallsForTruck==0,"Sent for the truck all the same");d.Until(40,()=>false);Require((hit.Body.Position-spot).Length>15,"Still there");}
            else{Require(d.Until(90,()=>!hit.Loose&&hit.Out==null),"They do not drive on: "+hit.Trouble);Require(d.Heard(CityLife.Word.Refused)&&life.Claim==null&&life.CallsForTruck==0,"They want somebody to come: "+d.Story);d.Until(40,()=>false);Require((hit.Body.Position-spot).Length>15,"Still there");}
            Require(d.Until(500,()=>d.Home),"Not home: "+d.Story);d.Fine(pays?"SETTLES":"REFUSES");
        });
        public static void Taxi()=>Seoul(()=>
        {
            var d=new Day(8,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var cab=d.Life.CallCab(d.Me);Require(cab!=null,"No taxi");Require(d.Until(300,()=>cab.Now==CityLife.Ride.Waits),"The taxi never comes: "+F($"{cab.Now} misses {cab.Misses} at {cab.Car.Body.Position.X:F0}:{cab.Car.Body.Position.Z:F0} {cab.Car.Body.Speed:F1} m/s {cab.Car.Body.Driver.Errand?.Now} {cab.Place}"));double near=(cab.Car.Body.Position-d.Me).Length;Require(near<95,F($"It waits {near:F0} m away"));
            d.Until(3,()=>false);var goal=Kerb(-150,120);Require(d.Life.BoardCab(goal),"Cannot get in");d.Rides=true;Require(d.Until(400,()=>{d.Me=cab.Car.Body.Position;return cab.Now==CityLife.Ride.There;}),"It never arrives: "+F($"{cab.Now} misses {cab.Misses} {cab.Metres:F0} m at {cab.Car.Body.Position.X:F0}:{cab.Car.Body.Position.Z:F0} {cab.Car.Body.Speed:F1} m/s {cab.Car.Body.Driver.Errand?.Now} {cab.Place}"));double off=(cab.Car.Body.Position-goal).Length;Require(off<95,F($"{off:F0} m from the goal"));d.Me=Kerb(cab.Car.Body.Position.X,cab.Car.Body.Position.Z);d.Rides=false;d.Life.LeaveCab();d.Until(20,()=>false);Require(cab.Car.Body.Speed>1||cab.Car.Body.Driver.Errand==null,"The taxi stays");d.Fine("TAXI "+F($"{near:F0} m, goal {off:F0} m"));
        });
        // Out of the city by taxi: to the village, on to the airport without sitting through it, and one that comes out there.
        public static void TaxiOutside()=>Seoul(()=>
        {
            var d=new Day(8,Kerb(1900,127));d.Until(20,()=>false);string all="";CityLife.Trip_ Comes(string where){var c=d.Life.CallCab(d.Me);Require(c!=null,"No taxi "+where+all);double t=d.Life.World.Time;Require(d.Until(420,()=>c.Now==CityLife.Ride.Waits),where+": the taxi never comes: "+F($"{c.Now} misses {c.Misses} at {c.Car.Body.Position.X:F0}:{c.Car.Body.Position.Z:F0} {c.Place}")+all);double off=(c.Car.Body.Position-d.Me).Length;all+=F($" | {where}: after {d.Life.World.Time-t:F0} s, {off:F0} m away");Require(off<95,"Too far away"+all);return c;}
            void Out(CityLife.Trip_ c){d.Me=Beside(c);d.Rides=false;d.Life.LeaveCab();d.Until(5,()=>false);}TrafficVector Beside(CityLife.Trip_ c)=>c.Car.Body.Position+c.Car.Body.Forward.Left*-3.2;
            var cab=Comes("the city");var village=new TrafficVector(3440,779);Require(d.Life.BoardCab(village),"Cannot get in");d.Rides=true;double from=d.Life.World.Time;Require(d.Until(600,()=>{d.Me=cab.Car.Body.Position;return cab.Now==CityLife.Ride.There;}),"It never gets to the village: "+F($"{cab.Now} misses {cab.Misses} {cab.Metres:F0} m at {cab.Car.Body.Position.X:F0}:{cab.Car.Body.Position.Z:F0} {cab.Place}")+all);double near=(cab.Car.Body.Position-village).Length;all+=F($" | to the village {d.Life.World.Time-from:F0} s, {cab.Metres:F0} m, {near:F0} m from it");Require(near<95,all);Out(cab);
            cab=Comes("the village");var front=new TrafficVector(-5262+OuterLand.AirportShiftX,OuterLand.AirportShiftZ);Require(d.Life.BoardCab(front),"Cannot get in again");d.Rides=true;d.Until(4,()=>{d.Me=cab.Car.Body.Position;return false;});Require(d.Life.HurryCab(),"No place to stop at the airport"+all);Require(d.Until(3,()=>{d.Me=cab.Car.Body.Position;return cab.Now==CityLife.Ride.There;})&&(cab.Car.Body.Position-front).Length<130,F($"Not at the airport: {(cab.Car.Body.Position-front).Length:F0} m")+all);Out(cab);
            Comes("the airport");Require(d.Life.World.Collisions==0,d.Life.World.FirstCollision+all);Console.WriteLine("VECTOR LAB TAXI OUTSIDE PASS"+all);
        });
        // How long one waits for a taxi and for the own car in many places: most of the time not long, and never for ever.
        private static readonly TrafficVector[] Places={new TrafficVector(12,-40),new TrafficVector(30,20),new TrafficVector(-120,90),new TrafficVector(160,-120),new TrafficVector(-220,-140),new TrafficVector(230,180),new TrafficVector(0,260),new TrafficVector(90,-260)};
        // Who does not want to sit through the ride is there at once, wherever they go, also where others stand already.
        // It waits as long as somebody is near it; on the way it is told to go elsewhere, once while it drives and once while it pulls in, and that is where it stops.
        public static void TaxiTurns()=>Seoul(()=>
        {
            var d=new Day(8,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var cab=d.Life.CallCab(d.Me);Require(cab!=null&&!d.Life.RedirectCab(d.Me),"No taxi, or it is told before anybody is in it");Require(d.Until(300,()=>cab.Now==CityLife.Ride.Waits),"The taxi never comes");
            d.Me=Kerb(cab.Car.Body.Position.X+9,cab.Car.Body.Position.Z);d.Until(300,()=>false);Require(d.Life.Cab==cab&&cab.Now==CityLife.Ride.Waits,"It does not wait for who stands beside it");Require(d.Life.BoardCab(Kerb(-150,120)),"Cannot get in");d.Rides=true;bool Ride_(Func<bool> done,double most)=>d.Until(most,()=>{d.Me=cab.Car.Body.Position;return done();});
            Ride_(()=>cab.Metres>90,200);var second=Kerb(300,-150);Require(d.Life.RedirectCab(second),"It cannot be told");Require(Ride_(()=>cab.Now==CityLife.Ride.There||cab.Car.Body.Driver.Errand?.Now==TrafficErrand.Phase.In&&(cab.Car.Body.Position-second).Length<110,500),"It never gets to the second goal");Require(cab.Now==CityLife.Ride.Rides,"Too late to tell it");
            var third=Kerb(20,150);Require(d.Life.RedirectCab(third),"It cannot be told when it is about to stop");Require(Ride_(()=>cab.Now==CityLife.Ride.There,500),"It never arrives: "+F($"{cab.Now} misses {cab.Misses} at {cab.Car.Body.Position.X:F0}:{cab.Car.Body.Position.Z:F0} {cab.Place}"));double off=(cab.Car.Body.Position-third).Length;Require(off<95,F($"{off:F0} m from the last goal"));d.Fine("TAXI TURNS "+F($"{off:F0} m, {cab.Metres:F0} m driven"));
        });
        // In the small town there are taxis as well.
        public static void TaxiTown()
        {
            var life=new CityLife(seed:5);TrafficVector me=default;double most=1e9;foreach(var l in life.World.Network.Lanes)if(!l.IsConnector&&!l.Loops&&l.Length>60){var p=l.PointAt(l.Length*.5);if(p.Length<most){most=p.Length;me=p+l.DirectionAt(l.Length*.5).Left*-4.5;}}
            void Run(double s,Func<bool> done){for(int k=0;k<s/CityLife.Dt&&!done();k++){life.OnFoot(me,default);life.Step();}}
            CityLife.Trip_ cab=null;Run(120,()=>(cab=life.CallCab(me))!=null);if(cab==null){string all="";foreach(var c in life.Cars)if(c.Kind==CityLife.Kind.Taxi)all+=F($" [{c.Owned} {c.Loose} {c.Body.Lane} {c.Body.LaneDistance:F0}/{(c.Body.Lane<0?0:life.World.Network.Lanes[c.Body.Lane].Length):F0} errand {c.Body.Driver?.Errand!=null} {(c.Body.Position-me).Length:F0} m]");Require(false,"No taxi in the small town: "+all);}Run(400,()=>cab.Now==CityLife.Ride.Waits);Require(cab.Now==CityLife.Ride.Waits,"It never comes: "+cab.Place);Console.WriteLine("VECTOR LAB DISPATCH TAXI TOWN PASS | "+F($"{(cab.Car.Body.Position-me).Length:F0} m away after {life.World.Time:F0} s"));
        }
        public static void Skips()=>Seoul(()=>
        {
            var d=new Day(8,Kerb(Here.X,Here.Z));d.Until(10,()=>false);var cab=d.Life.CallCab(d.Me);Require(cab!=null&&d.Until(300,()=>cab.Now==CityLife.Ride.Waits),"No taxi");string all="";
            foreach(var p in Places)
            {
                var goal=Kerb(p.X,p.Z);if(d.Life.Cab==null){cab=d.Life.CallCab(d.Me);Require(cab!=null&&d.Until(400,()=>cab.Now==CityLife.Ride.Waits),"No other taxi"+all);}
                Require(d.Life.BoardCab(goal),"Not in"+all);d.Rides=true;d.Until(4,()=>{d.Me=cab.Car.Body.Position;return false;});Require(d.Life.HurryCab(),"No place to stop at "+p.X+":"+p.Z+all);bool there=d.Until(2,()=>{d.Me=cab.Car.Body.Position;return cab.Now==CityLife.Ride.There;});double off=(cab.Car.Body.Position-goal).Length;all+=F($" {off:F0} m");Require(there&&off<130,"Not there: "+cab.Now+all);
                d.Me=Kerb(cab.Car.Body.Position.X,cab.Car.Body.Position.Z);d.Rides=false;d.Life.LeaveCab();d.Until(6,()=>false);
            }
            Require(d.Life.World.Collisions==0,d.Life.World.FirstCollision+all);Console.WriteLine("VECTOR LAB DISPATCH SKIPS PASS |"+all);
        });
        private static void Waits_(bool valet,int part)=>Seoul(()=>
        {
            string all="";double worst=0,sum=0;int n=0;for(int i=part;i<Places.Length;i+=2)
            {
                var d=new Day(20+i,Kerb(Places[i].X,Places[i].Z));d.Until(15,()=>false);double from=d.Life.World.Time;int misses=0;double near;CityLife.Trip_ trip;string way="";
                if(valet){var at=Places[(i+3)%Places.Length];double facing=0;if(i%4<2){double best=1e9;foreach(var l in d.Life.World.Network.Lanes){if(l.IsConnector||l.Loops||l.Length<50)continue;double off=Math.Abs((l.PointAt(20)-d.Me).Length-105);if(off<best){best=off;at=l.PointAt(20);facing=l.DirectionAt(20).Angle;}}}
                    d.Life.Player.Position=at;Require(d.Life.Fetches_(TownFleet.Suv,at,facing,d.Me),"Nobody can drive it: "+d.Life.CannotFetch);d.Life.Player.Position=new TrafficVector(4000,4000);trip=d.Life.Valet;}else{trip=d.Life.CallCab(d.Me);Require(trip!=null,"No taxi at "+i);}
                double first=(trip.Car.Body.Position-d.Me).Length;string last="";bool came=d.Until(400,()=>{misses=Math.Max(misses,trip.Misses);if(trip.Place!=last){last=trip.Place;way+=F($" {d.Life.World.Time-from:F0}s>{last}");}return trip.Now==CityLife.Ride.Waits||trip.Now==CityLife.Ride.There;});double took=d.Life.World.Time-from;near=(trip.Car.Body.Position-d.Me).Length;worst=Math.Max(worst,took);sum+=took;n++;all+=F($"\n  {i}: {took:F0} s, from {first:F0} m to {near:F0} m, {misses} missed {way}");var b=trip.Car.Body;Require(came&&near<(valet?200:115),"Never there: "+F($"{trip.Now} on {b.Lane} at {b.Position.X:F0}:{b.Position.Z:F0} for {trip.Place} to {b.Driver.Destination} fixed {b.Driver.FixedDestination} {b.Speed:F1} m/s {b.Wait}")+all);
            }
            Console.WriteLine("VECTOR LAB DISPATCH WAITS PASS | mean "+(sum/n).ToString("0")+" s"+all);Require(sum/n<(valet?170:95)&&worst<(valet?330:230),"One waits for long: "+all);
        });
        public static void Waits()=>Waits_(false,0);public static void WaitsToo()=>Waits_(false,1);public static void Brought()=>Waits_(true,0);public static void BroughtToo()=>Waits_(true,1);
        // Far from their houses, in the new east: before the station, by the square, at the university, at the edge and by the palace.
        private static readonly TrafficVector[] East={new TrafficVector(1762,-120),new TrafficVector(1900,20),new TrafficVector(2230,-250),new TrafficVector(2330,120),new TrafficVector(1990,250)};
        public static void EastHelp()=>Seoul(()=>
        {
            string all="";for(int i=0;i<East.Length;i++)
            {
                var d=new Day(30+i,Kerb(East[i].X,East[i].Z));d.Life.Player.Position=d.Me;d.Until(15,()=>false);double from=d.Life.World.Time;Require(d.Life.Call(d.Me)!=null,"No answer in the east");
                Require(d.Until(600,()=>d.Heard(CityLife.Word.Nothing)),"Nobody came to "+East[i].X+":"+East[i].Z+": "+d.Story);all+=F($"\n  {East[i].X:F0}:{East[i].Z:F0}");foreach(var t in d.Told)if(t.Word==CityLife.Word.Nothing)all+=F($" {t.At-from:F0} s");Require(d.Life.World.Collisions==0,d.Life.World.FirstCollision+" | "+d.Story);
            }
            Console.WriteLine("VECTOR LAB DISPATCH EAST PASS |"+all);
        });
        public static void EastRides()=>Seoul(()=>
        {
            string all="";for(int i=0;i<East.Length;i++)foreach(bool valet in new[]{false,true})
            {
                var d=new Day(40+i,Kerb(East[i].X,East[i].Z));d.Life.Player.Position=d.Me;d.Until(15,()=>false);double from=d.Life.World.Time;CityLife.Trip_ trip;if(valet){Require(d.Life.Fetches_(TownFleet.Suv,new TrafficVector(300,200),0,d.Me),"Nobody can drive it: "+d.Life.CannotFetch);trip=d.Life.Valet;}else trip=d.Life.CallCab(d.Me);Require(trip!=null,"Nobody comes to "+i);
                bool came=d.Until(700,()=>trip.Now==CityLife.Ride.Waits||trip.Now==CityLife.Ride.There);double took=d.Life.World.Time-from,near=(trip.Car.Body.Position-d.Me).Length;all+=F($"\n  {East[i].X:F0}:{East[i].Z:F0} {(valet?"valet":"taxi")} {took:F0} s, {near:F0} m away, {trip.Misses} missed");Require(came&&near<(valet?200:115),"Never there: "+trip.Now+all);
            }
            Console.WriteLine("VECTOR LAB DISPATCH EAST RIDES PASS |"+all);
        });
        // The car of the player, left far away, comes to them.
        public static void Valet()=>Seoul(()=>
        {
            var d=new Day(8,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var from=new TrafficVector(300,200);d.Me=Kerb(Here.X,Here.Z);Require(d.Life.Fetches_(TownFleet.Suv,from,0,d.Me),"Nobody can drive it: "+d.Life.CannotFetch);d.Life.OwnThere=false;Require(d.Until(500,()=>d.Life.OwnThere),"The car never comes "+d.Life.Valet?.Now+" "+d.Life.Valet?.Misses);double gap=(d.Life.Own.Body.Position-d.Me).Length;Require(gap<95,F($"The car stands {gap:F0} m away"));d.Life.Returned();d.Until(60,()=>false);d.Fine("VALET "+F($"{gap:F0} m"));
        });
        // The car of the player, however it stands: the truck comes up to it, it does not move before it hangs on the hook, and then it is brought to the garage.
        private static void Fetched(string how,int seed,Func<Day,(TrafficVector At,double Heading)?> stands,bool home=false,bool beside=false)=>Seoul(()=>
        {
            var d=new Day(seed,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var life=d.Life;var found=stands(d);Require(found.HasValue,"No such place: "+how);var (place,facing)=found.Value;var kind=TownFleet.Models[TownFleet.Suv];life.PlayerDrives(TownFleet.Suv);var own=life.Player;
            Require(d.Until(240,()=>{foreach(var o in life.World.Vehicles)if(!o.Walker&&o!=own&&!o.Aside&&(o.Position-place).Length<8)return false;return true;}),"The street never clears");own.Position=place;own.Heading=facing;own.Speed=0;d.Me=beside?place+TrafficVector.FromAngle(facing).Left*(kind.Width*.5+.45)+TrafficVector.FromAngle(facing)*.3:Kerb(place.X,place.Z);
            var call=life.Call(place,true);bool handed=false;double moved=0,gap=9;CityLife.Unit u=null;string trail="";int touched=life.World.Collisions;
            bool done=d.Until(620,()=>
            {
                if(beside&&d.Heard(CityLife.Word.StepBack))d.Me=Kerb(place.X,place.Z);u??=life.Units.Find(x=>x.Case==call);if(!handed&&d.Heard(CityLife.Word.TakesOwn)){handed=life.Hands(u,TownFleet.Suv,place,facing);own.Position=new TrafficVector(4000,4000);gap=Math.Min((CityLife.Held(life.Own,false)-CityLife.At(u.Car,0,-u.Car.Body.Length*.5-Boom)).Length,(CityLife.Held(life.Own,true)-CityLife.At(u.Car,0,-u.Car.Body.Length*.5-Boom)).Length);trail=F($"truck at {u.Car.Body.Position.X:F1}:{u.Car.Body.Position.Z:F1} heading {u.Car.Body.Heading*57.3:F0} for a car heading {facing*57.3:F0}, {gap:F2} m from hook to car");}
                if(handed&&u.Hook_<1)moved=Math.Max(moved,(life.Own.Body.Position-place).Length);return d.Heard(CityLife.Word.Loaded)||d.Heard(CityLife.Word.TooFar);
            });
            Require(done&&handed&&!d.Heard(CityLife.Word.TooFar),how+" at "+F($"{place.X:F1}:{place.Z:F1} heading {facing*57.3:F0}")+": not loaded: "+d.Story);Require(moved<.01&&gap<2.3,how+F($": dragged {moved:F2} m, {trail}"));double loose=0,took=life.World.Time;
            Require(d.Until(90,()=>{if(beside&&d.Heard(CityLife.Word.StepBack))d.Me=Kerb(place.X,place.Z);loose=Math.Max(loose,(CityLife.Held(life.Own,u.ByRear)-CityLife.At(u.Car,0,-u.Car.Body.Length*.5-Boom)).Length);return (u.Car.Body.Position-place).Length>32;}),how+": it never leaves: "+d.Story);Require(loose<.35,how+F($": {loose:F2} m between hook and car"));
            if(home){Require(d.Until(700,()=>d.Heard(CityLife.Word.OwnReady)),"Not at the garage: "+d.Story);life.Returned();Require(d.Until(300,()=>d.Home),"Not home: "+d.Story);}
            d.Fine("TOW "+how+", "+trail+(u.ByRear?", by the rear":", by the front")+", ");
        });
        private static (TrafficVector,double)? InStreet(Day d,double turn,double aside,double at=.62){int lane=d.Street(out double s);if(lane<0)return null;var l=d.Life.World.Network.Lanes[lane];s=l.Length*at;var way=l.DirectionAt(s);return (l.PointAt(s)+way.Left*aside,Math.IEEERemainder(way.Angle+turn,2*Math.PI));}
        // In the place of one that is parked with others before and behind it.
        private static (TrafficVector,double)? Between(Day d,double turn)
        {
            var parked=d.Life.Cars.FindAll(c=>c.Parked&&SpatialCityParking.Of(c.Home.X,c.Home.Z)<0);CityLife.Car best=null;double least=1e9;foreach(var c in parked){int next=0;foreach(var o in parked)if(o!=c&&(o.Body.Position-c.Body.Position).Length<7.4)next++;double far=(c.Body.Position-Here).Length;if(next>=2&&far<least){least=far;best=c;}}
            if(best==null)return null;var at=best.Body.Position;double heading=best.Body.Heading;d.Life.Cars.Remove(best);return (at,Math.IEEERemainder(heading+turn,2*Math.PI));
        }
        // Nose to a wall beside a street.
        private static (TrafficVector,double)? Wall(Day d)
        {
            var field=SpatialCityScenery.CreateField();var hits=new int[8];bool Hit(TrafficVector p,float r){int n=field.Select((float)p.X,(float)p.Z,r,hits);for(int k=0;k<n;k++)if(field.Box(hits[k]).Max.y>.35f)return true;return false;}
            (TrafficVector,double)? best=null;double least=1e9;foreach(var l in d.Life.World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Right>=0||l.Length<70||!l.Near(Here,400))continue;for(double s=20;s<l.Length-25;s+=3)
                {
                    var way=l.DirectionAt(s);var side=way.Left*-1;var at=l.PointAt(s);double edge=0;while(edge<6&&SpatialCity.Curb(at.X+side.X*edge,at.Z+side.Z*edge,out _,out _)>0)edge+=.25;double wall=edge;while(wall<edge+7&&!Hit(at+side*wall,.1f))wall+=.2;if(wall>=edge+7||wall<edge+3)continue;var middle=at+side*(wall-2.65);
                    bool free=true;for(double k=-2.4;k<=2.2&&free;k+=.4)for(double o=-1.1;o<=1.1&&free;o+=.55)free=!Hit(middle+side*k+way*o,.05f);foreach(var c in d.Life.Cars)if(c.Parked&&(c.Body.Position-middle).Length<11)free=false;if(!free)continue;double far=(middle-Here).Length;if(far<least){least=far;best=(middle,side.Angle);}
                }
            }
            return best;
        }
        public static void Tow()=>Fetched("in the lane",108,d=>InStreet(d,0,0),true);
        public static void TowParked()=>Fetched("parked between others",11,d=>Between(d,0));
        public static void TowParkedWrong()=>Fetched("parked the wrong way round",12,d=>Between(d,Math.PI));
        public static void TowAskew()=>Fetched("askew in the lane",13,d=>InStreet(d,.9,-.4),true);
        public static void TowAcross()=>Fetched("across the lane",14,d=>InStreet(d,-1.5,0));
        public static void TowWrongWay()=>Fetched("against the traffic",15,d=>InStreet(d,Math.PI,.3));
        // Whoever called stays at the door of their car until the driver asks them to step back.
        public static void TowBeside()=>Fetched("with its owner at the door",203,d=>InStreet(d,0,.4),false,true);
        public static void TowWall()=>Fetched("nose to a wall",16,Wall);
        // Lights: the truck passes a red one when nobody comes, and nobody is touched; everybody else waits.
        public static void Lights()=>Seoul(()=>
        {
            int red=0,wrong=0;double waited=0,longest=0;var d=new Day(21,Kerb(1500,300));d.Life.Player.Position=new TrafficVector(4000,4000);var w=d.Life.World;var on=new Dictionary<CityLife.Unit,int>();
            for(int round=0;round<4;round++)
            {
                var goal=East[round];d.Me=Kerb(goal.X+400*(round%2*2-1),goal.Z);Require(d.Life.Call(Kerb(goal.X,goal.Z))!=null,"No answer");d.Life.Call(Kerb(goal.X-300,goal.Z));
                for(int k=0;k<170/CityLife.Dt;k++)
                {
                    d.Step();foreach(var u in d.Life.Units){var b=u.Car.Body;if(b.Lane<0||u.Now!=CityLife.Unit.Part.Out)continue;on.TryGetValue(u,out int was);on[u]=b.Lane;longest=Math.Max(longest,b.Driver.Errand==null?b.StoppedTime:0);if(b.Speed<.3&&b.Driver.Errand==null)waited+=CityLife.Dt;if(was!=b.Lane&&w.Network.Lanes[b.Lane].IsConnector&&w.Arbiter.Color(b.Lane)==SignalColor.Red&&w.Network.Intersections[w.Network.Lanes[b.Lane].Intersection].Control==IntersectionControl.Signal)red++;}
                    foreach(var c in d.Life.Cars){var b=c.Body;if(c.Unit!=null||c.Loose||b.Driver==null||b.Lane<0||b.Claim!=b.Lane||b.LaneDistance>.3||b.Speed<.5)continue;var l=w.Network.Lanes[b.Lane];if(l.IsConnector&&l.Turn!=TurnKind.Right&&w.Arbiter.Color(b.Lane)==SignalColor.Red&&b.Speed<3)wrong++;}
                }
            }
            string what=F($"{red} red lights passed, {wrong} others, the trucks stood {waited:F0} s, at most {longest:F0} s, {w.Collisions} touches {w.FirstCollision}");Require(red>0&&wrong==0&&w.Collisions==0&&longest<150,what);Console.WriteLine("VECTOR LAB DISPATCH LIGHTS PASS | "+what);
        });
    }
}
#endif
