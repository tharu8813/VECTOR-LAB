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
        public static void Dress(Mesh mesh,Vector3[] vertices,Vector3[] normals,Vector3[] uv=null)
        {
            mesh.SetUVs(0,uv??Project(vertices,normals));
            var tangents=new Vector4[normals.Length];
            for(int i=0;i<tangents.Length;i++){var t=Along(normals[i],out float w);tangents[i]=new Vector4(t.x,t.y,t.z,w);}
            mesh.tangents=tangents;
        }
        private struct Corner{public Vector3 At;public short Nx,Ny,Nz,Nw,Tx,Ty,Tz,Tw;public Vector2 Uv;}
        private struct LayeredCorner{public Corner Corner;public float Layer;}
        // The same as above in 36 bytes for each corner instead of 52: a town has twelve million of them.
        // Directions have 16 bits, more than the picture keeps of them. Places and picture coordinates stay exact.
        public static void Fill(Mesh mesh,SpatialDrivingRoadPreset.SurfaceMesh data)
        {
            var at=data.Vertices;var normals=data.Normals;var uv=data.Uv??Project(at,normals);int n=at.Length;
            bool layered=false;foreach(var u in uv)if(u.z!=0){layered=true;break;}
            short Short(float x)=>(short)Math.Round(Math.Max(-1,Math.Min(1,x))*32767);
            Corner Make(int i)
            {
                var q=normals[i];float most=Math.Max(Math.Abs(q.x),Math.Max(Math.Abs(q.y),Math.Abs(q.z)));if(most>1)q=q.normalized;var t=Along(normals[i],out float w);
                return new Corner{At=at[i],Nx=Short(q.x),Ny=Short(q.y),Nz=Short(q.z),Tx=Short(t.x),Ty=Short(t.y),Tz=Short(t.z),Tw=Short(w),Uv=new Vector2(uv[i].x,uv[i].y)};
            }
            mesh.SetVertexBufferParams(n,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm16,4),
                new VertexAttributeDescriptor(VertexAttribute.Tangent,VertexAttributeFormat.SNorm16,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,layered?3:2));
            if(layered){var all=new LayeredCorner[n];for(int i=0;i<n;i++)all[i]=new LayeredCorner{Corner=Make(i),Layer=uv[i].z};mesh.SetVertexBufferData(all,0,0,n);}
            else{var all=new Corner[n];for(int i=0;i<n;i++)all[i]=Make(i);mesh.SetVertexBufferData(all,0,0,n);}
            mesh.SetTriangles(data.High,0);mesh.RecalculateBounds();
        }
#endif
    }
}
