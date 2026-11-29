using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedSuspensionEnduranceChecks
    {
        private const float Dt=1f/120;
        private const int Frames=360;
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private sealed class Result
        {
            public readonly float[,] Hub=new float[Frames,4];
            public readonly float[,] Speed=new float[Frames,4];
            public readonly float[] Heave=new float[Frames];
            public double WorstMomentum,PeakTravel,FinalSpeed,FinalHeave,PeakBumpResponse;
            public int Broken;
        }
        private static Result Simulate(RefinedFrontChassis model,int resolution,StreamWriter csv)
        {
            var rig=new RefinedUnsprungSuspension(model);
            var solver=rig.Solver;
            var result=new Result();
            var road=new float[4];
            var rest=new RefinedSuspensionSupport(model);
            Require(resolution>=rig.MinimumSubsteps(Dt),"Endurance material resolution");
            double Momentum()=>solver.Momentum().y+rig.WheelMomentum();
            for(int frame=0;frame<Frames;frame++)
            {
                // 1 second flat, .4 second smooth left-front bump, 1.6 seconds recovery.
                road[0]=frame>=120&&frame<168?.04f*Mathf.Sin(Mathf.PI*(frame-120)/48f):0;
                double before=Momentum();
                var tick=rig.Step(Dt,resolution,road);
                double error=Math.Abs(Momentum()-before-tick.GroundImpulse-tick.GravityImpulse);
                Require(Finite(error)&&error<2,"Endurance momentum closure");
                result.WorstMomentum=Math.Max(result.WorstMomentum,error);
                Vector3 center=Vector3.zero;
                for(int i=0;i<model.NodeCount;i++)center+=solver.Position(i)*model.Node(i).Mass;
                center/=rig.SprungMass;
                float heave=center.y-rest.RestCenterOfMass.y;
                Require(Finite(heave)&&Math.Abs(heave)<.3,"Bounded chassis heave");
                result.Heave[frame]=heave;
                if(frame>=Frames-60)result.FinalHeave=Math.Max(result.FinalHeave,Math.Abs(heave));
                for(int i=0;i<4;i++)
                {
                    var corner=(RefinedSuspensionSupport.Corner)i;
                    var state=rig.Evaluate(corner,road[i]);
                    float travel=state.Height-rig.RestHubHeight(corner);
                    Require(state.Attached&&Finite(travel)&&Finite(state.Velocity)&&Math.Abs(travel)<.3&&Math.Abs(state.Velocity)<5,"Bounded attached wheel");
                    Require(state.SpringForce>=0&&state.SpringForce<=RefinedSuspensionSupport.MaxForce&&state.TireForce>=0&&state.TireForce<=RefinedUnsprungSuspension.MaxTireForce,"Reaction bounds");
                    result.Hub[frame,i]=travel;result.Speed[frame,i]=state.Velocity;
                    result.PeakTravel=Math.Max(result.PeakTravel,Math.Abs(travel));
                    if(frame>=Frames-60)result.FinalSpeed=Math.Max(result.FinalSpeed,Math.Abs(state.Velocity));
                    csv.WriteLine(FormattableString.Invariant($"{resolution},{frame+1},{(frame+1)*Dt:R},{corner},{road[i]:R},{travel:R},{state.Velocity:R},{state.SpringForce:R},{state.TireForce:R},{heave:R},{error:R}"));
                }
                if(frame>=120&&frame<192)
                    result.PeakBumpResponse=Math.Max(result.PeakBumpResponse,Math.Abs(result.Hub[frame,0]-result.Hub[frame,1]));
            }
            for(int i=0;i<solver.BeamCount;i++)if(solver.IsBroken(i))result.Broken++;
            Require(result.Broken==0,"Unexpected road-induced beam fracture");
            Require(result.PeakBumpResponse>.005,"Asymmetric bump response");
            Require(result.FinalSpeed<.15&&result.FinalHeave<.1,"Post-bump settling envelope");
            return result;
        }
        public static void Run()
        {
            var original=new RefinedFrontChassis(refineCabinSkin:true);
            var reduced=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
            var baseLayout=new RefinedSuspensionSupport(original);
            var newLayout=new RefinedSuspensionSupport(reduced);
            Require(Math.Abs(baseLayout.TotalMass-1500)<.1f&&Math.Abs(newLayout.TotalMass-1340)<.1f,"Body mass allocation");
            Require(Vector3.Distance(baseLayout.RestCenterOfMass,newLayout.RestCenterOfMass)<1e-5f,"Body COM changed by proportional scale");
            Require(original.NodeCount==reduced.NodeCount&&original.BeamCount==reduced.BeamCount&&
                original.BendCount==reduced.BendCount&&original.CrushCount==reduced.CrushCount&&original.FaceCount==reduced.FaceCount,"Topology changed");
            for(int i=0;i<original.NodeCount;i++)
            {
                var a=original.Node(i);var b=reduced.Node(i);
                Require(a.Position.Equals(b.Position)&&a.Radius==b.Radius&&a.Fixed==b.Fixed&&
                    b.Mass==a.Mass*RefinedUnsprungSuspension.MassNeutralBodyScale,"Mass-only node change");
            }
            var factory=RefinedUnsprungSuspension.CreateMassNeutral();
            Require(Math.Abs(factory.TotalMass-1500)<.1f&&Math.Abs(factory.SprungMass-1340)<.1f,"Factory mass contract");
            float spring=0,tire=0;Vector3 torque=Vector3.zero;
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                var state=factory.Evaluate(corner,0);
                spring+=state.SpringForce;tire+=state.TireForce;
                torque+=Vector3.Cross(newLayout.RestMount(corner)-newLayout.RestCenterOfMass,Vector3.up*state.SpringForce);
            }
            Require(Math.Abs(spring-factory.SprungMass*RefinedSuspensionSupport.Gravity)<.1f&&
                Math.Abs(tire-factory.TotalMass*RefinedSuspensionSupport.Gravity)<.1f&&torque.magnitude<.1f,"Mass-neutral static balance");
            int minimum=factory.MinimumSubsteps(Dt);
            Require(minimum>0&&minimum<=512,"Mass-neutral material guard");
            int candidate=Math.Max(112,minimum),reference=candidate*2;
            Require(reference<=1024,"Reference resolution");
            Directory.CreateDirectory("Logs/ResearchHarness");
            using var csv=new StreamWriter("Logs/ResearchHarness/refined-suspension-endurance.csv");
            csv.WriteLine("substeps,tick,time_s,corner,road_m,hub_travel_m,hub_speed_m_s,spring_n,tire_n,body_heave_m,momentum_error_ns");
            var aResult=Simulate(reduced,candidate,csv);
            var bResult=Simulate(reduced,reference,csv);
            double hubDelta=0,speedDelta=0,heaveDelta=0;
            for(int f=0;f<Frames;f++)
            {
                heaveDelta=Math.Max(heaveDelta,Math.Abs(aResult.Heave[f]-bResult.Heave[f]));
                for(int i=0;i<4;i++)
                {
                    hubDelta=Math.Max(hubDelta,Math.Abs(aResult.Hub[f,i]-bResult.Hub[f,i]));
                    speedDelta=Math.Max(speedDelta,Math.Abs(aResult.Speed[f,i]-bResult.Speed[f,i]));
                }
            }
            Require(Finite(hubDelta)&&Finite(speedDelta)&&Finite(heaveDelta)&&hubDelta<.02&&heaveDelta<.02&&speedDelta<.5,"Body substep sensitivity envelope");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SUSPENSION ENDURANCE PASS | sprung {factory.SprungMass:F2} kg total {factory.TotalMass:F2} kg | static tire {tire:F2} N | {Frames} ticks x2 | substeps {candidate}/{reference} | hub delta {hubDelta:F6} m speed delta {speedDelta:F6} m/s | heave delta {heaveDelta:F6} m | settled hub speed {Math.Max(aResult.FinalSpeed,bResult.FinalSpeed):F6} m/s | momentum error {Math.Max(aResult.WorstMomentum,bResult.WorstMomentum):F6} Ns"));
        }
    }
}
