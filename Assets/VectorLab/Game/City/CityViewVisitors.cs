#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Draws those who come to see the great places, and the guards of the palace in their coats. They exist only near the eye.
    public sealed partial class CityView
    {
        private const float FarVisitor=85,DropVisitor=110;private const int MostVisitors=46;
        private sealed class Sight{public DrawnPerson D;public double Time,Stride,Heading;public Vector3 At;public Transform Case,Arms;public readonly List<Renderer> Dress=new List<Renderer>();public bool Shown,Posed;}
        private readonly Dictionary<int,Sight> sights=new Dictionary<int,Sight>();
        private readonly Dictionary<int,Mesh[]> coats=new Dictionary<int,Mesh[]>();private Material[] coatLooks;private Mesh caseBody,caseMetal,spearWood,spearMetal,spearTuft;
        private readonly List<(float Away,int Index)> nearSights=new List<(float,int)>();private readonly HashSet<int> keptSights=new HashSet<int>();
        public int VisitorsDrawn=>sights.Count;
        private void DrawVisitors(Vector3 eye,bool jump,float lamps,float rain)
        {
            if(figures==null)return;var all=SpatialCityScenery.Visitors;if(all.Count==0)return;float scale=Mathf.Lerp(.6f,1f,DetailScale),reach=FarVisitor*scale,drop=DropVisitor*scale;nearSights.Clear();
            // Fewer at night and in the rain; the guards stay as long as it is light.
            for(int i=0;i<all.Count;i++)
            {
                var v=all[i];bool guard=v.Dress==SpatialCityScenery.Dress.Guard||v.Dress==SpatialCityScenery.Dress.Officer;if(guard?lamps>.6f:lamps>.6f&&v.Look%5>1||rain>.25f&&v.Look%4>0)continue;
                float dx=v.Middle.x-eye.x,dz=v.Middle.z-eye.z,off=Mathf.Sqrt(dx*dx+dz*dz)-v.Around;if(off>drop)continue;sights.TryGetValue(i,out var s);var at=v.Way[0];if(v.Way.Length>1)v.Where(s!=null?s.Time:life.World.Time,out at,out _,out _);dx=at.x-eye.x;dz=at.z-eye.z;float away=Mathf.Sqrt(dx*dx+dz*dz);if(away<(s!=null?drop:reach))nearSights.Add((away,i));
            }
            nearSights.Sort((a,b)=>a.Away.CompareTo(b.Away));keptSights.Clear();int most=(int)(MostVisitors*scale),room=jump?200:1;for(int n=0;n<nearSights.Count&&n<most;n++)
            {
                var (away,i)=nearSights[n];var v=all[i];keptSights.Add(i);if(!sights.TryGetValue(i,out var s)){if(room--<=0)continue;sights.Add(i,s=Come(v));}Draw(s,v,away,jump);
            }
            if(sights.Count>keptSights.Count){leavingSights.Clear();foreach(var p in sights)if(!keptSights.Contains(p.Key))leavingSights.Add(p.Key);foreach(int i in leavingSights){UnityEngine.Object.Destroy(sights[i].D.Root);sights.Remove(i);}}
        }
        private readonly List<int> leavingSights=new List<int>();
        private Sight Come(SpatialCityScenery.Visitor v)
        {
            bool guard=v.Dress==SpatialCityScenery.Dress.Guard||v.Dress==SpatialCityScenery.Dress.Officer;int look=v.Look;if(guard)while(figures.People[Number(look)].Woman)look++;
            var person=new CityLife.Person{Look=look};if(guard)person.Even=true;else person.Pace=1.2;var d=Show(person);d.Root.name="Visitor";var s=new Sight{D=d,Time=life.World.Time};v.Where(s.Time,out s.At,out s.Heading,out _);
            if(guard)Clothe(s,v);if(v.Dress==SpatialCityScenery.Dress.Case)
            {
                if(caseBody==null){var b=new MapBuilder();b.Box(-.20f,.20f,.07f,.66f,-.13f,.13f,true);foreach(float x in new[]{-.13f,-.045f,.045f,.13f})b.Box(x-.012f,x+.012f,.09f,.64f,-.142f,.142f,true);caseBody=Shaped(b);b=new MapBuilder();foreach(float x in new[]{-.09f,.09f})b.Rod(new Vector3(x,.60f,-.10f),new Vector3(x,1.02f,-.10f),.009f,.009f,6);b.Rod(new Vector3(-.10f,1.02f,-.10f),new Vector3(.10f,1.02f,-.10f),.016f,.016f,8);foreach(float x in new[]{-.16f,.16f})foreach(float z in new[]{-.09f,.09f})b.Rod(new Vector3(x-.02f,.035f,z),new Vector3(x+.02f,.035f,z),.035f,.035f,10);caseMetal=Shaped(b);}
                s.Case=new GameObject("Case").transform;s.Case.SetParent(d.Root.transform,false);s.Case.localScale=Vector3.one/d.Scale;s.Dress.Add(Item("Case",s.Case,caseBody,new[]{Thing(20+v.Look%8)}));s.Dress.Add(Item("Handle",s.Case,caseMetal,new[]{Thing(30)}));
            }
            foreach(var r in s.Dress)r.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;return s;
        }
        // The coat of a guard: a long robe with wide sleeves, a belt, and a black hat with a broad brim; a spear beside him.
        private void Clothe(Sight s,SpatialCityScenery.Visitor v)
        {
            var d=s.D;bool officer=v.Dress==SpatialCityScenery.Dress.Officer;coatLooks??=new[]{Make("Red coat",new Color(.46f,.045f,.035f),0,.16f),Make("Blue coat",new Color(.045f,.085f,.24f),0,.16f),Make("Yellow sash",new Color(.72f,.46f,.07f),0,.2f),Make("Black hat",new Color(.022f,.022f,.024f),0,.28f),Make("Brass",new Color(.62f,.44f,.16f),.85f,.6f),Make("Spear shaft",new Color(.20f,.045f,.03f),0,.35f),Make("Steel",new Color(.58f,.59f,.60f),.9f,.62f)};
            if(!coats.TryGetValue(d.Figure,out var m))coats.Add(d.Figure,m=Tailor(d.Look));
            void On(TownPeople.Bone bone,int mesh,int look)=>s.Dress.Add(Item("Coat",d.Bones[(int)bone],m[mesh],new[]{coatLooks[look]}));
            int body=officer?0:1;On(TownPeople.Bone.Pelvis,0,body);On(TownPeople.Bone.Spine1,1,body);On(TownPeople.Bone.Pelvis,2,2);On(TownPeople.Bone.LeftUpperArm,3,0);On(TownPeople.Bone.LeftForearm,4,0);On(TownPeople.Bone.RightUpperArm,5,0);On(TownPeople.Bone.RightForearm,6,0);On(TownPeople.Bone.Head,7,3);On(TownPeople.Bone.Head,8,officer?2:0);
            if(spearWood==null){var b=new MapBuilder();b.Rod(Vector3.zero,new Vector3(0,2.25f,0),.019f,.017f,10);spearWood=Shaped(b);b=new MapBuilder();b.Rod(new Vector3(0,2.24f,0),new Vector3(0,2.36f,0),.026f,.020f,10);var tip=new Vector3(0,2.80f,0);foreach(int e in new[]{-1,1})foreach(int f in new[]{-1,1})b.Quad(new Vector3(0,2.34f,f*.012f),new Vector3(e*.045f,2.48f,0),tip,new Vector3(0,2.5f,f*.012f),new Vector3(e*.3f,0,f));spearMetal=Shaped(b);b=new MapBuilder();b.Rod(new Vector3(0,2.30f,0),new Vector3(0,2.08f,0),.020f,.075f,12,false);b.Rod(new Vector3(0,2.08f,0),new Vector3(0,2.30f,0),.070f,.018f,12,false);spearTuft=Shaped(b);}
            s.Arms=new GameObject("Spear").transform;s.Arms.SetParent(d.Root.transform,false);s.Arms.localScale=Vector3.one/d.Scale;s.Arms.localPosition=new Vector3(.36f,0,.16f)/d.Scale;foreach(var (mesh,look) in new[]{(spearWood,5),(spearMetal,6),(spearTuft,0)})s.Dress.Add(Item("Spear",s.Arms,mesh,new[]{coatLooks[look]}));
        }
        private Mesh[] Tailor(TownPeople.Person who)
        {
            Vector3 J(TownPeople.Bone b)=>who.Joints[(int)b];float tall=0;foreach(var p in who.Shapes[0].Vertices)tall=Mathf.Max(tall,p.y);const int n=28;
            // Rings of cloth round a line, in the space of the joint they hang from.
            Mesh Rings(Vector3 from,params (float Y,float X,float Z,float Mid,float Fold)[] rings)
            {
                var p=new Vector3[rings.Length,n+1];for(int k=0;k<rings.Length;k++)for(int i=0;i<=n;i++){float t=i*2*Mathf.PI/n;var r=rings[k];float f=1+r.Fold*Mathf.Cos(t*9);p[k,i]=new Vector3(Mathf.Cos(t)*r.X*f,r.Y,r.Mid+Mathf.Sin(t)*r.Z*f)-from;}
                var b=new MapBuilder();for(int i=0;i<n;i+=7){var q=new Vector3[rings.Length,8];for(int k=0;k<rings.Length;k++)for(int j=0;j<8;j++)q[k,j]=p[k,i+j];float t=(i+3.5f)*2*Mathf.PI/n;b.Sheet(q,new Vector3(Mathf.Cos(t),0,Mathf.Sin(t)));}return Shaped(b);
            }
            Mesh Sleeve(Vector3 a,Vector3 b,float ra,float rb,float over){var s=new MapBuilder();var way=(b-a).normalized;s.Rod(-way*.03f,b-a+way*over,ra,rb,16,true);return Shaped(s);}
            var hip=J(TownPeople.Bone.Pelvis);var chest=J(TownPeople.Bone.Spine1);var neck=J(TownPeople.Bone.Neck);var head=J(TownPeople.Bone.Head);float waist=hip.y+.13f,z=hip.z,zc=chest.z;
            var list=new Mesh[9];list[0]=Rings(hip,(.17f,.36f,.31f,z,.05f),(hip.y*.5f,.30f,.25f,z,.04f),(hip.y-.05f,.235f,.185f,z,.015f),(waist+.03f,.195f,.155f,z,0));
            list[1]=Rings(chest,(waist-.05f,.200f,.160f,z,0),(waist+.12f,.205f,.165f,zc,0),(neck.y-.16f,.222f,.165f,zc,0),(neck.y-.06f,.185f,.135f,zc,0),(neck.y+.01f,.105f,.095f,neck.z,0),(neck.y+.05f,.078f,.080f,neck.z,0));
            list[2]=Rings(hip,(waist-.055f,.212f,.172f,z,0),(waist-.05f,.220f,.180f,z,0),(waist+.045f,.220f,.180f,z,0),(waist+.05f,.212f,.172f,z,0));
            Vector3 la=J(TownPeople.Bone.LeftUpperArm),lb=J(TownPeople.Bone.LeftForearm),lc=J(TownPeople.Bone.LeftHand),ra=J(TownPeople.Bone.RightUpperArm),rb=J(TownPeople.Bone.RightForearm),rc=J(TownPeople.Bone.RightHand);list[3]=Sleeve(la,lb,.088f,.082f,.03f);list[4]=Sleeve(lb,lc,.082f,.105f,-.02f);list[5]=Sleeve(ra,rb,.088f,.082f,.03f);list[6]=Sleeve(rb,rc,.082f,.105f,-.02f);
            float brim=tall-.085f,hz=head.z+.015f;list[7]=Rings(head,(brim-.012f,.250f,.250f,hz,0),(brim-.004f,.262f,.262f,hz,0),(brim+.006f,.250f,.250f,hz,0),(brim+.014f,.112f,.122f,hz,0),(tall+.045f,.092f,.100f,hz,0),(tall+.062f,.070f,.078f,hz,0),(tall+.066f,.001f,.001f,hz,0));
            {var b=new MapBuilder();var top=new Vector3(0,tall+.06f,hz)-head;b.Rod(top,top+Vector3.up*.05f,.022f,.026f,10);b.Rod(top+new Vector3(0,.035f,0),top+new Vector3(.11f,-.03f,-.05f),.022f,.045f,10);foreach(int e in new[]{-1,1})for(int k=0;k<9;k++){float t=k/9f;var at=new Vector3(e*Mathf.Lerp(.115f,.0f,t*t),Mathf.Lerp(brim,neck.y+.02f,t),hz+Mathf.Lerp(.02f,.13f,t))-head;b.Rod(at,at+Vector3.up*.018f,.009f,.009f,6);}list[8]=Shaped(b);}
            return list;
        }
        private void Draw(Sight s,SpatialCityScenery.Visitor v,float away,bool jump)
        {
            var d=s.D;bool walks=v.Way.Length>1;double speed=0,heading=v.Heading;if(walks)
            {
                // Nobody walks into the player: they wait until the way is free.
                double next=s.Time+step;v.Where(next,out var to,out heading,out speed);if(Walker.HasValue){var me=Walker.Value-to;if(Mathf.Abs(me.y)<1.5f){me.y=0;if(me.sqrMagnitude<.72f&&me.x*Math.Cos(heading)+me.z*Math.Sin(heading)>0){next=s.Time;speed=0;to=s.At;}}}
                s.Time=next;s.At=to;if(speed>.01)s.Stride+=speed*step/TownPeople.Cycle(speed);
            }
            double turn=Math.IEEERemainder(heading-s.Heading,2*Math.PI),most=3.2*step;s.Heading+=jump?turn:Math.Max(-most,Math.Min(most,turn));bool stands=speed<.01;
            See(d,true);foreach(var r in s.Dress)if(!r.enabled)r.enabled=true;int level=away<9?0:away<20?1:2;if(level!=d.Level){d.Level=level;d.Renderer.sharedMesh=d.Meshes[level];}bool casts=away<30;if(casts!=s.Shown||jump){s.Shown=casts;var mode=casts?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;d.Renderer.shadowCastingMode=mode;foreach(var r in s.Dress)r.shadowCastingMode=mode;}
            // Out of the picture nobody moves a limb; far away only in every second or fourth picture.
            Stand(d,s.At,s.Heading);if(!jump&&s.Posed&&(!d.Renderer.isVisible||away>24&&(Time.frameCount+v.Look)%(away>48?4:2)!=0))return;s.Posed=true;
            bool guard=s.Arms!=null,hasCase=s.Case!=null;var kind=stands&&!(guard)?v.Kind:TownPeople.Kind.Idle;if(hasCase&&(kind==TownPeople.Kind.Text||kind==TownPeople.Kind.Phone))kind=TownPeople.Kind.Look;Vector3 pelvis;bool near=away<11;var does=Telephone(d,kind,jump);double own=clock+v.Look*2.9;
            if(near)
            {
                if(d.Motion==null){d.Motion=new WalkerMotion(figures,d.Look,v.Look);d.Ground=(a,b)=>0;}if(!d.Moving)d.Motion.Reset();var at=s.At/d.Scale;d.Motion.Pose(at.x,at.z,s.Heading,s.Stride,speed,own,0,false,does,0,0,false,step,d.Ground,turns,out pelvis);if(walks)Stand(d,s.At,d.Motion.Facing);
            }
            else{figures.Pose(d.Look,s.Stride,speed,own,0,turns,out pelvis,does,false,0);ArmRoom.Of(d.Look).Keep(turns,pelvis);}
            // One hand on the shaft of the spear, or on the handle of the case that rolls behind.
            if(guard||hasCase){if(!lidPoses.TryGetValue(-100000-d.Figure,out var arm))lidPoses.Add(-100000-d.Figure,arm=new FootPose(figures,d.Look));Vector3 hold;if(guard)hold=new Vector3(.335f,1.12f,.15f);else{float lean=stands?0:.62f;s.Case.localRotation=Quaternion.Euler(-lean*57.3f*.62f,0,0);s.Case.localPosition=(stands?new Vector3(.34f,0,.02f):new Vector3(.30f,0,-.62f))/d.Scale;hold=s.Case.localPosition*d.Scale+s.Case.localRotation*new Vector3(0,1.02f,-.10f);}arm.Hand(turns,pelvis,hold/d.Scale,1);}
            d.Moving=near;ShowPhone(d,pelvis);Closes(d,0,guard||hasCase?.85f:d.Calls>.35f?.34f:0);d.Bones[0].localPosition=pelvis;for(int b=0;b<d.Bones.Length;b++){var t=turns[b];d.Bones[b].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
        }
    }
}
#endif
