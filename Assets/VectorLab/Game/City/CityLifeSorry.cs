using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Somebody of the town has run into the player, on foot or in their car, and it was not the player's doing. They stop, get out,
    // come over and ask how it is, and offer money or, when it was bad, to drive them to the hospital. Once in a while one drives off
    // instead, with people shouting after them.
    public sealed partial class CityLife
    {
        public enum Reply { None, Forgiven, Paid, Ward }
        public sealed class Blame
        {
            public Car Car;public Person Who;
            // Hurt on foot, or only their car; 0 a bump, 1 lightly hurt, 2 worse.
            public bool OnFoot;public int Weight;
            // What they offer, whether they stand there and wait for a word, whether they can take somebody along, and whether they drive off.
            public int Won;public bool Waiting,Drives,Flees;public Reply Reply;public double Since;
            // The player is not with their parked car: a note behind the wiper.
            internal bool Note;
        }
        public Blame Sorry{get;private set;}
        // While the player lies there nobody asks them anything; set by the game.
        public bool PlayerLies;
        public int Hits{get;private set;}public int Escapes{get;private set;}
        // For checks: the next one drives off, or does not.
        public bool? Bolts;
        private IEnumerator<int> sorry;
        private readonly List<(Car Car,double Until)> braked=new List<(Car,double)>();
        private static double Outside(TrafficVehicle b,TrafficVector p){var to=p-b.Position;double x=Math.Max(0,Math.Abs(TrafficVector.Dot(to,b.Forward))-b.Length*.5),y=Math.Max(0,Math.Abs(TrafficVector.Cross(b.Forward,to))-b.Width*.5);return Math.Sqrt(x*x+y*y);}

        // The player on foot was struck by a car of the town, that hard. Weight: 0 to 2.
        public Blame HitsPlayer(int weight)
        {
            Car car=null;double least=2.2;foreach(var c in Cars){if(c.Hidden||c.Parked||c==Own||c.Body.External&&!c.Loose)continue;double d=Outside(c.Body,You)-Math.Min(1,c.Body.Speed*.1);if(d<least){least=d;car=c;}}
            if(car==null||Outside(Player,You)<.5&&Player.Speed>.5)return null;Hits++;
            // Struck again while the first one is there already: this one only stops and lets them get up.
            if(Sorry!=null){if(Sorry.Car!=car&&!car.Loose){car.Body.Stops=true;braked.Add((car,World.Time+9));}return null;}
            return Begins_(car,true,weight,weight==0?100000:weight==1?300000:900000);
        }
        private Blame Begins_(Car car,bool onFoot,int weight,int won)
        {
            var b=new Blame{Car=car,OnFoot=onFoot,Weight=weight,Won=won,Since=World.Time};bool plain=car.Bus==null&&car.Unit==null&&!car.Called&&car.Fare==null&&!car.Loose&&car.Body.Driver!=null;
            // Few drive off, and nobody who carries people or works for somebody.
            b.Note=!onFoot&&footOut&&(You-Player.Position).Length>25;b.Flees=onFoot&&plain&&(Bolts??duty!=null&&duty.Next()<.07);b.Drives=onFoot&&plain&&weight>0&&TakesGuests(car.Model)&&SpatialCityVenues.All!=null;Sorry=b;sorry=(b.Flees?Bolts_(b):Regrets(b)).GetEnumerator();return b;
        }
        public void Replies(Reply reply){if(Sorry!=null&&Sorry.Waiting)Sorry.Reply=reply;}
        private void Tells(Word word,Person who=null){if(Notes.Count<64)Notes.Enqueue(new Report(word,null,null,who));}
        private void Regret()
        {
            for(int i=braked.Count-1;i>=0;i--)if(World.Time>braked[i].Until&&(!PlayerLies||World.Time>braked[i].Until+20)){braked[i].Car.Body.Stops=false;braked.RemoveAt(i);}
            if(sorry!=null&&!sorry.MoveNext())sorry=null;
        }
        private Person Driver_(Car car){if(car.Bus!=null||car.Unit!=null)return null;foreach(var p in People)if(Spare(p)){p.Look=car.Who;return p;}var idle=Idle__();if(idle==null)return null;Unplan(idle);if(idle.Act!=Act.None)End(idle);Aboard(idle);idle.Look=car.Who;idle.Even=true;return idle;}
        private Person Idle__(){foreach(var p in People)if(Hails_(p)&&p.Slot<0&&Unseen(p.Position,Seen)&&OutOfSight(p.Position))return p;return null;}
        // Those about: they come and look after the player.
        private void Alarm(Blame b){if(days!=null&&duty!=null)Happens(You,false,null,null);foreach(var p in People)if((p.Position-You).Length<24)p.Startle(You,World.Time);}
        private IEnumerable<int> Regrets(Blame b)
        {
            var car=b.Car;var body=car.Body;Person p=null;bool wheel=car.Bus==null&&car.Unit==null;
            if(!car.Loose){body.Stops=true;for(double t=World.Time+7;World.Time<t&&body.Speed>.15&&!car.Loose;)yield return 0;}
            else for(double t=World.Time+9;World.Time<t&&car.Rest<.4;)yield return 0;
            Alarm(b);body.Works=true;foreach(var _ in Pause(.9))yield return 0;
            // Too far down the street already, or the player is not there any more.
            if(b.Note||(You-body.Position).Length<70)
            {
                if(wheel&&!car.Crumpled)p=Driver_(car);if(p!=null)
                {
                    b.Who=p;p.Hired=true;p.Sent=false;p.Left=body.Position;car.Patience=1e9;foreach(var _ in Exits(p,car))yield return 0;p.Ride=car;
                    for(double t=World.Time+35,next=0;World.Time<t&&!Lies(p);){double d=(You-p.Position).Length;if(b.Note)d=(Near__(p)-p.Position).Length;if(d<1.75||d>60)break;if(World.Time>next){next=World.Time+1;Sends(p,Beside_(Near__(p),p.Position,1.3),b.Weight>0?2.6:1.9,.4);}yield return 0;}
                    p.Sent=false;p.Velocity=default;
                }
                if(b.Note){if(p!=null){p.Facing=(Player.Position-p.Position).Angle;p.Duty=Duty.Works;foreach(var _ in Pause(4))yield return 0;p.Duty=Duty.None;}b.Reply=Reply.Paid;Tells(Word.Insured,p);}
                else if(p!=null)Tells(Word.Cares,p);
                // First they have to be up again. Whoever is carried off to the hospital is far away then.
                for(double t=World.Time+30;World.Time<t&&PlayerLies&&(You-body.Position).Length<90;){if(p!=null)p.Facing=(You-p.Position).Angle;yield return 0;}
                double reach=p==null?16:9;if(!b.Note&&(You-(p?.Position??body.Position)).Length<reach&&!PlayerLies)
                {
                    b.Waiting=true;Tells(Word.Sorry,p);for(double t=World.Time+40;World.Time<t&&b.Reply==Reply.None&&(p==null||!Lies(p));)
                    {
                        // Knocked down again meanwhile: first they get up.
                        b.Waiting=!PlayerLies;if(PlayerLies)t=Math.Max(t,World.Time+20);if(p!=null){p.Facing=(You-p.Position).Angle;p.Duty=(int)(World.Time*.5)%3==0?Duty.Protests:Duty.None;}if((You-(p?.Position??body.Position)).Length>reach+8)break;yield return 0;}
                    b.Waiting=false;if(p!=null)p.Duty=Duty.None;if(b.Reply!=Reply.None)Tells(Word.Thanks,p);foreach(var _ in Pause(.8))yield return 0;
                }
            }
            if(p!=null)
            {
                foreach(var _ in Enters(p,car))yield return 0;car.Out=null;Aboard(p);p.Hired=false;car.Patience=1.5;car.Since=0;if(car.Trouble!=Trouble.None)car.Trouble=Trouble.Standing;
            }
            if(b.Reply==Reply.Ward&&!car.Loose)
            {
                // They wait at the wheel until the player has got in behind.
                if(Cab!=null)LeaveCab();car.Called=true;var trip=Cab=new Trip_{Car=car,At=You,Since=World.Time,Now=Ride.Waits,Until=World.Time+90,Free=true,Turned=body.Driver.Turned};Tells(Word.GetIn);while(Cab==trip&&trip.Now==Ride.Waits&&!car.Loose)yield return 0;
            }
            body.Stops=body.Works=false;Sorry=null;
            // Close behind the car they ran into: once the player had time to drive on they find their own way round it.
            if(car.Loose&&car.Rig==null)for(double t=World.Time+60,late=World.Time+6;car.Loose&&World.Time<t;){
                bool far=(Player.Position-body.Position).Length>3+body.Length*.5+(World.Time>late?1.5:0);if(World.Time>late&&!far){bool room=true;foreach(var o in World.Vehicles)if(o!=body&&o!=Player){var to=o.Position-body.Position;double behind=-TrafficVector.Dot(to,body.Forward);if(behind>0&&behind<(o.Length+body.Length)*.5+1.2&&Math.Abs(TrafficVector.Cross(body.Forward,to))<(o.Width+body.Width)*.5+.3)room=false;}car.Velocity=default;car.Before=body.Position;if(room)body.Position-=body.Forward*(1.1*Dt);yield return 0;continue;}
                car.Velocity=default;body.Speed=0;if(Now(20)&&far&&World.Resume(body)){car.Loose=false;car.Trouble=Trouble.None;car.Rest=car.Spin=0;}yield return 0;}
        }
        // Beside the player, or beside the door of their car when they sit in it.
        private TrafficVector Near__(Person p)=>footOut&&(Sorry==null||!Sorry.Note)?footAt:Player.Position+Player.Forward.Left*(Player.Width*.5+.8);
        // A moment's hesitation, and away. Everybody sees it.
        private IEnumerable<int> Bolts_(Blame b)
        {
            var car=b.Car;var body=car.Body;var who=body.Driver.Personality;body.Stops=true;for(double t=World.Time+4;World.Time<t&&body.Speed>.3&&!car.Loose;)yield return 0;foreach(var _ in Pause(1.3))yield return 0;Alarm(b);Escapes++;
            double pace=who.SpeedFactor,haste=who.Acceleration,gap=who.TimeGap;body.Stops=false;who.SpeedFactor=1.45;who.Acceleration=3.2;who.TimeGap=.9;Tells(Word.Escapes);
            // Those near by shout and point after it.
            var shout=new List<Person>();foreach(var p in People)if(shout.Count<4&&(p.Position-You).Length<26&&Curious(p)&&!InStreet(p)&&!OnWay(p.Position)&&p.Crew==null&&!p.Hired&&p.Watches==null&&p.Aids==null){shout.Add(p);Unplan(p);p.Hired=true;p.Sent=false;}
            for(double t=World.Time+5.5;World.Time<t;){foreach(var p in shout)if(!Lies(p)){p.Facing=(body.Position-p.Position).Angle;p.Duty=Duty.Protests;}yield return 0;}
            foreach(var p in shout){p.Duty=Duty.None;p.Hired=false;p.Sent=false;p.Path.Clear();if(!Lies(p)&&p.Doing!=Doing.Aboard){p.Doing=Doing.Walk;Settle(p);}}
            foreach(var _ in Pause(20))yield return 0;who.SpeedFactor=pace;who.Acceleration=haste;who.TimeGap=gap;Sorry=null;
        }
        // Who ran into whom: true when the other came towards the player's car faster than the player towards them.
        private bool AtFault_(Car car,double speed)
        {
            if((Player.Position-car.Body.Position).Length>(Player.Length+car.Body.Length)*.5+2)return false;var way=(Player.Position-car.Body.Position).Normalized;double they=TrafficVector.Dot(car.Body.Forward*speed,way),mine=TrafficVector.Dot(Player.Forward*(Player.Speed-reverseSpeed),way*-1);return they>1&&they>mine+.8;
        }
    }
}
