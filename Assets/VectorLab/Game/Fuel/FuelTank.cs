using System;

namespace VectorLab.Research
{
    // Petrol in the car. An engine burns a little to turn itself and more for the work it does.
    public sealed class FuelTank
    {
        // Litres; the lamp comes on at Low.
        public const double Capacity=70,Low=9,Start=21;
        // Litres an hour when idling, litres for a kilowatt hour, and what each 1000 rpm of friction costs an hour.
        public const double Idling=.75,PerKilowattHour=.33,Friction=.55;
        public double Litres { get; private set; }=Start;
        public double Used { get; private set; }
        public bool Empty=>Litres<=0;
        public double Share=>Litres/Capacity;
        // Kilowatts at the crankshaft.
        public static double Hourly(double kilowatts,double rpm)=>Idling*Math.Min(1,rpm/600)+Friction*Math.Max(0,rpm-850)/1000+PerKilowattHour*Math.Max(0,kilowatts);
        public void Burn(double kilowatts,double rpm,double dt)
        {double l=Math.Min(Litres,Hourly(kilowatts,rpm)*dt/3600);Litres-=l;Used+=l;}
        // Gives back what went in.
        public double Fill(double litres){double l=Math.Max(0,Math.Min(litres,Capacity-Litres));Litres+=l;return l;}
        public void Set(double litres){Litres=Math.Max(0,Math.Min(Capacity,litres));Used=0;}
    }
}
