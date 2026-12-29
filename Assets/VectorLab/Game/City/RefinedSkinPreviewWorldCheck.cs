#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Visits every place around the city in the game itself: a start from the menu, the map and the directions, the lap timer,
    // a car that breaks, a drive by itself, and a walk before the airport. All in one world, without loading another one.
    public sealed partial class RefinedSkinPreview
    {
        // -vector-menu-check <folder> -vector-world-check
        private System.Collections.IEnumerator WorldVisit()
        {
            var args=Environment.GetCommandLineArgs();string folder=args[Array.IndexOf(args,MenuCheckFlag)+1];while(Travelling)yield return null;
            gameSettings.SetGraphics(GraphicsPreset.High);ApplyMenuSettings();motion.Still=false;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;Application.runInBackground=true;string told="";
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(!done()&&completed<end&&Time.unscaledTime<late)yield return null;MenuCheckRequire(done(),what+(done()?"":FormattableString.Invariant($" ({cityLife?.PilotSays}, at {MapPlace.X:F0} {MapPlace.Z:F0})")));}
            foreach(string place in MapNames)
            {
                float since=Time.unscaledTime;if(spatialMap!=SpatialMap.Seoul||worldPlace!=place){MenuCheckChoose("Map",place);while(Travelling)yield return null;}float took=Time.unscaledTime-since;MenuCheckGo("Start");MenuSubmit();while(Travelling)yield return null;
                showDrivingHud=true;cameraMode=RefinedDrivingHandling.CameraMode.Chase;scriptedDrive=true;scriptedThrottle=scriptedReverse=scriptedSteer=0;scriptedBrake=1;yield return Wait(1.2f);
                var s=OuterLand.StartAt(place);var c=spatialSession.Center;double off=place==nameof(SpatialMap.Seoul)?0:Math.Sqrt((c.x-s.X)*(c.x-s.X)+(c.z-s.Z)*(c.z-s.Z));told+=FormattableString.Invariant($" | {place}: {took:F1} s, {off:F1} m from its start");MenuCheckRequire(off<8&&cityLife!=null,place+": the car does not stand there: "+off);
                yield return MenuCheckPicture(folder,"world-"+place+"-1");
                MenuCheckRequire(OnRaceCourse==(place=="Circuit"),place+": laps");MenuCheckRequire(spatialSession.Rig.Breakable==(place=="CrashArea"),place+": a car that breaks");
                scriptedBrake=0;scriptedThrottle=.7f;yield return Wait(3);MenuCheckRequire(DrivingForwardSpeed>4,place+": it drives, "+DrivingForwardSpeed);yield return MenuCheckPicture(folder,"world-"+place+"-2");
                scriptedThrottle=0;scriptedBrake=1;yield return Until(()=>Math.Abs(DrivingForwardSpeed)<.5f,12,place+": it stops");
                OpenTownMap();yield return Wait(.8f);yield return MenuCheckPicture(folder,"world-"+place+"-map");bigMetres=bigWanted=9;yield return Wait(.6f);yield return MenuCheckPicture(folder,"world-"+place+"-map-far");CloseMenu();yield return Wait(.3f);
                foreach(var sight in OuterLand.Sights)MenuCheckRequire(GuideTo(new TrafficVector(sight.GoalX,sight.GoalZ)),"Directions from "+place+" to "+sight.English);guide.Stop();
                if(place=="Meadow")
                {
                    // To the next village by itself.
                    MenuCheckRequire(GuideTo(new TrafficVector(3440,779)),"Directions to the village");scriptedHelps=true;pilotCheck=true;ToggleAutopilot();MenuCheckRequire(Piloted,"It drives by itself: "+cityLife.PilotSays);yield return Until(()=>DrivingForwardSpeed>9,60,"On its way");yield return MenuCheckPicture(folder,"world-pilot");yield return Until(()=>!cityLife.PilotOn,240,"In the village");MenuCheckRequire(cityLife.PilotThere,"There: "+cityLife.PilotSays);yield return Wait(1);yield return MenuCheckPicture(folder,"world-village");pilotCheck=false;guide.Stop();
                }
                if(place=="Runway")
                {
                    PutCarAt(-5266,20,-Math.PI*.5);yield return Wait(1.5f);AskFoot();yield return Until(()=>OnFoot&&boardWay==0,14,"On foot before the airport");
                    if(OnFoot){footScript=(new TrafficVector(0,1),false);yield return Wait(4);footScript=(new TrafficVector(-1,0),false);yield return Wait(5);footScript=(default,false);yield return Wait(.5f);MenuCheckRequire(SpatialCity.Curb(FootMap.X,FootMap.Z,out _,out _)<.2,FormattableString.Invariant($"Before the doors, at {FootMap.X:F1} {FootMap.Z:F1}"));yield return MenuCheckPicture(folder,"world-airport-foot");guideTransit=true;MenuCheckRequire(GuideTo(new TrafficVector(1808,122)),"A way into the city");bool rides=false;if(guide?.Legs!=null)foreach(var l in guide.Legs)rides|=l.Kind!=FootWays.Kind.Walk;MenuCheckRequire(rides,"With a ride");yield return Wait(.8f);yield return MenuCheckPicture(folder,"world-airport-guide");guide.Stop();}
                }
                OpenMenu(MenuPage.Main);yield return null;while(Travelling)yield return null;
            }
            if(menuCheckError==null)Debug.Log("VECTOR LAB WORLD CHECK PASS"+told);else Debug.LogError("VECTOR LAB WORLD CHECK FAIL | "+menuCheckError+told);Application.Quit(failed||menuCheckError!=null?1:0);
        }
    }
}
#endif
