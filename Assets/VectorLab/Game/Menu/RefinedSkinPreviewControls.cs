#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The switches and levers round the driver: what the keys and buttons do to
    // CarControls and the gear lever, and the view from the driver's seat.
    public sealed partial class RefinedSkinPreview
    {
        private readonly CarControls controls=new CarControls();
        private float shiftNoticeUntil;
        private float padSideBefore,padUpBefore;
        private static readonly int RainNearId=Shader.PropertyToID("_RainNear");
        private void Toast(UiIcon icon,string text){toastIcon=icon;toastText=text;toastUntil=Time.unscaledTime+ToastSeconds;}
        private bool ShiftNoticeShown=>Time.unscaledTime<shiftNoticeUntil;
        private void NoteShift(){displayedShiftDecision=powertrain.LastShiftDecision;shiftNoticeUntil=Time.unscaledTime+2.5f;}

        // ---- Gears and ignition ----

        // The first touch of the lever takes it over from the simple automatic.
        private bool TakeLever()
        {
            if(powertrain.Lever.HasValue)return false;
            powertrain.Select(powertrain.Gear<0?RefinedDrivingPowertrain.GearLever.Reverse:RefinedDrivingPowertrain.GearLever.Drive,DrivingForwardSpeed);
            Toast(UiIcon.Lever,PlayerText("LeverTaken"));return true;
        }
        private void MoveLever(int step)
        {
            if(spatialSession==null||powertrain.ManualTransmission)return;
            bool taken=TakeLever();if(!powertrain.Lever.HasValue)return;
            var to=(RefinedDrivingPowertrain.GearLever)Mathf.Clamp((int)powertrain.Lever.Value+step,0,3);
            // Past the end of D, a gear held by hand is let go.
            if(to==powertrain.Lever.Value&&!powertrain.Holding)return;
            powertrain.Select(to,DrivingForwardSpeed);NoteShift();
            if(!taken&&powertrain.Lever==to)Toast(UiIcon.Lever,PlayerText("Lever."+to));
        }
        private void ShiftGear(int step)
        {
            if(spatialSession==null)return;
            if(powertrain.ManualTransmission){gearRequest.Request(Mathf.Clamp(powertrain.Gear+step,-1,6));return;}
            TakeLever();if(powertrain.Lever!=RefinedDrivingPowertrain.GearLever.Drive)return;
            powertrain.Paddle(step);NoteShift();
        }
        private void TurnKey()
        {
            // With the engine of the test panel the key is held instead.
            if(spatialSession==null||spatialSession.ExperimentalIgnition||controls.Cranking)return;
            if(controls.EngineOn){controls.SwitchOff();Toast(UiIcon.Ignition,PlayerText("EngineStopped"));return;}
            if(powertrain.Lever==RefinedDrivingPowertrain.GearLever.Drive||powertrain.Lever==RefinedDrivingPowertrain.GearLever.Reverse)
            {Toast(UiIcon.Ignition,PlayerText("StartInPark"));return;}
            controls.Crank();
        }

        // ---- Switches ----

        private void SwitchLights(){SetHeadlights(controls.Lamps==CarControls.Beam.Off);}
        private void SwitchHighBeam(){if(controls.Lamps!=CarControls.Beam.Off)controls.Lamps=controls.Lamps==CarControls.Beam.High?CarControls.Beam.Low:CarControls.Beam.High;}
        private void SwitchWipers()
        {
            controls.Wiping=(CarControls.Wipers)(((int)controls.Wiping+1)%4);
            Toast(UiIcon.Wipers,PlayerText("Key.Wipers")+"  "+PlayerText("Wipers."+controls.Wiping));
        }
        private bool PadHeld(PadAction action)=>gamepadEnabled&&Application.isFocused&&Input.GetKey(PadButton(0,gameSettings.PadButton(action)));
        private void ReadControls()
        {
            if(spatialSession==null||!running||OnFoot)return;
            if(KeyPressed(DriveKey.GearUp))ShiftGear(1);
            if(KeyPressed(DriveKey.GearDown))ShiftGear(-1);
            if(KeyPressed(DriveKey.LeverOn))MoveLever(1);
            if(KeyPressed(DriveKey.LeverBack))MoveLever(-1);
            bool pad=gamepadEnabled&&gamepadArmed&&menu!=null;
            if(KeyPressed(DriveKey.Starter)||pad&&Input.GetKeyDown(PadButton(padProfile.ButtonDevice,padProfile.StarterButton)))TurnKey();
            if(KeyPressed(DriveKey.Lights))SwitchLights();
            if(KeyPressed(DriveKey.HighBeam))SwitchHighBeam();
            if(KeyPressed(DriveKey.SignalLeft))controls.Indicate(CarControls.Signal.Left);
            if(KeyPressed(DriveKey.SignalRight))controls.Indicate(CarControls.Signal.Right);
            if(KeyPressed(DriveKey.Hazards))controls.ToggleHazards();
            if(KeyPressed(DriveKey.Wipers))SwitchWipers();
            float side=0,up=0;
            if(pad&&!padProfile.ExplicitDevices){side=DPad(5);up=DPad(6);}
            if(side<-.5f&&padSideBefore>=-.5f)controls.Indicate(CarControls.Signal.Left);
            if(side>.5f&&padSideBefore<=.5f)controls.Indicate(CarControls.Signal.Right);
            if(up>.5f&&padUpBefore<=.5f)SwitchHighBeam();
            if(up<-.5f&&padUpBefore>=-.5f)SwitchWipers();
            padSideBefore=side;padUpBefore=up;
            // With the lamps off, the lever only flashes.
            controls.Flash=controls.Lamps==CarControls.Beam.Off&&(KeyHeld(DriveKey.HighBeam)||up>.5f);
            bool horn=KeyHeld(DriveKey.Horn)||pad&&PadHeld(PadAction.Horn);
            if(horn&&!controls.Horn)cityLife?.Honk();
            controls.Horn=horn;
        }
        private float DPad(int axis)=>axis==padProfile.SteerAxis||axis==padProfile.ThrottleAxis||axis==padProfile.BrakeAxis?0:PadAxis(0,axis);
        // Once a frame, after the car has its pose.
        private void WorkControls()
        {
            bool cranking=controls.Cranking;
            if(running)controls.Step(Mathf.Min(Time.deltaTime,.1f),steering,Raining?weather.Rain:0);
            if(cranking&&controls.EngineOn)Toast(UiIcon.Ignition,PlayerText("EngineStarted"));
            bool inside=InDriverSeat;
            Shader.SetGlobalFloat(RainNearId,inside?1.7f:.7f);
            carView?.Work(controls,Raining,inside,steering);
            if(running){tripMetres+=Mathf.Abs(DrivingForwardSpeed)*Time.deltaTime;tripSeconds+=Time.deltaTime;}
            carView?.Signals(controls.LeftLit,controls.RightLit,powertrain.Gear<0&&controls.EngineOn);
        }
        private void ResetControls()
        {
            // Lamps, wipers and the rain on the glass outlast a new car.
            var lamps=controls.Lamps;var wiping=controls.Wiping;controls.Reset();controls.Lamps=lamps;controls.Wiping=wiping;
            padSideBefore=padUpBefore=0;tripMetres=tripSeconds=0;
        }

        // ---- Driver's seat ----

        private float outsideNear=-1;
        private bool InDriverSeat=>cameraMode==RefinedDrivingHandling.CameraMode.Driver&&carView!=null&&!cityFixed&&!OnFoot;
        // Follows the exposure, so the cabin keeps its share of the picture by day. At night it stays dark, and the grey sky of a rainy day is bright enough.
        private float CabinCandela=>Mathf.Max(0,skyLook.Mix(1.5f*(1-weather.Cover),.6f,0))*Mathf.Pow(2,Mathf.Lerp(skyLook.Exposure,skyLook.Covered,weather.Cover));
        // No more pictures for the mirrors once the eye is elsewhere.
        private void LeaveSeat()
        {if(outsideNear>0)drivingCamera.nearClipPlane=outsideNear;carView?.Mirrors(drivingCamera,false,false,false,null,null,0);}
        private bool DriverCamera(float speed)
        {
            bool inside=InDriverSeat;
            if(!inside){LeaveSeat();return false;}
            if(outsideNear<0)outsideNear=drivingCamera.nearClipPlane;
            drivingCamera.nearClipPlane=.05f;
            cameraOrbit.Step(Time.unscaledDeltaTime,speed);
            carView.Cabin(out var origin,out var turn);
            var eye=origin+turn*CarView.DriverEye;var look=turn*Quaternion.Euler(Mathf.Clamp(cameraOrbit.Pitch,-40,55)+4,Mathf.Clamp(cameraOrbit.Yaw,-150,150),0);
            drivingCamera.transform.position=transform.TransformPoint(eye);drivingCamera.transform.rotation=transform.rotation*look;
            drivingCamera.fieldOfView=60;cameraSnap=true;
            carView.Mirrors(drivingCamera,true,PictureNow.Mirrors,powertrain.Gear<0&&controls.EngineOn,controls.EngineOn||controls.Cranking?clusterPicture:null,controls.EngineOn?middlePicture:null,CabinCandela);return true;
        }

        // For pictures: -vector-controls view=driver,wipers=slow,signal=left,beam=high,lever=drive,hazards=on,engine=off,after=6,yaw=150,hud=on
        private void ControlsFromCommandLine(string[] args)
        {
            int at=Array.IndexOf(args,"-vector-controls");if(at<0||at+1>=args.Length)return;
            foreach(string part in args[at+1].Split(','))
            {
                var pair=part.Split('=');string value=pair.Length>1?pair[1]:"";
                T Named<T>()where T:struct=>(T)Enum.Parse(typeof(T),value,true);
                switch(pair[0])
                {
                    case "view":cameraMode=Named<RefinedDrivingHandling.CameraMode>();break;
                    case "wipers":controls.Wiping=Named<CarControls.Wipers>();break;
                    case "signal":controls.Indicate(Named<CarControls.Signal>());break;
                    case "beam":SetHeadlights(true);controls.Lamps=Named<CarControls.Beam>();break;
                    case "lever":powertrain.Select(Named<RefinedDrivingPowertrain.GearLever>(),0);break;
                    case "hazards":controls.ToggleHazards();break;
                    case "engine":controls.SwitchOff();break;
                    case "hud":showDrivingHud=true;break;
                    case "yaw":cameraOrbit.Turn(float.Parse(value,System.Globalization.CultureInfo.InvariantCulture),0);break;
                    // Rain and wipers have worked for so many seconds.
                    case "after":for(float t=float.Parse(value,System.Globalization.CultureInfo.InvariantCulture);t>0;t-=1/60f)controls.Step(1/60f,0,Raining?weather.Rain:0);break;
                    case "parking":spatialParkingBrake=true;break;
                    default:throw new ArgumentException("Unknown control "+part);
                }
            }
        }
    }
}
#endif
