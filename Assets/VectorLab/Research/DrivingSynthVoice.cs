#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Feeds the synthesizer to the sound source on the same object.
    internal sealed class DrivingSynthVoice : MonoBehaviour
    {
        public DrivingSynth Synth { get; private set; }
        private void Awake()=>Synth=new DrivingSynth(AudioSettings.outputSampleRate);
        private long spent,asked;
        private void OnAudioFilterRead(float[] data,int channels)
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();Synth?.Fill(data,channels);
            System.Threading.Interlocked.Add(ref spent,System.Diagnostics.Stopwatch.GetTimestamp()-start);System.Threading.Interlocked.Add(ref asked,data.Length/Math.Max(1,channels));
        }
        // Percent of one core since the last call.
        public double Cost()
        {
            long ticks=System.Threading.Interlocked.Exchange(ref spent,0),frames=System.Threading.Interlocked.Exchange(ref asked,0);
            return frames==0?0:100.0*ticks/System.Diagnostics.Stopwatch.Frequency*AudioSettings.outputSampleRate/frames;
        }
    }
    // Keeps what the listener hears, for checking the packaged player.
    internal sealed class DrivingSoundRecorder : MonoBehaviour
    {
        private float[] kept;
        private volatile int used;
        public int Channels { get; private set; }=2;
        public int Rate { get; private set; }
        public int Samples=>used;
        public void Begin(float seconds){Rate=AudioSettings.outputSampleRate;used=0;kept=new float[(int)(seconds*Rate)*8];}
        private void OnAudioFilterRead(float[] data,int channels)
        {
            if(kept==null)return;
            Channels=channels;int n=Math.Min(data.Length,kept.Length-used);
            if(n>0){Array.Copy(data,0,kept,used,n);used+=n;}
        }
        public float Peak(){float peak=0;for(int i=0;i<used;i++)peak=Math.Max(peak,Math.Abs(kept[i]));return peak;}
        public void Save(string path)=>System.IO.File.WriteAllBytes(path,WaveFile.Encode(kept,used,Channels,Rate));
    }
}
#endif
