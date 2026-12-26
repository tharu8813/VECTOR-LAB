using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Trees and rocks of the meadow. One fixed layout feeds the solid boxes
    // and the drawing. Only trunks and rocks are solid, not the leaves.
    public static class SpatialMeadowScenery
    {
        public readonly struct Item
        {
            public readonly bool Rock;
            public readonly float X,Z,Ground,Half,Height;
            public Item(bool rock,float x,float z,float ground,float half,float height)
            {Rock=rock;X=x;Z=z;Ground=ground;Half=half;Height=height;}
            // Trunks count as solid up to 3 m; the base goes below the slope.
            public StaticBoxContact Box()=>new StaticBoxContact(new Vector3(X-Half,Ground-.6f,Z-Half),
                new Vector3(X+Half,Ground+(Rock?Height:3),Z+Half));
        }
        public const float RoadClearance=9,StartClearance=25;
        private static Item[] items;
        public static IReadOnlyList<Item> Items=>items??(items=Create());
        private static Item[] Create()
        {
            var list=new List<Item>();uint state=20261224;
            double Next(){state=state*1664525u+1013904223u;return (state>>8)/16777216.0;}
            // The middle first, then the land around it, equally dense.
            const float inner=500;const int middle=520;int all=(int)(middle*(SpatialMeadow.HalfSize*SpatialMeadow.HalfSize)/(inner*inner));
            while(list.Count<all)
            {
                bool far=list.Count>=middle;float half=(far?SpatialMeadow.HalfSize:inner)-20;double x=(Next()*2-1)*half,z=(Next()*2-1)*half;
                if(far&&Math.Abs(x)<inner-20&&Math.Abs(z)<inner-20)continue;
                bool rock=Next()<.2;double size=Next(),height=Next(),grove=Next();
                if(Math.Abs(x-SpatialMeadow.RoadX(z,out _))<RoadClearance||x*x+z*z<StartClearance*StartClearance)continue;
                // Trees gather in groves and leave open grass between them.
                double density=.5+.5*Math.Sin(x/53+1)*Math.Sin(z/67+2);
                if(!rock&&grove>density*density*1.6)continue;
                bool close=false;foreach(var other in list)close|=Math.Abs(other.X-x)<3.5&&Math.Abs(other.Z-z)<3.5;
                if(close)continue;
                double y=SpatialMeadow.Height(x,z,out _,out _);
                list.Add(rock?new Item(true,(float)x,(float)z,(float)y,(float)(.5+.5*size),(float)(.5+.5*height)):
                    new Item(false,(float)x,(float)z,(float)y,(float)(.16+.12*size),(float)(6+5*height)));
            }
            return list.ToArray();
        }
        public static SpatialObstacleField CreateField()
        {
            var boxes=new StaticBoxContact[Items.Count];
            for(int i=0;i<boxes.Length;i++)boxes[i]=Items[i].Box();
            return new SpatialObstacleField(boxes);
        }
        // Needle trees and leaf trees, told apart by their place.
        public static bool IsFir(Item item)
        {
            double v=Math.Sin(item.X*.031+2)*Math.Sin(item.Z*.027+.6)+.55*Math.Sin(item.X*12.9898+item.Z*78.233);
            return v>-.12;
        }
        public enum Part { Trunk, Needles, Leaves, Rock }
        // All parts of one kind on a ground tile, as one mesh.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateTile(int tileX,int tileZ,Part part)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector3>();var triangles=new List<int>();
            uint state=1;float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
            void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector3 inside)
            {
                var n=Vector3.Cross(b-a,c-a);if(n.sqrMagnitude<1e-12f)return;
                if(Vector3.Dot(n,a-inside)<0){var t=b;b=c;c=t;n=-n;}
                n=n.normalized;int first=vertices.Count;
                foreach(var p in new[]{a,b,c}){vertices.Add(p);normals.Add(n);uv.Add(MapMesh.Project(p,n));}
                triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
            }
            // A picture card: root at the bottom middle of the picture, tip at the top.
            void Card(Vector3 root,Vector3 up,Vector3 side,Vector3 normal,float u=0,float v=0,float part=1)
            {
                int first=vertices.Count;normal=normal.normalized;
                vertices.Add(root-side);vertices.Add(root+side);vertices.Add(root+side+up);vertices.Add(root-side+up);
                for(int i=0;i<4;i++)normals.Add(normal);
                uv.Add(new Vector3(u,v,0));uv.Add(new Vector3(u+part,v,0));uv.Add(new Vector3(u+part,v+part,0));uv.Add(new Vector3(u,v+part,0));
                triangles.AddRange(new[]{first,first+2,first+1,first,first+3,first+2});
            }
            // Bunches of leaves around the shell of a crown.
            void Crown(Vector3 center,float wide,float high,int cards,float size)
            {
                for(int i=0;i<cards;i++)
                {
                    float y=1-2*(i+.5f)/cards,a=i*2.39996f+Next(),r=(float)Math.Sqrt(1-y*y),k=.55f+.4f*Next();
                    var way=new Vector3(r*(float)Math.Cos(a),y,r*(float)Math.Sin(a));
                    var at=center+new Vector3(way.x*wide*k,way.y*high*k,way.z*wide*k);
                    var across=new Vector3(Next()-.5f,Next()-.5f,Next()-.5f);var up=Vector3.Cross(across,way).normalized;var side=Vector3.Cross(up,way);
                    side=(side.normalized+way*(Next()-.5f)).normalized;float s=size*(.8f+.45f*Next());
                    int tone=TreeShape.Tone(way.y*.6f+.4f*k,Next());Card(at-up*(s*.5f),up*s,side*(s*.5f),way+Vector3.up*.35f,tone%2*.5f,tone/2*.5f,.5f);
                }
            }
            const int size=SpatialDrivingRoadPreset.MeadowTile;
            foreach(var item in Items)
            {
                if((int)Math.Floor(item.X/size)!=tileX||(int)Math.Floor(item.Z/size)!=tileZ||item.Rock!=(part==Part.Rock))continue;
                state=unchecked((uint)(int)(item.X*100)*73856093u^(uint)(int)(item.Z*100)*19349663u);for(int i=0;i<6;i++)Next();
                Vector3 foot=new Vector3(item.X,item.Ground,item.Z);bool fir=IsFir(item);float h=item.Height;
                if(part==Part.Rock)
                {
                    // Rounded box that fills the solid one, with an uneven surface.
                    const int around=10,rows=6;var points=new Vector3[around*(rows+1)];
                    for(int q=0;q<=rows;q++)for(int i=0;i<around;i++)
                    {
                        double a=2*Math.PI*i/around,e=Math.PI*q/rows,x=Math.Sin(e)*Math.Cos(a),y=Math.Cos(e),z=Math.Sin(e)*Math.Sin(a);
                        double box=Math.Pow(Math.Pow(Math.Abs(x),3.2)+Math.Pow(Math.Abs(y),3.2)+Math.Pow(Math.Abs(z),3.2),-1/3.2);if(q>0&&q<rows)box*=.88+.16*Next();
                        points[q*around+i]=foot+new Vector3((float)(x*box)*item.Half,(float)(y*box)*(item.Height+.4f)*.5f+(item.Height-.4f)*.5f,(float)(z*box)*item.Half);
                    }
                    var inside=foot+Vector3.up*(item.Height*.4f);
                    for(int q=0;q<rows;q++)for(int i=0;i<around;i++)
                    {
                        Vector3 a=points[q*around+i],b=points[q*around+(i+1)%around],c=points[(q+1)*around+i],d=points[(q+1)*around+(i+1)%around];
                        Triangle(a,b,c,inside);Triangle(b,d,c,inside);
                    }
                }
                else if(part==Part.Trunk)
                {
                    const int sides=7;float top=h*(fir?.93f:.62f);Vector3 P(int i,int level)
                    {
                        double a=2*Math.PI*i/sides;float r=item.Half*(level==0?1.35f:level==1?.92f:fir?.12f:.45f),y=level==0?-.6f:level==1?.7f:top;
                        return foot+new Vector3(r*(float)Math.Cos(a),y,r*(float)Math.Sin(a));
                    }
                    for(int level=0;level<2;level++)for(int i=0;i<sides;i++)
                    {
                        var inside=foot+Vector3.up*(level==0?0:top*.5f);
                        Triangle(P(i,level),P(i+1,level),P(i,level+1),inside);Triangle(P(i+1,level),P(i+1,level+1),P(i,level+1),inside);
                    }
                    // Smooth bark instead of flat sides.
                    for(int i=vertices.Count-sides*12;i<vertices.Count;i++)
                    {var out_=vertices[i]-foot;normals[i]=new Vector3(out_.x,0,out_.z).normalized;}
                }
                else if(part==Part.Needles&&fir)
                {
                    int whorls=(int)(h*2.5f);float turn=Next()*6.28f,wide=h*(.22f+.06f*Next());
                    for(int q=0;q<whorls;q++)
                    {
                        float t=(q+.5f)/whorls,y=h*(.13f+.83f*t),length=wide*(float)Math.Pow(1-t,.8)+.28f,lift=-.42f+.95f*t*t;int count=t>.8f?4:5;turn+=.9f;
                        for(int i=0;i<count;i++)
                        {
                            float a=turn+6.2831853f*i/count+.3f*Next(),l=length*(.8f+.35f*Next());var away=new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a));
                            var along=(away+Vector3.up*(lift+.15f*(Next()-.5f))).normalized;
                            // Turned about its stem, or a branch vanishes when seen from the side.
                            float roll=(Next()-.5f)*1.9f;var flat=new Vector3(-away.z,0,away.x);
                            var side=(flat*(float)Math.Cos(roll)+Vector3.Cross(along,flat)*(float)Math.Sin(roll)).normalized;
                            Card(foot+Vector3.up*y,along*l,side*(l*.52f),away*.55f+Vector3.up*.75f);
                        }
                    }
                    for(int i=0;i<2;i++)Card(foot+Vector3.up*(h*.86f),Vector3.up*(h*.14f),new Vector3(i==0?1:0,0,i)*(h*.045f),Vector3.up);
                }
                else if(part==Part.Leaves)
                {
                    if(!fir)
                    {
                        float wide=h*(.27f+.07f*Next());
                        Crown(foot+Vector3.up*(h*.66f),wide,h*.34f,40,h*.30f);Crown(foot+new Vector3(wide*.45f*(Next()-.5f),h*.5f,wide*.5f),wide*.7f,h*.2f,16,h*.25f);
                    }
                    // Low bushes under some of the trees.
                    float a=Next()*6.28f,far=2+2*Next(),bx=item.X+far*(float)Math.Cos(a),bz=item.Z+far*(float)Math.Sin(a);
                    if(Next()<.55f&&Math.Abs(bx-SpatialMeadow.RoadX(bz,out _))>7)
                        Crown(new Vector3(bx,(float)SpatialMeadow.Height(bx,bz,out _,out _)+.35f,bz),.7f,.45f,11,.85f);
                }
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>(),uv.ToArray());
        }
    }
}
