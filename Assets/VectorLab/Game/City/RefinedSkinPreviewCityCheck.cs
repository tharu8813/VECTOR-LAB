#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Places of the big city one after the other, with a picture of each and what its frames cost, for comparing two builds:
    //   -vector-menu-check <folder> -vector-city-check <file>
    // Every line of the file is one place, its parts between bars. The town goes on meanwhile, as in the game.
    //   name|eye|x y z|x y z|hour      the eye and what it looks at
    //   name|station|3|1|20 9|1 0      the stop of that number, a room of it, where one stands in it and the way one looks
    //   name|walk|x z|x z              on foot in the street
    public sealed partial class RefinedSkinPreview
    {
        private const string CityCheckFlag="-vector-city-check";
        private System.Collections.IEnumerator CityVisit()
        {
            var args=Environment.GetCommandLineArgs();string folder=args[Array.IndexOf(args,MenuCheckFlag)+1];var lines=File.ReadAllLines(args[Array.IndexOf(args,CityCheckFlag)+1]);while(Travelling)yield return null;
            gameSettings.SetGraphics(GraphicsPreset.High);ApplyMenuSettings();MenuCheckChoose("Map","Seoul");while(Travelling)yield return null;MenuCheckGo("Start");MenuSubmit();while(Travelling)yield return null;
            motion.Still=false;Application.runInBackground=true;Directory.CreateDirectory(folder);menuCheckError=null;showDrivingHud=false;scriptedDrive=true;scriptedThrottle=0;scriptedBrake=1;footOutSince=-99;
            for(float late=Time.unscaledTime+90;(!CityMap||cityLife==null)&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(CityMap&&cityLife!=null,"The city");
            AskFoot();for(float late=Time.unscaledTime+30;(!OnFoot||boardWay!=0)&&Time.unscaledTime<late;)yield return null;MenuCheckRequire(OnFoot,"On foot");if(!OnFoot){Application.Quit(1);yield break;}footScript=(default,false);footCamera.Hold=1e6f;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;string[] what={"Draw Calls Count","SetPass Calls Count","Triangles Count"};var counts=new ProfilerRecorder[what.Length];for(int i=0;i<what.Length;i++)counts[i]=ProfilerRecorder.StartNew(ProfilerCategory.Render,what[i]);
            float[] Numbers(string text)=>Array.ConvertAll(text.Trim().Split(' '),t=>float.Parse(t,CultureInfo.InvariantCulture));
            foreach(string line in lines)
            {
                if(line.Trim()==""||line[0]=='#')continue;var part=line.Split('|');string name=part[0].Trim(),kind=part[1].Trim();cityFixed=false;SetHour(12);string trouble=null;
                try
                {
                    if(kind=="eye")
                    {
                        var e=Numbers(part[2]);var a=Numbers(part[3]);if(part.Length>4)SetHour(Numbers(part[4])[0]);cityEye=new Vector3(e[0],e[1],e[2]);cityAim=new Vector3(a[0],a[1],a[2]);cityFixed=true;
                        // The people and cars are those round the player: they stand below the eye.
                        Appear(new Vector3(e[0],(float)OpenLevel(e[0],e[2]),e[2]),cityAim-cityEye);
                    }
                    else if(kind=="walk"){var e=Numbers(part[2]);var a=Numbers(part[3]);if(part.Length>4)SetHour(Numbers(part[4])[0]);Appear(new Vector3(e[0],(float)OpenLevel(e[0],e[1]),e[1]),new Vector3(a[0],0,a[1]));footCamera.Turn(0,6);}
                    else
                    {
                        int stop=int.Parse(part[2],CultureInfo.InvariantCulture),room=int.Parse(part[3],CultureInfo.InvariantCulture);SpatialCityVenues.Site site=null;int n=0;foreach(var s in SpatialCityVenues.All)if(s.Sunk&&n++==stop){site=s;break;}
                        var r=HouseOf(site).Rooms[room];var at=Numbers(part[4]);var way=Numbers(part[5]);Appear(r.At(at[0],at[1]),r.Turn(new Vector3(way[0],0,way[1])));footCamera.Turn(0,6);
                    }
                }
                catch(Exception e){trouble=e.Message;}
                MenuCheckRequire(trouble==null,name+": "+trouble);if(trouble!=null)continue;cameraSnap=true;for(float end=Time.unscaledTime+(kind=="station"?9:7);Time.unscaledTime<end;)yield return null;
                var markers=FrameMarkers.FromCommandLine();var times=new List<float>();double gpu=0,main=0;int told=0;for(int i=0;i<300;i++)
                {
                    yield return null;markers?.Frame();times.Add(Time.unscaledDeltaTime*1000);FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,frameTimings)>0&&frameTimings[0].gpuFrameTime>0){gpu+=frameTimings[0].gpuFrameTime;main+=frameTimings[0].cpuMainThreadFrameTime-frameTimings[0].cpuMainThreadPresentWaitTime;told++;}
                }
                if(markers!=null){Debug.Log("VECTOR LAB PARTS OF "+name+"\n"+markers.Report());markers.Dispose();}string drawn="";for(int i=0;i<what.Length;i++)drawn+=FormattableString.Invariant($" {what[i].Replace(" Count","")} {(counts[i].Valid?counts[i].LastValue:0)},");double sum=0;foreach(float t in times)sum+=t;times.Sort();
                Debug.Log(FormattableString.Invariant($"VECTOR LAB CITY CHECK | {name} | frame ms {sum/times.Count:F2} p50 {times[times.Count/2]:F2} p95 {times[times.Count*95/100]:F2} gpu {gpu/Math.Max(1,told):F2} main {main/Math.Max(1,told):F2} |{drawn}"));
                yield return MenuCheckPicture(folder,name);
            }
            foreach(var c in counts)c.Dispose();Debug.Log(FormattableString.Invariant($"VECTOR LAB CITY CHECK {(menuCheckError==null?"PASS":"FAIL | "+menuCheckError)} | {gameSettings.Graphics}, {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}"));
            Application.Quit(failed||menuCheckError!=null?1:0);
        }
    }
}
#endif
