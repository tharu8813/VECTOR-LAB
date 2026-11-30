using System;

namespace VectorLab.Research
{
    // Lumped engine jacket/coolant/radiator model, not CFD. Heat is
    // measured above the common ambient; exchange is signed and passive.
    public static class SpatialCoolingCircuit
    {
        public const double CoolantCapacity=24000,RadiatorCapacity=8000;
        public const double ThermostatStartC=82,ThermostatFullC=95,FanOnC=98,FanOffC=92;
        private static bool Nonnegative(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x)&&x>=0;
        private static double Clamp(double x,double lo,double hi)=>Math.Max(lo,Math.Min(hi,x));
        public readonly struct State
        {
            public readonly double Coolant,Radiator;
            public readonly bool Fan;
            public State(double coolant,double radiator,bool fan=false)
            {
                if(!Nonnegative(coolant)||!Nonnegative(radiator)||!Nonnegative(coolant+radiator))
                    throw new ArgumentException("Invalid cooling state");
                Coolant=coolant;Radiator=radiator;Fan=fan;
            }
            public double Total=>Coolant+Radiator;
            public double CoolantC=>SpatialPowertrainThermal.AmbientC+Coolant/CoolantCapacity;
            public double RadiatorC=>SpatialPowertrainThermal.AmbientC+Radiator/RadiatorCapacity;
        }
        public readonly struct Result
        {
            public readonly State Stored;
            public readonly double EngineHeat,EngineToCoolant,CoolantToRadiator,RadiatorToAir;
            public readonly double PumpFraction,ThermostatOpening,Residual;
            public Result(State stored,double engine,double jacket,double radiator,double air,double pump,double thermostat,double residual)
            {Stored=stored;EngineHeat=engine;EngineToCoolant=jacket;CoolantToRadiator=radiator;RadiatorToAir=air;
                PumpFraction=pump;ThermostatOpening=thermostat;Residual=residual;}
        }
        // Exact two-mass exchange at held conductance. Never crosses the
        // equilibrium temperature. Clamp only to available stored energy.
        private static double Exchange(double a,double b,double ca,double cb,double conductance,double dt)
        {
            double inverse=1/ca+1/cb;
            double q=(a/ca-b/cb)/inverse*(1-Math.Exp(-conductance*inverse*dt));
            return Clamp(q,-b,a);
        }
        public static Result Step(double engineHeat,State previous,double rpm,double speed,double dt)
        {
            if(!Nonnegative(engineHeat)||!Nonnegative(engineHeat+previous.Total)||!Nonnegative(rpm)||rpm>100000||
                !Nonnegative(speed)||speed>300||!Nonnegative(dt)||dt<=0||dt>1)
                throw new ArgumentException("Invalid cooling circuit operating point");
            // Residual conduction/thermosiphon at zero crank speed; no
            // hydraulic pressure, pump shaft work or electrical fan load.
            double pump=Clamp(rpm/3000,0,1);
            double jacket=Exchange(engineHeat,previous.Coolant,SpatialPowertrainThermal.EngineCapacity,
                CoolantCapacity,80+2200*pump,dt);
            double engine=engineHeat-jacket,coolant=previous.Coolant+jacket;
            double coolantC=SpatialPowertrainThermal.AmbientC+coolant/CoolantCapacity;
            double opening=Clamp((coolantC-ThermostatStartC)/(ThermostatFullC-ThermostatStartC),0,1);
            bool fan=previous.Fan?coolantC>FanOffC:coolantC>=FanOnC;
            double transfer=Exchange(coolant,previous.Radiator,CoolantCapacity,RadiatorCapacity,
                opening*(40+1600*pump),dt);
            coolant-=transfer;
            double hotRadiator=previous.Radiator+transfer;
            double conductance=30+30*Math.Min(30,speed)+(fan?450:0);
            double radiator=hotRadiator*Math.Exp(-conductance*dt/RadiatorCapacity);
            double air=hotRadiator-radiator;
            var stored=new State(coolant,radiator,fan);
            double residual=engine+stored.Total-engineHeat-previous.Total+air;
            if(!Nonnegative(engine)||!Nonnegative(air)||double.IsNaN(residual)||double.IsInfinity(residual)||
                Math.Abs(residual)>1e-9*Math.Max(1,engineHeat+previous.Total))
                throw new InvalidOperationException("Cooling circuit energy audit failed");
            return new Result(stored,engine,jacket,transfer,air,pump,opening,residual);
        }
    }
}
