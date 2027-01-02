using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // What people do in a station beside riding: tickets and cards, questions, a toilet, something to eat, and waiting for the
    // train on their feet or on a bench, alone or with somebody. Each has a few errands in mind and finds the way from one to the
    // next through the free room; where they go is settled only when they set out, by what is free then.
    public sealed partial class MetroLife
    {
        public enum Does { Nothing, Ticket, TopUp, Ask, Toilet, Wash, Order, Fetch, Meal, Coffee, Browse, Pay, Cash, Locker, Map, Bench, Tap, Stands,
            // Parts of the way.
            GateIn, Down, Off, Climb, GateOut, Street, Beside }
        public enum Holds { Nothing, Bag, Cup }
        internal struct Leg{public double X,Z,Pace,Stay,Face;public Does Do;public MetroWays.Place Chair;public Leg(double x,double z,double pace){X=x;Z=z;Pace=pace;Stay=Face=0;Do=Does.Nothing;Chair=null;}}
        internal struct Task{public Does Do;public int Arg;public double X,Z;public Task(Does what,int arg=-1,double x=0,double z=0){Do=what;Arg=arg;X=x;Z=z;}}
        // How often each has been done, for the checks.
        public readonly Dictionary<Does,int> Done=new Dictionary<Does,int>();
        public int Together_,Lines;
        private readonly MetroWays[] storeys;
        private readonly List<(double X,double Z)> bends=new List<(double,double)>();
        private MetroWays Storey(Rider p)=>storeys[p.Stop*Storeys+p.Level];
        private double Some(double least,double most)=>least+dice.NextDouble()*(most-least);

        // ---- Coming and going ----

        // Those in the hall the player is in are more than elsewhere: whoever is nowhere at the moment may come in there.
        private void Appear(Rider p,double dt)
        {
            if((p.Rest-=dt)>0)return;
            if(p.Lead!=null)
            {
                // A few steps behind the one they came with.
                if(p.Lead.Now!=State.Enter||p.Lead.Stop!=p.Stop){Part(p);p.Rest=3;return;}Enter(p,p.Lead.Exit);return;
            }
            if(PlayerIn&&!PlayerAboard&&p.Stop!=PlayerStop&&here[PlayerStop*Storeys].Count<Most&&dice.NextDouble()<(here[PlayerStop*Storeys].Count<Most/2?.95:.6))p.Stop=PlayerStop;
            var exits=Ways(p.Stop).Exits;var exit=exits[dice.Next(exits.Count)];if(Seen(p.Stop,exit)){p.Rest=1.5;return;}
            Choose(p);Gather(p,exit);Enter(p,exit);Outward(p);
        }
        // Never out of nothing before the eyes of the player — neither inside the station nor from the street above.
        private bool Seen(int stop,SpatialCityEntrances.Entrance exit)
        {
            if(PlayerOnStreet)
            {
                double dx=exit.X-PlayerWorldX,dz=exit.Z-PlayerWorldZ;
                if(dx*dx+dz*dz<48*48)return true;
            }
            if(!PlayerIn||PlayerAboard||PlayerStop!=stop||PlayerLevel!=0)return false;
            var top=Ways(stop).WayIn(exit,.62f)[0];double x=top.x-PlayerX,z=top.z-PlayerZ;return x*x+z*z<13*13;
        }
        // Some come with somebody, a few are three.
        private void Gather(Rider p,SpatialCityEntrances.Entrance exit)
        {
            foreach(var q in p.Friends)q.Lead=null;p.Friends.Clear();double k=dice.NextDouble();int more=k<.08?2:k<.42?1:0;foreach(var q in People)
            {
                if(more==0)break;if(q==p||q.Now!=State.Gone||q.Goal<0||q.Lead!=null||q.Friends.Count>0||q.Stop!=p.Stop&&dice.Next(3)>0)continue;more--;q.Lead=p;p.Friends.Add(q);q.Stop=p.Stop;q.Call=p.Call;q.Goal=p.Goal;q.Rest=.95*p.Friends.Count+dice.NextDouble()*.2;q.Pace=p.Pace+.02;q.Exit=exit;q.Lean=p.Friends.Count==1?.34:0;p.Lean=-.34;q.Tasks.Clear();
            }
        }
        private void Part(Rider p)
        {
            if(p.Lead!=null){p.Lead.Friends.Remove(p);p.Lead=null;}
            if(p.Friends.Count==0)return;var first=p.Friends[0];p.Friends.RemoveAt(0);first.Lead=null;foreach(var q in p.Friends){q.Lead=first;first.Friends.Add(q);}p.Friends.Clear();
        }
        private void Enter(Rider p,SpatialCityEntrances.Entrance exit,int from=1)
        {
            var way=Ways(p.Stop).WayIn(exit,p.Lead!=null?.25f:.75f);p.Exit=exit;p.Aboard=false;p.Level=0;p.OnStairs=false;p.Seat=0;p.Hand=Holds.Nothing;p.Until=p.Patience=0;p.Tries=0;Leave(p);p.X=way[from-1].x;p.Z=way[from-1].z;p.Heading=Math.Atan2(way[from].z-way[from-1].z,way[from].x-way[from-1].x);p.Speed=p.Pace*.8;p.Now=State.Enter;p.Way.Clear();for(int i=from;i<way.Count;i++)p.Way.Add(new Leg(way[i].x,way[i].z,p.Pace));
        }
        // Somebody from the street has come to the foot of the first stairs of a stop.
        public void Arrive(int stop,int look)
        {
            Rider pick=null;
            foreach(var p in People){if(p.Now==State.Gone&&p.Goal>=0&&p.Lead==null&&p.Friends.Count==0){pick=p;break;}}
            if(pick==null)foreach(var p in People){if(!p.Aboard&&p.Goal>=0&&p.Lead==null&&p.Friends.Count==0&&p.Stop!=stop&&(!PlayerIn||p.Stop!=PlayerStop)){Leave(p);pick=p;break;}}
            if(pick==null)return;
            pick.Look=look;pick.Stop=stop;Choose(pick);pick.Tasks.Clear();Enter(pick,Ways(stop).Exits[0],4);Outward(pick);
        }
        // As if all had gone on for a while already: people at their errands, on the benches and on the way.
        private void Fill(double time)
        {
            foreach(var p in People)
            {
                if(p.Aboard||p.Now!=State.Gone||p.Lead!=null||p.Friends.Count>0||dice.Next(100)<18)continue;var exits=Ways(p.Stop).Exits;var exit=exits[dice.Next(exits.Count)];Gather(p,exit);if(dice.Next(100)<42)
                {
                    // Still on the stairs or in the passages.
                    int done=-1;var them=new List<Rider>{p};them.AddRange(p.Friends);foreach(var q in them){Enter(q,exit);if(done<0)done=dice.Next(q.Way.Count);if(done>0){var from=q.Way[done-1];var next=q.Way[done];double u=q==p?Some(.1,.9):Math.Max(0,(them[0].X-from.X)*(next.X-from.X)+(them[0].Z-from.Z)*(next.Z-from.Z)>0?.05:0);q.X=from.X+(next.X-from.X)*u;q.Z=from.Z+(next.Z-from.Z)*u;q.Heading=Math.Atan2(next.Z-from.Z,next.X-from.X);q.Way.RemoveRange(0,done);}here[q.Stop*Storeys].Add(q);}
                    Outward(p);continue;
                }
                foreach(var q in p.Friends){Enter(q,exit);q.Way.Clear();}Enter(p,exit);p.Way.Clear();Outward(p);int skip=dice.Next(3)==0?dice.Next(p.Tasks.Count+1):0;
                var all=new List<Rider>{p};all.AddRange(p.Friends);if(skip>=p.Tasks.Count-1)
                {
                    foreach(var q in all){q.Tasks.Clear();q.Level=q.Call.Level;q.X=Some(4,platform-4);q.Z=2.6;Pause(q);Skip(q);here[q.Stop*Storeys+q.Level].Add(q);}continue;
                }
                p.Tasks.RemoveRange(0,skip);foreach(var q in all){q.X=Some(12,24);q.Z=Some(2,6);here[q.Stop*Storeys].Add(q);}Begin(p);Skip(p);foreach(var q in p.Friends)if(q.Tasks.Count>0){Begin(q);Skip(q);}
            }
        }
        // To the place itself, without the way there.
        private void Skip(Rider p)
        {
            int k=p.Way.FindIndex(w=>w.Stay>0);if(k<0)k=p.Way.Count-1;if(k<0)return;var to=p.Way[k];if(p.Level==0&&(to.Do==Does.Tap||to.X<ShopRooms.GateX+1)){p.Way.RemoveRange(1,Math.Max(0,0));return;}
            p.X=to.X;p.Z=to.Z;p.Heading=to.Face;p.Speed=0;p.Way.RemoveRange(0,k);
        }

        // ---- What they have in mind ----

        private static readonly (Does What,int In,int Out)[] wishes={(Does.Ticket,46,0),(Does.TopUp,42,9),(Does.Meal,16,20),(Does.Coffee,14,16),(Does.Browse,12,14),(Does.Pay,7,9),(Does.Toilet,17,18),(Does.Ask,25,24),(Does.Map,8,9),(Does.Cash,5,4),(Does.Locker,4,5),(Does.Bench,8,4)};
        private readonly List<Does> mind=new List<Does>();
        private void Wish(int many,bool inwards)
        {
            mind.Clear();for(int i=0;i<many;i++)
            {
                double all=0;var pick=Does.Nothing;foreach(var w in wishes){int weight=inwards?w.In:w.Out;if(weight==0||mind.Contains(w.What)||w.What==Does.TopUp&&mind.Contains(Does.Ticket)||w.What==Does.Ticket&&mind.Contains(Does.TopUp)||w.What==Does.Coffee&&mind.Contains(Does.Meal)&&dice.Next(3)>0)continue;all+=weight;if(dice.NextDouble()*all<weight)pick=w.What;}
                if(pick!=Does.Nothing)mind.Add(pick);
            }
            // The ticket comes last before the gates.
            int t=mind.FindIndex(m=>m==Does.Ticket||m==Does.TopUp);if(inwards&&t>=0){var m=mind[t];mind.RemoveAt(t);mind.Add(m);}
        }
        private void Plan(Rider p)
        {
            foreach(var m in mind)switch(m)
            {
                case Does.Meal:p.Tasks.Add(new Task(Does.Order,3));p.Tasks.Add(new Task(Does.Fetch,3));p.Tasks.Add(new Task(Does.Meal,3));break;
                case Does.Coffee:p.Tasks.Add(new Task(Does.Order,2));p.Tasks.Add(new Task(Does.Fetch,2));p.Tasks.Add(new Task(Does.Coffee,2));break;
                case Does.Browse:for(int i=1+dice.Next(3);i>0;i--)p.Tasks.Add(new Task(Does.Browse,0));p.Tasks.Add(new Task(Does.Pay,0));break;
                case Does.Pay:p.Tasks.Add(new Task(Does.Pay,1));break;
                case Does.Toilet:p.Tasks.Add(new Task(Does.Toilet));p.Tasks.Add(new Task(Does.Wash));break;
                default:p.Tasks.Add(new Task(m));break;
            }
        }
        // To the trains, and before that whatever is on the mind.
        private void Outward(Rider p){double k=dice.NextDouble();Wish(k<.16?0:k<.62?1:k<.90?2:3,true);Plan(p);p.Tasks.Add(new Task(Does.GateIn));for(int i=0;i<p.Call.Level;i++)p.Tasks.Add(new Task(Does.Down));}
        // Off the train of one line and on with the other, where both of them stop; those who are out with somebody stay together.
        private bool Change(Rider p)
        {
            if(!MetroLine.Changes(p.Stop)||p.Lead!=null||p.Friends.Count>0||dice.Next(100)>=45)return false;var other=new List<MetroCall>();foreach(var c in Calls[p.Stop])if(c.Track.Line!=p.Call.Track.Line)other.Add(c);if(other.Count==0)return false;
            p.Tasks.Clear();p.Chats=false;Own(p,new Task(Does.Off));int from=p.Level;p.Call=other[dice.Next(other.Count)];p.Goal=Other(p.Call);for(int i=from;i<p.Call.Level;i++)p.Tasks.Add(new Task(Does.Down));for(int i=from;i>p.Call.Level;i--)p.Tasks.Add(new Task(Does.Climb));p.Now=State.Enter;Changed++;return true;
        }
        // Off the train and out into the street. Friends do as the first of them does.
        private void Homeward(Rider p)
        {
            p.Tasks.Clear();p.Chats=false;if(p.Lead!=null){if(p.Lead.Goal!=p.Goal||p.Lead.Now!=State.Leave&&p.Lead.Now!=State.Alight||(p.Lead.Aboard?(p.Lead.Goal>=0?On(p.Lead.Train).Calls[p.Lead.Goal].Station:p.Lead.Stop):p.Lead.Stop)!=p.Stop)Part(p);else{Own(p,new Task(Does.Off));return;}}
            var exits=Ways(p.Stop).Exits;p.Exit=exits[dice.Next(exits.Count)];Own(p,new Task(Does.Off));for(int i=0;i<p.Level;i++)p.Tasks.Add(new Task(Does.Climb));p.Tasks.Add(new Task(Does.GateOut));double k=dice.NextDouble();Wish(k<.40?0:k<.80?1:2,false);Plan(p);p.Tasks.Add(new Task(Does.Street));
        }
        private void Own(Rider p,Task t){p.Tasks.Insert(0,t);Begin(p);}

        // ---- One thing after the other ----

        private void Errands(Rider p,double dt)
        {
            if(!Walk(p,dt))return;if(p.At!=Does.Nothing||p.Claim!=null)Leave(p);
            if(p.Until>0){p.Until=0;Up?.Invoke(p.Stop,p.X,p.Z,p.Heading,p.Look);Part(p);p.Now=State.Gone;p.Rest=2+dice.NextDouble()*20;p.Tasks.Clear();p.Look+=11;return;}
            if(p.Tasks.Count>0)
            {
                // The others are still on their way or at something: a moment.
                if(p.Friends.Count>0&&(p.Patience+=dt)<9)foreach(var q in p.Friends){if(q.Now==State.Gone&&q.Rest>2)continue;bool busy=q.At!=Does.Nothing&&q.At!=Does.Stands||q.Tasks.Count>0,far=q.Now!=p.Now||q.Level!=p.Level||Math.Abs(q.X-p.X)+Math.Abs(q.Z-p.Z)>4.5;if(!busy&&!far)continue;Halt(p,dt,busy&&!far?Math.Atan2(q.Z-p.Z,q.X-p.X):p.Heading);return;}
                p.Patience=0;Begin(p);return;
            }
            var lead=p.Lead;if(lead!=null)
            {
                if(lead.Stop==p.Stop&&!lead.Aboard&&lead.Now==p.Now&&(p.Patience+=dt)<150){Halt(p,dt,Math.Atan2(lead.Z-p.Z,lead.X-p.X));return;}
                if(p.Now==State.Enter&&p.Level==p.Call.Level&&lead.Stop==p.Stop&&!lead.Aboard){Pause(p);return;}Part(p);
            }
            // Alone with nothing in mind: on to the train, or home.
            if(p.Now==State.Enter){if(p.Level==p.Call.Level)Pause(p);else if(p.Level>p.Call.Level)p.Tasks.Add(new Task(Does.Climb));else{if(p.Level==0&&p.X>ShopRooms.GateX)p.Tasks.Add(new Task(Does.GateIn));p.Tasks.Add(new Task(Does.Down));}return;}
            if(p.Level>0)p.Tasks.Add(new Task(Does.Climb));else if(p.X<ShopRooms.GateX&&p.Z>0)p.Tasks.Add(new Task(Does.GateOut));else p.Tasks.Add(new Task(Does.Street));if(p.Exit==null||!Ways(p.Stop).Exits.Contains(p.Exit))p.Exit=Ways(p.Stop).Exits[0];
        }
        // Away from the place one was at.
        private static void Leave(Rider p){if(p.Claim!=null){if(p.Claim.By==p)p.Claim.By=null;p.Claim=null;}p.At=Does.Nothing;p.HoldX=p.HoldZ=0;p.Shut=p.Hidden=false;}
        // By the free room to a place; straight ahead where the map knows none.
        private bool Routed(Rider p,double x,double z)
        {
            double fx=p.X,fz=p.Z;if(p.Way.Count>0){var w=p.Way[p.Way.Count-1];fx=w.X;fz=w.Z;}bool known=Storey(p).Route(fx,fz,x,z,p.Lean,bends);if(!known){Lines++;p.Way.Add(new Leg(x,z,p.Pace));return false;}foreach(var b in bends)p.Way.Add(new Leg(b.X,b.Z,p.Pace));return true;
        }
        private void Rests(Rider p,Does what,double x,double z,double face,double stay,MetroWays.Place chair=null)
        {p.Way.Add(new Leg(x,z,p.Pace));p.Way.Add(new Leg(x,z,p.Pace){Stay=stay,Face=face,Do=what,Chair=chair});p.HoldX=x;p.HoldZ=z;}
        private bool Near(double x,double z,int stop,int level)=>PlayerIn&&!PlayerAboard&&PlayerStop==stop&&PlayerLevel==level&&(PlayerX-x)*(PlayerX-x)+(PlayerZ-z)*(PlayerZ-z)<.8*.8;
        // One of the places for something that nobody uses, sooner a near one.
        private MetroWays.Place Pick(Rider p,ShopRooms.Use use,int stall=-1,int arg=-1,double x=double.NaN,double z=0,double within=99)
        {
            if(double.IsNaN(x)){x=p.X;z=p.Z;within=999;}MetroWays.Place best=null;double most=1e9;foreach(var c in Storey(p).Places)
            {
                if(c.What!=use||c.By!=null||stall>=0&&c.Stall!=stall||arg>=0&&c.Arg!=arg||Near(c.X,c.Z,p.Stop,p.Level))continue;double far=Math.Sqrt((c.X-x)*(c.X-x)+(c.Z-z)*(c.Z-z));if(far>within)continue;far+=dice.NextDouble()*(within<9?.1:7);if(far<most){most=far;best=c;}
            }
            return best;
        }
        private void To(Rider p,MetroWays.Place c,Does what,double stay){c.By=p;p.Claim=c;Routed(p,c.X,c.Z);Rests(p,what,c.X,c.Z,c.Face,stay,c.Sits?c:null);}
        // Room to stand near something, clear of others.
        private bool Beside(Rider p,double x,double z,out double ax,out double az)
        {
            var room=Storey(p);double turn=dice.NextDouble()*6.283,best=1e9;ax=az=0;foreach(double r in new[]{.85,1.1,1.5})
            {
                for(int i=0;i<12;i++)
                {
                    double a=turn+i*Math.PI/6,q=x+Math.Cos(a)*r,w=z+Math.Sin(a)*r;if(!room.Free(q,w)||!Loose(p,q,w,.62))continue;double far=Math.Sqrt((q-p.X)*(q-p.X)+(w-p.Z)*(w-p.Z));if(far<best){best=far;ax=q;az=w;}
                }
                if(best<1e9)return true;
            }
            return false;
        }
        private bool Loose(Rider p,double x,double z,double room)
        {
            foreach(var q in here[p.Stop*Storeys+p.Level])if(q!=p&&(q.HoldX!=0||q.HoldZ!=0?(q.HoldX-x)*(q.HoldX-x)+(q.HoldZ-z)*(q.HoldZ-z)<room*room:q.Speed<.1&&(q.X-x)*(q.X-x)+(q.Z-z)*(q.Z-z)<room*room))return false;return !Near(x,z,p.Stop,p.Level);
        }
        private void Begin(Rider p)
        {
            var t=p.Tasks[0];p.Tasks.RemoveAt(0);p.Way.Clear();p.Patience=0;var into=Math.PI/2;MetroWays.Place c=null;
            // The others come along: through the gates, or to where the first one goes.
            void Along(Task what){foreach(var q in p.Friends)if(q.Now==p.Now||q.Now==State.Gone||p.Now==State.Leave)q.Tasks.Add(what);}
            void Company(double x,double z){foreach(var q in p.Friends)if(q.Now==p.Now||q.Now==State.Gone||q.Now==State.Alight){q.Tasks.Add(new Task(Does.Beside,-1,x,z));}}
            // Not free at the moment: a little patience, then without it.
            bool Later(double x,double z)
            {
                if(++p.Tries>4){p.Tries=0;while(p.Tasks.Count>0&&(t.Do==Does.Order&&(p.Tasks[0].Do==Does.Fetch||p.Tasks[0].Do==Does.Meal||p.Tasks[0].Do==Does.Coffee)||t.Do==Does.Toilet&&p.Tasks[0].Do==Does.Wash))p.Tasks.RemoveAt(0);return false;}
                p.Tasks.Insert(0,t);if(!Beside(p,x,z,out double ax,out double az)){ax=p.X;az=p.Z;}Routed(p,ax,az);Rests(p,Does.Stands,ax,az,Math.Atan2(z-az,x-ax),Some(4,7));if(p.Tries==1)Company(ax,az);return true;
            }
            void At(ShopRooms.Use use,Does what,double least,double most,int stall=-1,int arg=-1,bool with=true)
            {
                c=Pick(p,use,stall,arg);if(c==null){foreach(var o in Storey(p).Places)if(o.What==use&&(stall<0||o.Stall==stall)&&(arg<0||o.Arg==arg)){double a=o.Face+Math.PI;Later(o.X+Math.Cos(a)*1.1,o.Z+Math.Sin(a)*1.1);return;}return;}
                p.Tries=0;To(p,c,what,Some(least,most));if(with)Company(c.X,c.Z);
            }
            switch(t.Do)
            {
                case Does.Ticket:At(ShopRooms.Use.TicketMachine,t.Do,17,34);break;
                case Does.TopUp:At(ShopRooms.Use.TopUp,t.Do,14,27);break;
                case Does.Ask:At(ShopRooms.Use.Desk,t.Do,17,38);break;
                case Does.Cash:At(ShopRooms.Use.Atm,t.Do,12,22);break;
                case Does.Locker:At(ShopRooms.Use.Locker,t.Do,8,15);break;
                case Does.Map:At(ShopRooms.Use.Board,t.Do,7,16);break;
                case Does.Toilet:
                {
                    int kind=Woman(p.Look)?1:0;At(ShopRooms.Use.Toilet,t.Do,22,50,-1,kind,false);
                    if(c==null)break;foreach(var q in p.Friends){if(q.Now!=p.Now)continue;if(dice.Next(2)==0){q.Tasks.Add(new Task(Does.Toilet));q.Tasks.Add(new Task(Does.Wash));}q.Tasks.Add(new Task(Does.Beside,-1,(SpatialCityEntrances.OpenTo+MetroLine.Concourse)*.5+(Woman(q.Look)?2.6:-2.6),6.6));}break;
                }
                case Does.Wash:At(ShopRooms.Use.Sink,t.Do,5,10,-1,Woman(p.Look)?1:0,false);if(c!=null&&p.Friends.Count>0)Company((SpatialCityEntrances.OpenTo+MetroLine.Concourse)*.5+(Woman(p.Look)?2.6:-2.6),6.6);break;
                case Does.Browse:At(ShopRooms.Use.Rack,t.Do,5,13,0);break;
                case Does.Pay:At(ShopRooms.Use.Checkout,t.Do,5,11,t.Arg);break;
                case Does.Order:c=Pick(p,ShopRooms.Use.Kiosk,-1,t.Arg-2);if(c==null||dice.Next(3)==0)c=Pick(p,ShopRooms.Use.Checkout,t.Arg)??c;if(c==null){Later(t.Arg==3?39.5:35.4,10.2);break;}p.Tries=0;To(p,c,t.Do,Some(8,16));Company(c.X,c.Z);break;
                case Does.Fetch:At(ShopRooms.Use.Pickup,t.Do,6,16,t.Arg);break;
                case Does.Meal:case Does.Coffee:
                {
                    // Friends sit down at the same table; without a chair the cup or the bag comes along.
                    if(p.Lead!=null&&p.Lead.Claim!=null)c=Pick(p,ShopRooms.Use.Seat,-1,-1,p.Lead.Claim.SeatX,p.Lead.Claim.SeatZ,2.6);else{var chairs=new List<MetroWays.Place>();foreach(var q in Storey(p).Places)if(q.What==ShopRooms.Use.Seat&&q.X>ShopRooms.StallsFrom+4&&q.By==null&&!Near(q.X,q.Z,p.Stop,0)&&(p.Friends.Count==0||Pair(p,q)))chairs.Add(q);if(chairs.Count>0&&(t.Do==Does.Meal||dice.Next(100)<70))c=chairs[dice.Next(chairs.Count)];}
                    if(c==null){p.Hand=t.Do==Does.Coffee?Holds.Cup:Holds.Bag;if(p.Lead!=null)Beside_(p,p.Lead.X,p.Lead.Z);break;}double stay=Some(40,95);To(p,c,t.Do,stay);foreach(var q in p.Friends)if(q.Now==p.Now)q.Tasks.Add(new Task(t.Do,t.Arg));break;
                }
                case Does.Bench:
                    c=p.Lead?.Claim!=null?Pick(p,ShopRooms.Use.Seat,-1,-1,p.Lead.Claim.SeatX,p.Lead.Claim.SeatZ,1.3):null;if(p.Lead==null){c=null;double most=1e9;foreach(var q in Storey(p).Places)if(q.What==ShopRooms.Use.Seat&&q.By==null&&q.X>ShopRooms.GateX&&q.Z>7&&q.Z<9&&!Near(q.X,q.Z,p.Stop,0)){double k=dice.NextDouble();if(k<most){most=k;c=q;}}}
                    if(c==null){if(p.Lead!=null)Beside_(p,p.Lead.X,p.Lead.Z);break;}To(p,c,t.Do,Some(14,40));foreach(var q in p.Friends)if(q.Now==p.Now)q.Tasks.Add(new Task(Does.Bench));break;
                case Does.Beside:Beside_(p,t.X,t.Z);break;
                case Does.GateIn:case Does.GateOut:
                {
                    bool inwards=t.Do==Does.GateIn;Along(t);int lane=-1;double least=1e9;for(int i=0;i<ShopRooms.GateLanes;i++)
                    {
                        if(!ShopRooms.GateLeads(i,inwards))continue;double at=ShopRooms.GateLane(i),cost=dice.NextDouble()*2.2+(i==ShopRooms.WideLane?1.6:0)+Math.Abs(p.Z-at)*.15;foreach(var q in here[p.Stop*Storeys])if(q!=p&&Math.Abs(q.Z-at)<.45&&Math.Abs(q.X-ShopRooms.GateX)<3)cost+=q.Now==p.Now?1.3:i==ShopRooms.WideLane?9:0;if(cost<least){least=cost;lane=i;}
                    }
                    double z=ShopRooms.GateLane(lane),way=inwards?-1:1,x=ShopRooms.GateX;Routed(p,x-way*1.35,z);p.Way.Add(new Leg(x-way*1.12,z,p.Pace));p.Way.Add(new Leg(x-way*.78,z,p.Pace*.7){Stay=.45,Face=inwards?Math.PI:0,Do=Does.Tap});p.Way.Add(new Leg(x+way*1.3,z,p.Pace*.95));break;
                }
                case Does.Down:Along(t);Routed(p,1.06,9.4);foreach(var (x,z) in new[]{(1.06,8.8),(1.06,1.35),(1.2,.75),(2.2,.8)})p.Way.Add(new Leg(x,z,p.Pace));break;
                case Does.Off:
                {
                    // Clear of the door first, then as the way leads.
                    Own(p,out double own,out _);double ox=Math.Max(3,Math.Min(platform-3,own+Some(-1.1,1.1)));Turn(p,own,deep-Edge-.9,out double fx,out double fz);Turn(p,ox,deep-Edge-Some(2.6,3.4),out double x,out double z);if(!Storey(p).Free(x,z))Turn(p,own,deep-Edge-2.6,out x,out z);p.Way.Add(new Leg(fx,fz,p.Pace));p.Way.Add(new Leg(x,z,p.Pace));break;
                }
                case Does.Climb:Along(t);Routed(p,2.2,.45);foreach(var (x,z) in new[]{(.55,.7),(.5,1.5),(.5,8.9),(.7,9.6)})p.Way.Add(new Leg(x,z,p.Pace));break;
                case Does.Street:
                {
                    Along(t);foreach(var q in p.Friends)q.Exit=p.Exit;var way=Ways(p.Stop).WayIn(p.Exit,p.Lead!=null?-.95f:-.45f);Routed(p,way[way.Count-1].x,way[way.Count-1].z);for(int q=way.Count-2;q>=0;q--)p.Way.Add(new Leg(way[q].x,way[q].z,p.Pace));p.Way.Add(new Leg(way[0].x,way[0].z,p.Pace){Do=Does.Street});break;
                }
            }
            if(t.Do==Does.Street)p.Until=1;
        }
        private bool Pair(Rider p,MetroWays.Place one){foreach(var q in Storey(p).Places)if(q!=one&&q.What==ShopRooms.Use.Seat&&q.By==null&&(q.SeatX-one.SeatX)*(q.SeatX-one.SeatX)+(q.SeatZ-one.SeatZ)*(q.SeatZ-one.SeatZ)<2.4*2.4)return true;return false;}
        private void Beside_(Rider p,double x,double z)
        {if(!Beside(p,x,z,out double ax,out double az))return;Routed(p,ax,az);p.HoldX=ax;p.HoldZ=az;p.Way.Add(new Leg(ax,az,p.Pace){Stay=.3,Face=Math.Atan2(z-az,x-ax),Do=Does.Stands});}
        // At the place: turn to it, sit down, and get up again when it is over.
        private void Stay(Rider p,Leg to,double dt)
        {
            bool still=Halt(p,dt,to.Face);var chair=to.Chair;
            if(chair!=null)
            {
                bool over=to.Stay<=dt;double was=p.Seat;if(over)p.Seat=Math.Max(0,p.Seat-dt/.95);else if(still||p.Seat>0)p.Seat=Math.Min(1,p.Seat+dt/1.1);double k=p.Seat*p.Seat*(3-2*p.Seat);
                if(p.Seat>0||was>0){p.X=to.X+(chair.SeatX-to.X)*k;p.Z=to.Z+(chair.SeatZ-to.Z)*k;}else Creep(p,to,dt);
                if(over&&p.Seat>0)return;
            }
            else Creep(p,to,dt);
            if(!still&&p.Seat<=0)return;if(p.At!=to.Do){p.At=to.Do;Done[to.Do]=Done.TryGetValue(to.Do,out int n)?n+1:1;if(p.Lead!=null||p.Friends.Count>0)Together_++;}
            if(to.Do==Does.Toilet){if(!p.Shut){p.Shut=true;p.Rest=1;}p.Rest-=dt;p.Hidden=p.Rest<=0&&to.Stay>.9;if(to.Stay<=.9)p.Shut=false;}
            if(to.Do==Does.Ask)p.Speaks=((int)(to.Stay/3.6))%2==0;to.Stay-=dt;
            if(to.Stay>0){p.Way[0]=to;return;}p.Way.RemoveAt(0);p.Chats=p.Speaks=false;
            switch(to.Do){case Does.Pay:p.Hand=Holds.Bag;break;case Does.Fetch:break;case Does.Coffee:case Does.Meal:p.Hand=Holds.Nothing;break;}Leave(p);
        }
        private static void Creep(Rider p,Leg to,double dt){double dx=to.X-p.X,dz=to.Z-p.Z,d=Math.Sqrt(dx*dx+dz*dz),go=d<1e-6?0:Math.Min(1,.3*dt/d);p.X+=dx*go;p.Z+=dz*go;}

        // ---- On the platform ----

        // Down at the trains: somewhere to pass the time until one comes.
        private void Pause(Rider p)
        {
            Leave(p);p.Now=State.Wait;p.Tasks.Clear();p.Way.Clear();p.Routed=false;p.Patience=0;var lead=p.Lead;
            if(lead!=null&&lead.Now==State.Wait&&lead.Stop==p.Stop){Beside_Bench(p,lead);return;}
            // Not all in one crowd: along the whole of it, though not further than there is time.
            double left=MetroLine.Wait(p.Call.Since(clock),p.Call.Track.Round),near=Math.Max(6,Math.Min(24,(left-11)*p.Pace*.7)),x=Math.Max(3,Math.Min(platform-3,p.X+Some(-near,near)));if(left<13)return;int how=dice.Next(100);
            if(how<70){var c=Pick(p,ShopRooms.Use.Seat,-1,-1,x,5,16);if(c!=null&&(p.Friends.Count==0||Pair(p,c))){To(p,c,Does.Bench,600);return;}}
            if(how<92)for(int i=0;i<14;i++)
            {
                double ax=Math.Max(2.6,Math.Min(platform-.8,x+Some(-4,4))),az=Some(MetroLine.Tracked(p.Stop,p.Level,true)?2.4:1.2,deep-Edge-(MetroLine.Tracked(p.Stop,p.Level,false)?2.4:1.2));if(!Storey(p).Free(ax,az)||!Loose(p,ax,az,1.1)||ax<4.2&&az<3)continue;Routed(p,ax,az);
                // They look at the tracks, along them, or at a picture on the wall.
                Rests(p,Does.Stands,ax,az,az<2?-Math.PI/2:p.Call.Turn(Math.PI/2+Some(-.8,.8)),Some(14,34));return;
            }
        }
        private void Beside_Bench(Rider p,Rider lead)
        {
            if(lead.Claim!=null&&lead.Claim.Sits){var c=Pick(p,ShopRooms.Use.Seat,-1,-1,lead.Claim.SeatX,lead.Claim.SeatZ,1.35);if(c!=null){To(p,c,Does.Bench,600);return;}}
            double x=lead.HoldX!=0?lead.HoldX:lead.X,z=lead.HoldX!=0?lead.HoldZ:lead.Z;if(Beside(p,x,z,out double ax,out double az)){Routed(p,ax,az);Rests(p,Does.Stands,ax,az,Math.Atan2(z-az,x-ax),600);}
        }
        private void Wait(Rider p,double dt,double time)
        {
            double since=p.Call.Since(time),left=MetroLine.Wait(since,p.Call.Track.Round);var lead=p.Lead;if(lead!=null&&(lead.Stop!=p.Stop||lead.Aboard||lead.Now==State.Gone||lead.Now==State.Leave)){Part(p);lead=null;}
            bool go=lead!=null?lead.Now==State.Queue||lead.Now==State.Board:p.Way.Count==0&&(since<MetroLine.Shuts-9||left<13)||left<7+p.Look%4||MetroLine.Boards(since)&&since<MetroLine.Shuts-9;
            if(go)
            {
                // Up from the bench, and to a door.
                if(p.Seat>0){if(p.Way.Count>0){var w=p.Way[0];w.Stay=Math.Min(w.Stay,dt*.5);p.Way[0]=w;}Walk(p,dt);if(p.Seat>0)return;}
                Leave(p);p.Way.Clear();p.Now=State.Queue;p.Routed=false;Line(p);return;
            }
            if(!Walk(p,dt))return;
            // Enough of this place: a few steps, or a seat after all.
            if(p.Lead==null&&left>16&&p.Friends.Count==0){Pause(p);if(p.Way.Count>0)return;}Halt(p,dt,lead!=null?Math.Atan2(lead.Z-p.Z,lead.X-p.X):p.Heading);
        }

        // ---- Words ----

        // Those who are out together talk while they stand or sit by each other, one at a time.
        private void Talk(Rider p,double time)
        {
            if(p.At==Does.Ask)return;p.Chats=false;p.Speaks=false;if(p.Lead==null&&p.Friends.Count==0||!Idle(p))return;var first=p.Lead??p;int all=0,me=0;void Count(Rider q){if(q!=p&&(!Idle(q)||q.Aboard!=p.Aboard||(p.Aboard?q.Train!=p.Train||q.Car!=p.Car:q.Stop!=p.Stop||q.Level!=p.Level)||(q.X-p.X)*(q.X-p.X)+(q.Z-p.Z)*(q.Z-p.Z)>2.3*2.3))return;if(q==p)me=all;all++;}
            Count(first);foreach(var q in first.Friends)Count(q);if(all<2)return;
            // Now and then nobody says anything.
            int part=(int)Math.Floor(time/3.9+first.Look*.37);if((part*7+first.Look)%9==0)return;p.Chats=true;p.Speaks=(part+first.Look)%all==me;
        }
        private static bool Idle(Rider p)=>p.Speed<.08&&p.Now!=State.Gone&&p.Now!=State.Alight&&p.Now!=State.Board&&(p.At==Does.Nothing||p.At==Does.Stands||p.At==Does.Bench||p.At==Does.Fetch||(p.At==Does.Meal||p.At==Does.Coffee)&&p.Look%2==0);
    }
}
