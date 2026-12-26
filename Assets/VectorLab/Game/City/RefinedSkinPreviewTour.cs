#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace VectorLab.Research
{
    // The same places of the game again and again, to compare the picture before and after a change:
    //   -vector-render-tour <folder> [name,name,...]
    // Time stands still while a picture is taken: the traffic is where so many ticks have brought it, always the same.
    public sealed partial class RefinedSkinPreview
    {
        private sealed class Stop
        {
            public string Name;public SpatialMap Map=SpatialMap.City;public Vector3 Eye,Aim;public double Hour=SpatialSkyClock.DayHour,Rain;
            // From the driver's seat, beside the car or in the car park: eye and aim are then in the car's own frame, or from its street edge (x) and middle (z).
            public bool Seat,Car,Park;
        }
        private static readonly Stop[] Stops=
        {
            new Stop{Name="01-store",Eye=new Vector3(-335,1.7f,-70),Aim=new Vector3(-318,3.6f,-55)},
            new Stop{Name="02-avenue",Eye=new Vector3(-9.5f,1.7f,30),Aim=new Vector3(-13,2,45)},
            new Stop{Name="03-park",Eye=new Vector3(-50,1.7f,63),Aim=new Vector3(-50,1.1f,76)},
            new Stop{Name="04-tree",Eye=new Vector3(-50,1.7f,66),Aim=new Vector3(-46.5f,2.6f,71)},
            new Stop{Name="05-station",Eye=new Vector3(290,5,-66),Aim=new Vector3(268,1.8f,-39)},
            new Stop{Name="06-carpark",Eye=new Vector3(9.4f,1.6f,-13),Aim=new Vector3(8,1.2f,6),Park=true},
            new Stop{Name="07-seat",Seat=true},
            new Stop{Name="08-car",Car=true,Eye=new Vector3(-2.7f,.75f,4.1f),Aim=new Vector3(.1f,.25f,.9f)},
            new Stop{Name="09-dirt",Map=SpatialMap.Meadow,Car=true,Eye=new Vector3(1.4f,.5f,4),Aim=new Vector3(1,0,12)},
            new Stop{Name="10-meadow",Map=SpatialMap.Meadow,Car=true,Eye=new Vector3(-6,1.2f,2),Aim=new Vector3(-24,.6f,22)},
            new Stop{Name="11-night",Hour=SpatialSkyClock.NightHour,Eye=new Vector3(-9.5f,1.7f,30),Aim=new Vector3(-13,2,45)},
            new Stop{Name="12-rain",Rain=.8,Eye=new Vector3(-335,1.7f,-70),Aim=new Vector3(-318,2.2f,-55)},
            new Stop{Name="13-shops",Eye=new Vector3(-184,1.7f,-150),Aim=new Vector3(-192,1.8f,-157)},
            new Stop{Name="14-towers",Eye=new Vector3(2,1.7f,20),Aim=new Vector3(-13,3.5f,40)},
            new Stop{Name="15-dusk",Hour=SpatialSkyClock.EveningHour,Eye=new Vector3(2,1.7f,-60),Aim=new Vector3(0,3,-20)},
            new Stop{Name="16-night-rain",Hour=SpatialSkyClock.NightHour,Rain=.8,Eye=new Vector3(-184,1.7f,-150),Aim=new Vector3(-192,1.8f,-157)},
        };
        private static readonly string[] Counted={"Draw Calls Count","Batches Count","SetPass Calls Count","Triangles Count","Shadow Casters Count","Used Textures Bytes","Render Textures Bytes","Video Memory Bytes","GC Allocated In Frame"};
        private System.Collections.IEnumerator Tour(string folder,string only)
        {
            Application.runInBackground=true;Directory.CreateDirectory(folder);showDrivingHud=false;int vsync=QualitySettings.vSyncCount;QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            var wanted=only==null?null:new HashSet<string>(only.Split(','));int bad=0,shown=0;SpatialMap? ready=null;
            var recorders=new List<ProfilerRecorder>();foreach(string name in Counted)recorders.Add(ProfilerRecorder.StartNew(name=="GC Allocated In Frame"||name.EndsWith("Bytes",StringComparison.Ordinal)&&name[0]=='V'?ProfilerCategory.Memory:ProfilerCategory.Render,name));
            foreach(var stop in Stops)
            {
                if(wanted!=null&&!wanted.Contains(stop.Name)&&!wanted.Contains(stop.Name.Substring(0,2)))continue;
                if(ready!=stop.Map)
                {
                    spatialMap=stop.Map;ResetPreview();PausePreview();for(int i=0;i<480;i++)StepDrivingForSmoke(false,false,false,0,null,null);
                    PausePreview();Refresh();ready=stop.Map;
                }
                weather.Settle(stop.Rain>0?Weather.Rain:Weather.Clear);if(stop.Rain>0)weather.Set(SpatialWeather.FrontFor(stop.Rain),1,stop.Rain);
                hour=stop.Hour;WeatherJumped();SetHeadlights(WantsLamps);
                cameraMode=stop.Seat?RefinedDrivingHandling.CameraMode.Driver:RefinedDrivingHandling.CameraMode.Chase;cityFixed=!stop.Seat;
                cityEye=stop.Eye;cityAim=stop.Aim;
                if(stop.Car){var turn=Quaternion.LookRotation(new Vector3(DrivingHeading.x,0,DrivingHeading.z));cityEye=DrivingCenter+turn*stop.Eye;cityAim=DrivingCenter+turn*stop.Aim;if(MeadowActive)MeadowSpot();}
                if(stop.Park){var site=Array.Find(SpatialCityParking.Sites,s=>s.Tall);cityEye=site.At(stop.Eye.x,stop.Eye.z,SpatialCityParking.Height(0)+stop.Eye.y);cityAim=site.At(stop.Aim.x,stop.Aim.z,SpatialCityParking.Height(0)+stop.Aim.y);}
                cameraSnap=true;
                // The sky, the exposure and everything that looks back at earlier frames settle.
                for(int i=0;i<150;i++)yield return null;
                double gpu=0,cpu=0;int told=0;float time=0;const int measured=60;
                for(int i=0;i<measured;i++)
                {
                    yield return null;time+=Time.unscaledDeltaTime;FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,frameTimings)>0&&frameTimings[0].gpuFrameTime>0){gpu+=frameTimings[0].gpuFrameTime;cpu+=frameTimings[0].cpuMainThreadFrameTime;told++;}
                }
                yield return new WaitForEndOfFrame();
                var look=RenderCapture.Screen(Path.Combine(folder,stop.Name+".png")).Look;string fault=look.Fault(stop.Hour==SpatialSkyClock.NightHour);shown++;if(fault!=null)bad++;
                var counts=new System.Text.StringBuilder();for(int i=0;i<Counted.Length;i++)if(recorders[i].Valid&&recorders[i].LastValue>0)counts.Append(FormattableString.Invariant($" {Counted[i].Replace(" Count","").Replace(" Bytes"," MB")} {(Counted[i].EndsWith("Bytes",StringComparison.Ordinal)?recorders[i].LastValue/1048576.0:recorders[i].LastValue):F0},"));
                Debug.Log(FormattableString.Invariant($"VECTOR LAB TOUR | {stop.Name} | {(fault==null?"good":"BAD: "+fault)} | {look} | frame ms {time*1000/measured:F2} gpu {gpu/Math.Max(1,told):F2} main {cpu/Math.Max(1,told):F2} |{counts}"));
            }
            foreach(var recorder in recorders)recorder.Dispose();QualitySettings.vSyncCount=vsync;
            Debug.Log(FormattableString.Invariant($"VECTOR LAB TOUR {(bad==0&&shown>0?"PASS":"FAIL")} | {shown} pictures, {bad} bad | {gameSettings.Graphics}, {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}"));
            Application.Quit(bad==0&&shown>0?0:1);
        }
        // Eyes on uneven land stay above it.
        private void MeadowSpot()
        {
            float over=cityEye.y-DrivingCenter.y+.45f,aim=cityAim.y-DrivingCenter.y+.45f;
            cityEye.y=(float)SpatialMeadow.Height(cityEye.x,cityEye.z,out _,out _)+over;cityAim.y=(float)SpatialMeadow.Height(cityAim.x,cityAim.z,out _,out _)+aim;
        }
    }
}
#endif
