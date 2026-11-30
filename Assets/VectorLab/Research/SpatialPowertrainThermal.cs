using System;

namespace VectorLab.Research
{
    // Four independent lumped thermal masses above a fixed ambient.
    // Combustion waste heat is an explicitly external estimate, not part
    // of the audited mechanical work. Optional protection is evaluated by
    // the driving session. Optional lumped coolant circuit; no permanent damage.
    public static class SpatialPowertrainThermal
    {
        public const double AmbientC=20,EngineCapacity=80000,ClutchCapacity=6000,
            GearboxCapacity=18000,FinalDriveCapacity=12000;
        public const double CombustionWasteHeatRatio=1.5;
        // Synthetic protection curves, not calibrated material failure limits.
        public const double EngineFadeStartC=105,EngineFadeEndC=140,EngineMinimumFactor=.35;
        public const double ClutchFadeStartC=180,ClutchFadeEndC=350,ClutchMinimumFactor=.2;
        public readonly struct Protection
        {
            public readonly double EngineFactor,ClutchFactor;
            public Protection(double engine,double clutch){EngineFactor=engine;ClutchFactor=clutch;}
            public static Protection Unrestricted=>new Protection(1,1);
        }
        public static Protection EvaluateProtection(Heat heat)
        {
            double Fade(double temperature,double start,double end,double minimum)
            {
                if(temperature<=start)return 1;
                if(temperature>=end)return minimum;
                return 1-(1-minimum)*(temperature-start)/(end-start);
            }
            return new Protection(Fade(heat.EngineC,EngineFadeStartC,EngineFadeEndC,EngineMinimumFactor),
                Fade(heat.ClutchC,ClutchFadeStartC,ClutchFadeEndC,ClutchMinimumFactor));
        }
        private static bool Nonnegative(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x)&&x>=0;
        public readonly struct Heat
        {
            public readonly double Engine,Clutch,Gearbox,FinalDrive;
            public Heat(double engine,double clutch,double gearbox,double finalDrive)
            {
                if(!Nonnegative(engine)||!Nonnegative(clutch)||!Nonnegative(gearbox)||!Nonnegative(finalDrive)||
                    !Nonnegative(engine+clutch+gearbox+finalDrive))throw new ArgumentException("Invalid thermal energy");
                Engine=engine;Clutch=clutch;Gearbox=gearbox;FinalDrive=finalDrive;
            }
            public double Total=>Engine+Clutch+Gearbox+FinalDrive;
            public double EngineC=>AmbientC+Engine/EngineCapacity;
            public double ClutchC=>AmbientC+Clutch/ClutchCapacity;
            public double GearboxC=>AmbientC+Gearbox/GearboxCapacity;
            public double FinalDriveC=>AmbientC+FinalDrive/FinalDriveCapacity;
        }
        public readonly struct Result
        {
            public readonly Heat Stored,Input,Cooled;
            public readonly double EstimatedCombustionHeat,Residual;
            public readonly bool CoolingCircuitEnabled;
            public readonly SpatialCoolingCircuit.Result Cooling;
            public double TotalStored=>Stored.Total+Cooling.Stored.Total;
            public double TotalRejected=>Cooled.Total+Cooling.RadiatorToAir+Cooling.LeakedHeat;
            public Result(Heat stored,Heat input,Heat cooled,double estimated,double residual,
                bool coolingEnabled=false,SpatialCoolingCircuit.Result cooling=default)
            {Stored=stored;Input=input;Cooled=cooled;EstimatedCombustionHeat=estimated;Residual=residual;
                CoolingCircuitEnabled=coolingEnabled;Cooling=cooling;}
        }
        // Inputs are tick-integrated joules, not watts. Deposit once, then
        // integrate Newton cooling exactly for the held airflow over the tick.
        // This split is first-order for continuous heat generation.
        public static Result Step(Heat previous,double combustionWork,double engineDragLoss,double clutchLoss,
            double gearLoss,double finalDriveLoss,double differentialLoss,double speed,double dt,
            SpatialCoolingCircuit.State? cooling=null,double engineRpm=0,double radiatorDamage=0)
        {
            if(!Nonnegative(combustionWork)||!Nonnegative(engineDragLoss)||!Nonnegative(clutchLoss)||
                !Nonnegative(gearLoss)||!Nonnegative(finalDriveLoss)||!Nonnegative(differentialLoss)||
                !Nonnegative(speed)||speed>300||!Nonnegative(dt)||dt<=0||dt>1)
                throw new ArgumentException("Invalid thermal operating point");
            double estimated=combustionWork*CombustionWasteHeatRatio;
            var input=new Heat(engineDragLoss+estimated,clutchLoss,gearLoss,finalDriveLoss+differentialLoss);
            var hot=new Heat(previous.Engine+input.Engine,previous.Clutch+input.Clutch,
                previous.Gearbox+input.Gearbox,previous.FinalDrive+input.FinalDrive);
            // Synthetic conductances in W/K: baseline still-air heat loss
            // plus bounded speed-dependent airflow. With the explicit
            // radiator loop retain only a smaller direct engine-air path.
            double airflow=Math.Min(30,speed);
            double Cool(double energy,double capacity,double conductance)=>
                energy*Math.Exp(-conductance*dt/capacity);
            var stored=new Heat(Cool(hot.Engine,EngineCapacity,cooling.HasValue?20+2*airflow:100+12*airflow),
                Cool(hot.Clutch,ClutchCapacity,12+2*airflow),
                Cool(hot.Gearbox,GearboxCapacity,20+3*airflow),
                Cool(hot.FinalDrive,FinalDriveCapacity,16+2*airflow));
            var cooled=new Heat(hot.Engine-stored.Engine,hot.Clutch-stored.Clutch,
                hot.Gearbox-stored.Gearbox,hot.FinalDrive-stored.FinalDrive);
            if(cooling.HasValue)
            {
                var loop=SpatialCoolingCircuit.Step(stored.Engine,cooling.Value,engineRpm,speed,dt,radiatorDamage);
                stored=new Heat(loop.EngineHeat,stored.Clutch,stored.Gearbox,stored.FinalDrive);
                double combined=stored.Total+loop.Stored.Total-previous.Total-cooling.Value.Total-input.Total+
                    cooled.Total+loop.RadiatorToAir+loop.LeakedHeat;
                if(double.IsNaN(combined)||double.IsInfinity(combined)||
                    Math.Abs(combined)>1e-9*Math.Max(1,hot.Total+cooling.Value.Total))
                    throw new InvalidOperationException("Combined thermal circuit audit failed");
                return new Result(stored,input,cooled,estimated,combined,true,loop);
            }
            double residual=stored.Total-previous.Total-input.Total+cooled.Total;
            if(double.IsNaN(residual)||double.IsInfinity(residual)||Math.Abs(residual)>1e-9*Math.Max(1,hot.Total))
                throw new InvalidOperationException("Powertrain thermal audit failed");
            return new Result(stored,input,cooled,estimated,residual);
        }
    }
}
