using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The roads outside of the city as lanes.
    public sealed partial class CityLife
    {
        // Cars that stand before the airport, at the circuit and at the proving ground, plus AI traffic on outer highways and country roads.
        private void LayOuterCars(int seed)
        {
            if(!OuterLand.Here)return;var dice=new TrafficRandom(seed+1700);foreach(var bay in SpatialCityScenery.OuterBays())
            {
                if(dice.Next()>.5)continue;double t=dice.Next();var kind=t<.42?Kind.Saloon:t<.86?Kind.Sedan:Kind.Van;var way=new TrafficVector(bay.Way.x,bay.Way.z);var at=new TrafficVector(bay.Center.x,bay.Center.z)+way*dice.Range(-.25,.25);
                var car=new Car{Kind=kind,Colour=dice.Index(8),Home=at,HomeHeading=way.Angle+dice.Range(-.02,.02),Owned=true};car.Model=TownFleet.Pick(kind,Cars.Count,car.Colour);Park(car);Cars.Add(car);
            }
            // Active AI traffic cruising along Inman Bridge, airport roads, and eastern country highways.
            var outerLanes=new List<RoadLane>();
            foreach(var l in World.Network.Lanes)
            {
                if(l.IsConnector||l.Loops||l.Length<180)continue;
                var mid=l.PointAt(l.Length*.5);
                if(OuterLand.Beyond(mid.X,mid.Z))outerLanes.Add(l);
            }
            if(outerLanes.Count==0)return;
            int added=0;
            for(int attempt=0;attempt<160&&added<24;attempt++)
            {
                var lane=outerLanes[dice.Index(outerLanes.Count)];
                double s=dice.Range(35,lane.Length-35);
                var p=lane.PointAt(s);
                bool free=true;
                foreach(var v in World.Vehicles)if(!v.Walker&&(v.Position-p).Length<45){free=false;break;}
                if(!free)continue;
                double t=dice.Next();var kind=t<.38?Kind.Saloon:t<.74?Kind.Sedan:t<.88?Kind.Van:Kind.Taxi;
                var body=World.AddCar(lane.Id,s,lane.SpeedLimit*.65,DriverPersonality.Random(dice));
                body.Driver.Drawn=false;
                var car=new Car{Body=body,Kind=kind,Colour=dice.Index(8),Who=Cars.Count*37+13};
                car.Model=TownFleet.Pick(kind,Cars.Count,car.Colour);
                var spec=TownFleet.Models[car.Model];body.Length=spec.Length;body.Width=spec.Width;
                car.Before=body.Position;car.HeadingBefore=body.Heading;
                Suit(car);Cars.Add(car);added++;
            }
        }
        private static void OuterRoads(RoadNetworkBuilder b)
        {
            if(!OuterLand.Here)return;var of=new int[OuterLand.Nodes.Count];
            foreach(var n in OuterLand.Nodes)
            {
                if(n.Gate>=0){of[n.Id]=Array.FindIndex(SpatialCity.Crossings,c=>c.OnRing&&c.X==n.X&&c.Z==n.Z);continue;}
                int roads=0;foreach(var w in OuterLand.Ways)roads+=(w.A==n?1:0)+(w.B==n?1:0);
                of[n.Id]=b.Node(n.X,n.Z,roads>2?IntersectionControl.Priority:IntersectionControl.None);if(n.Loop>0)b.Loop(of[n.Id],n.Loop,new TrafficVector(n.LoopX,n.LoopZ));
            }
            foreach(var w in OuterLand.Ways)
            {
                // Only the points of the bends; both ends have to be straight for a while.
                var middle=new List<TrafficVector>();var p=w.Points;int hold=(int)Math.Ceiling(24/w.Pace);
                for(int i=hold;i<p.Length-hold;i+=2){int a=Math.Max(0,i-2),c=Math.Min(p.Length-1,i+2);if(p[a].Dx*p[c].Dx+p[a].Dz*p[c].Dz>.9999995)continue;middle.Add(new TrafficVector(p[i].X,p[i].Z));}
                b.Connect(of[w.A.Id],of[w.B.Id],w.Limit,w.Lanes,w.Kind==OuterLand.Kind.Highway?6:w.Kind==OuterLand.Kind.Country?3:w.Kind==OuterLand.Kind.Village?1:0,0,w.Lane,middle.Count>0?middle.ToArray():null);
            }
        }
    }
}
