#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The stairs from the street to the underground, made on another thread once the city is there.
    public sealed partial class CityView
    {
        private const float WaysFar=260;
        private Task<(SpatialDrivingRoadPreset.SurfaceMesh Room,SpatialDrivingRoadPreset.SurfaceMesh Boards)[]> wayWork;
        private GameObject[] stairways;
        private void ShowWays(Vector3 eye)
        {
            if(roomLook==null||stairways==null&&SpatialCityEntrances.All.Length==0)return;var all=SpatialCityEntrances.All;
            if(stairways==null)
            {
                // One shape for each station they lead to.
                if(wayWork==null){var stops=new int[MetroLine.Count];wayWork=Task.Run(()=>{var made=new (SpatialDrivingRoadPreset.SurfaceMesh,SpatialDrivingRoadPreset.SurfaceMesh)[stops.Length];for(int i=0;i<made.Length;i++){var r=new ShopRooms(ShopRooms.Fit.MetroWay,SpatialCityEntrances.Half*2,SpatialCityEntrances.End,3,1,i,false,false,false);made[i]=(r.Mesh.ToMesh(),r.Boards.ToMesh());}return made;});return;}
                if(!wayWork.IsCompleted)return;stairways=new GameObject[all.Length];if(wayWork.IsFaulted){Debug.LogException(wayWork.Exception);return;}
                Mesh Shape(SpatialDrivingRoadPreset.SurfaceMesh d){var m=new Mesh{name="Way down",vertices=d.Vertices,normals=d.Normals};m.SetUVs(0,d.Uv);m.SetTriangles(d.High,0);m.RecalculateBounds();meshes.Add(m);return m;}
                var shapes=new Dictionary<int,(Mesh Room,Mesh Boards)>();
                for(int i=0;i<all.Length;i++)
                {
                    var e=all[i];int stop=MetroLine.Stop(e.Station);if(!shapes.TryGetValue(stop,out var s))shapes.Add(stop,s=(Shape(wayWork.Result[stop].Room),Shape(wayWork.Result[stop].Boards)));
                    var g=stairways[i]=new GameObject("Way down");g.transform.SetParent(root.transform,false);g.transform.localPosition=e.At(-SpatialCityEntrances.Half,0);g.transform.localRotation=Quaternion.LookRotation(e.Into);
                    void Part(Mesh mesh,Material look){if(look==null)return;var r=Item("Way down",g.transform,mesh,new[]{look});r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
                    Part(s.Room,roomLook);Part(s.Boards,metroLook);
                }
            }
            for(int i=0;i<stairways.Length;i++){if(stairways[i]==null)continue;bool seen=Flat(new Vector3(all[i].X,0,all[i].Z),eye)<WaysFar*WaysFar;if(stairways[i].activeSelf!=seen)stairways[i].SetActive(seen);}
        }
        // Is the hall of a station there to be seen?
        public bool HallShown(SpatialCityVenues.Site site)
        {foreach(var pair in near){var h=SpatialCityScenery.Rooms[pair.Key].Hall;if(h!=null&&h.Site==site&&h.Level==0)return pair.Value.Item!=null;}return roomLook==null;}
    }
}
#endif
