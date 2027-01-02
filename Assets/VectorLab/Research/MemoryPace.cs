#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace VectorLab.Research
{
    // Prefer collecting in menus or when stationary. Bound growth during long drives.
    //   -vector-memory-engine leaves all of it to the engine.
    internal static class MemoryPace
    {
        private static readonly bool off=Application.isEditor||Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-memory-engine")>=0;
        // Of 16 GB these are 1.3 GB; standing still is a good moment once a third of it is used.
        private static readonly long Room=(long)Mathf.Clamp(SystemInfo.systemMemorySize/12f,256,1536)<<20;
        private const float Rests=1.5f;
        private static int nextCheck;
        private static bool ours;private static long after;private static float still;
        public static int Rounds{get;private set;}public static double LongestMs{get;private set;}
        // Once a frame. Driving: a map is there and time goes on in it; speed is that of the car or of whoever walks, m/s.
        public static void Step(bool driving,float speed,float dt)
        {
            if(off)return;
            if(driving!=ours)
            {
                // Leaving for the menu or a pause: the picture stands anyway.
                if(!driving&&Grown>Room/8)Clear();
                nextCheck=0;ours=driving;GarbageCollector.GCMode=driving?GarbageCollector.Mode.Manual:GarbageCollector.Mode.Enabled;after=GC.GetTotalMemory(false);still=0;
            }
            if(!ours)return;
            still=speed<.2f?still+dt:0;
            // Growth is measured in hundreds of MB. Avoid querying the entire
            // managed heap on every rendered frame.
            if(nextCheck-->0)return;
            nextCheck=15;
            long grown=Grown;
            if(grown>Room||grown>Room/3&&still>Rests)Clear();
        }
        private static long Grown=>GC.GetTotalMemory(false)-after;
        private static void Clear()
        {
            long from=System.Diagnostics.Stopwatch.GetTimestamp();GC.Collect();after=GC.GetTotalMemory(false);Rounds++;still=0;
            LongestMs=Math.Max(LongestMs,(System.Diagnostics.Stopwatch.GetTimestamp()-from)*1000.0/System.Diagnostics.Stopwatch.Frequency);
        }
        public static string Report()=>FormattableString.Invariant($"ours {ours}, room {Room>>20} MB, held {after>>20} MB and {Grown>>20} MB since, cleared {Rounds} times, longest {LongestMs:F0} ms");
    }
}
#endif
