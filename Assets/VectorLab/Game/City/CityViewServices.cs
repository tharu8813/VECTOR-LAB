#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The look of those who come when they are called: bands and words on the body, blue and red lamps on the roof, the doors and
    // the stretcher of the ambulance, the ladder of the fire engine, the crane of the tow truck, and what the crews wear and do.
    public sealed partial class CityView
    {
        private sealed class Outfit
        {
            public GameObject Skin,Bar;public readonly List<Renderer> Skins=new List<Renderer>();public Renderer LampA,LampB,Amber;public Transform DoorL,DoorR,Dark,Cot,Fork,Cable;public float Top,Back;public bool Wide;
        }
        private readonly Dictionary<DrawnCar,Outfit> outfits=new Dictionary<DrawnCar,Outfit>();
        private readonly Dictionary<(int Model,int Ink,CityLife.Service Service),Mesh> bands=new Dictionary<(int,int,CityLife.Service),Mesh>();
        private readonly Dictionary<int,Material> serviceInks=new Dictionary<int,Material>();
        private Light[] beacons;
        // Which paint the car of the player has when somebody else drives it.
        public Color OwnPaint=new Color(.55f,.57f,.59f);
        private Color ownPainted;

        // 0 blue, 1 yellow, 2 red, 3 white, 4 black, 5 orange, 6 green, 7 grey metal, 8 roller shutter, 9 mattress; 20 and up: lamps, dark and lit.
        private Material Ink(int id)
        {
            if(serviceInks.TryGetValue(id,out var m))return m;
            m=id switch
            {
                0=>Make("Service blue",new Color(.03f,.09f,.42f),0,.6f),1=>Make("Service yellow",new Color(.93f,.66f,.03f),0,.6f),2=>Make("Service red",new Color(.66f,.03f,.03f),0,.6f),3=>Make("Service white",new Color(.86f,.86f,.85f),0,.55f),
                4=>Make("Service black",new Color(.03f,.03f,.035f),0,.45f),5=>Make("Service orange",new Color(.93f,.30f,.03f),0,.5f),6=>Make("Service green",new Color(.05f,.42f,.20f),0,.5f),7=>Make("Service metal",new Color(.60f,.62f,.64f),.85f,.6f),
                8=>Make("Service shutter",new Color(.52f,.54f,.56f),.6f,.42f),9=>Make("Service mattress",new Color(.92f,.45f,.10f),0,.25f),
                20=>Make("Beacon red",new Color(.34f,.02f,.02f),0,.85f),21=>Lit("Beacon red lit",new Color(7,.12f,.08f)),22=>Make("Beacon blue",new Color(.02f,.06f,.34f),0,.85f),23=>Lit("Beacon blue lit",new Color(.10f,.45f,8)),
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
        // Strokes of the words on the sides, in boxes one high: 119, and in Hangul police, rescue, fire service and tow truck.
        private static readonly Dictionary<char,float[]> Strokes=new Dictionary<char,float[]>
        {
            ['1']=new[]{.45f,0,.45f,1, .25f,.82f,.45f,.98f},['9']=new[]{.75f,.98f,.75f,0, .2f,.96f,.75f,.96f, .2f,.96f,.2f,.5f, .2f,.5f,.75f,.5f},
            ['경']=new[]{.02f,.95f,.44f,.95f, .44f,.98f,.22f,.48f, .82f,1,.82f,.42f, .55f,.84f,.82f,.84f, .55f,.62f,.82f,.62f, .32f,.30f,.68f,.30f, .68f,.30f,.68f,.04f, .68f,.04f,.32f,.04f, .32f,.04f,.32f,.30f},
            ['찰']=new[]{.16f,1,.40f,1, .04f,.86f,.52f,.86f, .28f,.86f,.05f,.50f, .28f,.76f,.52f,.50f, .74f,1,.74f,.44f, .74f,.72f,.95f,.72f, .16f,.36f,.82f,.36f, .82f,.36f,.82f,.20f, .82f,.20f,.16f,.20f, .16f,.20f,.16f,.03f, .16f,.03f,.86f,.03f},
            ['구']=new[]{.2f,.95f,.8f,.95f, .8f,.97f,.74f,.56f, .04f,.42f,.96f,.42f, .5f,.42f,.5f,0},['급']=new[]{.2f,.97f,.8f,.97f, .8f,.99f,.76f,.70f, .04f,.56f,.96f,.56f, .22f,.42f,.22f,.03f, .78f,.42f,.78f,.03f, .22f,.24f,.78f,.24f, .22f,.03f,.78f,.03f},
            ['소']=new[]{.5f,1,.14f,.55f, .5f,.88f,.86f,.55f, .5f,.46f,.5f,.16f, .04f,.16f,.96f,.16f},['방']=new[]{.08f,1,.08f,.50f, .50f,1,.50f,.50f, .08f,.76f,.50f,.76f, .08f,.50f,.50f,.50f, .76f,1,.76f,.42f, .76f,.72f,.96f,.72f, .32f,.30f,.68f,.30f, .68f,.30f,.68f,.04f, .68f,.04f,.32f,.04f, .32f,.04f,.32f,.30f},
            ['견']=new[]{.02f,.95f,.44f,.95f, .44f,.98f,.22f,.44f, .82f,1,.82f,.34f, .55f,.84f,.82f,.84f, .55f,.62f,.82f,.62f, .2f,.32f,.2f,.03f, .2f,.03f,.88f,.03f},['인']=new[]{.10f,.92f,.48f,.92f, .48f,.92f,.48f,.52f, .48f,.52f,.10f,.52f, .10f,.52f,.10f,.92f, .80f,1,.80f,.34f, .2f,.32f,.2f,.03f, .2f,.03f,.88f,.03f}
        };
        private Mesh BandOf(DrawnCar d,int ink)
        {
            var service=d.Car.Unit.Service;var key=(d.Car.Model,ink,service);if(bands.TryGetValue(key,out var made))return made;var shape=d.Body.Shapes[0];var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<int>();
            void Strip(float z0,float z1,float y0,float y1,float lean=0){var f=new[]{new Vector2(z0,y0),new Vector2(z1,y0),new Vector2(z1+lean,y1),new Vector2(z0+lean,y1)};Decal(shape,1,f,v,n,t);Decal(shape,-1,f,v,n,t);}
            void Text(string text,float middle,float y,float high,float thick)
            {
                foreach(int side in new[]{1,-1})for(int c=0;c<text.Length;c++)if(Strokes.TryGetValue(text[c],out var s))for(int i=0;i<s.Length;i+=4)
                {
                    float step=high*(text[c]<128?.72f:1.08f),begin=-step*text.Length*.5f+step*c;Vector2 At(float a,float b)=>new Vector2(middle+side*(begin+a*high*(text[c]<128?.8f:.98f)),y+b*high);
                    var p=At(s[i],s[i+1]);var q=At(s[i+2],s[i+3]);var along=(q-p).normalized;var over=new Vector2(-along.y,along.x)*thick*.5f;p-=along*thick*.45f;q+=along*thick*.45f;Decal(shape,side,new[]{p-over,q-over,q+over,p+over},v,n,t);
                }
            }
            bool high=shape.Vertices.Length>0&&Top(shape,-.4f)>1.75f;
            switch(service)
            {
                case CityLife.Service.Police:if(ink==0){Strip(-2.6f,2.6f,.50f,.64f);Strip(-.55f,.12f,.50f,.94f,.16f);Text("경찰",-1.02f,.72f,.20f,.034f);}if(ink==1)Strip(-2.6f,2.6f,.645f,.685f);break;
                case CityLife.Service.Ambulance:if(ink==2){Strip(-3,3,.78f,.93f);Text("119",-1.55f,1.12f,.34f,.065f);}if(ink==5)Strip(-3,3,.71f,.765f);if(ink==6)Text("구급",-.72f,1.12f,.34f,.05f);break;
                case CityLife.Service.Fire:if(ink==3){Strip(-3,3,.74f,.87f);Text("119",-1.55f,1.10f,.36f,.065f);Text("소방",-.70f,1.10f,.36f,.05f);}if(ink==1)Strip(-3,3,.68f,.725f);break;
                case CityLife.Service.Tow:if(ink==4){for(float z=-2.7f;z<2.7f;z+=.42f)Strip(z,z+.21f,.52f,.66f,.14f);Text("견인",.02f,.76f,.20f,.034f);}break;
            }
            if(v.Count==0)return bands[key]=null;var mesh=new Mesh{name="Livery",indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetTriangles(t,0);mesh.RecalculateBounds();meshes.Add(mesh);return bands[key]=mesh;
        }
        private static float Top(TownCar shape,float z){float top=0;foreach(var v in shape.Vertices)if(Math.Abs(v.x)<.25f&&Math.Abs(v.z-z)<.22f)top=Math.Max(top,v.y);return top;}

        // ---- what they carry ----

        private Outfit Fitted(DrawnCar d)
        {
            if(outfits.TryGetValue(d,out var o))return o;o=new Outfit();outfits.Add(d,o);var unit=d.Car.Unit;var shape=d.Body.Shapes[0];o.Skin=new GameObject("Livery");o.Skin.transform.SetParent(d.Root.transform,false);
            float back=0;foreach(var v in shape.Vertices)back=Math.Min(back,v.z);o.Back=back;
            for(int ink=0;ink<7;ink++){var band=BandOf(d,ink);if(band==null)continue;var r=Item("Band",o.Skin.transform,band,new[]{Ink(ink)});r.shadowCastingMode=ShadowCastingMode.Off;o.Skins.Add(r);}
            // The lamps: over the front seats, where the roof is highest.
            float at=-.1f;for(float z=1f;z>-1.2f;z-=.1f)if(Top(shape,z)>Top(shape,at)+.02f)at=z;if(unit.Service!=CityLife.Service.Police)for(float z=1.4f;z>-.6f;z-=.1f)if(Top(shape,z)>Top(shape,at)-.05f){at=z-.12f;break;}float top=o.Top=Top(shape,at)-.012f;
            o.Bar=new GameObject("Beacons");o.Bar.transform.SetParent(d.Root.transform,false);o.Bar.transform.localPosition=new Vector3(0,top,at);float half=.56f;
            var foot=new MapBuilder();foot.Box(-half,half,0,.035f,-.12f,.12f);foot.Box(-.10f,.10f,.03f,.115f,-.10f,.10f);Item("Bar",o.Bar.transform,Build(foot.ToMesh()),new[]{Ink(4)});
            var left=new MapBuilder();left.Box(-half,-.10f,.03f,.125f,-.115f,.115f);var right=new MapBuilder();right.Box(.10f,half,.03f,.125f,-.115f,.115f);o.LampA=Item("Lamp",o.Bar.transform,Build(left.ToMesh()),new[]{Ink(unit.Service==CityLife.Service.Tow?24:20)});o.LampB=Item("Lamp",o.Bar.transform,Build(right.ToMesh()),new[]{Ink(unit.Service==CityLife.Service.Tow?24:unit.Service==CityLife.Service.Police?22:20)});
            var parts=new Dictionary<int,MapBuilder>();MapBuilder Of_(int ink){if(!parts.TryGetValue(ink,out var b))parts.Add(ink,b=new MapBuilder());return b;}
            if(unit.Service==CityLife.Service.Fire)
            {
                // A ladder and two suction hoses on the roof.
                float y=0;for(float z=at-.5f;z>back+.3f;z-=.3f)y=Math.Max(y,Top(shape,z));y+=.10f;float a=at-.35f,b=back+.12f;var m=Of_(7);foreach(float x in new[]{.12f,.52f})m.Box(x-.02f,x+.02f,y,y+.07f,b,a,true);for(float z=b+.1f;z<a;z+=.3f)m.Rod(new Vector3(.12f,y+.035f,z),new Vector3(.52f,y+.035f,z),.014f,.014f,6);foreach(float z in new[]{b+.35f,a-.35f})m.Box(-.62f,.62f,y-.10f,y-.05f,z-.03f,z+.03f,true);
                foreach(float x in new[]{-.50f,-.28f})Of_(4).Rod(new Vector3(x,y+.04f,b+.05f),new Vector3(x,y+.04f,a-.05f),.075f,.075f,12);
            }
            if(unit.Service==CityLife.Service.Tow)
            {
                // A mast behind the cab, its boom out over the back, and the fork that takes the wheels.
                float bed=.62f,mast=Math.Min(1.62f,top-.02f);var m=Of_(1);m.Box(-.46f,.46f,bed,bed+.12f,-1.25f,-.75f,true);foreach(float x in new[]{-.30f,.30f})m.Rod(new Vector3(x,bed,-.92f),new Vector3(x*.35f,mast,-1.15f),.05f,.045f,8);m.Rod(new Vector3(0,mast,-1.10f),new Vector3(0,mast-.10f,back-.18f),.062f,.05f,8);m.Rod(new Vector3(0,bed+.05f,-1.75f),new Vector3(0,mast-.06f,-1.9f),.035f,.035f,8);
                Of_(4).Rod(new Vector3(-.17f,bed+.24f,-1.0f),new Vector3(.17f,bed+.24f,-1.0f),.12f,.12f,14);var fork=new MapBuilder();fork.Box(-.05f,.05f,-.05f,.05f,-.62f,.10f,true);fork.Box(-.82f,.82f,-.05f,.03f,-.72f,-.62f,true);foreach(float x in new[]{-.72f,.72f})fork.Box(x-.10f,x+.10f,-.05f,.02f,-1.12f,-.62f,true);
                o.Fork=Item("Fork",d.Root.transform,Build(fork.ToMesh()),new[]{Ink(4)}).transform;o.Fork.localPosition=new Vector3(0,.42f,back+.06f);var rope=new MapBuilder();rope.Rod(Vector3.zero,Vector3.forward,.012f,.012f,6);var r=Item("Cable",d.Root.transform,Build(rope.ToMesh()),new[]{Ink(4)});r.shadowCastingMode=ShadowCastingMode.Off;o.Cable=r.transform;o.Cable.localPosition=new Vector3(0,mast-.12f,back-.18f);o.Cable.gameObject.SetActive(false);
            }
            if(unit.Service==CityLife.Service.Ambulance)
            {
                // The back: a dark opening with two leaves before it, and the stretcher.
                float high=Top(shape,back+.35f)-.16f,low=.52f,wide=.68f;var hole=new MapBuilder();hole.Box(-wide,wide,low,high,back-.012f,back+.02f,true);o.Dark=Item("Inside",d.Root.transform,Build(hole.ToMesh()),new[]{Ink(4)}).transform;
                foreach(bool l in new[]{true,false})
                {
                    var leaf=new MapBuilder();float to=l?wide:-wide;leaf.Box(Math.Min(0,to),Math.Max(0,to),low,high,-.03f,0,true);var hinge=new GameObject("Back door").transform;hinge.SetParent(d.Root.transform,false);hinge.localPosition=new Vector3(l?-wide:wide,0,back-.014f);Item("Leaf",hinge,Build(leaf.ToMesh()),new[]{Ink(3)});
                    var strip=new MapBuilder();strip.Box(Math.Min(0,to),Math.Max(0,to),.78f,.93f,-.034f,.004f,true);Item("Band",hinge,Build(strip.ToMesh()),new[]{Ink(2)});if(l)o.DoorL=hinge;else o.DoorR=hinge;
                }
                o.Cot=new GameObject("Stretcher").transform;o.Cot.SetParent(root.transform,false);var steel=new MapBuilder();foreach(float x in new[]{-.27f,.27f})steel.Rod(new Vector3(x,.60f,-.95f),new Vector3(x,.60f,.95f),.018f,.018f,8);
                foreach(float z in new[]{-.95f,.95f})steel.Rod(new Vector3(-.27f,.60f,z),new Vector3(.27f,.60f,z),.018f,.018f,8);foreach(float x in new[]{-.25f,.25f}){steel.Rod(new Vector3(x,.60f,-.62f),new Vector3(x,.12f,.55f),.014f,.014f,6);steel.Rod(new Vector3(x,.60f,.62f),new Vector3(x,.12f,-.55f),.014f,.014f,6);}
                var bed=new MapBuilder();bed.Box(-.25f,.25f,.60f,.68f,-.92f,.92f,true);var pillow=new MapBuilder();pillow.Box(-.17f,.17f,.68f,.73f,.58f,.88f);var wheels=new MapBuilder();foreach(float x in new[]{-.25f,.25f})foreach(float z in new[]{-.55f,.55f})wheels.Rod(new Vector3(x-.02f,.08f,z),new Vector3(x+.02f,.08f,z),.08f,.08f,12);
                Item("Frame",o.Cot,Build(steel.ToMesh()),new[]{Ink(7)});Item("Mattress",o.Cot,Build(bed.ToMesh()),new[]{Ink(9)});Item("Pillow",o.Cot,Build(pillow.ToMesh()),new[]{Ink(3)});Item("Wheels",o.Cot,Build(wheels.ToMesh()),new[]{Ink(4)});o.Cot.gameObject.SetActive(false);
            }
            foreach(var pair in parts)Item("Gear",o.Skin.transform,Build(pair.Value.ToMesh()),new[]{Ink(pair.Key)});return o;
        }
        private static void Turn_(GameObject what,bool on){if(what.activeSelf!=on)what.SetActive(on);}
        // The stretcher stands this high; whoever lies on it with it.
        private const float CotHigh=.68f;
        // Once a picture for each of them, after its body.
        private void Equip(DrawnCar d,double alpha,Vector3 eye)
        {
            var unit=d.Car.Unit;var place=d.Root.transform.localPosition;float away=(place-eye).magnitude;if(!d.Root.activeSelf){if(outfits.TryGetValue(d,out var far)&&far.Cot!=null)Turn_(far.Cot.gameObject,false);return;}var o=Fitted(d);
            bool whole=d.Bent==null&&!d.Car.Crumpled;Turn_(o.Skin,away<320);foreach(var r in o.Skins)if(r.enabled!=whole)r.enabled=whole;
            // Beyond a few steps one sees the lamps rather than the car.
            bool on=unit.Lights&&!d.Car.LampsGone(true);double beat=life.World.Time*2.1+unit.Number*.31;bool first=beat%1<.5,quick=(beat*6)%1<.6;bool tow=unit.Service==CityLife.Service.Tow,police=unit.Service==CityLife.Service.Police;
            Show_(o.LampA,Ink((tow?24:20)+(on&&first&&quick?1:0)));Show_(o.LampB,Ink((tow?24:police?22:20)+(on&&!first&&quick?1:0)));
            if(o.Fork!=null)
            {
                float lift=(float)(unit.LiftBefore+(unit.Lift-unit.LiftBefore)*alpha);bool holds=unit.Load!=null&&unit.Hitched;o.Fork.localPosition=new Vector3(0,.30f+(holds?.06f+.30f*lift:.12f),o.Back+.06f);o.Fork.localRotation=Quaternion.Euler(holds?0:-72,0,0);
                bool rope=unit.Load!=null;Turn_(o.Cable.gameObject,rope);if(rope){var load=unit.Load;CityLife.Pose(load,alpha,out var p,out double h,out _);var hook=new Vector3((float)(p.X+Math.Cos(h)*load.Body.Length*.46),place.y+.42f+.35f*lift,(float)(p.Z+Math.Sin(h)*load.Body.Length*.46));var to=Quaternion.Inverse(d.Root.transform.localRotation)*(hook-place)-o.Cable.localPosition;o.Cable.localRotation=Quaternion.LookRotation(to);o.Cable.localScale=new Vector3(1,1,to.magnitude);}
            }
            if(o.Cot!=null)
            {
                float open=(float)(unit.RearBefore+(unit.Rear-unit.RearBefore)*alpha);open=open*open*(3-2*open);Turn_(o.Dark.gameObject,open>0);Turn_(o.DoorL.gameObject,open>0);Turn_(o.DoorR.gameObject,open>0);if(open>0){o.DoorL.localRotation=Quaternion.Euler(0,112*open,0);o.DoorR.localRotation=Quaternion.Euler(0,-112*open,0);}
                var cot=unit.Cot;Turn_(o.Cot.gameObject,cot.Out&&away<260);if(cot.Out)
                {
                    double x=cot.Before.X+(cot.At.X-cot.Before.X)*alpha,z=cot.Before.Z+(cot.At.Z-cot.Before.Z)*alpha,h=cot.HeadingBefore+Math.IEEERemainder(cot.Heading-cot.HeadingBefore,2*Math.PI)*alpha;
                    o.Cot.localPosition=new Vector3((float)x,(float)SpatialCity.Height(x,z,out _,out _),(float)z);o.Cot.localRotation=Quaternion.LookRotation(new Vector3((float)Math.Cos(h),0,(float)Math.Sin(h)));
                }
            }
        }
        private static void Show_(Renderer r,Material m){if(r.sharedMaterial!=m)r.sharedMaterial=m;}
        // Red and blue on the walls and the road round the nearest two.
        private void Beacons(Vector3 eye,bool dark)
        {
            if(dayLights==null)return;if(beacons==null){beacons=new Light[2];for(int i=0;i<2;i++){beacons[i]=dayLights.CreateMarkerLight(root.transform,Vector3.zero,Color.red);beacons[i].name="Beacon light";beacons[i].range=17;beacons[i].enabled=false;}}
            DrawnCar a=null,b=null;float da=130*130,db=da;if(dark)foreach(var d in cars){if(d.Car.Unit==null||!d.Car.Unit.Lights||!d.Root.activeSelf)continue;float w=(d.Root.transform.localPosition-eye).sqrMagnitude;if(w<da){b=a;db=da;a=d;da=w;}else if(w<db){b=d;db=w;}}
            for(int i=0;i<2;i++)
            {
                var d=i==0?a:b;var l=beacons[i];if(d==null){if(l.enabled)l.enabled=false;continue;}var u=d.Car.Unit;double beat=life.World.Time*2.1+u.Number*.31;bool first=beat%1<.5,on=(beat*6)%1<.75;if(l.enabled!=on)l.enabled=on;
                l.transform.localPosition=d.Root.transform.localPosition+Vector3.up*(outfits.TryGetValue(d,out var o)?o.Top+.45f:2);l.color=u.Service==CityLife.Service.Tow?new Color(1,.45f,.05f):u.Service==CityLife.Service.Police&&!first?new Color(.12f,.3f,1):new Color(1,.08f,.05f);
            }
        }

        // ---- the crews ----

        private readonly Dictionary<(int Key,CityLife.Service Service),Material[]> uniforms=new Dictionary<(int,CityLife.Service),Material[]>();
        private static void Uniform(CityLife.Service s,ref CityLooks.Set set)
        {
            set.Pack=set.Headphones=set.Parasol=false;set.Clothes=0;switch(s){case CityLife.Service.Police:set.Hat=CityLooks.Hat.Cap;set.Colour=1;break;case CityLife.Service.Tow:set.Hat=CityLooks.Hat.Cap;set.Colour=7;break;case CityLife.Service.Fire:set.Hat=CityLooks.Hat.Cap;set.Colour=2;break;default:set.Hat=CityLooks.Hat.None;break;}
        }
        private Material[] Wears(int key,Material[] plain,CityLife.Service s)
        {
            if(uniforms.TryGetValue((key,s),out var made))return made;made=(Material[])plain.Clone();var m=new Material(plain[0]){name=s+" uniform"};materials.Add(m);
            var tint=s switch{CityLife.Service.Police=>new Color(.13f,.19f,.40f),CityLife.Service.Ambulance=>new Color(1,.42f,.20f),CityLife.Service.Fire=>new Color(.92f,.60f,.20f),_=>new Color(.62f,.78f,.16f)};
            foreach(string slot in new[]{"_BaseColor","_Color"})if(m.HasProperty(slot))m.SetColor(slot,tint);made[0]=RenderMaterials.Moving(m);uniforms.Add((key,s),made);return made;
        }
        // How the arms and the back go with what somebody does at the scene.
        private void AtWork(DrawnPerson d,CityLife.Person q,ref Vector3 pelvis)
        {
            if(q.Duty==CityLife.Duty.None&&!q.Cuffed)return;var at_=pelvis;var pose=PoseOf(d);double t=clock+q.Look*1.3;float S(double speed)=>(float)Math.Sin(t*speed);
            void Bow(float degrees){turns[(int)TownPeople.Bone.Spine]=TownPeople.Turn.About(0,degrees*.4f)*turns[(int)TownPeople.Bone.Spine];turns[(int)TownPeople.Bone.Spine1]=TownPeople.Turn.About(0,degrees*.35f)*turns[(int)TownPeople.Bone.Spine1];turns[(int)TownPeople.Bone.Spine2]=TownPeople.Turn.About(0,degrees*.25f)*turns[(int)TownPeople.Bone.Spine2];}
            void To(bool left,float x,float y,float z)=>pose.Hand(turns,at_,new Vector3(x,y,z),1,left);
            if(q.Cuffed){To(false,.06f,.94f,-.17f);To(true,-.06f,.94f,-.17f);return;}
            switch(q.Duty)
            {
                case CityLife.Duty.Directs:{float w=(S(3.1)+1)*.5f;To(false,.24f,1.50f,.44f);To(true,-.62f+.34f*w,1.36f+.10f*w,.16f+.24f*w);break;}
                case CityLife.Duty.Treats:Bow(48);To(false,.16f+.04f*S(2.3),.52f+.03f*S(3.7),.60f);To(true,-.14f,.50f+.03f*S(2.9),.58f);break;
                case CityLife.Duty.Cuffs:Bow(8);To(false,.10f,.98f+.02f*S(5),.42f);To(true,-.10f,.98f,.42f);break;
                case CityLife.Duty.Works:Bow(34);To(false,.20f,.66f+.07f*S(4.1),.54f);To(true,-.18f,.68f+.07f*S(4.1+.6),.54f);break;
                case CityLife.Duty.Pushes:Bow(7);To(false,.22f,.88f,.42f);To(true,-.22f,.88f,.42f);break;
                case CityLife.Duty.Protests:Bow(5+4*S(2.2));To(false,.30f+.07f*S(4.6),1.22f+.13f*S(5.9),.42f);To(true,-.32f-.05f*S(3.9),1.12f+.12f*S(4.7),.36f);break;
            }
        }
        // The car of the player changes its shape and its paint with the one they drive.
        private void Redress(int i)
        {
            var d=cars[i];if(d.Car!=life.Own||d.Car.Hidden||d.Shape==d.Car.Model&&ownPainted==OwnPaint)return;if(!bodies.TryGetValue(d.Car.Model,out var body)&&(body=Fleet(d.Car.Model))!=null)bodies[d.Car.Model]=body;if(body==null)return;
            Drop_(d);ownPainted=OwnPaint;colours[Own_]=OwnPaint;paints[Own_]=Painted("Paint of the player",Own_,null);body.Paints.Remove(Own_);cars[i]=Show(d.Car,body);
        }
        private void Drop_(DrawnCar d){if(d.Riding!=null){Drop(ref d.Riding.Driver);Drop(ref d.Riding.Beside);Drop(ref d.Riding.Fare);}if(d.Bent!=null)UnityEngine.Object.Destroy(d.Bent);UnityEngine.Object.Destroy(d.Root);}
        private const int Own_=12;
    }
}
#endif
