#if UNITY_5_3_OR_NEWER
using System;
using System.IO;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // For checks and pictures: a staged crossing, and the decisions of the street in a file.
    public sealed partial class CityView
    {
        private string recordPath;
        private long recorded;
        private float recordNext;
        // -vector-street-scene: a truck at the kerb before the crossing at -366, -70, a car that comes along and
        // three people who want to cross. -vector-street-log <file.csv>: what drivers and people decided and why.
        private static void Stage(CityLife life)
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-street-scene")<0)return;
            var c=SpatialCity.CrossingAt(2,2);RoadLane lane=null;
            foreach(var l in life.World.Network.Lanes)if(!l.IsConnector&&l.EndDirection.X>.9&&(l.End-new TrafficVector(c.X-c.Stop,c.Z)).Length<4)lane=l;
            foreach(var car in life.Cars)if(!car.Owned&&(car.Body.Position-new TrafficVector(c.X,c.Z)).Length<70)life.Stand(life.Cars.IndexOf(car),900+life.Cars.IndexOf(car)*8,900,0);
            foreach(var car in life.Cars)if(car.Parked&&(car.Body.Position-new TrafficVector(lane.End.X-7,c.Z-(c.HalfZ-1.15))).Length<8){car.Body.Position=car.Before=car.Home=new TrafficVector(900+life.Cars.IndexOf(car)*8,900);}
            life.Leave(CityLife.Kind.Van,new TrafficVector(lane.End.X-7,c.Z-(c.HalfZ-1.15)),0);
            life.SendCar(lane.Id,lane.Length-52,9,new DriverPersonality{Politeness=.55});
            life.Send(c,2,true,2.5);life.Send(c,2,true,4);life.Send(c,2,false,3);
        }
        private void WriteRecord(float seconds)
        {
            if(recordPath==null)
            {
                var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-street-log");recordPath=at>=0&&at+1<args.Length?args[at+1]:"";
                if(recordPath!="")File.WriteAllText(recordPath,StreetRecord.Header+"\n");
            }
            if(recordPath==""||(recordNext-=seconds)>0)return;recordNext=1;
            var all=life.Record;using(var file=new StreamWriter(recordPath,true))for(recorded=Math.Max(recorded,all.Oldest);recorded<all.Total;recorded++)file.WriteLine(StreetRecord.Line(all[recorded]));
        }
    }
}
#endif
