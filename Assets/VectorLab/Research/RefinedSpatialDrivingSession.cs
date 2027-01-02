using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Fixed-tick input adapter shared by integration tests and a future Unity
    // preview. Does not read keyboard, change transforms or create GameObjects.
    public sealed class RefinedSpatialDrivingSession
    {
        public const float Dt=1f/120;
        public RefinedSpatialSuspension Rig { get; }
        public RefinedDrivingPowertrain Powertrain { get; }
        public CarSpec Car { get; private set; }
        public RefinedAxleDifferential Differential { get; }
        public RefinedSpatialRoad Road { get; }
        public bool ExperimentalHillHold { get; }
        private readonly SpatialHillHold hillHold=new SpatialHillHold();
        public SpatialHillHold.Phase HillHoldState=>hillHold.State;
        public double HillHoldRemaining=>hillHold.Remaining;
        public double LastHillBrakeRequest { get; private set; }
        public bool LastParkingBrake { get; private set; }
        public double LastRoadSlope { get; private set; }
        public int Substeps { get; }
        public bool ExperimentalPhysicalPowertrain { get; }
        public bool ExperimentalStructuralPowertrain { get; }
        public bool ExperimentalIgnition { get; }
        public bool ExperimentalDrivetrainLosses { get; }
        public bool ExperimentalThermal { get; }
        public bool ExperimentalThermalProtection { get; }
        public bool ExperimentalCoolingCircuit { get; }
        public bool ExperimentalCoolingDamage { get; }
        public double FrontPermanentCrush { get; private set; }
        public bool ExperimentalPowertrainWear { get; }
        private readonly SpatialPowertrainWear.State initialWearState;
        public SpatialPowertrainWear.State WearState { get; private set; }
        public SpatialPowertrainWear.Result LastWearTick { get; private set; }
        // Capacity multipliers actually held during the last tick.
        public double AppliedEngineFactor { get; private set; }=1;
        public double AppliedClutchFactor { get; private set; }=1;
        private readonly SpatialCoolingCircuit.State initialCoolingState;
        public SpatialCoolingCircuit.State CoolingState { get; private set; }
        public double TotalThermalEnergy=>ThermalState.Total+CoolingState.Total+Rig.LsdCondition.Heat;
        private readonly SpatialPowertrainThermal.Heat initialThermalState;
        // Factors held over the last completed mechanical tick.
        public SpatialPowertrainThermal.Protection ThermalProtection { get; private set; }=SpatialPowertrainThermal.Protection.Unrestricted;
        public SpatialPowertrainThermal.Heat ThermalState { get; private set; }
        public SpatialPowertrainThermal.Result LastThermalTick { get; private set; }
        public bool StarterAllowed { get; private set; }
        // Null denotes the original automatic clutch policy. Pedal convention:
        // zero released, one fully depressed. Engagement is the commanded
        // capacity before the independent axle-disconnect/TCS restrictions.
        public float? LastClutchPedal { get; private set; }
        public double ClutchEngagementCommand { get; private set; }
        // Set by the Unity runtime to the Burst face-sweep prefilter. Results
        // are bit-identical with or without it; null keeps the managed path.
        public static IFaceSweepPrefilter DefaultFaceSweepPrefilter { get; set; }
        public static IAxialForceKernel DefaultAxialForceKernel { get; set; }
        public static IBendForceKernel DefaultBendForceKernel { get; set; }
        // Registered by Unity Burst, never selected implicitly.
        public static IAxialGeometryKernel ExperimentalAxialGeometryKernel { get; set; }
        // Guide links at 10x the research stiffness (1.2 MN/m, about a real
        // control arm with bushings). At 1x the outer hubs tucked ~0.77 m under
        // the body in a 0.6 steer turn at 9 m/s and the car fell on its side.
        public const float DrivingGuideStiffnessScale=10f;
        public int Ticks { get; private set; }
        public float Steering { get; private set; }
        public RefinedSpatialSuspension.Tick LastTick { get; private set; }
        private readonly SpatialForceFeedback forceFeedback=new SpatialForceFeedback();
        public SpatialForceFeedback.Sample LastForceFeedback { get; private set; }
        public void ResetForceFeedback(){forceFeedback.Reset();LastForceFeedback=default;}
        private readonly float[] ground=new float[4];
        private readonly Vector3[] hillNormals=new Vector3[4];
        private readonly RefinedTireDrive.Command[] commands=new RefinedTireDrive.Command[4];
        // Read-only final command sent to the tire adapter, not measured wheel orientation.
        public double LastWheelSteerCommandDegrees(RefinedSuspensionSupport.Corner corner)=>commands[(int)corner].SteerDegrees;
        public readonly struct Input
        {
            public readonly float ThrottlePedal,ReversePedal,BrakePedal;
            public bool Gas=>ThrottlePedal>0;
            public bool Reverse=>ReversePedal>0;
            public bool Brake=>BrakePedal>0;
            public readonly float Steer;
            public readonly int? ManualGear;
            public readonly float? ClutchPedal;
            public readonly bool Starter,ParkingBrake;
            public Input(bool gas=false,bool reverse=false,bool brake=false,float steer=0,int? manualGear=null,float? clutchPedal=null,bool starter=false,bool parkingBrake=false)
                :this(gas?1f:0f,reverse?1f:0f,brake?1f:0f,steer,manualGear,clutchPedal,starter,parkingBrake){}
            public Input(float throttlePedal,float reversePedal,float brakePedal,float steer=0,int? manualGear=null,float? clutchPedal=null,bool starter=false,bool parkingBrake=false)
            {ThrottlePedal=throttlePedal;ReversePedal=reversePedal;BrakePedal=brakePedal;Steer=steer;ManualGear=manualGear;ClutchPedal=clutchPedal;Starter=starter;ParkingBrake=parkingBrake;}
        }
        // For driving: steam, smoke and fire of a crushed nose. Null leaves the engine as it is.
        public EngineHarm Harm { get; set; }
        // Brakes after a crash and wheels that rub; null without.
        public SpatialCrashStop CrashStop { get; set; }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool ValidPedal(float x)=>Finite(x)&&x>=0&&x<=1;
        public RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode differential=RefinedAxleDifferential.Mode.Open,
            RefinedSpatialRoad road=null,bool breakable=false,bool optimizeContacts=true,bool drivingSupports=true,float guideStiffnessScale=DrivingGuideStiffnessScale,bool reusePristineAxialStrain=false,bool experimentalCamberTraction=false,bool experimentalAbs=false,bool experimentalTcs=false,bool manualTransmission=false,bool tcsLaunchCompensation=true,bool experimentalPhysicalPowertrain=false,bool experimentalIgnition=false,bool experimentalDrivetrainLosses=false,bool experimentalThermal=false,bool experimentalThermalProtection=false,
            SpatialPowertrainThermal.Heat initialHeat=default,bool experimentalCoolingCircuit=false,
            SpatialCoolingCircuit.State initialCoolant=default,bool experimentalPowertrainWear=false,
            SpatialPowertrainWear.State initialWear=default,bool experimentalCoolingDamage=false,bool experimentalStructuralPowertrain=false,bool experimentalLoadSensitivity=false,bool experimentalTireRelaxation=false,bool experimentalTireCondition=false,bool experimentalTirePressure=false,bool experimentalPressureMechanics=false,bool experimentalBrakeThermal=false,SpatialBrakeThermal.State initialBrakeHeat=default,bool experimentalBrakeWear=false,SpatialBrakeWear.State initialBrakeWear=default,bool experimentalBrakeHydraulics=false,
            SpatialBrakeHydraulics.State initialCircuitA=default,SpatialBrakeHydraulics.State initialCircuitB=default,
            bool experimentalBrakeFluid=false,SpatialBrakeFluid.State initialFluidA=default,SpatialBrakeFluid.State initialFluidB=default,
            bool experimentalBrakePressure=false,bool experimentalAbsValve=false,bool experimentalEbd=false,bool experimentalEsc=false,bool experimentalRsc=false,bool experimentalRscBrake=false,bool experimentalAssistStabilization=false,bool experimentalAssistFailsafe=false,bool experimentalRscRoadFrame=false,bool experimentalEscRoadFrame=false,bool alignInitialRoad=false,bool settleInitialRoad=false,bool experimentalHillHold=false,bool experimentalLowSpeedTraction=false,bool experimentalLowSpeedBrakeCoupling=false,bool experimentalMechanicalParking=false,
            SpatialMechanicalParkingBrake.State initialParkingLeft=default,SpatialMechanicalParkingBrake.State initialParkingRight=default,bool experimentalSlidingGrip=false,bool experimentalSlidingGripAssist=false,bool experimentalTorqueSensitiveLsd=false,double differentialClutchTorque=200,bool experimentalAsymmetricLsd=false,bool experimentalLsdCondition=false,SpatialLsdCondition.State initialLsdCondition=default,bool experimentalDriftMode=false,bool startInDriftMode=true,
            StaticBoxContact[] obstacles=null,SpatialObstacleField obstacleField=null,bool yieldingStructure=true,CarSpec car=null,int movingSlots=0)
        {
            Car=car??CarSpec.Sedan;airDrag=.5*1.2*Car.FrameDragArea;
            if(obstacleField!=null)
            {
                if(obstacles!=null)throw new ArgumentException("Use either fixed obstacles or an obstacle field");
                if(movingSlots<0||movingSlots>16)throw new ArgumentException("Moving obstacle count");
                ObstacleField=obstacleField;MovingSlots=movingSlots;obstacles=new StaticBoxContact[SpatialObstacleField.Slots+movingSlots];
                for(int i=0;i<obstacles.Length;i++)obstacles[i]=SpatialObstacleField.Parked(i);
                for(int i=0;i<slotIds.Length;i++)slotIds[i]=-1;
            }
            if(experimentalStructuralPowertrain&&!experimentalPhysicalPowertrain)
                throw new ArgumentException("Structural powertrain requires physical engine");
            ExperimentalStructuralPowertrain=experimentalStructuralPowertrain;
            if(experimentalCoolingDamage&&!experimentalCoolingCircuit)throw new ArgumentException("Cooling damage requires cooling circuit");
            if(!experimentalCoolingDamage&&(initialCoolant.Damage!=0||initialCoolant.LostFraction!=0))
                throw new ArgumentException("Damaged coolant requires cooling damage model");
            ExperimentalCoolingDamage=experimentalCoolingDamage;
            if(experimentalPowertrainWear&&!experimentalThermal)throw new ArgumentException("Wear requires thermal model");
            if(!experimentalPowertrainWear&&(initialWear.EngineDamage!=0||initialWear.ClutchDamage!=0))
                throw new ArgumentException("Initial wear requires wear model");
            ExperimentalPowertrainWear=experimentalPowertrainWear;initialWearState=initialWear;WearState=initialWear;
            if(experimentalCoolingCircuit&&!experimentalThermal)throw new ArgumentException("Cooling circuit requires thermal model");
            if(!experimentalCoolingCircuit&&(initialCoolant.Total!=0||initialCoolant.Fan))
                throw new ArgumentException("Initial coolant requires cooling circuit");
            ExperimentalCoolingCircuit=experimentalCoolingCircuit;initialCoolingState=initialCoolant;CoolingState=initialCoolant;
            if(experimentalThermalProtection&&!experimentalThermal)throw new ArgumentException("Thermal protection requires thermal model");
            if(!experimentalThermal&&initialHeat.Total!=0)throw new ArgumentException("Initial heat requires thermal model");
            ExperimentalThermalProtection=experimentalThermalProtection;
            initialThermalState=initialHeat;ThermalState=initialHeat;
            if(experimentalThermal&&!experimentalPhysicalPowertrain)throw new ArgumentException("Thermal model requires physical engine");
            ExperimentalThermal=experimentalThermal;
            if(experimentalDrivetrainLosses&&!experimentalPhysicalPowertrain)throw new ArgumentException("Drivetrain losses require physical engine");
            ExperimentalDrivetrainLosses=experimentalDrivetrainLosses;
            if(experimentalIgnition&&!experimentalPhysicalPowertrain)throw new ArgumentException("Ignition requires physical engine");
            ExperimentalPhysicalPowertrain=experimentalPhysicalPowertrain;ExperimentalIgnition=experimentalIgnition;
            Powertrain=new RefinedDrivingPowertrain(manualTransmission,Car);
            if(alignInitialRoad&&road==null)throw new ArgumentException("Road alignment requires a road");
            if(settleInitialRoad&&!alignInitialRoad)throw new ArgumentException("Static settlement requires aligned spawn");
            Road=road;ExperimentalHillHold=experimentalHillHold;
            if(experimentalDriftMode&&differential!=RefinedAxleDifferential.Mode.LimitedSlip)throw new ArgumentException("Drift mode requires limited-slip axle");
            if(experimentalLsdCondition&&differential!=RefinedAxleDifferential.Mode.LimitedSlip)throw new ArgumentException("LSD condition requires limited-slip axle");
            Differential=new RefinedAxleDifferential(differential,differentialClutchTorque,experimentalTorqueSensitiveLsd,experimentalAsymmetricLsd);
            // Road sessions exclude the old flat body plane. The optional
            // node terrain adapter supplies body reactions on the same road.
            // The driving vehicle adds subframe braces and upper engine mounts (RefinedFrontChassis.DrivingSupports).
            Rig=new RefinedSpatialSuspension(guided:true,groundContact:road==null,breakable:breakable,drivingSupports:drivingSupports,yieldingStructure:yieldingStructure,guideStiffnessScale:guideStiffnessScale,experimentalCamberTraction:experimentalCamberTraction,experimentalAbs:experimentalAbs,experimentalTcs:experimentalTcs,tcsLaunchCompensation:tcsLaunchCompensation,experimentalStructuralPowertrain:experimentalStructuralPowertrain,experimentalLoadSensitivity:experimentalLoadSensitivity,experimentalTireRelaxation:experimentalTireRelaxation,experimentalTireCondition:experimentalTireCondition,experimentalTirePressure:experimentalTirePressure,experimentalPressureMechanics:experimentalPressureMechanics,experimentalBrakeThermal:experimentalBrakeThermal,initialBrakeHeat:initialBrakeHeat,experimentalBrakeWear:experimentalBrakeWear,initialBrakeWear:initialBrakeWear,experimentalBrakeHydraulics:experimentalBrakeHydraulics,
                initialCircuitA:initialCircuitA,initialCircuitB:initialCircuitB,experimentalBrakeFluid:experimentalBrakeFluid,
                initialFluidA:initialFluidA,initialFluidB:initialFluidB,experimentalBrakePressure:experimentalBrakePressure,experimentalAbsValve:experimentalAbsValve,experimentalEbd:experimentalEbd,experimentalEsc:experimentalEsc,experimentalRsc:experimentalRsc,experimentalRscBrake:experimentalRscBrake,experimentalAssistStabilization:experimentalAssistStabilization,experimentalAssistFailsafe:experimentalAssistFailsafe,experimentalRscRoadFrame:experimentalRscRoadFrame,experimentalEscRoadFrame:experimentalEscRoadFrame,initialRoad:alignInitialRoad?road:null,settleInitialRoad:settleInitialRoad,experimentalLowSpeedTraction:experimentalLowSpeedTraction,experimentalLowSpeedBrakeCoupling:experimentalLowSpeedBrakeCoupling,experimentalMechanicalParking:experimentalMechanicalParking,
                initialParkingLeft:initialParkingLeft,initialParkingRight:initialParkingRight,experimentalSlidingGrip:experimentalSlidingGrip,experimentalSlidingGripAssist:experimentalSlidingGripAssist,experimentalLsdCondition:experimentalLsdCondition,initialLsdCondition:initialLsdCondition,experimentalDriftMode:experimentalDriftMode,startInDriftMode:startInDriftMode,obstacles:obstacles,car:Car);
            Rig.Solver.SkipUnchangedContactSweeps=optimizeContacts;
            Rig.Solver.ReusePristineAxialStrain=reusePristineAxialStrain;
            Rig.Solver.AxialForceKernel=DefaultAxialForceKernel;Rig.Solver.BendForceKernel=DefaultBendForceKernel;
            if(optimizeContacts&&DefaultFaceSweepPrefilter!=null)Rig.Solver.FaceSweepPrefilter=DefaultFaceSweepPrefilter;
            int minimum=Rig.Solver.MinimumMaterialSubsteps(Dt/RefinedUnsprungSuspension.CouplingSlices);
            if(minimum<=0||minimum>1024/RefinedUnsprungSuspension.CouplingSlices)
                throw new InvalidOperationException("Spatial session material guard");
            Substeps=Math.Max(112,minimum*RefinedUnsprungSuspension.CouplingSlices);
        }
        public Vector3 Heading
        {
            get
            {
                var forward=Rig.Attitude().Forward;forward.y=0;
                return forward.sqrMagnitude>1e-6f?forward.normalized:Vector3.forward;
            }
        }
        // Do not let the momentum of a separated wheel drive the vehicle speedometer.
        public float ForwardSpeed=>Vector3.Dot(Rig.Solver.Momentum()/Rig.SprungMass,Heading);
        private Vector3 LocalCenter=>(Rig.Solver.LocalPosition(14)+Rig.Solver.LocalPosition(15))*.5f;
        public Vector3 Center=>LocalCenter+Rig.Solver.Origin;
        // Keep the numbers small on long drives. Whole steps of 128 m subtract
        // exactly, and nothing changes on the 130 m test pad around the start.
        public const float OriginStep=128;
        // Turned by quarters to the left before the first tick, as a car that somebody parked.
        public void Face(int quarters)=>Rig.Face(quarters);
        // The settled car to a place, facing that way (radians from +x towards +z) and rolling at that speed in a gear that suits it.
        public void Put(Vector3 to,double heading,double speed)
        {
            double now=Math.Atan2(Heading.z,Heading.x),turn=now-heading;var way=new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading));
            Rig.Put(new Vector3(Center.x,0,Center.z),(float)Math.Sin(turn),(float)Math.Cos(turn),to,way*(float)speed,(float)speed);ClearObstacleSlots();Powertrain.Engage(speed);Steering=0;CrashStop?.Reset();
        }
        // From now on the body of another kind of car: its engine, gears, brakes, tyres and air drag. Its springs follow by EaseSprings.
        public void Become(CarSpec car){Car=Powertrain.Car=car;Powertrain.ClampGear();airDrag=.5*1.2*car.FrameDragArea;}
        public void EaseSprings(CarSpec car,float share)=>Rig.EaseSprings(car,share);
        // Up into the air as from a ramp, for checks; nose down and leaning to the right by so many radians a second.
        public void Throw(Vector3 speed,float pitch=0,float lean=0)=>Rig.Throw(speed,Vector3.Cross(Vector3.up,Heading)*pitch-Heading*lean,LocalCenter);
        // Another place on level ground, for checks and pictures.
        public void Relocate(float x,float z){var c=Center;Rig.Relocate(new Vector3(x-c.x,0,z-c.z));}
        private void FollowOrigin()
        {
            if(Road!=null&&Road.Shape!=RefinedSpatialRoad.Profile.Terrain||!RecenterOrigin)return;
            var c=LocalCenter;
            if(!(Math.Abs(c.x)>OriginStep||Math.Abs(c.z)>OriginStep))return;
            Rig.ShiftOrigin(new Vector3((float)Math.Round(c.x/OriginStep)*OriginStep,0,(float)Math.Round(c.z/OriginStep)*OriginStep));
        }
        // Quadratic drag of the car on the cabin and frame
        // nodes, so debris is not dragged along. It is external to the rig
        // tick; momentum audits add LastAirImpulse.
        private double airDrag;
        public double AirDragCoefficient=>airDrag;
        // Road car behaviour: mild understeer, air drag and steering that stays
        // within grip. Off for drifting and for the original research vehicle.
        public bool RoadHandling
        {
            get=>roadHandling;
            set
            {
                roadHandling=value;Rig.TcsWholeFriction=value;
                if(!value){roadDrift=false;driftReady=false;Rig.WheelspinShare=0;}
                Rig.FrontLateralStiffness=value&&!roadDrift?RefinedDrivingHandling.RoadFrontStiffness:1;
            }
        }
        private bool roadHandling;
        public Vector3 LastAirImpulse { get; private set; }
        // What the ground and walls gave to wheels that came off, against what the tick took them to do.
        public Vector3 LastLooseImpulse { get; private set; }
        private Vector3 ApplyAirDrag()
        {
            const int frame=43;
            var solver=Rig.Solver;Vector3 momentum=Vector3.zero;float mass=0;
            for(int i=0;i<frame;i++){float m=Rig.Model.Node(i).Mass;mass+=m;momentum+=solver.Velocity(i)*m;}
            var velocity=momentum/mass;
            var impulse=velocity*(float)(-airDrag*velocity.magnitude*Dt);
            for(int i=0;i<frame;i++)solver.ApplyImpulse(i,impulse*(Rig.Model.Node(i).Mass/mass));
            return impulse;
        }
        // Large maps: the nearest solids take turns in a few solver slots.
        public SpatialObstacleField ObstacleField { get; }
        private readonly int[] slotIds=new int[SpatialObstacleField.Slots],nearIds=new int[SpatialObstacleField.Slots];
        private readonly int[] looseIds=new int[SpatialObstacleField.Slots];
        public int NearObstacleCount { get; private set; }
        private void FollowObstacles()
        {
            if(ObstacleField==null)return;
            var c=Center;int count=ObstacleField.Select(c.x,c.z,SpatialObstacleField.Reach,nearIds);
            NearObstacleCount=count;
            for(int s=0;s<slotIds.Length;s++)
                if(slotIds[s]>=0&&Array.IndexOf(nearIds,slotIds[s],0,count)<0)
                {slotIds[s]=-1;Rig.ReplaceObstacle(s,SpatialObstacleField.Parked(s));}
            for(int k=0;k<count;k++)
            {
                int held=Array.IndexOf(slotIds,nearIds[k]);
                if(held>=0)
                {
                    // Boxes with a speed keep account of what they receive in each tick.
                    var box=ObstacleField.Box(nearIds[k]);if(box.Velocity!=Vector3.zero)Rig.ReplaceObstacle(held,box);
                    continue;
                }
                int free=Array.IndexOf(slotIds,-1);
                slotIds[free]=nearIds[k];Rig.ReplaceObstacle(free,ObstacleField.Box(nearIds[k]));
            }
        }
        // The solid of the field in a slot, -1 for none, and the push on it in the last tick if it can break, Ns.
        public int SolidIn(int slot)=>slotIds[slot];
        public Vector3 SolidReceived(int slot)=>Rig.ObstacleReceived(slot);
        // Other cars: placed anew before every tick, null for none. The solid slots come first.
        public int MovingSlots { get; }
        public void PlaceMoving(int slot,StaticBoxContact box)
        {
            if(slot<0||slot>=MovingSlots)throw new ArgumentOutOfRangeException(nameof(slot));
            slot+=SpatialObstacleField.Slots;var parked=SpatialObstacleField.Parked(slot);
            if(box==null&&Rig.Obstacle(slot).Min==parked.Min)return;
            Rig.ReplaceObstacle(slot,box??parked);
        }
        // Push on that box during the last tick, Ns.
        public Vector3 MovingReceived(int slot)=>Rig.ObstacleReceived(SpatialObstacleField.Slots+slot);
        private void ClearObstacleSlots()
        {
            for(int s=0;s<MovingSlots;s++)PlaceMoving(s,null);
            NearObstacleCount=0;if(ObstacleField==null)return;
            for(int s=0;s<slotIds.Length;s++){slotIds[s]=-1;Rig.ReplaceObstacle(s,SpatialObstacleField.Parked(s));}
        }
        // Off only to reproduce the rounding problem in checks.
        public bool RecenterOrigin { get; set; }=true;
        public bool DriftModeAvailable=>Rig.ExperimentalDriftMode||RoadHandling;
        public bool DriftModeActive=>Rig.DriftModeActive||roadDrift;
        public bool SetDriftMode(bool active)
        {
            if(Rig.ExperimentalDriftMode||!RoadHandling)return Rig.SetDriftMode(active);
            if(roadDrift==active)return true;
            roadDrift=active;driftReady=false;Rig.FrontLateralStiffness=active?1:RefinedDrivingHandling.RoadFrontStiffness;Rig.WheelspinShare=active?RoadDrift.Wheelspin:0;return true;
        }
        // The same for a road car on any map: the wheels at the back may spin and hold less, the front ones bite,
        // and the hands on the wheel follow the slide.
        private bool roadDrift,driftReady;private double driftYaw,driftHold,driftRate;private Vector3 driftHeading;
        // How far the tail hangs out, degrees; to the right positive.
        public double SlideDegrees { get; private set; }
        private void DriftSteer(float input,float speed,float gas)
        {
            var ahead=Heading;var right=Vector3.Cross(Vector3.up,ahead);double side=Vector3.Dot(Rig.Solver.Momentum()/Rig.SprungMass,right);
            if(driftReady)driftYaw+=(Vector3.Dot(ahead-driftHeading,right)/Dt-driftYaw)*.25;else{driftYaw=0;driftReady=true;}driftHeading=ahead;
            double was=SlideDegrees;SlideDegrees=Rig.Solver.Momentum().magnitude/Rig.SprungMass>2?-Math.Atan2(side,speed)*180/Math.PI:0;
            double rate=Math.IEEERemainder(SlideDegrees-was,360)/Dt;driftRate+=(Math.Max(-200,Math.Min(200,rate))-driftRate)*.2;
            driftHold=Math.Max(0,Math.Min(1,(speed-3)/3))*RoadDrift.Hold(SlideDegrees,driftRate,Math.Min(gas,Math.Min(1,Math.Abs(input)*1.5f)));Rig.WheelspinShare=RoadDrift.Wheelspin+(RoadDrift.LeastWheelspin-RoadDrift.Wheelspin)*driftHold;
            Steering=RoadDrift.Steer(Steering,input,speed,side,driftYaw,driftHold,Dt,RefinedDrivingHandling.RoadSteeringLimit(speed,Car.TireGrip,Car.SteeringLock));
        }
        public void Reset()
        {
            Rig.Reset();Harm?.Reset();CrashStop?.Reset();ClearObstacleSlots();Powertrain.Reset();Steering=0;roadDrift=false;driftReady=false;Rig.WheelspinShare=0;Rig.FrontLateralStiffness=roadHandling?RefinedDrivingHandling.RoadFrontStiffness:1;SlideDegrees=driftRate=driftHold=0;LastAirImpulse=LastLooseImpulse=Vector3.zero;Ticks=0;LastTick=default;ResetForceFeedback();
            hillHold.Reset();LastHillBrakeRequest=LastRoadSlope=0;LastParkingBrake=false;
            LastClutchPedal=null;ClutchEngagementCommand=0;StarterAllowed=false;
            ThermalState=initialThermalState;LastThermalTick=default;CoolingState=initialCoolingState;FrontPermanentCrush=0;
            ThermalProtection=SpatialPowertrainThermal.Protection.Unrestricted;
            WearState=initialWearState;LastWearTick=default;AppliedEngineFactor=AppliedClutchFactor=1;
            Array.Clear(commands,0,4);
        }
        // What slows a car down when nobody touches the pedals: tyres that roll, an engine that is dragged along,
        // and at the very end the brakes, which hold it where it stands. The detailed tyres and engine have their own.
        private const double RollingShare=.013;
        private void Coast(Input input,float speed)
        {
            double pedal=Math.Max(input.ThrottlePedal,Powertrain.PedalsOnly?0:input.ReversePedal);
            double roll=Rig.ExperimentalPressureMechanics?0:RollingShare*Rig.TotalMass*9.81*RefinedUnsprungSuspension.Radius*.25;
            double engine=ExperimentalPhysicalPowertrain?0:Powertrain.CoastTorque(pedal);
            double hold=pedal==0&&Powertrain.Gear!=0&&Math.Abs(speed)<.45?Car.BrakeTorque*.5:0;
            for(int i=0;i<4;i++)
            {
                var c=commands[i];
                commands[i]=new RefinedTireDrive.Command(c.DriveTorque,Math.Max(hold,c.BrakeTorque+roll+(i<2?0:engine)),c.Surface,c.SteerDegrees);
            }
        }
        private void DragWreck(Input input)
        {
            double worst=0;for(int i=0;i<4;i++)worst=Math.Max(worst,Rig.Rub(i));
            bool brakes=CrashStop.Step(Rig.Solver.Momentum()/Rig.SprungMass,worst,Math.Max(input.ThrottlePedal,input.ReversePedal)>.05f,Dt);double corner=Rig.TotalMass*9.81*RefinedUnsprungSuspension.Radius*.25;
            for(int i=0;i<4;i++)
            {
                double rub=Rig.Rub(i)*corner;if(rub<=0&&!brakes)continue;var c=commands[i];
                commands[i]=new RefinedTireDrive.Command(c.DriveTorque,Math.Max(brakes?SpatialCrashStop.Brakes*corner:0,c.BrakeTorque)+rub,c.Surface,c.SteerDegrees);
            }
        }
        public RefinedSpatialSuspension.Tick Step(Input input)=>StepCore(input,null);
        // Explicit research-only entry point. Caller must select it only during
        // drift preparation or released observation, never during parking.
        // No persistent or player override; the same runtime interlocks apply.
        public RefinedSpatialSuspension.Tick StepWithResearchSteeringRate(Input input,float nonNeutralRate)
        {
            if(!(nonNeutralRate>=RefinedDrivingHandling.DefaultSteeringRate&&nonNeutralRate<=RefinedDrivingHandling.MaximumResearchSteeringRate)||
                !DriftModeActive||input.Brake||input.Reverse||input.ParkingBrake||!input.Gas||
                Rig.DetachedWheelCount!=0||Rig.BrokenGuideCount!=0||
                !(ForwardSpeed>=5.5f&&ForwardSpeed<=12f))
                throw new ArgumentException("Research steering override outside drift observation envelope");
            return StepCore(input,nonNeutralRate);
        }
        private RefinedSpatialSuspension.Tick StepCore(Input input,float? researchRate)
        {
            if(Harm!=null&&Harm.Power<1)
            {
                // Engine damage only weakens the pedal that Propels the car, never the service brake.
                double power=Math.Max(0,Math.Min(1,Harm.Power));
                bool scaleThrottle=true,scaleReverse=true;
                if(Powertrain.PedalReverse)scaleThrottle=false;
                else if(Powertrain.PedalsOnly)scaleReverse=false;
                else if(ForwardSpeed>.35f)scaleReverse=false;
                else if(ForwardSpeed<-.35f)scaleThrottle=false;
                input=new Input(scaleThrottle?(float)(input.ThrottlePedal*power):input.ThrottlePedal,
                    scaleReverse?(float)(input.ReversePedal*power):input.ReversePedal,
                    input.BrakePedal,input.Steer,input.ManualGear,input.ClutchPedal,input.Starter,input.ParkingBrake);
            }
            if(!ValidPedal(input.ThrottlePedal)||!ValidPedal(input.ReversePedal)||!ValidPedal(input.BrakePedal)||
                !Finite(input.Steer)||Math.Abs(input.Steer)>1||
                (input.ManualGear.HasValue&&(!Powertrain.ManualTransmission||input.ManualGear.Value< -1||input.ManualGear.Value>Car.Gears))||
                (input.ClutchPedal.HasValue&&(!ExperimentalPhysicalPowertrain||!Powertrain.ManualTransmission||
                    !Finite(input.ClutchPedal.Value)||input.ClutchPedal.Value<0||input.ClutchPedal.Value>1))||
                (input.Starter&&!ExperimentalIgnition))
                throw new ArgumentException("Invalid spatial driving input");
            float speed=ForwardSpeed;
            if(!Finite(speed)||Math.Abs(speed)>300)
            {
                if(Rig.Solver.ContinueThroughSevereDamage)
                {
                    Rig.Solver.ClampRunawayVelocities(120f);
                    speed=ForwardSpeed;
                    if(!Finite(speed))speed=0f;
                    else speed=Math.Max(-299f,Math.Min(299f,speed));
                }
                else throw new InvalidOperationException("Spatial speed outside research range");
            }
            FollowOrigin();FollowObstacles();
            LastAirImpulse=RoadHandling?ApplyAirDrag():Vector3.zero;
            float previousSteering=Steering;
            if(researchRate.HasValue)Steering=RefinedDrivingHandling.SteeringStep(Steering,input.Steer,speed,Dt,researchRate.Value);
            else if(roadDrift&&RoadHandling)DriftSteer(input.Steer,speed,input.ThrottlePedal);else Steering=RefinedDrivingHandling.SteeringStep(Steering,input.Steer,speed,Dt,RoadHandling,Car.TireGrip,Car.SteeringLock);
            var left=RefinedSuspensionSupport.Corner.RearLeft;
            var right=RefinedSuspensionSupport.Corner.RearRight;
            Powertrain.Step(Dt,speed,Rig.IsWheelDetached(left)?0:Rig.Rpm(left),
                Rig.IsWheelDetached(right)?0:Rig.Rpm(right),input.ThrottlePedal,input.ReversePedal,input.BrakePedal,Steering,commands,input.ManualGear);
            if(RoadHandling)for(int i=0;i<4;i++)
            {
                var c=commands[i];bool front=i<2;
                commands[i]=new RefinedTireDrive.Command(c.DriveTorque,c.BrakeTorque*(front?RefinedDrivingHandling.RoadFrontBrake:RefinedDrivingHandling.RoadRearBrake),
                    c.Surface*(roadDrift?front?RoadDrift.FrontGrip+(RoadDrift.CaughtFront-RoadDrift.FrontGrip)*driftHold:RoadDrift.RearGrip+(RoadDrift.CaughtGrip-RoadDrift.RearGrip)*driftHold:front?RefinedDrivingHandling.RoadFrontGrip:RefinedDrivingHandling.RoadRearGrip),c.SteerDegrees);
            }
            if(Powertrain.RoadManners)Coast(input,speed);
            if(CrashStop!=null)DragWreck(input);
            SpatialEngineClutch.Control? engine=null;
            if(ExperimentalPhysicalPowertrain)
            {
                // Reuse legacy gear selection and service brake arbitration,
                // but never its synthetic rear drive or RPM as physics input.
                int gear=Powertrain.Gear;
                bool braking=Powertrain.BrakeTorque>0;
                double throttle=braking||!Powertrain.EngineOn?0:Powertrain.PedalsOnly?input.ThrottlePedal:Math.Max(input.ThrottlePedal,input.ReversePedal);
                bool aligned=gear!=0&&speed*Math.Sign(gear)>=-.35f;
                double fade=Powertrain.SpeedFade(speed);
                bool clutchAllowed=!braking&&!Powertrain.Shifting&&aligned;
                double engagement=clutchAllowed?
                    (input.ClutchPedal.HasValue?1.0-input.ClutchPedal.Value:(throttle>0||Math.Abs(speed)>1?1:0)):0;
                // Explicit manual interlock: the pedal must be nearly fully
                // pressed, not merely auto-disconnected by service braking.
                StarterAllowed=ExperimentalIgnition&&(Rig.StructuralPowertrain?.EngineAvailable??true)&&(gear==0||
                    (Powertrain.ManualTransmission&&input.ClutchPedal.GetValueOrDefault()>=.95f)||
                    (!Powertrain.ManualTransmission&&Math.Abs(speed)<=.35f&&braking));
                bool starter=input.Starter&&StarterAllowed&&!Rig.PhysicalEngineRunning;
                if(starter)engagement=0;
                LastClutchPedal=input.ClutchPedal;ClutchEngagementCommand=engagement;
                // Explicit one-tick lag: only committed temperatures from
                // the preceding tick set the next combustion and friction
                // capacity. Idle assist and starter remain independent.
                ThermalProtection=ExperimentalThermalProtection?SpatialPowertrainThermal.EvaluateProtection(ThermalState):
                    SpatialPowertrainThermal.Protection.Unrestricted;
                AppliedEngineFactor=ThermalProtection.EngineFactor*(ExperimentalPowertrainWear?WearState.EngineFactor:1);
                AppliedClutchFactor=ThermalProtection.ClutchFactor*(ExperimentalPowertrainWear?WearState.ClutchFactor:1);
                engine=new SpatialEngineClutch.Control(gear,throttle*fade*AppliedEngineFactor,
                    engagement*AppliedClutchFactor,Car.FrameWheelTorque*fade,
                    ExperimentalIgnition,starter,ExperimentalDrivetrainLosses,Car);
                for(int i=2;i<4;i++)commands[i]=new RefinedTireDrive.Command(0,commands[i].BrakeTorque,commands[i].Surface,commands[i].SteerDegrees);
            }
            // Overlay the existing service requests after transmission arbitration.
            // Hill release can overlap propulsion; parking uses rear wheels only.
            // P locks the driven axle, as the pawl in the gearbox does.
            bool parked=input.ParkingBrake||Powertrain.Lever==RefinedDrivingPowertrain.GearLever.Park;LastParkingBrake=parked;
            LastHillBrakeRequest=LastRoadSlope=0;
            if(ExperimentalHillHold&&Road!=null)
            {
                int support=0;bool usable=true;var normals=hillNormals;
                for(int i=0;i<4;i++)
                {
                    var corner=(RefinedSuspensionSupport.Corner)i;
                    var sample=Rig.EvaluateRoad(corner,Road);normals[i]=sample.GroundNormal;
                    if(!sample.Attached||Rig.IsWheelDetached(corner))usable=false;
                    if(sample.GroundForce>100&&sample.SurfaceGrip>0&&Rig.EffectiveBrakeFactor(corner)>.05)
                        support|=1<<i;
                }
                var quality=SpatialRscRoadFrame.TryNormal(support,normals[0],normals[1],normals[2],normals[3],out var normal);
                usable&=quality==SpatialRscRoadFrame.Quality.Ready&&Rig.BrokenGuideCount==0&&
                    (support&3)!=0&&(support&12)!=0;
                if(usable)LastRoadSlope=-Vector3.Dot(normal,Heading);
                double hillBrake=input.BrakePedal,drive;
                if(Powertrain.PedalReverse){hillBrake=Math.Max(hillBrake,input.ThrottlePedal);drive=input.ReversePedal;}
                else if(Powertrain.PedalsOnly){hillBrake=Math.Max(hillBrake,input.ReversePedal);drive=input.ThrottlePedal;}
                else drive=Math.Max(input.ThrottlePedal,input.ReversePedal);
                if(!Powertrain.EngineOn)drive=0;
                // A manual neutral/clutch-open or a shift cannot start release.
                if(Powertrain.Gear==0||Powertrain.Shifting||(input.ClutchPedal.HasValue&&input.ClutchPedal.Value>=.95f))drive=0;
                LastHillBrakeRequest=900*hillHold.Step(Dt,speed,LastRoadSlope,hillBrake,drive,usable,parked);
            }
            else hillHold.Reset();
            bool mechanicalParking=LastParkingBrake&&Rig.ExperimentalMechanicalParking;
            if(LastHillBrakeRequest>0||(LastParkingBrake&&!mechanicalParking))
            {
                for(int i=0;i<4;i++)
                {
                    var command=commands[i];
                    double request=Math.Max(command.BrakeTorque,LastHillBrakeRequest);
                    if(LastParkingBrake&&!mechanicalParking&&i>=2)request=Math.Max(request,SpatialHillHold.ParkingTorque);
                    commands[i]=new RefinedTireDrive.Command(command.DriveTorque,request,command.Surface,command.SteerDegrees);
                }
            }
            Rig.Solver.Middle=Rig.HubsBend?LocalCenter:(Vector3?)null;
            LastTick=Road==null?Rig.StepRearAxle(Dt,Substeps,ground,commands,Differential,engine,mechanicalParking):
                Rig.StepRearAxleOnRoad(Dt,Substeps,Road,commands,Differential,engine,mechanicalParking);
            if(Harm!=null)
            {
                double mean=0,most=0;int rails=0;
                for(int i=0;i<Rig.Model.CrushCount;i++)
                {if(Rig.Model.Node(Rig.Model.Crush(i).A).Position.z<=0)continue;double x=Rig.Solver.CrushPermanentCompression(i);mean+=x;most=Math.Max(most,x);rails++;}
                Harm.Step(mean/Math.Max(1,rails),most,Powertrain.EngineOn,Math.Max(input.ThrottlePedal,input.ReversePedal),Dt);
            }
            LastLooseImpulse=Vector3.zero;
            if(Rig.HubsBend&&Rig.DetachedWheelCount>0)
            {var held=Rig.Momentum();Rig.MoveLooseWheels(Road,ObstacleField,looseIds,Center,Dt);LastLooseImpulse=Rig.Momentum()-held;}
            LastForceFeedback=forceFeedback.Step(Dt,speed,(Steering-previousSteering)/Dt,LastTick.FrontAligningImpulse,
                Rig.IsWheelDetached(RefinedSuspensionSupport.Corner.FrontLeft)?0:LastTick.AttachedFrontLeftLoad,
                Rig.IsWheelDetached(RefinedSuspensionSupport.Corner.FrontRight)?0:LastTick.AttachedFrontRightLoad,
                LastTick.FrontLeftCurbImpulse,LastTick.FrontRightCurbImpulse);
            if(Rig.StructuralPowertrain?.EngineAvailable==false)StarterAllowed=false;
            if(engine.HasValue)Powertrain.SetPhysicalFeedback(Rig.PhysicalEngineOmega/SpatialEngineClutch.RpmToRadians,LastTick.RearInputAngularImpulse/(2*Dt));
            if(ExperimentalThermal)
            {
                // Deposit only the committed mechanical ledger (never the
                // rejected TCS trial). Brake/tire heat belongs elsewhere.
                var beforeHeat=ThermalState;
                if(ExperimentalCoolingDamage)
                    FrontPermanentCrush=Math.Max(FrontPermanentCrush,SpatialCoolingCircuit.MeasureFrontCrush(Rig.Model,Rig.Solver));
                LastThermalTick=SpatialPowertrainThermal.Step(ThermalState,LastTick.EngineCombustionWork,
                    LastTick.EngineDragLoss,LastTick.EngineClutchLoss,LastTick.EngineGearLoss,
                    LastTick.EngineFinalDriveLoss,Rig.ExperimentalLsdCondition?0:LastTick.DifferentialLoss,Math.Abs(speed),Dt,
                    ExperimentalCoolingCircuit?CoolingState:(SpatialCoolingCircuit.State?)null,
                    ExperimentalCoolingCircuit?Powertrain.EngineRpm:0,
                    ExperimentalCoolingDamage?SpatialCoolingCircuit.RadiatorDamage(FrontPermanentCrush):0);
                ThermalState=LastThermalTick.Stored;
                if(ExperimentalCoolingCircuit)CoolingState=LastThermalTick.Cooling.Stored;
                if(ExperimentalPowertrainWear)
                {
                    LastWearTick=SpatialPowertrainWear.Step(WearState,beforeHeat,ThermalState,LastTick.EngineClutchLoss,Dt);
                    WearState=LastWearTick.Stored;
                }
            }
            Ticks++;
            return LastTick;
        }
    }
}
