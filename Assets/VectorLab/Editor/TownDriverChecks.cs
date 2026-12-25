#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Drivers park, get out, do something, and come back to their own car.
    public static class TownDriverChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Town drivers: "+what);}
        public static void Trips()
        {
            var life=new CityLife();life.Player.Position=new TrafficVector(6000,-6000);int most=0,down=0,longest=0;double far=0,minutes=14;
            var out_=new int[life.Cars.Count];var from=new TrafficVector[life.Cars.Count];
            for(int i=0;i<minutes*60/CityLife.Dt;i++)
            {
                life.Step();int now=0;
                for(int k=0;k<life.Cars.Count;k++)
                {
                    var car=life.Cars[k];if(car.Out==null){out_[k]=0;continue;}
                    now++;if(out_[k]++==0)from[k]=car.Body.Position;
                    if(!car.Loose)Require((car.Body.Position-from[k]).Length<.7,"No car drives off without its driver");
                    Require(car.Out.Ride==car,"Each to their own car");longest=Math.Max(longest,out_[k]);
                    if(car.Out.Doing==CityLife.Doing.Down)down++;
                    if(car.Out.Boarding<0){Require(car.Empty,"The seat is empty");far=Math.Max(far,(car.Out.Position-car.Body.Position).Length);}
                }
                most=Math.Max(most,now);
            }
            string what=$"{minutes} minutes: {life.Trips} trips, {life.Returns} back at the wheel, at most {most} at once, up to {far:F0} m away, longest {longest*CityLife.Dt:F0} s, {life.Parkings} parked, {life.Fillings} filled up, {life.Yards} into a car park, {down} knocked over, {life.World.Collisions} collisions";
            Console.WriteLine("DRIVERS "+what);
            Require(life.Trips>=12&&life.Returns>=life.Trips-most-1&&far>15,"They go somewhere and come back");Require(down==0,"Nobody is run over");Require(life.Yards>0,"Somebody uses the car parks");Require(longest*CityLife.Dt<330,"Nobody is lost");
            Console.WriteLine("VECTOR LAB TOWN DRIVERS PASS | "+what);
        }
    }
}
#endif
