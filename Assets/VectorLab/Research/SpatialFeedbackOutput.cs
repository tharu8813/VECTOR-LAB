using System;

namespace VectorLab.Research
{
    // Transport must enforce its own expiring command lease, independent of
    // the Unity update loop. No physical transport is registered in this build.
    public interface ISpatialFeedbackTransport
    {
        string DeviceIdentity { get; }
        bool Connected { get; }
        bool SupportsIndependentLease { get; }
        bool TryStart(double leaseSeconds);
        bool TryWrite(double normalizedTorque,double leaseSeconds);
        bool TryStop();
    }

    // A deliberately non-actuating sink. Expiry is evaluated using an injected
    // monotonic clock, so tests can simulate a frozen game loop without sleeps.
    public sealed class SpatialVirtualFeedbackTransport : ISpatialFeedbackTransport
    {
        private readonly Func<double> clock;
        private double expires,command;
        private bool started,connected=true;
        public SpatialVirtualFeedbackTransport(Func<double> monotonicClock)
        {clock=monotonicClock??throw new ArgumentNullException(nameof(monotonicClock));}
        public string DeviceIdentity=>"VECTOR-LAB-VIRTUAL";
        public bool Connected=>connected;
        public bool SupportsIndependentLease=>true;
        public double Current=>started&&connected&&clock()<expires?command:0;
        public void Disconnect(){connected=false;TryStop();}
        public bool TryStart(double leaseSeconds)
        {if(!connected||!LeaseValid(leaseSeconds))return false;started=true;command=0;expires=clock()+leaseSeconds;return true;}
        public bool TryWrite(double normalizedTorque,double leaseSeconds)
        {
            if(!started||!connected||clock()>=expires||!(normalizedTorque>=-1&&normalizedTorque<=1)||!LeaseValid(leaseSeconds))
            {TryStop();return false;}
            command=normalizedTorque;expires=clock()+leaseSeconds;return true;
        }
        public bool TryStop(){started=false;command=0;expires=0;return true;}
        private static bool LeaseValid(double seconds)=>seconds>0&&seconds<=SpatialFeedbackOutput.LeaseSeconds;
    }

    // Explicit opt-in, sticky faults and fresh completed-tick-only command leases.
    // A real backend must verify its independent lease and device-side stop;
    // a software timeout alone cannot stop a stalled native call or motor.
    public sealed class SpatialFeedbackOutput
    {
        public const double LeaseSeconds=.1,MaximumGain=.25;
        public enum State { Off, Armed, Fault }
        public State Status { get; private set; }
        public string Reason { get; private set; }="Off";
        private ISpatialFeedbackTransport transport;
        private string identity;
        private double lastTime;
        private long lastTick;
        public bool Arm(ISpatialFeedbackTransport device,string expectedIdentity,double now,long tick)
        {
            if(Status!=State.Off)return false;
            if(device==null||string.IsNullOrEmpty(expectedIdentity)||!Finite(now)||tick<0)return false;
            transport=device;identity=expectedIdentity;
            try
            {
                if(!device.Connected||!device.SupportsIndependentLease||device.DeviceIdentity!=identity||!device.TryStart(LeaseSeconds))
                {Fault("Device start rejected");return false;}
                lastTime=now;lastTick=tick;Status=State.Armed;Reason="Armed";return true;
            }
            catch(Exception){Fault("Device start exception");return false;}
        }
        public void Update(double now,long tick,double torqueNm,double gain,bool permitted)
        {
            if(Status!=State.Armed)return;
            if(!permitted){Stop("Permission lost");return;}
            if(!Finite(now)||!Finite(torqueNm)||!Finite(gain)||gain<0||gain>MaximumGain||
                now<lastTime||tick<lastTick)
            {Fault("Invalid command or clock");return;}
            if(now-lastTime>=LeaseSeconds){Fault("Stale physics lease");return;}
            try
            {
                if(!transport.Connected||transport.DeviceIdentity!=identity||!transport.SupportsIndependentLease)
                {Fault("Device changed or disconnected");return;}
                if(tick==lastTick)return; // Never refresh a stale physics sample.
                double normalized=Math.Max(-1,Math.Min(1,torqueNm/SpatialForceFeedback.MaximumTorque))*gain;
                if(!transport.TryWrite(normalized,LeaseSeconds)){Fault("Device write rejected");return;}
                lastTime=now;lastTick=tick;
            }
            catch(Exception){Fault("Device write exception");}
        }
        public void Stop(string reason="Stopped")
        {
            if(Status==State.Fault)return;
            var device=transport;transport=null;identity=null;
            if(!StopDevice(device)){Status=State.Fault;Reason="Stop failed";return;}
            Status=State.Off;Reason=reason;
        }
        private void Fault(string reason)
        {
            var device=transport;transport=null;identity=null;
            bool stopped=StopDevice(device);Status=State.Fault;
            Reason=stopped?reason:reason+"; stop failed";
        }
        private static bool StopDevice(ISpatialFeedbackTransport device)
        {try{return device==null||device.TryStop();}catch(Exception){return false;}}
        public void AcknowledgeFault()
        {if(Status==State.Fault){Status=State.Off;Reason="Fault acknowledged; rearm explicitly";}}
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
    }
}
