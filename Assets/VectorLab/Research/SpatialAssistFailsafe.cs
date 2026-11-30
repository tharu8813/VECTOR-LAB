using System;

namespace VectorLab.Research
{
    [Flags]
    public enum SpatialAssistFault
    {
        None=0, NoCommand=1, WheelDetached=2, GuideDamaged=4, ReferenceDamaged=8,
        NoSupport=16, BrakeDegraded=32, NoBrake=64, NoTraction=128
    }
    public static class SpatialAssistFailsafe
    {
        // Conservative sensor geometry envelope, not crash calibration.
        public const double MinimumBrakeFactor=.05,MinimumReferenceRatio=.65,MaximumReferenceRatio=1.35;
        public static bool ReferenceLengthValid(double current,double nominal)=>
            nominal>0&&current>=nominal*MinimumReferenceRatio&&current<=nominal*MaximumReferenceRatio;
        public readonly struct Status
        {
            public readonly SpatialAssistFault Faults;
            public readonly int SupportedMask,BrakeMask,TractionMask;
            public int AvailableMask=>BrakeMask&TractionMask;
            public Status(SpatialAssistFault faults,int support,int brake,int traction)
            {Faults=faults;SupportedMask=support;BrakeMask=brake;TractionMask=traction;}
            public bool GeometryValid=>(Faults&(SpatialAssistFault.NoCommand|SpatialAssistFault.WheelDetached|
                SpatialAssistFault.GuideDamaged|SpatialAssistFault.ReferenceDamaged))==0;
            public bool EscAllowed=>GeometryValid&&AvailableMask!=0;
            // Independent roll-risk propulsion cut can remain available after brake failure.
            public bool RscAllowed=>GeometryValid&&SupportedMask!=0;
        }
        public static Status Evaluate(bool command,bool detached,bool guideDamage,bool references,int support,int brake,int traction)
        {
            if((support&~15)!=0||(brake&~15)!=0||(traction&~support)!=0)throw new ArgumentException("Invalid assist masks");
            var fault=SpatialAssistFault.None;
            if(!command)fault|=SpatialAssistFault.NoCommand;
            if(detached)fault|=SpatialAssistFault.WheelDetached;
            if(guideDamage)fault|=SpatialAssistFault.GuideDamaged;
            if(!references)fault|=SpatialAssistFault.ReferenceDamaged;
            if(support==0)fault|=SpatialAssistFault.NoSupport;
            if(brake!=15)fault|=SpatialAssistFault.BrakeDegraded;
            if(brake==0)fault|=SpatialAssistFault.NoBrake;
            if(traction==0)fault|=SpatialAssistFault.NoTraction;
            return new Status(fault,support,brake,traction);
        }
    }
}
