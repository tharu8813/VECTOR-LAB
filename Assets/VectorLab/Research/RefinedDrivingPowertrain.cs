using System;

namespace VectorLab.Research
{
    // Low-speed automatic powertrain for the playable alpha.
    // A kinematic engine RPM estimate and torque-converter launch floor,
    // not a simulated clutch or independent crankshaft inertia.
    public sealed class RefinedDrivingPowertrain
    {
        public CarSpec Car { get; internal set; }
        // Of the plain sedan; the gearing of a car is in its CarSpec.
        public const double IdleRpm=850,RedlineRpm=6500,FinalDrive=3.7,Efficiency=.88;
        public const double MaxSteeringDegrees=45;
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
        private double reverseLimit=ReverseSpeedLimit;
        public double ReverseLimit
        {
            get=>reverseLimit;
            set{if(!(value>=ReverseSpeedLimit&&value<=20))throw new ArgumentOutOfRangeException(nameof(value));reverseLimit=value;}
        }
        // For driving rather than experiments: the car slows down when both pedals are let go and then
        // stands, and D does not crawl.
        public bool RoadManners;
        // From a standstill the pedals move the lever: reverse to R, forward out of P and N to D.
        public bool PedalLever;
        // R was chosen with the pedal: the forward pedal brings D back.
        public bool PedalReverse { get; private set; }
        private double standing,released,upshiftHold;
        private const double PedalReverseSeconds=.25,UpshiftHoldSeconds=1.0;
        // Friction of an engine that is not fed, at one of the two driven wheels.
        internal double CoastTorque(double throttle)=>Gear==0||Shifting||throttle>0?0:
            (Car.EngineDrag+Car.EngineDragPerRpm*EngineRpm)/Car.MassRatio*Turns(Gear)*.5;
        // Full drive until 1.5 m/s below the limit, then none at the limit.
        internal double SpeedFade(double signedSpeed)=>
            Clamp(((Gear<0?reverseLimit:forwardSpeedLimit)-Math.Abs(signedSpeed))/1.5,0,1);
        public bool ManualTransmission { get; }
        public ShiftDecision LastShiftDecision { get; private set; }
        // The lever of an automatic, worked by hand. Null chooses the direction by the pedals.
        public enum GearLever { Park, Reverse, Neutral, Drive }
        public GearLever? Lever { get; private set; }
        // With the lever or by hand, the second pedal only brakes.
        public bool PedalsOnly=>ManualTransmission||Lever.HasValue&&!PedalReverse;
        // A gear chosen with the paddles stays until the lever goes to D again.
        public bool Holding { get; private set; }
        // Set by the ignition. A standing engine drives nothing.
        public bool EngineOn=true,Cranking;
        internal void ClampGear(){if(Gear>Car.Gears)Gear=Car.Gears;}
        public const double LeverSpeed=1.4,CreepSpeed=1.9,CreepTorque=95,CrankRpm=230;
        private double lastWheelRpm;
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
            car=car??CarSpec.Sedan;
            if(gear< -1||gear>car.Gears)throw new ArgumentOutOfRangeException(nameof(gear));
            return gear==0?0:Math.Sign(gear)*car.Ratio(gear)*car.FinalDrive;
        }
        internal void SetPhysicalFeedback(double engineRpm,double meanWheelTorque)
        {
            if(!Finite(engineRpm)||engineRpm<0||!Finite(meanWheelTorque))throw new ArgumentException("Invalid physical feedback");
            EngineRpm=engineRpm;WheelTorque=meanWheelTorque;
        }
        public void Reset()
        {Lever=null;Holding=Cranking=PedalReverse=false;standing=released=upshiftHold=0;EngineOn=true;lastWheelRpm=0;Gear=ManualTransmission?0:1;EngineRpm=IdleRpm;ShiftRemaining=0;WheelTorque=0;BrakeTorque=0;LastShiftDecision=ShiftDecision.None;}
        // Rolling already: the gear an automatic gearbox would be in.
        internal void Engage(double speed)
        {
            double wheel=Math.Max(0,speed)/RefinedUnsprungSuspension.Radius*30/Math.PI;Gear=1;for(int g=2;g<=Car.Gears;g++)if(wheel*Car.Ratio(g)*Car.FinalDrive>1750)Gear=g;
            ShiftRemaining=0;upshiftHold=0;EngineOn=true;EngineRpm=Math.Max(IdleRpm,wheel*Car.Ratio(Gear)*Car.FinalDrive);
        }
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
                Math.Abs(rearRightRpm)>20000||!Finite(steering)||Math.Abs(steering)>MaxSteeringDegrees||
                commands==null||commands.Length!=4||(manualGear.HasValue&&(!ManualTransmission||manualGear.Value< -1||manualGear.Value>Car.Gears)))
                throw new ArgumentException("Invalid driving powertrain input");
            double before=EngineRpm;lastWheelRpm=Math.Abs((rearLeftRpm+rearRightRpm)*.5);
            if(ManualTransmission)
                StepManual(dt,signedSpeed,rearLeftRpm,rearRightRpm,throttlePedal,reversePedal,brakePedal,steering,commands,manualGear);
            else if(Lever.HasValue)
            {
                if(PedalLever)LeverByPedal(dt,signedSpeed,throttlePedal,reversePedal);
                // Going back by the pedal, the forward one brakes first.
                if(PedalReverse)StepLever(dt,signedSpeed,throttlePedal>0?0:reversePedal,Math.Max(throttlePedal,brakePedal),steering,commands);
                else StepLever(dt,signedSpeed,throttlePedal,Math.Max(reversePedal,brakePedal),steering,commands);
            }
            else StepPedals(dt,signedSpeed,rearLeftRpm,rearRightRpm,throttlePedal,reversePedal,brakePedal,steering,commands);
            if(EngineOn)return;
            // Out of gear in effect: it neither pulls nor turns.
            WheelTorque=0;EngineRpm=before+((Cranking?CrankRpm:0)-before)*(1-Math.Exp(-dt*4));
            for(int i=2;i<4;i++)commands[i]=new RefinedTireDrive.Command(0,commands[i].BrakeTorque,commands[i].Surface,commands[i].SteerDegrees);
        }
        private void LeverByPedal(double dt,double signedSpeed,double throttlePedal,double reversePedal)
        {
            bool still=Math.Abs(signedSpeed)<=.35;
            if(PedalReverse){if(throttlePedal>0&&still){Lever=GearLever.Drive;PedalReverse=false;}return;}
            bool free=Lever==GearLever.Park||Lever==GearLever.Neutral,back=reversePedal>0&&throttlePedal==0&&Lever!=GearLever.Reverse,on=free&&throttlePedal>0&&reversePedal==0;
            // Short taps add up; a pause between two of them does not start the wait anew.
            standing=!still?0:back||on?standing+dt:standing;if(standing<PedalReverseSeconds||!back&&!on)return;
            Lever=on?GearLever.Drive:GearLever.Reverse;PedalReverse=!on;Holding=false;standing=0;
        }
        // Moves the lever. Park and the opposite direction need a car that almost stands.
        public ShiftDecision Select(GearLever lever,double signedSpeed)
        {
            if(ManualTransmission||!Enum.IsDefined(typeof(GearLever),lever))return LastShiftDecision=ShiftDecision.None;
            if(lever==GearLever.Park&&Math.Abs(signedSpeed)>LeverSpeed||lever==GearLever.Drive&&signedSpeed<-LeverSpeed||lever==GearLever.Reverse&&signedSpeed>LeverSpeed)
                return LastShiftDecision=ShiftDecision.DirectionInterlock;
            Lever=lever;Holding=PedalReverse=false;standing=0;return LastShiftDecision=ShiftDecision.Accepted;
        }
        // One gear up or down while in D.
        public ShiftDecision Paddle(int step)
        {
            if(Lever!=GearLever.Drive||Gear<1||step==0)return LastShiftDecision=ShiftDecision.None;
            int gear=Gear+Math.Sign(step);
            if(gear<1||gear>Car.Gears){Holding=true;return LastShiftDecision=ShiftDecision.None;}
            if(Shifting)return LastShiftDecision=ShiftDecision.Busy;
            if(lastWheelRpm*Turns(gear)>RedlineRpm)return LastShiftDecision=ShiftDecision.OverRev;
            Holding=true;Gear=gear;ShiftRemaining=Car.ShiftSeconds;return LastShiftDecision=ShiftDecision.Accepted;
        }
        private void StepLever(double dt,double signedSpeed,double throttlePedal,double brake,double steering,RefinedTireDrive.Command[] commands)
        {
            int way=Lever==GearLever.Drive?1:Lever==GearLever.Reverse?-1:0;
            ShiftRemaining=Math.Max(0,ShiftRemaining-dt);upshiftHold=Math.Max(0,upshiftHold-dt);
            if(way==0){if(Gear!=0){Gear=0;ShiftRemaining=Car.ShiftSeconds;upshiftHold=0;}}
            else if(Math.Sign(Gear)!=way)
            {
                Gear=way;ShiftRemaining=Car.ShiftSeconds;upshiftHold=0;
                // Back into D on the move takes the gear that fits.
                while(way>0&&Gear<Car.Gears&&lastWheelRpm*Turns(Gear)>3500)Gear++;
            }
            bool interlock=throttlePedal>0&&way!=0&&signedSpeed*way<-.35,braking=brake>0||interlock;
            double throttle=braking?0:throttlePedal;released=throttle>0||braking?0:released+dt;
            if(Gear>0&&!Shifting)
            {
                double chosen=Car.GearboxRpm(lastWheelRpm,signedSpeed),turning=chosen*Turns(Gear);
                if(Holding){if(Gear>1&&lastWheelRpm*Turns(Gear)<900){Gear--;ShiftRemaining=Car.ShiftSeconds;}}
                else if(!braking&&(throttle>0?Car.ChangeUp(turning,throttle):Car.EasesUp(turning,released))&&Gear<Car.Gears){Gear++;ShiftRemaining=Car.ShiftSeconds;upshiftHold=UpshiftHoldSeconds;}
                else if(!braking&&Gear>1&&(upshiftHold<=0||turning<IdleRpm+250||throttle>.85)&&Car.ChangeDown(turning,chosen*Turns(Gear-1),throttle)){Gear--;ShiftRemaining=Car.ShiftSeconds;upshiftHold=0;}
            }
            double linked=Gear==0?0:lastWheelRpm*Turns(Gear);
            double target=Clamp(Math.Max(linked,IdleRpm+throttle*(Gear==0?4200:1000)),IdleRpm,RedlineRpm);
            EngineRpm+=(target-EngineRpm)*(1-Math.Exp(-dt*(Gear==0?6:12)));
            WheelTorque=0;
            if(Gear!=0&&!Shifting&&!braking)
            {
                double pull=Math.Min(Car.FrameWheelTorque,Car.FrameTorque(EngineRpm)*Turns(Gear)*Efficiency*.5)*throttle*
                    Clamp((RedlineRpm-linked)/500,0,1)*SpeedFade(signedSpeed);
                // The converter lets the car crawl once the brake is let go.
                WheelTorque=way*Math.Max(pull,(RoadManners?0:CreepTorque)*Clamp((CreepSpeed-signedSpeed*way)/CreepSpeed,0,1));
            }
            BrakeTorque=Car.BrakeTorque*(interlock?1:brake);
            for(int i=0;i<4;i++)
                commands[i]=new RefinedTireDrive.Command(i>=2?WheelTorque:0,BrakeTorque,Car.TireGrip,i<2?steering:0);
        }
        // The simple automatic: the second pedal brakes, then drives backwards.
        private void StepPedals(double dt,double signedSpeed,double rearLeftRpm,double rearRightRpm,
            double throttlePedal,double reversePedal,double brakePedal,double steering,RefinedTireDrive.Command[] commands)
        {
            bool gas=throttlePedal>0,reverse=reversePedal>0;
            bool interlock=(gas&&reverse)||(reverse&&signedSpeed>.35)||(gas&&signedSpeed<-.35);
            bool braking=brakePedal>0||interlock;
            int requested=gas&&!reverse?1:reverse&&!gas?-1:0;
            double throttle=!braking?(requested>0?throttlePedal:requested<0?reversePedal:0):0;
            released=throttle>0||braking?0:released+dt;
            double wheelRpm=Math.Abs((rearLeftRpm+rearRightRpm)*.5);
            ShiftRemaining=Math.Max(0,ShiftRemaining-dt);upshiftHold=Math.Max(0,upshiftHold-dt);
            if(!braking&&requested!=0&&Math.Abs(signedSpeed)<=.35&&Math.Sign(Gear)!=requested)
            {Gear=requested;ShiftRemaining=Car.ShiftSeconds;upshiftHold=0;}
            double linked=wheelRpm*Turns(Gear);
            if(Gear>0&&!Shifting&&!braking)
            {
                double chosen=Car.GearboxRpm(wheelRpm,signedSpeed),turning=chosen*Turns(Gear);
                if((throttle>0?Car.ChangeUp(turning,throttle):Car.EasesUp(turning,released))&&Gear<Car.Gears)
                {Gear++;ShiftRemaining=Car.ShiftSeconds;upshiftHold=UpshiftHoldSeconds;}
                else if(Gear>1&&(upshiftHold<=0||turning<IdleRpm+250||throttle>.85)&&Car.ChangeDown(turning,chosen*Turns(Gear-1),throttle))
                {Gear--;ShiftRemaining=Car.ShiftSeconds;upshiftHold=0;}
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
