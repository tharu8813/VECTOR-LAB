#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Threading.Tasks;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // The cars of the traffic drive as what they are: far away in the plain motion, near by with a body of their own.
    public static class TownKindsChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Town kinds: "+what);}
        // Seconds to 50 km/h floored and metres to stop from there, plain and with a body; then the same driver's usual start and bend.
        private sealed class Result{public double Go,Stop,BodyGo,BodyStop,Pull,Bend,Start,Bob;public string Trouble;}
        private const double Pace=50/3.6;
        private static Result Drive(int model,RoadNetwork net,TownRig rig)
        {
            var r=new Result();var life=new CityLife.Car{Model=model,Body=new TrafficVehicle()};
            var world=new TrafficWorld(net,1,CityLife.Dt);RoadLane lane=null;
            foreach(var l in world.Network.Lanes)if(!l.IsConnector&&l.Length>110&&(l.PointAt(100)-l.PointAt(5)-l.DirectionAt(5)*95).Length<.1){lane=l;break;}
            var v=world.AddCar(lane.Id,8,0,new DriverPersonality());life.Body=v;CityLife.Suit(life);r.Pull=v.Driver.Personality.Acceleration;r.Bend=v.Driver.Personality.LateralAcceleration;
            // The usual driver on a free road.
            double from=v.LaneDistance;for(int i=0;i<5/CityLife.Dt;i++)world.Step();r.Start=v.Speed;
            var plain=new TrafficVehicle{Limits=v.Limits,Control=new TrafficControl(0,1,0)};const double h=.02;
            while(plain.Speed<Pace&&r.Go<30){BicycleModel.Step(plain,h);r.Go+=h;}
            plain.Control=new TrafficControl(0,0,1);double at=plain.Position.X;for(int i=0;i<1000&&plain.Speed>0;i++)BicycleModel.Step(plain,h);r.Stop=plain.Position.X-at;
            var p=lane.PointAt(12);
            rig.Put(life,p.X,0,p.Z,lane.DirectionAt(12).Angle,0);double height=rig.Center.y;
            for(int t=0;t<240;t++){rig.Drive(new TrafficControl(0,0,.4));rig.Step();r.Bob=Math.Max(r.Bob,Math.Abs(rig.Center.y-height));}
            while(rig.Speed<Pace&&r.BodyGo<30){rig.Drive(new TrafficControl(0,1,0));rig.Step();r.BodyGo+=TownRig.Dt;}
            var c=rig.Center;for(int t=0;t<1200&&rig.Speed>.2;t++){rig.Drive(new TrafficControl(0,0,1));rig.Step();}r.BodyStop=(rig.Center-c).magnitude;
            r.Trouble=rig.Failure!=null?rig.Failure.ToString():rig.Bent?"bent":null;return r;
        }
        public static void Run()
        {
            var all=CarCatalog.All;var got=new Result[all.Length];
            // Roads and fields share what they build from, so they are made one after another.
            var nets=new RoadNetwork[all.Length];var rigs=new TownRig[all.Length];var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad();
            for(int i=0;i<all.Length;i++){nets[i]=CityLife.Streets();rigs[i]=new TownRig(road,SpatialCityScenery.CreateField());Require(rigs[i].Ready,"Ready "+rigs[i].Failure);}
            Parallel.For(0,all.Length,new ParallelOptions{MaxDegreeOfParallelism=6},i=>got[i]=Drive(i,nets[i],rigs[i]));string wrong="";
            for(int i=0;i<all.Length;i++)
            {
                var r=got[i];string text=F($"{all[i].Name}: 0-50 {r.Go:F1} s, with a body {r.BodyGo:F1}, stops in {r.Stop:F1} m, with a body {r.BodyStop:F1}, usual pull {r.Pull:F2}, bend {r.Bend:F2}, after 5 s {r.Start*3.6:F0} km/h, bob {r.Bob*100:F1} cm");Console.WriteLine(text);
                // What is seen far away and near by is the same car.
                if(r.Trouble!=null||Math.Abs(r.BodyGo/r.Go-1)>.35||Math.Abs(r.BodyStop/r.Stop-1)>.25||r.Bob>.05)wrong+=" | "+text+" "+r.Trouble;
                for(int k=0;k<i;k++)if(Math.Abs(r.Go-got[k].Go)<.03&&Math.Abs(r.Stop-got[k].Stop)<.1&&Math.Abs(r.Pull-got[k].Pull)<.02)wrong+=" | "+all[i].Name+" drives like "+all[k].Name;
            }
            Require(wrong=="","Not itself"+wrong);
            Result Of(string name)=>got[CarCatalog.Index(name)];
            Require(Of("Sport").BodyGo<Of("Sedan").BodyGo*.8&&Of("Compact").BodyGo>Of("Sedan").BodyGo*1.2&&Of("Van").BodyGo>Of("Sedan").BodyGo*1.2,"The strong ones get away first");
            Require(Of("Sport").Stop<Of("Van").Stop*.75&&Of("Sport").Start>Of("Van").Start*1.3&&Of("Sport").Bend>Of("Van").Bend*1.4,"The low one stops and turns best");
            Console.WriteLine("VECTOR LAB TOWN KINDS PASS | "+all.Length+" cars");
        }
    }
}
#endif
