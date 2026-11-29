using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Cosmetic thin sheet edges only. A cut is an originally two-sided
    // manifold edge with exactly one retained incident triangle.
    public sealed class RefinedCutSurface
    {
        public const float Thickness=.002f;
        private readonly int vertexCount;
        private readonly int[][] original;
        private readonly bool[] retained;
        private readonly List<Edge> edges=new List<Edge>();
        private sealed class Edge
        {
            public int Count,First,Second;
            public int A,B,C,D,E,F;
            public int WeldA,WeldB;
            public bool Opposite;
        }
        public int CutEdges { get; private set; }
        public List<Vector3> Vertices { get; }=new List<Vector3>();
        public List<int> Indices { get; }=new List<int>();
        public RefinedCutSurface(Vector3[] rest,int[][] groups)
        {
            if(rest==null||rest.Length==0||groups==null||groups.Length==0)throw new ArgumentException("Invalid cut source");
            vertexCount=rest.Length;
            original=new int[groups.Length][];
            var weld=new Dictionary<Vector3,int>();
            var ids=new int[rest.Length];
            for(int i=0;i<rest.Length;i++)
            {
                if(!Finite(rest[i]))throw new ArgumentException("Nonfinite rest vertex");
                if(!weld.TryGetValue(rest[i],out int id)){id=weld.Count;weld.Add(rest[i],id);}
                ids[i]=id;
            }
            var lookup=new Dictionary<(int,int),Edge>();
            int triangle=0;
            for(int g=0;g<groups.Length;g++)
            {
                if(groups[g]==null||groups[g].Length%3!=0)throw new ArgumentException("Invalid cut indices");
                original[g]=(int[])groups[g].Clone();
                for(int i=0;i<original[g].Length;i+=3,triangle++)
                {
                    int a=original[g][i],b=original[g][i+1],c=original[g][i+2];
                    if(a<0||b<0||c<0||a>=vertexCount||b>=vertexCount||c>=vertexCount)throw new ArgumentException("Invalid cut index");
                    if(ids[a]==ids[b]||ids[b]==ids[c]||ids[c]==ids[a])continue;
                    Add(a,b,c,triangle);Add(b,c,a,triangle);Add(c,a,b,triangle);
                }
            }
            retained=new bool[triangle];
            void Add(int a,int b,int c,int t)
            {
                int wa=ids[a],wb=ids[b];
                var key=(Math.Min(wa,wb),Math.Max(wa,wb));
                if(!lookup.TryGetValue(key,out var edge))
                {
                    edge=new Edge{First=t,A=a,B=b,C=c,WeldA=wa,WeldB=wb};
                    lookup.Add(key,edge);edges.Add(edge);
                }
                else if(edge.Count==1)
                {
                    edge.Second=t;edge.D=a;edge.E=b;edge.F=c;
                    edge.Opposite=edge.WeldA==wb&&edge.WeldB==wa;
                }
                edge.Count++;
            }
        }
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        private static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        // Active groups must be ordered subsequences of the original groups.
        public void Refresh(Vector3[] pose,int[][] active,int[] counts)
        {
            CutEdges=0;Vertices.Clear();Indices.Clear();
            if(pose==null||pose.Length!=vertexCount||active==null||counts==null||
                active.Length!=original.Length||counts.Length!=original.Length)throw new ArgumentException("Invalid cut pose");
            for(int i=0;i<pose.Length;i++)if(!Finite(pose[i]))throw new ArgumentException("Nonfinite cut pose");
            int t=0;
            for(int g=0;g<original.Length;g++)
            {
                int count=counts[g],cursor=0;
                if(active[g]==null||count<0||count%3!=0||count>active[g].Length||count>original[g].Length)
                    throw new ArgumentException("Invalid retained indices");
                for(int i=0;i<original[g].Length;i+=3,t++)
                {
                    bool keep=cursor<count&&original[g][i]==active[g][cursor]&&
                        original[g][i+1]==active[g][cursor+1]&&original[g][i+2]==active[g][cursor+2];
                    retained[t]=keep;if(keep)cursor+=3;
                }
                if(cursor!=count)throw new ArgumentException("Retained triangles must preserve source order");
            }
            foreach(var edge in edges)
            {
                if(edge.Count!=2||!edge.Opposite||retained[edge.First]==retained[edge.Second])continue;
                bool first=retained[edge.First];
                var a=pose[first?edge.A:edge.D];var b=pose[first?edge.B:edge.E];var c=pose[first?edge.C:edge.F];
                var n=Vector3.Cross(b-a,c-a);
                if(!Finite(n)||n.sqrMagnitude<1e-12f||(b-a).sqrMagnitude<1e-12f)continue;
                var inward=-n.normalized*Thickness;
                if(inward.sqrMagnitude<Thickness*Thickness*.5f)continue;
                int start=Vertices.Count;
                // Separate vertices on reverse side avoid cancelling normals.
                for(int side=0;side<2;side++){Vertices.Add(a);Vertices.Add(b);Vertices.Add(b+inward);Vertices.Add(a+inward);}
                Indices.Add(start);Indices.Add(start+1);Indices.Add(start+2);
                Indices.Add(start);Indices.Add(start+2);Indices.Add(start+3);
                Indices.Add(start+4);Indices.Add(start+6);Indices.Add(start+5);
                Indices.Add(start+4);Indices.Add(start+7);Indices.Add(start+6);
                CutEdges++;
            }
        }
    }
}
