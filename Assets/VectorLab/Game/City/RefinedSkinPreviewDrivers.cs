#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Pictures of the drivers of the traffic: at the wheel of every kind of car, getting out, walking, and coming back.
    public sealed partial class RefinedSkinPreview
    {
        private void LookAtCar(CityLife.Car car,Vector3 eye,Vector3 aim)
        {
            CityLife.Pose(car,cityLife.Alpha,out var p,out double heading,out _);var turn=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));var at=new Vector3((float)p.X,0,(float)p.Z);
            cityEye=at+turn*eye;cityAim=at+turn*aim;cityFixed=true;
        }
        private System.Collections.IEnumerator DriversCheck(string folder)
        {
            Application.runInBackground=true;System.IO.Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=false;scriptedDrive=true;scriptedThrottle=0;
            foreach(int model in new[]{TownFleet.Sedan,TownFleet.Minivan,TownFleet.Suv,TownFleet.Compact,TownFleet.Van,TownFleet.Taxi,TownFleet.Saloon,TownFleet.Pickup})
            {
                var car=cityLife.Cars.Find(c=>c.Model==model&&!c.Loose);if(car==null)continue;
                for(int i=0;i<40;i++){LookAtCar(car,new Vector3(-3.3f,1.7f,3.2f),new Vector3(-.2f,.9f,.2f));yield return null;}
                yield return PlacePicture(folder,"driver-model-"+TownFleet.Models[model].Name);
            }
            // Close by, one after the other: whoever sits there is all there.
            int close=0;foreach(var car in cityLife.Cars.FindAll(c=>!c.Loose&&!c.Owned&&(c.Model==TownFleet.Taxi||c.Who%5==0)))
            {
                if(close>=14)break;for(int i=0;i<14;i++){LookAtCar(car,new Vector3(-2.5f,1.5f,1.0f),new Vector3(-.3f,.85f,-.05f));yield return null;}
                yield return PlacePicture(folder,"driver-close-"+(close++).ToString("00")+"-"+TownFleet.Models[car.Model].Name+"-"+car.Who);
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-drivers-close")>=0){Debug.Log("VECTOR LAB DRIVERS CLOSE");yield break;}
            CityLife.Car who=null;for(float late=Time.unscaledTime+130;who==null&&Time.unscaledTime<late;){foreach(var c in cityLife.Cars)if(c.Out!=null&&c.Out.Leaving&&c.Out.Boarding<.35)who=c;yield return null;}
            MenuCheckRequire(who!=null,"Somebody gets out");if(who==null)yield break;var p=who.Out;Debug.Log("VECTOR LAB DRIVERS | "+TownFleet.Models[who.Model].Name+" parked at "+who.Body.Position.X.ToString("F0")+" "+who.Body.Position.Z.ToString("F0"));
            void Side()=>LookAtCar(who,new Vector3(-5.2f,1.9f,-2.6f),new Vector3(-.7f,.8f,.1f));
            int n=0;foreach(double t in new[]{.7,1.2,1.7,2.3,3.0})
            {while(p.Leaving&&p.Boarding<t){Side();yield return null;}yield return PlacePicture(folder,"driver-out-"+n++);}
            for(float end=Time.unscaledTime+2.6f;Time.unscaledTime<end;){Side();yield return null;}yield return PlacePicture(folder,"driver-out-5");
            for(float late=Time.unscaledTime+150;who.Out==p&&p.Doing!=CityLife.Doing.Aboard&&Time.unscaledTime<late;){Side();yield return null;}
            MenuCheckRequire(who.Out==p&&p.Doing==CityLife.Doing.Aboard,"Back at the door");
            foreach(double t in new[]{2.6,1.5,.6}){while(who.Out==p&&p.Boarding>t){Side();yield return null;}yield return PlacePicture(folder,"driver-back-"+n++);}
            for(float end=Time.unscaledTime+7;Time.unscaledTime<end;){Side();yield return null;}yield return PlacePicture(folder,"driver-off");
            Debug.Log("VECTOR LAB DRIVERS "+(menuCheckError==null?"PASS":"FAIL "+menuCheckError));
        }
    }
}
#endif
