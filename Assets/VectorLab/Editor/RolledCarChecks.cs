using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // A car on its side or on its roof keeps its wheels where the suspension holds them.
    public static class RolledCarChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Rolled car: "+message);}
        private struct Result{public float Up,Down,In,Out,Along,Swing,Lean,Loudest;public int Lost,Torn;public double Residual;public string Text;}
        // Thrown up and turned about its length: turn is rad/s, positive to the right side.
        private static Result Throw(CarSpec car,float turn,float ahead,float lift)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,car:car);
            s.RoadHandling=true;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;var body=s.Rig.Solver;
            for(int t=0;t<1200&&s.ForwardSpeed<ahead;t++)s.Step(new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f));for(int t=0;t<60;t++)s.Step(default);
            // The rest places of the hubs in the frame of the body.
            Vector3 Place(int i)
            {
                var a=s.Rig.Attitude();var right=Vector3.Cross(a.Up,a.Forward).normalized;var middle=(body.Position(7)+body.Position(8)+body.Position(21)+body.Position(22))*.25f;
                var d=s.Rig.HubPosition((RefinedSuspensionSupport.Corner)i)-middle;return new Vector3(Vector3.Dot(d,right)*(i%2==0?-1:1),Vector3.Dot(d,a.Up),Vector3.Dot(d,a.Forward));
            }
            var rest=new Vector3[4];for(int i=0;i<4;i++)rest[i]=Place(i);
            const int pushed=12;var way=s.Heading.normalized;
            for(int t=0;t<pushed;t++)
            {
                var m=s.Center;for(int i=0;i<body.NodeCount;i++){float k=body.InverseNodeMass(i);if(k<=0)continue;body.ApplyImpulse(i,(Vector3.up*lift+Vector3.Cross(way*-turn,body.Position(i)-m))*(1/(k*pushed)));}
                s.Step(default);
            }
            var r=new Result();var last=new Vector3[4];var held=s.Rig.Momentum();
            for(int t=0;t<720;t++)
            {
                var x=s.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f));var now=s.Rig.Momentum();
                r.Residual=Math.Max(r.Residual,(now-held-x.GroundImpulse-x.GravityImpulse-x.TireImpulse-x.BodyContactImpulse-s.LastAirImpulse-s.LastLooseImpulse).magnitude);held=now;
                for(int i=0;i<4;i++)
                {
                    if(s.Rig.IsWheelDetached((RefinedSuspensionSupport.Corner)i))continue;var at=Place(i);var d=at-rest[i];
                    r.Up=Math.Max(r.Up,d.y);r.Down=Math.Max(r.Down,-d.y);r.In=Math.Max(r.In,-d.x);r.Out=Math.Max(r.Out,d.x);r.Along=Math.Max(r.Along,Math.Abs(d.z));
                    var a=s.Rig.Attitude();var pose=s.Rig.WheelPose((RefinedSuspensionSupport.Corner)i);r.Lean=Math.Max(r.Lean,(float)(Math.Acos(Math.Min(1,Math.Abs(Vector3.Dot(pose.Right,Vector3.Cross(a.Up,a.Forward).normalized))))*180/Math.PI));
                    // How far it still moves against the body once the car lies still.
                    if(t>600)r.Swing=Math.Max(r.Swing,(at-last[i]).magnitude*120);last[i]=at;
                }
            }
            r.Lost=s.Rig.DetachedWheelCount;r.Torn=s.Rig.BrokenGuideCount;r.Loudest=s.Rig.HardestStop;
            r.Text=F($" | {car.Name} turn {turn} at {ahead*3.6:F0}: ends up {s.Rig.Attitude().Up.y:F2}, wheel up {r.Up*100:F0} down {r.Down*100:F0} in {r.In*100:F0} out {r.Out*100:F0} along {r.Along*100:F0} cm, leans {r.Lean:F0} deg, swings {r.Swing*100:F1} cm/s, off {r.Lost}, torn {r.Torn}, stop {r.Loudest:F0}, residual {r.Residual:F1}");return r;
        }
        public static void Run()
        {
            var runs=new[]{(CarSpec.Gourami,2.2f,0f,3.2f),(CarSpec.Gourami,-2.2f,8f,3.2f),(CarSpec.Gourami,4.2f,0f,3.6f),(CarSpec.Sedan,2.2f,8f,3.2f),(CarSpec.Gourami,-3.2f,15f,3f)};var all=new Result[runs.Length];
            System.Threading.Tasks.Parallel.For(0,runs.Length,i=>all[i]=Throw(runs[i].Item1,runs[i].Item2,runs[i].Item3,runs[i].Item4));
            string text="";foreach(var r in all)text+=r.Text;
            foreach(var r in all)
            {
                Require(r.Down<.12f&&r.Up<.22f&&r.In<.12f&&r.Out<.12f&&r.Along<.12f,"A wheel hangs out of its place"+text);Require(r.Lean<22,"A wheel dangles"+text);Require(r.Swing<.03f,"A wheel still swings"+text);Require(r.Lost==0,"A wheel falls off"+text);Require(r.Residual<4,"Momentum out of nowhere"+text);
            }
            Debug.Log("VECTOR LAB ROLLED CAR PASS"+text);
        }
    }
}
