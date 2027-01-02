using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Shops from the inside: shelves full of goods, counters, tables and what hangs on the walls.
    // x runs to the right for somebody who looks in from the street, z into the house. All of it takes
    // its pictures from one sheet, Goods.png of 8 by 8; the third coordinate says how much light falls there.
    public sealed partial class ShopRooms
    {
        public enum Fit { Convenience, Cafe, Books, Food, Desk, Clothes, Flowers, Pharmacy, Mart, Bakery, Hair, Pub, Laundry, Optician, Snacks, Lobby,
            // More shops of the street, including vacant ones for lease.
            Vacant, Stationery, Pet, Electronics, Gym, Photo, Music, Sushi, Hardware,
            // Halls of the places of VenueRooms.
            Bank, Market, Hyper, Police, Clinic, FireHall, Garage, Flats, Home, Officetel, FoodCourt, Metro, Platform, Church, School, ClassRoom, Campus, Lecture, Burger, BurgerUp, Coffee, CoffeeUp, Kitchen, BookCafe, BookUp, Fashion, FashionUp, Korean, Roof, Carriage,
            // The tower on the hill.
            TowerLobby, TowerDeck, TowerShaft, TowerCar, TowerLeaf, TowerFigure,
            // From the street down to the underground.
            MetroWay }
        // Somebody in the room: where, the way they look, and what they do.
        public readonly struct Spot{public readonly float X,Z;public readonly Vector3 Way;public readonly TownPeople.Kind Kind;public readonly bool Staff;public Spot(float x,float z,Vector3 way,TownPeople.Kind kind,bool staff){X=x;Z=z;Way=way;Kind=kind;Staff=staff;}}
        public const float High=3.0f;
        // The ceiling of this one.
        public readonly float Tall=High;
        public readonly MapBuilder Mesh=new MapBuilder();
        // What hangs on the walls does not lie in them: once everything is there, before it becomes meshes.
        public ShopRooms Settle(){MapBuilder.Settle(new[]{Mesh,Signs,Boards});return this;}
        public readonly List<Spot> Spots=new List<Spot>();
        private readonly float W,D;
        private readonly bool left,plan;
        private readonly int sign;
        private uint state;
        private float R(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/16777216f;}
        private float R(float a,float b)=>a+(b-a)*R();
        private int N(int n)=>Math.Min(n-1,(int)(R()*n));
        private readonly List<Vector3> lamps=new List<Vector3>();
        private float ambient=.40f;
        // A frame to build in: along a wall or a stand, up, and out of it towards the one who looks at it.
        private Vector3 o,along,out_;
        private float length;

        // "plan" only finds out where people are.
        public ShopRooms(Fit fit,float width,float depth,bool doorLeft,int seed,int sign,bool plan=false)
        {
            W=width;D=depth;left=doorLeft;this.sign=sign;this.plan=plan;state=unchecked((uint)seed*2654435761u+977);for(int i=0;i<4;i++)R();
            Tall=High;int nx=Math.Max(1,(int)Math.Round(W/2.2f)),nz=D>3?2:1;for(int i=0;i<nx;i++)for(int k=0;k<nz;k++)lamps.Add(new Vector3((i+.5f)*W/nx,Tall-.05f,(k+.5f)*D/nz));
            switch(fit)
            {
                case Fit.Convenience:Convenience();break;case Fit.Cafe:Cafe();break;case Fit.Books:Books();break;case Fit.Food:Food();break;case Fit.Desk:Desk();break;case Fit.Clothes:Clothes();break;
                case Fit.Flowers:Flowers();break;case Fit.Pharmacy:Pharmacy();break;case Fit.Mart:Mart();break;case Fit.Bakery:Bakery();break;case Fit.Hair:Hair();break;case Fit.Pub:Pub();break;
                case Fit.Laundry:Laundry();break;case Fit.Optician:Optician();break;case Fit.Snacks:Snacks();break;
                case Fit.Vacant:Vacant();break;case Fit.Stationery:Stationery();break;case Fit.Pet:Pet();break;case Fit.Electronics:Electronics();break;case Fit.Gym:Gym();break;case Fit.Photo:Photo();break;case Fit.Music:Music();break;case Fit.Sushi:Sushi();break;case Fit.Hardware:Hardware();break;
                default:Lobby();break;
            }
            // The wall beside the door, which one passes on the way in.
            if(fit!=Fit.Lobby&&fit!=Fit.Vacant&&fit!=Fit.Pub&&fit!=Fit.Food&&fit!=Fit.Sushi)
            {
                SideWall(true,.15f,1.65f);int first=N(4);bool shelf=fit==Fit.Convenience||fit==Fit.Pharmacy||fit==Fit.Mart||fit==Fit.Stationery||fit==Fit.Hardware;
                Frame(.12f,.62f,1.2f,1.86f,shelf||N(2)==0?Of(42,first,2):Of(62,1+first%3,2),shelf?Silver:DarkWood);Frame(.76f,1.26f,1.2f,1.86f,shelf||N(2)==0?Of(42,(first+1)%4,2):Of(62,1+(first+1)%3,2),shelf?Silver:DarkWood);
                // Light switch panel beside the door and a stand for umbrellas in the corner.
                Box(.06f,.18f,1.12f,1.28f,0,.016f,Ink(White),Ink(Silver));Box(.085f,.115f,1.17f,1.23f,.016f,.022f,Ink(Silver));Box(.125f,.155f,1.17f,1.23f,.016f,.022f,Ink(Silver));
                Round(1.36f,.16f,0,.52f,.11f,.13f,Ink(Graphite),Ink(Black),10);for(int i=0;i<3;i++)Round(1.32f+i*.04f,.12f+i%2*.07f,.2f,.86f,.018f,.012f,Ink(new[]{Navy,Black,Red}[i]),Ink(Black),5);
            }
            // Ceiling fixtures & floor props common to occupied shops: air-con cassette, dome CCTV, fire extinguisher, doormat, trash bin.
            if(fit!=Fit.Lobby&&fit!=Fit.Vacant)
            {
                if(W>3.2f&&D>2.6f)AcUnit(W*.52f,D*.54f);
                Cctv(left?.24f:W-.24f,D-.24f);
                SideWall(true,.12f,.55f);Extinguisher(.22f,.13f);
                // Indoor doormat right behind the doorway.
                float dm=Third*.5f;o=new Vector3(X(dm),0,.46f);along=Vector3.right;out_=Vector3.back;ghost=true;
                Box(-.42f,.42f,0,.014f,-.26f,.26f,Ink(Graphite),Ink(Black));
                Box(-.36f,.36f,.014f,.018f,-.20f,.20f,Ink(45));
                ghost=false;
                // Recycling / trash bin near the entrance wall.
                SideWall(true,1.45f,1.85f);TrashBin(.18f,.18f);
                // Wall clock on the far side wall (upper area).
                if(fit!=Fit.Gym&&fit!=Fit.Photo&&D>2.8f){SideWall(false,.3f,D-.3f);if(!Model("Clock",length*.5f,.004f,2.49f,null,1.1f))Frame(length*.5f-.19f,length*.5f+.19f,2.30f,2.68f,Of(62,0,2),DarkWood);}
            }
        }

        // ---- Pieces ----

        // Part of the sheet: u from left to right and v upwards.
        private readonly struct Pic{public readonly float U0,V0,U1,V1;public Pic(float u0,float v0,float u1,float v1){U0=u0;V0=v0;U1=u1;V1=v1;}
            public Pic Cut(float a,float b,float c,float d)=>new Pic(U0+(U1-U0)*a,V0+(V1-V0)*b,U0+(U1-U0)*c,V0+(V1-V0)*d);}
        private const float In=.0007f;
        private static Pic Cell(int i){float u=i%8/8f,v=1-(i/8+1)/8f;return new Pic(u+In,v+In,u+.125f-In,v+.125f-In);}
        // One of n by n in a cell, counted from the top left.
        private static Pic Of(int cell,int i,int n){float u=cell%8/8f+i%n/(8f*n),v=1-cell/8/8f-(i/n+1)/(8f*n),s=1/(8f*n);return new Pic(u+In,v+In,u+s-In,v+s-In);}
        // Plain colours: the last cell has 64 of them.
        private static Pic Ink(int i)=>Of(63,i,8).Cut(.3f,.3f,.7f,.7f);
        private const int White=0,Cream=1,Black=7,DarkWood=8,MidWood=9,LightWood=10,Red=16,Orange=17,Green=21,DeepGreen=22,Navy=28,Silver=43,Steel=44,Graphite=47,Warm=48,Cold=52,Gold=40;
        private float Light(Vector3 p,Vector3 n)
        {
            float e=ambient*(.82f+.18f*Math.Min(1,p.y));foreach(var l in lamps){var d=l-p;float r=d.magnitude;if(r<.01f)continue;if(reach>0&&r>reach)continue;float dim=reach>0?1-r*r/(reach*reach):1;e+=(reach>0?.24f*dim*dim:1.15f/lamps.Count)*(.25f+.75f*Math.Max(0,Vector3.Dot(n,d)/r))*2.4f/(1+r*r*.22f);}
            // Corners where floor and walls meet are darker.
            float low=Math.Min(1,Math.Max(0,p.y)/.5f),back=Math.Min(1,Math.Max(0,D-p.z)/.5f);return e*(.80f+.12f*low+.08f*back);
        }
        // A model in the frame that is set, its front to "way" or out of the wall. What it stands for is still gone through for what is in one's way,
        // the places to sit and the dice, only not drawn: "unseen" from the answer until the end of it.
        private bool unseen;
        private bool Model(string name,float a,float w,float y=0,Vector3? way=null,float sx=1,float sy=0,float sz=0)=>
            !plan&&!unseen&&RoomModels.Put(Mesh,name,P(a,y,w),way??out_,new Vector3(sx,sy>0?sy:sx,sz>0?sz:sx),(p,n)=>Light(p,n));
        private Vector3 P(float a,float y,float w)=>o+along*a+Vector3.up*y+out_*w;
        // Corners in order around it; the light is worked out at every corner.
        private void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Pic pic,float shade,float glow=-1)
        {
            if(plan||unseen)return;Vector3 T(Vector3 p,float u,float v)=>new Vector3(u,v,glow>=0?glow:Light(p,n)*shade);
            Mesh.Quad(a,b,c,d,n,T(a,pic.U0,pic.V0),T(b,pic.U0,pic.V1),T(c,pic.U1,pic.V1),T(d,pic.U1,pic.V0));
        }
        private void Front(float a0,float a1,float y0,float y1,float w,Pic pic,float shade=1,float glow=-1)=>Face(P(a0,y0,w),P(a0,y1,w),P(a1,y1,w),P(a1,y0,w),out_,pic,shade,glow);
        // Goods on a shelf show no back.
        private bool packed;
        private void Box(float a0,float a1,float y0,float y1,float w0,float w1,Pic front,Pic side,float shade=1,bool under=false)
        {
            Solid(a0,a1,y0,y1,w0,w1);Front(a0,a1,y0,y1,w1,front,shade);Face(P(a0,y0,w0),P(a0,y1,w0),P(a0,y1,w1),P(a0,y0,w1),along*-1,side,shade*.92f);Face(P(a1,y0,w1),P(a1,y1,w1),P(a1,y1,w0),P(a1,y0,w0),along,side,shade*.92f);
            Face(P(a0,y1,w1),P(a0,y1,w0),P(a1,y1,w0),P(a1,y1,w1),Vector3.up,side,shade);
            // One can walk round what does not stand against a wall.
            if(!packed&&(w0>.045f||w0<-.001f))Face(P(a0,y0,w0),P(a0,y1,w0),P(a1,y1,w0),P(a1,y0,w0),out_*-1,side,shade*.92f);if(under)Face(P(a0,y0,w0),P(a0,y0,w1),P(a1,y0,w1),P(a1,y0,w0),Vector3.down,side,shade*.6f);
        }
        private void Box(float a0,float a1,float y0,float y1,float w0,float w1,Pic all,float shade=1,bool under=false)=>Box(a0,a1,y0,y1,w0,w1,all,all,shade,under);
        // Upright and round: a picture around the half that shows, and a lid.
        private void Round(float a,float w,float y0,float y1,float r0,float r1,Pic label,Pic lid,int sides=8,float shade=1,float glow=-1)
        {
            float fat=Math.Max(r0,r1);if(fat>.09f)Solid(a-fat,a+fat,y0,y1,w-fat,w+fat);if(plan)return;
            for(int i=0;i<sides;i++)
            {
                double t0=2*Math.PI*i/sides,t1=2*Math.PI*(i+1)/sides;float c0=(float)Math.Cos(t0),s0=(float)Math.Sin(t0),c1=(float)Math.Cos(t1),s1=(float)Math.Sin(t1);
                var n=(along*(c0+c1)+out_*(s0+s1)).normalized;float F(float c,float s)=>s>=-.01f?.5f+.5f*c:.5f+.5f*c;var part=label.Cut(Math.Min(F(c0,s0),F(c1,s1)),0,Math.Max(F(c0,s0),F(c1,s1)),1);bool turn=F(c0,s0)>F(c1,s1);
                var a0=P(a+c0*r0,y0,w+s0*r0);var b0=P(a+c0*r1,y1,w+s0*r1);var a1=P(a+c1*r0,y0,w+s1*r0);var b1=P(a+c1*r1,y1,w+s1*r1);
                if(turn)Face(a1,b1,b0,a0,n,part,shade,glow);else Face(a0,b0,b1,a1,n,part,shade,glow);
                var m=P(a,y1,w);Face(m,b0,(b0+b1)*.5f,b1,Vector3.up,lid,shade,glow);
            }
        }
        private void Card(float a,float w,float wide,float y0,float y1,double turn,Pic pic,float shade=1)
        {var d=along*((float)Math.Cos(turn)*wide*.5f)+out_*((float)Math.Sin(turn)*wide*.5f);var c=P(a,0,w);var n=(Vector3.up+out_).normalized;Face(c-d+Vector3.up*y0,c-d+Vector3.up*y1,c+d+Vector3.up*y1,c+d+Vector3.up*y0,n,pic,shade);n=(Vector3.up*.3f-Vector3.Cross(d,Vector3.up).normalized*Math.Sign(Vector3.Dot(Vector3.Cross(d,Vector3.up),out_)+1e-6f)).normalized;Face(c-d+Vector3.up*y0,c-d+Vector3.up*y1,c+d+Vector3.up*y1,c+d+Vector3.up*y0,n,pic,shade*.95f);}

        // ---- Frames ----

        // Away from the door side the numbers grow, whichever side that is.
        private float X(float x)=>left?x:W-x;
        private void Against(float x0,float x1,float z){float a=Math.Min(X(x0),X(x1)),b=Math.Max(X(x0),X(x1));o=new Vector3(a,0,z);along=Vector3.right;out_=Vector3.back;length=b-a;}
        private void Back(float x0=0,float x1=-1){Against(x0,x1<0?W:x1,D-.02f);}
        private void SideWall(bool door,float z0,float z1){bool low=door==left;length=z1-z0;if(low){o=new Vector3(.02f,0,z0);along=Vector3.forward;out_=Vector3.right;}else{o=new Vector3(W-.02f,0,z1);along=Vector3.back;out_=Vector3.left;}}
        private float Third=>W/3;
        private void Person(float x,float z,Vector3 way,TownPeople.Kind kind,bool staff=false){if(x<.3f||x>W-.3f||z<.3f||z>D-.2f)return;if(!left)way=new Vector3(-way.x,way.y,way.z);Spots.Add(new Spot(X(x),z,way,kind,staff));if(staff)Points.Add(new Point(Use.Staff,new Vector3(X(x),0,z),way,0));}
        private void Panel(Vector3 a,Vector3 ex,Vector3 ey,float wide,float high,Vector3 n,int cell,float size,float shade=1,float glow=-1)
        {
            // The picture is laid in pieces of one size.
            if(turned){a=V(a);ex=N(ex);ey=N(ey);n=N(n);}
            int nx=Math.Max(1,(int)Math.Ceiling(wide/size-.01f)),ny=Math.Max(1,(int)Math.Ceiling(high/size-.01f));
            for(int i=0;i<nx;i++)for(int k=0;k<ny;k++)
            {float u=Math.Min(1,(wide-i*size)/size),v=Math.Min(1,(high-k*size)/size);var p=a+ex*(i*size)+ey*(k*size);Face(p,p+ey*(v*size),p+ey*(v*size)+ex*(u*size),p+ex*(u*size),n,Cell(cell).Cut(0,0,u,v),shade,glow);}
        }
        private void Shell(int floor,int wall,int back,int ceiling,float size=1.2f,int dado=-1)
        {
            const float g=.03f;Panel(new Vector3(0,.0f,0),Vector3.right,Vector3.forward,W,D,Vector3.up,floor,size);
            Panel(new Vector3(0,Tall,0),Vector3.right,Vector3.forward,W,D,Vector3.down,ceiling,1.2f,1,ceiling==8?1.12f:-1);
            Panel(new Vector3(0,0,D-g*.3f),Vector3.right,Vector3.up,W,Tall,Vector3.back,back,1.2f);
            Panel(new Vector3(.005f,0,0),Vector3.forward,Vector3.up,D,Tall,Vector3.right,wall,1.2f);Panel(new Vector3(W-.005f,0,D),Vector3.back,Vector3.up,D,Tall,Vector3.left,wall,1.2f);
            // Skirting along the walls.
            foreach(int s in new[]{0,1,2}){if(s==0)Back();else SideWall(s==1,0,D-.03f);Box(0,length,0,.09f,0,.018f,Ink(dado>=0?dado:Graphite));}
        }
        private void Tubes(int count,float z0,float z1){o=Vector3.zero;along=Vector3.right;out_=Vector3.back;for(int i=0;i<count;i++){float x=(i+.5f)*W/count;Face(new Vector3(x-.05f,Tall-.03f,z0),new Vector3(x-.05f,Tall-.03f,z1),new Vector3(x+.05f,Tall-.03f,z1),new Vector3(x+.05f,Tall-.03f,z0),Vector3.down,Ink(Cold),1,1.6f);}}

        // Goods in a row on a shelf. Each kind stands there a few times over.
        private void Goods(float a0,float a1,float y,float w0,float w1,int sheet,float wide,float tall)
        {
            packed=true;float a=a0;while(a+wide*.8f<a1)
            {
                int kind=N(16),faces=2+N(3);float k=R(.86f,1.06f),h=tall*k,s=wide*R(.9f,1.05f);var pic=Of(sheet,kind,4);var edge=pic.Cut(.90f,.25f,.97f,.75f);
                for(int i=0;i<faces&&a+s<a1+.01f;i++)
                {
                    if(R()<.06f){a+=s;continue;}float back=R(0,.018f);
                    if(sheet==18||sheet==19)
                    {
                        float r=s*.46f;Round(a+s*.5f,w1-r-.005f,y,y+h*(sheet==19?.66f:.94f),r,r,pic,Ink(Silver),7);
                        if(sheet==19){Round(a+s*.5f,w1-r-.005f,y+h*.66f,y+h*.88f,r,r*.42f,edge,Ink(White),7);Round(a+s*.5f,w1-r-.005f,y+h*.88f,y+h,r*.42f,r*.42f,Ink(kind%2==0?Red:White),Ink(White),6);}
                    }
                    else if(sheet==20)Round(a+s*.5f,w1-s*.48f,y,y+h,s*.38f,s*.48f,pic,Ink(White),8);
                    else Box(a+.003f,a+s-.003f,y,y+h,w0,w1-back,pic,edge);
                    a+=s;
                }
                a+=.006f;
            }
            packed=false;
        }
        private void Prices(float a0,float a1,float y,float w){Front(a0,a1,y-.034f,y,w,Ink(White));for(float a=a0+.05f;a+.06f<a1;a+=R(.12f,.2f))Front(a,a+.055f,y-.030f,y-.006f,w+.002f,Ink(R()<.25f?19:R()<.3f?Red:Cold));}
        private static readonly (int Sheet,float Wide,float Tall)[] Food1={(16,.17f,.25f),(17,.15f,.20f),(20,.13f,.12f),(18,.068f,.125f),(16,.19f,.27f),(19,.08f,.24f)};
        // Shelves with goods from the floor up, open to the front.
        private void Shelves(float a0,float a1,float high,int boards,float deep,(int Sheet,float Wide,float Tall)[] what,int body=10,bool back=true)
        {
            Solid(a0,a1,0,high,0,deep);Racks(a0,a1,deep,what[0].Sheet);var c=Cell(body);if(back)Box(a0,a1,0,high,0,.03f,c,.9f);foreach(float a in new[]{a0,a1-.025f})Box(a,a+.025f,0,high,0,deep,c);Box(a0+.026f,a1-.026f,0,.12f,0,deep-.004f,Ink(Graphite));
            float step=(high-.14f)/boards;for(int i=0;i<boards;i++)
            {
                float y=.14f+i*step;Box(a0,a1,y-.022f,y,.02f,deep,c,1,true);if(boards<9)Prices(a0+.03f,a1-.03f,y,deep+.003f);
                for(float a=a0+.04f;a<a1-.15f;){float b=Math.Min(a1-.03f,a+R(.6f,1.3f));var g=what[N(what.Length)];Goods(a,b,y,.05f,deep-.03f,g.Sheet,g.Wide,Math.Min(g.Tall,step-.05f));a=b+.01f;}
            }
            Box(a0,a1,high,high+.03f,0,deep,c,1);
        }
        // A stand in the room with goods to the street, the back and the ends.
        private void Stand(float x0,float x1,float z,float high,int boards,(int,float,float)[] what,int body=10)
        {
            Against(x0,x1,z);Shelves(0,length,high,boards,.36f,what,body);o=new Vector3(o.x+length,0,z);along=Vector3.left;out_=Vector3.forward;Shelves(0,length,high,boards,.36f,what,body);
        }
        private void Coolers(float a0,float a1,int sheet)
        {
            const float deep=.62f,top=2.12f;Solid(a0,a1,0,top,0,deep);Racks(a0,a1,deep,sheet);Box(a0,a1,0,.24f,0,deep,Ink(Graphite));Box(a0,a1,top,top+.24f,0,deep,Ink(sheet==27?DeepGreen:27),Ink(Graphite));Front(a0+.1f,a1-.1f,top+.06f,top+.17f,deep+.003f,Ink(Cold),1,1.5f);
            foreach(float a in new[]{a0,a1-.03f})Box(a,a+.03f,.24f,top,0,deep,Ink(Graphite));int doors=Math.Max(1,(int)Math.Round((a1-a0)/.74f));float w=(a1-a0)/doors;
            for(int i=0;i<doors;i++)
            {
                float b=a0+i*w;Front(b+.02f,b+w-.02f,.24f,top,deep-.13f,Cell(sheet).Cut(i%2*.5f,0,i%2*.5f+.5f,1),1,1.18f);Box(b,b+.045f,.24f,top,deep-.10f,deep,Ink(Graphite));Box(b+w-.045f,b+w,.24f,top,deep-.10f,deep,Ink(Graphite));Box(b,b+w,.24f,.30f,deep-.1f,deep,Ink(Graphite));Box(b,b+w,top-.06f,top,deep-.1f,deep,Ink(Graphite));
                Box(b+(i%2==0?w-.085f:.06f),b+(i%2==0?w-.06f:.085f),.95f,1.45f,deep,deep+.04f,Ink(Silver));Front(b+.045f,b+.06f,.3f,top-.06f,deep-.11f,Ink(Cold),1,1.7f);
            }
        }
        private void Counter(float a0,float a1,float w0,float w1,int front,int top,float high=.96f,bool till=true)
        {
            Solid(a0,a1,0,high,w0,w1);Panel2(a0,a1,0,high,w1,front);foreach(int e in new[]{0,1}){float a=e==0?a0:a1;Face(P(a,0,w0),P(a,high,w0),P(a,high,w1),P(a,0,w1),along*(e==0?-1:1),Cell(front).Cut(0,0,.5f,.8f),.92f);}if(w0>.045f||w0<-.001f)Face(P(a0,0,w0),P(a0,high,w0),P(a1,high,w0),P(a1,0,w0),out_*-1,Cell(front).Cut(0,0,1,.8f),.85f);
            Box(a0-.03f,a1+.03f,high,high+.04f,w0-.02f,w1+.04f,Cell(top),1,true);Box(a0+.002f,a1-.002f,0,.08f,w1-.02f,w1+.004f,Ink(Graphite));
            if(till)Till(a0+(a1-a0)*.32f,w0+(w1-w0)*.5f,high+.04f);
        }
        private void Panel2(float a0,float a1,float y0,float y1,float w,int cell,float size=1.1f){for(float a=a0;a<a1-.01f;a+=size){float b=Math.Min(a1,a+size),v=Math.Min(1,(y1-y0)/size);Front(a,b,y0,y1,w,Cell(cell).Cut(0,0,(b-a)/size,v));}}
        // The screen looks to the one behind the counter; from here one sees its back, card terminal, QR stand, and pen cup.
        private void Till(float a,float w,float y)
        {
            Box(a-.13f,a+.13f,y,y+.05f,w-.12f,w+.1f,Ink(46));Box(a-.02f,a+.02f,y+.05f,y+.16f,w-.02f,w+.02f,Ink(Graphite));Box(a-.18f,a+.18f,y+.14f,y+.40f,w-.02f,w+.015f,Ink(Graphite));
            // Card terminal with keypad & receipt slot + customer display.
            Box(a+.22f,a+.34f,y,y+.13f,w-.03f,w+.06f,Ink(Graphite));Front(a+.23f,a+.33f,y+.07f,y+.12f,w+.063f,Ink(54),1,1.15f);
            // Acrylic QR payment stand & small business-card/pen holder on the customer side.
            Box(a-.28f,a-.18f,y,y+.14f,w+.06f,w+.09f,Ink(White),Ink(Silver));Front(a-.27f,a-.19f,y+.09f,y+.13f,w+.093f,Ink(Gold));Front(a-.27f,a-.19f,y+.02f,y+.08f,w+.093f,Ink(26));
            Round(a+.40f,w+.02f,y,y+.09f,.028f,.032f,Ink(DarkWood),Ink(Black),7);for(int p=0;p<2;p++)Round(a+.39f+p*.02f,w+.02f,y+.08f,y+.15f,.006f,.006f,Ink(p==0?Red:Navy),Ink(Black),5);
        }
        private void Table(float x,float z,float wide,float deep,int top,bool food,int chairs=2,int seat=LightWood,int legs=Graphite,int style=-1)
        {
            o=new Vector3(X(x),0,z);along=Vector3.right;out_=Vector3.back;const float h=.73f;
            if(style<0)style=(sign+(food?1:0))%4;
            Points.Add(new Point(Use.Table,new Vector3(X(x),h,z),Vector3.up,0));
            if(style==0&&chairs<=2)
            {
                // Style 0: Round bistro pedestal table.
                float rad=Math.Min(wide,deep)*.54f;unseen=(top==0||top==6||top==11)&&Model("Table",0,0,0,null,rad/.7f,h/1.01f);
                Round(0,0,h-.032f,h,rad,rad,Cell(top),Cell(top),14);
                Round(0,0,.02f,h-.032f,.028f,.028f,Ink(legs),Ink(legs),6);Round(0,0,0,.02f,.22f,.21f,Ink(legs),Ink(legs),10);unseen=false;
            }
            else if(style==1)
            {
                // Style 1: 4-leg solid wood dining table with apron rails.
                Box(-wide*.5f,wide*.5f,h-.035f,h,-deep*.5f,deep*.5f,Cell(top),1,true);
                Box(-wide*.44f,wide*.44f,h-.10f,h-.035f,-deep*.42f,deep*.42f,Ink(seat));
                foreach(float sx in new[]{-wide*.44f,wide*.44f-.045f})foreach(float sz in new[]{-deep*.42f,deep*.42f-.045f})Box(sx,sx+.045f,0,h-.035f,sz,sz+.045f,Ink(seat));
            }
            else if(style==2)
            {
                // Style 2: Thick rustic industrial table with black steel end frames.
                Box(-wide*.5f,wide*.5f,h-.045f,h,-deep*.5f,deep*.5f,Cell(top),1,true);
                foreach(float sx in new[]{-wide*.42f,wide*.42f-.04f})
                {
                    Box(sx,sx+.04f,0,h-.045f,-deep*.40f,-deep*.35f,Ink(Black));Box(sx,sx+.04f,0,h-.045f,deep*.35f,deep*.40f,Ink(Black));
                    Box(sx,sx+.04f,.06f,.10f,-deep*.40f,deep*.40f,Ink(Black));
                }
                Box(-wide*.40f,wide*.40f,.07f,.10f,-.02f,.02f,Ink(Black));
            }
            else
            {
                // Style 3: Modern light marble/white top with slim metallic legs.
                Box(-wide*.5f,wide*.5f,h-.026f,h,-deep*.5f,deep*.5f,Ink(Cream),Ink(White),1,true);
                foreach(float sx in new[]{-wide*.45f,wide*.45f-.026f})foreach(float sz in new[]{-deep*.44f,deep*.44f-.026f})Box(sx,sx+.026f,0,h-.026f,sz,sz+.026f,Ink(Gold));
            }
            if(chairs>=4)
            {
                for(int e=-1;e<=1;e+=2)for(int s=-1;s<=1;s+=2)Chair(e*(wide*.5f+.21f),s*Math.Min(.24f,deep*.30f),e,seat,legs);
            }
            else
            {
                for(int e=-1;e<=1;e+=2){if(chairs<2&&e>0)break;Chair(e*(wide*.5f+.21f),0,e,seat,legs);}
            }
            // Only static table settings (no ghost food/drinks on empty tables; active diners carry/eat dynamically).
            if(food)
            {
                Box(-wide*.34f,-wide*.16f,h,h+.055f,-deep*.34f,-deep*.20f,Ink(DarkWood));
                Round(0,-deep*.34f,h,h+.028f,.030f,.026f,Ink(Graphite),Ink(Red),8);
            }
            else
            {
                // Small bud vase with green stem on cafe tables.
                Round(wide*.18f,-deep*.20f,h,h+.11f,.022f,.018f,Ink(White),Ink(Green),7);
            }
            // Napkin dispenser box.
            Box(-.06f,.06f,h,h+.085f,-deep*.44f+.03f,-deep*.44f+.11f,Ink(Graphite),Ink(Silver));
            Front(-.04f,.04f,h+.045f,h+.075f,-deep*.44f+.113f,Ink(White));
        }
        private void Dish(float a,float w,float y,int kind,float r){var c=Of(54,kind,2);Round(a,w,y,y+.035f,r*.7f,r,Ink(kind%2==0?Cream:45),Ink(White),10);Face(P(a-r,y+.037f,w+r),P(a-r,y+.037f,w-r),P(a+r,y+.037f,w-r),P(a+r,y+.037f,w+r),Vector3.up,c,1.05f);}
        private void Chair(float a,float w,int back,int seat,int legs)
        {
            Points.Add(new Point(Use.Seat,P(a,0,w),along*-back,0));const float s=.2f;unseen=Model((sign&1)==0?"Chair":"School",a+back*.02f,w,0,along*-back,(sign&1)==0?.94f:1);Box(a-s,a+s,.43f,.46f,w-s,w+s,Ink(seat),1,true);foreach(int i in new[]{-1,1})foreach(int k in new[]{-1,1})Box(a+i*(s-.02f)-.013f,a+i*(s-.02f)+.013f,0,i==back?.86f:.43f,w+k*(s-.02f)-.013f,w+k*(s-.02f)+.013f,Ink(legs));
            float b=a+back*(s-.02f);Box(b-.016f,b+.016f,.62f,.88f,w-s,w+s,Ink(seat));unseen=false;
        }
        private void Stool(float a,float w,float h,int seat){if(h<.8f)Points.Add(new Point(Use.Seat,P(a,h>.5f?h-.46f:0,w),out_*-1,0));unseen=h>.55f&&Model("Stool",a,w,0,null,.98f,h/.88f);Round(a,w,h-.05f,h,.17f,.17f,Ink(seat),Ink(seat),10);Round(a,w,.02f,h-.05f,.02f,.02f,Ink(Steel),Ink(Steel),6);Round(a,w,0,.02f,.19f,.18f,Ink(Steel),Ink(Steel),10);unseen=false;}
        private void Pendant(float x,float z,float y,int shade)
        {o=new Vector3(X(x),0,z);along=Vector3.right;out_=Vector3.back;if(y+.62f<Tall&&Model("Lamp",0,0,y+.66f,null,.75f)){if(y+.66f<Tall)Round(0,0,y+.64f,Tall,.004f,.004f,Ink(Black),Ink(Black),4);return;}Round(0,0,y+.2f,Tall,.006f,.006f,Ink(Black),Ink(Black),4);Round(0,0,y,y+.2f,.17f,.05f,Ink(shade),Ink(shade),12,1.1f);Round(0,0,y-.05f,y+.02f,.03f,.07f,Ink(Warm),Ink(Warm),10,1,1.9f);}
        private void Frame(float a0,float a1,float y0,float y1,Pic pic,int rim=Graphite,float glow=-1){Box(a0,a1,y0,y1,.0f,.03f,Ink(rim));Front(a0+.02f,a1-.02f,y0+.02f,y1-.02f,.033f,pic,1,glow);}
        private void Plant(float x,float z,float high,int kind,int pot=White)
        {o=new Vector3(X(x),0,z);along=Vector3.right;out_=Vector3.back;float r=high*.14f,s0=Math.Min(.85f,high/.84f),lift=high-.84f*s0;if(Model("Plant",0,0,lift,null,s0)){if(lift>.03f)Box(-.17f,.17f,0,lift,-.17f,.17f,Ink(pot),Ink(pot));for(int i=0;i<3;i++)R();return;}Round(0,0,0,high*.3f,r*.75f,r,Ink(pot),Ink(37),12);float s=high*.85f;for(int i=0;i<3;i++)Card(0,0,s,high*.26f,high*1.05f,i*Math.PI/3+R(0,.5f),Of(37,kind,2),i==0?1:.9f);}
        private void Bucket(float a,float w,float y,float h,int kind,int pot){float r=h*.2f;Round(a,w,y,y+h*.45f,r*.8f,r,Ink(pot),Ink(Black),9);for(int i=0;i<2;i++)Card(a,w,h*.62f,y+h*.32f,y+h*1.04f,.3+i*1.5+R(0,.4f),Of(36,kind,4),1.05f);}
        // Clothes on a rail: several layers, so that they have some depth.
        private void Rail(float a0,float a1,float y,float w,int cell,float tall)
        {
            Solid(a0,a1,.3f,y,w-.16f,w+.16f);Racks(a0,a1,w+.2f,cell);Box(a0,a1,y,y+.025f,w-.012f,w+.012f,Ink(Silver));for(float a=a0+.02f;a<a1-.3f;a+=.98f)for(int i=0;i<3;i++){float b=Math.Min(a1,a+1),u=(b-a);Front(a+i*.03f,b+i*.03f-.05f,y-tall,y+.01f,w-.14f+i*.12f,Cell(cell).Cut(0,0,u,1),.82f+.12f*i);}
            foreach(float a in new[]{a0,a1-.025f})Box(a,a+.025f,0,y,w-.012f,w+.012f,Ink(Silver));
        }

        // ---- Architectural & prop details shared across shops ----

        // 4-way ceiling cassette air conditioner.
        private void AcUnit(float x,float z)
        {
            o=new Vector3(X(x),0,z);along=Vector3.right;out_=Vector3.back;ghost=true;
            Box(-.42f,.42f,Tall-.05f,Tall,-.42f,.42f,Ink(White),Ink(Silver),1,true);
            // Dark intake grille and 4 louver vents on the underside.
            Face(P(-.22f,Tall-.053f,.22f),P(-.22f,Tall-.053f,-.22f),P(.22f,Tall-.053f,-.22f),P(.22f,Tall-.053f,.22f),Vector3.down,Ink(Silver),.95f);
            foreach(float s in new[]{-.33f,.27f}){Face(P(-.28f,Tall-.053f,s+.05f),P(-.28f,Tall-.053f,s),P(.28f,Tall-.053f,s),P(.28f,Tall-.053f,s+.05f),Vector3.down,Ink(Graphite),.9f);Face(P(s,Tall-.053f,.28f),P(s,Tall-.053f,-.28f),P(s+.05f,Tall-.053f,-.28f),P(s+.05f,Tall-.053f,.28f),Vector3.down,Ink(Graphite),.9f);}
            Face(P(.30f,Tall-.054f,.34f),P(.30f,Tall-.054f,.31f),P(.34f,Tall-.054f,.31f),P(.34f,Tall-.054f,.34f),Vector3.down,Ink(Green),1,1.6f);
            ghost=false;
        }
        // Track lighting bar with cylindrical spotlights.
        private void TrackLight(float x0,float x1,float z,int spots,int body=Black)
        {
            Against(x0,x1,z);if(length<.4f)return;ghost=true;
            Box(0,length,Tall-.05f,Tall-.01f,-.02f,.02f,Ink(body),1,true);
            for(int i=0;i<spots;i++){float a=(i+.5f)*length/spots;Round(a,0,Tall-.16f,Tall-.05f,.032f,.032f,Ink(body),Ink(body),8);Round(a,0,Tall-.17f,Tall-.155f,.026f,.026f,Ink(Warm),Ink(Warm),8,1,1.85f);}
            ghost=false;
        }
        // Red fire extinguisher standing on the floor.
        private void Extinguisher(float a,float w)
        {
            unseen=Model("Extinguisher",a,w+.06f);Round(a,w,0,.44f,.072f,.072f,Ink(Red),Ink(Red),10);Round(a,w,.22f,.31f,.074f,.074f,Ink(White),Ink(Red),10);
            Round(a,w,.44f,.50f,.072f,.024f,Ink(Red),Ink(Black),8);Box(a-.02f,a+.06f,.49f,.53f,w-.015f,w+.015f,Ink(Black));unseen=false;
        }
        // Korean shop staple: standing hot/cold water dispenser with cup holder.
        private void WaterDispenser(float a,float w)
        {
            Solid(a-.18f,a+.18f,0,1.08f,w-.18f,w+.18f);
            Box(a-.17f,a+.17f,0,1.06f,w-.17f,w+.17f,Ink(White),Ink(Silver));
            Box(a-.14f,a+.14f,.58f,.88f,w+.11f,w+.175f,Ink(Graphite));
            Box(a-.13f,a+.13f,.58f,.62f,w+.11f,w+.19f,Ink(Silver));
            Round(a-.05f,w+.15f,.80f,.86f,.014f,.014f,Ink(26),Ink(26),6);Round(a+.05f,w+.15f,.80f,.86f,.014f,.014f,Ink(Red),Ink(Red),6);
            // Cup dispenser tube on the side.
            Round(a+.20f,w,.76f,1.08f,.04f,.04f,Ink(Silver),Ink(White),8);
        }
        // Small ceiling dome CCTV camera.
        private void Cctv(float x,float z)
        {
            o=new Vector3(x,0,z);along=Vector3.right;out_=Vector3.back;ghost=true;
            Round(0,0,Tall-.04f,Tall,.065f,.07f,Ink(White),Ink(White),10);Round(0,0,Tall-.09f,Tall-.04f,.045f,.06f,Ink(Black),Ink(Black),10);
            ghost=false;
        }
        // Vertical wood slat accent wall (temba-board).
        private void WallLouver(float a0,float a1,float y0,float y1,int wood=MidWood)
        {
            ghost=true;for(float a=a0;a+.04f<a1;a+=.075f)Box(a,a+.042f,y0,y1,.005f,.032f,Ink(wood));ghost=false;
        }
        // Wall-mounted flat TV screen.
        private void TvScreen(float a0,float a1,float y0,float y1,Pic pic)
        {
            ghost=true;Box(a0,a1,y0,y1,.01f,.05f,Ink(Black));Front(a0+.03f,a1-.03f,y0+.03f,y1-.03f,.053f,pic,1,1.35f);ghost=false;
        }
        // Stainless / dark shop recycling bin.
        private void TrashBin(float a,float w)
        {
            Box(a-.13f,a+.13f,0,.52f,w-.11f,w+.11f,Ink(Silver),Ink(Graphite));
            Box(a-.14f,a+.14f,.52f,.57f,w-.12f,w+.12f,Ink(Graphite));
            Box(a-.08f,a+.08f,.57f,.585f,w-.05f,w+.05f,Ink(Black));
            Front(a-.08f,a+.08f,.32f,.42f,w+.114f,Ink(Green));
        }
        // Decorative Edison string lights hanging across the ceiling.
        private void StringLights(float x0,float x1,float z,int bulbs)
        {
            Against(x0,x1,z);if(length<.6f)return;ghost=true;
            Box(0,length,Tall-.28f,Tall-.265f,-.008f,.008f,Ink(Black));
            for(int i=0;i<bulbs;i++){float a=(i+.5f)*length/bulbs;Round(a,0,Tall-.36f,Tall-.28f,.022f,.015f,Ink(Warm),Ink(Warm),7,1,1.9f);}
            ghost=false;
        }

        // ---- What is where in each kind of shop ----

        private static readonly Vector3 ToStreet=Vector3.back,ToBack=Vector3.forward,FromDoor=Vector3.right,ToDoor=Vector3.left;
        private bool Deep=>D>3.4f;
        private void Convenience()
        {
            Shell(1,4,4,8);Tubes(2,.35f,D-.5f);Back(.1f,W-.1f);Coolers(0,length,26);
            SideWall(false,.35f,D-.75f);Shelves(0,length,1.75f,5,.38f,Food1);
            // Window eating bar with stools, microwave and hot water corner (classic Korean convenience store).
            float bx0=Third+.2f,bx1=Math.Min(W-.85f,Third+1.95f);
            if(bx1-bx0>.8f)
            {
                // Place the bar slightly inside the window with stools behind it (inside the room, never clipping the glass).
                o=new Vector3(X(bx0),0,.16f);along=Vector3.right;out_=Vector3.forward;length=bx1-bx0;
                Box(0,length,.76f,.80f,0,.38f,Cell(11),1,true);foreach(float e in new[]{.06f,length-.1f})Box(e,e+.04f,0,.76f,.04f,.34f,Ink(Graphite));
                for(float a=.28f;a+.2f<length;a+=.62f)Stool(a,.56f,.52f,Orange);
                // Microwave + hot-water kettle facing inward at one end of the bar.
                Box(.04f,.48f,.80f,1.08f,.03f,.34f,Ink(Silver),Ink(Graphite));Front(.07f,.34f,.84f,1.04f,.344f,Ink(Black),1,.9f);Front(.36f,.45f,.84f,1.04f,.344f,Ink(White));
                Round(.58f,.18f,.80f,1.06f,.08f,.08f,Ink(Silver),Ink(Graphite),8);
            }
            // Ways between the stands that somebody can walk, also past the counter and along the wall.
            float x0=Past(.25f),x1=W-.98f,free=D-.62f-1.15f;bool two=free>2.6f;float lane=two?(free-1.44f)*.5f:0;
            if(x1-x0>.6f){Stand(x0,x1,Deep?two?1.51f:1.15f+free*.42f:1.25f,1.32f,4,Food1);if(two)Stand(x0,x1,2.23f+lane,1.32f,4,Food1);}
            if(Deep)
            {
                SideWall(true,1.75f,3.6f);Counter(0,length,.75f,1.2f,10,11);
                // Warm steamer box and self-serve brewed coffee machine on the counter.
                Box(length-.42f,length-.06f,1.0f,1.34f,.80f,1.14f,Ink(Silver),Ink(Graphite));Front(length-.39f,length-.09f,1.04f,1.30f,1.144f,Cell(38).Cut(0,0,.5f,.5f),1,1.2f);
                Box(.06f,.36f,1.0f,1.42f,.82f,1.12f,Ink(Black),Ink(Silver));Front(.10f,.32f,1.24f,1.38f,1.124f,Ink(Orange),1,1.3f);
                Shelves(.1f,length-.1f,2.0f,6,.22f,new[]{(18,.05f,.09f),(21,.09f,.09f),(22,.09f,.18f)});Person(.52f,2.5f,FromDoor,TownPeople.Kind.Waiting,true);
            }
            // Chest ice-cream freezer by the far corner near the window.
            if(W>4.2f&&D>3.2f){Against(W-1.15f,W-.22f,.85f);Box(0,length,0,.78f,0,.56f,Ink(White),Ink(26));Box(.04f,length-.04f,.78f,.82f,.04f,.52f,Ink(Cold));Front(.06f,length-.06f,.42f,.68f,.564f,Of(42,0,2),1,1.1f);}
            if(x1-x0>.6f)Person((x0+x1)*.5f,two?1.87f+lane*.5f:Deep?1.15f+free*.42f+.66f:1.72f,ToBack,TownPeople.Kind.Look);
        }
        // Where things may begin that leave a way beside the counter by the door.
        private float Past(float gap)=>Deep?Math.Max(Third+gap,1.83f):Third+gap;
        private void Mart()
        {
            Shell(3,4,4,8);Tubes(2,.35f,D-.5f);bool fruit=sign%2==0;
            // Crates on steps by the window.
            float x0=Third+.15f,x1=W-.15f;Against(x0,x1,1.15f);for(int k=0;k<3;k++)
            {float y=.35f+k*.2f,w0=.62f-k*.36f;Box(0,length,0,y,w0-.02f,w0+.34f,Cell(11));for(float a=.02f;a+.4f<length+.03f;a+=.5f){float b=Math.Min(length-.01f,a+.47f);racked=false;Crate(a,b,y,w0,w0+.33f,N(7));racked=true;}}
            Behind(0,length,.12f,32);
            // Hanging promo sign above the produce display.
            if(length>1.2f){ghost=true;float mid=length*.5f;foreach(float s in new[]{-.42f,.42f})Box(mid+s-.008f,mid+s+.008f,2.35f,Tall,.18f,.20f,Ink(Steel));Box(mid-.55f,mid+.55f,2.15f,2.45f,.17f,.21f,Ink(Red));Front(mid-.52f,mid+.52f,2.18f,2.42f,.214f,Of(42,0,2),1,1.1f);ghost=false;}
            Back(.1f,W-.1f);if(Deep)Coolers(0,length,26);else Shelves(0,length,1.9f,5,.4f,Food1);
            SideWall(false,1.3f,D-.75f);if(length>.6f)Shelves(0,length,1.8f,5,.38f,Food1);
            if(Deep)
            {
                if(W-1-Past(.3f)>.6f)Stand(Past(.3f),W-1,D-.62f-1.13f,1.35f,4,fruit?new[]{(19,.09f,.25f),(18,.07f,.12f),(17,.16f,.2f)}:Food1);
                SideWall(true,1.75f,3.5f);Counter(0,length,.75f,1.2f,10,10);
                // Digital scale on the counter and stacked shopping baskets beside the entrance.
                Box(length-.42f,length-.12f,1.0f,1.08f,.84f,1.12f,Ink(Silver));Box(length-.36f,length-.18f,1.08f,1.36f,.86f,.90f,Ink(Graphite));Front(length-.35f,length-.19f,1.24f,1.35f,.904f,Ink(Green),1,1.2f);
                Person(.5f,2.4f,FromDoor,TownPeople.Kind.Idle,true);
            }
            // Stacked green/red baskets & plastic produce-bag roll stand near the door.
            SideWall(true,1.0f,1.6f);for(int i=0;i<5;i++)Box(.06f,.42f,i*.09f,i*.09f+.085f,.05f,.34f,Ink(i%2==0?Green:Red));
            Round(.52f,.18f,0,1.28f,.015f,.015f,Ink(Silver),Ink(Silver),6);Round(.52f,.18f,1.10f,1.26f,.06f,.06f,Ink(White),Ink(25),8);
            Person(Third+.9f,1.75f,ToStreet,TownPeople.Kind.Look);
        }
        private void Crate(float a0,float a1,float y,float w0,float w1,int kind)
        {
            if(racked)Racks(a0,a1,w1+.3f,32+kind%4);Box(a0,a1,y,y+.13f,w0,w1,Ink(kind%3==0?Green:kind%3==1?LightWood:White));var pic=kind<2?Cell(32):kind<4?Cell(33):kind==4?Cell(34):Of(35,N(4),2);
            // Heaped up in the middle.
            var m=P((a0+a1)*.5f,y+.24f,(w0+w1)*.5f);Vector3 A=P(a0+.02f,y+.12f,w1-.02f),B=P(a0+.02f,y+.15f,w0+.02f),C=P(a1-.02f,y+.15f,w0+.02f),E=P(a1-.02f,y+.12f,w1-.02f);if(plan)return;
            Vector3 T(float u,float v,float s)=>new Vector3(pic.U0+(pic.U1-pic.U0)*u*.62f,pic.V0+(pic.V1-pic.V0)*v*.5f,s*Light(m,Vector3.up)*1.08f);
            void Tri(Vector3 p,Vector3 q,Vector3 up,Vector3 vp,Vector3 vq){Mesh.Quad(p,m,(m+q)*.5f,q,up,vp,T(.5f,.5f,1.05f),(T(.5f,.5f,1.05f)+vq)*.5f,vq);}
            Tri(A,B,Vector3.up,T(0,0,.85f),T(0,1,.9f));Tri(B,C,Vector3.up,T(0,1,.9f),T(1,1,.9f));Tri(C,E,Vector3.up,T(1,1,.9f),T(1,0,.85f));Tri(E,A,Vector3.up,T(1,0,.85f),T(0,0,.85f));
            Box(a0+.13f,a0+.27f,y+.17f,y+.30f,w1-.01f,w1,Ink(19));Front(a0+.145f,a0+.255f,y+.20f,y+.23f,w1+.002f,Ink(Red));
        }
        private void Cafe()
        {
            bool dark=sign%3!=0;ambient=.32f;Shell(dark?0:3,dark?5:4,dark?14:6,9);
            TrackLight(Third*.6f,W-.3f,Deep?1.9f:1.1f,4,dark?Black:White);
            Back(Third*.6f,W-.12f);WallLouver(0,length,1.0f,1.82f,dark?DarkWood:MidWood);
            Counter(0,length,Deep?1.35f:.62f,Deep?1.95f:1.05f,dark?6:11,11,1.02f);float cw=Deep?1.35f:.62f;
            // Cakes behind glass beside the till, the espresso machine, grinder, syrup bottles and cups.
            Box(length*.55f,length*.55f+.95f,1.06f,1.42f,cw+.05f,cw+.5f,Ink(Graphite));Front(length*.55f+.03f,length*.55f+.92f,1.09f,1.39f,cw+.503f,Cell(39).Cut(0,.25f,1,.75f),1,1.15f);Model("Carrot",length*.55f+.22f,cw+.27f,1.42f);Model("Strawberry",length*.55f+.62f,cw+.27f,1.42f);
            // Pickup condiment bar (napkins, straws, cup lids) at left end of counter.
            Box(.06f,.42f,1.06f,1.18f,cw+.14f,cw+.44f,Ink(DarkWood));for(int i=0;i<3;i++)Round(.12f+i*.10f,cw+.28f,1.18f,1.34f,.032f,.035f,Ink(i==0?White:i==1?Black:MidWood),Ink(Cream),7);
            Counter(0,length,.02f,.5f,12,11,.92f,false);float m=length*.18f;Box(m,m+.72f,.96f,1.40f,.05f,.46f,Cell(46).Cut(.03f,.24f,.97f,.97f),Ink(Silver));
            // Coffee grinder beside the espresso machine + row of syrup bottles.
            Box(m-.24f,m-.04f,.96f,1.22f,.14f,.36f,Ink(Black));Round(m-.14f,.25f,1.22f,1.42f,.075f,.055f,Ink(DarkWood),Ink(Black),8);
            for(int i=0;i<5;i++)Round(m+.80f+i*.085f,.10f,.96f,1.24f,.028f,.016f,Ink(new[]{Orange,MidWood,Green,Red,Gold}[i]),Ink(White),7);
            for(int i=0;i<9;i++)Round(m+.95f+i%5*.09f,.25f+i/5*.1f,.96f,1.06f+(i%3)*.05f,.032f,.038f,Ink(White),Ink(Cream),7);
            // Floating wall shelf with bean bags, tumblers & hanging overhead wooden bar rack.
            if(length>1.8f)
            {
                Box(.05f,length*.38f,1.48f,1.51f,.02f,.24f,Cell(11),1,true);for(float a=.12f;a+.12f<length*.36f;a+=.14f)Box(a,a+.09f,1.51f,1.72f,.06f,.18f,Ink(N(2)==0?DarkWood:Cream),Ink(MidWood));
                ghost=true;foreach(float e in new[]{.18f,length-.18f})Box(e-.015f,e+.015f,2.32f,Tall,cw+.15f,cw+.18f,Ink(Black));
                Box(.12f,length-.12f,2.28f,2.32f,cw+.05f,cw+.34f,Ink(DarkWood),1,true);
                for(float a=.24f;a+.14f<length-.2f;a+=.22f)Round(a,cw+.19f,2.32f,2.48f,.04f,.04f,Ink(N(2)==0?Cream:DeepGreen),Ink(Gold),7);
                ghost=false;
            }
            float board=Math.Min(1.5f,length*.42f);Frame(length*.5f-board,length*.5f-.02f,1.85f,2.75f,Cell(40),DarkWood,1.05f);Frame(length*.5f+.02f,length*.5f+board,1.85f,2.75f,Cell(40).Cut(0,0,1,.8f),DarkWood,1.05f);
            Person(Third*.6f+length*.4f,D-(Deep?.95f:.3f),ToStreet,TownPeople.Kind.Waiting,true);
            float t0=Third+.5f,t1=W-.65f;int n=t1-t0>1.7f?2:1,rows=D>6.2f?3:Deep?2:1;int style=dark?sign%2==0?0:2:sign%2==0?3:0;
            for(int r=0;r<rows;r++)for(int i=0;i<n;i++)
            {
                float x=n==1?(t0+t1)*.5f:t0+(t1-t0)*i+(i==0?.1f:-.1f),z=.66f+r*1.32f;if(z>D-(Deep?2.1f:1.15f))continue;
                bool big=n==1&&t1-t0>1.25f&&r==1;float tw=big?.92f:(i+r)%2==0?.62f:.72f,td=big?.72f:(i+r)%2==0?.62f:.58f;
                Table(x,z,tw,td,11,false,big?4:2,dark?DarkWood:LightWood,Graphite,(style+i)%4==1?3:(style+i)%4);if(R()<.55f)Pair(x,z,tw*.5f+.21f);
            }
            for(int i=0;i<3;i++)Pendant(Third*.8f+i*(W-Third*1.2f)/2.2f,Deep?2.5f:1.3f,1.95f,dark?Black:Gold);
            StringLights(Third*.5f,W-.3f,.85f,7);
            Plant(W-.28f,D-(Deep?2.4f:1.25f),1.15f,N(4),dark?Graphite:White);
            SideWall(false,.3f,D);Frame(.2f,.85f,1.35f,2.0f,Of(62,1+N(3),2),DarkWood);if(length>1.6f){Frame(1.05f,1.55f,1.45f,1.95f,Of(62,0,2),DarkWood);Box(.2f,1.55f,1.08f,1.11f,0,.18f,Cell(11),1,true);for(int k=0;k<4;k++)Round(.35f+k*.32f,.09f,1.11f,1.25f,.045f,.055f,Ink(k%2==0?White:MidWood),Ink(Green),8);}
        }
        private void Pair(float x,float z,float a){Person(x-a,z,FromDoor,TownPeople.Kind.Sit);if(R()<.7f)Person(x+a,z,ToDoor,TownPeople.Kind.Sit);}
        private void Spines(float a0,float a1,float high,int boards,float deep)
        {
            Solid(a0,a1,0,high,0,deep);Racks(a0,a1,deep,24);var c=Cell(6);Box(a0,a1,0,high,0,.02f,c,.7f);for(float a=a0;a<a1+.01f;a+=(a1-a0)/Math.Max(1,(int)Math.Round((a1-a0)/.95f)))Box(Math.Min(a,a1-.03f),Math.Min(a,a1-.03f)+.03f,0,high,0,deep,c);
            float step=(high-.1f)/boards;for(int i=0;i<boards;i++)
            {
                float y=.1f+i*step;Box(a0,a1,y-.03f,y,0,deep,c,1,true);int cells=Math.Max(1,(int)Math.Ceiling((a1-a0)/1.0f));float w=(a1-a0)/cells;
                for(int k=0;k<cells;k++){var pic=Cell(24+(i+k)%2);float v=(3-(i+k*3)%4)/4f;Front(a0+k*w+.03f,a0+k*w+w-.02f,y,y+step-.05f,deep-.05f,pic.Cut(0,v+.004f,1,v+.246f));}
            }
            Box(a0,a1,high,high+.05f,0,deep+.02f,c);
        }
        private void Books()
        {
            Shell(0,5,5,9);TrackLight(Third*.5f,W-.3f,D*.55f,4,DarkWood);
            Back(.05f,W-.05f);Spines(0,length,2.45f,7,.32f);
            // Rolling wooden library ladder leaning against the back bookcase.
            if(length>1.8f){float lx=length*.74f;Box(lx,lx+.035f,0,2.35f,.34f,.38f,Ink(MidWood));Box(lx+.38f,lx+.415f,0,2.35f,.34f,.38f,Ink(MidWood));for(int k=0;k<7;k++)Box(lx+.035f,lx+.38f,.28f+k*.29f,.31f+k*.29f,.34f,.38f,Ink(LightWood));}
            // Category header strips along top of shelves.
            for(float a=.2f;a+.6f<length;a+=1.1f)Front(a,a+.55f,2.52f,2.72f,.06f,Ink(DeepGreen),1,1.05f);
            SideWall(false,.4f,D-.35f);Spines(0,length,2.45f,7,.3f);
            float x0=Past(.25f),x1=W-.92f;racked=false;Pile(x0,x1,.85f);racked=true;if(x1-x0>=.5f)Behind(0,length,0,23);
            if(Deep)
            {
                if(D>4.2f)Pile(x0,x1,2.45f);
                SideWall(true,2.0f,3.7f);Counter(0,length,.75f,1.2f,6,11);
                // Gift-wrap paper rolls and bookstand on counter.
                Box(length-.36f,length-.08f,1.0f,1.18f,.84f,1.04f,Ink(LightWood));Round(length-.22f,.94f,1.02f,1.42f,.032f,.032f,Ink(Cream),Ink(MidWood),7);
                Person(.5f,2.7f,FromDoor,TownPeople.Kind.Text,true);SideWall(true,2.05f,3.7f);Frame(.3f,1.3f,1.4f,2.3f,Cell(42));
            }
            // Small reading bench & green banker's lamp on the display table.
            if(W>4.2f){Against(Third+.2f,Third+.95f,D-.65f);Box(0,length,.40f,.45f,0,.36f,Cell(11),1,true);foreach(float e in new[]{.06f,length-.10f})Box(e,e+.04f,0,.40f,.04f,.32f,Ink(DarkWood));Points.Add(new Point(Use.Seat,P(length*.5f,0,.18f),ToStreet,0));}
            if(x1-x0>.8f){o=new Vector3(X((x0+x1)*.5f),0,.92f);along=Vector3.right;out_=Vector3.back;Round(0,0,.76f,.80f,.06f,.055f,Ink(Gold),Ink(Gold),8);Round(0,0,.80f,1.02f,.012f,.012f,Ink(Gold),Ink(Gold),6);Box(-.11f,.11f,1.00f,1.09f,-.06f,.06f,Ink(DeepGreen),Ink(Green));Front(-.09f,.09f,.98f,1.01f,.062f,Ink(Warm),1,1.8f);}
            Person((x0+x1)*.5f,Deep?1.75f:1.5f,R()<.5f?ToBack:ToStreet,TownPeople.Kind.Look);
            for(int i=0;i<2;i++)Pendant(Third+.6f+i*(W-Third-1.2f),D*.5f,2.2f,DeepGreen);
        }
        // New books lying on a table and standing on top of it.
        private void Pile(float x0,float x1,float z)
        {
            Against(x0,x1,z+.4f);if(length<.5f)return;if(racked)Racks(0,length,.8f,23);Box(0,length,0,.72f,.05f,.75f,Cell(6));Box(-.04f,length+.04f,.72f,.76f,0,.8f,Cell(11),1,true);
            for(float a=.03f;a+.17f<length;a+=.2f)for(int r=0;r<3;r++)
            {int n=2+N(6);float y=.76f+n*.022f,w=.52f-r*.245f;var pic=Of(23,N(16),4);Box(a,a+.165f,.76f,y,w,w+.235f,Ink(White),Ink(Cream));Face(P(a,y+.002f,w+.235f),P(a,y+.002f,w),P(a+.165f,y+.002f,w),P(a+.165f,y+.002f,w+.235f),Vector3.up,pic,1);
                if(r==2&&R()<.6f)Box(a+.01f,a+.16f,y,y+.22f,w+.09f,w+.11f,pic,Ink(White));}
        }
        private void Food()
        {
            ambient=.36f;bool wood=sign%2==0;Shell(wood?2:3,wood?6:5,5,9);Tubes(2,.4f,D-.6f);Kitchen(Third*.55f,W-.1f);
            Tables(true);
            // Exhaust hoods over tables in BBQ / wood-toned restaurants.
            if(wood){float t0=Third+.62f,t1=W-.72f;int n=t1-t0>1.8f?2:1;for(int r=0;r<(Deep?2:1);r++)for(int i=0;i<n;i++){float x=n==1?(t0+t1)*.5f:t0+(t1-t0)*i,z=.66f+r*1.22f;o=new Vector3(X(x),0,z);along=Vector3.right;out_=Vector3.back;ghost=true;Round(0,0,1.55f,Tall,.065f,.065f,Ink(Silver),Ink(Silver),8);Round(0,0,1.38f,1.55f,.15f,.065f,Ink(Graphite),Ink(Silver),10);ghost=false;}}
            // Self-serve banchan (side-dish) bar, water dispenser and apron hooks on the wall.
            SideWall(false,.3f,D);WaterDispenser(length-.42f,.22f);
            if(length>1.8f){Box(.85f,1.72f,0,.82f,.04f,.42f,Ink(Silver),Ink(Graphite));for(int k=0;k<4;k++)Box(.90f+k*.20f,1.06f+k*.20f,.82f,.90f,.10f,.36f,Ink(new[]{Red,Green,Orange,Cream}[k]),Ink(Silver));}
            Frame(.15f,.8f,1.5f,2.15f,Of(42,1,2),MidWood);if(D>3)Frame(1.2f,1.8f,1.5f,2.1f,Of(62,2,2),MidWood);
            // Hanging aprons on hooks.
            for(int k=0;k<3;k++)Box(.22f+k*.18f,.35f+k*.18f,.85f,1.32f,.02f,.045f,Ink(k%2==0?Black:Red));
            SideWall(true,D-1.3f,D);Frame(.4f,.95f,1.75f,2.3f,Of(62,0,2),MidWood);
        }
        private void Kitchen(float x0,float x1)
        {
            Back(x0,x1);Front(0,length,.0f,2.3f,.02f,Cell(55).Cut(0,0,Math.Min(1,length/2.4f),1),1,.9f);if(length>2.4f)Front(2.4f,length,0,2.3f,.022f,Cell(55).Cut(0,0,(length-2.4f)/2.4f,1),1,.9f);float w=Deep?1.2f:.5f;
            Counter(0,length,w,w+.4f,7,13,1.02f);
            // Dishes under the lamp and the bill of fare above the opening.
            for(int i=0;i<4;i++)Dish(length*.5f+i*.32f-.2f,w+.2f,1.07f,N(4),.12f);Box(0,length,2.18f,2.92f,w-.02f,w+.10f,Cell(6),1,true);
            for(float a=.08f;a+.9f<length;a+=1.02f)Front(a,a+.98f,2.24f,2.86f,w+.104f,Cell(41).Cut(0,a>1?.0f:.5f,1,a>1?.49f:1),1,1.0f);
            foreach(float a in new[]{0f,length-.12f})Box(a,a+.12f,1.0f,2.2f,w,w+.1f,Cell(6));Person(x0+(x1-x0)*.45f,D-(Deep?.75f:.28f),ToStreet,TownPeople.Kind.Idle,true);
        }
        private void Tables(bool food,int top=11,int seat=MidWood)
        {
            float t0=Third+.62f,t1=W-.72f;int n=t1-t0>1.8f?2:1,rows=D>6.0f?3:Deep?2:1;int baseStyle=top==6?2:sign%2==0?1:2;
            for(int r=0;r<rows;r++)for(int i=0;i<n;i++)
            {
                float x=n==1?(t0+t1)*.5f:t0+(t1-t0)*i,z=.66f+r*1.35f;if(z>D-(Deep?1.95f:1.15f))continue;
                bool big=n==1&&t1-t0>1.3f&&r%2==1;float tw=big?1.04f:i%2==0?.78f:.68f,td=big?.74f:.64f;
                Table(x,z,tw,td,top,food,big?4:2,seat,Graphite,big?1:baseStyle);if(R()<.55f)Pair(x,z,tw*.5f+.21f);
            }
        }
        private void Desk()
        {
            bool homes=sign==9,nails=sign==27;Shell(homes?1:3,4,nails?5:4,8);Tubes(2,.35f,D-.5f);Back(Third*.7f,W-.35f);float w=Deep?1.5f:.55f;Counter(0,length,w,w+.55f,nails?5:11,homes?11:10,1.0f,false);
            foreach(float a in new[]{length*.25f,length*.7f}){Box(a-.26f,a+.26f,1.16f,1.48f,w+.14f,w+.17f,Ink(Graphite));Box(a-.03f,a+.03f,1.04f,1.18f,w+.12f,w+.15f,Ink(Graphite));Box(a-.18f,a+.14f,1.04f,1.06f,w+.28f,w+.42f,Ink(Graphite));Box(a+.22f,a+.32f,1.04f,1.09f,w+.22f,w+.38f,Ink(White));Person(Third*.7f+a,D-w+.35f,ToStreet,a<length*.5f?TownPeople.Kind.Waiting:TownPeople.Kind.Idle,true);if(R()<.35f)break;}
            Back(Third*.7f,W-.35f);
            if(nails){for(int k=0;k<4;k++){float y=1.15f+k*.28f;Box(.08f,length-.08f,y-.02f,y,0,.12f,Ink(White),1,true);for(float a=.14f;a+.05f<length-.1f;a+=.075f)Round(a,.06f,y,y+.085f,.016f,.014f,Ink(new[]{31,32,Red,Orange,Gold,30,25}[N(7)]),Ink(Black),6);}}
            else{Frame(.1f,.75f,1.75f,2.4f,Of(62,0,2),Silver);for(float a=.95f;a+.9f<length;a+=1.05f)Frame(a,a+.95f,1.3f,2.35f,homes?Cell(45):Of(42,N(4),2),Silver);}
            SideWall(false,.25f,D-(Deep?2.4f:1.4f));if(length>.8f)
            {
                Box(0,length,.18f,.42f,0,.72f,Ink(nails?32:Navy));Box(0,length,.42f,.82f,0,.2f,Ink(nails?32:Navy));foreach(float a in new[]{0f,length-.14f})Box(a,a+.14f,.18f,.6f,0,.72f,Ink(nails?32:Navy));
                Points.Add(new Point(Use.Seat,P(length*.5f,0,.44f),out_,0));
                // Low coffee table with magazines in front of the waiting sofa.
                Box(length*.2f,length*.8f,.36f,.40f,.92f,1.32f,Cell(11),1,true);foreach(float e in new[]{length*.24f,length*.74f})Box(e,e+.04f,0,.36f,.96f,1.28f,Ink(Graphite));
                Box(length*.35f,length*.55f,.40f,.43f,1.02f,1.22f,Of(23,N(16),4),Ink(White));
                TvScreen(length*.5f-.52f,length*.5f+.52f,1.35f,2.0f,homes?Cell(45):Of(62,1+N(3),2));
                if(length>1.3f)WaterDispenser(length+.24f,.22f);
            }
            if(homes){Against(Third+.15f,W-.3f,.32f);for(float a=0;a+.55f<length;a+=.62f)Frame(a,a+.58f,.95f,1.75f,Cell(45).Cut(0,.0f,.6f,1),Silver);Behind(0,length,.06f,45);}
            Plant(W-.3f,D-.35f,1.5f,N(4));Plant(Third+.1f,.4f,.9f,N(4));if(R()<.6f)Person(W-.75f,.75f,ToDoor,TownPeople.Kind.Sit);
        }
        private void Clothes()
        {
            ambient=.36f;bool sport=sign==19;Shell(sport?2:0,4,sport?12:4,9);TrackLight(Third*.5f,W-.3f,D*.45f,5,Black);
            Back(.3f,W-.2f);
            float half=length*.5f;for(int k=0;k<4;k++){float y=.45f+k*.5f;Box(0,half-.05f,y-.03f,y,0,.36f,Cell(11),1,true);for(float a=.05f;a+.3f<half;a+=.38f)Front(a,a+.32f,y,y+.34f,.2f,Of(sport||k%2==0?29:30,N(16),4),1.05f);}
            Rail(half+.05f,length-.05f,1.75f,.3f,57,1.35f);SideWall(false,.9f,D-.5f);Rail(0,length,1.7f,.32f,56,1.15f);
            if(Deep)
            {
                SideWall(true,1.8f,D-.5f);Rail(0,length,1.7f,.32f,57,1.35f);
                // Fitting room cubicle with curtain in the back corner.
                Back(.04f,.95f);Box(0,.90f,2.15f,2.20f,0,.90f,Ink(Black));Box(.86f,.90f,0,2.20f,0,.90f,Ink(White));Front(.04f,.86f,.12f,2.15f,.88f,Cell(59),1);
            }
            float x0=Third+.35f,x1=W-.85f;if(x1-x0>.5f){Against(x0,x1,Deep?2.55f:1.6f);Box(0,length,0,.78f,0,.7f,Cell(sport?12:11));Box(-.03f,length+.03f,.78f,.82f,-.02f,.72f,Cell(11),1,true);for(float a=.05f;a+.3f<length;a+=.36f){int r=N(4);float u0=N(4)*.25f+.01f;Box(a,a+.3f,.82f,.98f,.35f,.62f,Cell(28).Cut(u0,r*.25f+.01f,u0+.23f,r*.25f+.19f),Ink(45));}}
            // Figures in the window on raised pedestals.
            int n=x1-Third>1.8f?3:2;for(int i=0;i<n;i++){o=new Vector3(X(Third+.4f+i*.62f),0,.42f+(i%2)*.18f);along=Vector3.right;out_=Vector3.back;Round(0,0,0,.08f,.24f,.23f,Ink(White),Ink(Cream),12);int m=(i+sign)%2;Front(-.44f,.44f,.07f,1.85f,0,Cell(58).Cut(m*.5f,0,m*.5f+.5f,1),1.05f);}
            // Full-length framed mirror, floor rug + try-on ottoman bench + paper shopping bags.
            SideWall(false,0,.85f);Box(.07f,.78f,.25f,2.05f,0,.04f,Ink(DarkWood));Front(.1f,.75f,.3f,2.0f,.044f,Ink(36),1,.8f);
            if(Deep)
            {
                o=new Vector3(X(W*.55f),0,1.45f);along=Vector3.right;out_=Vector3.back;ghost=true;Box(-.85f,.85f,0,.012f,-.55f,.55f,Ink(sport?Graphite:Cream));ghost=false;
                Against(W-1.5f,W-.95f,1.2f);Box(0,length,.34f,.44f,0,.38f,Ink(Cream),1,true);foreach(float e in new[]{.05f,length-.09f})Box(e,e+.04f,0,.34f,.04f,.34f,Ink(DarkWood));
                // Row of folded paper shopping bags near the back.
                Back(1.05f,1.85f);for(int k=0;k<4;k++)Box(.06f+k*.18f,.20f+k*.18f,0,.28f,.08f,.22f,Ink(k%2==0?Cream:Graphite));
            }
            if(Deep)Person(W*.5f+.6f,3.4f,R()<.5f?ToStreet:ToBack,TownPeople.Kind.Look);Person(Third*1.1f,D-.75f,ToStreet,TownPeople.Kind.Waiting,true);
        }
        private void Flowers()
        {
            Shell(3,4,5,9);TrackLight(Third*.4f,W-.3f,1.4f,4,White);Against(Third+.12f,W-.12f,1.35f);for(int k=0;k<3;k++){float y=.12f+k*.26f,w0=.82f-k*.4f;Box(0,length,0,y,w0-.02f,w0+.36f,Cell(11));for(float a=.16f;a+.1f<length;a+=.29f)Bucket(a,w0+.17f,y,R(.5f,.62f),N(16),N(2)==0?White:Graphite);}Behind(0,length,.12f,36);
            Back(.1f,W-.1f);
            // Glass floral cooler on the right half of the back wall, rustic shelves on the left.
            float split=length>2.2f?length*.55f:length;
            Racks(0,split-.06f,.32f,37);
            for(int k=0;k<4;k++){float y=.75f+k*.5f;Box(0,split-.06f,y-.03f,y,0,.3f,Cell(11),1,true);for(float a=.18f;a+.15f<split-.08f;a+=.36f){if(R()<.15f)continue;Round(a,.15f,y,y+.13f,.055f,.075f,Ink(new[]{White,MidWood,Graphite,13}[N(4)]),Ink(37),9);int p=N(4);for(int i=0;i<2;i++)Card(a,.15f,.34f,y+.11f,y+.42f,i*1.5+R(0,.6f),Of(37,p,2));}}
            if(split<length-.5f){Coolers(split,length,36);}
            if(Deep)
            {
                Against(Third+.2f,W-.6f,3.2f);Counter(0,length,0,.6f,11,11);
                // Wrapping paper rolls & ribbon spools on the florist worktable.
                for(int k=0;k<4;k++)Round(.16f+k*.10f,.18f,1.0f,1.22f,.032f,.032f,Ink(new[]{Cream,32,20,MidWood}[k]),Ink(White),7);
                Person(Third+1.1f,3.55f,ToStreet,TownPeople.Kind.Idle,true);
            }
            // Hanging ceiling planters.
            for(int i=0;i<2;i++){float x=Third+.7f+i*(W-Third-1.4f),z=.95f;o=new Vector3(X(x),0,z);along=Vector3.right;out_=Vector3.back;ghost=true;Round(0,0,2.22f,Tall,.006f,.006f,Ink(Graphite),Ink(Graphite),4);Round(0,0,2.02f,2.22f,.09f,.13f,Ink(White),Ink(MidWood),9);for(int k=0;k<2;k++)Card(0,0,.42f,1.88f,2.35f,k*1.5,Of(37,i+k,2));ghost=false;}
            for(int i=0;i<3;i++)Plant(W-.3f-i*.06f,1.7f+i*.55f<D?1.7f+i*.55f:D-.3f,R(1.0f,1.6f),N(4),N(2)==0?White:Graphite);
            Plant(Third*.12f,D-.5f,1.5f,1);Person(Third*1.2f,1.9f<D-.4f?1.9f:1.8f,FromDoor,TownPeople.Kind.Look);
        }
        private void Pharmacy()
        {
            Shell(1,4,4,8);Tubes(2,.35f,D-.5f);var med=new[]{(21,.10f,.075f),(21,.085f,.10f),(22,.08f,.17f),(21,.12f,.09f)};Back(.1f,W-.1f);Shelves(0,length,2.3f,8,.26f,med);Front(length*.5f-.7f,length*.5f+.7f,2.42f,2.72f,.03f,Ink(DeepGreen),1,.9f);
            float w=Deep?1.35f:.65f;Counter(Third*.4f,length,w,w+.5f,10,10,1.0f);Front(Third*.4f,length,.62f,.78f,w+.504f,Ink(22));
            // Dispensary counter screen & medicine trays.
            Box(Third*.4f,Third*.4f+.03f,1.04f,1.62f,w+.46f,w+.50f,Ink(Silver));Box(length-.03f,length,1.04f,1.62f,w+.46f,w+.50f,Ink(Silver));Box(Third*.4f,length,1.58f,1.64f,w+.46f,w+.50f,Ink(DeepGreen));
            for(float a=length*.55f;a+.2f<length;a+=.24f)Box(a,a+.2f,1.04f,1.2f,w+.2f,w+.36f,Of(21,N(16),4),Ink(White));
            Person(Third*.4f+(length-Third*.4f)*.55f,D-(Deep?.85f:.42f),ToStreet,TownPeople.Kind.Idle,true);
            SideWall(false,.3f,D-(Deep?2.1f:1.3f));if(length>.5f)Shelves(0,length,1.85f,6,.32f,med);
            // Blood-pressure cuff desk & waiting stool + water dispenser near entrance.
            if(Deep){SideWall(true,1.85f,3.2f);WaterDispenser(.28f,.22f);Box(.62f,1.20f,.70f,.74f,.04f,.46f,Ink(White),1,true);foreach(float e in new[]{.64f,1.14f})Box(e,e+.04f,0,.70f,.06f,.44f,Ink(Silver));Box(.76f,1.06f,.74f,.96f,.12f,.36f,Ink(White),Ink(25));Stool(.91f,.72f,.45f,DeepGreen);}
            if(Deep)Stand(Third+.3f,W-.96f,D<4.4f?1.05f:1.35f,1.25f,4,new[]{(22,.09f,.19f),(21,.11f,.08f),(22,.10f,.2f)});else{Against(Third+.3f,W-.7f,.95f);Shelves(0,length,1.1f,3,.34f,new[]{(22,.09f,.19f),(21,.11f,.08f)});}
            Person(Third*.9f,D-(Deep?2.35f:1.55f),ToBack,TownPeople.Kind.Waiting);
        }
        private void Bakery()
        {
            ambient=.36f;Shell(0,5,sign%2==0?6:14,9);TrackLight(Third*.5f,W-.3f,Deep?1.9f:1.1f,4,DarkWood);
            void Trays(float a0,float a1,float y,float w0,float w1){for(float a=a0;a+.4f<a1+.02f;a+=.46f){Box(a,a+.43f,y,y+.02f,w0,w1,Ink(DarkWood),Ink(DarkWood));int kind=N(16);for(int i=0;i<3;i++)for(int k=0;k<2;k++){float b=a+.075f+i*.14f,w=w0+(w1-w0)*(.28f+k*.44f),r=.066f;if(kind%2==0&&Model(kind%4==0?"Croissant":"Bun",b,w,y+.02f,kind%4==0?along:out_,kind%4==0?.72f:1.15f))continue;Round(b,w,y+.02f,y+.055f,r*.86f,r*.8f,Ink(MidWood),Ink(MidWood),7);Face(P(b-r,y+.07f,w+r),P(b-r,y+.075f,w-r),P(b+r,y+.075f,w-r),P(b+r,y+.07f,w+r),Vector3.up,Of(38,kind,4),1.15f);Card(b,w+.01f,r*2.1f,y+.01f,y+.115f,0,Of(38,kind,4),1.05f);}}}
            Against(Third+.15f,W-.2f,1.1f);for(int k=0;k<2;k++){Box(0,length,.72f+k*.34f-.03f,.72f+k*.34f,k*.3f,.72f-k*.12f,Cell(11),1,true);Trays(.05f,length,.72f+k*.34f,k*.3f+.02f,.7f-k*.12f);}foreach(float a in new[]{0f,length-.05f})Box(a,a+.05f,0,1.05f,.05f,.65f,Cell(11));Behind(0,length,.10f,38);
            // Tray & tongs pickup stand + baguette basket by the window.
            SideWall(true,1.75f,2.35f);Box(.04f,.48f,0,.84f,.04f,.42f,Cell(11));for(int i=0;i<6;i++)Box(.08f,.44f,.84f+i*.018f,.854f+i*.018f,.08f,.38f,Ink(DarkWood));Round(.26f,.22f,.96f,1.12f,.055f,.06f,Ink(Silver),Ink(Graphite),8);
            // Tall wicker basket full of upright baguettes.
            o=new Vector3(X(Third+.22f),0,.52f);along=Vector3.right;out_=Vector3.back;Round(0,0,0,.44f,.15f,.18f,Ink(MidWood),Ink(DarkWood),10);
            for(int b=0;b<5;b++)Round((b-2)*.045f,(b%2-.5f)*.05f,.36f,.74f,.028f,.022f,Ink(LightWood),Ink(12),7);
            Back(.2f,W-.2f);WallLouver(0,length,0,1.1f,MidWood);
            float w0=Deep?1.3f:.5f;Counter(length*.0f,length*.45f,w0,w0+.5f,6,11);Box(length*.45f+.05f,length,0,.55f,w0,w0+.6f,Cell(6));for(int k=0;k<2;k++)Front(length*.45f+.1f,length-.05f,.6f+k*.36f,.93f+k*.36f,w0+.5f,Cell(39).Cut(0,k*.5f,1,k*.5f+.5f),1,1.15f);Box(length*.45f+.05f,length,1.32f,1.36f,w0,w0+.6f,Ink(Silver));foreach(float a in new[]{length*.45f+.05f,length-.03f})Box(a,a+.03f,.55f,1.32f,w0,w0+.6f,Ink(Silver));
            // Ribboned cake gift boxes stacked on top of the showcase!
            for(int c=0;c<3;c++){float cx=length*.52f+c*.26f;if(cx+.22f>length)break;Box(cx,cx+.22f,1.36f,1.56f,w0+.12f,w0+.36f,Ink(c%2==0?Cream:32),Ink(White));Box(cx+.09f,cx+.13f,1.36f,1.57f,w0+.11f,w0+.37f,Ink(Red));}
            // Mini milk/drink fridge beside the cake showcase.
            if(Deep){SideWall(false,1.5f,2.3f);Coolers(0,length,26);}
            for(int k=0;k<3;k++){float y=1.15f+k*.42f;Box(0,length,y-.03f,y,0,.36f,Cell(11),1,true);Trays(.05f,length-.05f,y,.03f,.34f);}Frame(length*.1f,length*.1f+1.0f,2.3f,2.9f,Cell(40).Cut(0,.35f,1,1),DarkWood,1);
            Person(.2f+length*.25f,D-(Deep?.8f:.25f),ToStreet,TownPeople.Kind.Idle,true);if(Deep)Person(Third+1.0f,1.75f,ToStreet,TownPeople.Kind.Look);for(int i=0;i<3;i++)Pendant(Third*.9f+i*(W-Third*1.3f)/2.1f,Deep?2.2f:1.35f,2.0f,Gold);
        }
        private void Hair()
        {
            Shell(2,4,sign%2==0?4:14,9);Tubes(2,.4f,D-.4f);SideWall(false,.35f,D-.1f);int n=Math.Max(1,(int)(length/1.25f));
            for(int i=0;i<n;i++)
            {
                float a=(i+.5f)*length/n;Box(a-.42f,a+.42f,.62f,2.12f,0,.04f,Ink(Graphite));Front(a-.39f,a+.39f,.66f,2.09f,.044f,Ink(35),1,.78f);foreach(float s in new[]{-.38f,.355f})Front(a+s,a+s+.025f,.7f,2.05f,.047f,Ink(Warm),1,1.8f);Box(a-.45f,a+.45f,.60f,.64f,0,.3f,Cell(11),1,true);
                for(int k=0;k<4;k++)Round(a-.3f+k*.09f,.12f,.64f,.82f,.025f,.02f,Ink(new[]{Black,White,Gold,Red}[k]),Ink(Silver),7);
                unseen=Model("Barber",a,1.0f,0,out_*-1,.86f);Round(a,.95f,.02f,.42f,.04f,.04f,Ink(Silver),Ink(Silver),8);Round(a,.95f,0,.02f,.27f,.26f,Ink(Silver),Ink(Silver),12);Box(a-.27f,a+.27f,.42f,.54f,.68f,1.2f,Ink(Black),1,true);Box(a-.25f,a+.25f,.54f,1.06f,1.13f,1.22f,Ink(Black));foreach(float s in new[]{-.31f,.26f})Box(a+s,a+s+.05f,.6f,.72f,.74f,1.16f,Ink(Black));unseen=false;
                // Rolling stylist trolley beside the first chair.
                if(i==0){Box(a+.46f,a+.78f,.08f,.84f,.58f,.88f,Ink(Graphite),Ink(Black));for(int d=0;d<4;d++)Box(a+.48f,a+.76f,.16f+d*.15f,.27f+d*.15f,.86f,.90f,Ink(Silver));}
            }
            // Shampoo station + rolled towel rack & standing hood hair-dryer at the back left corner.
            if(Deep)
            {
                Back(.12f,1.05f);Box(.10f,.72f,.26f,.68f,.04f,.48f,Ink(Black));Round(.41f,.34f,.68f,.84f,.24f,.26f,Ink(White),Ink(Graphite),10);Box(.16f,.66f,.36f,.52f,.52f,1.28f,Ink(Black));Box(.16f,.66f,.52f,.78f,.52f,.68f,Ink(Black));
                // Shelf of rolled white towels above the shampoo basin.
                for(int r=0;r<2;r++){float y=1.35f+r*.24f;Box(.08f,.82f,y-.02f,y,.02f,.24f,Cell(11),1,true);for(int t=0;t<5;t++)Round(.16f+t*.14f,.12f,y,y+.14f,.052f,.052f,Ink(White),Ink(Cream),8);}
                // Standing salon hood dryer.
                Round(.94f,.88f,0,1.42f,.02f,.02f,Ink(Silver),Ink(Silver),6);Round(.94f,.88f,0,.04f,.18f,.16f,Ink(Black),Ink(Silver),8);Round(.94f,.88f,1.38f,1.62f,.15f,.11f,Ink(Graphite),Ink(Silver),10);
            }
            Person(W-1.75f,D-1.0f,FromDoor,TownPeople.Kind.Idle,true);Back(Deep?1.15f:.15f,W-1.3f);if(length>1)Counter(0,Math.Min(length,1.6f),Deep?.8f:.35f,Deep?1.25f:.75f,11,11,1.05f);Frame(.1f,Math.Min(length-.1f,1.5f),1.45f,2.45f,Cell(43),Silver);
            // Waiting sofa inside the front window facing into the salon (backrest against the glass, never clipping outside).
            o=new Vector3(X(Third+.2f),0,.24f);along=Vector3.right;out_=Vector3.forward;length=W-1.5f-(Third+.2f);
            if(length>.5f){Box(0,length,.2f,.44f,0,.55f,Ink(Red));Box(0,length,.44f,.8f,0,.14f,Ink(Red));Points.Add(new Point(Use.Seat,P(length*.5f,0,.32f),out_,0));Person(Third+.5f,.56f,ToBack,TownPeople.Kind.Sit);}Plant(.3f,D-.35f,1.3f,N(4));
        }
        private void Pub()
        {
            ambient=.26f;Shell(2,14,sign%2==0?6:14,9);Back(W-1.75f,W-.12f);Coolers(0,length,27);Kitchen(Third*.5f,W-1.85f>Third*.5f+1?W-1.85f:Third*.5f+1.0f);
            // Draft beer tap tower on the bar counter.
            Back(Third*.5f,W-1.85f>Third*.5f+1?W-1.85f:Third*.5f+1.0f);float bw=Deep?1.2f:.5f;
            Box(.18f,.56f,1.06f,1.10f,bw+.08f,bw+.32f,Ink(Silver));Round(.37f,bw+.20f,1.10f,1.44f,.045f,.045f,Ink(Gold),Ink(Gold),10);for(int t=-1;t<=1;t++){Box(.37f+t*.09f-.012f,.37f+t*.09f+.012f,1.38f,1.52f,bw+.22f,bw+.26f,Ink(Black));}
            Tables(true,6,DarkWood);
            SideWall(false,.25f,D-.7f);Front(.15f,1.35f,1.25f,2.25f,.03f,Cell(61),1,1.35f);
            // Wall-mounted sports TV, bottle shelf & dartboard + ceiling string lights.
            if(length>2.4f){TvScreen(1.55f,2.55f,1.55f,2.22f,Of(42,0,2));Box(1.55f,2.55f,1.18f,1.22f,0,.22f,Ink(DarkWood),1,true);for(float a=1.62f;a+.07f<2.5f;a+=.11f)Round(a,.11f,1.22f,1.46f,.032f,.015f,Ink(N(2)==0?DeepGreen:MidWood),Ink(Gold),7);}
            // Dartboard on the door-side wall.
            SideWall(true,D-1.2f,D-.2f);Box(.18f,.78f,1.35f,1.95f,.01f,.05f,Ink(Black));Front(.24f,.72f,1.41f,1.89f,.053f,Ink(Red));Front(.34f,.62f,1.51f,1.79f,.056f,Ink(Green));Front(.44f,.52f,1.61f,1.69f,.059f,Ink(Gold));
            StringLights(Third*.4f,W-.3f,1.1f,8);
            for(int i=0;i<4;i++)Pendant(Third+.3f+i%2*(W-Third-1.0f),.66f+i/2*1.22f<D-.9f?.66f+i/2*1.22f:.66f,1.9f,i%2==0?Black:DeepGreen);
            for(int i=0;i<4;i++){o=new Vector3(X(Third*.25f),0,D-.45f);along=Vector3.right;out_=Vector3.back;Box(-.24f,.24f,i*.3f,i*.3f+.28f,-.18f,.18f,Ink(i%2==0?Green:16));}
        }
        private void Laundry()
        {
            bool coin=sign==40;Shell(1,4,coin?7:4,8);Tubes(2,.35f,D-.5f);Back(.15f,W-.15f);int n=Math.Max(2,(int)(length/.74f));float w=length/n;
            for(int i=0;i<n;i++)for(int k=0;k<2;k++){if(!coin&&(i>n/2||k==1))continue;float a=i*w;Box(a+.01f,a+w-.01f,.08f+k*.98f,1.04f+k*.98f,0,.72f,Cell(48),Ink(34));}
            if(coin)Racks(0,length,.74f,48);
            if(coin)
            {
                Against(Third+.3f,W-.7f,2.35f<D-1?2.35f:1.6f);Box(0,length,.40f,.45f,0,.4f,Cell(11),1,true);foreach(float a in new[]{.08f,length-.14f})Box(a,a+.06f,0,.4f,.05f,.35f,Ink(Silver));Points.Add(new Point(Use.Seat,P(length*.5f,0,.20f),out_,0));
                SideWall(false,.4f,D-.9f);Box(0,length,.8f,.84f,0,.55f,Ink(White),1,true);
                // Detergent vending machine & coin changer on the wall + laundry basket cart.
                Box(.12f,.68f,1.12f,2.05f,0,.32f,Ink(26),Ink(White));Front(.18f,.62f,1.35f,1.88f,.324f,Cell(22).Cut(0,0,.5f,.5f),1,1.1f);
                Box(.82f,1.18f,1.25f,1.72f,0,.22f,Ink(Orange),Ink(Graphite));Front(.88f,1.12f,1.42f,1.62f,.224f,Ink(Cold),1,1.3f);
                // Rolling laundry cart on the floor.
                Box(length-.58f,length-.08f,.12f,.56f,.65f,1.05f,Ink(Silver),Ink(White));Box(length-.55f,length-.11f,.20f,.52f,.68f,1.02f,Ink(25));
                Person(Third+.8f,(2.35f<D-1?2.35f:1.6f)-.35f,ToBack,TownPeople.Kind.Sit);
            }
            else
            {
                Rail(length*.5f,length-.05f,2.25f,.45f,49,1.35f);Against(Third+.1f,W-.15f,1.75f<D-.6f?1.75f:1.6f);Counter(0,length,0,.55f,10,11);Rail(.05f,length-.05f,2.55f,-.35f,49,1.35f);
                // Ironing board & steam iron in the work area behind the counter.
                if(Deep){Back(.25f,1.35f);Box(.10f,1.05f,.82f,.86f,.85f,1.22f,Ink(Cream),1,true);foreach(float e in new[]{.24f,.88f})Box(e,e+.04f,0,.82f,1.01f,1.05f,Ink(Silver));Box(.76f,.96f,.86f,.98f,.96f,1.12f,Ink(White),Ink(26));}
                Person(Third+1.0f,D-(Deep?1.6f:.45f),ToStreet,TownPeople.Kind.Idle,true);SideWall(false,.3f,1.2f);Frame(.1f,.8f,1.3f,2.1f,Of(42,0,2),Silver);
            }
        }
        private void Optician()
        {
            Shell(1,4,4,8);TrackLight(Third*.5f,W-.3f,D*.5f,5,White);
            void Wall(){for(float a=.05f;a+.5f<length;a+=1.05f){float b=Math.Min(length-.05f,a+1.0f);Box(a,b,.85f,2.35f,0,.12f,Ink(White));Front(a+.03f,b-.03f,.9f,2.3f,.124f,Cell(52).Cut(0,0,b-a,1),1,1.1f);}Box(.05f,length-.05f,0,.78f,0,.4f,Cell(11));Racks(.05f,length-.05f,.42f,52);}
            Back(.1f,W-.1f);Wall();SideWall(false,.4f,D-.45f);Wall();Back(.1f,W-.1f);Front(length*.5f-.8f,length*.5f+.8f,2.4f,2.8f,.14f,Ink(Navy),1,.9f);
            // Low cases of glass with lights inside + counter mirrors & ultrasonic cleaner.
            float x0=Third+.35f,x1=W-.9f;for(int r=0;r<(Deep?2:1);r++){Against(x0,x1,1.25f+r*1.35f);if(length<.5f)break;Box(0,length,0,.68f,0,.5f,Ink(White));Box(0,length,.68f,.94f,.02f,.48f,Cell(52).Cut(0,.1f,1,.32f),Ink(Cold),1.05f);Box(-.01f,length+.01f,.94f,.955f,0,.5f,Ink(Cold));Box(.18f,.38f,.96f,1.18f,.14f,.18f,Ink(Silver));Box(length-.36f,length-.14f,.96f,1.08f,.12f,.32f,Ink(White),Ink(25));foreach(float a in new[]{.3f,length-.3f})Stool(a,.8f,.62f,Graphite);}
            // Eye exam corner with phoropter stand & chart.
            SideWall(true,D-1.6f>1.7f?D-1.6f:1.6f,D-.3f);if(length>.6f){Frame(.05f,length-.05f,1.2f,2.2f,Cell(44),Silver,1);Box(.15f,.62f,.72f,.76f,.10f,.52f,Ink(White),1,true);Box(.36f,.40f,0,.72f,.28f,.32f,Ink(Silver));Box(.26f,.50f,.76f,1.08f,.18f,.40f,Ink(Graphite),Ink(White));}
            Person((x0+x1)*.5f,Deep?1.62f:1.6f,ToStreet,TownPeople.Kind.Waiting,true);
        }
        private void Snacks()
        {
            Shell(1,7,7,8);Tubes(2,.35f,D-.5f);
            // The kitchen is at the window, with tteokbokki pan, odeng broth pot, and fried-food glass showcase.
            Against(Third+.12f,W-.12f,1.15f);Panel2(0,length,0,.84f,.68f,13);Box(0,length,.84f,.88f,0,.72f,Cell(13),1,true);
            // Glass sneeze guard along the front of the snack bar.
            Box(0,length,1.22f,1.26f,.68f,.72f,Ink(Silver));foreach(float e in new[]{.02f,length-.05f})Box(e,e+.03f,.88f,1.22f,.68f,.72f,Ink(Silver));
            int n=(int)(length/.52f);for(int i=0;i<n;i++){float a=(i+.5f)*length/n;if(i%3==0){Round(a,.36f,.88f,1.1f,.2f,.2f,Cell(13),Ink(Silver),14);for(int s=-1;s<=1;s++)Round(a+s*.06f,.36f,1.08f,1.22f,.008f,.008f,Ink(LightWood),Ink(LightWood),5);}else{Box(a-.22f,a+.22f,.88f,.97f,.12f,.6f,Ink(Silver));float w0=.15f,w1=.57f;Face(P(a-.2f,.975f,w1),P(a-.2f,.975f,w0),P(a+.2f,.975f,w0),P(a+.2f,.975f,w1),Vector3.up,Of(54,i%2==0?0:3,2).Cut(.2f,.2f,.8f,.8f),1.1f);}}
            Person(Third+1.0f,1.45f,ToStreet,TownPeople.Kind.Idle,true);Back(Third*.9f,W-.1f);for(float a=0;a+.9f<length+.2f;a+=1.05f)Front(a,Math.Min(length,a+1.0f),1.75f,2.75f,.03f,Cell(41).Cut(0,0,Math.Min(1,length-a),1),1,1.0f);
            // Self-serve pickled radish & broth station + water dispenser.
            SideWall(false,1.4f,D-.3f);if(length>.6f){WaterDispenser(.28f,.22f);Box(.60f,Math.Min(length,1.15f),0,.82f,.04f,.42f,Ink(Silver));Box(.66f,Math.Min(length-.06f,1.08f),.82f,.94f,.10f,.36f,Ink(19));}
            if(Deep){for(int i=0;i<2;i++){float x=Third+.7f+i*(W-Third-1.5f);Table(x,2.6f,.72f,.6f,11,true,2,Orange);if(R()<.6f)Pair(x,2.6f,.57f);}Back(.1f,Third*.8f);Coolers(0,.75f,26);}
        }
        private void Lobby()
        {
            Shell(2,sign%2==0?6:4,sign%2==0?6:4,8,1.2f);
            // Recessed ceiling downlights & marble floor runner.
            o=new Vector3(W*.5f,0,D*.5f);along=Vector3.right;out_=Vector3.back;ghost=true;
            Box(-1.1f,1.1f,0,.008f,-D*.42f,D*.42f,Ink(3));
            for(int i=0;i<4;i++)Round((i%2-.5f)*W*.5f,(i/2-.5f)*D*.5f,Tall-.02f,Tall,.10f,.10f,Ink(Warm),Ink(Warm),8,1,1.7f);
            ghost=false;
            Back(W*.5f-1.05f,W*.5f+1.05f);Front(0,1.0f,0,2.25f,.03f,Cell(50),1);Front(1.1f,2.1f,0,2.25f,.03f,Cell(50),1);
            // Call button panel between the elevator doors + fire hydrant cabinet.
            Box(1.01f,1.09f,1.02f,1.24f,.02f,.045f,Ink(Silver));Front(1.035f,1.065f,1.12f,1.16f,.048f,Ink(Orange),1,1.6f);
            SideWall(false,.4f,D-.2f);float w=Math.Min(length,2.2f);Front(.1f,w,.75f,1.85f,.05f,Cell(51));
            if(length>2.4f){Box(2.25f,2.65f,.55f,1.35f,0,.14f,Ink(Red),Ink(Silver));Front(2.30f,2.60f,.85f,1.12f,.144f,Ink(White));}
            SideWall(true,1.6f,D-.1f);if(length>.7f){Box(0,Math.Min(length,1.7f),.4f,.46f,0,.45f,Cell(6),1,true);foreach(float a in new[]{.1f,Math.Min(length,1.7f)-.16f})Box(a,a+.06f,0,.4f,.05f,.4f,Ink(Silver));}
            // Umbrella bag dispenser near the entrance.
            SideWall(true,.35f,.85f);Box(.10f,.38f,0,.86f,.06f,.28f,Ink(Silver),Ink(Graphite));Front(.14f,.34f,.58f,.78f,.284f,Ink(26));
            Plant(W-.35f,D-.4f,1.6f,2,Graphite);Plant(.35f,D-.4f,1.6f,1,Graphite);
            if(R()<.5f)Person(W*.5f+.5f,D-.95f,ToBack,TownPeople.Kind.Waiting);
        }
    }
}
