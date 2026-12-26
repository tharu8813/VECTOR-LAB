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
        private sealed class Stroll{public CityLife.Haunt In;public int Room;public Vector3 At;public double Heading,Faces,Stride,Speed,Rest;public Task<List<Vector3>> Search;public List<Vector3> Way;public int Next;public TownPeople.Kind Kind;public bool Stays;}
        private readonly Dictionary<int,Stroll> strolls=new Dictionary<int,Stroll>();
        private readonly System.Random strollDice=new System.Random(17);
        // What somebody at a table has before them.
        private void Serve(DrawnPerson d,in SpatialCityScenery.Guest g)
        {
            if(g.Staff||g.Kind!=TownPeople.Kind.Sit)return;var h=life.HauntAt(g.Position);if(h==null||h.Aim!=CityLife.Aim.Meal&&h.Aim!=CityLife.Aim.Coffee&&h.Aim!=CityLife.Aim.Pub||g.Look%4==3)return;
            var q=d.Person;q.Act=CityLife.Act.Table;q.Aim=h.Aim;q.Eats=true;q.Seat=1;
        }
        private void StepStroll(int i,in SpatialCityScenery.Guest g,float seconds)
        {
            if(g.Staff||g.Kind==TownPeople.Kind.Sit)return;
            if(!strolls.TryGetValue(i,out var s))
            {
                strolls.Add(i,s=new Stroll{At=g.Position,Heading=g.Heading,Faces=g.Heading,Kind=g.Kind,Rest=1+strollDice.NextDouble()*12,In=life.HauntAt(g.Position)});if(s.In!=null){var house=CityLife.RoomsOf(s.In);s.Room=house.RoomAt(g.Position.x,g.Position.y+.2,g.Position.z);}s.Stays=s.In==null||s.Room<0;
            }
            if(s.Stays)return;double dt=Math.Min(.1,seconds),want=s.Faces,go=0;
            if(s.Way!=null)
            {
                var to=s.Way[s.Next]-s.At;to.y=0;float far=to.magnitude;if(far<.16f){if(++s.Next>=s.Way.Count){s.Way=null;s.Rest=6+strollDice.NextDouble()*16;}}
                else
                {
                    want=Math.Atan2(to.z,to.x);double off=Math.IEEERemainder(want-s.Heading,2*Math.PI);go=.95*Math.Max(0,Math.Cos(off));if(s.Next==s.Way.Count-1)go=Math.Min(go,.25+far*1.6);
                    // Nobody walks into the player.
                    if(Walker.HasValue){var me=Walker.Value-s.At;if(Math.Abs(me.y)<1.5f){me.y=0;if(me.magnitude<.8f&&Vector3.Dot(me,to)>0)go=0;}}
                    s.Speed+=Math.Max(-3*dt,Math.Min(1.8*dt,go-s.Speed));s.At+=to/far*(float)Math.Min(far,s.Speed*dt);
                }
            }
            else
            {
                s.Speed=Math.Max(0,s.Speed-3*dt);if(s.Search!=null){if(s.Search.IsCompleted){s.Way=s.Search.Status==TaskStatus.RanToCompletion?s.Search.Result:null;s.Search=null;s.Next=0;if(s.Way!=null&&s.Way.Count==0)s.Way=null;if(s.Way==null)s.Rest=8;}}
                else if((s.Rest-=dt)<=0)
                {
                    Indoor.Thing pick=null;int seen=0;foreach(var t in CityLife.RoomsOf(s.In).Things)
                    {
                        if(t.Room!=s.Room||t.What!=ShopRooms.Use.Rack&&t.What!=ShopRooms.Use.Desk&&t.What!=ShopRooms.Use.Atm)continue;bool taken=(t.At-s.At).sqrMagnitude<1;foreach(var other in strolls.Values)if(other!=s&&(other.At-t.At).sqrMagnitude<.8f)taken=true;
                        if(!taken&&strollDice.Next(++seen)==0)pick=t;
                    }
                    if(pick==null)s.Rest=15;else{s.Faces=Math.Atan2(pick.Way.z,pick.Way.x);s.Kind=TownPeople.Kind.Look;s.Search=CityLife.WayIn(s.In,s.Room,s.At,pick.At);}
                }
            }
            double turn=Math.IEEERemainder(want-s.Heading,2*Math.PI);s.Heading=Math.IEEERemainder(s.Heading+Math.Max(-4*dt,Math.Min(4*dt,turn)),2*Math.PI);if(s.Speed>.01)s.Stride+=s.Speed*dt/TownPeople.Cycle(s.Speed);
            errands[i]=new Errand{At=s.At,Heading=s.Heading,Stride=s.Stride,Speed=s.Speed,Kind=s.Way!=null?TownPeople.Kind.Idle:s.Kind};
        }
        private void EndStroll(int i){if(strolls.Remove(i))errands.Remove(i);}
    }
}
#endif
