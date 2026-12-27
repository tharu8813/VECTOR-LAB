using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // A door opened by hand: the palm reaches the leaf all the way, and the leaf is out of the way of the body.
    public static class DoorPushChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Door: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        public static void Run()
        {
            var all=TownPeople.Parse(System.IO.File.ReadAllBytes("Assets/VectorLab/Game/City/Resources/People/People.bytes"));var turns=new TownPeople.Turn[TownPeople.Bones];double far=0,flat=1,room=9;string where="";
            foreach(var who in all.People)foreach(bool left in new[]{false,true})
            {
                var pose=new FootPose(all,who);var hand=new GripHand(who,who.Shapes[0],left);int side=left?-1:1;float last=0;
                foreach(double wide in new[]{.75,1.0})for(double ahead=DoorPush.Palm;ahead>-.3;ahead-=.04)
                {
                    float open=DoorPush.Open(ahead,wide);if(ahead<DoorPush.Palm-.01){Require(open>=last,"It only opens");}last=ahead-.04>-.3?open:0;double angle=open*DoorPush.Swing*Math.PI/180;
                    // In the frame of the figure: the hinge on the other side, the free edge on the side of the hand.
                    var hinge=new Vector3((float)(-side*wide*.5),0,(float)ahead);var along=new Vector3((float)(side*Math.Cos(angle)),0,(float)Math.Sin(angle));var into=new Vector3((float)(-side*Math.Sin(angle)),0,(float)Math.Cos(angle));
                    for(double s=0;s<=wide;s+=.05){var p=hinge+along*(float)s;room=Math.Min(room,Math.Sqrt(p.x*p.x+p.z*p.z)+(ahead<-.1?1:0));}
                    if(!DoorPush.Touches(ahead,0,open))continue;var palm=hinge+along*(float)(wide*DoorPush.Grip)+Vector3.up*DoorPush.High-into*.024f;
                    all.Pose(who,.2,1.1,0,0,turns,out var hip);pose.Press(turns,hip,palm,into,hand,1,left);var bone=left?TownPeople.Bone.LeftHand:TownPeople.Bone.RightHand;var wrist=TownPeople.Reach(who,turns,hip,bone,out var world);
                    foreach(var t in turns)Require(!float.IsNaN(t.X+t.Y+t.Z+t.W),"Numbers");double off=(wrist+world*(hand.Along*.075f+hand.Palm*.020f)-palm).magnitude;if(off>far){far=off;where=F($"{who.Name} {(left?"left":"right")}, {ahead:F2} m before a door of {wide:F2}");}flat=Math.Min(flat,Vector3.Dot(world*hand.Palm,into));
                }
            }
            string text=F($"palm at most {far*100:F1} cm off ({where}), flat to {Math.Acos(Math.Min(1,flat))*180/Math.PI:F0} degrees, the leaf keeps {room*100:F0} cm from the middle of the body");
            Require(DoorPush.Open(2,1)==0&&DoorPush.Open(-.4,1)==1&&DoorPush.Open(-2,1)==0,"Open while they go through");Debug.Log("DOOR | "+text);Require(far<.10&&flat>.8&&room>.08,text);Debug.Log("VECTOR LAB DOOR PUSH PASS | "+text);
        }
    }
}
