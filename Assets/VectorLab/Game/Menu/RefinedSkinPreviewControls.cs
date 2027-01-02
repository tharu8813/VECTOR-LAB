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
            Toast(UiIcon.Lever,PlayerText(powertrain.PedalLever?"Lever."+powertrain.Lever.Value:"LeverTaken"));return true;
        }
        // With the simple automatic, whoever keeps a pedal down wants to drive: the engine starts and the parking brake lets go.
        private float awaySeconds;
        private bool scriptedHelps;
        private bool EngineDead=>spatialSession?.Harm!=null&&spatialSession.Harm.Stopped;
        private bool SimpleAutomatic=>spatialSession!=null&&!powertrain.ManualTransmission&&(gameSettings==null||gameSettings.Gears==GearMode.Automatic);
        private void DriveAway(float pedal,float speed)
        {
            powertrain.PedalLever=SimpleAutomatic;
            if(!SimpleAutomatic||pedal<.2f){awaySeconds=0;return;}
            awaySeconds+=Dt;if(awaySeconds<.25f)return;
            if(!controls.EngineOn&&!controls.Cranking&&!EngineDead&&!fuel.Empty&&!spatialSession.ExperimentalIgnition){controls.Crank();Toast(UiIcon.Ignition,PlayerText("StartsItself"));}
            if(spatialParkingBrake&&!handBrake.Pulled&&Mathf.Abs(speed)<=.35f){spatialParkingBrake=false;Toast(UiIcon.Parking,PlayerText("BrakeLetsGo"));}
        }
        // The brake of the pad, pressed anew while the car stands, drives an automatic backwards until it is let go.
        private readonly BrakeTrigger brakeTrigger=new BrakeTrigger();
        private bool PadBacks(float gas,float speed)=>brakeTrigger.Step(padBrake,gas,speed,!powertrain.ManualTransmission);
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
        // The two gear buttons of a pad with an automatic: the lever while standing, the gears of D on the way.
        // The simplest automatic needs neither. A steering wheel keeps its lever on them.
        private void PadGears(int step,bool wheel)
        {
            if(menu!=null&&!wheel&&step>0&&!OnFoot&&(Piloted||gameSettings.Gears==GearMode.Automatic)){ToggleAutopilot();return;}if(Piloted)return;
            if(menu==null||wheel){if(powertrain.Lever.HasValue)MoveLever(step);return;}
            if(gameSettings.Gears!=GearMode.Lever)return;
            if(Mathf.Abs(DrivingForwardSpeed)<1.5f)MoveLever(step);else ShiftGear(step);
        }
        // What thumb and fingers mean, only for a pad in the hands.
        private bool InHands=>menu!=null&&!padProfile.ExplicitDevices&&!padProfile.HasCalibration;
        private float PadSteer=>InHands?PadFeel.Steer(padSteer,DrivingForwardSpeed):padSteer;
        private float PadGas=>InHands?PadFeel.Gas(padThrottle):padThrottle;
        private float PadStop=>InHands?PadFeel.Brake(padBrake):padBrake;
        private readonly HandBrake handBrake=new HandBrake();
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
            if(EngineDead){Toast(UiIcon.Engine,PlayerText("Notice.EngineFailed"));return;}
            if(fuel.Empty){Toast(UiIcon.Fuel,PlayerText("FuelEmpty"));return;}
            if(!SimpleAutomatic&&(powertrain.Lever==RefinedDrivingPowertrain.GearLever.Drive||powertrain.Lever==RefinedDrivingPowertrain.GearLever.Reverse))
            {Toast(UiIcon.Ignition,PlayerText("StartInPark"));return;}
            controls.Crank();
        }

        // ---- Switches ----

        private void SwitchLights(){SetHeadlights(controls.Lamps==CarControls.Beam.Off);}
        private void SwitchHighBeam(){if(controls.Lamps!=CarControls.Beam.Off)controls.Lamps=controls.Lamps==CarControls.Beam.High?CarControls.Beam.Low:CarControls.Beam.High;}
        private void SwitchWipers()
        {
            controls.Wiping=(CarControls.Wipers)(((int)controls.Wiping+1)%4);
            Toast(UiIcon.Wipers,PlayerText("Key.Wipers")+"  "+PlayerText("Wipers."+controls.Wiping)+Unpowered);
        }
        // Added to the answer of a switch that has moved but does nothing.
        private string Unpowered=>controls.Ignition?"":"  ·  "+PlayerText("NoPower");
        private void SwitchSignal(CarControls.Signal side)
        {controls.Indicate(side);if(!controls.Ignition&&controls.Turning!=CarControls.Signal.Off)Toast(side==CarControls.Signal.Left?UiIcon.SignalLeft:UiIcon.SignalRight,PlayerText("Key.Signal"+side)+Unpowered);}
        private void SwitchPower()
        {
            if(spatialSession==null||spatialSession.ExperimentalIgnition)return;
            controls.PressPower();Toast(UiIcon.Ignition,PlayerText("Power."+controls.Supply));
        }
        private static readonly string[] DefrosterNames={"Off","Front","Rear","Both"};
        private int DefrosterState=>(controls.FrontDefroster?1:0)+(controls.RearDefroster?2:0);
        private void SwitchDefroster()
        {
            int next=(DefrosterState+1)%4;controls.FrontDefroster=(next&1)!=0;controls.RearDefroster=(next&2)!=0;
            Toast(UiIcon.Heat,PlayerText("Key.Defroster")+"  "+PlayerText("Defroster."+DefrosterNames[next])+(controls.Ignition&&!controls.EngineOn&&next>0?"  ·  "+PlayerText("NeedsEngine"):next>0?Unpowered:""));
        }
        // The window whose switch the keys move; after the last one all of them.
        private int windowPicked;
        private void PickWindow(){for(int i=0;i<CarControls.Windows;i++)controls.HoldWindow(i,0);windowPicked=(windowPicked+1)%(CarControls.Windows+1);Toast(UiIcon.Mark,PlayerText("Window."+windowPicked));}
        private void HoldWindows(int way)
        {for(int i=0;i<CarControls.Windows;i++)controls.HoldWindow(i,windowPicked==i||windowPicked==CarControls.Windows?way:0);}
        private readonly DriverHead driverHead=new DriverHead();
        private int shoulder;
        private bool PadHeld(PadAction action)=>gamepadEnabled&&PadFocus&&PadButtonHeld(0,gameSettings.PadButton(action));
        private void ReadControls()
        {
            if(spatialSession==null||!running||OnFoot){controls.LetGo();shoulder=0;return;}
            // The menu check works the switches itself.
            if(HandsOff)return;
            if(KeyPressed(DriveKey.Autopilot))ToggleAutopilot();
            // While the car drives itself the gears are its own; the keys for them set how fast it goes.
            if(KeyPressed(DriveKey.GearUp)){if(Piloted)PilotFaster(1);else ShiftGear(1);}
            if(KeyPressed(DriveKey.GearDown)){if(Piloted)PilotFaster(-1);else ShiftGear(-1);}
            if(KeyPressed(DriveKey.LeverOn))MoveLever(1);
            if(KeyPressed(DriveKey.LeverBack))MoveLever(-1);
            bool pad=gamepadEnabled&&gamepadArmed&&menu!=null;
            if(KeyPressed(DriveKey.Starter)||pad&&PadButtonDown(padProfile.ButtonDevice,padProfile.StarterButton))TurnKey();
            if(KeyPressed(DriveKey.Lights))SwitchLights();
            if(KeyPressed(DriveKey.HighBeam))SwitchHighBeam();
            if(KeyPressed(DriveKey.SignalLeft))SwitchSignal(CarControls.Signal.Left);
            if(KeyPressed(DriveKey.SignalRight))SwitchSignal(CarControls.Signal.Right);
            if(KeyPressed(DriveKey.Hazards))controls.ToggleHazards();
            if(KeyPressed(DriveKey.Wipers))SwitchWipers();
            if(KeyPressed(DriveKey.Power))SwitchPower();
            if(KeyPressed(DriveKey.Defroster))SwitchDefroster();
            if(KeyPressed(DriveKey.Radio))Touch(0,()=>{MusicOff();SwitchRadio();});
            if(KeyPressed(DriveKey.Music))PressMusic();
            if(KeyPressed(DriveKey.RadioNext)){if(musicOn)TurnMusic(1);else Touch(1,()=>TurnRadio(1));}
            if(KeyPressed(DriveKey.RadioBack)){if(musicOn)TurnMusic(-1);else Touch(-1,()=>TurnRadio(-1));}
            if(KeyPressed(DriveKey.WindowPick))PickWindow();
            int window=(KeyHeld(DriveKey.WindowDown)?1:0)-(KeyHeld(DriveKey.WindowUp)?1:0);
            for(int i=0;i<CarControls.Windows;i++)
            {
                if(Time.unscaledTime<windowPulseUntil[i])controls.HoldWindow(i,windowPulseDir[i]);
                else if(window!=0)controls.HoldWindow(i,windowPicked==i||windowPicked==CarControls.Windows?window:0);
                else controls.HoldWindow(i,0);
            }
            controls.Washing=KeyHeld(DriveKey.Washer)||washHeld||Time.unscaledTime<washUntil;
            if(KeyPressed(DriveKey.WindowDown)||KeyPressed(DriveKey.WindowUp)){if(!controls.Ignition)Toast(UiIcon.Mark,PlayerText("Window."+windowPicked)+Unpowered);}
            if(KeyPressed(DriveKey.Washer)&&(!controls.Ignition||controls.Fluid<=0))Toast(UiIcon.Wipers,controls.Ignition?PlayerText("WasherEmpty"):PlayerText("Key.Washer")+Unpowered);
            shoulder=(KeyHeld(DriveKey.LookRight)?1:0)-(KeyHeld(DriveKey.LookLeft)?1:0);
            // With the lamps off, the lever only flashes.
            controls.Flash=controls.Lamps==CarControls.Beam.Off&&KeyHeld(DriveKey.HighBeam);
            bool horn=KeyHeld(DriveKey.Horn)||pad&&PadHeld(PadAction.Horn);
            if(horn&&!controls.Horn)cityLife?.Honk();
            controls.Horn=horn;
        }
        private float DPad(int axis)=>axis==padProfile.SteerAxis||axis==padProfile.ThrottleAxis||axis==padProfile.BrakeAxis?0:PadAxis(0,axis);
        // Once a frame, after the car has its pose.
        private void WorkControls()
        {
            bool cranking=controls.Cranking;
            WorkElectrics();WorkRadio();WorkMusic();
            if(running)controls.Step(Mathf.Min(Time.deltaTime,.1f),Piloted?0:steering,CarRain);
            if(cranking&&controls.EngineOn)Toast(UiIcon.Ignition,PlayerText("EngineStarted"));
            bool inside=InDriverSeat;
            Shader.SetGlobalFloat(RainNearId,inside?1.7f:.7f);
            if(running&&Time.timeScale>0)BlowDrops(Mathf.Min(Time.deltaTime,.1f));
            carView?.Work(controls,Raining,inside,steering,powertrain.Lever.HasValue?(int)powertrain.Lever.Value:powertrain.Gear<0?1:powertrain.Gear==0?2:3);
            if(running){tripMetres+=Mathf.Abs(DrivingForwardSpeed)*Time.deltaTime;tripSeconds+=Time.deltaTime;}
            for(int i=0;i<4;i++)signalLit[i]=(i%2==0?controls.LeftLit:controls.RightLit)?electrics?.Lamp(CarElectrics.Part.FrontLeft+(i<2?i:i+2))??1:0;
            carView?.Signals(signalLit,powertrain.Gear<0&&controls.Ignition);
        }
        // ---- What a crash has broken ----

        private CarElectrics electrics;
        private readonly float[] signalLit=new float[4],lampWorks={1,1,1,1};
        private Vector3 joltSpeed;
        private void WorkElectrics()
        {
            if(spatialSession==null||solver==null){for(int i=0;i<4;i++)lampWorks[i]=1;return;}
            if(electrics?.Model!=model){electrics=new CarElectrics(model);joltSpeed=solver.Velocity(14);}
            if(running&&Time.timeScale>0)
            {
                float dt=Mathf.Min(Time.deltaTime,.1f);var speed=solver.Velocity(14);
                electrics.Step(dt,solver.Position,dt>0?(speed-joltSpeed).magnitude/dt:0,spatialSession.Harm!=null&&spatialSession.Harm.Burning);joltSpeed=speed;
            }
            for(int i=0;i<4;i++)lampWorks[i]=electrics.Lamp(i<2?CarElectrics.Part.HeadLeft+i:CarElectrics.Part.TailLeft+i-2);
            controls.Flat=!electrics.Current;controls.HurryLeft=electrics.Hurried(true);controls.HurryRight=electrics.Hurried(false);controls.WiperMotor=electrics.WiperSpeed;
            int failed=electrics.Take();if(failed==0||OnFoot)return;
            // One line for everything that went in the same blow.
            if((failed&1<<(int)CarElectrics.Part.Battery)!=0){Toast(UiIcon.Warning,PlayerText("Broken.Battery"));return;}
            if(Time.unscaledTime<brokenUntil)failed|=brokenShown;brokenShown=failed;brokenUntil=Time.unscaledTime+ToastSeconds;
            string all="";for(int i=0;i<CarElectrics.Parts;i++)if((failed&1<<i)!=0)all+=(all==""?"":", ")+PlayerText("Broken."+(CarElectrics.Part)i);
            Toast(UiIcon.Warning,PlayerText("Broken")+"  "+all);
        }
        private int brokenShown;
        private float brokenUntil;
        // Speed and its changes, smoothed, as the wheels shake the body.
        private float dropSpeed,dropAhead,dropTurn,dropHeading,shownDrive=float.NaN;
        private bool dropsReady;
        private void BlowDrops(float dt)
        {
            if(carView==null||dt<=0)return;
            var way=DriveForward();float heading=Mathf.Atan2(way.x,way.z),speed=float.IsNaN(shownDrive)?DrivingForwardSpeed:shownDrive,ease=1-Mathf.Exp(-dt*5);
            if(!dropsReady){dropsReady=true;dropSpeed=speed;dropHeading=heading;}
            float before=dropSpeed;dropSpeed+=(speed-dropSpeed)*ease;dropAhead+=((dropSpeed-before)/dt-dropAhead)*ease;
            float turned=Mathf.DeltaAngle(dropHeading*Mathf.Rad2Deg,heading*Mathf.Rad2Deg)*Mathf.Deg2Rad/dt;dropHeading=heading;dropTurn+=(turned*speed-dropTurn)*ease;
            if(controls.Spraying)carView.Spray(dt);
            carView.Blow(dt,CarRain,dropSpeed,dropAhead,dropTurn,controls.Sweep);
        }
        private void ResetControls()
        {
            // Lamps, wipers and the rain on the glass outlast a new car.
            var lamps=controls.Lamps;var wiping=controls.Wiping;controls.Reset();controls.Lamps=lamps;controls.Wiping=wiping;
            carView?.DryGlass();cabinAir.Reset(AirOutside,AirDamp);mistTold=false;cameraShake.Reset();dropsReady=false;shoulder=0;driverHead.Reset();dropAhead=dropTurn=0;KeepDPad();handBrake.Reset();tripMetres=tripSeconds=0;
        }

        // ---- Driver's seat ----

        private float outsideNear=-1;
        private bool InDriverSeat=>cameraMode==RefinedDrivingHandling.CameraMode.Driver&&carView!=null&&!cityFixed&&!OnFoot;
        // Follows the exposure, so the cabin keeps its share of the picture by day. At night only the lit keys and lines give a little, and the grey sky of a rainy day is bright enough.
        // What falls on the car: nothing under a deck.
        private float CarRain=>!Raining||CityActive&&spatialSession!=null&&(SpatialCityParking.Covered(spatialSession.Center)||SpatialCityScenery.InTunnel(spatialSession.Center.x,spatialSession.Center.z))?0:(float)weather.Rain;
        private float CabinCandela=>Mathf.Max(0,skyLook.Mix(3.4f*(1-.6f*weather.Cover),1.2f,HeadlightsOn?.035f:0))*Mathf.Pow(2,Mathf.Lerp(skyLook.Exposure,skyLook.Covered,weather.Cover));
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
            carView.Sit(gameSettings?.Seat??pictureSeat,gameSettings?.MirrorsOut??pictureOut);driverHead.Step(Time.unscaledDeltaTime,shoulder);
            float side=Mathf.Clamp(cameraOrbit.Yaw+driverHead.Yaw,-150,150);
            carView.Cabin(out var origin,out var turn);
            var shake=ShakeNow(false);var eye=origin+turn*(carView.Eyes(side)+shake.Shift);var look=turn*Quaternion.Euler(shake.Turn)*Quaternion.Euler(Mathf.Clamp(cameraOrbit.Pitch,-40,55)+4,side,0);
            drivingCamera.fieldOfView=gameSettings?.SeatView??pictureView;cameraSnap=true;ApproachScreen(origin,turn,shake.Shift,ref eye,ref look);
            var prevForward=drivingCamera.transform.forward;
            drivingCamera.transform.position=transform.TransformPoint(eye);drivingCamera.transform.rotation=transform.rotation*look;
            if(Vector3.Dot(prevForward,drivingCamera.transform.forward)<.85f)GraphicsRenderer?.ResetHistory(drivingCamera);
            carView.Mirrors(drivingCamera,true,PictureNow.Mirrors,powertrain.Gear<0&&controls.Ignition,controls.Ignition?clusterPicture:null,controls.Supply!=CarControls.Power.Off&&!controls.Cranking?middlePicture:null,CabinCandela);return true;
        }

        // The seat of pictures and checks without settings.
        private DriverSeat pictureSeat;
        private float pictureOut,pictureView=60;
        // For pictures: -vector-controls view=driver,wipers=slow,signal=left,beam=high,lever=drive,hazards=on,engine=off,after=6,yaw=150,hud=on
        // power=accessory, windows=0.5 (all) or window0=1, defroster=front, wash=0.5 (seconds), look=left, seat=slide:height:lean:taller in cm and degrees, fov=31, mirrors=6
        private void ControlsFromCommandLine(string[] args)
        {
            int at=Array.IndexOf(args,"-vector-controls");if(at<0||at+1>=args.Length)return;
            float Number(string text)=>float.Parse(text,System.Globalization.CultureInfo.InvariantCulture);
            foreach(string part in args[at+1].Split(','))
            {
                var pair=part.Split('=');string value=pair.Length>1?pair[1]:"";
                T Named<T>()where T:struct=>(T)Enum.Parse(typeof(T),value,true);
                switch(pair[0])
                {
                    case "view":cityFixed=false;cameraMode=Named<RefinedDrivingHandling.CameraMode>();break;
                    case "wipers":controls.Wiping=Named<CarControls.Wipers>();break;
                    case "signal":controls.Indicate(Named<CarControls.Signal>());break;
                    case "beam":SetHeadlights(true);controls.Lamps=Named<CarControls.Beam>();break;
                    case "lever":powertrain.Select(Named<RefinedDrivingPowertrain.GearLever>(),0);break;
                    case "hazards":controls.ToggleHazards();break;
                    case "engine":controls.SwitchOff();break;
                    case "power":while(controls.Supply!=Named<CarControls.Power>()||controls.EngineOn)controls.PressPower();break;
                    case "windows":case "window0":case "window1":case "window2":case "window3":
                        for(int i=0;i<CarControls.Windows;i++)if(pair[0]=="windows"||pair[0].EndsWith(i.ToString()))controls.PutWindow(i,Number(value));
                        break;
                    case "defroster":controls.FrontDefroster=value!="rear";controls.RearDefroster=value!="front";break;
                    case "wash":for(float t=Number(value);t>0;t-=1/60f){controls.Washing=true;controls.Step(1/60f,0,CarRain);carView?.Spray(1/60f);carView?.Blow(1/60f,0,0,0,0,controls.Sweep);}controls.Washing=false;break;
                    case "look":shoulder=value=="left"?-1:1;for(int i=0;i<90;i++)driverHead.Step(1/60f,shoulder);break;
                    case "seat":var s=value.Split(':');pictureSeat=new DriverSeat{Slide=Number(s[0])*.01f,Height=Number(s[1])*.01f,Lean=Number(s[2]),Taller=Number(s[3])*.01f};break;
                    case "fov":pictureView=Number(value);break;
                    case "mirrors":pictureOut=Number(value);break;
                    case "hud":showDrivingHud=true;break;
                    case "pitch":cameraOrbit.Turn(0,float.Parse(value,System.Globalization.CultureInfo.InvariantCulture));break;
                    case "yaw":cameraOrbit.Turn(float.Parse(value,System.Globalization.CultureInfo.InvariantCulture),0);break;
                    // Rain and wipers have worked for so many seconds.
                    case "after":for(float t=float.Parse(value,System.Globalization.CultureInfo.InvariantCulture);t>0;t-=1/60f)controls.Step(1/60f,0,CarRain);break;
                    // The drops as if the car drove that fast, m/s.
                    case "wind":shownDrive=float.Parse(value,System.Globalization.CultureInfo.InvariantCulture);break;
                    // So many seconds of rain on the glass at that speed, then another second speeding up by so much, m/s2.
                    case "soak":case "push":
                        float amount=float.Parse(value,System.Globalization.CultureInfo.InvariantCulture),shown=float.IsNaN(shownDrive)?0:shownDrive;bool soak=pair[0]=="soak";
                        for(int i=0;i<(soak?amount*60:60);i++)carView?.Blow(1/60f,CarRain,shown,soak?0:amount,0,controls.Sweep);
                        break;
                    // The driver thrown aside, forwards, looking left, down, a hand on the lever: body=5:0:20:0:1
                    case "body":var b=value.Split(':');habits.Shown=new DriverBody{Side=Number(b[0]),Ahead=Number(b[1]),Look=Number(b[2]),Down=Number(b[3]),Lever=Number(b[4]),Touch=b.Length>5?Number(b[5]):0};break;
                    // music=0, 1 or 2: that song of the pretended player; page shows it over the whole screen.
                    case "music":musicOn=true;Music.Awake=true;for(int i=(int)Number(value);i>0;i--)Music.Do(MusicCommand.Next);screenTouched=Time.unscaledTime+(pair.Length>1&&value.Contains(".5")?1e6f:-99);break;
                    case "guide":guideWish=value;break;
                    case "touch":touchWish=value;break;case "worn":carView?.TestWear(Number(value));break;case "find":findKeys=VectorLab.Game.Menu.HangulKeys.Split(value);break;case "channel":touchChannel=int.Parse(value);break;
                    case "parking":spatialParkingBrake=true;break;
                    case "radio":radio.Pick(CarRadio.Known[int.Parse(value)].Address);if(!radio.On)radio.Press();break;
                    default:throw new ArgumentException("Unknown control "+part);
                }
            }
        }
    }
}
#endif
