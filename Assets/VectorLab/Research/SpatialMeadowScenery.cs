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
            while(list.Count<520)
            {
                double x=(Next()*2-1)*(SpatialMeadow.HalfSize-20),z=(Next()*2-1)*(SpatialMeadow.HalfSize-20);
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
        public enum Part { Trunk, Leaves, Rock }
        // All parts of one kind on a ground tile, as one flat-shaded mesh.
        public static SpatialDrivingRoadPreset.SurfaceMesh CreateTile(int tileX,int tileZ,Part part)
        {
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
            void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector3 inside)
            {
                var n=Vector3.Cross(b-a,c-a);if(n.sqrMagnitude<1e-12f)return;
                if(Vector3.Dot(n,a-inside)<0){var t=b;b=c;c=t;n=-n;}
                n=n.normalized;int first=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);normals.Add(n);normals.Add(n);normals.Add(n);
                triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);
            }
            // Tapered prism with a top; square ones line up with the solid box.
            void Prism(Item item,float y0,float r0,float y1,float r1,int sides)
            {
                Vector3 Corner(int i,float y,float r)
                {
                    double a=2*Math.PI*(i+.5)/sides;if(sides==4)r*=1.41421356f;
                    return new Vector3(item.X+r*(float)Math.Cos(a),item.Ground+y,item.Z+r*(float)Math.Sin(a));
                }
                var inside=new Vector3(item.X,item.Ground+(y0+y1)*.5f,item.Z);var top=new Vector3(item.X,item.Ground+y1,item.Z);
                for(int i=0;i<sides;i++)
                {
                    Vector3 a=Corner(i,y0,r0),b=Corner(i+1,y0,r0),c=Corner(i,y1,r1),d=Corner(i+1,y1,r1);
                    Triangle(a,b,c,inside);Triangle(b,d,c,inside);Triangle(c,d,top,inside);
                }
            }
            const int size=SpatialDrivingRoadPreset.MeadowTile;
            foreach(var item in Items)
            {
                if((int)Math.Floor(item.X/size)!=tileX||(int)Math.Floor(item.Z/size)!=tileZ||item.Rock!=(part==Part.Rock))continue;
                if(part==Part.Rock)Prism(item,-.6f,item.Half,item.Height,item.Half*.8f,4);
                else if(part==Part.Trunk)Prism(item,-.6f,item.Half,item.Height*.5f,item.Half*.7f,4);
                else
                {
                    float h=item.Height,r=h*.24f;
                    Prism(item,h*.28f,r,h*.66f,r*.35f,7);Prism(item,h*.55f,r*.75f,h,.02f,7);
                }
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(vertices.ToArray(),normals.ToArray(),triangles.ToArray(),Array.Empty<int>());
        }
    }
}
