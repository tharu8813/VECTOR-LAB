using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The car worked out on its own thread, with the pedals set in between, is the car worked out in one piece.
    public static class CarWorkerChecks
    {
        private static ulong Drive(int ticks,CarWorker worker)
        {
            // Into a post on the way, so that metal gives as well.
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,
                obstacleField:new SpatialObstacleField(new[]{new StaticBoxContact(new Vector3(-.2f,-1,45),new Vector3(.3f,3,45.5f))}),car:CarSpec.Gourami);
            s.RoadHandling=s.Powertrain.RoadManners=true;s.Powertrain.ForwardSpeedLimit=70;s.Rig.SteadyBody=s.Rig.HubsBend=true;s.Harm=new EngineHarm();s.CrashStop=new SpatialCrashStop();
            ulong sum=1469598103934665603UL;void Mix(float v)=>sum=(sum^(uint)BitConverter.SingleToInt32Bits(v))*1099511628211UL;
            RefinedSpatialDrivingSession.Input input=default;Action step=()=>s.Step(input);
            for(int t=0;t<ticks;t++)
            {
                input=new RefinedSpatialDrivingSession.Input(t<700?.9f:t%200<120?.6f:0f,0f,t>900&&t%200>150?.7f:0f,(float)Math.Sin(t*.013)*.04f);
                if(worker==null)step();else{worker.Begin(step);if(t%3==0)System.Threading.Thread.SpinWait(4000);worker.Finish();}
                for(int i=0;i<s.Rig.Solver.NodeCount;i++){var p=s.Rig.Solver.Position(i);var v=s.Rig.Solver.Velocity(i);Mix(p.x);Mix(p.y);Mix(p.z);Mix(v.x);Mix(v.y);Mix(v.z);}
            }
            return sum;
        }
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Car worker: "+message);}
        public static void Run()
        {
            using var worker=new CarWorker();int n=0;for(int i=0;i<20000;i++){worker.Begin(()=>n++);worker.Finish();Require(n==i+1&&!worker.Busy,"Work "+i+" was not done once");}
            worker.Finish();Require(n==20000,"Waiting twice does nothing");
            bool told=false;worker.Begin(()=>throw new ArithmeticException("x"));try{worker.Finish();}catch(ArithmeticException){told=true;}Require(told,"Trouble is handed on");
            worker.Finish();worker.Begin(()=>throw new ArithmeticException("x"));worker.Drop();worker.Finish();worker.Begin(()=>n=5);worker.Finish();Require(n==5,"It goes on after trouble");
            ulong one=Drive(1200,null),two=Drive(1200,worker);Require(one==two,"Another drive: "+one.ToString("x16")+" "+two.ToString("x16"));
            Debug.Log("VECTOR LAB CAR WORKER PASS | 1200 ticks with a crash, "+one.ToString("x16",CultureInfo.InvariantCulture)+" both ways");
        }
    }
}
