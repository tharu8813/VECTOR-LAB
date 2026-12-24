using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Grass blades of the meadow, drawing only. A patch always grows the
    // same blades, so patches can come and go around the car.
    public static class SpatialMeadowGrass
    {
        public const int PatchSize=8,Tufts=620,Blades=5;
        // Bare strip beside the dirt road, and the tallest blade.
        public const float RoadMargin=.3f,MaxHeight=.27f;
        public static int PatchOf(double v)=>(int)Math.Floor(v/PatchSize);
        public static void Fill(int patchX,int patchZ,List<Vector3> vertices,List<Vector3> normals,List<int> triangles,List<Vector3> uv=null)
        {
            vertices.Clear();normals.Clear();triangles.Clear();uv?.Clear();
            uint state=unchecked((uint)patchX*73856093u^(uint)patchZ*19349663u^20261224u);
            float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
            for(int i=0;i<12;i++)Next();
            for(int i=0;i<Tufts;i++)
            {
                float x=(patchX+Next())*PatchSize,z=(patchZ+Next())*PatchSize,size=Next(),turn=Next()*6.2831853f;
                if(Math.Abs(x)>SpatialMeadow.HalfSize||Math.Abs(z)>SpatialMeadow.HalfSize)continue;
                float road=(float)Math.Abs(x-SpatialMeadow.RoadX(z,out _))-SpatialMeadow.RoadHalfWidth-RoadMargin;
                if(road<.2f)continue;
                float y=(float)SpatialMeadow.Height(x,z,out double dx,out double dz);
                // Short beside the road, uneven everywhere else.
                float height=MaxHeight*(.4f+.6f*size)*Math.Min(1,.4f+road*.3f);
                var normal=new Vector3((float)-dx,1,(float)-dz).normalized;
                for(int b=0;b<Blades;b++)
                {
                    float a=turn+b*(6.2831853f/Blades),c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                    var root=new Vector3(x+c*.05f,y-.06f,z+s*.05f);var side=new Vector3(-s*.011f,0,c*.011f);
                    int first=vertices.Count;
                    vertices.Add(root-side);vertices.Add(root+side);
                    vertices.Add(new Vector3(x+c*(.05f+height*.4f),y+height*(1-.12f*b),z+s*(.05f+height*.4f)));
                    // Lit like the ground, so a meadow of blades does not flicker.
                    normals.Add(normal);normals.Add(normal);normals.Add(normal);
                    // Dry and fresh tufts, dark at the root.
                    if(uv!=null){float dry=(size*7.3f+b*.13f)%1;uv.Add(new Vector3(dry,0,0));uv.Add(new Vector3(dry,0,0));uv.Add(new Vector3(dry,1,0));}
                    // Visible from both sides.
                    triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
                    triangles.Add(first);triangles.Add(first+2);triangles.Add(first+1);
                }
            }
        }
    }
#if UNITY_5_3_OR_NEWER
    // Keeps a square of grass patches around the car. Each patch position
    // has a fixed slot, so moving on only refills the slots left behind.
    public sealed class SpatialMeadowGrassView
    {
        public const int Radius=5,RefillsPerFrame=3;
        private const int Most=2*Radius+1;
        // How many patches around the car's own; -1 is no grass at all.
        private int reach,side;
        private readonly Mesh[] meshes=new Mesh[Most*Most];
        private readonly Vector2Int[] patches=new Vector2Int[Most*Most];
        private readonly bool[] filled=new bool[Most*Most];
        private readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>(),uv=new List<Vector3>();
        private readonly List<int> triangles=new List<int>();
        public SpatialMeadowGrassView(Transform parent,Material material,int patches=Radius)
        {
            reach=Mathf.Clamp(patches,-1,Radius);side=2*reach+1;
            for(int i=0;i<meshes.Length;i++)
            {
                meshes[i]=new Mesh{name="Meadow grass"};meshes[i].MarkDynamic();
                var patch=new GameObject("Meadow grass (visual only)");patch.transform.SetParent(parent,false);
                patch.AddComponent<MeshFilter>().sharedMesh=meshes[i];
                var renderer=patch.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        public void SetReach(int patches)
        {
            patches=Mathf.Clamp(patches,-1,Radius);
            if(patches==reach)return;
            // Slots depend on the size of the square, so all are filled anew.
            reach=patches;side=2*reach+1;
            for(int i=0;i<meshes.Length;i++){meshes[i].Clear();filled[i]=false;}
        }
        private int Slot(int patch)=>((patch%side)+side)%side;
        // Returns the patches still missing.
        public int Follow(Vector3 center,bool all)
        {
            int px=SpatialMeadowGrass.PatchOf(center.x),pz=SpatialMeadowGrass.PatchOf(center.z),left=all?int.MaxValue:RefillsPerFrame,missing=0;
            // Nearest rings first.
            for(int ring=0;ring<=reach;ring++)
            for(int z=-ring;z<=ring;z++)
            for(int x=-ring;x<=ring;x++)
            {
                if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))!=ring)continue;
                var patch=new Vector2Int(px+x,pz+z);int slot=Slot(patch.y)*side+Slot(patch.x);
                if(filled[slot]&&patches[slot]==patch)continue;
                if(left--<=0){missing++;continue;}
                SpatialMeadowGrass.Fill(patch.x,patch.y,vertices,normals,triangles,uv);
                var mesh=meshes[slot];mesh.Clear();
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
                patches[slot]=patch;filled[slot]=true;
            }
            return missing;
        }
        // The objects go with their parent.
        public void Release(){foreach(var mesh in meshes)if(mesh!=null)UnityEngine.Object.Destroy(mesh);}
    }
#endif
}
