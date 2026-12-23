using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The run the map asks for: flat out to the orange line, then brake.
    public static class SpatialRunwayChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Runway: "+message);}
        private static string Drive(bool advanced,RefinedAxleDifferential.Mode axle=RefinedAxleDifferential.Mode.LimitedSlip)
        {
            var track=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway);
            var s=advanced?SpatialBenchmarkPlan.CreateAdvancedSession(road:track.CreateRoad()):
                new RefinedSpatialDrivingSession(axle,road:track.CreateRoad(),breakable:true,
                    experimentalAbs:true,experimentalTcs:true);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;
            float top=0,side=0;int ticks=0;
            while(s.Center.z<RefinedDrivingTrack.RunwayBrakeZ)
            {
                Require(ticks++<120*110,"Reach the brake line");
                s.Step(new RefinedSpatialDrivingSession.Input(gas:true));
                top=Math.Max(top,s.ForwardSpeed);side=Math.Max(side,Math.Abs(s.Center.x));
            }
            while(s.ForwardSpeed>.5f)
            {
                Require(ticks++<120*140,"Stop");
                s.Step(new RefinedSpatialDrivingSession.Input(brake:true));side=Math.Max(side,Math.Abs(s.Center.x));
            }
            Require(top>45&&top<65,"Top speed "+top);
            Require(side<2&&s.Center.z<RefinedDrivingTrack.RunwayLength-50&&track.Contains(s.Center),"Stops on the runway "+s.Center);
            Require(s.Rig.DetachedWheelCount==0&&s.Rig.BrokenGuideCount==0,"Car intact");
            return string.Format(CultureInfo.InvariantCulture,"{0} top {1:F0} km/h, {2:F1} m aside, stopped at {3:F0} m after {4:F0} s",
                advanced?"advanced":axle.ToString(),top*3.6,side,s.Center.z,ticks/120f);
        }
        public static void Run()
        {
            // The game starts with the open differential.
            string a=null,b=null,c=null;
            Parallel.Invoke(()=>a=Drive(false),()=>b=Drive(true),()=>c=Drive(false,RefinedAxleDifferential.Mode.Open));
            Debug.Log("VECTOR LAB SPATIAL RUNWAY DRIVE PASS | "+a+" | "+b+" | "+c);
        }
    }
}
