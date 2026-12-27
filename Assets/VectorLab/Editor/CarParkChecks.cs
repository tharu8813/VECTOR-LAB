#if !UNITY_5_3_OR_NEWER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The car park with its storeys and the open ones: the ways, the places, and a drive up to the roof and down again.
    public static class CarParkChecks
    {
        private static void Require(bool ok,string what){if(!ok)throw new InvalidOperationException("Car parks: "+what);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        public static void Ways()
        {
            var terrain=SpatialTerrain.CreateCity();double steep=0;
            foreach(var s in SpatialCityParking.Sites)foreach(double e in new[]{1.0,-1})
            {
                double z=s.Middle+e*s.Way;for(double x=s.Edge-7;x<s.Edge+1;x+=.05)steep=Math.Max(steep,Math.Abs(terrain.Height(x+.05,z,out _,out _)-terrain.Height(x,z,out _,out _))/.05);
                Require(terrain.Height(s.Edge-.3,z,out _,out _)<.05,"Lowered kerb");
            }
            Require(steep<.25,"Easy to drive over "+steep);
            // The slopes told are those of the floor, and no step lies on a ramp.
            double worst=0,jump=0;
            foreach(var g in Array.FindAll(SpatialCityParking.Sites,s=>s.Tall))foreach(float b in new[]{19f,23.2f})for(int k=0;k<SpatialCityParking.Levels-1;k++)
            {
                double y=SpatialCityParking.Height(k)+(b>21?0:SpatialCityParking.Storey);
                for(float n=b>21?15:15;n>-15;n-=.05f)
                {
                    var p=g.At(b,n);double next=terrain.Height(p.x,y,p.z,out double dx,out double dz);jump=Math.Max(jump,Math.Abs(next-y));y=next;
                    double around=(terrain.Height(p.x,y,p.z+1e-3,out _,out _)-terrain.Height(p.x,y,p.z-1e-3,out _,out _))/2e-3;worst=Math.Max(worst,Math.Abs(around-dz));Require(dx==0&&Math.Abs(dz)<.17,"Not too steep "+dz);
                }
                Require(Math.Abs(y-SpatialCityParking.Height(k)-(b>21?SpatialCityParking.Storey:0))<1e-6,F($"One storey further: {y}"));
            }
            Require(worst<.01&&jump<.01,F($"Smooth ramps {worst} {jump}"));
            // Room for a car in every place and over it.
            var field=SpatialCityScenery.CreateField();var near=new int[64];int open=0,tall=0;
            foreach(var s in SpatialCityParking.Spaces)
            {
                if(SpatialCityParking.Sites[s.Site].Tall)tall++;else open++;
                Require(Math.Abs(terrain.Height(s.At.x,s.At.y+.3,s.At.z,out _,out _)-s.At.y)<1e-6,"The place is on its floor");
                int n=field.Select(s.At.x,s.At.z,4,near);for(int i=0;i<n;i++)
                {
                    var b=field.Box(near[i]);if(b.Max.y<s.At.y+.12f||b.Min.y>s.At.y+1.7f)continue;
                    Require(b.Min.x>s.At.x+2.3f||b.Max.x<s.At.x-2.3f||b.Min.z>s.At.z+.95f||b.Max.z<s.At.z-.95f,F($"Something stands in a place: {s.At} {b.Min} {b.Max}"));
                }
            }
            var life=new CityLife();int standing=0,upstairs=0;foreach(var c in life.Cars)if(c.Owned&&SpatialCityParking.Of(c.Home.X,c.Home.Z)>=0){standing++;if(c.Ground>1)upstairs++;}
            Require(standing>40&&upstairs>15,"Cars stand there");
            Debug.Log(F($"VECTOR LAB CAR PARKS PASS | {tall} places on {SpatialCityParking.Levels} levels, {open} in the open, {standing} cars, {upstairs} of them upstairs, steepest {steep*100:F0} %"));
        }
        public static void Drive()
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,car:CarSpec.For("Gourami"),road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.City).CreateRoad(),obstacleField:SpatialCityScenery.CreateField(),
                breakable:true,experimentalAbs:true,experimentalTcs:true,experimentalHillHold:true);
            s.Powertrain.RoadManners=true;s.RoadHandling=true;for(int i=0;i<60;i++)s.Step(default);
            var g=SpatialCityParking.Sites[0];const float up=23.25f,down=18.9f,aisle=8.4f,north=17.2f,south=-17.4f;
            var way=new List<Vector3>();void To(float b,float n){var p=g.At(b,n);if(way.Count>0){var a=way[way.Count-1];int cuts=(int)Math.Ceiling((p-a).magnitude/.5f);for(int i=1;i<cuts;i++)way.Add(a+(p-a)*(i/(float)cuts));}way.Add(p);}
            // Rounded corner towards the next leg.
            void Corner(float b,float n,float fb,float fn,float tb,float tn){const float r=5.2f;for(int i=0;i<=8;i++){double a=i*Math.PI/16;float k=r*(1-(float)Math.Sin(a)),q=r*(1-(float)Math.Cos(a));To(b-fb*k+tb*q,n-fn*k+tn*q);}}
            To(-5,18);
            for(int k=0;k<SpatialCityParking.Levels-1;k++){Corner(up,k==0?18:north,1,0,0,-1);Corner(up,south,0,-1,-1,0);Corner(aisle,south,-1,0,0,1);Corner(aisle,north,0,1,1,0);}
            for(int k=0;k<SpatialCityParking.Levels-1;k++){Corner(down,north,1,0,0,-1);if(k<SpatialCityParking.Levels-2){Corner(down,south,0,-1,-1,0);Corner(aisle,south,-1,0,0,1);Corner(aisle,north,0,1,1,0);}}
            Corner(down,-18,0,-1,-1,0);To(-5,-18);
            s.Put(way[0],Math.PI,1);int at=0,t=0;float held=0;double top=0,off=0,fast=0,shake=0;string worst="";
            for(;t<120*260&&at<way.Count-3;t++)
            {
                var c=s.Center;while(at<way.Count-1){var d=way[at]-c;d.y=0;if(d.magnitude>3.4f)break;at++;}
                var h=s.Heading;var to=way[at]-c;double turn=Math.Atan2(h.z*to.x-h.x*to.z,h.x*to.x+h.z*to.z),bend=2*Math.Sin(turn)/Math.Max(2.5,Math.Sqrt(to.x*to.x+to.z*to.z));
                float steer=(float)Math.Max(-1,Math.Min(1,Math.Atan(2.9*bend)*180/Math.PI/s.Car.SteeringLock));held+=Math.Max(-1/40f,Math.Min(1/40f,steer-held));
                double v=s.ForwardSpeed,want=3.2;float gas=(float)Math.Max(0,Math.Min(.5,(want-v)*.35+.06)),brake=(float)Math.Max(0,Math.Min(.5,(v-want-.3)*.35));if(brake>0)gas=0;
                s.Step(new RefinedSpatialDrivingSession.Input(gas,0f,brake,held));top=Math.Max(top,s.Center.y);fast=Math.Max(fast,v);
                double least=9;for(int i=Math.Max(0,at-14);i<=at;i++)least=Math.Min(least,Math.Sqrt((way[i].x-c.x)*(way[i].x-c.x)+(way[i].z-c.z)*(way[i].z-c.z)));if(t>240&&least>off){off=least;worst=F($"{c.x-g.X1:F1} {c.z-g.Middle:F1} height {c.y:F1}");}
            }
            string what=F($"{t/120.0:F0} s, top {top:F1} m, {off:F2} m beside the way at {worst}, crush {s.FrontPermanentCrush:F3} m, at {s.Center.x-g.X1:F1} {s.Center.z-g.Middle:F1} {s.Center.y:F2}, {fast:F1} m/s");Console.WriteLine("CARPARK "+what);
            Require(at>=way.Count-3,"Round and out again: "+what);Require(top>SpatialCityParking.Height(SpatialCityParking.Levels-1)+.3,"Onto the roof "+what);Require(s.Center.y<1&&s.FrontPermanentCrush<.01,"Down again and whole "+what);
            Debug.Log("VECTOR LAB CAR PARK DRIVE PASS | "+what);
        }
    }
}
#endif
