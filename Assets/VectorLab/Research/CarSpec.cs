using System;

namespace VectorLab.Research
{
    // What makes one car drive differently from another on the shared frame.
    // Mass is felt through the forces that do not grow with it: engine and air
    // drag are divided by the mass ratio. Making every node heavier and every
    // beam stiffer by one factor would give exactly the same motion and dents,
    // so the frame keeps its 1500 kg and its tested stability.
    public sealed class CarSpec
    {
        public const double FrameMass=1500;
        public string Name { get; private set; }
        public double Mass { get; private set; }=FrameMass;
        public double MassRatio=>Mass/FrameMass;
        // Frontal area times drag coefficient, m2.
        public double DragArea { get; private set; }=.66;
        public double FinalDrive { get; private set; }=3.7;
        // At one driven wheel, for the real car.
        public double MaxWheelTorque { get; private set; }=750;
        public double ClutchCapacity { get; private set; }=240;
        // For the frame's own mass, at one wheel.
        public float SpringRate { get; private set; }=35000;
        public float Damping { get; private set; }=3500;
        // Of the tyres against the plain ones, and the service brake at one wheel for the frame's mass.
        public double TireGrip { get; private set; }=1;
        public double BrakeTorque { get; private set; }=900;
        // Most the front wheels turn on the road, degrees.
        public float SteeringLock { get; private set; }=RefinedDrivingHandling.MaximumSteering;
        // What it takes to drag the engine and gearbox along with the pedal released: Nm, and Nm per rpm.
        public double EngineDrag { get; private set; }=22;
        public double EngineDragPerRpm { get; private set; }=.008;
        // Without drive while the gear changes.
        public double ShiftSeconds { get; private set; }=.22;
        // Chooses gears by the speed of the car, not of a spinning wheel.
        private bool knowsRoadSpeed;
        public int Cylinders { get; private set; }=4;
        private double[] ratios={3.6,2.19,1.41,1.0,.83,.72};
        private double reverse=3.3;
        private Func<double,double> torque=rpm=>180*Clamp(1-.45*Math.Abs(rpm-3500)/3500,.45,1);
        // Automatic gearbox: rpm to change up and down with the pedal released and floored.
        private double upLight=4800,upEased=4800,upFull=4800,downLight=1600,downFull=1600,downBelow=4200;

        public static readonly CarSpec Sedan=new CarSpec{Name="Sedan"};
        // A two-tonne saloon with a three-litre turbocharged six driving the rear wheels.
        public static readonly CarSpec Gourami=new CarSpec
        {
            Name="Gourami",Mass=2050,DragArea=.68,FinalDrive=3.23,MaxWheelTorque=2350,ClutchCapacity=640,SpringRate=32000,Damping=3100,Cylinders=6,
            TireGrip=1.08,BrakeTorque=1250,ShiftSeconds=.12,knowsRoadSpeed=true,SteeringLock=35,
            ratios=new[]{4.17,2.34,1.52,1.14,.87,.69},reverse=3.4,torque=TurboSix,
            EngineDrag=57,EngineDragPerRpm=.001,upLight=2400,upEased=3600,upFull=5900,downLight=1200,downFull=2600,downBelow=5300
        };
        // Any road car by what a brochure says: kg, m2, cylinders, Nm held from one engine speed to another. Brake: how hard the pedal can brake, in g.
        // Up: engine speed for changing up floored; pull: how much of the first gear the wheels are given.
        public static CarSpec Of(string name,double mass,double dragArea,int cylinders,double newtonMetres,double from,double to,double finalDrive,double[] gears,double brake,double grip=1,double shift=.2,float spring=33000,float damping=3200,float turn=35,double up=5900,double pull=.9)=>new CarSpec
        {
            Name=name,Mass=mass,DragArea=dragArea,FinalDrive=finalDrive,MaxWheelTorque=newtonMetres*gears[0]*finalDrive*.5*pull,ClutchCapacity=newtonMetres*1.3,SpringRate=spring,Damping=damping,Cylinders=cylinders,
            TireGrip=grip,BrakeTorque=brake*FrameMass*9.81*RefinedUnsprungSuspension.Radius*.25,ShiftSeconds=shift,knowsRoadSpeed=true,SteeringLock=turn,
            ratios=gears,reverse=gears[0]*.85,torque=rpm=>newtonMetres*(rpm<from?.55+.45*Clamp((rpm-850)/(from-850),0,1):rpm<to?1:to/rpm),
            EngineDrag=16+newtonMetres*.075,EngineDragPerRpm=.001,upLight=up*.41,upEased=up*.61,upFull=up,downLight=up*.20,downFull=up*.44,downBelow=up*.9
        };
        // What the pedals can do, m/s2 and W/kg: the same numbers for whoever has to know them without driving it.
        public double BrakeForce=>BrakeTorque*4/(RefinedUnsprungSuspension.Radius*FrameMass);
        public double PullForce=>MaxWheelTorque*2/(RefinedUnsprungSuspension.Radius*Mass);
        public double PowerPerMass=>PeakPower/Mass;
        public static CarSpec For(string name)=>CarCatalog.Find(name)?.Spec??Sedan;
        // 520 Nm from 1700 to 4500 rpm, then 245 kW held to the red line.
        private static double TurboSix(double rpm)=>rpm<1700?300+220*Clamp((rpm-850)/850,0,1):rpm<4500?520:520*4500/rpm;

        private static double Clamp(double x,double low,double high)=>Math.Max(low,Math.Min(high,x));
        public int Gears=>ratios.Length;
        public double Ratio(int gear)=>gear<0?reverse:ratios[gear-1];
        // Of the real engine, floored.
        public double EngineTorque(double rpm)=>torque(rpm);
        public double PeakTorque { get{double most=0;for(int r=850;r<=6500;r+=50)most=Math.Max(most,torque(r));return most;} }
        public double PeakPower { get{double most=0;for(int r=850;r<=6500;r+=50)most=Math.Max(most,torque(r)*r*Math.PI/30);return most;} }
        // Of the engine and at the wheel as the frame's own mass must feel it.
        internal double FrameTorque(double rpm)=>torque(rpm)/MassRatio;
        internal double FrameWheelTorque=>MaxWheelTorque/MassRatio;
        internal double FrameClutchCapacity=>ClutchCapacity/MassRatio;
        internal double FrameDragArea=>DragArea/MassRatio;
        internal double GearboxRpm(double wheelRpm,double speed)=>knowsRoadSpeed?
            Math.Min(wheelRpm,Math.Abs(speed)/RefinedUnsprungSuspension.Radius*30/Math.PI*1.1):wheelRpm;
        internal bool ChangeUp(double rpm,double pedal)=>rpm>upLight+(upFull-upLight)*pedal;
        // Foot off: the gearbox does not hold the gear it was floored in for ever, but keeps one the engine can brake in.
        internal bool EasesUp(double rpm,double released)=>knowsRoadSpeed&&released>=1&&rpm>upEased;
        internal bool ChangeDown(double rpm,double lowerGearRpm,double pedal)=>
            rpm<downLight+(downFull-downLight)*pedal&&lowerGearRpm<Math.Min(downBelow,.82*(upLight+(upFull-upLight)*pedal));
    }
}
