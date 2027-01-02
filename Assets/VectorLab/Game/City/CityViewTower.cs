#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The rooms of the tower on the hill, made on other threads when somebody comes near, with the lift that goes up and down in it.
    public sealed partial class CityView
    {
        private const float TowerFar=175;
        private Material towerLook;
        private GameObject towerVeil;
        private Task<SpatialDrivingRoadPreset.SurfaceMesh[]> towerWork;
        private GameObject tower;
        private Transform towerCar;
        private readonly Transform[] towerLeaves=new Transform[6],towerDoors=new Transform[2];
        private readonly MeshFilter[] towerDigits=new MeshFilter[3];
        private readonly Mesh[] towerFigures=new Mesh[10];
        private float towerOpen;
        private Vector3 towerLobby;
        private static SpatialDrivingRoadPreset.SurfaceMesh[] MakeTower()
        {
            const float w=SpatialCityTower.Wide*2,c=SpatialCityTower.Car*2;var lobby=SpatialCityTower.Room(false,false);var deck=SpatialCityTower.Room(true,false);
            var list=new List<SpatialDrivingRoadPreset.SurfaceMesh>{lobby.Mesh.ToMesh(),deck.Mesh.ToMesh(),lobby.Signs.ToMesh(),deck.Signs.ToMesh(),new ShopRooms(ShopRooms.Fit.TowerShaft,w,w,3,1,0,false,false,false).Mesh.ToMesh(),
                new ShopRooms(ShopRooms.Fit.TowerCar,c,c,SpatialCityTower.CarTall,1,0,false,false,false).Mesh.ToMesh(),new ShopRooms(ShopRooms.Fit.TowerLeaf,1,1,3,1,0,false,false,false).Mesh.ToMesh()};
            for(int i=0;i<10;i++)list.Add(new ShopRooms(ShopRooms.Fit.TowerFigure,1,1,3,1,i,false,false,false).Mesh.ToMesh());
            // From 17 on: the boards of the hall, the deck and the cabin, the names outside, and the glass.
            list.Add(lobby.Boards.ToMesh());list.Add(deck.Boards.ToMesh());list.Add(new ShopRooms(ShopRooms.Fit.TowerCar,c,c,SpatialCityTower.CarTall,1,0,false,false,false).Boards.ToMesh());list.Add(SpatialCityTower.Names().ToMesh());list.Add(SpatialCityTower.Glazing(false).ToMesh());return list.ToArray();
        }
        public bool TowerShown=>tower!=null;
        private void ShowTower(Vector3 eye)
        {
            if(!SpatialCityTower.Here||roomLook==null)return;var top=SpatialCityTower.Top;float ex=eye.x-top.x,ez=eye.z-top.z;bool near=ex*ex+ez*ez<TowerFar*TowerFar;
            // From afar the windows only mirror; one looks through them when the rooms are there.
            if(towerVeil==null){var mesh=Build(SpatialCityTower.Glazing(true).ToMesh());meshes.Add(mesh);towerVeil=Item("Tower windows",root.transform,mesh,new[]{scenery.TryGetValue(SpatialCityScenery.Part.Glass,out var far)?far:dark}).gameObject;}
            bool veiled=!near||towerCar==null;if(towerVeil.activeSelf!=veiled)towerVeil.SetActive(veiled);
            if(tower==null)
            {
                if(!near)return;if(towerWork==null){towerWork=Task.Run(MakeTower);return;}if(!towerWork.IsCompleted)return;var work=towerWork;towerWork=null;if(work.IsFaulted){if(tower==null){Debug.LogException(work.Exception);tower=new GameObject("Tower");tower.transform.SetParent(root.transform,false);}return;}
                HangTower(work.Result);
            }
            if(tower.activeSelf!=near)tower.SetActive(near);if(!near||towerCar==null)return;if(towerLook!=null)towerLook.SetFloat("_Glow",shopGlow);
            var lift=SpatialCityTower.Lift;const float g=SpatialCityTower.Gap,low=SpatialCityTower.Low;towerCar.localPosition=SpatialCityTower.At(0,0,low+(float)lift.Rise);float k=(float)lift.Door;k=k*k*(3-2*k);
            for(int i=0;i<6;i++)
            {
                int floor=i/2;float open=floor==2||lift.Here==floor?k:0,side=(i%2==0?-1:1)*g*(.5f+.96f*open),b=floor==2?-1.49f:-1.64f,y=floor==0?low:floor==1?SpatialCityTower.High:low+(float)lift.Rise;towerLeaves[i].localPosition=SpatialCityTower.At(side,b,y);
            }
            int metres=(int)Math.Round(lift.Rise);for(int i=0;i<3;i++)
            {
                int left=i==0?metres/100:i==1?metres/10:metres;var f=towerDigits[i];bool shown=i==2||left>0;if(f.gameObject.activeSelf!=shown)f.gameObject.SetActive(shown);var mesh=towerFigures[left%10];if(f.sharedMesh!=mesh)f.sharedMesh=mesh;
            }
            // The glass doors of the hall.
            bool wanted=false;if(Walker.HasValue){var d=Walker.Value-towerLobby;wanted=d.x*d.x+d.z*d.z<3.2f*3.2f&&Math.Abs(d.y)<2;}towerOpen=Mathf.MoveTowards(towerOpen,wanted?1:0,Mathf.Min(Time.deltaTime,.1f)*1.7f);
            float o=towerOpen*towerOpen*(3-2*towerOpen);for(int i=0;i<2;i++)towerDoors[i].localPosition=SpatialCityTower.At((i==0?-1:1)*SpatialCityTower.Entry*(.5f+.94f*o),-11.2f,low);
        }
        private void HangTower(SpatialDrivingRoadPreset.SurfaceMesh[] made)
        {
            tower=new GameObject("Tower");tower.transform.SetParent(root.transform,false);var into=Quaternion.LookRotation(SpatialCityTower.Into);const float w=SpatialCityTower.Wide;
            Mesh Shape(int i){var d=made[i];if(d.Vertices.Length==0)return null;var m=new Mesh{name="Tower"};if(d.Vertices.Length>65000)m.indexFormat=IndexFormat.UInt32;m.vertices=d.Vertices;m.normals=d.Normals;m.SetUVs(0,d.Uv);m.SetTriangles(d.High,0);m.RecalculateBounds();m.UploadMeshData(true);meshes.Add(m);return m;}
            Transform Part(string name,Transform parent,Mesh mesh,Material look){var r=Item(name,parent,mesh,new[]{look});r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return r.transform;}
            for(int i=0;i<5;i++){var mesh=Shape(i);var look=i==2||i==3?signLook:roomLook;if(mesh==null||look==null)continue;var t=Part("Tower room",tower.transform,mesh,look);t.localPosition=SpatialCityTower.At(-w,-w,i==4?0:i%2==0?SpatialCityTower.Low:SpatialCityTower.High);t.localRotation=into;}
            var words=Resources.Load<Texture2D>("Surfaces/TowerSign");if(words!=null&&towerLook==null){towerLook=new Material(roomLook.shader){name="Tower boards"};towerLook.SetTexture("_MainTex",words);towerLook.SetFloat("_Glow",shopGlow);materials.Add(towerLook);}
            if(towerLook!=null){for(int i=0;i<2;i++){var t=Part("Tower boards",tower.transform,Shape(17+i),towerLook);t.localPosition=SpatialCityTower.At(-w,-w,i==0?SpatialCityTower.Low:SpatialCityTower.High);t.localRotation=into;}Part("Tower names",tower.transform,Shape(20),towerLook);}
            if(scenery.TryGetValue(SpatialCityScenery.Part.ShopGlass,out var clear))Part("Tower glass",tower.transform,Shape(21),clear);
            towerCar=new GameObject("Lift").transform;towerCar.SetParent(tower.transform,false);towerCar.localRotation=into;const float c=SpatialCityTower.Car;Part("Cabin",towerCar,Shape(5),roomLook).localPosition=new Vector3(-c,0,-c);
            if(towerLook!=null)Part("Cabin boards",towerCar,Shape(19),towerLook).localPosition=new Vector3(-c,0,-c);
            var leaf=Shape(6);for(int i=0;i<6;i++){towerLeaves[i]=Part("Lift door",tower.transform,leaf,roomLook);towerLeaves[i].localRotation=into;}
            for(int i=0;i<10;i++)towerFigures[i]=Shape(7+i);for(int i=0;i<3;i++){var d=Part("Figure",towerCar,towerFigures[0],roomLook);d.localPosition=new Vector3((1-i)*.13f,SpatialCityTower.DoorHigh+.065f,-c+.03f);towerDigits[i]=d.GetComponent<MeshFilter>();}
            var pane=scenery.TryGetValue(SpatialCityScenery.Part.ShopGlass,out var glass)?glass:null;var g=new MapBuilder();foreach(var way in new[]{Vector3.forward,Vector3.back})g.Quad(new Vector3(-.5f,.06f,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0),new Vector3(.5f,.06f,0),way);var sheet=Build(g.ToMesh());meshes.Add(sheet);
            if(pane!=null){var back=Part("Pane",towerCar,sheet,pane);back.localPosition=new Vector3(0,.14f,c-.01f);back.localScale=new Vector3(c*2-.1f,SpatialCityTower.CarTall-.28f,1);}
            towerLobby=SpatialCityTower.At(0,-SpatialCityTower.Wide,SpatialCityTower.Low);const float e=SpatialCityTower.Entry;for(int i=0;i<2;i++)
            {
                var door=towerDoors[i]=new GameObject("Tower door").transform;door.SetParent(tower.transform,false);door.localRotation=into;var frame=Part("Frame",door,FrameMesh(12),scenery.TryGetValue(SpatialCityScenery.Part.Storefront,out var paint)?paint:dark);frame.localPosition=new Vector3(-e*.5f,0,0);frame.localScale=new Vector3(e,SpatialCityTower.EntryHigh/2.38f,1);
                if(pane!=null)Part("Pane",door,sheet,pane).localScale=new Vector3(e*.92f,SpatialCityTower.EntryHigh*.97f,1);
            }
        }
    }
}
#endif
