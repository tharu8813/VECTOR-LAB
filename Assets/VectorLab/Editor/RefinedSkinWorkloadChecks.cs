using System;
using System.IO;
using System.Collections.Generic;
using Stopwatch=System.Diagnostics.Stopwatch;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // CPU geometry replay, not Unity mesh upload, GPU timing or an FPS test.
    public static class RefinedSkinWorkloadChecks
    {
        private const float Dt=1f/120;
        private const int Substeps=92,Repeats=8;
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        private static double Ms(long start)=>(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
        private static double P95(List<double> values)
        {values.Sort();return values[(int)Math.Ceiling(.95*values.Count)-1];}
        private sealed class Mode
        {
            public readonly RefinedSedanBinding Binding;
            public readonly Vector3[] Vertices;
            public readonly int[][] Groups;
            public readonly int[] Counts;
            public readonly RefinedFragmentCoverage Coverage;
            public readonly RefinedCutSurface Cut;
            private readonly int[] fallback=new int[96];
            public readonly List<double> SkinMs=new List<double>(),CpuMs=new List<double>();
            public double EdgeRatio,AreaRatio,AnalyticSquared;
            public long AnalyticSamples;
            public int Frames,MinLocal=int.MaxValue,MaxLocal,MinTriangles=int.MaxValue,MaxTriangles,MaxCut,MaxFallback;
            public Mode(RefinedFrontChassis model,RefinedSedanAsset asset,int[][] source,bool local)
            {
                Binding=new RefinedSedanBinding(model,asset.vertices,rotationAware:true){LocalRotationAware=local};
                Vertices=new Vector3[Binding.VertexCount];
                Groups=new int[source.Length][];Counts=new int[source.Length];
                for(int i=0;i<source.Length;i++)Groups[i]=new int[source[i].Length];
                Coverage=new RefinedFragmentCoverage(model);Cut=new RefinedCutSurface(asset.vertices,source);
            }
            public void Replay(Func<int,Vector3> pose,RefinedComponentGraph graph,RefinedSkinBinding skin,
                RefinedSedanAsset asset,int[][] source,bool measure)
            {
                long start=Stopwatch.GetTimestamp();
                Binding.CopyVertices(pose,Vertices,graph);
                double vertexMs=Ms(start);
                for(int p=0;p<source.Length;p++)Counts[p]=Binding.CopyTriangles(source[p],Groups[p]);
                Coverage.Refresh(asset,Binding);
                int fallbackCount=0;
                for(int p=0;p<5;p++)fallbackCount+=Coverage.CopyFallbackTriangles(skin,graph,(RefinedSkinBinding.Panel)p,fallback)/3;
                Cut.Refresh(Vertices,Groups,Counts);
                double total=Ms(start);
                if(measure){SkinMs.Add(vertexMs);CpuMs.Add(total);}
                MaxFallback=Math.Max(MaxFallback,fallbackCount);
            }
            public void Inspect(Vector3[] rest,int[] seams,Func<Vector3,Vector3> expected)
            {
                Frames++;MinLocal=Math.Min(MinLocal,Binding.LocalRotationVertices);MaxLocal=Math.Max(MaxLocal,Binding.LocalRotationVertices);
                int triangles=0;
                for(int i=0;i<Vertices.Length;i++)
                {
                    Require(Same(Vertices[i],Vertices[seams[i]]),"Replay seam mismatch");
                    if(expected!=null)
                    {
                        double error=(Vertices[i]-expected(rest[i])).sqrMagnitude;
                        Require(Finite(error),"Nonfinite analytic error");AnalyticSquared+=error;AnalyticSamples++;
                    }
                }
                for(int p=0;p<Groups.Length;p++)
                {
                    triangles+=Counts[p]/3;
                    for(int i=0;i<Counts[p];i+=3)
                    {
                        int a=Groups[p][i],b=Groups[p][i+1],c=Groups[p][i+2];
                        void Edge(int x,int y)
                        {
                            float length=Vector3.Distance(rest[x],rest[y]);
                            if(length<1e-5f)return;
                            double stretch=Vector3.Distance(Vertices[x],Vertices[y])/length;
                            Require(Finite(stretch),"Nonfinite edge ratio");EdgeRatio=Math.Max(EdgeRatio,stretch);
                        }
                        Edge(a,b);Edge(b,c);Edge(c,a);
                        float area=Vector3.Cross(rest[b]-rest[a],rest[c]-rest[a]).magnitude;
                        if(area<1e-8f)continue;
                        double ratio=Vector3.Cross(Vertices[b]-Vertices[a],Vertices[c]-Vertices[a]).magnitude/area;
                        Require(Finite(ratio),"Nonfinite area ratio");AreaRatio=Math.Max(AreaRatio,ratio);
                    }
                }
                MinTriangles=Math.Min(MinTriangles,triangles);MaxTriangles=Math.Max(MaxTriangles,triangles);
                MaxCut=Math.Max(MaxCut,Cut.CutEdges);
            }
            public void Write(StreamWriter csv,string environment,string scenario,string mode,double stepP95,double delta)
            {
                double skin=P95(SkinMs),cpu=P95(CpuMs);
                Require(Finite(skin)&&Finite(cpu)&&cpu>=0&&skin>=0,"Invalid replay timing");
                string rms=AnalyticSamples==0?"":FormattableString.Invariant($"{Math.Sqrt(AnalyticSquared/AnalyticSamples):R}");
                csv.WriteLine(FormattableString.Invariant($"{environment},{scenario},{mode},{Frames},{SkinMs.Count},{skin:R},{cpu:R},{stepP95:R},{EdgeRatio:R},{AreaRatio:R},{rms},{delta:R},{MinLocal},{MaxLocal},{MinTriangles},{MaxTriangles},{MaxCut},{MaxFallback}"));
                Debug.Log(FormattableString.Invariant($"VECTOR LAB SKIN WORKLOAD | {scenario} {mode} | vertex p95 {skin:F4} ms | CPU p95 {cpu:F4} ms | max edge ratio {EdgeRatio:F4} | analytic RMS {rms} | frames {MinLocal}-{MaxLocal}"));
            }
        }
        public static void Run()
        {
#if UNITY_EDITOR
            string environment="UnityEditor-"+Application.unityVersion;
#else
            string environment="DotNetMathShim-NOT-Unity";
#endif
            var asset=RefinedSedanAsset.Parse(File.ReadAllText("Assets/VectorLab/Sedan.json"));
            var model=new RefinedFrontChassis(refineCabinSkin:true);
            var source=new int[asset.panels.Length][];
            for(int i=0;i<source.Length;i++)source[i]=asset.panels[i].indices;
            var rest=new Vector3[asset.vertices.Length];var seams=new int[rest.Length];
            var weld=new Dictionary<Vector3,int>();
            for(int i=0;i<rest.Length;i++)
            {
                rest[i]=asset.vertices[i]+RefinedSedanBinding.AssetOffset;
                if(!weld.TryGetValue(rest[i],out int id)){id=i;weld.Add(rest[i],i);}seams[i]=id;
            }
            const string folder="Logs/ResearchHarness";
            Directory.CreateDirectory(folder);
            using var csv=new StreamWriter(Path.Combine(folder,"refined-skin-workload.csv"));
            csv.WriteLine("environment,scenario,mode,frames,samples,p95_vertex_ms,p95_cpu_geometry_ms,p95_step_ms,max_edge_stretch_ratio,max_area_ratio,analytic_rms_m,max_mode_delta_m,min_local_frames,max_local_frames,min_triangles,max_triangles,max_cut_edges,max_fallback_triangles");
            int cases=0;
            foreach(string scenario in new[]{"front","left","right","roof","smooth-bend","released-hood","released-roof"})
            {
                bool roof=scenario=="roof",side=scenario=="left"||scenario=="right";
                bool smooth=scenario=="smooth-bend",release=scenario.StartsWith("released-",StringComparison.Ordinal);
                int sign=scenario=="left"?-1:1,frames=smooth||release?12:roof?30:24;
                var solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,
                    frontalWall:scenario=="front",sideObstacle:side?sign:0,roofStriker:roof);
                Require(solver.MinimumMaterialSubsteps(Dt)>0&&solver.MinimumMaterialSubsteps(Dt)<=Substeps,"Material step guard");
                var graph=new RefinedComponentGraph(model,solver);var skin=new RefinedSkinBinding(model,solver);
                var global=new Mode(model,asset,source,false);var local=new Mode(model,asset,source,true);
                if(release)Require(graph.ReleasePanel(scenario=="released-hood"?RefinedSkinBinding.Panel.Hood:RefinedSkinBinding.Panel.Roof)>0,"Release fixture");
                else if(roof)solver.ApplyImpulse(model.NodeCount,Vector3.down*(3*PanelCoupon.StrikerMass));
                else if(!smooth)for(int i=0;i<model.NodeCount;i++)
                    solver.ApplyImpulse(i,(side?Vector3.right*sign:Vector3.forward)*(3*model.Node(i).Mass));
                var pose=new Vector3[model.NodeCount];Func<int,Vector3> sample=i=>pose[i];
                var stepTimes=new List<double>();double delta=0;
                for(int frame=0;frame<frames;frame++)
                {
                    float fraction=(frame+1f)/frames;
                    Vector3 Bend(Vector3 p)
                    {
                        float curvature=.32f*fraction,theta=p.z*curvature,y=p.y-.7f;
                        return new Vector3(p.x,.7f+(1-Mathf.Cos(theta))/curvature+y*Mathf.Cos(theta),
                            (1/curvature-y)*Mathf.Sin(theta));
                    }
                    if(!smooth&&!release)
                    {
                        long start=Stopwatch.GetTimestamp();solver.Step(Dt,Substeps,Vector3.zero);stepTimes.Add(Ms(start));graph.Refresh();
                    }
                    var rotation=Quaternion.AngleAxis(100*fraction,new Vector3(2,1,3));
                    for(int i=0;i<pose.Length;i++)
                        pose[i]=smooth?Bend(model.Node(i).Position):release&&!graph.IsAttached(i)?
                            rotation*model.Node(i).Position+new Vector3(.3f,.4f,-.2f)*fraction:solver.Position(i);
                    double elapsed=solver.ElapsedTime,energy=solver.EnergyBalanceResidual();
                    // Warm both paths outside timed samples; alternate order.
                    global.Replay(sample,graph,skin,asset,source,false);local.Replay(sample,graph,skin,asset,source,false);
                    for(int repeat=0;repeat<Repeats;repeat++)
                    {
                        Mode a=repeat%2==0?global:local,b=repeat%2==0?local:global;
                        a.Replay(sample,graph,skin,asset,source,true);b.Replay(sample,graph,skin,asset,source,true);
                    }
                    for(int p=0;p<source.Length;p++)
                    {
                        Require(global.Counts[p]==local.Counts[p],"Mode changed retained topology");
                        for(int k=0;k<global.Counts[p];k++)Require(global.Groups[p][k]==local.Groups[p][k],"Mode changed triangle order");
                    }
                    for(int i=0;i<rest.Length;i++)
                    {
                        Require(global.Binding.VertexComponent(i)==local.Binding.VertexComponent(i),"Mode changed component ownership");
                        delta=Math.Max(delta,Vector3.Distance(global.Vertices[i],local.Vertices[i]));
                    }
                    Require(Finite(delta)&&solver.ElapsedTime==elapsed&&solver.EnergyBalanceResidual()==energy,"Replay mutated physics");
                    Func<Vector3,Vector3> expected=smooth?(Func<Vector3,Vector3>)Bend:null;
                    global.Inspect(rest,seams,expected);local.Inspect(rest,seams,expected);
                }
                Require(global.MaxLocal==0&&local.MaxLocal>0,"Local mode engagement");
                double step=stepTimes.Count==0?0:P95(stepTimes);
                global.Write(csv,environment,scenario,"global",step,delta);
                local.Write(csv,environment,scenario,"local",step,delta);
                csv.Flush();cases++;
            }
            Debug.Log($"VECTOR LAB SKIN WORKLOAD PASS | {environment} | {cases}/7 paired cases | timing and strain diagnostics only");
        }
    }
}
