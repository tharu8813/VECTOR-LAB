using System;
using System.Runtime.InteropServices;

namespace VectorLab.Research
{
    // Virtual calibration preferences, not actual measured polarity or Nm.
    public readonly struct SpatialFfbVirtualProfile
    {
        public readonly Guid Instance,Product;
        public readonly bool Inverted;
        public readonly double Gain;
        public SpatialFfbVirtualProfile(Guid instance,Guid product,bool inverted,double gain)
        {Instance=instance;Product=product;Inverted=inverted;Gain=gain;}
        public bool Valid=>Instance!=Guid.Empty&&Product!=Guid.Empty&&Gain>=0&&Gain<=.25;
        public bool Matches(Guid instance,Guid product)=>Valid&&Instance==instance&&Product==product;
        public bool TryCommand(double nm,out double normalized)
        {
            normalized=0;
            if(!Valid||double.IsNaN(nm)||double.IsInfinity(nm))return false;
            normalized=Math.Max(-1,Math.Min(1,nm/SpatialForceFeedback.MaximumTorque))*Gain*(Inverted?-1:1);
            return true;
        }
    }
    public sealed class SpatialNativeVirtualFeedback : IDisposable
    {
        public const int Abi=1,Size=32;
        public enum State:uint { Starting,Ready,Stopped,Fault }
        [StructLayout(LayoutKind.Sequential)]
        public struct Status
        {
            public State State;
            public uint Reason;
            public int Result;
            public uint CleanupErrors;
            public ulong LastWritten;
            public double Normalized;
        }
        private const string Library="VectorLabFfbDiscovery";
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] private static extern uint vl_ffb_virtual_abi();
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] private static extern uint vl_ffb_virtual_size();
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] private static extern int vl_ffb_virtual_open(out ulong token);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] private static extern int vl_ffb_virtual_submit(ulong token,ulong tick,double normalized);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] private static extern int vl_ffb_virtual_poll(ulong token,out Status status);
        [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] private static extern int vl_ffb_virtual_close(ulong token);
        private ulong token,lastTick;
        public bool Active=>token!=0;
        public bool ClosePending {get;private set;}
        public Status Last {get;private set;}
        public string Message {get;private set;}="Off";
        public bool Open(bool windowsX64)
        {
            if(!windowsX64)return false;
            if(ClosePending)Close("Retry previous close");
            if(Active)return false;
            try
            {
                if(Marshal.SizeOf(typeof(Status))!=Size||vl_ffb_virtual_abi()!=Abi||vl_ffb_virtual_size()!=Size)
                {Message="Virtual ABI mismatch";return false;}
                if(vl_ffb_virtual_open(out token)!=0||token==0){token=0;Message="Virtual open failed";return false;}
                lastTick=0;ClosePending=false;Last=default;Message="Starting virtual worker";return true;
            }
            catch(Exception e){token=0;Message=e.GetType().Name;return false;}
        }
        public bool Poll()
        {
            if(!Active||ClosePending)return false;
            try
            {
                if(vl_ffb_virtual_poll(token,out Status status)!=0||(uint)status.State>3||
                    !(status.Normalized>=-.25&&status.Normalized<=.25)){Close("Invalid virtual status");return false;}
                Last=status;Message=status.State+" / reason "+status.Reason;
                if(status.State==State.Fault||status.State==State.Stopped){Close(Message);return false;}
                return true;
            }
            catch(Exception e){Close(e.GetType().Name);return false;}
        }
        public void Update(ulong tick,double normalized)
        {
            if(!Poll()||Last.State!=State.Ready)return;
            if(tick<lastTick||!(normalized>=-.25&&normalized<=.25)){Close("Invalid virtual command");return;}
            if(tick==0||tick==lastTick)return;
            try
            {
                if(vl_ffb_virtual_submit(token,tick,normalized)!=0){Close("Virtual submit rejected");return;}
                lastTick=tick;
            }
            catch(Exception e){Close(e.GetType().Name);}
        }
        public void Close(string reason)
        {
            Message=reason;
            if(!Active)return;
            ClosePending=true;
            try
            {
                int result=vl_ffb_virtual_close(token);
                // -1 means this generation no longer owns a session.
                if(result==0||result==-1){token=0;lastTick=0;ClosePending=false;}
                else Message=reason+" / close failed ("+result+")";
            }
            catch(Exception e){Message=reason+" / "+e.GetType().Name;}
        }
        public void Dispose()=>Close("Disposed");
    }
}
