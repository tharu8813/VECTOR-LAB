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
        private const float Yard=24,MostSeen=260;
        // Metres up to which a tree has all its leaves, and up to which it is drawn by itself.
        private const float TreeNear=45,TreeMiddle=120,TreeShadow=520;
        // Things put up in one picture. Whoever drives fast needs about ten.
        private const int PutUp=60;
        private StreetModels shapesOfStreets;
        private Material[] streetLooks;
        private Transform streetRoot;
        private float thingsReach;
        private readonly Dictionary<(string,int),(Mesh Mesh,Material[] Looks)[]> streetShapes=new Dictionary<(string,int),(Mesh,Material[])[]>();
        private readonly Dictionary<(string,int),Stack<Transform>> store=new Dictionary<(string,int),Stack<Transform>>();
        private sealed class Plot{public Vector2 Middle;public readonly List<SpatialCityScenery.Model> Things=new List<SpatialCityScenery.Model>();public readonly List<Transform> Up=new List<Transform>();public bool Wanted;}
        private sealed class ModelFade{public Transform Root;public Renderer[] Renderers;public (string,int) Key;public float Fade;public bool Leaving;}
        private readonly List<Plot> plots=new List<Plot>();
        private readonly List<(float Away,Plot Plot)> building=new List<(float,Plot)>();
        private readonly List<ModelFade> modelFades=new List<ModelFade>();
        private Vector3 plotsFrom=new Vector3(1e9f,0,0);

        // The trees of a small place together: one by one near by, and as a single mesh further away.
        private IEnumerator<float> BuildModelsStaged(bool staged,System.Diagnostics.Stopwatch swSlice)
        {
            if(RenderMaterials.IsHdrp)
            {
                var bark=Resources.Load<Material>("Surfaces/Bark");var leaf=Resources.Load<Material>("Surfaces/Sprays");
                if(bark==null||leaf==null){Debug.LogError("Missing material for trees");}
                else
                {
                    var wood=RenderMaterials.AdoptFade(new Material(bark){name="Tree bark",enableInstancing=true});var leaves=RenderMaterials.AdoptFade(new Material(leaf){name="Tree leaves",enableInstancing=true});leaves.SetShaderPassEnabled("MotionVectors",true);materials.Add(wood);materials.Add(leaves);var both=new[]{wood,leaves};var one=new[]{leaves};
                    var all=new GameObject("Trees").transform;all.SetParent(root.transform,false);var shapes=new Mesh[TreeShape.Kinds*TreeShape.Shapes*2];
                    Mesh Shape(TreeShape.Kind kind,int shape,int level)
                    {
                        int key=((int)kind*TreeShape.Shapes+shape)*2+level;if(shapes[key]!=null)return shapes[key];
                        var model=TreeShape.Of(kind,shape,level);var a=model.Wood.ToPlainMesh();var b=model.Leaves.ToPlainMesh();var points=new List<Vector3>(a.Vertices);var normals=new List<Vector3>(a.Normals);var pictures=new List<Vector3>(a.Uv);
                        points.AddRange(b.Vertices);normals.AddRange(b.Normals);pictures.AddRange(b.Uv);var second=new int[b.High.Length];for(int i=0;i<second.Length;i++)second[i]=b.High[i]+a.Vertices.Length;
                        var mesh=new Mesh{name="Tree "+kind+" "+shape+" "+level,indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,pictures);mesh.subMeshCount=2;mesh.SetTriangles(a.High,0);mesh.SetTriangles(second,1);
                        mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.UploadMeshData(true);meshes.Add(mesh);return shapes[key]=mesh;
                    }
                    var groves=SpatialCityScenery.Groves();
                    for(int gi=0;gi<groves.Count;gi++)
                    {
                        var grove=groves[gi];
                        var place=new GameObject("Grove").transform;place.SetParent(all,false);place.localPosition=grove.Center;var near=new Renderer[grove.Trees.Count];var middle=new Renderer[near.Length];
                        for(int i=0;i<near.Length;i++)for(int level=0;level<2;level++)
                        {
                            var t=grove.Trees[i];var item=Item(t.Kind+" "+level,place,Shape(t.Kind,t.Shape,level),both);item.motionVectorGenerationMode=MotionVectorGenerationMode.Object;item.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;
                            item.transform.localPosition=t.Foot-grove.Center;item.transform.localRotation=Quaternion.Euler(0,t.Turn*Mathf.Rad2Deg,0);item.transform.localScale=new Vector3(t.Wide,t.High,t.Wide);(level==0?near:middle)[i]=item;
                        }
                        var mesh=new Mesh{name="Far trees"};if(grove.Far.Vertices.Length>65535)mesh.indexFormat=IndexFormat.UInt32;MapMesh.Fill(mesh,grove.Far);mesh.UploadMeshData(true);meshes.Add(mesh);
                        var far=Item("Far trees",place,mesh,one);far.transform.localPosition=-grove.Center;far.motionVectorGenerationMode=MotionVectorGenerationMode.Object;
                        var group=place.gameObject.AddComponent<LODGroup>();group.fadeMode=LODFadeMode.CrossFade;group.animateCrossFading=true;var levels=new[]{new LOD(.9f,near),new LOD(.5f,middle),new LOD(.001f,new Renderer[]{far})};group.SetLODs(levels);group.RecalculateBounds();
                        levels[0].screenRelativeTransitionHeight=Mathf.Min(.97f,group.size/(1.155f*(TreeNear+group.size*.5f)));levels[1].screenRelativeTransitionHeight=Mathf.Min(.9f,group.size/(1.155f*(TreeMiddle+group.size*.5f)));levels[2].screenRelativeTransitionHeight=.0012f;group.SetLODs(levels);
                        Limit(far,grove.Center,float.PositiveInfinity,TreeShadow,horizon:800);
                        if(staged&&swSlice.ElapsedMilliseconds>=12)yield return .8f*gi/Mathf.Max(1,groves.Count);
                    }
                }
            }
            var places=SpatialCityScenery.Models;if(places.Count==0||!RenderMaterials.IsHdrp)yield break;
            var file=Resources.Load<TextAsset>("Seoul/Models");if(file==null){Debug.LogError("Street models missing");yield break;}
            var rawBytes=file.bytes;Resources.UnloadAsset(file);
            if(staged)
            {
                var parseTask=System.Threading.Tasks.Task.Run(()=>StreetModels.Parse(rawBytes));
                while(!parseTask.IsCompleted)yield return .9f;
                shapesOfStreets=parseTask.GetAwaiter().GetResult();
            }
            else shapesOfStreets=StreetModels.Parse(rawBytes);
            var looks=new Material[StreetModels.Looks.Length];
            for(int i=0;i<looks.Length;i++)
            {
                var saved=Resources.Load<Material>("Surfaces/"+StreetModels.Looks[i]);if(saved==null){Debug.LogError("Missing material "+StreetModels.Looks[i]);yield break;}
                looks[i]=RenderMaterials.AdoptFade(new Material(saved){name=StreetModels.Looks[i],enableInstancing=true});materials.Add(looks[i]);
            }
            streetLooks=looks;streetRoot=new GameObject("Street models").transform;streetRoot.SetParent(root.transform,false);thingsReach=Mathf.Clamp(190*QualitySettings.lodBias,150,MostSeen);
            var at=new Dictionary<(int,int),Plot>();
            foreach(var m in places)
            {
                var key=(Mathf.FloorToInt(m.At.x/Yard),Mathf.FloorToInt(m.At.z/Yard));
                if(!at.TryGetValue(key,out var plot)){at.Add(key,plot=new Plot{Middle=new Vector2((key.Item1+.5f)*Yard,(key.Item2+.5f)*Yard)});plots.Add(plot);}
                plot.Things.Add(m);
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
            var kinds=ShapesOf(name,pieces);var go=new GameObject(name);go.transform.SetParent(streetRoot,false);var levels=new LOD[kinds.Length];
            for(int s=0;s<kinds.Length;s++)
            {
                var item=Item(name+" "+s,go.transform,kinds[s].Mesh,kinds[s].Looks);item.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
                // Keep the simplified shadow caster across the near LOD boundary.
                item.shadowCastingMode=ShadowCastingMode.On;item.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.DynamicTransform;
                levels[s]=new LOD(1-s*.1f,new Renderer[]{item});
            }
            var group=go.AddComponent<LODGroup>();group.fadeMode=LODFadeMode.CrossFade;group.animateCrossFading=true;group.SetLODs(levels);group.RecalculateBounds();
            // Each shape serves up to so many metres, however large the thing is.
            for(int s=0;s<levels.Length;s++)
            {
                float metres=levels.Length==1||s==levels.Length-1?420:14;levels[s].screenRelativeTransitionHeight=Mathf.Min(.98f-s*.01f,group.size/(1.155f*metres));
            }
            group.SetLODs(levels);return go.transform;
        }
        // Puts things up near the eye and takes the others away.
        private void ShowModels(Vector3 eye,bool jump)
        {
            if(streetLooks==null)return;
            if(jump)
            {
                for(int k=modelFades.Count-1;k>=0;k--)
                {
                    var mf=modelFades[k];
                    for(int r=0;r<mf.Renderers.Length;r++)RenderMaterials.SetFade(mf.Renderers[r],1f,1f);
                    if(mf.Leaving){mf.Root.gameObject.SetActive(false);if(!store.TryGetValue(mf.Key,out var free))store.Add(mf.Key,free=new Stack<Transform>());free.Push(mf.Root);}
                }
                modelFades.Clear();
            }
            if(jump||(eye-plotsFrom).sqrMagnitude>16)
            {
                plotsFrom=eye;building.Clear();
                foreach(var p in plots)
                {
                    float away=(p.Middle-new Vector2(eye.x,eye.z)).magnitude;p.Wanted=away<thingsReach+Yard*(p.Up.Count>0?1:.5f);
                    if(p.Wanted){if(p.Up.Count<p.Things.Count)building.Add((away,p));continue;}
                    if(p.Up.Count==0)continue;
                    for(int i=0;i<p.Up.Count;i++)
                    {
                        var m=p.Things[i];var t=p.Up[i];var key=(m.Name,m.Pieces);
                        if(jump)
                        {
                            t.gameObject.SetActive(false);if(!store.TryGetValue(key,out var free))store.Add(key,free=new Stack<Transform>());free.Push(t);
                        }
                        else
                        {
                            modelFades.Add(new ModelFade{Root=t,Renderers=t.GetComponentsInChildren<Renderer>(),Key=key,Fade=1f,Leaving=true});
                        }
                    }
                    p.Up.Clear();
                }
                building.Sort((a,b)=>b.Away.CompareTo(a.Away));
            }
            for(int left=PutUp;left>0&&building.Count>0;)
            {
                var p=building[building.Count-1].Plot;
                for(;left>0&&p.Up.Count<p.Things.Count;left--)
                {
                    var m=p.Things[p.Up.Count];var key=(m.Name,m.Pieces);Transform t;if(store.TryGetValue(key,out var free)&&free.Count>0)t=free.Pop();else t=Thing(m.Name,m.Pieces);
                    t.localPosition=m.At;t.localRotation=Quaternion.LookRotation(m.Way);t.localScale=Vector3.one*m.Scale;t.gameObject.SetActive(true);p.Up.Add(t);
                    if(!jump)
                    {
                        var rs=t.GetComponentsInChildren<Renderer>();
                        for(int r=0;r<rs.Length;r++)RenderMaterials.SetFade(rs[r],.01f,.01f);
                        modelFades.Add(new ModelFade{Root=t,Renderers=rs,Key=key,Fade=.01f,Leaving=false});
                    }
                }
                if(p.Up.Count==p.Things.Count)building.RemoveAt(building.Count-1);
            }
            if(modelFades.Count>0&&step>0)
            {
                float delta=Mathf.Min(step,.08f)*2.6f;
                for(int k=modelFades.Count-1;k>=0;k--)
                {
                    var mf=modelFades[k];
                    mf.Fade=Mathf.MoveTowards(mf.Fade,mf.Leaving?0f:1f,delta);
                    if(mf.Leaving&&mf.Fade<=.01f)
                    {
                        for(int r=0;r<mf.Renderers.Length;r++)RenderMaterials.SetFade(mf.Renderers[r],1f,1f);
                        mf.Root.gameObject.SetActive(false);
                        if(!store.TryGetValue(mf.Key,out var free))store.Add(mf.Key,free=new Stack<Transform>());
                        free.Push(mf.Root);
                        modelFades.RemoveAt(k);
                    }
                    else if(!mf.Leaving&&mf.Fade>=.999f)
                    {
                        for(int r=0;r<mf.Renderers.Length;r++)RenderMaterials.SetFade(mf.Renderers[r],1f,1f);
                        modelFades.RemoveAt(k);
                    }
                    else
                    {
                        for(int r=0;r<mf.Renderers.Length;r++)RenderMaterials.SetFade(mf.Renderers[r],mf.Fade,mf.Fade);
                    }
                }
            }
        }
    }
}
#endif
