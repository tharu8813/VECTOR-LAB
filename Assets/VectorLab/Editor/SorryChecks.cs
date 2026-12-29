#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Somebody of the town runs into the player: they stop, get out, come and ask, offer something, and drive on in the end; the
    // street is free again. One who drives off does it in full view.
    public static class SorryChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Sorry: "+what);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static readonly int Other=int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int o)?o:0;
        private static readonly bool Loud=Environment.GetEnvironmentVariable("VECTOR_LAB_LOUD")!=null;
        private static void Seoul(Action run){var was=SpatialCity.Current;SpatialCity.Use(SpatialCity.Plan.Seoul);try{run();}finally{SpatialCity.Use(was);}}
        private sealed class Scene
        {
            public readonly CityLife Life;public TrafficVector Me=new TrafficVector(12,-46);public string Story="";public readonly List<CityLife.Word> Told=new List<CityLife.Word>();public bool Rides;
            private double hit;private int touches;public CityLife.Car Car;public double Jump;private readonly Dictionary<CityLife.Person,TrafficVector> was=new Dictionary<CityLife.Person,TrafficVector>();
            public Scene(int seed){Life=new CityLife(150,260,seed+Other){Hour=14};Life.Player.Position=new TrafficVector(4000,4000);Until(25,()=>false);}
            public bool Until(double seconds,Func<bool> done)
            {
                for(int k=0;k<seconds/CityLife.Dt;k++)
                {
                    if(Rides)Life.InBus(Me);else Life.OnFoot(Me,default);Life.Step();while(Life.Notes.Count>0){var n=Life.Notes.Dequeue();Told.Add(n.Word);Story+=F($"{Life.World.Time:F0}s {n.Word}, ");}
                    var p=Life.Sorry?.Who;if(p!=null&&p.Doing!=CityLife.Doing.Aboard){if(was.TryGetValue(p,out var at))Jump=Math.Max(Jump,(p.Position-at).Length/CityLife.Dt);was[p]=p.Position;}else was.Clear();
                    // The blow itself is one of those touches.
                    if(Life.World.Time<hit+3)touches=Life.World.Collisions;
                    if(done())return true;
                }
                return false;
            }
            // A car that drives freely, and the player right before it.
            public void Struck(int weight,Func<CityLife.Car,bool> which=null)
            {
                Require(Until(400,()=>{foreach(var c in Life.Cars){var b=c.Body;if(c.Parked||c.Loose||c.Hidden||c.Owned||c.Unit!=null||c.Fare!=null||c.Called||b.Driver==null||b.Driver.Errand!=null||b.Speed<6||b.Lane<0||Life.World.Network.Lanes[b.Lane].IsConnector||b.LaneDistance<12||Life.World.Network.Lanes[b.Lane].Length-b.LaneDistance<34||(which==null?c.Bus!=null:!which(c))||b.Position.Length>900)continue;Car=c;return true;}return false;}),"Nobody drives by");
                Hit(Car,weight);
            }
            public CityLife.Blame Hit(CityLife.Car car,int weight){hit=Life.World.Time;var b=car.Body;Me=b.Position+b.Forward*(b.Length*.5+.5)-b.Forward.Left*.5;Life.OnFoot(Me,default);var blame=Life.HitsPlayer(weight);Me=Me+b.Forward*Math.Min(5,b.Speed*b.Speed/13+2.5)-b.Forward.Left*.4;return blame;}
            public string State=>Story+F($"| {Life.Sorry?.Who?.Doing} at {((Life.Sorry?.Who?.Position??Me)-Me).Length:F1} m, car {Car?.Body.Speed:F1} m/s loose {Car?.Loose} {Car?.Trouble} {Car?.Body.Wait} stops {Car?.Body.Stops} works {Car?.Body.Works} errand {Car?.Body.Driver?.Errand?.Now} state {Car?.Body.Driver?.State}");
            public void Fine(string what,double within=90)
            {
                var from=Car.Body.Position;Me=new TrafficVector(12,-46);double t=Life.World.Time;Require(Until(within,()=>Life.Sorry==null&&(Car.Body.Position-from).Length>30),"They never drive on: "+State);
                Require(!Car.Body.Stops&&!Car.Body.Works&&Car.Out==null,"Something is left: "+State);Require(Jump<7,F($"The driver jumps, {Jump:F1} m/s: ")+State);Require(Life.World.Collisions==touches,Life.World.FirstCollision+" | "+State);Console.WriteLine(F($"VECTOR LAB SORRY {what} PASS | on again after {Life.World.Time-t:F0} s | {Story}"));
            }
        }
        // They stop within a few metres, get out and come over; the player waves it off, takes the money, or says nothing at all.
        public static void Stops()=>Seoul(()=>
        {
            foreach(var reply in new[]{CityLife.Reply.Forgiven,CityLife.Reply.Paid,CityLife.Reply.None})
            {
                var s=new Scene(20+(int)reply);s.Life.Bolts=false;s.Struck(reply==CityLife.Reply.Paid?1:0);double t=s.Life.World.Time;Require(s.Life.Sorry!=null&&s.Life.Sorry.Car==s.Car,"Nobody feels it");
                Require(s.Until(6,()=>s.Car.Body.Speed<.2),"They do not stop: "+s.State);double stop=s.Life.World.Time-t;s.Life.PlayerLies=true;Require(s.Until(40,()=>s.Told.Contains(CityLife.Word.Cares)),"Nobody comes: "+s.State);double came=s.Life.World.Time-t;Require(came<25,F($"It takes them {came:F0} s to come"));
                s.Until(3,()=>false);Require(!s.Life.Sorry.Waiting,"They ask somebody who lies there");s.Life.PlayerLies=false;Require(s.Until(5,()=>s.Life.Sorry.Waiting),"They say nothing: "+s.State);Require((s.Life.Sorry.Who.Position-s.Me).Length<2.6,"They keep away: "+s.State);
                if(reply!=CityLife.Reply.None){s.Until(2,()=>false);s.Life.Replies(reply);}else Require(s.Until(45,()=>!s.Life.Sorry.Waiting),"They wait for ever: "+s.State);s.Fine(F($"STOPS {reply}, stood after {stop:F1} s, beside the player after {came:F0} s"));
            }
        });
        // To the hospital in the same car, for nothing.
        public static void Ward()=>Seoul(()=>
        {
            var s=new Scene(30);s.Life.Bolts=false;s.Struck(2,c=>CityLife.TakesGuests(c.Model)&&c.Body.Position.Length<500);Require(s.Until(60,()=>s.Life.Sorry!=null&&s.Life.Sorry.Waiting),"Nobody asks: "+s.State);Require(s.Life.Sorry.Drives,"No ride offered");s.Life.Replies(CityLife.Reply.Ward);
            Require(s.Until(60,()=>s.Told.Contains(CityLife.Word.GetIn)),"They do not take anybody along: "+s.State);Require(s.Life.Cab!=null&&s.Life.Cab.Free&&s.Life.Cab.Car==s.Car,"No ride");s.Until(4,()=>false);var goal=new TrafficVector(-260,-160);Require(s.Life.BoardCab(goal),"Cannot get in");s.Rides=true;
            Require(s.Until(700,()=>{s.Me=s.Car.Body.Position;return s.Life.Cab==null||s.Life.Cab.Now==CityLife.Ride.There;}),"Never there: "+s.State+" "+s.Life.Cab?.Now);Require(s.Life.Cab!=null,"Given up: "+s.State);double left=(s.Car.Body.Position-goal).Length;Require(left<120,F($"{left:F0} m away"));s.Rides=false;{var b=s.Car.Body;s.Me=b.Position-b.Forward.Left*(b.Width*.5+1.5);}s.Life.LeaveCab();s.Until(3,()=>false);Require(s.Life.Sorry==null&&!s.Car.Called,"Still at it");s.Fine(F($"WARD, out {left:F0} m away"));
        });
        // One drives off, and people shout after it. And a bus: the driver stays with the passengers but waits.
        public static void Flees()=>Seoul(()=>
        {
            var s=new Scene(40);s.Life.Bolts=true;s.Struck(1,c=>{int n=0;foreach(var p in s.Life.People)if(p.Doing==CityLife.Doing.Walk&&!p.Within&&(p.Position-c.Body.Position).Length<20)n++;return c.Bus==null&&n>3;});Require(s.Life.Sorry.Flees,"Stays");var from=s.Car.Body.Position;Require(s.Until(20,()=>s.Told.Contains(CityLife.Word.Escapes)),"Nobody says so: "+s.State);int shout=0;s.Until(4,()=>{int n=0;foreach(var p in s.Life.People)if(p.Duty==CityLife.Duty.Protests)n++;shout=Math.Max(shout,n);return false;});
            Require(s.Until(25,()=>(s.Car.Body.Position-from).Length>60||s.Car.Body.Wait==WaitReason.Signal),"It does not get away: "+s.State);double factor=s.Car.Body.Driver.Personality.SpeedFactor;s.Until(30,()=>s.Life.Sorry==null);Require(shout>0,"Nobody shouts");Require(s.Life.Sorry==null&&s.Car.Body.Driver.Personality.SpeedFactor<factor,"It rushes for ever");Console.WriteLine(F($"VECTOR LAB SORRY FLEES PASS | {shout} shout | {s.Story}"));
            s=new Scene(41);s.Struck(0,c=>c.Bus!=null);Require(!s.Life.Sorry.Flees,"A bus flees");Require(s.Until(40,()=>s.Life.Sorry.Waiting),"The driver of the bus says nothing: "+s.State);Require(s.Life.Sorry.Who==null,"The driver leaves the passengers");s.Until(2,()=>false);s.Life.Replies(CityLife.Reply.Forgiven);s.Fine("BUS");
        });
        // Struck a second time while lying there: that one waits too, and nobody is left standing.
        public static void Twice()=>Seoul(()=>
        {
            var s=new Scene(50);s.Life.Bolts=false;s.Struck(1);s.Life.PlayerLies=true;var first=s.Car;Require(s.Until(30,()=>s.Told.Contains(CityLife.Word.Cares)),"Nobody comes: "+s.State);CityLife.Car second=null;foreach(var c in s.Life.Cars)if(c!=first&&!c.Parked&&!c.Loose&&!c.Hidden&&c.Bus==null&&c.Unit==null&&c.Body.Driver!=null&&c.Body.Driver.Errand==null&&c.Body.Speed>4&&(second==null||(c.Body.Position-s.Me).Length<(second.Body.Position-s.Me).Length))second=c;
            var me=s.Me;s.Hit(second,1);s.Me=me;Require(s.Life.Sorry.Car==first&&second.Body.Stops,"The second one does not stop");s.Until(5,()=>false);Require(second.Body.Speed<.3,"It rolls on");s.Until(9,()=>false);s.Life.PlayerLies=false;Require(s.Until(8,()=>!second.Body.Stops),"The second one stands for ever");Require(s.Until(12,()=>s.Life.Sorry.Waiting),"The first one says nothing: "+s.State);s.Life.Replies(CityLife.Reply.Forgiven);s.Fine("TWICE");
        });
        // They run into the car of the player, which stands: first with the player in it, then parked and nobody near.
        public static void Dented()=>Seoul(()=>
        {
            foreach(bool parked in new[]{false,true})
            {
                var s=new Scene(parked?61:60);var life=s.Life;int at=-1;
                Require(s.Until(400,()=>{for(int i=0;i<life.Cars.Count;i++){var c=life.Cars[i];var b=c.Body;if(c.Parked||c.Loose||c.Hidden||c.Owned||c.Unit!=null||c.Fare!=null||c.Bus!=null||b.Driver==null||b.Driver.Errand!=null||b.Speed<7||b.Lane<0||life.World.Network.Lanes[b.Lane].IsConnector||b.LaneDistance<18||life.World.Network.Lanes[b.Lane].Length-b.LaneDistance<34||b.Position.Length>900)continue;at=i;return true;}return false;}),"Nobody drives by");
                var car=s.Car=life.Cars[at];var way=car.Body.Forward;double speed=car.Body.Speed;life.Player.Position=car.Body.Position+way*(car.Body.Length*.5+life.Player.Length*.5+.4);life.Player.Heading=car.Body.Heading;life.Player.Speed=0;s.Me=parked?new TrafficVector(12,-46):life.Player.Position+way.Left*-2.6;
                life.Stand(at,car.Body.Position.X,car.Body.Position.Z,car.Body.Heading,speed);car.Dents.Add((new UnityEngine.Vector3(0,.6f,2),new UnityEngine.Vector3(0,0,-1500)));car.Trouble=CityLife.Trouble.Standing;
                Require(s.Until(15,()=>life.Sorry!=null),"Nobody feels it: "+s.State);Require(life.Claim==null&&!life.Sorry.OnFoot,"They want money");
                if(parked){Require(s.Until(70,()=>s.Told.Contains(CityLife.Word.Insured)),"No note: "+s.State);}else{Require(s.Until(60,()=>life.Sorry!=null&&life.Sorry.Waiting),"They say nothing: "+s.State);Require(life.Sorry.Won>=150000,"Nothing offered");life.Replies(CityLife.Reply.Paid);}
                Require(!s.Told.Contains(CityLife.Word.Protests),"They complain");s.Fine(parked?"PARKED CAR":"THEIR FAULT",120);
            }
        });
    }
}
#endif
