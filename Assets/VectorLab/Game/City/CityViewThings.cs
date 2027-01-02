#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // What people wear and carry: hats, glasses, headphones, bags on the back; shopping, a box in both arms, a cup;
    // knife and fork at a table; and the bicycles of the town.
    public sealed partial class CityView
    {
        private const float FarWorn=280,FarBike=480,FarWithin=135;
        private sealed class Worn{public Mesh[] Hats=new Mesh[5];public Mesh Glasses,Headphones,Pack,Straps;public CityLooks.Fit Fit;public GripHand Left,Right;}
        private sealed class DrawnBike{public GameObject Root;public Transform Saddle,Post,Cranks;public GameObject Bag;public readonly Transform[] Wheels=new Transform[2];public float Rolled,Turned,Stands=1,Lean;}
        private readonly Dictionary<int,Worn> worn=new Dictionary<int,Worn>();
        private static readonly Color[] Cloths={new Color(.06f,.065f,.075f),new Color(.10f,.14f,.23f),new Color(.24f,.10f,.11f),new Color(.56f,.53f,.47f),new Color(.16f,.20f,.17f),new Color(.34f,.26f,.19f),new Color(.24f,.25f,.27f),new Color(.42f,.34f,.24f)},
            Straws={new Color(.56f,.47f,.34f),new Color(.62f,.55f,.43f),new Color(.22f,.17f,.13f),new Color(.10f,.10f,.11f)},
            Frames={new Color(.05f,.055f,.06f),new Color(.12f,.26f,.42f),new Color(.45f,.08f,.07f),new Color(.72f,.72f,.70f),new Color(.12f,.30f,.24f),new Color(.62f,.42f,.12f),new Color(.36f,.38f,.41f),new Color(.44f,.60f,.62f)};
        private readonly Dictionary<int,Material> thingLooks=new Dictionary<int,Material>();
        private Mesh boxMesh,packMesh,cupMesh,glassMesh,forkMesh,bikeFrame,bikeDark,bikeMetal,bikeSaddle,bikePost,bikeTyre,bikeRim,bikeCranks;
        // The look of a thing by its sort: 0 cloth, 10 straw, 20 paint of a bicycle, 30 others.
        private Material Thing(int id)
        {
            if(thingLooks.TryGetValue(id,out var m))return m;
            m=id<10?Make("Cloth "+id,Cloths[id],0,.10f):id<20?Make("Straw "+id,Straws[id-10],0,.16f):id<30?Make("Bicycle "+id,Frames[id-20],.15f,.76f):id==30?Make("Black plastic",new Color(.03f,.03f,.033f),0,.55f):id==31?Make("Tyre of a bicycle",new Color(.035f,.035f,.036f),0,.2f):
                id==32?Make("Bright metal",new Color(.62f,.63f,.64f),.9f,.72f):id==33?Make("Carton",new Color(.45f,.32f,.19f),0,.14f):id==34?Make("Paper cup",new Color(.80f,.78f,.73f),0,.3f):id==35?Make("Beer",new Color(.72f,.42f,.07f),0,.93f):Make("Wrapped goods",new Color(.36f,.55f,.70f),0,.72f);
            // Beer is drunk indoors, where no lamp lights it.
            if(id==35)RenderMaterials.SetGlow(m,new Color(.36f,.20f,.03f));
            if(id<20||id>=30)RenderMaterials.AdoptFade(m,true);
            thingLooks.Add(id,m);return m;
        }
        private Mesh Shaped(MapBuilder b)=>Build(b.ToMesh());

        // ---- Worn ----

        public CityLooks.Set LooksOf(CityLife.Person p){int i=life.People.IndexOf(p);return i>=0&&i<people.Count?people[i].Set:default;}

        private Worn WornBy(DrawnPerson d){if(!worn.TryGetValue(d.Figure,out var w))worn.Add(d.Figure,w=new Worn{Fit=new CityLooks.Fit(d.Look)});return w;}
        private void Wear(DrawnPerson d,CityLooks.Set s)
        {
            if(s.Hat==CityLooks.Hat.None&&!s.Glasses&&!s.Headphones&&!s.Pack)return;var w=WornBy(d);var head=d.Bones[(int)TownPeople.Bone.Head];
            void On(string name,Transform bone,Mesh mesh,int look){var r=Item(name,bone,mesh,new[]{Thing(look)});r.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;d.Worn.Add(r);}
            if(s.Hat!=CityLooks.Hat.None){int k=(int)s.Hat;w.Hats[k]??=Shaped(w.Fit.Hat(s.Hat));On("Hat",head,w.Hats[k],s.Hat==CityLooks.Hat.Brim?10+s.Colour%Straws.Length:s.Colour%Cloths.Length);}
            if(s.Glasses){w.Glasses??=Shaped(w.Fit.Glasses());On("Glasses",head,w.Glasses,30);}
            if(s.Headphones){w.Headphones??=Shaped(w.Fit.Headphones());On("Headphones",head,w.Headphones,s.Colour%3==0?34:30);}
            if(s.Pack){if(w.Pack==null){w.Pack=Shaped(w.Fit.Pack(out var straps));w.Straps=Shaped(straps);}var back=d.Bones[(int)TownPeople.Bone.Spine2];int c=(s.Colour+3)%Cloths.Length;On("Pack",back,w.Pack,c);On("Straps",back,w.Straps,c);}
        }
        private static void ShowWorn(DrawnPerson d,bool shown,bool casts)
        {
            // Who sits down puts the bag beside the chair, out of sight.
            if(d.Worn.Count==0)return;foreach(var r in d.Worn){bool on=shown&&(d.Person.Seat<.3||r.transform.parent!=d.Bones[(int)TownPeople.Bone.Spine2]);if(r.enabled!=on)r.enabled=on;if(shown)Cast(r,casts);}}

        private static void HideHeld(DrawnPerson d){void Hide(Transform thing){if(thing is not null&&thing!=null&&thing.gameObject.activeSelf)thing.gameObject.SetActive(false);}Hide(d.Umbrella);Hide(d.Phone);Hide(d.Parcel);Hide(d.Thing);}

        // ---- In the hands ----

        // A box, a pack, a cup, a glass or a fork; one at a time.
        private void Show(DrawnPerson d,int thing)
        {
            if(d.Held==thing)return;d.Held=thing;if(d.Thing!=null){UnityEngine.Object.Destroy(d.Thing.gameObject);d.Thing=null;}if(thing==0)return;
            var item=new GameObject("In the hands").transform;item.SetParent(d.Root.transform,false);d.Thing=item;
            void Part(Mesh mesh,int look,Vector3 at){var r=Item("Part",item,mesh,new[]{Thing(look)});r.transform.localPosition=at;}
            switch(thing)
            {
                case 1:if(boxMesh==null){var b=new MapBuilder();b.Box(-.19f,.19f,-.13f,.13f,-.14f,.14f,true);boxMesh=Shaped(b);}Part(boxMesh,33,Vector3.zero);break;
                case 2:
                    // Six bottles in foil, or paper rolls, by a loop on top.
                    if(packMesh==null){var b=new MapBuilder();for(int i=0;i<6;i++){float x=(i%3-1)*.082f,z=(i/3-.5f)*.082f;b.Rod(new Vector3(x,-.27f,z),new Vector3(x,-.06f,z),.041f,.041f,12);b.Rod(new Vector3(x,-.06f,z),new Vector3(x,-.01f,z),.041f,.016f,12);b.Rod(new Vector3(x,-.01f,z),new Vector3(x,.01f,z),.016f,.016f,8);}foreach(float s in new[]{-1f,1f})b.Rod(new Vector3(s*.08f,-.05f,0),new Vector3(s*.02f,.055f,0),.006f,.006f,5);b.Rod(new Vector3(-.02f,.055f,0),new Vector3(.02f,.055f,0),.007f,.007f,5);packMesh=Shaped(b);}
                {
                    Part(packMesh,36,Vector3.zero);break;
                }
                case 3:if(cupMesh==null){var b=new MapBuilder();b.Rod(new Vector3(0,-.055f,0),new Vector3(0,.05f,0),.029f,.039f,14);b.Rod(new Vector3(0,.05f,0),new Vector3(0,.06f,0),.041f,.038f,14);cupMesh=Shaped(b);}Part(cupMesh,34,Vector3.zero);break;
                case 4:if(glassMesh==null){var b=new MapBuilder();b.Rod(new Vector3(0,-.07f,0),new Vector3(0,.055f,0),.029f,.036f,14);glassMesh=Shaped(b);}Part(glassMesh,35,Vector3.zero);Part(Froth(),34,Vector3.up*.055f);break;
                default:if(forkMesh==null){var b=new MapBuilder();b.Rod(new Vector3(0,0,-.07f),new Vector3(0,0,.07f),.0035f,.0025f,6);b.Box(-.011f,.011f,-.0014f,.0014f,.07f,.084f,true);for(int i=0;i<4;i++){float x=-.0093f+i*.0062f;b.Rod(new Vector3(x,0,.083f),new Vector3(x,.002f,.118f),.0015f,.0008f,5);}forkMesh=Shaped(b);}Part(forkMesh,32,Vector3.zero);break;
            }
        }
        private Mesh frothMesh;
        private Mesh Froth(){if(frothMesh==null){var b=new MapBuilder();b.Rod(Vector3.zero,new Vector3(0,.016f,0),.0365f,.036f,14);frothMesh=Shaped(b);}return frothMesh;}
        private FootPose PoseOf(DrawnPerson d){if(!lidPoses.TryGetValue(d.Number,out var pose))lidPoses.Add(d.Number,pose=new FootPose(figures,d.Look));return pose;}
        // The arms go to what they hold; turns are those of the whole body before they are drawn.
        private void Carry(DrawnPerson d,CityLife.Person q,Vector3 pelvis,bool still,bool umbrella)
        {
            bool table=q.Act==CityLife.Act.Table&&q.Seat>.5&&q.Eats;var pub=q.Aim==CityLife.Aim.Pub;
            int thing=still?0:table?pub?4:q.Aim==CityLife.Aim.Coffee?3:5:q.Load==CityLife.Load.Box?1:q.Load==CityLife.Load.Pack?2:q.Load==CityLife.Load.Cup&&!umbrella&&q.Act!=CityLife.Act.Lock&&!q.Within?3:0;
            Show(d,thing);if(thing==0)return;if(thing==2){HandHold.Hangs(d.Look,LeftOf(d),turns,pelvis,out var by,out var across);d.Thing.localPosition=by+Vector3.down*.055f;d.Thing.localRotation=Quaternion.LookRotation(across);return;}var pose=PoseOf(d);
            if(thing==1)
            {
                var at=pelvis+new Vector3(0,.14f,.335f);HandHold.Box(d.Look,pose,LeftOf(d),RightOf(d),turns,pelvis,at,.19f);d.Thing.localPosition=at;d.Thing.localRotation=Quaternion.identity;return;
            }
            // From the table to the mouth and back, or before the chest on the way.
            Vector3 rest=pelvis+(table?new Vector3(.17f,.27f,.36f):new Vector3(.19f,.20f,.27f));double every=table?thing==5?4.6:8.5:17,t=(clock+q.Look*1.7)%every;float up=(float)(t<.9?t/.9:t<1.9?1:t<2.8?(2.8-t)/.9:0);up=up*up*(3-2*up);if(table)up*=(float)Math.Max(0,Math.Min(1,(q.Seat-.8)*5));
            if(up>0&&thing==5)turns[(int)TownPeople.Bone.Spine1]=TownPeople.Turn.About(0,7*up)*turns[(int)TownPeople.Bone.Spine1];
            var fit=WornBy(d).Fit;var head=TownPeople.Reach(d.Look,turns,pelvis,TownPeople.Bone.Head,out var turned);var mouth=head+turned*(fit.Mouth-d.Look.Joints[(int)TownPeople.Bone.Head]);
            var hold=Vector3.Lerp(rest,mouth+new Vector3(.02f,thing==5?-.02f:-.035f,thing==5?.09f:.045f),up);
            // Upright between fingers and thumb, tipped to drink; a fork points out of the fist, down to the plate or into the mouth.
            var axis=thing==5?Vector3.Lerp(new Vector3(-.45f,-.62f,.64f),new Vector3(-.62f,.10f,-.78f),up).normalized:Quaternion.Euler(-48*up,0,0)*Vector3.up;var fingers=thing==5?Vector3.Lerp(new Vector3(-.75f,-.1f,-.5f),new Vector3(-.5f,.6f,.3f),up):Vector3.Lerp(new Vector3(-.62f,0,.78f),new Vector3(-.88f,.1f,.40f),up);
            HandHold.Round(d.Look,pose,RightOf(d),turns,pelvis,hold,axis,fingers.normalized,thing==5?.006f:.036f,1,out var held,out var way);d.Thing.localPosition=held;d.Thing.localRotation=thing==5?Quaternion.LookRotation(way):Quaternion.FromToRotation(Vector3.up,way);
        }
        // Drink in the legs: the body rolls over the feet.
        private void Reel(CityLife.Person q)
        {
            double t=clock*.9+q.Look;double left=Math.Sin(t*1.3)*6+Math.Sin(t*2.17)*3,ahead=5+Math.Sin(t*.83)*5;
            void Add(TownPeople.Bone b,double f,double l){int i=(int)b;turns[i]=TownPeople.Turn.About(2,l)*TownPeople.Turn.About(0,f)*turns[i];}
            Add(TownPeople.Bone.Spine,ahead*.5,left*.5);Add(TownPeople.Bone.Spine2,ahead*.5,left*.5);Add(TownPeople.Bone.Neck,Math.Sin(t*.6)*5,-left*.3);Add(TownPeople.Bone.Head,3,-left*.2);
        }

        // ---- Bicycles ----

        private DrawnBike NewBike(CityLife.Person q)
        {
            if(bikeFrame==null){bikeFrame=Shaped(CityBike.Frame());bikeDark=Shaped(CityBike.Dark());bikeMetal=Shaped(CityBike.Metal());bikeSaddle=Shaped(CityBike.Saddle());bikePost=Shaped(CityBike.Post());bikeTyre=Shaped(CityBike.Tyre());bikeRim=Shaped(CityBike.Rim());bikeCranks=Shaped(CityBike.Cranks());}
            var b=new DrawnBike{Root=new GameObject("Bicycle")};b.Root.transform.SetParent(root.transform,false);Transform Part(string name,Transform by,Mesh mesh,int look,bool casts=true){var r=Item(name,by,mesh,new[]{Thing(look)});r.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;if(!casts)r.shadowCastingMode=ShadowCastingMode.Off;return r.transform;}
            var t=b.Root.transform;Part("Frame",t,bikeFrame,20+(int)(CityLooks.Roll(q.Look,11)*Frames.Length));Part("Grips",t,bikeDark,30);Part("Bar",t,bikeMetal,32);b.Saddle=Part("Saddle",t,bikeSaddle,30);b.Post=Part("Post",t,bikePost,32);b.Cranks=Part("Cranks",t,bikeCranks,32,false);b.Cranks.localPosition=CityBike.Pedals;
            for(int i=0;i<2;i++){var w=new GameObject("Wheel").transform;w.SetParent(t,false);w.localPosition=new Vector3(0,CityBike.Wheel,i==0?CityBike.Rear:CityBike.Front);Part("Tyre",w,bikeTyre,31);Part("Rim",w,bikeRim,32,false);b.Wheels[i]=w;}
            return b;
        }
        // False when they are on foot. The turns of the body are filled when they ride.
        private bool Ride(DrawnPerson d,CityLife.Person q,Vector3 place,Quaternion facing,double gaze,bool body,out Vector3 pelvis)
        {
            pelvis=default;var b=d.Bike;bool on=q.Bike.On,down=q.Lying>0;float speed=(float)q.Velocity.Length;b.Root.transform.localScale=Vector3.one*d.Scale;
            Vector3 at=place;var turned=facing;bool shown=(place-seenFrom).sqrMagnitude<Far(FarBike)*Far(FarBike);
            if(!on)
            {
                at=new Vector3((float)q.Bike.At.X,0,(float)q.Bike.At.Z);at.y=(float)SpatialCity.Height(at.x,at.z,out _,out _);turned=Quaternion.LookRotation(new Vector3((float)Math.Cos(q.Bike.Heading),0,(float)Math.Sin(q.Bike.Heading)))*Quaternion.Euler(0,0,7);shown=(at-seenFrom).sqrMagnitude<Far(FarBike)*Far(FarBike);
            }
            else if(down){turned=facing*Quaternion.Euler(0,0,(float)Math.Min(1,q.Lying*3)*-82);at+=facing*new Vector3(-.25f,.05f,.1f)*(float)Math.Min(1,q.Lying*3);}
            if(b.Root.activeSelf!=shown)b.Root.SetActive(shown);if(!shown)return false;
            // Shopping rides behind the saddle.
            bool bag=on&&!down&&q.Carries;if(bag&&b.Bag==null){Parcels();b.Bag=Item("Shopping",b.Root.transform,parcelMesh,new[]{parcelLook}).gameObject;b.Bag.transform.localPosition=new Vector3(0,.735f,-.44f);}if(b.Bag!=null&&b.Bag.activeSelf!=bag)b.Bag.SetActive(bag);
            b.Root.transform.localPosition=at;if(!on||down){b.Root.transform.localRotation=turned;b.Stands=1;return false;}
            b.Stands=Mathf.MoveTowards(b.Stands,speed<.45f?1:0,step*2.6f);float s=b.Stands*b.Stands*(3-2*b.Stands);
            b.Rolled=(b.Rolled+speed*step/(CityBike.Wheel*d.Scale)*Mathf.Rad2Deg)%360;b.Turned=(b.Turned+speed*step/(CityBike.Wheel*2.5f)*Mathf.Rad2Deg)%360;foreach(var w in b.Wheels)w.localRotation=Quaternion.Euler(b.Rolled,0,0);b.Cranks.localRotation=Quaternion.Euler(b.Turned,0,0);
            // It leans into a bend.
            float lean=Mathf.Clamp((float)Math.IEEERemainder(q.Heading-q.HeadingBefore,2*Math.PI)/(float)CityLife.Dt*speed/9.81f*50,-14,14);b.Lean=Mathf.Lerp(b.Lean,lean,1-Mathf.Exp(-5*step));b.Root.transform.localRotation=turned*Quaternion.Euler(0,0,b.Lean);
            if(!body)return true;CityBike.Ride(figures,PoseOf(d),clock+q.Look*3.7,b.Turned*Mathf.Deg2Rad,s,gaze,turns,out pelvis,out float saddle);b.Saddle.localPosition=new Vector3(0,saddle,-.205f);b.Post.localPosition=b.Saddle.localPosition;return true;
        }
    }
}
#endif
