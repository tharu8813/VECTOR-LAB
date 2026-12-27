using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // What people hold lies in the hand: the telephone with its glass to the eyes or at the ear, a cup upright between the fingers, a bag straight down.
    public static class HeldChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Held: "+m);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static double Degrees(Vector3 a,Vector3 b)=>Math.Acos(Math.Max(-1,Math.Min(1,Vector3.Dot(a.normalized,b.normalized))))*180/Math.PI;
        public static void Run()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var turns=new TownPeople.Turn[TownPeople.Bones];string text="";
            foreach(var (name,speed,seat) in new[]{("standing",0.0,-1.0),("walking",1.3,-1.0),("sitting",0.0,1.0)})
            {
                double glass=0,near=9,far=0,ear=0,slant=0,cup=0,tips=0,box=0;string who_="";
                foreach(var who in all.People)
                {
                    var pose=new FootPose(all,who);var fit=new CityLooks.Fit(who);var right=new GripHand(who,who.Shapes[0],false);var left=new GripHand(who,who.Shapes[0],true);for(int k=0;k<8;k++)
                    {
                        void Body(out Vector3 hip)=>all.Pose(who,k*.13,speed,k*.9,0,turns,out hip,TownPeople.Kind.Idle,false,seat);
                        Vector3 Of(Vector3 p,Vector3 hip){var h=TownPeople.Reach(who,turns,hip,TownPeople.Bone.Head,out var t);return h+t*(p-who.Joints[(int)TownPeople.Bone.Head]);}
                        Body(out var pelvis);HandHold.Phone(who,fit,pose,right,turns,pelvis,false,1,out var at,out var face,out var top);foreach(var t in turns)Require(!float.IsNaN(t.X+t.Y+t.Z+t.W),"Numbers");var eyes=Of(fit.Mouth+new Vector3(0,.072f,-.01f),pelvis);
                        double off=Degrees(eyes-at,face);if(off>glass){glass=off;who_=who.Name;}near=Math.Min(near,(eyes-at).magnitude);far=Math.Max(far,(eyes-at).magnitude);slant=Math.Max(slant,Degrees(new Vector3(top.x,Math.Max(.01f,top.y+top.z*.6f),0),Vector3.up));
                        Body(out pelvis);HandHold.Phone(who,fit,pose,right,turns,pelvis,true,1,out at,out face,out top);ear=Math.Max(ear,(at-Of(fit.Mouth+new Vector3(.092f,.052f,-.088f),pelvis)).magnitude);
                        Body(out pelvis);var hold=pelvis+(seat>0?new Vector3(.17f,.27f,.36f):new Vector3(.19f,.20f,.27f));HandHold.Round(who,pose,right,turns,pelvis,hold,Vector3.up,new Vector3(-.62f,0,.78f),.036f,1,out at,out var way);cup=Math.Max(cup,(at-hold).magnitude);tips=Math.Max(tips,Degrees(way,Vector3.up));
                        Body(out pelvis);var middle=pelvis+new Vector3(0,.14f,.335f);HandHold.Box(who,pose,left,right,turns,pelvis,middle,.19f);foreach(bool l in new[]{true,false}){var hand=l?left:right;var wrist=TownPeople.Reach(who,turns,pelvis,l?TownPeople.Bone.LeftHand:TownPeople.Bone.RightHand,out var held);box=Math.Max(box,Math.Abs(Math.Abs((wrist+held*(hand.Along*.085f+hand.Palm*.018f)).x)-.194));}
                    }
                }
                string line=F($" {name}: glass at most {glass:F0} degrees from the eyes ({who_}), {near:F2} to {far:F2} m away, turned {slant:F0}; at the ear within {ear*100:F1} cm; cup {cup*100:F1} cm off and {tips:F0} degrees from upright; palms {box*100:F1} cm from the box;");text+=line;
                Debug.Log("HELD |"+line);if(glass>20||near<.24||far>.62||ear>.05||cup>.05||tips>15||box>.05)text+=" BAD";
            }
            Require(!text.Contains("BAD"),text);Debug.Log("VECTOR LAB HELD PASS |"+text);
        }
    }
}
