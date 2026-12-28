#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace VectorLab.Research
{
    // Whether the picture depends on where one looks. The eye stays in one place and turns: what is seen in two directions must have
    // the same colour in both pictures, for neither it nor the way to it has changed. Whatever differs was made up from the edge of the
    // picture, from its brightness or from what else is in it.
    //   -vector-render-tour <folder> 80,81,... [-vector-turns "name:bounceLight=Off;other:@knob=1"]
    public sealed partial class RefinedSkinPreview
    {
        private static readonly Vector2[] TurnWays={new Vector2(0,0),new Vector2(-36,0),new Vector2(-24,0),new Vector2(-12,0),new Vector2(12,0),new Vector2(24,0),new Vector2(36,0),new Vector2(0,-16),new Vector2(0,16),new Vector2(0,0)};
        private sealed class Turned{public float[] Bright;public int Wide,High;public Quaternion Way;public float Slope,Shape,Middle,Eyes;}
        private System.Collections.IEnumerator LookTurned(string name,string folder)
        {
            yield return TurnOnce(name,"as it is",folder);
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-turns");if(at<0||at+1>=args.Length)yield break;
            foreach(string trial in args[at+1].Split(';'))
            {
                int colon=trial.IndexOf(':');var undo=TryPicture(trial.Substring(colon+1));
                ApplyPicture();QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;yield return TurnOnce(name,trial.Substring(0,colon),null);
                for(int i=undo.Count-1;i>=0;i--)undo[i]();ApplyPicture();QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;
            }
        }
        private System.Collections.IEnumerator TurnOnce(string name,string called,string folder)
        {
            var eye=cityEye;var home=cityAim;var ahead=Quaternion.LookRotation(cityAim-cityEye);var all=new List<Turned>();
            var small=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){useMipMap=true,autoGenerateMips=false};var end=new WaitForEndOfFrame();
            foreach(var way in TurnWays)
            {
                var angles=ahead.eulerAngles;cityAim=eye+Quaternion.Euler(angles.x-way.y,angles.y+way.x,0)*Vector3.forward*20;
                for(int i=0;i<(all.Count==0?60:40);i++)yield return null;
                yield return end;ScreenCapture.CaptureScreenshotIntoRenderTexture(small);small.GenerateMips();
                var asked=UnityEngine.Rendering.AsyncGPUReadback.Request(small,3,TextureFormat.RGBA32);asked.WaitForCompletion();if(asked.hasError)continue;
                var seen=asked.GetData<Color32>();int w=asked.width,h=asked.height;var one=new Turned{Bright=new float[w*h],Wide=w,High=h,Way=drivingCamera.transform.rotation,Slope=Mathf.Tan(drivingCamera.fieldOfView*.5f*Mathf.Deg2Rad),Shape=drivingCamera.aspect};
                double sum=0,weights=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    // What comes back begins at the top or at the bottom, as the graphics system likes it.
                    int row=SystemInfo.graphicsUVStartsAtTop?h-1-y:y;var c=seen[row*w+x];float b=(.2126f*c.r+.7152f*c.g+.0722f*c.b)/255;one.Bright[y*w+x]=b;
                    float u=(x+.5f)/w*2-1,v=(y+.5f)/h*2-1,weight=Mathf.Exp(-2*(u*u+v*v));sum+=weight*b;weights+=weight;
                }
                one.Middle=(float)(sum/weights);var pupil=new EyeAdaptation();pupil.Look(one.Middle,0);for(int i=0;i<4000;i++)pupil.Step(.05f);one.Eyes=pupil.Offset;
                if(folder!=null&&all.Count<TurnWays.Length-1)RenderCapture.Screen(Path.Combine(folder,FormattableString.Invariant($"{name}_{way.x:+00;-00;00}_{way.y:+00;-00;00}.png")));
                all.Add(one);
            }
            small.Release();Destroy(small);cityAim=home;if(all.Count<TurnWays.Length)yield break;
            // Each turned picture against the one straight ahead, in shares of its brightness: over all of it, and spot by spot once that is taken out.
            var first=all[0];var text=new System.Text.StringBuilder();double total=0,local=0;int parts=0;
            for(int k=1;k<all.Count;k++)
            {
                var other=all[k];var ratios=new List<float>();
                for(int y=2;y<first.High-2;y++)for(int x=2;x<first.Wide-2;x++)
                {
                    float a=first.Bright[y*first.Wide+x];if(a<.03f||a>.97f)continue;
                    var way=first.Way*new Vector3(((x+.5f)/first.Wide*2-1)*first.Slope*first.Shape,((y+.5f)/first.High*2-1)*first.Slope,1);way=Quaternion.Inverse(other.Way)*way;if(way.z<=0)continue;
                    float u=(way.x/way.z/other.Slope/other.Shape+1)*.5f*other.Wide-.5f,v=(way.y/way.z/other.Slope+1)*.5f*other.High-.5f;int i=Mathf.FloorToInt(u),j=Mathf.FloorToInt(v);if(i<2||j<2||i>other.Wide-4||j>other.High-4)continue;
                    float Near(int n)=>Mathf.Lerp(other.Bright[(j+n)*other.Wide+i],other.Bright[(j+n)*other.Wide+i+1],u-i);
                    // Only where the picture is even: edges fall on other points of the screen.
                    float l=first.Bright[y*first.Wide+x-1],r=first.Bright[y*first.Wide+x+1],o=first.Bright[(y+1)*first.Wide+x],d=first.Bright[(y-1)*first.Wide+x];if(Mathf.Abs(l-a)+Mathf.Abs(r-a)+Mathf.Abs(o-a)+Mathf.Abs(d-a)>a*.16f)continue;
                    ratios.Add(Mathf.Lerp(Near(0),Near(1),v-j)/a-1);
                }
                if(ratios.Count<50){text.Append(" -");continue;}
                ratios.Sort();float middle=ratios[ratios.Count/2],low=ratios[ratios.Count/20],high=ratios[ratios.Count*19/20];
                text.Append(FormattableString.Invariant($"\n    {TurnWays[k].x,4:F0} {TurnWays[k].y,4:F0}: all {middle*100,6:F1} %, spots {low*100,6:F1} to {high*100,6:F1} %, bright {other.Middle:F3}, eye would go {other.Eyes:F2}"));
                if(k<all.Count-1){total+=Math.Abs(middle);local+=high-low;parts++;}
            }
            Debug.Log(FormattableString.Invariant($"VECTOR LAB TURNS | {name} | {called} | all {total/Math.Max(1,parts)*100:F2} % | spots {local/Math.Max(1,parts)*100:F2} % | straight ahead bright {first.Middle:F3} eye {first.Eyes:F2}")+text);
        }
    }
}
#endif
