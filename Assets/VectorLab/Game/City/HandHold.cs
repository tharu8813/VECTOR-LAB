using System;
using UnityEngine;
using Turn=VectorLab.Research.TownPeople.Turn;
using Bone=VectorLab.Research.TownPeople.Bone;

namespace VectorLab.Research
{
    // How the hands of the townspeople hold things: the hand is turned to the thing and the thing lies where the hand then is.
    // All in the frame of the figure: x to the right, y up, z ahead.
    public static class HandHold
    {
        // From the wrist to a flat thing in the palm, along the fingers and out of the palm.
        public const float PhoneAlong=.088f,PhoneOut=.030f;
        // A telephone before the eyes, or at the right ear. Gives back where it is, the way its glass looks and where its top points.
        public static void Phone(TownPeople.Person who,CityLooks.Fit fit,FootPose pose,GripHand hand,Turn[] turns,Vector3 pelvis,bool ear,float share,out Vector3 at,out Vector3 glass,out Vector3 top)
        {
            share=share*share*(3-2*share);
            void Nod(Bone b,double ahead,double left){int i=(int)b;turns[i]=Turn.About(2,left*share)*Turn.About(0,ahead*share)*turns[i];}
            if(!ear){Nod(Bone.Neck,9,0);Nod(Bone.Head,15,0);}else Nod(Bone.Head,2,-5);
            var head=TownPeople.Reach(who,turns,pelvis,Bone.Head,out var turned);Vector3 Of(Vector3 p)=>head+turned*(p-who.Joints[(int)Bone.Head]);var mouth=Of(fit.Mouth);
            Vector3 place,along;
            if(ear)
            {
                // The glass at the cheek, from the ear down towards the corner of the mouth; the fingers lie along its back.
                top=(turned*new Vector3(.05f,.86f,-.42f)).normalized;place=Of(fit.Mouth+new Vector3(.092f,.052f,-.088f));glass=(turned*new Vector3(-1,.05f,.22f)).normalized;along=(top+turned*new Vector3(0,.1f,-.25f)).normalized;
            }
            else
            {
                // At the height of the chest, a little to the right, tilted to the eyes.
                var eyes=Of(fit.Mouth+new Vector3(0,.072f,-.01f));place=pelvis+new Vector3(.055f,.33f,.315f);glass=(eyes-place).normalized;top=(Vector3.up-glass*glass.y).normalized;along=(top*.72f+Vector3.Cross(top,glass).normalized*Sideways(top,glass)*.62f).normalized;
            }
            glass=(glass-along*Vector3.Dot(glass,along)).normalized;var turn=NozzleHold.To(hand.Palm,hand.Along,glass,along);pose.Set(turns,pelvis,place-turn*(hand.Along*PhoneAlong+hand.Palm*PhoneOut),turn,share,false);
            var wrist=TownPeople.Reach(who,turns,pelvis,Bone.RightHand,out var held);at=wrist+held*(hand.Along*PhoneAlong+hand.Palm*PhoneOut);glass=held*hand.Palm;
            var lies=turn*hand.Along;double lean=Vector3.Dot(top,lies);var across=(top-lies*(float)lean).normalized;var local=turn.Back*across;top=held*(hand.Along*(float)lean+local*(float)Math.Sqrt(Math.Max(0,1-lean*lean)));top=(top-glass*Vector3.Dot(top,glass)).normalized;
        }
        // The fingers of the right hand point to the left.
        private static float Sideways(Vector3 top,Vector3 glass)=>Vector3.Cross(top,glass).x>0?-1:1;
        // Something round between the fingers: its middle, its axis from the side of the little finger to the thumb, and its radius. Gives back where it is.
        public static void Round(TownPeople.Person who,FootPose pose,GripHand hand,Turn[] turns,Vector3 pelvis,Vector3 place,Vector3 axis,Vector3 along,float radius,float share,out Vector3 at,out Vector3 way)
        {
            pose.Grip(turns,pelvis,place,axis,along,hand,radius,share);var wrist=TownPeople.Reach(who,turns,pelvis,Bone.RightHand,out var held);
            at=wrist+held*(hand.Along*hand.BarAlong+hand.Palm*(GripHand.BarOut+radius-GripHand.BarRadius));way=(held*hand.Across).normalized;
        }
        // Both palms at the sides of a box that wide.
        public static void Box(TownPeople.Person who,FootPose pose,GripHand left,GripHand right,Turn[] turns,Vector3 pelvis,Vector3 middle,float half)
        {
            foreach(bool l in new[]{true,false}){var hand=l?left:right;float s=l?-1:1;var turn=NozzleHold.To(hand.Palm,hand.Along,new Vector3(-s,.12f,0).normalized,new Vector3(-s*.05f,-.28f,.95f).normalized);pose.Set(turns,pelvis,middle+new Vector3(s*(half+.004f),-.05f,-.02f)-turn*(hand.Along*.085f+hand.Palm*.018f),turn,1,l);}
        }
        // What hangs from the closed fingers of the left hand.
        public static void Hangs(TownPeople.Person who,GripHand hand,Turn[] turns,Vector3 pelvis,out Vector3 at,out Vector3 across)
        {
            var wrist=TownPeople.Reach(who,turns,pelvis,Bone.LeftHand,out var held);at=wrist+held*(hand.Along*.088f+hand.Palm*.024f);across=held*hand.Palm;across.y=0;across=across.sqrMagnitude<.05f?Vector3.right:across.normalized;
        }
    }
}
