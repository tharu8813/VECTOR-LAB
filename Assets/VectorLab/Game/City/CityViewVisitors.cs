#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Draws those who come to see the great places, and the guards of the palace in their coats. They exist only near the eye.
    public sealed partial class CityView
    {
        private const float FarVisitor=260,DropVisitor=310;
        private readonly Dictionary<int,Mesh[]> coats=new Dictionary<int,Mesh[]>();private Material[] coatLooks;private Mesh spearWood,spearMetal,spearTuft;
        public int VisitorsDrawn
        {
            get
            {
                int count=0;
                for(int i=0;i<people.Count;i++){var p=people[i];if(p.Person.Staff!=null&&(p.Person.Staff.Role==CityLife.StaffRole.PalaceGuard||p.Person.Staff.Role==CityLife.StaffRole.PalaceOfficer)&&p.Renderer!=null&&p.Renderer.enabled)count++;}
                return count;
            }
        }
        private void DrawVisitors(Vector3 eye,bool jump,float lamps,float rain)
        {
            // Living Citizens Rule (AGENTS.md): palace guards and officers are persistent CityLife.Person
            // agents (CityLifeStaff.cs) with ceremonial dress applied lazily in CityView.Draw via EnsureGuardDress.
        }
        private void EnsureGuardDress(DrawnPerson d,bool officer)
        {
            if(d.GuardDress.Count>0||d.Bones==null)return;
            if(coatLooks==null){coatLooks=new[]{Make("Red coat",new Color(.46f,.045f,.035f),0,.16f),Make("Blue coat",new Color(.045f,.085f,.24f),0,.16f),Make("Yellow sash",new Color(.72f,.46f,.07f),0,.2f),Make("Black hat",new Color(.022f,.022f,.024f),0,.28f),Make("Brass",new Color(.62f,.44f,.16f),.85f,.6f),Make("Spear shaft",new Color(.20f,.045f,.03f),0,.35f),Make("Steel",new Color(.58f,.59f,.60f),.9f,.62f)};for(int ci=0;ci<coatLooks.Length;ci++)RenderMaterials.AdoptFade(coatLooks[ci],true);}
            if(!coats.TryGetValue(d.Figure,out var m))coats.Add(d.Figure,m=Tailor(d.Look));
            void On(TownPeople.Bone bone,int mesh,int look){var r=Item("Coat",d.Bones[(int)bone],m[mesh],new[]{coatLooks[look]});r.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;d.GuardDress.Add(r);}
            int body=officer?0:1;On(TownPeople.Bone.Pelvis,0,body);On(TownPeople.Bone.Spine1,1,body);On(TownPeople.Bone.Pelvis,2,2);On(TownPeople.Bone.LeftUpperArm,3,0);On(TownPeople.Bone.LeftForearm,4,0);On(TownPeople.Bone.RightUpperArm,5,0);On(TownPeople.Bone.RightForearm,6,0);On(TownPeople.Bone.Head,7,3);On(TownPeople.Bone.Head,8,officer?2:0);
            if(spearWood==null){var b=new MapBuilder();b.Rod(Vector3.zero,new Vector3(0,2.25f,0),.019f,.017f,10);spearWood=Build(b.ToPlainMesh());b=new MapBuilder();b.Rod(new Vector3(0,2.24f,0),new Vector3(0,2.36f,0),.026f,.020f,10);var tip=new Vector3(0,2.80f,0);foreach(int e in new[]{-1,1})foreach(int f in new[]{-1,1})b.Quad(new Vector3(0,2.34f,f*.012f),new Vector3(e*.045f,2.48f,0),tip,new Vector3(0,2.5f,f*.012f),new Vector3(e*.3f,0,f));spearMetal=Build(b.ToPlainMesh());b=new MapBuilder();b.Rod(new Vector3(0,2.30f,0),new Vector3(0,2.08f,0),.020f,.075f,12,false);b.Rod(new Vector3(0,2.08f,0),new Vector3(0,2.30f,0),.070f,.018f,12,false);spearTuft=Build(b.ToPlainMesh());}
            var hand=d.Bones[(int)TownPeople.Bone.RightHand];
            d.GuardArms=new GameObject("Spear").transform;d.GuardArms.SetParent(hand!=null?hand:d.Root.transform,false);
            if(hand!=null){d.GuardArms.localScale=Vector3.one;d.GuardArms.localPosition=new Vector3(0,-.92f,.05f);}
            else{d.GuardArms.localScale=Vector3.one/d.Scale;d.GuardArms.localPosition=new Vector3(.36f,0,.16f)/d.Scale;}
            foreach(var (mesh,look) in new[]{(spearWood,5),(spearMetal,6),(spearTuft,0)}){var r=Item("Spear",d.GuardArms,mesh,new[]{coatLooks[look]});r.rayTracingMode=UnityEngine.Experimental.Rendering.RayTracingMode.Off;d.GuardDress.Add(r);}
        }
        private Mesh[] Tailor(TownPeople.Person who)
        {
            Vector3 J(TownPeople.Bone b)=>who.Joints[(int)b];float tall=0;foreach(var p in who.Shapes[0].Vertices)tall=Mathf.Max(tall,p.y);const int n=28;
            // Rings of cloth round a line, in the space of the joint they hang from.
            Mesh Rings(Vector3 from,params (float Y,float X,float Z,float Mid,float Fold)[] rings)
            {
                var p=new Vector3[rings.Length,n+1];for(int k=0;k<rings.Length;k++)for(int i=0;i<=n;i++){float t=i*2*Mathf.PI/n;var r=rings[k];float f=1+r.Fold*Mathf.Cos(t*9);p[k,i]=new Vector3(Mathf.Cos(t)*r.X*f,r.Y,r.Mid+Mathf.Sin(t)*r.Z*f)-from;}
                var b=new MapBuilder();for(int i=0;i<n;i+=7){var q=new Vector3[rings.Length,8];for(int k=0;k<rings.Length;k++)for(int j=0;j<8;j++)q[k,j]=p[k,i+j];float t=(i+3.5f)*2*Mathf.PI/n;b.Sheet(q,new Vector3(Mathf.Cos(t),0,Mathf.Sin(t)));}return Build(b.ToPlainMesh());
            }
            Mesh Sleeve(Vector3 a,Vector3 b,float ra,float rb,float over){var s=new MapBuilder();var way=(b-a).normalized;s.Rod(-way*.03f,b-a+way*over,ra,rb,16,true);return Build(s.ToPlainMesh());}
            var hip=J(TownPeople.Bone.Pelvis);var chest=J(TownPeople.Bone.Spine1);var neck=J(TownPeople.Bone.Neck);var head=J(TownPeople.Bone.Head);float waist=hip.y+.13f,z=hip.z,zc=chest.z;
            var list=new Mesh[9];list[0]=Rings(hip,(.17f,.36f,.31f,z,.05f),(hip.y*.5f,.30f,.25f,z,.04f),(hip.y-.05f,.235f,.185f,z,.015f),(waist+.03f,.195f,.155f,z,0));
            list[1]=Rings(chest,(waist-.05f,.200f,.160f,z,0),(waist+.12f,.205f,.165f,zc,0),(neck.y-.16f,.222f,.165f,zc,0),(neck.y-.06f,.185f,.135f,zc,0),(neck.y+.01f,.105f,.095f,neck.z,0),(neck.y+.05f,.078f,.080f,neck.z,0));
            list[2]=Rings(hip,(waist-.055f,.212f,.172f,z,0),(waist-.05f,.220f,.180f,z,0),(waist+.045f,.220f,.180f,z,0),(waist+.05f,.212f,.172f,z,0));
            Vector3 la=J(TownPeople.Bone.LeftUpperArm),lb=J(TownPeople.Bone.LeftForearm),lc=J(TownPeople.Bone.LeftHand),ra=J(TownPeople.Bone.RightUpperArm),rb=J(TownPeople.Bone.RightForearm),rc=J(TownPeople.Bone.RightHand);list[3]=Sleeve(la,lb,.088f,.082f,.03f);list[4]=Sleeve(lb,lc,.082f,.105f,-.02f);list[5]=Sleeve(ra,rb,.088f,.082f,.03f);list[6]=Sleeve(rb,rc,.082f,.105f,-.02f);
            float brim=tall-.085f,hz=head.z+.015f;list[7]=Rings(head,(brim-.012f,.250f,.250f,hz,0),(brim-.004f,.262f,.262f,hz,0),(brim+.006f,.250f,.250f,hz,0),(brim+.014f,.112f,.122f,hz,0),(tall+.045f,.092f,.100f,hz,0),(tall+.062f,.070f,.078f,hz,0),(tall+.066f,.001f,.001f,hz,0));
            {var b=new MapBuilder();var top=new Vector3(0,tall+.06f,hz)-head;b.Rod(top,top+Vector3.up*.05f,.022f,.026f,10);b.Rod(top+new Vector3(0,.035f,0),top+new Vector3(.11f,-.03f,-.05f),.022f,.045f,10);foreach(int e in new[]{-1,1})for(int k=0;k<9;k++){float t=k/9f;var at=new Vector3(e*Mathf.Lerp(.115f,.0f,t*t),Mathf.Lerp(brim,neck.y+.02f,t),hz+Mathf.Lerp(.02f,.13f,t))-head;b.Rod(at,at+Vector3.up*.018f,.009f,.009f,6);}list[8]=Build(b.ToPlainMesh());}
            return list;
        }
    }
}
#endif
