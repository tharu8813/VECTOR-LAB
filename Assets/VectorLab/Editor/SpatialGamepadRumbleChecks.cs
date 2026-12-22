using System;
using System.Collections.Generic;
using VectorLab.Research;

namespace VectorLab
{
    public static class SpatialGamepadRumbleChecks
    {
        private sealed class FakePad:IGamepadRumbleDevice
        {
            public readonly List<(ushort Low,ushort High)> Sent=new List<(ushort,ushort)>();
            public bool Connected=true;
            public bool Set(ushort low,ushort high){Sent.Add((low,high));return Connected;}
        }
        private const double Dt=1/120.0;
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Gamepad rumble: "+message);}
        public static void Run()
        {
            Mixer();Output();Vehicle();
        }
        private static void Mixer()
        {
            var r=new SpatialGamepadRumble();
            SpatialGamepadRumble.Level Hold(SpatialGamepadRumble.Input x,int ticks)
            {var v=r.Current;for(int i=0;i<ticks;i++)v=r.Step(Dt,x);return v;}
            var calm=Hold(new SpatialGamepadRumble.Input(10,.08,0,7000,6000),60);
            Require(calm.Low==0&&calm.High==0,"calm driving must be silent");
            var slip=Hold(new SpatialGamepadRumble.Input(10,.25,0,7000,6000),2);
            Require(slip.High>.2&&slip.Low==0,"slip uses the high motor");
            r.Reset();
            var hit=r.Step(Dt,new SpatialGamepadRumble.Input(10,0,1500));
            Require(hit.Low>.5,"impact uses the low motor");
            var fading=Hold(new SpatialGamepadRumble.Input(10,0),12);
            Require(fading.Low>0&&fading.Low<hit.Low*.5,"impact fades");
            Require(Hold(new SpatialGamepadRumble.Input(10,0),120).Low<.001,"impact ends");
            // Resting on a curb is a constant impulse, not a repeated hit.
            r.Reset();Hold(new SpatialGamepadRumble.Input(5,0,curbImpulse:0),2);
            Require(Hold(new SpatialGamepadRumble.Input(5,0,curbImpulse:500),1).Low>.3,"curb hit");
            Require(Hold(new SpatialGamepadRumble.Input(5,0,curbImpulse:500),120).Low<.001,"steady curb load");
            r.Reset();int on=0,edges=0;bool last=false;
            for(int i=0;i<120;i++)
            {
                bool high=r.Step(Dt,new SpatialGamepadRumble.Input(10,0,absActive:true)).High>0;
                if(high)on++;if(high!=last)edges++;last=high;
            }
            Require(on>40&&on<80&&edges>=20&&edges<=26,"ABS pulses");
            r.Reset();
            var parked=r.Step(Dt,new SpatialGamepadRumble.Input(0,.3,frontLoad:0,absActive:true));
            parked=r.Step(Dt,new SpatialGamepadRumble.Input(0,.3,frontLoad:5000,absActive:true));
            Require(parked.Low==0&&parked.High==0,"parked is silent");
            foreach(double bad in new[]{double.NaN,double.PositiveInfinity})
            {
                r.Step(Dt,new SpatialGamepadRumble.Input(10,.3,1500));
                var v=r.Step(Dt,new SpatialGamepadRumble.Input(10,bad));
                Require(v.Low==0&&v.High==0&&r.Current.Low==0,"invalid input stops");
            }
        }
        private static void Output()
        {
            var pad=new FakePad();var o=new SpatialGamepadRumbleOutput(pad);
            var full=new SpatialGamepadRumble.Level(1,.5);
            o.Update(0,full,1,false);Require(pad.Sent.Count==0,"no output without permission");
            o.Update(0,full,1,true);Require(pad.Sent.Count==1&&pad.Sent[0].Low==65535&&o.Active,"full level");
            o.Update(.01,full,1,true);Require(pad.Sent.Count==1,"unchanged level is not resent");
            o.Update(.02,full,1,false);Require(pad.Sent.Count==2&&pad.Sent[1]==(0,0)&&!o.Active,"lost permission sends zero");
            o.Stop();Require(pad.Sent.Count==2,"stop is idempotent");
            o.Update(.03,full,0,true);Require(pad.Sent.Count==2,"zero strength is silent");
            pad.Connected=false;o.Update(1,full,1,true);
            Require(!o.Active&&!o.Available&&pad.Sent.Count==3,"disconnect");
            o.Update(1.5,full,1,true);Require(pad.Sent.Count==3,"disconnect does not poll every frame");
            pad.Connected=true;o.Update(2.1,full,1,true);Require(o.Active&&o.Available,"reconnect");
            Require(SpatialGamepadRumbleOutput.Motor(double.NaN,1)==0&&SpatialGamepadRumbleOutput.Motor(5,5)==65535,"motor range");
        }
        // Real vehicle signals: gentle driving stays quiet, hard use is felt.
        private static void Vehicle()
        {
            var session=new RefinedSpatialDrivingSession(experimentalAbs:true);
            var r=new SpatialGamepadRumble();double low=0,high=0;
            void Drive(int ticks,RefinedSpatialDrivingSession.Input input)
            {
                low=high=0;
                for(int i=0;i<ticks;i++)
                {
                    var v=r.Step(Dt,FromTick(session.Step(input),session.ForwardSpeed));
                    low=Math.Max(low,v.Low);high=Math.Max(high,v.High);
                }
            }
            Drive(60,new RefinedSpatialDrivingSession.Input());
            Require(low==0&&high==0,"idle vehicle is silent");
            Drive(300,new RefinedSpatialDrivingSession.Input(gas:true));
            Require(high<.1,"ordinary launch is quiet");
            Drive(90,new RefinedSpatialDrivingSession.Input(brake:true));
            Require(high>.2,"full braking is felt");
        }
        private static SpatialGamepadRumble.Input FromTick(RefinedSpatialSuspension.Tick t,double speed)=>
            new SpatialGamepadRumble.Input(speed,RefinedDrivingSound.TireGain(t.TireLoss,Dt,speed),0,
                t.MeanLoads.Front,t.MeanLoads.Rear,t.FrontLeftCurbImpulse+t.FrontRightCurbImpulse,t.AbsWheelMask!=0);
    }
}
