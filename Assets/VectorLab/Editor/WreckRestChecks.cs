using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // A wreck comes to rest: thrown against a wall and on its side, it stops within seconds and does not turn by itself.
    public static class WreckRestChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Wreck at rest: "+message);}
        private static float StartX;private const float Lane=0;
        private struct Result{public float Moves,Turns,Turned,AirDrift;public string Text;}
        private static Result Crash(CarSpec car,float speed,float roll,float aside,float yaw,float pedal=0,float tip=2,float near=0)
        {
                        var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,obstacleField:new SpatialObstacleField(new[]{new StaticBoxContact(new Vector3(StartX+2.4f,-1,-2000),new Vector3(StartX+4,20,2000))}),car:car);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;s.Harm=new EngineHarm();var body=s.Rig.Solver;
            for(int t=0;t<3000&&s.ForwardSpeed<speed;t++)s.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f));
            const int pushed=12;var way=s.Heading.normalized;var right=Vector3.Cross(Vector3.up,way).normalized;
            for(int t=0;t<pushed;t++)
            {
                var m=s.Center;for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k<=0)continue;body.ApplyImpulse(i,(Vector3.up*2.4f+right*aside+Vector3.Cross(way*-roll+Vector3.up*yaw,body.Position(i)-m))*(1/(k*pushed)));}
                s.Step(default);
            }
            var r=new Result();var after=pedal>0?new RefinedSpatialDrivingSession.Input(pedal,0f,0f,0f):new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f);for(int t=0;t<1200&&(t<120||Math.Abs(s.ForwardSpeed)>1);t++)s.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f));
            for(int hit=0;hit<2;hit++){for(int t=0;t<pushed;t++){var m=s.Center;for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k>0)body.ApplyImpulse(i,(Vector3.right*(hit==0?aside*.8f:-4)+Vector3.up)*(1/(k*pushed)));}s.Step(default);}for(int t=0;t<120;t++)s.Step(default);}
            {float gap=9;for(int i=0;i<body.NodeCount;i++)gap=Math.Min(gap,StartX+2.4f-body.Position(i).x);for(int i=0;i<4;i++)gap=Math.Min(gap,StartX+2.4f-s.Rig.HubPosition((RefinedSuspensionSupport.Corner)i).x-.35f);s.Relocate(s.Center.x+gap-.1f-near,s.Center.z);}
            for(int t=0;t<pushed;t++)
            {
                var m=s.Center;float to=Math.Max(-1.5f,Math.Min(1.5f,StartX+1.2f-m.x));var along=s.Heading.normalized;for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k<=0)continue;body.ApplyImpulse(i,(Vector3.up*3+Vector3.right*(near*1.5f)+Vector3.Cross(along*-tip,body.Position(i)-m))*(1/(k*pushed)));}
                s.Step(default);
            }
            for(int t=0;t<720;t++)s.Step(after);
            // From the tenth second on: how fast it still goes and turns.
            var a=s.Rig.Attitude();var at=s.Center;
            for(int n=0;n<8;n++)
            {
                for(int t=0;t<60;t++)s.Step(after);var b=s.Rig.Attitude();var now=s.Center;
                float turn=(float)(Math.Acos(Math.Max(-1,Math.Min(1,Math.Min(Vector3.Dot(a.Up,b.Up),Vector3.Dot(a.Forward,b.Forward)))))*180/Math.PI);
                r.Turned+=turn;r.Turns=Math.Max(r.Turns,turn*2);r.Moves=Math.Max(r.Moves,(now-at).magnitude*2);a=b;at=now;
            }
            // Thrown into the air as it is: with nothing to push against, its spin stays as it is.
            Vector3 Spin(){var m=Vector3.zero;float w=0;for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k<=0)continue;m+=body.Position(i)*(1/k);w+=1/k;}for(int i=0;i<4;i++){var c=(RefinedSuspensionSupport.Corner)i;if(s.Rig.IsWheelDetached(c))continue;m+=s.Rig.HubPosition(c)*RefinedSpatialSuspension.WheelMass;w+=RefinedSpatialSuspension.WheelMass;}m=m*(1/w);
                var l=Vector3.zero;for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k>0)l+=Vector3.Cross(body.Position(i)-m,body.Velocity(i))*(1/k);}for(int i=0;i<4;i++){var c=(RefinedSuspensionSupport.Corner)i;if(!s.Rig.IsWheelDetached(c))l+=Vector3.Cross(s.Rig.HubPosition(c)-m,s.Rig.HubVelocity(c))*RefinedSpatialSuspension.WheelMass;}return l;}
            for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k>0)body.ApplyImpulse(i,(Vector3.up*14-Vector3.right*6)*(1/k));}
            for(int t=0;t<30;t++)s.Step(default);var spin=Spin();float drift=0,quick=0;var lastSpin=spin;for(int t=0;t<150;t++){s.Step(default);var now=Spin();
                // A wheel that came off may still knock against it: that is a real push.
                for(int i=0;i<4;i++){var c=(RefinedSuspensionSupport.Corner)i;if(s.Rig.IsWheelDetached(c)&&(s.Rig.HubPosition(c)-s.Center).magnitude<3.2f){spin+=now-lastSpin;break;}}
                drift=Math.Max(drift,(now-spin).magnitude);quick=Math.Max(quick,(now-lastSpin).magnitude);lastSpin=now;}
            string air=F($" AIR spin {spin.magnitude:F0} drifts {drift:F0} at most {quick:F0} a tick, {s.Center.y:F0} m up");r.AirDrift=drift;
            r.Text=F($"\n{car.Name} {speed*3.6:F0} km/h roll {roll} aside {aside} yaw {yaw} gas {pedal} tip {tip} near {near}: up {a.Up.y:F2}, still moves {r.Moves*100:F0} cm/s, turns {r.Turns:F0} deg/s, {r.Turned:F0} deg in 4 s, wheels off {s.Rig.DetachedWheelCount}, torn {s.Rig.BrokenGuideCount}")+air;return r;
        }
        public static void Run()
        {
            {var q=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad(),car:CarSpec.Gourami);StartX=0;float before=0;for(float x=0;x<60;x+=.1f){float h=(float)q.Road.Terrain.Height(x,1,20,out _,out _);if(x>1&&Math.Abs(h-before)>.03f){StartX=x-1.4f;break;}before=h;}}
            var dice=new System.Random(7);float Any(float from,float to)=>(float)Math.Round(from+(to-from)*dice.NextDouble(),1);
            int count=16;var runs=new(float Speed,float Roll,float Aside,float Yaw,float Gas,float Tip)[count];for(int i=0;i<count;i++)runs[i]=(Any(5,25),Any(-2,2),Any(18,45),Any(-4,4),0,(i%2==0?1:-1)*Any(1.4f,5f));
            var all=new Result[runs.Length];System.Threading.Tasks.Parallel.For(0,runs.Length,i=>{try{all[i]=Crash(CarSpec.Gourami,runs[i].Speed,runs[i].Roll,runs[i].Aside,runs[i].Yaw,runs[i].Gas,runs[i].Tip,i%5*.2f);}catch(Exception e){all[i].Text="\n"+runs[i]+" "+e.Message;all[i].Moves=9;}});
            string text="";foreach(var r in all)text+=r.Text;
            foreach(var r in all)Require(r.Moves<.08f&&r.Turns<6&&r.AirDrift<60,"It does not come to rest"+text);
            Debug.Log("VECTOR LAB WRECK REST PASS"+text);
        }
    }
}
