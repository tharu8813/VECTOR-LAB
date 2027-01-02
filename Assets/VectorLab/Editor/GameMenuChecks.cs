using System;
using System.Collections.Generic;
using System.IO;
using Vector3=UnityEngine.Vector3;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab
{
    public static class GameMenuChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        private static GameSettings Changed()
        {
            var s=new GameSettings{Language=MenuLanguage.English,VSync=false,FrameLimit=90,ShowFps=true,Width=1920,Height=1080,Fullscreen=true,Mph=true,Gears=GearMode.Manual,Abs=false,Tcs=false,
                Volume=.35f,Chimes=.45f,MenuSounds=.65f,RadioVolume=.25f,LastStation="https://a.test/x",Captions=true,GuideVoice=false,SteeringSensitivity=.8f,CameraSpeed=1.5f,CameraShake=.25f,SpeedView=.5f,SlideView=false,Instruments=InstrumentStyle.Cluster,Hints=HintStyle.Never,CalmMotion=true,InvertCamera=true,UiScale=1.1f,LastMap="Meadow",LastTime="Night",LastWeather="Rain",LastCar="Sedan",Flow=TimeFlow.OneHour,
                SeatView=42,ScreenInches=32,ScreenAway=85,SeatSlide=-5,SeatHeight=3,SeatLean=4,EyeHeight=-2,MirrorsOut=6};
            s.SetGraphics(GraphicsPreset.Low);
            Require(s.SetKey(DriveKey.Forward,"E")&&s.SetPadAction(PadAction.Camera,9,new SpatialGamepadProfile())&&
                s.SetProfileButton(GameSettings.ProfileButton.GearUp,11,new SpatialGamepadProfile()),"Prepare changed settings");
            return s;
        }
        public static void Format()
        {
            string defaults=new GameSettings().Encode();
            Require(GameSettings.Decode(defaults,out var read)==GameSettings.Source.Current&&read.Encode()==defaults,"Defaults survive");
            string changed=Changed().Encode();
            Require(changed!=defaults&&GameSettings.Decode(changed,out read)==GameSettings.Source.Current&&read.Encode()==changed,"All changed values survive");
            Require(read.Key(DriveKey.Forward)=="E"&&read.PadButton(PadAction.Camera)==9&&read.Profile("").UpButton==11&&read.LastMap=="Meadow"&&read.LastCar=="Sedan"&&
                read.Graphics==GraphicsPreset.Low&&read.Picture.Scale==.8f&&!read.VSync&&read.FrameLimit==90&&read.ShowFps&&read.Mph&&read.Fullscreen&&read.Manual&&!read.Abs&&!read.Tcs&&read.Chimes==.45f&&read.MenuSounds==.65f&&read.RadioVolume==.25f&&read.LastStation=="https://a.test/x"&&read.Volume==.35f&&read.Captions&&!read.GuideVoice&&read.CameraSpeed==1.5f&&read.CameraShake==.25f&&read.SpeedView==.5f&&!read.SlideView&&read.Instruments==InstrumentStyle.Cluster&&read.InvertCamera&&read.UiScale==1.1f,"Read values");
            Require(read.SeatView==42&&read.ScreenInches==32&&read.ScreenAway==85&&read.SeatSlide==-5&&read.SeatHeight==3&&read.SeatLean==4&&read.EyeHeight==-2&&read.MirrorsOut==6&&Math.Abs(read.Seat.Slide+.05f)<1e-6f,"The seat is kept");
            Require(GameSettings.Decode(changed.Replace("\"seatHeight\": 3","\"seatHeight\": 300"),out read)==GameSettings.Source.Repaired&&read.SeatHeight==0&&read.SeatSlide==-5,"No seat above the roof");
            Require(GameSettings.Decode(changed.Replace("\"uiScale\": 1.1","\"uiScale\": 1.15"),out read)==GameSettings.Source.Repaired&&read.UiScale==1,"Unknown size of the texts");
            Require(GameSettings.Decode("{\"volume\":0.5}",out read)==GameSettings.Source.Older&&read.Volume==.5f&&read.Key(DriveKey.Brake)=="Space","No version is an older file");
            Require(GameSettings.Decode(changed.Replace("\"version\": 1","\"version\": 7"),out read)==GameSettings.Source.Newer&&read.Mph,"Newer file read as far as known");
            foreach(string broken in new[]{null,"","{","[]","null","hello","{\"volume\":}","{\"volume\":1} x","{\"a\":\"\\q\"}","{\"version\":1,}",new string('[',5000),
                "{\"a\":1e999}",changed.Substring(0,changed.Length/2)})
                Require(GameSettings.Decode(broken,out read)==GameSettings.Source.Broken&&read.Encode()==defaults,"Broken text gives defaults: "+broken);
            foreach(string bad in new[]{"\"volume\":7","\"volume\":\"loud\"","\"graphics\":\"Best\"","\"graphics\":\"1\"","\"vsync\":1","\"frameLimit\":77","\"language\":3","\"width\":-5,\"height\":4","\"width\":1920",
                "\"mph\":1","\"captions\":1","\"abs\":0","\"steeringSensitivity\":0","\"keys\":[]","\"keys\":{\"Forward\":\"S\"}","\"keys\":{\"Forward\":\"Escape\"}","\"keys\":{\"Forward\":4}",
                "\"gamepadProfile\":\"4|x\"","\"gamepadButtons\":{\"Pause\":99}","\"gamepadButtons\":{\"Pause\":8,\"Lights\":8}","\"lastMap\":2","\"fullscreen\":null"})
            {
                Require(GameSettings.Decode("{\"version\":1,"+bad+"}",out read)==GameSettings.Source.Repaired&&read.Encode()==defaults,"Unusable value gives its default: "+bad);
                Require(GameSettings.Decode("{\"version\":1,"+bad+",\"lastTime\":\"Night\"}",out read)==GameSettings.Source.Repaired&&read.LastTime=="Night","Other values stay: "+bad);
            }
            var odd=new GameSettings{LastMap="a\"\\\n가"};
            Require(GameSettings.Decode(odd.Encode(),out read)==GameSettings.Source.Current&&read.LastMap==odd.LastMap,"Quoted text");
            // Cutting or changing any one character must never throw.
            var random=new Random(5);
            for(int i=0;i<4000;i++)
            {
                var text=changed.ToCharArray();text[random.Next(text.Length)]=(char)random.Next(1,300);
                GameSettings.Decode(new string(text),out read);
                Require(GameSettings.Decode(read.Encode(),out _)==GameSettings.Source.Current,"Whatever was read can be saved");
            }
            Console.WriteLine("Menu settings: format, defaults, repair and 4000 damaged files");
        }
        public static void Files()
        {
            string folder=Path.Combine(Path.GetTempPath(),"vector-lab-menu-"+Guid.NewGuid().ToString("N"));
            try
            {
                var store=new GameSettingsStore(folder);string defaults=new GameSettings().Encode();
                Require(store.Load().Encode()==defaults&&store.Message==null&&!Directory.Exists(folder),"Missing file is quiet and creates nothing");
                Require(store.Save(Changed())&&new GameSettingsStore(folder).Load().Encode()==Changed().Encode(),"Saved and loaded");
                Require(store.Save(new GameSettings())&&File.ReadAllText(store.FilePath)==defaults&&Directory.GetFiles(folder).Length==1,"Replaced, nothing left over");
                foreach(string damaged in new[]{"{ broken","","{\"version\":9,\"mph\":true}","{\"version\":1,\"volume\":99}"})
                {
                    File.WriteAllText(store.FilePath,damaged);
                    var before=new HashSet<string>(Directory.GetFiles(folder));
                    var next=new GameSettingsStore(folder);var loaded=next.Load();
                    Require(next.Message!=null&&next.BackupPath!=null&&!before.Contains(next.BackupPath)&&File.ReadAllText(next.BackupPath)==damaged,"Kept aside: "+damaged);
                    Require(next.Save(loaded)&&File.ReadAllText(next.BackupPath)==damaged,"Backup outlives saving");
                    var after=new GameSettingsStore(folder);after.Load();
                    Require(after.Message==null&&after.BackupPath==null,"Only one backup per damaged file");
                }
                // In use by another program at the start: defaults now, kept aside before saving.
                string mine=Changed().Encode();File.WriteAllText(store.FilePath,mine);
                var busy=new GameSettingsStore(folder);
                using(new FileStream(store.FilePath,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                {
                    if(Path.DirectorySeparatorChar=='\\')
                    {
                        Require(busy.Load().Encode()==defaults&&busy.Message!=null,"Locked file gives defaults");
                        Require(!busy.Save(new GameSettings()),"Locked file is not replaced");
                    }
                }
                if(Path.DirectorySeparatorChar=='\\')
                    Require(busy.Save(new GameSettings())&&File.ReadAllText(busy.BackupPath)==mine,"Unread file kept before it is replaced");
                Require(!new GameSettingsStore(Path.Combine(store.FilePath,"below")).Save(new GameSettings()),"Impossible folder reports failure");
            }
            finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}
            Console.WriteLine("Menu settings files: missing, saved, damaged, newer, locked");
        }
        public static void Bindings()
        {
            var s=new GameSettings();
            for(int i=0;i<GameSettings.KeyCount;i++)Require(!GameSettings.Reserved(s.Key((DriveKey)i)),"Default keys are allowed");
            foreach(string key in new[]{"Escape","F1","F12","Alpha3","Keypad0","Minus","LeftShift","RightControl","Mouse0","JoystickButton0","B","None","",null})
                Require(!s.SetKey(DriveKey.Forward,key)&&s.Key(DriveKey.Forward)=="W","Refused key "+key);
            Require(s.SetKey(DriveKey.Forward,"F")&&s.SetKey(DriveKey.Forward,"S")&&s.Key(DriveKey.Reverse)=="F","Used key changes places");
            Require(s.SecondKey(DriveKey.Left)=="LeftArrow"&&s.SecondKey(DriveKey.Camera)==null,"Arrows drive too");
            Require(s.SetKey(DriveKey.Camera,"LeftArrow")&&s.SecondKey(DriveKey.Left)==null,"An arrow with another task no longer steers");
            s.ResetKeys();Require(s.Encode()==new GameSettings().Encode(),"Keys back to defaults");

            // Any sequence of changes leaves every button with one task.
            var random=new Random(11);string stored=new SpatialGamepadProfile{InvertSteer=true}.Encode();
            Require(s.Profile(stored).InvertSteer&&!s.Profile("nonsense").InvertSteer,"Earlier profile is used until changed");
            for(int i=0;i<3000;i++)
            {
                var profile=s.Profile(stored);
                int button=random.Next(-1,SpatialGamepadProfile.ButtonCount+1);
                if(random.Next(3)==0)s.SetProfileAxis(random.Next(4),new PadAxisCapture.Result(random.Next(SpatialGamepadProfile.AxisCount),(SpatialGamepadProfile.PedalMode)random.Next(4)),profile);
                else if(random.Next(2)==0)s.SetPadAction((PadAction)random.Next(GameSettings.PadActionCount),button,profile);
                else s.SetProfileButton((GameSettings.ProfileButton)random.Next(4),button,profile);
                var used=new HashSet<int>();profile=s.Profile(stored);
                for(int b=0;b<4;b++)Require(used.Add(GameSettings.Button(profile,(GameSettings.ProfileButton)b)),"Driving button has two tasks");
                for(int b=0;b<GameSettings.PadActionCount;b++)Require(used.Add(s.PadButton((PadAction)b)),"Action button has two tasks");
                Require(profile.Valid&&GameSettings.Decode(s.Encode(),out _)==GameSettings.Source.Current,"Profile can be used and saved");
            }
            Require(s.Profile(stored).InvertSteer!=new SpatialGamepadProfile().InvertSteer||s.PadProfile!="","Changed profile is stored");
            s.ResetPad();Require(!s.Profile(stored).InvertSteer,"Gamepad back to defaults");
            var several=new SpatialGamepadProfile();several.SetExplicitDevices(true);
            Require(!s.SetProfileAxis(0,new PadAxisCapture.Result(3,SpatialGamepadProfile.PedalMode.Positive),several),"Several devices are left to the expert page");

            var rest=new float[16];var now=new float[16];
            Require(!PadAxisCapture.Detect(rest,now).Found,"Nothing moved");
            now[9]=.9f;now[2]=.3f;var found=PadAxisCapture.Detect(rest,now);
            Require(found.Axis==9&&found.Mode==SpatialGamepadProfile.PedalMode.Positive,"Trigger");
            now[9]=-.9f;Require(PadAxisCapture.Detect(rest,now).Mode==SpatialGamepadProfile.PedalMode.Negative,"Other way");
            rest[4]=-1;now[4]=1;found=PadAxisCapture.Detect(rest,now);
            Require(found.Axis==4&&found.Mode==SpatialGamepadProfile.PedalMode.SignedPositive,"Pedal resting at one end");
            Console.WriteLine("Menu bindings: keys, 3000 gamepad changes, axis detection");
        }
        public static void Input()
        {
            var repeat=new MenuRepeat();int moves=0;
            for(int i=0;i<200;i++)moves+=Math.Abs(repeat.Step(-1,.01f));
            Require(moves==0,"A pedal at rest at one end does not move the menu");
            repeat.Step(0,.01f);
            for(int i=0;i<100;i++)moves+=repeat.Step(1,.01f);
            Require(moves>=6&&moves<=8,"First step, then repeats in one second: "+moves);
            Require(repeat.Step(.5f,.01f)==0&&repeat.Step(-1,.01f)==-1,"Turning round moves at once");
            var steer=new SteeringInput();
            foreach(float x in new[]{-1f,-.37f,0,.2f,1})
                foreach(bool key in new[]{false,true})Require(steer.Step(x,key,1,1/120f)==x,"Default passes input unchanged");
            Require(steer.Step(.5f,false,1.5f,1/120f)>.5f&&steer.Step(.5f,false,.5f,1/120f)<.5f&&steer.Step(-1,false,.5f,1/120f)==-1,"Stick curve keeps its end");
            steer.Reset();float value=0;int ticks=0;
            while(value<1&&ticks<1000){float next=steer.Step(1,true,.5f,1/120f);Require(next>value,"Key turns in steadily");value=next;ticks++;}
            Require(ticks>=59&&ticks<=61&&steer.Step(0,true,.5f,1/120f)==0&&steer.Step(1,true,1.4f,1/120f)==1,"Key turn-in time "+ticks);
            Require(steer.Step(1,true,.5f,1/120f)>0&&steer.Step(-1,true,.5f,1/120f)<0,"Other key at once the other way");
            DisplayChoice.Resolve(new GameSettings(),2560,1440,out int w,out int h);Require(w==1280&&h==720,"Window as before");
            DisplayChoice.Resolve(new GameSettings{Fullscreen=true},2560,1440,out w,out h);Require(w==2560&&h==1440,"Full screen is the desktop");
            DisplayChoice.Resolve(new GameSettings{Fullscreen=true,Width=1920,Height=1080},2560,1440,out w,out h);Require(w==1920&&h==1080,"Chosen size");
            Console.WriteLine("Menu input: repeat, sensitivity, display size");
        }
        private sealed class Host:IMenuHost
        {
            public readonly List<string> Calls=new List<string>();
            public GameMenu Menu;
            public bool Resumable=true;
            public IReadOnlyList<string> Cars=>new[]{"Gourami","Sedan"};
            public IReadOnlyList<string> Maps=>new[]{"Seoul","Meadow","Circuit","CrashArea","Runway"};
            public IReadOnlyList<string> Weathers=>Enum.GetNames(typeof(Weather));
            public IReadOnlyList<string> Times=>new[]{"Day","Evening","Night"};
            public IReadOnlyList<(int Width,int Height)> Resolutions=>new[]{(1280,720),(1920,1080)};
            public string StoredPadProfile=>"";
            public bool PlainPad=>true;
            public GraphicsPreset Advised=>GraphicsPreset.Medium;
            public float ScreenAspect=>16/9f;
            public float ScreenShare=>1;
            public bool RayTracing { get; set; }
            public bool Dlss { get; set; }
            public bool SystemKorean { get; set; }
            public bool CanResume=>Resumable;
            public bool HasTown=>true;
            public IReadOnlyList<(string Id,string Name,string Value)> TownGoals=>new (string,string,string)[]{("Stop",null,"1.2 km"),("Fuel",null,"300 m"),("Workshop",null,"310 m"),("Car",null,"20 m"),("Store",null,"20 m"),("Cafe",null,"20 m"),("Food",null,"20 m"),("Clothes",null,"20 m"),("Medicine",null,"20 m"),("Books",null,"20 m"),("Flowers",null,"20 m"),("Machine",null,"20 m")};
            public void GuideTo(string id){Calls.Add("guide "+id);Menu.Close();}
            public void StartDriving(){Calls.Add("start");Menu.Close();}
            public void Resume(){Calls.Add("resume");Menu.Close();}
            public void ResetCar(){Calls.Add("reset");Menu.Close();}
            public void ToMainMenu(){Calls.Add("main");Menu.Show(MenuPage.Main);}
            public void Quit()=>Calls.Add("quit");
            public void SettingsChanged()=>Calls.Add("changed");
            public void ApplyDisplay()=>Calls.Add("display");
        }
        // Reaches a row the way a player with only a d-pad does.
        private static void Go(GameMenu menu,string id)
        {
            for(int i=0;i<menu.Rows.Count&&menu.Rows[menu.Focus].Id!=id;i++)menu.Move(1);
            Require(menu.Rows[menu.Focus].Id==id&&menu.Rows[menu.Focus].Enabled,"Reach "+id+" on "+menu.Page);
        }
        private static GameMenu.Row Row(GameMenu menu,string id){foreach(var row in menu.Rows)if(row.Id==id)return row;throw new InvalidOperationException("No row "+id);}
        public static void Picture()
        {
            // A picture of one's own survives, one bad part gives only its default, presets ignore the parts.
            var s=new GameSettings();s.SetGraphics(GraphicsPreset.Lowest);s.OwnPicture().Shadows=DetailLevel.Medium;
            Require(GameSettings.Decode(s.Encode(),out var read)==GameSettings.Source.Current&&read.Encode()==s.Encode()&&read.Picture.Shadows==DetailLevel.Medium&&!read.Picture.Bloom,"Own picture");
            Require(GameSettings.Decode(s.Encode().Replace("\"scale\": 0.6","\"scale\": 0.1"),out read)==GameSettings.Source.Repaired&&read.Picture.Scale==1&&!read.Picture.Bloom,"Impossible scale");
            Require(GameSettings.Decode(s.Encode().Replace("\"textures\": \"Low\"","\"textures\": \"Off\""),out read)==GameSettings.Source.Repaired&&read.Picture.Textures==DetailLevel.High,"No textures");
            Require(GameSettings.Decode("{\"version\":1,\"graphics\":\"Medium\",\"picture\":{\"bloom\":false}}",out read)==GameSettings.Source.Current&&read.Picture.Bloom,"Presets come from the game");
            Require(GameSettings.Decode("{\"version\":1,\"graphics\":\"Custom\",\"picture\":[]}",out read)==GameSettings.Source.Repaired,"Not a list of parts");
            void Advice(string name,int vendor,int memory,bool builtIn,GraphicsPreset preset)=>
                Require(GraphicsAdvice.BuiltIn(name,vendor)==builtIn&&GraphicsAdvice.For(name,vendor,memory)==preset,"Advice for "+name+": "+GraphicsAdvice.For(name,vendor,memory));
            const int intel=0x8086,amd=0x1002,nvidia=0x10DE;
            Advice("Intel(R) UHD Graphics 770",intel,24000,true,GraphicsPreset.Lowest);Advice("Intel(R) Iris(R) Xe Graphics",intel,8000,true,GraphicsPreset.Lowest);
            Advice("Intel(R) HD Graphics 630",intel,128,true,GraphicsPreset.Lowest);Advice("Intel(R) Arc(TM) 140V GPU (16GB)",intel,9000,true,GraphicsPreset.Low);
            Advice("Intel(R) Arc(TM) Graphics",intel,9000,true,GraphicsPreset.Low);Advice("Intel(R) Arc(TM) A770 Graphics",intel,16000,false,GraphicsPreset.High);Advice("Intel(R) Arc(TM) B580 Graphics",intel,12000,false,GraphicsPreset.High);
            Advice("AMD Radeon(TM) Graphics",amd,512,true,GraphicsPreset.Lowest);Advice("AMD Radeon(TM) Vega 8 Graphics",amd,2048,true,GraphicsPreset.Lowest);
            Advice("AMD Radeon 780M Graphics",amd,4096,true,GraphicsPreset.Low);Advice("AMD Radeon RX 7600",amd,8176,false,GraphicsPreset.High);Advice("Radeon RX 580 Series",amd,8192,false,GraphicsPreset.High);
            Advice("NVIDIA GeForce RTX 5060",nvidia,7900,false,GraphicsPreset.High);Advice("NVIDIA GeForce GTX 1650",nvidia,3935,false,GraphicsPreset.Medium);
            Advice("NVIDIA GeForce GTX 1050",nvidia,1990,false,GraphicsPreset.Lowest);Advice("Microsoft Basic Render Driver",0x1414,16000,true,GraphicsPreset.Lowest);Advice(null,0,0,false,GraphicsPreset.Lowest);

            // A chip whose time grows with the pixels, plus a fixed part.
            foreach(float full in new[]{4f,15f,24f,40f,200f})
            {
                var auto=new AdaptiveScale();auto.Reset(1);int changes=0;float gpu=0;
                for(int i=0;i<3600;i++)
                {
                    gpu=1+full*auto.Scale*auto.Scale;
                    if(auto.Next(gpu*(i%2==0?.95f:1.05f),1/60f,16.67f,1)&&i>1800)changes++;
                }
                Require(changes==0,"Settles for "+full+" ms");
                Require(auto.Scale>=AdaptiveScale.Lowest&&auto.Scale<=1&&(gpu<16.67f||auto.Scale==AdaptiveScale.Lowest),"Fits the frame: "+full+" ms at "+auto.Scale);
                if(full<=4)Require(auto.Scale==1,"A fast chip keeps the full picture");
                Console.WriteLine(FormattableString.Invariant($"Automatic resolution: {full:F0} ms at full size settles at {auto.Scale*100:F0}% and {gpu:F1} ms"));
            }
            var silent=new AdaptiveScale();silent.Reset(.8f);for(int i=0;i<600;i++)Require(!silent.Next(0,1/60f,16.67f,.8f),"No times, no changes");
            Require(silent.Next(0,1/60f,16.67f,.6f)&&silent.Scale==.6f,"A smaller choice counts at once");
        }
        public static void Navigation()
        {
            var host=new Host();var menu=new GameMenu(new GameSettings(),host);host.Menu=menu;var s=menu.Settings;
            menu.Show(MenuPage.Main);
            Require(menu.Rows[menu.Focus].Id=="Start","Start has the focus at first");
            Go(menu,"Car");Require(menu.Note.Contains("Fishboe"),"The maker of the car is named");
            // Cars and maps have pages of their own: looking changes nothing, only choosing does.
            string first=GameMenu.Known(host.Cars,s.LastCar),place=GameMenu.Known(host.Maps,s.LastMap);menu.Adjust(-1);Require(menu.Page==MenuPage.Main,"Nothing to the left of a page");
            menu.Submit();Require(menu.Page==MenuPage.Cars&&menu.Rows.Count==host.Cars.Count&&menu.Rows[menu.Focus].Id=="Car."+first&&menu.Rows[menu.Focus].Value!="","The car in use has the focus");
            menu.Walk(1,0);Require(menu.Rows[menu.Focus].Id=="Car.Sedan"&&!menu.Note.Contains("Fishboe")&&menu.Note!=""&&GameMenu.Known(host.Cars,s.LastCar)==first,"Looking at a car does not choose it");
            menu.Cancel();Require(menu.Page==MenuPage.Main&&menu.Rows[menu.Focus].Id=="Car"&&GameMenu.Known(host.Cars,s.LastCar)==first,"Back without a choice");
            menu.Submit();menu.Walk(1,0);host.Calls.Clear();menu.Submit();Require(s.LastCar=="Sedan"&&menu.Page==MenuPage.Main&&menu.Rows[menu.Focus].Id=="Car"&&host.Calls.Contains("changed"),"A car is chosen");
            Go(menu,"Map");menu.Adjust(1);Require(menu.Page==MenuPage.Maps&&menu.Rows[menu.Focus].Id=="Map."+place&&menu.Note!="","Maps, by the way to the right");
            // Five places in two columns: the last line has one.
            menu.Walk(0,1);Require(menu.Focus==2,"One line down");menu.Walk(1,0);menu.Walk(0,1);Require(menu.Focus==4,"The short last line");menu.Walk(0,1);Require(menu.Focus==0,"And round");menu.Walk(0,-1);Require(menu.Focus==4,"Up again");
            Require(GameMenu.Known(host.Maps,"Pad")=="CrashArea"&&GameMenu.Known(host.Maps,"Runway")=="Runway"&&GameMenu.Known(host.Maps,"City")=="Seoul","Names from older files");
            while(menu.Rows[menu.Focus].Id!="Map.Runway")menu.Walk(-1,0);Require(GameMenu.Known(host.Maps,s.LastMap)==place,"Still the old map");menu.Submit();Require(s.LastMap=="Runway"&&menu.Page==MenuPage.Main&&menu.Rows[menu.Focus].Id=="Map","A map is chosen");
            Go(menu,"Time");menu.Adjust(1);Require(s.LastTime=="Evening","Time of day");
            Go(menu,"Weather");menu.Adjust(1);Require(s.LastWeather=="Rain","Rain");menu.Adjust(1);Require(s.LastWeather=="Changing","Changing");menu.Adjust(1);Require(s.LastWeather=="Clear","Clear again");
            menu.Cancel();Require(menu.Page==MenuPage.Main,"Back does nothing on the first page");
            Go(menu,"Settings");menu.Submit();Require(menu.Page==MenuPage.Driving&&menu.Rows[menu.Focus].Enabled,"Settings open");
            foreach(string id in new[]{"Gears","Abs","Tcs","Sensitivity","Flow","CameraSpeed","CameraShake","SpeedView","SlideView","InvertCamera"})Go(menu,id);
            Go(menu,"Flow");Require(s.Flow==TimeFlow.Still&&menu.Note!="","The clock stands still at first");menu.Adjust(-1);Require(s.Flow==TimeFlow.HalfHour,"Fastest clock");menu.Adjust(1);menu.Adjust(1);Require(s.Flow==TimeFlow.Real,"Real time");Go(menu,"InvertCamera");
            menu.Submit();Require(s.InvertCamera,"Camera the other way up");Go(menu,"CameraSpeed");for(int i=0;i<40;i++)menu.Adjust(-1);Require(s.CameraSpeed==GameSettings.MinCameraSpeed,"Slowest look");Go(menu,"CameraShake");for(int i=0;i<40;i++)menu.Adjust(-1);Require(s.CameraShake==0,"A still camera");for(int i=0;i<20;i++)menu.Adjust(1);Go(menu,"CameraSpeed");
            foreach(var tab in new[]{MenuPage.Seat,MenuPage.Picture,MenuPage.General,MenuPage.Pad,MenuPage.Keys,MenuPage.Driving}){menu.Turn(1);Require(menu.Page==tab&&menu.Rows[menu.Focus].Enabled&&menu.Rows[menu.Focus].Kind!=GameMenu.RowKind.Heading,"Tab "+tab);}
            Require(menu.Rows[menu.Focus].Id=="CameraSpeed","A tab keeps its place");
            menu.Show(MenuPage.General);foreach(string id in new[]{"Language","UiScale","Units","Volume","Chimes","RadioVolume","MenuSounds","GuideVoice","Captions"})Go(menu,id);
            Go(menu,"UiScale");for(int i=0;i<9;i++)menu.Adjust(1);Require(s.UiScale==1.5f,"Largest texts");Go(menu,"Hints");menu.Adjust(1);Require(s.Hints==HintStyle.Always&&menu.Note!="","Hints all the time");Go(menu,"CalmMotion");menu.Submit();Require(s.CalmMotion&&menu.Note!="","Less motion");menu.Submit();Go(menu,"Captions");Require(!s.Captions&&menu.Note!="","No subtitles at first");menu.Submit();Require(s.Captions,"Subtitles on");
            Go(menu,"Volume");for(int i=0;i<30;i++)menu.Adjust(-1);Require(s.Volume==0,"Silent");menu.Adjust(1);Require(Math.Abs(s.Volume-.05f)<1e-6,"One step up");
            menu.Drag(.5f);Require(s.Volume==.5f,"Slider by mouse");
            Go(menu,"Units");menu.Adjust(1);Require(s.Mph,"mph");menu.Show(MenuPage.Driving);
            Go(menu,"Sensitivity");for(int i=0;i<30;i++)menu.Adjust(1);Require(s.SteeringSensitivity==1.5f,"Most sensitive");
            for(int i=0;i<10;i++)menu.Adjust(-1);Require(s.SteeringSensitivity==1,"Back to exactly the default");
            Go(menu,"Gears");menu.Adjust(1);Require(s.Gears==GearMode.Lever,"Lever");menu.Adjust(1);Require(s.Manual&&menu.Note.Contains("1–6"),"Manual gears are explained");Go(menu,"Tcs");menu.Submit();Require(!s.Tcs&&s.Abs,"Traction control off");
            menu.Turn(1);Require(menu.Page==MenuPage.Seat,"Seat page");
            foreach(string id in new[]{"SeatView","ScreenInches","ScreenAway","FitView","SeatSlide","SeatHeight","SeatLean","EyeHeight","MirrorsOut","ResetSeat"}){Go(menu,id);Require(menu.Note!="","Explains "+id);}
            Go(menu,"ScreenAway");for(int i=0;i<4;i++)menu.Adjust(1);Require(s.ScreenAway==80&&menu.Note.Contains("24°"),"The angle that fits is named: "+menu.Note);Go(menu,"FitView");menu.Submit();Require(s.SeatView==24,"A real size view: "+s.SeatView);
            Go(menu,"SeatSlide");for(int i=0;i<30;i++)menu.Adjust(-1);Require(s.SeatSlide==-8,"Seat all the way back");menu.Drag(1);Require(s.SeatSlide==8&&menu.Rows[menu.Focus].Value.StartsWith("+8"),"And to the front");
            Go(menu,"ResetSeat");menu.Submit();Require(s.SeatSlide==0&&s.SeatView==60&&s.ScreenAway==80,"Seat reset, the screen stays");
            menu.Turn(1);Require(menu.Page==MenuPage.Picture,"Picture page");
            Go(menu,"Advise");Require(menu.Note.Contains("Medium"),"Names the advice");menu.Submit();Require(s.Graphics==GraphicsPreset.Medium,"Recommended");s.SetGraphics(GraphicsPreset.High);menu.Refresh();
            foreach(string id in new[]{"Graphics","Resolution","Fullscreen","Scale","AutoScale","AntiAliasing","Shadows","Textures","Grass","BounceLight","Surroundings","AmbientOcclusion","ContactShadows","Clouds","Bloom","Mist","MotionBlur","Mirrors","VSync","ShowFps"})Go(menu,id);
            Go(menu,"Graphics");menu.Adjust(1);Require(s.Graphics==GraphicsPreset.Ultra&&s.Picture.Surroundings==DetailLevel.High,"Better than high");menu.Adjust(1);Require(s.Graphics==GraphicsPreset.Cinematic&&s.Picture.RayTracing,"For pictures");menu.Adjust(1);Require(s.Graphics==GraphicsPreset.Lowest&&s.Picture.Grass==DetailLevel.Off&&s.Picture.Scale==.6f,"Presets go round and fill in the parts");
            Go(menu,"Scale");menu.Adjust(1);Require(s.Graphics==GraphicsPreset.Custom&&s.Picture.Scale==.65f&&s.Picture.Grass==DetailLevel.Off,"A changed part keeps the others: "+s.Picture.Scale);
            for(int i=0;i<20;i++)menu.Adjust(-1);Require(s.Picture.Scale==GraphicsOptions.MinScale,"Smallest scale");menu.Drag(1);Require(s.Picture.Scale==1,"Full scale by mouse");
            // Korean by its keys: put together, taken apart, and found by the first letters.
            foreach(string word in new[]{"주유소","편의점","카페","대형 마트","닭과 값","의사","왜 괜찮아","꽃과 과일"})Require(HangulKeys.Join(HangulKeys.Split(word))==word,"Typed: "+HangulKeys.Join(HangulKeys.Split(word)));
            Require(HangulKeys.Join("ㅈㅜㅇㅠ")=="주유"&&HangulKeys.Join("ㅈㅜㅇ")=="중"&&HangulKeys.Join("ㅇㅇㅏ")=="ㅇ아"&&HangulKeys.FromLatin('w')=='ㅈ'&&HangulKeys.FromLatin('T')=='ㅆ',"While it is typed");
            Require(HangulKeys.Found("주유소","ㅈㅇㅅ")&&HangulKeys.Found("대형 마트","마")&&HangulKeys.Found("편의점","ㅍㅕㄴㅇ")&&HangulKeys.Found("Petrol station","petr")&&!HangulKeys.Found("약국","ㅈㅇ"),"Found by a part");
            // Clouds and mist were on or off before there were kinds of them.
            var former=new GameSettings();foreach(bool on in new[]{true,false})Require(former.SetPicture("clouds",on)&&former.SetPicture("lightShafts",on)&&former.Picture.Clouds==(on?CloudStyle.Painted:CloudStyle.Off)&&former.Picture.Mist==(on?DetailLevel.Medium:DetailLevel.Off),"Older clouds and mist");
            Require(former.SetPicture("clouds","Solid")&&former.Picture.Clouds==CloudStyle.Solid&&!former.SetPicture("clouds","Pink"),"Clouds by name");
            Go(menu,"Distance");Require(menu.Note!=""&&s.Picture.Distance==.65f,"The preset sees less far");for(int i=0;i<20;i++)menu.Adjust(1);Require(s.Picture.Distance==GraphicsOptions.MaxDistance,"Farthest");for(int i=0;i<30;i++)menu.Adjust(-1);Require(s.Picture.Distance==GraphicsOptions.MinDistance,"Nearest");menu.Drag(1/3f);Require(s.Picture.Distance==1&&GameSettings.Decode(s.Encode(),out var seen)==GameSettings.Source.Current&&seen.Picture.Distance==1,"The usual by mouse, and kept");
            Go(menu,"Anisotropy");
            foreach(int samples in new[]{2,4,8,16,0})
            {
                menu.Adjust(1);
                Require(s.Picture.AnisotropySamples==samples&&GameSettings.Decode(s.Encode(),out var savedFilter)==GameSettings.Source.Current&&savedFilter.Picture.AnisotropySamples==samples,"Anisotropic filtering saved");
            }
            Go(menu,"Textures");for(int i=0;i<6;i++){menu.Adjust(i<3?1:-1);Require(s.Picture.Textures!=DetailLevel.Off,"There are always textures");}
            foreach(string id in new[]{"AutoScale","AntiAliasing","Shadows","Grass","BounceLight","Surroundings","AmbientOcclusion","ContactShadows","Clouds","Bloom","Mist","MotionBlur","Mirrors"})
            {string before=s.Encode();Go(menu,id);menu.Adjust(1);Require(s.Encode()!=before,id+" changes");}
            Require(!Row(menu,"Dlss").Enabled&&Row(menu,"Scale").Enabled,"No DLSS where the card has none");host.Dlss=true;menu.Refresh();Go(menu,"Dlss");menu.Adjust(1);
            Require(s.Dlss==DlssMode.Native&&!Row(menu,"Scale").Enabled&&!Row(menu,"AntiAliasing").Enabled&&GameSettings.Decode(s.Encode(),out var sharp)==GameSettings.Source.Current&&sharp.Dlss==DlssMode.Native,"DLSS decides the resolution, and is kept");
            menu.Adjust(-1);menu.Adjust(-1);Require(s.Dlss==DlssMode.Off&&Row(menu,"Scale").Enabled,"Without DLSS");host.Dlss=false;menu.Refresh();
            Require(DlssChoice.For(DlssMode.Auto,1080)==DlssMode.Quality&&DlssChoice.For(DlssMode.Auto,2160)==DlssMode.Performance&&DlssChoice.For(DlssMode.Off,2160)==DlssMode.Off,"DLSS by the size of the picture");
            Require(!Row(menu,"RayTracing").Enabled&&!s.Picture.RayTracing,"No ray tracing where the computer cannot");
            host.RayTracing=true;menu.Refresh();Go(menu,"RayTracing");menu.Adjust(1);Require(s.Picture.RayTracing&&s.Graphics==GraphicsPreset.Custom,"Ray tracing on");
            Require(GameSettings.Decode(s.Encode(),out var traced)==GameSettings.Source.Current&&traced.Picture.RayTracing,"Ray tracing is kept");
            foreach(var preset in new[]{GraphicsPreset.Lowest,GraphicsPreset.Low,GraphicsPreset.Medium,GraphicsPreset.High,GraphicsPreset.Ultra})Require(!GraphicsOptions.For(preset).RayTracing,"No preset traces rays");
            Require(GameSettings.Decode(s.Encode(),out var kept)==GameSettings.Source.Current&&kept.Encode()==s.Encode(),"A picture of one's own is kept");
            Require(!Row(menu,"FrameLimit").Enabled,"No limit beside V-Sync");Go(menu,"VSync");menu.Adjust(1);Go(menu,"FrameLimit");menu.Adjust(1);menu.Adjust(1);Require(s.FrameLimit==60,"Frame limit");
            Go(menu,"Graphics");menu.Adjust(-1);menu.Adjust(-1);menu.Adjust(-1);Require(s.Graphics==GraphicsPreset.High&&s.Picture.AmbientOcclusion&&s.FrameLimit==60,"Back to a preset");
            Go(menu,"Resolution");Require(s.Width==0,"Automatic size");menu.Adjust(-1);Require(s.Width==1920,"Sizes go round");menu.Adjust(1);menu.Adjust(1);Require(s.Width==1280,"Smallest after automatic");
            Require(!host.Calls.Contains("display"),"Display waits to be applied");
            Go(menu,"ApplyDisplay");menu.Submit();Require(host.Calls.Contains("display")&&menu.Rows[menu.Focus].Enabled,"Applied, focus on a usable row");
            menu.Show(MenuPage.Keys);Go(menu,"Key.Reverse");menu.Submit();
            Require(menu.Capture==GameMenu.CaptureKind.Key,"Waiting for a key");
            int focus=menu.Focus;menu.Move(1);menu.Adjust(1);menu.Turn(1);menu.Submit();menu.Point(0);Require(menu.Focus==focus,"Focus stays while waiting");
            menu.CaptureKey("F5");Require(menu.Rejected&&menu.Note!=""&&s.Key(DriveKey.Reverse)=="S","Refused key is explained");
            menu.Submit();menu.CaptureKey("X");Require(!menu.Rejected&&s.Key(DriveKey.Reverse)=="X"&&menu.Rows[menu.Focus].Value.StartsWith("X"),"New key shown");
            menu.Submit();menu.Cancel();Require(menu.Page==MenuPage.Keys&&menu.Capture==GameMenu.CaptureKind.None,"Cancel leaves the waiting only");
            menu.Turn(-1);Go(menu,"Rumble");menu.Adjust(-1);Require(Math.Abs(s.Rumble-.55f)<1e-6f,"Vibration");Go(menu,"Action.Camera");menu.Submit();menu.CaptureButton(1);
            Require(s.PadButton(PadAction.Camera)==1&&s.Profile("").UpButton==6,"Buttons change places across both lists");
            Go(menu,"Axis.1");menu.Submit();menu.CaptureAxis(PadAxisCapture.None);Require(menu.Capture==GameMenu.CaptureKind.Axis,"Still waiting");
            menu.CaptureAxis(new PadAxisCapture.Result(8,SpatialGamepadProfile.PedalMode.Positive));
            Require(s.Profile("").ThrottleAxis==8&&s.Profile("").BrakeAxis==9,"Axes change places");
            menu.Cancel();Require(menu.Page==MenuPage.Main&&menu.Rows[menu.Focus].Id=="Settings","Back at the main menu");
            Go(menu,"Start");menu.Submit();Require(!menu.Open&&host.Calls.Contains("start"),"Driving");

            menu.Show(MenuPage.Pause);Require(menu.Rows[menu.Focus].Id=="Resume","Pause begins at resume");
            Go(menu,"Settings");menu.Submit();menu.Cancel();Require(menu.Page==MenuPage.Pause,"Settings return to the pause menu");
            Go(menu,"TownMap");menu.Submit();Require(menu.Page==MenuPage.Town,"The map of the town");Go(menu,"Town.Workshop");menu.Submit();Require(host.Calls.Contains("guide Workshop"),"The way there");
            menu.Show(MenuPage.Town);host.Calls.Clear();menu.Cancel();Require(host.Calls.Contains("resume"),"Back to the drive");menu.Show(MenuPage.Pause);
            menu.Cancel();Require(!menu.Open&&host.Calls.Contains("resume"),"Back resumes");
            host.Resumable=false;host.Calls.Clear();menu.Show(MenuPage.Pause);
            Require(menu.Rows[menu.Focus].Id=="ResetCar","Outside the map, reset comes first");
            menu.Cancel();Require(menu.Open&&!host.Calls.Contains("resume"),"No resume outside the map");
            foreach(var row in menu.Rows)Require(row.Id!="Lab","No test lab for players");
            Go(menu,"ToMain");menu.Submit();Require(menu.Page==MenuPage.Main,"Main menu");
            // Leaving is asked about, from both menus, and no is the first answer.
            foreach(var from in new[]{MenuPage.Main,MenuPage.Pause})foreach(bool resumable in new[]{true,false})
            {
                host.Resumable=resumable;host.Calls.Clear();menu.Show(from);Go(menu,"Quit");menu.Submit();Require(menu.Page==MenuPage.Quit&&menu.Rows[menu.Focus].Id=="QuitNo"&&!host.Calls.Contains("quit"),"Asked first");
                Require(menu.Note==menu.Text(from==MenuPage.Pause?"QuitDrive":"QuitDesktop"),"What is lost");menu.Submit();Require(menu.Page==from&&menu.Rows[menu.Focus].Id=="Quit","No");
                menu.Submit();menu.Walk(1,0);menu.Cancel();Require(menu.Page==from&&host.Calls.Count==0,"Back is no as well");
                menu.Submit();menu.Walk(0,1);Require(menu.Rows[menu.Focus].Id=="QuitYes","Yes beside it");menu.Submit();Require(host.Calls.Contains("quit"),"Quit");
            }
            Require(GameSettings.Decode(s.Encode(),out _)==GameSettings.Source.Current,"What the menu made can be read back");
            Console.WriteLine("Menu navigation: every page by up, down, select and back");
        }
        // What is heard: one sound for one thing done, none when nothing happened, and clean sounds.
        public static void Sounds()
        {
            var host=new Host();var menu=new GameMenu(new GameSettings(),host);host.Menu=menu;var heard=new List<MenuCue>();menu.Heard=heard.Add;
            void Expect(string what,Action act,params MenuCue[] cues){heard.Clear();act();Require(string.Join(",",heard)==string.Join(",",cues),what+": "+string.Join(",",heard));}
            Expect("Coming up",()=>menu.Show(MenuPage.Main));Expect("A row",()=>menu.Move(1),MenuCue.Move);Expect("The row under the mouse again",()=>menu.Point(menu.Focus));
            Go(menu,"Time");Expect("Another value",()=>menu.Adjust(1),MenuCue.Change);Expect("By select",()=>menu.Submit(),MenuCue.Change);Expect("Nothing behind the first page",()=>menu.Cancel());
            Go(menu,"Map");Expect("A page of pictures",()=>menu.Submit(),MenuCue.Open);Expect("A picture",()=>menu.Walk(0,1),MenuCue.Move);Expect("Taken",()=>menu.Submit(),MenuCue.Select);
            menu.Submit();Expect("Left",()=>menu.Cancel(),MenuCue.Back);Go(menu,"Settings");Expect("Settings",()=>menu.Submit(),MenuCue.Open);Expect("Another tab",()=>menu.Turn(1),MenuCue.Tab);
            menu.Show(MenuPage.General);Go(menu,"Volume");menu.Drag(1);Expect("At its end",()=>menu.Adjust(1));Expect("Dragged",()=>menu.Drag(.5f),MenuCue.Change);Expect("Held",()=>menu.Drag(.5f));
            menu.Show(MenuPage.Keys);Go(menu,"Key.Reverse");Expect("Waits",()=>menu.Submit(),MenuCue.Open);Expect("Refused",()=>menu.CaptureKey("F5"),MenuCue.Refuse);menu.Submit();Expect("Taken",()=>menu.CaptureKey("X"),MenuCue.Select);
            Expect("Out of the settings",()=>menu.Cancel(),MenuCue.Back);Go(menu,"Start");Expect("Off",()=>menu.Submit(),MenuCue.Start);
            menu.Show(MenuPage.Pause);Go(menu,"Quit");Expect("Asked",()=>menu.Submit(),MenuCue.Open);Expect("No",()=>menu.Submit(),MenuCue.Back);menu.Show(MenuPage.Pause);Expect("Back to the drive",()=>menu.Submit(),MenuCue.Back);
            var all=new List<float[]>();
            foreach(MenuSound.Kind kind in Enum.GetValues(typeof(MenuSound.Kind)))
            {
                var pcm=MenuSound.Create(kind);double most=0,power=0,jump=0;for(int i=0;i<pcm.Length;i++){Require(!float.IsNaN(pcm[i]),"Number in "+kind);most=Math.Max(most,Math.Abs(pcm[i]));power+=pcm[i]*pcm[i];if(i>0)jump=Math.Max(jump,Math.Abs(pcm[i]-pcm[i-1]));}
                double seam=Math.Abs(pcm[0]-pcm[pcm.Length-1]);Require(most>.05&&most<.9,"Level of "+kind+": "+most);
                if(kind==MenuSound.Kind.Loading)Require(seam<=jump+1e-4,"The loop joins: "+seam+" of "+jump);else Require(Math.Abs(pcm[0])<.01&&Math.Abs(pcm[pcm.Length-1])<.01,"No click in "+kind);
                foreach(var other in all)Require(other.Length!=pcm.Length||!System.Linq.Enumerable.SequenceEqual(other,pcm),"A sound of its own: "+kind);all.Add(pcm);
                Console.WriteLine(FormattableString.Invariant($"Menu sound {kind}: {pcm.Length/(double)MenuSound.Rate:F2} s, peak {most:F2}, rms {Math.Sqrt(power/pcm.Length):F3}"));
            }
        }
        // The view turned by hand: round the car at its distance, never over the top or under the road, and back by itself.
        public static void Camera()
        {
            Turned();
        }
        // How far the car is from where the usual view has it, as a share of its distance.
        private static double Seen(RefinedDrivingHandling.CameraPose now,Vector3 car,RefinedDrivingHandling.CameraPose usual)
        {
            Vector3 At(RefinedDrivingHandling.CameraPose p)
            {
                var ahead=(p.Look-p.Position).normalized;var side=Vector3.Cross(Vector3.up,ahead).normalized;var up=Vector3.Cross(ahead,side);var d=car-p.Position;float deep=Vector3.Dot(d,ahead);
                return new Vector3(Vector3.Dot(d,side)/deep,Vector3.Dot(d,up)/deep,0);
            }
            return (At(now)-At(usual)).magnitude;
        }
        private static void Turned()
        {
            var center=new Vector3(3,1,-2);var heading=new Vector3(1,0,0);
            foreach(RefinedDrivingHandling.CameraMode mode in Enum.GetValues(typeof(RefinedDrivingHandling.CameraMode)))
            {
                var usual=RefinedDrivingHandling.CameraTarget(center,heading,0,mode);var pivot=center+Vector3.up*.6f;var o=new CameraOrbit();
                Require(o.Apply(usual,center).Position==usual.Position,"Untouched view");
                float arm=(usual.Position-pivot).magnitude;
                o.Turn(180,0);var front=o.Apply(usual,center);
                Require((front.Position-pivot).x>0&&Math.Abs((front.Position-pivot).magnitude-arm)<1e-3f&&Math.Abs(front.Position.y-usual.Position.y)<1e-3f&&Seen(front,pivot,usual)<1e-3f,"From the front "+mode);
                o.Center();o.Turn(90,0);Require(Math.Abs((o.Apply(usual,center).Position-pivot).x)<1e-3f,"From the side");
                // Wherever it is turned to, near or far: the car stays at the same place in the picture.
                double most=0;for(int turn=-180;turn<=180;turn+=5)foreach(int tilt in new[]{-3,0,12,35})foreach(int near in new[]{-3,0,3}){o=new CameraOrbit();o.Magnify(near);o.Turn(turn,tilt);most=Math.Max(most,Seen(o.Apply(usual,center),pivot,usual));}
                Require(most<2e-3,"The car keeps its place while the view turns "+mode+": "+most);o=new CameraOrbit();
                o.Center();o.Turn(0,500);Require(o.Apply(usual,center).Position.y>pivot.y+arm*.95f&&o.Apply(usual,center).Position.y<pivot.y+arm,"Almost above");
                o.Turn(0,-10);float down=o.Pitch;var before=o.Apply(usual,center).Position.y;Require(before<pivot.y+arm*.995f&&o.Pitch==down,"Comes down at once");
                o.Turn(0,-500);Require(o.Apply(usual,center).Position.y>=pivot.y,"Stays above the road");
                for(int i=0;i<99;i++)o.Magnify(1);Require(o.Zoom==CameraOrbit.MinZoom,"Nearest");for(int i=0;i<99;i++)o.Magnify(-1);Require(o.Zoom==CameraOrbit.MaxZoom,"Farthest");
            }
            var ease=new LookEase();float tenth=0,early=0;for(int i=0;i<60;i++){ease.Step(1,0,1/120f);if(i==1)early=ease.X;if(i==11)tenth=ease.X;Require(ease.X<=1,"The stick never overshoots");}
            Require(early<.25f&&tenth>.85f&&ease.X==1,"Softly up to speed: "+early+", "+tenth);for(int i=0;i<12;i++)ease.Step(0,0,1/120f);Require(ease.X<.15f&&ease.X>=0,"And softly to a stop: "+ease.X);for(int i=0;i<60;i++)ease.Step(0,0,1/120f);Require(ease.X==0,"At rest");
            var back=new CameraOrbit();back.Turn(120,10);back.Home();back.Step(1/60f,0);Require(back.Yaw>80&&back.Yaw<120,"No jump behind the car");for(int i=0;i<40;i++)back.Step(1/60f,0);Require(back.Idle,"Behind the car");
            var orbit=new CameraOrbit();orbit.Turn(200,20);Require(Math.Abs(orbit.Yaw+160)<1e-3f,"The short way round");
            for(int i=0;i<1200;i++)orbit.Step(1/60f,0);Require(!orbit.Idle,"Stays while the car stands");
            orbit.Turn(1,0);for(int i=0;i<90;i++)orbit.Step(1/60f,20);Require(Math.Abs(orbit.Yaw)>150,"Waits after a turn");
            for(int i=0;i<300;i++)orbit.Step(1/60f,20);Require(orbit.Idle,"Back behind a driving car: "+orbit.Yaw);
            orbit.Turn(float.NaN,1);Require(orbit.Idle,"Refuses nonsense");
            Console.WriteLine("Camera turned by hand: round the car, limits, zoom, return");
        }
        public static void Notices()
        {
            foreach(DrivingNotices.Notice notice in Enum.GetValues(typeof(DrivingNotices.Notice)))Require(MenuText.Has("Notice."+notice),"Text of "+notice);
            var list=new List<DrivingNotices.Notice>();const RefinedDrivingPowertrain.ShiftDecision none=RefinedDrivingPowertrain.ShiftDecision.None;
            DrivingNotices.Collect(null,true,1,none,list);Require(list.Count==0,"No car");
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true);
            for(int i=0;i<120;i++){s.Step(new RefinedSpatialDrivingSession.Input(.5f,0f,0f));DrivingNotices.Collect(s,false,.5f,none,list);Require(list.Count==0,"A sound car has no notices: "+string.Join(",",list));}
            DrivingNotices.Collect(s,true,0,none,list);Require(list.Count==0,"Parked");
            DrivingNotices.Collect(s,true,1,RefinedDrivingPowertrain.ShiftDecision.OverRev,list);
            Require(list.Count==2&&list[0]==DrivingNotices.Notice.ParkingBrake&&list[1]==DrivingNotices.Notice.OverRev,"Parking brake and wrong gear");
            // Into a wall at 90 km/h.
            s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:new[]{new StaticBoxContact(new Vector3(-5,-.5f,4),new Vector3(5,2,5))});
            var push=new Vector3(0,0,25);var model=s.Rig.Model;
            for(int i=0;i<model.NodeCount;i++)if(!model.Node(i).Fixed)s.Rig.Solver.ApplyImpulse(i,push*model.Node(i).Mass);
            for(int i=0;i<4;i++)s.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,push*RefinedSpatialSuspension.WheelMass);
            for(int i=0;i<120;i++)s.Step(new RefinedSpatialDrivingSession.Input(0f,0f,0f));
            DrivingNotices.Collect(s,true,1,RefinedDrivingPowertrain.ShiftDecision.OverRev,list);
            Require(list.Count>0&&list.Count<=DrivingNotices.Most,"Damage is reported: "+list.Count);
            Require(list[0]<DrivingNotices.Notice.ParkingBrake,"Damage comes first: "+list[0]);
            for(int i=1;i<list.Count;i++)Require(list[i]>list[i-1],"Most serious first");
            Console.WriteLine("Driving notices after a wall at 90 km/h: "+string.Join(", ",list));
        }
        public static void Text()
        {
            foreach(var entry in MenuText.All)
                Require(entry.Value.Length==2&&!string.IsNullOrWhiteSpace(entry.Value[0])&&!string.IsNullOrWhiteSpace(entry.Value[1]),"Both languages: "+entry.Key);
            foreach(bool korean in new[]{true,false})
            {
                var host=new Host{SystemKorean=korean};var menu=new GameMenu(new GameSettings(),host);host.Menu=menu;
                Require(menu.Korean==korean,"Language of the system");
                foreach(MenuPage page in Enum.GetValues(typeof(MenuPage)))
                {
                    if(page==MenuPage.Closed)continue;
                    menu.Show(page);
                    foreach(var row in menu.Rows)
                    {
                        Require(!string.IsNullOrWhiteSpace(row.Label)&&(row.Kind==GameMenu.RowKind.Button||row.Kind==GameMenu.RowKind.Heading||row.Value!=""),"Text of "+row.Id);
                        bool hangul=false;foreach(char c in row.Label)hangul|=c>='가'&&c<='힣';
                        Require(hangul==korean,"Language of "+row.Id+": "+row.Label);
                        while(menu.Rows[menu.Focus].Id!=row.Id&&row.Enabled)menu.Move(1);
                        Require(!row.Enabled||menu.Note!=""||page==MenuPage.Pause,"Explanation of "+row.Id);
                    }
                    Require(menu.Text(page.ToString())!=page.ToString()||!korean,"Title of "+page);
                }
            }
            // Every car and every map of the menu can be looked at (tools/MenuPictures).
            var pictured=new List<string>();foreach(string car in CarCatalog.Names)pictured.Add("Car."+car);foreach(string map in new[]{"Seoul","CrashArea","Runway","Meadow","Circuit"})pictured.Add("Map."+map);
            foreach(string id in pictured)Require(System.IO.File.Exists("Assets/VectorLab/Game/Menu/Resources/MenuPictures/"+id+".bytes"),"Picture of "+id);
            foreach(string map in new Host().Maps)Require(MenuText.Has("Map."+map)&&MenuText.About(map,true)!="","Map text "+map);
            foreach(string car in new Host().Cars)foreach(bool korean in new[]{true,false})Require(MenuText.Has("Car."+car)&&MenuText.About(car,korean)!="","Car text "+car);
            Require(MenuText.Get("Map.Moon",true)=="Moon"&&MenuText.About("Moon",true)=="","A map without text shows its name");
            Console.WriteLine("Menu text: Korean and English for every row");
        }
    }
}
