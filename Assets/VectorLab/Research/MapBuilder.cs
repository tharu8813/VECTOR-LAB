using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Collects simple solids of one material into one mesh.
    public sealed class MapBuilder
    {
        private readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>(),uv=new List<Vector3>();
        private readonly List<int> triangles=new List<int>();
        public int Triangles=>triangles.Count/3+(shapes?.Triangles??0);
        public int Corners=>vertices.Count+(shapes?.Corners??0);
        // Finished shapes with pictures and light of their own. Nothing lies in one plane in them, so they are kept apart until the end.
        private MapBuilder shapes;
        public void Shape(Vector3[] v,Vector3[] n,Vector3[] u,ushort[] t)
        {shapes??=new MapBuilder();int first=shapes.vertices.Count;shapes.vertices.AddRange(v);shapes.normals.AddRange(n);shapes.uv.AddRange(u);foreach(int i in t)shapes.triangles.Add(first+i);}
        // A figure turned round the vertical and made larger; its pictures lie on it from the side.
        public void Figure(SpatialCitySculpture.Skin skin,Vector3 at,float turn,float size)
        {
            shapes??=new MapBuilder();int first=shapes.vertices.Count;float c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);Vector3 Turned(Vector3 p)=>new Vector3(p.x*c+p.z*s,p.y,-p.x*s+p.z*c);
            for(int i=0;i<skin.Vertices.Length;i++){var p=at+Turned(skin.Vertices[i])*size;shapes.vertices.Add(p);shapes.normals.Add(Turned(skin.Normals[i]));shapes.uv.Add(new Vector3(p.x*.8f+p.z*.6f,p.y,0));}foreach(int i in skin.Triangles)shapes.triangles.Add(first+i);
        }
        // A bent sheet with pictures of its own, shaded smoothly and seen from one side.
        public void Sheet(Vector3[,] p,Vector3 outward,Func<int,int,Vector3> picture)
        {
            shapes??=new MapBuilder();int first=shapes.vertices.Count,from=shapes.triangles.Count;shapes.Sheet(p,outward);int cols=p.GetLength(1);for(int i=0;i<p.GetLength(0);i++)for(int k=0;k<cols;k++)shapes.uv[first+i*cols+k]=picture(i,k);
            // In a sharp crease the shading at a corner may lean away from a face beside it: there the face has a corner of its own.
            for(int c=from;c<shapes.triangles.Count;c+=3)
            {
                Vector3 V(int q)=>shapes.vertices[shapes.triangles[c+q]];var face=Vector3.Cross(V(1)-V(0),V(2)-V(0));if(face.sqrMagnitude<1e-16f)continue;
                for(int q=c;q<c+3;q++){int at=shapes.triangles[q];if(Vector3.Dot(face,shapes.normals[at])>=0)continue;shapes.vertices.Add(shapes.vertices[at]);shapes.normals.Add(face.normalized);shapes.uv.Add(shapes.uv[at]);shapes.triangles[q]=shapes.vertices.Count-1;}
            }
        }
        // All of the other one behind what is here already.
        public void Append(MapBuilder other)
        {
            int first=vertices.Count;vertices.AddRange(other.vertices);normals.AddRange(other.normals);uv.AddRange(other.uv);
            foreach(int corner in other.triangles)triangles.Add(first+corner);if(other.shapes!=null)(shapes??=new MapBuilder()).Append(other.shapes);
        }
        // The same with picture coordinates of its own for every corner.
        public void Append(MapBuilder other,Func<Vector3,Vector3,Vector3> mark)
        {
            int first=vertices.Count;Append(other);for(int i=first;i<vertices.Count;i++)uv[i]=mark(vertices[i],normals[i]);
        }
        // Faces in one plane are set apart once, here or together with those of other materials.
        private int settled;
        private FaceLayers.Set Faces=>new FaceLayers.Set(vertices,normals,triangles);
        public static int Settle(IReadOnlyList<MapBuilder> together)
        {
            var sets=new FaceLayers.Set[together.Count];for(int i=0;i<sets.Length;i++)sets[i]=together[i].Faces;int moved=FaceLayers.Settle(sets);foreach(var b in together)b.settled=b.vertices.Count;return moved;
        }
        internal void Settled()=>settled=vertices.Count;
        public SpatialDrivingRoadPreset.SurfaceMesh ToMesh()
        {
            if(settled!=vertices.Count){FaceLayers.Settle(new[]{Faces});settled=vertices.Count;}
            if(shapes!=null){var all=new MapBuilder();all.vertices.AddRange(vertices);all.normals.AddRange(normals);all.uv.AddRange(uv);all.triangles.AddRange(triangles);all.Append(shapes);all.settled=all.vertices.Count;return all.ToMesh();}
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>(),uv.ToArray());
        }
        // Corners in order around the face; turned over when they face away from "outward".
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Vector3 ua,Vector3 ub,Vector3 uc,Vector3 ud)
        {
            var n=Vector3.Cross(b-a,c-a)+Vector3.Cross(c-a,d-a);
            if(n.sqrMagnitude<1e-10f)return;
            if(Vector3.Dot(n,outward)<0){(b,d)=(d,b);(ub,ud)=(ud,ub);n=-n;}
            n=n.normalized;int first=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);uv.Add(ua);uv.Add(ub);uv.Add(uc);uv.Add(ud);
            for(int i=0;i<4;i++)normals.Add(n);
            triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
        }
        // Picture coordinates in metres.
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward)
        {
            var n=Vector3.Cross(b-a,c-a)+Vector3.Cross(c-a,d-a);n=n.normalized;
            Quad(a,b,c,d,outward,MapMesh.Project(a,n),MapMesh.Project(b,n),MapMesh.Project(c,n),MapMesh.Project(d,n));
        }
        // A piece of open ground, shaded smoothly; pictures lie on it from above, in metres.
        public void Smooth(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 na,Vector3 nb,Vector3 nc,Vector3 nd)
        {
            int first=vertices.Count;foreach(var p in new[]{a,b,c,d}){vertices.Add(p);uv.Add(new Vector3(p.x,p.z,0));}
            normals.Add(na);normals.Add(nb);normals.Add(nc);normals.Add(nd);
            bool flip=Vector3.Dot(Vector3.Cross(b-a,c-a),na)<0;
            triangles.AddRange(flip?new[]{first,first+2,first+1,first,first+3,first+2}:new[]{first,first+1,first+2,first,first+2,first+3});
        }
        // An upright strip below an edge of the ground, facing that way but lit like the ground: it closes the gaps between finer and coarser squares.
        public void Hem(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 way,Vector3 na,Vector3 nb)
        {
            int first=vertices.Count;foreach(var p in new[]{a,b,c,d}){vertices.Add(p);uv.Add(new Vector3(p.x,p.z,0));}Vector3 Seen(Vector3 n)=>n-way*Math.Min(0,Vector3.Dot(n,way));na=Seen(na);nb=Seen(nb);normals.Add(na);normals.Add(nb);normals.Add(nb);normals.Add(na);
            bool flip=Vector3.Dot(Vector3.Cross(b-a,c-a),way)<0;triangles.AddRange(flip?new[]{first,first+2,first+1,first,first+3,first+2}:new[]{first,first+1,first+2,first,first+2,first+3});
        }
        // A bent sheet over a grid of points, shaded smoothly and seen from one side; pictures in metres along it.
        public void Sheet(Vector3[,] p,Vector3 outward)
        {
            int rows=p.GetLength(0),cols=p.GetLength(1),first=vertices.Count;var sum=new Vector3[rows,cols];
            for(int i=0;i+1<rows;i++)for(int k=0;k+1<cols;k++)
            {
                var n=Vector3.Cross(p[i+1,k+1]-p[i,k],p[i+1,k]-p[i,k+1]);
                sum[i,k]+=n;sum[i+1,k]+=n;sum[i,k+1]+=n;sum[i+1,k+1]+=n;
            }
            var all=Vector3.zero;foreach(var n in sum)all+=n;bool flip=Vector3.Dot(all,outward)<0;float along=0;
            for(int i=0;i<rows;i++)
            {
                if(i>0)along+=(p[i,cols/2]-p[i-1,cols/2]).magnitude;float across=0;
                for(int k=0;k<cols;k++){if(k>0)across+=(p[i,k]-p[i,k-1]).magnitude;vertices.Add(p[i,k]);uv.Add(new Vector3(along,across,0));normals.Add((flip?-sum[i,k]:sum[i,k]).normalized);}
            }
            for(int i=0;i+1<rows;i++)for(int k=0;k+1<cols;k++)
            {int a=first+i*cols+k,b=a+1,c=a+cols,d=c+1;triangles.AddRange(flip?new[]{a,d,b,a,c,d}:new[]{a,b,d,a,d,c});}
        }
        // A skin round rows of rings, shaded smoothly; every ring closes. Pictures in metres along and round it.
        public void Loft(Vector3[,] p)
        {
            int rows=p.GetLength(0),cols=p.GetLength(1),first=vertices.Count;var sum=new Vector3[rows,cols];float outward=0;
            for(int i=0;i+1<rows;i++)
            {
                var middle=Vector3.zero;for(int k=0;k<cols;k++)middle+=p[i,k]+p[i+1,k];middle*=1f/(2*cols);
                for(int k=0;k<cols;k++)
                {
                    int q=(k+1)%cols;var n=Vector3.Cross(p[i+1,q]-p[i,k],p[i+1,k]-p[i,q]);outward+=Vector3.Dot(n,p[i,k]-middle);
                    sum[i,k]+=n;sum[i+1,k]+=n;sum[i,q]+=n;sum[i+1,q]+=n;
                }
            }
            bool flip=outward<0;float along=0;
            for(int i=0;i<rows;i++)
            {
                if(i>0)along+=(p[i,0]-p[i-1,0]).magnitude;float across=0;
                for(int k=0;k<=cols;k++){int q=k%cols;if(k>0)across+=(p[i,q]-p[i,k-1]).magnitude;vertices.Add(p[i,q]);uv.Add(new Vector3(along,across,0));var n=flip?-sum[i,q]:sum[i,q];normals.Add(n*(1/Math.Max(1e-20f,(float)Math.Sqrt((double)n.x*n.x+(double)n.y*n.y+(double)n.z*n.z))));}
            }
            for(int i=0;i+1<rows;i++)for(int k=0;k<cols;k++)
            {int a=first+i*(cols+1)+k,b=a+1,c=a+cols+1,d=c+1;triangles.AddRange(flip?new[]{a,d,b,a,c,d}:new[]{a,b,d,a,d,c});}
        }
        // A finished shape with its own pictures, its front turned the level way "way".
        public void Thing(Vector3[] v,Vector3[] n,float[] u,float[] w,int[] t,Vector3 at,Vector3 way)
        {
            int first=vertices.Count;var right=Vector3.Cross(Vector3.up,way);Vector3 Turned(Vector3 p)=>right*p.x+Vector3.up*p.y+way*p.z;
            for(int i=0;i<v.Length;i++){vertices.Add(at+Turned(v[i]));normals.Add(Turned(n[i]).normalized);uv.Add(new Vector3(u[i],w[i],0));}
            foreach(int i in t)triangles.Add(first+i);
        }
        // An upright picture lit from above from every side, like the trees it shows.
        public void Card(Vector3 a,Vector3 b,float highA,float highB,float u0,float u1,Vector3? slopeA=null,Vector3? slopeB=null)
        {
            int first=vertices.Count;vertices.Add(a);vertices.Add(a+Vector3.up*highA);vertices.Add(b+Vector3.up*highB);vertices.Add(b);
            for(int i=0;i<4;i++)normals.Add((i<2?slopeA:slopeB)??Vector3.up);uv.Add(new Vector3(u0,0,0));uv.Add(new Vector3(u0,1,0));uv.Add(new Vector3(u1,1,0));uv.Add(new Vector3(u1,0,0));
            triangles.AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
        }
        // Sides: 0 -x, 1 +x, 2 -z, 3 +z. Along runs in +z or +x.
        public static Vector3 Normal(int side)=>side==0?Vector3.left:side==1?Vector3.right:side==2?Vector3.back:Vector3.forward;
        private static Vector3 At(int side,float plane,float along,float y)=>side<2?new Vector3(plane,y,along):new Vector3(along,y,plane);
        public void Wall(int side,float plane,float a0,float a1,float y0,float y1,float u0,float u1,float v0,float v1)=>
            Quad(At(side,plane,a0,y0),At(side,plane,a0,y1),At(side,plane,a1,y1),At(side,plane,a1,y0),Normal(side),
                new Vector3(u0,v0,0),new Vector3(u0,v1,0),new Vector3(u1,v1,0),new Vector3(u1,v0,0));
        // A picture that must read from left to right for somebody standing in front of it.
        public void Picture(int side,float plane,float a0,float a1,float y0,float y1,float u0,float u1,float v0,float v1)
        {if(side==0||side==3)(u0,u1)=(u1,u0);Wall(side,plane,a0,a1,y0,y1,u0,u1,v0,v1);}
        public void Box(float x0,float x1,float y0,float y1,float z0,float z1,bool bottom=false)
        {
            Vector3 V(int x,int y,int z)=>new Vector3(x==0?x0:x1,y==0?y0:y1,z==0?z0:z1);
            Quad(V(0,1,0),V(0,1,1),V(1,1,1),V(1,1,0),Vector3.up);if(bottom)Quad(V(0,0,0),V(0,0,1),V(1,0,1),V(1,0,0),Vector3.down);
            Quad(V(0,0,0),V(0,1,0),V(1,1,0),V(1,0,0),Vector3.back);Quad(V(0,0,1),V(0,1,1),V(1,1,1),V(1,0,1),Vector3.forward);
            Quad(V(0,0,0),V(0,1,0),V(0,1,1),V(0,0,1),Vector3.left);Quad(V(1,0,0),V(1,1,0),V(1,1,1),V(1,0,1),Vector3.right);
        }
        // Along a wall: from "from" to "to" metres in front of it.
        public void Ledge(int side,float plane,float a0,float a1,float y0,float y1,float from,float to,bool bottom=true)
        {
            float s=side%2==0?-1:1,p=plane+s*from,q=plane+s*to;if(p>q)(p,q)=(q,p);
            if(side<2)Box(p,q,y0,y1,a0,a1,bottom);else Box(a0,a1,y0,y1,p,q,bottom);
        }
        // Round pole or arm between two points, smooth across.
        public void Rod(Vector3 a,Vector3 b,float ra,float rb,int sides=8,bool cap=true)
        {
            var d=(b-a).normalized;var x=Vector3.Cross(d,Math.Abs(d.y)<.9f?Vector3.up:Vector3.right).normalized;var z=Vector3.Cross(x,d);
            int first=vertices.Count;float length=(b-a).magnitude;
            for(int i=0;i<=sides;i++)
            {
                double t=2*Math.PI*i/sides;var n=x*(float)Math.Cos(t)+z*(float)Math.Sin(t);
                vertices.Add(a+n*ra);vertices.Add(b+n*rb);normals.Add(n);normals.Add(n);
                uv.Add(new Vector3(i*ra*.8f,0,0));uv.Add(new Vector3(i*ra*.8f,length,0));
            }
            for(int i=0;i<sides;i++)
            {
                int k=first+2*i;var n=normals[k]+normals[k+2];bool flip=Vector3.Dot(Vector3.Cross(vertices[k+1]-vertices[k],vertices[k+3]-vertices[k]),n)<0;
                triangles.AddRange(flip?new[]{k,k+3,k+1,k,k+2,k+3}:new[]{k,k+1,k+3,k,k+3,k+2});
            }
            if(!cap)return;
            int middle=vertices.Count;vertices.Add(b);normals.Add(d);uv.Add(Vector3.zero);
            for(int i=0;i<=sides;i++){vertices.Add(vertices[first+2*i+1]);normals.Add(d);uv.Add(new Vector3(.1f,.1f,0));}
            for(int i=0;i<sides;i++)
            {
                int p=middle+1+i,q=p+1;bool flip=Vector3.Dot(Vector3.Cross(vertices[p]-b,vertices[q]-b),d)<0;
                triangles.Add(middle);triangles.Add(flip?q:p);triangles.Add(flip?p:q);
            }
        }
        // A flat round lamp facing along "way".
        public void Disc(Vector3 center,Vector3 way,float radius,int sides=14)
        {
            var x=Vector3.Cross(Vector3.up,way).normalized;int middle=vertices.Count;
            vertices.Add(center);normals.Add(way);uv.Add(new Vector3(.5f,.5f,0));
            for(int i=0;i<sides;i++)
            {
                double t=2*Math.PI*i/sides;float c=(float)Math.Cos(t),s=(float)Math.Sin(t);
                vertices.Add(center+(x*c+Vector3.up*s)*radius);normals.Add(way);uv.Add(new Vector3(.5f+.5f*c,.5f+.5f*s,0));
            }
            for(int i=0;i<sides;i++)
            {
                int p=middle+1+i,q=middle+1+(i+1)%sides;bool flip=Vector3.Dot(Vector3.Cross(vertices[p]-center,vertices[q]-center),way)<0;
                triangles.Add(middle);triangles.Add(flip?q:p);triangles.Add(flip?p:q);
            }
        }
        // A flat board with any number of corners and a round cut out of a picture on it.
        public void Plate(Vector3 center,Vector3 way,Vector3 right,float radius,int corners,double turn,float u,float v,float part)
        {
            int middle=vertices.Count;vertices.Add(center);normals.Add(way);uv.Add(new Vector3(u,v,0));
            for(int i=0;i<corners;i++)
            {
                double t=turn+2*Math.PI*i/corners;float c=(float)Math.Cos(t),s=(float)Math.Sin(t);
                vertices.Add(center+(right*c+Vector3.up*s)*radius);normals.Add(way);uv.Add(new Vector3(u+part*c,v+part*s,0));
            }
            for(int i=0;i<corners;i++)
            {
                int p=middle+1+i,q=middle+1+(i+1)%corners;bool flip=Vector3.Dot(Vector3.Cross(vertices[p]-center,vertices[q]-center),way)<0;
                triangles.Add(middle);triangles.Add(flip?q:p);triangles.Add(flip?p:q);
            }
        }
        // A flat spray of leaves that grows from "root" along "way"; its tip hangs or stands by "bend" of its length. Seen from both sides.
        public void Spray(Vector3 root,Vector3 way,Vector3 across,float size,float u,float v,float part,Vector3 light,Vector3 face,float bend)
        {
            int first=vertices.Count;var half=across*(size*.5f);const float rim=.003f;
            for(int i=0;i<3;i++)
            {
                float t=i*.5f;var at=root+way*(size*t)-face*(bend*size*t*t);
                foreach(int s in new[]{-1,1}){vertices.Add(at+half*s);normals.Add((light+across*(s*.22f)+way*((t-.5f)*.3f)).normalized);uv.Add(new Vector3(u+(s<0?rim:part-rim),v+rim+(part-2*rim)*t,0));}
            }
            for(int i=0;i<2;i++){int a=first+2*i;triangles.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}
        }
        // A few leaves in a crack.
        public void Weed(Vector3 foot,float size,Func<float> next)
        {
            for(int i=0;i<3;i++){float a=i*2.1f+next();var way=new Vector3((float)Math.Cos(a)*.7f,.75f,(float)Math.Sin(a)*.7f).normalized;var across=Vector3.Cross(way,Vector3.up).normalized;var face=Vector3.Cross(across,way).normalized;if(face.y<0)face=face*-1;Spray(foot,way,across,size*(.7f+.5f*next()),(i%2)*.25f,.75f,.25f,(Vector3.up+way*.3f).normalized,face,.3f);}
        }
        // A clipped bush: sprays of small leaves that stand out of a middle on all sides, dark within.
        public void Bush(Vector3 center,float wide,float high,Func<float> next)
        {
            int count=(int)(11+16*Math.Min(1,wide));
            for(int i=0;i<count;i++)
            {
                float y=1-1.25f*(i+.5f)/count,a=i*2.39996f+next(),r=(float)Math.Sqrt(Math.Max(0,1-y*y));var way=new Vector3(r*(float)Math.Cos(a),y+.25f,r*(float)Math.Sin(a)).normalized;
                var across=Vector3.Cross(way,new Vector3(next()-.5f,next()*.6f+.2f,next()-.5f)).normalized;var face=Vector3.Cross(across,way).normalized;if(face.y<0)face=face*-1;float size=wide*(.85f+.35f*next());int column=i%5==4?2:i%2;
                var root=center+new Vector3(way.x*wide*.18f,way.y*high*.10f-high*.12f,way.z*wide*.18f);Spray(root,new Vector3(way.x*wide,way.y*high,way.z*wide).normalized,across,size,column*.25f,.75f,.25f,(way*.8f+Vector3.up*.5f+face*.3f).normalized,face,.1f);
            }
        }
        // Wood along a line of points. Bark in metres round it and along it, or from the piece of bark in the picture of the leaves.
        public void Tube(IReadOnlyList<Vector3> line,IReadOnlyList<float> radii,int sides,float scale,float lobes,bool pictured)
        {
            int first=vertices.Count,rings=line.Count;float along=0;var x=Vector3.right;
            for(int i=0;i<rings;i++)
            {
                var way=(line[Math.Min(rings-1,i+1)]-line[Math.Max(0,i-1)]).normalized;x-=way*Vector3.Dot(x,way);if(x.sqrMagnitude<.01f)x=Vector3.Cross(way,Vector3.forward);x=x.normalized;var z=Vector3.Cross(x,way);
                if(i>0)along+=(line[i]-line[i-1]).magnitude;
                for(int k=0;k<=sides;k++)
                {
                    double a=2*Math.PI*k/sides;var n=x*(float)Math.Cos(a)+z*(float)Math.Sin(a);float swell=lobes>0?1+lobes*(i==0?1.6f:i==1?1:.35f)*(float)Math.Cos(a*4+i*.3):1;
                    vertices.Add((line[i]+n*(radii[i]*swell))*scale);normals.Add(n);
                    uv.Add(pictured?new Vector3(.76f+.23f*k/sides,.76f+.23f*(i%2),0):new Vector3(k/(float)sides*.8f*Math.Max(1,(float)Math.Round(radii[0]*60)),along*7,0));
                }
            }
            for(int i=0;i+1<rings;i++)for(int k=0;k<sides;k++)
            {
                int a=first+i*(sides+1)+k,b=a+1,c=a+sides+1,d=c+1;bool flip=Vector3.Dot(Vector3.Cross(vertices[c]-vertices[a],vertices[b]-vertices[a]),normals[a]+normals[b])<0;
                triangles.AddRange(flip?new[]{a,b,c,b,d,c}:new[]{a,c,b,b,c,d});
            }
        }
        // The whole of another one turned round the vertical, stretched and moved: one tree of many.
        public void Append(MapBuilder other,Vector3 at,float turn,float wide,float high)
        {
            int first=vertices.Count;float c=(float)Math.Cos(turn),s=(float)Math.Sin(turn);Vector3 Turned(Vector3 p)=>new Vector3(p.x*c+p.z*s,p.y,-p.x*s+p.z*c);
            foreach(var p in other.vertices)vertices.Add(at+Turned(new Vector3(p.x*wide,p.y*high,p.z*wide)));foreach(var n in other.normals)normals.Add(Turned(n));
            uv.AddRange(other.uv);foreach(int corner in other.triangles)triangles.Add(first+corner);
        }
        // As it is, without looking for faces in one plane.
        public SpatialDrivingRoadPreset.SurfaceMesh ToPlainMesh(){settled=vertices.Count;return ToMesh();}
        // Bunches of leaves around the shell of a crown.
        // "heart" is the middle of the whole crown: bunches on the far side of it lie in the shade.
        // The picture holds four bunches: in the shade, two in the light, and a thin yellowish one.
        public void Crown(Vector3 center,float wide,float high,int cards,float size,Func<float> next,Vector3? heart=null)
        {
            for(int i=0;i<cards;i++)
            {
                float y=1-2*(i+.5f)/cards,a=i*2.39996f+next(),r=(float)Math.Sqrt(1-y*y),k=.55f+.4f*next();
                var way=new Vector3(r*(float)Math.Cos(a),y,r*(float)Math.Sin(a));
                var at=center+new Vector3(way.x*wide*k,way.y*high*k,way.z*wide*k);
                var across=new Vector3(next()-.5f,next()-.5f,next()-.5f);var up=Vector3.Cross(across,way).normalized;var side=Vector3.Cross(up,way);
                side=(side.normalized+way*(next()-.5f)).normalized;float s=size*(.8f+.45f*next());
                int first=vertices.Count;var root=at-up*(s*.5f);var normal=(way+Vector3.up*.55f).normalized;float lit=way.y*.6f+.4f*k;if(heart.HasValue){var off=at-heart.Value;normal=(normal+off.normalized*1.1f).normalized;lit=way.y*.35f+off.y/(high*2.2f)*.4f+.25f;}int tone=TreeShape.Tone(lit,next());float u=tone%2*.5f,v=tone/2*.5f;side=side*(s*.5f);up=up*s;
                vertices.Add(root-side);vertices.Add(root+side);vertices.Add(root+side+up);vertices.Add(root-side+up);
                for(int q=0;q<4;q++)normals.Add(normal);
                uv.Add(new Vector3(u,v,0));uv.Add(new Vector3(u+.5f,v,0));uv.Add(new Vector3(u+.5f,v+.5f,0));uv.Add(new Vector3(u,v+.5f,0));
                triangles.AddRange(new[]{first,first+2,first+1,first,first+3,first+2});
            }
        }
    }
}
