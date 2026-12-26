#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace VectorLab.Research
{
    // What lies in the memory of the graphics card, by kind and by name:
    //   -vector-render-frames <seconds> -vector-memory
    internal static class GraphicsMemory
    {
        public static bool Wanted=>Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-memory")>=0;
        private static long Size(Mesh mesh)
        {
            long size=0;for(int i=0;i<mesh.vertexBufferCount;i++)size+=(long)mesh.GetVertexBufferStride(i)*mesh.vertexCount;
            long corners=0;for(int i=0;i<mesh.subMeshCount;i++)corners+=mesh.GetIndexCount(i);
            return size+corners*(mesh.indexFormat==UnityEngine.Rendering.IndexFormat.UInt32?4:2);
        }
        private static long Size(Texture texture)
        {
            long slices=texture is RenderTexture r?r.volumeDepth:texture is Texture2DArray a?a.depth:texture is Texture3D t?t.depth:1;if(texture.dimension==UnityEngine.Rendering.TextureDimension.Cube)slices*=6;
            long size=0;int w=texture.width,h=texture.height;
            void Add(GraphicsFormat format,int samples)
            {
                if(format==GraphicsFormat.None)return;
                for(int mip=0;mip<Math.Max(1,texture.mipmapCount);mip++)size+=GraphicsFormatUtility.ComputeMipmapSize(Math.Max(1,w>>mip),Math.Max(1,h>>mip),format)*slices*samples;
            }
            if(texture is RenderTexture target){if(!target.IsCreated())return 0;Add(target.graphicsFormat,target.antiAliasing);Add(target.depthStencilFormat,target.antiAliasing);}
            else Add(texture.graphicsFormat,1);
            return size;
        }
        public static string Report()
        {
            var text=new StringBuilder("VECTOR LAB MEMORY | graphics card "+SystemInfo.graphicsMemorySize+" MB\n");
            if(VideoMemory.Look(out var card))text.Append(FormattableString.Invariant($"This game uses {card.Used/1048576.0:F0} MB of {card.Budget/1048576.0:F0} MB it may use, and {VideoMemory.Outside/1048576.0:F0} MB of the computer's\n"));
            void Kind(string name,IEnumerable<(string Name,long Size)> things)
            {
                var sums=new Dictionary<string,(long Size,int Count)>();long all=0;int count=0;
                foreach(var (what,size) in things){sums.TryGetValue(what,out var s);sums[what]=(s.Size+size,s.Count+1);all+=size;count++;}
                text.Append(FormattableString.Invariant($"{name} {all/1048576.0:F1} MB in {count}\n"));
                var list=new List<KeyValuePair<string,(long Size,int Count)>>(sums);list.Sort((a,b)=>b.Value.Size.CompareTo(a.Value.Size));
                for(int i=0;i<Math.Min(25,list.Count);i++)text.Append(FormattableString.Invariant($"  {list[i].Value.Size/1048576.0:F1} MB {list[i].Value.Count} x {list[i].Key}\n"));
            }
            var meshes=new List<(string,long)>();foreach(var m in Resources.FindObjectsOfTypeAll<Mesh>())meshes.Add((m.name,Size(m)));
            var pictures=new List<(string,long)>();var targets=new List<(string,long)>();
            foreach(var t in Resources.FindObjectsOfTypeAll<Texture>())(t is RenderTexture?targets:pictures).Add((t.name+" "+t.width+"x"+t.height+" "+t.graphicsFormat,Size(t)));
            Kind("Meshes",meshes);Kind("Pictures",pictures);Kind("Render targets",targets);
            return text.ToString();
        }
    }
}
#endif
