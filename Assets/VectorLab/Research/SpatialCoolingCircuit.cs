using System;

namespace VectorLab.Research
{
    // Lumped engine jacket/coolant/radiator model, not CFD. Heat is
    // measured above the common ambient; exchange is signed and passive.
    public static class SpatialCoolingCircuit
    {
        public const double CoolantCapacity=24000,RadiatorCapacity=8000;
        public const double ThermostatStartC=82,ThermostatFullC=95,FanOnC=98,FanOffC=92;
        public const double FrontCrushLeakStart=.03,FrontCrushLeakFull=.30,FullLeakPerSecond=.04;
        // Front-crush proxy, not a geometric radiator puncture simulation.
        public static double RadiatorDamage(double permanentFrontCrush)
        {
            if(!Nonnegative(permanentFrontCrush))throw new ArgumentException("Invalid front crush");
            return Clamp((permanentFrontCrush-FrontCrushLeakStart)/(FrontCrushLeakFull-FrontCrushLeakStart),0,1);
        }
        public static double MeasureFrontCrush(RefinedFrontChassis model,NodeBeamSolver solver)
        {
            if(model==null||solver==null||model.CrushCount!=solver.CrushCount)throw new ArgumentException("Invalid crush source");
            double peak=0;
            for(int i=0;i<model.CrushCount;i++)
            {
                var link=model.Crush(i);
                if(model.Node(link.A).Position.z>0&&model.Node(link.B).Position.z>0)
                    peak=Math.Max(peak,solver.CrushPermanentCompression(i));
            }
            return peak;
        }
        private static bool Nonnegative(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x)&&x>=0;
        private static double Clamp(double x,double lo,double hi)=>Math.Max(lo,Math.Min(hi,x));
        public readonly struct State
        {
            public readonly double Coolant,Radiator;
            public readonly bool Fan;
            // Lost fraction defaults to zero: default(State) is a full cold loop.
            public readonly double LostFraction,Damage;
            public double Fill=>1-LostFraction;
            public State(double coolant,double radiator,bool fan=false,double lostFraction=0,double damage=0)
            {
                if(!Nonnegative(coolant)||!Nonnegative(radiator)||!Nonnegative(coolant+radiator))
                    throw new ArgumentException("Invalid cooling state");
                if(!Nonnegative(lostFraction)||lostFraction>1||!Nonnegative(damage)||damage>1||
                    (lostFraction==1&&coolant!=0))throw new ArgumentException("Invalid coolant inventory");
                Coolant=coolant;Radiator=radiator;Fan=fan;LostFraction=lostFraction;Damage=damage;
            }
            public double Total=>Coolant+Radiator;
            // A dry jacket has no liquid temperature; ambient is a numeric
            // placeholder, and Fill must be checked by display callers.
            public double CoolantC=>SpatialPowertrainThermal.AmbientC+(Fill>0?(Coolant/Fill)/CoolantCapacity:0);
            public double RadiatorC=>SpatialPowertrainThermal.AmbientC+Radiator/RadiatorCapacity;
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly double EngineHeat,EngineToCoolant,CoolantToRadiator,RadiatorToAir;
            public readonly double PumpFraction,ThermostatOpening,Residual;
            public readonly double LeakedFraction,LeakedHeat;
            public Result(State stored,double engine,double jacket,double radiator,double air,double pump,double thermostat,double residual,
                double leakedFraction=0,double leakedHeat=0)
            {Stored=stored;EngineHeat=engine;EngineToCoolant=jacket;CoolantToRadiator=radiator;RadiatorToAir=air;
                PumpFraction=pump;ThermostatOpening=thermostat;Residual=residual;LeakedFraction=leakedFraction;LeakedHeat=leakedHeat;}
        }
        // Exact two-mass exchange at held conductance. Never crosses the
        // equilibrium temperature. Clamp only to available stored energy.
        private static double Exchange(double a,double b,double ca,double cb,double conductance,double dt)
        {
            double inverse=1/ca+1/cb;
            double q=(a/ca-b/cb)/inverse*(1-Math.Exp(-conductance*inverse*dt));
            return Clamp(q,-b,a);
        }
        public static Result Step(double engineHeat,State previous,double rpm,double speed,double dt,double radiatorDamage=0)
        {
            if(!Nonnegative(engineHeat)||!Nonnegative(engineHeat+previous.Total)||!Nonnegative(rpm)||rpm>100000||
                !Nonnegative(speed)||speed>300||!Nonnegative(dt)||dt<=0||dt>1||
                !Nonnegative(radiatorDamage)||radiatorDamage>1)
                throw new ArgumentException("Invalid cooling circuit operating point");
            // Residual conduction/thermosiphon at zero crank speed; no
            // hydraulic pressure, pump shaft work or electrical fan load.
            double damage=Math.Max(previous.Damage,radiatorDamage);
            double lost=Math.Min(1,previous.LostFraction+FullLeakPerSecond*damage*dt);
            double leaked=lost-previous.LostFraction,fill=1-lost;
            // Drain sensible liquid heat proportionally before exchange:
            // removal alone cannot change the remaining liquid temperature.
            double retained=previous.Fill>0?previous.Coolant*(fill/previous.Fill):0;
            double leakedHeat=previous.Coolant-retained;
            double capacity=CoolantCapacity*fill;
            double pump=Clamp(rpm/3000,0,1)*fill;
            double jacket=fill>0?Exchange(engineHeat,retained,SpatialPowertrainThermal.EngineCapacity,
                capacity,80*fill+2200*pump,dt):0;
            double engine=engineHeat-jacket,coolant=retained+jacket;
            double coolantC=SpatialPowertrainThermal.AmbientC+(fill>0?coolant/capacity:0);
            double opening=fill>0?Clamp((coolantC-ThermostatStartC)/(ThermostatFullC-ThermostatStartC),0,1):0;
            bool fan=fill>0&&(previous.Fan?coolantC>FanOffC:coolantC>=FanOnC);
            double transfer=fill>0?Exchange(coolant,previous.Radiator,capacity,RadiatorCapacity,
                opening*(40*fill+1600*pump)*(1-.5*damage),dt):0;
            coolant-=transfer;
            double hotRadiator=previous.Radiator+transfer;
            double conductance=30+30*Math.Min(30,speed)+(fan?450:0);
            double radiator=hotRadiator*Math.Exp(-conductance*dt/RadiatorCapacity);
            double air=hotRadiator-radiator;
            var stored=new State(coolant,radiator,fan,lost,damage);
            double residual=engine+stored.Total-engineHeat-previous.Total+air+leakedHeat;
            if(!Nonnegative(engine)||!Nonnegative(air)||double.IsNaN(residual)||double.IsInfinity(residual)||
                Math.Abs(residual)>1e-9*Math.Max(1,engineHeat+previous.Total))
                throw new InvalidOperationException("Cooling circuit energy audit failed");
            return new Result(stored,engine,jacket,transfer,air,pump,opening,residual,leaked,leakedHeat);
        }
    }
}
