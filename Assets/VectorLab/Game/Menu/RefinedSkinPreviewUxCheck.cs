#if UNITY_5_3_OR_NEWER
using System.Collections;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Part of -vector-menu-check: views, hidden instruments and the test lab must leave the
    // drive alone; then real slides on a drift course and a real crash.
    public sealed partial class RefinedSkinPreview
    {
        private IEnumerator UxCheck(string folder)
        {
            int at=completed;float speed=DrivingForwardSpeed;var first=cameraMode;var modes=new System.Collections.Generic.List<RefinedDrivingHandling.CameraMode>();
            do
            {
                modes.Add(cameraMode);CycleDrivingCamera();yield return null;yield return null;
            }while(cameraMode!=first&&modes.Count<9);
            MenuCheckRequire(modes.Count==4&&modes.Contains(RefinedDrivingHandling.CameraMode.Chase)&&modes.Contains(RefinedDrivingHandling.CameraMode.Near)&&modes.Contains(RefinedDrivingHandling.CameraMode.Overhead),"The three old views and the seat: "+string.Join(",",modes));
            foreach(var mode in modes){cameraMode=mode;yield return null;yield return null;yield return MenuCheckPicture(folder,"07-view-"+mode);}
            cameraMode=first;
            showDrivingHud=!showDrivingHud;yield return null;yield return MenuCheckPicture(folder,"07-hidden");showDrivingHud=!showDrivingHud;yield return null;
            MenuCheckRequire(showDrivingHud&&completed>at&&running,"Shown again, still driving");
            // Into the lab through the pause menu and out again.
            int before=completed;OpenMenu(MenuPage.Pause);yield return null;MenuCheckRequire(menu.Rows[menu.Focus].Id=="Resume","Resume comes first");
            MenuCheckPick("Lab");yield return null;yield return null;
            MenuCheckRequire(!menu.Open&&running&&showDevelopmentHud&&!PlayerInstruments&&completed>=before,"The lab opens over the same drive");
            yield return MenuCheckPicture(folder,"07-lab");CycleDevelopmentHud();CycleDevelopmentHud();
            MenuCheckRequire(PlayerInstruments&&completed>=before&&DrivingForwardSpeed>speed*.5f,"Closing it goes on with the same car");
        }
        private IEnumerator PracticeCheck(string folder)
        {
            // Sharp full throttle on the circle, in the game's own loop.
            var map=spatialMap;var gears=gameSettings.Gears;spatialMap=SpatialMap.Pad;SetPractice(RefinedDrivingTrack.DriftCourse.Skidpad);gameSettings.Gears=GearMode.Automatic;spatialManualTransmission=false;
            ResetPreview();RunPreview();yield return null;
            MenuCheckRequire(driftMetrics!=null&&PracticeLacks()==DriftPractice.Missing.None,"Practice is ready: "+PracticeLacks());
            scriptedDrive=true;scriptedThrottle=1;scriptedBrake=0;scriptedSteer=0;ToggleDriftMode();yield return null;yield return null;yield return MenuCheckPicture(folder,"12-practice");
            float late=Time.unscaledTime+25;bool shown=false;double most=0;
            while(Time.unscaledTime<late&&completed<120*16&&running)
            {
                scriptedSteer=DrivingForwardSpeed>8.5f?1:0;scriptedThrottle=DrivingForwardSpeed<13?1:.4f;most=System.Math.Max(most,driftPractice.Current);
                if(!shown&&driftPractice.Current>.7){shown=true;yield return MenuCheckPicture(folder,"12-practice-slide");}
                if(shown&&driftPractice.ShowsResult)break;
                yield return null;
            }
            if(shown&&driftPractice.ShowsResult)yield return MenuCheckPicture(folder,"12-practice-result");
            double longest=driftMetrics.Drift.LongestDriftSeconds,best=driftPractice.Best(track.Course,true);
            Debug.Log(System.FormattableString.Invariant($"VECTOR LAB PRACTICE | slide shown {shown}, longest by physics {longest:F2} s, by the record {System.Math.Max(best,most):F2} s, after {completed} ticks"));
            MenuCheckRequire(!shown||System.Math.Abs(System.Math.Max(best,driftPractice.Current)-longest)<.05,"Record and physics agree");
            scriptedSteer=0;ResetPreview();MenuCheckRequire(driftPractice.Current==0&&driftPractice.Best(RefinedDrivingTrack.DriftCourse.Skidpad,true)==best,"R keeps the best time");
            spatialTcs=false;ResetPreview();RunPreview();yield return null;MenuCheckRequire(driftMetrics==null&&PracticeLacks()==DriftPractice.Missing.Tcs,"Names the missing switch");yield return MenuCheckPicture(folder,"12-practice-lacks");
            spatialTcs=true;spatialDriftCourse=RefinedDrivingTrack.DriftCourse.None;spatialDriftLab=false;
            // Engine off, lever in P and the parking brake on, as a wrong key leaves them: the throttle alone gets the car going.
            spatialMap=SpatialMap.Runway;ResetPreview();RunPreview();controls.SwitchOff();powertrain.Select(RefinedDrivingPowertrain.GearLever.Park,0);spatialParkingBrake=true;
            yield return null;OpenMenu(MenuPage.Pause);yield return MenuCheckPicture(folder,"12-stuck-pause");Resume();yield return null;
            scriptedHelps=true;scriptedSteer=0;scriptedThrottle=1;late=Time.unscaledTime+10;while(Time.unscaledTime<late&&DrivingForwardSpeed<4)yield return null;
            MenuCheckRequire(DrivingForwardSpeed>=4&&controls.EngineOn&&!spatialParkingBrake,"The throttle gets the car going: "+DrivingForwardSpeed+" m/s, engine "+controls.EngineOn+", lever "+powertrain.Lever);
            // Off the throttle it stands again, and the reverse key takes it back.
            scriptedThrottle=0;late=Time.unscaledTime+20;while(Time.unscaledTime<late&&Mathf.Abs(DrivingForwardSpeed)>.05f)yield return null;
            MenuCheckRequire(Mathf.Abs(DrivingForwardSpeed)<=.05f,"Stands without a pedal: "+DrivingForwardSpeed);
            scriptedReverse=1;late=Time.unscaledTime+10;while(Time.unscaledTime<late&&DrivingForwardSpeed>-3)yield return null;
            MenuCheckRequire(DrivingForwardSpeed<=-3&&powertrain.Gear==-1,"Goes backwards: "+DrivingForwardSpeed);yield return MenuCheckPicture(folder,"12-backwards");
            scriptedReverse=0;scriptedHelps=false;
            // A real crash into the first obstacle ahead.
            spatialMap=SpatialMap.CrashArea;ResetPreview();RunPreview();scriptedThrottle=1;late=Time.unscaledTime+25;
            while(Time.unscaledTime<late&&running&&drivingAlerts.Shown.Count==0&&completed<120*14)
            {
                if(completed<8)foreach(int i in new[]{0}){var push=DriveForward()*4;for(int n=0;n<model.NodeCount;n++)solver.ApplyImpulse(n,push*model.Node(n).Mass);for(int c=0;c<4;c++)spatialSession.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)c,push*RefinedSpatialSuspension.WheelMass);}
                yield return null;
            }
            for(int i=0;i<20;i++)yield return null;
            Debug.Log("VECTOR LAB CRASH ALERTS | "+drivingAlerts.Shown.Count+" messages, help "+drivingAlerts.Now+", wheels off "+spatialSession.Rig.DetachedWheelCount);
            yield return MenuCheckPicture(folder,"13-crash");
            // On the throttle without getting anywhere: what to do is said, also without the instruments.
            late=Time.unscaledTime+20;while(Time.unscaledTime<late&&running&&drivingAlerts.Now!=DrivingAlerts.Help.Undriveable)yield return null;
            MenuCheckRequire(drivingAlerts.Now==DrivingAlerts.Help.Undriveable,"Says that the car cannot go on: "+drivingAlerts.Now+" at "+DrivingForwardSpeed);showDrivingHud=false;yield return MenuCheckPicture(folder,"13-crash-hidden");showDrivingHud=true;
            scriptedThrottle=0;ResetPreview();RunPreview();yield return null;yield return null;MenuCheckRequire(drivingAlerts.Shown.Count==0&&drivingAlerts.Now==DrivingAlerts.Help.None,"No old message after a reset");
            // The same crash from the seat: the head goes down with it and comes up again.
            if(carView!=null)
            {
                cameraMode=RefinedDrivingHandling.CameraMode.Driver;cameraSnap=true;scriptedThrottle=1;late=Time.unscaledTime+25;float Tilt()=>Mathf.DeltaAngle(0,drivingCamera.transform.eulerAngles.x);
                float level=0,fast=0,deep=0,downAt=0;while(Time.unscaledTime<late&&running&&cameraShake.Nod<4)
                {
                    if(completed<8){var push=DriveForward()*4;for(int n=0;n<model.NodeCount;n++)solver.ApplyImpulse(n,push*model.Node(n).Mass);for(int c=0;c<4;c++)spatialSession.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)c,push*RefinedSpatialSuspension.WheelMass);}
                    if(cameraShake.Nod<.5f)level=Tilt();fast=Mathf.Max(fast,DrivingForwardSpeed);yield return null;
                }
                float hit=Time.unscaledTime;bool shot=false;
                while(Time.unscaledTime<hit+3&&(Time.unscaledTime<hit+.3f||cameraShake.Nod>1.5f)){if(Tilt()-level>deep){deep=Tilt()-level;downAt=Time.unscaledTime-hit;}if(!shot&&Time.unscaledTime>hit+.12f){shot=true;yield return MenuCheckPicture(folder,"13-seat-down");}else yield return null;}
                float up=Time.unscaledTime-hit;Debug.Log(System.FormattableString.Invariant($"VECTOR LAB SEAT CRASH | {fast:F1} m/s, view {deep:F0} degrees down after {downAt:F2} s, up after {up:F2} s"));
                MenuCheckRequire(deep>10&&up<2.5f,"The view goes down in a crash and comes up: "+deep+" degrees, "+up+" s");yield return MenuCheckPicture(folder,"13-seat-up");
                cameraMode=RefinedDrivingHandling.CameraMode.Chase;cameraSnap=true;scriptedThrottle=0;
                // Back from the wall, and how the front looks now.
                scriptedReverse=1;yield return new WaitForSecondsRealtime(2.2f);scriptedReverse=0;scriptedBrake=1;yield return new WaitForSecondsRealtime(.8f);
                foreach(int side in new[]{-155,-125,90}){cameraOrbit.Center();cameraOrbit.Turn(side,-4);cameraSnap=true;yield return MenuCheckPicture(folder,"14-crushed-"+side);}cameraOrbit.Center();
                // Along a wall: the paint of that side comes off.
                scriptedBrake=0;ResetPreview();RunPreview();yield return null;var wall=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea).Obstacles[0];float edge=Mathf.Min(wall.Min.z,wall.Max.z);
                var from=new Vector3(Mathf.Min(wall.Min.x,wall.Max.x)-2.5f,DrivingCenter.y,edge-1.6f);Debug.Log("VECTOR LAB SCRAPE | wall "+wall.Min+" "+wall.Max+", from "+from);
                spatialSession.Put(from,.10,12);yield return new WaitForSecondsRealtime(.9f);scriptedBrake=1;yield return new WaitForSecondsRealtime(1.5f);
                // In plain daylight, both sides.
                double clock=hour;SetHour(13);yield return new WaitForSecondsRealtime(.6f);
                foreach(int side in new[]{-80,80,125}){cameraOrbit.Center();cameraOrbit.Turn(side,-4);cameraSnap=true;yield return MenuCheckPicture(folder,"14-scraped-"+side);}cameraOrbit.Center();
                int rubbed=carView.WornCount;Debug.Log("VECTOR LAB SCRAPED | "+rubbed+" vertices, car at "+DrivingCenter+carView.WornPlaces);SetHour(clock);MenuCheckRequire(rubbed>200,"Paint is rubbed off along a wall: "+rubbed);scriptedBrake=0;ResetPreview();RunPreview();yield return new WaitForSecondsRealtime(.5f);MenuCheckRequire(carView.WornCount==0,"And whole after a reset");
            }
            gameSettings.Gears=gears;spatialManualTransmission=gameSettings.Manual;spatialMap=map;ResetPreview();RunPreview();
            // The game keeps the map it is on as the last one, a frame later.
            yield return null;yield return null;PausePreview();
        }
    }
}
#endif
