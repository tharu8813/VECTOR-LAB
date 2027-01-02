#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The passengers of the underground, in the halls and in the cars that carry them.
    public sealed partial class CityView
    {
        private const float FarGuestBelow=42;
        // The cars are not as bright as a shop, and so are the people in them.
        public const float TrainShare=.80f,DayBelow=.12f;
        private MaterialPropertyBlock dimmed,below_;
        private readonly Dictionary<Material,MaterialPropertyBlock> wornDimmed=new Dictionary<Material,MaterialPropertyBlock>();
        private MaterialPropertyBlock WornBlock(Material m,bool aboard)
        {
            if(!aboard)return null;
            if(!wornDimmed.TryGetValue(m,out var b)){b=new MaterialPropertyBlock();wornDimmed.Add(m,b);}
            var c=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):Color.gray;
            float glow=shopGlow*.62f*TrainShare;
            b.SetColor("_BaseColor",new Color(c.r*DayBelow,c.g*DayBelow,c.b*DayBelow,c.a));
            b.SetColor("_EmissiveColor",new Color(c.r*glow,c.g*glow*.97f,c.b*glow*.92f));
            return b;
        }
        private readonly Dictionary<MetroLife.Rider,DrawnPerson> passengers=new Dictionary<MetroLife.Rider,DrawnPerson>();
        private readonly List<MetroLife.Rider> gonePassengers=new List<MetroLife.Rider>();
        // Reusable ground-height callback state so nearby metro passengers never allocate a closure per frame.
        private MetroLife metroGroundLife;private MetroLife.Rider metroGroundRider;private SpatialCityVenues.Site metroGroundSite;private float metroGroundY;private double metroGroundScale;
        private double MetroGroundHeight(double a,double b)
        {
            if(metroGroundSite==null||metroGroundRider==null||!metroGroundRider.OnStairs)return metroGroundY/metroGroundScale;
            var g=new Vector3((float)(a*metroGroundScale),0,(float)(b*metroGroundScale))-metroGroundSite.Corner;
            return metroGroundSite.At(0,0,metroGroundLife.Height(metroGroundRider,Vector3.Dot(g,metroGroundSite.Right),Vector3.Dot(g,metroGroundSite.Into))).y/metroGroundScale;
        }
        public int PassengersShown=>passengers.Count;
        // For measuring what they cost.
        public int VeilPassengers(bool on){int n=0;foreach(var d in passengers.Values)if(d.Root!=null&&d.Root.activeInHierarchy){n++;foreach(var m in d.Root.GetComponentsInChildren<Renderer>(true))m.forceRenderingOff=on;}else if(d.Root!=null)foreach(var m in d.Root.GetComponentsInChildren<Renderer>(true))m.forceRenderingOff=on;return n;}
        public void HidePassengers(){foreach(var d in passengers.Values)if(d.Root!=null)UnityEngine.Object.Destroy(d.Root);passengers.Clear();bowls.Clear();}
        // What stands on the table before those who eat.
        private readonly Dictionary<MetroLife.Rider,GameObject> bowls=new Dictionary<MetroLife.Rider,GameObject>();
        private Mesh bowlMesh,soupMesh;
        private void Bowl(DrawnPerson d,MetroLife.Rider p,bool on)
        {
            if(!bowls.TryGetValue(p,out var bowl))
            {
                if(!on)return;if(bowlMesh==null){var b=new MapBuilder();b.Rod(new Vector3(0,.008f,0),new Vector3(0,.055f,0),.045f,.083f,20);b.Rod(Vector3.zero,new Vector3(0,.008f,0),.13f,.14f,20);bowlMesh=Shaped(b);b=new MapBuilder();b.Rod(new Vector3(0,.050f,0),new Vector3(0,.0565f,0),.074f,.075f,20);soupMesh=Shaped(b);}
                bowl=new GameObject("Meal");bowl.transform.SetParent(d.Root.transform,false);Item("Bowl",bowl.transform,bowlMesh,new[]{Thing(34)});Item("Soup",bowl.transform,soupMesh,new[]{Thing(35)});bowls.Add(p,bowl);
            }
            if(bowl==null)return;if(bowl.activeSelf!=on)bowl.SetActive(on);if(on){bowl.transform.localPosition=new Vector3(0,.735f,.43f)/d.Scale;bowl.transform.localScale=Vector3.one/d.Scale;}
        }
        public void DrawPassengers(MetroLife life,Vector3 eye,Func<int,int,Transform> wagon,bool below)
        {
            if(figures==null)return;shades.Clear();if(dimmed==null){dimmed=new MaterialPropertyBlock();below_=new MaterialPropertyBlock();dimmed.SetColor("_BaseColor",new Color(DayBelow,DayBelow,DayBelow));below_.SetColor("_BaseColor",new Color(DayBelow,DayBelow,DayBelow));}float glow=shopGlow*.62f*TrainShare;dimmed.SetColor("_EmissiveColor",new Color(glow,glow*.97f,glow*.92f));foreach(var g in passengers.Values)ShowWorn(g,g.Renderer.enabled,false);int room=16;foreach(var p in life.People)
            {
                bool there=passengers.TryGetValue(p,out var d);Vector3 at,real;Transform by=root.transform;SpatialCityVenues.Site site=null;
                if(p.Now==MetroLife.State.Gone){if(there)gonePassengers.Add(p);continue;}
                if(p.Aboard){by=wagon(p.Train,p.Car);at=new Vector3((float)p.X,0,(float)p.Z);real=by.localPosition+by.localRotation*at;if(!by.gameObject.activeSelf){if(there)gonePassengers.Add(p);continue;}}
                else{site=life.Stations[p.Stop];real=at=site.At((float)p.X,(float)p.Z,life.Height(p,p.X,p.Z));}
                float away=(real-eye).magnitude;
                // Somebody else took over the life of one who left.
                if(there&&(d.Person.Look!=p.Look||away>FarGuestBelow+10)){gonePassengers.Add(p);continue;}
                if(!there){if(away>FarGuestBelow||room--<=0)continue;d=Show(new CityLife.Person{Look=p.Look});d.Renderer.sharedMaterials=Indoors(d);d.Renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;d.Root.name="Rider";passengers.Add(p,d);}
                if(d.Root.transform.parent!=by){d.Root.transform.SetParent(by,false);d.Moving=false;}
                var block=p.Aboard?dimmed:!p.OnStairs?below_:null;for(int i=0;i<d.Materials.Length;i++)d.Renderer.SetPropertyBlock(p.Aboard&&i>=2?below_:block,i);
                foreach(var w in d.Worn)w.SetPropertyBlock(WornBlock(w.sharedMaterial,p.Aboard||!p.OnStairs));
                double heading=p.Heading;if(site!=null){var w=site.Right*(float)Math.Cos(p.Heading)+site.Into*(float)Math.Sin(p.Heading);heading=Math.Atan2(w.z,w.x);}
                bool seen=!p.Hidden&&(real-eye).sqrMagnitude>.45f*.45f&&(p.OnStairs?below||eye.y<6f:below||eye.y<3f);var flat=new Vector2(real.x-eye.x,real.z-eye.z);if(flat.sqrMagnitude<.5f*.5f&&Mathf.Abs(real.y+1-eye.y)<1.2f)seen=false;if(d.Renderer.enabled!=seen)d.Renderer.enabled=seen;if(!seen){d.Moving=false;HideHeld(d);Show(d,0);Bowl(d,p,false);continue;}
                if(away<16){var look=new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading));AddShade(by.TransformPoint(at),by.TransformDirection(look),(float)p.Seat);}
                int level=away<9?0:away<20?1:2;if(level!=d.Level){d.Level=level;d.Renderer.sharedMesh=d.Meshes[level];}
                var kind=Telephone(d,p.Kind,!there);double pace=p.Speed/d.Scale,seated=p.Seat>0||kind==TownPeople.Kind.Talk||kind==TownPeople.Kind.Listen?p.Seat:-1;Vector3 pelvis;bool near=away<14&&p.Seat<=0;
                if(near)
                {
                    double size=d.Scale;if(d.Motion==null)d.Motion=new WalkerMotion(figures,d.Look,p.Look);
                    metroGroundLife=life;metroGroundRider=p;metroGroundSite=site;metroGroundY=at.y;metroGroundScale=size;
                    if(d.Ground==null)d.Ground=MetroGroundHeight;
                    if(!d.Moving)d.Motion.Reset();at.y=d.Motion.Pose(at.x/size,at.z/size,heading,p.Stride,pace,clock+p.Look*2.9,0,false,kind,seated,0,false,step,d.Ground,turns,out pelvis)*d.Scale;heading=d.Motion.Facing;
                }
                else figures.Pose(d.Look,p.Stride,pace,clock+p.Look*2.9,0,turns,out pelvis,kind,false,seated);if(!near)ArmRoom.Of(d.Look).Keep(turns,pelvis);
                d.Moving=near;Handles(d,p,pelvis,away);Stand(d,at,heading);d.Bones[0].localPosition=pelvis;for(int b=0;b<d.Bones.Length;b++){var t=turns[b];d.Bones[b].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
            }
            foreach(var p in gonePassengers){bowls.Remove(p);if(passengers.TryGetValue(p,out var d)&&d.Root!=null)UnityEngine.Object.Destroy(d.Root);passengers.Remove(p);}gonePassengers.Clear();
        }

        // What they have in their hands, and what they touch: cup, fork and bag, the glass of a machine, the reader of a gate, the tap.
        private void Handles(DrawnPerson d,MetroLife.Rider p,Vector3 pelvis,float away)
        {
            var q=d.Person;bool eats=(p.At==MetroLife.Does.Meal||p.At==MetroLife.Does.Coffee)&&p.Seat>.5&&!p.Chats,bag=p.Hand==MetroLife.Holds.Bag&&p.Seat<=0;q.Act=eats?CityLife.Act.Table:CityLife.Act.None;q.Aim=p.At==MetroLife.Does.Coffee?CityLife.Aim.Coffee:CityLife.Aim.Meal;q.Eats=eats;q.Seat=p.Seat;q.Load=p.Hand==MetroLife.Holds.Cup?CityLife.Load.Cup:CityLife.Load.None;q.Carries=bag;Bowl(d,p,p.At==MetroLife.Does.Meal&&p.Seat>.7&&away<22);
            if(away<16)
            {
                double t=clock+p.Look*1.3;Vector3 at=default;bool two=false,touches=true;switch(p.At)
                {
                    // From one field to the next, with a look in between.
                    case MetroLife.Does.Ticket:case MetroLife.Does.TopUp:case MetroLife.Does.Order:case MetroLife.Does.Cash:touches=t%5.2<3.7;int field=(int)(t/1.2)%5;at=new Vector3(.02f+field%2*.13f,1.30f+field/2*.085f,.50f+.03f*(float)Math.Cos(t*5.236));break;
                    case MetroLife.Does.Pay:touches=t%6<2.4;at=new Vector3(.14f,1.10f,.46f);break;case MetroLife.Does.Locker:touches=t%7<5;at=new Vector3(.10f,1.25f+.12f*(float)Math.Sin(t),.50f);break;
                    case MetroLife.Does.Tap:at=new Vector3(.30f,1.06f,.36f);break;case MetroLife.Does.Wash:two=true;at=new Vector3(.055f+.02f*(float)Math.Sin(t*7),.97f,.36f+.02f*(float)Math.Cos(t*5));break;default:touches=false;break;
                }
                p.Reach=Mathf.MoveTowards(p.Reach,touches?1:0,step*4);if(touches)p.Touch=at;if(p.Reach>.001f){float share=p.Reach*p.Reach*(3-2*p.Reach);PoseOf(d).Hand(turns,pelvis,p.Touch/d.Scale,share);if(two)PoseOf(d).Hand(turns,pelvis,new Vector3(-p.Touch.x,p.Touch.y,p.Touch.z)/d.Scale,share,true);Show(d,0);}
                else Carry(d,q,pelvis,false,false);
            }
            else Show(d,0);
            ShowPhone(d,pelvis);ShowParcel(d,bag&&away<24,pelvis);Closes(d,bag?.92f:0,d.Held==3||d.Held==4?.62f:d.Held==5?.95f:d.Calls>.35f?.34f:0);
        }

        // ---- Shadows of people under lamps that are no lights ----

        // Where somebody stands, the way they look and how far they sit. The look of the rooms darkens what is near to them.
        private readonly List<(Vector3 At,Vector3 Way,float Seat)> shades=new List<(Vector3,Vector3,float)>();
        private const int MostShades=10;
        private readonly Vector4[] shadeAt=new Vector4[MostShades],shadeWay=new Vector4[MostShades];
        private static readonly int ShadeAt=Shader.PropertyToID("_VectorShadeAt"),ShadeWay=Shader.PropertyToID("_VectorShadeWay"),ShadeCount=Shader.PropertyToID("_VectorShades");
        public int Shades { get; private set; }
        public void AddShade(Vector3 at,Vector3 way,float seat)=>shades.Add((at,way,seat));
        public void CastShades(Vector3 eye)
        {
            shades.Sort((a,b)=>(a.At-eye).sqrMagnitude.CompareTo((b.At-eye).sqrMagnitude));int n=Math.Min(MostShades,shades.Count);for(int i=0;i<n;i++)
            {
                // A seat is told by its place under the hips; the feet stand before it.
                var s=shades[i];var feet=s.At+s.Way*(.42f*s.Seat);shadeAt[i]=new Vector4(feet.x,feet.y,feet.z,s.Seat);shadeWay[i]=new Vector4(s.Way.x,s.Way.y,s.Way.z,0);
            }
            Shade(n>0?shadeAt:null,n);
        }
        public void Shade(Vector4[] at,int count)
        {
            if(count==0&&Shades==0)return;Shades=count;Shader.SetGlobalFloat(ShadeCount,count);if(count==0)return;Shader.SetGlobalVectorArray(ShadeAt,shadeAt);Shader.SetGlobalVectorArray(ShadeWay,shadeWay);
        }
    }
}
#endif
