using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Light bodies for the cars of the traffic. +Z forward, ground at zero.
    public sealed class TownCar
    {
        public enum Look { Paint, Glass, Dark, Metal, Tail, Head, Tire, Cargo }
        public const int Looks=8;
        public Vector3[] Vertices,Normals;
        public readonly int[][] Indices=new int[Looks][];
        // Axles of the drivable cars, which the traffic borrows.
        public const float FrontAxle=1.65f,RearAxle=-1.65f,Track=.72f;
        // Wheel centres, front left first, and their radius.
        public Vector3[] Hubs;
        public float Radius;
        public int Triangles{get{int n=0;foreach(var i in Indices)n+=i.Length/3;return n;}}

        private sealed class Heap
        {
            public readonly List<Vector3> V=new List<Vector3>(),N=new List<Vector3>();
            public readonly List<int>[] I=new List<int>[Looks];
            public Heap(){for(int i=0;i<Looks;i++)I[i]=new List<int>();}
            public void Add(MapBuilder b,Look look)
            {
                var m=b.ToMesh();int first=V.Count;V.AddRange(m.Vertices);N.AddRange(m.Normals);foreach(int i in m.High)I[(int)look].Add(first+i);
            }
            // Joins corners closer than the cell that look the same way: far cars need few triangles.
            public TownCar Make(float cell)
            {
                var car=new TownCar();
                if(cell<=0){car.Vertices=V.ToArray();car.Normals=N.ToArray();for(int k=0;k<Looks;k++)car.Indices[k]=I[k].ToArray();return car;}
                var known=new Dictionary<(int,int,int,int),int>();var at=new int[V.Count];var sum=new List<Vector3>();var way=new List<Vector3>();var count=new List<int>();
                for(int i=0;i<at.Length;i++)at[i]=-1;
                for(int k=0;k<Looks;k++)
                {
                    known.Clear();Array.Fill(at,-1);var kept=new List<int>();var seen=new HashSet<(int,int,int)>();var list=I[k];
                    int Joined(int i)
                    {
                        if(at[i]>=0)return at[i];
                        var p=V[i];var n=N[i];float ax=Math.Abs(n.x),ay=Math.Abs(n.y),az=Math.Abs(n.z);
                        int side=ax>ay&&ax>az?n.x>0?0:1:ay>az?n.y>0?2:3:n.z>0?4:5;
                        var key=((int)Math.Floor(p.x/cell),(int)Math.Floor(p.y/cell),(int)Math.Floor(p.z/cell),side);
                        if(!known.TryGetValue(key,out int j)){j=sum.Count;known.Add(key,j);sum.Add(Vector3.zero);way.Add(Vector3.zero);count.Add(0);}
                        sum[j]+=p;way[j]+=n;count[j]++;return at[i]=j;
                    }
                    for(int t=0;t<list.Count;t+=3)
                    {
                        int a=Joined(list[t]),b=Joined(list[t+1]),c=Joined(list[t+2]);if(a==b||b==c||c==a)continue;
                        while(a>b||a>c)(a,b,c)=(b,c,a);
                        if(seen.Add((a,b,c))){kept.Add(a);kept.Add(b);kept.Add(c);}
                    }
                    car.Indices[k]=kept.ToArray();
                }
                car.Vertices=new Vector3[sum.Count];car.Normals=new Vector3[sum.Count];
                for(int i=0;i<sum.Count;i++){car.Vertices[i]=sum[i]*(1f/count[i]);car.Normals[i]=way[i].sqrMagnitude>1e-8f?way[i].normalized:Vector3.up;}
                return car;
            }
        }
        private static Look Of(CarModel.Group g)
        {
            if(g.Name=="Tire")return Look.Tire;
            switch(g.Role)
            {
                case CarModel.Role.Paint:return Look.Paint;
                case CarModel.Role.Glass:case CarModel.Role.Cover:return Look.Glass;
                case CarModel.Role.TailLamp:return Look.Tail;case CarModel.Role.HeadLamp:return Look.Head;
            }
            return g.Metallic>.5f&&g.R+g.G+g.B>.6f?Look.Metal:Look.Dark;
        }
        private static void Add(Heap heap,CarModel.Part part,Vector3 at,bool turned)
        {
            int first=heap.V.Count;float s=turned?-1:1;
            for(int i=0;i<part.Vertices.Length;i++){var v=part.Vertices[i];var n=part.Normals[i];heap.V.Add(new Vector3(v.x*s,v.y,v.z*s)+at);heap.N.Add(new Vector3(n.x*s,n.y,n.z*s));}
            foreach(var g in part.Groups){var list=heap.I[(int)Of(g)];foreach(int i in g.Indices)list.Add(first+i);}
        }
        public static Vector3[] HubsOf(float track,float front,float rear,float radius)=>
            new[]{new Vector3(-track,radius,front),new Vector3(track,radius,front),new Vector3(-track,radius,rear),new Vector3(track,radius,rear)};
        // The player's car model, joined up; far ones get their wheels built in.
        public static TownCar From(CarModel model,Vector3[] hubs,float radius,float cell,bool wheels)
        {
            var heap=new Heap();Add(heap,model.Body,Vector3.zero,false);Add(heap,model.Glass,Vector3.zero,false);
            if(wheels)for(int i=0;i<4;i++)Add(heap,model.Wheel,hubs[i],i%2==1);
            var car=heap.Make(cell);car.Hubs=hubs;car.Radius=radius;return car;
        }
        public static TownCar WheelOf(CarModel model,float cell)
        {var heap=new Heap();Add(heap,model.Wheel,Vector3.zero,false);return heap.Make(cell);}
        // The plain saloon: its eight groups are paint, trim, dark, glass, chrome, tail, head and metal.
        public static TownCar From(Vector3[] vertices,int[][] groups,Vector3[] hubs,float radius)
        {
            float low=9;foreach(var v in vertices)low=Math.Min(low,v.y);
            var heap=new Heap();var looks=new[]{Look.Paint,Look.Dark,Look.Dark,Look.Glass,Look.Metal,Look.Tail,Look.Head,Look.Metal};
            for(int g=0;g<groups.Length;g++)for(int t=0;t<groups[g].Length;t+=3)
            {
                // Flat facets with a little rounding would need shared corners: keep the source corners.
                Vector3 a=vertices[groups[g][t]],b=vertices[groups[g][t+1]],c=vertices[groups[g][t+2]];var n=Vector3.Cross(b-a,c-a);if(n.sqrMagnitude<1e-12f)continue;n=n.normalized;
                int first=heap.V.Count;foreach(var p in new[]{a,b,c}){heap.V.Add(new Vector3(p.x,p.y-low+.17f,p.z));heap.N.Add(n);}
                var list=heap.I[(int)looks[Math.Min(g,7)]];list.Add(first);list.Add(first+1);list.Add(first+2);
            }
            Smooth(heap);var car=heap.Make(0);car.Hubs=hubs;car.Radius=radius;return car;
        }
        // Neighbouring facets that differ little share their normal.
        private static void Smooth(Heap heap)
        {
            var near=new Dictionary<(int,int,int),List<int>>();(int,int,int) Key(Vector3 v)=>((int)Math.Round(v.x*500),(int)Math.Round(v.y*500),(int)Math.Round(v.z*500));
            for(int i=0;i<heap.V.Count;i++){var k=Key(heap.V[i]);if(!near.TryGetValue(k,out var l))near.Add(k,l=new List<int>());l.Add(i);}
            var made=new Vector3[heap.V.Count];
            for(int i=0;i<made.Length;i++){var n=Vector3.zero;foreach(int j in near[Key(heap.V[i])])if(Vector3.Dot(heap.N[i],heap.N[j])>.75f)n+=heap.N[j];made[i]=n.normalized;}
            for(int i=0;i<made.Length;i++)heap.N[i]=made[i];
        }
        // A small delivery truck: cab over the front axle, open bed with cartons.
        public static TownCar Truck(bool wheels)
        {
            var heap=new Heap();MapBuilder paint=new MapBuilder(),dark=new MapBuilder(),glass=new MapBuilder(),head=new MapBuilder(),tail=new MapBuilder(),metal=new MapBuilder(),cargo=new MapBuilder();
            // Half width and front of the cab at each height.
            var y=new[]{.42f,.62f,.98f,1.12f,1.86f,1.98f};var w=new[]{.78f,.84f,.86f,.85f,.74f,.66f};var f=new[]{2.34f,2.43f,2.42f,2.36f,1.92f,1.74f};var r=new[]{.92f,.92f,.92f,.92f,.96f,1.06f};
            for(int k=0;k<5;k++)
            {
                Vector3 P(int l,int sx,bool front)=>new Vector3(sx*w[l],y[l],front?f[l]:r[l]);Vector3 Q(int l,int sx)=>new Vector3(sx*(w[l]-.13f),y[l],f[l]+.05f);
                bool window=k==3;
                (window?glass:paint).Quad(Q(k,-1),Q(k+1,-1),Q(k+1,1),Q(k,1),Vector3.forward);
                foreach(int s in new[]{-1,1})
                {
                    paint.Quad(P(k,s,true),P(k+1,s,true),Q(k+1,s),Q(k,s),new Vector3(s,0,1));
                    paint.Quad(P(k,s,false),P(k+1,s,false),P(k+1,s,true),P(k,s,true),new Vector3(s,.2f,0));
                    if(!window)continue;
                    Vector3 S(float v,float u){var a=P(3,s,false)+(P(3,s,true)-P(3,s,false))*u;var b=P(4,s,false)+(P(4,s,true)-P(4,s,false))*u;return a+(b-a)*v+new Vector3(s*.006f,0,0);}
                    glass.Quad(S(.10f,.12f),S(.90f,.12f),S(.90f,.90f),S(.10f,.86f),new Vector3(s,.2f,0));
                }
                paint.Quad(P(k,-1,false),P(k+1,-1,false),P(k+1,1,false),P(k,1,false),Vector3.back);
            }
            paint.Quad(new Vector3(-.66f,1.98f,1.06f),new Vector3(-.66f,1.98f,1.74f),new Vector3(.66f,1.98f,1.74f),new Vector3(.66f,1.98f,1.06f),Vector3.up);
            paint.Quad(new Vector3(-.53f,1.98f,1.79f),new Vector3(-.66f,1.98f,1.74f),new Vector3(.66f,1.98f,1.74f),new Vector3(.53f,1.98f,1.79f),Vector3.up);
            glass.Quad(new Vector3(-.5f,1.25f,.915f),new Vector3(-.5f,1.75f,.945f),new Vector3(.5f,1.75f,.945f),new Vector3(.5f,1.25f,.915f),Vector3.back);
            dark.Box(-.80f,.80f,.34f,.56f,2.28f,2.50f,true);dark.Box(-.42f,.42f,.72f,.84f,2.40f,2.50f);
            foreach(int s in new[]{-1,1})
            {
                float a=Math.Min(s*.50f,s*.74f),b=Math.Max(s*.50f,s*.74f);head.Box(a,b,.68f,.86f,2.36f,2.485f,true);
                tail.Box(Math.Min(s*.62f,s*.80f),Math.Max(s*.62f,s*.80f),.60f,.70f,-2.47f,-2.42f,true);
                dark.Box(Math.Min(s*.92f,s*1.02f),Math.Max(s*.92f,s*1.02f),1.18f,1.46f,2.10f,2.16f,true);dark.Rod(new Vector3(s*.80f,1.40f,2.08f),new Vector3(s*.94f,1.42f,2.12f),.015f,.015f,5);
                paint.Box(Math.Min(s*.83f,s*.87f),Math.Max(s*.83f,s*.87f),.78f,1.16f,-2.42f,.84f,true);
                dark.Box(Math.Min(s*.30f,s*.40f),Math.Max(s*.30f,s*.40f),.44f,.72f,-2.40f,1.9f,true);dark.Box(Math.Min(s*.70f,s*.82f),Math.Max(s*.70f,s*.82f),.34f,.60f,-.85f,.55f,true);
            }
            paint.Box(-.87f,.87f,.78f,1.16f,-2.45f,-2.41f,true);paint.Box(-.87f,.87f,.78f,1.55f,.82f,.86f,true);metal.Box(-.85f,.85f,.72f,.80f,-2.42f,.84f,true);
            dark.Box(-.75f,.75f,.42f,.58f,-2.46f,-2.36f,true);
            float[,] boxes={{-.75f,-.12f,-2.2f,-1.35f,.62f},{-.05f,.72f,-2.25f,-1.5f,.48f},{-.72f,.02f,-1.2f,-.3f,.75f},{.1f,.74f,-1.35f,-.55f,.6f},{-.6f,.5f,-.15f,.7f,.55f}};
            for(int i=0;i<5;i++)cargo.Box(boxes[i,0],boxes[i,1],.80f,.80f+boxes[i,4],boxes[i,2],boxes[i,3]);
            heap.Add(paint,Look.Paint);heap.Add(dark,Look.Dark);heap.Add(glass,Look.Glass);heap.Add(head,Look.Head);heap.Add(tail,Look.Tail);heap.Add(metal,Look.Metal);heap.Add(cargo,Look.Cargo);
            var hubs=HubsOf(.70f,1.62f,-1.35f,.32f);
            if(wheels)foreach(var h in hubs){var tire=new MapBuilder();tire.Rod(h-Vector3.right*.09f,h+Vector3.right*.09f,.32f,.32f,12);tire.Rod(h+Vector3.right*.09f,h-Vector3.right*.09f,.32f,.32f,12);heap.Add(tire,Look.Tire);}
            var car=heap.Make(0);car.Hubs=hubs;car.Radius=.32f;return car;
        }
        // Pushes the skin in where it was struck. At and push are in the car's frame.
        public static void Dent(Vector3[] vertices,Vector3 at,Vector3 push,float mass=1500)
        {
            float strength=push.magnitude/mass;if(strength<.15f)return;
            float depth=Math.Min(.42f,.035f*strength),wide=.55f+.09f*Math.Min(7,strength);var way=push.normalized;
            for(int i=0;i<vertices.Length;i++)
            {
                var d=vertices[i]-at;d.y*=.75f;float along=Vector3.Dot(d,way);var side=d-way*along;
                float q=side.sqrMagnitude/(wide*wide)+(along>0?along*along/(wide*wide*.7f):0);if(q>=1)continue;
                float k=(1-q)*(1-q);var p=vertices[i];
                float crumple=1+.35f*(float)(Math.Sin(p.x*23+p.y*17)*Math.Sin(p.z*19+p.y*29));
                vertices[i]=p+way*(depth*k*crumple);
            }
        }
    }
}
