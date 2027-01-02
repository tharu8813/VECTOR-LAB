using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The roads outside of the city as lanes.
    public sealed partial class CityLife
    {
        public sealed partial class Car{internal bool Outer;}
        private readonly List<Car> outerCars=new List<Car>();
        private readonly List<int> westOuterLanes=new List<int>(),eastOuterLanes=new List<int>();
        private TrafficRandom outerDice;
        // Cars that stand before the airport, at the circuit and at the proving ground, plus AI traffic on outer highways and country roads.
        private void LayOuterCars(int seed)
        {
            if(!OuterLand.Here)return;var dice=outerDice=new TrafficRandom(seed+1700);foreach(var bay in SpatialCityScenery.OuterBays())
            {
                if(dice.Next()>.5)continue;double t=dice.Next();var kind=t<.42?Kind.Saloon:t<.86?Kind.Sedan:Kind.Van;var way=new TrafficVector(bay.Way.x,bay.Way.z);var at=new TrafficVector(bay.Center.x,bay.Center.z)+way*dice.Range(-.25,.25);
                var car=new Car{Kind=kind,Colour=dice.Index(8),Home=at,HomeHeading=way.Angle+dice.Range(-.02,.02),Owned=true};car.Model=TownFleet.Pick(kind,Cars.Count,car.Colour);Park(car);Cars.Add(car);
            }
            // Active AI traffic cruising along Inman Bridge, airport roads, and eastern country highways (staying outside the city).
            foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Length<180||l.SpeedLimit<13)continue;
                var mid=l.PointAt(l.Length*.5);
                if(!OuterLand.Beyond(mid.X,mid.Z))continue;
                if(mid.X<0)westOuterLanes.Add(l.Id);else eastOuterLanes.Add(l.Id);
            }
            void SpawnOn(List<int> pool,int count)
            {
                if(pool.Count<2)return;
                int added=0;
                for(int attempt=0;attempt<180&&added<count;attempt++)
                {
                    int id=pool[dice.Index(pool.Count)];var lane=World.Network.Lanes[id];
                    double s=dice.Range(35,lane.Length-35);
                    var p=lane.PointAt(s);
                    bool free=true;
                    foreach(var v in World.Vehicles)if(!v.Walker&&(v.Position-p).Length<55){free=false;break;}
                    if(!free)continue;
                    double t=dice.Next();var kind=t<.42?Kind.Saloon:t<.82?Kind.Sedan:Kind.Van;
                    var body=World.AddCar(lane.Id,s,lane.SpeedLimit*.65,DriverPersonality.Random(dice));
                    body.Driver.Drawn=false;
                    body.Driver.Head(pool[dice.Index(pool.Count)]);
                    var car=new Car{Body=body,Kind=kind,Colour=dice.Index(8),Who=Cars.Count*37+13,Outer=true};
                    car.Model=TownFleet.Pick(kind,Cars.Count,car.Colour);
                    var spec=TownFleet.Models[car.Model];body.Length=spec.Length;body.Width=spec.Width;
                    car.Before=body.Position;car.HeadingBefore=body.Heading;
                    Suit(car);Cars.Add(car);outerCars.Add(car);added++;
                }
            }
            // Keep one taxi cruising on the airport island so players calling a cab at Inman Airport do not wait 6+ minutes for one from Seoul.
            foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Length<180||l.SpeedLimit<13)continue;
                var mid=l.PointAt(l.Length*.5);
                if(mid.X<OuterLand.IslandX+OuterLand.IslandHalfX&&l.DirectionAt(l.Length*.5).X<0)
                {
                    var body=World.AddCar(l.Id,l.Length*.5,l.SpeedLimit*.65,DriverPersonality.Random(dice));
                    body.Driver.Drawn=false;body.Driver.Head(l.Id);
                    var car=new Car{Body=body,Kind=Kind.Taxi,Colour=dice.Index(8),Who=Cars.Count*37+13,Outer=true};
                    car.Model=TownFleet.Pick(Kind.Taxi,Cars.Count,car.Colour);
                    var spec=TownFleet.Models[car.Model];body.Length=spec.Length;body.Width=spec.Width;
                    car.Before=body.Position;car.HeadingBefore=body.Heading;
                    Suit(car);Cars.Add(car);outerCars.Add(car);break;
                }
            }
            SpawnOn(westOuterLanes,6);
            SpawnOn(eastOuterLanes,10);
        }
        private void StepOuterCars()
        {
            if(outerCars.Count==0||!Now(20))return;
            foreach(var car in outerCars)
            {
                if(car.Loose||car.Called||car.Fare!=null||car.Body.Driver==null)continue;
                var d=car.Body.Driver;
                var pool=car.Body.Position.X<0?westOuterLanes:eastOuterLanes;
                if(pool.Count<2)continue;
                if(d.FixedDestination<0||car.Body.Lane==d.FixedDestination||!pool.Contains(d.FixedDestination))
                {
                    int next=pool[outerDice.Index(pool.Count)];
                    if(next==car.Body.Lane)next=pool[(pool.IndexOf(next)+1)%pool.Count];
                    d.Head(next);
                }
            }
        }
        private static void OuterRoads(RoadNetworkBuilder b)
        {
            if(!OuterLand.Here)return;var of=new int[OuterLand.Nodes.Count];
            foreach(var n in OuterLand.Nodes)
            {
                if(n.Gate>=0){of[n.Id]=Array.FindIndex(SpatialCity.Crossings,c=>c.OnRing&&c.X==n.X&&c.Z==n.Z);continue;}
                int roads=0,widest=0;foreach(var w in OuterLand.Ways)if(w.A==n||w.B==n){roads++;widest=Math.Max(widest,w.Lanes);}
                // Outer highway junctions (>= 3 lanes) use signals with protected left-turn arrows so traffic can turn left instead of detouring.
                bool signal=roads>2&&widest>=3;
                of[n.Id]=b.Node(n.X,n.Z,signal?IntersectionControl.Signal:roads>2?IntersectionControl.Priority:IntersectionControl.None,(n.Id*19+5)%45,22,18,signal?10:0);if(n.Loop>0)b.Loop(of[n.Id],n.Loop,new TrafficVector(n.LoopX,n.LoopZ));
            }
            foreach(var w in OuterLand.Ways)
            {
                // Only the points of the bends; both ends have to be straight for a while.
                var middle=new List<TrafficVector>();var p=w.Points;int hold=(int)Math.Ceiling(24/w.Pace);
                for(int i=hold;i<p.Length-hold;i+=2){int a=Math.Max(0,i-2),c=Math.Min(p.Length-1,i+2);if(p[a].Dx*p[c].Dx+p[a].Dz*p[c].Dz>.9999995)continue;middle.Add(new TrafficVector(p[i].X,p[i].Z));}
                int priority;
                switch(w.Kind)
                {
                    case OuterLand.Kind.Highway:case OuterLand.Kind.RingRoad:priority=6;break;
                    case OuterLand.Kind.Bypass:case OuterLand.Kind.Viaduct:priority=4;break;
                    case OuterLand.Kind.Country:case OuterLand.Kind.MetroArtery:priority=3;break;
                    case OuterLand.Kind.Provincial:case OuterLand.Kind.HillPass:priority=2;break;
                    case OuterLand.Kind.Village:priority=1;break;
                    default:priority=0;break;
                }
                b.Connect(of[w.A.Id],of[w.B.Id],w.Limit,w.Lanes,priority,0,w.Lane,middle.Count>0?middle.ToArray():null);
            }
        }
    }
}
