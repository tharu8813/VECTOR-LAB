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
        // The view leans and trembles with the car, little in an ordinary drive and hard in a crash, and comes to rest.
        public static void Shake()
        {
            var log=new string[2];string trembles="";
            System.Threading.Tasks.Parallel.For(0,2,part=>
            {
                var s=part==0?Car():new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,obstacleField:new SpatialObstacleField(new[]{new StaticBoxContact(new Vector3(-6,-1,70),new Vector3(6,3,74))}),car:CarSpec.Gourami);
                s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;var shake=new CameraShake();
                // Mean lean, spread round it and farthest over some seconds.
                (Vector3 Mean,float Spread,float Most) Drive(double seconds,float gas,float brake=0,float steer=0,Func<bool> until=null)
                {
                    var sum=Vector3.zero;float square=0,most=0;int n=0;
                    for(int i=0;i<seconds*120&&(until==null||!until());i++)
                    {
                        s.Step(new RefinedSpatialDrivingSession.Input(gas,0,brake,steer));var b=s.Rig.Solver;shake.Step((b.Velocity(14)+b.Velocity(15))*.5f,s.Heading,1/120f);
                        var p=shake.At(1,1).Shift;sum+=p;square+=p.sqrMagnitude;most=Math.Max(most,p.magnitude);n++;
                    }
                    n=Math.Max(1,n);var mean=sum*(1f/n);return(mean,(float)Math.Sqrt(Math.Max(0,square/n-mean.sqrMagnitude)),most);
                }
                if(part==0)
                {
                    Drive(2,0);var rest=Drive(1,0);Require(rest.Most<.0008f,F($"Still when standing: {rest.Most*1000:F2} mm"));
                    var start=Drive(1.5,1);Require(start.Mean.z<-.004f,F($"Pressed into the seat: {start.Mean.z*1000:F1} mm"));Drive(9,1);
                    Drive(3,.25f);float speed=s.ForwardSpeed;var cruise=Drive(2,.25f);Require(cruise.Spread>.0001f&&cruise.Most<.012f,F($"A fine tremble at {speed:F0} m/s: {cruise.Spread*1000:F2} mm, {cruise.Most*1000:F1} at most"));
                    var bend=Drive(1.5,.2f,0,.25f);Require(Math.Abs(bend.Mean.x)>.003f&&bend.Most<CameraShake.Reach+.03f&&bend.Mean.x<0,F($"Leaning out of a bend to the right: {bend.Mean.x*1000:F1} mm"));
                    // Degrees the view behind the car trembles, without its slow lean.
                    float Tremble(float gas){var turns=new System.Collections.Generic.List<Vector3>();var mean=Vector3.zero;for(int i=0;i<240;i++){Drive(1/120.0,gas);var turn=shake.Behind(1,1).Turn;turns.Add(turn);mean+=turn*(1/240f);}float all=0;foreach(var turn in turns)all+=(turn-mean).sqrMagnitude;return(float)Math.Sqrt(all/240);}
                    Drive(2,.25f);float quickSpeed=s.ForwardSpeed,quick=Tremble(.25f);Drive(100,0,.35f,0,()=>s.ForwardSpeed<12);Drive(1.5,.1f);float slowSpeed=s.ForwardSpeed,slowly=Tremble(.1f);
                    Require(slowly>.02f&&quick>slowly*1.3f&&quick<.35f,F($"The road shakes the view: {slowly:F3} degrees at {slowSpeed:F0} m/s, {quick:F3} at {quickSpeed:F0}"));trembles=F($" | behind {slowly:F3} deg at {slowSpeed:F0} m/s, {quick:F3} at {quickSpeed:F0}");Drive(6,1);
                    Drive(2,0);var stop=Drive(1,0,1);Require(shake.Behind(1,1).Shift.magnitude>shake.At(1,1).Shift.magnitude*3,"Seen from behind too");Require(stop.Mean.z>.010f&&stop.Most<.06f,F($"Forward under the brakes: {stop.Mean.z*1000:F1} mm"));
                    Drive(8,0,1);var after=Drive(1,0,1);Require(after.Most<.001f&&shake.Behind(1,1).Shift.magnitude<.004f&&shake.Behind(1,0).Turn.magnitude==0&&shake.At(1,0).Shift.magnitude==0&&shake.Jolt<.01f,F($"Still again: {after.Most*1000:F2} mm"));
                    log[0]=F($"start {start.Mean.z*1000:F0} mm, bend {bend.Mean.x*1000:F0}, brakes {stop.Mean.z*1000:F0}, tremble {cruise.Spread*1000:F2} mm at {speed:F0} m/s");
                }
                else
                {
                    Drive(12,1,0,0,()=>s.Center.z>66);float speed=s.ForwardSpeed;float jolt=0,far=0,deep=0,back=0;int lowest=0,up=0;for(int i=0;i<240;i++){far=Math.Max(far,Drive(1/120.0,0).Most);jolt=Math.Max(jolt,shake.Jolt);if(shake.Nod>deep){deep=shake.Nod;lowest=i;}if(up==0&&i>lowest&&deep>5&&shake.Nod<deep*.2f)up=i;back=Math.Min(back,shake.Nod);}
                    Require(deep>18&&deep<=CameraShake.Down&&up>0&&(up-lowest)/120f<1.2f&&back>-8,F($"The head goes down and comes up again: {deep:F0} degrees after {lowest/120f:F2} s, up at {up/120f:F2} s, {back:F1}"));
                    Require(jolt>.35f&&far<.30f,F($"A crash at {speed:F1} m/s: jolt {jolt:F2}, {far*1000:F0} mm"));Drive(4,0,1);var after=Drive(1,0,1);Require(after.Most<.004f,F($"Calm after the crash: {after.Most*1000:F2} mm"));
                    // From behind the head rest holds it, from the left it falls to the left, and hard brakes leave it up.
                    float Blow(Vector3 push,double lasts,out float side){var hit=new CameraShake();var v=new Vector3(0,0,20);for(int i=0;i<30;i++)hit.Step(v,Vector3.forward,1/120f);float most=0;side=0;for(int i=0;i<120;i++){if(i<lasts*120)v+=push*(1/120f);hit.Step(v,Vector3.forward,1/120f);if(Math.Abs(hit.Nod)>Math.Abs(most))most=hit.Nod;float roll=hit.At(1,1).Turn.z;if(Math.Abs(roll)>Math.Abs(side))side=roll;}Require(hit.At(1,0).Turn.magnitude==0,"A still camera stays still");return most;}
                    float rear=Blow(new Vector3(0,0,90),.1,out _),brakes=Blow(new Vector3(0,0,-10.5f),1,out _);Blow(new Vector3(90,0,0),.1,out float left);Require(rear<-6&&rear>=-CameraShake.Back&&Math.Abs(brakes)<.5f&&left>6,F($"Rear {rear:F1}, brakes {brakes:F1}, side {left:F1}"));
                    log[1]=F($"crash at {speed:F0} m/s: jolt {jolt:F2}, {far*1000:F0} mm, head down {deep:F0} degrees after {lowest/120f:F2} s, up at {up/120f:F2} s");
                }
            });
            Debug.Log("VECTOR LAB CAMERA SHAKE PASS | "+log[0]+trembles+" | "+log[1]);
        }
        // Behind the car the camera keeps its place at every speed and turns with the car at once.
        public static void Follow()
        {
            foreach(RefinedDrivingHandling.CameraMode mode in Enum.GetValues(typeof(RefinedDrivingHandling.CameraMode)))for(int i=0;i<24;i++)
            {
                double a=i*Math.PI/12;var way=new Vector3((float)Math.Sin(a),0,(float)Math.Cos(a));var at=new Vector3(i*7,1,-i);var p=RefinedDrivingHandling.CameraTarget(at,way,i*2.5f,mode);var q=RefinedDrivingHandling.CameraTarget(at,way,0,mode);
                Require((p.Position-q.Position).magnitude<1e-4f&&(p.Look-q.Look).magnitude<1e-4f&&p.Fov>=q.Fov&&p.Fov-q.Fov<6,"The camera stays at its distance: "+mode);
                var arm=p.Position-at;Require(Math.Abs(Vector3.Dot(arm,new Vector3(way.z,0,-way.x)))<1e-4f&&Vector3.Dot(arm,way)<0,"Straight behind the car: "+mode);
            }
            Debug.Log("VECTOR LAB CAMERA FOLLOW PASS");
        }
        // What is added to the cabin lies on its surfaces and leaves the view and the screens free.
        public static void Cabin()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes(CarModelChecks.File));var body=CarModel.TakeSteering(CarModel.Only(car.Body,255),out var wheel);var eye=new Vector3(-.36f,1.11f,-.12f);
            int Count(CarModel.Part p){int n=0;foreach(var g in p.Groups)n+=g.Indices.Length/3;return n;}
            int all=Count(body);var trim=CarCabin.Inside(body);var cabin=CarCabin.Take(body,out var rest);Require(Count(cabin)+Count(rest)==all,"No face is lost");
            int pleats=0;foreach(var g in cabin.Groups)if(g.Name==CarCabin.Pleats)pleats=g.Indices.Length/3;Require(pleats>200,"Seats have pleats: "+pleats);
            foreach(var v in trim.Vertices)Require(v.y>.28f&&v.y<1.35f&&Math.Abs(v.x)<.85f&&v.z>-.5f&&v.z<1.01f,"Trim is in the cabin: "+v);
            foreach(var v in cabin.Vertices)Require(!float.IsNaN(v.x),"Finite");for(int i=0;i<cabin.U.Length;i++)Require(Math.Abs(cabin.U[i])<3&&Math.Abs(cabin.V[i])<3,"Marks in metres");
            // Rays to the road, the instruments and the middle screen.
            int free=0;for(int i=0;i<=20;i++)for(int k=0;k<=8;k++){var way=new Vector3(-.5f+i*.055f,-.12f+k*.03f,1).normalized;Require(float.IsInfinity(CarCabin.Hit(trim,eye,way)),"The road is free at "+way);free++;}
            foreach(bool driver in new[]{true,false})
            {
                var face=CarFace.Display(rest,driver);Require(face!=null,"Screen found");
                foreach(int i in face.Indices){var d=rest.Vertices[i]-eye;Require(CarCabin.Hit(trim,eye,d.normalized)>d.magnitude-.01f,"Nothing hides the screen");}
            }
            // Every loose piece touches or nearly touches the car as it was.
            int doors=0;for(int panel=0;panel<car.Panels.Length;panel++)
            {
                var part=CarModel.Only(car.Body,panel);if(part==null)continue;var inside=CarCabin.Door(part,panel);if(panel<2){Require(inside==null,"Lids stay bare");continue;}
                doors++;Require(inside!=null&&Count(inside)>100,"Door "+panel);foreach(var v in inside.Vertices)Require(Math.Abs(v.x)>.68f&&Math.Abs(v.x)<.88f&&v.y>.3f&&v.y<.8f,"Handles are on the door: "+v);
                var both=CarCabin.Join(CarCabin.Take(part,out _),inside);foreach(var g in both.Groups)foreach(int i in g.Indices)Require(i>=0&&i<both.Vertices.Length,"Joined");
            }
            Require(doors==4,"Four doors");
            var hands=CarCabin.Wheel();var pole=CarModel.SteeringColumn;float low=0,high=0;
            for(int i=0;i<hands.Vertices.Length;i++)
            {
                var v=hands.Vertices[i];float deep=Vector3.Dot(v,pole);var flat=v-pole*deep;float up=Vector3.Dot(flat,new Vector3(0,.899f,.438f));low=Math.Min(low,up);high=Math.Max(high,up);
                Require(flat.magnitude<.197f&&deep>-.034f&&deep<.18f&&Math.Abs(hands.Normals[i].magnitude-1)<.01f,"The wheel keeps to its disc: "+v+" "+hands.Normals[i]);
            }
            Require(high>.19f&&low<-.165f&&low>-.176f,F($"Flat at the bottom: {low:F3} to {high:F3}"));
            // It hides no more of the instruments than the plain wheel did.
            int before=0,after=0;var dial=CarFace.Display(rest,true);
            for(int i=0;i<dial.Indices.Length;i+=3)
            {var d=(rest.Vertices[dial.Indices[i]]+rest.Vertices[dial.Indices[i+1]]+rest.Vertices[dial.Indices[i+2]])*(1/3f)-eye;if(CarCabin.Hit(wheel,eye,d.normalized)<d.magnitude)before++;if(CarCabin.Hit(hands,eye-CarModel.SteeringMiddle,d.normalized)<d.magnitude)after++;}
            Require(after<=before+dial.Indices.Length/60,F($"Instruments hidden: {after} faces of {dial.Indices.Length/3}, before {before}"));
            // From below: clear of the road and of the turned front wheels, and every link reaches from the body into its wheel.
            var under=CarCabin.Underbody();foreach(var v in under.Vertices)
            {
                Require(v.y>.12f&&v.y<.40f&&Math.Abs(v.x)<.78f&&v.z>-2.4f&&v.z<2.25f,"Under the car: "+v);
                float along=Math.Abs(Math.Abs(v.z)-CarCabin.AxleZ);Require(Math.Abs(v.x)<.50f||along>.36f,"In the way of a wheel: "+v);
            }
            foreach(var link in CarCabin.Links())
            {
                var end=new Vector3(CarCabin.TrackX,CarCabin.HubY,0)+link.End;float length=(end-link.At).magnitude;Require(length>.15f&&length<.6f&&end.x>.6f&&end.x<.72f&&link.At.x<.55f,link.Name+" "+length);
                foreach(var v in link.Shape.Vertices)Require(v.z>-.01f&&v.z<1.01f&&Math.Abs(v.x)<.07f&&Math.Abs(v.y)<.07f,link.Name+" is a metre long");
            }
            foreach(var v in CarCabin.Lever().Vertices)Require(v.y>-.03f&&v.y<.12f,"Lever "+v);
            Debug.Log(F($"VECTOR LAB CABIN PASS | {Count(trim)} triangles in front, {pleats} with pleats, {free} views to the road, {Count(hands)} on the wheel, which hides {after} of {dial.Indices.Length/3} faces of the instruments, before {before}"));
        }
        // The camera behind the glass shows what a ray thrown back by the mirror meets.
        public static void Mirrors()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes(CarModelChecks.File));var eye=new Vector3(-.36f,1.11f,-.12f);int found=0;double worst=0;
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
        // Drops on the windows: hang, run, meet, leave beads; standing, driving, speeding up, braking, wiped, dried.
        public static void Drops()
        {
            var car=CarModel.Parse(System.IO.File.ReadAllBytes(CarModelChecks.File));int front=-1,rear=-1;var sides=new System.Collections.Generic.List<int>();var glass=car.Glass;
            for(int w=0;w<car.Windows.Length;w++)
            {
                var c=car.Windows[w].Corners;var m=(c[0]+c[1]+c[2]+c[3])*.25f;if(Math.Abs((c[1]-c[0]).normalized.z)>.6f)sides.Add(w);else if(car.Windows[w].Laminated)front=w;else if(m.z<-1)rear=w;
                // The marks on the glass, which place the drops, run the same way as the corners.
                var right=((c[1]-c[0])+(c[2]-c[3])).normalized;var up=(c[3]-c[0])+(c[2]-c[1]);up=(up-right*Vector3.Dot(up,right)).normalized;int a=-1;double x=0,y=0,u=0,v=0;
                for(int i=0;i<glass.Pane.Length;i++)
                {
                    if(glass.Pane[i]!=w)continue;if(a<0)a=i;var d=glass.Vertices[i]-glass.Vertices[a];double du=glass.U[i]-glass.U[a],dv=glass.V[i]-glass.V[a];
                    x+=Vector3.Dot(d,right)*du;u+=du*du;y+=Vector3.Dot(d,up)*dv;v+=dv*dv;
                }
                Require(a>=0&&x/u>.6&&y/v>.6,F($"Marks on window {w}: {x/u:F2} {y/v:F2}"));
            }
            Require(front>=0&&rear>=0&&sides.Count>=4,F($"Windows: front {front}, rear {rear}, {sides.Count} sides"));
            var log=new System.Text.StringBuilder();double slowest=0;
            // Mean way of the running drops of a window, share that runs, over the last seconds.
            GlassDrops Drive(float seconds,float rain,float speed,float ahead=0,float right=0,GlassDrops go=null)
            {
                go??=new GlassDrops(car);var watch=System.Diagnostics.Stopwatch.StartNew();int n=(int)(seconds*60);for(int i=0;i<n;i++)go.Step(1/60f,rain,speed,ahead,right,0);
                slowest=Math.Max(slowest,watch.Elapsed.TotalMilliseconds/n);return go;
            }
            (Vector3 way,double share,int count,double largest) Look(GlassDrops go,int w)
            {
                var sum=Vector3.zero;int n=0,runs=0;double most=0;
                for(int i=0;i<go.Count;i++){Require(go.Drops[i].R>0&&go.Drops[i].R<.0056f,"Size of a drop");if(go.Pane(i)!=w)continue;n++;most=Math.Max(most,go.Drops[i].R);var v=go.Velocity(i);if(v.magnitude>.004f){runs++;sum+=v;}}
                return (runs>0?sum*(1f/runs):sum,n>0?runs/(double)n:0,n,most*1000);
            }
            var standing=Drive(45,.8f,0);
            foreach(int w in new[]{front,rear,sides[0],sides[1]}){var l=Look(standing,w);log.Append(F($" | window {w}: {l.count} drops, {l.share:P0} run, to {l.largest:F1} mm, {l.way.y:F3} m/s up"));Require(l.count>60&&l.share<.3&&l.way.y<=0,"Standing in the rain: most hang, the rest runs down"+log);}
            int moved=0,rests=0;double furthest=0;
            {
                // One by one: they run in fits and starts.
                var was=new System.Collections.Generic.Dictionary<float,(float y,bool runs,int turns)>();
                for(int i=0;i<900;i++)
                {
                    standing.Step(1/60f,.8f,0,0,0,0);
                    for(int k=0;k<standing.Count;k++)
                    {
                        if(standing.Pane(k)!=sides[0])continue;var d=standing.Drops[k];bool runs=standing.Velocity(k).magnitude>.004f;
                        if(!was.TryGetValue(d.Seed,out var o)){was[d.Seed]=(d.Y,runs,0);continue;}
                        if(runs!=o.runs)was[d.Seed]=(o.y,runs,o.turns+1);furthest=Math.Max(furthest,o.y-d.Y);
                    }
                }
                foreach(var o in was.Values){if(o.turns>0)moved++;if(o.turns>1)rests++;}
                log.Append(F($" | {moved} set off, {rests} stopped again, furthest {furthest*100:F0} cm"));Require(moved>15&&rests>8&&furthest>.05,"Fits and starts"+log);
            }
            var fast=Drive(20,.8f,28);var f=Look(fast,front);log.Append(F($" | at 28 m/s: {f.count} drops on the windscreen, {f.share:P0} run, {f.way.y:F2} up, {-f.way.z:F2} back"));
            Require(f.way.y>.02f&&f.way.z<-.05f&&f.share>.1&&f.count>500,"Up the windscreen at speed"+log);
            foreach(int w in sides){var l=Look(fast,w);Require(l.way.z<-.02f,F($"Back along side window {w}: {l.way.z:F3}"));}
            float Push(float speed,float ahead,float right,int w,Func<Vector3,float> along){var go=Drive(25,.8f,speed);double sum=0;for(int i=0;i<60;i++){go.Step(1/60f,.8f,speed,ahead,right,0);for(int k=0;k<go.Count;k++)if(go.Pane(k)==w)sum+=along(go.Velocity(k));}return (float)(sum/60);}
            float away=Push(13,5,0,front,v=>v.z),even=Push(13,0,0,front,v=>v.z),brakes=Push(13,-8,0,front,v=>v.z),bend=Push(13,0,7,front,v=>v.x),other=Push(13,0,-7,front,v=>v.x);
            log.Append(F($" | on the windscreen forward: speeding up {away:F2}, even {even:F2}, braking {brakes:F2}; bends {bend:F2} {other:F2}"));
            Require(away<even-.1f&&brakes>even+.1f&&bend<-.1f&&other>.1f,"The push of the drive"+log);
            // Wiped, and dry again.
            var wipe=Drive(25,.8f,10);int Fan(){int n=0;for(int i=0;i<wipe.Count;i++){if(wipe.Pane(i)!=front)continue;var b=CarControls.Blades[0];float x=b.Along-wipe.Drops[i].X,y=wipe.Drops[i].Y-b.Up,r=(float)Math.Sqrt(x*x+y*y),s=((float)Math.Atan2(y,x)-b.Rest)/b.Turn;if(r>b.Length*CarControls.Rubber&&r<b.Length&&s>0&&s<.97f)n++;}return n;}
            int full=Fan();for(int i=1;i<=30;i++)wipe.Step(1/60f,.8f,10,0,0,i/30f);int left=Fan();Require(full>40&&left<full*.5,F($"Wiped: {full} drops, then {left}"));
            Drive(60,0,0,0,0,wipe);Require(wipe.Count<30,"Dry after a minute: "+wipe.Count);wipe.Clear();Require(wipe.Count==0,"Cleared");
            // Lists: every drop is found in the cell under its middle, unless that one is full.
            int missed=0;for(int i=0;i<fast.Count;i++){var d=fast.Drops[i];var p=fast.Panes[fast.Pane(i)];int c=(int)p.w+(int)((d.Y-p.y)/GlassDrops.Side)*(int)p.z+(int)((d.X-p.x)/GlassDrops.Side);uint range=fast.Cells[c].Range;bool found=false;for(uint k=range>>8;k<(range>>8)+(range&255);k++)found|=fast.Touching[k]==i;if(!found)missed++;}
            Require(missed<=fast.Count/100,"Not listed: "+missed);
            Debug.Log(F($"VECTOR LAB GLASS DROPS PASS | {slowest:F2} ms a frame at most, {fast.Touches} places for {fast.Count} drops in {fast.Cells.Length} cells | {full} drops in the fan, {left} after a wipe{log}"));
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
            var fresh=new GameSettings();string now=fresh.Encode();int block=now.IndexOf("\"gamepadButtons\"",StringComparison.Ordinal),end=now.IndexOf('}',block)+1;
            string With(string buttons)=>now.Substring(0,block)+"\"gamepadButtons\": {"+buttons+"}"+now.Substring(end);
            string older=With("\"Pause\":7,\"Reset\":6,\"Camera\":2,\"ParkingBrake\":0,\"Lights\":8,\"Horn\":9").Replace("    \"Foot\": \"F\",\n","").Replace("\"Hud\": \"H\"","\"Hud\": \"F\"");
            GameSettings walker;Require(GameSettings.Decode(older,out walker)==GameSettings.Source.Current&&walker.Key(DriveKey.Hud)=="F"&&walker.Key(DriveKey.Foot)!="F"&&walker.Key(DriveKey.Foot)!=""&&!older.Contains("Foot"),"Getting out with an older file");
            void Usual(GameSettings one,string why)
            {
                for(int i=0;i<GameSettings.PadActionCount;i++)Require(one.PadButton((PadAction)i)==fresh.PadButton((PadAction)i),why+": "+(PadAction)i);
                Require(one.Profile("").HasButtons(12,13,1,2),why+": gears");
            }
            const string second="\"Pause\":7,\"Reset\":10,\"Camera\":2,\"ParkingBrake\":0,\"Lights\":8,\"Horn\":9,\"Foot\":6";
            Usual(walker,"The first buttons");GameSettings.Decode(With(second),out walker);Usual(walker,"The second buttons");
            var before=new SpatialGamepadProfile();before.SetButtons(1,3,5,4);before.SteerDeadzone=.2f;string kept="\"gamepadProfile\": \""+before.Encode()+"\"";
            string Profiled(string file){int at=file.IndexOf("\"gamepadProfile\"",StringComparison.Ordinal);return file.Substring(0,at)+kept+file.Substring(file.IndexOf('\n',at));}
            Require(GameSettings.Decode(Profiled(With(second)),out walker)==GameSettings.Source.Current&&walker.Profile("").SteerDeadzone==.2f,"The sticks stay as they were");Usual(walker,"A written profile");
            // Buttons of one's own stay, with the gears of that time; the menus take free ones.
            Require(GameSettings.Decode(With(second.Replace("\"Camera\":2","\"Camera\":9").Replace("\"Horn\":9","\"Horn\":2")),out walker)==GameSettings.Source.Current&&walker.PadButton(PadAction.Camera)==9&&walker.PadButton(PadAction.Horn)==2&&walker.PadButton(PadAction.Foot)==6&&
                walker.Profile("").HasButtons(1,3,5,4)&&walker.PadButton(PadAction.CarMenu)>9&&GameSettings.Decode(walker.Encode(),out var twice)==GameSettings.Source.Current&&twice.Encode()==walker.Encode(),"Buttons of one's own stay");
            // A steering wheel keeps its paddles.
            before.SetExplicitDevices(true);kept="\"gamepadProfile\": \""+before.Encode()+"\"";
            Require(GameSettings.Decode(Profiled(With(second)),out walker)==GameSettings.Source.Current&&walker.Profile("").HasButtons(1,3,5,4)&&walker.PadButton(PadAction.ParkingBrake)==0,"A wheel stays");
            var fitted=new SpatialGamepadProfile();fitted.SetExplicitDevices(true);Require(fitted.Valid&&fitted.HasButtons(1,2,5,4),"A new wheel has paddles");fitted.SetExplicitDevices(false);Require(fitted.HasButtons(12,13,1,2),"And a pad its own");
            s.Gears=GearMode.Lever;Require(GameSettings.Decode(s.Encode(),out var again)==GameSettings.Source.Current&&again.Gears==GearMode.Lever&&again.Key(DriveKey.GearUp)==s.Key(DriveKey.GearUp),"Written and read");
            foreach(DriveKey key in Enum.GetValues(typeof(DriveKey)))Require(MenuText.Has("Key."+key),"Text of "+key);
            foreach(GearMode mode in Enum.GetValues(typeof(GearMode)))Require(MenuText.Has("Gears."+mode),"Text of "+mode);
            foreach(PadAction action in Enum.GetValues(typeof(PadAction)))Require(MenuText.Has("Key."+action),"Text of "+action);
            Debug.Log("VECTOR LAB CONTROL SETTINGS PASS | older keys kept, new ones free");
        }
    }
}
