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
        private TownPeople.Kind Habit(int look)
        {
            // Everybody finds something else to do after a while; nobody at the telephone is there all day.
            int while_=(int)((life.World.Time+look*7.3)/48);switch((look+while_*3)%11){case 2:return TownPeople.Kind.Phone;case 5:return TownPeople.Kind.Text;case 7:case 9:return TownPeople.Kind.Waiting;case 0:case 4:return TownPeople.Kind.Look;default:return TownPeople.Kind.Idle;}
        }
        // For pictures: what somebody does with their arms.
        public TownPeople.Kind KindOf(CityLife.Person q)=>Doing(q);
        private TownPeople.Kind Doing(CityLife.Person q)
        {
            // On the telephone for help, or filming what happened.
            if(q.Duty==CityLife.Duty.Calls)return TownPeople.Kind.Phone;if(q.Duty!=CityLife.Duty.None)return TownPeople.Kind.Idle;if(q.Watches!=null&&!q.Sent)return q.Look%5==0?TownPeople.Kind.Text:q.Look%5==1?TownPeople.Kind.Talk:TownPeople.Kind.Look;
            if(q.Bike!=null||q.Runner||life.Tipsy(q))switch(q.Act){case CityLife.Act.None:return TownPeople.Kind.Idle;}
            double now=life.World.Time;switch(q.Act)
            {
                case CityLife.Act.Browse:return TownPeople.Kind.Look;
                // At a window high over the town: a look, a picture, or somebody has to hear of it.
                case CityLife.Act.View:switch(q.Look%4){case 0:return TownPeople.Kind.Text;case 1:return TownPeople.Kind.Phone;case 2:return TownPeople.Kind.Look;default:return TownPeople.Kind.Waiting;}
                case CityLife.Act.Hail:return TownPeople.Kind.Waiting;case CityLife.Act.Lock:return TownPeople.Kind.Idle;case CityLife.Act.Serve:return ((int)(now/3.3+q.Look*.7))%2==0?TownPeople.Kind.Talk:TownPeople.Kind.Waiting;
                case CityLife.Act.Await:return q.Look%3==0?TownPeople.Kind.Waiting:q.Look%3==1?TownPeople.Kind.Text:TownPeople.Kind.Look;
                case CityLife.Act.Table:
                {
                    var other=q.Friend??q.With;if(q.Seat<1)return TownPeople.Kind.Idle;if(other!=null&&other.Act==CityLife.Act.Table&&other.Seat>=1)return ((int)Math.Floor(now/4.3)+(other.Look<q.Look?1:0))%2==0?TownPeople.Kind.Talk:TownPeople.Kind.Listen;
                    return q.Eats||q.Look%3==0?TownPeople.Kind.Idle:TownPeople.Kind.Text;
                }
                case CityLife.Act.Chat:return q.Settled?q.Speaks(life.World.Time)?TownPeople.Kind.Talk:TownPeople.Kind.Listen:TownPeople.Kind.Idle;
                case CityLife.Act.Shop:return TownPeople.Kind.Look;case CityLife.Act.Boot:case CityLife.Act.Bonnet:return TownPeople.Kind.Idle;case CityLife.Act.Window:return TownPeople.Kind.Waiting;case CityLife.Act.Drink:return TownPeople.Kind.Idle;
                case CityLife.Act.Sit:return q.Seat<1||q.Look%3==0?TownPeople.Kind.Idle:q.Look%3==1?TownPeople.Kind.Text:TownPeople.Kind.Phone;
                // Some take a picture of it.
                case CityLife.Act.Stare:if(q.SpeaksUntil>life.World.Time)return TownPeople.Kind.Talk;if(q.HearsUntil>life.World.Time)return TownPeople.Kind.Listen;return q.Look%4==1?TownPeople.Kind.Text:TownPeople.Kind.Idle;
                default:return q.Carries||q.Within?TownPeople.Kind.Idle:Habit(q.Look);
            }
        }
        // Text and call go into the arm by themselves: the body does what it does without a telephone.
        private TownPeople.Kind Telephone(DrawnPerson d,TownPeople.Kind kind,bool still=false)
        {
            bool ear=kind==TownPeople.Kind.Phone,wants=ear||kind==TownPeople.Kind.Text;if(wants&&d.Calls<=0)d.AtEar=ear;d.Calls=still?wants?1:0:Mathf.MoveTowards(d.Calls,wants&&d.AtEar==ear?1:0,step*2.2f);return wants?TownPeople.Kind.Idle:kind;
        }
        // In the right hand, before the eyes or at the ear. It is seen once the hand has it out of the pocket.
        private void ShowPhone(DrawnPerson d,Vector3 pelvis)
        {
            bool shown=d.Calls>.35f;if(d.Calls>0)
            {
                HandHold.Phone(d.Look,WornBy(d).Fit,PoseOf(d),RightOf(d),turns,pelvis,d.AtEar,d.Calls,out var at,out var glass,out var top);
                if(shown&&d.Phone==null)
                {
                    if(phoneMesh==null)
                    {
                        var b=new MapBuilder();b.Box(-.036f,.036f,-.074f,.074f,-.0045f,.0045f,true);phoneMesh=Build(b.ToMesh());meshes.Add(phoneMesh);phoneLook=Make("Telephone",new Color(.025f,.026f,.03f),0,.82f);
                    }
                    d.Phone=Item("Telephone",d.Root.transform,phoneMesh,new[]{phoneLook}).transform;
                }
                if(d.Phone!=null){d.Phone.localPosition=at;d.Phone.localRotation=Quaternion.LookRotation(glass,top);}
            }
            if(d.Phone!=null&&d.Phone.gameObject.activeSelf!=shown)d.Phone.gameObject.SetActive(shown);
        }
        private GripHand RightOf(DrawnPerson d){var w=WornBy(d);return w.Right??=new GripHand(d.Look,d.Look.Shapes[0],false);}
        private GripHand LeftOf(DrawnPerson d){var w=WornBy(d);return w.Left??=new GripHand(d.Look,d.Look.Shapes[0],true);}
        private static void Closes(DrawnPerson d,float left,float right)
        {
            if(d.Level>1||d.Level<0||d.ClosedIn==d.Level&&d.ClosedLeft==left&&d.ClosedRight==right)return;d.ClosedIn=d.Level;d.ClosedLeft=left;d.ClosedRight=right;d.Renderer.SetBlendShapeWeight(0,left*100);d.Renderer.SetBlendShapeWeight(1,right*100);
        }
        // They stand in the light of the shop, which is not cast by any lamp.
        private Material[] Indoors(DrawnPerson d)
        {
            int number=d.Key;if(indoors.TryGetValue(number,out var known))return known;
            var list=(Material[])d.Renderer.sharedMaterials.Clone();var saved=RenderMaterials.IsHdrp?Resources.Load<Material>("Surfaces/PersonLit"):null;
            if(saved!=null)for(int i=0;i<list.Length;i++)
            {
                var from=list[i];var m=list[i]=i<2?new Material(saved){name=from.name+" indoors"}:new Material(from){name=from.name+" indoors"};materials.Add(RenderMaterials.Moving(m));var picture=from.GetTexture("_BaseColorMap");
                if(i<2){m.SetTexture("_BaseColorMap",picture);m.SetTexture("_NormalMap",from.GetTexture("_NormalMap"));m.SetFloat("_Smoothness",from.GetFloat("_Smoothness"));}
                else{m.EnableKeyword("_EMISSIVE_COLOR_MAP");if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.14f);}
                if(picture!=null&&m.HasProperty("_EmissiveColorMap"))m.SetTexture("_EmissiveColorMap",picture);
                Light(m);
            }
            indoors.Add(number,list);return list;
        }
        private void Light(Material m){float k=shopGlow*.62f;RenderMaterials.SetGlow(m,new Color(k,k*.97f,k*.92f));}
        private void LightGuests(float glow)
        {shopGlow=glow;foreach(var list in indoors.Values)for(int i=0;i<list.Length;i++)Light(list[i]);}
        private void DrawGuests(Vector3 eye,bool jump)
        {
            if(figures==null)return;
            float guestScale=Mathf.Lerp(.55f,1f,DetailScale),farGuest=FarGuest*guestScale,dropGuest=DropGuest*guestScale;
            var all=SpatialCityScenery.Guests;int room=jump?200:1;
            for(int i=0;i<all.Count;i++)
            {
                var g=all[i];var atGuest=errands.TryGetValue(i,out var current)?current.At:g.Position;
                float dx=atGuest.x-eye.x,dz=atGuest.z-eye.z,away=(float)Math.Sqrt(dx*dx+dz*dz);bool there=guests.TryGetValue(i,out var d);
                if(!there)
                {
                    if(away>farGuest||room--<=0)continue;
                    d=Show(new CityLife.Person{Look=g.Look});d.Renderer.sharedMaterials=Indoors(d);d.Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;d.Root.name="Guest";Serve(d,g);d.Root.transform.localPosition=g.Position;
                    d.Root.transform.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(g.Heading),0,(float)Math.Sin(g.Heading)));guests.Add(i,d);
                }
                if(away>dropGuest){UnityEngine.Object.Destroy(d.Root);guests.Remove(i);EndStroll(i);continue;}
                StepStroll(i,g,step);
                bool seen=away<farGuest+5;
                See(d,seen);
                if(!seen){HideHeld(d);Show(d,0);continue;}
                int level=away<7?0:away<16?1:2;if(level!=d.Level){d.Level=level;d.Renderer.sharedMesh=d.Meshes[level];}
                // Behind walls and behind the eye nobody needs to breathe.
                if(there&&!d.Renderer.isVisible&&!errands.ContainsKey(i))continue;
                bool sent=errands.TryGetValue(i,out var errand);if(sent)Stand(d,errand.At,errand.Heading);
                Vector3 pelvis;bool near=away<9;var does=Telephone(d,sent?errand.Kind:g.Kind,!there);
                double seatPose=sent&&errand.Seated?1:g.Kind==TownPeople.Kind.Sit?1:sent?0:-1;
                if(near)
                {
                    // Whoever works in a shop walks on a level floor.
                    if(d.Motion==null){d.Motion=new WalkerMotion(figures,d.Look,g.Look);d.Ground=(a,b)=>0;}if(!d.Moving)d.Motion.Reset();var at=(sent?errand.At:g.Position)/d.Scale;
                    d.Motion.Pose(at.x,at.z,sent?errand.Heading:g.Heading,sent?errand.Stride:0,sent?errand.Speed:0,clock+g.Look*2.9,0,false,does,seatPose,0,false,step,d.Ground,turns,out pelvis);
                    if(sent&&!errand.Seated)Stand(d,errand.At,d.Motion.Facing);
                }
                else figures.Pose(d.Look,sent?errand.Stride:0,sent?errand.Speed:0,clock+g.Look*2.9,0,turns,out pelvis,does,false,seatPose);if(!near)ArmRoom.Of(d.Look).Keep(turns,pelvis);
                if(sent&&errand.Reach>.001f){if(!lidPoses.TryGetValue(-1-i,out var arm))lidPoses.Add(-1-i,arm=new FootPose(figures,d.Look));arm.Hand(turns,pelvis,Quaternion.Inverse(d.Root.transform.localRotation)*(errand.Hand-d.Root.transform.localPosition)/d.Scale,errand.Reach);}
                d.Moving=near;ShowPhone(d,pelvis);Closes(d,0,d.Person.Eats?.62f:d.Calls>.35f?.34f:0);if(d.Person.Eats){if(away<16)Carry(d,d.Person,pelvis,false,false);else Show(d,0);}
                d.Bones[0].localPosition=pelvis;for(int b=0;b<d.Bones.Length;b++){var t=turns[b];d.Bones[b].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
            }
        }
    }
}
#endif
