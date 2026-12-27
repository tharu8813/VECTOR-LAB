using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace VectorLab.Research
{
    // Two faces that lie in one plane, look the same way and cover one another flicker: the depth of both is the same but for
    // rounding. Of such faces the smaller one, a sign or a frame, comes a hair forward from the larger one behind it.
    // Everything built with MapBuilder goes through here, so whoever draws a new house need not think of it.
    public static class FaceLayers
    {
        // Nearer than this and the picture cannot tell which is in front; that far apart they are set.
        public const float Least=.0009f,Apart=.0014f;
        private const float Cell=6,Thick=.02f,Slack=.002f;
        private struct Face
        {
            public int Of,First,U,V;public Vector3 N;public float Area,At,A0,A1,B0,B1;public bool Fixed;
            public float X0,Y0,X1,Y1,X2,Y2,X3,Y3;
            public float X(int i)=>i==0?X0:i==1?X1:i==2?X2:X3;
            public float Y(int i)=>i==0?Y0:i==1?Y1:i==2?Y2:Y3;
        }
        // One set of corners of one material.
        public readonly struct Set
        {
            public readonly List<Vector3> Points,Normals;public readonly List<int> Triangles;
            public Set(List<Vector3> points,List<Vector3> normals,List<int> triangles){Points=points;Normals=normals;Triangles=triangles;}
        }
        // Moves faces apart, or only counts those that lie in one another when it may move nothing.
        public static int Settle(IReadOnlyList<Set> sets,bool move=true,Action<int,int,Vector3,Vector3,float> found=null)
        {
            // Those that look different ways have nothing to do with one another: each way on a thread of its own.
            var parts=new List<Face>[sets.Count][];void Take(int s){Gather(sets[s],s,parts[s]=new List<Face>[6]);}
            bool much=sets.Count>8;if(much)Parallel.For(0,sets.Count,Take);else for(int s=0;s<sets.Count;s++)Take(s);
            var counts=new int[6];void Do(int way){int n=0;foreach(var p in parts)n+=p[way]?.Count??0;if(n<2)return;var faces=new Face[n];n=0;foreach(var p in parts)if(p[way]!=null){p[way].CopyTo(faces,n);n+=p[way].Count;}counts[way]=One(sets,faces,move,found);}
            if(much&&found==null)Parallel.For(0,6,Do);else for(int w=0;w<6;w++)Do(w);int all=0;foreach(int c in counts)all+=c;return all;
        }
        private static int One(IReadOnlyList<Set> sets,Face[] faces,bool move,Action<int,int,Vector3,Vector3,float> found)
        {
            // The largest first; of two alike the one drawn later comes in front.
            int n=faces.Length;var order=new int[n];for(int i=0;i<n;i++)order[i]=i;
            var key=new Rank[n];for(int i=0;i<n;i++)key[i]=new Rank{Size=-(long)Math.Round((faces[i].Fixed?1e8:Math.Min(9e7,faces[i].Area))*1e5),Number=i};Array.Sort(key,order);
            int bits=10;while(1<<bits<n*2)bits++;int mask=(1<<bits)-1;var heads=new int[mask+1];var next=new int[n*2+16];var who=new int[n*2+16];var place=new long[n*2+16];int used=1;
            var offset=new float[n];var at=new float[n];var seen=new int[n];var near=new int[64];int count=0,round=0;
            static long Key(int d,int a,int b)=>((long)(d&0x3fffff)<<42)|((long)(a&0x1fffff)<<21)|(long)(b&0x1fffff);
            int Slot(long k){ulong h=(ulong)k*0x9E3779B97F4A7C15UL;return(int)(h>>(64-bits));}
            foreach(int id in order)
            {
                ref var f=ref faces[id];at[id]=f.At;int close=0;round++;
                int a0=(int)Math.Floor(f.A0/Cell),a1=(int)Math.Floor(f.A1/Cell),b0=(int)Math.Floor(f.B0/Cell),b1=(int)Math.Floor(f.B1/Cell);
                int d0=(int)Math.Floor((f.At-.012f)/Thick),d1=(int)Math.Floor((f.At+.012f)/Thick);
                for(int d=d0;d<=d1;d++)for(int a=a0;a<=a1;a++)for(int b=b0;b<=b1;b++)
                {
                    long k=Key(d,a,b);for(int e=heads[Slot(k)];e!=0;e=next[e])
                    {
                        int o=who[e];if(place[e]!=k||seen[o]==round)continue;seen[o]=round;ref var g=ref faces[o];if(Math.Abs(at[o]-f.At)>.012f||Vector3.Dot(f.N,g.N)<.9999995f||!Cover(f,g))continue;if(close==near.Length)Array.Resize(ref near,close*2);offset[o]=at[o];
                        // Compare rotated walls in the local frame. Tiny normal errors times
                        // a kilometre of world position can exceed the entire layer spacing.
                        if(f.N[f.U]!=0||f.N[f.V]!=0)
                            offset[o]=f.At+Vector3.Dot(sets[g.Of].Points[g.First]-sets[f.Of].Points[f.First],f.N)+(move?0:at[o]-g.At);
                        near[close++]=o;
                    }
                }
                bool hit=false;for(int turn=0;turn<12&&close>0;turn++)
                {
                    int by=-1;float to=at[id];for(int i=0;i<close;i++){int o=near[i];if(Math.Abs(offset[o]-at[id])<Least){by=o;to=Math.Max(to,offset[o]+Apart);}}
                    if(by<0)break;if(!hit){hit=true;count++;found?.Invoke(f.Of,faces[by].Of,Middle(sets[f.Of],f.First),f.N,f.Area);}if(!move||f.Fixed)break;at[id]=to;
                }
                if(at[id]!=f.At){var by=f.N*(at[id]-f.At);var points=sets[f.Of].Points;for(int i=0;i<4;i++)points[f.First+i]+=by;}
                int layer=(int)Math.Floor(at[id]/Thick);for(int a=a0;a<=a1;a++)for(int b=b0;b<=b1;b++)
                {
                    if(used==who.Length){int more=used*2;Array.Resize(ref who,more);Array.Resize(ref next,more);Array.Resize(ref place,more);}
                    long k=Key(layer,a,b);int s=Slot(k);who[used]=id;place[used]=k;next[used]=heads[s];heads[s]=used++;
                }
            }
            return count;
        }
        private struct Rank:IComparable<Rank>{public long Size;public int Number;public int CompareTo(Rank o){int c=Size.CompareTo(o.Size);return c!=0?c:Number.CompareTo(o.Number);}}
        private static Vector3 Middle(Set s,int first)=>(s.Points[first]+s.Points[first+1]+s.Points[first+2]+s.Points[first+3])*.25f;
        // The main way a face looks: coarse, for the grid only.
        private static int Way(Vector3 n){int axis=Axis(n);return axis*2+(n[axis]>0?1:0);}
        // A little against ties, so that two alike never choose differently.
        private static int Axis(Vector3 n){float x=Math.Abs(n.x)+.003f,y=Math.Abs(n.y)+.006f,z=Math.Abs(n.z);return y>=x&&y>=z?1:x>=z?0:2;}
        // Flat pieces with four corners of their own, as MapBuilder lays them down.
        private static void Gather(Set s,int of,List<Face>[] faces)
        {
            var t=s.Triangles;var p=s.Points;for(int i=0;i+5<t.Count;i+=3)
            {
                int f=t[i];if(t[i+3]!=f||t[i+1]==f||t[i+2]==f)continue;int lo=Math.Min(Math.Min(f,t[i+1]),Math.Min(t[i+2],Math.Min(t[i+4],t[i+5])));if(lo!=f)continue;
                bool own=t[i+1]==f+1&&t[i+2]==f+2&&t[i+4]==f+2&&t[i+5]==f+3||t[i+1]==f+2&&t[i+2]==f+1&&t[i+4]==f+3&&t[i+5]==f+2;if(!own)continue;
                Vector3 a=p[f],b=p[t[i+1]],c=p[t[i+2]];var n1=Vector3.Cross(b-a,c-a);var n2=Vector3.Cross(p[t[i+4]]-a,p[t[i+5]]-a);var n=n1+n2;float area=Length(n);if(area<2e-5f)continue;n*=1/area;
                i+=3;if(Math.Abs(Vector3.Dot(p[f+1]-a,n))+Math.Abs(Vector3.Dot(p[f+2]-a,n))+Math.Abs(Vector3.Dot(p[f+3]-a,n))>2e-4f+1e-6f*(Math.Abs(a.x)+Math.Abs(a.z)))continue;
                int axis=Axis(n),u=(axis+1)%3,v=(axis+2)%3;var q=new Face{Of=of,First=f,U=u,V=v,N=n,Area=area*.5f,At=Vector3.Dot(a,n),Fixed=Vector3.Dot(s.Normals[f],n)<.9999f||Vector3.Dot(s.Normals[f+2],n)<.9999f};
                q.X0=p[f][u];q.Y0=p[f][v];q.X1=p[f+1][u];q.Y1=p[f+1][v];q.X2=p[f+2][u];q.Y2=p[f+2][v];q.X3=p[f+3][u];q.Y3=p[f+3][v];
                q.A0=Math.Min(Math.Min(q.X0,q.X1),Math.Min(q.X2,q.X3));q.A1=Math.Max(Math.Max(q.X0,q.X1),Math.Max(q.X2,q.X3));q.B0=Math.Min(Math.Min(q.Y0,q.Y1),Math.Min(q.Y2,q.Y3));q.B1=Math.Max(Math.Max(q.Y0,q.Y1),Math.Max(q.Y2,q.Y3));(faces[Way(n)]??=new List<Face>()).Add(q);
            }
        }
        private static float Length(Vector3 v)=>(float)Math.Sqrt((double)v.x*v.x+(double)v.y*v.y+(double)v.z*v.z);
        // Whether two of one plane share more than an edge.
        private static bool Cover(in Face f,in Face g)
        {
            if(Math.Min(f.A1,g.A1)-Math.Max(f.A0,g.A0)<Slack||Math.Min(f.B1,g.B1)-Math.Max(f.B0,g.B0)<Slack)return false;return !Parted(f,g)&&!Parted(g,f);
        }
        private static bool Parted(in Face f,in Face g)
        {
            for(int i=0;i<4;i++)
            {
                int k=(i+1)%4;float ex=f.X(k)-f.X(i),ey=f.Y(k)-f.Y(i),l=(float)Math.Sqrt(ex*ex+ey*ey);if(l<1e-4f)continue;float nx=-ey/l,ny=ex/l,lo=1e9f,hi=-1e9f,Lo=1e9f,Hi=-1e9f;
                for(int c=0;c<4;c++){float p=f.X(c)*nx+f.Y(c)*ny,q=g.X(c)*nx+g.Y(c)*ny;lo=Math.Min(lo,p);hi=Math.Max(hi,p);Lo=Math.Min(Lo,q);Hi=Math.Max(Hi,q);}
                if(Math.Min(hi,Hi)-Math.Max(lo,Lo)<Slack)return true;
            }
            return false;
        }
    }
}
