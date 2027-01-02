using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What makes a quarter lived in, laid once all the rest stands: doors and courts of the estates, playgrounds, machines to train on, pipes and
    // post boxes of the small houses, bare gables and wide roofs. It has dice of its own and adds its solids last, so that nothing else moves.
    public static partial class SpatialCityScenery
    {
        // Things that somebody walks around, for the checks: middle and half size.
        public static IReadOnlyList<(string What,float X0,float X1,float Z0,float Z1)> Yard{get{Lay();return yard;}}
        private static readonly List<(string What,float X0,float X1,float Z0,float Z1)> yard=new List<(string,float,float,float,float)>();
        // Where one comes out of a house of an estate: the door, and the way that leads from it.
        public static IReadOnlyList<(float X,float Z,float Out,float Long)> Doorways{get{Lay();return doorways;}}
        private static readonly List<(float X,float Z,float Out,float Long)> doorways=new List<(float,float,float,float)>();
        // Posters on bare walls: the middle of each and the way it looks.
        public static IReadOnlyList<(Vector3 At,Vector3 Way)> Bills{get{Lay();return bills;}}
        private static readonly List<(Vector3 At,Vector3 Way)> bills=new List<(Vector3,Vector3)>();
        private static Dictionary<(int,int),List<Building>> enrichHouseGrid;
        private static Dictionary<(int,int),List<Tree>> enrichTreeGrid;
        private static Dictionary<(int,int),List<StaticBoxContact>> enrichPoleGrid;
        private static void Enrich()
        {
            yard.Clear();doorways.Clear();bills.Clear();if(!SpatialCity.Seoul)return;var kept=dice;
            const float cell=64;
            enrichHouseGrid=new Dictionary<(int,int),List<Building>>();
            foreach(var h in houses)if(h.Solid)
            {
                int x0=(int)Math.Floor((h.X0-1.2f)/cell),x1=(int)Math.Floor((h.X1+1.2f)/cell),z0=(int)Math.Floor((h.Z0-1.2f)/cell),z1=(int)Math.Floor((h.Z1+1.2f)/cell);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){if(!enrichHouseGrid.TryGetValue((x,z),out var l))enrichHouseGrid.Add((x,z),l=new List<Building>());l.Add(h);}
            }
            enrichTreeGrid=new Dictionary<(int,int),List<Tree>>();
            foreach(var t in trees)
            {
                int x0=(int)Math.Floor((t.Foot.x-1f)/cell),x1=(int)Math.Floor((t.Foot.x+1f)/cell),z0=(int)Math.Floor((t.Foot.z-1f)/cell),z1=(int)Math.Floor((t.Foot.z+1f)/cell);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){if(!enrichTreeGrid.TryGetValue((x,z),out var l))enrichTreeGrid.Add((x,z),l=new List<Tree>());l.Add(t);}
            }
            enrichPoleGrid=new Dictionary<(int,int),List<StaticBoxContact>>();
            foreach(var p in poles)
            {
                int x0=(int)Math.Floor((p.Min.x-.5f)/cell),x1=(int)Math.Floor((p.Max.x+.5f)/cell),z0=(int)Math.Floor((p.Min.z-.5f)/cell),z1=(int)Math.Floor((p.Max.z+.5f)/cell);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){if(!enrichPoleGrid.TryGetValue((x,z),out var l))enrichPoleGrid.Add((x,z),l=new List<StaticBoxContact>());l.Add(p);}
            }
            try
            {
                foreach(var b in SpatialCity.Blocks)
                {
                    dice=new Dice(7700+b.Id*13);
                    if(b.Use==SpatialCity.District.Estate)Estate(b);
                    else if(b.Use==SpatialCity.District.Park)Meadow(b);
                    else if(b.Use==SpatialCity.District.Garden)Corner(b);
                }
                foreach(var h in houses)
                {
                    if(!h.Solid||h.Venue!=null)continue;if(h.Shape==Shape.Villa)Doorstep(h);
                    if(h.Shape!=Shape.Cottage)Gables(h);if(h.Shape==Shape.Town)WideRoof(h);
                }
            }
            finally{dice=kept;enrichHouseGrid=null;enrichTreeGrid=null;enrichPoleGrid=null;}
        }
        // Nothing stands here yet, and nobody has to come through.
        private static bool Open(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            if(x0<b.X0+b.Walk+.6||x1>b.X1-b.Walk-.6||z0<b.Z0+b.Walk+.6||z1>b.Z1-b.Walk-.6)return false;
            const float cell=64;
            int cx0=(int)Math.Floor(x0/cell),cx1=(int)Math.Floor(x1/cell),cz0=(int)Math.Floor(z0/cell),cz1=(int)Math.Floor(z1/cell);
            for(int cx=cx0;cx<=cx1;cx++)for(int cz=cz0;cz<=cz1;cz++)
            {
                if(enrichHouseGrid.TryGetValue((cx,cz),out var hl))foreach(var h in hl)if(x1>h.X0-1.2f&&x0<h.X1+1.2f&&z1>h.Z0-1.2f&&z0<h.Z1+1.2f)return false;
                if(enrichTreeGrid.TryGetValue((cx,cz),out var tl))foreach(var t in tl)if(t.Foot.x>x0-1&&t.Foot.x<x1+1&&t.Foot.z>z0-1&&t.Foot.z<z1+1)return false;
                if(enrichPoleGrid.TryGetValue((cx,cz),out var pl))foreach(var p in pl)if(p.Max.x>x0-.5&&p.Min.x<x1+.5&&p.Max.z>z0-.5&&p.Min.z<z1+.5)return false;
            }
            foreach(var s in SpatialCityParking.Sites)if(x1>s.X0-1&&x0<s.X1+1&&Math.Abs((z0+z1)*.5-s.Middle)<s.Half+1+(z1-z0)*.5)return false;
            foreach(var s in seats)if(s.Item1>x0-1.2f&&s.Item1<x1+1.2f&&s.Item2>z0-1.2f&&s.Item2<z1+1.2f)return false;
            foreach(var p in pools)if(p.Item1+p.Item3>x0-1&&p.Item1-p.Item3<x1+1&&p.Item2+p.Item3>z0-1&&p.Item2-p.Item3<z1+1)return false;
            return !Taken((x0+x1)*.5f,(z0+z1)*.5f,Math.Max(x1-x0,z1-z0)*.5f);
        }
        private static void Stood(string what,float x0,float x1,float z0,float z1,float high)
        {
            yard.Add((what,x0,x1,z0,z1));var box=new StaticBoxContact(new Vector3(x0,-.5f,z0),new Vector3(x1,Base+high,z1));poles.Add(box);
            if(enrichPoleGrid!=null)
            {
                const float cell=64;int cx0=(int)Math.Floor((box.Min.x-.5f)/cell),cx1=(int)Math.Floor((box.Max.x+.5f)/cell),cz0=(int)Math.Floor((box.Min.z-.5f)/cell),cz1=(int)Math.Floor((box.Max.z+.5f)/cell);
                for(int cx=cx0;cx<=cx1;cx++)for(int cz=cz0;cz<=cz1;cz++){if(!enrichPoleGrid.TryGetValue((cx,cz),out var l))enrichPoleGrid.Add((cx,cz),l=new List<StaticBoxContact>());l.Add(box);}
            }
        }

        // ---- the estates ----

        private static void Estate(SpatialCity.Block b)
        {
            var tone=new[]{Part.Panel,Part.RoofGreen,Part.RoofTile,Part.Wood}[b.Id%4];var here=new List<Building>();
            foreach(var h in houses)if(h.Solid&&h.Venue==null&&h.Style==Style.Apartment&&h.Shops==0&&h.From==0&&h.X1-h.X0>30&&h.X0>b.X0&&h.X1<b.X1&&h.Z0>b.Z0&&h.Z1<b.Z1)here.Add(h);
            int number=0;foreach(var h in here)
            {
                float length=h.X1-h.X0,m=(h.X0+h.X1)*.5f;int doors=length>46?3:2;float step=length/doors;
                foreach(int side in new[]{2,3})
                {
                    var o=new Vector3(m,Base,side==2?h.Z0:h.Z1);float to=side==2?-1:1;bool front=side==2;
                    // A foot of stone, and the stairs as a band up the whole house with a window on every landing.
                    Work(m,o.z+to,false,on=>
                    {
                        var f=new Face(on,o,side);f.Box(Part.Ashlar,-length*.5f-.05f,length*.5f+.05f,-.05f,.40f,0,.58f);f.Box(Part.Trim,-length*.5f,length*.5f,h.Top-Base-FloorHeight*2-.08f,h.Top-Base-FloorHeight*2+.10f,0,.66f);
                        for(int k=0;k<doors;k++)
                        {
                            float a=-length*.5f+(k+.5f)*step;f.Box(Part.Wall,a-1.7f,a+1.7f,3.1f,h.Top-Base+.4f,0,.72f);foreach(int e in new[]{-1,1})f.Box(tone,a+e*1.45f-.22f,a+e*1.45f+.22f,3.1f,h.Top-Base+.45f,.5f,.80f);
                            for(int s=1;s<h.Floors;s++){float y=s*FloorHeight+1.1f;f.Quad(Part.TowerGlazing,f.P(a-.75f,y,.735f),f.P(a-.75f,y+1.35f,.735f),f.P(a+.75f,y+1.35f,.735f),f.P(a+.75f,y,.735f),f.N);}
                        }
                    });
                    for(int k=0;k<doors;k++)
                    {
                        float x=h.X0+(k+.5f)*step;int name=k+1+number*doors;Entrance(b,o,side,x,name,front,tone);
                    }
                    // Clipped bushes along the wall, open before the doors.
                    for(float x=h.X0+1.2f;x<h.X1-1;x+=1.25f)
                    {
                        bool way=false;for(int k=0;k<doors;k++)way|=Math.Abs(x-(h.X0+(k+.5f)*step))<3.1f;float z=o.z+to*1.75f;if(way||z<b.Z0+b.Walk+1||z>b.Z1-b.Walk-1||Taken(x,z,.8f))continue;bushes.Add((new Vector3(x,Base+.36f,z),.62f));
                    }
                }
                number++;
            }
            // Between the houses, a good way before the walls: something for everybody.
            int turn=b.Id;int placed=0;
            foreach(var h in here)foreach(float to in new[]{-1f,1f})
            {
                for(float x=h.X0+5;x<h.X1-4;x+=5.5f)
                {
                    float z=(to<0?h.Z0:h.Z1)+to*6.6f;bool way=false;int doors=h.X1-h.X0>46?3:2;for(int k=0;k<doors;k++)way|=Math.Abs(x-(h.X0+(k+.5f)*(h.X1-h.X0)/doors))<5.2f;if(way)continue;
                    if(!Open(b,x-3.2f,x+3.2f,z-2.7f,z+2.7f))continue;
                    switch((turn+placed)%6){case 0:Playset(x,z,tone);break;case 1:Shelter(x,z);break;case 2:Trainers(x,z);break;case 3:Racks(x,z,(int)to,tone);break;case 4:Sorting(x,z,(int)to);break;default:Riders(x,z);break;}
                    placed++;x+=5;
                }
            }
        }
        // The door of a stairway: a porch of stone, a light roof on two posts, the lit hall behind glass and its number.
        private static void Entrance(SpatialCity.Block b,Vector3 wall,int side,float x,int number,bool front,Part tone)
        {
            float to=side==2?-1:1,z=wall.z;var o=new Vector3(x,Base,z);if(Taken(x,z+to*2,2))return;
            // Room for the porch: another house, a tree or a post may stand in the way.
            {float n0=Math.Min(z+to*1.3f,z+to*3),n1=Math.Max(z+to*1.3f,z+to*3);if(!Open(b,x-2.5f,x+2.5f,n0,n1))return;}
            float limit=side==2?(float)(b.Z0+b.Walk):(float)(b.Z1-b.Walk),far=to<0?Math.Max(limit,z-8.6f):Math.Min(limit,z+8.6f);
            // The way ends before whatever lies across.
            foreach(var h in houses)if(h.Solid&&h.X0<x+1.5f&&h.X1>x-1.5f&&(to<0?h.Z1<z-1&&h.Z1>far-1.2f:h.Z0>z+1&&h.Z0<far+1.2f))far=to<0?Math.Max(far,h.Z1+1.2f):Math.Min(far,h.Z0-1.2f);
            doorways.Add((x,z,to,Math.Abs(far-z)));if(Math.Abs(far-z)>1)sheets.Add((x-1.5f,x+1.5f,Math.Min(z,far),Math.Max(z,far),Base+.016f,Part.Cobbles));
            Work(x,z+to,false,on=>
            {
                var f=new Face(on,o,side);foreach(int e in new[]{-1,1})f.Box(Part.Ashlar,e*1.75f-.3f,e*1.75f+.3f,0,2.9f,0,.95f);f.Box(Part.Ashlar,-2.05f,2.05f,2.5f,3.1f,0,.95f);f.Box(Part.Dark,-1.45f,1.45f,0,2.5f,0,.60f);
                f.Box(Part.Trim,-2.5f,2.5f,2.86f,3.12f,.9f,2.7f);f.Box(tone,-2.54f,2.54f,2.82f,3.16f,2.66f,2.76f);f.Picture(Part.Rooms,LitRoom,-1.40f,1.40f,.06f,2.44f,.612f);
            });
            Work(x,z+to,true,on=>
            {
                var f=new Face(on,o,side);foreach(float a in new[]{-1.40f,-.70f,0,.70f,1.40f})f.Box(Part.Metal,a-.03f,a+.03f,.03f,2.46f,.61f,.67f);foreach(float y in new[]{.05f,2.1f,2.44f})f.Box(Part.Metal,-1.42f,1.42f,y-.03f,y+.03f,.61f,.67f);
                foreach(int e in new[]{-1,1}){f.Rod(Part.Metal,f.P(e*.10f,.85f,.72f),f.P(e*.10f,1.35f,.72f),.018f,.018f,6);f.Rod(Part.Metal,f.P(e*2.3f,0,2.55f),f.P(e*2.3f,2.86f,2.55f),.05f,.05f,8);}
                f.Box(Part.Lamp,-.6f,.6f,2.835f,2.862f,1.5f,1.75f);f.Box(Part.Metal,-1.95f,-1.65f,1.15f,1.55f,.95f,.99f);f.Box(Part.Dark,-1.92f,-1.68f,1.38f,1.52f,.99f,1.0f);
                // A mat, two pots and the number over the door.
                f.Box(Part.Dark,-1,1,.0f,.03f,.75f,1.75f);foreach(int e in new[]{-1,1}){f.Rod(Part.Curb,f.P(e*1.75f,0,1.35f),f.P(e*1.75f,.42f,1.35f),.20f,.26f,10,true);on(Part.Leaves).Bush(f.P(e*1.75f,.72f,1.35f),.34f,.36f,new Dice(number*7+e).Next);}
                Figures(number.ToString(),.62f,.9f,(u,v,g,t)=>f.Box(Part.Dark,u-g*.5f,u+g*.5f,3.72f+v-t*.5f,3.72f+v+t*.5f,.722f,.745f));
            });
            // A lamp where the way to the door begins.
            {float lx=x+2.4f,lz=z+to*Math.Min(6.4f,Math.Abs(far-z));if(Open(b,lx-.25f,lx+.25f,lz-.25f,lz+.25f))Light(lx,lz,Vector3.left);}
            foreach(int e in new[]{-1,1}){float px=x+e*2.3f,pz=z+to*2.55f;Stood("porch",px-.06f,px+.06f,pz-.06f,pz+.06f,2.8f);}
        }

        // ---- what stands in courts and parks ----

        private static void Beam(float x,float y,float z,float x1,float y1,float z1,float r,Part part,int sides=6)=>bars.Add((new Vector3(x,Base+y,z),new Vector3(x1,Base+y1,z1),r,r,part,sides));
        // Two towers with roofs, a bridge, a slide, a net to climb and steps, on a soft floor.
        private static void Playset(float x,float z,Part tone,bool floor=true)
        {
            if(floor)sheets.Add((x-3.2f,x+3.2f,z-2.7f,z+2.7f,Base+.022f,Part.Sand));const float deck=1.35f;
            foreach(float t in new[]{-1.3f,1.3f})
            {
                foreach(float i in new[]{-.6f,.6f})foreach(float j in new[]{-.6f,.6f})Beam(x+t+i,0,z+j,x+t+i,2.75f,z+j,.05f,Part.LineYellow,8);
                Box(x+t-.66f,x+t+.66f,deck-.10f,deck,z-.66f,z+.66f,Part.Wood);hips.Add((x+t-.9f,x+t+.9f,z-.9f,z+.9f,Base+2.72f,.75f,t<0?Part.RoofRed:tone));
                foreach(float j in new[]{-.62f,.62f})if(!(t>0&&j<0))Box(x+t-.58f,x+t+.58f,deck+.15f,deck+.70f,z+j-.03f,z+j+.03f,t<0?Part.LineYellow:Part.Panel);
            }
            Box(x-.68f,x+.68f,deck-.09f,deck-.02f,z-.42f,z+.42f,Part.Wood);foreach(float j in new[]{-.44f,.44f}){Beam(x-.7f,deck+.72f,z+j,x+.7f,deck+.72f,z+j,.03f,Part.Red);for(int k=-2;k<=2;k++)Beam(x+k*.28f,deck,z+j,x+k*.28f,deck+.72f,z+j,.012f,Part.Metal,4);}
            // The slide, with sides, down to the front.
            Work(x+1.3f,z-1.6f,false,on=>
            {
                Vector3 V(float a,float y,float d)=>new Vector3(x+1.3f+a,Base+y,z-d);var line=new[]{(.66f,deck),(1.0f,1.22f),(2.1f,.42f),(2.35f,.32f),(2.6f,.30f)};
                for(int k=1;k<line.Length;k++)
                {
                    var (d0,y0)=line[k-1];var (d1,y1)=line[k];on(Part.Panel).Quad(V(-.32f,y0,d0),V(-.32f,y1,d1),V(.32f,y1,d1),V(.32f,y0,d0),Vector3.up);on(Part.Panel).Quad(V(-.32f,y0-.04f,d0),V(.32f,y0-.04f,d0),V(.32f,y1-.04f,d1),V(-.32f,y1-.04f,d1),Vector3.down);
                    foreach(float e in new[]{-.34f,.34f})on(Part.Red).Rod(V(e,y0+.16f,d0),V(e,y1+.16f,d1),.05f,.05f,6);
                }
                foreach(float e in new[]{-.34f,.34f})on(Part.Metal).Rod(V(e,0,2.3f),V(e,.4f,2.3f),.03f,.03f,6);
            });
            // The net on one side, a ladder on the other.
            for(int k=0;k<=4;k++){float j=-.55f+k*.275f;Beam(x-2.75f,0,z+j,x-1.95f,deck,z+j,.018f,Part.Red,4);float u=k/4f;Beam(x-2.75f+.8f*u,deck*u,z-.58f,x-2.75f+.8f*u,deck*u,z+.58f,.018f,Part.Red,4);}
            foreach(float j in new[]{-.3f,.3f})Beam(x+2.45f,0,z+j,x+1.95f,deck+.5f,z+j,.025f,Part.Metal);for(int k=1;k<5;k++)Beam(x+2.45f-.1f*k-.02f,k*.29f,z-.3f,x+2.45f-.1f*k-.02f,k*.29f,z+.3f,.02f,Part.Metal);
            Stood("playset",x-2.75f,x+2.5f,z-.75f,z+.75f,2.7f);Stood("slide",x+.9f,x+1.7f,z-2.65f,z-.75f,.5f);
        }
        // A roof of beams with benches under it.
        private static void Shelter(float x,float z)
        {
            sheets.Add((x-2.9f,x+2.9f,z-2.2f,z+2.2f,Base+.022f,Part.Cobbles));
            foreach(float i in new[]{-2.3f,2.3f})foreach(float j in new[]{-1.5f,1.5f}){Beam(x+i,0,z+j,x+i,2.5f,z+j,.075f,Part.Wood,8);Stood("shelter",x+i-.08f,x+i+.08f,z+j-.08f,z+j+.08f,2.5f);}
            foreach(float j in new[]{-1.5f,1.5f})Box(x-2.7f,x+2.7f,2.46f,2.62f,z+j-.05f,z+j+.05f,Part.Wood);for(int k=0;k<=10;k++){float a=x-2.6f+k*.52f;Box(a-.035f,a+.035f,2.62f,2.74f,z-1.9f,z+1.9f,Part.Wood);}
            foreach(float j in new[]{-1.2f,1.2f}){Box(x-1.7f,x+1.7f,.40f,.47f,z+j-.21f,z+j+.21f,Part.Wood);foreach(float i in new[]{-1.4f,1.4f})Box(x+i-.06f,x+i+.06f,0,.40f,z+j-.18f,z+j+.18f,Part.Metal);Stood("bench",x-1.7f,x+1.7f,z+j-.21f,z+j+.21f,.47f);}
            Box(x-.65f,x+.65f,.66f,.72f,z-.4f,z+.4f,Part.Wood);Beam(x,0,z,x,.66f,z,.07f,Part.Metal,8);Stood("table",x-.65f,x+.65f,z-.4f,z+.4f,.72f);
        }
        // The machines to train on that stand in every park: to turn, to stride, to pull up.
        private static void Trainers(float x,float z)
        {
            sheets.Add((x-3.1f,x+3.1f,z-1.9f,z+1.9f,Base+.022f,Part.Plaza));
            // Striding.
            {float a=x-2.1f;foreach(float e in new[]{-.55f,.55f})Beam(a+e,0,z,a+e,1.45f,z,.055f,Part.LineYellow,8);Beam(a-.6f,1.4f,z,a+.6f,1.4f,z,.05f,Part.LineYellow,8);foreach(float e in new[]{-.25f,.25f}){float s=e<0?-.22f:.22f;Beam(a+e,1.35f,z,a+e,.25f,z+s,.03f,Part.RoofGreen);Box(a+e-.10f,a+e+.10f,.19f,.25f,z+s-.2f,z+s+.2f,Part.Dark);}Stood("trainer",a-.6f,a+.6f,z-.1f,z+.1f,1.45f);}
            // Turning at the waist, three around one post.
            {Beam(x,0,z,x,1.35f,z,.06f,Part.LineYellow,8);for(int k=0;k<3;k++){double t=k*Math.PI*2/3;float c=(float)Math.Cos(t),s=(float)Math.Sin(t);Beam(x+c*.55f,0,z+s*.55f,x+c*.55f,.14f,z+s*.55f,.20f,Part.RoofGreen,12);bars.Add((new Vector3(x+c*.55f,Base+.14f,z+s*.55f),new Vector3(x+c*.55f,Base+.16f,z+s*.55f),.2f,.02f,Part.Metal,12));Beam(x,1.2f,z,x+c*.32f,1.2f,z+s*.32f,.022f,Part.LineYellow);}Stood("trainer",x-.12f,x+.12f,z-.12f,z+.12f,1.35f);}
            // Bars to pull up on, one higher than the other.
            {float a=x+2;foreach(var (e,h) in new[]{(-.8f,2.3f),(.15f,2.3f),(.95f,1.7f)}){Beam(a+e,0,z,a+e,h,z,.05f,Part.LineYellow,8);Stood("bar",a+e-.06f,a+e+.06f,z-.06f,z+.06f,h);}Beam(a-.8f,2.2f,z,a+.15f,2.2f,z,.022f,Part.Metal);Beam(a+.15f,1.6f,z,a+.95f,1.6f,z,.022f,Part.Metal);}
            // How to use them, on a board.
            foreach(float e in new[]{-.35f,.35f})Beam(x-1f+e,0,z+1.6f,x-1f+e,1.7f,z+1.6f,.03f,Part.Metal);Box(x-1.4f,x-.6f,.85f,1.65f,z+1.58f,z+1.62f,Part.Panel);Stood("board",x-1.4f,x-.6f,z+1.56f,z+1.64f,1.7f);
        }
        // Bicycles under a bent roof.
        private static void Racks(float x,float z,int to,Part tone)
        {
            sheets.Add((x-3.1f,x+3.1f,z-1.3f,z+1.3f,Base+.022f,Part.Plaza));float back=z-to*1.05f;
            foreach(float i in new[]{-2.8f,0,2.8f}){Beam(x+i,0,back,x+i,2.05f,back,.045f,Part.Metal,8);Beam(x+i,2.05f,back,x+i,2.35f,back+to*2.0f,.035f,Part.Metal);Stood("rack",x+i-.06f,x+i+.06f,back-.06f,back+.06f,2.05f);}
            Work(x,z,false,on=>{Vector3 V(float a,float y,float d)=>new Vector3(x+a,Base+y,back+to*d);Vector3 last0=V(-3,1.95f,-.3f),last1=V(3,1.95f,-.3f);foreach(var (d,y) in new[]{(.3f,2.18f),(1f,2.33f),(2.1f,2.42f)}){var a=V(-3,y,d);var c=V(3,y,d);on(tone).Quad(last0,a,c,last1,Vector3.up);on(Part.Trim).Quad(last0+Vector3.down*.03f,last1+Vector3.down*.03f,c+Vector3.down*.03f,a+Vector3.down*.03f,Vector3.down);last0=a;last1=c;}});
            Beam(x-2.7f,.35f,back+to*.35f,x+2.7f,.35f,back+to*.35f,.025f,Part.Metal);for(int k=0;k<7;k++){float a=x-2.4f+k*.8f;if(dice.Next()<.72f)Bicycle(new Vector3(a+dice.Range(-.08f,.08f),Base+.022f,z+to*.05f),Vector3.forward*to,dice);}
            Stood("bicycles",x-2.8f,x+2.8f,z-.75f,z+.85f,1);
        }
        // Where the houses bring what can be used again: a row of bins by kind under a roof, sacks beside them.
        private static void Sorting(float x,float z,int to)
        {
            sheets.Add((x-3,x+3,z-1.6f,z+1.6f,Base+.022f,Part.Plaza));float back=z-to*1.2f;foreach(float i in new[]{-2.8f,2.8f})foreach(float j in new[]{-1.2f,1.2f}){Beam(x+i,0,z+j,x+i,2.3f,z+j,.045f,Part.Metal);Stood("sorting",x+i-.06f,x+i+.06f,z+j-.06f,z+j+.06f,2.3f);}
            Box(x-3,x+3,2.3f,2.40f,z-1.45f,z+1.45f,Part.RoofTile);Box(x-2.8f,x+2.8f,.1f,1.7f,back-.03f,back+.03f,Part.Trim);
            var kinds=new[]{Part.Panel,Part.RoofGreen,Part.LineYellow,Part.Red,Part.Trim,Part.RoofTile};for(int k=0;k<6;k++)
            {float a=x-2.25f+k*.9f,m=back+to*.55f;Box(a-.36f,a+.36f,.06f,1.0f,m-.34f,m+.34f,kinds[k]);Box(a-.39f,a+.39f,1.0f,1.07f,m-.37f,m+.37f,Part.Dark);Box(a-.2f,a+.2f,.72f,.86f,m+to*.34f,m+to*.352f,Part.Dark);Box(a-.3f,a+.3f,1.18f,1.5f,back+to*.03f,back+to*.05f,kinds[k]);}
            Stood("bins",x-2.65f,x+2.65f,Math.Min(back,back+to*.95f),Math.Max(back,back+to*.95f),1.7f);
        }
        // Animals on springs and a seesaw.
        private static void Riders(float x,float z)
        {
            sheets.Add((x-3,x+3,z-1.8f,z+1.8f,Base+.022f,Part.Sand));
            for(int k=0;k<2;k++)
            {
                float a=x-2.2f+k*1.7f;var skin=k==0?Part.LineYellow:Part.Panel;for(int s=0;s<5;s++)Beam(a-(s%2==0?.08f:-.08f),.05f+s*.08f,z,a+(s%2==0?.08f:-.08f),.13f+s*.08f,z,.025f,Part.Metal);
                Box(a-.10f,a+.10f,.45f,.82f,z-.42f,z+.38f,skin);Box(a-.09f,a+.09f,.78f,1.16f,z+.24f,z+.56f,skin);Box(a-.12f,a+.12f,.80f,.86f,z-.38f,z+.10f,Part.Red);Beam(a-.26f,.95f,z+.2f,a+.26f,.95f,z+.2f,.02f,Part.Metal);foreach(float e in new[]{-.095f,.095f})Box(a+e-.004f,a+e+.004f,1.0f,1.06f,z+.40f,z+.46f,Part.Dark);
                Stood("rider",a-.14f,a+.14f,z-.42f,z+.56f,1.1f);
            }
            float c=x+1.9f;Beam(c-.15f,.0f,z,c-.15f,.55f,z,.05f,Part.Metal);Beam(c+.15f,.0f,z,c+.15f,.55f,z,.05f,Part.Metal);Beam(c,.32f,z-1.6f,c,.78f,z+1.6f,.06f,Part.Red,8);foreach(int e in new[]{-1,1}){float y=.55f+e*.215f;Box(c-.16f,c+.16f,y+.05f,y+.09f,z+e*1.5f-.17f,z+e*1.5f+.17f,Part.Dark);Beam(c-.2f,y+.32f,z+e*1.22f,c+.2f,y+.32f,z+e*1.22f,.018f,Part.Metal);Beam(c,y,z+e*1.22f,c,y+.32f,z+e*1.22f,.018f,Part.Metal);}
            Stood("seesaw",c-.2f,c+.2f,z-1.65f,z+1.65f,.75f);
        }
        // In the parks, near the paths and before the trees.
        private static void Meadow(SpatialCity.Block b)
        {
            float mx=(float)(b.X0+b.X1)*.5f,mz=(float)(b.Z0+b.Z1)*.5f;int made=0;
            for(int ring=0;ring<7;ring++)foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
            {
                float x=mx+i*(9.5f+ring*5.5f),z=mz+j*(ring%2==0?7.2f:14.4f);if(!Open(b,x-3.2f,x+3.2f,z-2.7f,z+2.7f)||made>9)continue;
                switch(made++%5){case 0:Playset(x,z,Part.RoofGreen);break;case 1:Trainers(x,z);break;case 2:Shelter(x,z);break;case 3:Riders(x,z);break;default:FlowerBed(x-2.6f,x+2.6f,z-1.1f,z+1.1f,made);yard.Add(("flowers",x-2.6f,x+2.6f,z-1.1f,z+1.1f));break;}
            }
            // Flowers in the corners where the paths meet.
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){float x=mx+i*6.6f,z=mz+j*4.2f;if(Open(b,x-1.6f,x+1.6f,z-1,z+1)){FlowerBed(x-1.6f,x+1.6f,z-1,z+1,made+i+j);yard.Add(("flowers",x-1.6f,x+1.6f,z-1,z+1));}}
        }
        // The small gardens have a playground already; more of it, and shade for those who wait.
        private static void Corner(SpatialCity.Block b)
        {
            float x0=(float)(b.X0+b.Walk),x1=(float)(b.X1-b.Walk),z0=(float)(b.Z0+b.Walk),z1=(float)(b.Z1-b.Walk),mz=(z0+z1)*.5f;int made=b.Id;
            for(float x=x0+5;x<x1-4;x+=4)foreach(float z in new[]{z0+5.5f,mz-6.4f,mz+6.4f,z1-5.5f})
            {
                bool path=false;foreach(float p in new[]{.3f,.7f})path|=Math.Abs(x-x0-(x1-x0)*p)<4.8f;if(path||Math.Abs(z-mz)<4.6f||!Open(b,x-3.2f,x+3.2f,z-2.7f,z+2.7f))continue;
                switch(made++%4){case 0:Trainers(x,z);break;case 1:Shelter(x,z);break;case 2:Riders(x,z);break;default:FlowerBed(x-2.6f,x+2.6f,z-1.1f,z+1.1f,made);yard.Add(("flowers",x-2.6f,x+2.6f,z-1.1f,z+1.1f));break;}
            }
        }

        // ---- the small houses ----

        private static float DoorAt(Building h){int side=h.Door;float a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1;return a0+(a1-a0)*(h.Seed%3==0?.28f:h.Seed%3==1?.5f:.72f);}
        // A door of glass and steel instead of a plain leaf, a bell board, post boxes, the number of the house, and the yellow pipes of the gas.
        private static void Doorstep(Building h)
        {
            int side=h.Door;float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,at=DoorAt(h);var o=side<2?new Vector3(plane,Base,at):new Vector3(at,Base,plane);int seed=h.Seed&0xffff;
            var probe=new Face(null,o,side);float sign=side<2?probe.R.z:probe.R.x,e0=((side<2?h.Z0:h.X0)-at)*sign,e1=((side<2?h.Z1:h.X1)-at)*sign,left=Math.Min(e0,e1),right=Math.Max(e0,e1);var leaf=new[]{Part.Metal,Part.Dark,Part.Wood,Part.Wood}[seed%4];
            // Only on the wall itself, never over a window.
            var gap=OpeningOf(h.Style);float a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1;int bays=Math.Max(2,(int)Math.Round((a1-a0)/BayWidth));float scale=(a1-a0)/bays/BayWidth;
            bool Wall(float p,float q){float u=at+Math.Min(p*sign,q*sign),v=at+Math.Max(p*sign,q*sign);if(u<a0+.05f||v>a1-.05f)return false;for(int k=0;k<bays;k++)if(v>a0+(k*BayWidth+gap.X0)*scale-.16f&&u<a0+(k*BayWidth+gap.X1)*scale+.16f)return false;return true;}
            float boxes=float.NaN;int columns=0;foreach(int n in new[]{3,2,1})for(float t=.98f;t<3.4f&&columns==0;t+=.1f)foreach(int e in new[]{-1,1}){float l=e<0?-t-n*.27f:t;if(columns==0&&Wall(l,l+n*.27f)){boxes=l;columns=n;}}
            Work(o.x,o.z,true,on=>
            {
                var f=new Face(on,o,side);f.Picture(Part.Rooms,LitRoom,-.44f,.44f,.75f,2.10f,.136f);f.Box(leaf,-.70f,-.44f,.06f,2.24f,.13f,.165f);f.Box(leaf,.44f,.70f,.06f,2.24f,.13f,.165f);f.Box(leaf,-.44f,.44f,.06f,.75f,.13f,.165f);f.Box(leaf,-.44f,.44f,2.10f,2.24f,.13f,.165f);f.Box(leaf,-.02f,.02f,.75f,2.10f,.137f,.16f);
                f.Rod(Part.Metal,f.P(.52f,.95f,.21f),f.P(.52f,1.35f,.21f),.016f,.016f,6);f.Box(Part.Dark,.46f,.58f,1.42f,1.60f,.165f,.185f);
                // One step, the bells, the post boxes: three by however many flats there are.
                f.Box(Part.Ashlar,-.95f,.95f,.0f,.055f,.1f,.55f);f.Box(Part.Metal,.74f,.90f,1.25f,1.62f,.10f,.13f);f.Box(Part.Dark,.765f,.875f,1.48f,1.59f,.13f,.134f);
                int rows=columns==1?4:Math.Min(3,Math.Max(2,h.Floors-1));for(int r=0;r<rows;r++)for(int c=0;c<columns;c++){float a=boxes+c*.27f,y=1.02f+r*.22f;f.Box(seed%2==0?Part.Metal:Part.Trim,a+.01f,a+.26f,y,y+.20f,0,.12f);f.Box(Part.Dark,a+.05f,a+.22f,y+.13f,y+.155f,.12f,.123f);}
                f.Box(Part.RoofTile,-.20f,.20f,2.28f,2.48f,.10f,.115f);Figures((3+seed%88).ToString(),.15f,.9f,(u,v,g,t)=>f.Box(Part.Trim,u-g*.5f,u+g*.5f,2.38f+v-t*.5f,2.38f+v+t*.5f,.115f,.119f));
                // Gas: a pipe up the wall near the corner, with a meter for each floor.
                float edge=seed%2==0?left+.24f:right-.24f;float top=Math.Min(h.Top-Base-.5f,16.5f);f.Rod(Part.LineYellow,f.P(edge,.35f,.09f),f.P(edge,top,.09f),.022f,.022f,6);f.Rod(Part.LineYellow,f.P(edge,.36f,.09f),f.P(edge,.36f,0),.022f,.022f,6);
                for(int s=0;s<h.Floors&&1.35f+s*FloorHeight<top;s++){float y=1.35f+s*FloorHeight;f.Box(Part.Trim,edge-.12f,edge+.12f,y-.30f,y,.05f,.20f);f.Box(Part.Dark,edge-.07f,edge+.07f,y-.12f,y-.04f,.20f,.204f);}
                // Cables that somebody once led along the wall.
                float y0=2.86f+(seed%5)*.03f;f.Rod(Part.Cable,f.P(left+.1f,y0,.03f),f.P(right-.1f,y0+.06f,.03f),.011f,.011f,4);f.Rod(Part.Cable,f.P(left+.1f,y0+.05f,.03f),f.P(right-.1f,y0+.03f,.03f),.009f,.009f,4);
            });
        }

        // ---- bare walls and wide roofs ----

        // The narrow side of a house that looks over its lower neighbour: joints, small windows of the bathrooms, a down pipe, here and there a poster.
        private static void Gables(Building h)
        {
            // A side of its own for each turn: it is drawn later.
            foreach(int side in new[]{0,1,2,3})
            {
                if((h.Blind>>side&1)==0)continue;float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1,low=0;
                foreach(var o in houses)
                {
                    if(o==h||!o.Solid)continue;float near=side==0?o.X1-h.X0:side==1?h.X1-o.X0:side==2?o.Z1-h.Z0:h.Z1-o.Z0,b0=side<2?o.Z0:o.X0,b1=side<2?o.Z1:o.X1;if(Math.Abs(near)>1.1f||b1<a0+.4f||b0>a1-.4f)continue;low=Math.Max(low,o.Top-Base+1);
                }
                float top=h.Top-Base-.3f,wide=a1-a0;if(top-low<3.4f||wide<5)continue;var at=side<2?new Vector3(plane,Base,(a0+a1)*.5f):new Vector3((a0+a1)*.5f,Base,plane);int seed=h.Seed*5+side;float half=wide*.5f;
                bool poster=low>3&&top-low>9&&wide>8&&Math.Abs(seed)%4==0;float bill=poster?(seed%8<4?half*.35f:-half*.35f):0;if(poster)bills.Add((at+Vector3.up*(low+(top-low)*.5f),MapBuilder.Normal(side)));
                Work(at.x,at.z,false,on=>
                {
                    var f=new Face(on,at,side);float first=(float)Math.Ceiling((low-ShopHeight)/FloorHeight)*FloorHeight+ShopHeight;
                    for(float y=first;y<top;y+=FloorHeight){f.Box(Part.Trim,-half,half,y-.05f,y+.05f,0,.045f);}
                    for(float y=first;y+2.3f<top;y+=FloorHeight)foreach(float a in wide>11?new[]{-half*.42f,half*.42f}:new[]{half*.3f})
                    {if(poster&&Math.Abs(a-bill)<3.1f)continue;f.Box(Part.Trim,a-.50f,a+.50f,y+1.15f,y+2.15f,0,.07f);f.Quad(Part.TowerGlazing,f.P(a-.40f,y+1.25f,.076f),f.P(a-.40f,y+2.05f,.076f),f.P(a+.40f,y+2.05f,.076f),f.P(a+.40f,y+1.25f,.076f),f.N);}
                    foreach(float a in new[]{-half+.35f,half-.35f})f.Box(Part.Metal,a-.055f,a+.055f,low,top,0,.13f);
                    if(!poster)return;float m=low+(top-low)*.5f;f.Box(Part.Dark,bill-2.3f,bill+2.3f,m-3.35f,m+3.35f,.02f,.16f);f.Picture(Part.Boards,PosterPatch(Math.Abs(seed/4)%4),bill-2.2f,bill+2.2f,m-3.25f,m+3.25f,.168f);foreach(int e in new[]{-1,1})f.Box(Part.Lamp,bill+e*1.2f-.2f,bill+e*1.2f+.2f,m+3.5f,m+3.56f,.5f,.7f);
                });
            }
        }
        // Wide flat roofs: panels in the sun, ducts and coolers, or a garden for the breaks.
        private static void WideRoof(Building h)
        {
            float w=h.X1-h.X0,q=h.Z1-h.Z0;if(w<15||q<11||Carries(h)||SetBack(h,out _,out _,out _,out _)||h.Style==Style.Apartment&&h.Floors>40)return;
            foreach(var o in houses)if(o!=h&&o.Top>=h.Top&&o.X0<h.X1&&o.X1>h.X0&&o.Z0<h.Z1&&o.Z1>h.Z0)return;
            // Where the house over the stairs stands, see RoofScape.
            var d=new Dice(h.Seed*13+5);float hx=Math.Min(2.3f,w*.24f),hz=Math.Min(2.1f,q*.24f),rx=d.Range(h.X0+hx+.6f,h.X1-hx-.6f),rz=d.Range(h.Z0+hz+.6f,h.Z1-hz-.6f);
            float left=rx-hx-h.X0,right=h.X1-rx-hx,x0=left>right?h.X0+1.2f:rx+hx+1,x1=left>right?rx-hx-1:h.X1-1.2f,z0=h.Z0+1.3f,z1=h.Z1-1.3f;if(x1-x0<5)return;if(x1-x0>24)x1=x0+24;if(z1-z0>18)z1=z0+18;
            float y=h.Top-Base;int kind=Math.Abs(h.Seed/3)%4;var own=new Dice(h.Seed*31+9);
            Work((x0+x1)*.5f,(z0+z1)*.5f,false,on=>
            {
                void B(Part p,float a0,float a1,float b0,float b1,float c0,float c1)=>on(p).Box(a0,a1,Base+y+b0,Base+y+b1,c0,c1,true);
                if(kind<2)
                {
                    // Rows of panels that lean to the south, on rails.
                    for(float z=z0+1.4f;z<z1-1.6f;z+=2.7f)
                    {
                        Vector3 V(float x,float up,float dz)=>new Vector3(x,Base+y+up,z+dz);on(Part.TowerGlazing).Quad(V(x0,.35f,-.8f),V(x0,1.25f,.8f),V(x1,1.25f,.8f),V(x1,.35f,-.8f),new Vector3(0,1.6f,-.9f));on(Part.Metal).Quad(V(x0,.32f,-.8f),V(x1,.32f,-.8f),V(x1,1.22f,.8f),V(x0,1.22f,.8f),new Vector3(0,-1.6f,.9f));
                        for(float x=x0;x<=x1+.01f;x+=(x1-x0)/Math.Max(2,(int)((x1-x0)/2.2f)))on(Part.Trim).Quad(V(x-.03f,.36f,-.81f),V(x-.03f,1.26f,.79f),V(x+.03f,1.26f,.79f),V(x+.03f,.36f,-.81f),new Vector3(0,1.6f,-.9f));foreach(float x in new[]{x0+.3f,x1-.3f}){B(Part.Metal,x-.03f,x+.03f,0,1.2f,z+.72f,z+.78f);B(Part.Metal,x-.03f,x+.03f,0,.35f,z-.76f,z-.70f);}
                    }
                }
                else if(kind==2)
                {
                    // A duct that bends across the roof, and coolers with a fan on top.
                    float mz=(z0+z1)*.5f,n=x0+2;B(Part.Metal,x0,x1,.35f,.95f,mz-.35f,mz+.35f);B(Part.Metal,n-.35f,n+.35f,.352f,.948f,mz+.35f,z1-.5f);for(float x=x0+.6f;x<x1;x+=2.4f){B(Part.Metal,x-.04f,x+.04f,0,.35f,mz-.3f,mz+.3f);B(Part.Trim,x-.05f,x+.05f,.32f,.98f,mz-.38f,mz+.38f);}
                    for(float x=x0+1.6f;x<x1-1.3f;x+=3.1f){float z=z0+1.5f;B(Part.Trim,x-1.2f,x+1.2f,.2f,1.9f,z-1.1f,z+1.1f);B(Part.Dark,x-1.21f,x+1.21f,.5f,1.4f,z-.9f,z+.9f);var c=new Vector3(x,Base+y+1.9f,z);on(Part.Metal).Rod(c,c+Vector3.up*.35f,.85f,.85f,14,false);on(Part.Dark).Disc(c+Vector3.up*.2f,Vector3.up,.83f,14);}
                }
                else
                {
                    // Boards, beds with bushes and benches in the shade.
                    float mz=(z0+z1)*.5f;on(Part.Grass).Quad(new Vector3(x0,Base+y+.05f,z0),new Vector3(x0,Base+y+.05f,z1),new Vector3(x1,Base+y+.05f,z1),new Vector3(x1,Base+y+.05f,z0),Vector3.up);B(Part.Wood,x0,x1,.0f,.10f,mz-1.3f,mz+1.3f);
                    for(float x=x0+.8f;x<x1-.5f;x+=1.5f)foreach(float z in new[]{z0+.7f,z1-.7f})on(Part.Leaves).Bush(new Vector3(x,Base+y+.42f,z),.62f,.55f,own.Next);
                    float px=(x0+x1)*.5f;foreach(float i in new[]{-1.8f,1.8f})foreach(float j in new[]{-1.2f,1.2f})B(Part.Wood,px+i-.06f,px+i+.06f,.1f,2.5f,mz+j-.06f,mz+j+.06f);for(int k=0;k<=8;k++)B(Part.Wood,px-2.1f+k*.525f-.04f,px-2.1f+k*.525f+.04f,2.5f,2.62f,mz-1.6f,mz+1.6f);foreach(float j in new[]{-1f,1f})B(Part.Wood,px-1.4f,px+1.4f,.45f,.52f,mz+j-.2f,mz+j+.2f);
                }
            });
        }
    }
}
