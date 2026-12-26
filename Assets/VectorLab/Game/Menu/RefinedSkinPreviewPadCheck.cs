#if UNITY_5_3_OR_NEWER
using System.Collections;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Part of the menu check: the car driven with a pad that is only pretended, by the
    // same way every press takes from Windows to the car.
    public sealed partial class RefinedSkinPreview
    {
        private const ushort PadA=0x1000,PadB=0x2000,PadX=0x4000,PadLb=0x0100,PadRb=0x0200,PadUp=1,PadDown=2,PadLeft=4,PadRight=8,PadView=0x20;
        private IEnumerator PadCheck(string folder)
        {
            gameSettings.ResetPad();ApplyMenuSettings();
            bool scripted=scriptedDrive;scriptedDrive=false;
            var lamps=controls.Lamps;
            IEnumerator Hold(int buttons,float rx=0,float ry=0,float gas=0,float brake=0,float lx=0,int frames=4)
            {
                xinputPads.Pretend=new XInputPads.State{Buttons=(ushort)buttons,Rx=(short)(rx*32767),Ry=(short)(-ry*32767),Lx=(short)(lx*32767),RightTrigger=(byte)(gas*255),LeftTrigger=(byte)(brake*255)};
                for(int i=0;i<frames;i++)yield return null;
            }
            IEnumerator Drive(int ticks){int end=completed+ticks;float late=Time.unscaledTime+20;while(completed<end&&Time.unscaledTime<late)yield return null;}
            yield return Hold(0,frames:12);
            MenuCheckRequire(padDirect&&gamepadArmed,"The pretended pad is taken");
            yield return Hold(0,gas:1,lx:.5f);yield return Drive(150);
            MenuCheckRequire(menuPadUsed&&lastThrottle>.99f&&steering>.5f&&DrivingForwardSpeed>3,"Trigger and stick drive: "+DrivingForwardSpeed+" m/s, "+steering);
            // Up lights, down hazards, left and right signals, at the first frames of the press.
            yield return Hold(PadUp,gas:1);var first=controls.Lamps;yield return Hold(0,gas:1);yield return Hold(PadUp,gas:1);yield return Hold(0,gas:1);
            MenuCheckRequire(first==CarControls.Beam.Low&&controls.Lamps==CarControls.Beam.High,"D-pad up: "+first+", "+controls.Lamps);controls.Lamps=lamps;
            yield return Hold(PadLeft,gas:1);bool left=controls.Turning==CarControls.Signal.Left;yield return Hold(0,gas:1);yield return Hold(PadLeft,gas:1);yield return Hold(0,gas:1);
            MenuCheckRequire(left&&controls.Turning==CarControls.Signal.Off,"D-pad left");
            yield return Hold(PadDown,gas:1);bool hazards=controls.Hazards;yield return Hold(0,gas:1);yield return Hold(PadDown,gas:1);yield return Hold(0,gas:1);
            MenuCheckRequire(hazards&&!controls.Hazards,"D-pad down");
            // The wheel of the car: wipers one step on letting go, with the gas still down.
            float yaw=cameraOrbit.Yaw;var wiping=controls.Wiping;
            yield return Hold(PadLb,gas:1);MenuCheckRequire(carWheel.Open&&carWheel.Pick<0,"The wheel opens");
            yield return Hold(PadLb,.71f,-.71f,1);MenuCheckRequire(carWheel.Pick==1&&controls.Wiping==wiping&&lastThrottle>.99f&&Mathf.Abs(cameraOrbit.Yaw-yaw)<.01f,"Aimed at the wipers, driving on, the view still");
            yield return MenuCheckPicture(folder,"07-pad-wheel");
            yield return Hold(0,gas:1);MenuCheckRequire(!WheelOpen&&controls.Wiping!=wiping,"Letting go switches the wipers");
            // Confirmed twice without letting go, and no parking brake from the same button.
            yield return Hold(PadLb,gas:1);yield return Hold(PadLb,.71f,-.71f,1);
            for(int i=0;i<2;i++){yield return Hold(PadLb|PadA,.71f,-.71f,1);yield return Hold(PadLb,.71f,-.71f,1);}
            int now=(int)controls.Wiping;yield return Hold(0,gas:1);
            MenuCheckRequire(now==((int)wiping+3)%4&&(int)controls.Wiping==now&&!spatialParkingBrake,"Confirmed twice, once each: "+controls.Wiping);controls.Wiping=wiping;
            // Cancelled: nothing happens, and B is no gear.
            int gear=powertrain.Gear;yield return Hold(PadLb,gas:1);yield return Hold(PadLb,.71f,-.71f,1);yield return Hold(PadLb|PadB,.71f,-.71f,1);yield return Hold(0,gas:1);
            MenuCheckRequire(controls.Wiping==wiping&&!WheelOpen&&!powertrain.Holding,"Cancelled, gear "+gear);
            // The trip: volume on the D-pad instead of the lights.
            float volume=gameSettings.RadioVolume;yield return Hold(PadRb,gas:1);yield return Hold(PadRb|PadDown,gas:1);yield return Hold(PadRb,gas:1);
            MenuCheckRequire(lifeWheel.Open&&gameSettings.RadioVolume<volume-.05f&&!controls.Hazards,"Volume");yield return MenuCheckPicture(folder,"07-pad-trip");yield return Hold(0,gas:1);gameSettings.RadioVolume=volume;
            // Handbrake for as long as it is held; standing, a switch.
            yield return Hold(PadA);bool pulled=spatialParkingBrake&&handBrake.Pulled;yield return Drive(30);yield return Hold(0);
            MenuCheckRequire(pulled&&!spatialParkingBrake,"Handbrake while driving");
            var view=cameraMode;yield return Hold(PadView);yield return Hold(0);MenuCheckRequire(cameraMode!=view,"View");cameraMode=view;cameraSnap=true;
            yield return Hold(0,brake:1);float late_=Time.unscaledTime+12;while(Mathf.Abs(DrivingForwardSpeed)>.2f&&Time.unscaledTime<late_)yield return null;
            yield return Hold(0,frames:10);yield return Hold(PadA);yield return Hold(0);bool parked=spatialParkingBrake&&!handBrake.Pulled;yield return Hold(PadA);yield return Hold(0);
            MenuCheckRequire(parked&&!spatialParkingBrake,"Parking brake while standing: "+DrivingForwardSpeed+" m/s");
            // The brake pressed anew drives backwards.
            yield return Hold(0,brake:1);yield return Drive(200);MenuCheckRequire(DrivingForwardSpeed<-.5f,"The brake backs: "+DrivingForwardSpeed);
            yield return Hold(0,gas:1);yield return Drive(300);MenuCheckRequire(DrivingForwardSpeed>1,"And away again");
            Debug.Log("VECTOR LAB PAD CHECK PASS | driving, D-pad, two wheels, handbrake");
            xinputPads.Pretend=null;menuPadUsed=false;CloseWheels();handBrake.Reset();scriptedDrive=scripted;
            for(int i=0;i<4;i++)yield return null;
        }
    }
}
#endif
