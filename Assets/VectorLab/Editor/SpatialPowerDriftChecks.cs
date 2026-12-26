using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Closed-loop power-over drift on the flat wheel-only analytic road, with
    // the unchanged drift assist preset. Synthetic model, not a tire test.
    public static class SpatialPowerDriftChecks
    {
        private const float Dt=RefinedSpatialDrivingSession.Dt;
        private const int Settle=24,DriveTicks=720,RecoverTicks=240;
        private const double SlipLow=8,SlipHigh=30,RequiredHoldSeconds=3;
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Power drift: "+message);}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private sealed class Trial
        {
            public float Grip,Speed;public int Turn;public bool Feedback;
            public double LongestHold,FinalSlip,FinalSpeed,MeanSlip,PeakSlip=double.NegativeInfinity,MinimumHoldSpeed=double.PositiveInfinity,HeadingChange,MaxResidual,RecoveredSlip,RecoveredYaw;
            public int HoldTicks;public bool Damaged,HeldToEnd;
            public SpatialPowerDrift.Phase DriveEnd,End;
            public Vector3 Center;public string Csv,Error;
        }
        private static RefinedSpatialDrivingSession Session(float grip)=>new RefinedSpatialDrivingSession(
            RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedSpatialRoad(grip:grip),
            experimentalTorqueSensitiveLsd:true,experimentalAsymmetricLsd:true,experimentalLsdCondition:true,
            experimentalMechanicalParking:true,experimentalSlidingGrip:true,experimentalSlidingGripAssist:true,experimentalTireRelaxation:true,
            experimentalAbs:true,experimentalAbsValve:true,experimentalEbd:true,experimentalBrakeHydraulics:true,
            experimentalBrakePressure:true,experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalEsc:true,experimentalTcs:true,
            experimentalAssistFailsafe:true,experimentalEscRoadFrame:true,experimentalDriftMode:true);
        private static void Run(Trial r)
        {
            var session=Session(r.Grip);var rig=session.Rig;var seed=Vector3.forward*r.Speed;
            for(int i=0;i<rig.Model.NodeCount;i++){var n=rig.Model.Node(i);if(!n.Fixed)rig.Solver.ApplyImpulse(i,n.Mass*seed);}
            for(int w=0;w<4;w++)rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)w,seed*RefinedSpatialSuspension.WheelMass);
            // Forward seed only: no injected lateral velocity or yaw.
            for(int k=0;k<Settle;k++)session.Step(new RefinedSpatialDrivingSession.Input(.3f,0f,0f,0f));
            var driver=new SpatialPowerDrift(r.Turn);var heading=session.Heading;
            double yaw=0,run=0,slipSum=0;int slipTicks=0;
            var csv=new System.Text.StringBuilder();
            for(int k=0;k<DriveTicks+RecoverTicks;k++)
            {
                bool drive=k<DriveTicks;
                var velocity=rig.Solver.Momentum()/rig.SprungMass;
                double forward=Vector3.Dot(velocity,heading),side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                bool healthy=rig.DetachedWheelCount==0&&rig.BrokenGuideCount==0;
                // Control shares the entry, then keeps the entry command open loop.
                var input=r.Feedback||!drive?driver.Step(Dt,forward,side,yaw,healthy,drive):
                    new RefinedSpatialDrivingSession.Input(1f,0f,0f,r.Turn);
                var before=rig.Momentum();
                var tick=session.Step(input);
                double residual=(rig.Momentum()-before-tick.GroundImpulse-tick.GravityImpulse-tick.TireImpulse-tick.BodyContactImpulse).magnitude;
                r.MaxResidual=Math.Max(r.MaxResidual,residual);
                Require(Finite(residual)&&residual<.2&&tick.MaxAngularResidual<1e-6&&tick.MaxDifferentialResidual<1e-6&&
                    tick.TireLoss>=-1e-7&&tick.BrakeLoss>=-1e-7&&rig.LastMechanicalParkingLoss==0&&!input.ParkingBrake,"physics ledger");
                var next=session.Heading;
                double turned=Math.Atan2(Vector3.Dot(Vector3.Cross(heading,next),Vector3.up),Vector3.Dot(heading,next));
                yaw=turned/Dt;heading=next;
                velocity=rig.Solver.Momentum()/rig.SprungMass;
                forward=Vector3.Dot(velocity,heading);side=Vector3.Dot(velocity,Vector3.Cross(Vector3.up,heading));
                double slip=-r.Turn*Math.Atan2(side,forward)*180/Math.PI;
                bool qualified=slip>=SlipLow&&slip<=SlipHigh&&forward>=SpatialPowerDrift.HoldMinimumSpeed;
                if(drive)
                {
                    r.HeadingChange+=r.Turn*turned*180/Math.PI;r.PeakSlip=Math.Max(r.PeakSlip,slip);
                    run=qualified?run+Dt:0;r.LongestHold=Math.Max(r.LongestHold,run);
                    if(driver.State==SpatialPowerDrift.Phase.Hold){r.HoldTicks++;r.MinimumHoldSpeed=Math.Min(r.MinimumHoldSpeed,forward);}
                    if(qualified){slipSum+=slip;slipTicks++;}
                    if(k==DriveTicks-1){r.HeldToEnd=qualified;r.FinalSlip=slip;r.FinalSpeed=forward;r.DriveEnd=driver.State;}
                }
                else {r.RecoveredSlip=slip;r.RecoveredYaw=yaw;}
                csv.Append(FormattableString.Invariant($"{r.Grip},{r.Speed},{r.Turn},{(r.Feedback?1:0)},{k+1},{driver.State},{forward:R},{slip:R},{yaw:R},{input.Steer:R},{session.Steering:R},{input.ThrottlePedal:R},{rig.LastDriftAllowance:R},{residual:R}\n"));
            }
            r.MeanSlip=slipTicks==0?0:slipSum/slipTicks;
            r.End=driver.State;r.Center=session.Center;r.Csv=csv.ToString();
            r.Damaged=rig.DetachedWheelCount!=0||rig.BrokenGuideCount!=0;
        }
        private static int PolicyChecks()
        {
            int count=0;
            void Check(bool ok,string message){Require(ok,message);count++;}
            foreach(int turn in new[]{-1,1})
            {
                var p=new SpatialPowerDrift(turn);
                var entry=p.Step(Dt,10,0,0,true);
                Check(p.State==SpatialPowerDrift.Phase.Entry&&entry.Steer==turn&&entry.ThrottlePedal==1&&!entry.ParkingBrake,"entry command");
                p.Step(Dt,10,-turn*1.2,turn*.5,true);
                Check(p.State==SpatialPowerDrift.Phase.Hold&&p.OutwardSlipDegrees>4,"outward slip starts hold");
                p.Step(Dt,10,-turn*10,turn*.5,true);
                Check(p.State==SpatialPowerDrift.Phase.Recover,"danger slip recovers");
                p.Step(Dt,10,0,0,true);
                Check(p.State==SpatialPowerDrift.Phase.Finished&&p.Step(Dt,10,0,0,true).ThrottlePedal==0,"stable recovery finishes");
                p.Reset();p.Step(Dt,10,turn*3,0,true);
                Check(p.State==SpatialPowerDrift.Phase.Entry,"inward slip is not a drift");
                p.Reset();p.Step(Dt,10,0,0,true);
                Check(p.Step(Dt,4.9,0,0,true).ThrottlePedal==0&&p.State!=SpatialPowerDrift.Phase.Entry,"low speed ends drive");
                p.Reset();for(int i=0;i<361;i++)p.Step(Dt,10,0,0,true);
                Check(p.State!=SpatialPowerDrift.Phase.Entry,"entry timeout");
                p.Reset();p.Step(Dt,10,0,0,true);
                Check(p.Step(Dt,10,0,0,false).Brake&&p.Step(Dt,10,0,0,true).Brake&&p.State==SpatialPowerDrift.Phase.Invalid,"damage latches");
                p.Reset();Check(p.Step(Dt,double.NaN,0,0,true).Brake,"nonfinite measurement");
                foreach(double speed in new[]{8.4,14.1}){p.Reset();p.Step(Dt,speed,0,0,true);Check(p.State==SpatialPowerDrift.Phase.Finished,"entry speed window");}
            }
            var left=new SpatialPowerDrift(-1);var right=new SpatialPowerDrift(1);
            for(int i=0;i<120;i++)
            {
                double side=2.5*Math.Sin(i*.07),yaw=.8*Math.Cos(i*.05);
                var a=left.Step(Dt,10,side,yaw,true);var b=right.Step(Dt,10,-side,-yaw,true);
                Check(a.Steer==-b.Steer&&a.ThrottlePedal==b.ThrottlePedal&&left.State==right.State&&Math.Abs(a.Steer)<=1,"mirror and bounds");
            }
            foreach(int bad in new[]{0,2}){bool threw=false;try{new SpatialPowerDrift(bad);}catch(ArgumentException){threw=true;}Check(threw,"direction guard");}
            return count;
        }
        public static void Run()
        {
            int pure=PolicyChecks();
            var trials=new System.Collections.Generic.List<Trial>();
            foreach(bool feedback in new[]{true,false})
            foreach(float grip in new[]{1f,.8f,.6f})
            foreach(float speed in new[]{10.5f,12.5f})
            foreach(int turn in new[]{-1,1})
                trials.Add(new Trial{Grip=grip,Speed=speed,Turn=turn,Feedback=feedback});
            // A repeated trial proves the concurrent sessions are independent.
            var repeat=new Trial{Grip=1f,Speed=10.5f,Turn=-1,Feedback=true};
            var work=new System.Collections.Generic.List<Trial>(trials){repeat};
            Parallel.For(0,work.Count,new ParallelOptions{MaxDegreeOfParallelism=Math.Max(1,Math.Min(12,Environment.ProcessorCount-2))},i=>
            {
                try{Run(work[i]);}catch(Exception e){work[i].Error=e.Message;}
            });
            Directory.CreateDirectory("Logs/ResearchHarness");
            using(var ticks=new StreamWriter("Logs/ResearchHarness/spatial-power-drift-ticks.csv"))
            using(var summary=new StreamWriter("Logs/ResearchHarness/spatial-power-drift-summary.csv"))
            {
                ticks.WriteLine("grip,speed_m_s,turn,feedback,tick,phase,forward_m_s,outward_slip_deg,yaw_rad_s,steer,steer_deg,throttle,allowance,momentum_residual_ns");
                summary.WriteLine("grip,speed_m_s,turn,feedback,longest_hold_s,held_to_end,mean_qualified_slip_deg,peak_slip_deg,final_slip_deg,final_speed_m_s,heading_change_deg,drive_end,end,recovered_slip_deg,recovered_yaw_rad_s,max_residual_ns,error");
                foreach(var r in trials)
                {
                    ticks.Write(r.Csv);
                    string row=FormattableString.Invariant($"{r.Grip},{r.Speed},{r.Turn},{(r.Feedback?1:0)},{r.LongestHold:F3},{r.HeldToEnd},{r.MeanSlip:F2},{r.PeakSlip:F2},{r.FinalSlip:F2},{r.FinalSpeed:F2},{r.HeadingChange:F0},{r.DriveEnd},{r.End},{r.RecoveredSlip:F2},{r.RecoveredYaw:F2},{r.MaxResidual:F4},{r.Error}");
                    summary.WriteLine(row);Console.WriteLine("  "+row);
                }
            }
            double controlBest=0,feedbackWorst=double.PositiveInfinity;
            foreach(var r in work)Require(r.Error==null&&!r.Damaged,r.Error??"vehicle damaged");
            Require(repeat.Csv==trials[0].Csv&&(repeat.Center-trials[0].Center).sqrMagnitude==0,"concurrent repeat parity");
            foreach(var r in trials)
            {
                if(!r.Feedback){controlBest=Math.Max(controlBest,r.LongestHold);continue;}
                feedbackWorst=Math.Min(feedbackWorst,r.LongestHold);
                Require(r.LongestHold>=RequiredHoldSeconds&&r.HeldToEnd&&r.DriveEnd==SpatialPowerDrift.Phase.Hold,"sustained outward slip");
                Require(r.PeakSlip<SpatialPowerDrift.DangerDegrees&&r.MinimumHoldSpeed>=SpatialPowerDrift.HoldMinimumSpeed,"hold envelope");
                Require(r.End==SpatialPowerDrift.Phase.Finished&&Math.Abs(r.RecoveredSlip)<=8,"recovery after release");
            }
            Require(controlBest<feedbackWorst,"feedback outlasts open-loop control");
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB SPATIAL POWER DRIFT PASS | {pure} policy | {trials.Count} trials | worst hold {feedbackWorst:F2} s | open-loop best {controlBest:F2} s"));
        }
    }
}
