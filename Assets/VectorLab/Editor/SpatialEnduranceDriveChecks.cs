using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // Continuous mixed driving of the breakable player vehicle, without any
    // reset, inside the real test pad. The CI trial is a compressed smoke;
    // only the extended run (36,000 ticks = 5 minutes at 120 Hz) is evidence
    // for the endurance condition. Synthetic parameters, not measured car data.
    public static class SpatialEnduranceDriveChecks
    {
        public const int ExtendedTicks=36000,MinuteTicks=7200;
        private const float Dt=RefinedSpatialDrivingSession.Dt;
        // Fixed before the first full run. The powertrain governor fades to
        // zero at 18 m/s; anything above 20 is energy it did not supply.
        private const double MaxSpeed=20,MaxTilt=15;
        // Collapse: node distance from the undeformed body after a rigid fit.
        // Engine and transmission blocks hang on elastic mounts inside the
        // body and are measured separately: the transmission has no rear
        // support, sags ~14 cm under gravity alone and bounces around that.
        // That known offset is reported; only growth over time is a failure.
        private const double MaxShapeRms=.05,MaxShapeNode=.15;
        // Creep: standing shape of each cycle against the first cycle. Skin
        // panels are elastic and still ring seconds after a stop, so the shape
        // is the mean over the last standing second; ringing is a separate
        // column. A single-tick sample mistakes panel vibration for creep.
        private const double MaxCreepRms=.005,MaxCreepNode=.02;
        private const double StoppedSpeed=.3,LaunchSpeed=3,ReverseSpeed=1;
        private const double MaxMomentumResidual=.2,MaxResidualGrowth=2,MaxPowertrainGrowth=1.2;
        private const int ShapeInterval=12,StandingTicks=120,StandingInterval=4;

        private enum Phase { Launch, Left, Right, Brake, Reverse, ReverseBrake, Relaunch, FinalBrake }
        private readonly struct Segment
        {
            public readonly Phase Kind;public readonly int Ticks;
            public Segment(Phase kind,int ticks){Kind=kind;Ticks=ticks;}
        }
        private static readonly Segment[] FullCycle={
            new Segment(Phase.Launch,480),new Segment(Phase.Left,360),new Segment(Phase.Right,360),
            new Segment(Phase.Left,360),new Segment(Phase.Right,360),new Segment(Phase.Brake,360),
            new Segment(Phase.Reverse,480),new Segment(Phase.ReverseBrake,180),
            new Segment(Phase.Relaunch,360),new Segment(Phase.FinalBrake,300)};
        private static readonly Segment[] ShortCycle={
            new Segment(Phase.Launch,240),new Segment(Phase.Left,120),new Segment(Phase.Right,120),
            new Segment(Phase.Brake,240),new Segment(Phase.Reverse,150),new Segment(Phase.ReverseBrake,90),
            new Segment(Phase.Relaunch,120),new Segment(Phase.FinalBrake,120)};
        // Per-cycle cruise speed and steering amplitude, including full lock.
        private static readonly double[] CruiseSpeed={8,10,12,7,9};
        private static readonly double[] SteerAmplitude={.6,.45,.35,1,.8};

        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        private static double Clamp(double x,double low,double high)=>Math.Max(low,Math.Min(high,x));
        private static string Csv(params object[] values)=>string.Join(",",Array.ConvertAll(values,x=>
            x is double d?d.ToString("R",CultureInfo.InvariantCulture):
            x is float f?f.ToString("R",CultureInfo.InvariantCulture):Convert.ToString(x,CultureInfo.InvariantCulture)));

        public static RefinedSpatialDrivingSession Create(bool advanced)
        {
            if(!advanced)return new RefinedSpatialDrivingSession(breakable:true);
            // RefinedSkinPreview.Initialize with "ADVANCED FLAT" (road null),
            // ABS, TCS, all assists, physical and advanced powertrain ON;
            // manual gearbox, ignition switch and drift lab OFF (defaults).
            return new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.Open,road:null,breakable:true,
                experimentalHillHold:true,experimentalCamberTraction:true,experimentalLoadSensitivity:true,
                experimentalTireRelaxation:true,experimentalTireCondition:true,experimentalLowSpeedTraction:true,
                experimentalLowSpeedBrakeCoupling:true,experimentalMechanicalParking:true,
                experimentalTirePressure:true,experimentalPressureMechanics:true,
                experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalBrakeHydraulics:true,
                experimentalBrakeFluid:true,experimentalBrakePressure:true,experimentalAbsValve:true,
                experimentalEbd:true,experimentalEsc:true,experimentalRsc:true,experimentalRscBrake:true,
                experimentalAssistStabilization:true,experimentalAssistFailsafe:true,
                experimentalRscRoadFrame:true,experimentalEscRoadFrame:true,
                experimentalAbs:true,experimentalTcs:true,experimentalPhysicalPowertrain:true,
                experimentalDrivetrainLosses:true,experimentalThermal:true,experimentalThermalProtection:true,
                experimentalCoolingCircuit:true,experimentalCoolingDamage:true,
                experimentalPowertrainWear:true,experimentalStructuralPowertrain:true);
        }

        // Undeformed body, mass weighted, and rigid fit onto a current pose.
        private sealed class Shape
        {
            private readonly RefinedFrontChassis model;
            private readonly int count;
            private readonly double[] mass,rest;
            private readonly double total;
            private static bool Powertrain(int i)=>i>=IntegratedPowertrainChassis.EngineStart&&i<IntegratedPowertrainChassis.TransmissionStart+8;
            public Shape(RefinedFrontChassis model,NodeBeamSolver solver)
            {
                this.model=model;count=model.NodeCount;mass=new double[count];
                var p=new double[count*3];
                for(int i=0;i<count;i++)
                {
                    mass[i]=Powertrain(i)?0:model.Node(i).Mass;total+=mass[i];
                    var v=solver.Position(i);p[3*i]=v.x;p[3*i+1]=v.y;p[3*i+2]=v.z;
                }
                rest=Centered(p,out _);
            }
            private double[] Centered(double[] p,out double[] center)
            {
                center=new double[3];var q=new double[p.Length];
                for(int i=0;i<count;i++)for(int k=0;k<3;k++)center[k]+=mass[i]*p[3*i+k]/total;
                for(int i=0;i<count;i++)for(int k=0;k<3;k++)q[3*i+k]=p[3*i+k]-center[k];
                return q;
            }
            // Returns current node positions in the undeformed body frame.
            // Rotation from the mass-weighted covariance (Mueller et al. 2016).
            public double[] BodyFrame(RefinedSpatialSuspension rig)
            {
                var p=new double[count*3];
                for(int i=0;i<count;i++){var v=rig.Solver.Position(i);p[3*i]=v.x;p[3*i+1]=v.y;p[3*i+2]=v.z;}
                var q=Centered(p,out _);
                var a=new double[9];
                for(int i=0;i<count;i++)for(int row=0;row<3;row++)for(int col=0;col<3;col++)
                    a[3*row+col]+=mass[i]*q[3*i+row]*rest[3*i+col];
                var pose=rig.Attitude();
                var r=new double[]{pose.Right.x,pose.Up.x,pose.Forward.x,pose.Right.y,pose.Up.y,pose.Forward.y,pose.Right.z,pose.Up.z,pose.Forward.z};
                double angle=1;
                for(int n=0;n<100&&angle>1e-12;n++)
                {
                    double x=0,y=0,z=0,dot=0;
                    for(int c=0;c<3;c++)
                    {
                        double rx=r[c],ry=r[3+c],rz=r[6+c],ax=a[c],ay=a[3+c],az=a[6+c];
                        x+=ry*az-rz*ay;y+=rz*ax-rx*az;z+=rx*ay-ry*ax;dot+=rx*ax+ry*ay+rz*az;
                    }
                    double scale=1/(Math.Abs(dot)+1e-12);x*=scale;y*=scale;z*=scale;
                    angle=Math.Sqrt(x*x+y*y+z*z);
                    if(!Finite(angle))throw new InvalidOperationException("Invalid body fit");
                    if(angle<1e-15)break;
                    x/=angle;y/=angle;z/=angle;
                    double cos=Math.Cos(angle),sin=Math.Sin(angle);
                    for(int c=0;c<3;c++)
                    {
                        double vx=r[c],vy=r[3+c],vz=r[6+c],d=(x*vx+y*vy+z*vz)*(1-cos);
                        r[c]=vx*cos+(y*vz-z*vy)*sin+x*d;
                        r[3+c]=vy*cos+(z*vx-x*vz)*sin+y*d;
                        r[6+c]=vz*cos+(x*vy-y*vx)*sin+z*d;
                    }
                }
                if(angle>1e-6)throw new InvalidOperationException("Body fit did not converge");
                var body=new double[count*3];
                for(int i=0;i<count;i++)for(int col=0;col<3;col++)
                    body[3*i+col]=r[col]*q[3*i]+r[3+col]*q[3*i+1]+r[6+col]*q[3*i+2];
                return body;
            }
            public double Rms(double[] body,double[] reference,out double peak,out int node)
            {
                reference=reference??rest;double sum=0;peak=0;node=-1;
                for(int i=0;i<count;i++)
                {
                    double x=body[3*i]-reference[3*i],y=body[3*i+1]-reference[3*i+1],z=body[3*i+2]-reference[3*i+2];
                    double d=x*x+y*y+z*z;sum+=mass[i]*d;
                    if(!Powertrain(i)&&d>peak*peak){peak=Math.Sqrt(d);node=i;}
                }
                return Math.Sqrt(sum/total);
            }
            // Block centroid offsets from the undeformed position, body frame.
            public void Blocks(double[] body,out double engine,out double transmission)
            {
                double Offset(int start)
                {
                    double x=0,y=0,z=0;
                    for(int i=start;i<start+8;i++){x+=body[3*i]-rest[3*i];y+=body[3*i+1]-rest[3*i+1];z+=body[3*i+2]-rest[3*i+2];}
                    return Math.Sqrt(x*x+y*y+z*z)/8;
                }
                engine=Offset(IntegratedPowertrainChassis.EngineStart);transmission=Offset(IntegratedPowertrainChassis.TransmissionStart);
            }
            public void Plastic(NodeBeamSolver solver,out double peakStrain,out int yielded,out double crush)
            {
                peakStrain=crush=0;yielded=0;
                for(int i=0;i<solver.BeamCount;i++)
                {
                    double strain=Math.Abs(solver.RestLength(i)/(double)solver.OriginalLength(i)-1);
                    if(strain>1e-6)yielded++;
                    peakStrain=Math.Max(peakStrain,strain);
                }
                for(int i=0;i<solver.CrushCount;i++)crush=Math.Max(crush,solver.CrushPermanentCompression(i));
            }
        }

        // Scripted driver. Feedback only on pose and speed, so it is
        // deterministic. Near the pad edge it steers back to the middle,
        // because the player build pauses when the car leaves the pad.
        private static RefinedSpatialDrivingSession.Input Drive(RefinedSpatialDrivingSession s,Phase phase,int cycle)
        {
            double speed=s.ForwardSpeed,cruise=CruiseSpeed[cycle%CruiseSpeed.Length],amplitude=SteerAmplitude[cycle%SteerAmplitude.Length];
            if(phase==Phase.Brake||phase==Phase.ReverseBrake||phase==Phase.FinalBrake)
                return new RefinedSpatialDrivingSession.Input(brake:true);
            if(phase==Phase.Reverse)return new RefinedSpatialDrivingSession.Input(reverse:true,steer:cycle%2==0?.5f:-.5f);
            var center=s.Center;var heading=s.Heading;
            var ahead=center+heading*(float)(1.5*Math.Max(0,speed));
            bool guard=Math.Abs(ahead.x)>26||ahead.z<-20||ahead.z>105;
            double toX=-center.x,toZ=45-center.z;
            double error=Math.Atan2(heading.z*toX-heading.x*toZ,heading.x*toX+heading.z*toZ);
            double steer=phase==Phase.Left?-amplitude:phase==Phase.Right?amplitude:0;
            if(guard||((phase==Phase.Launch||phase==Phase.Relaunch)&&toX*toX+toZ*toZ>400))steer=Clamp(1.5*error,-.8,.8);
            double target=guard?Math.Min(8,cruise):phase==Phase.Launch||phase==Phase.Relaunch?25:cruise;
            return new RefinedSpatialDrivingSession.Input((float)Clamp((target-speed)*.6,0,1),0f,
                speed>target+1.5?.35f:0f,(float)steer);
        }

        private sealed class Window
        {
            public double SpeedMin=double.MaxValue,SpeedMax=double.MinValue,Roll,Pitch,ShapeRms,ShapeNode,
                EngineBlock,Transmission,Momentum,MomentumSum,Engine,StepSum,StepMax;
            public Vector3 MomentumVector;public int Ticks;public long Allocated;
            public readonly List<double> Steps=new List<double>();
        }
        private sealed class Trial
        {
            public string Name;public int Ticks,BrokenBeams;public bool Completed;
            public readonly List<string> Failures=new List<string>();
            private readonly HashSet<string> seen=new HashSet<string>();
            // First occurrence only; the drive continues so later damage and
            // the full history stay visible instead of hiding behind a throw.
            public void Check(bool ok,int tick,string key,string detail)
            {
                if(!ok&&seen.Add(key))Failures.Add(FormattableString.Invariant($"tick {tick} ({tick*(double)Dt:F2}s) {key}: {detail}"));
            }
        }

        private static Trial Simulate(bool advanced,bool extended,int horizon,string prefix)
        {
            var trial=new Trial{Name=advanced?"advanced":"default"};
            var session=Create(advanced);var rig=session.Rig;var solver=rig.Solver;var model=rig.Model;
            var shape=new Shape(model,solver);
            string path=prefix+"-"+trial.Name;
            using var minutes=new StreamWriter(path+"-minutes.csv");
            using var cycles=new StreamWriter(path+"-cycles.csv");
            using var samples=new StreamWriter(path+"-samples.csv");
            minutes.WriteLine("minute,ticks,speed_min_m_s,speed_max_m_s,peak_abs_roll_deg,peak_abs_pitch_deg,peak_shape_rms_m,peak_shape_node_m,peak_engine_offset_m,peak_transmission_offset_m,broken_beams,broken_guides,detached_wheels,peak_momentum_residual_ns,mean_momentum_residual_ns,net_momentum_residual_x_ns,net_momentum_residual_y_ns,net_momentum_residual_z_ns,peak_engine_residual_j,cumulative_engine_residual_j,cumulative_brake_heat_residual_j,cumulative_tire_heat_residual_j,cumulative_thermal_residual_j,body_energy_residual_j,body_energy_work_j,mean_step_ms,p50_step_ms,p95_step_ms,max_step_ms,allocated_bytes_per_tick,rotor_c,brake_factor,brake_wear,brake_heat_damage,fluid_c,vapor,tire_c,tire_wear,engine_c,clutch_c,gearbox_c,coolant_j,engine_damage,clutch_damage,yielded_beams,peak_plastic_strain,permanent_crush_m");
            cycles.WriteLine("cycle,tick,standing_speed_m_s,launch_peak_m_s,reverse_peak_m_s,brake_end_m_s,stop_distance_m,brake_entry_m_s,rest_shape_rms_m,rest_shape_node_m,rest_engine_offset_m,rest_transmission_offset_m,creep_rms_m,creep_node_m,creep_node,single_tick_creep_node_m,ringing_node_m,ringing_node,peak_hub_creep_m,peak_abs_roll_deg,rest_roll_deg,yielded_beams,peak_plastic_strain,permanent_crush_m,rest_body_energy_j");
            samples.WriteLine("tick,cycle,phase,x_m,z_m,forward_m_s,horizontal_m_s,steering_deg,roll_deg,pitch_deg,height_m,shape_rms_m,shape_node_m,shape_node,engine_offset_m,transmission_offset_m,throttle,brake,gear,engine_rpm,momentum_residual_ns,step_ms");
            var plan=extended?FullCycle:ShortCycle;
            var window=new Window();
            double engineSum=0,brakeHeatSum=0,tireHeatSum=0,thermalSum=0,firstMean=0,firstStep=0,lastMean=0,lastStep=0,firstEngine=0,lastEngine=0,firstTransmission=0,lastTransmission=0;
            double Heat()
            {
                if(!advanced)return 0;
                double q=rig.BrakeFluid(0).Heat+rig.BrakeFluid(1).Heat;
                for(int w=0;w<4;w++)q+=rig.BrakeThermal((RefinedSuspensionSupport.Corner)w).Heat;
                return q;
            }
            // Hubs relative to the body, in heading-aligned coordinates.
            Vector3[] Hubs()
            {
                var pose=rig.Attitude();var hubs=new Vector3[4];
                for(int w=0;w<4;w++)
                {
                    var d=rig.HubPosition((RefinedSuspensionSupport.Corner)w)-session.Center;
                    hubs[w]=new Vector3(Vector3.Dot(d,pose.Right),Vector3.Dot(d,pose.Up),Vector3.Dot(d,pose.Forward));
                }
                return hubs;
            }
            double[] firstRest=null,firstEnd=null;var standing=new List<double[]>();var standingHubs=new Vector3[4];Vector3[] firstHubs=null;
            double launchPeak=0,reversePeak=0,brakeEnd=0,brakeEntry=0,stopDistance=0,cycleRoll=0;
            int tick=0,minute=0,broken=0;long topology=solver.TopologyRevision;
            double shapeRms=0,shapePeak=0;int shapeNode=-1;
            var watch=Stopwatch.StartNew();
            void CloseMinute()
            {
                window.Steps.Sort();
                double Quantile(double q)=>window.Steps[Math.Min(window.Steps.Count-1,(int)(q*window.Steps.Count))];
                double mean=window.StepSum/window.Ticks,residual=window.MomentumSum/window.Ticks;
                if(minute==0){firstMean=residual;firstStep=mean;firstEngine=window.EngineBlock;firstTransmission=window.Transmission;}
                lastMean=residual;lastStep=mean;lastEngine=window.EngineBlock;lastTransmission=window.Transmission;
                double rotor=0,factor=1,wear=0,damage=0,tireC=0,tireWear=0,fluid=0,vapor=0;
                if(advanced)
                {
                    for(int w=0;w<4;w++)
                    {
                        var c=(RefinedSuspensionSupport.Corner)w;
                        rotor=Math.Max(rotor,rig.BrakeThermal(c).TemperatureC);factor=Math.Min(factor,rig.EffectiveBrakeFactor(c));
                        wear=Math.Max(wear,rig.BrakeWear(c).Wear);damage=Math.Max(damage,rig.BrakeWear(c).HeatDamage);
                        tireC=Math.Max(tireC,rig.TireCondition(c).TemperatureC);tireWear=Math.Max(tireWear,rig.TireCondition(c).Wear);
                    }
                    for(int c=0;c<2;c++){fluid=Math.Max(fluid,rig.BrakeFluid(c).TemperatureC);vapor=Math.Max(vapor,rig.BrakeFluid(c).VaporFraction);}
                }
                shape.Plastic(solver,out double plastic,out int yielded,out double crush);
                double bodyResidual=0,bodyWork=0;
                if(solver.EnergyTrackingEnabled)
                {
                    bodyResidual=solver.EnergyBalanceResidual();
                    bodyWork=solver.AxialDampingLoss+solver.AxialPlasticLoss+solver.TotalContactKineticLoss;
                }
                minutes.WriteLine(Csv(minute+1,window.Ticks,window.SpeedMin,window.SpeedMax,window.Roll,window.Pitch,window.ShapeRms,window.ShapeNode,window.EngineBlock,window.Transmission,
                    broken,rig.BrokenGuideCount,rig.DetachedWheelCount,window.Momentum,residual,window.MomentumVector.x,window.MomentumVector.y,window.MomentumVector.z,
                    window.Engine,engineSum,brakeHeatSum,tireHeatSum,thermalSum,bodyResidual,bodyWork,mean,Quantile(.5),Quantile(.95),window.StepMax,window.Allocated/window.Ticks,
                    rotor,factor,wear,damage,fluid,vapor,tireC,tireWear,session.ThermalState.EngineC,session.ThermalState.ClutchC,session.ThermalState.GearboxC,
                    session.CoolingState.Total,session.WearState.EngineDamage,session.WearState.ClutchDamage,yielded,plastic,crush));
                minutes.Flush();samples.Flush();
                Console.WriteLine(FormattableString.Invariant($"VECTOR LAB ENDURANCE DRIVE | {trial.Name} | minute {minute+1} | tick {tick} | speed {window.SpeedMin:F2}..{window.SpeedMax:F2} | roll {window.Roll:F2} | shape {window.ShapeRms:F4}/{window.ShapeNode:F4} m | engine/transmission {window.EngineBlock:F3}/{window.Transmission:F3} m | broken {broken}/{rig.BrokenGuideCount}/{rig.DetachedWheelCount} | residual {window.Momentum:F4} Ns | step {mean:F3} ms | rotor {rotor:F0} C | failures {trial.Failures.Count}"));
                minute++;window=new Window();
            }
            try
            {
                for(int cycle=0;tick<horizon;cycle++)
                {
                    launchPeak=reversePeak=stopDistance=cycleRoll=0;standing.Clear();Array.Clear(standingHubs,0,4);
                    foreach(var segment in plan)
                    {
                        if(tick>=horizon)break;
                        var phase=segment.Kind;var phaseStart=session.Center;
                        if(phase==Phase.Brake)brakeEntry=session.ForwardSpeed;
                        for(int n=0;n<segment.Ticks&&tick<horizon;n++)
                        {
                            var input=Drive(session,phase,cycle);
                            double oldHeat=Heat();var before=rig.Momentum();
                            long memory=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                            var result=session.Step(input);
                            double step=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency;
                            window.Allocated+=GC.GetAllocatedBytesForCurrentThread()-memory;
                            tick++;
                            var residual=rig.Momentum()-before-result.GroundImpulse-result.GravityImpulse-result.TireImpulse-result.BodyContactImpulse;
                            double error=residual.magnitude;
                            trial.Check(Finite(error)&&error<MaxMomentumResidual,tick,"momentum residual",Csv(error)+" Ns");
                            trial.Check(result.MaxAngularResidual<1e-6&&result.MaxDifferentialResidual<1e-6,tick,"angular residual",Csv(result.MaxAngularResidual,result.MaxDifferentialResidual));
                            trial.Check(result.TireLoss>=-1e-7&&result.BrakeLoss>=-1e-7&&result.DifferentialLoss>=-1e-7&&result.PressureRollingLoss>=-1e-7,
                                tick,"negative loss",Csv(result.TireLoss,result.BrakeLoss,result.DifferentialLoss,result.PressureRollingLoss));
                            trial.Check(Math.Abs(result.EngineEnergyResidual)<1e-4,tick,"engine energy residual",Csv(result.EngineEnergyResidual)+" J");
                            engineSum+=result.EngineEnergyResidual;
                            if(advanced)
                            {
                                double cooled=0;
                                for(int w=0;w<4;w++)
                                {
                                    var c=(RefinedSuspensionSupport.Corner)w;
                                    cooled+=rig.LastBrakeThermal(c).Cooled;tireHeatSum+=rig.LastTireCondition(c).Residual;
                                }
                                for(int c=0;c<2;c++)cooled+=rig.LastBrakeFluid(c).Cooled;
                                double heatResidual=Heat()-oldHeat+cooled-result.BrakeLoss;brakeHeatSum+=heatResidual;
                                trial.Check(Math.Abs(heatResidual)<1e-5*Math.Max(1,result.BrakeLoss),tick,"brake heat residual",Csv(heatResidual)+" J");
                                thermalSum+=session.LastThermalTick.Residual;
                            }
                            double forward=session.ForwardSpeed;var center=session.Center;var pose=rig.Attitude();
                            var velocity=solver.Momentum()/rig.SprungMass;
                            double horizontal=Math.Sqrt((double)velocity.x*velocity.x+(double)velocity.z*velocity.z);
                            double roll=pose.RollDegrees,pitch=pose.PitchDegrees;
                            bool finite=Finite(forward)&&Finite(roll)&&Finite(pitch)&&Finite(center)&&Finite(horizontal);
                            for(int i=0;finite&&i<model.NodeCount;i++)finite=Finite(solver.Position(i))&&Finite(solver.Velocity(i));
                            for(int w=0;finite&&w<4;w++)
                            {
                                var c=(RefinedSuspensionSupport.Corner)w;
                                finite=Finite(rig.HubPosition(c))&&Finite(rig.HubVelocity(c))&&Finite(rig.AngularSpeed(c));
                            }
                            trial.Check(finite,tick,"non-finite state",phase.ToString());
                            if(!finite)throw new InvalidOperationException("Non-finite vehicle state");
                            trial.Check(horizontal<=MaxSpeed,tick,"runaway speed",Csv(horizontal)+" m/s");
                            trial.Check(Math.Abs(roll)<=MaxTilt&&Math.Abs(pitch)<=MaxTilt&&pose.Up.y>0,tick,"body tilt",Csv(roll,pitch)+" deg "+phase);
                            trial.Check(Math.Abs(center.x)<=RefinedDrivingTrack.HalfWidth&&center.z>=RefinedDrivingTrack.MinZ&&center.z<=RefinedDrivingTrack.MaxZ,
                                tick,"left the pad",Csv(center.x,center.z));
                            if(solver.TopologyRevision!=topology||broken>0)
                            {
                                topology=solver.TopologyRevision;broken=0;
                                for(int i=0;i<solver.BeamCount;i++)if(solver.IsBroken(i))
                                {
                                    broken++;var b=model.Beam(i);
                                    trial.Check(false,tick,"broken beam "+i,Csv(b.A,b.B)+" "+phase+" cycle "+(cycle+1));
                                }
                            }
                            trial.Check(rig.BrokenGuideCount==0,tick,"broken guide",phase+" cycle "+(cycle+1)+" | "+GuideDetail(rig));
                            trial.Check(rig.DetachedWheelCount==0,tick,"detached wheel",phase+" cycle "+(cycle+1)+" | "+GuideDetail(rig));
                            if(tick%ShapeInterval==0)
                            {
                                var current=shape.BodyFrame(rig);
                                shapeRms=shape.Rms(current,null,out shapePeak,out shapeNode);
                                shape.Blocks(current,out double engineBlock,out double transmission);
                                window.EngineBlock=Math.Max(window.EngineBlock,engineBlock);window.Transmission=Math.Max(window.Transmission,transmission);
                                window.ShapeRms=Math.Max(window.ShapeRms,shapeRms);window.ShapeNode=Math.Max(window.ShapeNode,shapePeak);
                                trial.Check(shapeRms<=MaxShapeRms&&shapePeak<=MaxShapeNode,tick,"body shape",Csv(shapeRms,shapePeak,shapeNode)+" "+phase+" cycle "+(cycle+1));
                                samples.WriteLine(Csv(tick,cycle+1,phase,center.x,center.z,forward,horizontal,session.Steering,roll,pitch,center.y,
                                    shapeRms,shapePeak,shapeNode,engineBlock,transmission,input.ThrottlePedal,input.BrakePedal,session.Powertrain.Gear,session.Powertrain.EngineRpm,error,step));
                            }
                            if(phase==Phase.FinalBrake&&n>=segment.Ticks-StandingTicks&&(segment.Ticks-1-n)%StandingInterval==0)
                            {
                                standing.Add(shape.BodyFrame(rig));var now=Hubs();
                                for(int w=0;w<4;w++)standingHubs[w]+=now[w];
                            }
                            window.Ticks++;window.SpeedMin=Math.Min(window.SpeedMin,forward);window.SpeedMax=Math.Max(window.SpeedMax,forward);
                            window.Roll=Math.Max(window.Roll,Math.Abs(roll));window.Pitch=Math.Max(window.Pitch,Math.Abs(pitch));cycleRoll=Math.Max(cycleRoll,Math.Abs(roll));
                            window.Momentum=Math.Max(window.Momentum,error);window.MomentumSum+=error;window.MomentumVector+=residual;
                            window.Engine=Math.Max(window.Engine,Math.Abs(result.EngineEnergyResidual));
                            window.StepSum+=step;window.StepMax=Math.Max(window.StepMax,step);window.Steps.Add(step);
                            if(phase==Phase.Launch)launchPeak=Math.Max(launchPeak,forward);
                            if(phase==Phase.Reverse)reversePeak=Math.Min(reversePeak,forward);
                            if(tick%MinuteTicks==0)CloseMinute();
                        }
                        if(phase==Phase.Brake){brakeEnd=session.ForwardSpeed;var d=session.Center-phaseStart;stopDistance=Math.Sqrt(d.x*d.x+d.z*d.z);}
                        if(phase==Phase.Brake||phase==Phase.ReverseBrake||phase==Phase.FinalBrake)
                            trial.Check(Math.Abs(session.ForwardSpeed)<StoppedSpeed,tick,"did not stop",phase+" cycle "+(cycle+1)+" "+Csv(session.ForwardSpeed)+" m/s");
                        // The car must still be drivable, not merely intact.
                        if(phase==Phase.Launch)trial.Check(launchPeak>=LaunchSpeed,tick,"weak launch",Csv(launchPeak)+" m/s cycle "+(cycle+1));
                        if(phase==Phase.Reverse)trial.Check(reversePeak<=-ReverseSpeed,tick,"weak reverse",Csv(reversePeak)+" m/s cycle "+(cycle+1));
                    }
                    var end=standing[standing.Count-1];var body=new double[end.Length];var hubs=new Vector3[4];
                    foreach(var pose in standing)for(int i=0;i<body.Length;i++)body[i]+=pose[i]/standing.Count;
                    for(int w=0;w<4;w++)hubs[w]=standingHubs[w]/standing.Count;
                    if(firstRest==null){firstRest=body;firstEnd=end;firstHubs=hubs;}
                    shape.Rms(end,firstEnd,out double singlePeak,out _);
                    double ringing=0;int ringingNode=-1;
                    foreach(var pose in standing)
                    {
                        shape.Rms(pose,body,out double amplitude,out int node);
                        if(amplitude>ringing){ringing=amplitude;ringingNode=node;}
                    }
                    shape.Blocks(body,out double restEngine,out double restTransmission);
                    double restRms=shape.Rms(body,null,out double restPeak,out _);
                    double creep=shape.Rms(body,firstRest,out double creepPeak,out int creepNode),hubCreep=0;
                    for(int w=0;w<4;w++)hubCreep=Math.Max(hubCreep,(hubs[w]-firstHubs[w]).magnitude);
                    trial.Check(creep<=MaxCreepRms&&creepPeak<=MaxCreepNode&&hubCreep<=MaxCreepNode,tick,"standing shape creep",Csv(creep,creepPeak,creepNode,hubCreep)+" cycle "+(cycle+1));
                    shape.Plastic(solver,out double plastic,out int yielded,out double crush);
                    cycles.WriteLine(Csv(cycle+1,tick,session.ForwardSpeed,launchPeak,reversePeak,brakeEnd,stopDistance,brakeEntry,restRms,restPeak,restEngine,restTransmission,creep,creepPeak,creepNode,singlePeak,ringing,ringingNode,hubCreep,
                        cycleRoll,rig.Attitude().RollDegrees,yielded,plastic,crush,solver.MechanicalEnergy()));
                    cycles.Flush();
                }
                trial.Completed=tick==horizon&&session.Ticks==horizon;
            }
            catch(Exception e){trial.Check(false,tick,"simulation stopped",e.GetType().Name+" "+e.Message);}
            if(window.Ticks>0)CloseMinute();
            trial.Ticks=tick;trial.BrokenBeams=broken;
            trial.Check(trial.Completed,tick,"incomplete drive",tick+"/"+horizon);
            trial.Check(!extended||lastMean<=MaxResidualGrowth*firstMean,tick,"momentum residual drift",Csv(firstMean,lastMean)+" Ns mean");
            trial.Check(!extended||(lastEngine<=MaxPowertrainGrowth*firstEngine&&lastTransmission<=MaxPowertrainGrowth*firstTransmission),
                tick,"powertrain offset growth",Csv(firstEngine,lastEngine,firstTransmission,lastTransmission)+" m");
            // Wall clock is reported, never gated: other work shares the PC.
            Console.WriteLine(FormattableString.Invariant($"VECTOR LAB ENDURANCE DRIVE TRIAL | {trial.Name} | ticks {tick}/{horizon} | {(trial.Failures.Count==0?"PASS":"FAIL")} | mean residual first/last {firstMean:E3}/{lastMean:E3} Ns | step first/last {firstStep:F3}/{lastStep:F3} ms | wall {watch.Elapsed.TotalSeconds:F1} s"));
            foreach(string failure in trial.Failures)Console.WriteLine("VECTOR LAB ENDURANCE DRIVE FAILURE | "+trial.Name+" | "+failure);
            return trial;
        }
        private static string GuideDetail(RefinedSpatialSuspension rig)
        {
            if(rig.BrokenGuideCount==0)return "";
            var parts=new List<string>();
            for(int w=0;w<4;w++)for(int slot=0;slot<2;slot++)
            {
                var c=(RefinedSuspensionSupport.Corner)w;var f=rig.Failure(c,slot);
                if(f.Cause!=RefinedSpatialSuspension.FailureCause.None)parts.Add(FormattableString.Invariant($"{c}/{slot} {f.Cause} strain {f.Strain:F4}"));
            }
            return string.Join("; ",parts);
        }

        // Independent vehicles, one thread each. Extended is explicit only.
        public static void Run(bool extended=false)
        {
            int horizon=0;
            foreach(var segment in extended?FullCycle:ShortCycle)horizon+=segment.Ticks;
            if(extended)horizon=ExtendedTicks;
            Directory.CreateDirectory("Logs/ResearchHarness");
            string prefix="Logs/ResearchHarness/spatial-endurance-drive-"+(extended?"extended":"ci");
            var trials=new Trial[2];
            Parallel.For(0,2,new ParallelOptions{MaxDegreeOfParallelism=2},i=>trials[i]=Simulate(i==1,extended,horizon,prefix));
            using(var verdict=new StreamWriter(prefix+"-failures.csv"))
            {
                verdict.WriteLine("trial,ticks,completed,failure");
                foreach(var trial in trials)
                {
                    if(trial.Failures.Count==0)verdict.WriteLine(trial.Name+","+trial.Ticks+","+trial.Completed+",none");
                    foreach(string failure in trial.Failures)verdict.WriteLine(trial.Name+","+trial.Ticks+","+trial.Completed+",\""+failure.Replace("\"","'")+"\"");
                }
            }
            int failed=0;foreach(var trial in trials)if(trial.Failures.Count>0)failed++;
            if(failed>0)throw new InvalidOperationException("Endurance drive failed in "+failed+" of 2 configurations | "+prefix+"-failures.csv");
            Console.WriteLine("VECTOR LAB SPATIAL ENDURANCE DRIVE PASS | "+horizon+" ticks x 2 | "+prefix);
        }
    }
}
