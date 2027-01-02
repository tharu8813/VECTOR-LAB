using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_5_3_OR_NEWER
using UnityEngine.Rendering;
#endif

namespace VectorLab.Research
{
    // Picture coordinates and simple shapes for drawn maps.
    public static class MapMesh
    {
        // Coordinates in metres: from above on flat ground, along the wall otherwise.
        public static Vector3 Project(Vector3 p,Vector3 n)=>
            Math.Abs(n.y)>=.6f?new Vector3(p.x,p.z,0):Math.Abs(n.x)>Math.Abs(n.z)?new Vector3(p.z,p.y,0):new Vector3(p.x,p.y,0);
        public static Vector3[] Project(Vector3[] vertices,Vector3[] normals)
        {
            var uv=new Vector3[vertices.Length];
            for(int i=0;i<uv.Length;i++)uv[i]=Project(vertices[i],normals[i]);
            return uv;
        }
        // Direction in which the first coordinate grows; w turns it the right way round.
        public static Vector3 Along(Vector3 n,out float w)
        {
            if(Math.Abs(n.y)>=.6f){w=n.y>0?-1:1;return new Vector3(1,0,0);}
            if(Math.Abs(n.x)>Math.Abs(n.z)){w=n.x>0?-1:1;return new Vector3(0,0,1);}
            w=n.z>0?1:-1;return new Vector3(1,0,0);
        }
        public readonly struct Box
        {
            public readonly Vector3 Center,Size;public readonly float Yaw;
            public Box(Vector3 center,Vector3 size,float yaw=0){Center=center;Size=size;Yaw=yaw;}
        }
        // Boxes without their hidden bottoms, in one mesh.
        public static SpatialDrivingRoadPreset.SurfaceMesh Boxes(IEnumerable<Box> boxes)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
            foreach(var box in boxes)
            {
                double yaw=box.Yaw*Math.PI/180;float s=(float)Math.Sin(yaw),c=(float)Math.Cos(yaw);var h=box.Size*.5f;
                Vector3 V(int x,int y,int z){float a=x*h.x,b=z*h.z;return box.Center+new Vector3(a*c+b*s,y*h.y,-a*s+b*c);}
                void Quad(Vector3 p,Vector3 q,Vector3 r,Vector3 t)
                {
                    var n=Vector3.Cross(q-p,r-p).normalized;int first=vertices.Count;
                    vertices.Add(p);vertices.Add(q);vertices.Add(r);vertices.Add(t);for(int i=0;i<4;i++)normals.Add(n);
                    triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
                }
                Quad(V(-1,1,-1),V(-1,1,1),V(1,1,1),V(1,1,-1));
                Quad(V(-1,-1,-1),V(-1,1,-1),V(1,1,-1),V(1,-1,-1));Quad(V(1,-1,1),V(1,1,1),V(-1,1,1),V(-1,-1,1));
                Quad(V(-1,-1,1),V(-1,1,1),V(-1,1,-1),V(-1,-1,-1));Quad(V(1,-1,-1),V(1,1,-1),V(1,1,1),V(1,-1,1));
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>());
        }
        // Flat cards with their own coordinates, for pictures lying on the ground.
        public static SpatialDrivingRoadPreset.SurfaceMesh Sheets(IEnumerable<Box> sheets)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector3>();var triangles=new List<int>();
            foreach(var sheet in sheets)
            {
                int first=vertices.Count;bool back=sheet.Yaw>90;
                for(int i=0;i<4;i++)
                {
                    int x=i==1||i==2?1:0,z=i>1?1:0;
                    vertices.Add(sheet.Center+new Vector3((x-.5f)*sheet.Size.x,0,(z-.5f)*sheet.Size.z));normals.Add(Vector3.up);
                    uv.Add(new Vector3(x,back?1-z:z,0));
                }
                triangles.AddRange(new[]{first,first+3,first+2,first,first+2,first+1});
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>(),uv.ToArray());
        }
