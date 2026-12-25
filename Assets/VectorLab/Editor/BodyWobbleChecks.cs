using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The body of a car is stiff: neither on the first ticks nor after a knock does it swing about.
    public static class BodyWobbleChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        public readonly struct Swing
        {
            // In cm: the most any body node is off its place at the end, and how far the nodes travel to and fro; the body's own bob and tilt.
            public readonly double Worst,Way,Bob,Tilt;public readonly bool Damaged;
            public Swing(double worst,double way,double bob,double tilt,bool damaged){Worst=worst;Way=way;Bob=bob;Tilt=tilt;Damaged=damaged;}
            public override string ToString()=>F($"swing {Worst:F1} way {Way:F1} cm, bob {Bob:F1} cm, tilt {Tilt:F2} deg{(Damaged?", folded":"")}");
        }
        // Watches the shape seen from the car over the given time.
        public static Swing Watch(RefinedSpatialDrivingSession s,double seconds,RefinedSpatialDrivingSession.Input input)
        {
            var solver=s.Rig.Solver;var model=s.Rig.Model;int n=model.NodeCount;
            var parts=new RefinedComponentGraph(model,solver);parts.Refresh();var used=Enumerable.Range(0,n).Where(i=>parts.IsAttached(i)).ToArray();
            Vector3[] Shape()
            {
                var a=s.Rig.Attitude();var right=Vector3.Cross(a.Up,a.Forward).normalized;var origin=Vector3.zero;float mass=0;
                for(int i=0;i<35;i++){float m=model.Node(i).Mass;origin+=solver.Position(i)*m;mass+=m;}origin/=mass;
                return used.Select(i=>{var d=solver.Position(i)-origin;return new Vector3(Vector3.Dot(d,right),Vector3.Dot(d,a.Up),Vector3.Dot(d,a.Forward));}).ToArray();
            }
            int ticks=(int)(seconds*120);var all=new List<Vector3[]>();double low=1e9,high=-1e9,down=1e9,up=-1e9;
            for(int t=0;t<ticks;t++)
            {
                s.Step(input);all.Add(Shape());double y=s.Center.y,pitch=Math.Asin(Math.Max(-1,Math.Min(1,s.Rig.Attitude().Forward.y)))*180/Math.PI;
                low=Math.Min(low,y);high=Math.Max(high,y);down=Math.Min(down,pitch);up=Math.Max(up,pitch);
            }
            // To and fro about where each node comes to rest.
            var end=all[ticks-1];double worst=0,way=0;
            for(int k=0;k<used.Length;k++){double own=0;for(int t=1;t<ticks;t++){worst=Math.Max(worst,(all[t][k]-end[k]).magnitude);own+=(all[t][k]-all[t-1][k]).magnitude;}way=Math.Max(way,own);}
            return new Swing(worst*100,way*100,(high-low)*100,up-down,solver.Damaged);
        }
        public static RefinedSpatialDrivingSession Against(float speed,bool pole=false,bool steady=true){var s=Fresh(speed,pole);s.Rig.SteadyBody=steady;return Touch(s,speed);}
        public static RefinedSpatialDrivingSession Fresh(float speed,bool pole)
        {
            float z=Math.Max(12,.5f*speed*speed);var box=pole?new StaticBoxContact(new Vector3(-.15f,-.6f,z),new Vector3(.25f,3,z+.4f)):new StaticBoxContact(new Vector3(-6,-1,z),new Vector3(6,3,z+1));
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,
                obstacleField:new SpatialObstacleField(new[]{box}),car:CarSpec.Gourami);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=true;s.Rig.HubsBend=true;return s;
        }
        public static RefinedSpatialDrivingSession Touch(RefinedSpatialDrivingSession s,float speed)
        {
            bool touched=false;
            for(int t=0;t<3000&&!touched;t++){var x=s.Step(new RefinedSpatialDrivingSession.Input(s.ForwardSpeed<speed?.6f:0f,0f,0f,0f));touched=(x.ObstacleBodyImpulse+x.ObstacleHubImpulse).sqrMagnitude>0;}
            if(!touched)throw new InvalidOperationException("Body wobble: nothing touched");
            return s;
        }
        // Which nodes go to and fro, and when: way beyond the straight line in each stretch of time.
        public static string Where(RefinedSpatialDrivingSession s,RefinedSpatialDrivingSession.Input input)
        {
            var solver=s.Rig.Solver;var model=s.Rig.Model;int n=model.NodeCount;var parts=new RefinedComponentGraph(model,solver);var all=new List<Vector3[]>();var push=new List<float>();
            for(int t=0;t<150;t++)
            {
                var x=s.Step(input);push.Add((x.ObstacleBodyImpulse+x.ObstacleHubImpulse).magnitude);
                var a=s.Rig.Attitude();var right=Vector3.Cross(a.Up,a.Forward).normalized;var o=Vector3.zero;float mass=0;for(int i=0;i<35;i++){float m=model.Node(i).Mass;o+=solver.Position(i)*m;mass+=m;}o/=mass;
                all.Add(Enumerable.Range(0,n).Select(i=>{var d=solver.Position(i)-o;return new Vector3(Vector3.Dot(d,right),Vector3.Dot(d,a.Up),Vector3.Dot(d,a.Forward));}).ToArray());
            }
            parts.Refresh();int[] cut={0,9,18,30,60,149};string text="";
            for(int w=0;w<5;w++)
            {
                var extra=new double[n];double sum=0;
                for(int i=0;i<n;i++){if(!parts.IsAttached(i))continue;for(int t=cut[w]+1;t<=cut[w+1];t++)extra[i]+=(all[t][i]-all[t-1][i]).magnitude;extra[i]-=(all[cut[w+1]][i]-all[cut[w]][i]).magnitude;sum+=extra[i];}
                var top=Enumerable.Range(0,n).OrderByDescending(i=>extra[i]).Take(6).Select(i=>F($"{i}:{extra[i]*100:F0}"));
                text+=F($"\n   {cut[w]*1000/120}-{cut[w+1]*1000/120} ms push {push.Skip(cut[w]).Take(cut[w+1]-cut[w]).Average():F0} mean {sum/n*100:F2} cm top ")+string.Join(" ",top);
            }
            return text;
        }
        public static void Run()
        {
            var brake=new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f);var r=new Swing[7];
            Swing After(float v,bool pole,bool steady){var s=Against(v,pole,steady);for(int t=0;t<24;t++)s.Step(brake);return Watch(s,1,brake);}
            System.Threading.Tasks.Parallel.For(0,7,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>
            {
                if(i<2){var s=CoastingChecks.Car(i==0?RefinedDrivingTrack.Mode.City:RefinedDrivingTrack.Mode.Meadow);s.Rig.SteadyBody=true;r[i]=Watch(s,1.5,default);}
                else r[i]=After(i==2||i==5?4:i==3||i==6?10:7,i==4,i<5);
            });
            string text=string.Join(" | ",r.Select((x,i)=>new[]{"spawn city","spawn meadow","wall 4 m/s","wall 10 m/s","pole 7 m/s","before, wall 4 m/s","before, wall 10 m/s"}[i]+" "+x));
            for(int i=0;i<2;i++)if(!(r[i].Way<3&&r[i].Worst<2&&!r[i].Damaged))throw new InvalidOperationException("Body wobble at the start: "+text);
            for(int i=2;i<5;i++)if(!(r[i].Way-r[i].Worst<2.5&&r[i].Damaged))throw new InvalidOperationException("Body wobble after a hit: "+text);
            // Springing back once is not wobbling: what counts is the way beyond it.
            if(!(r[2].Way-r[2].Worst<Math.Max(.6,.5*(r[5].Way-r[5].Worst))&&r[3].Way-r[3].Worst<Math.Max(.6,.5*(r[6].Way-r[6].Worst))))throw new InvalidOperationException("Body wobble, no better than before: "+text);
            Debug.Log("VECTOR LAB BODY WOBBLE PASS | "+text);
        }
        // Lasting dents of the bumper, the hood and the frame in cm: mean and most, and the way the car went on after touching.
        public static string Dent(RefinedSpatialDrivingSession s)
        {
            var solver=s.Rig.Solver;var model=s.Rig.Model;
            Vector3[] Shape()
            {
                var a=s.Rig.Attitude();var right=Vector3.Cross(a.Up,a.Forward).normalized;var o=Vector3.zero;float mass=0;for(int i=0;i<35;i++){if(model.Node(i).Position.z>.2f)continue;float m=model.Node(i).Mass;o+=solver.Position(i)*m;mass+=m;}o/=mass;
                return Enumerable.Range(0,model.NodeCount).Select(i=>{var d=solver.Position(i)-o;return new Vector3(Vector3.Dot(d,right),Vector3.Dot(d,a.Up),Vector3.Dot(d,a.Forward));}).ToArray();
            }
            var first=Shape();var from=s.Center;float most=0;for(int t=0;t<100;t++){s.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f));most=Math.Max(most,(s.Center-from).magnitude);}var last=Shape();
            string Of(IEnumerable<int> ids){var d=ids.Select(i=>(double)(last[i]-first[i]).magnitude*100).ToArray();return F($"{d.Average():F0}/{d.Max():F0}");}
            IEnumerable<int> Panel(int p)=>Enumerable.Range(0,RefinedFrontChassis.Grid*RefinedFrontChassis.Grid).Select(k=>model.PanelNode((FrontPanelChassis.Panel)p,k%RefinedFrontChassis.Grid,k/RefinedFrontChassis.Grid));
            int broken=0;for(int i=0;i<model.BeamCount;i++)if(solver.IsBroken(i))broken++;
            return "p0 "+Of(Panel(0))+" p1 "+Of(Panel(1))+" cabin "+Of(Enumerable.Range(0,35))+F($" in {most*100:F0} broken {broken} substeps {s.Substeps}");
        }
        public static void DentProbe()
        {
            var names=new List<string>();var runs=new List<RefinedSpatialDrivingSession>();var jobs=new List<Func<string>>();
            {
                foreach(var (v,pole) in new[]{(1.5f,false),(3f,false),(5f,false),(8.33f,false),(13.9f,false),(20f,false),(5f,true),(11f,true)})
                {float w=v;bool p=pole;names.Add(F($"{(p?"pole":"wall")} {v*3.6:F0} km/h"));var s=Fresh(w,p);jobs.Add(()=>Dent(Touch(s,w)));}
            }
            var text=new string[jobs.Count];System.Threading.Tasks.Parallel.For(0,jobs.Count,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=8},i=>text[i]=names[i]+": "+jobs[i]());Debug.Log("DENT\n"+string.Join("\n",text));
        }
        public static void Probe()
        {
            var look=new string[4];System.Threading.Tasks.Parallel.For(0,4,i=>look[i]=(i<2?"8 m/s ":"3 m/s ")+(i%2==0?"before":"steady")+Where(Against(i<2?8:3,false,i%2==1),new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f)));Debug.Log(string.Join("\n",look));
            var jobs=new List<(string,Func<Swing>)>();
            foreach(bool steady in new[]{false,true})
            {
            string tag=steady?"steady ":"before ";
            foreach(var mode in new[]{RefinedDrivingTrack.Mode.Free,RefinedDrivingTrack.Mode.Runway,RefinedDrivingTrack.Mode.Meadow,RefinedDrivingTrack.Mode.City,RefinedDrivingTrack.Mode.CrashArea})
                jobs.Add((tag+"spawn "+mode,()=>{var s=CoastingChecks.Car(mode);s.Rig.SteadyBody=steady;return Watch(s,2,default);}));
            foreach(float v in new[]{1.5f,3f,5f,8f,12f}){float w=v;jobs.Add((F($"{tag}wall {v} m/s"),()=>Watch(Against(w,false,steady),1.5,new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f))));}
            foreach(float v in new[]{2f,6f}){float w=v;jobs.Add((F($"{tag}pole {v} m/s"),()=>Watch(Against(w,true,steady),1.5,new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f))));}
            jobs.Add((tag+"pushing on",()=>Watch(Against(4,false,steady),2.5,new RefinedSpatialDrivingSession.Input(1f,0f,0f,0f))));
            }
            var text=new string[jobs.Count];System.Threading.Tasks.Parallel.For(0,jobs.Count,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=8},i=>text[i]=jobs[i].Item1+": "+jobs[i].Item2());
            Debug.Log("BODY WOBBLE\n"+string.Join("\n",text));
        }
    }
}
