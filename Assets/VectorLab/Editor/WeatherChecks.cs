using System;
using UnityEngine;
using VectorLab.Game;
using VectorLab.Research;

namespace VectorLab
{
    public static class WeatherChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Weather: "+message);}
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        // From about 20 m/s to a stand on the runway.
        public static double Stop(float wet)=>Stop(wet,out _,out _);
        // After the rain: water in the hollows, the rest of the road as wet as given.
        public static double Stop(float film,float hollows)=>Stop(film,out _,out _,hollows);
        private static double Stop(float wet,out int spray,out int smoke,float hollows=0)
        {
            var s=new RefinedSpatialDrivingSession(road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),experimentalAbs:true,experimentalTcs:true,car:CarSpec.Gourami);s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;
            s.Road.Terrain.Soak(wet,hollows,0);var effects=new DrivingEffects(s,null,null);spray=smoke=0;double from=double.NaN;
            for(int t=0;t<120*40;t++)
            {
                bool brake=!double.IsNaN(from);s.Step(new RefinedSpatialDrivingSession.Input(gas:!brake,brake:brake));effects.Step();
                if(!brake&&s.ForwardSpeed>=20)from=s.Center.z;
                for(int i=0;i<EffectParticles.Capacity;i+=7)if(effects.Particles[i].Alive){if(effects.Particles[i].Kind==EffectParticles.Kind.Spray)spray++;else if(effects.Particles[i].Kind==EffectParticles.Kind.Smoke)smoke++;}
                if(brake&&s.ForwardSpeed<.2)return s.Center.z-from;
            }
            throw new InvalidOperationException("Weather: never stopped, wet "+wet);
        }
        // Leaves and specks: few, none under the ground, whirled up behind a car, none where there is no tree and no sun.
        private static void Drifting()
        {
            var air=new VectorLab.Game.AirStuff();Vector3 eye=new Vector3(0,1.5f,0),wind=new Vector3(1,0,.5f);int most=0,behind=0;float low=9;
            for(int t=0;t<60*20;t++)
            {
                var car=new Vector3(0,0,t*.25f);air.Step(1/60f,eye+car,new Vector3(0,0,1),car,new Vector3(0,0,15),wind,1,1,p=>.2f);most=Math.Max(most,air.Live);
                for(int i=0;i<VectorLab.Game.AirStuff.Count;i++)if(air[i].Alive){low=Math.Min(low,air[i].Position.y);if(VectorLab.Game.AirStuff.Leaf(i)&&air[i].Position.z<car.z&&air[i].Position.y>.5f)behind++;}
            }
            Require(most>12&&most<=VectorLab.Game.AirStuff.Count&&low>=.15f&&behind>100,"Leaves in the air "+most+", lowest "+low+", behind the car "+behind);
            air.Clear();for(int t=0;t<600;t++)air.Step(1/60f,eye,new Vector3(0,0,1),Vector3.zero,Vector3.zero,wind,0,0,p=>0);Require(air.Live==0,"Nothing drifts without trees and sun: "+air.Live);
        }
        public static void Road()
        {
            Drifting();
            double dry=0,rain=0;int a=0,b=0,c=0,d=0;
            System.Threading.Tasks.Parallel.Invoke(()=>dry=Stop(0,out a,out b),()=>rain=Stop(1,out c,out d));
            string all=F($"from 20 m/s: dry {dry:F1} m, wet {rain:F1} m, spray {a}/{c}, smoke {b}/{d}");
            Require(rain>dry*1.2&&rain<dry*1.7,"A wet road needs more room: "+all);Require(a==0&&c>50&&d==0,"Water flies only in the rain: "+all);
            var terrain=SpatialTerrain.CreateMeadow();float was=terrain.Grip(100,100);terrain.Wet=true;Require(Math.Abs(terrain.Grip(100,100)-was*SpatialTerrain.WetShare)<1e-6,"Grass gets slippery too");
            terrain.Wet=false;Require(terrain.Grip(100,100)==was,"And dries again");
            Debug.Log("VECTOR LAB WET ROAD PASS | "+all);
        }
        public static void Sound()
        {
            double Loud(double rain,double speed)
            {
                var synth=new DrivingSynth(48000);var data=new float[9600];double sum=0;
                for(int i=0;i<20;i++){synth.Set(new DrivingSynth.State{Active=true,Rpm=0,Speed=speed,Contact=1,Rain=rain});synth.Fill(data,2);if(i<10)continue;foreach(float x in data){Require(!float.IsNaN(x)&&Math.Abs(x)<=1,"Sound stays in range");sum+=x*x;}}
                return Math.Sqrt(sum/96000);
            }
            double quiet=Loud(0,0),standing=Loud(1,0),dry=Loud(0,20),wet=Loud(1,20);
            string all=F($"standing {quiet:F4} to {standing:F4}, at 20 m/s {dry:F4} to {wet:F4}");
            Require(standing>quiet+.004&&standing<.12&&wet>dry*1.1&&wet<.3,"Rain can be heard, but not too loud: "+all);
            Debug.Log("VECTOR LAB RAIN SOUND PASS | "+all);
        }
        // Drivers slow down and still get along.
        public static void Traffic()
        {
            // The town plan is laid out once, by the first of them.
            CityLife calm=new CityLife(34,0),careful=new CityLife(34,0){Wet=true};
            double Mean(CityLife life,out int touches)
            {
                double sum=0;int n=0;
                for(int i=0;i<150/CityLife.Dt;i++){life.Step();if(i%50!=0)continue;foreach(var car in life.Cars)if(!car.Parked){sum+=car.Body.Speed;n++;}}
                touches=life.World.Collisions;return sum/n;
            }
            double dry=0,rain=0;int a=0,b=0;System.Threading.Tasks.Parallel.Invoke(()=>dry=Mean(calm,out a),()=>rain=Mean(careful,out b));
            string all=F($"mean {dry*3.6:F0} and {rain*3.6:F0} km/h, touches {a} and {b}");
            Require(rain<dry*.98&&rain>dry*.6&&a==0&&b==0,"Careful in the rain: "+all);Debug.Log("VECTOR LAB RAIN TRAFFIC PASS | "+all);
        }
    }
}
