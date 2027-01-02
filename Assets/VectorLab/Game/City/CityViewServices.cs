#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The look of the tow trucks: bands and words on the body, amber lamps on the roof, the mast with its boom, the hook on its
    // cable and the bar that takes the wheels, and what the crews wear and do.
    public sealed partial class CityView
    {
        private sealed class Outfit
        {
            public GameObject Skin,Bar;public readonly List<Renderer> Skins=new List<Renderer>();public Renderer LampA,LampB;public Transform Fork,Cable,Hook;public Vector3 Tip;public float Top,Back;
        }
        private readonly Dictionary<DrawnCar,Outfit> outfits=new Dictionary<DrawnCar,Outfit>();
        private readonly Dictionary<(int Model,int Ink),Mesh> bands=new Dictionary<(int,int),Mesh>();
        private readonly Dictionary<int,Material> serviceInks=new Dictionary<int,Material>();
        private Light[] beacons;
        // Which paint the car of the player has when somebody else drives it.
        public Color OwnPaint=new Color(.55f,.57f,.59f);
        private Color ownPainted;

        // 1 yellow, 4 black, 7 bright metal; 24 and 25: an amber lamp, dark and lit.
        private Material Ink(int id)
        {
            if(serviceInks.TryGetValue(id,out var m))return m;
            m=id switch
            {
                1=>Make("Service yellow",new Color(.93f,.66f,.03f),0,.6f),4=>Make("Service black",new Color(.03f,.03f,.035f),0,.45f),7=>Make("Service metal",new Color(.60f,.62f,.64f),.85f,.6f),
                24=>Make("Beacon amber",new Color(.42f,.20f,.02f),0,.85f),_=>Lit("Beacon amber lit",new Color(7,2.4f,.08f))
            };
            serviceInks.Add(id,m);return m;
        }

        // ---- on the skin of the body ----

        // The piece of the sides of a body that lies in a figure of the side view (x forward, y up), a little before the skin.
        private static void Decal(TownCar shape,int side,Vector2[] figure,List<Vector3> v,List<Vector3> n,List<int> t)
        {
            float x0=9,x1=-9,y0=9,y1=-9;foreach(var p in figure){x0=Math.Min(x0,p.x);x1=Math.Max(x1,p.x);y0=Math.Min(y0,p.y);y1=Math.Max(y1,p.y);}
            float turn=0;for(int i=0;i<figure.Length;i++){var a=figure[i];var b=figure[(i+1)%figure.Length];turn+=a.x*b.y-a.y*b.x;}float sign=turn<0?-1:1;
            var poly=new List<(Vector3 P,Vector3 N)>();var next=new List<(Vector3 P,Vector3 N)>();
            foreach(var look in new[]{TownCar.Look.Paint,TownCar.Look.Dark,TownCar.Look.Metal})
            {
                var list=shape.Indices[(int)look];for(int i=0;i+2<list.Length;i+=3)
                {
                    var a=shape.Vertices[list[i]];var b=shape.Vertices[list[i+1]];var c=shape.Vertices[list[i+2]];
                    if(Math.Max(a.z,Math.Max(b.z,c.z))<x0||Math.Min(a.z,Math.Min(b.z,c.z))>x1||Math.Max(a.y,Math.Max(b.y,c.y))<y0||Math.Min(a.y,Math.Min(b.y,c.y))>y1||a.x*side<.45f&&b.x*side<.45f&&c.x*side<.45f)continue;
                    var na=shape.Normals[list[i]];var nb=shape.Normals[list[i+1]];var nc=shape.Normals[list[i+2]];if((na.x+nb.x+nc.x)*side<1.6f)continue;
                    poly.Clear();poly.Add((a,na));poly.Add((b,nb));poly.Add((c,nc));
                    for(int e=0;e<figure.Length&&poly.Count>2;e++)
                    {
                        var p=figure[e];var q=figure[(e+1)%figure.Length]-p;float In(Vector3 w)=>(q.x*(w.y-p.y)-q.y*(w.z-p.x))*sign;next.Clear();
                        for(int k=0;k<poly.Count;k++)
                        {
                            var one=poly[k];var two=poly[(k+1)%poly.Count];float f=In(one.P),g=In(two.P);if(f>=0)next.Add(one);if(f>=0!=g>=0){float s=f/(f-g);next.Add((Vector3.Lerp(one.P,two.P,s),Vector3.Lerp(one.N,two.N,s)));}
                        }
                        (poly,next)=(next,poly);
                    }
                    if(poly.Count<3)continue;int first=v.Count;foreach(var (w,m) in poly){var k=m.normalized;v.Add(w+k*.006f);n.Add(k);}for(int k=1;k+1<poly.Count;k++){t.Add(first);t.Add(first+k);t.Add(first+k+1);}
                }
            }
        }
        // Strokes of the word for tow truck on the sides, in boxes one high.
        private static readonly Dictionary<char,float[]> Strokes=new Dictionary<char,float[]>
        {
            ['견']=new[]{.02f,.95f,.44f,.95f, .44f,.98f,.22f,.44f, .82f,1,.82f,.34f, .55f,.84f,.82f,.84f, .55f,.62f,.82f,.62f, .2f,.32f,.2f,.03f, .2f,.03f,.88f,.03f},['인']=new[]{.10f,.92f,.48f,.92f, .48f,.92f,.48f,.52f, .48f,.52f,.10f,.52f, .10f,.52f,.10f,.92f, .80f,1,.80f,.34f, .2f,.32f,.2f,.03f, .2f,.03f,.88f,.03f}
        };
        private Mesh BandOf(DrawnCar d,int ink)
        {
            var key=(d.Car.Model,ink);if(bands.TryGetValue(key,out var made))return made;var shape=d.Body.Shapes[0];var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<int>();
            void Strip(float z0,float z1,float y0,float y1,float lean=0){var f=new[]{new Vector2(z0,y0),new Vector2(z1,y0),new Vector2(z1+lean,y1),new Vector2(z0+lean,y1)};Decal(shape,1,f,v,n,t);Decal(shape,-1,f,v,n,t);}
            void Text(string text,float middle,float y,float high,float thick)
            {
                foreach(int side in new[]{1,-1})for(int c=0;c<text.Length;c++)if(Strokes.TryGetValue(text[c],out var s))for(int i=0;i<s.Length;i+=4)
                {
                    float step=high*(text[c]<128?.72f:1.08f),begin=-step*text.Length*.5f+step*c;Vector2 At(float a,float b)=>new Vector2(middle+side*(begin+a*high*(text[c]<128?.8f:.98f)),y+b*high);
                    var p=At(s[i],s[i+1]);var q=At(s[i+2],s[i+3]);var along=(q-p).normalized;var over=new Vector2(-along.y,along.x)*thick*.5f;p-=along*thick*.45f;q+=along*thick*.45f;Decal(shape,side,new[]{p-over,q-over,q+over,p+over},v,n,t);
                }
            }
            if(ink==4){for(float z=-2.7f;z<2.7f;z+=.42f)Strip(z,z+.21f,.52f,.66f,.14f);Text("견인",.02f,.76f,.20f,.034f);}
            if(v.Count==0)return bands[key]=null;var mesh=new Mesh{name="Livery",indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetTriangles(t,0);mesh.RecalculateBounds();meshes.Add(mesh);return bands[key]=mesh;
        }
        private static float Top(TownCar shape,float z){float top=0;foreach(var v in shape.Vertices)if(Math.Abs(v.x)<.25f&&Math.Abs(v.z-z)<.22f)top=Math.Max(top,v.y);return top;}

        // ---- what they carry ----

        private Outfit Fitted(DrawnCar d)
        {
            if(outfits.TryGetValue(d,out var o))return o;o=new Outfit();outfits.Add(d,o);var shape=d.Body.Shapes[0];o.Skin=new GameObject("Livery");o.Skin.transform.SetParent(d.Root.transform,false);
            float back=0;foreach(var v in shape.Vertices)back=Math.Min(back,v.z);o.Back=back;
            for(int ink=0;ink<7;ink++){var band=BandOf(d,ink);if(band==null)continue;var r=Item("Band",o.Skin.transform,band,new[]{Ink(ink)});r.shadowCastingMode=ShadowCastingMode.Off;o.Skins.Add(r);}
            // The lamps: over the front seats, where the roof is highest.
            float at=-.1f;for(float z=1f;z>-1.2f;z-=.1f)if(Top(shape,z)>Top(shape,at)+.02f)at=z;for(float z=1.4f;z>-.6f;z-=.1f)if(Top(shape,z)>Top(shape,at)-.05f){at=z-.12f;break;}float top=o.Top=Top(shape,at)-.012f;
            o.Bar=new GameObject("Beacons");o.Bar.transform.SetParent(d.Root.transform,false);o.Bar.transform.localPosition=new Vector3(0,top,at);float half=.56f;
            var foot=new MapBuilder();foot.Box(-half,half,0,.035f,-.12f,.12f);foot.Box(-.10f,.10f,.03f,.115f,-.10f,.10f);Item("Bar",o.Bar.transform,Build(foot.ToMesh()),new[]{Ink(4)});
            var left=new MapBuilder();left.Box(-half,-.10f,.03f,.125f,-.115f,.115f);var right=new MapBuilder();right.Box(.10f,half,.03f,.125f,-.115f,.115f);o.LampA=Item("Lamp",o.Bar.transform,Build(left.ToMesh()),new[]{Ink(24)});o.LampB=Item("Lamp",o.Bar.transform,Build(right.ToMesh()),new[]{Ink(24)});
            var parts=new Dictionary<int,MapBuilder>();MapBuilder Of_(int ink){if(!parts.TryGetValue(ink,out var b))parts.Add(ink,b=new MapBuilder());return b;}
            // A mast behind the cab, its boom out over the back to where the cars hang, struts, the winch, and the arm with the bar that takes the wheels.
            const float bed=.62f;float reach=back-(float)CityLife.Boom,mast=Math.Min(1.72f,top+.10f);var m=Of_(1);m.Box(-.46f,.46f,bed,bed+.12f,-1.25f,-.75f,true);foreach(float x in new[]{-.30f,.30f}){m.Rod(new Vector3(x,bed,-.92f),new Vector3(x*.35f,mast,-1.15f),.05f,.045f,8);m.Rod(new Vector3(x,bed+.05f,back+.45f),new Vector3(x*.25f,mast-.02f,back+.05f),.04f,.035f,8);}
            o.Tip=new Vector3(0,mast+.12f,reach+.10f);m.Rod(new Vector3(0,mast,-1.10f),o.Tip,.075f,.055f,10);Of_(7).Rod(o.Tip+new Vector3(-.06f,-.02f,0),o.Tip+new Vector3(.06f,-.02f,0),.075f,.075f,14);
            Of_(4).Rod(new Vector3(-.17f,bed+.24f,-1.0f),new Vector3(.17f,bed+.24f,-1.0f),.12f,.12f,14);Of_(7).Rod(new Vector3(0,bed+.36f,-1.0f),new Vector3(0,mast+.05f,-1.35f),.010f,.010f,6);Of_(7).Rod(new Vector3(0,mast+.07f,-1.35f),o.Tip+Vector3.up*.05f,.010f,.010f,6);
            var fork=new MapBuilder();fork.Box(-.06f,.06f,-.06f,.06f,-(float)CityLife.Boom,.25f,true);fork.Box(-.82f,.82f,-.06f,.04f,-(float)CityLife.Boom-.12f,-(float)CityLife.Boom,true);foreach(float x in new[]{-.70f,.70f}){fork.Box(x-.13f,x+.13f,-.06f,.0f,-(float)CityLife.Boom-.62f,-(float)CityLife.Boom-.12f,true);fork.Box(x-.13f,x+.13f,-.06f,.14f,-(float)CityLife.Boom-.68f,-(float)CityLife.Boom-.60f,true);}
            o.Fork=Item("Fork",o.Skin.transform,Build(fork.ToMesh()),new[]{Ink(4)}).transform;o.Fork.localPosition=new Vector3(0,.42f,back);var rope=new MapBuilder();rope.Rod(Vector3.zero,Vector3.forward,.014f,.014f,6);var r_=Item("Cable",o.Skin.transform,Build(rope.ToMesh()),new[]{Ink(7)});r_.shadowCastingMode=ShadowCastingMode.Off;o.Cable=r_.transform;o.Cable.localPosition=o.Tip;
            // The hook itself, a hand high, with its eye and its red block above.
            var hook=new MapBuilder();var bend=new[]{new Vector3(0,.10f,0),new Vector3(0,.0f,.0f),new Vector3(0,-.07f,.03f),new Vector3(0,-.11f,.09f),new Vector3(0,-.09f,.15f),new Vector3(0,-.02f,.17f)};for(int i=0;i+1<bend.Length;i++)hook.Rod(bend[i],bend[i+1],i<4?.028f:.022f,i<3?.028f:.016f,8);hook.Box(-.05f,.05f,.09f,.22f,-.05f,.05f,true);o.Hook=Item("Hook",o.Skin.transform,Build(hook.ToMesh()),new[]{Ink(1)}).transform;
            foreach(var pair in parts)Item("Gear",o.Skin.transform,Build(pair.Value.ToMesh()),new[]{Ink(pair.Key)});return o;
        }
        private static void Turn_(GameObject what,bool on){if(what.activeSelf!=on)what.SetActive(on);}
        // Once a picture for each of them, after its body.
        private void Equip(DrawnCar d,double alpha,Vector3 eye)
        {
            var unit=d.Car.Unit;var place=d.Root.transform.localPosition;float away=(place-eye).magnitude;if(!d.Root.activeSelf)return;var o=Fitted(d);
            bool whole=d.Bent==null&&!d.Car.Crumpled;Turn_(o.Skin,away<320);foreach(var r in o.Skins)if(r.enabled!=whole)r.enabled=whole;
            // Beyond a few steps one sees the lamps rather than the car.
            bool on=unit.Lights&&!d.Car.LampsGone(true);double beat=life.World.Time*2.1+unit.Number*.31;bool first=beat%1<.5,quick=(beat*6)%1<.6;Show_(o.LampA,Ink(on&&first&&quick?25:24));Show_(o.LampB,Ink(on&&!first&&quick?25:24));
            // The arm with the bar lies along the back until a car is lifted with it; the hook goes down on its cable and stays at the car.
            float lift=(float)(unit.LiftBefore+(unit.Lift-unit.LiftBefore)*alpha),hooked=(float)(unit.Hook_Before+(unit.Hook_-unit.Hook_Before)*alpha),down=Mathf.SmoothStep(0,1,unit.Hitched?1:Mathf.Clamp01(lift*5));o.Fork.localPosition=new Vector3(0,.30f+.10f*(1-down)+.36f*lift,o.Back);o.Fork.localRotation=Quaternion.Euler(-78*(1-down),0,0);
            var rest=o.Tip+Vector3.down*.42f;var to=rest;if(unit.Load!=null)
            {
                var load=unit.Load;CityLife.Pose(load,alpha,out var p,out double h,out _);double end=load.Body.Length*(unit.ByRear?-.47:.47);var held=new Vector3((float)(p.X+Math.Cos(h)*end),place.y+.44f+.40f*lift,(float)(p.Z+Math.Sin(h)*end));to=Vector3.Lerp(rest,Quaternion.Inverse(d.Root.transform.localRotation)*(held-place),Mathf.SmoothStep(0,1,hooked));
            }
            o.Hook.localPosition=to;var line=to+Vector3.up*.2f-o.Tip;if(line.sqrMagnitude>1e-6f){o.Cable.localRotation=Quaternion.LookRotation(line,Vector3.forward);o.Cable.localScale=new Vector3(1,1,line.magnitude);}else o.Cable.localScale=Vector3.zero;
        }
        private static void Show_(Renderer r,Material m){if(r.sharedMaterial!=m)r.sharedMaterial=m;}
        // Amber on the walls and the road round the nearest two.
        private void Beacons(Vector3 eye,bool dark)
        {
            if(dayLights==null)return;if(beacons==null){beacons=new Light[2];for(int i=0;i<2;i++){beacons[i]=dayLights.CreateMarkerLight(root.transform,Vector3.zero,new Color(1,.45f,.05f));beacons[i].name="Beacon light";beacons[i].range=17;beacons[i].enabled=false;}}
            DrawnCar a=null,b=null;float da=130*130,db=da;if(dark)foreach(var d in cars){if(d.Car.Unit==null||!d.Car.Unit.Lights||!d.Root.activeSelf)continue;float w=(d.Root.transform.localPosition-eye).sqrMagnitude;if(w<da){b=a;db=da;a=d;da=w;}else if(w<db){b=d;db=w;}}
            for(int i=0;i<2;i++)
            {
                var d=i==0?a:b;var l=beacons[i];if(d==null){if(l.enabled)l.enabled=false;continue;}var u=d.Car.Unit;double beat=life.World.Time*2.1+u.Number*.31;bool on=(beat*6)%1<.75;if(l.enabled!=on)l.enabled=on;
                l.transform.localPosition=d.Root.transform.localPosition+Vector3.up*(outfits.TryGetValue(d,out var o)?o.Top+.45f:2);l.color=new Color(1,.45f,.05f);
            }
        }

        // ---- the crews ----

        private readonly Dictionary<int,Material[]> uniforms=new Dictionary<int,Material[]>();
        private static void Uniform(ref CityLooks.Set set){set.Pack=set.Headphones=set.Parasol=false;set.Clothes=0;set.Hat=CityLooks.Hat.Cap;set.Colour=7;}
        private Material[] Wears(int key,Material[] plain)
        {
            if(uniforms.TryGetValue(key,out var made))return made;made=(Material[])plain.Clone();var m=new Material(plain[0]){name="Tow uniform"};materials.Add(m);
            foreach(string slot in new[]{"_BaseColor","_Color"})if(m.HasProperty(slot))m.SetColor(slot,new Color(.62f,.78f,.16f));made[0]=RenderMaterials.Moving(m);uniforms.Add(key,made);return made;
        }
        // How the arms and the back go with what somebody does at the scene.
        private void AtWork(DrawnPerson d,CityLife.Person q,ref Vector3 pelvis)
        {
            if(q.Duty==CityLife.Duty.None)return;var at_=pelvis;var pose=PoseOf(d);double t=clock+q.Look*1.3;float S(double speed)=>(float)Math.Sin(t*speed);
            void Bow(float degrees){turns[(int)TownPeople.Bone.Spine]=TownPeople.Turn.About(0,degrees*.4f)*turns[(int)TownPeople.Bone.Spine];turns[(int)TownPeople.Bone.Spine1]=TownPeople.Turn.About(0,degrees*.35f)*turns[(int)TownPeople.Bone.Spine1];turns[(int)TownPeople.Bone.Spine2]=TownPeople.Turn.About(0,degrees*.25f)*turns[(int)TownPeople.Bone.Spine2];}
            void To(bool left,float x,float y,float z)=>pose.Hand(turns,at_,new Vector3(x,y,z),1,left);
            switch(q.Duty)
            {
                case CityLife.Duty.Works:Bow(34);To(false,.20f,.66f+.07f*S(4.1),.54f);To(true,-.18f,.68f+.07f*S(4.1+.6),.54f);break;
                case CityLife.Duty.Protests:Bow(5+4*S(2.2));To(false,.30f+.07f*S(4.6),1.22f+.13f*S(5.9),.42f);To(true,-.32f-.05f*S(3.9),1.12f+.12f*S(4.7),.36f);break;
            }
        }
        // The car of the player changes its shape and its paint with the one they drive.
        private void Redress(int i)
        {
            var d=cars[i];if(d.Car!=life.Own||d.Car.Hidden||d.Shape==d.Car.Model&&ownPainted==OwnPaint)return;if(!bodies.TryGetValue(d.Car.Model,out var body)&&(body=Fleet(d.Car.Model))!=null)bodies[d.Car.Model]=body;if(body==null)return;
            Drop_(d);ownPainted=OwnPaint;colours[Own_]=OwnPaint;if(paints[Own_]!=null){foreach(string slot in new[]{"_BaseColor","_Color"})if(paints[Own_].HasProperty(slot))paints[Own_].SetColor(slot,OwnPaint);}else paints[Own_]=Painted("Paint of the player",Own_,null);body.Paints.Remove(Own_);cars[i]=Show(d.Car,body);
        }
        private void Drop_(DrawnCar d){if(d.Riding!=null){Drop(ref d.Riding.Driver);Drop(ref d.Riding.Beside);Drop(ref d.Riding.Fare);}if(d.Bent!=null)UnityEngine.Object.Destroy(d.Bent);UnityEngine.Object.Destroy(d.Root);}
        private const int Own_=12;
    }
}
#endif
