#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Menus of the driving game. This folder is compiled into the research
    // assembly (see the .asmref), because the driving loop reads the key
    // bindings and the menu starts maps. Runs with a -vector option have no menu.
    public sealed partial class RefinedSkinPreview:IMenuHost
    {
        private const float SaveDelay=1f,CaptureTimeout=8;
        private GameMenu menu;
        private GameSettingsStore menuStore;
        // Defaults without a menu, so those runs use the keys they always had.
        private GameSettings gameSettings=new GameSettings();
        private readonly KeyCode[] keyCodes=new KeyCode[GameSettings.KeyCount],secondKeyCodes=new KeyCode[GameSettings.KeyCount];
        private bool keyCodesReady,menuReady,menuDirty,menuPadUsed,menuCheck;
        private float menuSaveIn,menuCaptureUntil,menuOrbit,menuMapIn;
        private readonly MenuRepeat menuUp=new MenuRepeat(),menuSide=new MenuRepeat(),menuPadUp=new MenuRepeat(),menuPadSide=new MenuRepeat(),menuStickUp=new MenuRepeat(),menuStickSide=new MenuRepeat();
        private readonly SteeringInput steeringInput=new SteeringInput();
        private readonly float[] menuAxisRest=new float[SpatialGamepadProfile.AxisCount],menuAxisNow=new float[SpatialGamepadProfile.AxisCount];
        // One world: these are places in it. The maps of the same names are only for checks and pictures.
        private static readonly string[] MapNames={nameof(SpatialMap.Seoul),nameof(SpatialMap.Meadow),nameof(SpatialMap.Circuit),nameof(SpatialMap.CrashArea),nameof(SpatialMap.Runway)};
        private string PlaceNow=>spatialMap==SpatialMap.Seoul?worldPlace:spatialMap==SpatialMap.City?nameof(SpatialMap.Seoul):spatialMap.ToString();
        private static readonly string[] TimeNames=Enum.GetNames(typeof(SpatialDaytime.Time)),WeatherNames=Enum.GetNames(typeof(Weather));
        private static readonly KeyCode[] KeyboardKeys=FindKeyboardKeys();
        private static KeyCode[] FindKeyboardKeys()
        {
            var keys=new List<KeyCode>();
            foreach(KeyCode key in Enum.GetValues(typeof(KeyCode)))
                if(key!=KeyCode.None&&key<KeyCode.Mouse0&&!keys.Contains(key))keys.Add(key);
            return keys.ToArray();
        }

        // ---- Hooks called by the driving code ----

        // Before the first map is built, so the last one is loaded only once.
        private void PrepareMenu()
        {
            if(menu!=null||!drivingMode||!spatialDrivingMode)return;
            var args=Environment.GetCommandLineArgs();
            // Checks and pictures use the sedan unless a car is named.
            int car=Array.IndexOf(args,"-vector-car");
            if(car>=0&&car+1<args.Length)carName=GameMenu.Known(CarView.Names,args[car+1]);
            ReadPictureFlags(args);
            if(Application.isBatchMode)return;
            string folder=Application.persistentDataPath;
            // A pad in the hands of somebody who plays meanwhile takes no part in checks and pictures.
            xinputPads.Deaf=Array.Exists(args,a=>a.StartsWith("-vector-",StringComparison.Ordinal));
            int check=Array.IndexOf(args,MenuCheckFlag);
            menuCheck=check>=0&&check+1<args.Length;uiFilm=menuCheck&&Array.IndexOf(args,"-vector-ui-film")>=0;
            // A check goes on in a window that nobody has clicked on.
            bool measures=menuCheck&&Array.IndexOf(args,CityCheckFlag)>=0;if(menuCheck){Application.runInBackground=true;folder=System.IO.Path.Combine(args[check+1],"settings-"+Guid.NewGuid().ToString("N"));}
            else foreach(string arg in args)if(arg.StartsWith("-vector",StringComparison.Ordinal))return;
            menuStore=new GameSettingsStore(folder);
            gameSettings=menuStore.Load();if(menuCheck){gameSettings.Dlss=DlssMode.Off;gameSettings.VSync=false;if(measures)QualitySettings.vSyncCount=0;}
            if(!gameSettings.RumbleKnown&&!menuCheck&&PlayerPrefs.HasKey(RumbleStrengthKey))gameSettings.Rumble=Mathf.Clamp01(PlayerPrefs.GetFloat(RumbleStrengthKey));
            // The menu check wants the same picture on every computer.
            if(menuStore.First&&!menuCheck)
            {
                gameSettings.SetGraphics(AdvisedPreset());
                Debug.Log(FormattableString.Invariant($"VECTOR LAB GRAPHICS | first start on {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB): {gameSettings.Graphics}"));
            }
            if(menuStore.Message!=null)Debug.LogWarning("VECTOR LAB MENU | "+menuStore.Message);
            keyCodesReady=false;
            gameSettings.LastMap=GameMenu.Known(MapNames,gameSettings.LastMap);
            gameSettings.LastTime=GameMenu.Known(TimeNames,gameSettings.LastTime);
            gameSettings.LastWeather=GameMenu.Known(WeatherNames,gameSettings.LastWeather);
            gameSettings.LastCar=carName=GameMenu.Known(CarView.Names,gameSettings.LastCar);
            ChoosePlace(gameSettings.LastMap);
            menu=new GameMenu(gameSettings,this);menu.Heard=MenuHear;
        }
        // True while the menu has the input; the car then stands still.
        private bool UpdateMenu()
        {
            UpdatePicture();
            if(menu==null)return false;
            if(!menuReady)
            {
                menuReady=true;gamepadEnabled=true;
                ApplyMenuSettings();
                SetTimeOfDay((SpatialDaytime.Time)Enum.Parse(typeof(SpatialDaytime.Time),gameSettings.LastTime));
                SetWeather((Weather)Enum.Parse(typeof(Weather),gameSettings.LastWeather));
                OpenMenu(MenuPage.Main);menuPadUsed=!menuCheck&&xinputPads.Connected;
                if(menuCheck)StartCoroutine(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-menu-pictures")>=0?MenuPictures():Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-bus-check")>=0?BusVisit():Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-autopilot-check")>=0?PilotVisit():Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-world-check")>=0?WorldVisit():Array.IndexOf(Environment.GetCommandLineArgs(),CityCheckFlag)>=0?CityVisit():uiFilm?UiFilm():MenuCheck());
            }
            if(menuDirty&&(menuSaveIn-=Time.unscaledDeltaTime)<=0)SaveMenuSettings();
            if(padDraft!=null){HoldMouse(false);Cursor.visible=true;return false;}
            WatchDevice();
            if(!menu.Open)
            {
                RememberDriving();
                if(menuCheck&&!running&&!failed&&!outsideTrack)RunPreview();
                if(UpdateTouch()){wheelBusy=true;ReadLook();UpdateJobs();return false;}
                if(UpdatePhone()){ReadLook();UpdateJobs();return false;}
                if(running&&BagOpen&&Input.GetKeyDown(KeyCode.Escape)){ClosePanel();return false;}
                if(running&&ShopUiOpen&&(Input.GetKeyDown(KeyCode.Escape)||PadPressed(PadAction.Pause))){CloseShopUi();FootNoise(FootSound.Kind.Soft,.14f);return false;}
                // Lost focus, an unplugged gamepad or the edge of the map stop the car as well.
                if(!running||Input.GetKeyDown(KeyCode.Escape)||KeyPressed(DriveKey.Pause)||PadPressed(PadAction.Pause))
                {CloseWheels();OpenMenu(MenuPage.Pause);return true;}
                if(KeyPressed(DriveKey.Navigation)&&HasTown){OpenTownMap();return menu.Open;}
                if(!UpdateWheels())PadDrivingActions();
                ReadLook();
                UpdateJobs();
                return false;
            }
            CloseWheels();KeepDPad();if(!menuCheck)ReadMenuInput();
            // The large map lets time go on; every other page stops it again.
            if(menu.Open&&menu.Page==MenuPage.Town)RunUnderMap();else if(menu.Open&&running){PausePreview();if(menu.Page==MenuPage.Pause)Time.timeScale=0;}
            // The scene behind the main menu becomes the chosen map, once the choice rests.
            if(menu.Page!=MenuPage.Main||journey!=null||PlaceNow==gameSettings.LastMap&&carName==gameSettings.LastCar)menuMapIn=.35f;
            else if((menuMapIn-=Time.unscaledDeltaTime)<=0)
                ChangeSceneBehindMenu();
            return true;
        }
        // Somebody typing on this computer does not disturb the menu check.
        private bool KeyHeld(DriveKey key){ReadyKeys();return !menuCheck&&!BigOpenNow&&!TouchTyping&&(!PhoneOwns(keyCodes[(int)key])&&Input.GetKey(keyCodes[(int)key])||!PhoneOwns(secondKeyCodes[(int)key])&&Input.GetKey(secondKeyCodes[(int)key]));}
        private bool KeyPressed(DriveKey key){ReadyKeys();return !menuCheck&&!handsRest&&!TouchTyping&&(!PhoneOwns(keyCodes[(int)key])&&Input.GetKeyDown(keyCodes[(int)key])||!PhoneOwns(secondKeyCodes[(int)key])&&Input.GetKeyDown(secondKeyCodes[(int)key]));}
        private float MenuSteering(float input,bool keyboard)=>menu==null?input:steeringInput.Step(input,keyboard,gameSettings.SteeringSensitivity,Dt);
        private void PadProfileChanged()
        {
            if(menu==null)return;
            gameSettings.PadProfile=padProfile.Encode();MarkMenuDirty();
        }
        private void MenuPadProfile(){if(menu!=null)padProfile=gameSettings.Profile(PlayerPrefs.GetString(PadProfileKey,""));}
        private string SpeedUnit=>gameSettings.Mph?"mph":"km/h";
        private int ShownSpeed(double metresPerSecond,int kmh)=>gameSettings.Mph?(int)Math.Round(Math.Min(999,Math.Abs(metresPerSecond)*2.2369363)):kmh;

        // The help line of the instruments, with the player's own keys.
        private string DrivingHelp()
        {
            bool kr=PlayerKorean;
            string Name(DriveKey key)=>MenuText.KeyLabel(gameSettings.Key(key),kr).ToUpperInvariant();
            string core=kr
                ?Name(DriveKey.Forward)+Name(DriveKey.Left)+Name(DriveKey.Reverse)+Name(DriveKey.Right)+" 주행   "+Name(DriveKey.Brake)+" 브레이크   "+Name(DriveKey.Reset)+" 복구   "+Name(DriveKey.Camera)+" 카메라   "+Name(DriveKey.Lights)+" 전조등   "+Name(DriveKey.Pause)+" 메뉴"
                :Name(DriveKey.Forward)+Name(DriveKey.Left)+Name(DriveKey.Reverse)+Name(DriveKey.Right)+" DRIVE   "+Name(DriveKey.Brake)+" BRAKE   "+Name(DriveKey.Reset)+" RESET   "+Name(DriveKey.Camera)+" CAMERA   "+Name(DriveKey.Lights)+" LIGHTS   "+Name(DriveKey.Pause)+" MENU";
            return DevelopmentKeys?core+"   B BEAMS   F3 DATA   F9 REPORT":core;
        }

        // ---- Settings ----

        private void ReadyKeys()
        {
            if(keyCodesReady)return;
            keyCodesReady=true;
            for(int i=0;i<GameSettings.KeyCount;i++)
            {
                var key=(DriveKey)i;
                if(!Enum.TryParse(gameSettings.Key(key),out keyCodes[i]))Enum.TryParse(new GameSettings().Key(key),out keyCodes[i]);
                string second=gameSettings.SecondKey(key);
                if(second==null||!Enum.TryParse(second,out secondKeyCodes[i]))secondKeyCodes[i]=KeyCode.None;
            }
        }
        private void ApplyMenuSettings()
        {
            keyCodesReady=false;steeringInput.Reset();
            AudioListener.volume=gameSettings.Volume;
            spatialManualTransmission=gameSettings.Manual;spatialAbs=gameSettings.Abs;spatialTcs=gameSettings.Tcs;
            ApplyPicture();
            padProfileLoaded=false;LoadPadProfile();
        }
        private void MarkMenuDirty(){menuDirty=true;menuSaveIn=SaveDelay;}
        private void SaveMenuSettings()
        {
            menuDirty=false;
            if(menuStore!=null&&!menuStore.Save(gameSettings))Debug.LogWarning("VECTOR LAB MENU | "+menuStore.Message);
        }
        // Maps and times of day can also be changed with their keys while driving.
        private void RememberDriving()
        {
            string map=GameMenu.Known(MapNames,PlaceNow),time=TimeNames[(int)TimeOfDay];
            if(map==gameSettings.LastMap&&(time==gameSettings.LastTime||DaytimeRenderer==null))return;
            gameSettings.LastMap=map;if(DaytimeRenderer!=null)gameSettings.LastTime=time;
            MarkMenuDirty();
        }

        // ---- What the menu asks for ----

        public IReadOnlyList<string> Cars=>CarView.Names;
        public IReadOnlyList<string> Maps=>MapNames;
        public IReadOnlyList<string> Times=>TimeNames;
        public IReadOnlyList<string> Weathers=>WeatherNames;
        private List<(int Width,int Height)> menuSizes;
        public IReadOnlyList<(int Width,int Height)> Resolutions
        {
            get
            {
                if(menuSizes!=null)return menuSizes;
                menuSizes=new List<(int,int)>();
                foreach(var size in Screen.resolutions)
                    if(size.width>=1024&&size.height>=576&&!menuSizes.Contains((size.width,size.height)))menuSizes.Add((size.width,size.height));
                menuSizes.Sort();return menuSizes;
            }
        }
        public bool PlainPad=>padDirect;
        public string StoredPadProfile=>PlayerPrefs.GetString(PadProfileKey,"");
        public GraphicsPreset Advised=>AdvisedPreset();
        public float ScreenAspect{get{var d=Display.main;return d.systemHeight>0?(float)d.systemWidth/d.systemHeight:16f/9;}}
        public float ScreenShare=>Screen.fullScreen||Display.main.systemHeight<=0?1:Mathf.Min(1,(float)Screen.height/Display.main.systemHeight);
        public bool RayTracing=>GraphicsRenderer!=null&&GraphicsRenderer.RayTracing;
        public bool Dlss=>GraphicsRenderer!=null&&GraphicsRenderer.DlssAvailable;
        public bool SystemKorean=>Application.systemLanguage==SystemLanguage.Korean;
        public bool CanResume=>solver!=null&&!failed&&!outsideTrack;
        private void OpenMenu(MenuPage page)
        {
            if(page!=MenuPage.Town)PausePreview();else RestHands();HoldMouse(false);menu.Show(page);if(page!=MenuPage.Main)MenuPlay(MenuSound.Kind.Open);
            // Particles and wind stop with the car. The physics has its own clock.
            Time.timeScale=page==MenuPage.Pause?0:1;if(page==MenuPage.Town)bigReady=false;
            foreach(var repeat in new[]{menuUp,menuSide,menuPadUp,menuPadSide,menuStickUp,menuStickSide})repeat.Reset();
        }
        private void CloseMenu()
        {
            LeaveBigMap();menu.Close();ReleaseMenuPictures();menuShotReady=false;Time.timeScale=1;cameraSnap=true;lookWait=3;steeringInput.Reset();
            if(menuDirty)SaveMenuSettings();
        }
        // Gears and driving aids are part of the car since its last reset.
        private bool OptionsBuilt=>spatialSession!=null&&powertrain.ManualTransmission==spatialManualTransmission&&
            spatialSession.Rig.ExperimentalAbs==spatialAbs&&spatialSession.Rig.ExperimentalTcs==spatialTcs;
        public void StartDriving()
        {
            if(journey!=null)return;
            string place=GameMenu.Known(MapNames,gameSettings.LastMap);
            // The map behind the main menu is ready to drive.
            bool ready=!BuildingScene&&AtPlace(place)&&carName==gameSettings.LastCar&&completed==0&&CanResume&&OptionsBuilt;
            if(ready&&(cameraMode!=RefinedDrivingHandling.CameraMode.Driver||motion.Still)){CloseMenu();cameraOrbit.Center();Intro(true);RunPreview();return;}
            if(ready){Travel(SceneCurtain.Kind.Blink,null,()=>{CloseMenu();cameraOrbit.Center();RunPreview();},false);return;}
            Travel(SceneCurtain.Kind.Travel,()=>{ChoosePlace(place);carName=gameSettings.LastCar;},()=>{CloseMenu();cameraOrbit.Center();if(!failed)Intro();});
        }
        public void Resume(){if(!CanResume)return;CloseMenu();cameraSnap=false;RunPreview();}
        public void ResetCar()=>Travel(SceneCurtain.Kind.Again,null,()=>{CloseMenu();cameraOrbit.Center();});
        public void ToMainMenu()=>Travel(SceneCurtain.Kind.Travel,null,()=>{SettleClock();OpenMenu(MenuPage.Main);});
        public void Quit(){if(menuDirty)SaveMenuSettings();StopVirtualFeedback("Quit");Application.Quit();}
        public void SettingsChanged()
        {
            ApplyMenuSettings();MarkMenuDirty();
            // The light behind the main menu follows the choice.
            if(menu.Page==MenuPage.Main&&!BuildingScene)FollowMenuSky();
        }
        public void ApplyDisplay()
        {
            var desktop=Display.main;
            DisplayChoice.Resolve(gameSettings,desktop.systemWidth,desktop.systemHeight,out int width,out int height);
            Screen.SetResolution(width,height,gameSettings.Fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }

        // ---- Input ----

        private bool PadPressed(PadAction action)
        {
            int button=gameSettings.PadButton(action);
            // A shift lever on the same pad keeps its buttons.
            if(padProfile.HPatternEnabled&&!padProfile.ExplicitDevices&&Array.IndexOf(padProfile.GearButtons,button)>=0)return false;
            // An open wheel has the face buttons to itself.
            return PadFocus&&!handsRest&&!PhoneOwnsPad(button)&&(!wheelBusy||action==PadAction.Pause)&&PadButtonDown(0,button);
        }
        private void PadDrivingActions()
        {
            if(PadPressed(PadAction.Reset))AskReset();
            if(PadPressed(PadAction.Camera))CycleDrivingCamera();
            if(OnFoot||InShop){handBrake.Reset();if(OnFoot)PadFootActions();KeepDPad();return;}
            if(PadPressed(PadAction.Lights))SwitchHeadlamps();
            if(spatialSession!=null)spatialParkingBrake=handBrake.Step(spatialParkingBrake,PadPressed(PadAction.ParkingBrake),PadHeld(PadAction.ParkingBrake),DrivingForwardSpeed);
            // One press, one thing, at once.
            if(!gamepadArmed||padProfile.ExplicitDevices||HandsOff)return;
            float side=DPad(5),up=DPad(6);
            if(Mathf.Abs(side)>.5f&&Mathf.Abs(padSideBefore)<=.5f)SwitchSignal(side<0?CarControls.Signal.Left:CarControls.Signal.Right);
            if(Mathf.Abs(up)>.5f&&Mathf.Abs(padUpBefore)<=.5f)
            {
                if(Piloted)PilotFaster(up>0?1:-1);
                else if(up>0)SwitchHeadlamps();
                else{controls.ToggleHazards();Toast(UiIcon.Hazards,PlayerText("Key.Hazards")+"  "+PlayerText(controls.Hazards?"On":"Off"));}
            }
            KeepDPad();
        }
        // The texts name the keys or the buttons, whichever was used last.
        private float padQuiet;
        // The menu check works everything itself, except while it pretends to hold a pad.
        private bool HandsOff=>menuCheck&&!xinputPads.Pretend.HasValue;
        private void WatchDevice()
        {
            if(HandsOff)return;
            bool pad=PressedPadButton()>=0;
            if(!padProfile.ExplicitDevices)
            {
                for(int i=0;i<2&&!pad;i++)pad=Mathf.Abs(PadAxis(0,i))>.5f;
                if(padDirect)for(int i=3;i<10&&!pad;i++)pad=i!=7&&Mathf.Abs(PadAxis(0,i))>.4f;
            }
            if(pad){menuPadUsed=true;padQuiet=0;}
            else
            {
                padQuiet+=Time.unscaledDeltaTime;
                // A free mouse counts by where it is: at many frames a second each step of it is small, and it stayed hidden.
                bool shifted=!mouseHeld&&padQuiet>.3f&&(Input.mousePosition-freeMouse).sqrMagnitude>4;if(shifted)menuPadUsed=false;
                if(Input.anyKeyDown||padQuiet>.6f&&Mathf.Abs(Input.GetAxisRaw("Mouse X"))+Mathf.Abs(Input.GetAxisRaw("Mouse Y"))>1.5f)menuPadUsed=false;
            }
            if(!mouseHeld)Cursor.visible=!menuPadUsed;if(mouseHeld||padQuiet<=.3f||(Input.mousePosition-freeMouse).sqrMagnitude>4)freeMouse=Input.mousePosition;
        }
        private Vector3 freeMouse;
        private void ReadPadAxes(float[] values){for(int i=0;i<values.Length;i++)values[i]=PadAxis(0,i);}
        private int PressedPadButton()
        {
            for(int i=0;i<SpatialGamepadProfile.ButtonCount;i++)if(PadButtonDown(0,i))return i;
            return -1;
        }
        private void ReadMenuInput()
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            const int confirm=0,back=1;
            int pressed=PressedPadButton();
            if(menu.Capture!=GameMenu.CaptureKind.None){ReadCapture(pressed);return;}
            if(menu.Page==MenuPage.Town){ReadBigMap(dt,pressed);return;}
            float Held(KeyCode a,KeyCode b,KeyCode c,KeyCode d)=>(Input.GetKey(a)||Input.GetKey(b)?1:0)-(Input.GetKey(c)||Input.GetKey(d)?1:0);
            int down=menuUp.Step(Held(KeyCode.DownArrow,KeyCode.S,KeyCode.UpArrow,KeyCode.W),dt);
            int side=menuSide.Step(Held(KeyCode.RightArrow,KeyCode.D,KeyCode.LeftArrow,KeyCode.A),dt);
            // D-pad up is positive, stick up negative.
            float stickX=PadAxis(0,0),stickY=PadAxis(0,1);bool upright=Mathf.Abs(stickY)>=Mathf.Abs(stickX);
            int padDown=-menuPadUp.Step(PadAxis(0,6),dt)+menuStickUp.Step(upright?stickY:0,dt);
            int padSide=menuPadSide.Step(PadAxis(0,5),dt)+menuStickSide.Step(upright?0:stickX,dt);
            // Q and E, or the shoulder buttons, go to the next settings page.
            int turn=(Input.GetKeyDown(KeyCode.E)||pressed==5?1:0)-(Input.GetKeyDown(KeyCode.Q)||pressed==4?1:0);
            if(turn!=0)menu.Turn(turn);
            if(menu.Picking||menu.Page==MenuPage.Quit){menu.Walk(side+padSide,down+padDown);side=padSide=down=padDown=0;}
            if(down+padDown!=0)menu.Move(down+padDown);
            if(side+padSide!=0){menuTurned=side+padSide>0?1:-1;menu.Adjust(side+padSide);}
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)||pressed==confirm)MenuSubmit();
            else if(Input.GetKeyDown(KeyCode.Escape)||pressed==back||menu.Page==MenuPage.Pause&&(KeyPressed(DriveKey.Pause)||pressed==gameSettings.PadButton(PadAction.Pause)))menu.Cancel();
        }
        private void MenuSubmit()
        {
            menu.Submit();
            if(menu.Capture==GameMenu.CaptureKind.None)return;
            ReadPadAxes(menuAxisRest);menuCaptureUntil=Time.unscaledTime+CaptureTimeout;
        }
        private void ReadCapture(int pressed)
        {
            // Without a keyboard, or without a gamepad, the wait ends by itself.
            if(Input.GetKeyDown(KeyCode.Escape)||Time.unscaledTime>menuCaptureUntil||pressed==1&&menu.Capture!=GameMenu.CaptureKind.Button){menu.Cancel();return;}
            if(menu.Capture==GameMenu.CaptureKind.Button){if(pressed>=0)menu.CaptureButton(pressed);return;}
            if(menu.Capture==GameMenu.CaptureKind.Axis)
            {
                ReadPadAxes(menuAxisNow);
                var found=PadAxisCapture.Detect(menuAxisRest,menuAxisNow);
                if(found.Found){menu.CaptureAxis(found);foreach(var repeat in new[]{menuPadUp,menuPadSide,menuStickUp,menuStickSide})repeat.Reset();}
                return;
            }
            foreach(var key in KeyboardKeys)if(Input.GetKeyDown(key)){menu.CaptureKey(key.ToString());return;}
        }

        // ---- Looking around ----

        private const int LookX=3,LookY=4;
        private readonly CameraOrbit cameraOrbit=new CameraOrbit();
        private readonly LookEase lookEase=new LookEase();
        private int lookWait;
        private bool mouseHeld;
        // The hidden mouse stays in the window while driving; menus and the test panel give it back.
        private void HoldMouse(bool hold)
        {
            if(hold==mouseHeld)return;
            mouseHeld=hold;Cursor.lockState=hold?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!hold;lookWait=3;
        }
        private float LookAxis(int axis)
        {
            // Wheels and pedals may use these axes for driving.
            if(padProfile.ExplicitDevices||axis==padProfile.SteerAxis||axis==padProfile.ThrottleAxis||axis==padProfile.BrakeAxis||
                axis==padProfile.ClutchAxis&&spatialManualTransmission)return 0;
            float value=PadAxis(0,axis),size=Mathf.InverseLerp(.18f,1,Mathf.Abs(value));
            return Mathf.Sign(value)*size*size;
        }
        private void ReadLook()
        {
            if(HandsOff){lookEase.Reset();return;}
            // The mouse is the finger while the hand is at the screen of the car.
            if(touchHeld){lookEase.Reset();HoldMouse(false);return;}
            // And it points at things while the bag, a till or a question is open.
            if(InShop||ShopUiOpen){lookEase.Reset();HoldMouse(false);return;}
            HoldMouse(PlayerInstruments&&Application.isFocused);
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f),speed=gameSettings.CameraSpeed,over=gameSettings.InvertCamera?-1:1;
            float x=wheelBusy?0:LookAxis(LookX),y=wheelBusy?0:LookAxis(LookY);
            // Stick up is negative; up looks up, which takes the camera down.
            void Look(float yaw,float pitch){if(OnFoot)footCamera.Turn(yaw,pitch);else cameraOrbit.Turn(yaw,pitch);}
            lookEase.Step(x,y,dt);Look(lookEase.X*170*speed*dt,lookEase.Y*110*speed*dt*over);
            if(PadPressed(PadAction.LookAhead)){if(OnFoot)footCamera.Behind(foot.Heading);else cameraOrbit.Home();}
            // The first movements after catching the mouse are jumps, not the player's.
            if(!mouseHeld||lookWait-->0)return;
            Look(Input.GetAxisRaw("Mouse X")*2.4f*speed,-Input.GetAxisRaw("Mouse Y")*1.8f*speed*over);
            float wheel=Mathf.Clamp(Input.mouseScrollDelta.y,-3,3);if(OnFoot)footCamera.Magnify(wheel);else cameraOrbit.Magnify(wheel);
        }

        // ---- Picture ----

        // The parked car from the front, beside the main menu.
        private bool MenuCamera(Vector3 center,Vector3 heading)
        {
            if(menu==null||drivingCamera==null||!menu.Open||spatialSession==null||running||!MenuOverScene)return false;
            if(ShootMenu(center,heading))return true;
            menuOrbit+=Time.unscaledDeltaTime;
            heading.y=0;heading=heading.sqrMagnitude>1e-6f?heading.normalized:Vector3.forward;
            // Every choice has its own shot: the car close and low, the place from further off, the sky above.
            string on=menu.Page==MenuPage.Cars?"Car":menu.Page==MenuPage.Maps?"Map":menu.Page==MenuPage.Main&&menu.Rows.Count>0?menu.Rows[menu.Focus].Id:"";
            var shot=on=="Car"?new Vector4(52,6.6f,1.05f,0):on=="Map"?new Vector4(18,13.5f,3.1f,.5f):on=="Time"||on=="Weather"?new Vector4(30,10.5f,.75f,1.9f):on=="Start"?new Vector4(38,7.6f,1.35f,0):new Vector4(66,9.2f,1.9f,.2f);
            float lens=on=="Map"?48:on=="Time"||on=="Weather"?50:on=="Car"?38:42;
            if(!menuShotReady||motion.Still||Calm)
            {
                // At first from a little further away.
                bool open=!motion.Still&&!Calm&&!menuShotReady;menuShot=shot;menuLens=lens;menuShotReady=true;menuShotGo=default;menuLensGo=0;if(open){menuShot.x+=26;menuShot.y+=3.2f;menuShot.z+=.7f;}
            }
            float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
            if(dt>0)for(int i=0;i<4;i++){float go=menuShotGo[i];menuShot[i]=Mathf.SmoothDamp(menuShot[i],shot[i],ref go,.62f,Mathf.Infinity,dt);menuShotGo[i]=go;}
            if(dt>0)menuLens=Mathf.SmoothDamp(menuLens,lens,ref menuLensGo,.62f,Mathf.Infinity,dt);
            // In the town from the road: on the other side stand trees and awnings.
            float sway=Calm?0:5*Mathf.Sin(menuOrbit*.16f),side=cityLife!=null?-1:1;
            var from=Quaternion.Euler(0,(menuShot.x+sway)*side,0)*heading;var look=center+Vector3.up*(.35f+menuShot.w);var position=center+from*menuShot.y+Vector3.up*(menuShot.z+(Calm?0:.08f*Mathf.Sin(menuOrbit*.23f)));
            // Aim left of the car on the screen, where the menu is.
            look-=Vector3.Cross(Vector3.up,(look-position).normalized)*(menuShot.y*.29f);
            if(cityLife!=null)
            {
                var head=center+Vector3.up*.9f;float free=Mathf.Min(SpatialCityScenery.Sight(head,position),SpatialCityParking.Sight(head,position,.2f));if(free<1)position=head+(position-head)*Mathf.Max(.35f,free);
            }
            var pose=RefinedDrivingHandling.ConstrainCamera(new RefinedDrivingHandling.CameraPose(position,look,menuLens),spatialSession.Road);
            viewShown=CameraMoves.Into(pose.Position,pose.Look,pose.Fov,center,heading);
            drivingCamera.transform.position=transform.TransformPoint(pose.Position);
            drivingCamera.transform.LookAt(transform.TransformPoint(pose.Look));drivingCamera.fieldOfView=pose.Fov;
            cameraSnap=true;return true;
        }
        private Vector4 menuShot,menuShotGo;private float menuLens,menuLensGo;private bool menuShotReady;
        // Main menu, and its settings; the pause menu keeps the driving view.
        private bool MenuOverScene=>Time.timeScale!=0;

        private void ReleaseMenu()
        {
            if(menuDirty)SaveMenuSettings();
            if(menu!=null)Time.timeScale=1;
            HoldMouse(false);ReleaseScenes();ReleaseMenuPictures();ReleaseMenuSound();ReleaseUi();ReleaseWheels();
        }
    }
}
#endif
