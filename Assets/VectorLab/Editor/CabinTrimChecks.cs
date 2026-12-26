using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // What the driver sees round the windows, and the hands on the wheel.
    public static class CabinTrimChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Cabin trim: "+m);}
        public static void Run()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/Cars/Resources/Gourami.bytes"));
            var bare=new List<CarModel.Part>();var cover=new List<CarModel.Part>{CarCabin.Trim(car)};
            foreach(int panel in new[]{255,2,3})
            {
                var part=CarModel.Only(car.Body,panel);var cloth=CarCabin.Take(part,out var rest);bare.Add(rest);if(cloth!=null)cover.Add(cloth);
                var more=panel==255?CarCabin.Inside(part):CarCabin.Join(CarCabin.Door(part,panel),CarCabin.Frame(car,panel));cover.Add(more);
            }
            foreach(int panel in new[]{2,3,4,5})Require(CarCabin.Frame(car,panel)!=null,"Every door has a frame");Require(CarCabin.Frame(car,0)==null,"No frame on a lid");
            foreach(var part in cover)for(int i=0;i<part.Vertices.Length;i++){var v=part.Vertices[i];Require(!float.IsNaN(v.x+v.y+v.z)&&!float.IsNaN(part.Normals[i].x)&&Math.Abs(v.x)<1.05f&&v.y<1.5f,"A point off the car at "+v);}
            // Painted or bright metal of the body between the eye and the windows, on either side.
            const int wide=70,high=36;var seen=new int[2];var all=new int[2];var worst=new Vector3[2];
            foreach(int side in new[]{0,1})System.Threading.Tasks.Parallel.For(0,wide,i=>
            {
                for(int k=0;k<high;k++)
                {
                    double yaw=((side==0?-68:8)+60.0*i/wide)*Math.PI/180,pitch=(-24+50.0*k/high)*Math.PI/180;
                    var way=new Vector3((float)(Math.Sin(yaw)*Math.Cos(pitch)),(float)Math.Sin(pitch),(float)(Math.Cos(yaw)*Math.Cos(pitch)));
                    float near=9;foreach(var p in cover)near=Math.Min(near,CarCabin.Hit(p,DriverSeat.Middle,way));float metal=9;foreach(var p in bare)foreach(string only in new[]{"Paint","Chrome"})metal=Math.Min(metal,CarCabin.Hit(p,DriverSeat.Middle,way,only));
                    var at=DriverSeat.Middle+way*Math.Min(near,metal);
                    System.Threading.Interlocked.Increment(ref all[side]);if(metal<near&&metal<CarCabin.Hit(car.Glass,DriverSeat.Middle,way)&&Math.Abs(at.x)<.83f&&at.y>.84f&&at.z<1.0f){System.Threading.Interlocked.Increment(ref seen[side]);worst[side]=at;}
                }
            });
            string text=F($"bare metal in {100.0*seen[0]/all[0]:F2} % on the left, {100.0*seen[1]/all[1]:F2} % on the right");
            Require(seen[0]<=all[0]*.002&&seen[1]<=all[1]*.004,text+" at "+worst[0]+" "+worst[1]);
            text+=" | "+Hands(car);Debug.Log("VECTOR LAB CABIN TRIM PASS | "+text);
        }
        private static string Hands(CarModel car)
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));string text="";
            var missing=new List<string>();
            foreach(var p in all.People)foreach(bool left in new[]{true,false})
            {
                var g=new GripHand(p,p.Shapes[0],left);if(!g.Found){missing.Add(p.Name);continue;}var v=(Vector3[])p.Shapes[0].Vertices.Clone();var n=(Vector3[])p.Shapes[0].Normals.Clone();g.Close(v,n);
                for(int i=0;i<v.Length;i++)Require((v[i]-p.Shapes[0].Vertices[i]).magnitude<.20f&&Math.Abs(n[i].magnitude-1)<.02f,p.Name+" keeps a hand");
            }
            Require(missing.Count<=2&&!missing.Contains(all.People[10].Name),"Fingers found in all but "+string.Join(" ",missing));
            var who=all.People[10];var shape=who.Shapes[0];var way=new CarBoarding(all,who,car.Panels[2]);var turns=new TownPeople.Turn[TownPeople.Bones];
            var closed=(Vector3[])shape.Vertices.Clone();var normals=(Vector3[])shape.Normals.Clone();way.LeftGrip.Close(closed,normals);way.RightGrip.Close(closed,normals);
            foreach(double steering in new[]{0.0,45,90,-90,120,-120,-300})
            {
                way.Pose(0,steering,0,0,turns,out var hip);Require(way.LeftHold==1&&way.RightHold==1,"Both hands on the wheel");
                foreach(var bone in new[]{TownPeople.Bone.LeftHand,TownPeople.Bone.RightHand})
                {
                    var at=TownPeople.Reach(who,turns,hip,bone,out var turned);int touching=0,far=0,near=0,sunk=0;float inside=9;
                    for(int i=0;i<closed.Length;i++)
                    {
                        float share=0;for(int k=0;k<4;k++)if(shape.Bones[i*4+k]==(int)bone)share+=shape.Shares[i*4+k]/255f;if(share<.9f)continue;
                        var d=at+turned*(closed[i]-who.Joints[(int)bone])-CarModel.SteeringMiddle;float deep=Vector3.Dot(d,CarModel.SteeringColumn);var flat=d-CarModel.SteeringColumn*deep;
                        float off=flat.magnitude-CarCabin.RimAt(Math.Atan2(Vector3.Dot(flat,new Vector3(0,.899f,.438f)),flat.x)*180/Math.PI+steering),gap=(float)Math.Sqrt(off*off+deep*deep);inside=Math.Min(inside,gap);if(gap<.011f)sunk++;if(gap<.032f){touching++;if(deep>.012f)far++;if(deep<-.012f)near++;}
                    }
                    if(steering==0)text+=F($"{bone} {touching} points at the rim, {far} behind and {near} before it, {sunk} sunk into it ");
                    Require(touching>60&&far>15&&near>10&&sunk<touching*.2f,F($"{bone} at {steering}: {touching} points, {far} behind, {near} before, {sunk} sunk, nearest {inside*1000:F0} mm"));
                }
            }
            way.Pose(CarBoarding.End,0,0,0,turns,out _);Require(way.LeftHold==0&&way.RightHold==0,"Open again outside");return text;
        }
    }
}
