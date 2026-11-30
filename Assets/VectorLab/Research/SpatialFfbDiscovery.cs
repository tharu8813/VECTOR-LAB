using System;
using System.Runtime.InteropServices;

namespace VectorLab.Research
{
    // Optional read-only Windows x64 plugin. No output transport implementation.
    public static class SpatialFfbDiscovery
    {
        public const int Capacity=64,Abi=1,RecordSize=1108;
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
