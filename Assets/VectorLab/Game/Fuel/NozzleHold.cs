using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;

namespace VectorLab.Research
{
    // How the nozzle of a pump sits in the neck of a tank and in a hand. In its own frame it points along +z with the
    // handle, the spout bends down in front and the lever hangs below.
    public static class NozzleHold
    {
        // The middle of the handle where the hand closes, the end of the spout and the way it points.
        public static readonly Vector3 Bar=new Vector3(0,-.006f,-.135f),Tip=new Vector3(0,-.168f,.230f);
        private const double Bend=37.5;
        // How far the spout goes in, m, and how far before the mouth it is lined up.
        public const float Depth=.085f,Before=-.045f;
        public const float BarRadius=.021f;
        // Seconds from lined up to in, and the time the flap takes.
        public const float Slide=.55f;
        public struct Pose
        {
            public Vector3 At,Forward,Up;
            public Vector3 Point(Vector3 own){var right=Vector3.Cross(Up,Forward);return At+right*own.x+Up*own.y+Forward*own.z;}
            public Vector3 Handle=>Point(Bar);
        }
        // With the end of the spout so far beyond the mouth of the neck.
        public static Pose In(Vector3 mouth,Vector3 way,float deep)
        {
            double a=Bend*Math.PI/180;float c=(float)Math.Cos(a),s=(float)Math.Sin(a);var rawUp=Vector3.up-way*way.y;var up=rawUp.sqrMagnitude>1e-4f?rawUp.normalized:Vector3.Cross(way,Vector3.right).normalized;var p=new Pose{Forward=way*c+up*s,Up=up*c-way*s};p.At=mouth+way*deep-p.Point(Tip);return p;
        }
        // On the way about, in the frame of who carries it: before the right hip, the spout up.
        public static readonly Vector3 CarryBar=new Vector3(.255f,.985f,.255f),CarryForward=new Vector3(0,.80f,.60f),CarryDown=new Vector3(0,-.60f,.80f);
        // Where the feet belong while it is in: from the handle, out of the car and to the front of it.
        // The arm of whoever holds it stays a little bent; who has to reach lower leans over.
        private const double Wrist=.05,Back=.40;
        private static double Shoulder(TownPeople.Person p)=>p.Joints[(int)TownPeople.Bone.RightUpperArm].y;
        private static double Arm(TownPeople.Person p)
        {int a=(int)TownPeople.Bone.RightUpperArm;return((p.Joints[a+1]-p.Joints[a]).magnitude+(p.Joints[a+2]-p.Joints[a+1]).magnitude)*.94;}
        // How much lower the shoulder has to be, m. Not nearer than the belly allows: from there the hand is a bit before the shoulder.
        private static double Low(TownPeople.Person p,double handle){double arm=Arm(p);return Math.Max(0,Shoulder(p)-handle-Wrist-Math.Sqrt(arm*arm-.21*.21)+.03);}
        private const double MostLean=42*Math.PI/180;
        public static float Lean(TownPeople.Person p,double handle)=>(float)(3+Math.Acos(Math.Max(Math.Cos(MostLean),1-Low(p,handle)/Back))*180/Math.PI);
        // The rest comes from the knees.
        public static float Sink(TownPeople.Person p,double handle)=>(float)Math.Min(.32,Math.Max(0,Low(p,handle)-Back*(1-Math.Cos(MostLean))));
        public static float Stand(TownPeople.Person p,double handle)
        {double arm=Arm(p),lean=Lean(p,handle)*Math.PI/180,drop=Shoulder(p)-Back*(1-Math.Cos(lean))-Sink(p,handle)-handle-Wrist;return(float)Math.Max(.37,.03+Math.Sqrt(Math.Max(.012,arm*arm-drop*drop))+Back*Math.Sin(lean));}
        // The handle lies aslant in the hand, as in any pistol grip: the way of the bar and of the fingers for the hand.
        public static void Aslant(Vector3 forward,Vector3 down,double degrees,out Vector3 way,out Vector3 along)
        {float c=(float)Math.Cos(degrees*Math.PI/180),s=(float)Math.Sin(degrees*Math.PI/180);along=down*c+forward*s;way=forward*c-down*s;}
        public const double Slant=42;
        public const float Aside=.185f;
        // The turn that brings two directions of a thing, square to each other, to two others.
        public static Turn To(Vector3 a,Vector3 b,Vector3 wa,Vector3 wb)
        {
            wa=wa.normalized;wb=(wb-wa*Vector3.Dot(wa,wb)).normalized;var first=FootPose.Between(a,wa);var now=first*b;now=(now-wa*Vector3.Dot(now,wa)).normalized;
            double angle=Math.Atan2(Vector3.Dot(Vector3.Cross(now,wb),wa),Vector3.Dot(now,wb));float s=(float)Math.Sin(angle*.5);return new Turn(wa.x*s,wa.y*s,wa.z*s,(float)Math.Cos(angle*.5))*first;
        }
    }
}
