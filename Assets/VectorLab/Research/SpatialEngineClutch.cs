using System;

namespace VectorLab.Research
{
    // Independent crankshaft + ideal gearbox + two equal wheel inertias.
    // No vehicle/chassis reaction yet. The caller owns wheel speeds; this
    // coupon returns their post-clutch values and exact impulse/work ledger.
    public static class SpatialEngineClutch
    {
        public const double EngineInertia=.25,ClutchCapacity=240;
        public const double StallRpm=400,RestartRpm=650,StallSeconds=.025,StarterTorque=80;
        public const double FinalDriveEfficiency=.96;
        public static double GearEfficiency(int gear)
        {
            switch(gear)
            {
                case -1:return .93;
                case 0:return 1;
                case 1:return .95;
                case 2:return .96;
                case 3:return .97;
                case 4:return .98;
                case 5:return .97;
                case 6:return .96;
                case 7:return .95;
                case 8:return .94;
                default:throw new ArgumentOutOfRangeException(nameof(gear));
            }
        }
        public const double WheelInertia=RefinedWheelRotation.DefaultInertia;
        public const double RpmToRadians=2*Math.PI/60;
        public const double IdleOmega=RefinedDrivingPowertrain.IdleRpm*RpmToRadians;
        public const double RedlineOmega=RefinedDrivingPowertrain.RedlineRpm*RpmToRadians;
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp(double x,double lo,double hi)=>Math.Max(lo,Math.Min(hi,x));
        public static double Energy(double engine,double left,double right)=>
            .5*EngineInertia*engine*engine+.5*WheelInertia*(left*left+right*right);
        public readonly struct Result
        {
            public readonly double EngineOmega,LeftOmega,RightOmega;
            public readonly double CombustionImpulse,DragImpulse,ClutchImpulse,WheelImpulse;
            public readonly double StarterImpulse,StarterWork;
            public readonly double GearLoss,FinalDriveLoss,CrankMeshDragImpulse,IdealWheelImpulse;
            public readonly double CombustionWork,DragLoss,ClutchLoss,EnergyResidual;
            public readonly double SlipBefore,SlipAfter,EngineAngularResidual,WheelAngularResidual;
            public double EngineRpm=>EngineOmega/RpmToRadians;
            public Result(double engine,double left,double right,double combustion,double drag,double clutch,double wheel,
                double work,double dragLoss,double clutchLoss,double residual,double before,double after,double engineResidual,double wheelResidual,
                double starterImpulse=0,double starterWork=0,double gearLoss=0,double finalDriveLoss=0,
                double crankMeshDragImpulse=0,double idealWheelImpulse=0)
            {
                GearLoss=gearLoss;FinalDriveLoss=finalDriveLoss;CrankMeshDragImpulse=crankMeshDragImpulse;IdealWheelImpulse=idealWheelImpulse;
                StarterImpulse=starterImpulse;StarterWork=starterWork;
                EngineOmega=engine;LeftOmega=left;RightOmega=right;
                CombustionImpulse=combustion;DragImpulse=drag;ClutchImpulse=clutch;WheelImpulse=wheel;
                CombustionWork=work;DragLoss=dragLoss;ClutchLoss=clutchLoss;EnergyResidual=residual;
                SlipBefore=before;SlipAfter=after;EngineAngularResidual=engineResidual;WheelAngularResidual=wheelResidual;
            }
        }
        public readonly struct Control
        {
            public readonly int Gear;
            public readonly double Throttle,Engagement,MaxDriveWheelTorque;
            public readonly CarSpec Car;
            public readonly bool IgnitionSimulation,StarterRequested,DrivetrainLosses;
            public Control(int gear,double throttle,double engagement,double maxDriveWheelTorque,bool ignitionSimulation=false,bool starterRequested=false,bool drivetrainLosses=false,CarSpec car=null)
            {
                Car=car;
                RefinedDrivingPowertrain.SignedOverallRatio(gear,car);
                if(!Finite(throttle)||throttle<0||throttle>1||!Finite(engagement)||engagement<0||engagement>1||
                    !Finite(maxDriveWheelTorque)||maxDriveWheelTorque<0||maxDriveWheelTorque>RefinedWheelRotation.MaximumTorque)
                    throw new ArgumentException("Invalid physical powertrain control");
                if(starterRequested&&(!ignitionSimulation||(gear!=0&&engagement!=0)))
                    throw new ArgumentException("Starter requires disconnected clutch");
                Gear=gear;Throttle=throttle;Engagement=engagement;MaxDriveWheelTorque=maxDriveWheelTorque;
                IgnitionSimulation=ignitionSimulation;StarterRequested=starterRequested;DrivetrainLosses=drivetrainLosses;
            }
        }
        public static Result Step(double engine,double left,double right,int gear,double throttle,double engagement,double dt,
            double maxDriveWheelTorque=RefinedWheelRotation.MaximumTorque,bool running=true,bool starter=false,bool drivetrainLosses=false,CarSpec car=null)
        {
            if(!Finite(engine)||engine<0||engine>10000||!Finite(left)||Math.Abs(left)>2000||
                !Finite(right)||Math.Abs(right)>2000||!Finite(throttle)||throttle<0||throttle>1||
                !Finite(engagement)||engagement<0||engagement>1||!Finite(dt)||dt<=0||dt>1.0/480+1e-9||
                !Finite(maxDriveWheelTorque)||maxDriveWheelTorque<0||maxDriveWheelTorque>RefinedWheelRotation.MaximumTorque)
                throw new ArgumentException("Invalid engine/clutch operating point");
            car=car??CarSpec.Sedan;
            double ratio=RefinedDrivingPowertrain.SignedOverallRatio(gear,car);
            double rpm=engine/RpmToRadians;
            // Fuel torque tapers to zero near redline. Overrun may still
            // back-drive the crank above redline: never erase that energy.
            double limiter=Clamp((RefinedDrivingPowertrain.RedlineRpm-rpm)/500,0,1);
            double combustionTorque=car.FrameTorque(rpm)*throttle*limiter;
            double dragTorque=12+.025*engine;
            // Explicit automatic idle assist, including recovery from zero.
            // Not a starter/ignition/stall simulation.
            double idle=engine<=IdleOmega?Math.Min(65,dragTorque+2*(IdleOmega-engine)):0;
            if(starter&&(running||(gear!=0&&engagement!=0)))throw new ArgumentException("Invalid starter state");
            double combustion=running?(combustionTorque+idle)*dt:0;
            double driven=engine+combustion/EngineInertia;
            double work=combustion*engine+.5*combustion*combustion/EngineInertia;
            double starterImpulse=starter?Math.Min(StarterTorque*dt,Math.Max(0,((RestartRpm+100)*RpmToRadians-driven)*EngineInertia)):0;
            double starterWork=starterImpulse*driven+.5*starterImpulse*starterImpulse/EngineInertia;
            driven+=starterImpulse/EngineInertia;
            double drag=Math.Min(dragTorque*dt,driven*EngineInertia);
            double pre=driven-drag/EngineInertia;
            double dragLoss=drag*driven-.5*drag*drag/EngineInertia;
            double mismatch=ratio==0?0:pre-ratio*(left+right)*.5;
            double inverse=1/EngineInertia+ratio*ratio/(2*WheelInertia);
            double clutch=ratio==0?0:Math.Sign(mismatch)*Math.Min(Math.Abs(mismatch)/inverse,car.FrameClutchCapacity*engagement*dt);
            // One-way crank rotation guard; no hard speed clamp or hidden
            // energy injection. Negative impulse is allowed for engine braking.
            clutch=Math.Min(clutch,pre*EngineInertia);
            // Limit positive crank-to-axle transfer, not back-drive.
            // Re-evaluate the actual reaction and dissipation rather than
            // discard a wheel impulse after it has left the crankshaft.
            if(ratio!=0&&clutch>0)clutch=Math.Min(clutch,2*maxDriveWheelTorque*dt/Math.Abs(ratio));
            double wheel=ratio*clutch*.5;
            double e=pre-clutch/EngineInertia,l=left+wheel/WheelInertia,r=right+wheel/WheelInertia;
            // Ideal clutch impulse first, then a passive receiving-side
            // mesh-loss correction. Equal wheel impulses preserve the axle's
            // relative speed. Efficiencies are synthetic fractions of ideal
            // positive receiving work, not measured shaft/input efficiencies.
            double idealWheel=wheel,gearLoss=0,finalLoss=0,crankMeshDrag=0;
            if(drivetrainLosses&&clutch!=0)
            {
                double eta=GearEfficiency(gear);
                if(clutch>0)
                {
                    double meanBefore=(left+right)*.5,meanAfter=(l+r)*.5;
                    double received=Math.Max(0,WheelInertia*(meanAfter-meanBefore)*(meanAfter+meanBefore));
                    gearLoss=received*(1-eta);
                    finalLoss=(received-gearLoss)*(1-FinalDriveEfficiency);
                    double dissipated=gearLoss+finalLoss;
                    if(dissipated>0)
                    {
                        double magnitude=Math.Abs(meanAfter);
                        double reduced=Math.Sqrt(Math.Max(0,magnitude*magnitude-dissipated/WheelInertia));
                        double correction=Math.Sign(meanAfter)*dissipated/(magnitude+reduced);
                        wheel-=correction;
                        l=left+wheel/WheelInertia;r=right+wheel/WheelInertia;
                    }
                }
                else
                {
                    // Reverse power flow encounters final drive first.
                    double received=Math.Max(0,.5*EngineInertia*(e-pre)*(e+pre));
                    finalLoss=received*(1-FinalDriveEfficiency);
                    gearLoss=(received-finalLoss)*(1-eta);
                    double dissipated=gearLoss+finalLoss;
                    if(dissipated>0)
                    {
                        double reduced=Math.Sqrt(Math.Max(0,e*e-2*dissipated/EngineInertia));
                        crankMeshDrag=2*dissipated/(e+reduced);
                        e-=crankMeshDrag/EngineInertia;
                    }
                }
            }
            double after=ratio==0?0:e-ratio*(l+r)*.5;
            double loss=clutch*mismatch-.5*inverse*clutch*clutch;
            double residual=Energy(e,l,r)-Energy(engine,left,right)-work-starterWork+dragLoss+loss+gearLoss+finalLoss;
            double er=EngineInertia*(e-engine)-combustion-starterImpulse+drag+clutch+crankMeshDrag;
            double wr=WheelInertia*((l-left)+(r-right))-2*wheel;
            if(!Finite(residual)||!Finite(loss)||loss< -1e-8||dragLoss< -1e-8||
                !Finite(e)||!Finite(l)||!Finite(r)||e< -1e-10||
                !Finite(gearLoss)||!Finite(finalLoss)||gearLoss<0||finalLoss<0||
                Math.Abs(er)>1e-8||Math.Abs(wr)>1e-8||
                Math.Abs(residual)>1e-8*Math.Max(1,Energy(engine,left,right)+work))
                throw new InvalidOperationException("Engine/clutch energy audit failed");
            return new Result(e,l,r,combustion,drag,clutch,wheel,work,Math.Max(0,dragLoss),Math.Max(0,loss),
                residual,mismatch,after,er,wr,starterImpulse,starterWork,gearLoss,finalLoss,crankMeshDrag,idealWheel);
        }
    }
}
