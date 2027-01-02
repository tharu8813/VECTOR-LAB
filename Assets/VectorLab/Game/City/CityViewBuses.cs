#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VectorLab.Research
{
    // The buses as one sees them: doors that swing open, seats and poles behind clear windows, whoever rides, the number in
    // lights at the front, and the shelters where people wait.
    public sealed partial class CityView
    {
        private const float FarBusInside=140,FarBusRider=120,DropBusRider=150;
        private sealed class DrawnBus
        {
            public CityLife.BusRun Run;public GameObject Inside;public readonly Transform[] Leaves=new Transform[4];public MeshRenderer Buttons;public GameObject Stopping;public Transform Mark;
            public int Changes=-1;public bool Lit;public DrawnPerson Driver;public readonly Dictionary<CityLife.Person,DrawnPerson> Riders=new Dictionary<CityLife.Person,DrawnPerson>();
        }
        private readonly Dictionary<DrawnCar,DrawnBus> buses=new Dictionary<DrawnCar,DrawnBus>();
        private readonly Dictionary<int,Body> busBodies=new Dictionary<int,Body>();
        private readonly List<CityLife.Person> leftBus=new List<CityLife.Person>();
        private BusModel busModel;private TownCar busWheel;private TownFleet busFile;
        private Mesh[] busRoom;private Mesh[] busLeaves;private int[][] busLeafLooks;private Material[] busStuff;private Material busAmber,busButton,busRing;private Material[] busSigns;
        private int newBusRiders;
        private static readonly string[] BusPictures={"Fleet/Bus_blue","Fleet/Bus_green","Fleet/Bus_yellow"};
        private static readonly Color[] BusInks={new Color(.10f,.28f,.72f),new Color(.09f,.46f,.22f),new Color(.86f,.56f,.05f)};

        private Body BusBody(int colour)
        {
            colour%=BusPictures.Length;if(busBodies.TryGetValue(colour,out var known))return known;
            if(busFile==null){var file=Resources.Load<TextAsset>("Fleet/Bus");if(file==null){Debug.LogError("Fleet file missing: Bus");return null;}busFile=TownFleet.Parse(file.bytes);Resources.UnloadAsset(file);}
            var e=busFile.Find("Bus");if(e==null)return null;busModel??=BusModel.Of(e.Body);busWheel??=BusModel.Wheel(e.Wheel);Body body;
            if(busBodies.Count==0)body=Prepare(busModel.Whole.Hubs,busWheel,busModel.Shell,TownCar.Join(busModel.Whole,busWheel,0),TownCar.Join(busModel.Whole,busWheel,0),TownCar.Join(busModel.Whole,busWheel,.16f));
            else{Body first=null;foreach(var b in busBodies.Values){first=b;break;}body=new Body{Hubs=first.Hubs,Shapes=first.Shapes,Meshes=first.Meshes,Looks=first.Looks,Wheel=first.Wheel,WheelLooks=first.WheelLooks};}
            body.Skin=body.WheelSkin=Resources.Load<Texture2D>(BusPictures[colour]);body.Trim=CarLacquer.Make("Bus body "+colour,Color.white,0,.25f,body.Skin,true);if(body.Trim!=null)materials.Add(body.Trim);else body.Trim=Pictured("Bus body "+colour,Color.white,body.Skin,.6f);
            body.Rubber=Pictured("Bus wheel "+colour,Color.white,body.Skin,.34f);busBodies.Add(colour,body);return body;
        }
        private void MakeBusParts()
        {
            if(busRoom!=null)return;busRoom=Array.ConvertAll(busModel.Room,Wide);busLeaves=new Mesh[4];busLeafLooks=new int[4][];for(int i=0;i<4;i++)busLeaves[i]=Build(busModel.Leaves[i],out busLeafLooks[i]);
            busStuff=new Material[busRoom.Length];void Stuff(BusModel.Stuff s,Color c,float metal_,float smooth)=>busStuff[(int)s]=Make("Bus "+s,c,metal_,smooth);
            Stuff(BusModel.Stuff.Floor,new Color(.15f,.17f,.20f),0,.38f);Stuff(BusModel.Stuff.Panel,new Color(.80f,.81f,.79f),0,.45f);Stuff(BusModel.Stuff.Seat,new Color(.08f,.22f,.46f),0,.12f);Stuff(BusModel.Stuff.Pole,new Color(.95f,.66f,.06f),0,.62f);Stuff(BusModel.Stuff.Dark,new Color(.07f,.07f,.08f),0,.4f);
            Stuff(BusModel.Stuff.Shell,new Color(.36f,.39f,.43f),0,.5f);Stuff(BusModel.Stuff.Kept,new Color(.92f,.42f,.06f),0,.12f);Stuff(BusModel.Stuff.Edge,new Color(.95f,.72f,.05f),0,.4f);Stuff(BusModel.Stuff.Steel,new Color(.66f,.68f,.70f),.85f,.6f);Stuff(BusModel.Stuff.Paper,new Color(.90f,.89f,.84f),0,.3f);Stuff(BusModel.Stuff.Print,new Color(.10f,.36f,.62f),0,.35f);busStuff[(int)BusModel.Stuff.Pane]=clearGlass??glass;
            busStuff[(int)BusModel.Stuff.Lamp]=Lit("Bus lamp",new Color(1.5f,1.5f,1.4f));busButton=Make("Bus button",new Color(.55f,.05f,.04f),0,.6f);busRing=Lit("Bus button pressed",new Color(3.2f,.22f,.12f));busStuff[(int)BusModel.Stuff.Button]=busButton;busAmber=Lit("Bus number",new Color(3,1.45f,.16f));
        }
        // Figures of seven strokes, as made of lights; the middle of the number at the place given.
        private static void Figures7(MapBuilder b,string text,Vector3 middle,Vector3 right,float high,float deep)
        {
            var up=Vector3.up;var out_=Vector3.Cross(up,right).normalized;float wide=high*.52f,step=high*.78f,t=high*.13f;var at=middle-right*(step*(text.Length-1)*.5f);
            foreach(char c in text)
            {
                int on=c switch{'0'=>0x3F,'1'=>0x06,'2'=>0x5B,'3'=>0x4F,'4'=>0x66,'5'=>0x6D,'6'=>0x7D,'7'=>0x07,'8'=>0x7F,'9'=>0x6F,_=>0x40};float w=wide*.5f,h=high*.5f;
                void Bar(float x,float y,bool flat){float a=flat?w-t*.2f:t*.5f,k=flat?t*.5f:h*.5f-t*.2f;var m=at+right*x+up*y+out_*deep;b.Quad(m-right*a-up*k,m+right*a-up*k,m+right*a+up*k,m-right*a+up*k,out_);}
                if((on&1)!=0)Bar(0,h,true);if((on&2)!=0)Bar(w,h*.5f,false);if((on&4)!=0)Bar(w,-h*.5f,false);if((on&8)!=0)Bar(0,-h,true);if((on&16)!=0)Bar(-w,-h*.5f,false);if((on&32)!=0)Bar(-w,h*.5f,false);if((on&64)!=0)Bar(0,0,true);at+=right*step;
            }
        }
        private DrawnBus BusOf(DrawnCar d)
        {
            if(buses.TryGetValue(d,out var known))return known;MakeBusParts();var run=d.Car.Bus;var b=new DrawnBus{Run=run,Inside=new GameObject("Bus inside")};b.Inside.transform.SetParent(d.Root.transform,false);
            for(int i=0;i<busRoom.Length;i++){if(busRoom[i].vertexCount==0)continue;var r=Item(((BusModel.Stuff)i).ToString(),b.Inside.transform,busRoom[i],new[]{busStuff[i]});r.shadowCastingMode=ShadowCastingMode.Off;r.motionVectorGenerationMode=MotionVectorGenerationMode.Object;if(i==(int)BusModel.Stuff.Button)b.Buttons=r;}
            for(int i=0;i<4;i++){var r=Item("Bus door",b.Inside.transform,busLeaves[i],Array.Empty<Material>());r.motionVectorGenerationMode=MotionVectorGenerationMode.Object;b.Leaves[i]=r.transform;r.transform.localPosition=busModel.Hinges[i];}
            // "Stop" over the driver, once somebody has rung.
            var sign=new MapBuilder();sign.Box(-.58f,-.40f,BusModel.BoardLow+.03f,BusModel.BoardLow+.09f,BusModel.BoardZ-.012f,BusModel.BoardZ+.002f,true);b.Stopping=Item("Bus stop lamp",b.Inside.transform,Build(sign.ToMesh()),new[]{busRing}).gameObject;b.Stopping.SetActive(false);
            // The line on the board, a dot for every stop, and the number of the bus; the lit dot is where it stops next.
            var line=new MapBuilder();int stops=run.Line.Stops.Count;Figures7(line,run.Line.Number,new Vector3(-.49f,BusModel.BoardLow+.165f,BusModel.BoardZ),Vector3.right,.085f,.006f);line.Box(BoardAt(0,stops),BoardAt(stops-1,stops),BusModel.BoardLow+.112f,BusModel.BoardLow+.120f,BusModel.BoardZ-.006f,BusModel.BoardZ+.002f,true);for(int i=0;i<stops;i++)line.Box(BoardAt(i,stops)-.010f,BoardAt(i,stops)+.010f,BusModel.BoardLow+.106f,BusModel.BoardLow+.126f,BusModel.BoardZ-.010f,BusModel.BoardZ+.002f,true);Item("Bus board",b.Inside.transform,Build(line.ToMesh()),new[]{busAmber}).shadowCastingMode=ShadowCastingMode.Off;
            var mark=new MapBuilder();mark.Box(-.022f,.022f,-.022f,.022f,-.014f,.002f,true);b.Mark=Item("Bus next stop",b.Inside.transform,Build(mark.ToMesh()),new[]{busRing}).transform;
            var number=new MapBuilder();Figures7(number,run.Line.Number,new Vector3(0,2.826f,5.13f),Vector3.left,.27f,.05f);Figures7(number,run.Line.Number,new Vector3(0,2.795f,-5.52f),Vector3.right,.24f,.05f);
            var amber=Item("Bus number",d.Root.transform,Build(number.ToMesh()),new[]{busAmber});amber.shadowCastingMode=ShadowCastingMode.Off;buses.Add(d,b);return b;
        }
        private static float BoardAt(int i,int n)=>-.34f+.90f*i/Math.Max(1,n-1);
        // Once a picture for every bus, after its body.
        private void DrawBus(DrawnCar d,double alpha,Vector3 eye)
        {
            if(busModel==null)return;var place=d.Root.transform.localPosition;float away=(place-eye).magnitude;bool near=d.Root.activeSelf&&d.Level==0;var b=BusOf(d);var run=b.Run;
            if(b.Inside.activeSelf!=near)b.Inside.SetActive(near);if(!near){DropRiders(b,away>DropBusRider);return;}
            if(b.Changes!=d.Changes)
            {
                b.Changes=d.Changes;d.Renderer.sharedMaterials=BusPanes(d.Body.Looks[0],d);for(int i=0;i<4;i++)b.Leaves[i].GetComponent<MeshRenderer>().sharedMaterials=BusPanes(busLeafLooks[i],d);
            }
            for(int i=0;i<4;i++){double was=i<2?run.FrontBefore:run.RearBefore,now=i<2?run.Front:run.Rear;b.Leaves[i].localRotation=Quaternion.Euler(0,BusModel.Swing(i,(float)(was+(now-was)*alpha)),0);}
            b.Mark.localPosition=new Vector3(BoardAt(run.Next,run.Line.Stops.Count),BusModel.BoardLow+.116f,BusModel.BoardZ);if(b.Lit!=run.Bell){b.Lit=run.Bell;b.Buttons.sharedMaterial=run.Bell?busRing:busButton;b.Stopping.SetActive(run.Bell);}
            if(figures==null||away>FarBusRider){DropRiders(b,away>DropBusRider);return;}
            if(!d.Car.Empty)
            {
                b.Driver??=Show(new CityLife.Person{Look=d.Car.Who,Even=true});See(b.Driver,true);Dressed(b.Driver,away);PutIn(b.Driver,d,new Vector3(-.70f,BusModel.Floor+.03f,4.32f),Math.PI/2,0,0,1,null,0,true);
            }
            else See(b.Driver,false);
            var t=d.Root.transform;var from=Quaternion.Inverse(t.localRotation)*(eye-place);
            foreach(var p in run.Aboard)
            {
                if(!b.Riders.TryGetValue(p,out var who)){if(newBusRiders++>0)continue;who=Show(new CityLife.Person{Look=p.Look});who.Root.name="Bus rider";b.Riders.Add(p,who);}
                var r=p.Trip;if(r==null)continue;double x=Mix(r.XBefore,r.X),z=Mix(r.ZBefore,r.Z),seat=Mix(r.SeatBefore,r.Seat),press=Mix(r.PressBefore,r.Press);double Mix(double a,double c)=>a+(c-a)*alpha;
                double heading=r.HeadingBefore+Math.IEEERemainder(r.Heading-r.HeadingBefore,2*Math.PI)*alpha;var at=new Vector3((float)x,(float)BusModel.Under(x,z),(float)z);
                bool seen=(new Vector2(at.x-from.x,at.z-from.z)).sqrMagnitude>.42f*.42f;See(who,seen);if(!seen)continue;Dressed(who,away);Vector3? hand=null;float share=0;bool left=false;
                if(press>0){var (bx,bz)=BusModel.Button(x,z+.25);hand=new Vector3(bx,BusModel.ButtonHigh,bz);share=(float)Math.Min(1,press);}
                // Whoever stands holds on to the pole beside them.
                else if(seat<=0&&r.Speed<.05&&r.Now==CityLife.BusTrip.Part.Rides)
                {float best=.70f*.70f;foreach(var q in BusModel.Poles){float dx=q.X-at.x,dz=q.Z-at.z,m=dx*dx+dz*dz;if(m>=best||m<.05f)continue;best=m;hand=new Vector3(q.X,at.y+1.18f,q.Z);share=1;}}
                PutIn(who,d,at,heading,Mix(r.StrideBefore,r.Stride),r.Speed,seat>0?seat:-1,hand,share,left,p.Look);
            }
            leftBus.Clear();foreach(var pair in b.Riders)if(!run.Aboard.Contains(pair.Key))leftBus.Add(pair.Key);foreach(var p in leftBus){var who=b.Riders[p];Drop(ref who);b.Riders.Remove(p);}
        }
        private void Dressed(DrawnPerson d,float away){int level=away<11?0:away<26?1:2;if(level!=d.Level){d.Level=level;d.Renderer.sharedMesh=d.Meshes[level];}}
        // Somebody at a place in the bus; the driver has both hands on the wheel.
        private void PutIn(DrawnPerson d,DrawnCar bus,Vector3 at,double heading,double stride,double pace,double seated,Vector3? hand,float share,bool drives,int look=0)
        {
            if(d.Root.transform.parent!=bus.Root.transform)d.Root.transform.SetParent(bus.Root.transform,false);var facing=Quaternion.LookRotation(new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)));
            figures.Pose(d.Look,stride,pace/d.Scale,clock+look*2.9,0,turns,out var pelvis,drives||hand.HasValue?TownPeople.Kind.Idle:look%4==0?TownPeople.Kind.Text:TownPeople.Kind.Idle,false,seated);ArmRoom.Of(d.Look).Keep(turns,pelvis);var back=Quaternion.Inverse(facing);
            if(drives)foreach(bool l in new[]{true,false})PoseOf(d).Hand(turns,pelvis,back*(new Vector3(-.70f+(l?-.20f:.20f),1.27f,4.72f)-at)/d.Scale,1,l);
            else if(hand.HasValue&&share>0){float s=share*share*(3-2*share);var to=back*(hand.Value-at);PoseOf(d).Hand(turns,pelvis,to/d.Scale,s,to.x<-.05f);}
            d.Moving=false;d.Root.transform.localPosition=at;d.Root.transform.localRotation=facing;d.Bones[0].localPosition=pelvis;for(int i=0;i<d.Bones.Length;i++){var t=turns[i];d.Bones[i].localRotation=new Quaternion(t.X,t.Y,t.Z,t.W);}
        }
        private void DropRiders(DrawnBus b,bool all)
        {
            See(b.Driver,false);foreach(var d in b.Riders.Values)See(d,false);if(!all||b.Driver==null&&b.Riders.Count==0)return;Drop(ref b.Driver);foreach(var p in new List<CityLife.Person>(b.Riders.Keys)){var d=b.Riders[p];Drop(ref d);}b.Riders.Clear();
        }
        private Material[] BusPanes(int[] looks,DrawnCar d)
        {
            int look=Math.Max(0,d.Lit);var list=new Material[looks.Length];for(int i=0;i<list.Length;i++)list[i]=(TownCar.Look)looks[i]==TownCar.Look.Glass&&clearGlass!=null?clearGlass:Of(d.Body,looks[i],d.Paint,look/2,look%2);return list;
        }

        // ---- The stops ----

        private IEnumerator<float> StageBusStopsStaged(bool staged,System.Diagnostics.Stopwatch swSlice)
        {
            if(BusStops.All.Length==0)yield break;var steel=Make("Bus stop steel",new Color(.24f,.26f,.29f),.75f,.55f);var wood=Make("Bus stop bench",new Color(.42f,.27f,.15f),0,.35f);var roof=Make("Bus stop roof",new Color(.13f,.15f,.18f),.2f,.6f);var pane=clearGlass??glass;var white=Make("Bus stop paper",new Color(.90f,.91f,.90f),0,.4f);var lamp=Lit("Bus stop lamp",new Color(1.3f,1.35f,1.4f));
            var inks=new Material[BusInks.Length];for(int i=0;i<inks.Length;i++)inks[i]=Make("Bus line "+i,BusInks[i],0,.5f);
            const float L=BusStops.Left,R=BusStops.Right;
            for(int si=0;si<BusStops.All.Length;si++)
            {
                var s=BusStops.All[si];
                var metal_=new MapBuilder();var bench=new MapBuilder();var top=new MapBuilder();var panes=new MapBuilder();var paper=new MapBuilder();var light=new MapBuilder();var numbers=new MapBuilder[s.Lines.Count];float back=(float)s.Back;
                // x along the kerb the way the bus drives, z in from the kerb. Seen from the road the bus comes from the left: in the numbers of the item x runs the other way.
                static void Slab(MapBuilder to,float x0,float x1,float y0,float y1,float z0,float z1,bool all=false)=>to.Box(-x1,-x0,y0,y1,z0,z1,all);
                foreach(float x in new[]{L+.05f,(L+R)*.5f,R-.05f})Slab(metal_,x-.04f,x+.04f,0,BusStops.High,back-.12f,back-.04f);
                foreach(float x in new[]{L+.05f,R-.05f})Slab(metal_,x-.035f,x+.035f,BusStops.High-.10f,BusStops.High,back-1.45f,back-.04f);
                Slab(metal_,L,R,BusStops.High-.10f,BusStops.High,back-.12f,back-.04f);Slab(metal_,L,R,.10f,.16f,back-.11f,back-.05f);Slab(top,L-.12f,R+.12f,BusStops.High,BusStops.High+.09f,back-1.62f,back+.02f,true);Slab(light,L+.3f,R-.3f,BusStops.High-.022f,BusStops.High-.002f,back-.95f,back-.86f,true);
                Slab(panes,L+.09f,(L+R)*.5f-.05f,.18f,BusStops.High-.12f,back-.085f,back-.075f,true);Slab(panes,(L+R)*.5f+.05f,R-.09f,.18f,BusStops.High-.12f,back-.085f,back-.075f,true);Slab(panes,L+.045f,L+.055f,.25f,BusStops.High-.12f,back-1.05f,back-.14f,true);
                Slab(bench,L+.35f,L+.35f+BusStops.Seats*.78f+.05f,BusStops.Bench-.05f,BusStops.Bench,back-.62f,back-.22f,true);foreach(float x in new[]{L+.55f,L+.2f+BusStops.Seats*.78f})Slab(metal_,x-.03f,x+.03f,0,BusStops.Bench-.05f,back-.56f,back-.28f);
                // The map of the lines on the end wall, and the post with the numbers.
                Slab(paper,R-.62f,R-.14f,.95f,1.75f,back-.102f,back-.09f,true);const float px=(float)BusStops.Sign,pz=BusStops.Post;metal_.Rod(new Vector3(-px,0,pz),new Vector3(-px,2.75f,pz),.035f,.035f,10);
                float high=2.62f;for(int i=0;i<s.Lines.Count;i++)
                {
                    var plate=numbers[i]=new MapBuilder();Slab(plate,px-.02f,px+.02f,high-.32f,high,pz-.02f,pz+.62f,true);foreach(int side in new[]{1,-1})Figures7(paper,BusStops.Lines[s.Lines[i]].Number,new Vector3(-px,high-.16f,pz+.32f),new Vector3(0,0,side),.19f,.024f);high-=.36f;
                }
                var list=new List<(MapBuilder B,Material M)>{(metal_,steel),(bench,wood),(top,roof),(panes,pane),(paper,white),(light,lamp)};for(int i=0;i<numbers.Length;i++)list.Add((numbers[i],inks[s.Lines[i]%inks.Length]));
                var item=new GameObject("Bus stop");item.transform.SetParent(root.transform,false);
                item.transform.localPosition=new Vector3((float)s.Kerb.X,(float)s.Ground,(float)s.Kerb.Z);item.transform.localRotation=Quaternion.LookRotation(new Vector3((float)s.In.X,0,(float)s.In.Z));
                foreach(var (b,m) in list){var r=Item("Bus stop part",item.transform,Build(b.ToMesh()),new[]{m});Limit(r,item.transform.localPosition,m==pane?120:260,m==pane||m==lamp?0:70);if(m==pane||m==lamp)r.shadowCastingMode=ShadowCastingMode.Off;}
                if(staged&&swSlice.ElapsedMilliseconds>=12)yield return (si+1f)/BusStops.All.Length;
            }
        }
    }
}
#endif
