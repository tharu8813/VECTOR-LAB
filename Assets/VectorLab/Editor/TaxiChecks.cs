using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // Citizens call a taxi at the kerb, ride in it, and get out alone where they wanted to go; the driver stays and drives on.
    public static class TaxiChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Taxi: "+what);}
        private sealed class Trip{public CityLife.Person Who;public CityLife.Car Car;public TrafficVector From;public double At,Ended=-1,Far;public bool Rode,Kerb,Went;}
        public static void Run()=>Run(3);
        public static void Other()=>Run(8);
        private static void Run(int seed)
        {
            SpatialCity.Use(SpatialCity.Plan.Seoul);
            try
            {
                if(int.TryParse(Environment.GetEnvironmentVariable("VECTOR_LAB_SEED"),out int other))seed=other;var life=new CityLife(seed:seed){Hour=14};// Beside the crossing, not on it: a car left in a lane there holds up everybody behind it to the end.
                life.Player.Position=new TrafficVector(45,-20);Require(SpatialCity.BlockAt(45,-20)!=null&&SpatialCity.Curb(45,-20,out _,out _)<-1,"The player stands off the road");var trips=new Dictionary<CityLife.Car,Trip>();var done=new List<Trip>();int hails=0,waved=0,gave=0;double longest=0;
                for(int tick=0;tick<650/CityLife.Dt;tick++)
                {
                    life.Step();double now=life.World.Time;foreach(var t in done)t.Went|=(t.Car.Body.Position-t.From).Length>15||t.Car.Rank>=0||t.Car.Fare!=null;foreach(var car in life.Cars)
                    {
                        if(car.Kind==CityLife.Kind.Taxi)Require(car.Manned||car.Crumpled||car.Out!=null,"A taxi without a driver");trips.TryGetValue(car,out var t);var f=car.Fare;if(car.Kind!=CityLife.Kind.Taxi)continue;
                        if(f!=null&&(t==null||t.Who!=f.Who)){trips[car]=t=new Trip{Who=f.Who,Car=car,From=car.Body.Position,At=now,Kerb=car.Rank<0};hails++;}
                        if(f!=null)
                        {
                            if(life.Waves(f.Who))waved++;
                            if(f.Now==CityLife.Ride_.Part.Rides){if(!t.Rode){t.Rode=true;t.From=car.Body.Position;}t.Far=Math.Max(t.Far,(car.Body.Position-t.From).Length);Require(f.Who.Doing==CityLife.Doing.Aboard,"Somebody rides and walks at once");}
                            if(f.Now==CityLife.Ride_.Part.Alights||f.Now==CityLife.Ride_.Part.Boards)Require(car.Body.Speed<.3,F($"Through the door at {car.Body.Speed*3.6:F0} km/h"));longest=Math.Max(longest,now-t.At);
                        }
                        else if(t!=null)
                        {
                            trips.Remove(car);if(!t.Rode){// Another taxi took the call.
                            if(t.Who.Cab!=null&&t.Who.Cab.Fare?.Who==t.Who)hails--;else gave++;continue;}t.Ended=now;done.Add(t);
                            Require(t.Who.Tours||t.Who.Doing!=CityLife.Doing.Aboard&&t.Who.Cab==null&&(t.Who.Position-car.Body.Position).Length<4,F($"Only the passenger gets out, beside the taxi: {t.Who.Doing} {t.Who.Act} cab {t.Who.Cab?.Body.Id} of {car.Body.Id}, {(t.Who.Position-car.Body.Position).Length:F1} m, loose {car.Loose}, rank {car.Rank}, rode {t.Rode}, after {now-t.At:F0} s, leaving {t.Who.Leaving}, within {t.Who.Within}"));Require(car.Body.Driver!=null&&car.Manned,"The driver stays");t.From=car.Body.Position;
                        }
                    }
                }
                int on=0,late=0;foreach(var t in done){if(life.World.Time-t.Ended<60||t.Car.Loose)continue;late++;if(t.Went)on++;// Unseen, some join those who drive off next; they are at the door of no car.
                    bool next=t.Who.Even&&t.Who.Boarding<0;Require(next||t.Who.Doing!=CityLife.Doing.Aboard||t.Who.Cab!=null||t.Who.Ride!=null||t.Who.Tours||t.Who.Trip!=null,"Lost after the ride");}
                int kerb=0;double far=0;foreach(var t in done){if(t.Kerb)kerb++;far+=t.Far/Math.Max(1,done.Count);}
                string all=F($"{hails} called, {done.Count} rides of {far:F0} m on average, {kerb} from the kerb, {gave} given up, {on} of {late} drove on, up to {longest:F0} s, {waved} ticks with an arm up");Debug.Log("VECTOR LAB TAXI | "+all);
                Require(done.Count>=2&&kerb>=1&&waved>0&&gave<=hails*.4&&on>=late*.8&&far>120,all);
            }
            finally{SpatialCity.Use(SpatialCity.Plan.Town);}
        }
    }
}
