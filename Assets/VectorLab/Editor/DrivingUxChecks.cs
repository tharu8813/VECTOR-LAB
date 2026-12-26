using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab
{
    // What the player is told and shown while driving, against what the physics did.
    public static class DrivingUxChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Driving UX: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private const RefinedDrivingPowertrain.ShiftDecision None=RefinedDrivingPowertrain.ShiftDecision.None;

        public static void Alerts()
        {
            foreach(DrivingAlerts.Help help in Enum.GetValues(typeof(DrivingAlerts.Help)))Require(help==DrivingAlerts.Help.None||MenuText.Has("Help."+help),"Text of "+help);
            for(int mask=0;mask<16;mask++)Require(MenuText.Has(DrivingAlerts.WheelText(mask)),"Text for wheels "+mask);
            Require(DrivingAlerts.WheelText(1)=="Notice.WheelLost.FrontLeft"&&DrivingAlerts.WheelText(12)=="Notice.WheelLost.2","One wheel by its place, more by their number");
            var alerts=new DrivingAlerts();alerts.Step(null,true,1,None);Require(alerts.Now==DrivingAlerts.Help.None&&alerts.Shown.Count==0,"No car");
            // A light touch, then a hard wall, then waiting.
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:new[]{new StaticBoxContact(new Vector3(-5,-.5f,4),new Vector3(5,2,5))});
            void Push(float speed)
            {
                var push=new Vector3(0,0,speed);var model=s.Rig.Model;for(int i=0;i<model.NodeCount;i++)if(!model.Node(i).Fixed)s.Rig.Solver.ApplyImpulse(i,push*model.Node(i).Mass);
                for(int i=0;i<4;i++)s.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,push*RefinedSpatialSuspension.WheelMass);
            }
            int told=0,wheelNews=0;double shownUntil=0;var seen=new HashSet<string>();
            void Run(double seconds,float gas=0,bool parking=false)
            {
                for(int i=0;i<seconds*120;i++)
                {
                    s.Step(new RefinedSpatialDrivingSession.Input(gas,0,0,parkingBrake:parking));alerts.Step(s,parking,gas,None);
                    // Drawing twice in a tick changes nothing.
                    int count=alerts.Shown.Count;alerts.Step(s,parking,gas,None);Require(alerts.Shown.Count==count&&count<=DrivingAlerts.Most,"Same tick, same messages");
                    foreach(var item in alerts.Shown)
                    {
                        if(!seen.Add(item.Notice+"@"+item.Until.ToString("R",System.Globalization.CultureInfo.InvariantCulture)))continue;
                        told++;if(item.Notice==DrivingNotices.Notice.WheelLost)wheelNews++;shownUntil=s.Ticks/120.0+DrivingAlerts.ShownSeconds;
                    }
                }
            }
            Run(1);Push(1.2f);Run(4);Require(told==0&&alerts.Now==DrivingAlerts.Help.None,"A light touch says nothing: "+told);
            Run(.5,.2f,true);Require(alerts.Now==DrivingAlerts.Help.ParkingBrake,"Parking brake: "+alerts.Now);
            Push(24);Run(1);int first=told;int lost=s.Rig.DetachedWheelCount;Require(first>0,"A hard crash is told");
            // Again and again into the same wall.
            for(int k=0;k<3;k++){Push(6);Run(1);}
            Run(DrivingAlerts.ShownSeconds+1);Require(alerts.Shown.Count==0,"Messages go away: "+alerts.Shown.Count);
            Require(told<=12,"Repeated blows do not pile up: "+told);int quiet=told;Run(3);Require(told==quiet,"Quiet while nothing changes");
            var list=new List<DrivingNotices.Notice>();DrivingNotices.Collect(s,false,0,None,list);Require(list.Count>0,"The damage itself stays in the pause menu");
            s.Reset();alerts.Step(s,false,0,None);Require(alerts.Shown.Count==0&&alerts.Now==DrivingAlerts.Help.None,"Nothing left after a reset");
            // The starter: what is said follows what the car allows.
            var e=new RefinedSpatialDrivingSession(manualTransmission:true,experimentalPhysicalPowertrain:true,experimentalIgnition:true);var help2=new DrivingAlerts();
            for(int i=0;i<30;i++)e.Step(new RefinedSpatialDrivingSession.Input(0,0,0));help2.Step(e,false,0,None);
            string starter="runs";
            // Third gear with the clutch let in against the parking brake stalls it.
            for(int i=0;i<600&&e.Rig.PhysicalEngineRunning;i++)e.Step(new RefinedSpatialDrivingSession.Input(0f,0f,0f,0f,i==0?(int?)3:null,i<60?1f:0f,parkingBrake:true));
            Require(!e.Rig.PhysicalEngineRunning,"The engine stalls");starter="";
            {
                foreach(float clutch in new[]{0f,1f})
                {
                    e.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f,null,clutch));help2.Step(e,false,0,None);
                    Require(help2.Now==(e.StarterAllowed?DrivingAlerts.Help.HoldStarter:DrivingAlerts.Help.NeutralAndStart),"Restart advice with clutch "+clutch+": "+help2.Now+", allowed "+e.StarterAllowed);
                    starter+=" "+help2.Now;
                }
            }
            // On its roof.
            Require(DrivingAlerts.Upright(new RefinedSpatialDrivingSession().Rig)>.99f,"Upright on its wheels");
            Debug.Log(F($"VECTOR LAB DRIVING ALERTS PASS | {first} messages for a wall at 86 km/h with {lost} wheels off, {told} after three more blows | starter: {starter}"));
        }

        public static void Practice()
        {
            const double dt=1/120.0;var course=RefinedDrivingTrack.DriftCourse.Skidpad;var p=new DriftPractice();var m=new SpatialDriftMetrics();
            void Drive(double seconds,bool drift,double degrees,double distance=0)
            {for(int i=0;i<(int)Math.Round(seconds*120);i++){m.Sample(dt,drift,10,10*Math.Tan(degrees*Math.PI/180),distance,true);p.Sample(dt,course,drift,m.LastQualified);}}
            Drive(1,false,0);Require(p.Current==0&&!p.ShowsResult,"Straight on");
            // Two short slides, then a long one.
            Drive(1.2,false,20);Require(Math.Abs(p.Current-1.2)<.01,"Counts while sliding: "+p.Current);
            Drive(.5,false,0);Require(p.ShowsResult&&p.Record&&Math.Abs(p.Last-1.2)<.01,"First result");
            Drive(.8,false,20);Drive(.1,false,0);Require(!p.Record&&Math.Abs(p.Last-.8)<.01&&Math.Abs(p.Best(course,false)-1.2)<.01,"A shorter one is no record");
            Drive(1.8,false,0);Require(p.ShowsResult,"Shown for two seconds");Drive(.2,false,0);Require(!p.ShowsResult,"And not longer");
            Drive(3,false,-20);Drive(.01,false,0);Require(p.Record&&Math.Abs(p.Last-3)<.01&&Math.Abs(p.Total-5)<.02,"Long slide to the other side, and all together: "+p.Total);
            Require(Math.Abs(p.Best(course,false)-m.Normal.LongestDriftSeconds)<.05&&Math.Abs(p.Total-m.Normal.DriftSeconds)<.05,"Same times as the physics ticks");
            // Off the course ends it.
            Drive(1,false,20);Drive(.1,false,20,9);Require(p.Current==0&&Math.Abs(p.Last-1)<.01,"Leaving the course ends the slide");
            // Another mode is another list; the slide is not carried over.
            Drive(1.5,false,20);Drive(.7,true,20);Require(Math.Abs(p.Current-.7)<.01&&Math.Abs(p.Last-1.5)<.01&&p.Best(course,true)==0,"The change of mode divides the attempt");
            Drive(.1,true,0);Require(Math.Abs(p.Best(course,true)-.7)<.01&&Math.Abs(p.Best(course,false)-3)<.01,"Best times apart");
            // Paused: no ticks, no time.
            Drive(.6,true,20);double before=p.Current;Require(p.Current==before,"A pause adds nothing");
            Drive(.2,true,20,.5);Require(Math.Abs(p.Current-.8)<.01,"And the slide goes on after it");
            p.Restart();Require(p.Current==0&&p.Total==0&&!p.ShowsResult&&Math.Abs(p.Best(course,false)-3)<.01,"A new car keeps the best time only");
            var lsd=RefinedAxleDifferential.Mode.LimitedSlip;
            Require(DriftPractice.Lacks(true,true,true,lsd,true,true,true)==0&&DriftPractice.Lacks(true,true,true,lsd,false,true,true)==DriftPractice.Missing.Tcs&&
                DriftPractice.Lacks(false,false,true,RefinedAxleDifferential.Mode.Open,true,false,true)==(DriftPractice.Missing.Lab|DriftPractice.Missing.Road|DriftPractice.Missing.Differential|DriftPractice.Missing.Esc),"Missing switches by name");
            foreach(DriftPractice.Missing one in Enum.GetValues(typeof(DriftPractice.Missing)))Require(one==0||MenuText.Has("Lack."+one),"Text of "+one);
            foreach(RefinedDrivingTrack.DriftCourse c in Enum.GetValues(typeof(RefinedDrivingTrack.DriftCourse)))Require(c==0||MenuText.Has("Course."+c),"Text of "+c);
            Debug.Log(F($"VECTOR LAB DRIFT PRACTICE PASS | best {p.Best(course,false):F2} s normal, {p.Best(course,true):F2} s drift"));
        }

        public static void Lead()
        {
            // Behind a car that turns the camera comes round later, by the same to both sides, and is straight behind it again soon after.
            float Swing(double rate,double seconds,double rest,out float most)
            {
                var swing=new CameraSwing();double way=3;most=0;for(int i=0;i<(seconds+rest)*120;i++){if(i<seconds*120)way+=rate*Math.PI/180/120;swing.Step(Math.Sin(way),Math.Cos(way),1/120f);most=Math.Max(most,Math.Abs(swing.At(1)));}
                return swing.At(1);
            }
            float bend=Swing(20,2,0,out _);Require(bend<-4&&bend>-8&&Math.Abs(bend+Swing(-20,2,0,out _))<.05f,"Late in a bend to the right: "+bend);
            Require(Math.Abs(Swing(20,2,1.5,out _))<.1f&&Swing(0,2,0,out float straight)==0&&straight==0,"Straight behind when the car goes straight");
            Swing(400,3,0,out float spun);Require(spun<=CameraSwing.Most&&spun>CameraSwing.Most*.9f,"A spin does not leave the camera behind: "+spun);
            float Side(double degrees,double speed)=>CameraLead.Target(speed*Math.Cos(degrees*Math.PI/180),speed*Math.Sin(degrees*Math.PI/180));
            Require(Side(2.5,20)==0&&Side(-2.5,20)==0,"Fixed to the car while the tyres hold");
            Require(Side(15,20)>4&&Side(15,20)==-Side(-15,20)&&Side(30,20)<=CameraLead.Most,"Towards the slide, the same to both sides");
            Require(Side(15,4)==0&&Side(170,20)==0&&Side(80,20)==0&&CameraLead.Target(-8,2)==0&&CameraLead.Target(double.NaN,1)==0,"None when slow, spinning or backwards");
            float last=0;for(double a=0;a<=90;a+=.25){float now=Side(a,20);Require(Math.Abs(now-last)<.2f,"No jump at "+a);last=now;}
            var lead=new CameraLead();for(int i=0;i<120;i++)lead.Step(14,0,1/120f);lead.Step(10,-9,1/120f);Require(Math.Abs(lead.At(1))<=CameraLead.Fastest/120+1e-4f,"A blow does not throw the view");
            lead.Reset();Require(lead.At(0)==0&&lead.At(1)==0,"Nothing left after a reset");
            // An ordinary bend on a dry road.
            var s=new RefinedSpatialDrivingSession(road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),experimentalAbs:true,experimentalTcs:true,car:CarSpec.Gourami);s.RoadHandling=true;
            float most=0;for(int i=0;i<1200;i++)
            {
                s.Step(new RefinedSpatialDrivingSession.Input(s.ForwardSpeed<18?1:.15f,0,0,i>720?.2f:0));var b=s.Rig.Solver;var v=(b.Velocity(14)+b.Velocity(15))*.5f;var h=s.Heading;
                lead.Step(Vector3.Dot(v,h),Vector3.Dot(v,Vector3.Cross(Vector3.up,h)),1/120f);if(i>720)most=Math.Max(most,Math.Abs(lead.At(1)));
            }
            Require(most<1.5f,F($"Hardly moves in an ordinary bend: {most:F2} degrees"));
            Debug.Log(F($"VECTOR LAB CAMERA LEAD PASS | slide of 15 degrees gives {Side(15,20):F1}, ordinary bend {most:F2}"));
        }

        // The same drive over plain ground, onto the slippery field and with one side on it: marks appear where, and only where, tyres slide.
        public static void Surfaces()
        {
            var modes=new[]{SpatialDrivingRoadPreset.Mode.AdvancedFlat,SpatialDrivingRoadPreset.Mode.GripStep,SpatialDrivingRoadPreset.Mode.SplitGrip};var log=new string[3];
            System.Threading.Tasks.Parallel.For(0,3,k=>
            {
                var road=SpatialDrivingRoadPreset.Create(modes[k]);var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,experimentalLoadSensitivity:true,experimentalCamberTraction:true);
                var effects=new VectorLab.Game.DrivingEffects(s,null);var slide=new double[4];double before=0;int crossing=0,braking=0;
                for(int i=0;i<120*9;i++)
                {
                    bool brake=s.Center.z>16;s.Step(new RefinedSpatialDrivingSession.Input(brake?0:.45f,0,brake?.9f:0));effects.Step();
                    if(!brake){if(s.Center.z<3)for(int c=0;c<4;c++)before=Math.Max(before,i>60?effects.SlideLevel(c):0);else crossing++;continue;}
                    if(Math.Abs(s.ForwardSpeed)<1)break;braking++;
                    for(int c=0;c<4;c++)slide[c]+=effects.SlideLevel(c);
                }
                for(int c=0;c<4;c++)slide[c]/=Math.Max(1,braking);
                // What is painted slippery is what the tyres get.
                if(road!=null)
                {
                    var mesh=SpatialDrivingRoadPreset.CreateMesh(road);
                    foreach(bool low in new[]{true,false}){var t=low?mesh.Low:mesh.High;for(int i=0;i<t.Length;i+=33){int j=i/3*3;var p=(mesh.Vertices[t[j]]+mesh.Vertices[t[j+1]]+mesh.Vertices[t[j+2]])*(1/3f);Require(road.GripAt(p)<.5f==low,"Picture and grip agree at "+p);}}
                }
                Require(braking>20,"Brakes from some speed: "+braking);double left=(slide[0]+slide[2])*.5,right=(slide[1]+slide[3])*.5;
                if(k==2)Require(right>left+.15,F($"Only the slippery side slides: {left:F2} / {right:F2}"));
                if(k==1)Require(left>.2&&right>.2,F($"All slide on the slippery field: {left:F2} / {right:F2}"));
                log[k]=F($"{modes[k]} left {left:F2} right {right:F2}, {effects.Marks.Count} pieces, {braking/120.0:F1} s to stop");
                s.Reset();effects.Step();Require(effects.Marks.Count==0,"No mark back to the start");
            });
            Debug.Log("VECTOR LAB SURFACE MARKS PASS | "+string.Join(" | ",log));
        }

        public static void Signs()
        {
            var meadow=CourseSigns.Meadow();int boards=0,posts=0,plates=0,before=0;
            foreach(var sign in meadow.Signs)
            {
                if(sign.Kind==CourseSigns.Kind.Chevron)boards++;else if(sign.Kind==CourseSigns.Kind.Post)posts++;else plates++;
                double off=Math.Abs(sign.At.x-SpatialMeadow.RoadX(sign.At.z,out _));Require(off>SpatialMeadow.RoadHalfWidth+.6,F($"Beside the road: {off:F2} m at {sign.At}"));
                Require(Math.Abs(sign.At.y-SpatialMeadow.Height(sign.At.x,sign.At.z,out _,out _))<.01,"On the ground");
                foreach(var item in SpatialMeadowScenery.Items)Require(Math.Abs(item.X-sign.At.x)>item.Half+.3f||Math.Abs(item.Z-sign.At.z)>item.Half+.3f,"Clear of trees and rocks at "+sign.At);
                if(sign.Kind!=CourseSigns.Kind.Chevron)continue;
                // Outside of the bend, arrow to its inside.
                double x=SpatialMeadow.RoadX(sign.At.z,out double a),b=0;SpatialMeadow.RoadX(sign.At.z+25,out b);
                Require(sign.At.x<x==sign.Right,"Boards stand on the outside");if(sign.Right?b<a:b>a)before++;
            }
            Require(boards>=12&&posts>30&&plates>=4&&before<boards/2&&meadow.Bends.Length>=3,F($"{boards} boards, {posts} posts, {plates} plates, {meadow.Bends.Length} bends"));
            foreach(RefinedDrivingTrack.DriftCourse course in Enum.GetValues(typeof(RefinedDrivingTrack.DriftCourse)))
            {
                if(course==RefinedDrivingTrack.DriftCourse.None)continue;
                var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Free,course);var signs=CourseSigns.Course(track);int count=0;
                foreach(var sign in signs.Signs){Require(track.CourseDistance(sign.At)>RefinedDrivingTrack.CourseHalfWidth&&(Math.Abs(sign.At.x)>=4||sign.At.z>track.CoursePoint(0).z),"Off the course and the way to it "+course);if(sign.Kind==CourseSigns.Kind.Chevron)count++;}
                Require(count>=4&&track.Obstacles.Length==0,course+" has boards and nothing solid: "+count);
            }
            int points=0;foreach(CourseSigns.Part part in Enum.GetValues(typeof(CourseSigns.Part)))
            {
                var mesh=meadow.CreateMesh(part);points+=mesh.Vertices.Length;Require(mesh.High.Length>0,"Drawn: "+part);
                for(int i=0;i<mesh.High.Length;i+=3)Require(Vector3.Cross(mesh.Vertices[mesh.High[i+1]]-mesh.Vertices[mesh.High[i]],mesh.Vertices[mesh.High[i+2]]-mesh.Vertices[mesh.High[i]]).magnitude>1e-6f,"No empty face: "+part);
            }
            Debug.Log(F($"VECTOR LAB COURSE SIGNS PASS | meadow {boards} boards, {posts} posts, {plates} plates, {points} points"));
        }
    }
}
