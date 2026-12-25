using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;
using Corner=VectorLab.Research.RefinedSuspensionSupport.Corner;

namespace VectorLab
{
    // The car of the game, driven through the manoeuvres of a road test. Every drive is a fixed list of
    // inputs per tick, so that it can be repeated and compared before and after a change.
    // What the numbers are compared with, and where that comes from: docs/realism-handling.ko.md.
    public static class RoadCarChecks
    {
        private const string Folder="Logs/ResearchHarness";
        private static readonly Corner[] Corners={Corner.FrontLeft,Corner.FrontRight,Corner.RearLeft,Corner.RearRight};
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Road car: "+message);}

        // As RefinedSkinPreview builds it for a new player: open axle, simple tyres and engine, ABS and TCS.
        // The ground is that of the runway, asphalt without an end: in a bend a car would soon stand in the grass.
        public static RefinedSpatialDrivingSession Create(RefinedSpatialRoad road=null,bool abs=true,bool tcs=true)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.Open,road??new RefinedSpatialRoad(new SpatialTerrain()),
                breakable:true,experimentalAbs:abs,experimentalTcs:tcs,car:CarSpec.Gourami);
            s.Powertrain.RoadManners=s.Powertrain.PedalLever=true;s.Powertrain.ReverseLimit=8;s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;
            return s;
        }
        public sealed class Drive
        {
            public readonly RefinedSpatialDrivingSession Car;
            public readonly List<string> Rows=new List<string>();
            public readonly string Name;
            public float LateralG,YawRate,Slide,Acceleration;public double Time=>Car.Ticks/120.0;
            private float sideG,alongG;private double headingBefore;
            public Drive(string name,RefinedSpatialDrivingSession car){Name=name;Car=car;headingBefore=Heading;}
            public float Speed=>Car.ForwardSpeed;
            public double Heading=>Math.Atan2(Car.Heading.x,Car.Heading.z)*180/Math.PI;
            public static double Turn(double from,double to)=>((to-from+540)%360+360)%360-180;
            // Steering is asked for as an angle of the front wheels; the limit of the car still applies.
            public void Angle(float degrees,float gas=0,float brake=0,float reverse=0)
            {
                float limit=RefinedDrivingHandling.RoadSteeringLimit(Car.ForwardSpeed,Car.Car.TireGrip,Car.Car.SteeringLock);
                Step(gas,brake,Mathf.Clamp(degrees/limit,-1,1),reverse);
            }
            public void Step(float gas=0,float brake=0,float steer=0,float reverse=0)
            {
                var from=Car.Center;var before=Car.Rig.Momentum();
                Car.Step(new RefinedSpatialDrivingSession.Input(gas,reverse,brake,steer));
                var h=Car.Heading;var right=new Vector3(h.z,0,-h.x);var push=(Car.Rig.Momentum()-before)*(120f/Car.Rig.TotalMass/9.81f);
                // Smoothed over about a tenth of a second, as an accelerometer in a car would be.
                sideG+=(Vector3.Dot(push,right)-sideG)*.08f;alongG+=(Vector3.Dot(push,h)-alongG)*.08f;LateralG=sideG;Acceleration=alongG;
                double turned=Turn(headingBefore,Heading);headingBefore=Heading;YawRate+=((float)turned*120-YawRate)*.15f;
                var move=Car.Center-from;Slide=Math.Abs(Speed)<1?0:Mathf.Atan2(Vector3.Dot(move,right),Vector3.Dot(move,h))*180/Mathf.PI;
                if(Car.Ticks%4!=0)return;
                var a=Car.Rig.Attitude();var l=Car.LastTick.MeanLoads;var p=Car.Powertrain;var c=Car.Center;
                Rows.Add(F($"{Time:F3},{gas:F2},{brake:F2},{Car.Steering:F2},{Speed*3.6:F2},{p.Gear},{p.EngineRpm:F0},{p.WheelTorque:F0},{Acceleration:F3},{LateralG:F3},{YawRate:F2},{Slide:F2},{a.RollDegrees:F2},{a.PitchDegrees:F2},{l.FrontLeft:F0},{l.FrontRight:F0},{l.RearLeft:F0},{l.RearRight:F0},{Slip(0):F3},{Slip(1):F3},{Slip(2):F3},{Slip(3):F3},{Car.LastTick.AbsInterventions},{Car.LastTick.TcsInterventions},{c.x:F2},{c.z:F2}"));
            }
            private double Slip(int i){double v=Math.Max(1,Math.Abs(Speed));return (Car.Rig.AngularSpeed(Corners[i])*RefinedUnsprungSuspension.Radius-Speed)/v;}
            public void Reach(float speed,float gas=1){int t=0;while(Speed<speed){Require(t++<120*60,Name+": reaches "+speed);Step(gas);}}
            // The straight, unhurried foot that keeps a speed: no throttle on and off.
            private float held;
            public float Hold(float speed){held=Mathf.Clamp(held+(speed-Speed)*.004f,0,.6f);return Mathf.Clamp(held+(speed-Speed)*.25f,0,1);}
            public void Save()
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllLines(Folder+"/road-car-"+Name+".csv",new[]{"seconds,gas,brake,steer_deg,speed_km_h,gear,rpm,wheel_torque_nm,along_g,side_g,yaw_deg_s,slide_deg,roll_deg,pitch_deg,load_fl_n,load_fr_n,load_rl_n,load_rr_n,slip_fl,slip_fr,slip_rl,slip_rr,abs,tcs,x_m,z_m"}.Concat(Rows));
            }
        }
        public sealed class Results
        {
            private readonly SortedDictionary<string,double> values=new SortedDictionary<string,double>(StringComparer.Ordinal);
            public double this[string key]{get{lock(values)return values[key];}set{lock(values)values[key]=value;}}
            public string Text(){lock(values)return string.Join("\n",values.Select(v=>F($"  {v.Key,-34} {v.Value:F3}")));}
            public void Save(string name){lock(values){Directory.CreateDirectory(Folder);File.WriteAllLines(Folder+"/"+name,new[]{"quantity,value"}.Concat(values.Select(v=>F($"{v.Key},{v.Value:F4}"))));}}
        }

        private static void Standing(Results r)
        {
            var d=new Drive("standing",Create());for(int i=0;i<600;i++)d.Step();
            var c=d.Car;var l=c.LastTick.MeanLoads;
            r["1 wheelbase m"]=((c.Rig.HubPosition(Corners[0])-c.Rig.HubPosition(Corners[2])).magnitude);
            r["1 track front m"]=(c.Rig.HubPosition(Corners[0])-c.Rig.HubPosition(Corners[1])).magnitude;
            r["1 track rear m"]=(c.Rig.HubPosition(Corners[2])-c.Rig.HubPosition(Corners[3])).magnitude;
            r["1 front load share"]=l.FrontFraction;r["1 right load share"]=l.RightFraction;
            r["1 loads / weight"]=l.Total/(c.Rig.TotalMass*9.81);
            // The middle of mass of the whole car, wheels included.
            var solver=c.Rig.Solver;double moment=0,mass=0;for(int i=0;i<c.Rig.Model.NodeCount;i++){double m=c.Rig.Model.Node(i).Mass;moment+=m*solver.Position(i).y;mass+=m;}
            foreach(var k in Corners){moment+=RefinedSpatialSuspension.WheelMass*c.Rig.HubPosition(k).y;mass+=RefinedSpatialSuspension.WheelMass;}
            r["1 centre of mass height m"]=moment/mass;
            float spring=c.Car.SpringRate,corner=c.Rig.SprungMass/4;r["1 body bounce Hz"]=Math.Sqrt(spring/corner)/(2*Math.PI);
            r["1 damping ratio"]=c.Car.Damping/(2*Math.Sqrt(spring*corner));
            // It stands still by itself, level.
            r["1 creep in 5 s m"]=Math.Sqrt(c.Center.x*c.Center.x+c.Center.z*c.Center.z);r["1 pitch deg"]=c.Rig.Attitude().PitchDegrees;r["1 roll deg"]=c.Rig.Attitude().RollDegrees;d.Save();
        }
        // Full lock at walking pace: the circle of the outer front wheel, as it is given for real cars.
        private static void Parking(Results r,int way)
        {
            {
                var d=new Drive(way>0?"parking-right":"parking-left",Create());d.Reach(1.8f,.12f);
                for(int i=0;i<360;i++)d.Step(d.Hold(1.8f),0,way);
                var outer=Corners[way>0?0:1];var inner=Corners[way>0?3:2];
                double from=d.Heading,turned=0,path=0,inside=0;var last=d.Car.Rig.HubPosition(outer);var lastIn=d.Car.Rig.HubPosition(inner);int t=0;
                while(turned<360)
                {
                    Require(t++<120*60,"Turns a whole circle");d.Step(d.Hold(1.8f),0,way);var at=d.Car.Rig.HubPosition(outer);path+=(at-last).magnitude;last=at;
                    at=d.Car.Rig.HubPosition(inner);inside+=(at-lastIn).magnitude;lastIn=at;turned+=Math.Abs(Drive.Turn(from,d.Heading));from=d.Heading;
                }
                string side=way>0?" right":" left";
                r["2 turning circle m"+side]=path/Math.PI;r["2 inner rear wheel circle m"+side]=inside/Math.PI;r["2 lock deg"+side]=Math.Abs(d.Car.Steering);d.Save();
            }
        }
        // Out of a side road with the foot down: the traction control must keep the tail in.
        private static void Junction(Results r)
        {
            var d=new Drive("junction",Create());d.Reach(3,.3f);for(int i=0;i<120;i++)d.Step(d.Hold(3),0,1);double tail=0;
            // Slowly, the middle of the car moves towards the inside of the bend; a tail that comes out moves it outwards.
            for(int i=0;i<600;i++){d.Step(1,0,1);tail=Math.Max(tail,-d.Slide);}
            r["2 junction floored tail out deg"]=tail;r["2 junction speed after 5 s"]=d.Speed;d.Save();
        }
        // Hands off: it goes on straight ahead.
        private static void Straight(Results r)
        {
            var s=new Drive("straight",Create());s.Reach(20,.6f);double heading=s.Heading;var start=s.Car.Center;for(int i=0;i<1200;i++)s.Step(s.Hold(20));
            r["2 drift in 200 m, m"]=Math.Abs(s.Car.Center.x-start.x);r["2 heading change deg"]=Math.Abs(Drive.Turn(heading,s.Heading));s.Save();
        }
        // Slowing with the foot off, at the speeds of a coastdown. In gear.
        private static void Coasting(Results r)
        {
            var d=new Drive("coasting",Create());d.Reach(38);for(int i=0;i<120;i++)d.Step();
            foreach(int kmh in new[]{120,100,80,60,40,20,10})
            {
                while(d.Speed*3.6>kmh+2)d.Step();float v=d.Speed;double t=d.Time;while(d.Speed*3.6>kmh-2)d.Step();
                r[F($"3 coasting at {kmh:000} km/h m/s2")]=(v-d.Speed)/(d.Time-t);
            }
            while(d.Speed>.05f)d.Step();var at=d.Car.Center;for(int i=0;i<240;i++)d.Step();r["3 moves after stop m"]=(d.Car.Center-at).magnitude;d.Save();
            // Out of gear only tyres and air are left, which is what a coastdown measures.
            d=new Drive("coasting-neutral",Create());d.Reach(29);d.Car.Powertrain.Select(RefinedDrivingPowertrain.GearLever.Neutral,d.Speed);
            foreach(int kmh in new[]{80,40}){while(d.Speed*3.6>kmh+2)d.Step();float v=d.Speed;double t=d.Time;while(d.Speed*3.6>kmh-2)d.Step();r[F($"3 neutral at {kmh:000} km/h m/s2")]=(v-d.Speed)/(d.Time-t);}
            d.Save();
        }
        private static void Acceleration(Results r)
        {
            var d=new Drive("acceleration",Create());for(int i=0;i<60;i++)d.Step(0,1);double start=d.Time;float z=d.Car.Center.z;int gear=1,shifts=0;double most=0,rpm=0;bool quarter=false;
            double Passed(double kmh){while(d.Speed*3.6<kmh){Require(d.Time<90,"Reaches "+kmh);One();}return d.Time-start;}
            void One()
            {
                rpm=d.Car.Powertrain.EngineRpm;d.Step(1);int g=d.Car.Powertrain.Gear;most=Math.Max(most,d.Acceleration);
                if(g>gear){r[F($"4 shift {gear}-{g} at km/h")]=d.Speed*3.6;r[F($"4 shift {gear}-{g} at rpm")]=rpm;shifts++;}gear=g;
                if(!quarter&&d.Car.Center.z-z>=402.3f){quarter=true;r["4 quarter mile s"]=d.Time-start;r["4 quarter mile km/h"]=d.Speed*3.6;}
            }
            foreach(double kmh in new[]{50,80,96.56,100,120,160,200})r[F($"4 0-{kmh:000.##} km/h s")]=Passed(kmh);
            r["4 most g"]=most;d.Save();
        }
        private static void Overtaking(Results r)
        {
            // From a steady 80 floored to 120, the gearbox chooses.
            var d=new Drive("overtaking",Create());d.Reach(22.2f,.5f);for(int i=0;i<600;i++)d.Step(d.Hold(22.2f));
            r["4 cruising at 80 gear"]=d.Car.Powertrain.Gear;r["4 cruising at 80 rpm"]=d.Car.Powertrain.EngineRpm;double t=d.Time;double first=-1;
            while(d.Speed*3.6<120){d.Step(1);if(first<0&&d.Acceleration>.2f)first=d.Time-t;}r["4 80-120 km/h s"]=d.Time-t;r["4 kickdown answer s"]=first;d.Save();
            // A steady foot of a third: at which speeds it changes, and whether it hunts.
            d=new Drive("gentle",Create());int ups=0,downs=0,gear=1;
            for(int i=0;i<120*40;i++){d.Step(.3f);int g=d.Car.Powertrain.Gear;if(g>gear){ups++;r[F($"4 gentle shift {gear}-{g} km/h")]=d.Speed*3.6;}else if(g<gear)downs++;gear=g;}
            r["4 gentle downs"]=downs;d.Save();
        }
        private static void Braking(Results r,bool abs)
        {
            {
                string n=abs?"":" no ABS";var d=new Drive(abs?"braking":"braking-no-abs",Create(abs:abs));d.Reach(28.2f);while(d.Speed>27.78f)d.Step();
                var at=d.Car.Center;double t=d.Time;double heading=d.Heading,dive=0;double level=0;double rise=-1,mean=0;var from=at;double a80=0,a10=0;double most=0;
                while(d.Speed>.1f)
                {
                    float before=d.Speed;d.Step(0,1);most=Math.Max(most,-d.Acceleration);dive=Math.Max(dive,Math.Abs(d.Car.Rig.Attitude().PitchDegrees-level));if(rise<0&&-d.Acceleration>.6)rise=d.Time-t;
                    if(before>22.22f&&d.Speed<=22.22f)a80=(d.Car.Center-at).magnitude;if(before>2.778f&&d.Speed<=2.778f)a10=(d.Car.Center-at).magnitude;
                }
                mean=(22.22*22.22-2.778*2.778)/(2*(a10-a80));
                r["5 stop from 100 m"+n]=(d.Car.Center-at).magnitude;r["5 mean deceleration m/s2"+n]=mean;r["5 most g"+n]=most;r["5 dive deg"+n]=dive;r["5 turned deg"+n]=Math.Abs(Drive.Turn(heading,d.Heading));r["5 to 0.6 g s"+n]=rise;
                // It comes to rest without rocking back and forth.
                double back=0;for(int i=0;i<120;i++){d.Step(0,1);back=Math.Min(back,d.Speed);}r["5 rolls back m/s"+n]=-back;d.Save();
            }
            if(!abs)return;
            var g=new Drive("braking-gentle",Create());g.Reach(27.78f);double b=g.Time;float v=g.Speed;while(g.Speed>14)g.Step(0,.3f);r["5 a third of the pedal m/s2"]=(v-g.Speed)/(g.Time-b);g.Save();
        }
        // A steady speed and more and more steering: what a skid pad tells.
        private static void Cornering(Results r,float speed)
        {
            {
                string n=F($" at {speed*3.6:000}");var d=new Drive("cornering-"+F($"{speed*3.6:000}"),Create());d.Reach(speed);for(int i=0;i<360;i++)d.Step(d.Hold(speed));
                double roll=d.Car.Rig.Attitude().RollDegrees;var g=new List<(double side,double steer,double roll,double slide)>();double wheelbase=(d.Car.Rig.HubPosition(Corners[0])-d.Car.Rig.HubPosition(Corners[2])).magnitude;
                double Curve()=>Math.Abs(d.YawRate)*Math.PI/180*d.Speed/9.81;
                double top=0,slideTop=0;
                // Slowly, by half a degree a second.
                for(float angle=0;angle<16&&d.Speed>speed*.8f;angle+=.5f/120)
                {
                    float limit=RefinedDrivingHandling.RoadSteeringLimit(d.Speed,d.Car.Car.TireGrip);if(angle>limit)break;
                    d.Angle(angle,d.Hold(speed));top=Math.Max(top,Curve());slideTop=Math.Max(slideTop,Math.Abs(d.Slide));
                    g.Add((Curve(),angle-wheelbase*Curve()*9.81/(d.Speed*d.Speed)*180/Math.PI,Math.Abs(d.Car.Rig.Attitude().RollDegrees-roll),Math.Abs(d.Slide)));
                }
                var use=g.Where(x=>x.side>.1&&x.side<.4).ToArray();
                double Slope(Func<(double side,double steer,double roll,double slide),double> f){double mx=use.Average(x=>x.side),my=use.Average(f);return use.Sum(x=>(x.side-mx)*(f(x)-my))/use.Sum(x=>(x.side-mx)*(x.side-mx));}
                r["6 understeer deg/g"+n]=Slope(x=>x.steer);r["6 roll deg/g"+n]=Slope(x=>x.roll);r["6 most g"+n]=top;r["6 most body slide deg"+n]=slideTop;
                // On at full lock: it runs wide and does not turn round.
                double grip=0;for(int i=0;i<360;i++){d.Step(d.Hold(speed),0,1);if(i>180)grip+=Curve()/179;slideTop=Math.Max(slideTop,Math.Abs(d.Slide));}
                r["6 full lock g"+n]=grip;r["6 full lock slide deg"+n]=slideTop;
                // Lift off in the bend, then full throttle in the bend.
                for(int i=0;i<180;i++)d.Step(0,0,1);double lift=0;for(int i=0;i<60;i++){d.Step(0,0,1);lift=Math.Max(lift,Math.Abs(d.Slide));}r["6 lift off slide deg"+n]=lift;
                double power=0;for(int i=0;i<240;i++){d.Step(1,0,1);power=Math.Max(power,Math.Abs(d.Slide));}r["6 full throttle slide deg"+n]=power;d.Save();
            }
        }
        // FMVSS 126: a sine with a dwell at 80 km/h, 0.7 Hz, the foot off. The steering is given to the front wheels.
        private static float SteeringUnit()
        {
            // The angle for 0.3 g; amplitudes are multiples of it.
            var d=new Drive("steer-unit",Create());d.Reach(22.4f);
            for(float a=0;a<8;a+=.8f/120){d.Angle(a,d.Hold(22.22f));if(Math.Abs(d.YawRate)*Math.PI/180*d.Speed/9.81>=.3)return a;}
            throw new InvalidOperationException("Road car: finds the steering for 0.3 g");
        }
        private static void LaneChange(Results r,float unit,float times,int way)
        {
            {
                var d=new Drive(F($"lane-change-{times}-{(way>0?"right":"left")}"),Create());d.Reach(23f);while(d.Speed>22.22f)d.Step();
                double t0=d.Time;var start=d.Car.Center;var h=d.Car.Heading;var side=new Vector3(h.z,0,-h.x);double end=1/.7+.5,first=0,after=0,later=0,wide=0,slide=0;double peak=0;bool measured=false;
                while(d.Time-t0<end+3)
                {
                    double t=d.Time-t0,phase=t*.7,wave;
                    if(phase<.75)wave=Math.Sin(2*Math.PI*phase);else if(t<.75/.7+.5)wave=-1;else if(t<end)wave=Math.Sin(2*Math.PI*(t-.5)*.7);else wave=0;
                    // Past the limit of the keyboard steering: the angle that the driver aid allows is what the player can get.
                    d.Angle((float)(way*unit*times*wave));
                    double now=d.Time-t0;if(now>.5/.7&&now<end)first=Math.Max(first,Math.Abs(d.YawRate));
                    if(!measured&&now>=1.07){measured=true;wide=Math.Abs(Vector3.Dot(d.Car.Center-start,side));}
                    if(now>=end+1&&after==0)after=Math.Abs(d.YawRate);if(now>=end+1.75&&later==0)later=Math.Abs(d.YawRate);slide=Math.Max(slide,Math.Abs(d.Slide));peak=Math.Max(peak,Math.Abs(d.LateralG));
                }
                string n=F($" {times:0.0}A {(way>0?"right":"left")}");
                r["7 yaw left after 1 s"+n]=after/first;r["7 yaw left after 1.75 s"+n]=later/first;r["7 moved aside at 1.07 s m"+n]=wide;r["7 most slide deg"+n]=slide;r["7 most g"+n]=peak;d.Save();
            }
        }
        private static void StepSteer(Results r,float unit)
        {
            r["7 steering for 0.3 g deg"]=unit;
            // How fast the car answers a turn of the wheel: from half of the steering to 90 per cent of the yaw.
            {
                var d=new Drive("step-steer",Create());d.Reach(22.4f);for(int i=0;i<240;i++)d.Step(d.Hold(22.22f));var yaw=new List<double>();var steer=new List<double>();float target=unit*1.33f;
                for(int i=0;i<360;i++){d.Angle(target,d.Hold(22.22f));yaw.Add(Math.Abs(d.YawRate));steer.Add(d.Car.Steering);}
                double steady=yaw.Skip(240).Average();int half=steer.FindIndex(x=>x>=target*.5f),ninety=yaw.FindIndex(x=>x>=steady*.9);
                r["7 yaw answer s"]=(ninety-half)/120.0;r["7 yaw overshoot"]=yaw.Max()/steady-1;d.Save();
            }
        }
        // Braking in a bend: it still steers, and does not turn round.
        private static void BrakingInABend(Results r,float brake)
        {
            {
                string n=brake<1?" lightly":" hard";var d=new Drive("bend-braking"+n.Replace(' ','-'),Create());d.Reach(22.4f);float angle=0;
                while(Math.Abs(d.YawRate)*Math.PI/180*d.Speed/9.81<.5&&angle<9){angle+=1f/120;d.Angle(angle,d.Hold(22.22f));}
                for(int i=0;i<120;i++)d.Angle(angle,d.Hold(22.22f));
                double yaw=Math.Abs(d.YawRate),slide=0,most=0,v=d.Speed,curve=yaw/v;var at=d.Car.Center;double t=d.Time;double sum=0;int count=0;
                while(d.Speed>3){d.Angle(angle,0,brake);slide=Math.Max(slide,Math.Abs(d.Slide));most=Math.Max(most,Math.Sqrt(d.LateralG*d.LateralG+d.Acceleration*d.Acceleration));if(d.Speed>8){sum+=Math.Abs(d.YawRate)/d.Speed/curve;count++;}}
                r["8 stops in s"+n]=d.Time-t;r["8 most slide deg"+n]=slide;r["8 most combined g"+n]=most;r["8 curve kept"+n]=sum/count;r["8 deceleration m/s2"+n]=(v-3)/(d.Time-t);d.Save();
            }
        }
        // One side on asphalt, the other on ice: the brakes must not throw the car round.
        private static void SplitGrip(Results r)
        {
            var road=new Func<RefinedSpatialRoad>(()=>new RefinedSpatialRoad(gripLayout:RefinedSpatialRoad.GripLayout.SplitX,alternateGrip:.3f,gripBlendWidth:0,useClosestPointContact:false));
            foreach(bool abs in new[]{true,false})
            {
                string n=abs?"":" no ABS";var d=new Drive("split-braking"+(abs?"":"-no-abs"),Create(road(),abs));Reach(d,14);
                double heading=d.Heading,t=d.Time;float v=d.Speed;double turned=0,slide=0;float load=0;
                while(d.Speed>.5f&&d.Time-t<12){d.Angle(Mathf.Clamp((float)(-Drive.Turn(heading,d.Heading)*1.2-d.YawRate*.25-(d.Car.Center.x)*.5),-12,12),0,1);turned=Math.Max(turned,Math.Abs(Drive.Turn(heading,d.Heading)));slide=Math.Max(slide,Math.Abs(d.Slide));load=Math.Max(load,d.Car.LastTick.MeanLoads.Total);}
                r["9 split braking m/s2"+n]=(v-.5)/(d.Time-t);r["9 split most turned deg"+n]=turned;r["9 split aside m"+n]=Math.Abs(d.Car.Center.x);d.Save();
            }
            // The even surfaces for comparison, k of 1 and .3.
            foreach(float grip in new[]{1f,.3f}){var d=new Drive("even-braking-"+F($"{grip}"),Create(new RefinedSpatialRoad(grip:grip)));Reach(d,14);double t=d.Time;float v=d.Speed;while(d.Speed>.5f)d.Step(0,1);r[F($"9 even {grip:F1} braking m/s2")]=(v-.5)/(d.Time-t);d.Save();}
            foreach(bool tcs in new[]{true,false})
            {
                string n=tcs?"":" no TCS";var d=new Drive("split-start"+(tcs?"":"-no-tcs"),Create(road(),true,tcs));double heading=d.Heading,turned=0,spin=0;
                for(int i=0;i<480;i++){d.Step(1);turned=Math.Max(turned,Math.Abs(Drive.Turn(heading,d.Heading)));for(int k=2;k<4;k++)spin=Math.Max(spin,d.Car.Rig.AngularSpeed(Corners[k])*RefinedUnsprungSuspension.Radius-d.Speed);}
                r["9 split start m/s after 4 s"+n]=d.Speed;r["9 split start turned deg"+n]=turned;r["9 split wheel spin m/s"+n]=spin;d.Save();
            }
            // Gently up to speed, held in the lane by the driver.
            void Reach(Drive d,float speed){int t=0;while(d.Speed<speed){Require(t++<120*60,d.Name+" reaches "+speed);d.Angle(Mathf.Clamp((float)(-d.Heading*1.2-d.YawRate*.2-d.Car.Center.x*.8),-8,8),.35f);}}
        }
        // The same inputs per tick through pictures at 30, 60 and 120 a second: the drive must be the same to the last bit.
        private static ulong Pictures(int perSecond,out int ticks,out double lateMost,out int dropped,double hitch=0)
        {
            var s=Create();var clock=new FixedTickClock(120);ulong hash=1469598103934665603;ticks=0;lateMost=0;double lost=0;const int total=120*12;int picture=0;
            void Mix(float x){hash=(hash^BitConverter.ToUInt32(BitConverter.GetBytes(x),0))*1099511628211;}
            while(ticks<total)
            {
                picture++;lost+=clock.Advance(1.0/perSecond+(picture==perSecond*5?hitch:0),1,16);
                while(clock.HasTick&&ticks<total)
                {
                    double t=ticks/120.0;float gas=t<5?1:t<7?.3f:0,brake=t>=8.5&&t<11?1:0,steer=t>=5&&t<6?.6f:t>=6&&t<7?-.6f:t>=9&&t<10?.4f:0;
                    s.Step(new RefinedSpatialDrivingSession.Input(gas,0,brake,steer));clock.ConsumeTick();ticks++;
                }
                lateMost=Math.Max(lateMost,clock.PendingSeconds);
            }
            for(int i=0;i<s.Rig.Solver.NodeCount;i++){var p=s.Rig.Solver.Position(i);Mix(p.x);Mix(p.y);Mix(p.z);}
            foreach(var c in Corners)Mix((float)s.Rig.AngularSpeed(c));Mix(s.ForwardSpeed);Mix(s.Powertrain.Gear);dropped=(int)Math.Round(lost*120);return hash;
        }
        public static void PictureRates()
        {
            var rates=new[]{30,60,120,144};var hash=new ulong[rates.Length+1];var late=new double[rates.Length+1];var lost=new int[rates.Length+1];
            Parallel.For(0,hash.Length,new ParallelOptions{MaxDegreeOfParallelism=4},i=>hash[i]=Pictures(i<rates.Length?rates[i]:60,out _,out late[i],out lost[i],i<rates.Length?0:.1));
            for(int i=0;i<hash.Length;i++)Require(hash[i]==hash[0]&&lost[i]==0,F($"The same drive at every picture rate: {i}, lost {lost[i]} ticks"));
            Debug.Log("VECTOR LAB PICTURE RATES PASS | "+string.Join(" | ",rates.Select((x,i)=>F($"{x} fps {hash[i]:x8} waits {late[i]*1000:F1} ms")))+" | also after a hitch of 0.1 s");
        }
        private static Results Measure()
        {
            // Long drives first, six at a time.
            var r=new Results();var unit=new Lazy<float>(SteeringUnit);
            var drives=new List<Action>{()=>Cornering(r,33.3f),()=>Cornering(r,22.22f),()=>Coasting(r),()=>Overtaking(r),()=>Parking(r,1),()=>Parking(r,-1),()=>Acceleration(r),()=>SplitGrip(r),
                ()=>Straight(r),()=>Junction(r),()=>StepSteer(r,unit.Value),()=>Braking(r,true),()=>Braking(r,false),()=>BrakingInABend(r,.3f),()=>BrakingInABend(r,1),()=>Standing(r)};
            foreach(float times in new[]{1.5f,3,5,6.5f})foreach(int way in new[]{1,-1})drives.Add(()=>LaneChange(r,unit.Value,times,way));
            Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(drives,System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering),new ParallelOptions{MaxDegreeOfParallelism=6},a=>a());
            r.Save("road-car-summary.csv");return r;
        }
        // Published values of a comparable car, a BMW 740i (F01, six gears, rear drive), with the room given to each before
        // the car was changed, and the rules for road cars. Sources: docs/realism-handling.ko.md.
        public static void Run()
        {
            var r=Measure();Debug.Log("ROAD CAR\n"+r.Text());
            void Within(string key,double low,double high)=>Require(r[key]>=low&&r[key]<=high,F($"{key} is {r[key]:F3}, wanted {low:F3} to {high:F3}"));
            // Stands level, carried by four wheels.
            Within("1 loads / weight",.999,1.001);Within("1 creep in 5 s m",0,.01);Within("1 pitch deg",-.5,.5);Within("1 roll deg",-.1,.1);
            // 12.2 m, with a tenth of room: the body is 7.5 per cent longer between the axles.
            foreach(var side in new[]{" left"," right"})Within("2 turning circle m"+side,11,12.2*1.1);
            Within("2 heading change deg",0,.2);Within("2 junction floored tail out deg",0,8);
            // Tyres that roll: .007 to .014 of the weight once the air is taken off.
            Require(Math.Abs((r["3 neutral at 040 km/h m/s2"]-.5*1.2*CarSpec.Gourami.DragArea/CarSpec.Gourami.Mass*11.11*11.11)/9.81-.0105)<=.0035,"Rolls like a tyre: "+r["3 neutral at 040 km/h m/s2"]);
            // Foot off, it slows less from 80 than from 120 and does not stay in the gear it was floored in.
            Within("3 coasting at 080 km/h m/s2",.25,r["3 coasting at 120 km/h m/s2"]);Within("3 coasting at 120 km/h m/s2",.3,.6);Within("3 moves after stop m",0,.05);
            Within("4 0-100 km/h s",5.9*.9,5.9*1.1);Within("4 quarter mile s",14*.95,14*1.05);Within("4 quarter mile km/h",101.5*1.609344*.97,101.5*1.609344*1.03);Within("4 gentle downs",0,0);
            // The law asks for 70 m; the band keeps what the car does now. Not the distance of the same car on a real road.
            Within("5 stop from 100 m",35,41);Within("5 turned deg",0,.5);Within("5 rolls back m/s",0,.1);Require(r["5 stop from 100 m"]<r["5 stop from 100 m no ABS"]*1.05,"ABS costs little on a dry road");
            foreach(var n in new[]{" at 080"," at 120"})
            {
                // Runs wide first and stays that way whatever the foot does.
                Within("6 understeer deg/g"+n,1,4.4);Within("6 full lock g"+n,.75,1);Within("6 roll deg/g"+n,2,7);
                foreach(var k in new[]{"6 full lock slide deg","6 lift off slide deg","6 full throttle slide deg"})Within(k+n,0,8);
            }
            // FMVSS 126, passed here without a stability control.
            foreach(var way in new[]{" left"," right"})
            {
                foreach(var a in new[]{" 1.5A"," 3.0A"," 5.0A"," 6.5A"}){Within("7 yaw left after 1 s"+a+way,0,.35);Within("7 yaw left after 1.75 s"+a+way,0,.2);}
                foreach(var a in new[]{" 5.0A"," 6.5A"})Within("7 moved aside at 1.07 s m"+a+way,1.83,4);
            }
            foreach(var n in new[]{" lightly"," hard"})Within("8 most slide deg"+n,0,8);Within("8 deceleration m/s2 hard",7,11);
            // Half on ice: between the two even surfaces, and the driver keeps it in the lane.
            Within("9 split braking m/s2",r["9 even 0.3 braking m/s2"],r["9 even 1.0 braking m/s2"]);Within("9 split most turned deg",0,10);Within("9 split aside m",0,.5);
            Within("9 split wheel spin m/s",0,1.5);Within("9 split start turned deg",0,5);
            Debug.Log(F($"VECTOR LAB ROAD CAR PASS | circle {r["2 turning circle m right"]:F1} m | 0-100 {r["4 0-100 km/h s"]:F2} s | 400 m {r["4 quarter mile s"]:F1} s | stop {r["5 stop from 100 m"]:F1} m | {r["6 full lock g at 080"]:F2} g, {r["6 understeer deg/g at 080"]:F1} deg/g"));
        }
    }
}
