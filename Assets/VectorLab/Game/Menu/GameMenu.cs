using System;
using System.Collections.Generic;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    public enum MenuPage { Closed, Main, Pause, Town, Cars, Maps, Quit, Driving, Seat, Picture, General, Keys, Pad }
    // What just happened in the menu, for the ear.
    public enum MenuCue { Move, Change, Select, Open, Back, Tab, Refuse, Start }
    // What the menu asks the game to do.
    public interface IMenuHost
    {
        IReadOnlyList<string> Cars { get; }
        IReadOnlyList<string> Maps { get; }
        IReadOnlyList<string> Times { get; }
        IReadOnlyList<string> Weathers { get; }
        // Offered sizes, smallest first.
        IReadOnlyList<(int Width,int Height)> Resolutions { get; }
        string StoredPadProfile { get; }
        // The pad in use has the ten buttons of an ordinary one, and no more.
        bool PlainPad { get; }
        // Graphics that suit this computer.
        GraphicsPreset Advised { get; }
        // Whether this computer can trace reflections.
        bool RayTracing { get; }
        // Whether the graphics card has DLSS.
        bool Dlss { get; }
        bool SystemKorean { get; }
        // Width over height of the display, and how much of its height the game's picture takes.
        float ScreenAspect { get; }
        float ScreenShare { get; }
        bool CanResume { get; }
        // The town has a map; its kinds of places and how far the nearest of each is.
        bool HasTown { get; }
        IReadOnlyList<(string Id,string Name,string Value)> TownGoals { get; }
        void GuideTo(string id);
        void StartDriving();
        void Resume();
        void ResetCar();
        // Back to the drive with the test panel.
        void ToMainMenu();
        void Quit();
        // Everything except the display takes effect at once.
        void SettingsChanged();
        void ApplyDisplay();
    }
    // Pages, rows and focus, without drawing. Keyboard, mouse and gamepad all
    // end in the same few calls: Move, Adjust, Submit, Cancel and Point.
    public sealed class GameMenu
    {
        // Page: a choice with pictures, made on a page of its own.
        public enum RowKind { Button, Page, Choice, Toggle, Slider, Binding, Heading }
        public enum CaptureKind { None, Key, Button, Axis }
        public readonly struct Row
        {
            public readonly string Id,Label,Value;
            public readonly RowKind Kind;
            public readonly bool Enabled;
            public readonly float Fraction;
            public Row(string id,string label,RowKind kind,string value,bool enabled,float fraction)
            {Id=id;Label=label;Kind=kind;Value=value;Enabled=enabled;Fraction=fraction;}
        }
        private readonly IMenuHost host;
        public readonly GameSettings Settings;
        private readonly List<Row> rows=new List<Row>();
        // Settings are pages side by side.
        public static readonly MenuPage[] Tabs={MenuPage.Driving,MenuPage.Seat,MenuPage.Picture,MenuPage.General,MenuPage.Pad,MenuPage.Keys};
        public bool InSettings=>Page>=MenuPage.Driving;
        // Cars and maps stand side by side as pictures; the one in focus is shown large and nothing is chosen yet.
        public bool Picking=>Page==MenuPage.Cars||Page==MenuPage.Maps;
        public int Columns=>Page==MenuPage.Cars?4:Page==MenuPage.Maps?2:1;
        public Action<MenuCue> Heard;
        private void Say(MenuCue cue)=>Heard?.Invoke(cue);
        private readonly Dictionary<MenuPage,string> remembered=new Dictionary<MenuPage,string>();
        private MenuPage settingsFrom=MenuPage.Main,quitFrom=MenuPage.Main;
        private bool displayPending;
        public MenuPage Page { get; private set; }
        public int Focus { get; private set; }
        public IReadOnlyList<Row> Rows=>rows;
        public CaptureKind Capture { get; private set; }
        public bool Rejected { get; private set; }
        public bool Open=>Page!=MenuPage.Closed;
        public bool Korean=>Settings.Language==MenuLanguage.Korean||Settings.Language==MenuLanguage.Auto&&host.SystemKorean;
        public GameMenu(GameSettings settings,IMenuHost host){Settings=settings;this.host=host;}
        public string Text(string id)=>MenuText.Get(id,Korean);

        public void Show(MenuPage page)
        {
            if(Open&&Focus<rows.Count)remembered[Page]=rows[Focus].Id;
            // Coming back from the settings, or to one of their pages, keeps the place.
            if(InSettings&&page>=MenuPage.Driving&&page!=Page)Say(MenuCue.Tab);
            if(page==MenuPage.Quit)quitFrom=Page==MenuPage.Pause?MenuPage.Pause:MenuPage.Main;
            bool returning=InSettings||Picking||Page==MenuPage.Quit,entering=page>=MenuPage.Driving&&!InSettings;
            if(entering){settingsFrom=Page==MenuPage.Pause?MenuPage.Pause:MenuPage.Main;displayPending=false;}
            Page=page;Capture=CaptureKind.None;Rejected=false;Focus=0;
            Refresh();
            if(page==MenuPage.Main)Focus=rows.FindIndex(x=>x.Id=="Start");
            if(Picking)Focus=Math.Max(0,rows.FindIndex(x=>x.Fraction>0));
            else if(returning&&remembered.TryGetValue(page,out string id))
                for(int i=0;i<rows.Count;i++)if(rows[i].Id==id&&rows[i].Enabled)Focus=i;
            if(rows.Count>0&&!rows[Focus].Enabled)Shift(1);
        }
        public void Close(){Page=MenuPage.Closed;Capture=CaptureKind.None;rows.Clear();Focus=0;}

        // The settings page to the left or right.
        public void Turn(int direction)
        {
            if(!InSettings||Capture!=CaptureKind.None||direction==0)return;
            Show(Tabs[(Array.IndexOf(Tabs,Page)+Math.Sign(direction)+Tabs.Length)%Tabs.Length]);
        }
        public void Move(int direction)
        {
            if(Capture!=CaptureKind.None||rows.Count==0||direction==0)return;
            Rejected=false;int was=Focus;Shift(Math.Sign(direction));if(Focus!=was)Say(MenuCue.Move);
        }
        private void Shift(int direction)
        {
            for(int i=0,at=Focus;i<rows.Count;i++)
            {
                at=(at+direction+rows.Count)%rows.Count;
                if(rows[at].Enabled){Focus=at;return;}
            }
        }
        // Among the pictures: to the side one by one, up and down in the same column. The last line may be short.
        public void Walk(int across,int down)
        {
            // Yes and no stand side by side; every direction leads from one to the other.
            if(Page==MenuPage.Quit){Move(across!=0?across:down);return;}
            if(!Picking||rows.Count==0)return;
            if(across!=0)Move(across);
            if(down==0)return;
            int columns=Columns,lines=(rows.Count+columns-1)/columns,line=(Focus/columns+Math.Sign(down)+lines)%lines;
            Point(Math.Min(rows.Count-1,line*columns+Focus%columns));
        }
        public void Point(int row)
        {
            if(Capture!=CaptureKind.None||row<0||row>=rows.Count||!rows[row].Enabled||row==Focus)return;
            Rejected=false;Focus=row;Say(MenuCue.Move);
        }
        // 0..1 along the bar of a slider under the mouse.
        public void Drag(float fraction)
        {
            if(Capture!=CaptureKind.None||Focus>=rows.Count||rows[Focus].Kind!=RowKind.Slider)return;
            string was=rows[Focus].Value;Slide(rows[Focus].Id,Math.Max(0,Math.Min(1,fraction)));if(rows[Focus].Value!=was)Say(MenuCue.Change);
        }
        // Rows of the driver's seat that share one way of sliding.
        private ref float SeatValue(string id,out GameSettings.Span span)
        {
            switch(id)
            {
                case "SeatView":span=GameSettings.ViewSpan;return ref Settings.SeatView;
                case "ScreenInches":span=GameSettings.InchSpan;return ref Settings.ScreenInches;
                case "ScreenAway":span=GameSettings.AwaySpan;return ref Settings.ScreenAway;
                case "SeatSlide":span=GameSettings.SlideSpan;return ref Settings.SeatSlide;
                case "SeatHeight":span=GameSettings.HeightSpan;return ref Settings.SeatHeight;
                case "SeatLean":span=GameSettings.LeanSpan;return ref Settings.SeatLean;
                case "EyeHeight":span=GameSettings.TallerSpan;return ref Settings.EyeHeight;
                default:span=GameSettings.MirrorSpan;return ref Settings.MirrorsOut;
            }
        }
        // The angle at which things on this screen have their real size.
        public float RealView=>Math.Max(GameSettings.ViewSpan.Least,Math.Min(GameSettings.ViewSpan.Most,(float)Math.Round(DriverSeat.ViewAngle(Settings.ScreenInches,host.ScreenAspect,host.ScreenShare,Settings.ScreenAway))));
        private void Slide(string id,float fraction)
        {
            if(Page==MenuPage.Seat)
            {
                ref float value=ref SeatValue(id,out var span);
                value=Math.Max(span.Least,Math.Min(span.Most,span.Least+(float)Math.Round(fraction*(span.Most-span.Least)/span.Step)*span.Step));Changed();return;
            }
            if(id=="Volume")Settings.Volume=(float)Math.Round(fraction*20)/20;
            else if(id=="Chimes")Settings.Chimes=(float)Math.Round(fraction*20)/20;
            else if(id=="MenuSounds")Settings.MenuSounds=(float)Math.Round(fraction*20)/20;
            else if(id=="RadioVolume")Settings.RadioVolume=(float)Math.Round(fraction*20)/20;
            else if(id=="CameraSpeed")Settings.CameraSpeed=(float)Math.Round((GameSettings.MinCameraSpeed+fraction*(GameSettings.MaxCameraSpeed-GameSettings.MinCameraSpeed))*20)/20;
            else if(id=="SpeedView")Settings.SpeedView=(float)Math.Round(fraction*20)/20;
            else if(id=="CameraShake")Settings.CameraShake=(float)Math.Round(fraction*GameSettings.MaxCameraShake*20)/20;
            else if(id=="Rumble")Settings.Rumble=(float)Math.Round(fraction*20)/20;
            else if(id=="Distance")Settings.OwnPicture().Distance=(float)Math.Round((GraphicsOptions.MinDistance+fraction*DistanceSpan)*20)/20;
            else if(id=="Scale")Settings.OwnPicture().Scale=(float)Math.Round((GraphicsOptions.MinScale+fraction*(1-GraphicsOptions.MinScale))*20)/20;
            else Settings.SteeringSensitivity=(float)Math.Round((GameSettings.MinSensitivity+fraction*(GameSettings.MaxSensitivity-GameSettings.MinSensitivity))*20)/20;
            Changed();
        }
        public void Adjust(int direction)
        {
            if(Capture!=CaptureKind.None||Focus>=rows.Count||direction==0)return;
            if(!rows[Focus].Enabled)return;
            // To the right goes into a page; there is nothing to the left of it.
            if(rows[Focus].Kind==RowKind.Page){if(direction>0)Submit();return;}
            string was=rows[Focus].Value;Turned(rows[Focus],Math.Sign(direction));if(Focus<rows.Count&&rows[Focus].Value!=was)Say(MenuCue.Change);
        }
        private void Turned(Row row,int direction)
        {
            if(row.Kind==RowKind.Slider&&Page==MenuPage.Seat){float now=SeatValue(row.Id,out var span);Slide(row.Id,Math.Max(0,Math.Min(1,(now+direction*span.Step-span.Least)/(span.Most-span.Least))));return;}
            if(row.Kind==RowKind.Slider){Slide(row.Id,Math.Max(0,Math.Min(1,row.Fraction+direction*(row.Id=="Scale"?.1f:row.Id=="Distance"?.1f/DistanceSpan:.05f))));return;}
            if(row.Kind!=RowKind.Choice&&row.Kind!=RowKind.Toggle)return;
            switch(row.Id)
            {
                case "Time":Settings.LastTime=Step(host.Times,Settings.LastTime,direction);break;
                case "Weather":Settings.LastWeather=Step(host.Weathers,Settings.LastWeather,direction);break;
                case "Flow":{int flows=Enum.GetValues(typeof(TimeFlow)).Length;Settings.Flow=(TimeFlow)(((int)Settings.Flow+direction+flows)%flows);break;}
                case "Language":Settings.Language=(MenuLanguage)(((int)Settings.Language+direction+3)%3);break;
                case "Graphics":
                    // Custom comes about by changing a part; from there on to a preset again.
                    int preset=(int)Settings.Graphics;const int presets=(int)GraphicsPreset.Custom;
                    Settings.SetGraphics((GraphicsPreset)(preset==presets?(direction>0?0:presets-1):(preset+direction+presets)%presets));break;
                case "AutoScale":{var p=Settings.OwnPicture();p.AutoScale=!p.AutoScale;break;}
                case "AntiAliasing":{var p=Settings.OwnPicture();p.AntiAliasing=(AntiAliasing)(((int)p.AntiAliasing+direction+4)%4);break;}
                case "Shadows":{var p=Settings.OwnPicture();p.Shadows=(DetailLevel)(((int)p.Shadows+direction+4)%4);break;}
                case "Anisotropy":{var p=Settings.OwnPicture();p.Anisotropy=(AnisotropyLevel)(((int)p.Anisotropy+direction+5)%5);break;}
                case "Textures":{var p=Settings.OwnPicture();p.Textures=(DetailLevel)(1+((int)p.Textures-1+direction+3)%3);break;}
                case "Grass":{var p=Settings.OwnPicture();p.Grass=(DetailLevel)(((int)p.Grass+direction+4)%4);break;}
                case "BounceLight":{var p=Settings.OwnPicture();p.BounceLight=(DetailLevel)(((int)p.BounceLight+direction+4)%4);break;}
                case "Surroundings":{var p=Settings.OwnPicture();p.Surroundings=(DetailLevel)(((int)p.Surroundings+direction+4)%4);break;}
                case "AmbientOcclusion":{var p=Settings.OwnPicture();p.AmbientOcclusion=!p.AmbientOcclusion;break;}
                case "ContactShadows":{var p=Settings.OwnPicture();p.ContactShadows=!p.ContactShadows;break;}
                case "Clouds":{var p=Settings.OwnPicture();p.Clouds=(CloudStyle)(((int)p.Clouds+direction+3)%3);break;}
                case "Mirrors":{var p=Settings.OwnPicture();p.Mirrors=!p.Mirrors;break;}
                case "Bloom":{var p=Settings.OwnPicture();p.Bloom=!p.Bloom;break;}
                case "MotionBlur":{var p=Settings.OwnPicture();p.MotionBlur=!p.MotionBlur;break;}
                case "Mist":{var p=Settings.OwnPicture();p.Mist=(DetailLevel)(((int)p.Mist+direction+4)%4);break;}
                case "RayTracing":{if(host.RayTracing){var p=Settings.OwnPicture();p.RayTracing=!p.RayTracing;}break;}
                case "Dlss":if(host.Dlss)Settings.Dlss=(DlssMode)(((int)Settings.Dlss+direction+7)%7);break;
                case "VSync":Settings.VSync=!Settings.VSync;break;
                case "ShowFps":Settings.ShowFps=!Settings.ShowFps;break;
                case "FrameLimit":
                    int limits=GameSettings.FrameLimits.Length;
                    Settings.FrameLimit=GameSettings.FrameLimits[(Math.Max(0,Array.IndexOf(GameSettings.FrameLimits,Settings.FrameLimit))+direction+limits)%limits];break;
                case "Gears":Settings.Gears=(GearMode)(((int)Settings.Gears+direction+3)%3);break;
                case "Abs":Settings.Abs=!Settings.Abs;break;
                case "Tcs":Settings.Tcs=!Settings.Tcs;break;
                case "InvertCamera":Settings.InvertCamera=!Settings.InvertCamera;break;
                case "SlideView":Settings.SlideView=!Settings.SlideView;break;
                case "Instruments":Settings.Instruments=Settings.Instruments==InstrumentStyle.Compact?InstrumentStyle.Cluster:InstrumentStyle.Compact;break;
                case "Hints":Settings.Hints=(HintStyle)(((int)Settings.Hints+direction+3)%3);break;
                case "CalmMotion":Settings.CalmMotion=!Settings.CalmMotion;break;
                case "UiScale":
                    int most=GameSettings.UiScales.Length-1;
                    Settings.UiScale=GameSettings.UiScales[Math.Max(0,Math.Min(most,Array.IndexOf(GameSettings.UiScales,Settings.UiScale)+direction))];break;
                case "Units":Settings.Mph=!Settings.Mph;break;
                case "GuideVoice":Settings.GuideVoice=!Settings.GuideVoice;break;
                case "Captions":Settings.Captions=!Settings.Captions;break;
                case "Fullscreen":Settings.Fullscreen=!Settings.Fullscreen;displayPending=true;break;
                case "Resolution":
                    var sizes=host.Resolutions;int at=-1;
                    for(int i=0;i<sizes.Count;i++)if(sizes[i].Width==Settings.Width&&sizes[i].Height==Settings.Height)at=i;
                    // Automatic comes before the smallest size.
                    at=(at+1+direction+sizes.Count+1)%(sizes.Count+1)-1;
                    Settings.Width=at<0?0:sizes[at].Width;Settings.Height=at<0?0:sizes[at].Height;displayPending=true;break;
            }
            Changed();
        }
        public static string Known(IReadOnlyList<string> names,string name)
        {
            for(int i=0;i<names.Count;i++)if(names[i]==name)return name;
            // Files from the time when the pad was a map of its own.
            if(name=="Pad")for(int i=0;i<names.Count;i++)if(names[i]=="CrashArea")return names[i];
            return names.Count==0?"":names[0];
        }
        private static string Step(IReadOnlyList<string> names,string name,int direction)
        {
            name=Known(names,name);
            for(int i=0;i<names.Count;i++)if(names[i]==name)return names[(i+direction+names.Count)%names.Count];
            return name;
        }
        public void Submit()
        {
            if(Capture!=CaptureKind.None||Focus>=rows.Count||!rows[Focus].Enabled)return;
            Rejected=false;
            var row=rows[Focus];
            if(Picking)
            {
                // Chosen: back to where the choice was asked for.
                bool car=Page==MenuPage.Cars;if(car)Settings.LastCar=Tail(row.Id);else Settings.LastMap=Tail(row.Id);
                Say(MenuCue.Select);Show(MenuPage.Main);host.SettingsChanged();return;
            }
            if(Page==MenuPage.Town){Say(row.Id=="Resume"?MenuCue.Back:MenuCue.Select);if(row.Id=="Resume")host.Resume();else host.GuideTo(Tail(row.Id));return;}
            if(row.Kind==RowKind.Choice||row.Kind==RowKind.Toggle){Adjust(1);return;}
            if(row.Kind==RowKind.Slider||row.Kind==RowKind.Heading)return;
            if(row.Kind==RowKind.Binding)
            {
                Say(MenuCue.Open);
                Capture=Page==MenuPage.Keys?CaptureKind.Key:row.Id.StartsWith("Axis.",StringComparison.Ordinal)?CaptureKind.Axis:CaptureKind.Button;
                Refresh();return;
            }
            if(row.Id=="QuitNo"){Cancel();return;}
            Say(row.Id=="Start"?MenuCue.Start:row.Id=="Resume"?MenuCue.Back:row.Kind==RowKind.Page||row.Id=="Settings"||row.Id=="TownMap"||row.Id=="Quit"?MenuCue.Open:MenuCue.Select);
            switch(row.Id)
            {
                case "Car":Show(MenuPage.Cars);break;
                case "Map":Show(MenuPage.Maps);break;
                case "Start":host.StartDriving();break;
                case "Resume":host.Resume();break;
                case "ResetCar":host.ResetCar();break;
                case "ToMain":host.ToMainMenu();break;
                // Asked first; no is the answer in focus.
                case "Quit":Show(MenuPage.Quit);break;
                case "QuitYes":host.Quit();break;
                case "TownMap":Show(MenuPage.Town);break;
                case "Settings":Show(MenuPage.Driving);break;
                case "Advise":Settings.SetGraphics(host.Advised);Changed();break;
                case "ApplyDisplay":displayPending=false;host.ApplyDisplay();Focus--;Refresh();break;
                case "FitView":Settings.SeatView=RealView;Changed();break;
                case "ResetSeat":Settings.SeatSlide=Settings.SeatHeight=Settings.SeatLean=Settings.EyeHeight=Settings.MirrorsOut=0;Settings.SeatView=GameSettings.ViewSpan.Usual;Changed();break;
                case "ResetKeys":Settings.ResetKeys();Changed();break;
                case "ResetPad":Settings.ResetPad();Changed();break;
            }
        }
        public void Cancel()
        {
            if(Capture!=CaptureKind.None){Say(MenuCue.Back);StopCapture(false);return;}
            bool drives=(Page==MenuPage.Pause||Page==MenuPage.Town)&&host.CanResume;
            if(InSettings||Picking||Page==MenuPage.Quit||drives)Say(MenuCue.Back);
            if(InSettings)Show(settingsFrom);
            else if(Picking)Show(MenuPage.Main);
            else if(Page==MenuPage.Quit)Show(quitFrom);
            else if(drives)host.Resume();
        }
        private void StopCapture(bool rejected){Capture=CaptureKind.None;Rejected=rejected;Refresh();}
        public void CaptureKey(string key)
        {
            if(Capture!=CaptureKind.Key)return;
            Finish(Settings.SetKey((DriveKey)Enum.Parse(typeof(DriveKey),Tail(rows[Focus].Id)),key));
        }
        public void CaptureButton(int button)
        {
            if(Capture!=CaptureKind.Button)return;
            string id=rows[Focus].Id;var profile=Settings.Profile(host.StoredPadProfile);
            Finish(id.StartsWith("Profile.",StringComparison.Ordinal)?
                Settings.SetProfileButton((GameSettings.ProfileButton)Enum.Parse(typeof(GameSettings.ProfileButton),Tail(id)),button,profile):
                Settings.SetPadAction((PadAction)Enum.Parse(typeof(PadAction),Tail(id)),button,profile));
        }
        public void CaptureAxis(PadAxisCapture.Result axis)
        {
            if(Capture!=CaptureKind.Axis||!axis.Found)return;
            Finish(Settings.SetProfileAxis(int.Parse(Tail(rows[Focus].Id)),axis,Settings.Profile(host.StoredPadProfile)));
        }
        private void Finish(bool accepted){Say(accepted?MenuCue.Select:MenuCue.Refuse);StopCapture(!accepted);if(accepted)host.SettingsChanged();}
        private static string Tail(string id)=>id.Substring(id.IndexOf('.')+1);
        private void Changed(){Refresh();host.SettingsChanged();}
        // What the focused row does, or what went wrong.
        public string Note
        {
            get
            {
                if(Rejected)return Text("Rejected");
                if(Focus>=rows.Count)return "";
                string id=rows[Focus].Id;
                // Also names who made the car.
                if(id=="Car"||Page==MenuPage.Cars){string car=Page==MenuPage.Cars?Tail(id):Known(host.Cars,Settings.LastCar);return MenuText.Specs(CarSpec.For(car),Korean)+"\n"+MenuText.About(car,Korean);}
                if(Page==MenuPage.Town)return Text("TownHint");
                if(Page==MenuPage.Quit)return Text(quitFrom==MenuPage.Pause?"QuitDrive":"QuitDesktop");
                if(Page==MenuPage.Maps)return MenuText.About(Tail(id),Korean);
                if(Page==MenuPage.Main)return MenuText.About(Known(host.Maps,Settings.LastMap),Korean);
                if(id=="Resolution"||id=="Fullscreen"||id=="ApplyDisplay")return Text("ApplyHint");
                if(id=="Gears"||id=="Abs"||id=="Tcs")return Text(id+"Hint")+(settingsFrom==MenuPage.Pause?"\n\n"+Text("ResetHint"):"");
                if(id=="FitView"||id=="ScreenInches"||id=="ScreenAway")return Text(id+"Hint")+"\n\n"+string.Format(Text("RealView"),(int)RealView);
                if(id=="Advise")return Text("AdviseHint")+" "+Text("Graphics."+host.Advised);
                if(Page==MenuPage.Keys&&id.StartsWith("Key.",StringComparison.Ordinal))return Text("BindHint");
                if(Page==MenuPage.Pad&&Settings.Profile(host.StoredPadProfile).ExplicitDevices)return Text("ExplicitPad");
                if(Page==MenuPage.Pad&&id!="ResetPad"&&id!="Rumble")return Text("BindHint");
                return MenuText.Has(id+"Hint")?Text(id+"Hint"):"";
            }
        }
        public void Refresh()
        {
            rows.Clear();
            void Add(string id,string label,RowKind kind=RowKind.Button,string value="",bool enabled=true,float fraction=0)=>
                rows.Add(new Row(id,label,kind,value,enabled,fraction));
            string Bound(string value,string ask)=>Capture!=CaptureKind.None&&rows.Count==Focus?Text(ask):value;
            void Toggle(string id,bool on)=>Add(id,Text(id),RowKind.Toggle,Text(on?"On":"Off"),fraction:on?1:0);
            void Heading(string id)=>Add(id,Text(id),RowKind.Heading,enabled:false);
            switch(Page)
            {
                case MenuPage.Main:
                    Add("Car",Text("Car"),RowKind.Page,Text("Car."+Known(host.Cars,Settings.LastCar)));
                    Add("Map",Text("Map"),RowKind.Page,Text("Map."+Known(host.Maps,Settings.LastMap)));
                    Add("Time",Text("Time"),RowKind.Choice,Text("Time."+Known(host.Times,Settings.LastTime)));
                    Add("Weather",Text("Weather"),RowKind.Choice,Text("Weather."+Known(host.Weathers,Settings.LastWeather)));
                    Add("Start",Text("Start"));Add("Settings",Text("Settings"));Add("Quit",Text("Quit"));break;
                case MenuPage.Cars:
                case MenuPage.Maps:
                    bool cars=Page==MenuPage.Cars;var offered=cars?host.Cars:host.Maps;string chosen=Known(offered,cars?Settings.LastCar:Settings.LastMap),head=cars?"Car.":"Map.";
                    foreach(string name in offered)Add(head+name,Text(head+name),value:name==chosen?Text("Chosen"):"",fraction:name==chosen?1:0);break;
                case MenuPage.Pause:
                    Add("Resume",Text("Resume"),enabled:host.CanResume);Add("ResetCar",Text("ResetCar"));if(host.HasTown)Add("TownMap",Text("TownMap"));
                    Add("Settings",Text("Settings"));Add("ToMain",Text("ToMain"));Add("Quit",Text("Quit"));break;
                case MenuPage.Quit:
                    Add("QuitNo",Text("Cancel"));Add("QuitYes",Text("Quit"));break;
                case MenuPage.Town:
                    foreach(var goal in host.TownGoals)Add("Town."+goal.Id,goal.Name??Text("Town."+goal.Id),value:goal.Value);Add("Resume",Text("TownClose"));break;
                case MenuPage.General:
                    Heading("Head.Screen");
                    Add("Language",Text("Language"),RowKind.Choice,Text(Settings.Language==MenuLanguage.Auto?"Automatic":Settings.Language.ToString()));
                    Add("Instruments",Text("Instruments"),RowKind.Choice,Text("Instruments."+Settings.Instruments));
                    Add("Hints",Text("Hints"),RowKind.Choice,Text("Hints."+Settings.Hints));
                    Add("UiScale",Text("UiScale"),RowKind.Choice,Percent(Settings.UiScale));
                    Add("Units",Text("Units"),RowKind.Choice,Settings.Mph?"mph":"km/h");
                    Toggle("CalmMotion",Settings.CalmMotion);
                    Heading("Head.Sound");
                    Add("Volume",Text("Volume"),RowKind.Slider,Percent(Settings.Volume),fraction:Settings.Volume);Add("Chimes",Text("Chimes"),RowKind.Slider,Settings.Chimes==0?Text("Off"):Percent(Settings.Chimes),fraction:Settings.Chimes);
                    Add("RadioVolume",Text("RadioVolume"),RowKind.Slider,Settings.RadioVolume==0?Text("Off"):Percent(Settings.RadioVolume),fraction:Settings.RadioVolume);Add("MenuSounds",Text("MenuSounds"),RowKind.Slider,Settings.MenuSounds==0?Text("Off"):Percent(Settings.MenuSounds),fraction:Settings.MenuSounds);Toggle("GuideVoice",Settings.GuideVoice);Toggle("Captions",Settings.Captions);break;
                case MenuPage.Driving:
                    Heading("Head.Car");
                    Add("Gears",Text("Gears"),RowKind.Choice,Text("Gears."+Settings.Gears));
                    Toggle("Abs",Settings.Abs);Toggle("Tcs",Settings.Tcs);
                    Heading("Head.Steering");
                    Add("Sensitivity",Text("Sensitivity"),RowKind.Slider,Percent(Settings.SteeringSensitivity),
                        fraction:(Settings.SteeringSensitivity-GameSettings.MinSensitivity)/(GameSettings.MaxSensitivity-GameSettings.MinSensitivity));
                    Heading("Head.Clock");
                    Add("Flow",Text("Flow"),RowKind.Choice,Text("Flow."+Settings.Flow));
                    Heading("Head.Camera");
                    Add("CameraSpeed",Text("CameraSpeed"),RowKind.Slider,Percent(Settings.CameraSpeed),
                        fraction:(Settings.CameraSpeed-GameSettings.MinCameraSpeed)/(GameSettings.MaxCameraSpeed-GameSettings.MinCameraSpeed));
                    Add("CameraShake",Text("CameraShake"),RowKind.Slider,Settings.CameraShake==0?Text("Off"):Percent(Settings.CameraShake),fraction:Settings.CameraShake/GameSettings.MaxCameraShake);
                    Add("SpeedView",Text("SpeedView"),RowKind.Slider,Settings.SpeedView==0?Text("Off"):Percent(Settings.SpeedView),fraction:Settings.SpeedView);
                    Toggle("SlideView",Settings.SlideView);Toggle("InvertCamera",Settings.InvertCamera);break;
                case MenuPage.Seat:
                    void Part(string id,string unit,bool signed=false)
                    {
                        float now=SeatValue(id,out var span);
                        Add(id,Text(id),RowKind.Slider,(signed&&now>0?"+":"")+((int)Math.Round(now)).ToString(System.Globalization.CultureInfo.InvariantCulture)+unit,fraction:(now-span.Least)/(span.Most-span.Least));
                    }
                    Heading("Head.View");
                    Part("SeatView","°");Part("ScreenInches","″");Part("ScreenAway"," cm");Add("FitView",Text("FitView"));
                    Heading("Head.Seat");
                    Part("SeatSlide"," cm",true);Part("SeatHeight"," cm",true);Part("SeatLean","°",true);Part("EyeHeight"," cm",true);
                    Heading("Head.Mirrors");
                    Part("MirrorsOut","°",true);Add("ResetSeat",Text("ResetSeat"));break;
                case MenuPage.Picture:
                    var own=Settings.Picture;string Level(DetailLevel level)=>level==DetailLevel.Off?Text("Off"):Text("Level."+level);
                    Add("Advise",Text("Advise"));
                    Add("Graphics",Text("Graphics"),RowKind.Choice,Text("Graphics."+Settings.Graphics));
                    Heading("Head.Display");
                    Add("Resolution",Text("Resolution"),RowKind.Choice,Settings.Width==0?Text("Automatic"):Settings.Width+" × "+Settings.Height);
                    Toggle("Fullscreen",Settings.Fullscreen);
                    Add("ApplyDisplay",Text("ApplyDisplay"),enabled:displayPending);
                    Heading("Head.Details");
                    bool dlss=host.Dlss&&Settings.Dlss!=DlssMode.Off;
                    if(host.Dlss)Add("Dlss",Text("Dlss"),RowKind.Choice,Settings.Dlss==DlssMode.Off?Text("Off"):Text("Dlss."+Settings.Dlss));
                    else Add("Dlss",Text("Dlss"),RowKind.Choice,Text("Unsupported"),enabled:false);
                    Add("Scale",Text("Scale"),RowKind.Slider,dlss?Text("ByDlss"):Percent(own.Scale),!dlss,(own.Scale-GraphicsOptions.MinScale)/(1-GraphicsOptions.MinScale));
                    if(dlss)Add("AutoScale",Text("AutoScale"),RowKind.Choice,Text("ByDlss"),enabled:false);else Toggle("AutoScale",own.AutoScale);
                    Add("AntiAliasing",Text("AntiAliasing"),RowKind.Choice,dlss?Text("ByDlss"):own.AntiAliasing==AntiAliasing.Off?Text("Off"):Text("AntiAliasing."+own.AntiAliasing),!dlss);
                    Add("Distance",Text("Distance"),RowKind.Slider,Percent(own.Distance),fraction:(own.Distance-GraphicsOptions.MinDistance)/DistanceSpan);
                    Add("Shadows",Text("Shadows"),RowKind.Choice,Level(own.Shadows));
                    Add("Textures",Text("Textures"),RowKind.Choice,Level(own.Textures));
                    Add("Anisotropy",Text("Anisotropy"),RowKind.Choice,own.AnisotropySamples==0?Text("Off"):own.AnisotropySamples+"x");
                    Add("Grass",Text("Grass"),RowKind.Choice,Level(own.Grass));
                    Add("BounceLight",Text("BounceLight"),RowKind.Choice,Level(own.BounceLight));
                    Add("Surroundings",Text("Surroundings"),RowKind.Choice,Level(own.Surroundings));
                    Add("Mist",Text("Mist"),RowKind.Choice,Level(own.Mist));
                    Add("Clouds",Text("Clouds"),RowKind.Choice,Text("Clouds."+own.Clouds));
                    Toggle("AmbientOcclusion",own.AmbientOcclusion);
                    Toggle("ContactShadows",own.ContactShadows);
                    Toggle("Bloom",own.Bloom);Toggle("MotionBlur",own.MotionBlur);Toggle("Mirrors",own.Mirrors);
                    if(host.RayTracing)Toggle("RayTracing",own.RayTracing);
                    else Add("RayTracing",Text("RayTracing"),RowKind.Choice,Text("Unsupported"),enabled:false);
                    Heading("Head.Frames");Toggle("VSync",Settings.VSync);
                    Add("FrameLimit",Text("FrameLimit"),RowKind.Choice,Settings.FrameLimit==0?Text("Unlimited"):Settings.FrameLimit+" FPS",!Settings.VSync);
                    Toggle("ShowFps",Settings.ShowFps);break;
                case MenuPage.Keys:
                    for(int i=0;i<GameSettings.KeyCount;i++)
                    {
                        var key=(DriveKey)i;string second=Settings.SecondKey(key);
                        Add("Key."+key,Text("Key."+key),RowKind.Binding,Bound(MenuText.KeyLabel(Settings.Key(key),Korean)+
                            (second==null?"":"  /  "+MenuText.KeyLabel(second,Korean)),"PressKey"));
                    }
                    Add("ResetKeys",Text("ResetKeys"));break;
                case MenuPage.Pad:
                    var profile=Settings.Profile(host.StoredPadProfile);bool single=!profile.ExplicitDevices;
                    string Button(int button)=>host.PlainPad&&button>9?Text("PadNone"):MenuText.PadButton(button,Korean);
                    Heading("Head.Feel");
                    Add("Rumble",Text("Rumble"),RowKind.Slider,Settings.Rumble==0?Text("Off"):Percent(Settings.Rumble),fraction:Settings.Rumble);
                    Heading("Head.Axes");
                    for(int i=0;i<4;i++)
                        Add("Axis."+i,Text("Axis."+i),RowKind.Binding,Bound(MenuText.PadAxis(GameSettings.AxisOf(profile,i),Korean),i==0?"SteerRight":"MoveAxis"),single);
                    Heading("Head.Buttons");
                    foreach(var action in PadOrder)
                    {
                        Add("Action."+action,Text("Key."+action),RowKind.Binding,Bound(Button(Settings.PadButton(action)),"PressButton"));
                    }
                    for(int i=0;i<4;i++)
                    {
                        var button=(GameSettings.ProfileButton)i;
                        Add("Profile."+button,Text("Profile."+button),RowKind.Binding,Bound(Button(GameSettings.Button(profile,button)),"PressButton"),single);
                    }
                    Add("ResetPad",Text("ResetPad"));break;
            }
            if(Focus>=rows.Count)Focus=Math.Max(0,rows.Count-1);
        }
        // As the hand meets them.
        private static readonly PadAction[] PadOrder={PadAction.CarMenu,PadAction.LifeMenu,PadAction.ParkingBrake,PadAction.Foot,PadAction.Camera,PadAction.Horn,PadAction.LookAhead,PadAction.Pause,PadAction.Lights,PadAction.Reset};
        private const float DistanceSpan=GraphicsOptions.MaxDistance-GraphicsOptions.MinDistance;
        private static string Percent(float value)=>((int)Math.Round(value*100)).ToString(System.Globalization.CultureInfo.InvariantCulture)+"%";
    }
}
