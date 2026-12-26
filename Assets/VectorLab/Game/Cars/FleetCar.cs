using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Makes a car to drive out of one of the fleet: doors that open, windows that crack and slide, lamps, and the seats and
    // dashboard of the first car fitted into it. Everything lies where it does in that one as the driver sees it,
    // so that seat, wheel, mirrors and the way in and out are the same for all; Shift leads back to the ground.
    public static class FleetCar
    {
        private sealed class Bag
        {
            private readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();private readonly List<float> u=new List<float>(),w=new List<float>();private readonly List<byte> pane=new List<byte>(),panel=new List<byte>();
            private readonly List<CarModel.Group> groups=new List<CarModel.Group>();private readonly List<List<int>> lists=new List<List<int>>();
            public int Add(Vector3 at,Vector3 way,float a,float b,int door,int window=255){v.Add(at);n.Add(way);u.Add(a);w.Add(b);panel.Add((byte)door);pane.Add((byte)window);return v.Count-1;}
            public List<int> Of(string name,CarModel.Role role,Vector3 colour,float metal,float smooth,string picture="")
            {
                int i=groups.FindIndex(g=>g.Name==name);if(i>=0)return lists[i];
                groups.Add(new CarModel.Group{Name=name,Role=role,R=colour.x,G=colour.y,B=colour.z,Metallic=metal,Smoothness=smooth,Texture=picture});lists.Add(new List<int>());return lists[lists.Count-1];
            }
            public CarModel.Part Make()
            {
                var kept=new List<CarModel.Group>();for(int i=0;i<groups.Count;i++)if(lists[i].Count>0){groups[i].Indices=lists[i].ToArray();kept.Add(groups[i]);}
                return CarModel.Compact(new CarModel.Part{Vertices=v.ToArray(),Normals=n.ToArray(),U=u.ToArray(),V=w.ToArray(),Pane=pane.ToArray(),Panel=panel.ToArray(),Groups=kept.ToArray()});
            }
        }
        private static Vector3 Flip(Vector3 p)=>new Vector3(-p.x,p.y,p.z);
        private static int[] Back(int[] list){var r=new int[list.Length];for(int i=0;i<r.Length;i+=3){r[i]=list[i];r[i+1]=list[i+2];r[i+2]=list[i+1];}return r;}
        // The other way round, left for right.
        private static TownCar Mirror(TownCar c)
        {
            var r=new TownCar{Vertices=Array.ConvertAll(c.Vertices,Flip),Normals=Array.ConvertAll(c.Normals,Flip),U=c.U,V=c.V,Hubs=c.Hubs,Radius=c.Radius};for(int k=0;k<TownCar.Looks;k++)r.Indices[k]=Back(c.Indices[k]);return r;
        }
        private static readonly Vector3 White=new Vector3(1,1,1);

        public static CarModel Make(TownFleet.Entry entry,CarKind kind,CarModel first)
        {
            var shift=kind.Seat;var hollow=TownCabin.Hollow(entry.Body);string skin="Fleet/"+entry.Name;
            // First the bonnet and what opens behind; then the door of the driver is cut out on the left, and the same on the right.
            var lids=TownLids.Of(hollow,shift,kind.Spec.Cylinders,kind.EngineBehind);var left=TownCabin.Of(lids.Shell,shift,null,hollow);var right=TownCabin.Of(Mirror(left.Shell),shift,left,Mirror(hollow));
            var parts=new[]{(Mirror(right.Shell),255),(left.Door,2),(Mirror(right.Door),3),(lids.Lids[0].Skin,0),(lids.Lids[1].Skin,1)};
            var body=new Bag();
            foreach(var (car,panel) in parts)for(int k=0;k<TownCar.Looks;k++)
            {
                if(k==(int)TownCar.Look.Glass||car.Indices[k].Length==0)continue;
                var to=(TownCar.Look)k switch
                {
                    TownCar.Look.Paint=>body.Of("Paint",CarModel.Role.Paint,kind.Paint,0,.80f,skin),TownCar.Look.Tail=>null,TownCar.Look.Head=>null,
                    TownCar.Look.Cargo=>body.Of("Lamp glass",CarModel.Role.Plain,White,0,.85f,"Fleet/Lamps"),_=>body.Of("Body trim",CarModel.Role.Plain,White,0,entry.Body.Indices[0].Length>0?.38f:.72f,skin)
                };
                if(to!=null){Take(body,to,car.Vertices,car.Normals,car.Indices[k],panel,i=>(car.U[i],car.V[i]),shift);continue;}
                // Lamps of both sides on their own: one can break and leave the other.
                bool tail=k==(int)TownCar.Look.Tail;for(int s=0;s<2;s++)
                {
                    var list=new List<int>();var all=car.Indices[k];for(int t=0;t<all.Length;t+=3){float x=car.Vertices[all[t]].x+car.Vertices[all[t+1]].x+car.Vertices[all[t+2]].x;if(x<0==(s==0))for(int c=0;c<3;c++)list.Add(all[t+c]);}
                    if(list.Count>0)Take(body,body.Of((tail?"Tail":"Head")+(s==0?" L":" R"),tail?CarModel.Role.TailLamp:CarModel.Role.HeadLamp,White,0,tail?.85f:.9f,"Fleet/Lamps"),car.Vertices,car.Normals,list.ToArray(),panel,i=>(car.U[i],car.V[i]),shift);
                }
            }
            {
                var amber=TownCar.Ambers(entry.Body);
                for(int i=0;i<4;i++){var m=amber[i];if(m.High.Length>0)Take(body,body.Of("Indicator"+(i%2==0?" front":" rear")+(i<2?" L":" R"),CarModel.Role.Indicator,new Vector3(.30f,.09f,.01f),0,.8f),m.Vertices,m.Normals,m.High,Where(m),q=>(0,0),shift);}
                int Where(SpatialDrivingRoadPreset.SurfaceMesh m){var mid=Vector3.zero;foreach(var v in m.Vertices)mid+=v*(1f/m.Vertices.Length);int on=lids.On(mid);return on<0?255:on;}
            }
            foreach(var f in lids.Fittings)Take(body,body.Of(f.Name,CarModel.Role.Plain,f.Colour,f.Metal,f.Smooth),f.Shape.Vertices,f.Shape.Normals,f.Shape.High,255,q=>(0,0),shift);
            // The back of the sheet metal.
            {
                var to=body.Of(CarCabin.Lining,CarModel.Role.Trim,new Vector3(.04f,.03f,.03f),0,.2f);
                Take(body,to,left.DoorLining.Vertices,left.DoorLining.Normals,left.DoorLining.High,2,i=>(0,0),shift);
                foreach(var (m,panel) in new[]{(right.Lining,255),(right.DoorLining,3)})Take(body,to,Array.ConvertAll(m.Vertices,Flip),Array.ConvertAll(m.Normals,Flip),Back(m.High),panel,i=>(0,0),shift);
                for(int p=0;p<2;p++){var m=lids.Lids[p].Back;Take(body,to,m.Vertices,m.Normals,m.High,p,i=>(0,0),shift);}
            }
            Mirrors(body,left,right,shift);
            Furnish(body,left,shift,first,kind.Style);
            var glass=new Bag();var windows=new List<CarModel.Window>();Glaze(glass,windows,parts,shift,left.Top);
            var wheel=new Bag();
            {
                var w=entry.Wheel;var to=wheel.Of("Tire",CarModel.Role.Plain,White,0,.36f,entry.OwnWheel?skin+"_wheel":skin);for(int k=0;k<TownCar.Looks;k++)if(w.Indices[k].Length>0)Take(wheel,to,w.Vertices,w.Normals,w.Indices[k],255,i=>(w.U[i],w.V[i]),Vector3.zero);
            }
            float half=(float)kind.Length*.5f;Vector3 P(float x,float y,float z)=>new Vector3(x,y,z)-shift;
            CarModel.Hinged Door(TownCabin c,int s)
            {float x=Math.Abs(c.Hinge.x);return new CarModel.Hinged{HingeA=P(s*x,c.Belt*.45f,c.Front),HingeB=P(s*x,c.Belt*.88f,c.Front),Latch=P(s*(x-.02f),c.Belt*.88f,c.Rear+.05f),Way=new Vector3(s,0,0),Furthest=1.15f,Mass=340};}
            CarModel.Hinged Lid(int i,float mass){var l=lids.Lids[i];return new CarModel.Hinged{HingeA=l.HingeA-shift,HingeB=l.HingeB-shift,Latch=l.Latch-shift,Way=l.Way,Furthest=l.Furthest,Mass=mass};}
            var panels=new[]
            {
                Lid(0,200),Lid(1,lids.Rear==TownLids.Tail.Boot?200:260),
                Door(left,-1),Door(right,1)
            };
            float wide=.1f,far=.1f;foreach(var v in entry.Body.Vertices){far=Math.Max(far,Math.Abs(v.z));if(v.y<left.Belt)wide=Math.Max(wide,Math.Abs(v.x));}
            var fit=new Vector3(TownRig.HalfWidth/wide,1,TownRig.HalfLength/far);
            // Where the flap of the tank is: behind the rear wheel on the left, below the windows.
            var flap=new Vector3(-(float)kind.Width*.5f,Math.Min(.80f,left.Belt-.14f),Math.Max(entry.Body.Hubs[2].z-.28f,-half+.25f));
            return CarModel.Build(kind.Name,body.Make(),glass.Make(),wheel.Make(),windows.ToArray(),panels,shift,fit,entry.Body.Hubs,flap-shift,-half-shift.z);
        }
        private static void Take(Bag bag,List<int> to,Vector3[] v,Vector3[] n,int[] list,int panel,Func<int,(float U,float V)> mark,Vector3 shift)
        {
            var at=new Dictionary<int,int>();foreach(int i in list){if(!at.TryGetValue(i,out int k)){var (a,b)=mark(i);at.Add(i,k=bag.Add(v[i]-shift,n[i],a,b,panel));}to.Add(k);}
        }
        // A face in the housing of each outer mirror.
        private static void Mirrors(Bag body,TownCabin left,TownCabin right,Vector3 shift)
        {
            for(int s=-1;s<=1;s+=2)
            {
                // What stands out beside the front window: both cabins have it on their left.
                var c=s<0?left:right;Vector3 lo=new Vector3(9,9,9),hi=lo*-1;float outer=-left.Half-.045f;
                foreach(var car in new[]{c.Door,c.Shell})foreach(var v in car.Vertices)
                {if(v.x>outer||v.y<c.Belt+.01f||v.y>c.Belt+.34f||v.z<c.Front-.55f||v.z>c.Front+.65f)continue;for(int k=0;k<3;k++){lo[k]=Math.Min(lo[k],v[k]);hi[k]=Math.Max(hi[k],v[k]);}}
                if(hi.x-lo.x<.03f||hi.y-lo.y<.05f){lo=new Vector3(outer-.15f,c.Belt+.03f,c.Front-.12f);hi=new Vector3(outer,c.Belt+.14f,c.Front);}
                // Towards the driver from the housing, inside its outline.
                float x0=lo.x+.018f,x1=hi.x+.03f,y0=lo.y+(hi.y-lo.y)*.18f,y1=hi.y-(hi.y-lo.y)*.14f,z=lo.z-.004f;var to=body.Of("Mirror glass",CarModel.Role.Plain,new Vector3(.5f,.52f,.55f),1,.95f);
                int A(float x,float y)=>body.Add(new Vector3(s<0?x:-x,y,z)-shift,Vector3.back,0,0,s<0?2:3);int a=A(x0,y0),b=A(x0,y1),d=A(x1,y1),e=A(x1,y0);
                // Seen from behind.
                foreach(int i in s<0?new[]{a,b,d,a,d,e}:new[]{a,d,b,a,e,d})to.Add(i);
            }
        }
        // Seats and dashboard of the first car, drawn in where this one is narrower, and a floor under them.
        private static void Furnish(Bag body,TownCabin c,Vector3 shift,CarModel first,CarStyle style)
        {
            float side=c.Half-.045f,screen=c.Screen-shift.z,back=c.Back-shift.z;bool rear=c.HasRear&&back<-1.42f;float low=.12f-shift.y;
            Vector3 In(Vector3 p)
            {
                float x=Math.Abs(p.x),most=side+(p.x<0?shift.x:-shift.x);if(x>.55f)p.x=Math.Sign(p.x)*(.55f+(x-.55f)*Math.Min(1,(most-.55f)/.26f));
                if(p.z>.66f)p.z=.66f+(p.z-.66f)*Math.Min(1,(screen-.05f-.66f)/.37f);p.y=Math.Max(p.y,low);return p;
            }
            foreach(var g in first.Body.Groups)
            {
                if(g.Name!=CarCabin.Leather&&g.Name!=CarCabin.Soft&&g.Name!="Screen")continue;
                var to=body.Of(g.Name,CarModel.Role.Trim,new Vector3(g.R,g.G,g.B),g.Metallic,g.Smoothness,g.Texture);var at=new Dictionary<int,int>();var v=first.Body.Vertices;
                for(int t=0;t<g.Indices.Length;t+=3)
                {
                    // The screen in the middle is another one in each car.
                    if(g.Name=="Screen"&&v[g.Indices[t]].x+v[g.Indices[t+1]].x+v[g.Indices[t+2]].x>-.51f)continue;
                    float end=9;for(int k=0;k<3;k++)end=Math.Min(end,v[g.Indices[t+k]].z);if(first.Body.Panel[g.Indices[t]]!=255||end<-1.38f||end<-.50f&&!rear)continue;
                    for(int k=0;k<3;k++){int i=g.Indices[t+k];if(!at.TryGetValue(i,out int q))at.Add(i,q=body.Add(In(g.Name==CarCabin.Leather?Chair(v[i],style.Seats):g.Name==CarCabin.Soft?Board(v[i],style.DashHigh):v[i]),first.Body.Normals[i],first.Body.U[i],first.Body.V[i],255));to.Add(q);}
                }
            }
            var b=new MapBuilder();float w=side,floor=Math.Max(.285f,.13f-shift.y),wall=Math.Min(1.02f,screen-.03f);
            b.Box(-w-shift.x,w-shift.x,floor-.03f,floor,Math.Max(back+.05f,-3),wall);b.Box(-w-shift.x,w-shift.x,floor,.865f,wall-.02f,wall+.01f);b.Box(-w-shift.x,w-shift.x,.855f,.868f,Math.Min(.80f,wall-.05f),screen+.02f);
            {
                CarCabin.ScreenAxes(style,out var r,out var u,out var n);var to=body.Of("Screen",CarModel.Role.Trim,new Vector3(.01f,.01f,.012f),0,.9f);
                int S(float x,float y)=>body.Add(style.Screen+r*(x*style.ScreenWide)+u*(y*style.ScreenHigh)+n*.0095f,n,x*.5f+.5f,y*.5f+.5f,255);int a=S(-1,-1),e=S(-1,1),f=S(1,1),h=S(1,-1);foreach(int i in new[]{a,e,f,a,f,h})to.Add(i);
            }
            // Behind the last seats.
            if(rear)b.Box(-w-shift.x,w-shift.x,floor,.80f,-1.42f,-1.39f);
            var m=b.ToMesh();var dark=body.Of(CarCabin.Lining,CarModel.Role.Trim,new Vector3(.04f,.03f,.03f),0,.2f);Take(body,dark,m.Vertices,m.Normals,m.High,255,i=>(0,0),Vector3.zero);
        }
        // Another shape of the seats about the middle of each.
        private static Vector3 Chair(Vector3 p,CarStyle.Chair kind)
        {
            if(kind==CarStyle.Chair.Made)return p;float mid=Math.Sign(p.x)*.37f,d=p.x-mid,side=Math.Min(1,Math.Abs(d)/.22f);if(Math.Abs(p.x)<.10f)return p;float high=Mathf.Clamp01((p.y-.62f)/.38f);
            if(kind==CarStyle.Chair.Bucket)
            {
                // Narrow at the shoulders, deep at the sides, the head rest grown to the back.
                p.x=mid+d*(1-.20f*high*side);p.z+=.045f*side*side*Mathf.Clamp01((p.y-.55f)*5)*(1-Mathf.Clamp01((p.y-.98f)*6));if(p.y<.62f)p.y+=.030f*side*side*side;if(p.y>.94f)p.x=mid+(p.x-mid)*1.25f;return p;
            }
            if(kind==CarStyle.Chair.Flat){p.z-=.028f*side*side*Mathf.Clamp01((p.y-.55f)*5);if(p.y<.62f)p.y-=.018f*side*side;if(p.y>.96f)p.y=.96f+(p.y-.96f)*.8f;return p;}
            p.x=mid+d*(1+.05f*(1-high)+.10f*high);p.z-=.012f*side*side*high;return p;
        }
        // The dashboard before the passenger, lower or higher than it was made.
        private static Vector3 Board(Vector3 p,float high){float share=Mathf.Clamp01((p.x+.10f)*5);if(p.y>.835f&&p.z>.55f)p.y=.835f+(p.y-.835f)*(1+(high-1)*share);return p;}
        // Parts the glass into its panes and lays marks in metres on each.
        private static void Glaze(Bag glass,List<CarModel.Window> windows,(TownCar Car,int Panel)[] parts,Vector3 shift,float top)
        {
            var found=new List<(TownCar Car,int Panel,List<int> List,Vector3 Way,Vector3 Middle)>();
            foreach(var (car,panel) in parts)
            {
                var list=car.Indices[(int)TownCar.Look.Glass];var v=car.Vertices;var id=new Dictionary<(int,int,int),int>();var up=new List<int>();
                int Id(Vector3 p){var key=((int)Math.Round(p.x*2000),(int)Math.Round(p.y*2000),(int)Math.Round(p.z*2000));if(!id.TryGetValue(key,out int i)){i=up.Count;up.Add(i);id.Add(key,i);}return i;}
                int Root(int i){while(up[i]!=i)i=up[i]=up[up[i]];return i;}
                for(int t=0;t<list.Length;t+=3){int a=Root(Id(v[list[t]]));up[Root(Id(v[list[t+1]]))]=a;a=Root(a);up[Root(Id(v[list[t+2]]))]=a;}
                var kept=new Dictionary<int,List<int>>();for(int t=0;t<list.Length;t+=3){int r=Root(Id(v[list[t]]));if(!kept.TryGetValue(r,out var l))kept.Add(r,l=new List<int>());for(int k=0;k<3;k++)l.Add(list[t+k]);}
                foreach(var l in kept.Values)
                {
                    Vector3 way=Vector3.zero,mid=Vector3.zero;float area=0;for(int t=0;t<l.Count;t+=3){Vector3 a=v[l[t]],b=v[l[t+1]],c=v[l[t+2]],n=Vector3.Cross(b-a,c-a);float s=n.magnitude;way+=n;mid+=(a+b+c)*(s/3);area+=s;}
                    if(area<1e-6f)continue;found.Add((car,panel,l,way.normalized,mid*(1/area)));
                }
            }
            // The windscreen comes first, small panes last.
            bool Low(Vector3 mid)=>mid.y<top*.62f;bool Ahead(Vector3 way,Vector3 mid)=>way.z>.3f&&Math.Abs(way.x)<.3f&&!Low(mid);
            found.Sort((p,q)=>{int a=Ahead(p.Way,p.Middle)?0:1,b=Ahead(q.Way,q.Middle)?0:1;return a!=b?a-b:q.List.Count!=p.List.Count?q.List.Count-p.List.Count:p.Middle.x!=q.Middle.x?p.Middle.x.CompareTo(q.Middle.x):p.Middle.z.CompareTo(q.Middle.z);});
            foreach(var (car,panel,list,way,mid) in found)
            {
                bool cover=Low(mid)||windows.Count>=8,front=!cover&&Ahead(way,mid)&&windows.Count==0;var to=cover?glass.Of("LightGlass",CarModel.Role.Cover,new Vector3(.02f,.02f,.02f),0,.95f):glass.Of("Glass",CarModel.Role.Glass,new Vector3(.02f,.03f,.03f),0,.95f);
                // To the right and up for somebody who looks at it from outside.
                var out_=Math.Abs(way.x)>.6f?new Vector3(Math.Sign(way.x),0,0):new Vector3(0,0,Math.Sign(way.z));var right=Vector3.Cross(out_,Vector3.up);var rise=Vector3.Cross(right,out_);rise=(rise-way*Vector3.Dot(rise,way)).normalized;right=(right-way*Vector3.Dot(right,way)).normalized;
                float l=9,r=-9,low=9,high=-9;foreach(int i in list){var d=car.Vertices[i]-mid;float a=Vector3.Dot(d,right),b=Vector3.Dot(d,rise);l=Math.Min(l,a);r=Math.Max(r,a);low=Math.Min(low,b);high=Math.Max(high,b);}
                // The wipers know the lower edge of the windscreen by its mark.
                float u0=(l+r)*.5f,v0=front?low+.44f:(low+high)*.5f;(float U,float V) Mark(int i){var d=car.Vertices[i]-mid;return (Vector3.Dot(d,right)-u0,Vector3.Dot(d,rise)-v0);}
                int number=cover?255:windows.Count;var at=new Dictionary<int,int>();foreach(int i in list){if(!at.TryGetValue(i,out int k)){var (a,b)=Mark(i);at.Add(i,k=glass.Add(car.Vertices[i]-shift,car.Normals[i],a,b,panel,number));}to.Add(k);}
                if(cover)continue;
                var window=new CarModel.Window{Laminated=front,Corners=new Vector3[4],Marks=new Vector3[4]};
                for(int k=0;k<4;k++)
                {float best=float.MinValue;foreach(int i in list){var (a,b)=Mark(i);float q=(k==1||k==2?a:-a)+(k>1?b:-b);if(q>best){best=q;window.Corners[k]=car.Vertices[i]-shift;window.Marks[k]=new Vector3(a,b,0);}}}
                windows.Add(window);
            }
        }
    }
}
