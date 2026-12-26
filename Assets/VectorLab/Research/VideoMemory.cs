#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace VectorLab.Research
{
    // The memory of the graphics card. As soon as all programs together want a little more than there is, Windows moves
    // part of the town into the memory of the computer, and every frame takes several times as long until there is room again.
    internal static class VideoMemory
    {
        // HDRP keeps two pictures of the whole screen for path tracing whenever the card could do it. This game never does it.
        // They come back when the size of the screen changes, so this looks again now and then.
        private static readonly List<RenderTexture> idle=new List<RenderTexture>();
        private static float next;private static int looks;
        public static void Spare()
        {
            if(Time.realtimeSinceStartup<next)return;next=Time.realtimeSinceStartup+2;
            idle.RemoveAll(picture=>picture==null);
            if(idle.Count==0&&looks<20)
            {
                looks++;foreach(var picture in Resources.FindObjectsOfTypeAll<RenderTexture>())
                    if(picture.name.StartsWith("PathTracing",StringComparison.Ordinal))idle.Add(picture);
            }
            foreach(var picture in idle)if(picture.IsCreated())picture.Release();
        }

        public struct State{public ulong Budget,Used,Free,Kept;}
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate int AskFor(IntPtr self,ref Guid kind,out IntPtr found);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate int LetGo(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate int Adapter(IntPtr self,uint number,out IntPtr found);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate int About(IntPtr self,IntPtr about);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate int Query(IntPtr self,uint node,int group,out State state);
        [DllImport("dxgi.dll",ExactSpelling=true)]private static extern int CreateDXGIFactory1(ref Guid kind,out IntPtr factory);
        private static T Call<T>(IntPtr self,int number)where T:Delegate=>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self),number*IntPtr.Size));
        private static void Free(IntPtr self){if(self!=IntPtr.Zero)Call<LetGo>(self,2)(self);}
        // Group 0 is the memory of the card, 1 that of the computer.
        private static bool Look(int group,out State state)
        {
            state=default;var factoryKind=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");var cardKind=new Guid("645967a4-1392-4310-a798-8053ce3e93fd");
            if(CreateDXGIFactory1(ref factoryKind,out var factory)<0)return false;var about=Marshal.AllocHGlobal(512);bool known=false;
            try
            {
                var each=Call<Adapter>(factory,12);
                for(uint i=0;!known&&each(factory,i,out var found)>=0;i++)
                {
                    // The one that draws: maker and model stand behind the name of 128 letters.
                    if(Call<About>(found,10)(found,about)>=0&&Marshal.ReadInt32(about,256)==SystemInfo.graphicsDeviceVendorID&&Marshal.ReadInt32(about,260)==SystemInfo.graphicsDeviceID
                        &&Call<AskFor>(found,0)(found,ref cardKind,out var card)>=0){known=Call<Query>(card,14)(card,0,group,out state)>=0;Free(card);}
                    Free(found);
                }
            }
            finally{Marshal.FreeHGlobal(about);Free(factory);}
            return known;
        }
#else
        private static bool Look(int group,out State state){state=default;return false;}
#endif
        // For -vector-memory.
        public static bool Look(out State state)=>Look(0,out state);
        public static ulong Outside=>Look(1,out var state)?state.Used:0;
    }
}
#endif
