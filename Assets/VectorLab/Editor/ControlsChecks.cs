using System;
using UnityEngine;
using VectorLab.Game;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab
{
    // Working the car as a real one: lever, ignition, signals, wipers and horn.
    public static class ControlsChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Controls: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static RefinedSpatialDrivingSession Car()
        {
            var s=new RefinedSpatialDrivingSession(road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),experimentalAbs:true,experimentalTcs:true,car:CarSpec.Gourami);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;return s;
        }
        public static void Lever()
        {
            var s=Car();var p=s.Powertrain;string all="";
            void Drive(double seconds,float gas=0,float second=0,float brake=0){for(int i=0;i<seconds*120;i++)s.Step(new RefinedSpatialDrivingSession.Input(gas,second,brake));}
            Drive(1);
            Require(p.Select(RefinedDrivingPowertrain.GearLever.Park,0)==RefinedDrivingPowertrain.ShiftDecision.Accepted,"Into P");
            float at=s.Center.z;Drive(2,1);Require(Math.Abs(s.Center.z-at)<.05f&&p.Gear==0&&p.EngineRpm>3000,F($"P holds and the engine revs freely: {s.Center.z-at:F3} m, {p.EngineRpm:F0} rpm"));
            p.Select(RefinedDrivingPowertrain.GearLever.Neutral,0);Drive(2,1);Require(Math.Abs(s.ForwardSpeed)<.1f,"N does not drive");
            p.Select(RefinedDrivingPowertrain.GearLever.Drive,s.ForwardSpeed);Drive(6);float creep=s.ForwardSpeed;
            Require(creep>.7f&&creep<2.2f,F($"D crawls without a pedal: {creep:F2} m/s"));
            Drive(2,0,1);Require(Math.Abs(s.ForwardSpeed)<.15f&&p.Gear==1,"The second pedal only brakes");
            Drive(8,1);float fast=s.ForwardSpeed;int gear=p.Gear;Require(fast>15&&gear>=2,F($"D shifts up by itself: {fast:F1} m/s in {gear}"));
            Require(p.Select(RefinedDrivingPowertrain.GearLever.Reverse,s.ForwardSpeed)==RefinedDrivingPowertrain.ShiftDecision.DirectionInterlock&&
                p.Select(RefinedDrivingPowertrain.GearLever.Park,s.ForwardSpeed)==RefinedDrivingPowertrain.ShiftDecision.DirectionInterlock&&p.Lever==RefinedDrivingPowertrain.GearLever.Drive,"No R or P on the move");
            Drive(.5,.2f);gear=p.Gear;Require(p.Paddle(1)==RefinedDrivingPowertrain.ShiftDecision.Accepted&&p.Gear==gear+1&&p.Holding,"One gear up by hand");
            Drive(2,1);Require(p.Gear==gear+1,"The chosen gear stays");
            Require(p.Paddle(-1)==RefinedDrivingPowertrain.ShiftDecision.Accepted&&p.Gear==gear,"One gear down");Drive(.4,.2f);
            RefinedDrivingPowertrain.ShiftDecision last=default;for(int i=0;i<6&&p.Gear>1;i++){last=p.Paddle(-1);if(last==RefinedDrivingPowertrain.ShiftDecision.OverRev)break;Drive(.3,.2f);}
            Require(last==RefinedDrivingPowertrain.ShiftDecision.OverRev,"A gear that would wreck the engine is refused: "+last+" at "+p.Gear);
            p.Select(RefinedDrivingPowertrain.GearLever.Drive,s.ForwardSpeed);Require(!p.Holding,"D takes over again");
            p.Select(RefinedDrivingPowertrain.GearLever.Neutral,s.ForwardSpeed);Drive(1);float roll=s.ForwardSpeed;Require(roll>10&&p.Gear==0,"N lets the car roll");
            p.Select(RefinedDrivingPowertrain.GearLever.Drive,s.ForwardSpeed);Drive(.1);Require(p.Gear>1,"Back into a fitting gear: "+p.Gear);
            // Ignition on the move: it rolls on, brakes work, and it starts again.
            p.EngineOn=false;Drive(1.5,1);Require(s.ForwardSpeed<roll&&p.EngineRpm<20&&p.WheelTorque==0,"A dead engine pulls nothing");
            Drive(6,0,0,1);Require(Math.Abs(s.ForwardSpeed)<.15f,"Brakes without the engine");p.EngineOn=true;
            p.Select(RefinedDrivingPowertrain.GearLever.Reverse,s.ForwardSpeed);Drive(4,.6f);Require(s.ForwardSpeed<-1.5f&&p.Gear==-1,F($"R drives back: {s.ForwardSpeed:F2} m/s"));
            all+=F($"crawl {creep:F2} m/s, 8 s of D {fast:F1} m/s, back {s.ForwardSpeed:F1} m/s");
            // Without the lever nothing has changed.
            var old=Car();var twin=Car();for(int i=0;i<600;i++){var input=new RefinedSpatialDrivingSession.Input(i<300?1f:0f,i<300?0f:1f,0f,i%200<100?.2f:0);old.Step(input);twin.Step(input);}
            Require(old.Center==twin.Center&&!old.Powertrain.PedalsOnly&&old.ForwardSpeed<3,"The simple automatic brakes with the second pedal");
            var list=new System.Collections.Generic.List<DrivingNotices.Notice>();
            p.Select(RefinedDrivingPowertrain.GearLever.Neutral,0);DrivingNotices.Collect(s,false,1,RefinedDrivingPowertrain.ShiftDecision.None,list);Require(list.Contains(DrivingNotices.Notice.LeverFree),"Told about N");
            p.EngineOn=false;DrivingNotices.Collect(s,false,1,RefinedDrivingPowertrain.ShiftDecision.None,list);Require(list.Contains(DrivingNotices.Notice.EngineOff)&&!list.Contains(DrivingNotices.Notice.LeverFree),"Told about the engine");
            Debug.Log("VECTOR LAB GEAR LEVER PASS | "+all);
        }
        public static void Switches()
        {
            var c=new CarControls();const double dt=1/60.0;
            void Run(double seconds,double steering=0,bool rain=false,Action each=null){for(int i=0;i<seconds/dt;i++){c.Step(dt,steering,rain);each?.Invoke();}}
            c.Indicate(CarControls.Signal.Left);int lit=0,all=0;bool wrong=false;Run(6.8,0,false,()=>{all++;if(c.LeftLit)lit++;wrong|=c.RightLit;});
            Require(!wrong&&Math.Abs(lit/(double)all-.5)<.04&&c.Clicks>=18&&c.Clicks<=21,"Left blinks ten times: "+lit+"/"+all+", clicks "+c.Clicks);
            Run(1,-12);Require(c.Turning==CarControls.Signal.Left,"On in the turn");Run(.1,-1);Require(c.Turning==CarControls.Signal.Off,"Off after the turn");
            Run(.1);Require(!c.LeftLit&&c.Clicks%2==0,"Relay rests");
            c.Indicate(CarControls.Signal.Right);Run(1,-12);Run(.1);Require(c.Turning==CarControls.Signal.Right,"The other way does not cancel");c.Indicate(CarControls.Signal.Right);Require(c.Turning==CarControls.Signal.Off,"The same side switches off");
            c.ToggleHazards();bool both=false;Run(1,0,false,()=>both|=c.LeftLit&&c.RightLit);Require(both,"Both blink");c.ToggleHazards();Run(.1);
            // Rain, then the wipers.
            Run(9,0,true);Require(c.Wet==1&&c.Fan[20]==1,"Rain covers the glass");
            c.Wiping=CarControls.Wipers.Slow;float far=0;int strokes=c.Strokes;Run(CarControls.SlowSeconds*4,0,true,()=>far=Math.Max(far,c.Sweep));
            float Worst(double seconds){float most=0;Run(seconds,0,true,()=>{foreach(float w in c.Fan)most=Math.Max(most,w);});return most;}
            float worst=Worst(CarControls.SlowSeconds*2);
            Require(far>.99f&&c.Strokes-strokes>=12&&worst<.32f&&c.Wet==1,F($"Wiped glass stays clear: worst {worst:F2}"));
            c.Wiping=CarControls.Wipers.Fast;Run(CarControls.FastSeconds*4,0,true);float quick=Worst(CarControls.FastSeconds*2);Require(quick<worst,"Fast clears more");
            Run(.3);c.Wiping=CarControls.Wipers.Off;Run(2);Require(!c.Moving&&c.Sweep==0,"Blades lie down");strokes=c.Strokes;Run(5);Require(c.Strokes==strokes,"And stay there");
            c.Wiping=CarControls.Wipers.Interval;Run(14);int slow=c.Strokes-strokes;Require(slow>=5&&slow<=8,"Now and then: "+slow);
            c.SwitchOff();Require(!c.EngineOn,"Off");c.Crank();Require(c.Cranking&&!c.EngineOn,"Turning over");Run(1);Require(c.EngineOn&&!c.Cranking,"Running");
            c.Flash=true;Require(c.Shining==CarControls.Beam.High&&c.Lamps==CarControls.Beam.Off,"Flash");c.Reset();Require(c.Shining==CarControls.Beam.Off&&c.Wiping==CarControls.Wipers.Off,"Reset");
            Debug.Log(F($"VECTOR LAB CAR SWITCHES PASS | wiped glass at worst {worst:F2} slow, {quick:F2} fast"));
        }
        // The blades of the real car lie on its windscreen all the way.
        public static void Blades()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes(CarModelChecks.File));var glass=new WindscreenMap(car);
            Require(glass.Found,"Windscreen");float worst=0,gap=9;int wiped=0,total=0;
            for(int k=0;k<=20;k++)foreach(var b in CarControls.Blades)for(int i=0;i<=10;i++)
            {
                float share=CarControls.Rubber+(1-CarControls.Rubber)*i/10f;b.At(k/20f,share,out float u,out float v);
                worst=Math.Max(worst,glass.Outside(u,v));
            }
            for(int k=0;k<=20;k++)
            {
                CarControls.Blades[0].At(k/20f,1,out float u,out float v);
                for(int i=0;i<=20;i++){CarControls.Blades[1].At(k/20f,i/20f,out float a,out float b);gap=Math.Min(gap,(float)Math.Sqrt((a-u)*(a-u)+(b-v)*(b-v)));}
            }
            for(float u=-.7f;u<.7f;u+=.02f)for(float v=-.27f;v<.44f;v+=.02f)
            {
                if(glass.Outside(u,v)>0)continue;total++;
                foreach(var b in CarControls.Blades)
                {
                    double x=b.Along-u,y=v-b.Up,r=Math.Sqrt(x*x+y*y),s=(Math.Atan2(y,x)-b.Rest)/b.Turn;
                    if(r<b.Length&&r>b.Length*CarControls.Rubber&&s>0&&s<1){wiped++;break;}
                }
            }
            string all=F($"farthest off the glass {worst*100:F1} cm, blades {gap*100:F1} cm apart, {100*wiped/total} % wiped");
            Require(worst<.03f&&gap>.015f&&wiped>total*.6,all);
            var part=CarModel.Sides(car.Body);int left=0,right=0;
            foreach(var g in part.Groups)if(g.Role==CarModel.Role.Indicator)foreach(int i in g.Indices){float x=part.Vertices[i].x;if(g.Name.EndsWith(" L")){Require(x<0,"Left lamp");left++;}else{Require(x>0,"Right lamp");right++;}}
            Require(left>300&&right>300,"Lamps on both sides: "+left+" and "+right);
            var rest=CarModel.TakeSteering(CarModel.Only(part,255),out var hands);int Count(CarModel.Part p){int n=0;foreach(var g in p.Groups)n+=g.Indices.Length/3;return n;}
            Require(hands!=null&&Count(hands)==448+380+300+300&&Count(rest)+Count(hands)==Count(CarModel.Only(part,255)),"The steering wheel comes apart: "+(hands==null?0:Count(hands)));
            foreach(var v in hands.Vertices)Require((v-CarModel.SteeringMiddle).magnitude<.22f,"Nothing else turns with it");
            Debug.Log("VECTOR LAB WIPERS ON THE CAR PASS | "+all);
        }
        // The camera behind the glass shows what a ray thrown back by the mirror meets.
        public static void Mirrors()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes(CarModelChecks.File));var eye=new Vector3(-.36f,1.11f,-.20f);int found=0;double worst=0;
            for(int panel=0;panel<car.Panels.Length;panel++)
            {
                var part=CarModel.Only(car.Body,panel);if(part==null)continue;
                foreach(bool left in new[]{true,false})
                {
                    var face=CarFace.Mirror(part,left);if(face==null)continue;
                    found++;Require(face.HalfWidth>.06f&&face.HalfWidth<.12f&&face.HalfHeight>.04f&&face.HalfHeight<.08f&&face.Normal.z<-.9f&&face.Centre.x<0==left,F($"Mirror {face.HalfWidth:F3} x {face.HalfHeight:F3} at {face.Centre.x:F2}"));
                    var way=new Vector3(left?-.07f:.07f,-.035f,-1);var normal=MirrorView.Facing(face.Centre,eye,way);
                    Require(Vector3.Dot(normal,face.Normal)>.95f,F($"Glass turns {Math.Acos(Vector3.Dot(normal,face.Normal))*57.3:F1} degrees at most in its housing"));
                    foreach(float wide in new[]{1f,1.9f})
                    {
                        Require(MirrorView.Through(eye,face.Centre,normal,face.HalfWidth,face.HalfHeight,wide,out var view),"The driver sees the glass");
                        Require(view.See(face.Centre+way.normalized*30,out float u,out float v)&&Math.Abs(u-.5f)<.02f&&Math.Abs(v-.5f)<.02f,F($"Its middle shows the road behind: {u:F2} {v:F2}"));
                        if(wide>1)continue;
                        for(int i=0;i<5;i++)for(int k=0;k<5;k++)
                        {
                            float a=(i-2)*.45f,b=(k-2)*.45f;var on=face.Centre+view.Right*(a*face.HalfWidth)+view.Up*(b*face.HalfHeight);
                            var ray=(on-eye).normalized;ray-=normal*(2*Vector3.Dot(ray,normal));
                            foreach(float far in new[]{.5f,8f,90f}){Require(view.See(on+ray*far,out u,out v),"In front of the glass");worst=Math.Max(worst,Math.Max(Math.Abs(u-(.5f+.5f*a)),Math.Abs(v-(.5f+.5f*b))));}
                        }
                    }
                }
            }
            Require(found==2&&worst<1e-3,F($"Two mirrors, {found} found; off by {worst:F5}"));
            var body=CarModel.Only(car.Body,255);CarFace driver=CarFace.Display(body,true),middle=CarFace.Display(body,false);
            Require(driver!=null&&middle!=null&&driver.HalfWidth>.14f&&driver.HalfWidth<.17f&&driver.HalfHeight>.03f&&middle.HalfHeight>.06f&&middle.HalfHeight<.08f,"Screens of the dashboard");
            driver.Mark(driver.Centre+new Vector3(.1f,0,0),out float right,out _);driver.Mark(driver.Centre+new Vector3(0,.02f,0),out _,out float high);Require(right>.75f&&high>.6f,"The picture stands upright, left at the left");
            Debug.Log(F($"VECTOR LAB CAR MIRRORS PASS | off by {worst:F5}, screens {driver.HalfWidth*200:F0} x {driver.HalfHeight*200:F0} and {middle.HalfWidth*200:F0} x {middle.HalfHeight*200:F0} cm"));
        }
        public static void Horn()
        {
            double Loud(double horn){var synth=new DrivingSynth(48000);var data=new float[9600];double sum=0;
                for(int i=0;i<10;i++){synth.Set(new DrivingSynth.State{Active=true,Rpm=850,Horn=horn});synth.Fill(data,2);if(i<5)continue;foreach(float x in data){Require(!float.IsNaN(x)&&Math.Abs(x)<1,"Sound in range");sum+=x*x;}}
                return Math.Sqrt(sum/48000);}
            double quiet=Loud(0),loud=Loud(1);Require(loud>.12&&loud>quiet*3&&loud<.5,F($"Horn {quiet:F3} to {loud:F3}"));
            var life=new CityLife(0,110);int heard=0;double before=0,after=0;
            for(int i=0;i<200/CityLife.Dt&&heard==0;i++)
            {
                life.Step();
                foreach(var p in life.People)if(p.Doing==CityLife.Doing.Cross&&p.Path.Count>0&&(p.Path[0].P-p.Position).Length>4)
                {
                    var f=p.Velocity.Normalized.Left;life.Player.Position=p.Position-f*16;life.Player.Heading=f.Angle;life.Player.Speed=0;
                    before=p.Velocity.Length;heard=life.Honk();for(int k=0;k<20;k++)life.Step();after=p.Velocity.Length;break;
                }
            }
            Require(heard>0&&after>before*1.15,F($"People hurry off the road: {heard}, {before:F2} to {after:F2} m/s"));
            Debug.Log(F($"VECTOR LAB HORN PASS | {quiet:F3} to {loud:F3}, walkers {before:F2} to {after:F2} m/s"));
        }
        // Keys of an older file stay; new tasks get free ones.
        public static void Settings()
        {
            var old="{\"version\":1,\"manualGears\":true,\"keys\":{\"Forward\":\"E\",\"Reverse\":\"S\",\"Left\":\"A\",\"Right\":\"D\",\"Brake\":\"Space\",\"ParkingBrake\":\"Q\",\"Reset\":\"R\",\"Camera\":\"X\",\"Lights\":\"L\",\"TimeOfDay\":\"Y\",\"Map\":\"T\",\"Drift\":\"J\",\"Starter\":\"I\",\"Hud\":\"H\",\"Mute\":\"M\",\"Pause\":\"P\"},"+
                "\"gamepadButtons\":{\"Pause\":7,\"Reset\":6,\"Camera\":9,\"ParkingBrake\":0,\"Lights\":8}}";
            Require(GameSettings.Decode(old,out var s)==GameSettings.Source.Current,"Older file is sound");
            var seen=new System.Collections.Generic.HashSet<string>();for(int i=0;i<GameSettings.KeyCount;i++)Require(seen.Add(s.Key((DriveKey)i))&&!GameSettings.Reserved(s.Key((DriveKey)i)),"Key twice or reserved: "+(DriveKey)i);
            Require(s.Manual&&s.Key(DriveKey.Forward)=="E"&&s.Key(DriveKey.ParkingBrake)=="Q"&&s.Key(DriveKey.Camera)=="X"&&s.Key(DriveKey.LeverBack)=="Z","The player's keys stay");
            var buttons=new System.Collections.Generic.HashSet<int>();for(int i=0;i<GameSettings.PadActionCount;i++)Require(buttons.Add(s.PadButton((PadAction)i)),"Button twice");Require(s.PadButton(PadAction.Camera)==9,"The player's button stays");
            // A file from before one could get out: untouched buttons are the present ones, F may already be taken.
            var fresh=new GameSettings();string older=fresh.Encode().Replace("    \"Foot\": \"F\",\n","").Replace(",\n    \"Foot\": 6","").Replace("\"Reset\": 10","\"Reset\": 6").Replace("\"Hud\": \"H\"","\"Hud\": \"F\"");
            Require(!older.Contains("Foot")&&GameSettings.Decode(older,out var walker)==GameSettings.Source.Current&&walker.Key(DriveKey.Hud)=="F"&&walker.Key(DriveKey.Foot)!="F"&&walker.Key(DriveKey.Foot)!=""&&walker.PadButton(PadAction.Foot)==6&&walker.PadButton(PadAction.Reset)==10,"Getting out with an older file");
            Require(GameSettings.Decode(older.Replace("\"Camera\": 2","\"Camera\": 9").Replace("\"Horn\": 9","\"Horn\": 2"),out walker)==GameSettings.Source.Current&&walker.PadButton(PadAction.Reset)==6&&walker.PadButton(PadAction.Camera)==9&&walker.PadButton(PadAction.Horn)==2&&walker.PadButton(PadAction.Foot)>9,"Buttons of one's own stay");
            s.Gears=GearMode.Lever;Require(GameSettings.Decode(s.Encode(),out var again)==GameSettings.Source.Current&&again.Gears==GearMode.Lever&&again.Key(DriveKey.GearUp)==s.Key(DriveKey.GearUp),"Written and read");
            foreach(DriveKey key in Enum.GetValues(typeof(DriveKey)))Require(MenuText.Has("Key."+key),"Text of "+key);
            foreach(GearMode mode in Enum.GetValues(typeof(GearMode)))Require(MenuText.Has("Gears."+mode),"Text of "+mode);
            foreach(PadAction action in Enum.GetValues(typeof(PadAction)))Require(MenuText.Has("Key."+action),"Text of "+action);
            Debug.Log("VECTOR LAB CONTROL SETTINGS PASS | older keys kept, new ones free");
        }
    }
}
