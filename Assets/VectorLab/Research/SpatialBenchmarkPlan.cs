using System;

namespace VectorLab.Research
{
    // Shared, deterministic workload for timed and instrumented player runs.
    public static class SpatialBenchmarkPlan
    {
        public const int WarmupTicks=120;
        public const int TotalTicks=960;
        public readonly struct Phase
        {
            public readonly string Name;
            public readonly int Ticks;
            public readonly RefinedSpatialDrivingSession.Input Input;
            public Phase(string name,int ticks,RefinedSpatialDrivingSession.Input input)
            {Name=name;Ticks=ticks;Input=input;}
        }
        // Everything the spatial player can switch on at once: advanced tires,
        // brakes and assists plus the full physical powertrain. Mirrors the
        // session built by RefinedSkinPreview with the drift lab off.
        public static RefinedSpatialDrivingSession CreateAdvancedSession(StaticBoxContact[] obstacles=null,RefinedSpatialRoad road=null,CarSpec car=null)=>new RefinedSpatialDrivingSession(car:car,differential:
            RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:obstacles,road:road,experimentalHillHold:true,
            experimentalCamberTraction:true,experimentalLoadSensitivity:true,experimentalTireRelaxation:true,
            experimentalTireCondition:true,experimentalTirePressure:true,experimentalPressureMechanics:true,
            experimentalLowSpeedTraction:true,experimentalLowSpeedBrakeCoupling:true,experimentalMechanicalParking:true,
            experimentalBrakeThermal:true,experimentalBrakeWear:true,experimentalBrakeHydraulics:true,
            experimentalBrakeFluid:true,experimentalBrakePressure:true,experimentalAbs:true,experimentalAbsValve:true,
            experimentalTcs:true,experimentalEbd:true,experimentalEsc:true,experimentalEscRoadFrame:true,
            experimentalRsc:true,experimentalRscBrake:true,experimentalRscRoadFrame:true,
            experimentalAssistStabilization:true,experimentalAssistFailsafe:true,
            experimentalPhysicalPowertrain:true,experimentalDrivetrainLosses:true,experimentalThermal:true,
            experimentalThermalProtection:true,experimentalCoolingCircuit:true,experimentalCoolingDamage:true,
            experimentalPowertrainWear:true,experimentalStructuralPowertrain:true);
        public static Phase[] CreatePhases()=>new[]{
            new Phase("launch",360,new RefinedSpatialDrivingSession.Input(gas:true)),
            new Phase("steer",240,new RefinedSpatialDrivingSession.Input(gas:true,steer:.6f)),
            new Phase("brake",240,new RefinedSpatialDrivingSession.Input(brake:true)),
            new Phase("reverse",120,new RefinedSpatialDrivingSession.Input(reverse:true))
        };

        // Fresh array for each run; do not let the caller mutate global order.
        public static bool[] AxialComparisonOrder()=>new[]{false,true,true,false};

        // Exact state comparison outside the timed loop, shared by runtime and
        // .NET checks. This is a parity check, not a vehicle calibration.
        public static void RequireAxialParity(RefinedSpatialDrivingSession a,RefinedSpatialDrivingSession b)
        {
            var sa=a.Rig.Solver;var sb=b.Rig.Solver;
            bool Same(UnityEngine.Vector3 x,UnityEngine.Vector3 y)=>x.x==y.x&&x.y==y.y&&x.z==y.z;
            void Fail(string part)=>throw new InvalidOperationException("Axial parity mismatch: "+part+" at tick "+a.Ticks);
            if(a.Ticks!=b.Ticks||a.Substeps!=b.Substeps||a.Steering!=b.Steering||
                a.ForwardSpeed!=b.ForwardSpeed||a.Powertrain.Gear!=b.Powertrain.Gear||
                sa.NodeCount!=sb.NodeCount||sa.BeamCount!=sb.BeamCount)Fail("session");
            for(int i=0;i<sa.NodeCount;i++)
                if(!Same(sa.Position(i),sb.Position(i))||!Same(sa.Velocity(i),sb.Velocity(i)))Fail("node "+i);
            for(int i=0;i<sa.BeamCount;i++)
            {
                if(sa.RestLength(i)!=sb.RestLength(i)||sa.IsBroken(i)!=sb.IsBroken(i))Fail("beam "+i);
                var x=sa.Failure(i);var y=sb.Failure(i);
                if(x.Cause!=y.Cause||x.Time!=y.Time||x.Strain!=y.Strain||
                    x.AxialForce!=y.AxialForce||x.EnergyLoss!=y.EnergyLoss)Fail("fracture "+i);
            }
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                if(!Same(a.Rig.HubPosition(c),b.Rig.HubPosition(c))||
                    !Same(a.Rig.HubVelocity(c),b.Rig.HubVelocity(c))||
                    a.Rig.Rpm(c)!=b.Rig.Rpm(c)||a.Rig.IsWheelDetached(c)!=b.Rig.IsWheelDetached(c))
                    Fail("hub "+i);
            }
            if(sa.EnergyBalanceResidual()!=sb.EnergyBalanceResidual()||
                sa.AxialPlasticLoss!=sb.AxialPlasticLoss||sa.AxialDampingLoss!=sb.AxialDampingLoss||
                sa.FractureEnergyLoss!=sb.FractureEnergyLoss||
                !Same(sa.ContactImpulse,sb.ContactImpulse)||sa.FaceContactImpulseCount!=sb.FaceContactImpulseCount)
                Fail("ledger");
        }

        // Nearest-rank percentile. Clone so that the original tick order survives.
        public static double Percentile(double[] samples,double p)
        {
            if(samples==null||samples.Length==0||double.IsNaN(p)||p<=0||p>1)
                throw new ArgumentException("Invalid benchmark percentile");
            var sorted=(double[])samples.Clone();
            foreach(double sample in sorted)
                if(double.IsNaN(sample)||double.IsInfinity(sample)||sample<0)
                    throw new ArgumentException("Invalid benchmark duration");
            Array.Sort(sorted);
            return sorted[(int)Math.Ceiling(sorted.Length*p)-1];
        }
    }
}
