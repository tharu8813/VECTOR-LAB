using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The cars drive differently, each like the kind of car it is, and none is unstable.
    public static class CarSpecChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Cars: "+message);}
        private static double Heading(RefinedSpatialDrivingSession s)=>Math.Atan2(s.Heading.x,s.Heading.z)*180/Math.PI;
        private static double Turn(double from,double to)=>((to-from+540)%360+360)%360-180;
        private static RefinedSpatialDrivingSession Create(CarSpec car,bool physical=false,bool tcs=true)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,experimentalAbs:true,experimentalTcs:tcs,
                experimentalPhysicalPowertrain:physical,car:car);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;return s;
        }
        private static void Step(RefinedSpatialDrivingSession s,float gas,float brake=0,float steer=0)=>s.Step(new RefinedSpatialDrivingSession.Input(gas,0,brake,steer));
        private struct Run1 { public double To100,Top,Distance; public int Shifts; public string Text; }
        // From standstill, floored, for the length of the runway.
        private static Run1 Accelerate(CarSpec car,bool physical,bool tcs)
        {
            var s=Create(car,physical,tcs);for(int i=0;i<120;i++)Step(s,0,1);
            var r=new Run1();int gear=1;float z=s.Center.z;double heading=Heading(s);
            for(int t=1;t<=120*40;t++)
            {
                Step(s,1);if(s.Powertrain.Gear!=gear){r.Shifts++;gear=s.Powertrain.Gear;}
                if(r.To100==0&&s.ForwardSpeed>=27.78f)r.To100=t/120.0;
                r.Top=Math.Max(r.Top,s.ForwardSpeed);
            }
            r.Distance=s.Center.z-z;
            Require(Math.Abs(Turn(heading,Heading(s)))<3,car.Name+" runs straight");
            Require(s.Rig.BrokenGuideCount==0&&s.Rig.DetachedWheelCount==0,car.Name+" stays whole");
            r.Text=FormattableString.Invariant($"{car.Name}{(physical?" clutch":"")}{(tcs?"":" no TCS")} 0-100 {r.To100:F1} s top {r.Top*3.6:F0} km/h gear {gear} shifts {r.Shifts}");
            return r;
        }
        // Gentle driving: changes up early and does not hunt between gears.
        private static string Gentle(CarSpec car)
        {
            var s=Create(car);int gear=1,ups=0,downs=0;double most=0;
            for(int t=0;t<120*30;t++)
            {
                Step(s,s.ForwardSpeed<16.7f?.35f:.12f);int now=s.Powertrain.Gear;
                if(now>gear)ups++;else if(now<gear)downs++;gear=now;if(t>120*20)most=Math.Max(most,s.Powertrain.EngineRpm);
            }
            Require(downs<=1&&ups<=6,car.Name+" does not hunt: "+ups+" up, "+downs+" down");
            return FormattableString.Invariant($"{car.Name} at {s.ForwardSpeed*3.6:F0} km/h gear {gear}, {most:F0} rpm");
        }
        private static string Steering(CarSpec car,float speed,out double roll,out double grip,bool advanced=false)
        {
            var s=advanced?SpatialBenchmarkPlan.CreateAdvancedSession(car:car):Create(car);s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;int t=0;while(s.ForwardSpeed<speed){Require(t++<120*60,"Reach "+speed);Step(s,1);}
            void Hold(float steer,int ticks){for(int i=0;i<ticks;i++)Step(s,s.ForwardSpeed<speed?1:0,0,steer);}
            double level=s.Rig.Attitude().RollDegrees;Hold(1,240);double a=Heading(s);roll=0;
            for(int i=0;i<60;i++){Hold(1,1);roll=Math.Max(roll,Math.Abs(s.Rig.Attitude().RollDegrees-level));}
            double yaw=Math.Abs(Turn(a,Heading(s)))*2;grip=yaw*Math.PI/180*s.ForwardSpeed/9.81;
            Hold(-1,120);Hold(0,300);a=Heading(s);Hold(0,30);double after=Math.Abs(Turn(a,Heading(s)))*4;
            Require(after<1.2,car.Name+" settles after a reversal at "+speed+": "+after+" deg/s");
            Require(grip>.3&&grip<1&&roll<8,car.Name+" corners: "+grip+" g, "+roll+" deg");
            Require(s.Rig.BrokenGuideCount==0&&s.Rig.DetachedWheelCount==0,car.Name+" whole after steering");
            var from=s.Center;float v=s.ForwardSpeed;double heading=Heading(s);t=0;
            while(s.ForwardSpeed>.5f){Require(t++<120*20,"Stops");Step(s,0,1);}
            float distance=(s.Center-from).magnitude;
            Require(distance<v*v/(2*9.81f*.6f)&&Math.Abs(Turn(heading,Heading(s)))<2.5,car.Name+" stops straight from "+v+" in "+distance);
            return FormattableString.Invariant($"{car.Name} {speed:F0} m/s {grip:F2} g roll {roll:F1} deg, stop {distance:F0} m from {v:F0} m/s");
        }
        // Without traction control the strong engine spins the wheels; with it they hold.
        private static string Launch()
        {
            var text="";
            foreach(bool tcs in new[]{true,false})
            {
                var s=Create(CarSpec.Gourami,false,tcs);for(int i=0;i<60;i++)Step(s,0,1);int spin=0;
                for(int t=0;t<360;t++){Step(s,1);if(s.Rig.AngularSpeed(RefinedSuspensionSupport.Corner.RearLeft)*RefinedUnsprungSuspension.Radius>s.ForwardSpeed+3)spin++;}
                Require(tcs?spin<6:spin>60&&spin<360,"Wheelspin at launch, traction control "+tcs+": "+spin+" ticks");
                text+=FormattableString.Invariant($"{(tcs?"spin":"/")} {spin/120.0:F1} s ");
            }
            return text;
        }
        // The shared frame dents alike whichever car wears it.
        private static float Crash(CarSpec car)
        {
            var box=new StaticBoxContact(new Vector3(-3,0,40),new Vector3(3,2,41));
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:new[]{box},car:car);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;var model=s.Rig.Model;
            for(int t=0;t<120*12&&s.Center.z<36.5f;t++)Step(s,s.ForwardSpeed<10?1:0);
            for(int t=0;t<240;t++)Step(s,0,1);
            float dent=0;
            for(int i=0;i<43;i++)for(int j=0;j<i;j++)
                dent=Math.Max(dent,Math.Abs((s.Rig.Solver.Position(i)-s.Rig.Solver.Position(j)).magnitude-(model.Node(i).Position-model.Node(j).Position).magnitude));
            return dent;
        }
        public static void Run()
        {
            CarSpec a=CarSpec.Sedan,b=CarSpec.Gourami;
            Require(CarSpec.For("Gourami")==b&&CarSpec.For("Sedan")!=a&&CarSpec.For("")==a,"Found by name");
            Require(Math.Abs(b.PeakPower-245000)<2000&&b.PeakTorque==520&&a.PeakTorque==180,"Engines as written: "+b.PeakPower);
            foreach(var car in new[]{a,b})for(int g=2;g<=car.Gears;g++)Require(car.Ratio(g)<car.Ratio(g-1),"Gears in order");
            var o=new string[7];var r=new Run1[6];double rollA=0,rollB=0,x;float dentA=0,dentB=0;
            Parallel.Invoke(()=>r[0]=Accelerate(a,false,true),()=>r[1]=Accelerate(b,false,true),()=>r[2]=Accelerate(b,true,true),()=>r[3]=Accelerate(b,false,false),
                ()=>o[0]=Gentle(a),()=>o[1]=Gentle(b),()=>o[2]=Steering(a,25,out rollA,out x),()=>o[3]=Steering(b,25,out rollB,out x),()=>o[4]=Steering(b,55,out _,out x),
                ()=>o[5]=Steering(b,40,out _,out _,true),()=>o[6]=Launch(),
                ()=>dentA=Crash(a),()=>dentB=Crash(b));
            string text=string.Join(" | ",r[0].Text,r[1].Text,r[2].Text,r[3].Text,o[0],o[1],o[2],o[3],o[4],o[5],o[6])+FormattableString.Invariant($" | dent {dentA*100:F0} / {dentB*100:F0} cm");
            Debug.Log("CARS "+text);
            Require(r[1].To100>5&&r[1].To100<6.8,"Gourami 0-100 like a big turbo six: "+r[1].To100);
            Require(r[0].To100>r[1].To100+2,"Slower sedan: "+r[0].To100);
            Require(Math.Abs(r[2].To100-r[1].To100)<1.5,"The clutch model gives the same car: "+r[2].To100);
            Require(r[1].Shifts<=5&&r[3].Shifts<=8&&r[1].Top>60,"Pulls to a high speed");
            Require(rollB>rollA,"Softer springs lean more: "+rollA+" / "+rollB);
            Require(dentA>.05f&&Math.Abs(dentB-dentA)<.3f*dentA,"Same frame, same dents: "+dentA+" / "+dentB);
            Debug.Log("VECTOR LAB CARS PASS | "+text);
        }
    }
}
