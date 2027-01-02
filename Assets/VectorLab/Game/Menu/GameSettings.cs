using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    public enum DriveKey
    {
        Forward, Reverse, Left, Right, Brake, ParkingBrake, GearUp, GearDown, LeverBack, LeverOn, Starter,
        Lights, HighBeam, SignalLeft, SignalRight, Hazards, Wipers, Horn,
        Power, Washer, Defroster, WindowPick, WindowDown, WindowUp, LookLeft, LookRight, Radio, RadioNext, RadioBack, Music, Navigation, Screen, Autopilot, Foot, Reset, Camera, TimeOfDay, Map, Drift, Hud, Mute, Pause
    }
    public enum PadAction { Pause, Reset, Camera, ParkingBrake, Lights, Horn, Foot, CarMenu, LifeMenu, LookAhead }
    // By the pedals alone, with the lever P R N D, or every gear by hand.
    public enum GearMode { Automatic, Lever, Manual }
    // Figures at the lower right, or the round dials of a car in the middle.
    public enum InstrumentStyle { Compact, Cluster }
    // The list of controls beside the road: for a while whenever something new can be done, all the time, or never.
    public enum HintStyle { WhenNeeded, Always, Never }
    public enum MenuLanguage { Auto, Korean, English }

    // Everything the player can choose. Independent of Unity: keys are Unity
    // KeyCode names, maps and times of day the names of their enums.
    public sealed class GameSettings
    {
        public const int CurrentVersion=1;
        public const float MinSensitivity=.5f,MaxSensitivity=1.5f;
        public const int NoButton=-1;
        public static readonly int KeyCount=Enum.GetValues(typeof(DriveKey)).Length,PadActionCount=Enum.GetValues(typeof(PadAction)).Length;
        private static readonly string[] DefaultKeys={"W","S","A","D","Space","K","E","Q","Z","X","I",
            "L","U","Comma","Period","Slash","O","G","Backslash","Semicolon","Quote","Alpha7","Alpha8","Alpha9","LeftBracket","RightBracket","N","Equals","Backspace","BackQuote","Tab","Return","CapsLock","F","R","C","Y","T","J","H","M","P"};
        // Only the first ten are on an ordinary pad. SecondPad and FirstPad are those of older versions.
        private static readonly int[] DefaultPad={7,10,6,0,11,8,3,4,5,9},SecondPad={7,10,2,0,8,9,6},FirstPad={7,6,2,0,8,9};

        public MenuLanguage Language;
        // High is the look the game had before there were presets.
        public GraphicsPreset Graphics { get; private set; }=GraphicsPreset.High;
        public GraphicsOptions Picture { get; private set; }=new GraphicsOptions();
        public void SetGraphics(GraphicsPreset preset){Graphics=preset;if(preset!=GraphicsPreset.Custom)Picture=GraphicsOptions.For(preset);}
        // For changing single parts of the picture.
        public GraphicsOptions OwnPicture(){Graphics=GraphicsPreset.Custom;return Picture;}
        // Not part of the presets. A frame limit of 0 is none.
        public static readonly int[] FrameLimits={0,30,60,90,120,144,165,240};
        public bool VSync=true,ShowFps;
        // Without effect where the graphics card has no DLSS.
        public DlssMode Dlss=DlssMode.Auto;
        public int FrameLimit;
        // 0 x 0 leaves the size to the game.
        public int Width,Height;
        public bool Fullscreen,Mph;
        // Take effect when the car is built anew.
        public GearMode Gears;
        public bool Manual=>Gears==GearMode.Manual;
        public bool Abs=true,Tcs=true;
        public float Volume=1,SteeringSensitivity=1;
        // Beeps and chimes of the car itself, 0 to 1.
        public float Chimes=1;
        // Sounds of the menus and of loading.
        public float MenuSounds=1;
        // The radio of the car, 0 to 1, and the address of the station it was left on.
        public float RadioVolume=.6f;
        public string LastStation="";
        // Turning the view with the mouse or the right stick, and the size of texts and instruments.
        public const float MinCameraSpeed=.25f,MaxCameraSpeed=2,MaxCameraShake=1.5f;
        public static readonly float[] UiScales={.8f,.9f,1,1.1f,1.2f,1.35f,1.5f};
        // The menus are full pages and do not fit beyond this.
        public const float MostMenuScale=1.2f;
        // Important sounds in words while driving.
        public bool Captions,GuideVoice=true;
        public float CameraSpeed=1,CameraShake=1,SpeedView=1,UiScale=1;
        // The motors of the gamepad, 0 to 1. Unknown while the file has none, as before it was a setting.
        public float Rumble=.6f;
        public bool RumbleKnown;
        // Whether the camera looks a little where the car slides to.
        public bool SlideView=true;
        public InstrumentStyle Instruments;
        public HintStyle Hints;
        // Menus and cameras change without gliding there, for people whom that makes unwell.
        public bool CalmMotion;
        // The driver's seat: angle of the view from bottom to top, degrees; the screen and how far the eyes are from it;
        // centimetres and degrees of the seat, its back and the driver; the outer mirrors, degrees further out.
        public readonly struct Span{public readonly float Least,Most,Usual,Step;public Span(float least,float most,float usual,float step){Least=least;Most=most;Usual=usual;Step=step;}}
        public static readonly Span ViewSpan=new Span(20,100,60,1),InchSpan=new Span(10,100,27,1),AwaySpan=new Span(30,300,60,5),
            SlideSpan=new Span(-8,8,0,1),HeightSpan=new Span(-3,5,0,1),LeanSpan=new Span(-6,8,0,1),TallerSpan=new Span(-6,6,0,1),MirrorSpan=new Span(0,12,0,1);
        public float SeatView=60,ScreenInches=27,ScreenAway=60,SeatSlide,SeatHeight,SeatLean,EyeHeight,MirrorsOut;
        public DriverSeat Seat=>new DriverSeat{Slide=SeatSlide*.01f,Height=SeatHeight*.01f,Lean=SeatLean,Taller=EyeHeight*.01f};
        public bool InvertCamera;
        public string LastMap="",LastTime="",LastWeather="",LastCar="";
        // How fast the clock runs; files from before there was one keep the chosen time.
        public TimeFlow Flow;
        private string[] keys=(string[])DefaultKeys.Clone();
        private int[] pad=(int[])DefaultPad.Clone();
        // Axes and buttons for driving in the game's existing profile format.
        // Empty until the player changes one; the profile stored before is used then.
        public string PadProfile="";

        public string Key(DriveKey key)=>keys[(int)key];
        public int PadButton(PadAction action)=>pad[(int)action];
        // Arrow keys always drive too, unless the player gave one another task.
        public static string Arrow(DriveKey key)=>key==DriveKey.Forward?"UpArrow":key==DriveKey.Reverse?"DownArrow":
            key==DriveKey.Left?"LeftArrow":key==DriveKey.Right?"RightArrow":null;
        public string SecondKey(DriveKey key)
        {
            string arrow=Arrow(key);
            return arrow!=null&&Array.IndexOf(keys,arrow)<0?arrow:null;
        }
        // Keys with a fixed task: menu, manual gears 0-6, clutch, bag and test functions.
        public static bool Reserved(string key)
        {
            if(string.IsNullOrEmpty(key)||key=="None"||key=="Escape"||key=="Minus"||key=="KeypadMinus"||key=="B"||
                key.EndsWith("Shift",StringComparison.Ordinal)||key.EndsWith("Control",StringComparison.Ordinal)||
                key.StartsWith("Mouse",StringComparison.Ordinal)||key.StartsWith("Joystick",StringComparison.Ordinal))return true;
            if(key.Length==6&&key.StartsWith("Alpha",StringComparison.Ordinal)&&key[5]>='0'&&key[5]<='6')return true;
            foreach(string prefix in new[]{"F","Keypad"})
                if(key.Length>prefix.Length&&key.StartsWith(prefix,StringComparison.Ordinal)&&char.IsDigit(key[prefix.Length]))return true;
            return false;
        }
        private static bool Added(DriveKey key)=>key>=DriveKey.GearUp&&key<=DriveKey.LeverOn||key>=DriveKey.HighBeam&&key<=DriveKey.Foot;
        private static string Spare(string[] used)
        {
            foreach(string key in new[]{"F","V","N","Alpha7","Alpha8","Alpha9","Equals","Backspace","LeftBracket","RightBracket","Semicolon","Quote","Backslash","BackQuote","Tab","CapsLock","Insert","Delete","Home","End","PageUp","PageDown"})
                if(Array.IndexOf(used,key)<0)return key;
            for(char c='A';c<='Z';c++){string key=c.ToString();if(Array.IndexOf(used,key)<0&&!Reserved(key))return key;}
            return "";
        }
        private static bool KeyName(string key)
        {
            if(Reserved(key)||key.Length>32||!char.IsLetter(key[0]))return false;
            foreach(char c in key)if(!(c>='0'&&c<='9'||c>='A'&&c<='Z'||c>='a'&&c<='z'))return false;
            return true;
        }
        // A key already in use changes places, so no task is left without one.
        public bool SetKey(DriveKey key,string name)
        {
            if(!KeyName(name))return false;
            int other=Array.IndexOf(keys,name);
            if(other>=0)keys[other]=keys[(int)key];
            keys[(int)key]=name;return true;
        }
        public SpatialGamepadProfile Profile(string stored)
        {
            if(PadProfile!=""&&SpatialGamepadProfile.TryDecode(PadProfile,out var profile))return profile;
            SpatialGamepadProfile.TryDecode(stored,out profile);
            // One stored by the test panel may still have the buttons of that time.
            if(!profile.ExplicitDevices)for(int i=0;i<4;i++)if(Array.IndexOf(pad,Button(profile,(ProfileButton)i))>=0){var now=new SpatialGamepadProfile();profile.SetButtons(now.ReverseButton,now.StarterButton,now.UpButton,now.DownButton);break;}
            return profile;
        }
        // Buttons of the driving profile and of the game's own actions share one pad.
        public bool SetPadAction(PadAction action,int button,SpatialGamepadProfile profile)
        {
            int before=pad[(int)action];
            if(button<0||button>=SpatialGamepadProfile.ButtonCount)return false;
            if(button==before)return true;
            int other=Array.IndexOf(pad,button);
            if(other>=0)pad[other]=before;
            else
            {
                var changed=profile.Copy();
                if(ReplaceButton(changed,button,before))
                {
                    if(!changed.Valid)return false;
                    PadProfile=changed.Encode();
                }
            }
            pad[(int)action]=button;return true;
        }
        public enum ProfileButton { Reverse, Starter, GearUp, GearDown }
        public static int Button(SpatialGamepadProfile profile,ProfileButton which)=>which==ProfileButton.Reverse?profile.ReverseButton:
            which==ProfileButton.Starter?profile.StarterButton:which==ProfileButton.GearUp?profile.UpButton:profile.DownButton;
        private static void SetButton(SpatialGamepadProfile profile,ProfileButton which,int button)
        {
            if(which==ProfileButton.Reverse)profile.ReverseButton=button;
            else if(which==ProfileButton.Starter)profile.StarterButton=button;
            else if(which==ProfileButton.GearUp)profile.UpButton=button;
            else profile.DownButton=button;
        }
        private static bool ReplaceButton(SpatialGamepadProfile profile,int from,int to)
        {
            for(int i=0;i<4;i++)
                if(Button(profile,(ProfileButton)i)==from){SetButton(profile,(ProfileButton)i,to);return true;}
            return false;
        }
        public bool SetProfileButton(ProfileButton which,int button,SpatialGamepadProfile profile)
        {
            if(button<0||button>=SpatialGamepadProfile.ButtonCount)return false;
            int before=Button(profile,which);
            if(button==before)return true;
            var changed=profile.Copy();
            int action=Array.IndexOf(pad,button);
            if(action<0)ReplaceButton(changed,button,before);
            SetButton(changed,which,button);
            if(!changed.Valid)return false;
            if(action>=0)pad[action]=before;
            PadProfile=changed.Encode();return true;
        }
        // 0 steering, 1 throttle, 2 brake, 3 clutch, as in the calibration.
        public bool SetProfileAxis(int channel,PadAxisCapture.Result axis,SpatialGamepadProfile profile)
        {
            if(channel<0||channel>3||axis.Axis<0||axis.Axis>=SpatialGamepadProfile.AxisCount||profile.ExplicitDevices)return false;
            var changed=profile.Copy();changed.ClearCalibrations();
            int before=AxisOf(changed,channel);
            // Steering needs the full travel, so a pedal at rest at one end cannot serve.
            if(channel==0&&axis.Mode>=SpatialGamepadProfile.PedalMode.SignedPositive)return false;
            for(int other=0;other<4;other++)
                if(other!=channel&&AxisOf(changed,other)==axis.Axis)SetAxis(changed,other,before);
            SetAxis(changed,channel,axis.Axis);
            if(channel==0)changed.InvertSteer=axis.Mode==SpatialGamepadProfile.PedalMode.Negative;
            else if(channel==1)changed.ThrottleMode=axis.Mode;
            else if(channel==2)changed.BrakeMode=axis.Mode;
            else changed.ClutchMode=axis.Mode;
            if(!changed.Valid)return false;
            PadProfile=changed.Encode();return true;
        }
        public static int AxisOf(SpatialGamepadProfile profile,int channel)=>channel==0?profile.SteerAxis:channel==1?profile.ThrottleAxis:channel==2?profile.BrakeAxis:profile.ClutchAxis;
        private static void SetAxis(SpatialGamepadProfile profile,int channel,int axis)
        {
            if(channel==0)profile.SteerAxis=axis;else if(channel==1)profile.ThrottleAxis=axis;
            else if(channel==2)profile.BrakeAxis=axis;else profile.ClutchAxis=axis;
        }
        public void ResetKeys(){keys=(string[])DefaultKeys.Clone();}
        public void ResetPad(){pad=(int[])DefaultPad.Clone();PadProfile=new SpatialGamepadProfile().Encode();}

        public string Encode()
        {
            var text=new StringBuilder("{\n");
            void Line(string name,string value,bool last=false)=>text.Append("  ").Append(MenuJson.Quote(name)).Append(": ").Append(value).Append(last?"\n":",\n");
            string Number(float value)=>value.ToString("R",CultureInfo.InvariantCulture);
            string Flag(bool value)=>value?"true":"false";
            Line("version",CurrentVersion.ToString(CultureInfo.InvariantCulture));
            Line("language",MenuJson.Quote(Language.ToString()));
            Line("graphics",MenuJson.Quote(Graphics.ToString()));
            var picture=new List<string>();
            void Part(string name,string value)=>picture.Add("\n    "+MenuJson.Quote(name)+": "+value);
            Part("scale",Number(Picture.Scale));Part("distance",Number(Picture.Distance));Part("autoScale",Flag(Picture.AutoScale));Part("antiAliasing",MenuJson.Quote(Picture.AntiAliasing.ToString()));
            Part("anisotropy",MenuJson.Quote(Picture.Anisotropy.ToString()));Part("shadows",MenuJson.Quote(Picture.Shadows.ToString()));Part("textures",MenuJson.Quote(Picture.Textures.ToString()));Part("grass",MenuJson.Quote(Picture.Grass.ToString()));
            Part("ambientOcclusion",Flag(Picture.AmbientOcclusion));Part("contactShadows",Flag(Picture.ContactShadows));Part("clouds",MenuJson.Quote(Picture.Clouds.ToString()));Part("bloom",Flag(Picture.Bloom));Part("motionBlur",Flag(Picture.MotionBlur));Part("mist",MenuJson.Quote(Picture.Mist.ToString()));Part("mirrors",Flag(Picture.Mirrors));Part("bounceLight",MenuJson.Quote(Picture.BounceLight.ToString()));Part("surroundings",MenuJson.Quote(Picture.Surroundings.ToString()));Part("rayTracing",Flag(Picture.RayTracing));
            Line("picture","{"+string.Join(",",picture)+"\n  }");
            Line("dlss",MenuJson.Quote(Dlss.ToString()));Line("vsync",Flag(VSync));Line("frameLimit",FrameLimit.ToString(CultureInfo.InvariantCulture));Line("showFps",Flag(ShowFps));
            Line("width",Width.ToString(CultureInfo.InvariantCulture));
            Line("height",Height.ToString(CultureInfo.InvariantCulture));
            Line("fullscreen",Flag(Fullscreen));
            Line("volume",Number(Volume));Line("chimes",Number(Chimes));Line("menuSounds",Number(MenuSounds));Line("radio",Number(RadioVolume));Line("lastStation",MenuJson.Quote(LastStation));Line("captions",Flag(Captions));Line("guideVoice",Flag(GuideVoice));
            Line("mph",Flag(Mph));
            Line("steeringSensitivity",Number(SteeringSensitivity));
            Line("cameraSpeed",Number(CameraSpeed));Line("cameraShake",Number(CameraShake));Line("rumble",Number(Rumble));Line("speedView",Number(SpeedView));Line("slideView",Flag(SlideView));Line("instruments",MenuJson.Quote(Instruments.ToString()));Line("hints",MenuJson.Quote(Hints.ToString()));Line("calmMotion",Flag(CalmMotion));Line("invertCamera",Flag(InvertCamera));Line("uiScale",Number(UiScale));
            Line("seatView",Number(SeatView));Line("screenInches",Number(ScreenInches));Line("screenAway",Number(ScreenAway));Line("seatSlide",Number(SeatSlide));Line("seatHeight",Number(SeatHeight));
            Line("seatLean",Number(SeatLean));Line("eyeHeight",Number(EyeHeight));Line("mirrorsOut",Number(MirrorsOut));
            Line("gears",MenuJson.Quote(Gears.ToString()));
            Line("abs",Flag(Abs));
            Line("tcs",Flag(Tcs));
            Line("lastMap",MenuJson.Quote(LastMap));
            Line("lastTime",MenuJson.Quote(LastTime));
            Line("lastWeather",MenuJson.Quote(LastWeather));
            Line("timeFlow",MenuJson.Quote(Flow.ToString()));
            Line("lastCar",MenuJson.Quote(LastCar));
            var list=new List<string>();
            for(int i=0;i<KeyCount;i++)list.Add("\n    "+MenuJson.Quote(((DriveKey)i).ToString())+": "+MenuJson.Quote(keys[i]));
            Line("keys","{"+string.Join(",",list)+"\n  }");
            list.Clear();
            for(int i=0;i<PadActionCount;i++)list.Add("\n    "+MenuJson.Quote(((PadAction)i).ToString())+": "+pad[i].ToString(CultureInfo.InvariantCulture));
            Line("gamepadButtons","{"+string.Join(",",list)+"\n  }");
            Line("gamepadProfile",MenuJson.Quote(PadProfile),true);
            return text.Append("}\n").ToString();
        }

        public enum Source { Current, Older, Newer, Repaired, Broken }
        // Never throws. Each value that cannot be used is replaced by its default.
        public static Source Decode(string text,out GameSettings settings)
        {
            settings=new GameSettings();
            if(!MenuJson.TryParse(text,out var root))return Source.Broken;
            bool bad=false;int version=0;
            if(root.TryGetValue("version",out var stated)&&!Whole(stated,0,int.MaxValue,out version)){bad=true;version=0;}
            bool Has(string name,out object value)=>root.TryGetValue(name,out value);
            object item;
            if(Has("language",out item))bad|=!Named(item,ref settings.Language);
            var preset=settings.Graphics;
            if(Has("graphics",out item)){bad|=!Named(item,ref preset);settings.SetGraphics(preset);}
            // The parts count only for a picture of the player's own; presets may change with the game.
            if(preset==GraphicsPreset.Custom&&Has("picture",out item))
            {
                if(item is Dictionary<string,object> parts)foreach(var part in parts)bad|=!settings.SetPicture(part.Key,part.Value);
                else bad=true;
            }
            if(Has("dlss",out item))bad|=!Named(item,ref settings.Dlss);
            if(Has("vsync",out item))bad|=!Flagged(item,ref settings.VSync);
            if(Has("showFps",out item))bad|=!Flagged(item,ref settings.ShowFps);
            if(Has("frameLimit",out item)){if(Whole(item,0,1000,out int limit)&&Array.IndexOf(FrameLimits,limit)>=0)settings.FrameLimit=limit;else bad=true;}
            if(Has("width",out item)|Has("height",out var second))
            {
                if(Whole(item,0,16384,out int w)&&Whole(second,0,16384,out int h)&&(w==0&&h==0||w>=640&&h>=360)){settings.Width=w;settings.Height=h;}
                else bad=true;
            }
            if(Has("fullscreen",out item))bad|=!Flagged(item,ref settings.Fullscreen);
            if(Has("volume",out item))bad|=!Ranged(item,0,1,ref settings.Volume);
            if(Has("menuSounds",out item))bad|=!Ranged(item,0,1,ref settings.MenuSounds);
            if(Has("chimes",out item))bad|=!Ranged(item,0,1,ref settings.Chimes);
            if(Has("radio",out item))bad|=!Ranged(item,0,1,ref settings.RadioVolume);
            if(Has("lastStation",out item)&&item is string station&&station.Length<=2000)settings.LastStation=station;
            if(Has("guideVoice",out item))bad|=!Flagged(item,ref settings.GuideVoice);
            if(Has("captions",out item))bad|=!Flagged(item,ref settings.Captions);
            if(Has("mph",out item))bad|=!Flagged(item,ref settings.Mph);
            if(Has("steeringSensitivity",out item))bad|=!Ranged(item,MinSensitivity,MaxSensitivity,ref settings.SteeringSensitivity);
            if(Has("speedView",out item))bad|=!Ranged(item,0,1,ref settings.SpeedView);
            if(Has("slideView",out item))bad|=!Flagged(item,ref settings.SlideView);
            if(Has("instruments",out item))bad|=!Named(item,ref settings.Instruments);
            if(Has("hints",out item))bad|=!Named(item,ref settings.Hints);
            if(Has("calmMotion",out item))bad|=!Flagged(item,ref settings.CalmMotion);
            if(Has("rumble",out item)){if(Ranged(item,0,1,ref settings.Rumble))settings.RumbleKnown=true;else bad=true;}
            if(Has("cameraShake",out item))bad|=!Ranged(item,0,MaxCameraShake,ref settings.CameraShake);
            if(Has("cameraSpeed",out item))bad|=!Ranged(item,MinCameraSpeed,MaxCameraSpeed,ref settings.CameraSpeed);
            if(Has("invertCamera",out item))bad|=!Flagged(item,ref settings.InvertCamera);
            if(Has("uiScale",out item)){float size=1;if(Ranged(item,0,9,ref size)&&Array.IndexOf(UiScales,size)>=0)settings.UiScale=size;else bad=true;}
            void Within(string name,Span span,ref float target){if(root.TryGetValue(name,out var value))bad|=!Ranged(value,span.Least,span.Most,ref target);}
            Within("seatView",ViewSpan,ref settings.SeatView);Within("screenInches",InchSpan,ref settings.ScreenInches);Within("screenAway",AwaySpan,ref settings.ScreenAway);Within("seatSlide",SlideSpan,ref settings.SeatSlide);
            Within("seatHeight",HeightSpan,ref settings.SeatHeight);Within("seatLean",LeanSpan,ref settings.SeatLean);Within("eyeHeight",TallerSpan,ref settings.EyeHeight);Within("mirrorsOut",MirrorSpan,ref settings.MirrorsOut);
            // Files from before there was a lever.
            if(Has("manualGears",out item)){bool manual=false;bad|=!Flagged(item,ref manual);if(manual)settings.Gears=GearMode.Manual;}
            if(Has("gears",out item))bad|=!Named(item,ref settings.Gears);
            if(Has("abs",out item))bad|=!Flagged(item,ref settings.Abs);
            if(Has("tcs",out item))bad|=!Flagged(item,ref settings.Tcs);
            if(Has("lastMap",out item))bad|=!Name(item,ref settings.LastMap);
            if(Has("lastTime",out item))bad|=!Name(item,ref settings.LastTime);
            if(Has("lastWeather",out item))bad|=!Name(item,ref settings.LastWeather);
            if(Has("timeFlow",out item))bad|=!Named(item,ref settings.Flow);
            if(Has("lastCar",out item))bad|=!Name(item,ref settings.LastCar);
            if(Has("keys",out item))
            {
                if(item is Dictionary<string,object> map)
                {
                    var read=(string[])settings.keys.Clone();var given=new bool[KeyCount];
                    for(int i=0;i<KeyCount;i++)
                        if(map.TryGetValue(((DriveKey)i).ToString(),out var key))
                        {given[i]=true;if(key is string name&&KeyName(name))read[i]=name;else bad=true;}
                    // Tasks added since that file was written give way to the player's own keys.
                    for(int i=0;i<KeyCount;i++)
                    {
                        if(given[i]||!Added((DriveKey)i))continue;
                        for(int k=0;k<KeyCount;k++)if(k!=i&&(given[k]||k<i)&&read[k]==read[i]){read[i]=Spare(read);break;}
                    }
                    // Upgrade untouched full-size nav-cluster defaults (Insert/Home/Delete/End/PageUp/PageDown) to 75%-friendly keys.
                    (DriveKey Key,string Old,string New)[] compact={
                        (DriveKey.WindowPick,"End","Alpha7"),(DriveKey.WindowDown,"PageDown","Alpha8"),(DriveKey.WindowUp,"PageUp","Alpha9"),
                        (DriveKey.Radio,"Insert","N"),(DriveKey.RadioNext,"Home","Equals"),(DriveKey.RadioBack,"Delete","Backspace")};
                    foreach(var m in compact)
                        if(read[(int)m.Key]==m.Old&&Array.IndexOf(read,m.New)<0)read[(int)m.Key]=m.New;
                    if(new HashSet<string>(read,StringComparer.Ordinal).Count==KeyCount)settings.keys=read;else bad=true;
                }
                else bad=true;
            }
            if(Has("gamepadProfile",out item))
            {
                if(item is string encoded&&(encoded==""||SpatialGamepadProfile.TryDecode(encoded,out _)))settings.PadProfile=encoded;
                else bad=true;
            }
            if(Has("gamepadButtons",out item)||settings.PadProfile!="")
            {
                var map=item as Dictionary<string,object>;
                if(root.ContainsKey("gamepadButtons")&&map==null)bad=true;
                else
                {
                    string profileBefore=settings.PadProfile;map=map??new Dictionary<string,object>();var read=(int[])settings.pad.Clone();var used=new HashSet<int>();bool distinct=true;
                    foreach(var pair in map)if(Enum.TryParse(pair.Key,out PadAction _))bad|=!Whole(pair.Value,0,SpatialGamepadProfile.ButtonCount-1,out _);
                    if(!map.ContainsKey(nameof(PadAction.CarMenu)))OlderPad(settings,read,ref map);
                    for(int i=0;i<PadActionCount;i++)
                    {
                        if(map.TryGetValue(((PadAction)i).ToString(),out var button))
                        {if(Whole(button,0,SpatialGamepadProfile.ButtonCount-1,out int index))read[i]=index;else bad=true;}
                        distinct&=used.Add(read[i]);
                    }
                    if(distinct)settings.pad=read;else{bad=true;settings.PadProfile=profileBefore;}
                }
            }
            return version>CurrentVersion?Source.Newer:bad?Source.Repaired:version<CurrentVersion?Source.Older:Source.Current;
        }
        // Buttons from before the two menus of the pad. Whoever had left them alone gets the present ones;
        // buttons of one's own, and those of a steering wheel, stay, and the new tasks take what is free.
        private static void OlderPad(GameSettings settings,int[] read,ref Dictionary<string,object> map)
        {
            var profile=settings.Profile("");bool given=settings.PadProfile!="";
            // A value that cannot be read says nothing about what the player wanted.
            bool Same(Dictionary<string,object> file,int[] usual)
            {
                for(int i=0;i<PadActionCount;i++)
                    if(file.TryGetValue(((PadAction)i).ToString(),out var value)&&Whole(value,0,SpatialGamepadProfile.ButtonCount-1,out int at)&&!(i<usual.Length&&at==usual[i]))return false;
                return true;
            }
            bool own=given&&(profile.ExplicitDevices||!profile.HasButtons(1,3,5,4))||!Same(map,map.ContainsKey(nameof(PadAction.Foot))?SecondPad:FirstPad);
            if(!own)
            {
                map=new Dictionary<string,object>();
                if(given){var now=new SpatialGamepadProfile();profile.SetButtons(now.ReverseButton,now.StarterButton,now.UpButton,now.DownButton);settings.PadProfile=profile.Encode();}
                return;
            }
            // The buttons of the drive were the usual ones of that time.
            if(!given){profile.SetButtons(1,3,5,4);settings.PadProfile=profile.Encode();}
            var taken=new HashSet<int>();foreach(var value in map.Values)if(Whole(value,0,SpatialGamepadProfile.ButtonCount-1,out int at))taken.Add(at);
            for(int k=0;k<4;k++)taken.Add(Button(profile,(ProfileButton)k));
            for(int i=0;i<PadActionCount;i++)
            {
                if(map.ContainsKey(((PadAction)i).ToString()))continue;
                int want=i<SecondPad.Length?SecondPad[i]:DefaultPad[i];
                for(int k=SpatialGamepadProfile.ButtonCount-1;k>=0&&taken.Contains(want);k--)if(!taken.Contains(k))want=k;
                read[i]=want;taken.Add(want);
            }
        }
        // One part of the picture by its name in the file. Unknown names are left alone.
        public bool SetPicture(string name,object value)
        {
            var p=OwnPicture();
            switch(name)
            {
                case "scale":
                    if(!Ranged(value,GraphicsOptions.MinScale,1,ref p.Scale))return false;
                    p.Scale=(float)Math.Round(p.Scale*20)/20;return true;
                case "distance":
                    if(!Ranged(value,GraphicsOptions.MinDistance,GraphicsOptions.MaxDistance,ref p.Distance))return false;
                    p.Distance=(float)Math.Round(p.Distance*20)/20;return true;
                case "autoScale":return Flagged(value,ref p.AutoScale);
                case "antiAliasing":return Named(value,ref p.AntiAliasing);
                case "shadows":return Named(value,ref p.Shadows);
                case "anisotropy":return Named(value,ref p.Anisotropy);
                case "textures":return !"Off".Equals(value)&&Named(value,ref p.Textures);
                case "grass":return Named(value,ref p.Grass);
                case "ambientOcclusion":return Flagged(value,ref p.AmbientOcclusion);
                case "contactShadows":return Flagged(value,ref p.ContactShadows);
                // Both were on or off in older files.
                case "clouds":if(value is bool painted){p.Clouds=painted?CloudStyle.Painted:CloudStyle.Off;return true;}return Named(value,ref p.Clouds);
                case "mist":return Named(value,ref p.Mist);
                case "mirrors":return Flagged(value,ref p.Mirrors);
                case "bloom":return Flagged(value,ref p.Bloom);
                case "motionBlur":return Flagged(value,ref p.MotionBlur);
                case "lightShafts":{bool on=false;if(!Flagged(value,ref on))return false;p.Mist=on?DetailLevel.Medium:DetailLevel.Off;return true;}
                case "bounceLight":return Named(value,ref p.BounceLight);
                case "surroundings":return Named(value,ref p.Surroundings);
                case "rayTracing":return Flagged(value,ref p.RayTracing);
            }
            return true;
        }
        private static bool Whole(object value,int min,int max,out int whole)
        {
            whole=0;
            if(!(value is double number)||number!=Math.Floor(number)||number<min||number>max)return false;
            whole=(int)number;return true;
        }
        private static bool Ranged(object value,float min,float max,ref float target)
        {
            if(!(value is double number)||number<min||number>max)return false;
            target=(float)number;return true;
        }
        private static bool Flagged(object value,ref bool target)
        {
            if(!(value is bool flag))return false;
            target=flag;return true;
        }
        private static bool Named<T>(object value,ref T target) where T:struct
        {
            if(!(value is string name)||Array.IndexOf(Enum.GetNames(typeof(T)),name)<0)return false;
            target=(T)Enum.Parse(typeof(T),name);return true;
        }
        // Maps may be added or removed later; the game checks the name when it is used.
        private static bool Name(object value,ref string target)
        {
            if(!(value is string name)||name.Length>64)return false;
            target=name;return true;
        }
    }
}
