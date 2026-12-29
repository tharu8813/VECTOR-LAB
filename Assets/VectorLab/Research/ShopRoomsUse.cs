using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What somebody who walks about in a room bumps into, and what they can use there.
    public sealed partial class ShopRooms
    {
        public enum Use { Staff, Seat, Table, Rack, Kiosk, Pickup, Return, Checkout, SelfCheckout, Ticket, Teller, Atm, Desk, Reception, Doctor, Medicine, Cpr, Truck, Mender, Elevator, Bed, Wardrobe, Fridge, Tv, Shower, Toilet, Sink, TicketMachine, GateIn, GateOut, Train, Piano, Donate, Board, Fitting, Cart, Telescope, TopUp, Locker }
        // Where somebody stands for it, and the way they look then. A table has its height in At, a seat the way one sits.
        public readonly struct Point{public readonly Use What;public readonly Vector3 At,Way;public readonly int Arg;public Point(Use what,Vector3 at,Vector3 way,int arg){What=what;At=at;Way=way;Arg=arg;}}
        public readonly struct Block{public readonly float X0,X1,Y0,Y1,Z0,Z1;public Block(float x0,float x1,float y0,float y1,float z0,float z1){X0=x0;X1=x1;Y0=y0;Y1=y1;Z0=z0;Z1=z1;}}
        public readonly List<Point> Points=new List<Point>();
        public readonly List<Block> Blocks=new List<Block>();
        // Boards with words, out of VenueSign.png.
        public readonly MapBuilder Signs=new MapBuilder();
        // In halls a lamp reaches only so far.
        private readonly float reach;
        private bool ghost;
        // Stairs up along the left wall, from the front to the back. The same in every house that has them.
        public const float StairWide=1.55f,StairFrom=1.7f,StairLong=6.8f,Slab=.3f;
        public readonly bool StairUp,StairDown;

        // Something in the way of legs and belly, in the frame that is set.
        private void Solid(float a0,float a1,float y0,float y1,float w0,float w1)
        {
            // Large things overhead, such as a wall above a door or a menu board, only stop the camera.
            bool overhead=y0+o.y>1.95f&&y1-y0>.4f&&Math.Abs(a1-a0)>.8f;if(ghost||y1+o.y<.36f||y0+o.y>1.6f&&!overhead)return;var p=P(a0,0,w0);var q=P(a1,0,w1);float x0=Math.Min(p.x,q.x),x1=Math.Max(p.x,q.x),z0=Math.Min(p.z,q.z),z1=Math.Max(p.z,q.z);y0+=o.y;y1+=o.y;
            if(x1-x0<.02f&&z1-z0<.02f)return;const float e=.03f;
            foreach(var b in Blocks)if(x0>b.X0-e&&x1<b.X1+e&&z0>b.Z0-e&&z1<b.Z1+e&&y1<b.Y1+.6f&&y0>b.Y0-.6f)return;
            Blocks.Add(new Block(x0,x1,y0,y1,z0,z1));
        }
        // Places along a shelf from where one takes something.
        private void Racks(float a0,float a1,float deep,int sheet)
        {int n=Math.Max(1,(int)Math.Round((a1-a0)/1.3f));for(int i=0;i<n;i++)Points.Add(new Point(Use.Rack,P(a0+(a1-a0)*(i+.5f)/n,0,deep+.42f),out_*-1,sheet));}
        // Goods laid out towards the window are taken from behind, inside the shop.
        private bool racked=true;
        private void Behind(float a0,float a1,float w,int sheet){int n=Math.Max(1,(int)Math.Round((a1-a0)/1.3f));for(int i=0;i<n;i++)Points.Add(new Point(Use.Rack,P(a0+(a1-a0)*(i+.5f)/n,0,-w-.40f),out_,sheet));}
        private void At(Use what,float a,float w,int arg=0)=>Points.Add(new Point(what,P(a,0,w),out_*-1,arg));

        // A hall that belongs to one of the larger places: "stair" on the lower floor, "hole" on the one above.
        public ShopRooms(Fit fit,float width,float depth,float tall,int seed,int sign,bool stair,bool hole,bool plan,int level=0)
        {
            W=width;D=depth;Tall=tall;left=true;this.sign=sign;this.level=level;this.plan=plan;StairUp=stair;StairDown=hole;reach=8.5f;state=unchecked((uint)seed*2654435761u+977);for(int i=0;i<4;i++)R();
            int nx=Math.Max(1,(int)Math.Round(W/3)),nz=Math.Max(1,(int)Math.Round(D/3));for(int i=0;i<nx;i++)for(int k=0;k<nz;k++)lamps.Add(new Vector3((i+.5f)*W/nx,Math.Min(Tall,4.2f)-.05f,(k+.5f)*D/nz));
            Furnish(fit);if(stair)Stairs();if(hole)Rails();
        }

        // ---- Pieces for halls ----

        // A frame with its zero at a place; it looks to the street (0), into the house (1), to the right (2) or to the left (3).
        private void Put(float x,float z,int dir)
        {o=V(new Vector3(x,0,z));along=N(dir==0?Vector3.right:dir==1?Vector3.left:dir==2?Vector3.forward:Vector3.back);out_=N(dir==0?Vector3.back:dir==1?Vector3.forward:dir==2?Vector3.right:Vector3.left);length=0;}
        // The other side of a platform is this side turned round its middle.
        private bool turned;private readonly int level;
        private Vector3 V(Vector3 p)=>turned?new Vector3(W-p.x,p.y,D-MetroLine.Edge-p.z):p;
        private Vector3 N(Vector3 way)=>turned?new Vector3(-way.x,way.y,-way.z):way;
        private float StairEnd=>StairFrom+StairLong;
        private void Hall(int floor,int wall,int back,int ceiling,float size=1.2f)
        {
            ghost=true;
            void Level(bool up,int cell,bool open)
            {
                float y=up?Tall:0;var n=up?Vector3.down:Vector3.up;float glow=up&&ceiling==8?1.12f:-1;void Part(float x0,float x1,float z0,float z1)=>Panel(new Vector3(x0,y,z0),Vector3.right,Vector3.forward,x1-x0,z1-z0,n,cell,size,1,glow);
                if(!open){Part(0,W,0,D);return;}Part(StairWide,W,0,D);Part(0,StairWide,0,StairFrom);Part(0,StairWide,StairEnd,D);
            }
            Level(false,floor,StairDown);Level(true,ceiling,StairUp);
            Panel(new Vector3(0,0,D-.01f),Vector3.right,Vector3.up,W,Tall,Vector3.back,back,1.2f);Panel(new Vector3(.005f,0,0),Vector3.forward,Vector3.up,D,Tall,Vector3.right,wall,1.2f);Panel(new Vector3(W-.005f,0,D),Vector3.back,Vector3.up,D,Tall,Vector3.left,wall,1.2f);
            foreach(int s in new[]{0,1,2}){if(s==0)Back();else SideWall(s==1,s==1&&StairDown?StairEnd:0,D-.03f);Box(0,length,0,.09f,0,.018f,Ink(Graphite));}ghost=false;
        }
        // The board number "sign" in the frame that is set, its middle at a and y.
        private void Label(float a,float y,float w,float wide,int number,bool both=false)
        {
            if(plan)return;float high=wide/6.5f,u=SpatialCityNames.Column(number),v=1-(SpatialCityNames.Row(number)+1)/26f;
            void Side(bool turned)
            {
                var n=turned?out_*-1:out_;Vector3 Q(float s,float t)=>P(a+(turned?-1:1)*s*wide*.5f,y+t*high*.5f,w+(turned?-.012f:.012f));const float k=.0012f;
                Signs.Quad(Q(-1,-1),Q(-1,1),Q(1,1),Q(1,-1),n,new Vector3(u+k,v+k,1.15f),new Vector3(u+k,v+1/26f-k,1.15f),new Vector3(u+.25f-k,v+1/26f-k,1.15f),new Vector3(u+.25f-k,v+k,1.15f));
            }
            Side(false);if(both)Side(true);bool was=ghost;ghost=true;Box(a-wide*.5f-.02f,a+wide*.5f+.02f,y-high*.5f-.02f,y+high*.5f+.02f,w-.012f,w+.010f,Ink(Graphite));if(both)Box(a-wide*.5f-.02f,a+wide*.5f+.02f,y-high*.5f-.02f,y+high*.5f+.02f,w-.0105f,w+.0105f,Ink(Graphite));ghost=was;
        }
        // One that hangs from the ceiling.
        private void Hanging(float x,float z,float y,float wide,int number,int dir=0)
        {Put(x,z,dir);ghost=true;foreach(float s in new[]{-.4f,.4f})Box(s*wide-.008f,s*wide+.008f,y,Tall,-.008f,.008f,Ink(Steel));ghost=false;Label(0,y,0,wide,number,true);}
        private void Kiosk(float x,float z,int dir,Use what,int arg=0,int body=White)
        {
            Put(x,z,dir);Box(-.27f,.27f,0,.05f,-.2f,.2f,Ink(Graphite));Box(-.2f,.2f,.05f,.95f,-.1f,.1f,Ink(body));Box(-.27f,.27f,.95f,1.78f,-.09f,.09f,Ink(Graphite),Ink(body));Front(-.24f,.24f,1.0f,1.74f,.094f,Cell(47).Cut(.14f,.50f,.86f,.93f),1,1.45f);
            Box(-.09f,.09f,.78f,.92f,.1f,.17f,Ink(Black));Front(-.07f,.07f,.82f,.90f,.172f,Ink(54),1,1.2f);At(what,0,.68f,arg);
        }
        // Chairs in a row, fixed to a bar.
        private void Bank(float x,float z,int dir,int count,int seat=Navy)
        {
            Put(x,z,dir);float w=count*.56f;bool boards=seat==Steel&&Model("Bench",0,.05f,0,null,w/1.84f,1,.9f);unseen=boards;Box(-w*.5f,w*.5f,.36f,.41f,-.05f,.05f,Ink(Steel));foreach(float e in new[]{-w*.42f,w*.42f})Box(e-.03f,e+.03f,0,.36f,-.2f,.2f,Ink(Steel));
            for(int i=0;i<count;i++){float a=(i-(count-1)*.5f)*.56f;if(!boards)unseen=RoomModels.Here&&!plan&&RoomModels.Seat(Mesh,P(a,0,.25f),out_,.51f,.53f,.47f,.94f,seat==Red?3:2,(p,n)=>Light(p,n));Box(a-.25f,a+.25f,.41f,.46f,-.22f,.24f,Ink(seat),1,true);Box(a-.25f,a+.25f,.50f,.92f,-.27f,-.21f,Ink(seat));if(!boards){unseen=false;if(RoomModels.Here)Box(a-.24f,a+.24f,.40f,.92f,-.278f,-.262f,Ink(Graphite));}Points.Add(new Point(Use.Seat,P(a,0,0),out_,0));}unseen=false;
        }
        private void Sofa(float x,float z,int dir,float wide,int ink)
        {
            Put(x,z,dir);unseen=Model("Sofa",0,0,0,null,(wide+.12f)/1.81f,1.12f,1);Box(-wide*.5f,wide*.5f,.06f,.44f,-.4f,.4f,Ink(ink));Box(-wide*.5f,wide*.5f,.44f,.84f,-.42f,-.2f,Ink(ink));foreach(float s in new[]{-1f,1f})Box(s*wide*.5f-.08f,s*wide*.5f+.08f,.06f,.62f,-.4f,.4f,Ink(ink));unseen=false;
            int n=Math.Max(1,(int)(wide/.75f));for(int i=0;i<n;i++)Points.Add(new Point(Use.Seat,P((i-(n-1)*.5f)*.72f,0,.08f),out_,0));
        }
        private void Wall(float x0,float x1,float z0,float z1,int cell,float high=0,bool glass=false)
        {
            if(high<=0)high=Tall;Put((x0+x1)*.5f,(z0+z1)*.5f,0);float a=(x1-x0)*.5f,w=(z1-z0)*.5f;Solid(-a,a,0,high,-w,w);bool wide=x1-x0>z1-z0;ghost=true;
            foreach(int d in wide?new[]{0,1}:new[]{2,3}){Put((x0+x1)*.5f,(z0+z1)*.5f,d);float l=wide?a:w,t=wide?w:a;for(float q=-l;q<l-.01f;q+=1.2f)for(float y=0;y<high-.01f;y+=1.2f){float e=Math.Min(l,q+1.2f),f=Math.Min(high,y+1.2f);Front(q,e,y,f,t,Cell(cell).Cut(0,0,(e-q)/1.2f,(f-y)/1.2f));}}
            Put((x0+x1)*.5f,(z0+z1)*.5f,0);foreach(float s in new[]{-1f,1f}){Put(wide?s>0?x1:x0:(x0+x1)*.5f,wide?(z0+z1)*.5f:s>0?z1:z0,wide?s>0?2:3:s>0?1:0);float t=wide?w:a;Front(-t,t,0,high,0,Ink(Silver));}
            if(high<Tall-.01f){Put((x0+x1)*.5f,(z0+z1)*.5f,0);Box(-a,a,high,high+.02f,-w,w,Ink(Silver));}ghost=false;
        }
        // A desk with a screen on it and somebody behind it, who looks along "dir".
        private void Office(float x,float z,int dir,Use what,bool staff=true,int arg=0,int top=11)
        {
            Put(x,z,dir);unseen=Model("Desk",0,0,0,out_*-1,.7f,.74f/.79f,.75f);Box(-.7f,.7f,.70f,.74f,-.35f,.35f,Cell(top),1,true);Solid(-.7f,.7f,0,.74f,-.35f,.35f);foreach(float s in new[]{-.66f,.62f})Box(s,s+.04f,0,.70f,-.33f,.33f,Ink(Graphite));Box(-.62f,.62f,.25f,.695f,.28f,.30f,Ink(Silver));unseen=false;
            Box(.12f,.60f,.90f,1.20f,-.12f,-.09f,Ink(Graphite));Box(.34f,.38f,.74f,.92f,-.12f,-.09f,Ink(Graphite));Round(-.4f,.05f,.74f,.84f,.035f,.04f,Ink(White),Ink(39),8);Box(-.2f,.08f,.74f,.76f,-.1f,.12f,Ink(Cream));
            var behind=P(0,0,-.78f);var way=out_;if(what!=Use.Table)At(what,0,.82f,arg);if(staff)Person(behind.x,behind.z,way,TownPeople.Kind.Idle,true);
        }
        private void Stairs()
        {
            const int steps=22;float rise=(Tall+Slab)/steps,run=StairLong/steps;Put(StairWide*.5f,0,1);along=Vector3.right;ghost=true;
            for(int i=0;i<steps;i++)
            {
                float z=StairFrom+i*run,y=(i+1)*rise,h=StairWide*.5f;Face(new Vector3(0,y-rise,z),new Vector3(0,y,z),new Vector3(StairWide,y,z),new Vector3(StairWide,y-rise,z),Vector3.back,Ink(45),.95f);
                Face(new Vector3(0,y,z),new Vector3(0,y,z+run),new Vector3(StairWide,y,z+run),new Vector3(StairWide,y,z),Vector3.up,Cell(11).Cut(0,0,1,.25f),1.05f);
                Face(new Vector3(StairWide,Math.Max(0,y-.45f),z),new Vector3(StairWide,y,z),new Vector3(StairWide,y,z+run),new Vector3(StairWide,Math.Max(0,y-.45f),z+run),Vector3.right,Ink(Silver),.9f);
                Face(new Vector3(0,Math.Max(0,y-.45f),z),new Vector3(0,Math.Max(0,y-.45f),z+run),new Vector3(StairWide,Math.Max(0,y-.45f),z+run),new Vector3(StairWide,Math.Max(0,y-.45f),z),Vector3.down,Ink(White),.7f);
                if(i%2==0){Put(StairWide-.04f,z+run*.5f,0);Box(-.012f,.012f,y,y+.92f,-.012f,.012f,Ink(Graphite));}
            }
            // The rail, and the edge of the floor above.
            for(int i=0;i<steps;i++){float z=StairFrom+i*run,y=(i+1)*rise+.92f-rise;float x0=StairWide-.07f,x1=StairWide-.01f;Face(new Vector3(x0,y,z),new Vector3(x0,y+rise,z+run),new Vector3(x1,y+rise,z+run),new Vector3(x1,y,z),Vector3.up,Ink(DarkWood),1.1f);foreach(float x in new[]{x0,x1})Face(new Vector3(x,y-.05f,z),new Vector3(x,y,z),new Vector3(x,y+rise,z+run),new Vector3(x,y+rise-.05f,z+run),x==x0?Vector3.left:Vector3.right,Ink(DarkWood),1);}
            Face(new Vector3(StairWide,Tall,StairFrom),new Vector3(StairWide,Tall+Slab,StairFrom),new Vector3(StairWide,Tall+Slab,StairEnd),new Vector3(StairWide,Tall,StairEnd),Vector3.left,Ink(White),.9f);Face(new Vector3(0,Tall,StairFrom),new Vector3(0,Tall+Slab,StairFrom),new Vector3(StairWide,Tall+Slab,StairFrom),new Vector3(StairWide,Tall,StairFrom),Vector3.forward,Ink(White),.9f);
            ghost=false;Blocks.Add(new Block(StairWide,StairWide+.06f,0,Tall+Slab+.9f,StairFrom+.35f,StairEnd));if(!StairDown)Blocks.Add(new Block(0,StairWide,0,Tall+Slab-.4f,StairEnd,StairEnd+.06f));
        }
        private void Rails()
        {
            void Rail(float x0,float x1,float z0,float z1){Blocks.Add(new Block(x0,x1,0,1.05f,z0,z1));Put((x0+x1)*.5f,(z0+z1)*.5f,0);ghost=true;float a=(x1-x0)*.5f,w=(z1-z0)*.5f;Box(-a,a,.98f,1.04f,-w,w,Ink(DarkWood),1,true);int n=(int)(Math.Max(a,w)*2/.14f);for(int i=0;i<=n;i++){float t=-1+2f*i/n;if(a>w)Box(t*a-.01f,t*a+.01f,0,.98f,-.01f,.01f,Ink(Graphite));else Box(-.01f,.01f,0,.98f,t*w-.01f,t*w+.01f,Ink(Graphite));}ghost=false;}
            Rail(StairWide,StairWide+.06f,StairFrom-.06f,StairEnd);if(!StairUp)Rail(0,StairWide+.06f,StairFrom-.06f,StairFrom);
        }
        // Shelves far too many for single goods: every board shows one long picture.
        private void Gondola(float x0,float x1,float z,int[] sheets,float high=1.75f)
        {
            foreach(int dir in new[]{0,1})
            {
                Put((x0+x1)*.5f,z,dir);float a=(x1-x0)*.5f;Solid(-a,a,0,high,0,.46f);Racks(-a,a,.46f,sheets[dir%sheets.Length]);ghost=true;Box(-a+.004f,a-.004f,0,.12f,0,.45f,Ink(Graphite));Box(-a,a,high,high+.03f,0,.4f,Ink(White));int boards=4;float step=(high-.14f)/boards;
                for(int i=0;i<boards;i++)
                {
                    float y=.14f+i*step;Box(-a,a,y-.02f,y,0,.46f,Ink(White));Prices(-a+.02f,a-.02f,y,.463f);int sheet=sheets[(dir+i/2)%sheets.Length];float wide=sheet==18||sheet==19||sheet==21?.36f:.68f,tall=sheet==18||sheet==21?.13f:sheet==19||sheet==22?.24f:.27f;tall=Math.Min(tall,step-.05f);int row=N(4);
                    for(float b=-a+.03f;b+wide<a;b+=wide+.01f){if(R()<.04f)continue;float v=(3-(row+N(2))%4)/4f,back=R(0,.05f);Front(b,b+wide,y,y+tall,.42f-back,Cell(sheet).Cut(.004f,v+.004f,.996f,v+.246f),1);Face(P(b,y+tall,.42f-back),P(b,y+tall,.1f),P(b+wide,y+tall,.1f),P(b+wide,y+tall,.42f-back),Vector3.up,Ink(45),.8f);}
                }
                foreach(float s in new[]{-1f,1f}){Put(s>0?x1:x0,z,s>0?2:3);Front(-.46f,.46f,0,high,0,Ink(White),.95f);}ghost=false;
            }
        }
        private void Basin(float x,float z,int dir){Put(x,z,dir);Box(-.3f,.3f,.70f,.86f,-.24f,.24f,Ink(White));Box(-.1f,.1f,0,.7f,-.1f,.1f,Ink(White));Round(0,-.16f,.86f,1.06f,.015f,.015f,Ink(Silver),Ink(Silver),6);Front(-.35f,.35f,1.15f,1.95f,-.22f,Ink(35),1,.85f);At(Use.Sink,0,.62f);}
        private void Bed(float x,float z,int dir,float wide,int cover,Use what,int arg=0)
        {
            Put(x,z,dir);float a=wide*.5f;Box(-a,a,.10f,.34f,-1,1,Ink(MidWood));Box(-a+.02f,a-.02f,.34f,.54f,-.98f,.98f,Ink(White));Box(-a,a,.40f,.58f,-.35f,1.0f,Ink(cover));Box(-a,a,.1f,.95f,-1.05f,-1,Ink(MidWood));for(int i=0;i<(wide>1.2f?2:1);i++){float c=wide>1.2f?(i-.5f)*a:0;Box(c-.27f,c+.27f,.54f,.66f,-.88f,-.52f,Ink(Cream));}
            var side=P(a+.5f,0,.1f);Points.Add(new Point(what,side,along*-1,arg));
        }
        private void Wardrobe(float x,float z,int dir,float wide,Use what)
        {Put(x,z,dir);Box(-wide*.5f,wide*.5f,0,2.15f,-.3f,.3f,Cell(6));Front(-wide*.5f+.06f,wide*.5f-.06f,.4f,1.95f,.304f,Cell(57),1);At(what,0,.8f);}
        private void Tray(float x,float z,int dir){Put(x,z,dir);Box(-.5f,.5f,0,1.15f,-.3f,.3f,Ink(Graphite),Cell(6));Box(-.52f,.52f,1.15f,1.19f,-.32f,.32f,Cell(11));Front(-.38f,.38f,.72f,.98f,.304f,Ink(Black));for(int i=0;i<5;i++)Box(-.2f,.2f,1.19f+i*.02f,1.205f+i*.02f,-.15f,.15f,Ink(i%2==0?Red:MidWood));Label(0,1.42f,0,.9f,24);At(Use.Return,0,.75f);}
        // Food from a kitchen: a counter with the kitchen behind it, somebody who takes orders and a place to fetch them.
        private void Serve(float x0,float x1,float z,int front,int top,int menu,bool kitchen=true)
        {
            Put((x0+x1)*.5f,z,0);float a=(x1-x0)*.5f;Counter(-a,a,-.3f,.3f,front,top,1.0f);ghost=true;if(kitchen)for(float b=-a;b<a-.1f;b+=2.4f){float e=Math.Min(a,b+2.4f);Front(b,e,.3f,2.5f,-(D-z)+.05f,Cell(55).Cut(0,0,(e-b)/2.4f,1),1,.95f);}
            if(menu>=0)for(float b=-a+.1f;b+.95f<a;b+=1.05f)Front(b,b+1.0f,2.3f,2.95f,-.2f,Cell(menu).Cut(0,menu==41?.5f:.05f,1,.97f),1,1.1f);ghost=false;Box(-a,a,2.22f,3.0f,-.26f,-.22f,Ink(Black),1,true);
            Person((x0+x1)*.5f-a*.45f,z+.75f,Vector3.back,TownPeople.Kind.Idle,true);Put((x0+x1)*.5f,z,0);Label(a-.75f,1.82f,.28f,1.3f,23);foreach(float s in new[]{a-1.35f,a-.15f})Box(s-.012f,s+.012f,1.04f,1.75f,.26f,.28f,Ink(Steel));At(Use.Pickup,a-.75f,.85f);
        }
        private void Dining(float x0,float x1,float z0,float z1,int top,int seat,bool food,float busy=.35f)
        {
            int nx=Math.Max(1,(int)((x1-x0)/2.25f)),nz=Math.Max(1,(int)((z1-z0)/1.75f));
            for(int i=0;i<nx;i++)for(int k=0;k<nz;k++)
            {
                float x=x0+(i+.5f)*(x1-x0)/nx,z=z0+(k+.5f)*(z1-z0)/nz;bool taken=R()<busy;
                int style=(i+k+sign)%4;if(food&&style==0)style=1;
                bool big=!food?false:(i+k)%3==0&&(x1-x0)/nx>2.4f;float tw=big?1.04f:style==0?.72f:.78f,td=big?.74f:style==0?.72f:.68f;
                Table(x,z,tw,td,top,food,big?4:2,seat,Graphite,style);if(taken)Pair(x,z,tw*.5f+.21f);
            }
        }
        private void Picture(float a,float y,int k){ghost=true;Frame(a-.4f,a+.4f,y-.4f,y+.4f,Of(62,k%4,2),DarkWood);ghost=false;}
        private void Poster(float a,float y,int k){ghost=true;Frame(a-.42f,a+.42f,y-.42f,y+.42f,Of(42,k%4,2),Silver);ghost=false;}
    }
}
