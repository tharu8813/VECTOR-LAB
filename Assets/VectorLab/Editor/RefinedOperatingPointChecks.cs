using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Shared editor/standalone gate. Step-only timings are diagnostic, not FPS.
    public static class RefinedOperatingPointChecks
    {
        private const float Dt=1f/120;
        private const int Candidate=92, Reference=512, Repeats=3;
        private const double BudgetMs=1000.0/120;
        private sealed class Result
        {
            public Vector3[,] Positions, Velocities;
            public bool[] Broken;
            public double Ledger, Raw, Momentum, Penetration, Work, Compression, Impulse, Dent, Mean, P95;
            public long BoxHits;
            public double Opposing;
        }
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Near(double a,double b,double floor)=>Math.Abs(a-b)<=Math.Max(floor,.05*Math.Abs(b));
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static Result Simulate(RefinedFrontChassis model,string scenario,float speed,int substeps)
        {
            bool roof=scenario=="roof",side=scenario=="left"||scenario=="right";
            int sign=scenario=="right"?1:-1;
            int frames=roof?30:24;
            var solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,
                frontalWall:scenario=="front",sideObstacle:side?sign:0,roofStriker:roof);
            void Launch()
            {
                if(roof)solver.ApplyImpulse(model.NodeCount,Vector3.down*(speed*PanelCoupon.StrikerMass));
                else for(int i=0;i<model.NodeCount;i++)
                    solver.ApplyImpulse(i,(side?Vector3.right*sign:Vector3.forward)*(speed*model.Node(i).Mass));
            }
            double RoofDent()
            {
                int Id(int x,int y)=>model.PanelNode(MultiPanelChassis.Panel.Roof,x,y);
                var center=solver.Position(Id(2,2));
                var u=solver.Position(Id(4,0))-solver.Position(Id(0,0))+solver.Position(Id(4,4))-solver.Position(Id(0,4));
                var v=solver.Position(Id(0,4))-solver.Position(Id(0,0))+solver.Position(Id(4,4))-solver.Position(Id(4,0));
                Vector3 rim=Vector3.zero;int n=0;
                for(int y=0;y<5;y++)for(int x=0;x<5;x++)
                    if(x==0||y==0||x==4||y==4){rim+=solver.Position(Id(x,y));n++;}
                return Vector3.Dot(rim/n-center,Vector3.Cross(v,u).normalized);
            }
            Require(solver.MinimumMaterialSubsteps(Dt)<=substeps&&solver.MinimumMaterialSubsteps(Dt)>0,"Material step guard");
            // Warm the actual solver path, then reset all constitutive/contact state.
            Launch();for(int i=0;i<frames;i++)solver.Step(Dt,substeps,Vector3.zero);
            solver.Reset();Launch();
            var result=new Result {Positions=new Vector3[frames,solver.NodeCount],
                Velocities=new Vector3[frames,solver.NodeCount],Broken=new bool[solver.BeamCount]};
            double initial=solver.AppliedImpulseWork;
            var p0=solver.Momentum();var times=new double[frames];
            Require(initial>0,"Invalid launch energy");
            for(int frame=0;frame<frames;frame++)
            {
                long start=System.Diagnostics.Stopwatch.GetTimestamp();
                solver.Step(Dt,substeps,Vector3.zero);
                times[frame]=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                double e=solver.EnergyBalanceResidual();
                result.Ledger=Math.Max(result.Ledger,Math.Abs(e)/initial);
                result.Raw=Math.Max(result.Raw,Math.Abs(e+solver.ContactProjectionEnergy)/initial);
                result.Momentum=Math.Max(result.Momentum,(solver.Momentum()-p0-solver.ExternalContactImpulse).magnitude);
                result.Penetration=Math.Max(result.Penetration,solver.MaximumContactPenetration());
                for(int i=0;i<solver.CrushCount;i++)result.Compression=Math.Max(result.Compression,solver.CrushCompression(i));
                if(roof)result.Dent=Math.Max(result.Dent,RoofDent());
                for(int i=0;i<solver.NodeCount;i++)
                {result.Positions[frame,i]=solver.Position(i);result.Velocities[frame,i]=solver.Velocity(i);}
                result.Mean+=times[frame]/frames;
            }
            Array.Sort(times);result.P95=times[(int)Math.Ceiling(.95*frames)-1];
            result.Work=solver.CrushAbsorbedWork();
            result.Impulse=roof?Math.Abs((solver.Velocity(model.NodeCount).y+speed)*PanelCoupon.StrikerMass):solver.ExternalContactImpulse.magnitude;
            result.BoxHits=solver.BoxContactImpulseCount;
            result.Opposing=side?-sign*solver.ExternalContactImpulse.x:0;
            for(int i=0;i<solver.BeamCount;i++)result.Broken[i]=solver.IsBroken(i);
            return result;
        }
        private static void Validate(Result r,string scenario,float speed)
        {
            foreach(double x in new[]{r.Ledger,r.Raw,r.Momentum,r.Penetration,r.Work,r.Compression,r.Impulse,r.Dent,r.Mean,r.P95})
                Require(Finite(x),"Nonfinite diagnostic");
            bool roof=scenario=="roof",side=scenario=="left"||scenario=="right";
            Require(r.Ledger<.05&&r.Raw<.05&&r.Momentum<(roof?1:3)&&r.Penetration<.002,"Numerical limit");
            Require(r.Impulse>1&&(roof?r.Dent>.0001:side&&speed!=3f?r.BoxHits>0&&r.Opposing>1:r.Work>100),"Coverage limit");
        }
        private static (double Position,double Velocity) Compare(Result a,Result b)
        {
            double dx=0,dv=0;
            for(int f=0;f<a.Positions.GetLength(0);f++)
                for(int i=0;i<a.Positions.GetLength(1);i++)
                {
                    dx=Math.Max(dx,(a.Positions[f,i]-b.Positions[f,i]).magnitude);
                    dv=Math.Max(dv,(a.Velocities[f,i]-b.Velocities[f,i]).magnitude);
                }
            for(int i=0;i<a.Broken.Length;i++)Require(a.Broken[i]==b.Broken[i],"Fracture mismatch");
            Require(Finite(dx)&&Finite(dv)&&dx<=.01&&dv<=.25&&Near(b.Work,a.Work,1)&&
                Near(b.Compression,a.Compression,.002)&&Near(b.Impulse,a.Impulse,1)&&Near(b.Dent,a.Dent,.002),"Response limit");
            return (dx,dv);
        }
        public static void Run()
        {
#if UNITY_EDITOR
            string environment="UnityEditor-"+Application.unityVersion;
#else
            string environment="DotNetMathShim-NOT-Unity";
#endif
            const string folder="Logs/RefinedOperatingPoint";
            Directory.CreateDirectory(folder);
            using var csv=new StreamWriter(Path.Combine(folder,"operating-point.csv"));
            csv.WriteLine("environment,scenario,speed_m_s,substeps,repeat,mean_step_ms,p95_step_ms,ledger,raw,momentum_ns,penetration_m,max_position_delta_m,max_velocity_delta_m_s,budget_pass");
            var model=new RefinedFrontChassis(refineCabinSkin:true);
            double worst=0;int passed=0;
            foreach(float speed in new[]{3f,2.5f,3.5f})
            foreach(string scenario in new[]{"front",speed==3f?"left":"right","roof"})
            {
                var control=Simulate(model,scenario,speed,Reference);Validate(control,scenario,speed);
                void Write(Result r,int substeps,int repeat,double dx,double dv)
                {
                    csv.WriteLine(FormattableString.Invariant($"{environment},{scenario},{speed:R},{substeps},{repeat},{r.Mean:R},{r.P95:R},{r.Ledger:R},{r.Raw:R},{r.Momentum:R},{r.Penetration:R},{dx:R},{dv:R},{r.P95<=BudgetMs}"));
                    csv.Flush();
                }
                Write(control,Reference,0,0,0);
                Result first=null;
                for(int repeat=1;repeat<=Repeats;repeat++)
                {
                    var candidate=Simulate(model,scenario,speed,Candidate);Validate(candidate,scenario,speed);
                    var delta=Compare(control,candidate);
                    if(first!=null)
                    {
                        var repeatDelta=Compare(first,candidate);
                        Require(repeatDelta.Position==0&&repeatDelta.Velocity==0&&first.Ledger==candidate.Ledger&&first.Raw==candidate.Raw,"Repeated trajectory mismatch");
                    }
                    else first=candidate;
                    Write(candidate,Candidate,repeat,delta.Position,delta.Velocity);
                    worst=Math.Max(worst,candidate.P95);passed++;
                }
            }
            Debug.Log(FormattableString.Invariant($"VECTOR LAB OPERATING POINT PASS | {environment} | {passed}/27 candidate runs | worst p95 {worst:F3} ms | 120Hz Step-only budget {worst<=BudgetMs}"));
        }
    }
}
