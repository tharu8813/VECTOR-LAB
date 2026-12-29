#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // -vector-menu-check FOLDER: goes through the menus in the real window,
    // saves a picture of each and checks what they did to the game. Uses its
    // own settings folder. Real keys and gamepads are not part of it.
    public sealed partial class RefinedSkinPreview
    {
        private const string MenuCheckFlag="-vector-menu-check";
        private string menuCheckError;
        private void MenuCheckRequire(bool ok,string what){if(!ok)menuCheckError=menuCheckError==null?what:menuCheckError+"; "+what;}
        private void MenuCheckGo(string id)
        {
            for(int i=0;i<menu.Rows.Count&&menu.Rows[menu.Focus].Id!=id;i++)menu.Move(1);
            MenuCheckRequire(menu.Rows[menu.Focus].Id==id,"Row "+id+" on "+menu.Page);
        }
        private void MenuCheckPick(string id){MenuCheckGo(id);MenuSubmit();}
        // Kind is Car or Map.
        private void MenuCheckChoose(string kind,string name){MenuCheckPick(kind);MenuCheckRequire(menu.Picking,"The pictures of "+kind);MenuCheckPick(kind+"."+name);MenuCheckRequire(menu.Page==MenuPage.Main&&menu.Rows[menu.Focus].Id==kind,"Back with "+name);}
        private IEnumerator MenuCheckPicture(string folder,string name)
        {
            for(int i=0;i<8;i++)yield return null;
            yield return new WaitForEndOfFrame();
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);frame.Apply();
            RenderCapture.Save(frame,Path.Combine(folder,name+".png"));Destroy(frame);
        }
        private IEnumerator MenuCheckLoaded(){do yield return null;while(Travelling);}
        private IEnumerator MenuCheck()
        {
            var args=Environment.GetCommandLineArgs();
            string folder=args[Array.IndexOf(args,MenuCheckFlag)+1];
            Application.runInBackground=true;Directory.CreateDirectory(folder);
            gameSettings.Language=MenuLanguage.Korean;menu.Show(MenuPage.Main);
            for(float late=Time.unscaledTime+90;Travelling&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(startWarning.Done&&warningFilmed,"The warning comes before the game");
            for(int i=0;i<150;i++)yield return null;
            int still=completed;
            yield return MenuCheckPicture(folder,"01-main");
            MenuCheckGo("Car");yield return MenuCheckPicture(folder,"01-main-car");
            MenuCheckRequire(completed==still&&still==0&&!running,"Main menu stands still");
            MenuCheckRequire(carView!=null&&carName=="Gourami","A new player gets the first car");
            foreach(string kind in new[]{"Car","Map"})
            {
                MenuCheckPick(kind);int cells=menu.Rows.Count;for(int i=0;i<cells+12;i++)yield return null;
                foreach(var row in menu.Rows)MenuCheckRequire(menuPictures.TryGetValue(row.Id,out var had)&&had!=null,"A picture of "+row.Id);
                yield return MenuCheckPicture(folder,"01-pick-"+kind);menu.Walk(1,1);menuPadUsed=kind=="Map";yield return MenuCheckPicture(folder,"01-pick-"+kind+"-other");menuPadUsed=false;
                MenuCheckRequire(carName=="Gourami"&&!BuildingScene,"Looking builds nothing");menu.Cancel();
            }
            foreach(var kind in new[]{MenuSound.Kind.Title,MenuSound.Kind.Loading,MenuSound.Kind.Arrive,MenuSound.Kind.Move,MenuSound.Kind.Open,MenuSound.Kind.Back})MenuCheckRequire(menuPlayed.ContainsKey(kind),"Heard: "+kind);
            MenuCheckRequire(loadVoice!=null&&!loadVoice.isPlaying,"Quiet once it is loaded");
            MenuCheckPick("Quit");yield return MenuCheckPicture(folder,"01-quit");MenuCheckRequire(menu.Page==MenuPage.Quit&&menu.Rows[menu.Focus].Id=="QuitNo","Asked before the game ends");menu.Submit();MenuCheckRequire(menu.Page==MenuPage.Main,"The game goes on");
            MenuCheckChoose("Car",CarCatalog.Names[1]);float rest=Time.unscaledTime+1;while(Time.unscaledTime<rest||BuildingScene)yield return null;
            MenuCheckRequire(carView!=null&&carName==CarCatalog.Names[1]&&!running,"The next car of the list replaces it behind the menu");
            yield return MenuCheckPicture(folder,"01-main-sedan");MenuCheckChoose("Car",CarCatalog.Names[0]);
            MenuCheckChoose("Map","Meadow");
            MenuCheckGo("Time");menu.Adjust(1);
            MenuCheckRequire(TimeOfDay==SpatialDaytime.Time.Evening||DaytimeRenderer==null,"Time of day follows the menu");
            float wait=Time.unscaledTime+1;while(Time.unscaledTime<wait||BuildingScene)yield return null;
            MenuCheckRequire(spatialMap==SpatialMap.Meadow&&carView!=null&&completed==0&&!running,"The scene follows the chosen map and stands still");
            yield return MenuCheckPicture(folder,"02-main-evening");
            MenuCheckGo("Weather");menu.Adjust(1);
            MenuCheckRequire(Raining&&spatialSession.Road.Terrain.Wet&&headlights[0]!=null&&headlights[0].enabled,"Rain follows the menu");
            for(int i=0;i<40;i++)yield return null;yield return MenuCheckPicture(folder,"02-main-rain");menu.Adjust(1);
            MenuCheckRequire(weather.Mode==Weather.Changing&&!Raining,"Changing weather begins dry");yield return MenuCheckPicture(folder,"02-main-changing");menu.Adjust(1);
            MenuCheckRequire(!Raining&&!spatialSession.Road.Terrain.Wet,"And stops again");
            MenuCheckChoose("Map","CrashArea");MenuCheckChoose("Map","Meadow");while(BuildingScene)yield return null;
            MenuCheckPick("Settings");yield return MenuCheckPicture(folder,"03-settings");
            MenuCheckGo("Flow");menu.Adjust(-1);MenuCheckRequire(gameSettings.Flow==TimeFlow.HalfHour&&hour==SpatialSkyClock.EveningHour,"The clock waits for the drive");yield return MenuCheckPicture(folder,"03-settings-flow");
            MenuCheckGo("CameraSpeed");menu.Drag(1);menu.Show(MenuPage.General);
            MenuCheckGo("Volume");menu.Drag(.4f);MenuCheckRequire(Mathf.Abs(AudioListener.volume-.4f)<.001f,"Volume");
            MenuCheckGo("Units");menu.Adjust(1);yield return MenuCheckPicture(folder,"03-general");
            menu.Show(MenuPage.Keys);MenuCheckPick("Key.Camera");yield return MenuCheckPicture(folder,"04-keys-waiting");
            menu.CaptureKey("X");ReadyKeys();MenuCheckRequire(keyCodes[(int)DriveKey.Camera]==KeyCode.X,"New key in use");
            MenuCheckGo("ResetKeys");yield return MenuCheckPicture(folder,"05-keys-end");
            menu.Turn(-1);menuPadUsed=true;yield return MenuCheckPicture(folder,"06-gamepad");
            MenuCheckPick("Action.Camera");menu.CaptureButton(1);
            MenuCheckRequire(padProfile.UpButton==6&&gameSettings.PadButton(PadAction.Camera)==1,"New gamepad buttons in use");
            menu.Cancel();menuPadUsed=false;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            MenuCheckPick("Start");yield return null;yield return MenuCheckLoaded();
            double load=watch.Elapsed.TotalSeconds;
            MenuCheckRequire(!menu.Open&&spatialMap==SpatialMap.Meadow&&running&&Time.timeScale==1,"Driving on the chosen map");
            MenuCheckRequire(!departed,"Keys are shown before the first metre");yield return MenuCheckPicture(folder,"07-start");menuPadUsed=true;yield return MenuCheckPicture(folder,"07-start-pad");
            for(int i=0;i<8;i++){wheelFilm=(i<4,i%4==0?-1:i%4*2);if(i%4==3)continue;for(int k=0;k<20;k++)yield return null;yield return MenuCheckPicture(folder,"07-wheel-"+(i<4?"car-":"trip-")+i%4);}
            wheelFilm=null;menuPadUsed=false;
            // The real driving loop, with the throttle held by the check.
            scriptedDrive=scriptedRoad=true;scriptedThrottle=1;
            float until=Time.unscaledTime+4;while(Time.unscaledTime<until)yield return null;
            MenuCheckRequire(completed>120&&DrivingForwardSpeed>3,"The car drives");
            MenuCheckRequire(hour>SpatialSkyClock.EveningHour+.03&&TimeOfDay==SpatialDaytime.Time.Evening||DaytimeRenderer==null,"Time passes at the wheel");gameSettings.Flow=TimeFlow.Still;
            MenuCheckRequire(departed,"And are gone while driving");yield return MenuCheckPicture(folder,"07-driving-mph");yield return UxCheck(folder);
            // Subtitles beside the instruments, at the usual and at the largest size.
            float sizeNow=gameSettings.UiScale;gameSettings.Captions=true;
            foreach(float size in new[]{1f,1.5f})
            {
                gameSettings.UiScale=size;soundCaptions.Hear(SoundCaptions.Sound.Kerb,0,9);soundCaptions.Hear(SoundCaptions.Sound.Kerb,2,9);soundCaptions.Hear(SoundCaptions.Sound.Skid,seconds:9);
                yield return MenuCheckPicture(folder,"07-captions-"+(size>1?"large":"usual"));MenuCheckRequire(soundCaptions.Shown.Count==3,"Subtitles stay as long as they should");
            }
            gameSettings.Captions=false;yield return null;yield return null;MenuCheckRequire(soundCaptions.Shown.Count==0,"No subtitles when they are off");gameSettings.UiScale=sizeNow;
            spatialParkingBrake=true;yield return MenuCheckPicture(folder,"07-driving-notice");spatialParkingBrake=false;
            // Switches and levers in the running game.
            // In the game's own time: a busy computer runs slower than the clock.
            IEnumerator Ticks(int count){int end=completed+count;float late=Time.unscaledTime+30;while(completed<end&&Time.unscaledTime<late)yield return null;}
            TurnKey();yield return Ticks(180);
            MenuCheckRequire(!controls.EngineOn&&powertrain.EngineRpm<100&&powertrain.WheelTorque==0,"The key stops the engine");
            yield return MenuCheckPicture(folder,"07-engine-off");
            TurnKey();yield return Ticks(180);
            MenuCheckRequire(controls.EngineOn&&powertrain.EngineRpm>700,"And starts it again");
            MoveLever(-1);yield return null;yield return null;yield return null;
            MenuCheckRequire(powertrain.Lever==RefinedDrivingPowertrain.GearLever.Neutral&&powertrain.WheelTorque==0,"Lever in N");
            MoveLever(-1);MoveLever(-1);MenuCheckRequire(powertrain.Lever==RefinedDrivingPowertrain.GearLever.Neutral,"No way into R while driving");
            yield return MenuCheckPicture(folder,"07-lever-neutral");
            MoveLever(1);yield return Ticks(180);
            int gearNow=powertrain.Gear;scriptedThrottle=.2f;ShiftGear(1);yield return null;
            MenuCheckRequire(powertrain.Holding&&powertrain.Gear==gearNow+1,"One gear up by hand");scriptedThrottle=1;
            controls.Indicate(CarControls.Signal.Right);SetHeadlights(true);SwitchHighBeam();SwitchWipers();SwitchWipers();SwitchWipers();
            until=Time.unscaledTime+.2f;while(Time.unscaledTime<until)yield return null;
            MenuCheckRequire(controls.RightLit&&!controls.LeftLit&&controls.Moving&&controls.Shining==CarControls.Beam.High&&headlights[2].enabled,"Signals, wipers and high beam");
            yield return MenuCheckPicture(folder,"07-switches");
            if(carView!=null){cameraMode=RefinedDrivingHandling.CameraMode.Driver;yield return MenuCheckPicture(folder,"07-seat");
                int showing=0;foreach(var item in GetComponentsInChildren<MeshRenderer>())if(item.name.StartsWith("Mirror ")&&item.gameObject.layer==30||item.name.EndsWith(" display"))showing++;
                MenuCheckRequire(showing==4,"Two mirrors and two screens in sight: "+showing);cameraMode=RefinedDrivingHandling.CameraMode.Chase;cameraSnap=true;}
            controls.Indicate(CarControls.Signal.Right);SwitchLights();SwitchWipers();MoveLever(1);
            MenuCheckRequire(controls.Wiping==CarControls.Wipers.Off&&!HeadlightsOn&&!powertrain.Holding,"All off again");
            yield return CockpitCheck(folder);
            // The player's own view: from the front left, then back behind the car by itself.
            cameraOrbit.Turn(140,-6);yield return MenuCheckPicture(folder,"07-look");
            var ahead=transform.InverseTransformPoint(drivingCamera.transform.position)-DrivingCenter;
            MenuCheckRequire(Vector3.Dot(ahead,DriveForward())>3,"The view turns to the front of the car");
            until=Time.unscaledTime+CameraOrbit.HoldSeconds+3;while(Time.unscaledTime<until)yield return null;
            MenuCheckRequire(cameraOrbit.Yaw==0&&cameraOrbit.Pitch==0,"The view comes back while driving");
            yield return PadCheck(folder);
            gameSettings.Instruments=InstrumentStyle.Cluster;yield return MenuCheckPicture(folder,"07-cluster");gameSettings.Instruments=InstrumentStyle.Compact;
            CycleDevelopmentHud();yield return MenuCheckPicture(folder,"07-development");CycleDevelopmentHud();CycleDevelopmentHud();
            MenuCheckRequire(PlayerInstruments,"F3 leads back to the instruments");
            OpenMenu(MenuPage.Pause);
            for(int i=0;i<4;i++)yield return null;
            int ticks=completed;var place=DrivingCenter;float speed=DrivingForwardSpeed;
            yield return MenuCheckPicture(folder,"08-pause");menuPadUsed=true;yield return MenuCheckPicture(folder,"08-pause-pad");menuPadUsed=false;
            until=Time.unscaledTime+2;while(Time.unscaledTime<until)yield return null;
            MenuCheckRequire(completed==ticks&&DrivingCenter==place&&DrivingForwardSpeed==speed&&Time.timeScale==0,"Everything stands still while paused");
            MenuCheckPick("Settings");yield return MenuCheckPicture(folder,"09-pause-settings");menu.Cancel();
            MenuCheckPick("Quit");yield return MenuCheckPicture(folder,"09-pause-quit");MenuCheckRequire(menu.Page==MenuPage.Quit&&completed==ticks&&Time.timeScale==0,"The drive waits for the answer");menu.Cancel();MenuCheckRequire(menu.Page==MenuPage.Pause&&menu.Rows[menu.Focus].Id=="Quit","Back in the pause menu");
            MenuCheckPick("Resume");
            for(int i=0;i<30;i++)yield return null;
            MenuCheckRequire(running&&completed>ticks,"Resumes");
            MenuCheckRequire(DrivingForwardSpeed>speed*.8f,"Keeps its speed over the pause");
            scriptedRoad=false;OpenMenu(MenuPage.Pause);MenuCheckPick("Settings");MenuCheckGo("Gears");menu.Adjust(1);menu.Adjust(1);MenuCheckGo("Tcs");menu.Adjust(1);
            MenuCheckRequire(!OptionsBuilt,"Gears wait for a reset");menu.Cancel();MenuCheckPick("ResetCar");scriptedThrottle=0;yield return null;yield return MenuCheckLoaded();
            MenuCheckRequire(running&&completed<60&&spatialMap==SpatialMap.Meadow,"Car reset on the same map");
            MenuCheckRequire(OptionsBuilt&&powertrain.ManualTransmission&&!spatialSession.Rig.ExperimentalTcs,"Manual gears without traction control");
            yield return MenuCheckPicture(folder,"09-manual");yield return FootCheck(folder);if(OnFoot)yield return FootMoreCheck(folder);
            outsideTrack=true;PausePreview();yield return null;yield return null;
            MenuCheckRequire(menu.Page==MenuPage.Pause&&menu.Rows[menu.Focus].Id=="ResetCar","The edge of the map opens the pause menu");
            yield return MenuCheckPicture(folder,"10-outside");
            menu.Close();yield return PracticeCheck(folder);OpenMenu(MenuPage.Pause);
            MenuCheckPick("ToMain");yield return null;yield return MenuCheckLoaded();
            MenuCheckRequire(menu.Page==MenuPage.Main&&completed==0&&!running&&!OnFoot,"Main menu with a fresh car");
            MenuCheckRequire(hour==SpatialSkyClock.EveningHour||DaytimeRenderer==null,"A standing clock shows its named time");
            MenuCheckPick("Settings");menu.Show(MenuPage.Picture);gameSettings.ShowFps=true;ApplyMenuSettings();menu.Refresh();
            for(int i=0;i<60;i++)yield return null;
            yield return MenuCheckPicture(folder,"10-picture");MenuCheckGo("ShowFps");yield return MenuCheckPicture(folder,"10-picture-end");
            MenuCheckGo("Shadows");menu.Adjust(1);
            MenuCheckRequire(gameSettings.Graphics==GraphicsPreset.Custom&&gameSettings.Picture.Shadows==DetailLevel.Off,"One changed part makes the picture custom");
            yield return MenuCheckPicture(folder,"10-picture-custom");MenuCheckGo("Graphics");gameSettings.Language=MenuLanguage.English;menu.Refresh();
            // The presets on the same picture, with their frame time.
            string times="";
            int vsync=QualitySettings.vSyncCount;QualitySettings.vSyncCount=0;
            foreach(GraphicsPreset preset in Enum.GetValues(typeof(GraphicsPreset)))
            {
                if(preset==GraphicsPreset.Custom)continue;
                gameSettings.SetGraphics(preset);ApplyMenuSettings();QualitySettings.vSyncCount=0;menu.Refresh();
                for(int i=0;i<60;i++)yield return null;
                float from=Time.realtimeSinceStartup;for(int i=0;i<200;i++)yield return null;
                times+=FormattableString.Invariant($" {preset} {(Time.realtimeSinceStartup-from)*5:F2} ms");
                yield return MenuCheckPicture(folder,"11-english-"+preset);
            }
            QualitySettings.vSyncCount=vsync;scriptedDrive=false;
            SaveMenuSettings();
            var again=new GameSettingsStore(Path.GetDirectoryName(menuStore.FilePath));var read=again.Load();
            MenuCheckRequire(again.Message==null&&read.Mph&&read.Manual&&!read.Tcs&&read.Abs&&read.LastMap=="Meadow"&&read.LastTime=="Evening"&&read.Key(DriveKey.Camera)=="X"&&read.CameraSpeed==GameSettings.MaxCameraSpeed&&read.Volume==.4f,"Settings file read back");
            MenuCheckRequire(!failed,"Simulation healthy");
            if(menuCheckError==null)Debug.Log(FormattableString.Invariant($"VECTOR LAB MENU CHECK PASS | meadow ready after {load:F2} s | frame{times} | {Screen.width}x{Screen.height}"));
            else Debug.LogError("VECTOR LAB MENU CHECK FAIL | "+menuCheckError);
            Application.Quit(menuCheckError==null?0:1);
        }
    }
}
#endif
