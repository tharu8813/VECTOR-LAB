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
                // Baseline without the face-sweep prefilter, then the runtime default.
                var prefilter=RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter;
                RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter=null;
                var baseline=Run(Path.ChangeExtension(path,null)+"-no-prefilter.csv");
                RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter=prefilter;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "VECTOR LAB SPATIAL BENCHMARK BASELINE | {0} no prefilter | mean {1:F3} p50 {2:F3} p95 {3:F3} max {4:F3} ms",
                    Backend,baseline.MeanMs,baseline.P50Ms,baseline.P95Ms,baseline.MaxMs));
                var summary=Run(path);
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "VECTOR LAB SPATIAL BENCHMARK | {0} prefilter "+(RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter?.GetType().Name??"none")+" | {1} ticks | mean {2:F3} p50 {3:F3} p95 {4:F3} max {5:F3} ms | budget {6} ms {7} | {8}",
                    Backend,summary.Ticks,summary.MeanMs,summary.P50Ms,summary.P95Ms,summary.MaxMs,BudgetMs,
                    summary.WithinBudget?"MET":"MISSED",path));
                Debug.Log("VECTOR LAB SPATIAL BENCHMARK STAGES | "+Backend+" | "+ProfileStages(240));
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

        // Separate run with the solver's stage timers on (they add overhead, so
        // the budget figure above comes from the untimed run). Mean ms per tick.
        public static string ProfileStages(int ticks)
        {
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var gas=new RefinedSpatialDrivingSession.Input(gas:true);
            for(int i=0;i<120;i++)session.Step(gas);
            session.Reset();
            var solver=session.Rig.Solver;
            solver.StageProfilingEnabled=true;
            long start=Stopwatch.GetTimestamp();
            for(int i=0;i<ticks;i++)session.Step(i<ticks/2?gas:new RefinedSpatialDrivingSession.Input(gas:true,steer:.6f));
            double total=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency/ticks;
            var text=new System.Text.StringBuilder();
            text.Append(string.Format(CultureInfo.InvariantCulture,"total {0:F3}",total));
            double solverSum=0;
            foreach(NodeBeamSolver.ProfileStage stage in Enum.GetValues(typeof(NodeBeamSolver.ProfileStage)))
            {
                double ms=solver.ProfileTicks(stage)*1000.0/Stopwatch.Frequency/ticks;
                if(stage<=NodeBeamSolver.ProfileStage.Ledger)solverSum+=ms;
                text.Append(string.Format(CultureInfo.InvariantCulture," | {0} {1:F3}",stage,ms));
            }
            text.Append(string.Format(CultureInfo.InvariantCulture," | outside solver {0:F3} ms",total-solverSum));
            return text.ToString();
        }

        // Same inputs every run: 1 s warm-up (JIT, caches), then launch,
        // steering, braking and reverse, each from the driving session's own state.
        public static Summary Run(string csvPath)
        {
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var gas=new RefinedSpatialDrivingSession.Input(gas:true);
            for(int i=0;i<120;i++)session.Step(gas);
            session.Reset();
            var phases=new (string Name,int Ticks,RefinedSpatialDrivingSession.Input Input)[]
            {
                ("launch",360,gas),
                ("steer",240,new RefinedSpatialDrivingSession.Input(gas:true,steer:.6f)),
                ("brake",240,new RefinedSpatialDrivingSession.Input(brake:true)),
                ("reverse",120,new RefinedSpatialDrivingSession.Input(reverse:true)),
            };
            var times=new List<double>();
            var directory=Path.GetDirectoryName(Path.GetFullPath(csvPath));
            if(!string.IsNullOrEmpty(directory))Directory.CreateDirectory(directory);
            using(var csv=new StreamWriter(csvPath))
            {
                csv.WriteLine("backend,phase,tick,step_ms,speed_m_s,gear");
                double toMs=1000.0/Stopwatch.Frequency;
                foreach(var phase in phases)
                for(int i=0;i<phase.Ticks;i++)
                {
                    long start=Stopwatch.GetTimestamp();
                    session.Step(phase.Input);
                    double ms=(Stopwatch.GetTimestamp()-start)*toMs;
                    times.Add(ms);
                    csv.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3:F4},{4:F4},{5}",
                        Backend,phase.Name,session.Ticks,ms,session.ForwardSpeed,session.Powertrain.Gear));
                }
            }
            if(!(session.Ticks>0))throw new InvalidOperationException("Benchmark did not step");
            times.Sort();
            double sum=0;foreach(var t in times)sum+=t;
            double Percentile(double p)=>times[Math.Max(0,(int)Math.Ceiling(times.Count*p)-1)];
            return new Summary(times.Count,sum/times.Count,Percentile(.5),Percentile(.95),times[times.Count-1]);
        }
    }
}
