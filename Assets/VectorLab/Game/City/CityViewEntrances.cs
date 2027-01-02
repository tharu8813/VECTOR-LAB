#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The stairs from the street to the underground and the passages at their feet, made on another thread once the city is there.
    public sealed partial class CityView
    {
        private const float WaysFar=260;
        private Task<(SpatialDrivingRoadPreset.SurfaceMesh Room,SpatialDrivingRoadPreset.SurfaceMesh Boards)[]> wayWork;
        private Task<(SpatialDrivingRoadPreset.SurfaceMesh Room,SpatialDrivingRoadPreset.SurfaceMesh Boards)[]> passageWork;
        private GameObject[] stairways,passages;
        private void ShowWays(Vector3 eye)
        {
            if(roomLook==null||stairways==null&&SpatialCityEntrances.All.Length==0)return;var all=SpatialCityEntrances.All;
            if(stairways==null)
            {
                // One shape for each station they lead to.
                if(wayWork==null){
                    var dug=SpatialCityEntrances.Ways;var stopOf=new int[dug.Length];for(int i=0;i<dug.Length;i++)stopOf[i]=MetroLine.Stop(dug[i].Station);
                    passageWork=Task.Run(()=>{var made=new (SpatialDrivingRoadPreset.SurfaceMesh,SpatialDrivingRoadPreset.SurfaceMesh)[dug.Length];for(int i=0;i<dug.Length;i++){var r=new ShopRooms(dug[i],stopOf[i]).Settle();made[i]=(r.Mesh.ToMesh(),r.Boards.ToMesh());}return made;});
                    var stops=new int[MetroLine.Count];wayWork=Task.Run(()=>{var made=new (SpatialDrivingRoadPreset.SurfaceMesh,SpatialDrivingRoadPreset.SurfaceMesh)[stops.Length];for(int i=0;i<made.Length;i++){var r=new ShopRooms(ShopRooms.Fit.MetroWay,SpatialCityEntrances.Half*2,SpatialCityEntrances.End,3,1,i,false,false,false);made[i]=(r.Mesh.ToMesh(),r.Boards.ToMesh());}return made;});return;}
                if(!wayWork.IsCompleted||!passageWork.IsCompleted)return;stairways=new GameObject[all.Length];passages=new GameObject[SpatialCityEntrances.Ways.Length];
                var ways=wayWork;var pass=passageWork;wayWork=null;passageWork=null;
                if(ways.IsFaulted||pass.IsFaulted){Debug.LogException(ways.Exception??pass.Exception);return;}
                Mesh Shape(SpatialDrivingRoadPreset.SurfaceMesh d){var m=new Mesh{name="Way down"};if(d.Vertices.Length>65000)m.indexFormat=IndexFormat.UInt32;m.vertices=d.Vertices;m.normals=d.Normals;m.SetUVs(0,d.Uv);m.SetTriangles(d.High,0);m.RecalculateBounds();m.UploadMeshData(true);meshes.Add(m);return m;}
                var shapes=new Dictionary<int,(Mesh Room,Mesh Boards)>();
                for(int i=0;i<all.Length;i++)
                {
                    var e=all[i];int stop=MetroLine.Stop(e.Station);if(!shapes.TryGetValue(stop,out var s))shapes.Add(stop,s=(Shape(ways.Result[stop].Room),Shape(ways.Result[stop].Boards)));
                    var g=stairways[i]=new GameObject("Way down");g.transform.SetParent(root.transform,false);g.transform.localPosition=e.At(-SpatialCityEntrances.Half,0);g.transform.localRotation=Quaternion.LookRotation(e.Into);Part(g,s.Room,roomLook,true);Part(g,s.Boards,metroLook,true);
                }
                for(int i=0;i<passages.Length;i++){var s=SpatialCityEntrances.Ways[i].Station;var g=passages[i]=new GameObject("Passage");g.transform.SetParent(root.transform,false);g.transform.localPosition=s.At(0,0,s.LevelY(0));g.transform.localRotation=Quaternion.LookRotation(s.Into);Part(g,Shape(pass.Result[i].Room),roomLook,false);Part(g,Shape(pass.Result[i].Boards),metroLook,false);}
                void Part(GameObject g,Mesh mesh,Material look,bool shadows){if(look==null||mesh==null)return;var r=Item("Way down",g.transform,mesh,new[]{look});r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=shadows;}
            }
            for(int i=0;i<stairways.Length;i++){if(stairways[i]==null)continue;bool seen=Flat(new Vector3(all[i].X,0,all[i].Z),eye)<WaysFar*WaysFar;if(stairways[i].activeSelf!=seen)stairways[i].SetActive(seen);}
            // The passages are seen from below and through the openings of the stairs.
            for(int i=0;i<passages.Length;i++){if(passages[i]==null)continue;var w=SpatialCityEntrances.Ways[i];bool seen=w.Around(eye,eye.y<.5f?90:34);if(passages[i].activeSelf!=seen)passages[i].SetActive(seen);}
        }
        // Is the hall of a station there to be seen?
        public bool HallShown(SpatialCityVenues.Site site)
        {foreach(var pair in near){var h=SpatialCityScenery.Rooms[pair.Key].Hall;if(h!=null&&h.Site==site&&h.Level==0)return pair.Value.Item!=null;}return roomLook==null;}
    }
}
#endif
