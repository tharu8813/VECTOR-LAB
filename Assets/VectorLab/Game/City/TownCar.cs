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
        // Places in the picture, for those that have one.
        public float[] U,V;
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
            public readonly List<float> Us=new List<float>(),Vs=new List<float>();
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
                if(cell<=0){car.Vertices=V.ToArray();car.Normals=N.ToArray();for(int k=0;k<Looks;k++)car.Indices[k]=I[k].ToArray();if(Us.Count==V.Count){car.U=Us.ToArray();car.V=Vs.ToArray();}return car;}
                var known=new Dictionary<(int,int,int,int),int>();var at=new int[V.Count];var sum=new List<Vector3>();var way=new List<Vector3>();var count=new List<int>();var first=new List<int>();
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
                        if(!known.TryGetValue(key,out int j)){j=sum.Count;known.Add(key,j);sum.Add(Vector3.zero);way.Add(Vector3.zero);count.Add(0);first.Add(i);}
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
                if(Us.Count==V.Count){car.U=new float[sum.Count];car.V=new float[sum.Count];for(int i=0;i<sum.Count;i++){car.U[i]=Us[first[i]];car.V[i]=Vs[first[i]];}}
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
        // A vehicle of the fleet with its wheels built in, or any shape joined up by itself.
        public static TownCar Join(TownCar body,TownCar wheel,float cell)
        {
            var heap=new Heap();
            void Add(TownCar part,Vector3 at,float s)
            {
                int start=heap.V.Count;for(int i=0;i<part.Vertices.Length;i++){var v=part.Vertices[i];var n=part.Normals[i];heap.V.Add(new Vector3(v.x*s,v.y,v.z*s)+at);heap.N.Add(new Vector3(n.x*s,n.y,n.z*s));heap.Us.Add(part.U[i]);heap.Vs.Add(part.V[i]);}
                for(int k=0;k<Looks;k++)foreach(int i in part.Indices[k])heap.I[k].Add(start+i);
            }
            Add(body,Vector3.zero,1);if(wheel!=null)for(int i=0;i<4;i++)Add(wheel,body.Hubs[i],i%2==1?-1:1);
            var car=heap.Make(cell);car.Hubs=body.Hubs;car.Radius=body.Radius;return car;
        }
        // The amber glass of the four corners, left front, left rear, right front, right rear: the outer part of the lamps there.
        public static SpatialDrivingRoadPreset.SurfaceMesh[] Ambers(TownCar shape)
        {
            var list=new SpatialDrivingRoadPreset.SurfaceMesh[4];float length=.1f;foreach(var v in shape.Vertices)length=Math.Max(length,Math.Abs(v.z));
            for(int k=0;k<4;k++)
            {
                float side=k<2?-1:1,end=k%2==0?1:-1;var b=new MapBuilder();
                foreach(int look in new[]{(int)Look.Cargo,(int)(end>0?Look.Head:Look.Tail)})
                {
                    if(b.Triangles>0)break;var all=shape.Indices[look];float outer=0;var mids=new List<(int T,float X)>();
                    for(int t=0;t<all.Length;t+=3){var m=(shape.Vertices[all[t]]+shape.Vertices[all[t+1]]+shape.Vertices[all[t+2]])*(1/3f);if(m.x*side<.35f||m.z*end<length*.55f)continue;mids.Add((t,m.x*side));outer=Math.Max(outer,m.x*side);}
                    foreach(var (t,x) in mids)
                    {
                        if(x<outer-.15f)continue;Vector3 Out(int i)=>shape.Vertices[i]+shape.Normals[i]*.006f;b.Quad(Out(all[t]),Out(all[t+1]),Out(all[t+2]),Out(all[t+2]),shape.Normals[all[t]]);
                    }
                }
                list[k]=b.ToMesh();
            }
            return list;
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
