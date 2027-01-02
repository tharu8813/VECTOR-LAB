#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The buses keep to their lines, stop where somebody wants on or off, and drive past where nobody does.
    public static class BusChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Buses: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}

        public static void Lines()=>Seoul(()=>
        {
                        var lines=BusStops.Lines;Require(lines.Length==6,F($"{lines.Length} lines: {string.Join(", ",Array.ConvertAll(lines,l=>l.Number+":"+l.Stops.Count))}"));
            foreach(var l in lines)
            {
                // The two that leave the city: to the country with its two villages, the circuit and the proving ground, and to the airport.
                if(l.Stops.Exists(s=>s.Outer))
                {
                    int out_=0,town=0;foreach(var s in l.Stops){if(s.Outer)out_++;else town++;}Require(town>=2&&out_==(l.Number=="51"?8:3)&&l.Length>9000&&l.Length<22000,F($"Line {l.Number}: {town} stops in town, {out_} outside, {l.Length:F0} m"));
                    for(int i=0;i<l.Stops.Count;i++){double d=l.Between(i,(i+1)%l.Stops.Count);Require(d>=150&&d<9000,F($"Line {l.Number}: {d:F0} m after stop {i} {l.Stops[i].Name(false)}"));}continue;
                }
                Require(l.Stops.Count>=4&&l.Length>1500,F($"Line {l.Number}: {l.Stops.Count} stops, {l.Length:F0} m"));
                for(int i=0;i<l.Stops.Count;i++){double d=l.Between(i,(i+1)%l.Stops.Count);Require(d>=150&&d<1400,F($"Line {l.Number}: {d:F0} m after stop {i}"));}
            }
            // They lead to the great station, to the city hall and the palace, to schools and to the underground of both lines.
            string names="";var rails=new HashSet<int>();bool station=false,palace=false,school=false;foreach(var s in BusStops.All)
            {
                names+=" "+s.Name(false)+";";station|=s.Sight?.Id=="Terminal";palace|=s.Sight?.Id=="Palace";foreach(var v in SpatialCityVenues.All)if(SpatialCityVenues.Taught(v.Sort)&&(new TrafficVector(v.Middle.x,v.Middle.z)-s.Kerb).Length<190)school=true;
                foreach(var way in SpatialCityEntrances.Ways)foreach(var e in way.Exits)if((new TrafficVector(e.X,e.Z)-s.Kerb).Length<130)foreach(var c in MetroTrack.At(way.Station))rails.Add(c.Track.Line);
            }
            Require(station&&palace&&school&&rails.Count==2,F($"Station {station}, palace {palace}, school {school}, {rails.Count} lines of the underground:{names}"));Require(Array.Exists(BusStops.All,s=>s.Lines.Count>1),"Nobody can change from one bus to another");
            var life=new CityLife(seed:3){Hour=12};foreach(var s in BusStops.All)
            {
                int seats=0,under=0,outside=0;foreach(var p in s.Spots){if(p.Kind==BusStops.Kind.Seat)seats++;else if(p.Kind==BusStops.Kind.Under)under++;else outside++;Require(SpatialCity.Curb(p.At.X,p.At.Z,out _,out _)<-.2,F($"Stop {s.Id} {s.Name(false)} at {s.Kerb.X:F0} {s.Kerb.Z:F0}: a place on the road, {SpatialCity.Curb(p.At.X,p.At.Z,out _,out _):F2}, spot {p.At.X:F1} {p.At.Z:F1}"));}
                Require(seats>=2&&under>=1&&outside>=3,F($"Stop {s.Id}: {seats} seats, {under} under the roof, {outside} outside"));
                if(s.Outer)Require(OuterLand.Kerb(s.Middle.X,s.Middle.Z,out _,out _)>.5&&Math.Abs(OuterLand.Rise(s.Kerb.X,s.Kerb.Z)-s.Ground)<.5,F($"Stop {s.Name(false)} does not stand beside its road"));var home=life.WalkTo(s.Middle,9000);Require(s.Outer||home!=null&&!double.IsInfinity(life.WalkFar(BusStops.All[0].Middle,home)),F($"Nobody can walk to stop {s.Id}"));
                foreach(var way in SpatialCityEntrances.Ways)foreach(var e in way.Exits){var at=e.At(0,0);Require((new TrafficVector(at.x,at.z)-s.Middle).Length>3.5,F($"Stop {s.Id} stands in an entrance"));}
            }
            Require(life.BusRuns.Count==12,F($"{life.BusRuns.Count} buses"));foreach(var l in lines){int n=0;foreach(var r in life.BusRuns)if(r.Line==l)n++;Require(n==2,F($"Line {l.Number} has {n} buses"));}
            Console.WriteLine(F($"VECTOR LAB BUS LINES PASS | {lines.Length} lines, {BusStops.All.Length} stops, {life.BusRuns.Count} buses, {string.Join(", ",Array.ConvertAll(lines,l=>FormattableString.Invariant($"{l.Number}: {l.Stops.Count} stops {l.Length:F0} m")))} |{names}"));
        });

        public static void Rides()=>Seoul(()=>
        {
            var life=new CityLife(seed:7+(int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int o_)?o_:0)){Hour=14};life.Player.Position=new TrafficVector(45,-20);int right=0,seated=0,stood=0,out_=0,pressed=0;var lane=new int[life.BusRuns.Count];double still=0;const double seconds=600;
            for(int k=0;k<seconds/CityLife.Dt;k++)
            {
                life.Step();for(int i=0;i<lane.Length;i++)
                {
                    var r=life.BusRuns[i];var b=r.Car.Body;still=Math.Max(still,b.StoppedTime);if(b.Lane>=0&&b.Lane!=lane[i]){lane[i]=b.Lane;var l=life.World.Network.Lanes[b.Lane];if(l.IsConnector&&l.Turn==TurnKind.Right)right++;}
                    // Nobody goes through a closed door, and no bus leaves with an open one.
                    Require(r.Car.Loose||b.Speed<.4||r.Front<=.01&&r.Rear<=.01,F($"Bus {i} drives {b.Speed:F1} m/s with an open door"));
                    foreach(var p in r.Aboard){var t=p.Trip;Require(t!=null&&t.Run==r,F($"Somebody in bus {i} without a ride"));if(t.Press>.9)pressed++;if(t.Now==CityLife.BusTrip.Part.Boards&&t.X>.95&&t.X<1.15)Require(r.Front>.5,F($"Through the closed front door of bus {i}"));}
                    Require(r.Aboard.Count<=r.Seats.Length+r.Stands.Length,F($"Bus {i} is too full"));
                }
                if(k%40==0)foreach(var p in life.People){if(p.Trip==null||p.Trip.Now!=CityLife.BusTrip.Part.Waits)continue;if(p.Act==CityLife.Act.Sit)seated++;else if(p.Trip.Stop.Spots.Count>0&&p.Trip.Spot>=0&&p.Trip.Stop.Spots[p.Trip.Spot].Kind==BusStops.Kind.Outside)out_++;else stood++;}
            }
            string what=F($"{life.BusStopsMade} stops, {life.BusStopsSkipped} passed, {life.BusStopsMissed} missed, {life.BusRides} rides, {life.BusBells} bells, {life.BusSprints} ran, {life.BusCaught} caught it, {life.BusLost} did not, {right} right turns, stood {still:F0} s, {life.World.Collisions} touches ")+string.Join(";",life.BusRuns.FindAll(r=>r.Lost!=null&&r.Lost!="").ConvertAll(r=>F($"line {r.Line.Id} at {r.Car.Body.Position.X:F0}:{r.Car.Body.Position.Z:F0}")+r.Lost));
            Require(life.World.Collisions==0,what+" "+life.World.FirstCollision);/* Ten minutes are few: how many stops are missed is watched over half an hour in rides-buses. */Require(life.BusStopsMade>=22&&life.BusRides>=36,what);Require(life.BusStopsMissed<=4&&right<=1,what);
            Require(life.BusBells>=14&&pressed>0,"Nobody rings: "+what);Require(seated>0&&stood>0&&out_>0,F($"Waiting: {seated} sit, {stood} stand under the roof, {out_} outside"));
            Console.WriteLine("VECTOR LAB BUS RIDES PASS | "+what);
        });
        // Whether those who run catch it is a matter of luck and of red lights: two days together.
        public static void Runs()=>Seoul(()=>
        {
            int ran=0,caught=0;string what="";foreach(int seed in new[]{7,8}){var life=new CityLife(seed:seed){Hour=14};life.Player.Position=new TrafficVector(45,-20);for(int k=0;k<420/CityLife.Dt;k++)life.Step();ran+=life.BusSprints;caught+=life.BusCaught;what+=F($"day {seed}: {life.BusSprints} ran, {life.BusCaught} caught it, {life.BusStopsMissed} missed, {life.World.Collisions} touches; ");Require(life.BusStopsMissed<=2&&life.World.Collisions==0,what+life.World.FirstCollision);}
            Require(ran>=8&&caught>=2,"Nobody runs: "+what);Console.WriteLine("VECTOR LAB BUS RUNS PASS | "+what);
        });
        // In the middle of the night hardly anybody waits: they drive past, and still stop for those who ring. Two nights together.
        public static void Nights()=>Seoul(()=>
        {
            int made=0,passed=0;string what="";foreach(int seed in new[]{7,8}){var night=new CityLife(seed:seed){Hour=3};night.Player.Position=new TrafficVector(45,-20);for(int k=0;k<420/CityLife.Dt;k++)night.Step();made+=night.BusStopsMade;passed+=night.BusStopsSkipped;what+=F($"night {seed}: {night.BusStopsMade} stops, {night.BusStopsSkipped} passed, {night.BusStopsMissed} missed; ");Require(night.World.Collisions==0,what+night.World.FirstCollision);}
            Require(passed>=3&&made>=2,what);Console.WriteLine("VECTOR LAB BUS NIGHTS PASS | "+what);
        });
        // As large as a city bus is, and room for everybody in it: nobody sits or stands in a pole, in a door or in each other.
        public static void Size()
        {
            Require(Math.Abs(BusModel.Length-11.5)<.3&&Math.Abs(BusModel.Half*2-2.5)<.05&&Math.Abs(BusModel.High-3.2)<.1,F($"{BusModel.Length} x {BusModel.Half*2} x {BusModel.High} m"));Require(BusModel.Ceiling-BusModel.Raised>1.9,"Nobody can stand at the back");
            Require(Math.Abs(BusStops.Front-(BusModel.FrontFrom+BusModel.FrontTo)*.5)<.01&&Math.Abs(BusStops.Rear-(BusModel.RearFrom+BusModel.RearTo)*.5)<.02,"The stops do not meet the doors");double near=9;
            foreach(var s in BusModel.Stands){foreach(var p in BusModel.Poles)near=Math.Min(near,Math.Sqrt((p.X-s.X)*(p.X-s.X)+(p.Z-s.Z)*(p.Z-s.Z)));foreach(var q in BusModel.Seats)Require(Math.Abs(q.X-s.X)>.44||s.Z-q.Z>.42||q.Z-s.Z>.45,F($"Somebody stands in a seat at {s.X:F2}:{s.Z:F2}"));Require(!BusModel.FrontDoor(s.X,s.Z)&&!BusModel.RearDoor(s.X,s.Z),"Somebody stands in a door");Require(Math.Abs(s.X)<BusModel.Inside-.25,"Somebody stands in the wall");}Require(near>.16,F($"Somebody stands {near:F2} m from a pole"));
            for(int i=0;i<BusModel.Stands.Length;i++)for(int j=0;j<i;j++){var a=BusModel.Stands[i];var b=BusModel.Stands[j];Require(Math.Sqrt((a.X-b.X)*(a.X-b.X)+(a.Z-b.Z)*(a.Z-b.Z))>.42,F($"Two stand at {a.X:F2}:{a.Z:F2}"));}
            for(int i=0;i<BusModel.Seats.Length;i++)for(int j=0;j<i;j++){var a=BusModel.Seats[i];var b=BusModel.Seats[j];Require(Math.Abs(a.X-b.X)>.42||Math.Abs(a.Z-b.Z)>.75,F($"Two seats at {a.X:F2}:{a.Z:F2}"));}
            // The aisle is free all the way.
            foreach(var p in BusModel.Poles)Require(Math.Abs(p.X-BusModel.Aisle)>.34,"A pole in the aisle");Console.WriteLine(F($"VECTOR LAB BUS SIZE PASS | {BusModel.Length} x {BusModel.Half*2} x {BusModel.High} m, {BusModel.Seats.Length} seats, {BusModel.Stands.Length} places to stand, {near:F2} m to the nearest pole"));
        }

        // On foot: all the way along the pavements, or with bus and underground where that is sooner.
        public static void Ways()=>Seoul(()=>
        {
            var life=new CityLife(seed:3){Hour=12};var ways=new FootWays(life){MetroTime=()=>0};var line=new List<TrafficVector>();var legs=new List<FootWays.Leg>();var dice=new TrafficRandom(5);int bus=0,metro=0,walk=0,tried=0,outside=0;double saved=0;
            for(int k=0;k<70;k++)
            {
                var a=BusStops.All[dice.Index(BusStops.All.Length)].At(1.5+dice.Range(0,2),1.6);var b=BusStops.All[dice.Index(BusStops.All.Length)].At(6,1.6);if((a-b).Length<60)continue;
                // From and to the land outside nobody walks: there is always a bus.
                bool open=OuterLand.Beyond(a.X,a.Z),far=OuterLand.Beyond(b.X,b.Z);if(open||far)
                {
                    Require(ways.Find(a,b,true,line,legs),F($"No way with a ride from {a.X:F0} {a.Z:F0} to {b.X:F0} {b.Z:F0}"));Whole(a,b,"ride outside");if(open&&far&&a.X>0==b.X>0)continue;Require(legs.Exists(l=>l.Kind!=FootWays.Kind.Walk),"Nobody walks over the long bridge");Require(!ways.Find(a,b,false,line,legs),"On foot out of the city");outside++;continue;
                }
                tried++;
                Require(ways.Find(a,b,false,line,legs),F($"No way on foot from {a.X:F0} {a.Z:F0} to {b.X:F0} {b.Z:F0}"));Require(legs.Count==1&&legs[0].Kind==FootWays.Kind.Walk,"On foot with a ride");double foot=legs[0].Seconds;Whole(a,b,"walk");
                int road=0;for(int i=0;i+1<line.Count;i++){double d=(line[i+1]-line[i]).Length;for(double s=0;s<d;s+=1){var p=TrafficVector.Lerp(line[i],line[i+1],s/d);if(SpatialCity.Curb(p.X,p.Z,out _,out _)>.3)road++;}}
                Require(road<line.Count*30+60,F($"{road} m on the road"));
                Require(ways.Find(a,b,true,line,legs),"No way with a ride");double all=0;foreach(var l in legs){all+=l.Seconds;if(l.Kind==FootWays.Kind.Bus){bus++;Require(l.Line>=0&&l.Board!=l.Off&&l.Stops>0,"A ride without stops");}else if(l.Kind==FootWays.Kind.Metro)metro++;else walk++;}Whole(a,b,"ride");
                Require(all<=foot+1,F($"{all:F0} s with a ride, {foot:F0} s on foot"));saved+=foot-all;
            }
            void Whole(TrafficVector a,TrafficVector b,string how){Require(line.Count>1&&(line[0]-a).Length<25&&(line[line.Count-1]-b).Length<25,F($"{how}: the line does not reach from one to the other"));int last=0;foreach(var l in legs){Require(l.First==last&&l.Last>=l.First,how+": the parts do not follow each other");last=l.Last;}Require(last==line.Count-1,how+": the parts end before the line");}
            string what=F($"{tried} ways, {walk} parts on foot, {bus} by bus, {metro} by underground, {saved/tried:F0} s sooner than on foot, {outside} from or to the land outside");Require(outside>=8&&tried>=20&&bus>=3&&metro>=3,what);Console.WriteLine("VECTOR LAB FOOT WAYS PASS | "+what);
        });
    }
}
#endif
