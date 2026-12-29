#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The car drives itself through the city: on, faster and slower, to a place, to another one, and back into the player's hands.
    public sealed partial class RefinedSkinPreview
    {
        // -vector-menu-check <folder> -vector-autopilot-check
        private System.Collections.IEnumerator PilotVisit()
        {
            var args=Environment.GetCommandLineArgs();string folder=args[Array.IndexOf(args,MenuCheckFlag)+1];while(Travelling)yield return null;
            gameSettings.SetGraphics(GraphicsPreset.High);ApplyMenuSettings();MenuCheckChoose("Map","Seoul");while(Travelling)yield return null;MenuCheckGo("Start");MenuSubmit();while(Travelling)yield return null;
            motion.Still=false;yield return PilotCheck(folder);Application.Quit(failed||menuCheckError!=null?1:0);
        }
        private System.Collections.IEnumerator PilotCheck(string folder)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(!done()&&completed<end&&Time.unscaledTime<late)yield return null;MenuCheckRequire(done(),what+(done()?"":FormattableString.Invariant($" ({cityLife.PilotSays}, {DrivingForwardSpeed*3.6f:F0} km/h, {cityLife.Player.Wait}, at {cityLife.Player.Position.X:F0} {cityLife.Player.Position.Z:F0})")));}
            System.Collections.IEnumerator Picture(string name){yield return MenuCheckPicture(folder,"pilot-"+name);}
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=true;cameraMode=RefinedDrivingHandling.CameraMode.Chase;scriptedDrive=true;scriptedHelps=true;scriptedThrottle=scriptedReverse=scriptedSteer=0;scriptedBrake=1;pilotCheck=true;menuPadUsed=false;
            for(float late=Time.unscaledTime+90;(!CityMap||cityLife==null)&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(CityMap&&cityLife!=null,"The city");if(cityLife==null)yield break;yield return Wait(1);int hurt=cityLife.Fallen,knocks=cityLife.Knocks;
            ToggleAutopilot();MenuCheckRequire(Piloted,"Switched on: "+cityLife.PilotSays+" "+toastText);if(!Piloted){Debug.LogError("VECTOR LAB AUTOPILOT CHECK FAIL | "+menuCheckError);yield break;}yield return Wait(.6f);yield return Picture("01-on");
            yield return Until(()=>DrivingForwardSpeed>7,70,"Drives along the road");yield return Picture("02-road");double limit=cityLife.PilotLimit;PilotFaster(-1);double slow=cityLife.PilotPace;PilotFaster(-1);MenuCheckRequire(slow>0&&slow<limit&&cityLife.PilotPace<slow,"Slower by hand");yield return Wait(4);yield return Picture("03-slower");MenuCheckRequire(DrivingForwardSpeed<cityLife.PilotPace+1.2,"As slow as it is told");
            for(int i=0;i<20;i++)PilotFaster(-1);double least=cityLife.PilotPace;PilotFaster(-1);MenuCheckRequire(least>0&&least<4&&cityLife.PilotPace==least,"The slowest stays the slowest: "+least);for(int i=0;i<20&&cityLife.PilotPace>0;i++)PilotFaster(1);MenuCheckRequire(cityLife.PilotPace==0,"By the signs again");PilotFaster(1);MenuCheckRequire(cityLife.PilotPace>cityLife.PilotLimit,"Faster than the signs");PilotFaster(-1);MenuCheckRequire(cityLife.PilotPace==0,"And back by them");
            // To a place on the map, seen from the seat as well.
            var me=MapPlace;TrafficVector goal=default;double best=1e9;foreach(var s in BusStops.All){double d=Math.Abs((s.Kerb-me).Length-330);if(d<best){best=d;goal=s.At(12,2);}}
            MenuCheckRequire(GuideTo(goal),"Directions");yield return Wait(.3f);MenuCheckRequire(cityLife.PilotGoal.HasValue&&(cityLife.PilotGoal.Value-goal).Length<1,"Goes where the directions lead");yield return Wait(5);yield return Picture("04-goal");
            cameraMode=RefinedDrivingHandling.CameraMode.Driver;cameraSnap=true;yield return Wait(4);yield return Picture("05-seat");cameraMode=RefinedDrivingHandling.CameraMode.Chase;cameraSnap=true;
            // The map over it: it drives on.
            OpenTownMap();var there=DrivingCenter;yield return Wait(4);yield return Picture("06-map");MenuCheckRequire(Piloted,"Drives on under the map");CloseMenu();yield return Wait(.5f);
            yield return Until(()=>!cityLife.PilotOn,420,"Arrives");yield return Wait(1);MenuCheckRequire(cityLife.PilotThere&&Mathf.Abs(DrivingForwardSpeed)<.3f&&spatialParkingBrake,"Stands there with the brake on: "+cityLife.PilotSays);MenuCheckRequire((MapPlace-goal).Length<75,FormattableString.Invariant($"{(MapPlace-goal).Length:F0} m from the place"));yield return Picture("07-there");double off=(MapPlace-goal).Length;
            // Off again, and into the player's hands.
            guide.Stop();ToggleAutopilot();MenuCheckRequire(Piloted&&!spatialParkingBrake,"On again: "+cityLife.PilotSays);yield return Until(()=>DrivingForwardSpeed>5,60,"Drives on");scriptedBrake=0;scriptedSteer=.4f;yield return Wait(.1f);MenuCheckRequire(!Piloted,"The wheel is the player's at once");scriptedSteer=0;scriptedBrake=1;yield return Wait(.3f);yield return Picture("08-yours");
            pilotCheck=false;MenuCheckRequire(cityLife.Fallen==hurt||!cityLife.Player.External,"Somebody was knocked over");
            if(menuCheckError==null)Debug.Log(FormattableString.Invariant($"VECTOR LAB AUTOPILOT CHECK PASS | {off:F0} m from the place, {cityLife.Knocks-knocks} dents, {cityLife.Fallen-hurt} knocked over"));else Debug.LogError("VECTOR LAB AUTOPILOT CHECK FAIL | "+menuCheckError);
        }
    }
}
#endif
