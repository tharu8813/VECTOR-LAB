using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Umbrellas of the people in the street: who has one, and the arm that holds it.
    public static class CityUmbrellas
    {
        // From the hand to the top, and from there down to the rim.
        public const float Stick=.93f,Drop=.21f;
        public const int Kinds=6;
        // Rain, 0 to 1, at which somebody opens it; over 1 for those who forgot theirs.
        public static float Opens(int look){int h=(look*7919+13)%101;return h<24?2:.04f+.22f*(h-24)/77f;}
        public static int Kind(int look)=>(look*31+7)%Kinds;
        private static TownPeople.Turn Between(Vector3 a,Vector3 b)
        {
            a=a.normalized;b=b.normalized;var c=Vector3.Cross(a,b);float w=1+Vector3.Dot(a,b);if(w<1e-4f)return TownPeople.Turn.About(1,180);
            float l=1/(float)Math.Sqrt(c.x*c.x+c.y*c.y+c.z*c.z+w*w);return new TownPeople.Turn(c.x*l,c.y*l,c.z*l,w*l);
        }
        public static void Hail(TownPeople.Person p,TownPeople.Turn[] local,Vector3 pelvis,double time)
        {
            const int upper=(int)TownPeople.Bone.RightUpperArm,fore=(int)TownPeople.Bone.RightForearm,hand=(int)TownPeople.Bone.RightHand;
            TownPeople.Reach(p,local,pelvis,TownPeople.Bone.RightUpperArm,out var turned);
            var chest=turned*local[upper].Back;
            var raised=Between(p.Joints[fore]-p.Joints[upper],new Vector3(.55f,.7f,.45f));
            var wave=Between(p.Joints[hand]-p.Joints[fore],new Vector3((float)Math.Sin(time*5)*.28f,1,.12f));
            local[upper]=chest.Back*raised;local[fore]=raised.Back*wave;
        }
        // Lifts the right hand before the chest. Gives the palm and the way of the stick, in the frame of the person.
        public static void Hold(TownPeople.Person p,TownPeople.Turn[] local,Vector3 pelvis,out Vector3 palm,out Vector3 way,bool own=false)
        {
            const int upper=(int)TownPeople.Bone.RightUpperArm,fore=(int)TownPeople.Bone.RightForearm,hand=(int)TownPeople.Bone.RightHand;
            var shoulder=TownPeople.Reach(p,local,pelvis,TownPeople.Bone.RightUpperArm,out var turned);var chest=turned*local[upper].Back;
            Vector3 a=p.Joints[fore]-p.Joints[upper],b=p.Joints[hand]-p.Joints[fore];float la=a.magnitude,lb=b.magnitude;
            var goal=shoulder+new Vector3(-.045f,-.17f,.27f)*(la+lb)*2;var d=goal-shoulder;float l=Math.Min(d.magnitude,(la+lb)*.985f);l=Math.Max(l,Math.Abs(la-lb)+.02f);d=d.normalized;goal=shoulder+d*l;
            // The elbow points down and a little outwards.
            float along=(la*la-lb*lb+l*l)/(2*l),off=(float)Math.Sqrt(Math.Max(0,la*la-along*along));var pole=new Vector3(.45f,-1,-.15f);pole=(pole-d*Vector3.Dot(pole,d)).normalized;
            var elbow=shoulder+d*along+pole*off;
            var first=Between(a,elbow-shoulder);local[upper]=chest.Back*first;
            var second=Between(b,goal-elbow);local[fore]=first.Back*second;
            ArmRoom.Of(p).Keep(local,pelvis,false);elbow=TownPeople.Reach(p,local,pelvis,TownPeople.Bone.RightForearm,out _);goal=TownPeople.Reach(p,local,pelvis,TownPeople.Bone.RightHand,out _);
            palm=goal+(goal-elbow).normalized*.075f;var head=TownPeople.Reach(p,local,pelvis,TownPeople.Bone.Head,out _);
            // Seen out of the own eyes the stick stands further off, or it would hide half the view.
            way=(head+(own?new Vector3(.26f,.47f,.24f):new Vector3(.05f,.47f,.05f))-palm).normalized;
        }
    }
}
