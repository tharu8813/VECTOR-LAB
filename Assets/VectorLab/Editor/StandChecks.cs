#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Taxi stands: where they are, taxis that join behind, move up and leave with somebody from the front, and the player who takes one.
    public static class StandChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Taxi stands: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static readonly int Other=int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int o)?o:0;
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}

        public static void Places()=>Seoul(()=>
        {
            var all=TaxiStands.All;int roofs=0;string text="";foreach(var s in all)
            {
                if(s.Back>0)roofs++;text+=F($"\n{s.Korean} | {s.English} at {s.Kerb.X:F0}:{s.Kerb.Z:F0} roof {s.Back:F1}");
                Require(SpatialCity.BlockAt(s.Wait.X,s.Wait.Z)!=null&&SpatialCity.Curb(s.Wait.X,s.Wait.Z,out _,out _)<-1,"One waits on the pavement"+text);
                foreach(var p in s.Row){double c=SpatialCity.Curb(p.X,p.Z,out _,out _);Require(c>.7&&c<1.7,F($"A place beside the kerb: {c:F2}")+text);foreach(var stop in BusStops.All)Require((stop.Kerb-p).Length>18,"Not at a bus stop"+text);}
                foreach(var q in all)Require(q==s||(q.Kerb-s.Kerb).Length>100,"Two beside each other"+text);
            }
            Console.WriteLine("VECTOR LAB TAXI STANDS | "+all.Length+", "+roofs+" with a roof"+text);
            Require(all.Length>=5&&roofs>=3,all.Length+" stands, "+roofs+" with a roof"+text);
            // Nobody has left a car there.
            var life=new CityLife(150,260,3){Hour=14};Require(life.TaxiRows.Count==all.Length,F($"{life.TaxiRows.Count} of {all.Length} are used")+life.StandsLost);foreach(var c in life.Cars)if(c.Parked)Require(!TaxiStands.Covers(c.Body.Position),"A parked car on a stand");
        });

        public static void Rows()=>Seoul(()=>
        {
            var life=new CityLife(seed:23+Other){Hour=14};life.Player.Position=new TrafficVector(45,-20);double waiting=0,most=0;int ticks=0,full=0;var before=new Dictionary<CityLife.Car,(CityLife.Standing Row,int At)>();int moved=0,joined=0,wrong=0;string first="";
            for(int k=0;k<900/CityLife.Dt;k++)
            {
                life.Step();if(k%20!=0)continue;ticks++;foreach(var r in life.TaxiRows)
                {
                    int n=r.Waiting;waiting+=n;most=Math.Max(most,n);if(n>0)full++;for(int i=0;i<r.In.Length;i++)
                    {
                        var c=r.In[i];if(c==null)continue;if(before.TryGetValue(c,out var was)&&was.Row==r){if(i<was.At)moved++;if(i>was.At){wrong++;first=F($"{i} after {was.At}");}}
                        else if(k>0){joined++;for(int j=i+1;j<r.In.Length;j++)if(r.In[j]!=null){wrong++;first=F($"joined at {i} before {j}");}}before[c]=(r,i);
                    }
                }
                var gone=new List<CityLife.Car>();foreach(var q in before)if(Array.IndexOf(q.Value.Row.In,q.Key)<0)gone.Add(q.Key);foreach(var c in gone)before.Remove(c);
            }
            int stands=life.TaxiRows.Count;string all=F($"{stands} stands in a quarter of an hour: {waiting/ticks/stands:F1} taxis wait on average (most {most}), somebody there {100.0*full/ticks/stands:F0} %, {life.ToStands} joined, {life.FromStands} left with somebody, {moved} moves up, {wrong} out of turn {first}, {life.Fares} rides in all, {life.World.Collisions} touches {life.World.FirstCollision}");
            Console.WriteLine("VECTOR LAB TAXI STANDS | "+all);Require(stands>0&&full>=ticks*stands*.8&&life.FromStands>=stands&&life.ToStands>=stands*.4&&moved>stands&&wrong==0&&life.World.Collisions==0,all);
        });

        // Up to the tower: to the rank at the top, driven all the way and with the way skipped.
        public static void Tower()=>Seoul(()=>
        {
            string all="";foreach(bool skips in new[]{false,true})
            {
                var life=new CityLife(110,120,37+Other){Hour=14};SpatialCityHill.At(SpatialCityHill.Length-2,-1.6,out double hx,out double hz,out _,out _,out _);var goal=new TrafficVector(hx,hz);TrafficVector me=TaxiStands.All[0].Wait;double best=1e9;foreach(var s in TaxiStands.All){double d=(s.Wait-goal).Length;if(d<best){best=d;me=s.Wait;}}
                void Run(double seconds,Func<bool> until){for(int k=0;k<seconds/CityLife.Dt&&!until();k++){if(life.Cab?.Now==CityLife.Ride.Rides)life.InBus(me);else life.OnFoot(me,default);life.Step();while(life.Notes.Count>0)life.Notes.Dequeue();}}
                Run(300,()=>life.StandCab(me)!=null);var car=life.StandCab(me);Require(car!=null,"One waits");life.TakeCab(car);Require(life.BoardCab(goal),"They get in");Run(20,()=>false);if(skips){Run(60,()=>!life.NoRoomAtTop);Require(life.HurryCab(),"Skipped");}double t=life.World.Time;Run(700,()=>life.Cab==null||life.Cab.Now==CityLife.Ride.There);
                Require(life.Cab?.Now==CityLife.Ride.There,F($"There: {life.Cab?.Now} at {car.Body.Position.X:F0}:{car.Body.Position.Z:F0} goal {hx:F0}:{hz:F0}"));double far=(car.Body.Position-goal).Length,high=SpatialCity.Height(car.Body.Position.X,car.Body.Position.Z,out _,out _);all+=F($" {far:F0} m from the goal after {life.World.Time-t:F0} s, {high:F0} m up;");Require(far<90&&high>SpatialCityHill.Top-3,all);life.LeaveCab();Run(90,()=>(car.Body.Position-goal).Length>140);Require(!car.Called&&life.World.Collisions==0,"It drives on: "+life.World.FirstCollision);
            }
            Console.WriteLine("VECTOR LAB TAXI STANDS | tower:"+all);
        });
        // The player at a stand: takes the first one, thinks better of it, takes it after all and rides; and calls one while others wait not far off.
        public static void Player()=>Seoul(()=>
        {
            var life=new CityLife(150,260,31+Other){Hour=14};var r=life.TaxiRows[Other%life.TaxiRows.Count];TrafficVector me=r.At.Wait+r.At.Way*-9;void Run(double seconds,Func<bool> until){for(int k=0;k<seconds/CityLife.Dt&&!until();k++){if(life.Cab?.Now==CityLife.Ride.Rides)life.InBus(me);else life.OnFoot(me,default);life.Step();while(life.Notes.Count>0)life.Notes.Dequeue();}}
            me=r.At.Wait;Run(400,()=>life.StandCab(me)!=null);var car=life.StandCab(me);Require(car!=null&&car==r.In[0],"The first one can be taken at "+r.At.Korean);
            life.TakeCab(car);Require(life.Cab!=null&&life.Cab.Now==CityLife.Ride.Waits&&life.StandCab(me)==null,"It waits for them");Run(20,()=>false);Require(life.Cab?.Car==car&&r.In[0]==car,"It stays while they choose");
            // Never mind: they walk off, and it stays where it is.
            var back=me;me=r.At.At(-20,1.6);Run(3,()=>life.Cab==null);Require(life.Cab==null&&r.In[0]==car&&!car.Called,"It stays at the stand when they walk off");me=back;Run(300,()=>life.StandCab(me)!=null);car=life.StandCab(me);Require(car!=null,"There again");life.TakeCab(car);
            var goal=TaxiStands.All[(r.At.Id+1)%TaxiStands.All.Length].Wait;Require(life.BoardCab(goal),"They get in");Run(60,()=>(car.Body.Position-r.At.Row[0]).Length>25);Require((car.Body.Position-r.At.Row[0]).Length>25&&car.Stand==null,F($"It drives off: {(car.Body.Position-r.At.Row[0]).Length:F0} m, {car.Body.Wait}"));
            var next=r.In[0];Run(1500,()=>life.Cab==null||life.Cab.Now==CityLife.Ride.There);Require(life.Cab?.Now==CityLife.Ride.There&&RideQualityChecks.Gap(car.Body)<1.2,"They arrive at the kerb");double left=(car.Body.Position-goal).Length;life.LeaveCab();
            // Called from not far off: somebody who waits comes, or one that is nearer.
            int came=0,own=0;string text="";for(int k=0;k<3;k++)
            {
                var row=life.TaxiRows[(Other+k+1)%life.TaxiRows.Count];me=row.At.At(-60,2.2);for(int i=0;i<80&&SpatialCity.Curb(me.X,me.Z,out double ox,out double oz)>-1.4;i++)me-=new TrafficVector(ox,oz)*.3;Run(30,()=>false);var cab=life.CallCab(me);if(cab==null)continue;if(cab.Car.Stand!=null)own++;double t=life.World.Time;Run(420,()=>life.Cab==null||life.Cab.Now==CityLife.Ride.Waits);if(life.Cab!=null){came++;text+=F($" {life.World.Time-t:F0} s");}life.LeaveCab();Run(20,()=>false);
            }
            string all=F($"from {r.At.English} to {left:F0} m from the goal; {came} of 3 calls answered after{text}, {own} by one from a stand; {life.World.Collisions} touches {life.World.FirstCollision}");Console.WriteLine("VECTOR LAB TAXI STANDS | "+all);Require(came>=2&&life.World.Collisions==0,all);
        });
    }
}
#endif
