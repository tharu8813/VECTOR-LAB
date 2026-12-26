using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Behind the flap of every car there is a real opening, with nothing of the car before it.
    public static class FuelFillerChecks
    {
        private static void Require(bool ok,string m){if(!ok)throw new InvalidOperationException("Filler: "+m);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static CarModel.Part WithoutCabin(CarModel.Part p){CarCabin.Take(p,out var rest);return rest;}
        public static void Run()
        {
            string text="",wrong="";
            foreach(var kind in CarCatalog.All)
            {
                var car=CarCatalogChecks.Load(kind);var body=CarModel.TakeSteering(CarModel.Sides(CarModel.Only(car.Body,255)),out _);body=WithoutCabin(body);var flap=FuelFiller.Place(car,body);var f=FuelFiller.Cut(body,flap);
                if(f==null){wrong+=" "+kind.Name+" has no skin there";continue;}
                // Looks from outside: with the flap shut they meet the wing, with it open the bowl or the neck first.
                int bowl=0,rays=0,skin=0;float bare=0;string first="";
                for(int y=-7;y<=7;y++)for(int z=-7;z<=7;z++)
                {
                    if(y*y+z*z>46)continue;rays++;var from=new Vector3(f.Middle.x-.3f,flap.y+y*.01f,flap.z+z*.01f);
                    string Hit(bool open)
                    {
                        float best=9;string name="nothing";for(int g=0;g<f.Part.Groups.Length;g++)
                        {
                            if((open?f.Shut:f.Opened).Contains(g))continue;var l=f.Part.Groups[g].Indices;var v=f.Part.Vertices;
                            for(int t=0;t<l.Length;t+=3)
                            {
                                Vector3 a=v[l[t]],b=v[l[t+1]],c=v[l[t+2]];float all=(b.y-a.y)*(c.z-a.z)-(b.z-a.z)*(c.y-a.y);if(all==0)continue;float j=((from.y-a.y)*(c.z-a.z)-(from.z-a.z)*(c.y-a.y))/all,k=((b.y-a.y)*(from.z-a.z)-(b.z-a.z)*(from.y-a.y))/all;if(j<0||k<0||j+k>1)continue;
                                float x=a.x+(b.x-a.x)*j+(c.x-a.x)*k-from.x;if(x>0&&x<best){best=x;name=f.Part.Groups[g].Name;}
                            }
                        }
                        return name;
                    }
                    string shut=Hit(false),open_=Hit(true);if(shut!="nothing"&&!shut.StartsWith("Fuel"))skin++;if(open_.StartsWith("Fuel"))bowl++;else first=open_;
                }
                foreach(var v in body.Vertices)if(Math.Abs(v.y-flap.y)<.05f&&Math.Abs(v.z-flap.z)<.05f&&v.x<0&&v.x>f.Middle.x+.005f&&v.x<f.Middle.x+.1f)bare++;
                text+=F($"\n{kind.Name}: moved {flap.y-car.Flap.y:F2} up {flap.z-car.Flap.z:F2} ahead, middle {f.Middle.x:F3} {f.Middle.y:F3} {f.Middle.z:F3} over the ground {f.Middle.y+car.Shift.y:F2} out {f.Out.x:F2} {f.Out.y:F2} {f.Out.z:F2}, wing {skin}/{rays}, bowl {bowl}/{rays} {first}, {bare} corners behind, wheel {(car.Hubs==null?0:car.Hubs[2].z-car.Shift.z):F2}");
                if(skin<rays||bowl<rays)wrong+=" "+kind.Name;
            }
            Debug.Log("FILLER"+text);Require(wrong=="","Not open:"+wrong);Debug.Log("VECTOR LAB FUEL FILLER PASS");
        }
    }
}
