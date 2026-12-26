#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Game.Traffic;
using VectorLab.Research;

namespace VectorLab
{
    // In a crash the heavy car goes on and the light one is thrown: what each loses and gains in speed goes by their weights.
    public static class TownWeightChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Town weights: "+what);}
        private sealed class Blow{public string Name;public double Ratio,Lost,Gained,Speed,Dent,Time;public string Trouble;}
        private const float Pace=11;
        // One runs into the rear of another that stands on a free street; by the player, or by a car of the town while the player looks on.
        private static Blow Hit(string from,string to,bool player,bool bodies,CityLife life,RefinedSpatialDrivingSession me,TrafficVector at,double heading)
        {
            var r=new Blow{Name=(player?"player ":"")+from+" into "+to+(bodies?"":", plain")};int a=CarCatalog.Index(from),b=CarCatalog.Index(to);r.Ratio=CarCatalog.All[a].Spec.Mass/CarCatalog.All[b].Spec.Mass;
            CityLife.Car Give(int index,int model){var car=life.Cars[index];car.Model=model;car.Body.Length=CarCatalog.All[model].Length;car.Body.Width=CarCatalog.All[model].Width;return car;}
            for(int i=2;i<life.Cars.Count;i++)life.Stand(i,4000+20*i,4000,0);
            var f=TrafficVector.FromAngle(heading);double apart=(CarCatalog.All[a].Length+CarCatalog.All[b].Length)*.5+2.2;var target=Give(0,b);life.Stand(0,at.X+f.X*apart,at.Z+f.Z*apart,heading);
            CityLife.Car striker=null;if(player){life.Stand(1,4000,4060,0);me.Put(new Vector3((float)at.X,0,(float)at.Z),heading,Pace);}
            else{striker=Give(1,a);life.Stand(1,at.X,at.Z,heading);striker.Velocity=f*Pace;striker.Body.Speed=Pace;var beside=at+f.Left*-9;me.Put(new Vector3((float)beside.X,0,(float)beside.Z),heading,0);}
            double Theirs()=>TrafficVector.Dot(target.Rig!=null?new TrafficVector(target.Rig.Velocity.x,target.Rig.Velocity.z):target.Velocity,f);
            double Mine(){if(player){var v=me.Rig.Solver.Momentum()/me.Rig.SprungMass;return v.x*f.X+v.z*f.Z;}return TrafficVector.Dot(striker.Rig!=null?new TrafficVector(striker.Rig.Velocity.x,striker.Rig.Velocity.z):striker.Velocity,f);}
            double before=Pace;int since=-1,over=-1;
            for(int t=0;t<120*3;t++)
            {
                double mine=Mine();if(since<0)before=mine;
                life.Before(me);me.Step(new RefinedSpatialDrivingSession.Input(0f,0f,player?0f:1f,0f));life.After(me);
                if(since<0&&Theirs()>.15)since=t;
                // The blow is over when they have the same speed or part; a body tells its new speed a tick after it was pushed.
                if(since>=0&&over<0&&(Theirs()>=Mine()-.05||t-since>60))over=t+3;
                if(t==over){r.Lost=before-Mine();r.Gained=Theirs();r.Speed=before;r.Time=(t-since+1)/120.0;break;}
            }
            for(int t=0;t<40;t++){life.Before(me);me.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f));life.After(me);}
            r.Dent=target.Rig!=null?target.Rig.Pushed[1]:0;if(bodies&&target.Rig==null)r.Trouble="no body";if(life.BodyTrouble!=null)r.Trouble=life.BodyTrouble;return r;
        }
        public static void Run()
        {
            var jobs=new List<(string From,string To,bool Player,bool Bodies)>();
            foreach(bool player in new[]{true,false})foreach(bool bodies in new[]{true,false})foreach(var (from,to) in new[]{("Compact","Suv"),("Sedan","Sedan"),("Suv","Compact")})jobs.Add((from,to,player,bodies));
            // Roads and fields share what they build from, so they are made one after another.
            var road=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad();RoadLane lane=null;foreach(var l in CityLife.Streets().Lanes)if(!l.IsConnector&&(lane==null||l.Length>lane.Length)&&l.DirectionAt(10).X==0)lane=l;
            var lives=new CityLife[jobs.Count];var drives=new RefinedSpatialDrivingSession[jobs.Count];
            for(int i=0;i<jobs.Count;i++)
            {
                var field=SpatialCityScenery.CreateField();var s=drives[i]=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:road,breakable:true,obstacleField:field,movingSlots:6,experimentalAbs:true,experimentalTcs:true,car:CarSpec.For(jobs[i].Player?jobs[i].From:"Gourami"));
                s.Rig.Solver.TrackProjectionEnergy=false;s.Rig.SteadyBody=s.Rig.HubsBend=true;s.Powertrain.RoadManners=true;s.RoadHandling=true;for(int t=0;t<150;t++)s.Step(new RefinedSpatialDrivingSession.Input(0f,0f,1f,0f));
                lives[i]=new CityLife(4,0,parked:false){Threads=false};if(jobs[i].Bodies)lives[i].GiveBodies(road,field,3,true);
            }
            var got=new Blow[jobs.Count];Parallel.For(0,jobs.Count,new ParallelOptions{MaxDegreeOfParallelism=6},i=>got[i]=Hit(jobs[i].From,jobs[i].To,jobs[i].Player,jobs[i].Bodies,lives[i],drives[i],lane.PointAt(50),lane.DirectionAt(50).Angle));
            // By the weights, and no car is thrown off faster than steel springs back.
            string wrong="";
            for(int i=0;i<got.Length;i++)
            {
                var r=got[i];double ratio=r.Gained/Math.Max(.01,r.Lost);
                string text=F($"{r.Name}: at {r.Speed:F1} m/s lost {r.Lost:F1}, gave {r.Gained:F1}, {ratio:F2} for {r.Ratio:F2} of the weight, {r.Time:F2} s");Console.WriteLine(text);
                if(r.Trouble!=null||r.Speed<5||r.Lost<=.1||Math.Abs(ratio/r.Ratio-1)>.2||r.Gained-(r.Speed-r.Lost)>3)wrong+=" | "+text+" "+r.Trouble;
            }
            Require(wrong=="","Not by weight"+wrong);
            for(int i=0;i<got.Length;i+=3)Require(got[i].Gained<got[i+1].Gained*.8&&got[i+2].Gained>got[i+1].Gained*1.15,"The light one is thrown and the heavy one hardly moves: "+got[i].Name);
            Console.WriteLine("VECTOR LAB TOWN WEIGHTS PASS | "+got.Length+" blows");
        }
    }
}
#endif
