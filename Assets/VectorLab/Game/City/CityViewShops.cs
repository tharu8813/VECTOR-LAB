#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The shops near the eye with everything in them. Their shapes are made on other threads and exist only
    // while somebody could look in; further away the same rooms are pictures. After dark the nearest ones
    // throw their light on the pavement.
    public sealed partial class CityView
    {
        private const float FarRoom=140,DropRoom=165;
        private sealed class NearRoom{public GameObject Item,Board,Plate;public Renderer ItemR,BoardR,PlateR;public float Fade;public Mesh Mesh,Words,Metro;public Task<(SpatialDrivingRoadPreset.SurfaceMesh Room,SpatialDrivingRoadPreset.SurfaceMesh Signs,SpatialDrivingRoadPreset.SurfaceMesh Boards)> Work;}
        private readonly Dictionary<int,NearRoom> near=new Dictionary<int,NearRoom>();
        private readonly List<int> goneRooms=new List<int>();
        private readonly Dictionary<int,Mesh> doorFrames=new Dictionary<int,Mesh>();
        private Material roomLook,signLook,metroLook;
        // The boards of the underground.
        public Material MetroLook=>metroLook;
        private bool roomsKnown;
        private Light[] shopLights;
        private readonly int[] lit=new int[4];
        // Cache a superset of the candidates. The final distance tests and the
        // original order (including equal-distance light priority) stay unchanged.
        private readonly List<int> roomCandidates=new List<int>();
        private Vector3 roomEye;
        private int roomCount=-1;
        private void ShowRooms(Vector3 eye,bool jump,float lamps)
        {
            ShowTower(eye);UpdateBridgeLifts();ShowWays(eye);if(!roomsKnown)
            {
                roomsKnown=true;var shader=Resources.Load<Shader>("VectorLabShopRoom");var picture=Resources.Load<Texture2D>("Surfaces/Goods");
                if(shader!=null&&shader.isSupported&&picture!=null){roomLook=new Material(shader){name="Shop room"};roomLook.SetTexture("_MainTex",picture);roomLook.SetFloat("_Glow",shopGlow);materials.Add(roomLook);
                    // Photographed surfaces; without them everything keeps its plain pictures.
                    var surfaces=Resources.Load<Texture2DArray>("Rooms/RoomSurfaces");var bumps=Resources.Load<Texture2DArray>("Rooms/RoomSurfacesNormal");var masks=Resources.Load<Texture2DArray>("Rooms/RoomSurfacesMask");
                    if(surfaces!=null&&bumps!=null&&masks!=null&&Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-plain-rooms")<0){roomLook.SetTexture("_Surfaces",surfaces);roomLook.SetTexture("_SurfaceBumps",bumps);roomLook.SetTexture("_SurfaceMasks",masks);roomLook.SetFloat("_Sorted",1);
                        // Furniture and fittings, all in one sheet and in the mesh of their room.
                        var things=Resources.Load<Texture2D>("Rooms/RoomThings");var file=Resources.Load<TextAsset>("Rooms/RoomModels");
                        if(things!=null&&file!=null){if(!RoomModels.Here)RoomModels.Load(file.bytes);Resources.UnloadAsset(file);roomLook.SetTexture("_Things",things);roomLook.SetTexture("_ThingBumps",Resources.Load<Texture2D>("Rooms/RoomThingsNormal"));roomLook.SetTexture("_ThingMasks",Resources.Load<Texture2D>("Rooms/RoomThingsMask"));}}
                    var words=Resources.Load<Texture2D>("Surfaces/VenueSign");if(words!=null){signLook=new Material(shader){name="Boards"};signLook.SetTexture("_MainTex",words);signLook.SetFloat("_Glow",shopGlow);materials.Add(signLook);}
                    var stops=Resources.Load<Texture2D>("Surfaces/MetroSign");if(stops!=null){metroLook=new Material(shader){name="Metro boards"};metroLook.SetTexture("_MainTex",stops);metroLook.SetFloat("_Glow",shopGlow);materials.Add(metroLook);}}
                shopLights=new Light[dayLights!=null&&roomLook!=null?lit.Length:0];
                for(int i=0;i<shopLights.Length;i++){var l=shopLights[i]=dayLights.CreateFloodLight(root.transform,Vector3.up*3,Vector3.down);l.name="Shop light";l.range=8;l.spotAngle=125;l.enabled=false;}
            }
            if(roomLook==null)return;var all=SpatialCityScenery.Rooms;int making=0,entered=0;
            float roomScale=Mathf.Lerp(.75f,1f,DetailScale),farRoom=FarRoom*roomScale,dropRoom=DropRoom*roomScale;
            for(int i=0;i<lit.Length;i++)lit[i]=-1;
            foreach(var pair in near)
            {
                var r=all[pair.Key];var m=r.Middle;float dx=m.x-eye.x,dz=m.z-eye.z,far=r.Y<-1&&eye.y<.5f?100:farRoom,drop=r.Y<-1?120:dropRoom;
                float distSq=dx*dx+dz*dz;
                var nr=pair.Value;
                if(nr.Work!=null)
                {
                    if(distSq>drop*drop){goneRooms.Add(pair.Key);continue;}
                    if(nr.Work.IsCompleted&&entered++<1)Enter(pair.Key,nr,jump);else making++;
                    continue;
                }
                float dist=Mathf.Sqrt(distSq);
                float target=Mathf.Clamp01((drop-dist)/Mathf.Max(4f,drop-far));
                nr.Fade=jump?target:Mathf.MoveTowards(nr.Fade,target,Mathf.Min(step,.08f)*2.6f);
                if(distSq>drop*drop&&nr.Fade<=.01f){goneRooms.Add(pair.Key);continue;}
                if(nr.ItemR!=null)RenderMaterials.SetFade(nr.ItemR,nr.Fade);
                if(nr.BoardR!=null)RenderMaterials.SetFade(nr.BoardR,nr.Fade);
                if(nr.PlateR!=null)RenderMaterials.SetFade(nr.PlateR,nr.Fade);
            }
            foreach(int i in goneRooms){var gone=near[i];if(gone.Item!=null)UnityEngine.Object.Destroy(gone.Item);if(gone.Board!=null)UnityEngine.Object.Destroy(gone.Board);if(gone.Plate!=null)UnityEngine.Object.Destroy(gone.Plate);if(gone.Metro!=null)UnityEngine.Object.Destroy(gone.Metro);if(gone.Mesh!=null)UnityEngine.Object.Destroy(gone.Mesh);if(gone.Words!=null)UnityEngine.Object.Destroy(gone.Words);near.Remove(i);}goneRooms.Clear();
            int left=jump?12:Math.Max(0,3-making);
            const float margin=16;
            if(jump || roomCount!=all.Count || (eye-roomEye).sqrMagnitude>=margin*margin)
            {
                roomEye=eye;roomCount=all.Count;roomCandidates.Clear();
                const float radius=175+margin+1;
                for(int i=0;i<all.Count;i++)
                    if(Flat(all[i].Middle,eye)<=radius*radius)roomCandidates.Add(i);
            }
            foreach(int i in roomCandidates)
            {
                var r=all[i];var m=r.Middle;float dx=m.x-eye.x,dz=m.z-eye.z,d=dx*dx+dz*dz,far=r.Y<-1&&eye.y<.5f?100:farRoom;if(d>far*far)continue;
                if(left>0&&!near.ContainsKey(i)){left--;near.Add(i,Begin(r));}
                // The nearest first (skip vacant shops whose lights are off).
                if(ShopLightsEnabled&&lamps>0&&Math.Abs(r.Y)<1&&r.Fit!=ShopRooms.Fit.Vacant)for(int k=0;k<lit.Length;k++)if(lit[k]<0||d<Flat(all[lit[k]].Middle,eye)){for(int q=lit.Length-1;q>k;q--)lit[q]=lit[q-1];lit[k]=i;break;}
            }
            for(int k=0;k<shopLights.Length;k++)
            {
                var l=shopLights[k];bool on=ShopLightsEnabled&&lamps>.02f&&lit[k]>=0;if(l.enabled!=on)l.enabled=on;if(!on)continue;var r=all[lit[k]];var out_=r.Into*-1;
                l.transform.localPosition=new Vector3(r.Middle.x,SpatialCityScenery.Base+2.7f,r.Middle.z)+out_*.1f;l.transform.localRotation=Quaternion.LookRotation(out_*.75f+Vector3.down);
                // They come and go with the distance and not at once.
                float away=Mathf.Sqrt(Flat(r.Middle,eye));l.intensity=620*lamps*Mathf.Clamp01((40-away)/14);l.color=r.Sign%3==0?new Color(1,.80f,.58f):new Color(1,.94f,.86f);
            }
        }
        // Apart from the loop: what it keeps for the other thread would be made for every shop and frame.
        private static NearRoom Begin(SpatialCityScenery.ShopSpace r)=>new NearRoom{Work=Task.Run(()=>{var made=r.Fill().Settle();return (made.Mesh.ToMesh(),made.Signs.Corners>0?made.Signs.ToMesh():null,made.Boards.Corners>0?made.Boards.ToMesh():null);})};
        private static float Flat(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return x*x+z*z;}
        private void Enter(int number,NearRoom n,bool jump)
        {
            var work=n.Work;n.Work=null;if(work.IsFaulted){Debug.LogException(work.Exception);return;}
            var data=work.Result.Room;var mesh=new Mesh{name="Shop room"};if(data.Vertices.Length>65000)mesh.indexFormat=IndexFormat.UInt32;mesh.vertices=data.Vertices;mesh.normals=data.Normals;mesh.SetUVs(0,data.Uv);mesh.SetTriangles(data.High,0);mesh.RecalculateBounds();mesh.UploadMeshData(true);
            var r=SpatialCityScenery.Rooms[number];var item=Item("Shop room",root.transform,mesh,new[]{roomLook});item.shadowCastingMode=ShadowCastingMode.Off;item.receiveShadows=false;item.transform.localPosition=r.Corner;item.transform.localRotation=Quaternion.LookRotation(r.Into);
            n.Fade=jump?1f:.01f;
            n.Item=item.gameObject;n.ItemR=item;n.Mesh=mesh;RenderMaterials.SetFade(item,n.Fade);
            Words(work.Result.Signs,signLook,ref n.Words,ref n.Board,ref n.BoardR);Words(work.Result.Boards,metroLook,ref n.Metro,ref n.Plate,ref n.PlateR);
            void Words(SpatialDrivingRoadPreset.SurfaceMesh words,Material look,ref Mesh kept,ref GameObject shown,ref Renderer drawn)
            {
            if(words==null||look==null)return;
                kept=new Mesh{name="Boards",vertices=words.Vertices,normals=words.Normals};kept.SetUVs(0,words.Uv);kept.SetTriangles(words.High,0);kept.RecalculateBounds();kept.UploadMeshData(true);var board=Item("Boards",root.transform,kept,new[]{look});board.shadowCastingMode=ShadowCastingMode.Off;board.receiveShadows=false;board.transform.localPosition=r.Corner;board.transform.localRotation=item.transform.localRotation;shown=board.gameObject;drawn=board;RenderMaterials.SetFade(board,n.Fade);
            }
        }
        // Doors have the colour of the front they belong to.
        private Mesh FrameMesh(int cell)
        {
            if(doorFrames.TryGetValue(cell,out var known))return known;
            var f=new MapBuilder();const float t=.022f,top=2.38f;f.Box(0,1,.03f,.15f,-t,t,true);f.Box(0,1,top-.07f,top,-t,t,true);f.Box(0,.045f,.15f,top-.07f,-t,t);f.Box(.955f,1,.15f,top-.07f,-t,t);
            var data=f.ToMesh();for(int i=0;i<data.Uv.Length;i++)data.Uv[i]=new Vector3((cell%8+.5f)/8,1-(cell/8+.5f)/8,0);var mesh=Build(data);doorFrames.Add(cell,mesh);return mesh;
        }
        private void DropRooms(){foreach(var n in near.Values){if(n.Mesh!=null)UnityEngine.Object.Destroy(n.Mesh);if(n.Words!=null)UnityEngine.Object.Destroy(n.Words);if(n.Metro!=null)UnityEngine.Object.Destroy(n.Metro);}near.Clear();}
    }
}
#endif
