using System;
using System.Runtime.InteropServices;

namespace VectorLab.Research
{
    // Turns committed contact data into two motor levels. Presentation only:
    // nothing here feeds back into the vehicle.
    public sealed class SpatialGamepadRumble
    {
        public const double DefaultStrength=.6,AbsPulseHz=12,ImpactDecaySeconds=.12,TapDecaySeconds=.03;
        // Measured on the flat pad: steady driving changes axle load by less
        // than about 120 N per tick, and tire gain stays near .08 at launch.
        public const double LoadDeadband=150,LoadRange=600,SlipDeadband=.1,SlipRange=.2;
        public readonly struct Input
        {
            public readonly double Speed,TireGain,ImpactImpulse,FrontLoad,RearLoad,CurbImpulse;
            // The wheel struck in this tick, 0 to 1, the same blow that is heard.
            public readonly double Blow;
            public readonly bool AbsActive;
            public Input(double speed,double tireGain,double impactImpulse=0,double frontLoad=0,double rearLoad=0,
                double curbImpulse=0,bool absActive=false,double blow=0)
            {Speed=speed;TireGain=tireGain;ImpactImpulse=impactImpulse;FrontLoad=frontLoad;RearLoad=rearLoad;CurbImpulse=curbImpulse;AbsActive=absActive;Blow=blow;}
        }
        public readonly struct Level
        {
            public readonly double Low,High;
            public Level(double low,double high){Low=low;High=high;}
        }
        private double tap,impact,previousFront,previousRear,previousCurb,absTime;
        private bool initialized;
        public Level Current { get; private set; }
        private static bool Finite(double v)=>!double.IsNaN(v)&&!double.IsInfinity(v);
        private static double Unit(double v)=>Math.Max(0,Math.Min(1,v));
        // A light tick under the fingers, for something chosen on the pad.
        public void Tap(double strength){tap=Math.Max(tap,Unit(strength));}
        public void Reset(){tap=impact=previousFront=previousRear=previousCurb=absTime=0;initialized=false;Current=default;}
        public Level Step(double dt,in Input x)
        {
            if(!Finite(dt)||dt<=0||dt>.1||!Finite(x.Speed)||!Finite(x.TireGain)||!Finite(x.ImpactImpulse)||
                !Finite(x.FrontLoad)||!Finite(x.RearLoad)||!Finite(x.CurbImpulse)||x.ImpactImpulse<0||x.CurbImpulse<0||!Finite(x.Blow))
            {Reset();return default;}
            double moving=Unit((Math.Abs(x.Speed)-.5)/1.5);
            double loadChange=initialized?Math.Abs(x.FrontLoad-previousFront)+Math.Abs(x.RearLoad-previousRear):0;
            // Curb contact also carries steady weight, so only its change is a hit.
            double curbHit=initialized?Math.Abs(x.CurbImpulse-previousCurb):0;
            previousFront=x.FrontLoad;previousRear=x.RearLoad;previousCurb=x.CurbImpulse;initialized=true;
            double hit=Math.Max(RefinedDrivingSound.ImpactGain(x.ImpactImpulse)/.8,RefinedDrivingSound.ImpactGain(curbHit)/.8*moving);
            // The strongest of the readings of one blow counts, never their sum.
            hit=Math.Max(hit,Unit(x.Blow)*.8*moving);
            impact=Math.Max(impact*Math.Exp(-dt/ImpactDecaySeconds),hit);
            double road=Unit((loadChange-LoadDeadband)/LoadRange)*.4*moving;
            double slip=Unit((x.TireGain-SlipDeadband)/SlipRange)*.45*moving;
            double pulse=0;
            if(x.AbsActive)
            {
                pulse=(absTime*AbsPulseHz)%1<.5?.5*moving:0;
                absTime+=dt;
            }
            else absTime=0;
            double tick=tap;tap*=Math.Exp(-dt/TapDecaySeconds);if(tap<.02)tap=0;
            return Current=new Level(Unit(Math.Max(impact,road)),Unit(Math.Max(tick,Math.Max(Math.Max(slip,pulse),impact*.5))));
        }
    }

