#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Models of the streets made over. Equal ones share their meshes and materials. Trees stand all the time; of the
    // many small things only those about the eye exist: they are taken from a store and go back to it.
    public sealed partial class CityView
    {
        // A tree is this much taller than the plain one that stood there, up to the wires.
        private const float TreeGrowth=1.38f,TallestTree=8.4f,Yard=24,MostSeen=90;
        // Things put up in one picture. Whoever drives fast needs about ten.
        private const int PutUp=60;
        private StreetModels shapesOfStreets;
        private Material[] streetLooks;
        private Transform streetRoot;
        private float thingsReach;
        private readonly Dictionary<(string,int),(Mesh Mesh,Material[] Looks)[]> streetShapes=new Dictionary<(string,int),(Mesh,Material[])[]>();
        private readonly Dictionary<(string,int),Stack<Transform>> store=new Dictionary<(string,int),Stack<Transform>>();
        private sealed class Plot{public Vector2 Middle;public readonly List<SpatialCityScenery.Model> Things=new List<SpatialCityScenery.Model>();public readonly List<Transform> Up=new List<Transform>();public bool Wanted;}
        private readonly List<Plot> plots=new List<Plot>();
        private readonly List<(float Away,Plot Plot)> building=new List<(float,Plot)>();
        private Vector3 plotsFrom=new Vector3(1e9f,0,0);

        private void BuildModels()
        {
            var places=SpatialCityScenery.Models;if(places.Count==0||!RenderMaterials.IsHdrp)return;
            var file=Resources.Load<TextAsset>("Seoul/Models");if(file==null){Debug.LogError("Street models missing");return;}
            shapesOfStreets=StreetModels.Parse(file.bytes);Resources.UnloadAsset(file);
            var looks=new Material[StreetModels.Looks.Length];
            for(int i=0;i<looks.Length;i++)
            {
                var saved=Resources.Load<Material>("Surfaces/"+StreetModels.Looks[i]);if(saved==null){Debug.LogError("Missing material "+StreetModels.Looks[i]);return;}
                looks[i]=new Material(saved){name=StreetModels.Looks[i],enableInstancing=true};materials.Add(looks[i]);
            }
            streetLooks=looks;streetRoot=new GameObject("Street models").transform;streetRoot.SetParent(root.transform,false);thingsReach=Mathf.Clamp(62*QualitySettings.lodBias,45,MostSeen);
            var at=new Dictionary<(int,int),Plot>();
            foreach(var m in places)
            {
                var key=(Mathf.FloorToInt(m.At.x/Yard),Mathf.FloorToInt(m.At.z/Yard));
                if(!at.TryGetValue(key,out var plot)){at.Add(key,plot=new Plot{Middle=new Vector2((key.Item1+.5f)*Yard,(key.Item2+.5f)*Yard)});plots.Add(plot);}
                plot.Things.Add(m);
            }
            foreach(var t in SpatialCityScenery.Trees)
            {
                if(!SpatialCityScenery.Rebuilt(t.Foot.x,t.Foot.z))continue;
                float high=Mathf.Min(TallestTree,t.Height*TreeGrowth),pick=Mathf.Repeat(t.Foot.x*7.31f+t.Foot.z*3.77f,1),wide=high*(.92f+.2f*Mathf.Repeat(pick*7.7f,1));
                var tree=Thing("Tree",1);tree.localPosition=t.Foot-Vector3.up*.03f;tree.localRotation=Quaternion.Euler(0,pick*360,0);tree.localScale=new Vector3(wide,high*(.92f+.12f*pick),wide);
            }
        }
        private (Mesh Mesh,Material[] Looks)[] ShapesOf(string name,int pieces)
        {
            if(streetShapes.TryGetValue((name,pieces),out var made))return made;
            var parts=shapesOfStreets.Shapes[name];made=new (Mesh,Material[])[parts.Length];
            for(int s=0;s<parts.Length;s++)
            {
                var points=new List<Vector3>();var normals=new List<Vector3>();var pictures=new List<Vector3>();var used=new List<Material>();var faces=new List<List<int>>();
                for(int up=0;up<pieces;up++)foreach(var p in parts[s])
                {
                    var look=streetLooks[p.Look];int first=points.Count,slot=used.IndexOf(look);if(slot<0){slot=used.Count;used.Add(look);faces.Add(new List<int>());}
                    foreach(var v in p.Vertices)points.Add(v+Vector3.up*up);normals.AddRange(p.Normals);pictures.AddRange(p.Pictures);foreach(var k in p.Triangles)faces[slot].Add(first+k);
                }
                var mesh=new Mesh{name=name+" "+s,indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,pictures);mesh.subMeshCount=faces.Count;
                for(int k=0;k<faces.Count;k++)mesh.SetTriangles(faces[k],k);mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.UploadMeshData(true);meshes.Add(mesh);made[s]=(mesh,used.ToArray());
            }
            streetShapes.Add((name,pieces),made);return made;
        }
        private Transform Thing(string name,int pieces)
        {
            bool tree=name=="Tree";var kinds=ShapesOf(name,pieces);var go=new GameObject(name);go.transform.SetParent(streetRoot,false);var levels=new LOD[kinds.Length];
            for(int s=0;s<kinds.Length;s++)
            {
                var item=Item(name+" "+s,go.transform,kinds[s].Mesh,kinds[s].Looks);item.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                // Small things throw no shadow anybody could see from further away, and what comes from the store moves.
                if(tree&&s==2)item.shadowCastingMode=ShadowCastingMode.Off;
                if(!tree){if(s>0)item.shadowCastingMode=ShadowCastingMode.Off;item.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicTransform;}
                levels[s]=new LOD(1-s*.1f,new Renderer[]{item});
            }
            var group=go.AddComponent<LODGroup>();group.SetLODs(levels);group.RecalculateBounds();
            // Each shape serves up to so many metres, however large the thing is.
            for(int s=0;s<levels.Length;s++)
            {
                float metres=tree?s==0?20:s==1?55:420:levels.Length==1||s==levels.Length-1?200:9;levels[s].screenRelativeTransitionHeight=Mathf.Min(.98f-s*.01f,group.size*(tree?TallestTree:1)/(1.155f*metres));
            }
            group.SetLODs(levels);return go.transform;
        }
        // Puts things up near the eye and takes the others away.
        private void ShowModels(Vector3 eye,bool jump)
        {
            if(streetLooks==null)return;
            if(jump||(eye-plotsFrom).sqrMagnitude>16)
            {
                plotsFrom=eye;building.Clear();
                foreach(var p in plots)
                {
                    float away=(p.Middle-new Vector2(eye.x,eye.z)).magnitude;p.Wanted=away<thingsReach+Yard*(p.Up.Count>0?1:.5f);
                    if(p.Wanted){if(p.Up.Count<p.Things.Count)building.Add((away,p));continue;}
                    if(p.Up.Count==0)continue;
                    for(int i=0;i<p.Up.Count;i++){var m=p.Things[i];var t=p.Up[i];t.gameObject.SetActive(false);if(!store.TryGetValue((m.Name,m.Pieces),out var free))store.Add((m.Name,m.Pieces),free=new Stack<Transform>());free.Push(t);}
                    p.Up.Clear();
                }
                building.Sort((a,b)=>b.Away.CompareTo(a.Away));
            }
            for(int left=jump?int.MaxValue:PutUp;left>0&&building.Count>0;)
            {
                var p=building[building.Count-1].Plot;
                for(;left>0&&p.Up.Count<p.Things.Count;left--)
                {
                    var m=p.Things[p.Up.Count];Transform t;if(store.TryGetValue((m.Name,m.Pieces),out var free)&&free.Count>0)t=free.Pop();else t=Thing(m.Name,m.Pieces);
                    t.localPosition=m.At;t.localRotation=Quaternion.LookRotation(m.Way);t.localScale=Vector3.one*m.Scale;t.gameObject.SetActive(true);p.Up.Add(t);
                }
                if(p.Up.Count==p.Things.Count)building.RemoveAt(building.Count-1);
            }
        }
    }
}
#endif
