using System;

namespace VectorLab.Research
{
    // Low-speed automatic powertrain for the playable alpha.
    // A kinematic engine RPM estimate and torque-converter launch floor,
    // not a simulated clutch or independent crankshaft inertia.
    public sealed class RefinedDrivingPowertrain
    {
        public CarSpec Car { get; }
        // Of the plain sedan; the gearing of a car is in its CarSpec.
        public const double IdleRpm=850,RedlineRpm=6500,FinalDrive=3.7,Efficiency=.88;
        public const double ShiftDuration=.22,MaxWheelTorque=750;
        public enum ShiftDecision { None, Accepted, Busy, DirectionInterlock, OverRev }
        // The small test pad keeps the car within a low-speed envelope. Larger
        // maps raise the forward limit; reverse stays at walking pace.
        public const double PadSpeedLimit=18,ReverseSpeedLimit=3;
        private double forwardSpeedLimit=PadSpeedLimit;
        public double ForwardSpeedLimit
        {
            get=>forwardSpeedLimit;
            set
            {
                if(!(value>=PadSpeedLimit&&value<=100))throw new ArgumentOutOfRangeException(nameof(value));
                forwardSpeedLimit=value;
            }
        }
        // Full drive until 1.5 m/s below the limit, then none at the limit.
        internal double SpeedFade(double signedSpeed)=>
            Clamp(((Gear<0?ReverseSpeedLimit:forwardSpeedLimit)-Math.Abs(signedSpeed))/1.5,0,1);
        public bool ManualTransmission { get; }
        public ShiftDecision LastShiftDecision { get; private set; }
        public int Gear { get; private set; }=1; // -1 reverse, 0 neutral (manual), 1..6 forward
        public RefinedDrivingPowertrain(bool manualTransmission=false,CarSpec car=null)
        {Car=car??CarSpec.Sedan;ManualTransmission=manualTransmission;Gear=manualTransmission?0:1;}
        public double EngineRpm { get; private set; }=IdleRpm;
        public double ShiftRemaining { get; private set; }
        public double WheelTorque { get; private set; }
        public double BrakeTorque { get; private set; }
        public bool Shifting=>ShiftRemaining>0;
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static bool ValidPedal(double value)=>Finite(value)&&value>=0&&value<=1;
        private static double Clamp(double x,double low,double high)=>Math.Max(low,Math.Min(high,x));
        // Engine turns for one of the wheels.
        private double Turns(int gear)=>Car.Ratio(gear)*Car.FinalDrive;
        // Signed ideal gear/final-drive ratio for the independent physical
        // engine/clutch experiment. Neutral is disconnected, not a ratio.
        public static double SignedOverallRatio(int gear,CarSpec car=null)
        {
            if(gear< -1||gear>6)throw new ArgumentOutOfRangeException(nameof(gear));
            car=car??CarSpec.Sedan;
            return gear==0?0:Math.Sign(gear)*car.Ratio(gear)*car.FinalDrive;
        }
        internal void SetPhysicalFeedback(double engineRpm,double meanWheelTorque)
        {
            if(!Finite(engineRpm)||engineRpm<0||!Finite(meanWheelTorque))throw new ArgumentException("Invalid physical feedback");
            EngineRpm=engineRpm;WheelTorque=meanWheelTorque;
        }
        public void Reset()
        {Gear=ManualTransmission?0:1;EngineRpm=IdleRpm;ShiftRemaining=0;WheelTorque=0;BrakeTorque=0;LastShiftDecision=ShiftDecision.None;}
        // signed speed along chassis heading; driven wheel RPM signed.
        // Fill exactly the rear-drive commands consumed by StepDriven.
        public void Step(double dt,double signedSpeed,double rearLeftRpm,double rearRightRpm,
            bool gas,bool reverse,bool serviceBrake,double steering,RefinedTireDrive.Command[] commands,int? manualGear=null)
        {
            Step(dt,signedSpeed,rearLeftRpm,rearRightRpm,gas?1d:0d,reverse?1d:0d,serviceBrake?1d:0d,steering,commands,manualGear);
        }
        public void Step(double dt,double signedSpeed,double rearLeftRpm,double rearRightRpm,
            double throttlePedal,double reversePedal,double brakePedal,double steering,RefinedTireDrive.Command[] commands,int? manualGear=null)
        {
            if(!ValidPedal(throttlePedal)||!ValidPedal(reversePedal)||!ValidPedal(brakePedal)||
                !Finite(dt)||dt<=0||dt>1.0/60||!Finite(signedSpeed)||Math.Abs(signedSpeed)>300||
                !Finite(rearLeftRpm)||!Finite(rearRightRpm)||Math.Abs(rearLeftRpm)>20000||
                Math.Abs(rearRightRpm)>20000||!Finite(steering)||Math.Abs(steering)>35||
                commands==null||commands.Length!=4||(manualGear.HasValue&&(!ManualTransmission||manualGear.Value< -1||manualGear.Value>6)))
                throw new ArgumentException("Invalid driving powertrain input");
            if(ManualTransmission)
            {
                StepManual(dt,signedSpeed,rearLeftRpm,rearRightRpm,throttlePedal,reversePedal,brakePedal,steering,commands,manualGear);
                return;
            }
            bool gas=throttlePedal>0,reverse=reversePedal>0;
            bool interlock=(gas&&reverse)||(reverse&&signedSpeed>.35)||(gas&&signedSpeed<-.35);
            bool braking=brakePedal>0||interlock;
            int requested=gas&&!reverse?1:reverse&&!gas?-1:0;
            double throttle=!braking?(requested>0?throttlePedal:requested<0?reversePedal:0):0;
            double wheelRpm=Math.Abs((rearLeftRpm+rearRightRpm)*.5);
            ShiftRemaining=Math.Max(0,ShiftRemaining-dt);
            if(!braking&&requested!=0&&Math.Abs(signedSpeed)<=.35&&Math.Sign(Gear)!=requested)
            {Gear=requested;ShiftRemaining=Car.ShiftSeconds;}
            double linked=wheelRpm*Turns(Gear);
            if(Gear>0&&!Shifting&&!braking)
            {
                double chosen=Car.GearboxRpm(wheelRpm,signedSpeed),turning=chosen*Turns(Gear);
                if(throttle>0&&Car.ChangeUp(turning,throttle)&&Gear<Car.Gears)
                {Gear++;ShiftRemaining=Car.ShiftSeconds;}
                else if(Gear>1&&Car.ChangeDown(turning,chosen*Turns(Gear-1),throttle))
                {Gear--;ShiftRemaining=Car.ShiftSeconds;}
            }
            linked=wheelRpm*Turns(Gear);
            double target=Clamp(Math.Max(linked,IdleRpm+throttle*1000),IdleRpm,RedlineRpm);
            EngineRpm+= (target-EngineRpm)*(1-Math.Exp(-dt*12));
            double engineTorque=Car.FrameTorque(EngineRpm);
            double limiter=Clamp((RedlineRpm-linked)/500,0,1);
            double speedFade=SpeedFade(signedSpeed);
            WheelTorque=!Shifting&&requested==Math.Sign(Gear)?
                Math.Sign(Gear)*Math.Min(Car.FrameWheelTorque,engineTorque*Turns(Gear)*Efficiency*.5)*throttle*limiter*speedFade:0;
            BrakeTorque=Car.BrakeTorque*(interlock?1:brakePedal);
            for(int i=0;i<4;i++)
                commands[i]=new RefinedTireDrive.Command(i>=2?WheelTorque:0,BrakeTorque,Car.TireGrip,i<2?steering:0);
        }