    public interface IGamepadRumbleDevice
    {
        // Returns false when no motor accepted the command.
        bool Set(ushort low,ushort high);
    }

    // Sends only on change, and guarantees a zero command after any nonzero one.
    public sealed class SpatialGamepadRumbleOutput
    {
        private readonly IGamepadRumbleDevice device;
        private ushort low,high;
        private double retryAt;
        public const double RetrySeconds=1;
        public bool Active=>low!=0||high!=0;
        public bool Available { get; private set; }=true;
        public SpatialGamepadRumbleOutput(IGamepadRumbleDevice device)
        {this.device=device??throw new ArgumentNullException(nameof(device));}
        public static ushort Motor(double level,double strength)=>
            double.IsNaN(level)||double.IsNaN(strength)?(ushort)0:
            (ushort)Math.Round(Math.Max(0,Math.Min(1,level))*Math.Max(0,Math.Min(1,strength))*65535);
        public void Update(double now,SpatialGamepadRumble.Level level,double strength,bool permitted)
        {
            if(!permitted){Stop();return;}
            ushort l=Motor(level.Low,strength),h=Motor(level.High,strength);
            if(l==low&&h==high||!Available&&now<retryAt)return;
            Available=device.Set(l,h);
            if(Available){low=l;high=h;}
            else{low=high=0;retryAt=now+RetrySeconds;}
        }
        public void Stop()
        {
            if(!Active)return;
            low=high=0;device.Set(0,0);
        }
    }

    // Unity's legacy input does not say which joystick is which XInput pad, so
    // without a preferred pad this drives one only when exactly one is connected.
    public sealed class XInputRumbleDevice:IGamepadRumbleDevice
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Vibration{public ushort Left,Right;}
        [StructLayout(LayoutKind.Sequential)]
        private struct State{public uint Packet;public ushort Buttons;public byte LeftTrigger,RightTrigger;public short Lx,Ly,Rx,Ry;}
        [DllImport("xinput1_4.dll",ExactSpelling=true)]
        private static extern uint XInputSetState(uint user,ref Vibration vibration);
        [DllImport("xinput1_4.dll",ExactSpelling=true)]
        private static extern uint XInputGetState(uint user,out State state);
        private int user=-1;
        // The pad being driven with, when that is known; otherwise the only one.
        public int Preferred=-1;
        public string Status { get; private set; }="Idle";
        // Read-only: never starts a motor. Returns -1 when XInput is missing.
        public static int ConnectedCount(out int first)
        {
            first=-1;int count=0;
            try
            {
                for(uint i=0;i<4;i++)if(XInputGetState(i,out _)==0){if(first<0)first=(int)i;count++;}
                return count;
            }
            catch(DllNotFoundException){return -1;}
            catch(EntryPointNotFoundException){return -1;}
        }
        public bool Set(ushort low,ushort high)
        {
            if(user<0)
            {
                if(low==0&&high==0)return true;
                int count=1,first=Preferred;if(first<0)count=ConnectedCount(out first);
                if(count!=1){Status=count<0?"XInput unavailable":count==0?"No XInput pad":"Several XInput pads";return false;}
                user=first;
            }
            var command=new Vibration{Left=low,Right=high};
            try
            {
                if(XInputSetState((uint)user,ref command)==0)
                {
                    Status="Pad "+(user+1);
                    // Choose again next time, in case pads were swapped meanwhile.
                    if(low==0&&high==0)user=-1;
                    return true;
                }
                user=-1;Status="Pad disconnected";return false;
            }
            catch(DllNotFoundException){user=-1;Status="XInput unavailable";return false;}
            catch(EntryPointNotFoundException){user=-1;Status="XInput unavailable";return false;}
        }
    }
}
