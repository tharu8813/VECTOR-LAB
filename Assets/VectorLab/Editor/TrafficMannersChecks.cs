using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Drivers with habits of people: horns, driving around somebody who blocks the lane, stops at the kerb and at pumps.
    public static class TrafficMannersChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Manners: "+m);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        // The player leaves the car in a street with one lane each way.
        public static void Blocked()
        {
            string all="";int passed=0,horns=0,places=0,most=0;
            var streets=new List<SpatialCity.Link>();foreach(var l in SpatialCity.Links)if(l.Kind==SpatialCity.Road.Street&&l.End-l.Begin>75&&l.A.Arms>2&&l.B.Arms>2)streets.Add(l);
            for(int k=0;k<streets.Count&&places<6;k+=Math.Max(1,streets.Count/6))
            {
                var l=streets[k];places++;var life=new CityLife(100,40,7+k,false);double middle=(l.Begin+l.End)*.5-8;
                var at=l.AlongZ?new TrafficVector(l.At+1.75,middle):new TrafficVector(middle,l.At-1.75);life.Player.Position=at;life.Player.Heading=l.AlongZ?Math.PI*.5:0;life.Player.Speed=0;
                // Nobody inside the car from the start.
                foreach(var car in life.Cars)if((car.Body.Position-at).Length<12){life.Stand(life.Cars.IndexOf(car),4000+k*20,4000,0);}
                // Three who come along that street.
                var way=l.AlongZ?new TrafficVector(0,1):new TrafficVector(1,0);foreach(var lane in life.World.Network.Lanes)if(!lane.IsConnector&&lane.Near(at,1)&&TrafficVector.Dot(lane.StartDirection,way)>.9)
                {double s=lane.Project(at,out _);for(int n=0;n<3;n++)if(s-22-n*9>3)life.SendCar(lane.Id,s-22-n*9,5,DriverPersonality.Random(new TrafficRandom(k*10+n)));break;}
                int before=life.World.Collisions;double wait=0;var seen=new HashSet<int>();
                for(int i=0;i<150/CityLife.Dt;i++)
                {
                    life.Step();foreach(var car in life.Cars)
                    {
                        if(car.Loose||car.Body.Driver==null)continue;
                        if(car.Body.Driver.Passing||car.Body.Driver.Passes>0&&seen.Add(car.Body.Id))seen.Add(car.Body.Id);
                        if((car.Body.Position-at).Length<30&&!car.Body.Aside)wait=Math.Max(wait,car.Body.StoppedTime);
                    }
                }
                int loud=0;foreach(var car in life.Cars)loud+=car.Body.Horns;horns+=loud;passed+=seen.Count;most=Math.Max(most,(int)wait);
                all+=F($" [{at.X:F0} {at.Z:F0}: {seen.Count} drove around, {loud} horns, waited up to {wait:F0} s, touches {life.World.Collisions-before} {life.World.FirstCollision}]");Require(life.World.Collisions==before,"Nobody touches"+all);
            }
            Require(passed>=places*2&&horns>=places*2,"They sound the horn and drive around it"+all);
            Debug.Log("VECTOR LAB TRAFFIC BLOCKED PASS |"+all);
        }
        // Eight minutes of errands: nobody drives into parked cars, pumps, poles or houses.
        public static void Errands()
        {
            var life=new CityLife();life.Player.Position=new TrafficVector(4000,4000);var field=SpatialCityScenery.CreateField();var hits=new int[8];int stood=0,filled=0,finished=0;var on=new Dictionary<int,TrafficErrand>();
            var parked=life.Cars.FindAll(c=>c.Parked);double long_=0;string where="";double lowest=9;var touched=new HashSet<string>();int horns=0;
            // Eight minutes, and longer when few have come to a pump or back to their cars by then: that is left to chance.
            for(int i=0;i<480/CityLife.Dt||i<1000/CityLife.Dt&&(filled<=(SpatialCity.Seoul?1:3)||finished<=(SpatialCity.Seoul?4:15));i++)
            {
                life.Step();foreach(var car in life.Cars)
                {
                    if(car.Loose||car.Body.Driver==null)continue;var b=car.Body;var e=b.Driver.Errand;on.TryGetValue(b.Id,out var old);
                    if(e!=old){if(old!=null&&old.Now==TrafficErrand.Phase.Out)finished++;on[b.Id]=e;}
                    if(e==null||e.Now==TrafficErrand.Phase.Ahead)continue;if(b.Speed==0&&e.Now==TrafficErrand.Phase.Stay)if(!touched.Contains("s"+e.GetHashCode())){touched.Add("s"+e.GetHashCode());if((string)e.Purpose=="Fuel")filled++;else stood++;}
                    if(e.Now!=TrafficErrand.Phase.Stay)long_=Math.Max(long_,b.StoppedTime);
                    if((i&1)!=0)continue;
                    foreach(var p in parked)if((p.Body.Position-b.Position).SquareLength<40&&TrafficVehicle.Overlap(p.Body,b)&&touched.Add("p"+b.Id+" "+p.Body.Position.X))where+=F($" parked car at {b.Position.X:F1} {b.Position.Z:F1} {e.Now}");
                    foreach(int u in new[]{-1,0,1})foreach(int v in new[]{-1,1})
                    {
                        var q=b.Position+b.Forward*(u*b.Length*.5)+b.Forward.Left*(v*b.Width*.5);int n=field.Select((float)q.X,(float)q.Z,.01f,hits);
                        for(int k=0;k<n;k++)if(field.Box(hits[k]).Max.y>.3f&&touched.Add("b"+hits[k]))where+=F($" box at {q.X:F1} {q.Z:F1} {e.Now}");
                        if((string)e.Purpose=="Kerb"){double d=SpatialCity.Curb(q.X,q.Z,out _,out _);lowest=Math.Min(lowest,d);}
                    }
                }
            }
            foreach(var car in life.Cars)horns+=car.Body.Horns;
            string all=F($"{life.Parkings} set out for the kerb, {stood} stood there, {life.Fillings} for a pump, {filled} filled up, {finished} drove on, {life.World.Collisions} touches ({life.World.FirstCollision}), {life.World.DeadlocksUnresolved} jams, waited up to {long_:F0} s, nearest to the kerb {lowest:F2} m, {horns} horns, mean {life.World.MeanSpeed*3.6:F0} km/h{where}");
            Require(life.World.Collisions==0&&where==""&&life.World.DeadlocksUnresolved==0&&lowest>-.12,"Nothing is touched: "+all);// Seoul has few streets with room at the kerb.
            int least=SpatialCity.Seoul?4:15;Require(stood>least&&filled>(SpatialCity.Seoul?1:3)&&finished>least,"Errands are run: "+all);
            Debug.Log("VECTOR LAB TRAFFIC ERRANDS PASS | "+all);
        }
    }
}
