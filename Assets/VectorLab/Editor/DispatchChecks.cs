#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Police, ambulance, fire engine, tow truck, the taxi and the driver who brings the car: whoever is called comes along the
    // streets, does what there is to do, and drives home. Nothing of it appears or vanishes on the way.
    public static class DispatchChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Dispatch: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}

        // A town with somebody on foot in it, and everything the crews report.
        private sealed class Day
        {
            public readonly CityLife Life;public readonly List<(double At,CityLife.Service From,CityLife.Word Word)> Told=new List<(double,CityLife.Service,CityLife.Word)>();public TrafficVector Me;public bool Rides;public double Jump,Walk;public string Hit="",Jumped="",Strode="";
            public static readonly int Other=int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int o)?o:0;public static readonly bool Loud=Environment.GetEnvironmentVariable("VECTOR_LAB_LOUD")!=null;private readonly System.Diagnostics.Stopwatch watch=System.Diagnostics.Stopwatch.StartNew();private readonly Dictionary<object,TrafficVector> was=new Dictionary<object,TrafficVector>();
            public Day(int seed,TrafficVector me,int people=260){Life=new CityLife(150,people,seed+Other){Hour=14};Life.Player.Position=new TrafficVector(45,-20);Me=me;if(Loud)foreach(var u in Life.Units)Console.WriteLine(F($"{u.Service} at {u.Car.Body.Position.X:F0}:{u.Car.Body.Position.Z:F0}, lane {u.Car.Body.Lane}, {u.Away:F0} m from its house"));Require(Life.Units.Count==7&&Life.Units.TrueForAll(u=>u.Away<120),F($"{Life.Units.Count} vehicles on duty: ")+string.Join(", ",Life.Units.ConvertAll(u=>u.Service+F($" {u.Car.Body.Position.X:F0}:{u.Car.Body.Position.Z:F0}, {u.Away:F0} m from its house"))));}
            public void Step()
            {
                if(Rides)Life.InBus(Me);else Life.OnFoot(Me,default);Life.Step();while(Life.Notes.Count>0){var n=Life.Notes.Dequeue();Told.Add((Life.World.Time,n.From,n.Word));if(Loud)Console.WriteLine(F($"{Life.World.Time:F0}s {n.From} {n.Word}"));}if(Loud&&(int)(Life.World.Time/20)!=(int)((Life.World.Time-CityLife.Dt)/20))Console.WriteLine(F($"{watch.Elapsed.TotalSeconds:F0} s real, ")+Story);
                if(Life.World.Collisions>0&&Hit=="")foreach(var p in Life.People)if(!p.Within&&p.Doing!=CityLife.Doing.Aboard)foreach(var o in Life.World.Vehicles)if(!o.Walker&&(o.Position-p.Position).Length<o.Length*.5+.7&&SpatialCity.Curb(p.Position.X,p.Position.Z,out _,out _)>0)Hit+=F($" {p.Doing} {p.Act} {p.Duty} crew {p.Crew?.Service} led {p.Led?.Service} ride {p.Ride?.Kind} {p.Ride?.Unit?.Service} cab {p.Cab!=null} sent {p.Sent} hired {p.Hired} at {p.Position.X:F1}:{p.Position.Z:F1};");
                foreach(var u in Life.Units)
                {
                    Moves(u,u.Car.Body.Position,ref Jump,ref Jumped,u.Service+" car");if(u.Load!=null)Moves((u,"load"),u.Load.Body.Position,ref Jump,ref Jumped,"towed car");else was.Remove((u,"load"));
                    foreach(var p in new[]{u.Crew,u.Rider})if(p!=null){if(p.Doing==CityLife.Doing.Aboard||p.Act==CityLife.Act.Away)was.Remove(p);else Moves(p,p.Position,ref Walk,ref Strode,u.Service+" "+(p==u.Crew?"crew":"rider"));}
                }
            }
            private void Moves(object who,TrafficVector at,ref double most,ref string what,string name){if((at-Me).Length>165){was.Remove(who);return;}if(was.TryGetValue(who,out var from)){double v=(at-from).Length/CityLife.Dt;if(v>most){most=v;what=F($"{name} {v:F1} m/s at {Life.World.Time:F0} s");}}was[who]=at;}
            public bool Until(double seconds,Func<bool> done){for(int k=0;k<seconds/CityLife.Dt;k++){Step();if(done())return true;}return false;}
            public bool Heard(CityLife.Service from,CityLife.Word word)=>Told.Exists(t=>t.From==from&&t.Word==word);
            public string Story{get{string s="";foreach(var t in Told)s+=F($"{t.At:F0}s {t.From} {t.Word}, ");foreach(var u in Life.Units)s+=F($"[{u.Service}{u.Number} {u.Now} {(u.Now==CityLife.Unit.Part.Base?"":F($"to {u.Car.Body.Driver.Destination} fixed {u.Car.Body.Driver.FixedDestination} for {u.Place} from {u.Car.Body.Lane} {u.Car.Body.Driver.Errand?.Now} "))}misses {u.Misses} at {u.Car.Body.Position.X:F0}:{u.Car.Body.Position.Z:F0} {u.Car.Body.Speed:F1} m/s {u.Car.Body.Wait}{Behind(u.Car.Body)}{(u.Car.Loose?" loose":"")} crew {u.Crew.Doing} {u.Crew.Duty}] ");return s;}}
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
        private static readonly TrafficVector Here=new TrafficVector(12,-40);
        private static TrafficVector Kerb(double x,double z){var p=new TrafficVector(x,z);for(int i=0;i<200&&SpatialCity.Curb(p.X,p.Z,out double ox,out double oz)>-1.6;i++)p-=new TrafficVector(ox,oz)*.3;return p;}

        public static void Nothing()=>Seoul(()=>
        {
            var d=new Day(3,Kerb(Here.X,Here.Z));d.Until(20,()=>false);foreach(var s in new[]{CityLife.Service.Police,CityLife.Service.Ambulance,CityLife.Service.Fire,CityLife.Service.Tow})Require(d.Life.Call(s,d.Me)!=null,s+" does not answer");
            Require(d.Until(400,()=>d.Heard(CityLife.Service.Police,CityLife.Word.Nothing)&&d.Heard(CityLife.Service.Ambulance,CityLife.Word.Nothing)&&d.Heard(CityLife.Service.Fire,CityLife.Word.Nothing)&&d.Heard(CityLife.Service.Tow,CityLife.Word.Nothing)),"Not all came: "+d.Story);
            Require(d.Until(500,()=>d.Home),"Not all got home: "+d.Story);d.Fine("FALSE ALARM");
        });
        public static void Hurt()=>Seoul(()=>
        {
            var d=new Day(4,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var p=d.Somebody(170);Require(p!=null,"Nobody about");d.Life.Strike(p,9.5,1400);d.Until(2,()=>false);Require(d.Life.Call(CityLife.Service.Ambulance,p.Position)!=null,"No answer");
            Require(d.Until(420,()=>d.Heard(CityLife.Service.Ambulance,CityLife.Word.Carries)),"Nobody taken along: "+d.Story);Require(p.Led!=null,"Another one: "+d.Story);
            Require(d.Until(420,()=>d.Heard(CityLife.Service.Ambulance,CityLife.Word.Delivered)),"Not in hospital: "+d.Story);Require(p.Hurt==null&&p.Act==CityLife.Act.Away,"Not healed: "+p.Act);Require(d.Until(400,()=>d.Home),"Not home: "+d.Story);d.Fine("HURT");
        });
        public static void Assault()=>Seoul(()=>
        {
            var d=new Day(5,Kerb(Here.X,Here.Z),520);d.Until(20,()=>false);var a=d.Somebody(170);CityLife.Person b=null;for(int i=0;i<120&&b==null;i++){d.Until(1,()=>false);foreach(var q in d.Life.People){if((q.Position-d.Me).Length>250)continue;var me=d.Me;d.Me=q.Position;a=d.Somebody(1);b=a==null?null:d.Somebody(9,a);d.Me=me;if(b!=null)break;}}Require(a!=null&&b!=null&&d.Life.Attacks(a,b),"No quarrel");Require(d.Until(60,()=>d.Life.Assaults>0),"Nobody was knocked down");
            d.Me=Kerb(b.Position.X,b.Position.Z);Require(d.Life.Call(CityLife.Service.Police,b.Position)!=null,"No answer");Require(d.Until(420,()=>d.Heard(CityLife.Service.Police,CityLife.Word.Arrested)),"No arrest: "+d.Story+F($" attacker {(a.Position-b.Position).Length:F0} m away {a.Doing} {a.Act}"));Require(a.Led!=null&&a.Cuffed,"Another one");
            Require(d.Until(500,()=>d.Heard(CityLife.Service.Police,CityLife.Word.Delivered)),"Not at the station: "+d.Story);Require(d.Until(500,()=>d.Home),"Not home: "+d.Story);d.Fine("ASSAULT");
        });
        public static void Crash()=>Seoul(()=>
        {
            var d=new Day(6,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var w=d.Life.World;int lane=d.Street(out double s);
            Require(lane>=0,"No street");var road=w.Network.Lanes[lane];var spot=road.PointAt(s);var way=road.DirectionAt(s);
            // Two that ran into each other, and somebody hurt beside them.
            int first=-1,second=-1;for(int i=0;i<d.Life.Cars.Count;i++){var c=d.Life.Cars[i];if(c.Owned||c.Unit!=null||c.Bus!=null||c==d.Life.Own||c.Loose||c.Fare!=null||(c.Body.Position-spot).Length<150)continue;if(first<0)first=i;else{second=i;break;}}
            Require(d.Until(240,()=>{foreach(var o in w.Vehicles)if(!o.Walker&&(o.Position-spot).Length<13)return false;return true;}),"The street never clears");
            d.Life.Stand(first,spot.X,spot.Z,way.Angle);var next=spot+way*4.9;d.Life.Stand(second,next.X,next.Z,way.Angle+.4);var wrecks=new[]{d.Life.Cars[first],d.Life.Cars[second]};foreach(var c in wrecks)c.Dents.Add((new UnityEngine.Vector3(0,.6f,2),new UnityEngine.Vector3(0,0,-9000)));
            d.Until(4,()=>false);Require(d.Life.Call(CityLife.Service.Police,spot)!=null,"No answer");d.Life.Call(CityLife.Service.Fire,spot);
            Require(d.Until(500,()=>d.Heard(CityLife.Service.Police,CityLife.Word.Directs)),"Nobody directs: "+d.Story);
            Require(d.Until(900,()=>wrecks[0].On!=null||wrecks[1].On!=null),"Not towed: "+d.Story);
            Require(d.Until(900,()=>{int n=0;foreach(var c in wrecks)if((c.Body.Position-spot).Length>60&&c.On==null)n++;return n>=1;}),"Not at the garage: "+d.Story);Require(d.Until(1500,()=>{foreach(var c in wrecks)if((c.Body.Position-spot).Length<60)return false;return true;}),"One is still there: "+d.Story);Require(d.Until(500,()=>d.Home),"Not home: "+d.Story);d.Fine("CRASH");
        });
        // A bad accident of the player: people come and look, one calls, the police take the player, the hurt go to hospital and the wreck is towed away.
        public static void Gather()=>Seoul(()=>
        {
            var d=new Day(9,Kerb(Here.X,Here.Z),900);d.Until(20,()=>false);var life=d.Life;int lane=-1,most=-1;double s=0;foreach(var l in life.World.Network.Lanes){if(l.IsConnector||l.Loops||l.Length<60)continue;var m=l.PointAt(l.Length*.6);if((m-d.Me).Length>330)continue;int n=0;foreach(var q in life.People)if(!q.Within&&q.Doing==CityLife.Doing.Walk&&(q.Position-m).Length<40)n++;if(n>most){most=n;lane=l.Id;s=l.Length*.6;}}
            var road=life.World.Network.Lanes[lane];var spot=road.PointAt(s);var way=road.DirectionAt(s);d.Me=Kerb(spot.X,spot.Z);int pick=-1;
            for(int i=0;i<life.Cars.Count&&pick<0;i++){var c=life.Cars[i];if(!c.Owned&&c.Unit==null&&c.Bus==null&&c!=life.Own&&!c.Loose&&c.Fare==null&&(c.Body.Position-spot).Length>150)pick=i;}
            Require(d.Until(200,()=>{foreach(var o in life.World.Vehicles)if(!o.Walker&&o!=life.Player&&!o.Aside&&(o.Position-spot).Length<11&&Math.Abs(road.Project(o.Position,out double off)-s)<11&&Math.Abs(off)<2)return false;return true;}),"The street never clears");
            life.Player.Position=spot-way*7;life.Player.Heading=way.Angle;life.Stand(pick,spot.X,spot.Z,way.Angle);var wreck=life.Cars[pick];wreck.Dents.Add((new UnityEngine.Vector3(0,.6f,-2),new UnityEngine.Vector3(0,0,14000)));wreck.Trouble=CityLife.Trouble.Waiting;
            var p=d.Somebody(60);Require(p!=null,"Nobody about");life.Strike(p,9.5,1400);life.Harms(null,p,true);
            Require(d.Until(60,()=>life.Gathered>=3),F($"Only {life.Gathered} came to look, {life.Incidents.Count} incidents ")+string.Join("; ",life.Incidents.ConvertAll(life.Bystanders)));Require(d.Until(60,()=>life.Calls119>0),"Nobody calls for help");
            Require(d.Until(420,()=>d.Heard(CityLife.Service.Police,CityLife.Word.HoldsPlayer)),"The player is not held: "+d.Story);var u=life.PlayerHeld;Require(u!=null,"By nobody");d.Until(5,()=>false);life.PlayerSeated=d.Rides=true;
            Require(d.Until(500,()=>{if(life.PlayerHeld!=null)d.Me=u.Car.Body.Position;return d.Heard(CityLife.Service.Police,CityLife.Word.Delivered);}),"Not at the station: "+d.Story);life.PlayerFrees();d.Rides=false;d.Me=Kerb(-215,-150);
            Require(d.Until(600,()=>d.Heard(CityLife.Service.Ambulance,CityLife.Word.Delivered)&&d.Heard(CityLife.Service.Tow,CityLife.Word.Loaded)),"The hurt or the wreck are still there: "+d.Story);Require(d.Until(600,()=>d.Home),"Not home: "+d.Story);
            foreach(var q in life.People)Require(q.Watches==null||life.Incidents.Contains(q.Watches),"Somebody stares for ever");d.Fine(F($"GATHER {life.Gathered} came, {life.Calls119} called"));
        });
        // Only a dent: the other driver gets out. Paid they drive on; without, they call the police.
        public static void Settles()=>Protest(true);
        public static void Refuses()=>Protest(false);
        private static void Protest(bool pays)=>Seoul(()=>
        {
            var d=new Day(10,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var life=d.Life;CityLife.Car hit=null;
            Require(d.Until(150,()=>{foreach(var c in life.Cars)if(!c.Loose&&!c.Owned&&c.Unit==null&&c.Bus==null&&c.Fare==null&&c.Body.Driver!=null&&c.Body.Driver.Errand==null&&(c.Body.Position-d.Me).Length<260&&!life.World.Network.Lanes[c.Body.Lane].IsConnector&&c.Body.LaneDistance>18&&life.World.Network.Lanes[c.Body.Lane].Length-c.Body.LaneDistance>18){hit=c;foreach(var o in life.World.Vehicles)if(o!=c.Body&&!o.Walker&&!o.Aside&&TrafficVector.Dot(o.Forward,c.Body.Forward)>.5&&(o.Position-c.Body.Position).Length<12){hit=null;break;}if(hit!=null)return true;}return false;}),"No car comes by");
            int at=life.Cars.IndexOf(hit);var spot=hit.Body.Position;life.Stand(at,spot.X,spot.Z,hit.Body.Heading);life.Player.Position=spot-hit.Body.Forward*6.2;life.Player.Heading=hit.Body.Heading;hit.Dents.Add((new UnityEngine.Vector3(0,.6f,-2),new UnityEngine.Vector3(0,0,1500)));hit.Trouble=CityLife.Trouble.Standing;d.Me=Kerb(life.Player.Position.X,life.Player.Position.Z);
            Require(d.Until(60,()=>life.Claim!=null),F($"Nobody complains: {life.Incidents.Count} incidents, car {hit.Trouble} rest {hit.Rest:F1} loose {hit.Loose} ")+string.Join("; ",life.Incidents.ConvertAll(life.Bystanders)));var claim=life.Claim;Require(claim.Won>=80000&&claim.Won<=900000,"Asks for "+claim.Won);d.Until(3,()=>false);life.Answers(claim,pays);
            if(pays){Require(d.Until(90,()=>!hit.Loose&&hit.Out==null),"They do not drive on: "+hit.Trouble);Require(life.Calls119==0,"Called the police all the same");d.Until(40,()=>false);Require((hit.Body.Position-spot).Length>15,"Still there");}
            else{Require(d.Until(60,()=>life.Calls119>0),"Nobody calls the police");Require(d.Until(420,()=>d.Heard(CityLife.Service.Police,CityLife.Word.HoldsPlayer)||d.Heard(CityLife.Service.Police,CityLife.Word.Nothing)),"The police never see to it: "+d.Story);if(life.PlayerHeld!=null){var u=life.PlayerHeld;d.Until(5,()=>false);life.PlayerSeated=d.Rides=true;Require(d.Until(500,()=>{if(life.PlayerHeld!=null)d.Me=u.Car.Body.Position;return d.Heard(CityLife.Service.Police,CityLife.Word.Delivered);}),"Not at the station: "+d.Story);life.PlayerFrees();d.Rides=false;d.Me=Kerb(-215,-150);}}
            Require(d.Until(500,()=>d.Home),"Not home: "+d.Story);d.Fine(pays?"SETTLES":"REFUSES");
        });
        public static void PlayerDidIt()=>Seoul(()=>
        {
            var d=new Day(7,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var p=d.Somebody(170);d.Me=p.Position-TrafficVector.FromAngle(p.Heading)*.9;d.Life.Strike(p,5,1400);d.Life.Harmed.Add(new CityLife.Harm{To=p,At=p.Position,When=d.Life.World.Time});
            Require(d.Life.Call(CityLife.Service.Police,p.Position)!=null,"No answer");Require(d.Until(420,()=>d.Heard(CityLife.Service.Police,CityLife.Word.HoldsPlayer)),"Nobody holds the player: "+d.Story);var u=d.Life.PlayerHeld;Require(u!=null,"By nobody");d.Until(5,()=>false);d.Life.PlayerSeated=d.Rides=true;
            Require(d.Until(500,()=>{if(d.Life.PlayerHeld!=null)d.Me=u.Car.Body.Position;return d.Heard(CityLife.Service.Police,CityLife.Word.Delivered);}),"Not at the station: "+d.Story);d.Life.PlayerFrees();d.Rides=false;d.Me=Kerb(-215,-150);Require(d.Until(500,()=>d.Home),"Not home: "+d.Story);d.Fine("PLAYER");
        });
        public static void Taxi()=>Seoul(()=>
        {
            var d=new Day(8,Kerb(Here.X,Here.Z));d.Until(20,()=>false);var cab=d.Life.CallCab(d.Me);Require(cab!=null,"No taxi");Require(d.Until(300,()=>cab.Now==CityLife.Ride.Waits),"The taxi never comes: "+F($"{cab.Now} misses {cab.Misses} at {cab.Car.Body.Position.X:F0}:{cab.Car.Body.Position.Z:F0} {cab.Car.Body.Speed:F1} m/s {cab.Car.Body.Driver.Errand?.Now} {cab.Place}"));double near=(cab.Car.Body.Position-d.Me).Length;Require(near<95,F($"It waits {near:F0} m away"));
            d.Until(3,()=>false);var goal=Kerb(-150,120);Require(d.Life.BoardCab(goal),"Cannot get in");d.Rides=true;Require(d.Until(400,()=>{d.Me=cab.Car.Body.Position;return cab.Now==CityLife.Ride.There;}),"It never arrives: "+F($"{cab.Now} misses {cab.Misses} {cab.Metres:F0} m at {cab.Car.Body.Position.X:F0}:{cab.Car.Body.Position.Z:F0} {cab.Car.Body.Speed:F1} m/s {cab.Car.Body.Driver.Errand?.Now} {cab.Place}"));double off=(cab.Car.Body.Position-goal).Length;Require(off<95,F($"{off:F0} m from the goal"));d.Me=Kerb(cab.Car.Body.Position.X,cab.Car.Body.Position.Z);d.Rides=false;d.Life.LeaveCab();d.Until(20,()=>false);Require(cab.Car.Body.Speed>1||cab.Car.Body.Driver.Errand==null,"The taxi stays");d.Fine("TAXI "+F($"{near:F0} m, goal {off:F0} m"));
        });
        // How long one waits for a taxi and for the own car in many places: most of the time not long, and never for ever.
        private static readonly TrafficVector[] Places={new TrafficVector(12,-40),new TrafficVector(30,20),new TrafficVector(-120,90),new TrafficVector(160,-120),new TrafficVector(-220,-140),new TrafficVector(230,180),new TrafficVector(0,260),new TrafficVector(90,-260)};
        // Who does not want to sit through the ride is there at once, wherever they go, also where others stand already.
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
            string all="";var help=new[]{CityLife.Service.Police,CityLife.Service.Ambulance,CityLife.Service.Fire,CityLife.Service.Tow};for(int i=0;i<East.Length;i++)
            {
                var d=new Day(30+i,Kerb(East[i].X,East[i].Z));d.Life.Player.Position=d.Me;d.Until(15,()=>false);double from=d.Life.World.Time;foreach(var s in help)Require(d.Life.Call(s,d.Me)!=null,s+" does not answer in the east");
                Require(d.Until(600,()=>Array.TrueForAll(help,s=>d.Heard(s,CityLife.Word.Nothing))),"Not all came to "+East[i].X+":"+East[i].Z+": "+d.Story);all+=F($"\n  {East[i].X:F0}:{East[i].Z:F0}");foreach(var t in d.Told)if(t.Word==CityLife.Word.Nothing)all+=F($" {t.From} {t.At-from:F0} s");Require(d.Life.World.Collisions==0,d.Life.World.FirstCollision+" | "+d.Story);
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
        // Broken down, it goes to the garage behind the truck.
        public static void Tow()=>Seoul(()=>
        {
            var d=new Day(8,Kerb(Here.X,Here.Z));d.Until(20,()=>false);int lane=d.Street(out double s_);var place=d.Life.World.Network.Lanes[lane].PointAt(s_);double facing=d.Life.World.Network.Lanes[lane].DirectionAt(s_).Angle;
            var here=d.Life.World.Network.Lanes[lane];d.Life.Player.Position=place;d.Life.Player.Heading=facing;d.Life.Player.Speed=0;var call=d.Life.Call(CityLife.Service.Tow,place,true);bool handed=false;
            Require(d.Until(420,()=>{if(!handed&&d.Heard(CityLife.Service.Tow,CityLife.Word.TakesOwn)){handed=d.Life.Hands(d.Life.Units.Find(u=>u.Case==call),TownFleet.Suv,place,facing);d.Life.Player.Position=new TrafficVector(4000,4000);}return d.Heard(CityLife.Service.Tow,CityLife.Word.Loaded);}),"Not loaded: "+d.Story);
            Require(d.Until(600,()=>d.Heard(CityLife.Service.Tow,CityLife.Word.OwnReady)),"Not at the garage: "+d.Story);d.Life.Returned();Require(d.Until(300,()=>d.Home),"Not home: "+d.Story);d.Fine("TOW");
        });
    }
}
#endif
