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
        public const int StopName=59,StopStrip=71,GoesTo=99,Tracks=127,LineMap=6,SecondMap=155,Network=156,ToChange=157,ToSecond=158,ToRail=159,Lamps=7,WayLeft=11,WayRight=12,ToTrains=13,GateIn_=14,GateOut_=15,NoEntry=16,FromStreet=17,Sticker=18,Advert=22,HowTo=26,FireBox=30,FirstAid=31,HelpPhone=32,Lockers=33,ShopBoard=52,TopUpBoard=56,OfficeBoard=57,WayUp=58;
        private static readonly (int X,int Y,int W,int H)[] places=Lay();
        private static (int,int,int,int)[] Lay()
        {
            var p=new (int,int,int,int)[160];
            for(int i=0;i<MetroLine.Count;i++)
            {
                p[StopName+i]=(i%4*512,2048+i/4*88,512,88);
            }
            for(int i=0;i<MetroLine.Slots;i++){p[StopStrip+i]=(i%2*1024,2312+i/2*64,1024,64);p[Tracks+i]=(i%4*512,3080+i/4*64,512,64);p[GoesTo+i]=(i%9*208,3464+i/9*32,208,32);}
            // Those of the railway to the airport have found room at the lower edge.
            for(int i=0;i<4;i++){p[StopStrip+24+i]=(i%2*1024,3912+i/2*64,1024,64);p[Tracks+24+i]=(i*448,4040,448,56);}p[GoesTo+27]=(1792,4040,208,32);
            p[SecondMap]=(0,3560,1024,224);p[Network]=(1024,3560,1024,224);p[ToChange]=(0,3784,1024,128);p[ToSecond]=(1024,3784,512,64);p[ToRail]=(1536,3784,512,64);
            for(int i=0;i<3;i++){p[GateIn_+i]=(i*341,1584,341,96);p[FireBox+i]=(1632+i*138,1632,138,160);}
            for(int i=0;i<4;i++)p[ShopBoard+i]=(i*256,648,256,72);for(int i=0;i<2;i++)p[TopUpBoard+i]=(1632,1536+i*48,416,48);p[LineMap]=(0,720,1024,224);for(int i=0;i<4;i++){p[Lamps+i]=(0,944+i*96,1024,96);p[Sticker+i]=(i*256,1808,256,240);p[Advert+i]=(1024+i%2*512,i/2*720,512,720);}p[WayLeft]=(0,1328,512,128);p[WayRight]=(512,1328,512,128);p[WayUp]=(520,1328,404,128);p[ToTrains]=(0,1456,1024,128);p[FromStreet]=(0,1680,1024,128);p[HowTo]=(1024,1440,608,608);p[Lockers]=(1632,1792,416,256);return p;
        }
        public static float BoardHigh(int number,float wide)=>wide*places[number].H/places[number].W;
        // A board into any mesh: its middle, the way to its right for somebody who looks at it, and the way it faces.
        public static void Board(MapBuilder into,Vector3 middle,Vector3 right,Vector3 way,float wide,int number,float light)=>Board(into,middle,right,way,Vector3.up,wide,number,light);
        public static void Board(MapBuilder into,Vector3 middle,Vector3 right,Vector3 way,Vector3 up,float wide,int number,float light)
        {
            var p=places[number];float h=BoardHigh(number,wide)*.5f,u0=(p.X+1)/2048f,u1=(p.X+p.W-1)/2048f,v1=1-(p.Y+1)/4096f,v0=1-(p.Y+p.H-1)/4096f;var x=right*(wide*.5f);var y=up*h;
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
        {ghost=true;Front3(x0,x1,z0,z1,.010f,Ink(19));bool wide=x1-x0>z1-z0;for(int i=0;i<4;i++){float q=.14f+i*.24f;if(wide)Front3(x0,x1,z0+(z1-z0)*q-.012f,z0+(z1-z0)*q+.012f,.013f,Ink(18));else Front3(x0+(x1-x0)*q-.012f,x0+(x1-x0)*q+.012f,z0,z1,.013f,Ink(18));}ghost=false;}
        private void Front3(float x0,float x1,float z0,float z1,float y,Pic pic,float shade=1)
        {const float g=2;for(float x=x0;x<x1-.001f;x+=g)for(float z=z0;z<z1-.001f;z+=g){float a=Math.Min(x1,x+g),b=Math.Min(z1,z+g);Face(V(new Vector3(x,y,z)),V(new Vector3(x,y,b)),V(new Vector3(a,y,b)),V(new Vector3(a,y,z)),Vector3.up,pic,shade);}}
        // Round the walls of the station runs a band in the colour of the line.
        private void Band(float a0,float a1,float w=.012f){ghost=true;for(float a=a0;a<a1-.01f;a+=2){float b=Math.Min(a1,a+2);Box(a,b,2.62f,2.86f,0,w,Ink(LineInk));Box(a,b,2.56f,2.60f,0,w,Ink(White));Box(a,b,2.42f,2.52f,0,w,Ink(Stop_.Accent));Box(a,b,0,.14f,0,w+.006f,Ink(Graphite));}ghost=false;}
        private void Tiled(float x,float z,int first,int cell,int ink)
        {
            Put(x,z,0);Solid(-.4f,.4f,0,Tall,-.4f,.4f);ghost=true;for(float y=0;y<Tall-.01f;y+=1.2f){float f=Math.Min(1,(Tall-y)/1.2f);var c=Cell(cell).Cut(0,0,.667f,f);Box(-.4f,.4f,y,y+1.2f*f,-.4f,.4f,c,c);}Box(-.415f,.415f,2.62f,2.86f,-.415f,.415f,Ink(ink));Box(-.415f,.415f,0,.16f,-.415f,.415f,Ink(Graphite));ghost=false;
            foreach(int d in new[]{0,1}){Put(x,z+(d==0?-.4f:.4f),d);LightBox(0,1.52f,.62f,first+d);}
        }
        // Something red or green on the wall that one needs once in a lifetime.
        private void Cabinet(float a,int number,int ink){ghost=true;Box(a-.3f,a+.3f,.75f,1.55f,0,.16f,Ink(ink),Ink(ink));Box(a-.24f,a+.24f,.82f,1.32f,.16f,.166f,Ink(White));Box(a+.17f,a+.21f,1.0f,1.12f,.166f,.19f,Ink(Steel));ghost=false;Plate(a,1.86f,.02f,.36f,number,1.3f,White,.02f);}

        // The colour of the line that calls on this storey; in the hall that of the first one.
        private int LineInk{get{MetroLine.Serves(sign,Math.Max(1,level),false,out int line,out _);if(level>0&&!MetroLine.Tracked(sign,level,false))MetroLine.Serves(sign,level,true,out line,out _);return MetroLine.Colours[line];}}
        // Tubes, lines, rings or panels of light, another kind from stop to stop.
        private void Lights(float edge)
        {
            void Bar(float half,float w){Box(-half,half,Tall-.09f,Tall,-w,w,Ink(Silver));Face(P(-half+.05f,Tall-.092f,-w+.03f),P(-half+.05f,Tall-.092f,w-.03f),P(half-.05f,Tall-.092f,w-.03f),P(half-.05f,Tall-.092f,-w+.03f),Vector3.down,Ink(Stop_.Warm?Warm:Cold),1,1.9f);}
            switch(Stop_.Light)
            {
                // Two lines from one end to the other.
                case 1:foreach(float z in new[]{4.1f,edge-4.1f})for(float x=2.2f;x+3<W;x+=3){Put(x+1.5f,z,0);Bar(1.5f,.20f);}break;
                // Rings, each a wreath of small panes.
                case 2:for(float x=5.2f;x+2<W;x+=5.2f)foreach(float z in new[]{3.6f,edge-3.4f}){Put(x,z,0);for(int i=0;i<12;i++){double t0=Math.PI*2*i/12,t1=Math.PI*2*(i+.92)/12;Vector3 Q(double t,float r)=>P((float)Math.Cos(t)*r,Tall-.10f,(float)Math.Sin(t)*r);Face(Q(t0,.78f),Q(t0,1.02f),Q(t1,1.02f),Q(t1,.78f),Vector3.down,Ink(Warm),1,1.9f);}Box(-.05f,.05f,Tall-.08f,Tall,-.95f,.95f,Ink(Graphite));}break;
                // Across the platform from edge to edge.
                case 3:for(float x=3.2f;x+1<W;x+=2.6f){Put(x,edge*.5f,2);Bar(edge*.5f-1.6f,.11f);}break;
                // Wide panes like windows.
                case 4:for(float x=4.6f;x+2<W;x+=4.6f)foreach(float z in new[]{2.9f,edge*.5f,edge-2.9f}){Put(x,z,0);Bar(1.25f,.62f);}break;
                default:foreach(float z in new[]{4.0f,7.4f,edge-1.5f})for(float x=2.2f;x+2.6f<W;x+=3.0f){Put(x+1.3f,z,0);Bar(1.35f,.13f);}break;
            }
        }
        private void HallPlatform()
        {
            float edge=D-MetroLine.Edge;bool front=MetroLine.Tracked(sign,level,false),back=MetroLine.Tracked(sign,level,true);ambient=Stop_.Bright;ghost=true;
            // Floor and ceiling; both are open where stairs lead on.
            void Laid(float y,Vector3 n,int cell,bool open,float glow){void Part(float x0,float x1,float z0,float z1)=>Panel(new Vector3(x0,y,z0),Vector3.right,Vector3.forward,x1-x0,z1-z0,n,cell,1.2f,1,glow);if(!open){Part(0,W,0,edge);return;}Part(StairWide,W,0,edge);Part(0,StairWide,0,StairFrom);Part(0,StairWide,StairEnd,edge);}
            Laid(0,Vector3.up,Stop_.Floor,StairDown,-1);Laid(Tall,Vector3.down,Stop_.Ceiling,StairUp,Stop_.Ceiling==8?.80f:-1);
            Panel(new Vector3(.005f,0,0),Vector3.forward,Vector3.up,edge,Tall,Vector3.right,Stop_.Wall,1.2f);Panel(new Vector3(W-.005f,0,edge),Vector3.back,Vector3.up,edge,Tall,Vector3.left,Stop_.Wall,1.2f);
            Face(new Vector3(.005f,Tall,StairFrom),new Vector3(.005f,Tall+Slab,StairFrom),new Vector3(.005f,Tall+Slab,StairEnd),new Vector3(.005f,Tall,StairEnd),Vector3.right,Ink(White),.9f);
            Lights(edge);
            // Air and wires under the ceiling.
            if(Stop_.Light==0||Stop_.Light==1)for(float x=0;x<W-.1f;x+=2.35f){Put(x+1.175f,5.75f,0);Box(-1.175f,1.175f,Tall-.42f,Tall-.06f,-.3f,.3f,Ink(44),.9f,true);Box(-1.179f,-1.12f,Tall-.44f,Tall-.05f,-.32f,.32f,Ink(Steel),.8f,true);Box(-1.175f,1.175f,Tall-.16f,Tall-.1f,.9f,.96f,Ink(Red),.9f,true);}
            ghost=false;turned=false;if(front)TrackSide(false);else{turned=true;WallSide(edge);turned=false;}
            if(back){turned=true;TrackSide(true);turned=false;}else WallSide(edge);
            // Pillars with adverts and benches between them.
            for(int i=0;7.8f+i*7.8f<W-2;i++){float x=7.8f+i*7.8f;Pillar(x,5.75f,i*2%5);if(x+7.8f>W-2)break;Bank(x+3.9f,5.4f,0,5,Stop_.Seat);Bank(x+3.9f,6.15f,1,5,Stop_.Seat);}
            Put(0,0,1);SideWall(true,StairEnd,edge);Band(0,length);SideWall(false,0,edge);Band(0,length);
            Put(W-.01f,3.2f,3);LightBox(0,1.52f,1.35f,1);Put(W-.01f,edge*.5f,3);Mural(-1.9f,1.9f,.62f,2.32f);Put(W-.01f,edge-2.9f,3);Plate(0,1.62f,.03f,1.3f,HowTo);Put(.01f,10.6f,2);LightBox(0,1.52f,1.35f,2);
            Hung(4.6f,8.6f,0,2.95f,1.9f,WayLeft,WayRight);Hung(.78f,1.62f,0,3.15f,1.3f,WayRight);
            // Down to the other platform.
            if(StairDown){bool downBack=!MetroLine.Tracked(sign,level+1,false);MetroLine.Serves(sign,level+1,downBack,out int line,out int way);if(MetroLine.Changes(sign))Hung(2.9f,edge-2.5f,0,2.95f,2.2f,line==1?ToSecond:ToRail);else Hung(2.9f,edge-2.5f,0,2.95f,2.2f,Tracks+MetroLine.Slot(line,way,sign));}
            if(MetroLine.Changes(sign))foreach(float x in new[]{16.5f,W-12})Hung(x,edge*.5f,3,2.98f,2.4f,ToChange,ToChange);
            for(int i=0;i<2;i++){Round_(3.4f,back?edge*.5f:.45f,i);}
            PlatformOwn(edge,front&&back);
        }
        // The long wall opposite the track: maps, pictures, and what one needs once in a lifetime.
        private void WallSide(float edge)
        {
            ghost=true;Panel(new Vector3(W,0,.005f),Vector3.left,Vector3.up,W,Tall,Vector3.forward,Stop_.Wall,1.2f);ghost=false;Put(W,.006f,1);Band(0,W);
            for(int i=0;i<4;i++){Put(4.4f+i*2.9f,.01f,1);LightBox(0,1.52f,1.35f,i);}Put(17.1f,.01f,1);Plate(0,1.75f,.03f,3.2f,Network);Put(19.7f,.01f,1);Cabinet(0,FireBox,Red);Put(20.7f,.01f,1);Cabinet(0,FirstAid,Green);Put(21.7f,.01f,1);Cabinet(0,HelpPhone,Red);Put(24.6f,.01f,1);LightBox(0,1.52f,1.35f,0);Put(42.25f,.01f,1);Plate(0,1.75f,.03f,3.2f,Network);
            // Beside the red cabinet what belongs to it, and cameras that watch the edge.
            Put(19.7f,.01f,1);ghost=true;Model("Extinguisher",-.62f,.22f);Model("Alarm",-.62f,.01f,1.35f,null,1.3f);foreach(float x in new[]{2.4f,14.2f,25.4f,42.25f,W-1.2f}){Put(x,.012f,1);Model("Camera",0,0,3.15f);}ghost=false;
            Put(W,.01f,1);for(float x0=27.0f;x0+13<W;x0+=17.5f)Mural(W-x0-13,W-x0,.62f,2.32f);
        }
        // An edge with its doors of glass, the bed of the track, and the wall of the tunnel behind it.
        private void TrackSide(bool other)
        {
            float edge=D-MetroLine.Edge,mid=D-MetroLine.Edge*.5f,far=MetroLine.Tunnel,bed=-MetroLine.Track;const float roof=MetroTrack.Roof;MetroLine.Serves(sign,level,other,out int line,out int way);int ink=MetroLine.Colours[line],slot=MetroLine.Slot(line,way,sign);ghost=true;
            // The tunnel goes on behind both walls.
            float all=W+far*2;Panel(new Vector3(-far,bed,edge),Vector3.right,Vector3.forward,all,MetroLine.Edge,Vector3.up,9,1.7f);Panel(new Vector3(-far,bed,D-.01f),Vector3.right,Vector3.up,all,roof-bed,Vector3.back,3,1.7f,.62f);Panel(new Vector3(-far,roof,edge),Vector3.right,Vector3.forward,all,MetroLine.Edge,Vector3.down,9,1.7f,1.2f);
            // What one sees of the near side from a train.
            foreach(float x in new[]{-far,W})Panel(new Vector3(x,bed,edge),Vector3.right,Vector3.up,far,roof-bed,Vector3.forward,3,1.7f,.62f);Panel(new Vector3(0,bed,edge),Vector3.right,Vector3.up,W,-bed,Vector3.forward,3,1.7f,.7f);
            for(float x=-far;x<W+far-.1f;x+=.65f){Put(x,mid,0);Box(.2f,.46f,bed,bed+.10f,-1.25f,1.25f,Ink(5),.8f);}
            for(float x=-far;x<W+far-.1f;x+=3.0f)
            {
                float b=Math.Min(W+far,x+3)-x;Put(x,mid,0);foreach(float s in new[]{-.72f,.72f}){Box(0,b,bed+.10f,bed+.13f,s-.07f,s+.07f,Ink(Graphite));Box(0,b,bed+.13f,bed+.25f,s-.034f,s+.034f,Ink(Steel));}
                Put(x,D-.01f,0);foreach(float y in new[]{.35f,.50f,.65f,2.95f})Box(0,b,y-.03f,y+.03f,.03f,.09f,Ink(Black),.8f,true);Box(-.004f,.05f,.25f,.75f,0,.12f,Ink(Steel),.7f);Box(b*.5f-.32f,b*.5f+.32f,2.70f,2.80f,.02f,.10f,Ink(Graphite));Front(b*.5f-.3f,b*.5f+.3f,2.71f,2.79f,.104f,Ink(Cold),1,1.7f);
            }
            for(float x=0;x<W-.01f;x+=2.5f){Put(x,D-.01f,0);Box(0,2.5f,.95f,1.10f,.01f,.04f,Ink(Stop_.Accent),.9f);Box(0,2.5f,2.30f,2.40f,.01f,.04f,Ink(ink),.9f);}
            ghost=false;for(int i=1;i<MetroLine.Doors;i+=3){Put(W*.5f+MetroLine.Door(i),D-.01f,0);Plate(0,1.62f,.05f,3.2f,StopName+sign,1.25f);}
            // Doors of glass all along the edge, under a beam with the name of the stop.
            Put(W*.5f,edge,0);for(int k=0;k<=MetroLine.Doors;k++)Solid(k==0?-W*.5f:MetroLine.Door(k-1)+MetroLine.DoorHalf,k==MetroLine.Doors?W*.5f:MetroLine.Door(k)-MetroLine.DoorHalf,0,2.4f,-.06f,.06f);ghost=true;int parts=(int)Math.Ceiling(W/3.5f);for(int i=0;i<parts;i++){float a=(i/(float)parts-.5f)*W,b=a+W/parts;Box(a,b,2.10f,3.0f,-.05f,.12f,Ink(Silver),1,true);Box(a,b,2.52f,3.02f,.12f,.135f,Ink(ink));Box(a,b,3.0f,Tall,-.05f,.02f,Ink(White),.9f);Box(a,b,3.02f,3.09f,.02f,.05f,Ink(Stop_.Accent));}ghost=false;
            for(int k=0;k<MetroLine.Doors;k++)
            {
                float c=MetroLine.Door(k),h=MetroLine.DoorHalf,next=k+1<MetroLine.Doors?MetroLine.Door(k+1)-h:W*.5f;Put(W*.5f,edge,0);ghost=true;
                void Post(float a)=>Box(a-.045f,a+.045f,0,2.10f,-.048f,.048f,Ink(Steel));Post(c-h-.045f);Post(c+h+.045f);if(k==0)Fixed(-W*.5f,c-h);Fixed(c+h,next);
                void Fixed(float a0,float a1){a0+=.09f;a1-=k+1<MetroLine.Doors||a1<c?.09f:0;if(a1-a0<.2f)return;Box(a0,a1,0,.34f,-.03f,.03f,Ink(Silver));Box(a0,a1,1.02f,1.07f,-.02f,.045f,Ink(Steel));Box(a0,a1,1.40f,1.415f,-.004f,.004f,Ink(White));Box(a0,a1,1.45f,1.465f,-.004f,.004f,Ink(White));if(a1-a0>1.4f){float m=(a0+a1)*.5f;Box(m-.03f,m+.03f,.34f,2.12f,-.03f,.03f,Ink(Steel));}}
                // Lamps, the number of the door, stickers, and lines on the floor for those who wait.
                Box(c-.16f,c+.16f,2.36f,2.40f,.12f,.14f,Ink(Graphite));Front(c-.14f,c+.14f,2.365f,2.395f,.142f,Ink(Green),1,1.8f);Digit(MetroLine.CarOf(k)+1,c-.09f,2.17f,.124f,.13f);Box(c-.02f,c+.02f,2.23f,2.245f,.12f,.126f,Ink(White));Digit(MetroLine.DoorOf(k)+1,c+.09f,2.17f,.124f,.13f);ghost=false;
                Plate(c+h+.50f,1.22f,.012f,.24f,Sticker+k%4,1.2f,White,.01f);if(k<MetroLine.Doors-1)Plate(c+h+1.92f,1.22f,.012f,.24f,Sticker+(k+1)%4,1.2f,White,.01f);
                float x=W*.5f+c;foreach(float s in new[]{-1f,1f}){float q=x+s*.98f;Front3(Math.Min(q-.2f,q+.2f),Math.Max(q-.2f,q+.2f),edge-2.0f,edge-.72f,.008f,Ink(ink));Front3(q-.13f,q+.13f,edge-1.92f,edge-.80f,.011f,Ink(White));Front3(q-.06f,q+.06f,edge-1.8f,edge-1.0f,.014f,Ink(ink));}
                Put(W*.5f,edge,0);At(Use.Train,c,.9f,other?k+MetroLine.Doors:k);
            }
            for(int k=0;k<MetroLine.Doors;k+=2){Put(W*.5f+MetroLine.Door(k)+MetroLine.Pitch*.5f,edge,0);if(!plan)Board(Boards,P(0,2.77f,.139f),along,out_,5.9f,StopStrip+slot,1.35f);}
            // Which way the trains go from here, on boards across the platform.
            foreach(float x in new[]{11.0f,W*.5f,W-11})Hung(x,edge-2.15f,0,3.0f,2.3f,Tracks+slot);
            Blocks_(.05f,W-.05f,edge-.62f,edge-.30f);if(!other||!MetroLine.Tracked(sign,level,false)){turned=false;Blocks_(.65f,.95f,.35f,1.2f);Blocks_(.65f,3.0f,1.2f,1.5f);if(other)Blocks_(2.7f,3.0f,.62f,1.2f);else Blocks_(2.7f,3.0f,1.5f,edge-.62f);turned=other;}
            // The frames of the lamps that tell of the trains; the writing itself comes with the game.
            foreach(var at in LampsAt(W,D)){Put(at.x,at.z,2);ghost=true;float h=BoardHigh(Lamps,LampsWide)*.5f+.05f,w=LampsWide*.5f+.06f;Box(-w,w,at.y-h,at.y+h,-.09f,.09f,Ink(Black),1,true);foreach(float s in new[]{-.7f,.7f})Box(s-.015f,s+.015f,at.y+h,Tall,-.015f,.015f,Ink(Steel));ghost=false;}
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
                    (float x,float y)[] Cut(float k){float w=MetroLine.Edge*.5f+.72f*k,h=MetroTrack.Roof,c=.9f*k;return new[]{(-w,bed),(-w,h-c),(-w+c,h),(w-c,h),(w,h-c),(w,bed)};}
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
        public static Vector3[] LampsAt(float w,float d)=>new[]{new Vector3(7.0f,3.12f,d-MetroLine.Edge-1.75f),new Vector3(w*.36f,3.12f,d-MetroLine.Edge-1.75f),new Vector3(w*.62f,3.12f,d-MetroLine.Edge-1.75f),new Vector3(w-7,3.12f,d-MetroLine.Edge-1.75f)};
    }
}