        // Explicit gear selector. Inputs are requests, not queued shifts.
        // Gas is throttle in either selected direction; the legacy reverse
        // pedal is treated as braking, not an implicit gear change.
        private void StepManual(double dt,double signedSpeed,double leftRpm,double rightRpm,
            double throttlePedal,double reversePedal,double brakePedal,double steering,RefinedTireDrive.Command[] commands,int? manualGear)
        {
            LastShiftDecision=ShiftDecision.None;
            ShiftRemaining=Math.Max(0,ShiftRemaining-dt);
            double wheelRpm=Math.Abs((leftRpm+rightRpm)*.5);
            double peakRpm=Math.Max(Math.Abs(leftRpm),Math.Abs(rightRpm));
            if(manualGear.HasValue&&manualGear.Value!=Gear)
            {
                int targetGear=manualGear.Value;
                if(Shifting)LastShiftDecision=ShiftDecision.Busy;
                else if((targetGear<0&&Math.Abs(signedSpeed)>.35)||
                    (targetGear>0&&(signedSpeed<-.35||(Gear<0&&Math.Abs(signedSpeed)>.35))))
                    LastShiftDecision=ShiftDecision.DirectionInterlock;
                else if(targetGear!=0&&peakRpm*Turns(targetGear)>RedlineRpm)
                    LastShiftDecision=ShiftDecision.OverRev;
                else
                {
                    Gear=targetGear;ShiftRemaining=Car.ShiftSeconds;
                    LastShiftDecision=ShiftDecision.Accepted;
                }
            }
            bool interlock=throttlePedal>0&&Gear!=0&&signedSpeed*Math.Sign(Gear)<-.35;
            double brake=Math.Max(brakePedal,reversePedal);
            bool braking=brake>0||interlock;
            double throttle=braking?0:throttlePedal;
            double linked=Gear==0?0:wheelRpm*Turns(Gear);
            double target=Clamp(Math.Max(linked,IdleRpm+throttle*1000),IdleRpm,RedlineRpm);
            EngineRpm+=(target-EngineRpm)*(1-Math.Exp(-dt*12));
            WheelTorque=0;
            if(Gear!=0&&!Shifting)
            {
                double engineTorque=Car.FrameTorque(EngineRpm);
                double limiter=Clamp((RedlineRpm-linked)/500,0,1);
                double speedFade=SpeedFade(signedSpeed);
                WheelTorque=Math.Sign(Gear)*Math.Min(Car.FrameWheelTorque,engineTorque*Turns(Gear)*Efficiency*.5)*throttle*limiter*speedFade;
            }
            BrakeTorque=Car.BrakeTorque*(interlock?1:brake);
            for(int i=0;i<4;i++)
                commands[i]=new RefinedTireDrive.Command(i>=2?WheelTorque:0,BrakeTorque,Car.TireGrip,i<2?steering:0);
        }
    }
}
