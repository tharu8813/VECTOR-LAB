using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The inside of a car of the traffic: its driver's door cut out of the body, a lining behind the sheet metal, seats and a wheel.
    public sealed class TownCabin
    {
        // The body without the driver's door, and the door by itself in the frame of the car.
        public TownCar Shell,Door;
        // Where the door hangs; it swings about the upright line through here.
        public Vector3 Hinge;
        public SpatialDrivingRoadPreset.SurfaceMesh Lining,DoorLining,Seats,Wheel;
        // From the driver of the player's car to this one.
        public Vector3 Shift;
        // Edges of that door, the lower and upper edge of its window, the foot of the windscreen, the last pane, and half the width at the windows.
        public float Front,Upper,Rear,Belt,Top,Screen,Back,Half;
        public bool HasRear;
        public const float Sill=.30f;

        internal struct Corner{public Vector3 P,N;public float U,V;public static Corner Mix(in Corner a,in Corner b,float t)=>new Corner{P=a.P+(b.P-a.P)*t,N=(a.N+(b.N-a.N)*t).normalized,U=a.U+(b.U-a.U)*t,V=a.V+(b.V-a.V)*t};}
        internal sealed class Piece
        {
            public readonly List<Corner> C=new List<Corner>();public readonly List<int>[] I=new List<int>[TownCar.Looks];
            public Piece(){for(int i=0;i<I.Length;i++)I[i]=new List<int>();}
            public void Add(int look,List<Corner> poly){int first=C.Count;C.AddRange(poly);for(int i=2;i<poly.Count;i++){I[look].Add(first);I[look].Add(first+i-1);I[look].Add(first+i);}}
            public TownCar Make(TownCar like)
            {
                int n=C.Count;var car=new TownCar{Vertices=new Vector3[n],Normals=new Vector3[n],Hubs=like.Hubs,Radius=like.Radius};bool pictured=like.U!=null;if(pictured){car.U=new float[n];car.V=new float[n];}
                for(int i=0;i<n;i++){car.Vertices[i]=C[i].P;car.Normals[i]=C[i].N;if(pictured){car.U[i]=C[i].U;car.V[i]=C[i].V;}}
                for(int k=0;k<I.Length;k++)car.Indices[k]=I[k].ToArray();return car;
            }
        }
        // Splits along a plane: what lies on its positive side stays in poly, the rest is given back.
        internal static List<Corner> Split(List<Corner> poly,Vector3 way,float at)
        {
            var on=new List<Corner>();var off=new List<Corner>();
            for(int i=0;i<poly.Count;i++)
            {
                var a=poly[i];var b=poly[(i+1)%poly.Count];float da=Vector3.Dot(way,a.P)-at,db=Vector3.Dot(way,b.P)-at;
                (da>=0?on:off).Add(a);if(da>=0!=db>=0){var m=Corner.Mix(a,b,da/(da-db));on.Add(m);off.Add(m);}
            }
            poly.Clear();if(on.Count>2)poly.AddRange(on);return off;
        }
        // The models come with a dark block behind the windows, which stood for the inside when nobody sat there. It would cut through
        // whoever does, so the dark faces that nobody sees from outside but through a window are left out.
        public static TownCar Hollow(TownCar body)
        {
            var dark=body.Indices[(int)TownCar.Look.Dark];var v=body.Vertices;float top=0;foreach(int i in body.Indices[(int)TownCar.Look.Glass])top=Math.Max(top,v[i].y);if(top<=0)return body;
            var a=new List<Vector3>();var e=new List<Vector3>();var f=new List<Vector3>();foreach(var list in body.Indices)for(int t=0;t<list.Length;t+=3){a.Add(v[list[t]]);e.Add(v[list[t+1]]-v[list[t]]);f.Add(v[list[t+2]]-v[list[t]]);}
            bool Free(Vector3 from,Vector3 way)
            {
                for(int i=0;i<a.Count;i++)
                {
                    var p=Vector3.Cross(way,f[i]);float d=Vector3.Dot(e[i],p);if(d<1e-9f&&d>-1e-9f)continue;var o=from-a[i];float u=Vector3.Dot(o,p)/d;if(u<0||u>1)continue;
                    var q=Vector3.Cross(o,e[i]);float w=Vector3.Dot(way,q)/d;if(w>=0&&u+w<=1&&Vector3.Dot(f[i],q)/d>1e-4f)return false;
                }
                return true;
            }
            var stays=new bool[dark.Length/3];
            System.Threading.Tasks.Parallel.For(0,stays.Length,n=>
            {
                int t=n*3;Vector3 p=v[dark[t]],q=v[dark[t+1]],r=v[dark[t+2]],mid=(p+q+r)*(1/3f),way=Vector3.Cross(q-p,r-p).normalized;bool seen=mid.y<top*.4f;
                for(int k=0;k<Ways.Length&&!seen;k++)if(Vector3.Dot(Ways[k],way)>.12f)seen=Free(mid+way*.004f,Ways[k]);
                stays[n]=seen;
            });
            var kept=new List<int>();for(int i=0;i<dark.Length;i++)if(stays[i/3])kept.Add(dark[i]);
            var hollow=new TownCar{Vertices=v,Normals=body.Normals,U=body.U,V=body.V,Hubs=body.Hubs,Radius=body.Radius};for(int k=0;k<TownCar.Looks;k++)hollow.Indices[k]=k==(int)TownCar.Look.Dark?kept.ToArray():body.Indices[k];return hollow;
        }
        private static readonly Vector3[] Ways=AllWays();
        private static Vector3[] AllWays(){var list=new List<Vector3>();for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(x!=0||y!=0||z!=0)list.Add(new Vector3(x,y*.8f+.03f,z*.97f+.02f).normalized);return list.ToArray();}
        // The body without wheels. Shift says where its driver sits. Whole is the same car before other parts were cut out of it.
        public static TownCabin Of(TownCar body,Vector3 shift,TownCabin like=null,TownCar whole=null)
        {
            whole??=body;
            var c=new TownCabin{Shift=shift};
            // The side windows show where the door is.
            float front=-9,belt=9,top=0,screen=-9,back=9;var glass=whole.Indices[(int)TownCar.Look.Glass];
            // Some have lamps behind glass low down; those are no windows.
            foreach(int i in glass)top=Math.Max(top,whole.Vertices[i].y);float glassLow=top*(top<1.1f?.68f:.645f);
            for(int t=0;t<glass.Length;t++)
            {
                // The way the whole triangle looks: rounded corners of the windscreen look aside.
                int f=t-t%3;var v=whole.Vertices[glass[t]];var n=Vector3.Cross(whole.Vertices[glass[f+1]]-whole.Vertices[glass[f]],whole.Vertices[glass[f+2]]-whole.Vertices[glass[f]]).normalized;if(v.y<glassLow)continue;back=Math.Min(back,v.z);
                if(n.x<-.6f&&n.z<.25f){front=Math.Max(front,v.z);belt=Math.Min(belt,v.y);}else if(n.z>.3f&&v.z>0)screen=Math.Max(screen,v.z);
            }
            if(front<-8||top<.8f){front=.6f;belt=.92f;top=1.3f;}if(screen<-8)screen=front+.45f;
            float upper=-9;foreach(int i in glass){var v=whole.Vertices[i];if(whole.Normals[i].x<-.6f&&v.y>top-.14f)upper=Math.Max(upper,v.z);}if(upper<-8||upper>front)upper=front-.45f;
            // The other side of a car whose first door is known.
            if(like!=null){front=like.Front-.03f;belt=like.Belt;upper=like.Upper-.05f;}
            front+=.03f;upper+=.05f;float rear=front-1.12f;
            c.Hinge=new Vector3(-9,0,front);
            var shell=new Piece();var door=new Piece();var poly=new List<Corner>();var cuts=new List<List<Corner>>();float slope=(front-upper)/Math.Max(.1f,top-belt);
            var planes=new (Vector3 Way,float At)[]{(Vector3.left,.46f),(Vector3.up,Sill),(Vector3.down,-top-.03f),(Vector3.back,-front),(Vector3.forward,rear),(new Vector3(0,-slope,-1),-front-belt*slope)};
            var panes=Panes(body,planes,rear);
            for(int k=0;k<TownCar.Looks;k++)
            {
                var list=body.Indices[k];
                for(int t=0;t<list.Length;t+=3)
                {
                    int one=k==(int)TownCar.Look.Glass?panes[t/3]:0;
                    poly.Clear();for(int q=0;q<3;q++){int i=list[t+q];poly.Add(new Corner{P=body.Vertices[i],N=body.Normals[i],U=body.U==null?0:body.U[i],V=body.V==null?0:body.V[i]});}
                    if(one==1){shell.Add(k,poly);continue;}if(one==2){door.Add(k,poly);continue;}
                    // What no part of the door is stays in one piece, so that no edge gets a point its neighbour lacks.
                    var uncut=new List<Corner>(poly);cuts.Clear();
                    for(int p=0;p<planes.Length;p++){if(one==3&&p!=4)continue;if(poly.Count<3)break;var rest=Split(poly,planes[p].Way,planes[p].At);if(rest.Count>2)cuts.Add(rest);}
                    if(poly.Count<3){shell.Add(k,uncut);continue;}
                    foreach(var rest in cuts)shell.Add(k,rest);door.Add(k,poly);
                }
            }
            c.Shell=shell.Make(body);c.Door=door.Make(body);float outer=0;foreach(var v in c.Door.Vertices)if(v.y<belt-.16f)outer=Math.Min(outer,Math.Max(v.x,-1));c.Hinge=new Vector3(outer+.03f,0,front);
            c.Front=front;c.Upper=upper;c.Rear=rear;c.Belt=belt;c.Top=top;c.Screen=screen;c.Back=back;foreach(int i in glass){var v=whole.Vertices[i];var n=whole.Normals[i];if(v.y<glassLow)continue;if(Math.Abs(n.x)>.6f)c.Half=Math.Max(c.Half,Math.Abs(v.x));if(n.z<-.2f&&Math.Abs(n.x)<.3f)c.HasRear=true;}if(c.Half<.4f)c.Half=.7f;
            // The player's kind of car has its own.
            bool bare=body.U!=null;c.Lining=Behind(c.Shell,bare?screen+.12f:-9,back-.12f,.36f);c.DoorLining=Behind(c.Door,bare?9:-9,-9,0);
            c.Seats=Furnish(shift,front,screen,back,belt,-outer);c.Wheel=Ring();return c;
        }
        // The door of the rear seat at the kerb: the shell of the first cut without it, the door by itself, and where it hangs. Its lower
        // corner at the back goes round the arch of the wheel, and it takes the whole of its window along.
        public TownCar RearShell,RearDoor;
        public Vector3 RearHinge;
        public SpatialDrivingRoadPreset.SurfaceMesh RearLining,RearDoorLining;
        public void CutRear(TownCar hollow)
        {
            float front=Rear,wheel=9,hub=.33f,round=Shell.Radius;if(Shell.Hubs!=null)foreach(var h in Shell.Hubs)if(h.z<wheel){wheel=h.z;hub=h.y;}if(wheel>8)wheel=front-1.0f;
            // How far back the glass of that side reaches: the pane of the door ends before the last pillar.
            float rear=Math.Max(Math.Max(front-1.12f,wheel-.12f),Back+.32f),arch=wheel+round*1.22f,high=hub+round*1.25f,run=Math.Max(.05f,arch-rear),rise=Math.Max(.1f,high-Sill);
            // Straight from the sill before the wheel up to the rear edge above it.
            var over=new Vector3(0,run,rise);float at=Vector3.Dot(over,new Vector3(0,Sill,arch));
            var planes=new (Vector3 Way,float At)[]{(Vector3.right,.46f),(Vector3.up,Sill),(Vector3.down,-Top-.03f),(Vector3.back,-front),(Vector3.forward,rear),(over,at)};
            var body=Shell;var shell=new Piece();var door=new Piece();var poly=new List<Corner>();var cuts=new List<List<Corner>>();var panes=Panes(body,planes,rear);
            for(int k=0;k<TownCar.Looks;k++)
            {
                var list=body.Indices[k];
                for(int t=0;t<list.Length;t+=3)
                {
                    int one=k==(int)TownCar.Look.Glass?panes[t/3]:0;poly.Clear();for(int q=0;q<3;q++){int i=list[t+q];poly.Add(new Corner{P=body.Vertices[i],N=body.Normals[i],U=body.U==null?0:body.U[i],V=body.V==null?0:body.V[i]});}
                    if(one==1){shell.Add(k,poly);continue;}if(one==2){door.Add(k,poly);continue;}
                    var uncut=new List<Corner>(poly);cuts.Clear();for(int p=0;p<planes.Length;p++){if(one==3&&p!=4)continue;if(poly.Count<3)break;var rest=Split(poly,planes[p].Way,planes[p].At);if(rest.Count>2)cuts.Add(rest);}
                    if(poly.Count<3){shell.Add(k,uncut);continue;}foreach(var rest in cuts)shell.Add(k,rest);door.Add(k,poly);
                }
            }
            RearShell=shell.Make(body);RearDoor=door.Make(body);float outer=0;foreach(var v in RearDoor.Vertices)if(v.y<Belt-.16f)outer=Math.Max(outer,Math.Min(v.x,1));RearHinge=new Vector3(outer-.03f,0,front);
            bool bare=body.U!=null;RearLining=Behind(RearShell,bare?Screen+.12f:-9,Back-.12f,.36f);RearDoorLining=Behind(RearDoor,bare?9:-9,-9,0);
        }
        // A window belongs to the door or to the body as a whole; only one much longer than the door is cut, at its rear edge.
        // For every triangle of glass: 1 the body, 2 the door, 3 to be cut there.
        private static int[] Panes(TownCar body,(Vector3 Way,float At)[] planes,float rear)
        {
            var list=body.Indices[(int)TownCar.Look.Glass];var v=body.Vertices;var id=new Dictionary<(int,int,int),int>();var up=new List<int>();
            int Id(int i){var p=v[i];var key=((int)Math.Round(p.x*2000),(int)Math.Round(p.y*2000),(int)Math.Round(p.z*2000));if(!id.TryGetValue(key,out int k)){k=up.Count;up.Add(k);id.Add(key,k);}return k;}
            int Root(int i){while(up[i]!=i)i=up[i]=up[up[i]];return i;}
            for(int t=0;t<list.Length;t+=3){int a=Root(Id(list[t]));up[Root(Id(list[t+1]))]=a;a=Root(a);up[Root(Id(list[t+2]))]=a;}
            var all=new Dictionary<int,(float Area,float In,float Back)>();var poly=new List<Corner>();
            float Area(){float s=0;for(int i=1;i+1<poly.Count;i++)s+=Vector3.Cross(poly[i].P-poly[0].P,poly[i+1].P-poly[0].P).magnitude;return s;}
            for(int t=0;t<list.Length;t+=3)
            {
                poly.Clear();float back=9;for(int q=0;q<3;q++){poly.Add(new Corner{P=v[list[t+q]],N=body.Normals[list[t+q]]});back=Math.Min(back,v[list[t+q]].z);}
                float full=Area();foreach(var plane in planes){if(poly.Count<3)break;Split(poly,plane.Way,plane.At);}float part=poly.Count<3?0:Area();int r=Root(Id(list[t]));all.TryGetValue(r,out var old);all[r]=(old.Area+full,old.In+part,Math.Min(old.Back,back));
            }
            var kind=new int[list.Length/3];for(int t=0;t<kind.Length;t++){var a=all[Root(Id(list[t*3]))];float share=a.In/Math.Max(1e-9f,a.Area);kind[t]=share<.3f?1:a.Back<rear-.22f?3:share>.5f?2:1;}return kind;
        }
        // The other side of the sheet metal, a little further in.
        internal static SpatialDrivingRoadPreset.SurfaceMesh Behind(TownCar car,float front,float back,float low)
        {
            var b=new MapBuilder();
            foreach(int k in new[]{(int)TownCar.Look.Paint,(int)TownCar.Look.Dark})
            {
                var list=car.Indices[k];for(int t=0;t<list.Length;t+=3)
                {
                    Vector3 p=car.Vertices[list[t]],q=car.Vertices[list[t+1]],r=car.Vertices[list[t+2]],mid=(p+q+r)*(1/3f);if(mid.z>front||mid.z<back||mid.y<low)continue;
                    Vector3 In(int i)=>car.Vertices[i]-car.Normals[i]*.022f;p=In(list[t]);q=In(list[t+1]);r=In(list[t+2]);var way=Vector3.Cross(q-p,r-p);if(way.sqrMagnitude<1e-10f)continue;
                    b.Quad(p,q,r,r,car.Normals[list[t]]*-1);
                }
            }
            return b.ToMesh();
        }
        private static SpatialDrivingRoadPreset.SurfaceMesh Furnish(Vector3 shift,float front,float screen,float back,float belt,float half)
        {
            var b=new MapBuilder();float w=half-.10f,y=shift.y;
            // Floor, the wall to the engine, and the shelf behind the last seats.
            b.Box(-w,w,.20f,.24f,back+.1f,front+.45f);b.Box(-w,w,.24f,Math.Min(belt-.04f,.93f+y),front+.42f,front+.47f);
            // Dashboard with a hood over the clocks, and the console between the seats.
            float z=CarModel.SteeringMiddle.z+shift.z+.10f;b.Box(-w,w,.62f+y*.8f,.86f+y,z,Math.Max(z+.2f,screen-.06f));b.Box(-.37f+shift.x-.2f,-.37f+shift.x+.2f,.86f+y,.92f+y,z+.02f,z+.2f);b.Box(-.10f,.10f,.24f,.50f+y,shift.z-.25f,z);
            void Seat(float x,float at,float wide,float dy)
            {
                b.Box(x-wide,x+wide,.24f,.385f+dy,at-.30f,at+.25f);
                // The back leans, the headrest stands on it.
                Vector3 P(float side,float up,float deep)=>new Vector3(x+side*wide*.94f,.36f+dy+up*.97f+deep*.24f,at-.20f-up*.26f-(1-deep)*.13f);
                const float h=.60f;b.Quad(P(-1,0,1),P(1,0,1),P(1,h,1),P(-1,h,1),Vector3.forward);b.Quad(P(-1,0,0),P(1,0,0),P(1,h,0),P(-1,h,0),Vector3.back);b.Quad(P(-1,h,0),P(1,h,0),P(1,h,1),P(-1,h,1),Vector3.up);
                b.Quad(P(-1,0,0),P(-1,0,1),P(-1,h,1),P(-1,h,0),Vector3.left);b.Quad(P(1,0,0),P(1,0,1),P(1,h,1),P(1,h,0),Vector3.right);
                for(float s=-1;s<=1;s+=2){if(wide<.3f&&s>0)break;float m=wide<.3f?x:x+s*wide*.55f,hz=at-.20f-.18f;b.Box(m-.13f,m+.13f,1.00f+dy,1.17f+dy,hz-.10f,hz,true);}
            }
            Seat(-.37f+shift.x,.02f+shift.z,.235f,y);Seat(.37f-shift.x,.02f+shift.z,.235f,y);
            float last=shift.z-.92f;if(last-.5f>back+.15f)Seat(0,last,w-.06f,y);
            return b.ToMesh();
        }
        // The steering wheel about its own middle, turning about CarModel.SteeringColumn.
        private static SpatialDrivingRoadPreset.SurfaceMesh Ring()
        {
            var b=new MapBuilder();var ahead=CarModel.SteeringColumn;var right=Vector3.right;var up=Vector3.Cross(ahead,right).normalized;const int n=20;const float r=.178f;
            Vector3 On(int i)=>right*(float)(r*Math.Cos(i*2*Math.PI/n))+up*(float)(r*Math.Sin(i*2*Math.PI/n));
            for(int i=0;i<n;i++)b.Rod(On(i),On(i+1),.015f,.015f,6,false);
            foreach(int i in new[]{0,n/2,n*3/4})b.Rod(ahead*.02f,On(i)*.97f,.018f,.012f,5,false);b.Disc(ahead*-.012f,ahead*-1,.052f,10);b.Rod(ahead*-.01f,ahead*.12f,.05f,.04f,8,false);return b.ToMesh();
        }
    }
}
