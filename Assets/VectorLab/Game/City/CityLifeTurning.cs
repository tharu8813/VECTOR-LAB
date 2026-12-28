using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // On the pavement and in yards, where cars turn in and out: whoever walks there sees them, stops before their way
    // instead of running into their side, and steps out of it when a driver waits for them.
    // All times and margins here are guesses.
    public sealed partial class CityLife
    {
        public sealed partial class Person
        {
            // The car they have made room for, and until when they leave it the way.
            internal TrafficVehicle LetOut;
            internal double LetUntil=-1;
        }
        private const double Turns=.3,Clearance=.7;
        private readonly System.Collections.Generic.List<Car> turning=new System.Collections.Generic.List<Car>();
        // Once in a step: the few cars that are between a lane and a place beside it.
        private void Turners()
        {
            turning.Clear();foreach(var car in Cars)if(!car.Parked&&!car.Loose&&car.Body.Driver?.Errand is TrafficErrand e&&(e.Now==TrafficErrand.Phase.In||e.Now==TrafficErrand.Phase.Out))turning.Add(car);
        }
        // Changes what they are about to do for the sake of such a car. At a crossing they look for themselves.
        private void LetsBy(Person p,ref TrafficVector wish)
        {
            if(p.On!=null||p.Doing==Doing.Dodge)return;
            foreach(var car in turning)
            {
                var body=car.Body;if(car==p.Ride||(body.Position-p.Position).SquareLength>196)continue;var driver=body.Driver;var away=default(TrafficVector);
                if(body.Speed>Turns||p.LetOut==body&&World.Time<p.LetUntil)
                {
                    if(!driver.Meets(p.Position,wish,.5,2.4))continue;
                    // Out here it does not come: they stand until it is past.
                    if(!driver.Meets(p.Position,default,.5,2.4)){wish=default;p.LeastAt=World.Time;p.GazeWish=Bearing(p,body.Position);continue;}
                    // In a bend its corners reach further out than its middle line tells.
                    if(!driver.InWay(p.Position,Clearance+1,out away))continue;
                }
                // It stands and waits for them, and they get no further either.
                else if(p.Slot<0||body.WaitFor!=walkers[p.Slot].Id||body.StoppedTime<1.5||p.Velocity.Length>.3&&p.LetOut!=body||!driver.InWay(p.Position,Clearance,out away))continue;
                p.LetOut=body;p.LetUntil=World.Time+4;p.LeastAt=World.Time;p.GazeWish=Bearing(p,body.Position);wish=away*1.3;
                // Not off the kerb for it.
                double edge=SpatialCity.Curb(p.Position.X,p.Position.Z,out double ox,out double oz);if(edge<0&&edge>-.6){var road=new TrafficVector(ox,oz);double onto=TrafficVector.Dot(wish,road);if(onto>0)wish-=road*onto;}
                return;
            }
        }
    }
}
