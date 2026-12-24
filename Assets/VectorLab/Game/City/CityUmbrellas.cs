using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Umbrellas of the people in the street: their shape, who has one, and the arm that holds it.
    public static class CityUmbrellas
    {
        // From the hand to the top, and half the width.
        public const float Stick=.93f,Radius=.52f,Drop=.17f;
        public const int Kinds=6;
        // Rain, 0 to 1, at which somebody opens it; over 1 for those who forgot theirs.
        public static float Opens(int look){int h=(look*7919+13)%101;return h<24?2:.04f+.22f*(h-24)/77f;}
        public static int Kind(int look)=>(look*31+7)%Kinds;
        public static SpatialDrivingRoadPreset.SurfaceMesh Canopy()
        {
            var b=new MapBuilder();const int ribs=8,across=4,down=5;
            // Cloth hangs through between the ribs and pulls the rim inwards there.
            Vector3 P(int panel,int i,int j,float inside)
            {
                float f=i/(float)across,t=j/(float)down,sag=4*f*(1-f);double a=2*Math.PI*(panel+f)/ribs;float r=Radius*t*(1-.075f*sag*t*t)-inside;
                return new Vector3(r*(float)Math.Cos(a),Stick-Drop*(.25f*t+.75f*t*t)-.018f*sag*t-inside,r*(float)Math.Sin(a));
            }
            for(int p=0;p<ribs;p++)for(int i=0;i<across;i++)for(int j=0;j<down;j++)
            {
                b.Quad(P(p,i,j,0),P(p,i,j+1,0),P(p,i+1,j+1,0),P(p,i+1,j,0),Vector3.up);
                b.Quad(P(p,i,j,.0015f),P(p,i,j+1,.0015f),P(p,i+1,j+1,.0015f),P(p,i+1,j,.0015f),Vector3.down);
            }
            return b.ToMesh();
        }
        public static SpatialDrivingRoadPreset.SurfaceMesh Frame()
        {
            var b=new MapBuilder();b.Rod(new Vector3(0,-.02f,0),new Vector3(0,Stick+.045f,0),.0055f,.0045f,7);
            b.Rod(new Vector3(0,-.13f,0),new Vector3(0,.03f,0),.013f,.011f,9);b.Rod(new Vector3(0,Stick-.30f,0),new Vector3(0,Stick-.26f,0),.012f,.012f,8);
            for(int k=0;k<8;k++)
            {
                double a=2*Math.PI*k/8;var way=new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a));
                for(int j=0;j<5;j++){float t=j/5f,u=(j+1)/5f;Vector3 P(float q)=>way*(Radius*q)+Vector3.up*(Stick-Drop*(.25f*q+.75f*q*q)-.005f);b.Rod(P(t),P(u),.0022f,.0022f,4,false);}
                b.Rod(Vector3.up*(Stick-.27f),way*(Radius*.45f)+Vector3.up*(Stick-Drop*.264f-.006f),.0022f,.0022f,4,false);
            }
            return b.ToMesh();
        }
        private static TownPeople.Turn Between(Vector3 a,Vector3 b)
        {
            a=a.normalized;b=b.normalized;var c=Vector3.Cross(a,b);float w=1+Vector3.Dot(a,b);if(w<1e-4f)return TownPeople.Turn.About(1,180);
            float l=1/(float)Math.Sqrt(c.x*c.x+c.y*c.y+c.z*c.z+w*w);return new TownPeople.Turn(c.x*l,c.y*l,c.z*l,w*l);
        }
        // Lifts the right hand before the chest. Gives the palm and the way of the stick, in the frame of the person.
        public static void Hold(TownPeople.Person p,TownPeople.Turn[] local,Vector3 pelvis,out Vector3 palm,out Vector3 way)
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
            palm=goal+(goal-elbow).normalized*.075f;var head=TownPeople.Reach(p,local,pelvis,TownPeople.Bone.Head,out _);
            way=(head+new Vector3(.05f,.47f,.05f)-palm).normalized;
        }
    }
}
