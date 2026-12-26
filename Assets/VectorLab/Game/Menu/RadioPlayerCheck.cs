#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // With -vector-radio-check <file.wav>: every known station at once in the packaged game, then what arrived. Needs the internet.
    internal sealed class RadioPlayerCheck : MonoBehaviour
    {
        private const float Seconds=25;private const int Block=1024,Rate=48000;
        private RadioStream[] streams;private readonly float[] left=new float[Block],right=new float[Block];
        private float[] kept;private int used;private double[] sum,first;private long[] heard;private int[] gaps;private long blocks;private float began;private string path;
        [RuntimeInitializeOnLoadMethod]
        private static void Look()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-radio-check");if(at<0||at+1>=args.Length)return;
            var made=new GameObject("Radio check").AddComponent<RadioPlayerCheck>();made.path=args[at+1];DontDestroyOnLoad(made.gameObject);
        }
        private void Start()
        {
            int n=CarRadio.Known.Length;streams=new RadioStream[n];sum=new double[n];first=new double[n];heard=new long[n];gaps=new int[n];kept=new float[Rate*2*2*n];
            for(int i=0;i<n;i++)streams[i]=new RadioStream(CarRadio.Known[i].Address);began=Time.realtimeSinceStartup;
        }
        private void Update()
        {
            float now=Time.realtimeSinceStartup-began;
            for(;blocks<(long)(now*Rate/Block);blocks++)
                for(int i=0;i<streams.Length;i++)
                {
                    if(!streams[i].Read(left,right,Block,Rate)){if(heard[i]>0)gaps[i]++;continue;}
                    if(heard[i]==0)first[i]=now;heard[i]+=Block;
                    for(int k=0;k<Block;k++)
                    {
                        sum[i]+=left[k]*left[k];
                        // Two seconds of each, one after another.
                        long at=heard[i]-Block+k-Rate*3;if(at>=0&&at<Rate*2){int to=(int)(i*Rate*2+at)*2;kept[to]=left[k];kept[to+1]=right[k];used=Math.Max(used,to+2);}
                    }
                }
            if(now<Seconds)return;
            int good=0;string all="";
            for(int i=0;i<streams.Length;i++)
            {
                double loud=Math.Sqrt(sum[i]/Math.Max(1,heard[i]));if(heard[i]>Rate*10&&loud>.002)good++;
                all+=FormattableString.Invariant($"\n{CarRadio.Known[i].English}: {streams[i].Now} after {first[i]:F1} s, {heard[i]/(double)Rate:F1} s, gaps {gaps[i]}, loudness {loud:F3} {streams[i].Trouble}");streams[i].Dispose();
            }
            if(used>0)System.IO.File.WriteAllBytes(path,WaveFile.Encode(kept,used,2,Rate));
            Debug.Log("VECTOR LAB RADIO CHECK | "+good+" of "+streams.Length+all);enabled=false;Application.Quit(good>0?0:1);
        }
    }
}
#endif
