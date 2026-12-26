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
        private void Plate(float y,bool up,int cell,float hole,float r,float shade=1,float glow=-1)
        {
            var n=up?Vector3.up:Vector3.down;var m=Middle+Vector3.up*y;const float first=2.9f;Vector3 Edge(double t){var v=Ray(t);return m+v*(hole/Math.Max(.01f,Math.Max(Math.Abs(v.x),Math.Abs(v.z))));}
            const int all=72;for(int i=0;i<all;i++){double a=i*Math.PI/36,b=a+Math.PI/36;float u=i%6/6f;Face(Edge(a),m+Ray(a)*first,m+Ray(b)*first,Edge(b),n,Cell(cell).Cut(u,0,u+1/6f,.95f),shade,glow);}
            int rings=(int)Math.Ceiling((r-first)/1.2f);float deep=(r-first)/rings;
            for(int k=0;k<rings;k++)
            {
                float r0=first+k*deep,r1=r0+deep;// The same cuts in every ring, so that no light comes through between them.
                float want=r1*2*(float)Math.PI/1.2f;int part=want<21?4:want<30?3:want<54?2:1;
                for(int i=0;i<all;i++){double a=i*Math.PI/36,b=a+Math.PI/36;float u=i%part/(float)part;Face(m+Ray(a)*r0,m+Ray(a)*r1,m+Ray(b)*r1,m+Ray(b)*r0,n,Cell(cell).Cut(u,0,u+1f/part,1),shade,glow);}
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
            Box(.88f,1.0f,.98f,1.24f,0,.02f,Ink(Graphite),Ink(Steel));Front(.91f,.97f,1.10f,1.18f,.024f,Ink(Warm),1,1.7f);Label(0,h+.42f,.03f,1.3f,34);Box(-c,c,0,.09f,0,.012f,Ink(Graphite));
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
        private void TowerLobby()
        {
            ambient=.42f;float x=W*.5f,z=D*.5f,r=W*.5f;Plate(0,true,1,SpatialCityTower.Core,r);Plate(Tall,false,4,SpatialCityTower.Core,r,1.05f);Halo(4.6f,.07f,1.8f);Halo(8.4f,.07f,1.8f);LiftCore(11,13);Windows(r-.12f,true,.32f,Graphite);
            // A mat inside the door and lines on the floor that lead to the lift.
            ghost=true;Put(x,z-r+1.1f,0);Box(-1.2f,1.2f,.004f,.012f,-.8f,.8f,Ink(Graphite));foreach(int s in new[]{-1,1}){Put(x+s*1.05f,z-6,0);Box(-.03f,.03f,.004f,.010f,-3.6f,3.6f,Ink(Gold));}ghost=false;
            // Somebody who knows everything about the tower.
            Put(x+6.6f,z-2.4f,3);Counter(-1.5f,1.5f,-.35f,.35f,11,10,1.02f);Person(x+7.5f,z-2.1f,ToDoor,TownPeople.Kind.Idle,true);
            Bank(x-6.8f,z-3.4f,2,4,Navy);Bank(x-6.8f,z+1.2f,2,4,Navy);Sofa(x+3.2f,z+6.6f,0,2.2f,DeepGreen);Sofa(x-3.2f,z+6.6f,0,2.2f,DeepGreen);
            for(int i=0;i<7;i++){var p=Middle+Ray((i-3)*.72+Math.PI)*(r-1.15f);Plant(p.x,p.z,1.9f,i%4,White);}foreach(int s in new[]{-1,1}){var p=Middle+Ray(s*.30)*(r-1.0f);Plant(p.x,p.z,1.6f,s+2,Graphite);}
            Person(x+1.6f,z-3.5f,ToBack,TownPeople.Kind.Waiting);Person(x-1.75f,z-4.0f,ToBack,TownPeople.Kind.Text);Person(x-4.2f,z-6.2f,ToDoor,TownPeople.Kind.Talk);Person(x-3.2f,z-6.4f,FromDoor,TownPeople.Kind.Listen);Person(x-6.8f,z+1.5f,FromDoor,TownPeople.Kind.Sit);Person(x+4.9f,z-1.9f,FromDoor,TownPeople.Kind.Look);
        }
        public const int Telescopes=8;
        private void TowerDeck()
        {
            ambient=.30f;float x=W*.5f,z=D*.5f,r=W*.5f;const float fence=SpatialCityTower.Fence;Plate(0,true,2,SpatialCityTower.Core,r-.2f);Plate(Tall,false,12,SpatialCityTower.Core,r-.2f,1);Halo(4.2f,.05f,1.7f);Halo(9.6f,.04f,1.3f);LiftCore(6,13);Windows(r-.38f,false,.22f,Graphite);
            // The rail before the windows.
            ghost=true;for(int i=0;i<36;i++)
            {
                float half=fence*.0878f;Face_(i*Math.PI/18,fence);Box(-half,half,1.0f,1.05f,-.045f,.045f,Ink(DarkWood),1,true);foreach(float y in new[]{.3f,.55f,.8f})Box(-half,half,y,y+.022f,-.011f,.011f,Ink(Steel),1,true);Face_((i+.5)*Math.PI/18,fence);Box(-.02f,.02f,0,1.0f,-.02f,.02f,Ink(Steel));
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
            // Coffee with a view.
            Put(x-5.6f,z-3.2f,2);Counter(-1.5f,1.5f,-.35f,.35f,6,11,1.02f);Box(.5f,1.4f,1.06f,1.46f,-.28f,.2f,Cell(46).Cut(.03f,.24f,.97f,.97f),Ink(Silver));for(int i=0;i<6;i++)Round(-.15f+i%3*.11f,-.12f+i/3*.12f,1.06f,1.18f,.035f,.04f,Ink(White),Ink(Cream),7);Label(0,2.45f,-.6f,1.5f,23,true);
            Person(x-6.5f,z-3.4f,FromDoor,TownPeople.Kind.Waiting,true);
            Bank(x+5.4f,z+1.6f,2,4,DarkWood);Bank(x-5.4f,z+2.6f,3,3,DarkWood);Bank(x,z+5.6f,1,4,DarkWood);
            var kinds=new[]{TownPeople.Kind.Look,TownPeople.Kind.Idle,TownPeople.Kind.Text,TownPeople.Kind.Look,TownPeople.Kind.Phone,TownPeople.Kind.Idle};var where=new[]{.12,1.02,1.62,2.42,3.98,4.62};
            for(int i=0;i<kinds.Length;i++){var ray=Ray(where[i]);var p=Middle+ray*(fence-.55f);Person(p.x,p.z,ray,kinds[i]);}
            Person(x+3.4f,z-4.4f,FromDoor,TownPeople.Kind.Talk);Person(x+4.4f,z-4.3f,ToDoor,TownPeople.Kind.Listen);Person(x+.28f,z+5.6f,ToBack,TownPeople.Kind.Sit);
        }
        // Seen from the cabin: the walls that go past, with a lamp every few metres. Its floor lies at the height of the place outside.
        private void TowerShaft()
        {
            ambient=.55f;ghost=true;const float c=SpatialCityTower.Core-.03f,all=SpatialCityTower.High+SpatialCityTower.DeckTall+.9f;float x=W*.5f,z=D*.5f;
            for(float y=-.4f;y<all;y+=4)
            {
                float e=Math.Min(all,y+4);bool open=y+.1f>SpatialCityTower.GlassLow-.2f&&e<SpatialCityTower.GlassHigh+.2f;
                foreach(int d in new[]{2,3}){Put(d==2?x-c:x+c,z,d);Panel2(-c,c,y,e,0,3);Box(-c,c,y+.02f,y+.10f,0,.012f,Ink(Warm));Front(-c,c,y+.03f,y+.09f,.014f,Ink(Warm),1,1.7f);}
                Put(x,z+c,0);if(!open){Panel2(-c,c,y,e,0,3);Front(-c,c,y+.03f,y+.09f,.014f,Ink(Warm),1,1.7f);continue;}
                Box(-c,c,y,y+.10f,-.04f,.04f,Ink(Graphite),1,true);foreach(int s in new[]{-1,1})Box(s*c-.05f,s*c+.05f,y,e,-.04f,.06f,Ink(Graphite));
            }
            Put(x,z,0);Face(new Vector3(x-c,-.4f,z-c),new Vector3(x-c,-.4f,z+c),new Vector3(x+c,-.4f,z+c),new Vector3(x+c,-.4f,z-c),Vector3.up,Ink(Graphite),1);
        }
        private void TowerCar()
        {
            ambient=.62f;ghost=true;const float k=SpatialCityTower.Car,g=SpatialCityTower.Gap,h=SpatialCityTower.DoorHigh;float x=W*.5f,z=D*.5f;
            Face(new Vector3(x-k,0,z-k),new Vector3(x-k,0,z+k),new Vector3(x+k,0,z+k),new Vector3(x+k,0,z-k),Vector3.up,Cell(2),1);Face(new Vector3(x-g,.001f,z-SpatialCityTower.Core),new Vector3(x-g,.001f,z-k),new Vector3(x+g,.001f,z-k),new Vector3(x+g,.001f,z-SpatialCityTower.Core),Vector3.up,Ink(Steel),1);
            Face(new Vector3(x-k,Tall,z-k),new Vector3(x-k,Tall,z+k),new Vector3(x+k,Tall,z+k),new Vector3(x+k,Tall,z-k),Vector3.down,Ink(White),.9f);foreach(int s in new[]{-1,1}){Put(x+s*.7f,z,0);Face(P(-.06f,Tall-.01f,-1),P(-.06f,Tall-.01f,1),P(.06f,Tall-.01f,1),P(.06f,Tall-.01f,-1),Vector3.down,Ink(Warm),1,1.7f);}
            foreach(int d in new[]{2,3}){Put(d==2?x-k:x+k,z,d);Panel2(-k,k,0,Tall,0,13);Box(-k+.1f,k-.1f,.92f,.96f,.04f,.08f,Ink(DarkWood),1,true);Box(-k,k,0,.1f,0,.015f,Ink(Graphite));}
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
