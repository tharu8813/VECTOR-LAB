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
        private void OnAudioFilterRead(float[] data,int channels)=>Synth?.Fill(data,channels);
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
