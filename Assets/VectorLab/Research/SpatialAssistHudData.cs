using System;

namespace VectorLab.Research
{
    [Flags]
    public enum SpatialAssistOptions { None=0, Ebd=1, Esc=2, Rsc=4, RscBrake=8, All=15 }
    // Requested preferences are preserved while prerequisites are disabled.
    public readonly struct SpatialAssistSettings
    {
        public readonly SpatialAssistOptions Requested,Effective;
        public SpatialAssistSettings(bool advanced,bool abs,SpatialAssistOptions requested)
        {
            if((requested&~SpatialAssistOptions.All)!=0)throw new ArgumentException("Invalid assist options");
            Requested=requested;Effective=SpatialAssistOptions.None;
            if(advanced&&abs&&(requested&SpatialAssistOptions.Ebd)!=0)
            {
                Effective|=SpatialAssistOptions.Ebd;
                if((requested&SpatialAssistOptions.Esc)!=0)
                {
                    Effective|=SpatialAssistOptions.Esc;
                    if((requested&SpatialAssistOptions.Rsc)!=0)
                    {
                        Effective|=SpatialAssistOptions.Rsc;
                        if((requested&SpatialAssistOptions.RscBrake)!=0)Effective|=SpatialAssistOptions.RscBrake;
                    }
                }
            }
        }
        public bool Has(SpatialAssistOptions option)=>(Effective&option)==option;
        public string Label(SpatialAssistOptions option)=>Has(option)?"ON":(Requested&option)!=0?"WAIT":"OFF";
    }
    public readonly struct SpatialAssistHudData
    {
        public enum Lamp { Off, Ready, Active, Limited, Fault }
        public readonly Lamp Abs,Tcs,Ebd,Esc,Rsc;
        public readonly SpatialAssistFault Faults;
        public readonly bool BrakeDegraded,BrakeFailed;
        public readonly int BrakeMask,SupportMask,AvailableMask;
        public static Lamp Resolve(bool enabled,bool active,bool unavailable,bool failed)
        {
            if(!enabled)return Lamp.Off;
            if(failed)return Lamp.Fault;
            if(active)return Lamp.Active;
            return unavailable?Lamp.Limited:Lamp.Ready;
        }
        public SpatialAssistHudData(RefinedSpatialDrivingSession session)
        {
            if(session==null)throw new ArgumentNullException(nameof(session));
            var rig=session.Rig;var tick=session.LastTick;
            bool sampled=session.Ticks>0&&rig.ExperimentalAssistFailsafe;
            var status=rig.LastAssistStatus;
            Faults=sampled?rig.LastAssistFaults:SpatialAssistFault.None;
            BrakeMask=0;SupportMask=sampled?status.SupportedMask:0;AvailableMask=sampled?status.AvailableMask:0;
            bool ebdActive=false,escActive=rig.LastEscAppliedEngineFactor<1,rscActive=rig.LastRscAppliedEngineFactor<1;
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                if(rig.EffectiveBrakeFactor(c)>=SpatialAssistFailsafe.MinimumBrakeFactor)BrakeMask|=1<<i;
                ebdActive|=rig.LastEbdCutTorque(c)>0;
                escActive|=rig.LastEscAddedTorque(c)>0;
                rscActive|=rig.LastRscAddedTorque(c)>0;
            }
            BrakeFailed=BrakeMask==0;BrakeDegraded=BrakeMask!=15;
            bool geometryFailed=rig.DetachedWheelCount>0||rig.BrokenGuideCount>0||
                (Faults&SpatialAssistFault.ReferenceDamaged)!=0;
            Abs=Resolve(rig.ExperimentalAbs,tick.AbsInterventions>0,BrakeDegraded,BrakeFailed);
            Tcs=Resolve(rig.ExperimentalTcs,tick.TcsInterventions>0,rig.DetachedWheelCount>0,false);
            Ebd=Resolve(rig.ExperimentalEbd,ebdActive,BrakeDegraded,BrakeFailed);
            Esc=Resolve(rig.ExperimentalEsc,escActive,BrakeDegraded||(sampled&&!status.EscAllowed)||
                (session.Ticks>0&&rig.ExperimentalEscRoadFrame&&!rig.LastEscRoadFrame.Valid),geometryFailed||BrakeFailed);
            Rsc=Resolve(rig.ExperimentalRsc,rscActive,BrakeDegraded||(sampled&&!status.RscAllowed)||
                (session.Ticks>0&&rig.ExperimentalRscRoadFrame&&!rig.LastRscRoadFrame.Valid),geometryFailed);
        }
        public string Summary
        {
            get
            {
                if(BrakeFailed)return "BRAKES FAILED";
                if((Faults&(SpatialAssistFault.WheelDetached|SpatialAssistFault.GuideDamaged|SpatialAssistFault.ReferenceDamaged))!=0)return "ASSIST GEOMETRY FAULT";
                if(BrakeDegraded)return "BRAKES DEGRADED";
                if((Faults&SpatialAssistFault.NoSupport)!=0)return "NO WHEEL SUPPORT";
                if((Faults&SpatialAssistFault.NoTraction)!=0)return "NO TRACTION";
                if((Faults&SpatialAssistFault.NoCommand)!=0)return "NO DRIVE COMMAND";
                return "NO REPORTED ASSIST FAULT";
            }
        }
    }
}
