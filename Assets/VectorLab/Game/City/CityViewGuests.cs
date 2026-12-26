#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // People in the shops: they stand there or sit at the tables, and exist only near the eye.
    public sealed partial class CityView
    {
        private const float FarGuest=40,DropGuest=70;
        private readonly Dictionary<int,DrawnPerson> guests=new Dictionary<int,DrawnPerson>();
        private readonly Dictionary<int,Material[]> indoors=new Dictionary<int,Material[]>();
        private float shopGlow;
        public float ShopGlow=>shopGlow;
        private Mesh phoneMesh;
        private Material phoneLook;
        // What somebody in the street does beside walking, by their number: most of them nothing.
        private static TownPeople.Kind Habit(int look)
        {switch(look%11){case 2:return TownPeople.Kind.Phone;case 5:return TownPeople.Kind.Text;case 7:case 9:return TownPeople.Kind.Waiting;case 0:case 4:return TownPeople.Kind.Look;default:return TownPeople.Kind.Idle;}}
        private TownPeople.Kind Doing(CityLife.Person q)
        {
            switch(q.Act)
            {
                case CityLife.Act.Chat:return q.Settled?q.Speaks(life.World.Time)?TownPeople.Kind.Talk:TownPeople.Kind.Listen:TownPeople.Kind.Idle;
                case CityLife.Act.Shop:return TownPeople.Kind.Look;case CityLife.Act.Boot:case CityLife.Act.Bonnet:return TownPeople.Kind.Idle;case CityLife.Act.Window:return TownPeople.Kind.Waiting;case CityLife.Act.Drink:return TownPeople.Kind.Idle;
                case CityLife.Act.Sit:return q.Seat<1||q.Look%3==0?TownPeople.Kind.Idle:q.Look%3==1?TownPeople.Kind.Text:TownPeople.Kind.Phone;
                // Some take a picture of it.
                case CityLife.Act.Stare:if(q.SpeaksUntil>life.World.Time)return TownPeople.Kind.Talk;if(q.HearsUntil>life.World.Time)return TownPeople.Kind.Listen;return q.Look%4==1?TownPeople.Kind.Text:TownPeople.Kind.Idle;
                default:return q.Carries?TownPeople.Kind.Idle:Habit(q.Look);
            }
        }
        // The telephone lies in the palm that is at the ear, or in the right one to read.
        private void ShowPhone(DrawnPerson d,TownPeople.Kind kind)
        {
            bool shown=kind==TownPeople.Kind.Phone||kind==TownPeople.Kind.Text;
            if(d.Phone==null)
            {
                if(!shown)return;
                if(phoneMesh==null)
                {
                    var b=new MapBuilder();b.Box(-.036f,.036f,-.074f,.074f,-.0045f,.0045f,true);phoneMesh=Build(b.ToMesh());meshes.Add(phoneMesh);phoneLook=Make("Telephone",new Color(.025f,.026f,.03f),0,.82f);
                }
                bool right=kind==TownPeople.Kind.Text||figures.Right(d.Look);var grip=new GripHand(d.Look,d.Look.Shapes[0],!right);var hand=right?TownPeople.Bone.RightHand:TownPeople.Bone.LeftHand;
                d.Phone=Item("Telephone",d.Bones[(int)hand],phoneMesh,new[]{phoneLook}).transform;d.Phone.localPosition=grip.Along*.095f+grip.Palm*.032f;d.Phone.localRotation=Quaternion.LookRotation(grip.Palm,grip.Along);
            }
            if(d.Phone.gameObject.activeSelf!=shown)d.Phone.gameObject.SetActive(shown);
        }
        // They stand in the light of the shop, which is not cast by any lamp.
        private Material[] Indoors(DrawnPerson d)
        {
            int number=d.Person.Look*7%figures.People.Length;if(indoors.TryGetValue(number,out var known))return known;
            var list=(Material[])d.Renderer.sharedMaterials.Clone();var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/PersonLit"):null;
            if(saved!=null)for(int i=0;i<2;i++)
            {
                var from=list[i];var m=list[i]=new Material(saved){name=from.name+" indoors"};materials.Add(m);var picture=from.GetTexture("_BaseColorMap");
                m.SetTexture("_BaseColorMap",picture);m.SetTexture("_EmissiveColorMap",picture);m.SetTexture("_NormalMap",from.GetTexture("_NormalMap"));m.SetFloat("_Smoothness",from.GetFloat("_Smoothness"));Light(m);
            }
            indoors.Add(number,list);return list;
        }
        private void Light(Material m){float k=shopGlow*.62f;RenderMaterials.SetGlow(m,new Color(k,k*.97f,k*.92f));}
        private void LightGuests(float glow)
        {shopGlow=glow;foreach(var list in indoors.Values)for(int i=0;i<2;i++)Light(list[i]);}
        private void DrawGuests(Vector3 eye,bool jump)
        {
            if(figures==null)return;
            float guestScale=Mathf.Lerp(.55f,1f,DetailScale),farGuest=FarGuest*guestScale,dropGuest=DropGuest*guestScale;
            var all=SpatialCityScenery.Guests;int room=jump?200:1;
            for(int i=0;i<all.Count;i++)
            {
                var g=all[i];float dx=g.Position.x-eye.x,dz=g.Position.z-eye.z,away=(float)Math.Sqrt(dx*dx+dz*dz);bool there=guests.TryGetValue(i,out var d);
                if(!there)
                {
                    if(away>farGuest||room--<=0)continue;
                    d=Show(new CityLife.Person{Look=g.Look});d.Renderer.sharedMaterials=Indoors(d);d.Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;d.Root.name="Guest";d.Root.transform.localPosition=g.Position;
                    d.Root.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(g.Heading),0,(float)Math.Sin(g.Heading)));guests.Add(i,d);
                }
                if(away>dropGuest){UnityEngine.Object.Destroy(d.Root);guests.Remove(i);continue;}
                bool seen=away<farGuest+5;if(d.Renderer.enabled!=seen)d.Renderer.enabled=seen;if(!seen)continue;
                int level=away<7?0:away<16?1:2;if(level!=d.Level){d.Level=level;d.Renderer.sharedMesh=d.Meshes[level];}
                // Behind walls and behind the eye nobody needs to breathe.
                if(there&&!d.Renderer.isVisible&&!errands.ContainsKey(i))continue;
                bool sent=errands.TryGetValue(i,out var errand);if(sent)Stand(d,errand.At,errand.Heading);
                Vector3 pelvis;bool near=away<9;
                if(near)
                {
                    // Whoever works in a shop walks on a level floor.
                    if(d.Motion==null){d.Motion=new WalkerMotion(figures,d.Look,g.Look);d.Ground=(a,b)=>0;}if(!d.Moving)d.Motion.Reset();var at=(sent?errand.At:g.Position)/d.Scale;
                    d.Motion.Pose(at.x,at.z,sent?errand.Heading:g.Heading,sent?errand.Stride:0,sent?errand.Speed:0,clock+g.Look*2.9,0,false,sent?errand.Kind:g.Kind,sent?0:-1,0,false,step,d.Ground,turns,out pelvis);
                    if(sent)Stand(d,errand.At,d.Motion.Facing);
                }
                else figures.Pose(d.Look,sent?errand.Stride:0,sent?errand.Speed:0,clock+g.Look*2.9,0,turns,out pelvis,sent?errand.Kind:g.Kind,false,sent?0:-1);if(!near)ArmRoom.Of(d.Look).Keep(turns,pelvis);
                if(sent&&errand.Reach>.001f){if(!lidPoses.TryGetValue(-1-i,out var arm))lidPoses.Add(-1-i,arm=new FootPose(figures,d.Look));arm.Hand(turns,pelvis,Quaternion.Inverse(d.Root.transform.localRotation)*(errand.Hand-d.Root.transform.localPosition)/d.Scale,errand.Reach);}
                d.Moving=near;ShowPhone(d,g.Kind);
                d.Bones[0].localPosition=pelvis;for(int b=0;b<d.Bones.Length;b++){var t=turns[b];d.Bones[b].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
            }
        }
    }
}
#endif
