using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Grass blades of the meadow, drawing only. A patch always grows the
    // same blades, so patches can come and go around the car.
    public static class SpatialMeadowGrass
    {
        public const int PatchSize=8,Tufts=1250,Blades=6;
        // Bare strip beside the dirt road, and the tallest blade.
        public const float RoadMargin=.3f,MaxHeight=.36f;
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
                float lush=Lush(x,z),height=Math.Max(.09f,MaxHeight*(.34f+.30f*size+.36f*lush)*Math.Min(1,.4f+road*.3f)),wide=.0095f+.0045f*lush;
                var normal=new Vector3((float)-dx,1,(float)-dz).normalized;
                for(int b=0;b<Blades;b++)
                {
                    float a=turn+b*(6.2831853f/Blades),c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                    var root=new Vector3(x+c*.05f,y-.06f,z+s*.05f);var side=new Vector3(-s*wide,0,c*wide);
                    int first=vertices.Count;
                    vertices.Add(root-side);vertices.Add(root+side);
                    vertices.Add(new Vector3(x+c*(.05f+height*.4f),y+height*(1-.12f*b),z+s*(.05f+height*.4f)));
                    // Lit like the ground, so a meadow of blades does not flicker.
                    normals.Add(normal);normals.Add(normal);normals.Add(normal);
                    // Dry and fresh tufts, dark at the root.
                    if(uv!=null){float dry=.90f*Math.Min(.99f,Math.Max(.01f,(size*7.3f+b*.13f)%1*.75f+.25f*(1-lush)));uv.Add(new Vector3(dry,0,0));uv.Add(new Vector3(dry,0,0));uv.Add(new Vector3(dry,1,0));}
                    // Visible from both sides.
                    triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
                    triangles.Add(first);triangles.Add(first+2);triangles.Add(first+1);
                }
            }
        }
        // Where the grass stands high, 0 to 1, in patches of a few metres.
        private static float Lush(float x,float z)
        {
            double a=Math.Sin(x*.31+1.7*Math.Sin(z*.13))+Math.Sin(z*.37+1.3*Math.Sin(x*.17)),b=Math.Sin(x*1.13+z*.71)+Math.Sin(z*1.31-x*.59);return (float)Math.Min(1,Math.Max(0,.38+.26*a+.13*b));
        }
        // Flowers and ears of grass between the blades: a stem and a small head. Colours lie at the right side of the picture.
        public static void Bloom(int patchX,int patchZ,List<Vector3> vertices,List<Vector3> normals,List<int> triangles,List<Vector3> uv)
        {
            uint state=unchecked((uint)patchX*19349663u^(uint)patchZ*83492791u^977u);float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
            for(int i=0;i<12;i++)Next();
            void Leaf(Vector3 a,Vector3 b,Vector3 c,Vector3 n,float u,float va,float vc)
            {int f=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);for(int k=0;k<3;k++)normals.Add(n);uv.Add(new Vector3(u,va,0));uv.Add(new Vector3(u,va,0));uv.Add(new Vector3(u,vc,0));triangles.Add(f);triangles.Add(f+1);triangles.Add(f+2);triangles.Add(f);triangles.Add(f+2);triangles.Add(f+1);}
            for(int i=0;i<95;i++)
            {
                float x=(patchX+Next())*PatchSize,z=(patchZ+Next())*PatchSize,size=Next(),turn=Next()*6.2831853f,pick=Next(),lean=Next();
                if(Math.Abs(x)>SpatialMeadow.HalfSize||Math.Abs(z)>SpatialMeadow.HalfSize||Math.Abs(x-SpatialMeadow.RoadX(z,out _))<SpatialMeadow.RoadHalfWidth+RoadMargin+.4)continue;
                // Every kind keeps to its own places.
                float where=.5f+.5f*(float)Math.Sin(x*.21+3*Math.Sin(z*.11)),lush=Lush(x,z);int kind=where>.72f?pick<.6f?0:3:where<.26f?pick<.55f?1:3:pick<.10f?2:3;if(kind==3&&pick>.62f+.3f*lush)continue;
                float y=(float)SpatialMeadow.Height(x,z,out double dx,out double dz),high=kind==3?.30f+.28f*size+.12f*lush:kind==1?.10f+.10f*size:.16f+.18f*size;var normal=new Vector3((float)-dx,1,(float)-dz).normalized;
                float c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);var top=new Vector3(x+c*high*.22f*lean,y+high,z+s*high*.22f*lean);var root=new Vector3(x,y-.05f,z);var side=new Vector3(-s*.0028f,0,c*.0028f);
                Leaf(root-side,root+side,top,normal,kind==3?.80f:.12f,.3f,1);
                if(kind==3)
                {
                    // An ear: slim, bent over.
                    var end=top+new Vector3(c*.05f,-.012f,s*.05f);for(int k=0;k<2;k++){var w=k==0?new Vector3(-s*.006f,0,c*.006f):Vector3.up*.006f;Leaf(top-w,top+w,end,normal,.88f,.7f,1);Leaf(top-w-(end-top)*.35f,top+w-(end-top)*.35f,top+(end-top)*.5f,normal,.88f,.7f,1);}
                    continue;
                }
                float r=(kind==1?.011f:.016f)*(.8f+.5f*size),column=kind==0?.985f:kind==1?.955f:.925f;int petals=kind==1?4:5;
                for(int k=0;k<petals;k++)
                {double a=turn+k*6.2831853/petals,b=.45;Vector3 P(double t,float q,float up)=>top+new Vector3((float)Math.Cos(t)*q,up,(float)Math.Sin(t)*q);Leaf(P(a-b,r,.004f),P(a+b,r,.004f),top,normal,column,1,.55f);}
            }
        }
    }
#if UNITY_5_3_OR_NEWER
    // Keeps a square of grass patches around the car. Each patch position
    // has a fixed slot, so moving on only refills the slots left behind.
    public sealed class SpatialMeadowGrassView
    {
        public const int Radius=5,RefillsPerFrame=2;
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
                SpatialMeadowGrass.Fill(patch.x,patch.y,vertices,normals,triangles,uv);SpatialMeadowGrass.Bloom(patch.x,patch.y,vertices,normals,triangles,uv);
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
