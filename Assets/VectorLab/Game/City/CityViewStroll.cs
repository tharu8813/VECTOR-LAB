#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace VectorLab.Research
{
    // Customers who are in the shops already when one comes near: they go from shelf to shelf and stop to look,
    // and those at the tables eat and drink.
    public sealed partial class CityView
    {
        private sealed class Stroll{public CityLife.Haunt In;public int Room;public Vector3 At;public double Heading,Faces,Stride,Speed,Rest,Greet;public Task<List<Vector3>> Search;public List<Vector3> Way;public int Next;public TownPeople.Kind Kind;public bool Stays,Seated,HasMate;public int MateLook;}
        private readonly Dictionary<int,Stroll> strolls=new Dictionary<int,Stroll>();
        private readonly System.Random strollDice=new System.Random(17);
        // What somebody at a table has before them.
        private void Serve(DrawnPerson d,in SpatialCityScenery.Guest g)
        {
            if(g.Staff||g.Kind!=TownPeople.Kind.Sit)return;var h=life.HauntAt(g.Position);if(h==null||h.Aim!=CityLife.Aim.Meal&&h.Aim!=CityLife.Aim.Coffee&&h.Aim!=CityLife.Aim.Pub||g.Look%4==3)return;
            var q=d.Person;q.Act=CityLife.Act.Table;q.Aim=h.Aim;q.Eats=true;q.Seat=1;
        }
        private static bool IsCustomerSpot(ShopRooms.Use u)
        {
            switch(u)
            {
                case ShopRooms.Use.Rack:case ShopRooms.Use.Desk:case ShopRooms.Use.Atm:
                case ShopRooms.Use.Kiosk:case ShopRooms.Use.Pickup:case ShopRooms.Use.Checkout:
                case ShopRooms.Use.SelfCheckout:case ShopRooms.Use.Ticket:case ShopRooms.Use.Teller:
                case ShopRooms.Use.Reception:case ShopRooms.Use.Medicine:case ShopRooms.Use.Board:
                case ShopRooms.Use.Fitting:case ShopRooms.Use.Cart:case ShopRooms.Use.Locker:return true;
                default:return false;
            }
        }
        private static TownPeople.Kind ActionFor(ShopRooms.Use u,int pick)
        {
            switch(u)
            {
                case ShopRooms.Use.Kiosk:case ShopRooms.Use.Atm:case ShopRooms.Use.Ticket:case ShopRooms.Use.SelfCheckout:return TownPeople.Kind.Look;
                case ShopRooms.Use.Pickup:case ShopRooms.Use.Checkout:case ShopRooms.Use.Teller:case ShopRooms.Use.Reception:return pick%2==0?TownPeople.Kind.Waiting:TownPeople.Kind.Text;
                default:return pick%5==0?TownPeople.Kind.Text:pick%5==1?TownPeople.Kind.Waiting:TownPeople.Kind.Look;
            }
        }
        private void StepStroll(int i,in SpatialCityScenery.Guest g,float seconds)
        {
            if(scriptErrands.Contains(i))return;
            double dt=Math.Min(.1,seconds);
            if(!strolls.TryGetValue(i,out var s))
            {
                bool seated=g.Kind==TownPeople.Kind.Sit;
                strolls.Add(i,s=new Stroll{At=g.Position,Heading=g.Heading,Faces=g.Heading,Kind=g.Kind,Rest=1+strollDice.NextDouble()*10,Seated=seated,In=g.Staff||seated?null:life.HauntAt(g.Position)});
                if(s.In!=null){var house=CityLife.RoomsOf(s.In);s.Room=house.RoomAt(g.Position.x,g.Position.y+.2,g.Position.z);}
                s.Stays=g.Staff||seated||s.In==null||s.Room<0;
                // Detect a table partner for seated diners so they converse naturally instead of sitting frozen.
                if(seated)
                {
                    var all=SpatialCityScenery.Guests;
                    for(int j=0;j<all.Count;j++)if(j!=i&&all[j].Kind==TownPeople.Kind.Sit&&Math.Abs(all[j].Position.y-g.Position.y)<.5f&&(all[j].Position-g.Position).sqrMagnitude<2.3f*2.3f)
                    {s.HasMate=true;s.MateLook=all[j].Look;break;}
                }
            }
            double want=s.Faces,go=0;
            // ---- Staff: attentive to nearby players and cycling natural counter work ----
            if(g.Staff)
            {
                bool nearPlayer=false;
                if(Walker.HasValue){var toP=Walker.Value-s.At;if(Math.Abs(toP.y)<1.6f){toP.y=0;if(toP.sqrMagnitude<4.2f*4.2f){nearPlayer=true;want=Math.Atan2(toP.z,toP.x);if(s.Greet<=0)s.Greet=2.6;}}}
                if(s.Greet>0)s.Greet=Math.Max(0,s.Greet-dt);
                if(!nearPlayer&&(s.Rest-=dt)<=0)
                {
                    s.Rest=7+strollDice.NextDouble()*11;
                    s.Faces=g.Heading+(strollDice.NextDouble()-.5)*.7;
                    int r=strollDice.Next(4);s.Kind=r==0?TownPeople.Kind.Waiting:r==1?TownPeople.Kind.Look:r==2?TownPeople.Kind.Text:TownPeople.Kind.Idle;
                }
                var kind=nearPlayer?(s.Greet>.4?TownPeople.Kind.Talk:TownPeople.Kind.Waiting):s.Kind;
                double turn=Math.IEEERemainder(want-s.Heading,2*Math.PI);s.Heading=Math.IEEERemainder(s.Heading+Math.Max(-3.5*dt,Math.Min(3.5*dt,turn)),2*Math.PI);
                errands[i]=new Errand{At=s.At,Heading=s.Heading,Kind=kind};
                return;
            }
            // ---- Seated customers: table conversation, phone/eating cycles ----
            if(s.Seated)
            {
                TownPeople.Kind kind=TownPeople.Kind.Sit;
                if(s.HasMate)
                {
                    int slot=(int)Math.Floor((clock+Math.Min(g.Look,s.MateLook)*1.7)/4.2);
                    bool pause=slot%5==4;
                    kind=pause?TownPeople.Kind.Sit:((slot+(g.Look<s.MateLook?0:1))%2==0?TownPeople.Kind.Talk:TownPeople.Kind.Listen);
                }
                else
                {
                    if((s.Rest-=dt)<=0){s.Rest=8+strollDice.NextDouble()*14;int r=strollDice.Next(5);s.Kind=r==0?TownPeople.Kind.Text:r==1?TownPeople.Kind.Phone:r==2?TownPeople.Kind.Look:TownPeople.Kind.Sit;}
                    kind=s.Kind;
                }
                errands[i]=new Errand{At=s.At,Heading=g.Heading,Kind=kind,Seated=true};
                return;
            }
            // ---- Walking / browsing customers ----
            if(s.Stays)
            {
                if(Walker.HasValue){var toP=Walker.Value-s.At;if(Math.Abs(toP.y)<1.5f){toP.y=0;if(toP.sqrMagnitude<3.0f*3.0f)want=Math.Atan2(toP.z,toP.x);}}
                if((s.Rest-=dt)<=0){s.Rest=6+strollDice.NextDouble()*12;s.Faces=g.Heading+(strollDice.NextDouble()-.5)*1.4;int r=strollDice.Next(4);s.Kind=r==0?TownPeople.Kind.Look:r==1?TownPeople.Kind.Text:r==2?TownPeople.Kind.Waiting:TownPeople.Kind.Phone;}
                double turn=Math.IEEERemainder(want-s.Heading,2*Math.PI);s.Heading=Math.IEEERemainder(s.Heading+Math.Max(-3.2*dt,Math.Min(3.2*dt,turn)),2*Math.PI);
                errands[i]=new Errand{At=s.At,Heading=s.Heading,Kind=s.Kind};
                return;
            }
            if(s.Way!=null)
            {
                var to=s.Way[s.Next]-s.At;to.y=0;float far=to.magnitude;if(far<.16f){if(++s.Next>=s.Way.Count){s.Way=null;s.Rest=6+strollDice.NextDouble()*14;}}
                else
                {
                    want=Math.Atan2(to.z,to.x);double off=Math.IEEERemainder(want-s.Heading,2*Math.PI);go=.95*Math.Max(0,Math.Cos(off));if(s.Next==s.Way.Count-1)go=Math.Min(go,.25+far*1.6);
                    // Nobody walks into the player.
                    if(Walker.HasValue){var me=Walker.Value-s.At;if(Math.Abs(me.y)<1.5f){me.y=0;if(me.magnitude<.85f&&Vector3.Dot(me,to)>0)go=0;}}
                    s.Speed+=Math.Max(-3*dt,Math.Min(1.8*dt,go-s.Speed));s.At+=to/far*(float)Math.Min(far,s.Speed*dt);
                }
            }
            else
            {
                s.Speed=Math.Max(0,s.Speed-3*dt);if(s.Search!=null){if(s.Search.IsCompleted){s.Way=s.Search.Status==TaskStatus.RanToCompletion?s.Search.Result:null;s.Search=null;s.Next=0;if(s.Way!=null&&s.Way.Count==0)s.Way=null;if(s.Way==null)s.Rest=7;}}
                else if((s.Rest-=dt)<=0)
                {
                    Indoor.Thing pick=null;int seen=0;foreach(var t in CityLife.RoomsOf(s.In).Things)
                    {
                        if(t.Room!=s.Room||!IsCustomerSpot(t.What))continue;bool taken=(t.At-s.At).sqrMagnitude<1;foreach(var other in strolls.Values)if(other!=s&&(other.At-t.At).sqrMagnitude<.8f)taken=true;
                        if(!taken&&strollDice.Next(++seen)==0)pick=t;
                    }
                    if(pick==null){s.Rest=10;s.Faces=g.Heading+(strollDice.NextDouble()-.5)*1.2;s.Kind=strollDice.Next(2)==0?TownPeople.Kind.Look:TownPeople.Kind.Text;}
                    else{s.Faces=Math.Atan2(pick.Way.z,pick.Way.x);s.Kind=ActionFor(pick.What,strollDice.Next(10));s.Search=CityLife.WayIn(s.In,s.Room,s.At,pick.At);}
                }
            }
            double dTurn=Math.IEEERemainder(want-s.Heading,2*Math.PI);s.Heading=Math.IEEERemainder(s.Heading+Math.Max(-4*dt,Math.Min(4*dt,dTurn)),2*Math.PI);if(s.Speed>.01)s.Stride+=s.Speed*dt/TownPeople.Cycle(s.Speed);
            errands[i]=new Errand{At=s.At,Heading=s.Heading,Stride=s.Stride,Speed=s.Speed,Kind=s.Way!=null?TownPeople.Kind.Idle:s.Kind};
        }
        private void EndStroll(int i){if(strolls.Remove(i)&&!scriptErrands.Contains(i))errands.Remove(i);}
    }
}
#endif
