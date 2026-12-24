#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Game
{
    // -vector-render-effects <prefix>: drives a few scenes through the player's
    // own ticks and saves a picture of each effect.
    internal static class DrivingEffectsFilm
    {
        public static IEnumerator Run(DrivingEffectsView view,string prefix,Camera camera,RefinedSkinPreview preview,Action<string> pick)
        {
            void Drive(int ticks,float gas,float brake=0,float steer=0,float until=float.MaxValue)
            {for(int i=0;i<ticks&&preview.DrivingForwardSpeed<until;i++)preview.StepDrivingAnalogForSmoke(gas,0,brake,steer);}
            // Seen from the car: right, up and forward of its centre.
            void Look(Vector3 from,Vector3 to,float fov=50)
            {
                var forward=preview.DrivingHeading;var right=Vector3.Cross(Vector3.up,forward);var center=preview.DrivingCenter;
                Vector3 Place(Vector3 v)=>preview.transform.TransformPoint(center+right*v.x+Vector3.up*v.y+forward*v.z);
                camera.transform.position=Place(from);camera.transform.LookAt(Place(to));camera.fieldOfView=fov;
            }
            IEnumerator Picture(string name,int settle=6)
            {
                for(int i=0;i<settle;i++)yield return null;
                yield return new WaitForEndOfFrame();
                var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);frame.Apply();
                RenderCapture.Save(frame,prefix+"-"+name+".png");UnityEngine.Object.Destroy(frame);
                var e=view.Effects;
                Debug.Log(FormattableString.Invariant($"VECTOR LAB EFFECTS FILM | {name} | {preview.DrivingForwardSpeed:F1} m/s | marks {e.Marks.Live} | particles {e.Particles.Live} | sparks {e.SparkCount}"));
            }
            IEnumerator Crash(string name,float speed)
            {
                pick("CrashArea");long before=0;
                for(int i=0;i<2400&&before==0;i++){Drive(1,preview.DrivingForwardSpeed<speed?1:0);before=view.Effects.SparkCount;}
                Drive(3,0);Look(new Vector3(4.2f,1.3f,.6f),new Vector3(0,.1f,1.5f));yield return Picture(name+"-hit");
                Drive(14,0);yield return Picture(name+"-after");
                Drive(20,0);Look(new Vector3(2.4f,1.7f,2.2f),new Vector3(0,.55f,.8f),45);yield return Picture(name+"-windshield");
                Drive(160,0);Look(new Vector3(3.6f,1.5f,.4f),new Vector3(0,.2f,.2f));yield return Picture(name+"-side");
            }
            pick("Runway");Look(new Vector3(3,1.6f,-5),Vector3.zero);
            for(int i=0;i<150;i++)yield return null;
            Drive(230,1);Look(new Vector3(3,1.2f,-4.6f),new Vector3(0,0,-1));yield return Picture("burnout");
            Drive(1500,1,0,0,21);Drive(85,0,1,.5f);Look(new Vector3(2.8f,1.9f,-7),new Vector3(0,0,-1));yield return Picture("skid");
            Drive(500,0,1);Look(new Vector3(1.5f,2.6f,6),new Vector3(0,-.3f,-9));yield return Picture("skid-end");
            pick("Meadow");Drive(1500,1,0,0,12);Look(new Vector3(3.2f,1.4f,-5),Vector3.zero);for(int i=0;i<60;i++)yield return null;
            yield return Picture("dirt");
            Drive(130,.3f,0,1);Drive(75,0,1);Look(new Vector3(3,2,-7),Vector3.zero);yield return Picture("grass");
            Drive(400,0,1);Look(new Vector3(1.5f,3,6),new Vector3(0,-.3f,-8));yield return Picture("meadow-end");
            yield return Crash("crack",7);
            yield return Crash("break",15);
            pick("CrashArea");Look(new Vector3(3.6f,1.5f,.4f),new Vector3(0,.2f,.2f));yield return Picture("reset");
            // Into the long side wall at a shallow angle, then along it.
            for(int i=0;i<2400&&preview.DrivingCenter.z<34;i++)
            {
                var at=preview.DrivingCenter;var heading=preview.DrivingHeading;
                var to=new Vector3(-22,0,Mathf.Max(26,at.z+7))-at;
                float turn=Mathf.DeltaAngle(Mathf.Atan2(heading.x,heading.z)*Mathf.Rad2Deg,Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg);
                Drive(1,preview.DrivingForwardSpeed<9?1:0,0,turn/25);
            }
            Look(new Vector3(3.4f,1.5f,4.6f),new Vector3(-.8f,-.1f,.2f));yield return Picture("scrape");
            pick("Night");yield return Crash("night",15);
            Application.Quit(0);
        }
    }
}
#endif
