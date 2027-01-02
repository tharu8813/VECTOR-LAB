using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Everything drawn on the circuit and what of it is solid: tyre walls, pit wall and buildings,
    // the stand, the gantry over the line and the trunks of the trees.
    public static class CircuitScenery
    {
        public enum Part { Grass, Verge, Road, Gravel, White, Red, Yellow, Black, Concrete, Tyre, Cladding, Roof, Glass, Steel, Blue, Lamp, Trunk, Leaves }
        public readonly struct Piece
        {
            public readonly Part Part;public readonly SpatialDrivingRoadPreset.SurfaceMesh Mesh;
            // Lies on the ground and casts nothing.
            public bool Flat=>Part<=Part.Gravel;
            public Piece(Part part,SpatialDrivingRoadPreset.SurfaceMesh mesh){Part=part;Mesh=mesh;}
        }
        public readonly struct Tree
        {
            public readonly Vector3 Foot;public readonly float Half,Height;
            public Tree(Vector3 foot,float half,float height){Foot=foot;Half=half;Height=height;}
        }
        // Side of a grass tile and of its squares, m.
        public const int Tile=200,Square=5;
        // The grass dives under the road, and its verge covers where it comes up again.
        private const float Under=.14f;
        private const double UnderTo=10,VergeTo=17.5;
        public const double StackStep=1.15;
        public const float StackHalf=.55f,StackHeight=1.05f;
        private static readonly object gate=new object();
        private static Vector3[] stacks;private static Tree[] trees;
        public static IReadOnlyList<Vector3> Stacks{get{lock(gate)return stacks??(stacks=CreateStacks());}}
        public static IReadOnlyList<Tree> Trees{get{lock(gate)return trees??(trees=CreateTrees());}}
        private static Vector3 Ground(double x,double z,double lift=0){double y=Circuit.Hills(x,z,out _,out _);return new Vector3((float)x,(float)(y+lift),(float)z);}
        private static Vector3[] CreateStacks()
        {
            var list=new List<Vector3>();
            foreach(var g in Circuit.Gravel)
            {
                Circuit.At((g.From+g.To)*.5,0,out _,out _,out _,out _);double x0=double.NaN,z0=0;
                for(double s=g.From-4;s<=g.To+4;s+=.25)
                {
                    Circuit.At(s,g.Outside*Circuit.BarrierAt,out double x,out double z,out _,out _);
                    if(!double.IsNaN(x0)&&(x-x0)*(x-x0)+(z-z0)*(z-z0)<StackStep*StackStep)continue;
                    x0=x;z0=z;
                    // Never near another part of the course.
                    if(!Circuit.Nearest(x,z,out var at)||Math.Abs(at.Side)<Circuit.BarrierAt-.5)continue;
                    list.Add(Ground(x,z));
                }
            }
            return list.ToArray();
        }
        private static Tree[] CreateTrees()
        {
            var list=new List<Tree>();uint state=20261226;double Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216.0;}
            for(int i=0;i<8;i++)Next();
            while(list.Count<620)
            {
                double x=(Next()*2-1)*(Circuit.BoundHalfWidth-15),z=Circuit.BoundMinZ+15+Next()*(Circuit.BoundMaxZ-Circuit.BoundMinZ-30),size=Next(),grove=Next(),height=Next();
                double density=.5+.5*Math.Sin(x/83+2)*Math.Sin(z/97+1);if(grove>density*density*1.5)continue;
                if(Circuit.Nearest(x,z,out var at)&&Math.Abs(at.Side)<34||x>-75&&x<85&&Math.Abs(z)<300)continue;
                bool close=false;foreach(var t in list)close|=Math.Abs(t.Foot.x-x)<4&&Math.Abs(t.Foot.z-z)<4;if(close)continue;
                list.Add(new Tree(Ground(x,z),(float)(.17+.13*size),(float)(7+6*height)));
            }
            return list.ToArray();
        }

        // ---- Straight things beside the main straight ----

        private readonly struct Block
        {
            public readonly Vector3 Min,Max;public readonly Part Part;public readonly bool Solid;
            public Block(float x0,float x1,float y0,float y1,float z0,float z1,Part part,bool solid){Min=new Vector3(x0,y0,z0);Max=new Vector3(x1,y1,z1);Part=part;Solid=solid;}
        }
        public const float PitWallX=9.8f,StandWallX=-11.2f;
        private static List<Block> Blocks()
        {
            var list=new List<Block>();
            void Solid(float x0,float x1,float y0,float y1,float z0,float z1,Part part)=>list.Add(new Block(x0,x1,y0,y1,z0,z1,part,true));
            void Detail(float x0,float x1,float y0,float y1,float z0,float z1,Part part)=>list.Add(new Block(x0,x1,y0,y1,z0,z1,part,false));
            // Pit wall with a stripe, and the wall before the stand.
            Solid(PitWallX-.2f,PitWallX+.2f,-.5f,1,-180,180,Part.Concrete);Detail(PitWallX-.21f,PitWallX+.21f,.78f,.9f,-180,180,Part.Red);
            Solid(StandWallX-.2f,StandWallX+.2f,-.5f,3.4f,-200,200,Part.Concrete);Detail(StandWallX-.21f,StandWallX+.21f,.86f,.98f,-200,200,Part.Blue);
            for(int z=-200;z<=200;z+=5)Detail(StandWallX-.05f,StandWallX+.05f,1.1f,3.4f,z-.05f,z+.05f,Part.Steel);
            for(int i=0;i<5;i++)Detail(StandWallX-.02f,StandWallX+.02f,1.45f+.45f*i,1.48f+.45f*i,-200,200,Part.Steel);
            // Pit building: garages below, glass above, and the tower at its end.
            Solid(31,45,-1,8,-130,130,Part.Cladding);Detail(27.5f,46,8,8.5f,-131,131,Part.Roof);
            for(int i=0;i<21;i++)
            {
                float z=-124+12*i;Detail(30.9f,31,0,3.6f,z,z+8,i%2==0?Part.Steel:Part.Black);Detail(30.85f,31,3.7f,4.1f,z-2,z+10,i%3==0?Part.Red:i%3==1?Part.White:Part.Blue);
                Detail(30.9f,31,4.6f,7.2f,z-1.5f,z+9.5f,Part.Glass);
            }
            Solid(31,41,-1,17,134,144,Part.Concrete);Detail(30.6f,41.4f,13.2f,16,133.6f,144.4f,Part.Glass);Detail(30,42,17,17.5f,133,145,Part.Roof);
            // The stand: ten rows under a roof on posts.
            for(int i=0;i<10;i++)
            {
                float x=-17.5f-1.25f*i,y=1+.55f*i;list.Add(new Block(x-1.25f,x,-1,y,-110,110,Part.Concrete,true));
                for(int k=0;k<10;k++)Detail(x-1,x-.55f,y,y+.42f,-109+22*k,-109+22*k+20,(i+k)%3==0?Part.White:(i+k)%3==1?Part.Blue:Part.Red);
            }
            Detail(-31.6f,-16,10.6f,11,-112,112,Part.Roof);for(int z=-105;z<=105;z+=30)list.Add(new Block(-30.6f,-30.2f,-1,10.6f,z-.2f,z+.2f,Part.Steel,true));
            Solid(-31,-30.7f,-1,9,-110,110,Part.Cladding);
            // The gantry stands on the two walls.
            float line=(float)Circuit.LineAt;
            Solid(PitWallX-.25f,PitWallX+.25f,-.5f,7.4f,line-.25f,line+.25f,Part.Steel);Solid(StandWallX-.25f,StandWallX+.25f,-.5f,7.4f,line-.25f,line+.25f,Part.Steel);
            Detail(StandWallX,PitWallX,6.1f,7.4f,line-.2f,line+.2f,Part.Black);Detail(StandWallX,PitWallX,7.4f,7.55f,line-.3f,line+.3f,Part.Red);
            for(int i=0;i<24;i++)for(int k=0;k<2;k++)if((i+k)%2==0){float x=StandWallX+.35f+.85f*i;Detail(x,x+.85f,6.15f+.55f*k+.05f,6.7f+.55f*k,line-.22f,line+.22f,Part.White);}
            for(int i=0;i<5;i++)Detail(-2.2f+.9f*i,-1.8f+.9f*i,5.6f,6,line-.35f,line-.15f,Part.Lamp);
            return list;
        }
        public static SpatialObstacleField CreateField()
        {
            var boxes=new List<StaticBoxContact>();foreach(var b in Blocks())if(b.Solid)boxes.Add(new StaticBoxContact(b.Min,b.Max));
            foreach(var p in Stacks)boxes.Add(new StaticBoxContact(new Vector3(p.x-StackHalf,p.y-.5f,p.z-StackHalf),new Vector3(p.x+StackHalf,p.y+StackHeight,p.z+StackHalf)));
            foreach(var t in Trees)boxes.Add(new StaticBoxContact(new Vector3(t.Foot.x-t.Half,t.Foot.y-.8f,t.Foot.z-t.Half),new Vector3(t.Foot.x+t.Half,t.Foot.y+3,t.Foot.z+t.Half)));
            return new SpatialObstacleField(boxes.ToArray());
        }

        // ---- Drawing ----

        private static Vector3 Lean(double x,double z,out double y){y=Circuit.Hills(x,z,out double dx,out double dz);return new Vector3((float)-dx,1,(float)-dz).normalized;}
        // A strip along the course between two lines to the right of its middle, on the ground plus a lift.
        private static void Strip(MapBuilder to,double from,double end,double step,double[] side,Func<int,double,double> lift,Func<double,double,bool> skip=null)
        {
            int rows=Math.Max(1,(int)Math.Round((end-from)/step));var p=new Vector3[2,side.Length];var n=new Vector3[2,side.Length];
            for(int i=0;i<=rows;i++)
            {
                double s=from+(end-from)*i/rows;
                for(int k=0;k<side.Length;k++)
                {
                    p[0,k]=p[1,k];n[0,k]=n[1,k];Circuit.At(s,side[k],out double x,out double z,out _,out _);n[1,k]=Lean(x,z,out double y);
                    p[1,k]=new Vector3((float)x,(float)(y+lift(k,s)),(float)z);
                }
                if(i==0)continue;
                for(int k=0;k+1<side.Length;k++)
                {
                    var middle=(p[0,k]+p[1,k+1])*.5f;if(skip!=null&&skip(middle.x,middle.z))continue;
                    to.Smooth(p[0,k],p[1,k],p[1,k+1],p[0,k+1],n[0,k],n[1,k],n[1,k+1],n[0,k+1]);
                }
            }
        }
        private static bool Inside(double x,double z)=>x>Circuit.PitMinX&&x<Circuit.PitMaxX&&z>Circuit.PitMinZ&&z<Circuit.PitMaxZ;
        private static SpatialDrivingRoadPreset.SurfaceMesh Grass(int tx,int tz)
        {
            const int cells=Tile/Square;var v=new Vector3[(cells+1)*(cells+1)];var n=new Vector3[v.Length];var t=new List<int>();
            for(int j=0;j<=cells;j++)for(int i=0;i<=cells;i++)
            {
                double x=-Circuit.BoundHalfWidth+tx*Tile+i*Square,z=Circuit.BoundMinZ+tz*Tile+j*Square;int at=j*(cells+1)+i,b=at+1,c=at+cells+1,d=c+1;n[at]=Lean(x,z,out double y);
                if(Inside(x,z)||Circuit.Nearest(x,z,out var spot)&&Math.Abs(spot.Side)<UnderTo)y-=Under;
                v[at]=new Vector3((float)x,(float)y,(float)z);if(i<cells&&j<cells)t.AddRange(new[]{at,c,b,b,c,d});
            }
            return new SpatialDrivingRoadPreset.SurfaceMesh(v,n,t.ToArray(),Array.Empty<int>());
        }
        public static IEnumerable<Piece> CreateMeshes()
        {
            for(int z=0;z<(Circuit.BoundMaxZ-Circuit.BoundMinZ)/Tile;z++)for(int x=0;x<2*Circuit.BoundHalfWidth/Tile;x++)yield return new Piece(Part.Grass,Grass(x,z));
            const double w=Circuit.HalfWidth;
            // In lengths, so what is behind the camera is not drawn. The first ends meet at the pits' own grid.
            int lengths=(int)Math.Ceiling(Circuit.Length/400);
            for(int i=0;i<lengths;i++)
            {
                double from=i*400,to=i==lengths-1?Circuit.Length:from+400;
                var road=new MapBuilder();Strip(road,from,to,2,new[]{-w,-w*.5,0,w*.5,w},(k,s)=>.016);yield return new Piece(Part.Road,road.ToMesh());
                var verge=new MapBuilder();foreach(int side in new[]{-1,1})
                    Strip(verge,from,to,2,side<0?new[]{-VergeTo,-13,-9,-w}:new[]{w,9,13,VergeTo},(k,s)=>.008,(x,z)=>Inside(x,z));
                yield return new Piece(Part.Verge,verge.ToMesh());
                var line=new MapBuilder();foreach(int side in new[]{-1,1})Strip(line,from,to,2,new[]{side*(w-.25)-.08,side*(w-.25)+.08},(k,s)=>.026);
                yield return new Piece(Part.White,line.ToMesh());
            }
            var red=new MapBuilder();var white=new MapBuilder();var out_=new[]{0,.1,.2,.3,.9,1,1.1,Circuit.KerbWidth};
            foreach(var k in Circuit.Kerbs)
            {
                int blocks=(int)Math.Round((k.To-k.From)/2);double step=(k.To-k.From)/blocks;
                for(int i=0;i<blocks;i++)foreach(int side in new[]{-1,1})
                {
                    var at=new double[out_.Length];for(int q=0;q<at.Length;q++)at[q]=side*(w+(side>0?out_[q]:out_[at.Length-1-q]));
                    Strip(i%2==0?red:white,k.From+i*step,k.From+(i+1)*step,1,at,(q,s)=>.02+Circuit.Kerb(Circuit.Wrap(s),out _)*Circuit.KerbHeight*(q>=3&&q<=4?1:q==0||q==7?0:q==1||q==6?.26:.74));
                }
            }
            yield return new Piece(Part.Red,red.ToMesh());yield return new Piece(Part.White,white.ToMesh());
            foreach(var g in Circuit.Gravel)
            {
                var bed=new MapBuilder();double a=g.Outside*Circuit.GravelFrom,b=g.Outside*Circuit.GravelTo;if(a>b)(a,b)=(b,a);
                Strip(bed,g.From,g.To,2,new[]{a,a+3,a+6,a+9,b},(k,s)=>.03);yield return new Piece(Part.Gravel,bed.ToMesh());
            }
            foreach(var p in CreateSolids())yield return p;
        }
        private static IEnumerable<Piece> CreateSolids()
        {
            var made=new Dictionary<Part,MapBuilder>();MapBuilder Of(Part part){if(!made.TryGetValue(part,out var b))made.Add(part,b=new MapBuilder());return b;}
            void Sheet(Part part,double x0,double x1,double z0,double z1,float y)=>Of(part).Quad(new Vector3((float)x0,y,(float)z0),new Vector3((float)x0,y,(float)z1),new Vector3((float)x1,y,(float)z1),new Vector3((float)x1,y,(float)z0),Vector3.up);
            // The pit lane flush with the main straight (.016f) and crisp pit lines (.022f).
            Sheet(Part.Road,Circuit.PitMinX,Circuit.PitMaxX,Circuit.PitMinZ,Circuit.PitMaxZ,.016f);
            Sheet(Part.White,18.4,18.6,-180,180,.022f);for(int i=0;i<21;i++){float z=-126+12*i;Sheet(Part.Yellow,19.5,29.5,z-.07,z+.07,.022f);}
            // The line in squares, and the places of the grid behind it.
            for(int i=0;i<26;i++)for(int k=0;k<3;k++)Sheet((i+k)%2==0?Part.White:Part.Black,-6.5+.5*i,-6+.5*i,Circuit.LineAt-.75+.5*k,Circuit.LineAt-.25+.5*k,.03f);
            for(int i=0;i<16;i++)
            {
                double x=i%2==0?-3.2:3.2,z=-1.5-8*i;Sheet(Part.White,x-1.3,x+1.3,z,z+.15,.027f);foreach(int side in new[]{-1,1})Sheet(Part.White,x+side*1.3-.07,x+side*1.3+.07,z-1.6,z,.027f);
            }
            foreach(var b in Blocks())Of(b.Part).Box(b.Min.x,b.Max.x,b.Min.y,b.Max.y,b.Min.z,b.Max.z,b.Min.y>.5f);
            int number=0;
            foreach(var p in Stacks)
            {
                // Four tyres high; now and then a painted one on top.
                for(int i=0;i<4;i++)
                {
                    float y=.02f+.255f*i;var part=i==3?(number/4%2==0?Part.Red:Part.White):Part.Tyre;
                    Of(part).Rod(p+Vector3.up*(y+(i==0?-.25f:0)),p+Vector3.up*(y+.24f),StackHalf,StackHalf,9,i==3);
                }
                number++;
            }
            foreach(var m in made)yield return new Piece(m.Key,m.Value.ToMesh());
            // Trees by squares of the map.
            const int side_=450;uint state=1;float Next(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
            for(int j=0;j<4;j++)for(int i=0;i<4;i++)
            {
                var trunks=new MapBuilder();var leaves=new MapBuilder();
                foreach(var t in Trees)
                {
                    if((int)((t.Foot.x+Circuit.BoundHalfWidth)/side_)!=i||(int)((t.Foot.z-Circuit.BoundMinZ)/side_)!=j)continue;
                    state=unchecked((uint)(int)(t.Foot.x*100)*73856093u^(uint)(int)(t.Foot.z*100)*19349663u);for(int k=0;k<6;k++)Next();
                    float h=t.Height,wide=h*(.27f+.07f*Next());trunks.Rod(t.Foot-Vector3.up*.6f,t.Foot+Vector3.up*(h*.62f),t.Half*1.2f,t.Half*.45f,7,false);var heart=t.Foot+Vector3.up*(h*.6f);
                    leaves.Crown(t.Foot+Vector3.up*(h*.66f),wide,h*.34f,34,h*.31f,Next,heart);leaves.Crown(t.Foot+new Vector3(wide*.45f*(Next()-.5f),h*.5f,wide*.5f),wide*.7f,h*.2f,12,h*.25f,Next,heart);
                }
                if(trunks.Triangles>0){yield return new Piece(Part.Trunk,trunks.ToMesh());yield return new Piece(Part.Leaves,leaves.ToMesh());}
            }
        }
    }
}
