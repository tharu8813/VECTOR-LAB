using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What the street makes of an accident or a fight. People turn round, some come nearer and stand about it, one of them looks
    // after whoever lies there, and one takes out a telephone and calls for help. When it was not that bad, the driver of the
    // other car gets out and has it out with the player: paid off they drive on, otherwise they call the police.
    public sealed partial class CityLife
    {
        public sealed class Incident
        {
            public TrafficVector At;public double Since;
            // Whether the player did it, with the car; who was hurt and whose cars were hit.
            public bool ByPlayer;public Person Victim;public readonly List<Car> Struck=new List<Car>();
            // Somebody stands before the player and wants something for the damage: how much.
            public Person Claims;public bool Waiting;public int Won;public bool Settled,Ignored;
            public Person Caller;public bool Called;public Case Case;public int Came;internal bool Heard;
            internal double Next,Ends;internal bool Faced;
        }
        public readonly List<Incident> Incidents=new List<Incident>();
        public sealed partial class Person{public Incident Watches;internal double WatchUntil=-1e9;}
        public sealed partial class Car{internal Incident Event;}
        public int Gathered{get;private set;}public int Calls119{get;private set;}public int Protests{get;private set;}
        private readonly List<IEnumerator<int>> doings=new List<IEnumerator<int>>();
        private void Tells(Word word,Person who,Incident i){if(Notes.Count<64)Notes.Enqueue(new Report(Service.Police,word,i.Case,null,who));}
        private const double Around_=26;

        private Incident Happens(TrafficVector at,bool byPlayer,Person victim,Car car)
        {
            Incident i=null;foreach(var o in Incidents)if((o.At-at).Length<Around_&&World.Time<o.Since+60)i=o;if(i==null){i=new Incident{At=at,Since=World.Time,Ends=World.Time+75};Incidents.Add(i);if(Incidents.Count>12)Closes(Incidents[0]);}
            i.ByPlayer|=byPlayer;if(victim!=null&&(i.Victim==null||(victim.Hurt?.Health??100)<(i.Victim.Hurt?.Health??100)))i.Victim=victim;if(car!=null&&!i.Struck.Contains(car))i.Struck.Add(car);return i;
        }
        private void Closes(Incident i){Incidents.Remove(i);foreach(var p in People)if(p.Watches==i)Leaves_(p);}
        private void Leaves_(Person p){p.Watches=null;p.Sent=false;p.Path.Clear();p.Duty=Duty.None;if(p.Crew==null&&p.Led==null&&!p.Hired&&!Lies(p)&&p.Doing!=Doing.Aboard){p.Doing=Doing.Walk;Settle(p);}}
        private static bool Wreck(Car car){if(car.Crumpled||car.Rig!=null&&!car.Rig.Drivable)return true;if(car.Trouble!=Trouble.Waiting)return false;double all=0;foreach(var dent in car.Dents)all+=dent.Push.magnitude;return all>6000;}
        // So bad that nobody settles it among themselves.
        private bool Severe(Incident i)
        {
            var v=i.Victim;if(v!=null&&v.Hurt!=null&&(v.Hurt.Now>=Wounds.Grade.Middle||Lies(v)&&v.Since>4))return true;foreach(var car in i.Struck)if(car.On==null&&car.Loose&&Wreck(car))return true;return false;
        }
        private bool Over_(Incident i)
        {
            if(i.Case!=null&&i.Case.Open)return false;foreach(var car in i.Struck)if(car.Loose&&car.On==null&&(car.Body.Position-i.At).Length<Around_+10)return World.Time>i.Since+240;return World.Time>i.Ends;
        }
        private void Aftermath()
        {
            for(int k=doings.Count-1;k>=0;k--)if(!doings[k].MoveNext())doings.RemoveAt(k);if(!Now(10)||days==null)return;
            foreach(var car in loose)
            {
                if(car.Event!=null||car.Unit!=null||car.On!=null||car.Hidden||car.Called||car.Trouble==Trouble.None&&!(car.Rest>.5&&car.Dents.Count>0)||car.Rest>30)continue;
                bool mine=(Player.Position-car.Body.Position).Length<car.Body.Length*.5+Player.Length*.5+9;car.Event=Happens(car.Body.Position,mine,null,car);
            }
            foreach(var car in Cars)if(car.Event!=null&&!car.Loose&&!car.Hidden){car.Event=null;}
            for(int k=Incidents.Count-1;k>=0;k--){var i=Incidents[k];if(Over_(i)&&!i.Waiting){Closes(i);continue;}Goes_On(i);}
        }
        // Free to stop and look: on foot, and not in the middle of something that others count on.
        private static bool Curious(Person p)=>p.Cab==null&&!p.Tours&&!p.Within&&p.Doing==Doing.Walk&&p.Act==Act.None&&p.Bike==null&&p.Friend==null&&p.Mate==null&&p.Hurt==null&&p.Ride==null;
        // For whoever wants to know why nobody comes: how many are near, and what keeps them.
        public string Bystanders(Incident i){string why="";int near=0,sees=0,busy=0,street=0,ring=0;foreach(var p in People){if((p.Position-i.At).Length>42||p==i.Victim)continue;near++;if(!Curious(p)){sees++;why+=$" {p.Doing}/{p.Act}{(p.With!=null?"/with":"")}{(p.Mate!=null?"/mate":"")}{(p.Within?"/in":"")}{(p.Bike!=null?"/bike":"")}{(p.Hurt!=null?"/hurt":"")}{(p.Ride!=null?"/ride":"")}{(p.Tours?"/tours":"")}";continue;}if(p.Aids!=null||p.WaitsUntil>World.Time||p.HeldUntil>=0||p.Crew!=null||p.Led!=null||p.Hired||p.WatchUntil>World.Time-60){busy++;continue;}if(InStreet(p)||OnWay(p.Position)){street++;continue;}ring++;}return $"at {i.At.X:F0}:{i.At.Z:F0}, {near} near, {sees} not free ({why}), {busy} busy, {street} in the street, {ring} could, player {(You-i.At).Length:F0} m, bad {Severe(i)}, {World.Time-i.Since:F0} s";}
        // A quarter of a second of it.
        private void Goes_On(Incident i)
        {
            double t=World.Time-i.Since;bool bad=Severe(i);int about=0;foreach(var p in People)if(p.Watches==i){about++;if(World.Time>p.WatchUntil&&p!=i.Caller)Leaves_(p);}
            if(t<1.2)return;
            // Those near by come and look, one after the other; nobody runs into the road for it.
            if(World.Time>i.Next&&about<(bad?9:5)&&(i.At-You).Length<170)
            {
                i.Next=World.Time+duty.Range(.3,1.6);Person best=null;double least=bad?60:34;foreach(var p in People)
                {
                    if(p.Watches!=null||p==i.Victim||p.WatchUntil>World.Time-60||!Curious(p)||p.Aids!=null||p.WaitsUntil>World.Time||p.HeldUntil>=0||p.Crew!=null||p.Led!=null||p.Hired||InStreet(p)||OnWay(p.Position))continue;double d=(p.Position-i.At).Length;if(d<least){least=d;best=p;}
                }
                if(best!=null)Gathers(i,best,about);
            }
            if(i.Caller!=null&&(i.Caller.Watches!=i||Lies(i.Caller)))i.Caller=null;
            // Somebody calls for help. When there is nobody, whoever was hurt does it, once they are on their feet.
            if(!i.Called&&bad&&t>4.5&&i.Case==null)
            {
                foreach(var c in Cases)if(c.Open&&(c.At-i.At).Length<45){i.Case=c;i.Called=true;return;}
                Person who=null;double near=1e9;foreach(var p in People)if(p.Watches==i&&!p.Sent){double d=(p.Position-i.At).Length;if(d<near){near=d;who=p;}}
                if(who==null&&t>14&&i.Victim!=null&&!Lies(i.Victim)&&i.Victim.Led==null&&i.Victim.Act==Act.None&&!i.Victim.Within)who=i.Victim;
                if(who!=null){i.Called=true;i.Caller=who;doings.Add(Calls_On(i,who).GetEnumerator());}
            }
            // Not that bad: the other one has something to say about it.
            if(!bad&&!i.Faced&&i.ByPlayer&&t>2.5)
            {
                Car car=null;foreach(var c in i.Struck)if(c.Loose&&!c.Parked&&!c.Owned&&c.Out==null&&c.Rest>.4&&!c.Left&&c.Body.Driver!=null&&c.Fare==null&&c.Bus==null&&(You-c.Body.Position).Length<30){car=c;break;}
                var v=i.Victim;if(car!=null){Person p=null;foreach(var q in People)if(Spare(q)){p=q;break;}if(p!=null){i.Faced=true;doings.Add(Steps_Out(i,p,car).GetEnumerator());}}
                else if(v!=null&&!Lies(v)&&v.Doing!=Doing.Aboard&&!v.Within&&v.Led==null&&v.Hurt!=null&&(v.Position-You).Length<30){i.Faced=true;v.Hired=true;v.Act=Act.None;doings.Add(Confronts(i,v,null).GetEnumerator());}
            }
        }
        private void Gathers(Incident i,Person p,int number)
        {
            // A place in the ring about it, on the pavement, with a view.
            TrafficVector? pick=null;double best=1e9;for(int k=0;k<20;k++)
            {
                double a=k*Math.PI/10,r=3.6+(k*7+number*3)%5*.75;var at=i.At+TrafficVector.FromAngle(a)*r;if(!Stands(at))at=Pavement(at);if((at-i.At).Length<2.6||(at-i.At).Length>15||!Stands(at)||!OnFoot_(p.Position,at)||OnWay(at))continue;bool taken=false;foreach(var q in People)if(q!=p&&(q.Watches==i||(q.Position-p.Position).SquareLength<400)&&((q.Sent?q.Goto:q.Position)-at).Length<.85)taken=true;
                if(taken)continue;double cost=(at-p.Position).Length+(at-i.At).Length;if(cost<best){best=cost;pick=at;}
            }
            if(pick==null){p.WatchUntil=World.Time;p.Startle(i.At,World.Time);return;}
            Unplan(p);p.Watches=i;p.WatchUntil=World.Time+duty.Range(28,85);p.Startle(i.At,World.Time);Sends(p,pick.Value,(pick.Value-p.Position).Length>8?2.3:1.5,.35);p.Duty=Duty.None;Gathered++;i.Came++;
        }
        private IEnumerable<int> Calls_On(Incident i,Person p)
        {
            bool own=p.Watches!=i;if(own){p.Hired=true;p.Sent=false;}else p.WatchUntil=World.Time+40;p.Duty=Duty.Calls;Tells(Word.Calling,p,i);for(double t=World.Time+6.5;World.Time<t;){if(Lies(p)||p.Led!=null){i.Called=false;if(own)p.Hired=false;yield break;}p.Facing=(i.At-p.Position).Angle;yield return 0;}
            p.Duty=Duty.None;if(own){p.Hired=false;p.WaitsUntil=World.Time+20;}Asks(i);
        }
        private void Asks(Incident i)
        {
            bool hurt=false;foreach(var q in People)hurt|=Injured(q,i.At);bool wreck=false;foreach(var car in i.Struck)wreck|=car.Loose&&car.On==null&&Wreck(car);Calls119++;
            if(i.ByPlayer&&wreck)Harmed.Add(new Harm{At=i.At,When=World.Time,ByCar=true});i.Case=Call(Service.Police,i.At);if(hurt)Call(Service.Ambulance,i.At);if(wreck)Call(Service.Tow,i.At);i.Heard=true;Tells(Word.Witness,i.Caller,i);
        }
        // Out of the car that was hit, a look at the damage, and to the one who did it.
        private IEnumerable<int> Steps_Out(Incident i,Person p,Car car)
        {
            p.Look=car.Who;p.Hired=true;car.Patience=1e9;p.Left=car.Body.Position;foreach(var _ in Exits(p,car))yield return 0;p.Ride=car;
            var at=(i.At-car.Body.Position).Length>.5?i.At:Player.Position;foreach(var _ in Goes_(p,Beside_(at,p.Position,1.4),1.6,.6,8))yield return 0;p.Facing=(car.Body.Position-p.Position).Angle;foreach(var _ in Pause(1.6))yield return 0;
            foreach(var _ in Confronts(i,p,car))yield return 0;
            // Back to the wheel, and on.
            foreach(var _ in Enters(p,car))yield return 0;car.Out=null;Aboard(p);car.Patience=1.5;car.Since=0;if(car.Trouble!=Trouble.Standing&&car.Trouble!=Trouble.None)car.Trouble=Trouble.Standing;
            if(car.Loose&&car.Rig==null)for(double t=World.Time+40;car.Loose&&World.Time<t;){if(Now(20)&&(Player.Position-car.Body.Position).Length>3+car.Body.Length*.5&&World.Resume(car.Body)){car.Loose=false;car.Trouble=Trouble.None;car.Rest=car.Spin=0;}yield return 0;}
        }
        // Before the player: they complain, and wait to hear what the player has to offer.
        private IEnumerable<int> Confronts(Incident i,Person p,Car car)
        {
            p.Hired=true;i.Claims=p;double next=0;for(double t=World.Time+16;World.Time<t;)
            {
                var at=footOut?footAt:Player.Position+Player.Forward.Left*(Player.Width*.5+.8);double d=(at-p.Position).Length;if(d<1.7||(You-i.At).Length>40)break;if(World.Time>next){next=World.Time+1;Sends(p,Beside_(at,p.Position,1.25),2,.4);}yield return 0;
            }
            p.Sent=false;p.Velocity=default;double loss=0;foreach(var dent in car!=null?car.Dents:new List<(UnityEngine.Vector3 At,UnityEngine.Vector3 Push)>())loss+=dent.Push.magnitude;
            i.Won=car!=null?(int)TrafficMath.Clamp(150000+loss*12,150000,900000)/10000*10000:(int)TrafficMath.Clamp(80000+(100-(p.Hurt?.Health??95))*9000,80000,400000)/10000*10000;
            bool there=(You-p.Position).Length<9;if(there){Protests++;i.Waiting=true;Tells(Word.Protests,p,i);double again=World.Time+9;for(double t=World.Time+32;World.Time<t&&!i.Settled&&!i.Ignored&&!Lies(p);){p.Duty=Duty.Protests;p.Facing=(You-p.Position).Angle;if((You-p.Position).Length>16)break;if(World.Time>again){again=World.Time+9;Tells(Word.Protests,p,i);}yield return 0;}i.Waiting=false;p.Duty=Duty.None;}
            if(i.Settled)
            {
                Tells(Word.Settled,p,i);foreach(var h in Harmed)if(h.By==null&&(h.To==p||h.To==null)&&(h.At-i.At).Length<Around_)h.Done=true;foreach(var _ in Pause(1.5))yield return 0;
            }
            else if(!Lies(p))
            {
                // Nothing to be had from that one: the police.
                p.Duty=Duty.Calls;Tells(Word.Calling,p,i);for(double t=World.Time+6;World.Time<t&&!i.Settled;)yield return 0;p.Duty=Duty.None;if(!i.Settled){bool known=false;foreach(var h in Harmed)known|=h.By==null&&!h.Done&&(h.At-i.At).Length<Around_;if(!known)Harmed.Add(new Harm{At=i.At,When=World.Time,ByCar=true});i.Called=true;i.Caller=p;Asks(i);}
                foreach(var _ in Pause(4))yield return 0;
            }
            i.Claims=null;if(car==null){p.Hired=false;p.Sent=false;p.Doing=Doing.Walk;Settle(p);}
        }
        // What the player says to it: here is the money, or go away.
        public void Answers(Incident i,bool pays){if(i==null||!i.Waiting)return;if(pays)i.Settled=true;else i.Ignored=true;}
        public Incident Claim{get{foreach(var i in Incidents)if(i.Waiting)return i;return null;}}
    }
}
