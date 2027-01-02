#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The doors of the shops near the eye. They swing away from whoever goes in or out and close by themselves,
    // slowly at the end like doors with a closer. And the light in the halls where cars are mended.
    public sealed partial class CityView
    {
        private const float FarDoor=145;
        private sealed class ShopDoor{public SpatialCityPlaces.Place Place;public Transform Root;public Renderer[] Renderers;public Quaternion Shut;public float Open,Speed,Side=1,Pushed,Fade;}
        private readonly Dictionary<int,ShopDoor> doors=new Dictionary<int,ShopDoor>();
        private readonly List<int> goneDoors=new List<int>();
        private Mesh doorGlass,doorHandle;
        private Light[] hall;
        // The door the player uses, -1 for none.
        public int PlayersDoor=-1;
        // How far somebody is before the door, on the side from which it was opened, and to its right.
        private static void Before(ShopDoor d,double x,double z,out float ahead,out float aside)
        {
            var way=d.Place.Way;float dx=(float)x-d.Place.Door.x,dz=(float)z-d.Place.Door.z,inside=dx*way.x+dz*way.z;if(d.Open<.02f)d.Side=inside<=0?1:-1;ahead=-d.Side*inside;aside=d.Side*(dx*way.z-dz*way.x);
        }
        // Where somebody lays a palm on a shop door leaf: the point on the leaf, the push direction, and which hand.
        private static bool PalmOn(ShopDoor d,double x,double z,out Vector3 palm,out Vector3 into,out bool left,out float ahead)
        {
            palm=into=default;left=false;ahead=99;Before(d,x,z,out ahead,out float aside);if(!DoorPush.Touches(ahead,aside,d.Open))return false;
            var turn=d.Root.localRotation;into=turn*new Vector3(0,0,-d.Side);palm=d.Root.localPosition+turn*new Vector3((d.Place.Mirrored?-1:1)*d.Place.Wide*DoorPush.Grip,DoorPush.High,d.Side*.024f);
            // The free edge lies on that side of them.
            var edge=d.Shut*new Vector3(d.Place.Mirrored?-1:1,0,0);var way=d.Place.Way*d.Side;left=edge.x*way.z-edge.z*way.x<0;return true;
        }
        // Where the player lays a palm on the door they walk up to: the place on the leaf, the way they push, and the hand. False when there is none.
        public bool DoorPalm(TrafficVector at,out Vector3 palm,out Vector3 into,out bool left,out float ahead)
        {
            palm=into=default;left=false;ahead=99;if(PlayersDoor<0||!doors.TryGetValue(PlayersDoor,out var d))return false;
            return PalmOn(d,at.X,at.Z,out palm,out into,out left,out ahead);
        }
        // Where a citizen lays a palm on the shop door they are walking through.
        private bool DoorPalmFor(CityLife.Person q,double heading,out Vector3 palm,out Vector3 into,out bool left)
        {
            palm=into=default;left=false;int at=q.Taken>=0?q.Taken:life.ShopOf(q);if(at<0||!doors.TryGetValue(at,out var d))return false;
            if(!PalmOn(d,q.Position.X,q.Position.Z,out palm,out into,out left,out float ahead)||ahead<-.15f)return false;
            return Math.Cos(heading)*into.x+Math.Sin(heading)*into.z>.25;
        }
        public float DoorOpen(int place)=>doors.TryGetValue(place,out var d)?d.Open:0;
        private readonly List<SpatialCityPlaces.Place> doorCandidates=new List<SpatialCityPlaces.Place>();
        private Vector3 doorEye;
        private int placeCount=-1;
        private void ShowDoors(Vector3 eye,float seconds,bool jump)
        {
            foreach(var d in doors.Values)
            {
                d.Pushed=0;float dx=d.Place.At.x-eye.x,dz=d.Place.At.z-eye.z,dist=Mathf.Sqrt(dx*dx+dz*dz);
                float target=Mathf.Clamp01((FarDoor+15f-dist)/15f);
                d.Fade=jump?target:Mathf.MoveTowards(d.Fade,target,Mathf.Min(seconds,.08f)*2.8f);
                if(dist>FarDoor+15f&&d.Fade<=.01f){goneDoors.Add(d.Place.Id);continue;}
                if(d.Renderers!=null)for(int ri=0;ri<d.Renderers.Length;ri++)RenderMaterials.SetFade(d.Renderers[ri],d.Fade,d.Fade);
            }
            foreach(int id in goneDoors){UnityEngine.Object.Destroy(doors[id].Root.gameObject);doors.Remove(id);}goneDoors.Clear();
            int room=jump?8:2;
            var places=SpatialCityPlaces.All;
            const float margin=16,range=FarDoor+margin+1;
            if(jump || placeCount!=places.Count || (eye-doorEye).sqrMagnitude>=margin*margin)
            {
                doorEye=eye;placeCount=places.Count;doorCandidates.Clear();
                foreach(var p in places)
                    if(p.Kind==SpatialCityPlaces.Kind.Shop&&Flat(p.At,eye)<=range*range)doorCandidates.Add(p);
            }
            foreach(var p in doorCandidates)
            {
                float dx=p.At.x-eye.x,dz=p.At.z-eye.z;if(dx*dx+dz*dz>FarDoor*FarDoor||doors.ContainsKey(p.Id))continue;
                if(room--<=0)break;doors.Add(p.Id,Hang(p,jump));
            }
            // Citizens push shop doors open by hand as they walk through, rather than triggering an automatic opener.
            if(doors.Count!=0)foreach(var person in life.People)
            {
                int at=person.Taken>=0?person.Taken:life.ShopOf(person);if(at<0||!doors.TryGetValue(at,out var d))continue;
                double x=person.Position.X-d.Place.Door.x,z=person.Position.Z-d.Place.Door.z;if(x*x+z*z>=1.35*1.35)continue;
                Before(d,person.Position.X,person.Position.Z,out float ahead,out float aside);
                if(Math.Abs(aside)<(ahead<0?1.1f:.72f))d.Pushed=Math.Max(d.Pushed,DoorPush.Open(ahead,d.Place.Wide));
            }
            foreach(var d in doors.Values)
            {
                if(d.Place.Id==PlayersDoor&&Walker.HasValue){Before(d,Walker.Value.x,Walker.Value.z,out float ahead,out float aside);if(Math.Abs(aside)<(ahead<0?1.1f:.72f))d.Pushed=Math.Max(d.Pushed,DoorPush.Open(ahead,d.Place.Wide));}
                if(d.Open<=0&&d.Pushed<=0)continue;
                // Closer brings the leaf back, slower before the frame; by hand it opens just as far as whoever pushes it has come.
                float to=-(.16f+.55f*d.Open);d.Speed=Mathf.MoveTowards(d.Speed,to,seconds*9);d.Open=Mathf.Clamp01(d.Open+d.Speed*seconds);if(d.Open==0||d.Open==1)d.Speed=0;
                if(d.Open<=d.Pushed){d.Open=Mathf.MoveTowards(d.Open,d.Pushed,seconds*4.5f);d.Speed=0;}
                d.Root.localRotation=d.Shut*Quaternion.Euler(0,(d.Place.Mirrored?-1:1)*DoorPush.Swing*d.Side*d.Open,0);
            }
        }
        private ShopDoor Hang(SpatialCityPlaces.Place p,bool jump)
        {
            if(doorGlass==null)
            {
                // One metre wide from the hinge to +x, the street on +z.
                const float top=2.38f;
                var g=new MapBuilder();g.Quad(new Vector3(.045f,.15f,0),new Vector3(.045f,top-.07f,0),new Vector3(.955f,top-.07f,0),new Vector3(.955f,.15f,0),Vector3.forward);g.Quad(new Vector3(.955f,.15f,0),new Vector3(.955f,top-.07f,0),new Vector3(.045f,top-.07f,0),new Vector3(.045f,.15f,0),Vector3.back);doorGlass=Build(g.ToMesh());
                var h=new MapBuilder();foreach(float s in new[]{-1f,1f}){h.Rod(new Vector3(.90f,.83f,s*.065f),new Vector3(.90f,1.33f,s*.065f),.012f,.012f,8);foreach(float y in new[]{.9f,1.26f})h.Rod(new Vector3(.90f,y,0),new Vector3(.90f,y,s*.065f),.008f,.008f,6,false);}doorHandle=Build(h.ToMesh());
            }
            var root_=new GameObject("Shop door").transform;root_.SetParent(root.transform,false);root_.localPosition=p.Hinge;
            var leaf=new GameObject("Leaf").transform;leaf.SetParent(root_,false);leaf.localScale=new Vector3(p.Mirrored?-p.Wide:p.Wide,1,1);
            var rFrame=Item("Frame",leaf,FrameMesh(p.Frame),new[]{scenery.TryGetValue(SpatialCityScenery.Part.Storefront,out var paint)?paint:dark});
            var rHandle=Item("Handle",leaf,doorHandle,new[]{metal});
            Renderer rPane=null;
            if(scenery.TryGetValue(SpatialCityScenery.Part.ShopGlass,out var pane)){rPane=Item("Pane",leaf,doorGlass,new[]{pane});rPane.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
            var renderers=rPane!=null?new Renderer[]{rFrame,rHandle,rPane}:new Renderer[]{rFrame,rHandle};
            float initialFade=jump?1f:.01f;
            for(int ri=0;ri<renderers.Length;ri++)RenderMaterials.SetFade(renderers[ri],initialFade,initialFade);
            var shut=Quaternion.LookRotation(p.Way*-1);root_.localRotation=shut;return new ShopDoor{Place=p,Root=root_,Renderers=renderers,Shut=shut,Fade=initialFade};
        }
        private void BuildHalls(IDaytimeRenderer lights)
        {
            var b=new MapBuilder();for(int k=0;k<SpatialCityStation.Sites.Length;k++){var c=SpatialCityStation.Workshop(k);foreach(float x in new[]{-2.2f,1.4f})foreach(float z in new[]{-2.1f,2.1f})b.Box(c.x+x-.6f,c.x+x+.6f,SpatialCityScenery.HallHigh-.10f,SpatialCityScenery.HallHigh-.075f,c.z+z-.065f,c.z+z+.065f,true);}
            Item("Hall lamps",root.transform,Build(b.ToMesh()),new[]{Lit("Hall lamp",new Color(3.2f,3.3f,3.3f))}).shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            hall=new Light[lights!=null?2:0];
            for(int i=0;i<hall.Length;i++){hall[i]=lights.CreateFloodLight(root.transform,Vector3.up*4,Vector3.down);hall[i].name="Hall light";hall[i].range=9;hall[i].spotAngle=150;hall[i].color=new Color(.95f,.98f,1);hall[i].enabled=false;}
        }
        private const float HallLight=1700,HallByDay=190000;
        private void ShowHalls(Vector3 eye,float lamps)
        {
            int best=-1;if(!Deep){float far=70*70;for(int k=0;k<SpatialCityStation.Sites.Length;k++){float d=(SpatialCityStation.Workshop(k)-eye).sqrMagnitude;if(d<far){far=d;best=k;}}}
            for(int i=0;i<hall.Length;i++)
            {if(hall[i].enabled!=best>=0)hall[i].enabled=best>=0;if(best<0)continue;var c=SpatialCityStation.Workshop(best);hall[i].transform.localPosition=new Vector3(c.x-.4f,SpatialCityScenery.HallHigh-.2f,c.z+(i==0?-2:2));hall[i].intensity=Mathf.Lerp(HallByDay,HallLight,lamps);}
        }
    }
}
#endif
