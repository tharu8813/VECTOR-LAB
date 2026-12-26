using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The opening behind the flap of the tank: a round hole in the left wing with a bowl in it and the neck of the tank.
    // All of it are corners of the bodywork, so that it bends along. While the flap is shut the wing is whole.
    public sealed class FuelFiller
    {
        public const float Radius=.0762f,Deep=.030f,Tilt=28;
        public const string Bowl="Fuel bowl",Neck="Fuel neck",Hole="Fuel hole";
        private const int Around=40;
        public CarModel.Part Part { get; private set; }
        // Groups drawn only with the flap shut, and only with it open.
        public readonly List<int> Shut=new List<int>(),Opened=new List<int>();
        // In the frame of the car as it was made: the middle of the flap and the way out of the wing, the mouth of the neck and the way into it.
        public Vector3 Middle { get; private set; }
        public Vector3 Out { get; private set; }
        public Vector3 Mouth { get; private set; }
        public Vector3 Way { get; private set; }
        private struct Corner{public Vector3 At,Normal;public float U,V;}
        private readonly CarModel.Part from;
        private readonly Vector3 flap;
        private readonly List<Vector3> places=new List<Vector3>(),normals=new List<Vector3>();
        private readonly List<float> us=new List<float>(),vs=new List<float>();
        private readonly List<int[]> skin=new List<int[]>();
        private static Corner Mix(Corner a,Corner b,float t)=>new Corner{At=a.At+(b.At-a.At)*t,Normal=(a.Normal+(b.Normal-a.Normal)*t).normalized,U=a.U+(b.U-a.U)*t,V=a.V+(b.V-a.V)*t};
        private Corner Of(int i)=>new Corner{At=from.Vertices[i],Normal=from.Normals[i],U=from.U==null?0:from.U[i],V=from.V==null?0:from.V[i]};
        private int Add(Corner c){places.Add(c.At);normals.Add(c.Normal);us.Add(c.U);vs.Add(c.V);return from.Vertices.Length+places.Count-1;}
        // Null when there is no closed piece of wing there. Without a bowl only the hole is made, in whatever lies behind the wing.
        public static FuelFiller Cut(CarModel.Part body,Vector3 flap,bool bowl=true){var f=new FuelFiller(body,flap,bowl);return f.Part==null?null:f;}
        // For the body of a car without its cabin. No lower than the hand of somebody who stands beside it can well reach.
        public static Vector3 Place(CarModel car,CarModel.Part body)=>Find(body,new Vector3(car.Flap.x,Math.Max(car.Flap.y,.78f-car.Shift.y),car.Flap.z));
        // The nearest place on the left wing where the flap lies flat on closed metal, clear of the wheel, the lamps and the edges.
        public static Vector3 Find(CarModel.Part body,Vector3 wish)
        {
            const float cell=.02f;const int high=22,wide=34,reach=5;var skin=new float[2*high+1,2*wide+1];var good=new bool[2*high+1,2*wide+1];for(int i=0;i<=2*high;i++)for(int k=0;k<=2*wide;k++)skin[i,k]=9;
            foreach(var g in body.Groups)
            {
                bool metal=g.Role==CarModel.Role.Paint||g.Name=="Body trim";
                for(int t=0;t<g.Indices.Length;t+=3)
                {
                    Vector3 p=body.Vertices[g.Indices[t]],q=body.Vertices[g.Indices[t+1]],s=body.Vertices[g.Indices[t+2]];if(p.x>-.4f&&q.x>-.4f&&s.x>-.4f)continue;float all=(q.y-p.y)*(s.z-p.z)-(q.z-p.z)*(s.y-p.y);if(Math.Abs(all)<1e-12f)continue;
                    int y0=(int)Math.Ceiling((Math.Min(p.y,Math.Min(q.y,s.y))-wish.y)/cell),y1=(int)Math.Floor((Math.Max(p.y,Math.Max(q.y,s.y))-wish.y)/cell),z0=(int)Math.Ceiling((Math.Min(p.z,Math.Min(q.z,s.z))-wish.z)/cell),z1=(int)Math.Floor((Math.Max(p.z,Math.Max(q.z,s.z))-wish.z)/cell);
                    for(int i=Math.Max(-high,y0);i<=Math.Min(high,y1);i++)for(int k=Math.Max(-wide,z0);k<=Math.Min(wide,z1);k++)
                    {
                        float y=wish.y+i*cell,z=wish.z+k*cell,a=((y-p.y)*(s.z-p.z)-(z-p.z)*(s.y-p.y))/all,b=((q.y-p.y)*(z-p.z)-(q.z-p.z)*(y-p.y))/all;if(a<-1e-4f||b<-1e-4f||a+b>1.0001f)continue;
                        float x=p.x+(q.x-p.x)*a+(s.x-p.x)*b;if(x>=skin[i+high,k+wide])continue;skin[i+high,k+wide]=x;good[i+high,k+wide]=metal;
                    }
                }
            }
            float least=9,outer=0;foreach(float x in skin)outer=Math.Min(outer,x);var best=wish;
            foreach(bool strict in new[]{true,false})for(int i=reach;i<=2*high-reach;i++)for(int k=reach;k<=2*wide-reach;k++)
            {
                float mid=skin[i,k],up=(skin[i+3,k]-skin[i-3,k])/(6*cell),along=(skin[i,k+3]-skin[i,k-3])/(6*cell),off=0;bool ok=mid<outer+.2f&&Math.Abs(up)<.55f&&Math.Abs(along)<(strict?.4f:.7f)&&(strict||least>8);
                for(int a=-reach;a<=reach&&ok;a++)for(int b=-reach;b<=reach&&ok;b++){if(a*a+b*b>reach*reach+1)continue;ok=good[i+a,k+b];off=Math.Max(off,Math.Abs(skin[i+a,k+b]-mid-up*a*cell-along*b*cell));}
                if(!ok||off>(strict?.012f:.020f))continue;float dy=(i-high)*cell,dz=(k-wide)*cell,cost=(float)Math.Sqrt(dy*dy*1.6f+dz*dz)+Math.Abs(up)*.2f+off*4;if(cost<least){least=cost;best=new Vector3(mid,wish.y+dy,wish.z+dz);}
            }
            return best;
        }
        // The outermost skin at that height and place along the car; false where there is none.
        private bool Skin(float y,float z,out Vector3 at,out Vector3 way)
        {
            at=way=default;float best=float.MaxValue;
            foreach(var t in skin)
            {
                Vector3 p=from.Vertices[t[0]],q=from.Vertices[t[1]],s=from.Vertices[t[2]];float all=(q.y-p.y)*(s.z-p.z)-(q.z-p.z)*(s.y-p.y);if(Math.Abs(all)<1e-12f)continue;
                float j=((y-p.y)*(s.z-p.z)-(z-p.z)*(s.y-p.y))/all,k=((q.y-p.y)*(z-p.z)-(q.z-p.z)*(y-p.y))/all;if(j<-1e-4f||k<-1e-4f||j+k>1.0001f)continue;
                var v=p+(q-p)*j+(s-p)*k;if(v.x>=best)continue;best=v.x;at=v;way=(from.Normals[t[0]]*(1-j-k)+from.Normals[t[1]]*j+from.Normals[t[2]]*k).normalized;
            }
            return best<float.MaxValue;
        }
        private FuelFiller(CarModel.Part body,Vector3 flap,bool withBowl)
        {
            from=body;this.flap=flap;var cut=new List<(int Group,int A,int B,int C)>();var gone=new HashSet<(int,int)>();
            for(int g=0;g<body.Groups.Length;g++)
            {
                var group=body.Groups[g];bool metal=group.Role==CarModel.Role.Paint||group.Name=="Body trim";
                for(int t=0;t<group.Indices.Length;t+=3)
                {
                    int a=group.Indices[t],b=group.Indices[t+1],c=group.Indices[t+2];Vector3 p=body.Vertices[a],q=body.Vertices[b],s=body.Vertices[c];
                    if(Math.Min(p.y,Math.Min(q.y,s.y))>flap.y+Radius||Math.Max(p.y,Math.Max(q.y,s.y))<flap.y-Radius||Math.Min(p.z,Math.Min(q.z,s.z))>flap.z+Radius||Math.Max(p.z,Math.Max(q.z,s.z))<flap.z-Radius)continue;
                    if(Math.Max(p.x,Math.Max(q.x,s.x))>flap.x+.16f)continue;cut.Add((g,a,b,c));gone.Add((g,t));if(!withBowl||metal&&Vector3.Cross(q-p,s-p).x<0)skin.Add(new[]{a,b,c});
                }
            }
            if(cut.Count==0)return;var rim=new Corner[Around];var middle=Vector3.zero;var way=Vector3.zero;
            for(int i=0;i<Around&&withBowl;i++)
            {double a=i*2*Math.PI/Around;if(!Skin(flap.y+Radius*(float)Math.Sin(a),flap.z+Radius*(float)Math.Cos(a),out var at,out var n))return;rim[i]=new Corner{At=at,Normal=n};middle+=at;way+=n;}
            var mid=Vector3.left;if(withBowl&&!Skin(flap.y,flap.z,out _,out mid))return;Middle=middle*(1f/Around);Out=(way+mid*Around).normalized;
            // What lies outside the round of each triangle stays; the round itself goes.
            var ring=new Dictionary<int,List<int>>();
            foreach(var (g,ia,ib,ic) in cut)
            {
                if(!ring.TryGetValue(g,out var kept))ring.Add(g,kept=new List<int>());var rest=new List<Corner>{Of(ia),Of(ib),Of(ic)};
                for(int i=0;i<Around&&rest.Count>2;i++)
                {
                    double a=(i+.5)*2*Math.PI/Around;float cy=(float)Math.Sin(a),cz=(float)Math.Cos(a),far=Radius*(float)Math.Cos(Math.PI/Around);float Side(Corner c)=>(c.At.y-flap.y)*cy+(c.At.z-flap.z)*cz-far;
                    var inside=new List<Corner>();var outside=new List<Corner>();
                    for(int k=0;k<rest.Count;k++)
                    {
                        Corner p=rest[k],q=rest[(k+1)%rest.Count];float u=Side(p),v=Side(q);if(u<=0)inside.Add(p);if(u>=0)outside.Add(p);
                        if(u<0&&v>0||u>0&&v<0){var m=Mix(p,q,u/(u-v));inside.Add(m);outside.Add(m);}
                    }
                    Fan(outside,kept);rest=inside;
                }
            }
            var groups=new List<CarModel.Group>();
            CarModel.Group Like(CarModel.Group g,List<int> list)=>new CarModel.Group{Name=g.Name,Texture=g.Texture,R=g.R,G=g.G,B=g.B,Metallic=g.Metallic,Smoothness=g.Smoothness,Role=g.Role,Indices=list.ToArray()};
            for(int g=0;g<body.Groups.Length;g++)
            {
                if(!ring.ContainsKey(g)){groups.Add(body.Groups[g]);continue;}
                var stay=new List<int>();var all=body.Groups[g].Indices;for(int t=0;t<all.Length;t+=3)if(!gone.Contains((g,t)))for(int k=0;k<3;k++)stay.Add(all[t+k]);if(stay.Count>0)groups.Add(Like(body.Groups[g],stay));
            }
            foreach(var pair in ring)
            {
                var whole=new List<int>();foreach(var (g,a,b,c) in cut)if(g==pair.Key){whole.Add(a);whole.Add(b);whole.Add(c);}
                Shut.Add(groups.Count);groups.Add(Like(body.Groups[pair.Key],whole));if(pair.Value.Count>0){Opened.Add(groups.Count);groups.Add(Like(body.Groups[pair.Key],pair.Value));}
            }
            if(withBowl)Dig(rim,groups);
            int old=body.Vertices.Length,n0=old+places.Count;T[] More<T>(T[] was,Func<int,T> next){var r=new T[n0];Array.Copy(was,r,old);for(int i=old;i<n0;i++)r[i]=next(i-old);return r;}
            Part=new CarModel.Part{Vertices=More(body.Vertices,i=>places[i]),Normals=More(body.Normals,i=>normals[i]),U=More(body.U??new float[old],i=>us[i]),V=More(body.V??new float[old],i=>vs[i]),Pane=More(body.Pane??new byte[old],i=>(byte)255),Panel=More(body.Panel??new byte[old],i=>(byte)255),Groups=groups.ToArray()};
        }
        private void Dig(Corner[] rim,List<CarModel.Group> groups)
        {
            // The bowl: from the edge of the hole inwards, its floor with a collar round the mouth.
            Vector3 e1=(Vector3.forward-Out*Out.z).normalized,e2=Vector3.Cross(Out,e1);if(e2.y<0)e2=e2*-1;var into=Out*-1;
            Vector3[] Ring(Vector3 at,Vector3 x,Vector3 y,float r){var l=new Vector3[Around];for(int i=0;i<Around;i++){double a=i*2*Math.PI/Around;l[i]=at+x*(r*(float)Math.Cos(a))+y*(r*(float)Math.Sin(a));}return l;}
            var edge=new Vector3[Around];var lip=new Vector3[Around];for(int i=0;i<Around;i++){edge[i]=rim[i].At;lip[i]=rim[i].At+into*.004f+(Middle-rim[i].At).normalized*.0025f;}
            var bowl=new List<int>();var neck=new List<int>();var hole=new List<int>();var above=Middle+Out*.05f;
            var floor=Middle+into*Deep;Band(edge,lip,bowl,above);Band(lip,Ring(Middle+into*(Deep-.008f),e1,e2,.064f),bowl,above);Band(Ring(Middle+into*(Deep-.008f),e1,e2,.064f),Ring(floor,e1,e2,.056f),bowl,above);Band(Ring(floor,e1,e2,.056f),Ring(floor,e1,e2,.036f),bowl,above);
            double tilt=Tilt*Math.PI/180;var down=(Vector3.down-Out*Vector3.Dot(Vector3.down,Out)).normalized;Way=(into*(float)Math.Cos(tilt)+down*(float)Math.Sin(tilt)).normalized;Vector3 n1=e1,n2=Vector3.Cross(Way,n1);if(n2.y<0)n2=n2*-1;
            Mouth=floor+Out*.008f;
            Band(Ring(floor,e1,e2,.036f),Ring(Mouth,n1,n2,.033f),neck,above,true);Band(Ring(Mouth,n1,n2,.033f),Ring(Mouth,n1,n2,.0255f),neck,above);Band(Ring(Mouth,n1,n2,.0255f),Ring(Mouth+Way*.022f,n1,n2,.0235f),neck,above);
            var deepest=Mouth+Way*.075f;Band(Ring(Mouth+Way*.022f,n1,n2,.0235f),Ring(deepest,n1,n2,.0225f),hole,above);var end=Ring(deepest,n1,n2,.0225f);for(int i=0;i<Around;i++)Face(end[i],end[(i+1)%Around],deepest,Way*-1,hole);
            void New(string name,float colour,float metal,float smooth,List<int> list){Opened.Add(groups.Count);groups.Add(new CarModel.Group{Name=name,Texture="",R=colour,G=colour,B=colour,Metallic=metal,Smoothness=smooth,Role=CarModel.Role.Plain,Indices=list.ToArray()});}
            New(Bowl,.012f,0,.35f,bowl);New(Neck,.16f,.9f,.6f,neck);New(Hole,.0006f,0,.1f,hole);
        }
        private void Fan(List<Corner> shape,List<int> into)
        {
            if(shape.Count<3)return;int first=-1,last=-1;for(int i=0;i<shape.Count;i++){int at=Add(shape[i]);if(i==0)first=at;else if(i>1&&Vector3.Cross(shape[i-1].At-shape[0].At,shape[i].At-shape[0].At).sqrMagnitude>1e-16f){into.Add(first);into.Add(last);into.Add(at);}last=at;}
        }
        // A strip between two rounds, seen from there; the outside of a tube when turned.
        private void Band(Vector3[] a,Vector3[] b,List<int> into,Vector3 seen,bool turned=false)
        {
            var mid=Vector3.zero;foreach(var p in a)mid+=p;mid=mid*(1f/a.Length);int first=from.Vertices.Length+places.Count,n=a.Length;var way=new Vector3[n];
            for(int i=0;i<n;i++)
            {
                var along=a[(i+1)%n]-a[(i+n-1)%n];var w=Vector3.Cross(along,b[i]-a[i]).normalized;var to=turned?a[i]-mid+Out*.01f:(mid-a[i])*.5f+(seen-a[i]).normalized*.02f;way[i]=Vector3.Dot(w,to)<0?w*-1:w;
                Add(new Corner{At=a[i],Normal=way[i]});Add(new Corner{At=b[i],Normal=way[i]});
            }
            for(int i=0;i<n;i++){int p=first+2*i,q=first+2*((i+1)%n);Turned(p,q,q+1,way[i],into);Turned(p,q+1,p+1,way[i],into);}
        }
        private void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 way,List<int> into){int p=Add(new Corner{At=a,Normal=way}),q=Add(new Corner{At=b,Normal=way}),r=Add(new Corner{At=c,Normal=way});Turned(p,q,r,way,into);}
        private void Turned(int a,int b,int c,Vector3 way,List<int> into)
        {
            int o=from.Vertices.Length;bool ok=Vector3.Dot(Vector3.Cross(places[b-o]-places[a-o],places[c-o]-places[a-o]),way)>=0;into.Add(a);into.Add(ok?b:c);into.Add(ok?c:b);
        }
    }
}
