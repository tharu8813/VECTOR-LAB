#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // Models of the streets made over. Equal ones share one mesh and one material, so the graphics card draws them
    // together, and further away each of them turns into a plainer shape and then disappears.
    public sealed partial class CityView
    {
        // A tree is this much taller than the plain one that stood there, up to the wires.
        private const float TreeGrowth=1.38f,TallestTree=8.4f;
        private void BuildModels()
        {
            var places=SpatialCityScenery.Models;if(places.Count==0||!RenderMaterials.IsHdrp)return;
            var file=Resources.Load<TextAsset>("Seoul/Models");if(file==null){Debug.LogError("Street models missing");return;}
            var all=StreetModels.Parse(file.bytes);Resources.UnloadAsset(file);
            var looks=new Material[StreetModels.Looks.Length];
            for(int i=0;i<looks.Length;i++)
            {
                var saved=Resources.Load<Material>("Surfaces/"+StreetModels.Looks[i]);if(saved==null){Debug.LogError("Missing material "+StreetModels.Looks[i]);return;}
                looks[i]=new Material(saved){name=StreetModels.Looks[i],enableInstancing=true};materials.Add(looks[i]);
            }
            var shapes=new Dictionary<string,(Mesh Mesh,Material[] Looks)[]>();
            (Mesh,Material[])[] ShapesOf(string name)
            {
                if(shapes.TryGetValue(name,out var made))return made;
                var parts=all.Shapes[name];made=new (Mesh,Material[])[parts.Length];
                for(int s=0;s<parts.Length;s++)
                {
                    var points=new List<Vector3>();var normals=new List<Vector3>();var pictures=new List<Vector3>();var used=new List<Material>();var faces=new List<int[]>();
                    foreach(var p in parts[s])
                    {
                        int first=points.Count,at=used.IndexOf(looks[p.Look]);points.AddRange(p.Vertices);normals.AddRange(p.Normals);pictures.AddRange(p.Pictures);
                        var list=new int[p.Triangles.Length];for(int k=0;k<list.Length;k++)list[k]=first+p.Triangles[k];
                        if(at<0){used.Add(looks[p.Look]);faces.Add(list);}else{var both=new int[faces[at].Length+list.Length];faces[at].CopyTo(both,0);list.CopyTo(both,faces[at].Length);faces[at]=both;}
                    }
                    var mesh=new Mesh{name=name+" "+s,indexFormat=points.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};mesh.SetVertices(points);mesh.SetNormals(normals);mesh.SetUVs(0,pictures);mesh.subMeshCount=faces.Count;
                    for(int k=0;k<faces.Count;k++)mesh.SetTriangles(faces[k],k);mesh.RecalculateTangents();mesh.RecalculateBounds();mesh.UploadMeshData(true);meshes.Add(mesh);made[s]=(mesh,used.ToArray());
                }
                shapes.Add(name,made);return made;
            }
            var under=new GameObject("Street models").transform;under.SetParent(root.transform,false);
            void Put(string name,Vector3 at,Quaternion turned,Vector3 scale,bool tree)
            {
                var kinds=ShapesOf(name);var go=new GameObject(name);go.transform.SetParent(under,false);go.transform.localPosition=at;go.transform.localRotation=turned;go.transform.localScale=scale;
                var levels=new LOD[kinds.Length];
                for(int s=0;s<kinds.Length;s++)
                {
                    var item=Item(name+" "+s,go.transform,kinds[s].Item1,kinds[s].Item2);
                    // Small things throw no shadow anybody could see from further away.
                    if(!tree&&s>0)item.shadowCastingMode=ShadowCastingMode.Off;
                    float leave=s==kinds.Length-1?(tree?.012f:.014f):tree?(s==0?.20f:.075f):s==0?.10f:.04f;levels[s]=new LOD(leave,new Renderer[]{item});
                }
                var group=go.AddComponent<LODGroup>();group.SetLODs(levels);group.RecalculateBounds();
            }
            foreach(var m in places)Put(m.Name,m.At,Quaternion.LookRotation(m.Way),Vector3.one*m.Scale,false);
            foreach(var t in SpatialCityScenery.Trees)
            {
                if(!SpatialCityScenery.Rebuilt(t.Foot.x,t.Foot.z))continue;
                float high=Mathf.Min(TallestTree,t.Height*TreeGrowth),pick=Mathf.Repeat(t.Foot.x*7.31f+t.Foot.z*3.77f,1);
                Put("Tree",t.Foot-Vector3.up*.03f,Quaternion.Euler(0,pick*360,0),new Vector3(high,high,high)*(.94f+.12f*pick),true);
            }
        }
    }
}
#endif
