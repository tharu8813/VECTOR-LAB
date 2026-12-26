using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab.Game.Diagnostics
{
    // Phase 1 performance gate: time the player vehicle's physics tick inside
    // the real Unity runtime (Mono or IL2CPP), not the .NET research harness.
    //   VectorLab.exe -batchmode -nographics -vector-spatial-benchmark <csv>
    // Budget: 3 ms per 120 Hz tick at p95 (docs/game-roadmap.md, phase 1).
    public static class SpatialTickBenchmark
    {
        public const double BudgetMs=3.0;
        private const string Flag="-vector-spatial-benchmark";
        // Times every optional player system together instead of the bare preset.
        private const string AdvancedFlag="-vector-spatial-advanced";
        private static bool advanced;
        // Crash-area boxes around the same drive; combines with the preset flag.
        private const string ObstaclesFlag="-vector-spatial-obstacles";
        private static bool obstacles;
        // The same inputs on the meadow, with its trees and rocks.
        private const string MeadowFlag="-vector-spatial-meadow";
        private static bool meadow;
        private const string AxialAbFlag="-vector-spatial-axial-ab";
        private const string BurstAxialAbFlag="-vector-spatial-burst-axial-ab";

        public readonly struct Summary
        {
            public readonly int Ticks;
            public readonly double MeanMs,P50Ms,P95Ms,MaxMs;
            public Summary(int ticks,double mean,double p50,double p95,double max)
            {Ticks=ticks;MeanMs=mean;P50Ms=p50;P95Ms=p95;MaxMs=max;}
            public bool WithinBudget=>P95Ms<=BudgetMs;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RunFromCommandLine()
        {
            var args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,Flag);
            if(index<0)return;
            string path=index+1<args.Length&&!args[index+1].StartsWith("-",StringComparison.Ordinal)?args[index+1]:"spatial-tick-benchmark.csv";
            try
            {
                Debug.Log("VECTOR LAB SPATIAL BENCHMARK PARITY | "+Parity());
                bool burstAxial=Array.IndexOf(args,BurstAxialAbFlag)>=0;
                bool pristineAxial=Array.IndexOf(args,AxialAbFlag)>=0;
                advanced=Array.IndexOf(args,AdvancedFlag)>=0;
                obstacles=Array.IndexOf(args,ObstaclesFlag)>=0;meadow=Array.IndexOf(args,MeadowFlag)>=0;
                if(meadow&&(advanced||obstacles||burstAxial||pristineAxial))throw new ArgumentException("The meadow run uses the default preset alone");
                Debug.Log("VECTOR LAB SPATIAL BENCHMARK PRESET | "+(advanced?"advanced":"default")+(obstacles?" | crash area":meadow?" | meadow":""));
                if((advanced||obstacles)&&(burstAxial||pristineAxial))throw new ArgumentException("Axial comparison uses the default preset");
                if(burstAxial&&pristineAxial)throw new ArgumentException("Choose one axial comparison mode");
                if(burstAxial||pristineAxial)
                {
                    var kernel=burstAxial?RefinedSpatialDrivingSession.ExperimentalAxialGeometryKernel:null;
                    if(burstAxial&&kernel==null)throw new InvalidOperationException("Burst axial geometry kernel not installed");
                    RunAxialComparison(path,kernel);
                    Application.Quit(0);
                    return;
                }
                // Baseline without the face-sweep prefilter, then the runtime default.
                var prefilter=RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter;
                Summary baseline;
                try
                {
                    RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter=null;
                    baseline=Run(Path.ChangeExtension(path,null)+"-no-prefilter.csv");
                }
                finally { RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter=prefilter; }
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "VECTOR LAB SPATIAL BENCHMARK BASELINE | {0} no prefilter | mean {1:F3} p50 {2:F3} p95 {3:F3} max {4:F3} ms",
                    Backend,baseline.MeanMs,baseline.P50Ms,baseline.P95Ms,baseline.MaxMs));
                var summary=Run(path);
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "VECTOR LAB SPATIAL BENCHMARK | {0} prefilter "+(RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter?.GetType().Name??"none")+" | {1} ticks | mean {2:F3} p50 {3:F3} p95 {4:F3} max {5:F3} ms | budget {6} ms {7} | {8}",
                    Backend,summary.Ticks,summary.MeanMs,summary.P50Ms,summary.P95Ms,summary.MaxMs,BudgetMs,
                    summary.WithinBudget?"MET":"MISSED",path));
                ProfileBenchmarkPhases(Path.ChangeExtension(path,null)+"-stages.csv");
                Application.Quit(0);
            }
            catch(Exception e)
            {
                Debug.LogError("VECTOR LAB SPATIAL BENCHMARK FAIL | "+e);
                Application.Quit(1);
            }
        }

        public static string Backend
        {
            get
            {
#if ENABLE_IL2CPP
                return "IL2CPP";
#else
                return "Mono";
#endif
            }
        }

        // The runtime prefilter must not change a bit: compare a session using it
        // against the managed reference, state by state, and its flags directly.
        public static string Parity()
        {
            var prefilter=RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter;
            if(prefilter==null)return "no runtime prefilter installed";
            var fast=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var reference=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,optimizeContacts:true);
            // The near-face list would otherwise stand in for both prefilters.
            fast.Rig.Solver.CullFaceContacts=reference.Rig.Solver.CullFaceContacts=false;
            reference.Rig.Solver.FaceSweepPrefilter=ManagedFaceSweepPrefilter.Instance;
            int flagMismatches=0;
            for(int t=0;t<180;t++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:t<120,brake:t>=120,steer:t>=60&&t<120?.8f:0);
                fast.Step(input);reference.Step(input);
                var a=fast.Rig.Solver;var b=reference.Rig.Solver;
                for(int i=0;i<a.NodeCount;i++)
                {
                    Vector3 x=a.Position(i),y=b.Position(i),u=a.Velocity(i),w=b.Velocity(i);
                    if(x.x!=y.x||x.y!=y.y||x.z!=y.z||u.x!=w.x||u.y!=w.y||u.z!=w.z)
                        throw new InvalidOperationException($"Runtime prefilter changed node {i} at tick {t}");
                }
                flagMismatches+=a.CompareFaceSweepPrefilters(prefilter,ManagedFaceSweepPrefilter.Instance);
            }
            if(flagMismatches!=0)throw new InvalidOperationException($"Runtime prefilter flags differ in {flagMismatches} groups");
            return $"{prefilter.GetType().Name} bit-identical to managed reference over 180 ticks, flags identical, skipped groups {fast.Rig.Solver.FaceSweepPrefilterSkippedGroups}";
        }

        // Separate instrumented replay: exactly the same warmup, reset and 960
        // inputs as Run. Nested stages are not added to the six top-level stages.
        private static void ProfileBenchmarkPhases(string csvPath)
        {
            var session=CreateWarmedSession();
            var solver=session.Rig.Solver;
            var stages=(NodeBeamSolver.ProfileStage[])Enum.GetValues(typeof(NodeBeamSolver.ProfileStage));
            solver.StageProfilingEnabled=true;
            using(var csv=new StreamWriter(csvPath))
            {
                csv.Write("backend,phase,ticks,session_mean_ms");
                foreach(var stage in stages)csv.Write(","+stage+"_mean_ms");
                csv.WriteLine(",outside_solver_mean_ms");
                foreach(var phase in SpatialBenchmarkPlan.CreatePhases())
                {
                    var before=new long[stages.Length];
                    for(int i=0;i<stages.Length;i++)before[i]=solver.ProfileTicks(stages[i]);
                    long start=Stopwatch.GetTimestamp();
                    for(int i=0;i<phase.Ticks;i++)session.Step(phase.Input);
                    double scale=1000.0/Stopwatch.Frequency/phase.Ticks;
                    double total=(Stopwatch.GetTimestamp()-start)*scale;
                    double sum=0;
                    var line=new System.Text.StringBuilder();
                    line.Append(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3:F6}",Backend,phase.Name,phase.Ticks,total));
                    for(int i=0;i<stages.Length;i++)
                    {
                        double ms=(solver.ProfileTicks(stages[i])-before[i])*scale;
                        if(stages[i]<=NodeBeamSolver.ProfileStage.Ledger)sum+=ms;
                        line.Append(","+ms.ToString("F6",CultureInfo.InvariantCulture));
                    }
                    line.Append(","+(total-sum).ToString("F6",CultureInfo.InvariantCulture));
                    csv.WriteLine(line.ToString());
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "VECTOR LAB SPATIAL BENCHMARK STAGES | {0} | {1} | instrumented mean {2:F3} ms | {3}",
                        Backend,phase.Name,total,csvPath));
                }
            }
            if(session.Ticks!=SpatialBenchmarkPlan.TotalTicks)
                throw new InvalidOperationException("Instrumented benchmark tick count mismatch");
        }

        private static RefinedSpatialDrivingSession CreateWarmedSession(bool reusePristineAxialStrain=false,IAxialGeometryKernel kernel=null)
        {
            var area=obstacles?new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea):null;
            var boxes=area?.Obstacles;var road=meadow?new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Meadow).CreateRoad():area?.CreateRoad();
            var session=advanced?SpatialBenchmarkPlan.CreateAdvancedSession(boxes,road):
                new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:obstacles||meadow,experimentalAbs:true,experimentalTcs:true,
                reusePristineAxialStrain:reusePristineAxialStrain,obstacles:boxes,road:road,
                obstacleField:meadow?SpatialMeadowScenery.CreateField():null);
            session.Rig.Solver.AxialGeometryKernel=kernel;
            var gas=new RefinedSpatialDrivingSession.Input(gas:true);
            for(int i=0;i<SpatialBenchmarkPlan.WarmupTicks;i++)session.Step(gas);
            session.Reset();
            return session;
        }

        // ABBA order balances first/last run effects, without claiming that
        // four samples eliminate machine load or thermal variation.
        private static void RunAxialComparison(string path,IAxialGeometryKernel kernel)
        {
            // These experiments replace parts of the loop the kernel now runs.
            RefinedSpatialDrivingSession.DefaultAxialForceKernel=null;
            var reference=CreateWarmedSession(false);
            var candidate=CreateWarmedSession(kernel==null,kernel);
            string experiment=kernel==null?"axial":"burst-axial";
            SpatialBenchmarkPlan.RequireAxialParity(reference,candidate);
            foreach(var phase in SpatialBenchmarkPlan.CreatePhases())
                for(int i=0;i<phase.Ticks;i++)
                {
                    reference.Step(phase.Input);candidate.Step(phase.Input);
                    SpatialBenchmarkPlan.RequireAxialParity(reference,candidate);
                }
            if(reference.Ticks!=SpatialBenchmarkPlan.TotalTicks)
                throw new InvalidOperationException("Axial parity tick count mismatch");
            Debug.Log("VECTOR LAB SPATIAL AXIAL PARITY PASS | "+reference.Ticks+" ticks");
            if(kernel!=null&&(candidate.Rig.Solver.AxialGeometryBatches<=0||
                reference.Rig.Solver.AxialGeometryBatches!=0))
                throw new InvalidOperationException("Axial kernel was not exercised exclusively");
            string prefix=Path.ChangeExtension(path,null);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var order=SpatialBenchmarkPlan.AxialComparisonOrder();
            // The parity replay and timing runs are separate. Never time comparisons.
            using(var csv=new StreamWriter(prefix+"-"+experiment+"-summary.csv"))
            {
                csv.WriteLine("backend,run,mode,ticks,mean_ms,p50_ms,p95_ms,max_ms,p95_budget_met");
                for(int i=0;i<order.Length;i++)
                {
                    bool enabled=order[i];
                    string mode=enabled?"on":"off";
                    var summary=Run(prefix+"-"+experiment+"-"+(i+1)+"-"+mode+".csv",enabled&&kernel==null,enabled?kernel:null);
                    string line=string.Format(CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3},{4:F6},{5:F6},{6:F6},{7:F6},{8}",
                        Backend,i+1,mode,summary.Ticks,summary.MeanMs,summary.P50Ms,summary.P95Ms,
                        summary.MaxMs,summary.WithinBudget?"true":"false");
                    csv.WriteLine(line);
                    csv.Flush();
                    Debug.Log("VECTOR LAB SPATIAL AXIAL AB | "+line);
                }
            }
            Debug.Log("VECTOR LAB SPATIAL AXIAL AB COMPLETE | "+prefix+"-"+experiment+"-summary.csv");
        }

        // Same inputs every run: 1 s warm-up (JIT, caches), then launch,
        // steering, braking and reverse, each from the driving session's own state.
        public static Summary Run(string csvPath,bool reusePristineAxialStrain=false,IAxialGeometryKernel kernel=null)
        {
            var session=CreateWarmedSession(reusePristineAxialStrain,kernel);
            var phases=SpatialBenchmarkPlan.CreatePhases();
            var times=new List<double>();
            var directory=Path.GetDirectoryName(Path.GetFullPath(csvPath));
            if(!string.IsNullOrEmpty(directory))Directory.CreateDirectory(directory);
            using(var csv=new StreamWriter(csvPath))
            {
                csv.WriteLine("backend,phase,tick,step_ms,speed_m_s,gear");
                double toMs=1000.0/Stopwatch.Frequency;
                foreach(var phase in phases)
                {
                    var phaseTimes=new double[phase.Ticks];
                    double phaseSum=0;
                    for(int i=0;i<phase.Ticks;i++)
                    {
                        long start=Stopwatch.GetTimestamp();
                        session.Step(phase.Input);
                        double ms=(Stopwatch.GetTimestamp()-start)*toMs;
                        phaseTimes[i]=ms;phaseSum+=ms;times.Add(ms);
                        csv.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3:F4},{4:F4},{5}",
                            Backend,phase.Name,session.Ticks,ms,session.ForwardSpeed,session.Powertrain.Gear));
                    }
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "VECTOR LAB SPATIAL BENCHMARK PHASE | {0} | {1} | {2} ticks | mean {3:F3} p95 {4:F3} ms | {5}",
                        Backend,phase.Name,phase.Ticks,phaseSum/phase.Ticks,
                        SpatialBenchmarkPlan.Percentile(phaseTimes,.95),csvPath));
                }
            }
            if(session.Ticks!=SpatialBenchmarkPlan.TotalTicks||times.Count!=SpatialBenchmarkPlan.TotalTicks)
                throw new InvalidOperationException("Benchmark tick count mismatch");
            var samples=times.ToArray();
            double sum=0;foreach(var t in samples)sum+=t;
            return new Summary(samples.Length,sum/samples.Length,SpatialBenchmarkPlan.Percentile(samples,.5),
                SpatialBenchmarkPlan.Percentile(samples,.95),SpatialBenchmarkPlan.Percentile(samples,1));
        }
    }
}
