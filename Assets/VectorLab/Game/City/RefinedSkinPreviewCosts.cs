#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VectorLab.Research
{
    // What each part of the picture costs, in one run at one place, so that the runs of a game do not differ:
    //   -vector-render-tour <folder> 75 -vector-costs "no shadows:shadows=Off;prepass:@prepass=1"
    // A name alone is an option of the picture, one with @ a value of PictureTrials. Before and after every trial the
    // picture as it is gets measured again, and the trial is held against the mean of the two.
    public sealed partial class RefinedSkinPreview
    {
        private static string CostsAsked(){var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-costs");return at>=0&&at+1<args.Length?args[at+1]:null;}
        private static readonly float[] CostWays={0,135,225};
        private readonly double[] costSums=new double[4];
        // The middle half of the frames of each way: a hitch of the computer counts for nothing.
        private static double Middle(List<double> all)
        {
            if(all.Count==0)return 0;all.Sort();int cut=all.Count/4;double sum=0;for(int i=cut;i<all.Count-cut;i++)sum+=all[i];return sum/(all.Count-2*cut);
        }
        private System.Collections.IEnumerator MeasureCost()
        {
            Array.Clear(costSums,0,4);var eye=cityEye;var way=cityAim-cityEye;
            foreach(float turn in CostWays)
            {
                cityAim=eye+Quaternion.Euler(0,turn,0)*way;for(int i=0;i<14;i++)yield return null;
                var all=new[]{new List<double>(),new List<double>(),new List<double>(),new List<double>()};
                for(int i=0;i<28;i++)
                {
                    yield return null;all[0].Add(Time.unscaledDeltaTime*1000);FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,frameTimings)>0&&frameTimings[0].gpuFrameTime>0){all[1].Add(frameTimings[0].gpuFrameTime);all[2].Add(frameTimings[0].cpuMainThreadFrameTime-frameTimings[0].cpuMainThreadPresentWaitTime);all[3].Add(frameTimings[0].cpuRenderThreadFrameTime);}
                }
                for(int i=0;i<4;i++)costSums[i]+=Middle(all[i])/CostWays.Length;
            }
            cityAim=eye+way;
        }
        // Other choices of the picture and other trial values for a while: name=value,@knob=value. What comes back takes them away again.
        private List<Action> TryPicture(string parts)
        {
            var undo=new List<Action>();
            foreach(string part in parts.Split(','))
            {
                int at=part.IndexOf('=');if(at<=0)continue;string key=part.Substring(0,at),text=part.Substring(at+1);
                if(key[0]=='@'){string knob=key.Substring(1);PictureTrials.Try(knob,float.Parse(text,CultureInfo.InvariantCulture));undo.Add(()=>PictureTrials.Try(knob,null));continue;}
                var own=typeof(Game.Menu.GraphicsOptions).GetField(char.ToUpperInvariant(key[0])+key.Substring(1));object was=own.GetValue(gameSettings.Picture);
                object value=own.FieldType==typeof(bool)?(object)(text=="true"):own.FieldType.IsEnum?Enum.Parse(own.FieldType,text):float.Parse(text,CultureInfo.InvariantCulture);
                own.SetValue(gameSettings.Picture,value);undo.Add(()=>own.SetValue(gameSettings.Picture,was));
            }
            return undo;
        }
        private System.Collections.IEnumerator CompareCosts(string name,string trials)
        {
            yield return MeasureCost();yield return MeasureCost();var before=(double[])costSums.Clone();
            foreach(string trial in trials.Split(';'))
            {
                int colon=trial.IndexOf(':');if(colon<=0)continue;string called=trial.Substring(0,colon);var saved=new List<double>[4];for(int i=0;i<4;i++)saved[i]=new List<double>();double moved=0,basis=0;
                for(int turn=0;turn<3;turn++)
                {
                    var undo=TryPicture(trial.Substring(colon+1));
                    ApplyPicture();QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;for(int i=0;i<24;i++)yield return null;
                    yield return MeasureCost();var with=(double[])costSums.Clone();
                    for(int i=undo.Count-1;i>=0;i--)undo[i]();ApplyPicture();QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;for(int i=0;i<24;i++)yield return null;
                    yield return MeasureCost();var after=(double[])costSums.Clone();
                    for(int i=0;i<4;i++)saved[i].Add((before[i]+after[i])/2-with[i]);moved=Math.Max(moved,Math.Abs(before[1]-after[1]));basis+=(before[1]+after[1])/6;before=after;
                }
                string each=FormattableString.Invariant($"{saved[1][0]:F2} {saved[1][1]:F2} {saved[1][2]:F2}");foreach(var list in saved)list.Sort();
                Debug.Log(FormattableString.Invariant($"VECTOR LAB COST | {name} | {called} | of gpu {basis:F2} saves {saved[1][1]:F2} (each {each}, as it is moved by {moved:F2}) | frame {saved[0][1]:F2} | main {saved[2][1]:F2} | render {saved[3][1]:F2}"));
            }
        }
    }
}
#endif
