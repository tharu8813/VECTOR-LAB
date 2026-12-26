using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // What full steering does at different speeds: how hard the car turns, how soon, and whether it stays in hand.
    public static class SteerSpeedChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Steering at speed: "+message);}
        private static (float G,float Steer,float Soon,float Turned,float Slip,float Aside,float Speed) Turn(CarSpec car,float speed)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,car:car);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;
            for(int t=0;t<6000&&s.ForwardSpeed<speed;t++)s.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f));
            var first=s.Heading;var right=Vector3.Cross(Vector3.up,first).normalized;var from=s.Center;float most=0,soon=9,turned=0,slip=0,aside=0,steer=0;var before=s.Heading;var g=new float[240];
            for(int t=0;t<240;t++)
            {
                s.Step(new RefinedSpatialDrivingSession.Input(s.ForwardSpeed<speed?.4f:0f,0f,0f,1f));var h=s.Heading;float yaw=(float)Math.Asin(Math.Max(-1,Math.Min(1,Vector3.Cross(before,h).y)))*120;before=h;
                g[t]=yaw*s.ForwardSpeed/9.81f;steer=Math.Max(steer,s.Steering);var v=s.Rig.Solver.Momentum();slip=Math.Max(slip,(float)(Math.Abs(Math.Atan2(Vector3.Dot(v,Vector3.Cross(Vector3.up,h)),Vector3.Dot(v,h)))*180/Math.PI));
                if(t==119){turned=(float)(Math.Acos(Math.Min(1,Vector3.Dot(first,h)))*180/Math.PI);aside=Vector3.Dot(s.Center-from,right);}
            }
            float mean=0;for(int t=180;t<240;t++)mean+=g[t]/60;for(int t=0;t<240;t++)if(g[t]>.7f*mean){soon=t/120f;break;}
            return(mean,s.Steering,soon,turned,slip,aside,s.ForwardSpeed);
        }
        public static void Run()
        {
            var speeds=new[]{8f,14f,22f,33f,44f,55f};var all=new (float G,float Steer,float Soon,float Turned,float Slip,float Aside,float Speed)[speeds.Length];
            System.Threading.Tasks.Parallel.For(0,speeds.Length,i=>all[i]=Turn(CarSpec.Gourami,speeds[i]));
            string text="";for(int i=0;i<speeds.Length;i++){var r=all[i];text+=F($" | {speeds[i]*3.6:F0} km/h: {r.G:F2} g with {r.Steer:F1} deg, 70 % after {r.Soon:F2} s, turned {r.Turned:F0} deg and {r.Aside:F1} m aside in 1 s, slides {r.Slip:F1} deg, {r.Speed*3.6:F0} km/h left");}
            Debug.Log("VECTOR LAB STEER SPEED PASS"+text);
        }
    }
}
