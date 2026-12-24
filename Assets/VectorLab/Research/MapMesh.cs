using System;
using System.Collections.Generic;
using UnityEngine;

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
#endif
    }
}
