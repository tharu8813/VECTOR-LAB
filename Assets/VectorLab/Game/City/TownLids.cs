using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Bonnet and boot of a car of the list, found by the shape itself and cut out of it: a lid behind a saloon, a tailgate with its
    // window, one with a spare wheel that swings aside, or the gate of a bed that folds down. Under them lie an engine and a luggage well.
    public sealed class TownLids
    {
        public enum Tail { Boot, Hatch, Swing, Bed }
        public const int Bonnet=0,Boot=1;
        // Seconds from shut to open.
        public const double Seconds=1.15;
        public sealed class Lid
        {
            public TownCar Skin;
            public SpatialDrivingRoadPreset.SurfaceMesh Back;
            // Way is square to the lid, outwards. Axis runs so that it opens by a positive angle.
            public Vector3 HingeA,HingeB,Latch,Way,Axis;
            public float Furthest;
            // Where somebody stands to work it, seen from the end of the car: aside, and which end.
            public float Aside,End,Ground;
            // In the frame of the car: up to its edges.
            public Vector3 Low,High;
            public Vector3 Turned(Vector3 p,float angle)
            {
                float s=(float)Math.Sin(angle),c=(float)Math.Cos(angle);var v=p-HingeA;return HingeA+v*c+Vector3.Cross(Axis,v)*s+Axis*(Vector3.Dot(Axis,v)*(1-c));
            }
            // How far from the end of the car one has to stand while it is open that far, so that it does not strike a head.
            public float Room(float angle)
            {
                float most=.42f,way=Math.Sign(End);if(Math.Abs(HingeB.x-HingeA.x)<.3f)return most;
                for(int i=2;i<5;i++){var p=Turned(HingeA+(Latch-HingeA)*(i/4f),angle);if(p.y-Ground<1.85f)most=Math.Max(most,(p.z-End)*way+.30f);}return most;
            }
            // The place of whoever works it, x to the right and z ahead.
            public Vector3 Stand(float angle)
            {
                var beside=new Vector3(Aside,Ground,End+Math.Sign(End)*Room(angle));if(Aside==0)return beside;
                // A door that has swung out of the way leaves the middle free.
                float k=Mathf.Clamp01((angle-1.15f)/.45f);return beside+(new Vector3(0,Ground,beside.z)-beside)*(k*k*(3-2*k));
            }
        }
        // What lies under the lids, with its colour; Under tells which.
        public sealed class Fitting{public string Name;public int Under;public Vector3 Colour;public float Metal,Smooth;public SpatialDrivingRoadPreset.SurfaceMesh Shape;}
        public TownCar Shell;
        // Where a bag is put down behind, in the frame of the car.
        public Vector3 Place;
        public readonly Lid[] Lids=new Lid[2];
        public Tail Rear;
        public readonly List<Fitting> Fittings=new List<Fitting>();

        // Finds what lies furthest out along one axis, quickly.
        private sealed class Sight
        {
            private const float Cell=.12f;private readonly Vector3[] v;private readonly List<int> all=new List<int>();private readonly Dictionary<(int,int),List<int>> cells=new Dictionary<(int,int),List<int>>();private readonly int a,b,c;
            public Sight(TownCar car,int a,int b,int c)
            {
                v=car.Vertices;this.a=a;this.b=b;this.c=c;
                foreach(var list in car.Indices)for(int t=0;t<list.Length;t+=3)
                {
                    float a0=9,a1=-9,b0=9,b1=-9;for(int k=0;k<3;k++){var p=v[list[t+k]];a0=Math.Min(a0,p[a]);a1=Math.Max(a1,p[a]);b0=Math.Min(b0,p[b]);b1=Math.Max(b1,p[b]);}
                    int at=all.Count;for(int k=0;k<3;k++)all.Add(list[t+k]);
                    for(int i=(int)Math.Floor(a0/Cell);i<=(int)Math.Floor(a1/Cell);i++)for(int j=(int)Math.Floor(b0/Cell);j<=(int)Math.Floor(b1/Cell);j++){if(!cells.TryGetValue((i,j),out var l))cells.Add((i,j),l=new List<int>());l.Add(at);}
                }
            }
            // The highest (sign 1) or lowest (-1) place there; not a number where there is nothing.
            public float At(float x,float y,int sign)
            {
                float best=float.NaN;if(!cells.TryGetValue(((int)Math.Floor(x/Cell),(int)Math.Floor(y/Cell)),out var l))return best;
                foreach(int t in l)
                {
                    Vector3 p=v[all[t]],q=v[all[t+1]],r=v[all[t+2]];float det=(q[a]-p[a])*(r[b]-p[b])-(r[a]-p[a])*(q[b]-p[b]);if(Math.Abs(det)<1e-10f)continue;
                    float m=((x-p[a])*(r[b]-p[b])-(r[a]-p[a])*(y-p[b]))/det,n=((q[a]-p[a])*(y-p[b])-(x-p[a])*(q[b]-p[b]))/det;if(m<-1e-4f||n<-1e-4f||m+n>1.0001f)continue;
                    float h=p[c]+(q[c]-p[c])*m+(r[c]-p[c])*n;if(float.IsNaN(best)||h*sign>best*sign)best=h;
                }
                return best;
            }
        }
        private Sight above,behind;
        // How far in from the end all belongs to the lid, and the inner face of a door with a wheel on it.
        private float deep=.30f,inner;
        private float High(float x,float z)=>above.At(x,z,1);
        private float Hind(float x,float y)=>behind.At(x,y,-1);

        public static TownLids Of(TownCar body,Vector3 seat,int cylinders=4,bool engineBehind=false)
        {
            var c=new TownLids{above=new Sight(body,0,2,1),behind=new Sight(body,0,1,2)};c.Cut(body,seat,cylinders,engineBehind);c.above=c.behind=null;return c;
        }
        private void Cut(TownCar body,Vector3 seat,int cylinders,bool engineBehind)
        {
            var v=body.Vertices;var glass=body.Indices[(int)TownCar.Look.Glass];float top=0,end=9,nose=-9,half=.5f;foreach(int i in glass)top=Math.Max(top,v[i].y);float low=top*(top<1.1f?.68f:.645f);
            foreach(var list in body.Indices)foreach(int i in list){end=Math.Min(end,v[i].z);nose=Math.Max(nose,v[i].z);if(v[i].y>.3f&&v[i].y<top*.6f)half=Math.Max(half,Math.Abs(v[i].x));}
            // Foot of the windscreen, the pane behind, and the lower edge of the side windows.
            float screen=-9,last=9,belt=9;Vector3 paneTop=new Vector3(0,0,0),paneLow=new Vector3(0,9,0);float paneWide=0;
            for(int t=0;t<glass.Length;t+=3)
            {
                Vector3 p=v[glass[t]],q=v[glass[t+1]],r=v[glass[t+2]],n=Vector3.Cross(q-p,r-p).normalized;if((p.y+q.y+r.y)/3<low)continue;
                foreach(var w in new[]{p,q,r})
                {
                    last=Math.Min(last,w.z);if(n.z>.3f&&w.z>0&&w.y>=low)screen=Math.Max(screen,w.z);if(Math.Abs(n.x)>.6f&&w.y>=low)belt=Math.Min(belt,w.y);
                    if(n.z<-.2f&&Math.Abs(n.x)<.45f&&w.z<-.5f){paneWide=Math.Max(paneWide,Math.Abs(w.x));if(w.y>paneTop.y)paneTop=w;if(w.y<paneLow.y)paneLow=w;}
                }
            }
            if(belt>8)belt=top*.68f;
            Front(screen,nose,half);
            Behind(end,last,top,half,paneTop,paneLow,paneWide);
            Take(body,end);
            var engine=Lids[engineBehind?Boot:Bonnet];var load=Lids[engineBehind?Bonnet:Boot];
            Engine(engine,engineBehind?Boot:Bonnet,cylinders,body.Hubs);
            if(Rear==Tail.Boot||engineBehind)Well(load,engineBehind?Bonnet:Boot);
            else if(Rear!=Tail.Bed)
            {
                // The floor behind the last seats, and its walls up to the windows.
                bool seats=paneTop.y>0&&last-seat.z<-1.42f;Hold(Lids[Boot],seat.z-(seats?1.45f:.55f),belt-.01f);
            }
        }
        private void Front(float screen,float nose,float half)
        {
            float z0=screen+.035f,w=Math.Min(half*.80f,.76f),foot=0,z1=z0+.05f;for(int i=0;i<5;i++){float h=High(w*i*.2f,z0+.03f);if(h>foot)foot=h;}
            // Ahead until the shape falls away to the grille or the lamps.
            var x=new[]{0,w*.35f,w*.7f,w*.93f};var old=new float[x.Length];for(int i=0;i<x.Length;i++)old[i]=High(x[i],z1);
            for(float z=z1+.03f;z<nose;z+=.03f)
            {
                bool on=true;for(int i=0;i<x.Length;i++){float h=High(x[i],z);if(float.IsNaN(h)||h<foot*.70f||old[i]-h>.040f){on=false;break;}old[i]=h;}
                if(!on)break;z1=z;
            }
            float y0=foot-.012f,y1=High(0,z1);
            Lids[Bonnet]=Hang(new Vector3(-w*.85f,y0,z0),new Vector3(w*.85f,y0,z0),new Vector3(0,y1,z1),Vector3.up,(float)Math.Acos(Mathf.Clamp(Vector3.Dot(new Vector3(0,y1-y0,z1-z0).normalized,new Vector3(0,.80f,.60f)),-1,1)),nose);Lids[Bonnet].Low=new Vector3(-w,foot*.5f,z0);Lids[Bonnet].High=new Vector3(w,9,z1);
        }
        // The same for a car to drive, in its own frame; end is where it ends on that side.
        public static Lid Of(CarModel.Hinged h,float end,float ground)
        {
            var l=Hang(h.HingeA,h.HingeB,h.Latch,h.Way,h.Furthest,end);l.Ground=ground;if(Math.Abs(h.HingeB.x-h.HingeA.x)<.3f)Beside(l);return l;
        }
        // Hung at the side: one stands where it does not sweep.
        private static void Beside(Lid l){l.Aside=l.Latch.x+Math.Sign(l.Latch.x-l.HingeA.x)*.37f;}
        private static Lid Hang(Vector3 a,Vector3 b,Vector3 latch,Vector3 way,float furthest,float end)
        {
            var axis=(b-a).normalized;var normal=Vector3.Cross(axis,latch-a).normalized;if(Vector3.Dot(normal,way)<0){axis=axis*-1;normal=normal*-1;}
            return new Lid{HingeA=a,HingeB=b,Latch=latch,Way=normal,Axis=axis,Furthest=furthest,End=end};
        }
        private void Behind(float end,float last,float top,float half,Vector3 paneTop,Vector3 paneLow,float paneWide)
        {
            bool pane=paneTop.y>0;float edge=High(0,end+.07f);if(float.IsNaN(edge))edge=0;
            float bed=9;for(float z=end+.35f;z<last-.25f;z+=.05f){float h=High(0,z);if(!float.IsNaN(h))bed=Math.Min(bed,h);}
            for(float z=end+.02f;z<end+.16f;z+=.02f){float h=High(0,z);if(h>edge)edge=h;}
            Rear=pane&&paneTop.z-end<.8f||High(0,end+.16f)>top*.85f?Tail.Hatch:bed<edge-.3f?Tail.Bed:Tail.Boot;
            if(Rear==Tail.Bed)
            {
                float w=Math.Min(half*.80f,.76f),z0=end+.02f;while(z0<end+.5f&&!(High(0,z0)>edge-.08f))z0+=.01f;while(z0<end+.6f&&!(High(0,z0)<edge-.25f))z0+=.01f;
                float y=bed+.012f,z=Hind(0,y+.05f);Lids[Boot]=Hang(new Vector3(-w*.9f,y,z+.015f),new Vector3(w*.9f,y,z+.015f),new Vector3(0,edge,z+.02f),Vector3.back,1.52f,end);Place=new Vector3(-.15f,bed+.01f,z0+.45f);
                Lids[Boot].Low=new Vector3(-w,y,-9);Lids[Boot].High=new Vector3(w,9,z0);return;
            }
            if(Rear==Tail.Boot)
            {
                float w=Math.Min(half*.79f,.74f),z0=(pane?paneLow.z:last-.28f)-.045f,deck=High(0,z0-.05f),sill=Sill(end,Mathf.Clamp(deck*.60f,.46f,.62f));
                Lids[Boot]=Hang(new Vector3(-w*.85f,High(0,z0-.01f)-.008f,z0),new Vector3(w*.85f,High(0,z0-.01f)-.008f,z0),new Vector3(0,sill+.03f,Hind(0,sill+.03f)),Vector3.up,1.18f,end);
                Lids[Boot].Low=new Vector3(-w,sill,-9);Lids[Boot].High=new Vector3(w,9,z0);return;
            }
            {
                float w=Mathf.Clamp(paneWide+.03f,half*.76f,half*.92f),y=pane?paneTop.y+.012f:top-.02f,z0=pane?paneTop.z+.02f:Hind(0,y)+.05f;
                // A spare wheel outside: such a door is hung at the side.
                float beside=Hind(half*.75f,.95f),middle=Hind(0,.95f);bool spare=middle<beside-.18f;float sill=spare?.54f:Sill(end,Mathf.Clamp(top*.34f,.48f,.60f));
                if(spare)
                {
                    Rear=Tail.Swing;float z=beside;deep=beside-end+.14f;inner=pane?paneLow.y-.02f:.95f;Lids[Boot]=Hang(new Vector3(w-.01f,.62f,z),new Vector3(w-.01f,1.30f,z),new Vector3(-w+.03f,1.0f,z),Vector3.back,1.75f,end);Beside(Lids[Boot]);
                }
                else
                {
                    var hinge=new Vector3(0,y,z0-.01f);var latch=new Vector3(0,sill+.02f,Hind(0,sill+.03f));var from=(latch-hinge).normalized;var to=new Vector3(0,.42f,-1).normalized;
                    Lids[Boot]=Hang(hinge+Vector3.left*(w*.8f),hinge+Vector3.right*(w*.8f),latch,new Vector3(0,.3f,-1),(float)Math.Acos(Mathf.Clamp(Vector3.Dot(from,to),-1,1)),end);
                }
                Lids[Boot].Low=new Vector3(-w,sill,-9);Lids[Boot].High=new Vector3(w,9,z0);
            }
        }
        // Above the bumper.
        private float Sill(float end,float from){while(from<.74f&&!(Hind(0,from+.01f)>end+.05f))from+=.01f;return from;}

        // Parts the body into what stays and what hangs on the hinges.
        private void Take(TownCar body,float end)
        {
            var shell=new TownCabin.Piece();var skins=new[]{new TownCabin.Piece(),new TownCabin.Piece()};var poly=new List<TownCabin.Corner>();var cuts=new List<List<TownCabin.Corner>>();
            for(int k=0;k<TownCar.Looks;k++)
            {
                var list=body.Indices[k];
                for(int t=0;t<list.Length;t+=3)
                {
                    poly.Clear();float z0=9,z1=-9,y1=-9;for(int q=0;q<3;q++){int i=list[t+q];var p=body.Vertices[i];z0=Math.Min(z0,p.z);z1=Math.Max(z1,p.z);y1=Math.Max(y1,p.y);poly.Add(new TownCabin.Corner{P=p,N=body.Normals[i],U=body.U==null?0:body.U[i],V=body.V==null?0:body.V[i]});}
                    int which=z1>Lids[Bonnet].Low.z?Bonnet:z0<Lids[Boot].High.z?Boot:-1;var lid=which<0?null:Lids[which];
                    if(lid==null||y1<lid.Low.y){shell.Add(k,poly);continue;}
                    if(k==(int)TownCar.Look.Glass)
                    {
                        // A pane is never cut: the one in a tailgate goes with it, and what covers a lamp stays.
                        Vector3 mid=(poly[0].P+poly[1].P+poly[2].P)*(1/3f),n=Vector3.Cross(poly[1].P-poly[0].P,poly[2].P-poly[0].P).normalized;bool with=which==Boot&&Rear!=Tail.Boot&&Rear!=Tail.Bed&&n.z<-.15f&&Math.Abs(mid.x)<lid.High.x&&mid.z<lid.High.z+.03f;
                        (with?skins[Boot]:shell).Add(k,poly);continue;
                    }
                    if(which==Bonnet&&k==(int)TownCar.Look.Head){shell.Add(k,poly);continue;}
                    var uncut=new List<TownCabin.Corner>(poly);cuts.Clear();
                    foreach(var (way,at) in new[]{(Vector3.right,lid.Low.x),(Vector3.left,-lid.High.x),(Vector3.up,lid.Low.y),(Vector3.forward,lid.Low.z),(Vector3.back,-lid.High.z)})
                    {if(poly.Count<3)break;var rest=TownCabin.Split(poly,way,at);if(rest.Count>2)cuts.Add(rest);}
                    if(poly.Count<3||!Belongs(poly,which,k,end)){shell.Add(k,uncut);continue;}
                    foreach(var rest in cuts)shell.Add(k,rest);skins[which].Add(k,poly);
                }
            }
            Shell=shell.Make(body);
            for(int i=0;i<2;i++)
            {
                Lids[i].Skin=skins[i].Make(body);if(i!=Boot||Rear!=Tail.Bed&&Rear!=Tail.Swing){Lids[i].Back=TownCabin.Behind(Lids[i].Skin,9,-9,0);continue;}
                // One panel covers the hollow of the spare wheel; the gate of a bed has two sides already.
                var b=new MapBuilder();if(Rear==Tail.Swing){var l=Lids[i];float x=l.High.x-.03f,z=end+deep-.05f;b.Quad(new Vector3(-x,l.Low.y+.02f,z),new Vector3(-x,inner,z),new Vector3(x,inner,z),new Vector3(x,l.Low.y+.02f,z),Vector3.forward);}
                Lids[i].Back=b.ToMesh();
            }
        }
        // Only the outer skin: wheel housings and whatever else lies below stay in the car.
        private bool Belongs(List<TownCabin.Corner> poly,int which,int look,float end)
        {
            var mid=Vector3.zero;foreach(var c in poly)mid+=c.P*(1f/poly.Count);float high=High(mid.x,mid.z);if(!(mid.y<high-.045f))return true;if(which==Bonnet)return false;
            float hind=Hind(mid.x,mid.y);return !(mid.z>hind+.06f)||look==(int)TownCar.Look.Paint||mid.z<end+deep;
        }
        // Whether something small sits on a lid.
        public int On(Vector3 p){for(int i=0;i<2;i++){var l=Lids[i];if(p.x>l.Low.x&&p.x<l.High.x&&p.y>l.Low.y&&p.z>l.Low.z&&p.z<l.High.z)return i;}return -1;}

        // ---- What is under them ----

        private void Add(string name,int under,Vector3 colour,float metal,float smooth,Action<MapBuilder> make){var b=new MapBuilder();make(b);if(b.Triangles>0)Fittings.Add(new Fitting{Name=name,Under=under,Colour=colour,Metal=metal,Smooth=smooth,Shape=b.ToMesh()});}
        // A tub whose walls reach up to the edges of the opening.
        private void Tub(MapBuilder b,Lid lid,float floor,float z0,float z1,bool open)
        {
            float w=lid.High.x-.004f;const int n=9;float Edge(float x,float z,float or){float h=Math.Min(High(x,z),High(x*.96f,z));return float.IsNaN(h)||h<floor?or:h-.012f;}
            for(int s=-1;s<=1;s+=2)
            {
                float before=0,z=0;for(int i=0;i<=n;i++){float at=z0+(z1-z0)*i/n,h=Edge(s*(w+.008f),at,i==0?floor+.1f:before);if(i>0)b.Quad(new Vector3(s*w,floor,z),new Vector3(s*w,before,z),new Vector3(s*w,h,at),new Vector3(s*w,floor,at),Vector3.right*-s);before=h;z=at;}
            }
            foreach(bool first in new[]{true,false})
            {
                float z=first?z0:z1,before=0,x=0,down=first?.03f:0;for(int i=0;i<=n;i++)
                {
                    float at=-w+2*w*i/n,h=open&&first?lid.Low.y:Edge(at,z,i==0?floor+.1f:before)-down;if(i>0)b.Quad(new Vector3(x,floor,z),new Vector3(x,before,z),new Vector3(at,h,z),new Vector3(at,floor,z),first?Vector3.forward:Vector3.back);before=h;x=at;
                }
            }
            b.Quad(new Vector3(-w,floor,z0),new Vector3(w,floor,z0),new Vector3(w,floor,z1),new Vector3(-w,floor,z1),Vector3.up);
        }
        private float Lowest(float x0,float x1,float z0,float z1){float low=9;for(int i=0;i<=4;i++)for(int k=0;k<=4;k++){float h=High(x0+(x1-x0)*i/4,z0+(z1-z0)*k/4);if(!float.IsNaN(h)&&h>.3f)low=Math.Min(low,h);}return low;}
        // Where the well under a lid begins and ends.
        private void Bounds(Lid lid,int which,out float z0,out float z1)
        {if(which==Bonnet){z0=lid.Low.z;z1=lid.High.z;}else{z0=Hind(0,lid.Low.y+.02f)+.05f;float side=Hind(lid.High.x-.02f,lid.Low.y+.05f);if(side>z0)z0=Math.Min(side+.02f,z0+.16f);z1=lid.High.z;}}
        private static readonly Vector3 Black=new Vector3(.018f,.018f,.020f),Grey=new Vector3(.055f,.055f,.058f),Metal=new Vector3(.36f,.37f,.38f);
        private void Engine(Lid lid,int which,int cylinders,Vector3[] hubs)
        {
            Bounds(lid,which,out float z0,out float z1);float w=lid.High.x,mid=(z0+z1)*.5f,deep=z1-z0,floor=.36f;
            Add("Bay",which,new Vector3(.030f,.031f,.034f),.1f,.35f,b=>Tub(b,lid,floor,z0,z1,which==Boot));
            // The block lies along the car with six or more, across it with less.
            bool along=cylinders>5;float wide=Math.Min(w*.92f,along?.60f:.66f)*.5f,length=Math.Min(deep-Math.Min(.20f,deep*.5f),along?.68f:.44f)*.5f;if(length<.06f)return;
            float at=mid-(which==Bonnet?.02f:0),y=Math.Min(Lowest(-wide,wide,at-length,at+length)-.075f,.96f);float block=y-.055f;
            Add("Engine",which,Metal,.75f,.45f,b=>{b.Box(-wide,wide,floor,block,at-length,at+length);for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++){float z=at+(i-1.5f)*length*.5f;b.Rod(new Vector3(s*wide,block-.06f,z),new Vector3(s*(wide+.06f),block-.16f,z),.022f,.022f,10);}});
            Add("Engine cover",which,Black,0,.55f,b=>
            {
                b.Box(-wide*.90f,wide*.90f,block,y,at-length*.88f,at+length*.88f);
                // Air: a box beside the engine and the pipe that leads there.
                float x=-w+.17f,z=z1-.17f,h=Math.Min(Lowest(x-.10f,x+.12f,z-.13f,z+.10f)-.06f,.92f);if(deep>.5f&&-wide-x>.08f){b.Box(x-.10f,Math.Min(x+.11f,-wide-.03f),floor,h,z-.13f,z+.10f);b.Rod(new Vector3(x,h-.05f,z-.13f),new Vector3(-wide*.6f,block+.01f,at),.035f,.035f,14);}
                // Radiator with its hose.
                float r=Lowest(-w*.8f,w*.8f,z1-.06f,z1-.03f)-.03f;if(which==Bonnet&&deep>.4f){b.Box(-w*.86f,w*.86f,floor,r,z1-.065f,z1-.025f);b.Rod(new Vector3(wide*.5f,r-.06f,z1-.05f),new Vector3(wide*.4f,block-.04f,at+length*.9f),.022f,.022f,12);}
            });
            Add("Engine marks",which,new Vector3(.20f,.21f,.22f),.6f,.6f,b=>
            {
                // One rib for each cylinder.
                int rows=along?2:1,n=cylinders/rows;for(int r=0;r<rows;r++)for(int i=0;i<n;i++){float s=n<2?0:(i/(n-1f)-.5f)*1.36f;if(along){float x=(r*2-1)*wide*.45f,z=at+s*length;b.Box(x-wide*.30f,x+wide*.30f,y,y+.010f,z-.022f,z+.022f);}else{float x=s*wide;b.Box(x-.024f,x+.024f,y,y+.010f,at-length*.55f,at+length*.55f);}}
            });
            Add("Battery",which,Grey,0,.4f,b=>{float x=w-.15f,z=z0+.17f,h=Math.Min(Lowest(x-.12f,x+.11f,z-.09f,z+.09f)-.07f,.88f);if(deep>.45f&&x-.12f>wide){b.Box(x-.11f,x+.11f,floor,h,z-.085f,z+.085f);b.Rod(new Vector3(x-.07f,h,z),new Vector3(x-.07f,h+.018f,z),.012f,.011f,10);}});
            Add("Battery red",which,new Vector3(.45f,.02f,.015f),0,.5f,b=>{float x=w-.15f,z=z0+.17f,h=Math.Min(Lowest(x-.12f,x+.11f,z-.09f,z+.09f)-.07f,.88f);if(deep>.45f&&x-.12f>wide)b.Rod(new Vector3(x+.07f,h,z),new Vector3(x+.07f,h+.024f,z),.018f,.016f,10);});
            Add("Oil cap",which,new Vector3(.75f,.42f,.02f),0,.55f,b=>{b.Rod(new Vector3(wide*.5f,y,at+length*.62f),new Vector3(wide*.5f,y+.022f,at+length*.62f),.030f,.027f,16);b.Rod(new Vector3(-wide*.99f,block,at-length*.5f),new Vector3(-wide*1.02f,block+.05f,at-length*.5f),.008f,.012f,8);});
            Add("Coolant",which,new Vector3(.62f,.66f,.62f),0,.7f,b=>{float x=w-.13f,z=z1-.21f,h=Math.Min(Lowest(x-.09f,x+.08f,z-.09f,z+.09f)-.08f,.86f);if(deep>.62f&&x-.09f>wide)b.Box(x-.08f,x+.08f,h-.17f,h,z-.08f,z+.08f);});
            Add("Water cap",which,new Vector3(.02f,.12f,.42f),0,.55f,b=>{float x=w-.13f,z=z1-.21f,h=Math.Min(Lowest(x-.09f,x+.08f,z-.09f,z+.09f)-.08f,.86f);if(deep>.62f&&x-.09f>wide)b.Rod(new Vector3(x,h,z),new Vector3(x,h+.022f,z),.030f,.027f,14);});
            // Heads of the front struts.
            if(hubs!=null&&which==Bonnet&&hubs[0].z-.12f>z0+.30f&&hubs[0].z+.12f<z1-.25f)Add("Struts",which,Metal*.5f,.6f,.4f,b=>{for(int s=-1;s<=1;s+=2){float x=s*(w-.10f),h=Math.Min(Lowest(x-.07f,x+.07f,hubs[0].z-.07f,hubs[0].z+.07f)-.07f,.90f);b.Rod(new Vector3(x,floor,hubs[0].z),new Vector3(x,h,hubs[0].z),.088f,.078f,18);b.Rod(new Vector3(x,h,hubs[0].z),new Vector3(x,h+.018f,hubs[0].z),.028f,.024f,12);}});
        }
        private static readonly Vector3 Carpet=new Vector3(.050f,.050f,.054f);
        private void Well(Lid lid,int which)
        {
            Bounds(lid,which,out float z0,out float z1);float floor=which==Bonnet?.34f:.42f;Add("Boot carpet",which,Carpet,0,.12f,b=>Tub(b,lid,floor,z0,z1,which==Boot));Goods(lid,which,floor,z0,z1);
        }
        private void Hold(Lid lid,float front,float belt)
        {
            float floor=lid.Low.y-.012f,z0=Hind(0,lid.Low.y+.02f)+.05f,z1=Math.Max(front,z0+.3f),w=lid.High.x-.01f;float tail=Hind(w-.02f,lid.Low.y+.03f)+.05f;if(tail>z0)z0=Math.Min(tail,z0+.45f);
            Add("Boot carpet",Boot,Carpet,0,.12f,b=>
            {
                b.Quad(new Vector3(-w,floor,z0),new Vector3(w,floor,z0),new Vector3(w,floor,z1),new Vector3(-w,floor,z1),Vector3.up);for(int s=-1;s<=1;s+=2)for(int i=0;i<8;i++){float a=z0+(z1-z0)*i/8,c=z0+(z1-z0)*(i+1)/8,ha=Up(a),hc=Up(c);b.Quad(new Vector3(s*w,floor,a),new Vector3(s*w,ha,a),new Vector3(s*w,hc,c),new Vector3(s*w,floor,c),Vector3.right*-s);}float Up(float z){float h=Math.Min(High(w-.02f,z),High(w,z))-.03f;return h>floor?Math.Min(belt,h):float.IsNaN(h)?floor+.02f:floor;}
                // The threshold follows the curve of the bumper.
                const int n=10;for(int i=0;i<n;i++)
                {
                    float x0=-w+2*w*i/n,x1=-w+2*w*(i+1)/n,a=Out(x0),c=Out(x1);b.Quad(new Vector3(x0,floor,a),new Vector3(x1,floor,c),new Vector3(x1,floor,z0),new Vector3(x0,floor,z0),Vector3.up);
                }
                float Out(float x){float h=Hind(x*.98f,lid.Low.y+.02f)+.03f;return float.IsNaN(h)||h>z0?z0:h;}
            });
            Goods(lid,Boot,floor,z0,Math.Min(z1,z0+1.1f));
        }
        // Tools and a warning triangle, as they lie in every boot.
        private void Goods(Lid lid,int which,float floor,float z0,float z1)
        {
            if(which==Boot)Place=new Vector3(0,floor+.004f,z0+.28f);float w=lid.High.x;if(z1-z0<.30f)return;float z=which==Boot?Math.Min(z1-.10f,z0+.75f):z0+.12f;
            Add("Tool bag",which,Black,0,.25f,b=>{b.Box(-w+.05f,-w+.37f,floor,floor+.13f,z-.16f,z);b.Box(-w+.17f,-w+.25f,floor+.13f,floor+.155f,z-.09f,z-.07f);});
            Add("Warning case",which,new Vector3(.52f,.03f,.02f),0,.45f,b=>b.Box(w-.50f,w-.06f,floor,floor+.055f,z-.09f,z-.01f));
        }
    }
}
