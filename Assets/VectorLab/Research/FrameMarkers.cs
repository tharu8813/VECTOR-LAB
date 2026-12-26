#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace VectorLab.Research
{
    // Where the time of measured frames goes, by the engine's own markers:
    //   -vector-render-frames <seconds> -vector-markers
    // A development build knows nearly all markers, a release build only some.
    internal sealed class FrameMarkers:IDisposable
    {
        private sealed class Marker{public string Name;public ProfilerRecorder Cpu,Gpu;public double CpuMs,GpuMs,Most,Calls;}
        private readonly List<Marker> markers=new List<Marker>();
        private int frames;
        public static FrameMarkers FromCommandLine()=>Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-markers")>=0?new FrameMarkers():null;
        private FrameMarkers()
        {
            var all=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(all);
            foreach(var handle in all)
            {
                var about=ProfilerRecorderHandle.GetDescription(handle);if(about.UnitType!=ProfilerMarkerDataUnit.TimeNanoseconds)continue;
                var marker=new Marker{Name=about.Name,Cpu=new ProfilerRecorder(handle,1,ProfilerRecorderOptions.WrapAroundWhenCapacityReached|ProfilerRecorderOptions.SumAllSamplesInFrame|ProfilerRecorderOptions.StartImmediately)};
                if((about.Flags&MarkerFlags.SampleGPU)!=0)
                    marker.Gpu=new ProfilerRecorder(handle,1,ProfilerRecorderOptions.WrapAroundWhenCapacityReached|ProfilerRecorderOptions.SumAllSamplesInFrame|ProfilerRecorderOptions.StartImmediately|ProfilerRecorderOptions.GpuRecorder);
                markers.Add(marker);
            }
        }
        public void Frame()
        {
            frames++;
            foreach(var m in markers)
            {
                if(m.Cpu.Valid&&m.Cpu.Count>0){var s=m.Cpu.GetSample(0);double ms=s.Value*1e-6;m.CpuMs+=ms;m.Calls+=s.Count;if(ms>m.Most)m.Most=ms;}
                if(m.Gpu.Valid&&m.Gpu.Count>0)m.GpuMs+=m.Gpu.GetSample(0).Value*1e-6;
            }
        }
        public string Report()
        {
            var text=new StringBuilder("VECTOR LAB MARKERS | "+markers.Count+" markers, "+frames+" frames | mean ms, most ms, calls\n");double n=Math.Max(1,frames);
            markers.Sort((a,b)=>b.CpuMs.CompareTo(a.CpuMs));
            foreach(var m in markers)if(m.CpuMs/n>.01)text.Append(FormattableString.Invariant($"CPU {m.CpuMs/n:F3} {m.Most:F2} {m.Calls/n:F1} {m.Name}\n"));
            markers.Sort((a,b)=>b.GpuMs.CompareTo(a.GpuMs));
            foreach(var m in markers)if(m.GpuMs/n>.005)text.Append(FormattableString.Invariant($"GPU {m.GpuMs/n:F3} {m.Name}\n"));
            return text.ToString();
        }
        public void Dispose(){foreach(var m in markers){m.Cpu.Dispose();if(m.Gpu.Valid)m.Gpu.Dispose();}markers.Clear();}
    }
}
#endif
