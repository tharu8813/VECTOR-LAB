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
        private Action menuLoad;
        private int menuLoadFrame;
        private readonly MenuRepeat menuUp=new MenuRepeat(),menuSide=new MenuRepeat(),menuPadUp=new MenuRepeat(),menuPadSide=new MenuRepeat(),menuStickUp=new MenuRepeat(),menuStickSide=new MenuRepeat();
        private readonly SteeringInput steeringInput=new SteeringInput();
        private readonly float[] menuAxisRest=new float[SpatialGamepadProfile.AxisCount],menuAxisNow=new float[SpatialGamepadProfile.AxisCount];
        private static readonly string[] MapNames=Enum.GetNames(typeof(SpatialMap)),TimeNames=Enum.GetNames(typeof(SpatialDaytime.Time));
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
            int check=Array.IndexOf(args,MenuCheckFlag);
            menuCheck=check>=0&&check+1<args.Length;
            if(menuCheck)folder=System.IO.Path.Combine(args[check+1],"settings-"+Guid.NewGuid().ToString("N"));
            else foreach(string arg in args)if(arg.StartsWith("-vector",StringComparison.Ordinal))return;
            menuStore=new GameSettingsStore(folder);
            gameSettings=menuStore.Load();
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
            gameSettings.LastCar=carName=GameMenu.Known(CarView.Names,gameSettings.LastCar);
            spatialMap=(SpatialMap)Enum.Parse(typeof(SpatialMap),gameSettings.LastMap);
            menu=new GameMenu(gameSettings,this);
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
                // A size given on the command line, or by the check, wins for this run.
                bool sized=menuCheck;
                foreach(string arg in Environment.GetCommandLineArgs())sized|=arg.StartsWith("-screen-",StringComparison.Ordinal);
                if(!sized&&(gameSettings.Width>0||gameSettings.Fullscreen))ApplyDisplay();
                SetTimeOfDay((SpatialDaytime.Time)Enum.Parse(typeof(SpatialDaytime.Time),gameSettings.LastTime));
                OpenMenu(MenuPage.Main);
                if(menuCheck)StartCoroutine(MenuCheck());
            }
            if(menuDirty&&(menuSaveIn-=Time.unscaledDeltaTime)<=0)SaveMenuSettings();
            if(menuLoad!=null)
            {
                // The message has been on the screen for a frame before the long step.
                if(Time.frameCount>menuLoadFrame+1){var load=menuLoad;menuLoad=null;load();}
                return true;
            }
            if(padDraft!=null)return false;
            if(!menu.Open)
            {
                RememberDriving();
                if(menuCheck&&!running&&!failed&&!outsideTrack)RunPreview();
                // Lost focus, an unplugged gamepad or the edge of the map stop the car as well.
                if(!running||Input.GetKeyDown(KeyCode.Escape)||KeyPressed(DriveKey.Pause)||PadPressed(PadAction.Pause))
                {OpenMenu(MenuPage.Pause);return true;}
                PadDrivingActions();
                return false;
            }
            if(!menuCheck)ReadMenuInput();
            // The scene behind the main menu becomes the chosen map, once the choice rests.
            if(menu.Page!=MenuPage.Main||menuLoad!=null||MapNames[(int)spatialMap]==gameSettings.LastMap&&carName==gameSettings.LastCar)menuMapIn=.3f;
            else if((menuMapIn-=Time.unscaledDeltaTime)<=0)
            {spatialMap=(SpatialMap)Enum.Parse(typeof(SpatialMap),gameSettings.LastMap);carName=gameSettings.LastCar;ResetPreview();PausePreview();}
            return true;
        }
        private bool KeyHeld(DriveKey key){ReadyKeys();return Input.GetKey(keyCodes[(int)key])||Input.GetKey(secondKeyCodes[(int)key]);}
        private bool KeyPressed(DriveKey key){ReadyKeys();return Input.GetKeyDown(keyCodes[(int)key])||Input.GetKeyDown(secondKeyCodes[(int)key]);}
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
            string Name(DriveKey key)=>MenuText.KeyLabel(gameSettings.Key(key),false).ToUpperInvariant();
            return Name(DriveKey.Forward)+Name(DriveKey.Left)+Name(DriveKey.Reverse)+Name(DriveKey.Right)+" DRIVE   "+Name(DriveKey.Brake)+" BRAKE   "+
                Name(DriveKey.Reset)+" RESET   "+Name(DriveKey.Pause)+" PAUSE   "+Name(DriveKey.Camera)+" CAMERA   "+Name(DriveKey.Mute)+" SOUND   B BEAMS   F3 DATA   F9 REPORT   "+
                Name(DriveKey.Hud)+" HUD   "+Name(DriveKey.TimeOfDay)+" TIME   "+Name(DriveKey.Lights)+" LIGHTS";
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
            if(!menuStore.Save(gameSettings))Debug.LogWarning("VECTOR LAB MENU | "+menuStore.Message);
        }
        // Maps and times of day can also be changed with their keys while driving.
        private void RememberDriving()
        {
            string map=MapNames[(int)spatialMap],time=TimeNames[(int)TimeOfDay];
            if(map==gameSettings.LastMap&&(time==gameSettings.LastTime||DaytimeRenderer==null))return;
            gameSettings.LastMap=map;if(DaytimeRenderer!=null)gameSettings.LastTime=time;
            MarkMenuDirty();
        }

        // ---- What the menu asks for ----

        public IReadOnlyList<string> Cars=>CarView.Names;
        public IReadOnlyList<string> Maps=>MapNames;
        public IReadOnlyList<string> Times=>TimeNames;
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
        public string StoredPadProfile=>PlayerPrefs.GetString(PadProfileKey,"");
        public bool SystemKorean=>Application.systemLanguage==SystemLanguage.Korean;
        public bool CanResume=>solver!=null&&!failed&&!outsideTrack;
        private void OpenMenu(MenuPage page)
        {
            PausePreview();menu.Show(page);
            // Particles and wind stop with the car. The physics has its own clock.
            Time.timeScale=page==MenuPage.Pause?0:1;
            foreach(var repeat in new[]{menuUp,menuSide,menuPadUp,menuPadSide,menuStickUp,menuStickSide})repeat.Reset();
        }
        private void CloseMenu()
        {
            menu.Close();Time.timeScale=1;cameraSnap=true;steeringInput.Reset();
            if(menuDirty)SaveMenuSettings();
        }
        // Gears and driving aids are part of the car since its last reset.
        private bool OptionsBuilt=>spatialSession!=null&&powertrain.ManualTransmission==spatialManualTransmission&&
            spatialSession.Rig.ExperimentalAbs==spatialAbs&&spatialSession.Rig.ExperimentalTcs==spatialTcs;
        private void LoadThen(Action step){menuLoad=step;menuLoadFrame=Time.frameCount;}
        public void StartDriving()=>LoadThen(()=>
        {
            var map=(SpatialMap)Enum.Parse(typeof(SpatialMap),GameMenu.Known(MapNames,gameSettings.LastMap));
            // The map behind the main menu is ready to drive.
            bool ready=map==spatialMap&&carName==gameSettings.LastCar&&completed==0&&CanResume&&OptionsBuilt;
            CloseMenu();
            if(ready)RunPreview();else{spatialMap=map;carName=gameSettings.LastCar;ResetPreview();}
        });
        public void Resume(){if(!CanResume)return;CloseMenu();cameraSnap=false;RunPreview();}
        public void ResetCar()=>LoadThen(()=>{CloseMenu();ResetPreview();});
        public void ToMainMenu()=>LoadThen(()=>{ResetPreview();OpenMenu(MenuPage.Main);});
        public void Quit(){if(menuDirty)SaveMenuSettings();StopVirtualFeedback("Quit");Application.Quit();}
        public void SettingsChanged()
        {
            ApplyMenuSettings();MarkMenuDirty();
            // The light behind the main menu follows the choice.
            if(menu.Page==MenuPage.Main&&TimeNames[(int)TimeOfDay]!=gameSettings.LastTime)
                SetTimeOfDay((SpatialDaytime.Time)Enum.Parse(typeof(SpatialDaytime.Time),gameSettings.LastTime));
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
            return Application.isFocused&&Input.GetKeyDown(PadButton(0,button));
        }
        private void PadDrivingActions()
        {
            if(PadPressed(PadAction.Reset))ResetPreview();
            if(PadPressed(PadAction.Camera))CycleDrivingCamera();
            if(PadPressed(PadAction.Lights))SetHeadlights(!HeadlightsOn);
            if(PadPressed(PadAction.ParkingBrake)&&spatialSession!=null)spatialParkingBrake=!spatialParkingBrake;
        }
        private void ReadPadAxes(float[] values){for(int i=0;i<values.Length;i++)values[i]=PadAxis(0,i);}
        private static int PressedPadButton()
        {
            for(int i=0;i<SpatialGamepadProfile.ButtonCount;i++)if(Input.GetKeyDown(PadButton(0,i)))return i;
            return -1;
        }
        private void ReadMenuInput()
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            const int confirm=0,back=1;
            int pressed=PressedPadButton();
            if(menu.Capture!=GameMenu.CaptureKind.None){ReadCapture(pressed);return;}
            float Held(KeyCode a,KeyCode b,KeyCode c,KeyCode d)=>(Input.GetKey(a)||Input.GetKey(b)?1:0)-(Input.GetKey(c)||Input.GetKey(d)?1:0);
            int down=menuUp.Step(Held(KeyCode.DownArrow,KeyCode.S,KeyCode.UpArrow,KeyCode.W),dt);
            int side=menuSide.Step(Held(KeyCode.RightArrow,KeyCode.D,KeyCode.LeftArrow,KeyCode.A),dt);
            // D-pad up is positive, stick up negative.
            float stickX=PadAxis(0,0),stickY=PadAxis(0,1);bool upright=Mathf.Abs(stickY)>=Mathf.Abs(stickX);
            int padDown=-menuPadUp.Step(PadAxis(0,6),dt)+menuStickUp.Step(upright?stickY:0,dt);
            int padSide=menuPadSide.Step(PadAxis(0,5),dt)+menuStickSide.Step(upright?0:stickX,dt);
            if(padDown!=0||padSide!=0||pressed>=0)menuPadUsed=true;
            else if(Input.anyKeyDown)menuPadUsed=false;
            if(down+padDown!=0)menu.Move(down+padDown);
            if(side+padSide!=0)menu.Adjust(side+padSide);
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

        // ---- Picture ----

        // The parked car from the front, beside the main menu.
        private bool MenuCamera(Vector3 center,Vector3 heading)
        {
            if(menu==null||drivingCamera==null||!menu.Open||spatialSession==null||running||!MenuOverScene)return false;
            menuOrbit+=Time.unscaledDeltaTime*4;
            heading.y=0;heading=heading.sqrMagnitude>1e-6f?heading.normalized:Vector3.forward;
            var from=Quaternion.Euler(0,35+18*Mathf.Sin(menuOrbit*Mathf.Deg2Rad*2),0)*heading;
            var look=center+Vector3.up*.35f;var position=center+from*8f+Vector3.up*1.6f;
            // Aim left of the car on the screen, where the menu is.
            look-=Vector3.Cross(Vector3.up,(look-position).normalized)*2.35f;
            var pose=RefinedDrivingHandling.ConstrainCamera(new RefinedDrivingHandling.CameraPose(position,look,42),spatialSession.Road);
            drivingCamera.transform.position=transform.TransformPoint(pose.Position);
            drivingCamera.transform.LookAt(transform.TransformPoint(pose.Look));drivingCamera.fieldOfView=pose.Fov;
            cameraSnap=true;return true;
        }
        // Main menu, and its settings; the pause menu keeps the driving view.
        private bool MenuOverScene=>Time.timeScale!=0;

        private Font menuFont;
        private GUIStyle menuTitle,menuHeading,menuLabel,menuValue,menuSmall;
        private float menuScale;
        private int menuFirstRow;
        private Vector2 menuMouse=new Vector2(float.NaN,float.NaN);
        private bool menuDragging;
        private static readonly Color MenuInk=new Color(.03f,.06f,.08f),MenuShade=new Color(.03f,.045f,.06f,.86f),MenuLine=new Color(1,1,1,.07f),MenuMuted=new Color(.86f,.9f,.93f);
        private Rect Scaled(float x,float y,float w,float h)=>new Rect(Mathf.Round(x*menuScale),Mathf.Round(y*menuScale),Mathf.Round(w*menuScale),Mathf.Round(h*menuScale));
        private void PrepareMenuStyles()
        {
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            if(menuTitle!=null&&scale==menuScale)return;
            menuScale=scale;
            // The system's Korean face; Unity's own font falls back to it elsewhere.
            if(menuFont==null)menuFont=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Segoe UI","Arial"},20);
            GUIStyle Style(int size,FontStyle face,TextAnchor anchor)
            {
                var style=new GUIStyle(GUI.skin.label){font=menuFont,fontSize=Mathf.Max(8,Mathf.RoundToInt(size*menuScale)),fontStyle=face,alignment=anchor,wordWrap=false,clipping=TextClipping.Overflow,padding=new RectOffset()};
                style.normal.textColor=style.hover.textColor=Color.white;return style;
            }
            menuTitle=Style(40,FontStyle.Bold,TextAnchor.MiddleLeft);menuHeading=Style(20,FontStyle.Normal,TextAnchor.MiddleLeft);
            menuLabel=Style(19,FontStyle.Normal,TextAnchor.MiddleLeft);menuValue=Style(18,FontStyle.Normal,TextAnchor.MiddleCenter);
            menuSmall=Style(15,FontStyle.Normal,TextAnchor.MiddleLeft);menuSmall.wordWrap=true;
        }
        // True when the menu has drawn the screen instead of the instruments.
        private bool DrawMenu()
        {
            if(menu==null||padDraft!=null||!menu.Open&&menuLoad==null)return false;
            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.contentColor=Color.white;
                PrepareMenuStyles();
                if(!MenuOverScene)HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.45f));
                float bottom=Screen.height/menuScale;const float left=64,width=520;
                HudFill(new Rect(0,0,Scaled(0,0,left+width+40,0).width,Screen.height),MenuShade);
                HudFill(new Rect(Scaled(left+width+40,0,0,0).x,0,Mathf.Max(1,Mathf.Round(2*menuScale)),Screen.height),HudAccent);
                HudLabel(Scaled(left,34,width,50),"VECTOR LAB",menuTitle,Color.white);
                if(menu.Page==MenuPage.Main)HudLabel(Scaled(left+280,46,240,30),Application.version+" "+menu.Text("Alpha"),menuSmall,MenuMuted);
                string title=menu.Page==MenuPage.Pause&&failed?"PauseFailed":menu.Page==MenuPage.Pause&&outsideTrack?"PauseOutside":menu.Page.ToString();
                HudLabel(Scaled(left,84,width,30),menuLoad!=null?menu.Text("Loading"):menu.Text(title),menuHeading,HudAccent);
                if(menuLoad==null)DrawMenuRows(left,132,width,bottom);
                return true;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }
        private void DrawMenuRows(float left,float top,float width,float bottom)
        {
            var rows=menu.Rows;
            const float pitch=42,height=38,footer=104;
            int visible=Mathf.Max(3,Mathf.FloorToInt((bottom-top-footer)/pitch));
            // Scroll so the focus and one row around it are in sight.
            int last=Mathf.Max(0,rows.Count-visible);
            if(menu.Focus-1<menuFirstRow)menuFirstRow=menu.Focus-1;
            if(menu.Focus+1>=menuFirstRow+visible)menuFirstRow=menu.Focus+2-visible;
            menuFirstRow=Mathf.Clamp(menuFirstRow,0,last);
            var current=Event.current;var mouse=current.mousePosition;
            bool moved=current.type==EventType.Repaint&&(mouse-menuMouse).sqrMagnitude>1;
            if(current.type==EventType.Repaint)menuMouse=mouse;
            if(current.rawType==EventType.MouseUp)menuDragging=false;
            if(current.type==EventType.ScrollWheel&&current.delta.y!=0){menu.Move(current.delta.y>0?1:-1);current.Use();return;}
            if(current.type==EventType.MouseDown&&current.button==0&&menu.Capture!=GameMenu.CaptureKind.None){menu.Cancel();current.Use();return;}
            for(int i=menuFirstRow;i<Mathf.Min(rows.Count,menuFirstRow+visible);i++)
            {
                var row=rows[i];float y=top+(i-menuFirstRow)*pitch;
                var area=Scaled(left,y,width,height);
                bool wide=row.Kind==GameMenu.RowKind.Binding;
                float valueX=wide?left+210:left+240,valueWidth=wide?width-218:width-248;
                var valueArea=Scaled(valueX,y,valueWidth,height);
                var bar=Scaled(valueX+16,y+height*.5f-3,valueWidth-100,6);
                if(area.Contains(mouse)&&row.Enabled&&!menuCheck)
                {
                    if(moved&&!menuDragging){menu.Point(i);menuPadUsed=false;}
                    if(current.type==EventType.MouseDown&&current.button==0)
                    {
                        menu.Point(i);current.Use();menuPadUsed=false;
                        if(row.Kind==GameMenu.RowKind.Slider){if(valueArea.Contains(mouse)){menuDragging=true;menu.Drag((mouse.x-bar.x)/bar.width);}}
                        else if(row.Kind==GameMenu.RowKind.Choice)menu.Adjust(valueArea.Contains(mouse)&&mouse.x<valueArea.center.x?-1:1);
                        else MenuSubmit();
                        return;
                    }
                }
                bool focus=i==menu.Focus;
                if(focus&&menuDragging&&current.type==EventType.MouseDrag&&row.Kind==GameMenu.RowKind.Slider)
                {menu.Drag((mouse.x-bar.x)/bar.width);current.Use();return;}
                if(current.type!=EventType.Repaint)continue;
                HudFill(area,focus?HudAccent:MenuLine);
                // Not by colour alone: the focused row also sticks out to the left.
                if(focus)HudFill(Scaled(left-14,y,8,height),Color.white);
                var ink=focus?MenuInk:row.Enabled?Color.white:new Color(1,1,1,.32f);
                HudLabel(Scaled(left+16,y,width-32,height),row.Label,menuLabel,ink);
                if(row.Kind==GameMenu.RowKind.Button)continue;
                if(row.Kind==GameMenu.RowKind.Slider)
                {
                    HudFill(bar,focus?new Color(MenuInk.r,MenuInk.g,MenuInk.b,.35f):HudTrack);
                    HudFill(new Rect(bar.x,bar.y,bar.width*row.Fraction,bar.height),focus?MenuInk:HudAccent);
                    HudFill(new Rect(bar.x+bar.width*row.Fraction-4*menuScale,bar.center.y-9*menuScale,8*menuScale,18*menuScale),ink);
                    HudLabel(Scaled(valueX+valueWidth-76,y,70,height),row.Value,menuValue,ink);continue;
                }
                bool waiting=focus&&menu.Capture!=GameMenu.CaptureKind.None;
                if(waiting)HudFill(valueArea,HudWarning);
                HudLabel(valueArea,row.Value,menuValue,ink);
                if(row.Kind==GameMenu.RowKind.Choice)
                {
                    HudLabel(Scaled(valueX+4,y,24,height),"◀",menuValue,focus?ink:MenuMuted);
                    HudLabel(Scaled(valueX+valueWidth-28,y,24,height),"▶",menuValue,focus?ink:MenuMuted);
                }
            }
            if(current.type!=EventType.Repaint)return;
            if(menuFirstRow>0)HudLabel(Scaled(left+width*.5f-20,top-22,40,20),"▲",menuValue,HudAccent);
            if(menuFirstRow<last)HudLabel(Scaled(left+width*.5f-20,top+visible*pitch-3,40,20),"▼",menuValue,HudAccent);
            HudLabel(Scaled(left,bottom-84,width,40),menu.Note,menuSmall,menu.Rejected?HudWarning:MenuMuted);
            HudLabel(Scaled(left,bottom-42,width,24),menu.Text(menu.Capture!=GameMenu.CaptureKind.None?"HintCapture":menuPadUsed?"HintPad":"HintKeys"),menuSmall,Color.white);
        }
        private void ReleaseMenu()
        {
            if(menuDirty)SaveMenuSettings();
            if(menu!=null)Time.timeScale=1;
            menuTitle=speedStyle=null;
            if(menuFont!=null)Destroy(menuFont);menuFont=null;
        }
    }
}
#endif
