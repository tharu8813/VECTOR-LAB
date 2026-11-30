using System;

namespace VectorLab.Research
{
    // Read-only presentation snapshot. Never advances the solver or
    // mutates damage/temperature. Missing diagnostics are explicit.
    public readonly struct SpatialPowertrainHudData
    {
        [Flags] public enum Warning
        { None=0,EngineHot=1,ClutchHot=2,LowCoolant=4,DryCoolant=8,Leak=16,Wear=32,Structure=64,EngineFailed=128,TransferFailed=256 }
        public readonly bool ThermalEnabled,CoolingEnabled,WearEnabled,StructureEnabled,Fan;
        public readonly double EngineC,ClutchC,GearboxC,FinalDriveC,CoolantC,RadiatorC,Fill,RadiatorDamage;
        public readonly double EngineDamage,ClutchDamage,EngineFactor,TransferFactor,AppliedEngineFactor,AppliedClutchFactor;
        public readonly Warning Warnings;
        public SpatialPowertrainHudData(RefinedSpatialDrivingSession session)
        {
            if(session==null)throw new ArgumentNullException(nameof(session));
            ThermalEnabled=session.ExperimentalThermal;CoolingEnabled=session.ExperimentalCoolingCircuit;
            WearEnabled=session.ExperimentalPowertrainWear;
            var structure=session.Rig.StructuralPowertrain;StructureEnabled=structure.HasValue;
            var heat=session.ThermalState;var cooling=session.CoolingState;var wear=session.WearState;
            EngineC=heat.EngineC;ClutchC=heat.ClutchC;GearboxC=heat.GearboxC;FinalDriveC=heat.FinalDriveC;
            CoolantC=cooling.CoolantC;RadiatorC=cooling.RadiatorC;Fill=cooling.Fill;Fan=cooling.Fan;RadiatorDamage=cooling.Damage;
            EngineDamage=wear.EngineDamage;ClutchDamage=wear.ClutchDamage;
            EngineFactor=structure?.EngineFactor??1;TransferFactor=structure?.TransferFactor??1;
            AppliedEngineFactor=session.AppliedEngineFactor;AppliedClutchFactor=session.AppliedClutchFactor;
            Warnings=Warning.None;
            if(ThermalEnabled&&EngineC>SpatialPowertrainThermal.EngineFadeStartC)Warnings|=Warning.EngineHot;
            if(ThermalEnabled&&ClutchC>SpatialPowertrainThermal.ClutchFadeStartC)Warnings|=Warning.ClutchHot;
            if(CoolingEnabled&&Fill<.25)Warnings|=Warning.LowCoolant;
            if(CoolingEnabled&&Fill==0)Warnings|=Warning.DryCoolant;
            if(CoolingEnabled&&RadiatorDamage>0&&Fill>0)Warnings|=Warning.Leak;
            if(WearEnabled&&(EngineDamage>0||ClutchDamage>0))Warnings|=Warning.Wear;
            if(StructureEnabled&&(EngineFactor<1||TransferFactor<1))Warnings|=Warning.Structure;
            if(structure.HasValue&&!structure.Value.EngineAvailable)Warnings|=Warning.EngineFailed;
            if(structure.HasValue&&structure.Value.TransferFactor==0)Warnings|=Warning.TransferFailed;
        }
        public bool Has(Warning warning)=>(Warnings&warning)!=0;
        public bool Critical=>Has(Warning.DryCoolant|Warning.EngineFailed|Warning.TransferFailed);
        public string Summary
        {
            get
            {
                if(Has(Warning.EngineFailed))return "ENGINE STRUCTURAL FAILURE";
                if(Has(Warning.TransferFailed))return "DRIVETRAIN DISCONNECTED";
                if(Has(Warning.DryCoolant))return "COOLANT EMPTY";
                if(Has(Warning.EngineHot))return "ENGINE OVERHEAT";
                if(Has(Warning.ClutchHot))return "CLUTCH OVERHEAT";
                if(Has(Warning.LowCoolant))return "LOW COOLANT";
                if(Has(Warning.Leak))return "COOLANT LEAK";
                if(Has(Warning.Structure))return "POWERTRAIN STRUCTURE DAMAGE";
                if(Has(Warning.Wear))return "POWERTRAIN WEAR";
                return "SYSTEM NORMAL";
            }
        }
    }
}
