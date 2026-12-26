using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Whoever fills up holds the nozzle by its handle, with an arm that bends as arms do, at every car.
    public static class FuelHoldChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Hold: "+m);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        public static void Run()
        {
            var all=ArmRoomChecks.People();string text="",wrong="";
            foreach(var kind in CarCatalog.All)
            {
                var car=CarCatalogChecks.Load(kind);var body=CarModel.TakeSteering(CarModel.Sides(CarModel.Only(car.Body,255)),out _);CarCabin.Take(body,out body);var f=FuelFiller.Cut(body,FuelFiller.Place(car,body));Require(f!=null,"A filler");
                float miss=0,wristBend=0,inside=0,least=180,most=0;string who="";
                foreach(var p in all.People)
                {
                    var hand=new GripHand(p,p.Shapes[0],false);if(!hand.Found)continue;var pose=new FootPose(all,p);
                    foreach(float deep in new[]{NozzleHold.Before,0,NozzleHold.Depth})
                    {
                        var up=Vector3.up*car.Shift.y;var gun=NozzleHold.In(f.Mouth+up,f.Way,deep);var bar=gun.Handle;var flat=new Vector3(f.Out.x,0,f.Out.z).normalized;
                        // The person looks into the car: their +z is -flat, their right the back of the car.
                        var ahead=flat*-1;var right=Vector3.Cross(Vector3.up,ahead);var end=NozzleHold.In(f.Mouth+up,f.Way,NozzleHold.Depth).Handle;float lean=NozzleHold.Lean(p,end.y);
                        var stand=end+flat*NozzleHold.Stand(p,end.y)-right*NozzleHold.Aside;stand.y=0;Vector3 Own(Vector3 d)=>new Vector3(Vector3.Dot(d,right),d.y,Vector3.Dot(d,ahead));
                        var turns=new Turn[TownPeople.Bones];pose.Pose(0,0,0,0,turns,out var hip);FootPose.Carry(turns,lean,0,0);pose.Bow(turns,ref hip,lean);pose.Sink(turns,ref hip,NozzleHold.Sink(p,end.y));
                        NozzleHold.Aslant(gun.Forward,gun.Up*-1,NozzleHold.Slant,out var way,out var along);float m=pose.Grip(turns,hip,Own(bar-stand),Own(way),Own(along),hand,NozzleHold.BarRadius,1);ArmRoom.Of(p).Keep(turns,hip,true,false);
                        Vector3 s=pose.Joint(turns,hip,Bone.RightUpperArm),e=pose.Joint(turns,hip,Bone.RightForearm),w=TownPeople.Reach(p,turns,hip,Bone.RightHand,out var t);
                        float elbow=180-Vector3.Angle(e-s,w-e),wrist=Vector3.Angle(w-e,t*hand.Along),deepIn=ArmRoom.Of(p).Inside(turns,hip,out _);
                        if(m>miss&&(deep==NozzleHold.Depth||m>.07f)){miss=m;who=p.Name;}wristBend=Math.Max(wristBend,wrist);inside=Math.Max(inside,deepIn);if(deep==NozzleHold.Depth&&p.Name=="Male_Adult_05")who+=F($" lean {lean:F0} stand {NozzleHold.Stand(p,end.y):F2} elbow {elbow:F0} wrist {wrist:F0} miss {m*100:F1}");least=Math.Min(least,elbow);most=Math.Max(most,elbow);
                    }
                }
                text+=F($"\n{kind.Name}: handle {NozzleHold.In(f.Mouth+Vector3.up*car.Shift.y,f.Way,NozzleHold.Depth).Handle.y:F2} high, misses {miss*100:F1} cm ({who}), elbow {least:F0}..{most:F0}, wrist {wristBend:F0}, in the body {inside*100:F1} cm");
                if(miss>.075f||wristBend>56||inside>.015f||least<60)wrong+=" "+kind.Name;
            }
            foreach(var p in all.People)
            {
                var hand=new GripHand(p,p.Shapes[0],false);if(!hand.Found)continue;var pose=new FootPose(all,p);
                for(int i=0;i<16;i++)
                {
                    var turns=new Turn[TownPeople.Bones];pose.Pose(i/16.0,1.35,0,0,turns,out var hip);float m=pose.Grip(turns,hip,NozzleHold.CarryBar,NozzleHold.CarryForward,NozzleHold.CarryDown,hand,NozzleHold.BarRadius,1);ArmRoom.Of(p).Keep(turns,hip,true,false);
                    Vector3 s=pose.Joint(turns,hip,Bone.RightUpperArm),e=pose.Joint(turns,hip,Bone.RightForearm),w=TownPeople.Reach(p,turns,hip,Bone.RightHand,out var t);float d=ArmRoom.Of(p).Inside(turns,hip,out _),wrist=Vector3.Angle(w-e,t*hand.Along);
                    if(i==0)text+=F($"\ncarried by {p.Name}: misses {m*100:F1}, elbow {180-Vector3.Angle(e-s,w-e):F0}, wrist {wrist:F0}, in the body {d*100:F1}");if(m>.03f||d>.015f||wrist>50)wrong+=" carried by "+p.Name;
                }
            }
            Debug.Log("HOLD"+text);Require(wrong=="","Not held well:"+(wrong.Length>400?wrong.Substring(0,400):wrong));Debug.Log("VECTOR LAB FUEL HOLD PASS");
        }
    }
}
