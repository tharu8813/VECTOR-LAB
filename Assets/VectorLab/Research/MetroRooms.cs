using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The underground station: the hall with machines and gates below the street, and the platform with its tunnel below.
    public sealed partial class ShopRooms
    {
        // Boards out of MetroSign.png, which tools/SurfaceMaps/metro.cjs draws; the places are its pixels from the top left.
        public readonly MapBuilder Boards=new MapBuilder();
        public const int StopName=34,StopStrip=40,LineMap=6,Lamps=7,WayLeft=11,WayRight=12,ToTrains=13,GateIn_=14,GateOut_=15,NoEntry=16,FromStreet=17,Sticker=18,Advert=22,HowTo=26,GoesTo=46,FireBox=30,FirstAid=31,HelpPhone=32,Lockers=33;
        private static readonly (int X,int Y,int W,int H)[] places=Lay();
        private static (int,int,int,int)[] Lay()
        {
            var p=new (int,int,int,int)[52];
            for(int i=0;i<MetroLine.Count;i++)
            {
                p[StopName+i]=(i%2*512,i/2*88,512,88);
                p[StopStrip+i]=(0,264+i*64,1024,64);
                p[GoesTo+i]=(1632+i%2*208,1440+i/2*32,208,32);
            }
            for(int i=0;i<3;i++){p[GateIn_+i]=(i*341,1584,341,96);p[FireBox+i]=(1632+i*138,1632,138,160);}
            p[LineMap]=(0,720,1024,224);for(int i=0;i<4;i++){p[Lamps+i]=(0,944+i*96,1024,96);p[Sticker+i]=(i*256,1808,256,240);p[Advert+i]=(1024+i%2*512,i/2*720,512,720);}p[WayLeft]=(0,1328,512,128);p[WayRight]=(512,1328,512,128);p[ToTrains]=(0,1456,1024,128);p[FromStreet]=(0,1680,1024,128);p[HowTo]=(1024,1440,608,608);p[Lockers]=(1632,1792,416,256);return p;
        }
        public static float BoardHigh(int number,float wide)=>wide*places[number].H/places[number].W;
        // A board into any mesh: its middle, the way to its right for somebody who looks at it, and the way it faces.
        public static void Board(MapBuilder into,Vector3 middle,Vector3 right,Vector3 way,float wide,int number,float light)=>Board(into,middle,right,way,Vector3.up,wide,number,light);
        public static void Board(MapBuilder into,Vector3 middle,Vector3 right,Vector3 way,Vector3 up,float wide,int number,float light)
        {
            var p=places[number];float h=BoardHigh(number,wide)*.5f,u0=(p.X+1)/2048f,u1=(p.X+p.W-1)/2048f,v1=1-(p.Y+1)/2048f,v0=1-(p.Y+p.H-1)/2048f;var x=right*(wide*.5f);var y=up*h;
            into.Quad(middle-x-y,middle-x+y,middle+x+y,middle+x-y,way,new Vector3(u0,v0,light),new Vector3(u0,v1,light),new Vector3(u1,v1,light),new Vector3(u1,v0,light));
        }
        // A board in the frame that is set, with a rim around it.
        private void Plate(float a,float y,float w,float wide,int number,float light=1.12f,int rim=Graphite,float deep=.03f)
        {
            if(plan)return;float h=BoardHigh(number,wide)*.5f;bool was=ghost;ghost=true;Box(a-wide*.5f-.025f,a+wide*.5f+.025f,y-h-.025f,y+h+.025f,w-deep,w,Ink(rim),1,true);ghost=was;Board(Boards,P(a,y,w+.004f),along,out_,wide,number,light);
        }
        // One that hangs from the ceiling.
        private void Hung(float x,float z,int dir,float y,float wide,int number,int back=-1,float light=1.2f)
        {
            float h=BoardHigh(number,wide)*.5f;Put(x,z,dir);ghost=true;foreach(float s in new[]{-.42f,.42f})Box(s*wide-.012f,s*wide+.012f,y+h,Tall,-.05f,-.026f,Ink(Steel));ghost=false;Plate(0,y,0,wide,number,light,Graphite,.075f);
            if(back>=0){Put(x-out_.x*.075f,z-out_.z*.075f,dir^1);if(!plan)Board(Boards,P(0,y,.004f),along,out_,wide,back,light);}
        }
        // Adverts with light behind them.
        private void LightBox(float a,float y,float wide,int k){Plate(a,y,.07f,wide,Advert+k%4,1.5f,Silver,.07f);}
        // Yellow blocks that lead those who cannot see.
        private void Blocks_(float x0,float x1,float z0,float z1)
        {Put(0,0,1);o=Vector3.zero;along=Vector3.right;out_=Vector3.forward;ghost=true;Front3(x0,x1,z0,z1,.010f,Ink(19));bool wide=x1-x0>z1-z0;for(int i=0;i<4;i++){float q=.14f+i*.24f;if(wide)Front3(x0,x1,z0+(z1-z0)*q-.012f,z0+(z1-z0)*q+.012f,.013f,Ink(18));else Front3(x0+(x1-x0)*q-.012f,x0+(x1-x0)*q+.012f,z0,z1,.013f,Ink(18));}ghost=false;}
        private void Front3(float x0,float x1,float z0,float z1,float y,Pic pic,float shade=1)
        {const float g=2;for(float x=x0;x<x1-.001f;x+=g)for(float z=z0;z<z1-.001f;z+=g){float a=Math.Min(x1,x+g),b=Math.Min(z1,z+g);Face(new Vector3(x,y,z),new Vector3(x,y,b),new Vector3(a,y,b),new Vector3(a,y,z),Vector3.up,pic,shade);}}
        // Round the walls of the station runs a band in the colour of the line.
        private void Band(float a0,float a1,float w=.012f){ghost=true;for(float a=a0;a<a1-.01f;a+=2){float b=Math.Min(a1,a+2);Box(a,b,2.62f,2.86f,0,w,Ink(27));Box(a,b,2.56f,2.60f,0,w,Ink(White));Box(a,b,0,.14f,0,w+.006f,Ink(Graphite));}ghost=false;}
        private void Pillar(float x,float z,int first)
        {
            Put(x,z,0);Solid(-.4f,.4f,0,Tall,-.4f,.4f);ghost=true;for(float y=0;y<Tall-.01f;y+=1.2f){float f=Math.Min(1,(Tall-y)/1.2f);var c=Cell(7).Cut(0,0,.667f,f);Box(-.4f,.4f,y,y+1.2f*f,-.4f,.4f,c,c);}Box(-.415f,.415f,2.62f,2.86f,-.415f,.415f,Ink(27));Box(-.415f,.415f,0,.16f,-.415f,.415f,Ink(Graphite));ghost=false;
            foreach(int d in new[]{0,1}){Put(x,z+(d==0?-.4f:.4f),d);LightBox(0,1.52f,.62f,first+d);}
        }
        // Something red or green on the wall that one needs once in a lifetime.
        private void Cabinet(float a,int number,int ink){ghost=true;Box(a-.3f,a+.3f,.75f,1.55f,0,.16f,Ink(ink),Ink(ink));Box(a-.24f,a+.24f,.82f,1.32f,.16f,.166f,Ink(White));Box(a+.17f,a+.21f,1.0f,1.12f,.166f,.19f,Ink(Steel));ghost=false;Plate(a,1.86f,.02f,.36f,number,1.3f,White,.02f);}

        private void HallMetro()
        {
            Hall(1,7,7,8);
            Panel(new Vector3(0,0,.01f),Vector3.right,Vector3.up,W,Tall,Vector3.forward,7,1.2f);
            Put(W*.5f,.02f,1);Plate(0,2.25f,.03f,3.5f,WayRight);
            Points.Add(new Point(Use.MetroExit,new Vector3(W*.5f,0,.8f),Vector3.back,0));
            const float x=3.6f;SideWall(true,0,D-.03f);Band(0,length);SideWall(false,0,D-.03f);Band(0,length);Back();Band(0,W);
            // The fence with its gates; behind it the stairs go down to the trains.
            float[] gates={3.0f,3.95f,4.9f,5.85f};
            void Fence(float z0,float z1){Put(x,(z0+z1)*.5f,2);float a=(z1-z0)*.5f;Solid(-a,a,0,1.2f,-.03f,.03f);ghost=true;Box(-a,a,1.10f,1.16f,-.035f,.035f,Ink(Steel));Box(-a,a,.06f,.10f,-.02f,.02f,Ink(Steel));int n=Math.Max(1,(int)(a*2/.13f));for(int i=0;i<=n;i++){float q=-a+a*2*i/n;float r=i%9==0||i==n?.022f:.008f;Box(q-r,q+r,i%9==0||i==n?0:.1f,1.10f,-r,r,Ink(Steel));}ghost=false;}
            Fence(.05f,2.88f);Fence(5.97f,D-.05f);
            for(int i=0;i<4;i++)
            {
                // Cases of steel with a dark top, a field for the card at either end and light that tells who may pass.
                Put(x,gates[i],2);Solid(-.12f,.12f,0,1.02f,-.8f,.8f);ghost=true;Box(-.12f,.12f,.06f,.94f,-.8f,.8f,Ink(Silver),Ink(White));Box(-.10f,.10f,0,.06f,-.74f,.74f,Ink(Graphite));Box(-.125f,.125f,.94f,1.0f,-.82f,.82f,Ink(Black),Ink(Graphite));Box(-.121f,.121f,.62f,.70f,-.78f,.78f,Ink(27));
                foreach(int e in new[]{0,1})
                {
                    Put(x,gates[i],2+e);bool enter=i<3&&(e==0?i<2:i==2);if(e==1&&i>0)enter=i==3;Front(-.07f,.07f,.72f,.86f,.804f,Ink(enter?Green:Red),1,1.8f);
                    // The field looks up at the hand.
                    var c=P(0,1.004f,.58f);var u=along*.085f;var v=out_*.11f;Face(c-u-v,c-u+v,c+u+v,c+u-v,Vector3.up,Ink(26),1,1.7f);u*=.45f;v*=.45f;c+=Vector3.up*.002f;Face(c-u-v,c-u+v,c+u+v,c+u-v,Vector3.up,Ink(White),1,1.6f);
                }
                ghost=false;
            }
            for(int i=0;i<3;i++){float z=(gates[i]+gates[i+1])*.5f;Points.Add(new Point(i==2?Use.GateOut:Use.GateIn,new Vector3(i==2?x-1.0f:x+1.0f,0,z),i==2?Vector3.right:Vector3.left,i));}
            // A beam over them says which one to take.
            Put(x,4.425f,2);ghost=true;Box(-1.62f,1.62f,2.26f,2.62f,-.09f,.09f,Ink(Graphite),1,true);foreach(float s in new[]{-1.5f,0,1.5f})Box(s-.02f,s+.02f,2.62f,Tall,-.02f,.02f,Ink(Steel));ghost=false;
            for(int i=0;i<3;i++){float z=(gates[i]+gates[i+1])*.5f;Put(x,z,2);Plate(0,2.44f,.10f,.88f,i==2?NoEntry:GateIn_,1.5f,Graphite,.01f);Put(x,z,3);Plate(0,2.44f,.10f,.88f,i==2?GateOut_:NoEntry,1.5f,Graphite,.01f);}
            Hung(1.75f,9.3f,0,2.95f,2.6f,ToTrains);Hung(5.6f,4.4f,3,2.95f,1.8f,WayRight,WayLeft);Hung(W*.5f,1.7f,0,3.15f,4.4f,FromStreet);
            // Down in the well of the stairs.
            Put(.02f,StairEnd+2.6f,2);Plate(0,1.75f,.03f,2.6f,LineMap);
            // Machines in the back wall under a board of their own.
            Put(10.8f,D-.02f,0);ghost=true;Box(-2.5f,2.5f,2.02f,2.52f,0,.42f,Ink(27),1,true);ghost=false;Label(0,2.27f,.43f,2.4f,35);
            for(int i=0;i<4;i++)
            {
                Put(9.0f+i*1.2f,D-.02f,0);Box(-.44f,.44f,0,2.02f,0,.44f,Ink(White),Ink(Silver));ghost=true;Box(-.40f,.40f,1.02f,1.72f,.44f,.455f,Ink(Graphite));Front(-.36f,.16f,1.08f,1.66f,.458f,Cell(47).Cut(.14f,.50f,.86f,.93f),1,1.5f);Box(.21f,.37f,1.36f,1.60f,.455f,.475f,Ink(Black));Front(.23f,.35f,1.40f,1.56f,.478f,Ink(26),1,1.7f);Box(.22f,.36f,1.16f,1.20f,.455f,.47f,Ink(Steel));
                Box(-.30f,.30f,.52f,.74f,.44f,.50f,Ink(Graphite));Box(-.26f,.26f,.55f,.71f,.50f,.505f,Ink(Black));Box(-.44f,.44f,1.80f,1.98f,.44f,.452f,Ink(i<3?Green:Orange));Digit(i+1,0,1.83f,.456f,.12f);ghost=false;At(Use.TicketMachine,0,1.12f,i);
            }
            Put(6.1f,D-.02f,0);Plate(0,1.72f,.03f,3.4f,LineMap);Put(14.55f,D-.02f,0);Plate(0,1.62f,.03f,1.45f,HowTo);
            Put(17.3f,D-.02f,0);Box(-1.5f,1.5f,0,1.92f,0,.5f,Ink(Graphite));if(!plan)Board(Boards,P(0,.98f,.505f),along,out_,2.95f,Lockers,1.05f);
            // Help behind glass, and the shop in the corner.
            Office(W-2.4f,D-3.2f,3,Use.Desk);Label(0,2.3f,-.3f,1.6f,33);
            float s0=W-5.9f;Wall(s0,s0+.06f,1.0f,6.6f,4,1.1f);Gondola(s0+1.5f,W-1.5f,4.4f,new[]{16,21},1.4f);Gondola(s0+1.5f,W-1.5f,2.5f,new[]{17,18},1.4f);SideWall(false,1.2f,6.4f);Coolers(0,length,26);Put(s0+1.9f,6.9f,0);Counter(-1.2f,1.4f,-.3f,.3f,10,11);Person(s0+1.9f,7.6f,ToStreet,TownPeople.Kind.Idle,true);Put(s0+1.9f,6.9f,0);At(Use.Checkout,.2f,.75f);
            Kiosk(W-.4f,9.3f,3,Use.Atm,0,Navy);Label(0,2.1f,0,1.2f,29);SideWall(false,1,8);
            Pillar(8.2f,8.0f,0);Pillar(15.4f,8.0f,2);Bank(11.8f,7.6f,0,5,Steel);Bank(11.8f,8.4f,1,5,Steel);Person(11.8f,7.6f,ToStreet,TownPeople.Kind.Sit);Person(12.92f,8.4f,ToBack,TownPeople.Kind.Sit);
            Person(9.9f,D-1.75f+.4f,ToBack,TownPeople.Kind.Text);Person(6.9f,D-1.9f,ToBack,TownPeople.Kind.Look);Person(1.9f,D-1.4f,ToDoor,TownPeople.Kind.Look);
            Blocks_(W*.5f-.15f,W*.5f+.15f,.05f,4.575f);Blocks_(x+.85f,W*.5f+.15f,4.275f,4.575f);Blocks_(2.05f,x-.85f,4.275f,4.575f);Blocks_(2.05f,2.35f,4.575f,9.05f);Blocks_(.15f,2.35f,8.75f,9.05f);
        }

        private void HallPlatform()
        {
            float edge=D-MetroLine.Edge,mid=D-MetroLine.Edge*.5f,far=MetroLine.Tunnel,bed=-MetroLine.Track;int stop=sign;ghost=true;
            // Floor, ceiling with long lights, and walls of tiles. The floor ends at the track.
            Panel(Vector3.zero,Vector3.right,Vector3.forward,W,edge,Vector3.up,1,1.2f);void Over(float x0,float x1,float z0,float z1)=>Panel(new Vector3(x0,Tall,z0),Vector3.right,Vector3.forward,x1-x0,z1-z0,Vector3.down,13,1.2f,1,.62f);
            Over(StairWide,W,0,edge);Over(0,StairWide,0,StairFrom);Over(0,StairWide,StairEnd,edge);
            Panel(new Vector3(W,0,.005f),Vector3.left,Vector3.up,W,Tall,Vector3.forward,7,1.2f);Panel(new Vector3(.005f,0,0),Vector3.forward,Vector3.up,edge,Tall,Vector3.right,7,1.2f);Panel(new Vector3(W-.005f,0,edge),Vector3.back,Vector3.up,edge,Tall,Vector3.left,7,1.2f);
            Face(new Vector3(.005f,Tall,StairFrom),new Vector3(.005f,Tall+Slab,StairFrom),new Vector3(.005f,Tall+Slab,StairEnd),new Vector3(.005f,Tall,StairEnd),Vector3.right,Ink(White),.9f);
            Put(0,0,1);o=Vector3.zero;foreach(float z in new[]{4.0f,7.4f,edge-1.5f})for(float x=2.2f;x+2.6f<W;x+=3.0f){Put(x+1.3f,z,0);Box(-1.35f,1.35f,Tall-.09f,Tall,-.13f,.13f,Ink(Silver));Face(P(-1.3f,Tall-.092f,-.1f),P(-1.3f,Tall-.092f,.1f),P(1.3f,Tall-.092f,.1f),P(1.3f,Tall-.092f,-.1f),Vector3.down,Ink(Cold),1,1.9f);}
            // Air and wires under the ceiling.
            for(float x=0;x<W-.1f;x+=2.35f){Put(x+1.175f,5.75f,0);Box(-1.175f,1.175f,Tall-.42f,Tall-.06f,-.3f,.3f,Ink(44),.9f,true);Box(-1.179f,-1.12f,Tall-.44f,Tall-.05f,-.32f,.32f,Ink(Steel),.8f,true);Box(-1.175f,1.175f,Tall-.16f,Tall-.1f,.9f,.96f,Ink(Red),.9f,true);}
            // The tunnel goes on behind both walls.
            float all=W+far*2;Panel(new Vector3(-far,bed,edge),Vector3.right,Vector3.forward,all,MetroLine.Edge,Vector3.up,9,1.7f);Panel(new Vector3(-far,bed,D-.01f),Vector3.right,Vector3.up,all,Tall-bed,Vector3.back,3,1.7f,.62f);Panel(new Vector3(-far,Tall,edge),Vector3.right,Vector3.forward,all,MetroLine.Edge,Vector3.down,9,1.7f,1.2f);
            // What one sees of the near side from a train.
            foreach(float x in new[]{-far,W})Panel(new Vector3(x,bed,edge),Vector3.right,Vector3.up,far,Tall-bed,Vector3.forward,3,1.7f,.62f);Panel(new Vector3(0,bed,edge),Vector3.right,Vector3.up,W,-bed,Vector3.forward,3,1.7f,.7f);
            for(float x=-far;x<W+far-.1f;x+=.65f){Put(x,mid,0);Box(.2f,.46f,bed,bed+.10f,-1.25f,1.25f,Ink(5),.8f);}
            for(float x=-far;x<W+far-.1f;x+=3.0f)
            {
                float b=Math.Min(W+far,x+3)-x;Put(x,mid,0);foreach(float s in new[]{-.72f,.72f}){Box(0,b,bed+.10f,bed+.13f,s-.07f,s+.07f,Ink(Graphite));Box(0,b,bed+.13f,bed+.25f,s-.034f,s+.034f,Ink(Steel));}
                Put(x,D-.01f,0);foreach(float y in new[]{.35f,.50f,.65f,3.1f})Box(0,b,y-.03f,y+.03f,.03f,.09f,Ink(Black),.8f,true);Box(-.004f,.05f,.25f,.75f,0,.12f,Ink(Steel),.7f);Box(b*.5f-.32f,b*.5f+.32f,2.70f,2.80f,.02f,.10f,Ink(Graphite));Front(b*.5f-.3f,b*.5f+.3f,2.71f,2.79f,.104f,Ink(Cold),1,1.7f);
            }
            ghost=false;foreach(int i in new[]{1,4}){Put(W*.5f+MetroLine.Door(i),D-.01f,0);Plate(0,1.62f,.05f,3.2f,StopName+stop,1.25f);}
            // Doors of glass all along the edge, under a beam with the name of the stop.
            Put(W*.5f,edge,0);for(int k=0;k<=MetroLine.Doors;k++)Solid(k==0?-W*.5f:MetroLine.Door(k-1)+MetroLine.DoorHalf,k==MetroLine.Doors?W*.5f:MetroLine.Door(k)-MetroLine.DoorHalf,0,2.4f,-.06f,.06f);ghost=true;for(float a=-W*.5f;a<W*.5f-.01f;a+=W/8){Box(a,a+W/8,2.10f,3.0f,-.05f,.12f,Ink(Silver),1,true);Box(a,a+W/8,2.52f,3.02f,.12f,.135f,Ink(27));Box(a,a+W/8,3.0f,Tall,-.05f,.02f,Ink(White),.9f);}ghost=false;
            for(int k=0;k<MetroLine.Doors;k++)
            {
                float c=MetroLine.Door(k),h=MetroLine.DoorHalf,next=k+1<MetroLine.Doors?MetroLine.Door(k+1)-h:W*.5f;Put(W*.5f,edge,0);ghost=true;
                void Post(float a)=>Box(a-.045f,a+.045f,0,2.10f,-.048f,.048f,Ink(Steel));Post(c-h-.045f);Post(c+h+.045f);if(k==0)Fixed(-W*.5f,c-h);Fixed(c+h,next);
                void Fixed(float a0,float a1){a0+=.09f;a1-=k+1<MetroLine.Doors||a1<c?.09f:0;if(a1-a0<.2f)return;Box(a0,a1,0,.34f,-.03f,.03f,Ink(Silver));Box(a0,a1,1.02f,1.07f,-.02f,.045f,Ink(Steel));Box(a0,a1,1.40f,1.415f,-.004f,.004f,Ink(White));Box(a0,a1,1.45f,1.465f,-.004f,.004f,Ink(White));if(a1-a0>1.4f){float m=(a0+a1)*.5f;Box(m-.03f,m+.03f,.34f,2.12f,-.03f,.03f,Ink(Steel));}}
                // Lamps, the number of the door, stickers, and lines on the floor for those who wait.
                Box(c-.16f,c+.16f,2.36f,2.40f,.12f,.14f,Ink(Graphite));Front(c-.14f,c+.14f,2.365f,2.395f,.142f,Ink(Green),1,1.8f);Digit(MetroLine.CarOf(k)+1,c-.09f,2.17f,.124f,.13f);Box(c-.02f,c+.02f,2.23f,2.245f,.12f,.126f,Ink(White));Digit(MetroLine.DoorOf(k)+1,c+.09f,2.17f,.124f,.13f);ghost=false;
                Plate(c+h+.50f,1.22f,.012f,.24f,Sticker+k%4,1.2f,White,.01f);if(k<MetroLine.Doors-1)Plate(c+h+1.92f,1.22f,.012f,.24f,Sticker+(k+1)%4,1.2f,White,.01f);
                float x=W*.5f+c;foreach(float s in new[]{-1f,1f}){float q=x+s*.98f;Front3(Math.Min(q-.2f,q+.2f),Math.Max(q-.2f,q+.2f),edge-2.0f,edge-.72f,.008f,Ink(27));Front3(q-.13f,q+.13f,edge-1.92f,edge-.80f,.011f,Ink(White));Front3(q-.06f,q+.06f,edge-1.8f,edge-1.0f,.014f,Ink(27));}
                Put(W*.5f,edge,0);At(Use.Train,c,.9f,k);
            }
            foreach(int k in new[]{0,2,4}){Put(W*.5f+MetroLine.Door(k)+MetroLine.Pitch*.5f,edge,0);if(!plan)Board(Boards,P(0,2.77f,.139f),along,out_,5.9f,StopStrip+stop,1.35f);}
            Blocks_(.05f,W-.05f,edge-.62f,edge-.30f);Blocks_(.65f,.95f,.35f,1.2f);Blocks_(.65f,3.0f,1.2f,1.5f);Blocks_(2.7f,3.0f,1.5f,edge-.62f);
            // The frames of the lamps that tell of the trains; the writing itself comes with the game.
            foreach(var at in LampsAt(W,D)){Put(at.x,at.z,2);ghost=true;float h=BoardHigh(Lamps,LampsWide)*.5f+.05f,w=LampsWide*.5f+.06f;Box(-w,w,at.y-h,at.y+h,-.09f,.09f,Ink(Black),1,true);foreach(float s in new[]{-.7f,.7f})Box(s-.015f,s+.015f,at.y+h,Tall,-.015f,.015f,Ink(Steel));ghost=false;}
            // Pillars with adverts, benches between them, and the long wall.
            Pillar(7.8f,5.75f,0);Pillar(15.6f,5.75f,2);Pillar(23.4f,5.75f,1);foreach(float x in new[]{11.7f,19.6f}){Bank(x,5.4f,0,5,Steel);Bank(x,6.15f,1,5,Steel);}
            Put(0,0,1);o=new Vector3(W,0,.006f);Band(0,W);SideWall(true,StairEnd,edge);Band(0,length);SideWall(false,0,edge);Band(0,length);
            for(int i=0;i<4;i++){Put(4.4f+i*2.9f,.01f,1);LightBox(0,1.52f,1.35f,i);}Put(17.1f,.01f,1);Plate(0,1.75f,.03f,3.2f,LineMap);Put(19.7f,.01f,1);Cabinet(0,FireBox,Red);Put(20.7f,.01f,1);Cabinet(0,FirstAid,Green);Put(21.7f,.01f,1);Cabinet(0,HelpPhone,Red);Put(24.6f,.01f,1);LightBox(0,1.52f,1.35f,0);
            Put(W-.01f,3.2f,3);LightBox(0,1.52f,1.35f,1);Put(W-.01f,6.6f,3);LightBox(0,1.52f,1.35f,3);Put(W-.01f,9.8f,3);Plate(0,1.62f,.03f,1.3f,HowTo);Put(.01f,10.6f,2);LightBox(0,1.52f,1.35f,2);
            Hung(4.6f,8.6f,0,2.95f,1.9f,WayLeft,WayRight);Hung(.78f,1.62f,0,3.15f,1.3f,WayRight);
            for(int i=0;i<2;i++){Round_(3.4f,.45f,i);}
            Person(11.7f,5.4f,ToStreet,TownPeople.Kind.Sit);Person(12.26f,6.15f,ToBack,TownPeople.Kind.Sit);Person(19.6f,6.15f,ToBack,TownPeople.Kind.Sit);Person(17.1f,1.5f,ToStreet,TownPeople.Kind.Look);
        }
        // The tunnel between the stops: walls of concrete with lamps, pipes and rails, in pieces of some length each.
        public static List<(MapBuilder Mesh,Vector3 Middle)> Tunnel(MetroTrack t)
        {
            var all=new List<(MapBuilder,Vector3)>();const float step=3,bed=-MetroLine.Track;
            for(int leg=0;leg<t.Stops.Length;leg++)
            {
                double from=t.Mark[leg]+MetroTrack.Hall,to=from+(t.Mark[(leg+1)%t.Stops.Length]-t.Mark[leg]+t.Length)%t.Length-2*MetroTrack.Hall;int n=(int)Math.Ceiling((to-from)/step);double l=(to-from)/n;MapBuilder b=null;
                Vector3 Q(double s,float side,float y){var a=t.At(s-.6);var c=t.At(s+.6);var w=c-a;w.y=0;w=w.normalized;var p=t.At(s);return new Vector3(p.x-w.z*side,p.y+y,p.z+w.x*side);}
                float Lit(double s,float y){double d=Math.Abs(Math.IEEERemainder(s-from-6,12));return .055f+.50f*(float)Math.Exp(-d*d/7)*(y>1?1:.62f);}
                void Quad(Vector3 p0,Vector3 p1,Vector3 p2,Vector3 p3,Vector3 way,Pic c,float l0,float l1)=>b.Quad(p0,p1,p2,p3,way,new Vector3(c.U0,c.V0,l0),new Vector3(c.U0,c.V1,l0),new Vector3(c.U1,c.V1,l1),new Vector3(c.U1,c.V0,l1));
                for(int i=0;i<n;i++)
                {
                    if(i%20==0){b=new MapBuilder();all.Add((b,t.At(from+l*Math.Min(n,i+10))));}
                    double s0=from+l*i,s1=from+l*(i+1);float k0=(float)Math.Min(1,Math.Min(i,n-i)/3.0),k1=(float)Math.Min(1,Math.Min(i+1,n-i-1)/3.0);
                    // The cut of it: wider in the bends, with the corners under the roof taken off.
                    (float x,float y)[] Cut(float k){float w=MetroLine.Edge*.5f+.72f*k,h=4-.3f*k,c=.9f*k;return new[]{(-w,bed),(-w,h-c),(-w+c,h),(w-c,h),(w,h-c),(w,bed)};}
                    var c0=Cut(k0);var c1=Cut(k1);var mid=(t.At(s0)+t.At(s1))*.5f+Vector3.up*1.2f;
                    for(int e=0;e<6;e++){var a0=c0[e];var b0=c0[(e+1)%6];var a1=c1[e];var b1=c1[(e+1)%6];var p0=Q(s0,a0.x,a0.y);var p1=Q(s0,b0.x,b0.y);var p2=Q(s1,b1.x,b1.y);var p3=Q(s1,a1.x,a1.y);if((p1-p0).sqrMagnitude<1e-6f&&(p2-p3).sqrMagnitude<1e-6f)continue;float y=(a0.y+b0.y)*.5f,dim=e==5?.8f:e==2?.75f:1;Quad(p0,p1,p2,p3,mid-(p0+p1+p2+p3)*.25f,Cell(e==5||e==2?9:4),Lit(s0,y)*dim*(e==5||e==2?1.6f:1),Lit(s1,y)*dim*(e==5||e==2?1.6f:1));}
                    void Strip(float side0,float side1,float y,Pic c,float bright,float o0=0,float o1=0){float e0=Lit(s0,y)*bright,e1=Lit(s1,y)*bright;Quad(Q(s0,side0+o0,y),Q(s0,side1+o0,y),Q(s1,side1+o1,y),Q(s1,side0+o1,y),Vector3.up,c,e0,e1);}
                    void Pipe(float side,float y,int ink){float w0=c0[4].x-.05f,w1=c1[4].x-.05f;var way=Q(s0,0,0)-Q(s0,side,0);float e0=Lit(s0,2)*.9f,e1=Lit(s1,2)*.9f;Quad(Q(s0,side*w0,y-.05f),Q(s0,side*w0,y+.05f),Q(s1,side*w1,y+.05f),Q(s1,side*w1,y-.05f),way,Ink(ink),e0,e1);}
                    foreach(float s in new[]{-.72f,.72f}){Strip(s-.07f,s+.07f,bed+.13f,Ink(Graphite),1);Strip(s-.034f,s+.034f,bed+.25f,Ink(Steel),1.7f);foreach(int e in new[]{-1,1}){float q=s+e*.034f;Quad(Q(s0,q,bed+.13f),Q(s0,q,bed+.25f),Q(s1,q,bed+.25f),Q(s1,q,bed+.13f),Q(s0,q+e,0)-Q(s0,q,0),Ink(Graphite),Lit(s0,0),Lit(s1,0));}}
                    for(int k=0;k<4;k++){double q=s0+l*(k+.2)/4;var e0=Lit(q,0)*1.1f;Quad(Q(q,-1.25f,bed+.10f),Q(q,1.25f,bed+.10f),Q(q+.26,1.25f,bed+.10f),Q(q+.26,-1.25f,bed+.10f),Vector3.up,Ink(5),e0,e0);}
                    foreach(float y in new[]{.35f,.52f,.69f})Pipe(1,y,Black);Pipe(-1,.4f,Black);Pipe(-1,2.3f,16);
                    // A lamp on alternate sides.
                    if(i%4==2){int side=i%8==2?1:-1;double q=s0;float w=c0[4].x-.03f;var way=Q(q,0,0)-Q(q,side,0);Quad(Q(q-.7,side*w,2.18f),Q(q-.7,side*w,2.36f),Q(q+.7,side*w,2.36f),Q(q+.7,side*w,2.18f),way,Ink(Graphite),.6f,.6f);w-=.02f;Quad(Q(q-.65,side*w,2.21f),Q(q-.65,side*w,2.33f),Q(q+.65,side*w,2.33f),Q(q+.65,side*w,2.21f),way,Ink(Cold),1.9f,1.9f);}
                }
            }
            return all;
        }
        // Bins for paper and for the rest.
        private void Round_(float x,float z,int i){Put(x-1.0f+i*.5f,z,1);Round(0,0,0,.82f,.17f,.19f,Ink(i==0?26:DeepGreen),Ink(Graphite),14);Round(0,0,.82f,.86f,.20f,.20f,Ink(Steel),Ink(Black),14);}
        public const float LampsWide=2.6f;
        public static Vector3[] LampsAt(float w,float d)=>new[]{new Vector3(7.0f,3.12f,d-MetroLine.Edge-1.75f),new Vector3(20.0f,3.12f,d-MetroLine.Edge-1.75f)};
    }
}
