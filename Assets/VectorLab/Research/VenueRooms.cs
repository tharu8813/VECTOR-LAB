using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The halls of the larger places: bank, marts, police, hospital, fire station, garage, homes, station, church, schools and restaurants.
    public sealed partial class ShopRooms
    {
        private void Furnish(Fit fit)
        {
            switch(fit)
            {
                case Fit.Bank:HallBank();break;case Fit.Market:HallMarket();break;case Fit.Hyper:HallHyper();break;case Fit.Police:HallPolice();break;case Fit.Clinic:HallClinic();break;case Fit.FireHall:HallFire();break;
                case Fit.Garage:HallGarage();break;case Fit.Flats:HallFlats();break;case Fit.Home:HallHome();break;case Fit.Officetel:HallOfficetel();break;case Fit.FoodCourt:HallFoodCourt();break;case Fit.Metro:HallMetro();break;case Fit.Platform:HallPlatform();break;
                case Fit.Church:HallChurch();break;case Fit.School:HallSchool(false);break;case Fit.Campus:HallSchool(true);break;case Fit.ClassRoom:HallClass();break;case Fit.Lecture:HallLecture();break;case Fit.Burger:HallBurger();break;case Fit.BurgerUp:HallBurgerUp();break;
                case Fit.Coffee:HallCoffee();break;case Fit.CoffeeUp:HallCoffeeUp();break;case Fit.Kitchen:HallKitchen();break;case Fit.BookCafe:HallBooks();break;case Fit.BookUp:HallBooksUp();break;case Fit.Fashion:HallFashion();break;case Fit.FashionUp:HallFashionUp();break;
                case Fit.Korean:HallKorean();break;case Fit.Roof:HallRoof();break;default:throw new ArgumentOutOfRangeException(nameof(fit));
            }
        }
        // Where furniture may begin beside the stairs.
        private float Free=>StairUp||StairDown?StairWide+1.1f:.4f;
        private void Green_(float x,float z,float high=1.3f){Plant(x,z,high,N(4),White);}
        private void Lift(float x){Put(x,D-.03f,0);ghost=true;Box(-.62f,.62f,0,2.22f,0,.03f,Ink(Steel));Front(-.52f,.52f,.02f,2.12f,.034f,Cell(50));ghost=false;Box(.78f,.90f,1.0f,1.25f,0,.02f,Ink(Graphite),Ink(Steel));Front(.81f,.87f,1.12f,1.20f,.024f,Ink(Warm),1,1.6f);Label(0,2.42f,.03f,1.3f,34);At(Use.Elevator,0,.75f);}
        // A till with a belt; the customer passes it on the left.
        private void Belt(float x,float z,int number)
        {
            Put(x,z,3);Box(-1.1f,1.1f,0,.86f,-.3f,.3f,Ink(Silver),Ink(White));ghost=true;Box(-1.05f,.35f,.86f,.885f,-.24f,.24f,Ink(Black));ghost=false;Till(.65f,0,.86f);
            var p=P(.3f,0,-.72f);Person(p.x,p.z,ToDoor,TownPeople.Kind.Idle,true);Put(x,z,3);At(Use.Checkout,.1f,.62f,number);Hanging(x,z,Tall-.75f,1.1f,25);
        }
        private void SelfTill(float x,float z,int dir){Put(x,z,dir);Box(-.4f,.4f,0,.85f,-.25f,.25f,Ink(White),Ink(Silver));Box(-.18f,.18f,.95f,1.4f,-.12f,-.07f,Ink(Graphite));Front(-.16f,.16f,.98f,1.37f,-.066f,Cell(47).Cut(.14f,.5f,.86f,.93f),1,1.4f);Box(-.02f,.02f,.85f,.95f,-.12f,-.08f,Ink(Graphite));Box(.1f,.36f,.85f,.88f,-.1f,.18f,Ink(Black));At(Use.SelfCheckout,0,.68f);}

        private void HallBank()
        {
            Hall(3,4,4,8);float c=D-3.4f;Wall(.02f,W-.02f,D-1.0f,D-.94f,11);
            for(int i=0;i<3;i++)
            {
                float x=W*(.2f+i*.24f);Put(x,c,0);Counter(-1.5f,1.5f,-.35f,.35f,10,11,.92f,false);Till(-.55f,-.05f,.96f);Box(-1.5f,-1.46f,.96f,1.5f,-.3f,.3f,Ink(Cold));Box(1.46f,1.5f,.96f,1.5f,-.3f,.3f,Ink(Cold));Front(-.34f,.34f,1.98f,2.24f,-.2f,Ink(Navy),1,1.1f);
                ghost=true;Digit(i+1,0,2.03f,-.19f,.16f);ghost=false;Person(x+.2f,c+.85f,ToStreet,TownPeople.Kind.Idle,true);Put(x,c,0);At(Use.Teller,.2f,.8f,i);
            }
            Hanging(W*.44f,c-.1f,Tall-.55f,3.2f,28);Office(W-1.6f,c,0,Use.Desk);
            for(int k=0;k<2;k++)for(int i=0;i<2;i++)Bank(W*.30f+i*W*.34f,c-2.6f-k*1.4f,1,5,Navy);
            Person(W*.30f,c-2.6f,ToBack,TownPeople.Kind.Sit);Person(W*.64f+.56f,c-4.0f,ToBack,TownPeople.Kind.Sit);
            for(int i=0;i<3;i++)Kiosk(.32f,1.4f+i*1.15f,2,Use.Atm,i,Navy);Put(.03f,2.55f,2);Label(0,2.15f,.02f,1.6f,29);
            Kiosk(W*.5f+1.9f,2.2f,0,Use.Ticket);Label(0,1.98f,0,.9f,27);SideWall(false,.5f,D-4.5f);Poster(1.2f,1.7f,1);Poster(2.4f,1.7f,3);Green_(W-.5f,.6f);Green_(.5f,5.4f);
        }
        // A number made of bars, as on a small display.
        private void Digit(int n,float a,float y,float w,float high)
        {
            int[] bars={0x3F,0x06,0x5B,0x4F,0x66,0x6D,0x7D,0x07,0x7F,0x6F};int b=bars[n%10];float h=high*.5f,t=high*.14f,x=high*.28f;void Bar(float x0,float x1,float y0,float y1)=>Front(a+x0,a+x1,y+y0,y+y1,w,Ink(White),1,1.8f);
            if((b&1)!=0)Bar(-x,x,high-t,high);if((b&2)!=0)Bar(x-t,x,h,high);if((b&4)!=0)Bar(x-t,x,0,h);if((b&8)!=0)Bar(-x,x,0,t);if((b&16)!=0)Bar(-x,-x+t,0,h);if((b&32)!=0)Bar(-x,-x+t,h,high);if((b&64)!=0)Bar(-x,x,h-t*.5f,h+t*.5f);
        }
        private void HallMarket()
        {
            Hall(3,4,4,8);Back(.1f,W-.1f);Coolers(0,length*.5f,26);Coolers(length*.5f+.05f,length,27);Put(W*.5f,D-.7f,0);Label(0,2.62f,0,2.2f,43);
            int[][] what={new[]{16,17},new[]{17,20},new[]{21,18},new[]{22,19}};for(int k=0;k<3;k++){float z=5.2f+k*2.15f;Gondola(2.1f,W-1.9f,z,what[k],1.6f);}Hanging(W*.5f,6.3f,Tall-.45f,1.7f,44);Hanging(W*.5f,8.45f,Tall-.45f,1.7f,45);
            for(int r=0;r<2;r++){Put(2.6f,2.2f+r*1.55f,0);for(int i=0;i<4;i++){float a=-1.7f+i*.85f;Box(a,a+.8f,0,.62f,-.38f,.38f,Cell(11));Crate(a+.02f,a+.78f,.62f,-.36f,.36f,N(7));}}Hanging(2.6f,3.0f,Tall-.55f,1.7f,42);
            Belt(W-3.6f,2.3f,0);Belt(W-1.6f,2.3f,1);Person(4.6f,7.2f,ToBack,TownPeople.Kind.Look);Person(W-3,9.3f,ToBack,TownPeople.Kind.Look);SideWall(true,4.6f,D-1);Shelves(0,length,1.8f,5,.36f,new[]{(19,.09f,.25f),(18,.07f,.12f)});
        }
        private void HallHyper()
        {
            Hall(3,4,4,8,2.4f);Back(.1f,W-.1f);for(int i=0;i<4;i++)Coolers(i*length*.25f+.03f,(i+1)*length*.25f-.03f,i%2==0?26:27);Put(W*.3f,D-.7f,0);Label(0,2.75f,0,3,43);
            int[][] what={new[]{16,17},new[]{17,20},new[]{21,16},new[]{18,19},new[]{22,22},new[]{20,21},new[]{16,22}};
            for(int k=0;k<6;k++)for(int c=0;c<2;c++){float z=9.2f+k*2.35f;Gondola(8.8f+c*10.2f,8.8f+c*10.2f+8.6f,z,what[(k+c*3)%7],1.9f);}
            Hanging(13,10.4f,3.3f,2.6f,44);Hanging(23.2f,10.4f,3.3f,2.6f,45);
            for(int r=0;r<5;r++){Put(3.8f,9.6f+r*2.2f,0);for(int i=0;i<5;i++){float a=-2.6f+i*1.04f;Box(a,a+1,0,.62f,-.42f,.42f,Cell(11));Crate(a+.03f,a+.97f,.62f,-.4f,.4f,(i+r*2)%7);}}Hanging(3.8f,8.6f,3.2f,2.6f,42);
            // Clothes, books and things for the house on the right.
            for(int r=0;r<4;r++){Put(33.5f,10f+r*2.6f,0);Rail(-2.6f,2.6f,1.45f,0,r%2==0?56:57,.95f);}SideWall(false,9,D-1);Shelves(0,length,2.1f,6,.38f,new[]{(22,.09f,.2f),(20,.13f,.12f)});
            for(int i=0;i<5;i++)Belt(10.5f+i*2.3f,5.4f,i);for(int i=0;i<4;i++)SelfTill(24.2f+i*1.5f,5.4f,0);Hanging(26.4f,5.4f,3.2f,2.6f,26);
            // Something to eat by the entrance.
            Wall(W-.12f,W-.06f,.5f,7.5f,5);Put(W-.4f,4,3);Counter(-2.6f,2.6f,.9f,1.5f,6,11,1.0f);for(int i=0;i<4;i++)Front(-2.4f+i*1.2f,-1.3f+i*1.2f,2.2f,3.0f,.4f,Cell(i%2==0?41:40).Cut(0,.5f,1,1),1,1.1f);Person(W-.75f,4.6f,ToDoor,TownPeople.Kind.Idle,true);Put(W-.4f,4,3);At(Use.Pickup,-1.6f,2.05f);Label(-1.6f,1.7f,1.4f,1.2f,23);Kiosk(W-3.0f,.9f,1,Use.Kiosk,0,White);
            for(int i=0;i<2;i++)for(int k=0;k<2;k++)Table(W-4.6f-i*2.2f,2.4f+k*1.6f,.75f,.7f,11,k==0,2,Orange);Tray(W-8.6f,.75f,1);
            Put(3.2f,1.2f,0);for(int i=0;i<4;i++)Trolley(-1.6f+i*.75f);At(Use.Cart,-.2f,1.05f);Person(11,8.05f,ToBack,TownPeople.Kind.Look);Person(21,12.7f,ToBack,TownPeople.Kind.Look);Person(4,8.7f,ToBack,TownPeople.Kind.Look);Person(26,15,ToStreet,TownPeople.Kind.Look);Green_(7.4f,.7f,1.5f);
        }
        private void Trolley(float a){Solid(a-.26f,a+.26f,0,1,-.45f,.45f);ghost=true;Box(a-.25f,a+.25f,.18f,.22f,-.42f,.42f,Ink(Steel));for(int s=-1;s<=1;s+=2){for(int i=0;i<4;i++)Box(a+s*.25f-.008f,a+s*.25f+.008f,.45f+i*.14f,.465f+i*.14f,-.42f,.42f,Ink(Silver));Box(a-.25f,a+.25f,.45f,.9f,s*.42f-.006f,s*.42f+.006f,Ink(Silver));}Box(a-.25f,a+.25f,.43f,.45f,-.42f,.42f,Ink(Silver));Box(a-.27f,a+.27f,.98f,1.02f,.43f,.47f,Ink(Red));ghost=false;}
        private void HallPolice()
        {
            Hall(1,4,4,8);float c=D*.5f;Put(W*.42f,c,0);Counter(-4.4f,4.4f,-.3f,.3f,10,11,1.02f);Person(W*.42f-1.8f,c+.8f,ToStreet,TownPeople.Kind.Idle,true);Put(W*.42f,c,0);At(Use.Desk,-1.8f,.78f);Hanging(W*.42f,c,Tall-.6f,2.6f,33);
            for(int i=0;i<3;i++)Office(2.2f+i*3.0f,D-2.7f,0,Use.Table,i!=1);Back(.5f,W*.6f);Frame(1,3.4f,1.4f,2.6f,Ink(DeepGreen));for(int i=0;i<4;i++)Frame(1.2f+i*.5f,1.6f+i*.5f,1.7f,2.3f,Of(42,i,2));Frame(4.6f,5.4f,1.5f,2.3f,Of(62,0,2));
            // The cell: bars, a bench and a door that stands open.
            float x0=W-4.6f,z0=D-4.0f;void Bars(float a0,float a1){Solid(a0,a1,0,2.5f,-.03f,.03f);ghost=true;for(float a=a0;a<=a1;a+=.13f)Round(a,0,0,2.5f,.014f,.014f,Ink(Graphite),Ink(Graphite),5);foreach(float y in new[]{.05f,1.2f,2.46f})Box(a0,a1,y,y+.05f,-.02f,.02f,Ink(Graphite));ghost=false;}
            Put(x0,z0,0);Bars(1.2f,4.55f);Put(x0,z0,2);Bars(0,3.95f);Bank(W-.6f,D-2,3,4,Graphite);
            Bank(W-.5f,3.2f,3,5,Navy);Person(W-.5f,3.2f,ToDoor,TownPeople.Kind.Sit);SideWall(true,.6f,c-.6f);Poster(1.2f,1.65f,2);Poster(2.3f,1.65f,0);Kiosk(W*.72f,1.1f,1,Use.Ticket);Green_(.5f,.6f);
        }
        private void HallClinic()
        {
            Hall(1,4,4,8);float c=6.6f;Put(6.2f,c,0);Counter(-4.4f,4.4f,-.35f,.35f,10,11,1.02f);foreach(float a in new[]{-2.2f,1.4f}){Person(6.2f+a,c+.85f,ToStreet,TownPeople.Kind.Idle,true);Put(6.2f,c,0);At(Use.Reception,a,.85f);}Hanging(6.2f,c,Tall-.55f,3,30);
            for(int k=0;k<2;k++)for(int i=0;i<2;i++)Bank(4.2f+i*4.2f,4.3f-k*1.5f,1,6,k==0?DeepGreen:Navy);Person(4.2f,4.3f,ToBack,TownPeople.Kind.Sit);Person(8.7f,2.8f,ToBack,TownPeople.Kind.Sit);Person(2.9f,2.8f,ToBack,TownPeople.Kind.Sit);
            // Three rooms along the back, each with an open doorway.
            float z=D-5.2f;for(int i=0;i<3;i++)
            {
                float x0=.02f+i*5.6f,x1=x0+5.6f;Wall(x0,x1-1.7f,z-.06f,z,4);Wall(x1-.5f,x1,z-.06f,z,4);Wall(x1-.05f,x1,z,D-.03f,4);Put((x0+x1-1.7f)*.5f,z-.06f,0);Label(0,2.1f,.02f,1.9f,i==2?50:31);
                if(i<2){Office(x0+2.2f,D-2.3f,0,Use.Doctor,true,i,10);Put(x0+2.2f,D-3.2f,0);Stool(-1.0f,0,.46f,Navy);Bed(x0+.75f,D-1.35f,0,.8f,White,Use.Table);Back(x0+1.6f,x1-.3f);Frame(.8f,1.4f,1.2f,2.3f,Cell(44),White,1.2f);}
                else for(int b=0;b<2;b++){Bed(x0+1.2f+b*2.1f,D-1.4f,0,.9f,Cold,Use.Bed,1);ghost=true;Put(x0+2.25f+b*2.1f,D-1.5f,2);if(b==0)Front(-1.4f,1.4f,.3f,2.2f,0,Cell(59),1);ghost=false;}
            }
            // The chemist's on the right.
            float px=W-5.2f;Put(px+2.3f,D-3.2f,0);Counter(-2.4f,2.4f,-.3f,.3f,5,10,1.0f);Person(px+2.3f,D-2.4f,ToStreet,TownPeople.Kind.Idle,true);Put(px+2.3f,D-3.2f,0);At(Use.Medicine,0,.8f);Back(px,W-.2f);Shelves(0,length,2.2f,7,.3f,new[]{(21,.09f,.09f),(22,.09f,.18f)});Hanging(px+2.3f,D-3.2f,Tall-.6f,2.0f,32);
            Kiosk(W*.5f+2.6f,1.4f,1,Use.Ticket);Sofa(W-.7f,4.6f,3,2.4f,DeepGreen);Sofa(W-.7f,7.6f,3,2.4f,DeepGreen);Green_(W-.6f,1.0f,1.6f);Green_(.6f,.7f);Put(W-.03f,2.6f,3);Poster(0,1.7f,2);
        }
        private void HallFire()
        {
            Hall(3,7,4,8);
            foreach(int i in new[]{0,1})
            {
                float x=4.6f+i*6.2f;Put(x,7.2f,0);const float h=1.2f;Solid(-h,h,0,3,-3.7f,3.7f);ghost=true;Box(-h,h,.45f,2.7f,-3.6f,1.5f,Ink(Red),1,true);Box(-h,h,.45f,2.6f,1.7f,3.6f,Ink(Red),1,true);Box(-h+.1f,h-.1f,.6f,2.4f,1.4f,1.8f,Ink(Black));Front(-h+.12f,h-.12f,1.45f,2.35f,3.604f,Ink(Black),1,.9f);Front(-h,h,.55f,.8f,3.606f,Ink(White));Box(-h+.1f,h-.1f,2.6f,2.72f,2.6f,2.9f,Ink(28),1);Front(-.9f,.9f,2.62f,2.70f,2.905f,Ink(26),1,1.8f);
                foreach(float s in new[]{-.85f,.85f})Front(s-.15f,s+.15f,.86f,1.02f,3.608f,Ink(Warm),1,1.6f);Box(-.35f,.35f,2.75f,2.95f,-3.7f,2.4f,Ink(Silver));for(int k=0;k<12;k++)Box(-.35f,.35f,2.95f,2.98f,-3.6f+k*.5f,-3.54f+k*.5f,Ink(Steel));
                foreach(int s in new[]{2,3}){Put(x+(s==2?h:-h),7.2f,s);for(int k=0;k<3;k++)Front(-1.45f+k*1.62f+(s==3?-1.9f+.05f:.1f),-1.45f+k*1.62f+(s==3?-1.9f+1.55f:1.6f),1.0f,2.3f,.012f,Ink(Silver));Front(s==2?-3.5f:-1.4f,s==2?1.4f:3.5f,.75f,.9f,.014f,Ink(19));}
                foreach(float w in new[]{-2.3f,2.5f})foreach(int s in new[]{2,3}){Put(x+(s==2?h-.02f:-h+.02f),7.2f-w,s);Disc(0,.5f,.03f,.5f,Ink(Black));Disc(0,.5f,.04f,.24f,Ink(Silver));}
                ghost=false;Put(x,7.2f,0);At(Use.Truck,0,4.5f,i);
            }
            // Coats and helmets, and the practice doll on its mat.
            Put(W-.03f,11.5f,3);for(int i=0;i<6;i++){float a=-2.4f+i*.8f;Box(a,a+.76f,0,2,0,.45f,Ink(Graphite),Ink(Red));Front(a+.06f,a+.70f,.5f,1.5f,.46f,Ink(18),1);Front(a+.06f,a+.70f,.9f,.98f,.464f,Ink(19),1,1.2f);Round(a+.38f,.24f,2.0f,2.2f,.17f,.1f,Ink(19),Ink(19),10);}
            Put(W-3.2f,4.4f,0);ghost=true;Box(-1.1f,1.1f,0,.05f,-.9f,.9f,Ink(DeepGreen));Box(-.55f,.15f,.05f,.27f,-.24f,.24f,Ink(Navy));Round(-.76f,0,.05f,.27f,.12f,.10f,Ink(14),Ink(14),10);ghost=false;At(Use.Cpr,-.2f,.6f);
            Office(W-3,D-1.7f,0,Use.Desk);Person(W-2,6.6f,ToDoor,TownPeople.Kind.Waiting,true);Put(W-.03f,4.4f,3);Poster(0,1.7f,2);Poster(1.1f,1.7f,0);
        }
        private void Disc(float a,float y,float w,float r,Pic pic){for(int i=0;i<12;i+=2){double t=Math.PI*2*i/12,s=Math.PI*2/12;Vector3 Q(double q)=>P(a+(float)Math.Cos(q)*r,y+(float)Math.Sin(q)*r,w);Face(P(a,y,w),Q(t+2*s),Q(t+s),Q(t),out_,pic,1);}}
        private void HallGarage()
        {
            Hall(3,7,7,9);
            foreach(int i in new[]{0,1})
            {
                float x=3.6f+i*4.7f,up=i==0?1.75f:0;Put(x,6,0);foreach(float s in new[]{-1.55f,1.4f})Box(s,s+.15f,0,3.3f,-.2f,.2f,Ink(17),Ink(Orange));if(i==0){Solid(-.9f,.9f,1.2f,2,-2,2);}else Solid(-.92f,.92f,0,1.4f,-2.2f,2.2f);
                ghost=true;foreach(float w in new[]{-1f,1f})Box(-1.4f,1.4f,up+.1f,up+.2f,w-.06f,w+.06f,Ink(Graphite));int paint=i==0?Navy:White;Box(-.88f,.88f,up+.32f,up+.86f,-2.15f,2.15f,Ink(paint),1,true);Box(-.74f,.74f,up+.86f,up+1.36f,-1.5f,.85f,Ink(Black),1);Box(-.76f,.76f,up+1.36f,up+1.40f,-1.35f,.6f,Ink(paint));
                foreach(float s in new[]{-.62f,.62f})Front(s-.17f,s+.17f,up+.6f,up+.72f,2.153f,Ink(Warm),1,1.1f);foreach(float w in new[]{-1.35f,1.35f})foreach(int d in new[]{2,3}){Put(x+(d==2?.86f:-.86f),6-w,d);Disc(0,up+.33f,.03f,.33f,Ink(Black));Disc(0,up+.33f,.034f,.19f,Ink(Silver));}ghost=false;
            }
            Back(.3f,W*.62f);Front(0,length,.9f,2.5f,.02f,Cell(15).Cut(0,0,1,1));for(int i=0;i<18;i++){float a=.3f+i*.45f;Box(a,a+.05f,1.5f+R(0,.5f),2.2f,.02f,.05f,Ink(i%3==0?Red:Steel));}Box(0,length,.82f,.88f,0,.62f,Ink(Steel));Box(0,length,0,.82f,.05f,.58f,Ink(Red),Ink(Graphite));for(int i=1;i<9;i++)Front(i*length/9-.01f,i*length/9+.01f,.1f,.8f,.585f,Ink(Black));
            for(int k=0;k<2;k++)for(int i=0;i<5;i++){Put(W-.5f,D-1.0f-i*.72f,3);ghost=true;Round(0,0,.1f+k*.98f,.1f+k*.98f+.22f,.33f,.33f,Ink(Black),Ink(Graphite),12);Round(0,0,.34f+k*.98f,.34f+k*.98f+.22f,.33f,.33f,Ink(Black),Ink(Graphite),12);Round(0,0,.58f+k*.98f,.58f+k*.98f+.22f,.33f,.33f,Ink(Black),Ink(Graphite),12);ghost=false;Solid(-.35f,.35f,0,2,-.35f,.35f);}
            Office(W-2.1f,3.6f,3,Use.Mender);Bank(W-1.8f,1.0f,1,3,Graphite);Person(5.95f,6.2f,ToDoor,TownPeople.Kind.Look,false);
        }
        private void HallFlats()
        {
            Hall(3,5,11,8);Lift(W*.5f-1.1f);Lift(W*.5f+1.1f);Back(W*.5f+2.6f,W-.4f);Box(0,length,.7f,1.9f,0,.28f,Cell(51),Ink(Silver));Office(2.6f,D*.55f,2,Use.Desk);Sofa(W-.7f,3.2f,3,2.2f,45);Sofa(W-3.6f,3.2f,2,2.2f,45);Table(W-2.15f,3.2f,.8f,.7f,11,false,0);
            Put(.03f,D-2.2f,2);Picture(0,1.6f,1);Picture(1.1f,1.6f,2);Green_(W-.5f,.6f,1.7f);Green_(.6f,.7f,1.5f);Person(W-.7f,3.2f,ToDoor,TownPeople.Kind.Text);
        }
        private void HallHome()
        {
            Hall(0,4,5,8);Lift(1.1f);
            // The bathroom beside the way in, with the doorway to the living room.
            float bx=2.6f;Wall(bx,bx+.06f,D-3.0f,D-.03f,1);Wall(bx,bx+2.0f,D-3.06f,D-3.0f,1);Wall(bx+3.0f,bx+3.4f,D-3.06f,D-3.0f,1);Wall(bx+3.4f,bx+3.46f,D-3.06f,D-.03f,1);Basin(bx+.75f,D-.32f,0);Put(bx+1.75f,D-.42f,0);Box(-.19f,.19f,0,.42f,-.2f,.32f,Ink(White));Box(-.22f,.22f,.42f,.85f,-.36f,-.2f,Ink(White));At(Use.Toilet,0,.72f);Put(bx+2.85f,D-.35f,0);Round(0,-.25f,.9f,2.1f,.012f,.012f,Ink(Silver),Ink(Silver),6);Round(0,-.08f,2.06f,2.1f,.03f,.11f,Ink(Silver),Ink(Silver),10);At(Use.Shower,0,.35f);
            // Kitchen on the right, bed at the street, sofa and television between.
            Put(W-.33f,D-2.3f,3);Counter(-1.3f,2.2f,-.3f,.3f,10,3,.88f,false);Round(.3f,0,.92f,1.16f,.012f,.012f,Ink(Silver),Ink(Silver),6);Front(1.1f,1.7f,.40f,.8f,.31f,Ink(Black));ghost=true;Box(-1.3f,2.2f,1.55f,2.25f,-.3f,.05f,Ink(White),1,true);ghost=false;At(Use.Sink,.3f,.72f);
            Put(W-.4f,D-4.3f,3);Box(-.4f,.4f,0,1.85f,-.35f,.33f,Ink(Silver));Box(.3f,.33f,.6f,1.5f,.33f,.36f,Ink(Graphite));At(Use.Fridge,0,.8f);
            Table(W-3.4f,D-2.6f,1.1f,.75f,11,false,2,LightWood);Bed(2.0f,1.7f,1,1.5f,Navy,Use.Bed);Wardrobe(4.6f,.35f,1,1.6f,Use.Wardrobe);
            Sofa(W-4.4f,3.4f,2,2.2f,Graphite);Put(W-.3f,3.4f,3);Box(-1.0f,1.0f,0,.42f,-.2f,.2f,Cell(6));Box(-.75f,.75f,.55f,1.4f,-.06f,-.02f,Ink(Black));Box(-.05f,.05f,.42f,.55f,-.06f,-.02f,Ink(Black));Front(-.72f,.72f,.58f,1.37f,-.018f,Of(42,1,2),1,1.2f);At(Use.Tv,0,1.4f);
            Put(.03f,4.2f,2);Picture(0,1.6f,3);Picture(-1.0f,1.6f,1);Green_(W-.5f,.6f,1.4f);
        }
        private void HallOfficetel()
        {
            Hall(2,5,11,8);float m=W*.5f;Lift(m);Lift(m+2.2f);Office(m-3.4f,D-3.2f,0,Use.Desk);Back(m+3.8f,W-.5f);Box(0,length*.5f,.7f,1.9f,0,.28f,Cell(51),Ink(Silver));
            // A small shop in the corner, open to the hall.
            float x=W-6.4f;Wall(x,x+.06f,1.0f,8.2f,4,1.1f);Gondola(x+1.6f,W-1.5f,5.4f,new[]{16,21},1.4f);Gondola(x+1.6f,W-1.5f,3.4f,new[]{17,18},1.4f);SideWall(false,2.0f,8.0f);Coolers(0,length,26);Put(x+1.9f,8.4f,0);Counter(-1.2f,1.4f,-.3f,.3f,10,11);Person(x+1.9f,9.1f,ToStreet,TownPeople.Kind.Idle,true);Put(x+1.9f,8.4f,0);At(Use.Checkout,.2f,.75f);
            Sofa(5.2f,3.2f,1,2.2f,Navy);Sofa(8.0f,5.2f,3,2.2f,Navy);Person(5.2f,3.2f,ToBack,TownPeople.Kind.Text);Green_(3.4f,.7f,1.7f);Green_(W-7.2f,.7f,1.7f);
        }
        private void HallFoodCourt()
        {
            Hall(1,5,4,8);float f=Free,z=D-2.6f;int n=3;float w=(W-f-.6f)/n;for(int i=0;i<n;i++){float x0=f+.3f+i*w;Serve(x0+.1f,x0+w-.3f,z,i==0?12:i==1?6:7,i==1?11:10,i==1?41:40,true);}
            Kiosk(f+1.2f,z-3.0f,0,Use.Kiosk);Kiosk(f+2.2f,z-3.0f,0,Use.Kiosk);Label(-.5f,2.0f,0,1.5f,22);Dining(f+3.6f,W-.8f,.9f,z-2.4f,11,Orange,true,.4f);Tray(W-.75f,z-1.6f,3);Green_(f+.4f,.6f,1.6f);
        }
        private void HallMetro()
        {
            Hall(2,1,1,8);const float x=3.6f;
            // The fence with its gates; behind it the stairs go up to the trains.
            float[] gates={3.0f,3.95f,4.9f,5.85f};void Fence(float z0,float z1){Put(x,(z0+z1)*.5f,2);float a=(z1-z0)*.5f;Solid(-a,a,0,1.2f,-.03f,.03f);ghost=true;Box(-a,a,1.06f,1.12f,-.03f,.03f,Ink(Steel));Box(-a,a,.1f,1.06f,-.006f,.006f,Ink(51));for(float q=-a;q<=a+.01f;q+=a*2/Math.Max(1,(int)(a*2/1.2f)))Box(q-.02f,q+.02f,0,1.1f,-.02f,.02f,Ink(Steel));ghost=false;}
            Fence(.05f,2.88f);Fence(5.97f,D-.05f);for(int i=0;i<4;i++){Put(x,gates[i],2);Box(-.12f,.12f,0,1.02f,-.7f,.7f,Ink(Silver),Ink(White));Front(-.09f,.09f,.9f,1.0f,.704f,Ink(i==3?Red:Green),1,1.7f);Box(-.1f,.1f,1.02f,1.05f,.25f,.6f,Ink(Navy));}
            for(int i=0;i<3;i++){float z=(gates[i]+gates[i+1])*.5f;Points.Add(new Point(i==2?Use.GateOut:Use.GateIn,new Vector3(i==2?x-1.0f:x+1.0f,0,z),i==2?Vector3.right:Vector3.left,i));}
            Hanging(x,4.4f,Tall-.5f,2.4f,36,2);for(int i=0;i<4;i++)Kiosk(8.5f+i*1.3f,D-.35f,0,Use.TicketMachine,i,Navy);Put(10.4f,D-.03f,0);Label(0,2.25f,.02f,2.6f,35);
            Office(W-2.4f,D-3.2f,3,Use.Desk);SideWall(false,1,8);Frame(1,3.4f,1.0f,2.5f,Cell(61),Silver,1.1f);Poster(4.6f,1.7f,1);Poster(5.7f,1.7f,3);
            Bank(12,5.2f,0,5,Steel);Bank(17,5.2f,0,5,Steel);Person(12,5.2f,ToStreet,TownPeople.Kind.Text);Person(14.6f,D-2.2f,ToStreet,TownPeople.Kind.Text);Hanging(W*.5f,2,Tall-.5f,2.2f,37);
        }
        private void HallPlatform()
        {
            Hall(2,1,1,8);float z=D-3.4f;ghost=true;
            // The track in its trough, the yellow blocks for the blind, and doors of glass along the edge.
            Put(W*.5f,z,0);float a=W*.5f;for(float x=-a;x<a-.01f;x+=1){Box(x,x+1,0,.012f,.55f,.85f,Ink(19));}Put(W*.5f,z,0);Panel2(-a,a,.0f,Tall,-3.35f,2);Front(-a,a,2.5f,Tall,.02f,Ink(Graphite));Front(-a,a,2.56f,2.72f,.024f,Ink(Navy),1,1.2f);
            ghost=false;for(float x=StairWide+.8f;x<W-2.5f;x+=3.6f){Put(x+1.8f,z,0);Solid(-1.8f,1.8f,0,2.5f,-.05f,.05f);ghost=true;foreach(float e in new[]{-1.8f,-.75f,.75f,1.74f})Box(e-.03f,e+.03f,0,2.5f,-.05f,.05f,Ink(Steel));Box(-1.8f,1.8f,2.4f,2.5f,-.05f,.05f,Ink(Steel));Box(-1.8f,-.75f,0,.9f,-.02f,.02f,Ink(Silver));Box(.75f,1.8f,0,.9f,-.02f,.02f,Ink(Silver));ghost=false;At(Use.Train,0,.9f,(int)x);}
            Solid(-30,30,0,2.4f,-.06f,.02f);for(int i=0;i<3;i++)Bank(6+i*6,z-4.6f,1,4,Steel);Person(6,z-4.6f,ToBack,TownPeople.Kind.Text);Person(13,z-1.3f,ToBack,TownPeople.Kind.Waiting);Person(18,z-1.5f,ToBack,TownPeople.Kind.Text);for(int i=0;i<2;i++)Hanging(8+i*8,z-2.4f,Tall-.55f,2.4f,9);
            SideWall(false,1,z-1);Frame(1,3.4f,1,2.5f,Cell(61),Silver,1.1f);Poster(5,1.7f,0);
        }
        private void HallChurch()
        {
            ambient=.5f;Hall(0,4,5,9);float m=W*.5f;for(int k=0;k<8;k++)foreach(int s in new[]{-1,1})
            {
                float z=4.2f+k*1.35f;Put(m+s*3.4f,z,1);Box(-2.3f,2.3f,.38f,.44f,-.2f,.22f,Cell(6));Box(-2.3f,2.3f,.44f,.95f,-.26f,-.2f,Cell(6));foreach(float e in new[]{-2.3f,2.24f})Box(e,e+.06f,0,.98f,-.28f,.24f,Cell(6));for(int i=0;i<5;i++)Points.Add(new Point(Use.Seat,P(-1.8f+i*.9f,0,0),out_,1));
            }
            foreach(var p in new[]{(m-3.4f,5.55f),(m+2.5f,8.25f),(m+4.3f,9.6f)})Person(p.Item1,p.Item2,ToBack,TownPeople.Kind.Sit);
            Put(m,D-2.0f,0);Box(-4.2f,4.2f,0,.22f,-1.9f,1.7f,Cell(0),Cell(6));Box(-.45f,.45f,.22f,1.3f,.2f,.7f,Cell(6));Box(-.55f,.55f,1.3f,1.36f,.1f,.75f,Cell(11));Box(-1.2f,1.2f,.22f,1.0f,-1.0f,-.4f,Ink(White),Cell(6));
            Back();ghost=true;Front(m-1.5f,m+1.5f,1.6f,Tall-.4f,.02f,Cell(6).Cut(0,0,.8f,1));Box(m-.09f,m+.09f,2.2f,Tall-.9f,.03f,.12f,Ink(Warm),1,true);Box(m-.75f,m+.75f,Tall-2.35f,Tall-2.17f,.03f,.12f,Ink(Warm),1,true);Front(m-.08f,m+.08f,2.2f,Tall-.9f,.125f,Ink(Warm),1,1.7f);Front(m-.74f,m+.74f,Tall-2.34f,Tall-2.18f,.125f,Ink(Warm),1,1.7f);
            foreach(bool side in new[]{true,false}){SideWall(side,0,D);for(int i=0;i<5;i++)for(int k=0;k<3;k++)Front(2.6f+i*3.4f,3.5f+i*3.4f,1.6f+k*1.1f,2.66f+k*1.1f,.02f,Ink(new[]{Red,19,Navy,DeepGreen,Orange,Cold}[(i*2+k+(side?0:1))%6]),1,1.35f);}ghost=false;
            Put(m+5.0f,D-4.4f,0);Box(-.75f,.75f,0,1.12f,-.35f,.15f,Ink(Black));Box(-.72f,.72f,.70f,.76f,.15f,.42f,Ink(White));ghost=true;for(int i=0;i<24;i++)if(i%7!=2&&i%7!=6)Box(-.69f+i*.058f,-.665f+i*.058f,.76f,.775f,.15f,.29f,Ink(Black));ghost=false;At(Use.Piano,0,.95f);
            Put(m+2.6f,1.0f,1);Box(-.25f,.25f,0,1.05f,-.2f,.2f,Cell(6));Front(-.12f,.12f,.98f,1.0f,.204f,Ink(Black));At(Use.Donate,0,.7f);for(int i=0;i<4;i++)foreach(float x in new[]{m-3.4f,m+3.4f})Pendant(x,4.5f+i*3.6f,4.0f,Gold);
        }
        private void HallSchool(bool campus)
        {
            Hall(campus?3:0,campus?5:4,4,8);float f=Free,m=W*.5f;
            // On the left of the middle the dining hall, on the right the library.
            float z=D-2.7f;Serve(f+.4f,m-2.2f,z,13,13,41);Kiosk(m-3.0f,3.0f,0,Use.Kiosk);Hanging(f+4.5f,z-.4f,Tall-.42f,2.2f,47);for(int k=0;k<3;k++)for(int i=0;i<3;i++){float x=f+1.6f+i*2.6f,t=1.5f+k*2.05f;Table(x,t,.95f,.75f,11,R()<.3f,2,campus?Navy:Green);if(R()<.35f)Pair(x,t,.685f);}Tray(m-2.4f,6.6f,3);
            Wall(m+2.2f,m+2.26f,.03f,2.0f,4);Wall(m+2.2f,m+2.26f,3.6f,D-.03f,4);Put(m+2.2f,2.8f,3);Label(0,2.4f,.02f,1.5f,48);float l=m+2.9f;Back(l,W-.2f);Spines(0,length,2.3f,6,.32f);SideWall(false,.6f,D-.6f);Spines(0,length,2.3f,6,.32f);
            for(int k=0;k<2;k++){foreach(int d in new[]{0,1}){Put((l+W-2)*.5f+.4f,9.6f-k*2.0f,d);Spines(-(W-2-l)*.5f+.4f,(W-2-l)*.5f-.4f,1.6f,4,.3f);}}
            for(int i=0;i<3;i++){float x=l+1.9f+i*2.7f;Table(x,2.6f,1.1f,.8f,11,false,2,LightWood);Table(x,4.7f,1.1f,.8f,11,false,2,LightWood);if(i!=1)Person(x-.76f,i==0?2.6f:4.7f,FromDoor,TownPeople.Kind.Sit);}
            Put(m,D-.03f,0);Poster(-.9f,1.7f,0);Poster(.3f,1.7f,2);Poster(1.4f,1.7f,3);Green_(m+1.7f,.6f);
        }
        private void Blackboard(float a0,float a1,float w,bool white){Box(a0,a1,.95f,2.35f,w,w+.04f,Ink(white?White:DeepGreen),Ink(MidWood));ghost=true;foreach(float y in new[]{.92f,2.35f})Box(a0-.03f,a1+.03f,y,y+.04f,w,w+.06f,Ink(LightWood));int ink=white?Navy:White;for(int r=0;r<4;r++){float y=2.1f-r*.25f,a=a0+.3f;for(int i=0;i<5&&a<a1-.7f;i++){float b=a+R(.15f,.5f);Front(a,b,y,y+.03f,w+.042f,Ink(ink),.9f);a=b+.12f;}}ghost=false;At(Use.Board,(a0+a1)*.5f,.75f);}
        private void HallClass()
        {
            Hall(0,4,4,8);float f=Free,w=(W-f)/3;for(int r=0;r<3;r++)
            {
                float x0=f+r*w,x1=x0+w;if(r>0){Wall(x0,x0+.06f,3.6f,D-.03f,4);}Wall(x0+1.3f,x1-1.4f,3.54f,3.6f,4);if(r==2)Wall(x1-.4f,x1-.02f,3.54f,3.6f,4);Put((x0+x1)*.5f,3.54f,0);Label(0,2.3f,.02f,1.6f,46);
                Back(x0+.5f,x1-.4f);Blackboard(.8f,length-.8f,0,false);if(r!=1)Person(x0+1.2f,D-1.2f,ToStreet,TownPeople.Kind.Idle,true);
                for(int i=0;i<3;i++)for(int k=0;k<3;k++){float x=x0+1.6f+i*(w-3.0f)/2,z=D-3.1f-k*1.5f;Put(x,z,0);Box(-.33f,.33f,.68f,.72f,-.23f,.23f,Cell(11),1,true);foreach(int s in new[]{-1,1})Box(s*.3f-.015f,s*.3f+.015f,0,.68f,-.2f,.2f,Ink(Steel));Put(x,z-.55f,2);Chair(0,0,-1,LightWood,Steel);if((i+k+r)%3==0)Person(x,z-.55f,ToBack,TownPeople.Kind.Sit);}
            }
            // Fix lockers along the passage.
            Put(W*.5f,.03f,1);
        }
        private void HallLecture()
        {
            Hall(0,5,4,8);float f=Free;Back(f+2,W-2);Blackboard(1,length*.48f,0,true);Frame(length*.52f,length-1,.9f,Tall-.4f,Cell(42),White,1.3f);Put(W*.5f,D-2.0f,0);Box(-.6f,.6f,0,1.1f,-.3f,.3f,Cell(6));Person(W*.5f+1.2f,D-1.6f,ToStreet,TownPeople.Kind.Idle,true);
            for(int k=0;k<5;k++)for(int b=0;b<3;b++){float w=(W-f-3.6f)/3,x=f+1.2f+b*(w+.8f)+w*.5f-.4f,z=D-4.6f-k*1.75f;Put(x,z,0);Box(-w*.5f,w*.5f,.68f,.72f,-.25f,.25f,Cell(11),1,true);Box(-w*.5f,w*.5f,.1f,.68f,-.25f,-.22f,Cell(6));int n=(int)(w/.75f);for(int i=0;i<n;i++){float a=(i-(n-1)*.5f)*.75f;Put(x+a,z-.6f,2);Chair(0,0,-1,Navy,Graphite);if(R()<.3f)Person(x+a,z-.6f,ToBack,TownPeople.Kind.Sit);}}
        }
        // Burger, chips, a drink or ice cream out of flat colours, on the board above the counter.
        private void Meal(int kind,float x)
        {
            void Flat(float at,float half,float y0,float y1,int ink)=>Front(at-half,at+half,y0,y1,-.19f,Ink(ink),1,1.25f);
            switch(kind)
            {
                case 1:Flat(x,.13f,2.38f,2.60f,Gold);for(int k=0;k<6;k++)Flat(x-.11f+k*.044f,.015f,2.60f,2.71f+k*5%3*.035f,Cream);break;
                case 2:for(int k=0;k<6;k++)Flat(x,.085f+k*.008f,2.38f+k*.05f,2.43f+k*.05f,White);Flat(x,.145f,2.68f,2.71f,Steel);Flat(x+.03f,.010f,2.71f,2.84f,White);break;
                case 3:for(int k=0;k<5;k++)Flat(x,.02f+k*.018f,2.38f+k*.045f,2.425f+k*.045f,MidWood);for(int k=0;k<4;k++)Flat(x,.115f-k*.026f,2.605f+k*.055f,2.66f+k*.055f,White);break;
                default:Flat(x,.21f,2.40f,2.46f,LightWood);Flat(x,.225f,2.46f,2.52f,DarkWood);Flat(x,.24f,2.52f,2.55f,Gold);Flat(x,.25f,2.55f,2.59f,Green);for(int k=0;k<4;k++)Flat(x,.225f-k*k*.017f,2.59f+k*.05f,2.64f+k*.05f,LightWood);break;
            }
        }
        private void HallBurger()
        {
            Hall(3,10,12,8);float f=Free,z=D-3.2f;Serve(f+.2f,W-.4f,z,12,10,-1);Put((f+.2f+W-.4f)*.5f,z,0);float a=(W-.4f-(f+.2f))*.5f;ghost=true;
            Box(-a+.04f,a-.04f,2.92f,3.02f,-.21f,-.18f,Ink(Red));for(float b=-a+.14f;b+1.35f<a;b+=1.48f){int k=(int)Math.Floor((b+a)/1.48f);Front(b,b+1.36f,2.30f,2.90f,-.20f,Ink(k%2==0?Red:Graphite),1,1.05f);Meal(k%4,b+.38f);for(int r=0;r<4;r++)Front(b+.76f,b+1.26f,2.76f-r*.11f,2.80f-r*.11f,-.19f,Ink(r==0?Warm:White),1,1.25f);}ghost=false;
            for(int i=0;i<3;i++)Kiosk(f+1.0f+i*.95f,z-3.0f,0,Use.Kiosk,i,Red);Label(-.95f,2.0f,0,1.6f,22);Person(f+4.4f,z-1.3f,ToBack,TownPeople.Kind.Waiting);
            Dining(W*.5f+1.4f,W-.5f,.8f,z-1.9f,10,Red,true,.4f);Tray(W-.7f,z-1.5f,3);Put(W-.03f,3.2f,3);Poster(-.6f,1.75f,0);Poster(.6f,1.75f,3);Green_(f+.2f,.6f);
        }
        private void HallBurgerUp()
        {
            Hall(3,10,12,8);float f=Free;Dining(f+.5f,W-.5f,1.0f,D-1.3f,10,Red,true,.3f);Tray(1.0f,D-.6f,0);Put(W-.03f,D*.5f,3);Poster(-1.2f,1.7f,1);Poster(0,1.7f,0);Poster(1.2f,1.7f,3);Back(3,W-1);Box(1,length-1,2.1f,2.16f,.02f,.06f,Ink(Red),Ink(Red));Green_(W-.5f,.6f);
        }
        private void HallCoffee()
        {
            ambient=.34f;Hall(0,14,6,9);float f=Free,z=D-2.9f,x0=f+.4f,x1=W-.5f;Put((x0+x1)*.5f,z,0);float a=(x1-x0)*.5f;Counter(-a,a,-.35f,.35f,6,11,1.02f);Box(a-2.7f,a-1.5f,1.06f,1.42f,-.28f,.3f,Ink(Graphite));Front(a-2.67f,a-1.53f,1.09f,1.39f,.303f,Cell(39).Cut(0,.25f,1,.75f),1,1.15f);
            Back(x0,x1);Counter(0,length,.02f,.6f,12,11,.92f,false);Box(length*.2f,length*.2f+.8f,.96f,1.42f,.08f,.5f,Cell(46).Cut(.03f,.24f,.97f,.97f),Ink(Silver));for(int i=0;i<10;i++)Round(length*.45f+i%5*.1f,.22f+i/5*.12f,.96f,1.08f+i%3*.05f,.035f,.04f,Ink(White),Ink(Cream),7);Frame(length*.3f,length*.3f+1.6f,1.8f,2.7f,Cell(40),DarkWood,1.05f);Frame(length*.3f+1.7f,length*.3f+3.3f,1.8f,2.7f,Cell(40),DarkWood,1.05f);
            Person((x0+x1)*.5f-1.2f,z+.9f,ToStreet,TownPeople.Kind.Waiting,true);Put((x0+x1)*.5f,z,0);At(Use.Pickup,a-.8f,.85f);Label(a-.8f,1.75f,.3f,1.2f,23);foreach(float s in new[]{a-1.35f,a-.25f})Box(s-.012f,s+.012f,1.04f,1.68f,.28f,.3f,Ink(Steel));Kiosk(x0+.6f,z-2.2f,2,Use.Kiosk,0,Black);
            Dining(W*.5f+.9f,W-.4f,.8f,z-1.6f,11,DarkWood,false,.45f);Sofa(f+1.4f,2.4f,1,1.6f,MidWood);for(int i=0;i<4;i++)Pendant(f+1+i*(W-f-2)/3,z-.1f,2.25f,Black);Tray(W-.7f,z-1.1f,3);Green_(f+.2f,.6f,1.5f);
        }
        private void HallCoffeeUp()
        {
            ambient=.36f;Hall(0,14,7,9);float f=Free;for(int i=0;i<2;i++){float z=3+i*4.2f;Sofa(f+1.0f,z,2,1.6f,DeepGreen);Table(f+2.0f,z,.6f,.6f,11,false,0);Sofa(f+3.0f,z,3,1.6f,DeepGreen);}Person(f+1.08f,3,FromDoor,TownPeople.Kind.Text);Dining(f+4.4f,W-.4f,1.0f,D-1.4f,11,DarkWood,false,.35f);Tray(1.0f,D-.6f,0);Back(3,W-1);for(int i=0;i<3;i++)Picture(1.2f+i*1.3f,1.7f,1+i);for(int i=0;i<3;i++)Pendant(f+2+i*2.6f,D*.5f,2.2f,Gold);Green_(W-.5f,.6f,1.6f);
        }
        private void HallKitchen()
        {
            ambient=.36f;Hall(2,7,14,9);float z=D-2.8f;Serve(1.0f,W-1,z,6,11,41);Dining(.6f,W*.5f-1.0f,.9f,z-1.7f,6,DarkWood,true,.4f);Dining(W*.5f+1.0f,W-.6f,.9f,z-1.7f,6,DarkWood,true,.4f);for(int i=0;i<4;i++)Pendant(2+i*(W-4)/3,4,2.2f,Black);Put(.03f,4,2);Picture(-.6f,1.7f,1);Picture(.6f,1.7f,2);Put(W-.03f,4,3);Picture(-.6f,1.7f,3);Picture(.6f,1.7f,1);Tray(.75f,z-1.0f,2);Green_(W-.5f,.55f,1.5f);
        }
        private void HallBooks()
        {
            ambient=.36f;Hall(0,5,5,9);float f=Free,z=D-2.7f;Put(W-2.6f,z,0);Counter(-1.9f,2.0f,-.3f,.3f,6,11,1.0f);Person(W-3.4f,z+.8f,ToStreet,TownPeople.Kind.Idle,true);Put(W-2.6f,z,0);At(Use.Checkout,-.8f,.8f);At(Use.Pickup,1.2f,.8f);Label(1.2f,1.7f,.2f,1.1f,23);Back(W-4.6f,W-.4f);Frame(.2f,1.8f,1.7f,2.6f,Cell(40),DarkWood,1.05f);Box(2.2f,3.0f,.96f,1.4f,.05f,.45f,Cell(46).Cut(.03f,.24f,.97f,.97f),Ink(Silver));Counter(0,length,.02f,.5f,12,11,.92f,false);
            Back(f,W-5.2f);Spines(0,length,2.5f,7,.32f);SideWall(false,1.0f,D-4.6f);Spines(0,length,2.5f,7,.32f);for(int k=0;k<2;k++)Pile(f+1.0f,W-2.2f,3.8f+k*2.5f);Person(f+2,5.6f,ToBack,TownPeople.Kind.Look);for(int i=0;i<3;i++)Pendant(f+1+i*2.6f,4.6f,2.3f,DeepGreen);Green_(f+.2f,.6f);
        }
        private void HallBooksUp()
        {
            ambient=.38f;Hall(0,5,5,9);float f=Free;Back(f,W-.3f);Spines(0,length,2.4f,7,.32f);SideWall(false,.8f,D-.8f);Spines(0,length,2.4f,7,.32f);for(int k=0;k<2;k++)foreach(int d in new[]{0,1}){Put(f+3.6f,D-2.6f-k*2.1f,d);Spines(-2.4f,2.4f,1.5f,4,.3f);}Dining(f+.4f,W-1.0f,.9f,D-6.0f,11,DarkWood,false,.45f);Tray(1.0f,D-.6f,0);Kiosk(f+.5f,D*.5f,2,Use.Kiosk);
        }
        private void HallFashion()
        {
            Hall(3,4,14,9);float f=Free;for(int k=0;k<3;k++){Put(f+2.6f,3.2f+k*2.2f,0);Rail(-2.1f,2.1f,1.45f,0,k%2==0?56:57,.95f);}SideWall(false,1,D-1);Rail(0,length*.48f,1.6f,.28f,57,1);Rail(length*.5f,length,1.6f,.28f,56,1);
            Put(W-3.1f,3.0f,0);for(int i=0;i<3;i++){Round(-1+i*.95f,0,0,.12f,.3f,.3f,Ink(White),Ink(White),14);ghost=true;Card(-1+i*.95f,0,.88f,.02f,1.80f,0,Cell(58).Cut(i%2*.5f,0,i%2*.5f+.5f,1));ghost=false;}
            Put(f+2.6f,D-2.0f,0);Counter(-1.8f,1.8f,-.3f,.3f,14,11);Person(f+2.6f,D-1.2f,ToStreet,TownPeople.Kind.Idle,true);Put(f+2.6f,D-2.0f,0);At(Use.Checkout,.3f,.8f);Person(W-2.0f,7,ToBack,TownPeople.Kind.Look);Pile2(W-3.6f,6.0f);
        }
        private void Pile2(float x,float z){Put(x,z,0);Box(-.8f,.8f,0,.8f,-.45f,.45f,Cell(11));Racks(-.8f,.8f,.45f,28);ghost=true;for(int i=0;i<4;i++)for(int k=0;k<2;k++)for(int s=0;s<4;s++)Box(-.74f+i*.39f,-.41f+i*.39f,.8f+s*.05f,.845f+s*.05f,-.4f+k*.42f,-.06f+k*.42f,Ink((i*5+k*3+s*7+16)%40));ghost=false;}
        private void HallFashionUp()
        {
            Hall(0,4,14,9);float f=Free;for(int i=0;i<3;i++)
            {
                float x=W-.8f-i*1.35f;Wall(x-.7f,x-.64f,D-1.5f,D-.03f,6,2.2f);Put(x,D-1.5f,0);ghost=true;Front(-.62f,-.1f,.1f,2.1f,0,Cell(59));Box(-.66f,.66f,2.1f,2.13f,-.01f,.01f,Ink(Steel));ghost=false;Put(x,D-.05f,0);Front(-.35f,.35f,.4f,1.9f,.01f,Ink(35),1,.9f);Points.Add(new Point(Use.Fitting,new Vector3(x+.1f,0,D-1.0f),Vector3.forward,i));
            }
            Put(W-.03f,4,3);Shelves(-2.6f,2.6f,1.9f,6,.34f,new[]{(30,.26f,.16f),(31,.24f,.2f)});for(int k=0;k<3;k++){Put(f+3.4f,2.6f+k*2.3f,0);Rail(-2.4f,2.4f,1.45f,0,k%2==0?57:56,.95f);}Sofa(f+1.6f,D-1.0f,0,1.6f,Graphite);Person(f+3,D-4.0f,ToStreet,TownPeople.Kind.Look);
        }
        private void HallKorean()
        {
            ambient=.38f;Hall(0,5,6,9);float z=D-2.8f;Serve(1.0f,W-1,z,6,11,41);Dining(.5f,W*.5f-1.0f,.9f,z-1.7f,6,MidWood,true,.45f);Dining(W*.5f+1.0f,W-.5f,.9f,z-1.7f,6,MidWood,true,.45f);foreach(bool s in new[]{true,false}){SideWall(s,1,z);ghost=true;for(int i=0;i<4;i++){Front(.3f+i*2.0f,1.7f+i*2.0f,1.0f,2.4f,.01f,Ink(Cream),1,1.15f);for(int k=0;k<5;k++){Box(.3f+i*2.0f+k*.34f,.33f+i*2.0f+k*.34f,1.0f,2.4f,.01f,.03f,Ink(DarkWood));Box(.3f+i*2.0f,1.7f+i*2.0f,1.0f+k*.34f,1.03f+k*.34f,.01f,.03f,Ink(DarkWood));}}ghost=false;}
            for(int i=0;i<4;i++)Pendant(2+i*(W-4)/3,3.6f,2.2f,Cream);Tray(.75f,z-1.0f,2);
        }
        private void HallRoof()
        {
            // Open to the sky: a deck with a wall of glass around it.
            ambient=1.0f;ghost=true;void Deck(float x0,float x1,float z0,float z1)=>Panel(new Vector3(x0,.01f,z0),Vector3.right,Vector3.forward,x1-x0,z1-z0,Vector3.up,0,1.2f);Deck(StairWide,W,0,D);Deck(0,StairWide,0,StairFrom);Deck(0,StairWide,StairEnd,D);ghost=false;
            float f=Free;foreach(int s in new[]{0,1,2,3}){bool x=s<2;Put(x?W*.5f:s==2?.1f:W-.1f,x?s==0?.1f:D-.1f:D*.5f,x?0:2);float a=(x?W:D)*.5f-.1f;Solid(-a,a,0,1.2f,-.04f,.04f);ghost=true;Box(-a,a,1.08f,1.13f,-.03f,.03f,Ink(DarkWood));for(float q=-a;q<=a+.01f;q+=a/4)Box(q-.02f,q+.02f,0,1.08f,-.02f,.02f,Ink(Graphite));foreach(float y in new[]{.3f,.55f,.8f})Box(-a,a,y,y+.015f,-.008f,.008f,Ink(Steel));ghost=false;}
            Dining(f+.4f,W-.6f,1.2f,D-1.2f,11,White,false,.4f);for(int i=0;i<4;i++)Green_(i<2?f:W-.55f,i%2==0?.7f:D-.7f,1.3f);
        }
    }
}
