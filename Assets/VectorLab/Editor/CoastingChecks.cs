using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Letting go of the pedals: the car slows down and stands still.
    public static class CoastingChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        public static RefinedSpatialDrivingSession Car(RefinedDrivingTrack.Mode mode,bool lsd=false,CarSpec car=null)
        {
            bool open=mode==RefinedDrivingTrack.Mode.Runway||mode==RefinedDrivingTrack.Mode.Meadow||mode==RefinedDrivingTrack.Mode.City;
            var s=new RefinedSpatialDrivingSession(lsd?RefinedAxleDifferential.Mode.LimitedSlip:RefinedAxleDifferential.Mode.Open,road:open?new RefinedDrivingTrack(mode).CreateRoad():null,
                breakable:true,experimentalAbs:true,experimentalTcs:true,car:car??CarSpec.Gourami);
            s.Powertrain.RoadManners=s.Powertrain.PedalLever=true;
            if(open){s.Powertrain.ReverseLimit=8;s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;}return s;
        }
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Coasting: "+message);}
        public static void Run()
        {
            var modes=new[]{RefinedDrivingTrack.Mode.Free,RefinedDrivingTrack.Mode.Runway,RefinedDrivingTrack.Mode.Meadow,RefinedDrivingTrack.Mode.City};
            var jobs=(from m in modes from l in new[]{0,1} from tap in new[]{.3f,1.5f} select (m,l,tap)).ToArray();var log=new string[jobs.Length];
            System.Threading.Tasks.Parallel.For(0,jobs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=8},k=>
            {
                var j=jobs[k];var s=Car(j.m);if(j.l==1)s.Powertrain.Select(RefinedDrivingPowertrain.GearLever.Drive,0);
                string name=j.m+(j.l==1?" lever ":" pedals ")+j.tap;float top=0,last=0;double stop=-1;Vector3 at=default;
                for(int i=0;i<120*20;i++)
                {
                    bool gas=i<j.tap*120;s.Step(new RefinedSpatialDrivingSession.Input(gas?1f:0f,0f,0f,0f));float v=s.ForwardSpeed;
                    // The torque already in the axle may push for a moment.
                    if(i>j.tap*120+24){if(i%60==0){Require(v<last+.03f,F($"{name}: faster without a pedal, {last:F2} to {v:F2} m/s"));last=v;}}else{top=Math.Max(top,v);last=v;}
                    if(stop<0&&!gas&&i>60&&Math.Abs(v)<.05f)stop=i/120.0-j.tap;
                    if(i==120*17)at=s.Center;
                }
                Require(stop>.5&&stop<14,F($"{name}: stands after {stop:F1} s, at the end {s.ForwardSpeed:F2} m/s"));
                Require((s.Center-at).magnitude<.05f,F($"{name}: stays where it stands, {(s.Center-at).magnitude:F3} m"));
                log[k]=F($"{name}: {top*3.6:F0} km/h, stands after {stop:F1} s");
            });
            // From a fast drive it rolls a long way, as cars do.
            var fast=Car(RefinedDrivingTrack.Mode.Runway);while(fast.ForwardSpeed<25)fast.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f));
            float from=fast.ForwardSpeed;for(int i=0;i<600;i++)fast.Step(new RefinedSpatialDrivingSession.Input(0f,0f,0f,0f));double slows=(from-fast.ForwardSpeed)/5;
            Require(slows>.25&&slows<1.2,F($"Slows gently at speed: {slows:F2} m/s2"));
            string back=Backwards()+Hills();
            Debug.Log("VECTOR LAB COASTING PASS | "+string.Join(" | ",log)+F($" | from 90 km/h {slows:F2} m/s2 | ")+back);
        }
        // Stopped on a hill the car sinks back a little; the pedal has to be stronger than that.
        private static string Hills()
        {
            var gone=new float[6];
            System.Threading.Tasks.Parallel.For(0,6,k=>
            {
                var s=Car(RefinedDrivingTrack.Mode.Meadow);float gas=k<3?1:.6f,steer=(k%3-1)*.25f;
                void Drive(double seconds,float g,float b,float to=0){for(int i=0;i<seconds*120;i++)s.Step(new RefinedSpatialDrivingSession.Input(g,0f,b,to));}
                Drive(6,gas,0);Drive(2,gas,0,steer);Drive(12,0,.7f);Require(Math.Abs(s.ForwardSpeed)<.2f,"Stops on the meadow");
                Drive(3,1,0);gone[k]=s.ForwardSpeed;
            });
            Require(gone.Min()>4,F($"Pulls away on a hill: {string.Join(" ",gone.Select(v=>v.ToString("F1",CultureInfo.InvariantCulture)))} m/s after 3 s"));
            return F($"| away on a hill {gone.Min():F1} to {gone.Max():F1} m/s after 3 s");
        }
        private static string Backwards()
        {
            var s=Car(RefinedDrivingTrack.Mode.City);var p=s.Powertrain;
            void Drive(double seconds,float gas=0,float back=0,float brake=0){for(int i=0;i<seconds*120;i++)s.Step(new RefinedSpatialDrivingSession.Input(gas,back,brake,0f));}
            // Both without the lever and after it has been touched, the reverse pedal brakes and then goes back.
            string all="";
            foreach(bool lever in new[]{false,true})
            {
                s.Reset();if(lever)p.Select(RefinedDrivingPowertrain.GearLever.Drive,0);
                Drive(2,1);Require(s.ForwardSpeed>5&&p.Gear>0,"Goes forward");Drive(.3,0,1);Require(s.ForwardSpeed>0&&p.Gear>0,"Brakes first");
                Drive(7,0,1);float v=s.ForwardSpeed;Require(v<-5&&v>-8.2f&&p.Gear==-1,F($"Then goes back, lever {lever}: {v:F1} m/s in {p.Gear}"));all+=F($"back {-v*3.6:F0} km/h ");
                Drive(6,1);Require(s.ForwardSpeed>3&&p.Gear>0,"And forward again");
            }
            // Left in P or N, the pedal is enough; R chosen by hand stays the way it is.
            foreach(var at in new[]{RefinedDrivingPowertrain.GearLever.Park,RefinedDrivingPowertrain.GearLever.Neutral})
            {s.Reset();p.Select(at,0);Drive(2,1);Require(s.ForwardSpeed>3&&p.Lever==RefinedDrivingPowertrain.GearLever.Drive,"Out of "+at);}
            s.Reset();p.Select(RefinedDrivingPowertrain.GearLever.Reverse,0);Drive(2,1);Require(s.ForwardSpeed<-2,"R by hand goes back on the throttle");
            s.Reset();p.PedalLever=false;p.Select(RefinedDrivingPowertrain.GearLever.Park,0);Drive(2,1);Require(Math.Abs(s.ForwardSpeed)<.1f,"A lever by hand alone holds in P");
            return all;
        }
        public static void Probe()
        {
            var modes=new[]{RefinedDrivingTrack.Mode.Free,RefinedDrivingTrack.Mode.Runway,RefinedDrivingTrack.Mode.Meadow,RefinedDrivingTrack.Mode.City};
            var jobs=(from m in modes from l in new[]{0,1} from tap in new[]{.3f,1.5f} select (m,l,tap)).ToArray();var log=new string[jobs.Length];
            System.Threading.Tasks.Parallel.For(0,jobs.Length,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=8},k=>
            {
                var j=jobs[k];var s=Car(j.m);if(j.l==1)s.Powertrain.Select(RefinedDrivingPowertrain.GearLever.Drive,0);
                log[k]=F($"{j.m,-7} {(j.l==1?"D lever":"pedals "),-8} tap {j.tap} s:");
                for(int i=0;i<=120*24;i++)
                {
                    if(i%360==0)log[k]+=F($" {s.ForwardSpeed*3.6:F1}");
                    s.Step(new RefinedSpatialDrivingSession.Input(i<j.tap*120?1f:0f,0f,0f,0f));
                }
                log[k]+=F($" | wheel torque {s.Powertrain.WheelTorque:F0} gear {s.Powertrain.Gear} at {s.Center.z:F0}");
            });
            Debug.Log("COASTING km/h each 3 s\n"+string.Join("\n",log));
        }
    }
}
