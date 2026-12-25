using System;
using System.Collections.Generic;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    // What the player needs to be told about the car, most serious first.
    // Independent of Unity; the texts are in MenuText under "Notice.".
    public static class DrivingNotices
    {
        public enum Notice { EngineBurning, EngineFailed, TransferFailed, BrakesFailed, WheelLost, Stalled, EngineOff, BrakesWeak, SuspensionBroken, CoolantEmpty, EngineHot, EngineSmoking, EngineSteaming, ClutchHot, CoolantLeak, ParkingBrake, LeverFree, OverRev, StopFirst }
        public const int Most=3;
        public static bool Serious(Notice notice)=>notice<=Notice.WheelLost;
        // Something of the car is broken or failing, as against something the driver left on.
        public static bool Damage(Notice notice)=>notice<=Notice.WheelLost||notice>=Notice.BrakesWeak&&notice<=Notice.CoolantLeak;
        public static void Collect(RefinedSpatialDrivingSession session,bool parkingBrake,float throttle,RefinedDrivingPowertrain.ShiftDecision shift,List<Notice> into,int most=Most)
        {
            into.Clear();
            if(session==null)return;
            var rig=session.Rig;var assists=new SpatialAssistHudData(session);var power=new SpatialPowertrainHudData(session);
            void Add(bool on,Notice notice){if(on&&into.Count<most)into.Add(notice);}
            bool failed=power.Has(SpatialPowertrainHudData.Warning.EngineFailed)||session.Harm!=null&&session.Harm.Stopped,lost=rig.DetachedWheelCount>0;
            var harm=session.Harm;bool burning=harm!=null&&harm.Burning;
            Add(burning,Notice.EngineBurning);Add(failed&&!burning,Notice.EngineFailed);
            Add(power.Has(SpatialPowertrainHudData.Warning.TransferFailed),Notice.TransferFailed);
            Add(assists.BrakeFailed,Notice.BrakesFailed);
            Add(lost,Notice.WheelLost);
            Add(!failed&&session.ExperimentalIgnition&&!rig.PhysicalEngineRunning,Notice.Stalled);
            var gears=session.Powertrain;bool off=!gears.EngineOn;
            Add(!failed&&off&&!gears.Cranking&&throttle>.05f,Notice.EngineOff);
            // A lost wheel takes its brake and its arms along; that is said once.
            Add(assists.BrakeDegraded&&!assists.BrakeFailed&&!lost,Notice.BrakesWeak);
            Add(rig.BrokenGuideCount>0&&!lost,Notice.SuspensionBroken);
            bool empty=power.Has(SpatialPowertrainHudData.Warning.DryCoolant);
            Add(empty,Notice.CoolantEmpty);
            Add(power.Has(SpatialPowertrainHudData.Warning.EngineHot),Notice.EngineHot);
            Add(harm!=null&&!failed&&!burning&&harm.Smoke>0,Notice.EngineSmoking);
            Add(harm!=null&&!failed&&harm.Smoke<=0&&harm.Steam>0,Notice.EngineSteaming);
            Add(power.Has(SpatialPowertrainHudData.Warning.ClutchHot),Notice.ClutchHot);
            Add(!empty&&power.Has(SpatialPowertrainHudData.Warning.Leak|SpatialPowertrainHudData.Warning.LowCoolant),Notice.CoolantLeak);
            Add(parkingBrake&&throttle>.05f,Notice.ParkingBrake);
            Add(!off&&throttle>.05f&&(gears.Lever==RefinedDrivingPowertrain.GearLever.Park||gears.Lever==RefinedDrivingPowertrain.GearLever.Neutral),Notice.LeverFree);
            Add(shift==RefinedDrivingPowertrain.ShiftDecision.OverRev,Notice.OverRev);
            Add(shift==RefinedDrivingPowertrain.ShiftDecision.DirectionInterlock,Notice.StopFirst);
        }
    }
}
