#if UNITY_5_3_OR_NEWER
using System.Collections;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The part of the menu check that sits in the driver's seat: seat, view, shoulder, power, windows, washer.
    public sealed partial class RefinedSkinPreview
    {
        private IEnumerator CockpitCheck(string folder)
        {
            if(carView==null)yield break;
            IEnumerator Wait(float seconds){float end=Time.unscaledTime+seconds;while(Time.unscaledTime<end)yield return null;}
            IEnumerator Held(float seconds){float end=Time.time+seconds,late=Time.unscaledTime+seconds+30;while(Time.time<end&&Time.unscaledTime<late)yield return null;}
            float gas=scriptedThrottle;scriptedThrottle=0;scriptedBrake=.7f;cameraMode=RefinedDrivingHandling.CameraMode.Driver;yield return null;yield return null;
            Vector3 Eye(){carView.Cabin(out var at,out var turn);return Quaternion.Inverse(turn)*(transform.InverseTransformPoint(drivingCamera.transform.position)-at);}
            float View(){carView.Cabin(out _,out var turn);var way=Quaternion.Inverse(turn)*transform.InverseTransformDirection(drivingCamera.transform.forward);return Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg;}
            var before=Eye();MenuCheckRequire(drivingCamera.fieldOfView==60&&(before-DriverSeat.Middle).magnitude<.06f,"The usual view from the seat "+before);
            foreach(int side in new[]{-1,1})
            {
                shoulder=side;yield return Wait(1);float yaw=View();MenuCheckRequire(Mathf.Abs(yaw-side*DriverHead.Shoulder)<4,"Over the shoulder: "+yaw);
                yield return MenuCheckPicture(folder,"07-shoulder-"+(side<0?"left":"right"));
            }
            shoulder=0;yield return Wait(1);MenuCheckRequire(Mathf.Abs(View())<4,"Ahead again: "+View());
            // The whole way of the seat, with the mirrors after the eyes.
            gameSettings.SeatSlide=8;gameSettings.SeatHeight=5;gameSettings.EyeHeight=6;yield return MenuCheckPicture(folder,"07-seat-front-high");
            MenuCheckRequire((Eye()-gameSettings.Seat.Eye).magnitude<.06f,"The eyes go with the seat");
            gameSettings.SeatSlide=-8;gameSettings.SeatHeight=-3;gameSettings.EyeHeight=-6;gameSettings.SeatLean=8;yield return MenuCheckPicture(folder,"07-seat-back-low");
            shoulder=1;yield return Wait(1);yield return MenuCheckPicture(folder,"07-seat-back-shoulder");shoulder=0;
            gameSettings.SeatSlide=gameSettings.SeatHeight=gameSettings.EyeHeight=gameSettings.SeatLean=0;gameSettings.SeatView=31;yield return Wait(1);yield return MenuCheckPicture(folder,"07-seat-real-size");
            MenuCheckRequire(drivingCamera.fieldOfView==31,"The view follows its setting");gameSettings.SeatView=60;
            // Windows and washer with the ignition on.
            for(int i=0;i<CarControls.Windows;i++)controls.HoldWindow(i,1);yield return Held(1.7f);
            MenuCheckRequire(controls.Window(0)>.35f&&controls.Window(0)<.65f,"Windows half open: "+controls.Window(0));yield return MenuCheckPicture(folder,"07-windows-half");
            yield return Held(2.5f);controls.LetGo();MenuCheckRequire(controls.Window(0)==1&&controls.Window(3)==1,"Windows open");yield return MenuCheckPicture(folder,"07-windows-open");
            shoulder=-1;yield return Wait(1);yield return MenuCheckPicture(folder,"07-windows-open-left");shoulder=0;
            cameraMode=RefinedDrivingHandling.CameraMode.Chase;cameraSnap=true;cameraOrbit.Turn(-100,0);yield return MenuCheckPicture(folder,"07-windows-outside");cameraOrbit.Center();
            cameraMode=RefinedDrivingHandling.CameraMode.Driver;
            controls.Washing=true;yield return Held(.4f);yield return MenuCheckPicture(folder,"07-washer-spray");yield return Held(.4f);MenuCheckRequire(controls.Spraying&&controls.Moving&&controls.Fluid<1,"Washer with its wipers");yield return MenuCheckPicture(folder,"07-washer");controls.Washing=false;
            yield return Held(6);MenuCheckRequire(!controls.Moving,"The wipers rest after the washer");yield return MenuCheckPicture(folder,"07-washed");
            // The radio: a real station if there is a line to the internet, else it says that there is none.
            MenuCheckRequire(!radio.On,"The radio is off until it is asked for");SwitchRadio();yield return Held(.3f);MenuCheckRequire(radio.Speaking,"The radio is on");yield return MenuCheckPicture(folder,"07-radio-tuning");
            for(float late=Time.unscaledTime+15;Time.unscaledTime<late&&radio.Now==RadioStream.Condition.Tuning;)yield return null;
            Debug.Log("VECTOR LAB RADIO HEARD | "+radio.Station.English+" "+radio.Now);yield return MenuCheckPicture(folder,"07-radio");
            string first=radio.Station.Address;TurnRadio(1);yield return Held(.1f);MenuCheckRequire(radio.Station.Address!=first&&gameSettings.LastStation==radio.Station.Address,"The next station is remembered");
            SwitchRadio();yield return Held(.1f);MenuCheckRequire(radio.Now==RadioStream.Condition.Off,"And off again");
            // The middle screen: the eyes go to it, a finger finds what is drawn there, and every page can be reached.
            var seat=drivingCamera.transform.position;OpenTouch(CarApp.Map);yield return Wait(1.2f);yield return null;MenuCheckRequire(touchHeld&&touchNear==1&&(drivingCamera.transform.position-seat).magnitude>.2f,"The eyes go to the screen");
            {
                var size=TouchSize;var a=TouchSeen(new Vector2(0,size.y*.5f));var b=TouchSeen(new Vector2(size.x,size.y*.5f));var up=TouchSeen(new Vector2(size.x*.5f,0));var down=TouchSeen(new Vector2(size.x*.5f,size.y));
                float wide=(b.x-a.x)/Screen.width,tall=(up.y-down.y)/Screen.height;MenuCheckRequire(wide>.25f&&wide<.66f&&tall>.2f&&tall<.8f&&a.x>0&&b.x<Screen.width&&down.y>0&&up.y<Screen.height,"A thing in the car, whole and with the dashboard round it: "+wide+" x "+tall);
            }
            foreach(string page in new[]{"app1","app2","app3","app5","app4","app0"})
            {
                MenuCheckRequire(TouchFinger(page),"A finger finds "+page);yield return null;MenuCheckRequire((int)touchApp==page[3]-'0',"It opens "+page+": "+touchApp);yield return MenuCheckPicture(folder,"07-touch-"+touchApp);
            }
            if(HasTown){CloseTouch();yield return Wait(.8f);OpenTouch(CarApp.Map);yield return null;MenuCheckRequire(touchHeld&&touchApp==CarApp.Map&&!menu.Open,"The map is on the screen of the car");}
            GoApp(CarApp.Car);yield return Wait(.15f);var wiping=controls.Wiping;MenuCheckRequire(TouchFinger("wipers")&&controls.Wiping!=wiping,"Wipers by the screen");while(controls.Wiping!=wiping)SwitchWipers();
            GoApp(CarApp.Radio);yield return Wait(.15f);MenuCheckRequire(TouchFinger("play")&&radio.On,"The radio by the screen");GoApp(CarApp.Tv);yield return Wait(.15f);MenuCheckRequire(TouchFinger("channel0")&&tv.On&&!radio.On,"The television takes the place of the radio");
            for(float late=Time.unscaledTime+25;Time.unscaledTime<late&&!tvShown&&tv.Now!=RadioStream.Condition.Failed;)yield return null;yield return Wait(1);Debug.Log("VECTOR LAB TV SEEN | "+tv.Station.English+" "+tv.Now+", picture "+tvShown);yield return MenuCheckPicture(folder,"07-touch-Tv-on");
            for(int i=0;i<5;i++)MoveTouch(Vector2.down);MenuCheckRequire(touchPick!=null&&touchZones.Exists(z=>z.Id==touchPick),"The pad finds its way: "+touchPick);
            CloseTouch();yield return Wait(1.2f);yield return null;MenuCheckRequire(!touchHeld&&touchNear==0&&InDriverSeat,"And back to the road: "+touchNear+", "+touchHeld+", "+cameraMode);yield return MenuCheckPicture(folder,"07-touch-Tv-driving");tvOff();yield return null;MenuCheckRequire(!tv.On,"Television off");
            // The defroster and a button that finds no current.
            SwitchDefroster();SwitchDefroster();SwitchDefroster();yield return Held(1);MenuCheckRequire(controls.FrontDefrost>0&&controls.RearDefrost>0,"Defrosters warm up");yield return MenuCheckPicture(folder,"07-defroster");
            SwitchPower();yield return Held(1);MenuCheckRequire(controls.Supply==CarControls.Power.Accessory&&!controls.EngineOn&&!powertrain.EngineOn,"The button stops the engine");
            SwitchLights();SwitchHighBeam();SwitchWipers();controls.HoldWindow(0,-1);yield return Held(1);controls.LetGo();
            MenuCheckRequire(!controls.Moving&&controls.Window(0)==1&&controls.Shining==CarControls.Beam.Off,"Nothing moves without the ignition");yield return MenuCheckPicture(folder,"07-power-accessory");
            SwitchPower();yield return Held(1);MenuCheckRequire(controls.Ignition&&!controls.EngineOn&&controls.Moving,"The ignition wakes the wipers");yield return MenuCheckPicture(folder,"07-power-on");
            while(controls.Wiping!=CarControls.Wipers.Off)SwitchWipers();while(controls.Lamps!=CarControls.Beam.Off)SwitchLights();SwitchDefroster();
            for(int i=0;i<CarControls.Windows;i++)controls.HoldWindow(i,-1);yield return Held(4);controls.LetGo();MenuCheckRequire(controls.Window(0)==0&&controls.Window(2)==0,$"Shut again: {controls.Window(0)} {controls.Window(1)} {controls.Window(2)} {controls.Window(3)}, {controls.Supply}, running {running}");
            TurnKey();yield return Held(1.5f);MenuCheckRequire(controls.EngineOn&&powertrain.EngineOn,"Started again");
            MenuCheckRequire(ToggleDriftMode()&&spatialSession.DriftModeActive,"The drift mode comes on on this map");yield return Wait(.4f);yield return MenuCheckPicture(folder,"07-drift");MenuCheckRequire(ToggleDriftMode()&&!spatialSession.DriftModeActive,"And off again");
            // The page of the seat over the view it changes.
            OpenMenu(MenuPage.Pause);MenuCheckPick("Settings");menu.Turn(1);MenuCheckRequire(menu.Page==MenuPage.Seat,"The seat has its page");MenuCheckGo("FitView");yield return MenuCheckPicture(folder,"09-seat-page");
            MenuCheckGo("ResetSeat");yield return MenuCheckPicture(folder,"09-seat-page-end");menu.Cancel();MenuCheckPick("Resume");yield return null;
            cameraMode=RefinedDrivingHandling.CameraMode.Chase;cameraSnap=true;scriptedThrottle=gas;scriptedBrake=0;yield return Held(3);
        }
    }
}
#endif
