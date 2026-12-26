using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Nobody's arms go through their own body, whatever they do.
    public static class ArmRoomChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Arms: "+m);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        public static TownPeople People()=>TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));
        public static void Run()
        {
            var all=People();var turns=new TownPeople.Turn[TownPeople.Bones];var text="";float after=0;
            foreach(TownPeople.Kind kind in Enum.GetValues(typeof(TownPeople.Kind)))foreach(bool sits in new[]{false,true})
            {
                if(kind>=TownPeople.Kind.Walk&&kind<=TownPeople.Kind.RunFast&&sits)continue;
                float before=0,left=0,far=0,jump=0,own=0;int bad=0,n=0;string who="";
                foreach(var p in all.People)
                {
                    var room=ArmRoom.Of(p);Vector3 lastA=default,lastB=default;double speed=kind==TownPeople.Kind.Walk?1.35:kind==TownPeople.Kind.Fast?1.9:kind==TownPeople.Kind.Slow?.7:kind>=TownPeople.Kind.RunSlow&&kind<=TownPeople.Kind.RunFast?2.2:0;
                    for(int i=0;i<90;i++)
                    {
                        all.Pose(p,i/30.0*speed/TownPeople.Cycle(speed),speed,i/30.0,0,turns,out var hip,speed>0?TownPeople.Kind.Idle:kind,false,sits?1:-1);
                        float d=room.Inside(turns,hip,out _);n++;if(d>.004f)bad++;if(d>before){before=d;who=p.Name+" "+i;}
                        var was=TownPeople.Reach(p,turns,hip,TownPeople.Bone.RightHand,out _);room.Keep(turns,hip);var now=TownPeople.Reach(p,turns,hip,TownPeople.Bone.RightHand,out _);
                        far=Math.Max(far,(now-was).magnitude);left=Math.Max(left,room.Inside(turns,hip,out _));if(i>0){jump=Math.Max(jump,(now-lastA).magnitude);own=Math.Max(own,(was-lastB).magnitude);}lastA=now;lastB=was;
                    }
                }
                after=Math.Max(after,left);text+=F($"\n{kind}{(sits?" seated":"")}: deepest {before*100:F1} -> {left*100:F1} cm, {bad*100.0/n:F0} % of the pictures, hand moved {far*100:F1} cm, per picture {own*100:F1} -> {jump*100:F1} cm ({who})");
            }
            // Arm against arm, and at the wheel, on the way in and out of the car.
            float Between(Vector3 a,Vector3 b,Vector3 c,Vector3 d){float best=9;for(int i=0;i<=10;i++)for(int k=0;k<=10;k++)best=Math.Min(best,(a+(b-a)*(i/10f)-c-(d-c)*(k/10f)).magnitude);return best;}
            foreach(TownPeople.Kind kind in Enum.GetValues(typeof(TownPeople.Kind)))
            {
                float least=9;foreach(var p in all.People)for(int i=0;i<40;i++)
                {
                    all.Pose(p,0,0,i/8.0,0,turns,out var hip,kind);ArmRoom.Of(p).Keep(turns,hip);Vector3 J(TownPeople.Bone b)=>TownPeople.Reach(p,turns,hip,b,out _);
                    least=Math.Min(least,Between(J(TownPeople.Bone.LeftForearm),J(TownPeople.Bone.LeftHand),J(TownPeople.Bone.RightForearm),J(TownPeople.Bone.RightHand)));
                }
                if(least<.12f)text+=F($"\n{kind}: forearms {least*100:F1} cm apart");
            }
            var car=CarModel.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/Cars/Resources/Gourami.bytes"));
            float rides=0;foreach(var p in all.People)
            {
                var ride=new CarBoarding(all,p,car.Panels[2]);var room=ArmRoom.Of(p);float worst=0,later=0,turned=0,moved=0;double when=0;
                for(int i=0;i<=60;i++){double t=CarBoarding.End*i/60;ride.Pose(t,0,0,0,turns,out var hip);float d=room.Inside(turns,hip,out _);if(d>worst){worst=d;when=t;}
                    var l=TownPeople.Reach(p,turns,hip,TownPeople.Bone.LeftHand,out _);room.Keep(turns,hip);later=Math.Max(later,room.Inside(turns,hip,out _));moved=Math.Max(moved,(TownPeople.Reach(p,turns,hip,TownPeople.Bone.LeftHand,out _)-l).magnitude);}
                for(int s=-20;s<=20;s++){ride.Pose(0,s*.4,0,0,turns,out var hip);turned=Math.Max(turned,room.Inside(turns,hip,out _));}
                text+=F($"\n{p.Name} in the car: steering {turned*100:F1} cm deep, getting out {worst*100:F1} at {when:F1} s -> {later*100:F1}, hand moved {moved*100:F1}");rides=Math.Max(rides,Math.Max(worst,turned));
            }
            Debug.Log("ARMS"+text);Require(rides<.065f,F($"{rides*100:F1} cm deep on the way out of the car"));Require(after<.02f,F($"Still {after*100:F1} cm deep"));{var p=all.People[0];var room=ArmRoom.Of(p);all.Pose(p,.3,1.35,0,0,turns,out var hip);var one=(TownPeople.Turn[])turns.Clone();var watch=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<20000;i++){Array.Copy(one,turns,one.Length);room.Keep(turns,hip);}double free=watch.Elapsed.TotalMilliseconds/20;Require(free<60,"Quick enough: "+free);Debug.Log(F($"VECTOR LAB ARM ROOM PASS | {free:F1} us each"));}
        }
    }
}
