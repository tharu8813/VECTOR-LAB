using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The rooms of the tower on the hill: the hall at its foot, the deck with the view, the shaft and the cabin of the lift.
    public sealed partial class ShopRooms
    {
        private Vector3 Middle=>new Vector3(W*.5f,0,D*.5f);
        // Away from the middle: 0 towards the way in, then round to the right.
        private static Vector3 Ray(double t)=>new Vector3((float)Math.Sin(t),0,-(float)Math.Cos(t));
        private void Face_(double t,float r,bool inwards=true){var ray=Ray(t);o=Middle+ray*r;out_=inwards?ray*-1:ray;along=new Vector3(-out_.z,0,out_.x);length=0;}
        // A round floor or ceiling with a square hole for the lift.
        private void Plate(float y,bool up,int cell,float hole,float r,float shade=1,float glow=-1,int inner=-1,float to=0)
        {
            var n=up?Vector3.up:Vector3.down;var m=Middle+Vector3.up*y;const float first=2.9f;if(inner<0)inner=cell;Vector3 Edge(double t){var v=Ray(t);return m+v*(hole/Math.Max(.01f,Math.Max(Math.Abs(v.x),Math.Abs(v.z))));}
            const int all=72;for(int i=0;i<all;i++){double a=i*Math.PI/36,b=a+Math.PI/36;float u=i%6/6f;Face(Edge(a),m+Ray(a)*first,m+Ray(b)*first,Edge(b),n,Cell(inner).Cut(u,0,u+1/6f,.95f),shade,glow);}
            int rings=(int)Math.Ceiling((r-first)/1.2f);float deep=(r-first)/rings;
            for(int k=0;k<rings;k++)
            {
                float r0=first+k*deep,r1=r0+deep;int kind=r0<to?inner:cell;// The same cuts in every ring, so that no light comes through between them.
                float want=r1*2*(float)Math.PI/1.2f;int part=want<21?4:want<30?3:want<54?2:1;
                for(int i=0;i<all;i++){double a=i*Math.PI/36,b=a+Math.PI/36;float u=i%part/(float)part;Face(m+Ray(a)*r0,m+Ray(a)*r1,m+Ray(b)*r1,m+Ray(b)*r0,n,Cell(kind).Cut(u,0,u+1f/part,1),shade,glow);}
            }
        }
        // A band of light in the ceiling.
        private void Halo(float r,float wide,float glow)
        {for(int i=0;i<48;i++){double a=i*Math.PI/24,b=a+Math.PI/24;var m=Middle+Vector3.up*(Tall-.02f);Face(m+Ray(a)*(r-wide),m+Ray(a)*(r+wide),m+Ray(b)*(r+wide),m+Ray(b)*(r-wide),Vector3.down,Ink(Warm),1,glow);}}
        // The walls round the lift with its door towards the way in.
        private void LiftCore(int cell,int front)
        {
            const float c=SpatialCityTower.Core,g=SpatialCityTower.Gap,h=SpatialCityTower.DoorHigh;ghost=true;float x=W*.5f,z=D*.5f;
            Put(x,z-c,0);Panel2(-c,-g,0,Tall,0,front);Panel2(g,c,0,Tall,0,front);Panel2(-g,g,h,Tall,0,front);
            foreach(int s in new[]{-1,1}){Face(P(s*g,0,0),P(s*g,h,0),P(s*g,h,-.33f),P(s*g,0,-.33f),along*-s,Ink(Steel),1);Box(s>0?g:-g-.09f,s>0?g+.09f:-g,0,h+.09f,0,.03f,Ink(Graphite));}
            Face(P(-g,h,0),P(-g,h,-.33f),P(g,h,-.33f),P(g,h,0),Vector3.down,Ink(Steel),1);Box(-g,g,h,h+.09f,0,.03f,Ink(Graphite));
            // The button, and the lamp over the door.
            Box(.88f,1.0f,.98f,1.24f,0,.02f,Ink(Graphite),Ink(Steel));Front(.91f,.97f,1.10f,1.18f,.024f,Ink(Warm),1,1.7f);Sign_(0,h+.42f,.03f,1.7f,14);Box(-c,c,0,.09f,0,.012f,Ink(Graphite));
            for(int d=1;d<4;d++){Put(d==1?x:d==2?x+c:x-c,d==1?z+c:z,d);Panel2(-c,c,0,Tall,0,cell);Box(-c,c,0,.09f,0,.012f,Ink(Graphite));}ghost=false;
        }
        private void Windows(float r,bool door,float sill,int ink)
        {
            ghost=true;for(int i=0;i<36;i++)
            {
                Face_((i+.5)*Math.PI/18,r);Box(-.045f,.045f,0,Tall,-.05f,.06f,Ink(ink));float half=r*.0876f;Face_(i*Math.PI/18,r*.9962f);
                Box(-half,half,Tall-.22f,Tall,-.05f,.05f,Ink(ink),1,true);if(i==0&&door)continue;Box(-half,half,0,sill,-.05f,.07f,Ink(ink));
            }
            ghost=false;
        }
        // ---- Boards out of TowerSign.png, which tools/SurfaceMaps/tower.cjs draws ----

        // 0 to 15 signs, 16 the city by night, 17 how high it is, 18 what there is on each floor, 19 spring, 20 snow.
        private static void TowerPlace(int number,out float x,out float y,out float w,out float h)
        {if(number<16){x=number%2*1024;y=number/2*157;w=1024;h=156;}else if(number==16){x=0;y=1260;w=2048;h=391;}else{x=(number-17)*512;y=1656;w=512;h=391;}}
        public static float SignHigh(int number,float wide){TowerPlace(number,out _,out _,out float w,out float h);return wide*h/w;}
        public static void TowerBoard(MapBuilder into,Vector3 middle,Vector3 right,Vector3 way,float wide,int number,float light)
        {
            TowerPlace(number,out float px,out float py,out float pw,out float ph);float u0=(px+1.5f)/2048,u1=(px+pw-1.5f)/2048,v1=1-(py+1.5f)/2048,v0=1-(py+ph-1.5f)/2048;var x=right*(wide*.5f);var y=Vector3.up*(wide*ph/pw*.5f);
            into.Quad(middle-x-y,middle-x+y,middle+x+y,middle+x-y,way,new Vector3(u0,v0,light),new Vector3(u0,v1,light),new Vector3(u1,v1,light),new Vector3(u1,v0,light));
        }
        private void Sign_(float a,float y,float w,float wide,int number,float light=1.15f,int rim=Graphite)
        {if(plan)return;float h=SignHigh(number,wide)*.5f;bool was=ghost;ghost=true;Box(a-wide*.5f-.03f,a+wide*.5f+.03f,y-h-.03f,y+h+.03f,w-.03f,w,Ink(rim),1,true);ghost=was;TowerBoard(Boards,P(a,y,w+.004f),along,out_,wide,number,light);}
        // One on two wires, to be read from both sides.
        private void Above(float x,float z,int dir,float y,float wide,int number)
        {float h=SignHigh(number,wide)*.5f;foreach(int d in new[]{dir,dir^1}){Put(x,z,d);Sign_(0,y,.03f,wide,number,1.25f);}Put(x,z,dir);ghost=true;foreach(float s in new[]{-.42f,.42f})Box(s*wide-.006f,s*wide+.006f,y+h,Tall,-.006f,.006f,Ink(Steel));ghost=false;}
        // Somebody who works here, and what one gets from them.
        private void Clerk(float x,float z,Vector3 way,int sells)
        {int n=Points.Count;Person(x,z,way,TownPeople.Kind.Idle,true);if(Points.Count>n){var p=Points[n];Points[n]=new Point(p.What,p.At,p.Way,sells);}}
        // A round bed of plants with a bench about it.
        private void Bed_(float x,float z,float r)
        {
            Put(x,z,0);Round(0,0,0,.62f,r*.62f,r*.66f,Ink(White),Ink(37),20);ghost=true;const int n=8;for(int i=0;i<n;i++){double a=(i+.5)*2*Math.PI/n;var ray=Ray(a);o=new Vector3(x,0,z)+ray*(r*.86f);out_=ray;along=new Vector3(-ray.z,0,ray.x);float h=r*.40f;Box(-h,h,.38f,.44f,-r*.2f,r*.2f,Cell(11),Cell(11),1,true);Box(-.03f,.03f,0,.38f,-r*.12f,r*.12f,Ink(Graphite));if(i%2==0)Points.Add(new Point(Use.Seat,o+ray*.05f,ray,0));}ghost=false;
            Blocks.Add(new Block(x-r*.9f,x+r*.9f,0,.44f,z-r*.9f,z+r*.9f));for(int i=0;i<3;i++){var ray=Ray(i*2.1);Plant(x+ray.x*r*.26f,z+ray.z*r*.26f,1.5f+.25f*i,i,White);}
        }
        // Lamps that hang in a ring.
        private void Drops_(float r,int n,float y,int shade){for(int i=0;i<n;i++){var p=Middle+Ray((i+.5)*2*Math.PI/n)*r;Pendant(p.x,p.z,y,shade);}}
        // Slats of wood under the ceiling, like the rays of a fan.
        private void Slats(float r0,float r1,int n){ghost=true;for(int i=0;i<n;i++){var ray=Ray(i*2*Math.PI/n);o=Middle+ray*((r0+r1)*.5f);out_=ray;along=new Vector3(-ray.z,0,ray.x);float h=(r1-r0)*.5f;Box(-.035f,.035f,Tall-.20f,Tall-.02f,-h,h,Ink(LightWood),Ink(MidWood),1.15f,true);}ghost=false;}
        private void TowerLobby()
        {
            ambient=.50f;float x=W*.5f,z=D*.5f,r=W*.5f;Plate(0,true,3,SpatialCityTower.Core,r,1.08f,-1,0,4.7f);Plate(Tall,false,4,SpatialCityTower.Core,r,1.12f);Slats(3.2f,6.2f,60);Halo(2.9f,.05f,1.9f);Halo(6.5f,.08f,1.9f);Halo(9.6f,.05f,1.7f);LiftCore(6,3);Windows(r-.12f,true,.16f,Graphite);
            // Brass in the floor about the wood and from the door to the lift.
            ghost=true;for(int i=0;i<72;i++){double a=(i+.5)*Math.PI/36;Face_(a,4.72f);Face(P(-.21f,.006f,-.03f),P(-.21f,.006f,.03f),P(.21f,.006f,.03f),P(.21f,.006f,-.03f),Vector3.up,Ink(Gold),1.1f);}Put(x,z-r+1.1f,0);Box(-1.2f,1.2f,.004f,.012f,-.8f,.8f,Ink(Graphite));foreach(int s in new[]{-1,1}){Put(x+s*1.05f,z-7.6f,0);Box(-.025f,.025f,.004f,.010f,-2.2f,2.2f,Ink(Gold));}ghost=false;
            // On the other sides of the lift: the city by night, the floors and how high it all is.
            foreach(int d in new[]{1,2,3}){Put(d==1?x:d==2?x+SpatialCityTower.Core:x-SpatialCityTower.Core,d==1?z+SpatialCityTower.Core:z,d);if(d==1){Sign_(0,2.62f,.05f,3.3f,16,1.45f);Sign_(-.82f,1.25f,.05f,1.5f,19,1.3f);Sign_(.82f,1.25f,.05f,1.5f,20,1.3f);}else Sign_(0,1.75f,.05f,2.3f,d==2?18:17,1.35f);}
            // The desk with somebody who knows everything about the tower.
            Put(x+6.4f,z-3.4f,3);Counter(-1.7f,1.7f,-.38f,.38f,11,3,1.02f);Box(-1.6f,1.6f,.18f,.22f,.385f,.395f,Ink(Warm),1);Box(.7f,1.3f,1.06f,1.10f,-.2f,.2f,Cell(47).Cut(.14f,.50f,.86f,.93f),Ink(Graphite));Clerk(x+7.3f,z-3.2f,ToDoor,0);Above(x+5.9f,z-3.4f,3,2.85f,2.4f,2);
            // Souvenirs: a till, tables and shelves full of bags, books and shirts.
            Put(x-7.9f,z-2.6f,2);Counter(-1.3f,1.3f,-.35f,.35f,6,11,1.0f);Clerk(x-8.8f,z-2.6f,FromDoor,2);Gondola(x-6.6f,x-4.4f,z+.7f,new[]{27,23},1.35f);Gondola(x-8.6f,x-6.4f,z+2.9f,new[]{29,24},1.35f);Above(x-6.6f,z-2.6f,2,2.85f,2.4f,3);
            // The tower itself, sixty times smaller, under glass.
            {
                float mz=z+7.2f;Put(x,mz,0);Round(0,0,0,.72f,1.02f,.98f,Ink(White),Cell(3),28);ghost=true;const float s=1/60f;void Piece(float y0,float y1,float r0,float r1,int ink,float glow=-1)=>Round(0,0,.72f+y0*s,.72f+y1*s,r0*s,r1*s,Ink(ink),Ink(White),20,1.1f,glow);
                Piece(0,5,14,14,Silver);Piece(5,9,9.6f,9.6f,MidWood);Piece(9,76,4.4f,3.5f,White);Piece(76,82,3.5f,11,White);Piece(82,86,11,11.4f,Warm,1.7f);Piece(86,87,12.2f,12.2f,White);Piece(87,90,10.8f,10.6f,Warm,1.7f);Piece(90,91,11.3f,11.3f,White);Piece(91,94,8.2f,8,Warm,1.6f);Piece(94,98,8,2.8f,White);Piece(98,108,2.8f,2.5f,Silver);for(int i=0;i<6;i++)Piece(108+i*8,116+i*8,1.7f-i*.22f,1.5f-i*.22f,i%2==0?Red:White);
                for(int i=0;i<8;i++){double a=(i+.5)*Math.PI/4;var ray=Ray(a);o=new Vector3(x,0,mz)+ray*.9f;out_=ray;along=new Vector3(-ray.z,0,ray.x);Box(-.012f,.012f,.72f,1.12f,-.012f,.012f,Ink(Steel));Box(-.35f,.35f,1.10f,1.125f,-.012f,.012f,Ink(Steel));}ghost=false;
            }
            Bed_(x+6.0f,z+4.6f,1.25f);Sofa(x-3.0f,z+8.6f,0,2.2f,DeepGreen);Sofa(x+3.0f,z+8.6f,0,2.2f,DeepGreen);foreach(int s in new[]{-1,1}){Put(x+s*3.0f,z+7.45f,0);Round(0,0,0,.40f,.05f,.05f,Ink(Graphite),Ink(Graphite),8);Round(0,0,.40f,.44f,.36f,.36f,Cell(11),Cell(11),18);Plant(x+s*4.7f,z+8.3f,1.8f,s+1,White);}
            foreach(int s in new[]{-1,1}){var p=Middle+Ray(s*.24)*(r-1.0f);Plant(p.x,p.z,1.7f,s+2,Graphite);}Plant(x-9.4f,z+3.6f,1.7f,3,White);Plant(x+9.6f,z+.4f,1.9f,0,White);
            foreach(float a in new[]{-7.2f,-5.6f})Pendant(x+a,z+.9f,2.5f,Black);for(int i=0;i<3;i++)Pendant(x+5.9f,z-4.4f+i,2.35f,Gold);
        }
        public const int Telescopes=8;
        private void TowerDeck()
        {
            ambient=.42f;float x=W*.5f,z=D*.5f,r=W*.5f;const float fence=SpatialCityTower.Fence;Plate(0,true,0,SpatialCityTower.Core,r-.2f,1,-1,3,4.8f);Plate(Tall,false,4,SpatialCityTower.Core,r-.2f,.95f);Slats(4.4f,8.4f,84);Halo(3.9f,.06f,1.9f);Halo(8.8f,.05f,1.7f);Halo(10.6f,.03f,1.4f);LiftCore(3,6);Windows(r-.38f,false,.22f,Graphite);
            ghost=true;for(int i=0;i<72;i++){double a=(i+.5)*Math.PI/36;Face_(a,4.82f);Face(P(-.215f,.006f,-.03f),P(-.215f,.006f,.03f),P(.215f,.006f,.03f),P(.215f,.006f,-.03f),Vector3.up,Ink(Gold),1.1f);}
            // The rail before the windows, with a light under its hand.
            for(int i=0;i<36;i++)
            {
                float half=fence*.0878f;Face_(i*Math.PI/18,fence);Box(-half,half,1.0f,1.05f,-.045f,.045f,Ink(DarkWood),1,true);Box(-half,half,.985f,1.0f,-.012f,.012f,Ink(Warm),1,true);foreach(float y in new[]{.3f,.55f,.8f})Box(-half,half,y,y+.022f,-.011f,.011f,Ink(Steel),1,true);Face_((i+.5)*Math.PI/18,fence);Box(-.02f,.02f,0,1.0f,-.02f,.02f,Ink(Steel));
                // Locks that people left here.
                if(i%4==1)for(int k=0;k<9;k++){Face_(i*Math.PI/18,fence);float a=-half+.12f+k*.19f,y=.72f-k%3*.02f;Box(a-.03f,a+.03f,y,y+.07f,.012f,.04f,Ink(k%5==0?Red:k%5==1?Gold:k%5==2?Navy:k%5==3?Green:Silver));}
            }
            ghost=false;
            for(int i=0;i<Telescopes;i++)
            {
                double t=(i+.5)*2*Math.PI/Telescopes;Face_(t,fence-.42f);var c=o;float s=.13f;Blocks.Add(new Block(c.x-s,c.x+s,0,1.5f,c.z-s,c.z+s));ghost=true;Round(0,0,0,.05f,.20f,.18f,Ink(Graphite),Ink(Graphite),14);Round(0,0,.05f,1.12f,.05f,.045f,Ink(Steel),Ink(Steel),10);
                Box(-.05f,.05f,1.10f,1.22f,-.06f,.06f,Ink(Graphite));Box(-.12f,.12f,1.20f,1.40f,-.24f,.16f,Ink(Silver),Ink(Silver),1,true);foreach(int e in new[]{-1,1}){Box(e*.06f-.035f,e*.06f+.035f,1.27f,1.34f,.16f,.22f,Ink(Black));Box(e*.06f-.045f,e*.06f+.045f,1.25f,1.35f,-.30f,-.24f,Ink(Black));}ghost=false;
                var stand=Middle+Ray(t)*(fence-1.02f);Points.Add(new Point(Use.Telescope,stand,Ray(t),i));
            }
            // Over the windows stands which way one looks.
            if(!plan)for(int i=0;i<4;i++)
            {
                var to=i==0?Vector3.forward:i==1?Vector3.right:i==2?Vector3.back:Vector3.left;double t=Math.Atan2(Vector3.Dot(to,SpatialCityTower.Right),-Vector3.Dot(to,SpatialCityTower.Into));Face_(t,r-.75f);ghost=true;foreach(float s in new[]{-.42f,.42f})Box(s*2.2f-.006f,s*2.2f+.006f,3.16f,Tall,-.02f,-.008f,Ink(Steel));ghost=false;Sign_(0,3.0f,0,2.2f,8+i,1.3f);
                // The same in brass on the floor.
                ghost=true;Face_(t,5.6f);Face(P(-.28f,.008f,.5f),P(0,.008f,-.6f),P(0,.008f,-.6f),P(.28f,.008f,.5f),Vector3.up,Ink(i==0?Red:Gold),1.1f);ghost=false;
            }
            // Coffee with a view.
            Put(x-5.9f,z-2.6f,2);Counter(-1.7f,1.7f,-.36f,.36f,6,3,1.02f);Box(.6f,1.5f,1.06f,1.46f,-.28f,.2f,Cell(46).Cut(.03f,.24f,.97f,.97f),Ink(Silver));for(int i=0;i<6;i++)Round(-.15f+i%3*.11f,-.12f+i/3*.12f,1.06f,1.18f,.035f,.04f,Ink(White),Ink(Cream),7);
            Box(-1.55f,-.75f,1.06f,1.38f,-.22f,.22f,Of(39,1,4),Ink(Silver));Clerk(x-6.8f,z-2.8f,FromDoor,1);Above(x-5.7f,z-2.6f,2,2.95f,2.3f,4);Put(x-5.5f,z-4.75f,2);ghost=true;Box(-.42f,.42f,.12f,1.35f,-.02f,.02f,Ink(DarkWood));Front(-.38f,.38f,.18f,1.29f,.024f,Cell(40),1,1);ghost=false;for(int i=0;i<3;i++)Pendant(x-5.9f,z-3.6f+i,2.42f,Gold);
            Table(x-6.2f,z+1.4f,.75f,.75f,11,false);Table(x-5.2f,z+3.9f,.75f,.75f,11,false);Table(x-2.9f,z+5.9f,.75f,.75f,11,true);
            // Soft seats about the lift, turned to the windows.
            Sofa(x+4.0f,z-1.4f,2,2.3f,Navy);Sofa(x+4.0f,z+1.6f,2,2.3f,Navy);Sofa(x+.6f,z+4.2f,1,2.4f,Navy);foreach(var (px,pz) in new[]{(4.1f,3.4f),(4.1f,-3.2f),(-1.3f,4.1f)})Plant(x+px,z+pz,1.35f,1,White);
            // A frame to be photographed in, and hearts for the locks.
            Put(x+6.3f,z+5.2f,2);ghost=true;foreach(int s in new[]{-1,1})Box(s*1.15f-.05f,s*1.15f+.05f,0,2.3f,-.05f,.05f,Ink(White));Box(-1.2f,1.2f,2.2f,2.3f,-.05f,.05f,Ink(White),1,true);Box(-1.2f,1.2f,0,.08f,-.05f,.05f,Ink(White));ghost=false;foreach(int s in new[]{-1,1})Solid(s*1.15f-.06f,s*1.15f+.06f,0,2,-.06f,.06f);Above(x+6.3f,z+5.2f,2,2.62f,1.7f,7);
            Put(x+2.6f,z-7.4f,2);Solid(-.95f,.95f,0,1.9f,-.05f,.05f);ghost=true;Box(-.98f,.98f,0,.06f,-.2f,.2f,Ink(Graphite));foreach(int s in new[]{-1,1})Box(s*.95f-.03f,s*.95f+.03f,0,1.95f,-.03f,.03f,Ink(Graphite));for(int i=0;i<=9;i++)Box(-.95f,.95f,.3f+i*.17f,.31f+i*.17f,-.006f,.006f,Ink(Steel));for(int i=0;i<=11;i++)Box(-.95f+i*.172f,-.94f+i*.172f,.3f,1.9f,-.006f,.006f,Ink(Steel));
            for(int k=0;k<150;k++){float a=R(-.88f,.88f),y=R(.36f,1.8f),q=a/.72f,h=(y-1.02f)/.72f;bool heart=Math.Pow(q*q+h*h-.62f,3)-q*q*h*h*h<0;foreach(int d in new[]{-1,1})Box(a-.032f,a+.032f,y-.045f,y+.03f,d>0?.008f:-.036f,d>0?.036f:-.008f,Ink(heart?Red:k%4==0?Gold:k%4==1?Silver:k%4==2?Navy:Green));}ghost=false;Above(x+2.6f,z-7.4f,2,2.35f,1.8f,6);
            // How high one stands, and pictures at the sides of the lift.
            foreach(int d in new[]{1,2,3}){Put(d==1?x:d==2?x+SpatialCityTower.Core:x-SpatialCityTower.Core,d==1?z+SpatialCityTower.Core:z,d);if(d==1){Sign_(0,2.7f,.05f,2.6f,12,1.5f);Sign_(0,1.75f,.05f,3.2f,16,1.4f);}else{Sign_(0,2.95f,.05f,2.4f,12,1.5f);Sign_(0,1.7f,.05f,2.2f,d==2?17:19,1.3f);}}
        }
        // Seen from the cabin: the walls that go past, with a lamp every few metres. Its floor lies at the height of the place outside.
        private void TowerShaft()
        {
            ambient=.55f;ghost=true;const float c=SpatialCityTower.Core-.03f,all=SpatialCityTower.High+SpatialCityTower.DeckTall+.9f;float x=W*.5f,z=D*.5f;
            for(float y=-.4f;y<all;y+=4)
            {
                float e=Math.Min(all,y+4);bool open=y+.1f>SpatialCityTower.GlassLow-.2f&&e<SpatialCityTower.GlassHigh+.2f;
                foreach(int d in new[]{2,3}){Put(d==2?x-c:x+c,z,d);Panel2(-c,c,y,e,0,3);Box(-c,c,y+.02f,y+.10f,0,.012f,Ink(Warm));Front(-c,c,y+.03f,y+.09f,.014f,Ink(Warm),1,1.7f);}
                Put(x,z+c,0);if(!open){Panel2(-c,c,y,e,0,10);Front(-c,c,y+.03f,y+.09f,.014f,Ink(Warm),1,1.7f);continue;}
                Box(-c,c,y,y+.10f,-.04f,.04f,Ink(Graphite),1,true);foreach(int s in new[]{-1,1})Box(s*c-.05f,s*c+.05f,y,e,-.04f,.06f,Ink(Graphite));
            }
            Put(x,z,0);Face(new Vector3(x-c,-.4f,z-c),new Vector3(x-c,-.4f,z+c),new Vector3(x+c,-.4f,z+c),new Vector3(x+c,-.4f,z-c),Vector3.up,Ink(Graphite),1);
        }
        private void TowerCar()
        {
            ambient=.62f;ghost=true;const float k=SpatialCityTower.Car,g=SpatialCityTower.Gap,h=SpatialCityTower.DoorHigh;float x=W*.5f,z=D*.5f;
            Face(new Vector3(x-k,0,z-k),new Vector3(x-k,0,z+k),new Vector3(x+k,0,z+k),new Vector3(x+k,0,z-k),Vector3.up,Cell(3),1);Face(new Vector3(x-g,.001f,z-SpatialCityTower.Core),new Vector3(x-g,.001f,z-k),new Vector3(x+g,.001f,z-k),new Vector3(x+g,.001f,z-SpatialCityTower.Core),Vector3.up,Ink(Steel),1);
            Face(new Vector3(x-k,Tall,z-k),new Vector3(x-k,Tall,z+k),new Vector3(x+k,Tall,z+k),new Vector3(x+k,Tall,z-k),Vector3.down,Ink(White),.9f);foreach(int s in new[]{-1,1}){Put(x+s*.7f,z,0);Face(P(-.06f,Tall-.01f,-1),P(-.06f,Tall-.01f,1),P(.06f,Tall-.01f,1),P(.06f,Tall-.01f,-1),Vector3.down,Ink(Warm),1,1.7f);}
            foreach(int d in new[]{2,3}){Put(d==2?x-k:x+k,z,d);Panel2(-k,k,0,1.04f,0,6);Panel2(-k,k,1.04f,Tall,0,4);Box(-k,k,1.02f,1.05f,0,.012f,Ink(Gold));Sign_(0,1.72f,.012f,1.5f,d==2?19:20,1.2f);Box(-k+.1f,k-.1f,.92f,.96f,.04f,.08f,Ink(DarkWood),1,true);Box(-k,k,0,.1f,0,.015f,Ink(Graphite));}
            Put(x,z-k,1);Panel2(-k,-g,0,Tall,0,13);Panel2(g,k,0,Tall,0,13);Panel2(-g,g,h,Tall,0,13);
            foreach(int s in new[]{-1,1})Box(s>0?g-.01f:-g-.05f,s>0?g+.05f:-g+.01f,0,h+.02f,-.06f,.004f,Ink(Steel));Box(-g,g,h-.01f,h+.04f,-.06f,.004f,Ink(Steel),1,true);
            // Buttons beside the door; the height is shown over it.
            Box(-1.06f,-.86f,.95f,1.5f,0,.02f,Ink(Graphite),Ink(Steel));foreach(float y in new[]{1.05f,1.25f})Front(-1.0f,-.92f,y,y+.08f,.022f,Ink(Warm),1,1.6f);Box(-.36f,.36f,h+.03f,h+.25f,0,.025f,Ink(Black));
            // Glass behind, between a low wall and a beam.
            Put(x,z+k,0);Box(-k,k,0,.28f,-.03f,.02f,Ink(Steel),1,true);Box(-k,k,Tall-.14f,Tall,-.03f,.02f,Ink(Steel),1,true);foreach(int s in new[]{-1,1})Box(s*(k-.03f)-.03f,s*(k-.03f)+.03f,.28f,Tall-.14f,-.03f,.02f,Ink(Steel));Box(-k+.1f,k-.1f,.92f,.96f,.06f,.10f,Ink(DarkWood),1,true);
        }
        private void TowerLeaf(){ambient=.6f;ghost=true;const float g=SpatialCityTower.Gap;o=Vector3.zero;along=Vector3.right;out_=Vector3.back;Box(-g*.5f-.02f,g*.5f+.02f,.01f,SpatialCityTower.DoorHigh,-.02f,.02f,Cell(13).Cut(0,0,.5f,1),Ink(Steel));}
        // One figure of the display, its foot at zero.
        private void TowerFigure(int n){ghost=true;o=Vector3.zero;along=Vector3.left;out_=Vector3.forward;Digit(n,0,0,0,.15f);}
    }
}