#if UNITY_5_3_OR_NEWER
        public sealed class Packed
        {
            public byte[] Vertices;
            public int VertexCount,Stride;
            public bool Plain,Within,Layered;
            public Bounds Bounds;
            public int[] Triangles;
        }
        // Pure-C# vertex packing and bounds calculation safe to run on background threads.
        public static Packed Pack(SpatialDrivingRoadPreset.SurfaceMesh data)
        {
            var at=data.Vertices;var normals=data.Normals;var uv=data.Uv??Project(at,normals);int n=at.Length;
            bool layered=false,within=true,plain=true;
            foreach(var u in uv){if(u.z!=0){layered=true;within=false;}if(!(u.x>=0&&u.x<=1&&u.y>=0&&u.y<=1))within=false;}
            var ways=System.Buffers.ArrayPool<Vector3>.Shared.Rent(n);
            try
            {
                Vector3 lo=n>0?at[0]:Vector3.zero,hi=lo;
                for(int i=0;i<n;i++)
                {
                    var p=at[i];
                    if(p.x<lo.x)lo.x=p.x;else if(p.x>hi.x)hi.x=p.x;
                    if(p.y<lo.y)lo.y=p.y;else if(p.y>hi.y)hi.y=p.y;
                    if(p.z<lo.z)lo.z=p.z;else if(p.z>hi.z)hi.z=p.z;
                    var q=normals[i];float most=Math.Max(Math.Abs(q.x),Math.Max(Math.Abs(q.y),Math.Abs(q.z)));if(most>1)q=q.normalized;ways[i]=q;
                    plain=plain&&Whole(q.x)&&Whole(q.y)&&Whole(q.z);
                }
                int size=12+(plain?4:8)+4+(within?4:8)+(layered?4:0);
                var all=new byte[n*size];int o=0;
                for(int i=0;i<n;i++)
                {
                    Real(all,ref o,at[i].x);Real(all,ref o,at[i].y);Real(all,ref o,at[i].z);var q=ways[i];
                    if(plain){all[o++]=Byte(q.x);all[o++]=Byte(q.y);all[o++]=Byte(q.z);o++;}
                    else{Short(all,ref o,q.x);Short(all,ref o,q.y);Short(all,ref o,q.z);o+=2;}
                    var t=Along(normals[i],out float w);all[o++]=Byte(t.x);all[o++]=Byte(t.y);all[o++]=Byte(t.z);all[o++]=Byte(w);
                    if(within){Share(all,ref o,uv[i].x);Share(all,ref o,uv[i].y);}else{Real(all,ref o,uv[i].x);Real(all,ref o,uv[i].y);}
                    if(layered)Real(all,ref o,uv[i].z);
                }
                var bounds=new Bounds((lo+hi)*.5f,hi-lo);
                return new Packed{Vertices=all,VertexCount=n,Stride=size,Plain=plain,Within=within,Layered=layered,Bounds=bounds,Triangles=data.High};
            }
            finally{System.Buffers.ArrayPool<Vector3>.Shared.Return(ways);}
        }
        public static void ApplyPacked(Mesh mesh,Packed packed)
        {
            var place=new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3);
            var normal=new VertexAttributeDescriptor(VertexAttribute.Normal,packed.Plain?VertexAttributeFormat.SNorm8:VertexAttributeFormat.SNorm16,4);
            var along=new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4);
            var picture=new VertexAttributeDescriptor(VertexAttribute.TexCoord0,packed.Within?VertexAttributeFormat.UNorm16:VertexAttributeFormat.Float32,packed.Layered?3:2);
            mesh.SetVertexBufferParams(packed.VertexCount,place,normal,along,picture);
            mesh.SetVertexBufferData(packed.Vertices,0,0,packed.Vertices.Length);
            mesh.SetTriangles(packed.Triangles,0,false);
            mesh.bounds=packed.Bounds;
        }
        public static void Dress(Mesh mesh,Vector3[] vertices,Vector3[] normals,Vector3[] uv=null)
        {
            mesh.SetUVs(0,uv??Project(vertices,normals));
            var tangents=new Vector4[normals.Length];
            for(int i=0;i<tangents.Length;i++){var t=Along(normals[i],out float w);tangents[i]=new Vector4(t.x,t.y,t.z,w);}
            mesh.tangents=tangents;
        }
        // The same as above in 24 to 36 bytes for each corner instead of 52: a town has millions of them, and what does not fit
        // on the graphics card is carried there again and again while somebody looks round.
        // Places stay exact. The directions of the picture are along an axis, so eight bits hold them exactly; so do they the normals of most
        // walls, and the others keep sixteen. Coordinates within a picture have a 65535th of it, all others stay exact.
        public static int Fill(Mesh mesh,SpatialDrivingRoadPreset.SurfaceMesh data)
        {
            var at=data.Vertices;var normals=data.Normals;var uv=data.Uv??Project(at,normals);int n=at.Length;
            bool layered=false,within=true,plain=true;
            foreach(var u in uv){if(u.z!=0){layered=true;within=false;}if(!(u.x>=0&&u.x<=1&&u.y>=0&&u.y<=1))within=false;}
            // Reuse staging memory across the thousands of map pieces. Unity copies both buffers synchronously.
            var ways=System.Buffers.ArrayPool<Vector3>.Shared.Rent(n);
            byte[] all=null;
            try
            {
                for(int i=0;i<n;i++)
                {
                    var q=normals[i];float most=Math.Max(Math.Abs(q.x),Math.Max(Math.Abs(q.y),Math.Abs(q.z)));if(most>1)q=q.normalized;ways[i]=q;
                    plain=plain&&Whole(q.x)&&Whole(q.y)&&Whole(q.z);
                }
                int size=12+(plain?4:8)+4+(within?4:8)+(layered?4:0);all=System.Buffers.ArrayPool<byte>.Shared.Rent(n*size);int o=0;
                for(int i=0;i<n;i++)
                {
                    Real(all,ref o,at[i].x);Real(all,ref o,at[i].y);Real(all,ref o,at[i].z);var q=ways[i];
                    if(plain){all[o++]=Byte(q.x);all[o++]=Byte(q.y);all[o++]=Byte(q.z);o++;}
                    else{Short(all,ref o,q.x);Short(all,ref o,q.y);Short(all,ref o,q.z);o+=2;}
                    var t=Along(normals[i],out float w);all[o++]=Byte(t.x);all[o++]=Byte(t.y);all[o++]=Byte(t.z);all[o++]=Byte(w);
                    if(within){Share(all,ref o,uv[i].x);Share(all,ref o,uv[i].y);}else{Real(all,ref o,uv[i].x);Real(all,ref o,uv[i].y);}
                    if(layered)Real(all,ref o,uv[i].z);
                }
                // The layer is a third coordinate, and one attribute has one format: with a layer the coordinates stay whole.
                var place=new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3);
                var normal=new VertexAttributeDescriptor(VertexAttribute.Normal,plain?VertexAttributeFormat.SNorm8:VertexAttributeFormat.SNorm16,4);
                var along=new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm8,4);
                var picture=new VertexAttributeDescriptor(VertexAttribute.TexCoord0,within?VertexAttributeFormat.UNorm16:VertexAttributeFormat.Float32,layered?3:2);
                mesh.SetVertexBufferParams(n,place,normal,along,picture);
                mesh.SetVertexBufferData(all,0,0,n*size);
                mesh.SetTriangles(data.High,0);mesh.RecalculateBounds();return size;
            }
            finally
            {
                System.Buffers.ArrayPool<Vector3>.Shared.Return(ways);
                if(all!=null)System.Buffers.ArrayPool<byte>.Shared.Return(all);
            }
        }
        private static bool Whole(float x)=>Math.Abs(Math.Round(x*127)-x*127)<.02;
        private static byte Byte(float x)=>(byte)(sbyte)Math.Round(Math.Max(-1,Math.Min(1,x))*127);
        private static void Short(byte[] to,ref int o,float x){short v=(short)Math.Round(Math.Max(-1,Math.Min(1,x))*32767);to[o++]=(byte)v;to[o++]=(byte)(v>>8);}
        private static void Share(byte[] to,ref int o,float x){ushort v=(ushort)Math.Round(x*65535);to[o++]=(byte)v;to[o++]=(byte)(v>>8);}
        private static void Real(byte[] to,ref int o,float x){int v=BitConverter.SingleToInt32Bits(x);to[o++]=(byte)v;to[o++]=(byte)(v>>8);to[o++]=(byte)(v>>16);to[o++]=(byte)(v>>24);}
#endif
    }
}
