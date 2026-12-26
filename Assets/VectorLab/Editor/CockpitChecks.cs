using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab
{
    // Working the car from the driver's seat: seat and eyes, mirrors, a car that overtakes, and switches with and without power.
    public static class CockpitChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Cockpit: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static CarModel Car()=>CarModel.Parse(System.IO.File.ReadAllBytes(CarModelChecks.File));
        private static IEnumerable<DriverSeat> Seats()
        {
            yield return default;
            for(int i=0;i<16;i++)yield return new DriverSeat{Slide=(i&1)==0?-DriverSeat.MostSlide:DriverSeat.MostSlide,Height=(i&2)==0?DriverSeat.Lowest:DriverSeat.Highest,
                Lean=(i&4)==0?DriverSeat.LeastLean:DriverSeat.MostLean,Taller=(i&8)==0?-DriverSeat.MostTaller:DriverSeat.MostTaller};
        }
        public static void Seat()
        {
            Require((default(DriverSeat).Eye-DriverSeat.Middle).magnitude<1e-6f,"The middle seat keeps the eyes where they were");
            bool Near(float a,float b)=>Math.Abs(a*.01f-b)<1e-6f;Require(Near(GameSettings.SlideSpan.Most,DriverSeat.MostSlide)&&Near(GameSettings.HeightSpan.Least,DriverSeat.Lowest)&&Near(GameSettings.HeightSpan.Most,DriverSeat.Highest)&&
                GameSettings.LeanSpan.Most==DriverSeat.MostLean&&GameSettings.LeanSpan.Least==DriverSeat.LeastLean&&Near(GameSettings.TallerSpan.Most,DriverSeat.MostTaller),"The menu goes as far as the seat");
            var car=Car();var rest=DriverSeat.Take(car.Body,out var seat,out var back);Require(seat!=null&&back!=null,"Seat and back come apart");
            int Count(CarModel.Part p){int n=0;foreach(var g in p.Groups)n+=g.Indices.Length/3;return n;}
            Require(Count(rest)+Count(seat)+Count(back)==Count(car.Body),"Nothing is lost");
            foreach(var part in new[]{seat,back})foreach(var v in part.Vertices)Require(v.x<-.05f&&v.z<.5f&&v.z>-.4f&&v.y<1.25f,"Only the driver's seat moves");
            // Room round the eyes in every seat and for every look to the side.
            float least=9,head=9,turned=9;string where="";
            var ways=new List<Vector3>();for(int i=0;i<200;i++){double y=1-2*(i+.5)/200,r=Math.Sqrt(1-y*y),a=i*2.399963;ways.Add(new Vector3((float)(r*Math.Cos(a)),(float)y,(float)(r*Math.Sin(a))));}
            var blocks=new[]{rest,car.Glass,CarCabin.Inside(CarModel.Only(car.Body,255)),CarCabin.Trim(car),CarCabin.Frame(car,2)};
            var places=new List<(DriverSeat Seat,float Yaw)>();foreach(var s in Seats())foreach(float yaw in new[]{-150f,-70f,0f,70f,150f})places.Add((s,yaw));
            var room=new float[places.Count];
            System.Threading.Tasks.Parallel.For(0,places.Count,i=>
            {
                var eye=DriverHead.Eye(places[i].Seat,places[i].Yaw);float near=9;
                foreach(var part in blocks)foreach(var way in ways)near=Math.Min(near,CarCabin.Hit(part,eye,way));room[i]=near;
            });
            for(int i=0;i<room.Length;i++)if(room[i]<least){least=room[i];var s=places[i].Seat;where=F($"slide {s.Slide} height {s.Height} lean {s.Lean} taller {s.Taller} look {places[i].Yaw}");}
            foreach(var s in Seats())
            {
                // The head rest goes along with the eyes.
                Require(s.Eye.y<=DriverSeat.Ceiling&&float.IsInfinity(CarCabin.Hit(blocks[2],s.Eye,new Vector3(0,.02f,1).normalized)),"The road ahead is free from every seat");
                foreach(var v in back.Vertices){var p=s.Back(v);head=Math.Min(head,(p-s.Eye).magnitude);foreach(float yaw in new[]{-150f,-100f,100f,150f})turned=Math.Min(turned,(p-DriverHead.Eye(s,yaw)).magnitude);}
            }
            Require(least>.06f,F($"The eyes stay {least*100:F1} cm from everything: {where}"));Require(head>.03f&&turned>.08f,F($"Head rest {head*100:F1} cm behind, {turned*100:F1} looking back"));
            // Looking over the shoulder: there in time, back again, the same at every frame rate, and steady.
            var ends=new List<float>();
            foreach(int fps in new[]{30,60,120})
            {
                var h=new DriverHead();for(int i=0;i<fps/5;i++)h.Step(1f/fps,-1);ends.Add(h.Yaw);for(int i=0;i<fps;i++)h.Step(1f/fps,-1);Require(h.Yaw==-DriverHead.Shoulder,"All the way round");
                for(int i=0;i<fps;i++)h.Step(1f/fps,0);Require(h.Yaw==0,"Ahead again");
            }
            Require(Math.Abs(ends[0]-ends[2])<.5f&&ends[0]<-80,F($"Most of the turn in .2 s: {ends[0]:F1} and {ends[2]:F1}"));
            Require(DriverHead.Reach(0)==Vector3.zero&&DriverHead.Reach(39)==Vector3.zero,"No sway while looking ahead");
            // A 27 inch screen at 60 cm: 33.6 cm high.
            float angle=DriverSeat.ViewAngle(27,16/9f,1,60);Require(Math.Abs(angle-31.3f)<.1f,F($"View of a 27 inch screen {angle:F2}"));
            Require(DriverSeat.ViewAngle(27,16/9f,.5f,60)<angle*.52f&&DriverSeat.ViewAngle(27,16/9f,1,120)<angle*.53f&&DriverSeat.ViewAngle(0,1,1,1)==0,"A window or a far screen shows less");
            Debug.Log(F($"VECTOR LAB DRIVER SEAT PASS | eyes at least {least*100:F1} cm from the car, head rest {head*100:F1} cm, {turned*100:F1} looking back; 27 inches at 60 cm {angle:F1} degrees"));
        }

        private struct Glass{public string Name;public Vector3 Centre,Normal;public float W,H,Radius;public MirrorView View;}
        private static Glass Set(string name,Vector3 centre,float w,float h,float radius,Vector3 way,Vector3 eye)
        {
            var g=new Glass{Name=name,Centre=centre,W=w,H=h,Radius=radius,Normal=MirrorView.Facing(centre,eye,way)};
            MirrorView.Bulge(eye,centre,g.Normal,radius,out float x,out float y);Require(MirrorView.Through(eye,centre,g.Normal,w,h,1,out g.View),"The driver sees "+name);
            float mx=(g.View.Left+g.View.Rightmost)/2,my=(g.View.Bottom+g.View.Top)/2;g.View.Left=mx-w*x;g.View.Rightmost=mx+w*x;g.View.Bottom=my-h*y;g.View.Top=my+h*y;return g;
        }
        private static List<Glass> Mirrors(CarModel car,DriverSeat seat,float outward)
        {
            var list=new List<Glass>();
            for(int panel=0;panel<car.Panels.Length;panel++)
            {
                var part=CarModel.Only(car.Body,panel);if(part==null)continue;
                foreach(bool left in new[]{true,false}){var f=CarFace.Mirror(part,left);if(f!=null)list.Add(Set(left?"left":"right",f.Centre,f.HalfWidth,f.HalfHeight,MirrorView.OuterRadius,MirrorView.OuterWay(left,outward),seat.Eye));}
            }
            Require(list.Count==2,"Two outer mirrors");list.Add(Set("inside",MirrorView.Inner,MirrorView.InnerWidth,MirrorView.InnerHeight,0,MirrorView.InnerWay,seat.Eye));return list;
        }
        private static bool Shows(Glass g,Vector3 p)=>g.View.See(p,out float u,out float v)&&u>=0&&u<=1&&v>=0&&v<=1;
        // The picture in the glass against light rays off a real sphere, and the fields that UN R46 asks for.
        public static void Fields()
        {
            var car=Car();float off=0,middle=0,turn=0;string fields="";
            foreach(var seat in Seats())foreach(var g in Mirrors(car,seat,0))
            {
                if(g.Name!="inside")
                {
                    var made=Mirrors(car,default,0).Find(o=>o.Name==g.Name).Normal;turn=Math.Max(turn,Vector3.Angle(made,g.Normal));
                }
                for(int i=-4;i<=4;i++)for(int k=-4;k<=4;k++)
                {
                    float a=i*.225f,b=k*.225f;var on=g.Centre+g.View.Right*(a*g.W)+g.View.Up*(b*g.H);var n=g.Normal;
                    if(g.Radius>0){var mid=g.Centre-g.Normal*g.Radius;float x=a*g.W,y=b*g.H;on=mid+g.View.Right*x+g.View.Up*y+g.Normal*(float)Math.Sqrt(g.Radius*g.Radius-x*x-y*y);n=(on-mid).normalized;}
                    var ray=(on-seat.Eye).normalized;ray-=n*(2*Vector3.Dot(ray,n));var far=on+ray*60;
                    // Where the drawn picture has that point, as an angle at the glass.
                    Require(g.View.See(far,out float u,out float v),"Behind the glass");
                    var drawn=(g.View.Right*(g.View.Left+(.5f+.5f*a)*(g.View.Rightmost-g.View.Left))+g.View.Up*(g.View.Bottom+(.5f+.5f*b)*(g.View.Top-g.View.Bottom))+g.Normal*g.View.Near).normalized;
                    float error=Vector3.Angle(drawn,(far-g.View.Eye).normalized);off=Math.Max(off,error);if(Math.Abs(i)<3&&Math.Abs(k)<3)middle=Math.Max(middle,error);
                }
            }
            Require(off<4&&middle<1.5f,F($"Off a real sphere by {off:F2} degrees at the edge, {middle:F2} in the middle"));Require(turn<18,F($"The glass turns {turn:F1} degrees in its housing"));
            // Class III: 4 m wide from 20 m behind the eyes to the horizon, 1 m wide from 4 m. Class I: 20 m wide from 60 m.
            float side=0;foreach(var v in car.Body.Vertices)side=Math.Max(side,Math.Abs(v.x));int seats=0,met=0;string missed="";
            foreach(var seat in Seats())
            {
                seats++;bool all=true,outer=true;float z=seat.Eye.z;
                foreach(var g in Mirrors(car,seat,0))
                {
                    bool Road(float from,float to,float back){bool ok=true;for(int i=0;i<=4;i++)foreach(float far in new[]{back,back*2,300f,3000f})ok&=Shows(g,new Vector3(from+(to-from)*i/4,0,z-far));return ok;}
                    float way=g.Name=="left"?-1:1;bool wide,near=true;
                    if(g.Name=="inside")wide=Road(-10,10,60);else{wide=Road(way*side,way*(side+4),20);near=Road(way*side,way*(side+1),4);}
                    if(wide&&near)continue;all=false;outer&=g.Name=="inside";if(seats==1||!missed.Contains(g.Name))missed+=F($" {g.Name}{(seats==1?" (middle seat)":"")}:{(wide?"":" far field")}{(near?"":" near strip")}");
                }
                if(all)met++;Require(outer&&(all||seats>1),F($"The outer mirrors in every seat, all three in the middle one; missed:{missed}"));
                if(seats==1)foreach(var g in Mirrors(car,seat,0))
                {
                    var l=g.View.Right*g.View.Left+g.Normal*g.View.Near;var r=g.View.Right*g.View.Rightmost+g.Normal*g.View.Near;fields+=F($" {g.Name} {Vector3.Angle(l,r):F1}");
                }
            }
            // Sitting all the way back sees a little less in the one inside, as in a car.
            Require(met>=13,F($"Fields of view of UN R46 in {met} of {seats} seats; missed:{missed}"));
            Debug.Log(F($"VECTOR LAB MIRROR FIELDS PASS | off a sphere {middle:F2} degrees in the middle, {off:F2} at the edge; degrees across:{fields}; UN R46 fields in {met} of {seats} seats, glass turned {turn:F1} at most"));
        }

        // A car 1.85 m wide and 4.6 m long comes past in the next lane: which view shows it, by how far its nose is from the driver's eyes.
        public static void Overtaking()
        {
            var car=Car();var rest=DriverSeat.Take(car.Body,out _,out _);string all="";
            foreach(int lane in new[]{-1,1})foreach(float outward in new[]{0f,6f})
            {
                var glasses=Mirrors(car,default,outward);string name=lane<0?"left":"right";var outer=glasses.Find(g=>g.Name==name);var inner=glasses.Find(g=>g.Name=="inside");
                var from=new float[]{99,99,99,99,99};var to=new float[]{-99,-99,-99,-99,-99};var seen=new List<bool[]>();var eye=DriverSeat.Middle;
                bool Free(Vector3 at,Vector3 p){var d=p-at;return CarCabin.Hit(rest,at,d.normalized)>d.magnitude;}
                // Fractions of a turned head: straight on with 60 degrees from top to bottom, 31 degrees, and over the shoulder.
                bool In(Vector3 at,float yaw,float fov,Vector3 p)
                {
                    double a=yaw*Math.PI/180;var fwd=new Vector3((float)Math.Sin(a),0,(float)Math.Cos(a));var right=new Vector3(fwd.z,0,-fwd.x);var d=p-at;float z=Vector3.Dot(d,fwd);
                    double t=Math.Tan(fov*Math.PI/360);return z>.1f&&Math.Abs(d.y)<z*t&&Math.Abs(Vector3.Dot(d,right))<z*t*16/9&&Free(at,p);
                }
                for(float nose=-60;nose<=14;nose+=.5f)
                {
                    var now=new bool[5];var points=new List<Vector3>();
                    for(int i=0;i<=4;i++)for(int k=0;k<=2;k++)for(int s=0;s<=1;s++)points.Add(new Vector3(lane*3.5f+(s*2-1)*.925f*(k==2?.8f:1),.35f+k*.5f,eye.z+nose-4.6f*i/4));
                    // A tenth of these points must show, not a corner only.
                    int[] count=new int[5];float turned=lane*DriverHead.Shoulder;var over=DriverHead.Eye(default,turned);
                    foreach(var p in points)
                    {
                        if(Shows(inner,p)&&Free(inner.Centre+inner.Normal*.02f,p))count[0]++;if(Shows(outer,p)&&Free(outer.Centre+outer.Normal*.02f+new Vector3(lane*.02f,0,0),p))count[1]++;
                        if(In(eye,0,60,p))count[2]++;if(In(eye,0,31.3f,p))count[3]++;if(In(over,turned,60,p))count[4]++;
                    }
                    for(int i=0;i<5;i++){now[i]=count[i]>=3;if(now[i]){from[i]=Math.Min(from[i],nose);to[i]=Math.Max(to[i],nose);}}
                    seen.Add(now);
                }
                // Metres of the way past in which nothing but a turned head shows it, for both view angles.
                float blind60=0,blind31=0,none=0;foreach(var s in seen){if(!s[0]&&!s[1]){if(!s[2])blind60+=.5f;if(!s[3])blind31+=.5f;if(!s[2]&&!s[4])none+=.5f;}}
                all+=F($"\n  {name}, mirror +{outward}: inside {from[0]}..{to[0]}, outside {from[1]}..{to[1]}, ahead {from[2]}.. ({from[3]}.. at 31), shoulder {from[4]}..{to[4]}; blind {blind60} m ({blind31} at 31), with the shoulder {none} m");
                Require(from[1]<=-40&&to[1]>from[4],all+"\nFrom the mirror to the shoulder without a gap");Require(none==0,all+"\nNothing stays hidden");
                Require(from[0]<to[0]&&to[0]<to[1],all+"\nInside first, then outside");
            }
            Debug.Log("VECTOR LAB OVERTAKING VIEW PASS | nose of the other car, m from the eyes"+all);
        }

        public static void Current()
        {
            var c=new CarControls();const double dt=1/60.0;void Run(double seconds,Action each=null){for(int i=0;i<Math.Round(seconds/dt);i++){c.Step(dt,0,0);each?.Invoke();}}
            c.SwitchOff();Require(c.Supply==CarControls.Power.Off&&!c.Ignition&&!c.EngineOn,"All off");
            c.Lamps=CarControls.Beam.High;c.Wiping=CarControls.Wipers.Fast;c.FrontDefroster=c.RearDefroster=true;c.Washing=true;c.Indicate(CarControls.Signal.Left);c.HoldWindow(0,1);bool lit=false;Run(2,()=>lit|=c.LeftLit||c.RightLit);
            Require(!lit&&c.Shining==CarControls.Beam.Off&&!c.Moving&&!c.Spraying&&c.Fluid==1&&c.Window(0)==0&&c.FrontDefrost==0&&c.RearDefrost==0&&!c.Defrost,"Nothing works without current");
            c.Flash=true;Require(c.Shining==CarControls.Beam.Off,"No flash either");c.Flash=false;
            Require(c.Lamps==CarControls.Beam.High&&c.Turning==CarControls.Signal.Left&&c.FrontDefroster,"The switches have moved all the same");
            c.ToggleHazards();Run(1,()=>lit|=c.LeftLit&&c.RightLit);Require(lit,"Hazard lights work without the ignition");c.ToggleHazards();
            c.LetGo();c.PressPower();Require(c.Supply==CarControls.Power.Accessory&&!c.Ignition,"First step");Run(1);Require(!c.Moving&&c.Shining==CarControls.Beam.Off,"Displays only");
            c.PressPower();Require(c.Ignition&&!c.EngineOn,"Second step, engine still off");lit=false;Run(4,()=>lit|=c.LeftLit);
            Require(lit&&c.Defrost&&c.Shining==CarControls.Beam.High&&c.Strokes>2,"Everything works with the ignition on");Run(60);Require(c.RearDefrost==0&&Math.Abs(c.FrontDefrost-CarControls.ColdAir)<.03,F($"Without the engine only cold air: {c.FrontDefrost:F2}"));
            c.Crank();Run(1);Require(c.EngineOn,"Started");Run(CarControls.FrontWarm*3);Require(c.FrontDefrost>.93f&&c.RearDefrost>.8f,"Warm");
            Run(CarControls.RearOff);Require(!c.RearDefroster&&c.FrontDefroster,"The rear one switches itself off");Run(CarControls.RearWarm*8);Require(c.RearDefrost==0,"And cools");
            // Cut in the middle of a stroke.
            while(!(c.Sweep>.4f&&c.Sweep<.7f))c.Step(dt,0,0);c.PressPower();Require(!c.EngineOn&&!c.Ignition,"The button stops the engine");float at=c.Sweep;Run(2);Require(c.Sweep==at,"The blades stand where they were");
            c.Wiping=CarControls.Wipers.Off;c.PressPower();Run(2);Require(c.Sweep==0,"And go home with the current");
            Debug.Log("VECTOR LAB CAR POWER PASS");
        }
        public static void Openings()
        {
            string all="";
            foreach(int fps in new[]{30,60,120})
            {
                double dt=1.0/fps;var c=new CarControls();void Run(double seconds,Action each=null){for(int i=0;i<Math.Round(seconds*fps);i++){c.Step(dt,0,0);each?.Invoke();}}
                c.HoldWindow(0,1);Run(1);c.HoldWindow(0,0);float half=c.Window(0);Run(2);Require(c.Window(0)==half&&Math.Abs(half-1/CarControls.WindowSeconds)<.01f,F($"Held for a second {half:F3}, then it stays"));
                c.HoldWindow(1,1);Run(.1);c.HoldWindow(1,0);Run(1);Require(c.Window(1)>.25f,"A tap runs on");c.HoldWindow(1,-1);Run(.1);c.HoldWindow(1,0);float stop=c.Window(1);Run(1);Require(c.Window(1)==stop,"A second press stops it");
                c.HoldWindow(1,-1);Run(.1);c.HoldWindow(1,0);Run(4);Require(c.Window(1)==0,"A tap shuts it");
                c.HoldWindow(2,1);Run(.5);c.LetGo();float left=c.Window(2);Run(1);Require(c.Window(2)==left,"Letting go of everything stops a held window");
                // The washer brings the wipers along, twice more after it.
                int before=c.Strokes;c.Washing=true;bool wet=false;Run(1,()=>wet|=c.Spraying&&c.Fan[20]>.3f);c.Washing=false;Run(8);int strokes=c.Strokes-before;Require(wet&&strokes>=6&&strokes<=8&&!c.Moving,"Strokes with the washer: "+strokes);
                Require(Math.Abs(c.Fluid-(1-1/CarControls.TankSeconds))<.003,F($"Tank {c.Fluid:F3}"));c.Washing=true;Run(CarControls.TankSeconds+1);Require(!c.Spraying&&c.Fluid==0,"Empty");c.LetGo();Run(6);Require(!c.Moving,"Nothing wipes for an empty tank");
                // The lever comes back after the bend, at every frame rate.
                c.Indicate(CarControls.Signal.Right);for(int i=0;i<fps;i++)c.Step(dt,12,0);Require(c.Turning==CarControls.Signal.Right,"On in the bend");c.Step(dt,1,0);Require(c.Turning==CarControls.Signal.Off,"Off after it");
                c.Reset();Require(c.Window(0)==0&&c.Fluid==1&&c.Ignition,"As new");all+=F($" {fps}: {half:F3}");
            }
            // The glass of the real car goes down inside its door.
            var car=Car();int doors=0;float travel=9;
            for(int panel=0;panel<car.Panels.Length;panel++)
            {
                var part=CarModel.Only(car.Glass,panel);var w=part==null?null:SideWindow.Of(car,part,panel);if(w==null)continue;doors++;Require(w.Which==panel-2,"Which window");
                Require((panel%2==0)==(part.Vertices[0].x<0),"Left ones on the left");Require(w.Lower(part.Vertices,0,0)==null,"Shut as it was made");
                var skin=CarModel.Only(car.Body,panel);var c=car.Windows[Pane(car,part)].Corners;float worst=0,before=0,after=0;
                var open=w.Lower(part.Vertices,0,1);Require(open!=null&&w.Lower(part.Vertices,0,1)==null,"Drawn once");
                for(int i=0;i<open.Length;i++)
                {
                    var along=(c[1]-c[0]).normalized;var d=open[i]-c[0];var up=((c[3]-c[0])+(c[2]-c[1])).normalized;up=(up-along*Vector3.Dot(up,along)).normalized;after=Math.Max(after,Vector3.Dot(d,up));before=Math.Max(before,Vector3.Dot(part.Vertices[i]-c[0],up));
                    // Not farther out than the skin of the door at that height and place.
                    float side=Math.Sign(open[i].x);var from=new Vector3(side*2,open[i].y,open[i].z);float hit=CarCabin.Hit(skin,from,new Vector3(-side,0,0));if(!float.IsInfinity(hit)&&open[i].y<c[0].y-.005f)worst=Math.Max(worst,Math.Abs(open[i].x)-(2-hit));
                }
                Require(after<(panel<4?.02f:before*.2f+.02f),F($"Window {panel-2} opens: {after*100:F1} of {before*100:F1} cm left"));Require(worst<.004f,F($"Window {panel-2} stands {worst*1000:F1} mm out of its door"));travel=Math.Min(travel,w.Travel);
            }
            Require(doors==4,"Four windows: "+doors);Debug.Log(F($"VECTOR LAB CAR WINDOWS PASS | a second of the switch at fps{all}; travel at least {travel*100:F0} cm"));
        }
        private static int Pane(CarModel car,CarModel.Part glass){foreach(byte p in glass.Pane)if(p<car.Windows.Length)return p;return 0;}
    }
}
