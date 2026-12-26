using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Four sensors in each bumper: how far the nearest thing is, and on which side.
    public sealed class ParkingSensors
    {
        public const float RearReach=1.5f,FrontReach=.9f;
        // Lower things, such as kerbs, pass under the beam; higher ones hang over it.
        private const float Low=.3f,High=1.5f;
        private static readonly float[] Across={-.72f,-.26f,.26f,.72f};
        private readonly Vector3[] from=new Vector3[8];
        private Vector3 ahead;
        private float ground;
        // Metres; Far when nothing is there. The side is -1 left to 1 right.
        public const float Far=99;
        public float Rear { get; private set; }=Far;
        public float Front { get; private set; }=Far;
        public float RearSide { get; private set; }
        public float FrontSide { get; private set; }
        // Middle of the car, its level heading, and how far its two ends are from the middle.
        public void Begin(Vector3 center,Vector3 heading,float toFront,float toRear,float groundHeight)
        {
            Rear=Front=Far;RearSide=FrontSide=0;ahead=heading;ground=groundHeight;var right=new Vector3(heading.z,0,-heading.x);
            for(int i=0;i<4;i++)
            {
                // The outer ones sit a little further in, round the corner of the bumper.
                float back=i==0||i==3?.14f:0;
                from[i]=center+right*Across[i]-heading*(toRear-back);from[i+4]=center+right*Across[i]+heading*(toFront-back);
            }
        }
        public void Box(Vector3 min,Vector3 max)
        {
            if(max.y<ground+Low||min.y>ground+High)return;
            for(int i=0;i<8;i++)See(i,new Vector3(Mathf.Clamp(from[i].x,min.x,max.x),0,Mathf.Clamp(from[i].z,min.z,max.z)));
        }
        // Something turned: its middle, its heading, half its length and width.
        public void Turned(Vector3 middle,Vector3 along,float length,float width)
        {
            var side=new Vector3(along.z,0,-along.x);
            for(int i=0;i<8;i++)
            {
                var d=from[i]-middle;d.y=0;
                See(i,middle+along*Mathf.Clamp(Vector3.Dot(d,along),-length,length)+side*Mathf.Clamp(Vector3.Dot(d,side),-width,width));
            }
        }
        private void See(int i,Vector3 at)
        {
            bool rear=i<4;var d=at-from[i];d.y=0;float far=d.magnitude;if(far>(rear?RearReach:FrontReach))return;
            // Only what lies out of the bumper; touching counts from any side.
            float outwards=Vector3.Dot(d,ahead)*(rear?-1:1);if(far>.05f&&outwards<.35f*far)return;
            if(rear){if(far<Rear){Rear=far;RearSide=Across[i]/.72f;}}else if(far<Front){Front=far;FrontSide=Across[i-4]/.72f;}
        }
    }
}
