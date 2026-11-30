using System;
using System.Runtime.InteropServices;

namespace VectorLab.Research
{
    // Optional read-only Windows x64 plugin. No output transport implementation.
    public static class SpatialFfbDiscovery
    {
        public const int Capacity=64,Abi=2,RecordSize=1108,PlanSize=16;
        [StructLayout(LayoutKind.Sequential)]
        public struct Plan
        {
            public uint AxisId,DurationUs;
            public int Magnitude,Direction;
        }
        public sealed class Preparation
        {
            public readonly bool Success;
            public readonly string Status;
            public readonly Plan Command;
            public Preparation(string status,bool success=false,Plan command=default)
            {Status=status;Success=success;Command=command;}
        }
        // Explicit selection is by GUID pair, never list order or Unity slot.
        public static bool TrySelect(Result scan,Guid instance,Guid product,out Device selected)
        {
            selected=default;
            if(scan==null||!scan.Success||scan.Truncated||instance==Guid.Empty||product==Guid.Empty)return false;
            int matches=0;
            foreach(var device in scan.Devices)
                if(device.Instance==instance){matches++;selected=device;}
            if(matches==1&&selected.Product==product&&selected.Complete&&selected.ForceFeedback&&
                selected.ConstantForce&&selected.Actuators==1)return true;
            selected=default;return false;
        }
        public static bool ValidCommand(double normalized,uint durationMs)=>normalized>=-.25&&normalized<=.25&&durationMs>0&&durationMs<=100;
        public static bool ValidPlan(Plan plan,double normalized,uint durationMs)
        {
            if(!ValidCommand(normalized,durationMs))return false;
            return (plan.AxisId&3)!=0&&plan.DurationUs==durationMs*1000&&plan.Direction==10000&&
                plan.Magnitude==(int)Math.Round(normalized*10000,MidpointRounding.AwayFromZero);
        }
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
        public struct Device
        {
            public Guid Instance,Product;
            public uint Flags,Axes,Buttons,Actuators,Effects,EffectMask;
            public int CapabilityResult,ObjectResult,EffectResult;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string Name;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string ProductName;
            public bool ConstantForce=>EffectResult>=0&&(EffectMask&1)!=0;
            public bool Complete=>CapabilityResult>=0&&ObjectResult>=0&&EffectResult>=0;
            public bool ForceFeedback=>CapabilityResult>=0&&(Flags&0x100)!=0;
        }
        public sealed class Result
        {
            public readonly Device[] Devices;
            public readonly string Status;
            public readonly bool Success,Truncated;
            public Result(Device[] devices,string status,bool success=false,bool truncated=false)
            {Devices=devices;Status=status;Success=success;Truncated=truncated;}
        }
        private const string Library="VectorLabFfbDiscovery";
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
        private static extern uint vl_ffb_abi();
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
        private static extern uint vl_ffb_record_size();
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
        private static extern int vl_ffb_scan([Out,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=1)] Device[] records,uint capacity,out uint count,out uint truncated);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
        private static extern uint vl_ffb_plan_size();
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
        private static extern int vl_ffb_prepare(ref Guid instance,ref Guid product,double normalized,uint durationMs,out Plan plan);
        public static Preparation Prepare(bool windowsX64,Result scan,Guid instance,Guid product,double normalized,uint durationMs)
        {
            if(!windowsX64)return new Preparation("Windows x64 only");
            if(!ValidCommand(normalized,durationMs)||!TrySelect(scan,instance,product,out _))
                return new Preparation("Invalid or ambiguous selection / command");
            try
            {
                if(vl_ffb_abi()!=Abi||vl_ffb_record_size()!=RecordSize||vl_ffb_plan_size()!=PlanSize||
                    Marshal.SizeOf(typeof(Plan))!=PlanSize)return new Preparation("Preparation ABI mismatch");
                int hr=vl_ffb_prepare(ref instance,ref product,normalized,durationMs,out Plan plan);
                if(hr<0)return new Preparation("Fresh device check failed: 0x"+unchecked((uint)hr).ToString("X8"));
                if(!ValidPlan(plan,normalized,durationMs))return new Preparation("Invalid native plan");
                return new Preparation("Dry-run only; no effect created",true,plan);
            }
            catch(DllNotFoundException){return new Preparation("Discovery plugin not installed");}
            catch(EntryPointNotFoundException){return new Preparation("Discovery plugin version mismatch");}
            catch(BadImageFormatException){return new Preparation("Discovery plugin architecture mismatch");}
            catch(MarshalDirectiveException){return new Preparation("Discovery ABI marshalling failed");}
        }
        private static Result Unavailable(string status)=>new Result(Array.Empty<Device>(),status);
        public static Result Scan(bool windowsX64)
        {
            if(!windowsX64)return Unavailable("Windows x64 only");
            try
            {
                if(Marshal.SizeOf(typeof(Device))!=RecordSize||vl_ffb_abi()!=Abi||vl_ffb_record_size()!=RecordSize)
                    return Unavailable("Discovery ABI mismatch");
                var buffer=new Device[Capacity];
                int result=vl_ffb_scan(buffer,Capacity,out uint count,out uint truncated);
                if(result<0)return Unavailable("DirectInput error 0x"+unchecked((uint)result).ToString("X8"));
                if(count>Capacity||truncated>1)return Unavailable("Invalid native discovery response");
                Array.Resize(ref buffer,(int)count);
                return new Result(buffer,count+" FFB device(s)"+(truncated!=0?" (truncated)":""),true,truncated!=0);
            }
            catch(DllNotFoundException){return Unavailable("Discovery plugin not installed");}
            catch(EntryPointNotFoundException){return Unavailable("Discovery plugin version mismatch");}
            catch(BadImageFormatException){return Unavailable("Discovery plugin architecture mismatch");}
            catch(MarshalDirectiveException){return Unavailable("Discovery ABI marshalling failed");}
        }
    }
}
