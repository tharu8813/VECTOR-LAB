using System;
using VectorLab.Game.Menu;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The curves of stick and triggers, the handbrake button and the two menus of the pad.
    public static class PadFeelChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            foreach(float speed in new[]{0f,8,20,28,60})
            {
                float before=-2;
                for(int i=-100;i<=100;i++)
                {
                    float x=i/100f,y=PadFeel.Steer(x,speed);Require(y>before&&Math.Abs(y+PadFeel.Steer(-x,speed))<1e-6f&&Math.Abs(y)<=Math.Abs(x)+1e-6f,"Steering rises evenly");before=y;
                }
                Require(PadFeel.Steer(0,speed)==0&&Math.Abs(PadFeel.Steer(1,speed)-1)<1e-6f,"Full stick is full steering");
            }
            Require(PadFeel.Steer(.2f,28)<PadFeel.Steer(.2f,0)*.65f,"Finer in the middle at speed");
            Require(PadFeel.Steer(float.NaN,5)==0&&PadFeel.Gas(float.NaN)==0,"Nothing from nothing");
            Require(PadFeel.Gas(0)==0&&PadFeel.Gas(1)==1&&PadFeel.Brake(1)==1&&PadFeel.Gas(.5f)<.45f&&PadFeel.Gas(.5f)>.3f,"Pedals begin gently and end full");

            var hand=new HandBrake();
            Require(hand.Step(false,true,true,0)&&!hand.Pulled&&hand.Step(true,false,false,0)&&!hand.Step(true,true,true,0),"A switch while standing");
            Require(hand.Step(false,true,true,12)&&hand.Pulled&&hand.Step(true,false,true,3)&&hand.Step(true,false,true,0)&&!hand.Step(true,false,false,0)&&!hand.Pulled,"A handbrake while moving, gone with the finger");
            Require(!hand.Step(true,true,true,12)&&!hand.Pulled,"Driving off with it on: the press lets go");

            for(int count=2;count<=10;count++)for(int i=0;i<count;i++)
            {
                double a=i*2*Math.PI/count;Require(PadWheel.Slot((float)Math.Sin(a),-(float)Math.Cos(a),count)==i,"Slots go round clockwise from the top");
            }
            Require(PadWheel.Slot(.3f,-.3f,8)==-1&&PadWheel.Slot(.3f,-.3f,8,5)==5,"A resting stick changes nothing");
            double edge=25*Math.PI/180;Require(PadWheel.Slot((float)Math.Sin(edge),-(float)Math.Cos(edge),8,0)==0&&PadWheel.Slot((float)Math.Sin(edge),-(float)Math.Cos(edge),8)==1,"No flicker at a border");
            var w=new PadWheel();
            Require(w.Step(true,false,false,0,0,8)==-1&&w.Open&&w.Pick==-1&&w.Step(false,false,false,0,0,8)==-1&&!w.Open,"A tap does nothing");
            w.Step(true,false,false,0,0,8);w.Step(true,false,false,1,0,8);Require(w.Moved&&w.Pick==2,"Aimed right");w.Step(true,false,false,.1f,0,8);
            Require(w.Pick==2&&w.Step(false,false,false,0,0,8)==2&&!w.Open,"Let go does it, also with the thumb back");
            w.Step(true,false,false,0,0,8);w.Step(true,false,false,0,1,8);Require(w.Step(true,true,false,0,1,8)==4&&w.Step(true,true,false,0,1,8)==4&&w.Open&&w.Step(false,false,false,0,0,8)==-1,"Confirmed as often as wanted, not again on letting go");
            w.Step(true,false,false,0,0,8);w.Step(true,false,false,0,1,8);Require(w.Step(true,false,true,0,1,8)==-1&&!w.Open&&w.Step(true,false,false,0,1,8)==-1&&!w.Open&&w.Step(false,false,false,0,0,8)==-1,"Cancelled until the next press");
            // Opened while looking to the right.
            Require(w.Step(true,false,false,1,0,8)==-1&&w.Pick==-1&&w.Step(true,false,false,1,.05f,8)==-1&&w.Pick==-1&&w.Step(false,false,false,1,0,8)==-1,"Looking around is no choice");
            w.Step(true,false,false,1,0,8);w.Step(true,false,false,0,0,8);w.Step(true,false,false,1,0,8);Require(w.Step(false,false,false,1,0,8)==2,"But the same way anew is");

            var rumble=new SpatialGamepadRumble();var calm=new SpatialGamepadRumble.Input(0,0);rumble.Step(1/120.0,calm);rumble.Tap(.5);
            Require(rumble.Step(1/120.0,calm).High>=.5,"A tick is felt");for(int i=0;i<30;i++)rumble.Step(1/120.0,calm);Require(rumble.Current.High==0&&rumble.Current.Low==0,"And is over at once");
            Debug.Log("VECTOR LAB PAD FEEL PASS | curves, handbrake, two menus");
        }
    }
}
