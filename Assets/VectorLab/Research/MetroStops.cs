using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What makes one stop of the underground different from the next: its colours and tiles, its pillars, the picture along its
    // walls, its lamps, and in the street the roof over its stairs and the little square beside them. How its platforms lie is said in MetroLine.
    // 0 the centre, 1 the park, 2 the market, 3 the forest, 4 the stars, 5 the university, 6 the great station, 7 the city hall, 8 the palace, 9 the ginkgo trees, 10 the national university, 11 the airport.
    public sealed partial class ShopRooms
    {
        private readonly struct Look
        {
            // Pictures of Goods.png for the floor, the walls and the ceiling of the platform, and the colour the stop is known by.
            public readonly int Floor,Wall,Ceiling,Accent,Seat,Light;public readonly bool Warm;public readonly float Bright;public Look(int floor,int wall,int ceiling,int accent,int seat,int light,bool warm,float bright){Floor=floor;Wall=wall;Ceiling=ceiling;Accent=accent;Seat=seat;Light=light;Warm=warm;Bright=bright;}
        }
        private static readonly Look[] looks={new Look(1,7,8,26,Steel,0,false,.62f),new Look(3,4,8,Green,Steel,1,false,.66f),new Look(3,14,8,Orange,Red,0,true,.60f),new Look(0,11,10,DeepGreen,Steel,2,true,.58f),new Look(2,9,12,30,Navy,3,false,.50f),new Look(1,5,10,DarkRed,Steel,4,true,.66f),
            new Look(1,13,10,Sky,Navy,4,false,.74f),new Look(3,59,12,Gold,Steel,1,true,.60f),new Look(2,5,6,DarkRed,Red,2,true,.56f),new Look(11,4,10,Yellow,Steel,3,true,.70f),new Look(2,15,9,Purple,Navy,3,false,.60f),new Look(1,13,8,Teal,Navy,1,false,.80f)};
        private const int DarkRed=14,Sky=25,Teal=24,Purple=30,Mint=33,Yellow=18,PaintGreen=21;
        // For the halls of a station, whose sign is the number of the stop.
        private Look Stop_=>looks[sign%looks.Length];
        public static string StationLook(int stop){var l=looks[stop%looks.Length];return $"{l.Floor} {l.Wall} {l.Ceiling} {l.Accent} {l.Light}";}

        // A round face that looks out of the frame.
        private void Disc_(float a,float y,float w,float r,int ink,float glow=-1,int sides=16)
        {
            for(int i=0;i<sides;i++){double t0=2*Math.PI*i/sides,t1=2*Math.PI*(i+1)/sides;Vector3 b=P(a+(float)Math.Cos(t0)*r,y+(float)Math.Sin(t0)*r,w),c=P(a+(float)Math.Cos(t1)*r,y+(float)Math.Sin(t1)*r,w);Face(P(a,y,w),b,(b+c)*.5f,c,out_,Ink(ink),1,glow);}
        }
        // The picture of the stop along a wall, between two places in the frame that is set. The dice of the hall stay as they are.
        private void Mural(float a0,float a1,float y0,float y1)
        {
            uint kept=state;bool was=ghost;ghost=true;int stop=sign%looks.Length;float h=y1-y0,l=a1-a0;state=unchecked((uint)(stop+3)*2654435761u+(uint)(int)(l*100));for(int i=0;i<4;i++)R();
            Box(a0-.05f,a1+.05f,y0-.05f,y1+.05f,0,.03f,Ink(stop==3||stop==8?DarkWood:stop==5?MidWood:Graphite));int back=stop==0?Navy:stop==1?Mint:stop==2?Cream:stop==3?DeepGreen:stop==4||stop==10?Black:stop==11?Sky:stop==6?Navy:stop==7?Sky:stop==8?Navy:Cream;for(float a=a0;a<a1-.01f;a+=1.5f)Front(a,Math.Min(a1,a+1.5f),y0,y1,.034f,Ink(back));
            switch(stop)
            {
                case 0:
                    // The towers of the centre at night.
                    for(float a=a0+.04f;a<a1-.3f;)
                    {
                        float wide=Math.Min(R(.3f,.75f),a1-.04f-a),high=h*R(.3f,.86f);Front(a,a+wide,y0,y0+high,.040f,Ink(N(3)==0?37:N(2)==0?36:27),1.1f);
                        for(float y=y0+.10f;y<y0+high-.08f;y+=.15f)for(float x=a+.06f;x<a+wide-.08f;x+=.13f)if(R()<.45f)Front(x,x+.06f,y,y+.07f,.045f,Ink(Warm),1,1.5f);a+=wide+R(.02f,.12f);
                    }
                    break;
                case 1:
                    // Hills under a low sun, with flowers before them.
                    Disc_(a0+l*.7f,y0+h*.68f,.038f,h*.17f,18,1.35f,20);foreach(int row in new[]{0,1})for(float a=a0;a<a1-.01f;a+=.25f){float b=Math.Min(a1,a+.25f),top=y0+h*((row==0?.42f:.26f)+(row==0?.12f:.07f)*(float)Math.Sin(a*(row==0?.9:1.6)+row*2));Front(a,b,y0,top,.042f+row*.004f,Ink(row==0?20:Green));}
                    for(float a=a0+.15f;a<a1-.12f;a+=R(.18f,.42f)){float y=y0+h*R(.06f,.20f);Disc_(a,y,.052f,.055f,new[]{Red,18,White,31}[N(4)],-1,8);Disc_(a,y,.056f,.02f,19,-1,6);}
                    break;
                case 2:
                    // Signs of the stalls, one beside the other.
                    int k=0;for(float a=a0+.05f;a+.75f<a1;a+=.82f,k++){Front(a,a+.76f,y0+.05f,y0+h*.62f,.040f,Cell(new[]{32,33,34,38,39,16}[k%6]),1.1f);Front(a,a+.76f,y0+h*.66f,y1-.05f,.040f,Ink(new[]{Red,Orange,DeepGreen,18}[k%4]),1.1f);for(int i=0;i<3;i++)Front(a+.12f+i*.18f,a+.24f+i*.18f,y0+h*.75f,y1-h*.14f,.045f,Ink(Cream),1,1.2f);}
                    break;
                case 3:
                    // Trunks in rows, and leaves over them.
                    for(float a=a0+.1f;a<a1-.2f;a+=R(.22f,.6f)){float t=R(.05f,.12f);Front(a,a+t,y0,y1,.038f+R(0,.006f),Ink(N(3)==0?LightWood:N(2)==0?DarkWood:MidWood),R(.7f,1.1f));}
                    for(float a=a0;a<a1-.01f;a+=1.2f){float b=Math.Min(a1,a+1.2f),e=Math.Min(1,h*.42f/1.2f);Front(a,b,y1-h*.42f,y1,.048f,Cell(34).Cut(0,0,(b-a)/1.2f,e));Front(a,b,y0,y0+h*.12f,.048f,Cell(34).Cut(0,0,(b-a)/1.2f,h*.12f/1.2f),.8f);}
                    break;
                case 4:
                    // Planets, and the sky full of stars.
                    for(int i=0;i<(int)(l*h*9);i++){float s=R(.008f,.02f),a=R(a0+.05f,a1-.05f),y=R(y0+.05f,y1-.05f);Front(a-s,a+s,y-s,y+s,.038f,Ink(N(4)==0?Warm:Cold),1,1.9f);}
                    k=0;for(float a=a0+1.0f;a<a1-.8f;a+=R(1.7f,2.6f),k++){float r=Math.Min(h*.34f,R(.14f,.42f)),y=y0+h*R(.4f,.6f);int ink=new[]{Orange,Sky,Purple,Gold,Teal}[k%5];if(k%3==0){Front(a-r*1.7f,a+r*1.7f,y-.022f,y+.022f,.042f,Ink(Cream),1,1.1f);}Disc_(a,y,.046f,r,ink,1.0f,20);Disc_(a-r*.25f,y+r*.25f,.050f,r*.4f,ink,1.4f,14);}
                    break;
                case 6:
                    // Rails that run together at the horizon, and a fast train with its lights on.
                    for(int i=0;i<9;i++){float y=y0+h*(.10f+i*i*.0095f),b=.012f+.004f*(9-i);Front(a0,a1,y,y+b,.040f,Ink(i%2==0?Sky:Steel),1,1.0f);}
                    for(float a=a0+.4f;a+4.2f<a1;a+=5.6f){Front(a+.9f,a+4.2f,y0+h*.30f,y0+h*.62f,.046f,Ink(White),1.1f);for(int i=0;i<6;i++)Front(a+i*.15f,a+(i+1)*.15f,y0+h*.30f,y0+h*(.36f+i*.043f),.046f,Ink(White),1.1f);Front(a+.9f,a+4.2f,y0+h*.36f,y0+h*.41f,.050f,Ink(Sky),1,1.2f);for(float q=a+1.1f;q<a+4;q+=.32f)Front(q,q+.22f,y0+h*.47f,y0+h*.56f,.050f,Ink(Warm),1,1.6f);}
                    for(float a=a0+.2f;a<a1-.3f;a+=R(.5f,1.1f))Disc_(a,y0+h*R(.76f,.94f),.040f,.018f,Cold,1.8f,6);
                    break;
                case 7:
                    // A crowd in the colours of the summer, under a wave of glass.
                    for(float a=a0;a<a1-.01f;a+=.2f){float b=Math.Min(a1,a+.2f),wave=.62f+.16f*(float)Math.Sin(a*.8f)+.05f*(float)Math.Sin(a*2.1f);Front(a,b,y0+h*(wave-.16f),y0+h*wave,.040f,Ink(((int)(a/.2f)&1)==0?Teal:Mint),1.1f);}
                    for(float a=a0+.12f;a<a1-.12f;a+=R(.14f,.24f)){int ink=new[]{Red,Yellow,White,Orange,Navy,Gold}[N(6)];float top=y0+h*R(.26f,.38f);Front(a-.055f,a+.055f,y0,top,.046f,Ink(ink),1.05f);Disc_(a,top+.05f,.048f,.045f,Cream,-1,8);}
                    break;
                case 8:
                    // The sun, the moon and the five peaks, as they stand behind the throne.
                    for(float w=a0;w<a1-3;w+=5.2f)
                    {
                        float m=Math.Min(w+2.6f,a1-2.6f),s=Math.Min(2.5f,(a1-a0)*.5f);Disc_(m+s*.66f,y0+h*.80f,.040f,h*.11f,Red,1.3f,18);Disc_(m-s*.66f,y0+h*.80f,.040f,h*.11f,White,1.4f,18);
                        foreach(var (x,top,half) in new[]{(-.80f,.50f,.34f),(.80f,.50f,.34f),(-.42f,.66f,.36f),(.42f,.66f,.36f),(0f,.90f,.40f)}){const int cuts=9;for(int i=0;i<cuts;i++){float u0=(float)i/cuts,u1=(i+1f)/cuts,r=half*s*(1-u1*u1)*.92f+.05f;Front(m+x*s-r,m+x*s+r,y0+h*(.16f+(top-.16f)*u0),y0+h*(.16f+(top-.16f)*u1),.042f+(1-top)*.012f+i*.0009f,Ink(i>6?Teal:i%2==0?DeepGreen:PaintGreen),1.05f);}}
                        for(float a=m-2.6f;a<m+2.5f;a+=.26f)if(a>a0&&a+.26f<a1){Front(a,a+.26f,y0,y0+h*.13f,.060f,Ink(((int)Math.Round((a-m)/.26f)&1)==0?Sky:White),1.05f);}
                    }
                    break;
                case 11:
                    // Aircraft over the clouds, each with the line it draws.
                    for(float a=a0+.4f;a<a1-.4f;a+=R(.45f,.9f)){float y=y0+h*R(.05f,.22f),s=Math.Min(R(.14f,.30f),h*.16f);foreach(var (q,big) in new[]{(-1f,.7f),(0f,1f),(1f,.75f)})if(a+q*s-s*big>a0&&a+q*s+s*big<a1)Disc_(a+q*s,y,.040f+big*.004f,s*big,White,1.15f,14);}
                    for(float a=a0+1.7f;a<a1-1.2f;a+=3.1f)
                    {
                        float y=y0+h*R(.52f,.78f),s=.62f;Front(Math.Max(a0+.05f,a-s*2.6f),a-s*.8f,y-.018f,y+.018f,.044f,Ink(White),1,1.3f);
                        Front(a-s*.8f,a+s*.55f,y-.06f,y+.07f,.050f,Ink(White),1.2f);Disc_(a+s*.55f,y+.005f,.050f,.065f,White,1.2f,12);Front(a-s*.8f,a-s*.58f,y+.05f,y+.26f,.052f,Ink(Teal),1.1f);Front(a-s*.14f,a+s*.18f,y-.22f,y-.02f,.056f,Ink(Silver),1.05f);for(float q=a-s*.5f;q<a+s*.42f;q+=.085f)Front(q,q+.04f,y+.005f,y+.04f,.054f,Ink(Navy));
                    }
                    break;
                case 9:
                    // Ginkgo leaves on the wind.
                    for(int i=0;i<(int)(l*h*3.2f);i++){float r=R(.07f,.17f),a=R(a0+.25f,a1-.25f),y=R(y0+.2f,y1-.25f);double t=R(0,6.28f);int ink=N(5)==0?PaintGreen:N(3)==0?Orange:Yellow;const int parts=5;for(int q=0;q<parts;q++){double c0=t+(q-2.5)*.42,c1=c0+.40;var b=P(a+(float)Math.Cos(c0)*r,y+(float)Math.Sin(c0)*r,.040f+i*.00005f);var c=P(a+(float)Math.Cos(c1)*r,y+(float)Math.Sin(c1)*r,.040f+i*.00005f);var o_=P(a,y,.040f+i*.00005f);Face(o_,b,(b+c)*.5f,c,out_,Ink(ink),1.05f);}var s0=P(a,y,.0405f+i*.00005f);var d=along*(float)Math.Cos(t)+Vector3.up*(float)Math.Sin(t);var e=Vector3.up*(float)Math.Cos(t)-along*(float)Math.Sin(t);Face(s0-d*r*.7f-e*.006f,s0-e*.006f,s0+e*.006f,s0-d*r*.7f+e*.006f,out_,Ink(Orange),1);}
                    break;
                case 10:
                    // Curves and circles from a blackboard.
                    for(float a=a0+.2f;a<a1-.2f;a+=.9f)Front(a,a+.012f,y0+.06f,y1-.06f,.038f,Ink(Graphite),1);for(float y=y0+.2f;y<y1-.1f;y+=.3f)Front(a0+.05f,a1-.05f,y,y+.010f,.038f,Ink(Graphite),1);
                    foreach(int k_ in new[]{0,1,2})for(float a=a0+.05f;a<a1-.06f;a+=.06f){float y=y0+h*(.5f+(.30f-.07f*k_)*(float)Math.Sin(a*(1.1f+k_*.7f)+k_*1.4f));Front(a,a+.06f,y-.016f,y+.016f,.042f+k_*.003f,Ink(new[]{Purple,Yellow,Teal}[k_]),1,1.5f);}
                    for(float a=a0+1.6f;a<a1-1;a+=3.4f){for(int i=0;i<28;i++){double t0=2*Math.PI*i/28,t1=t0+.19;Vector3 Q(double t,float r)=>P(a+(float)Math.Cos(t)*r,y0+h*.5f+(float)Math.Sin(t)*r,.053f);Face(Q(t0,h*.36f),Q(t0,h*.385f),Q(t1,h*.385f),Q(t1,h*.36f),out_,Ink(White),1,1.3f);}}
                    break;
                default:
                    // Shelves of the library.
                    for(float a=a0+.06f;a<a1-.4f;a+=1.3f){float b=Math.Min(a1-.06f,a+1.2f);Front(a,b,y0+.05f,y1-.05f,.040f,Cell(((int)((a-a0)/1.3f)&1)==0?24:25).Cut(0,0,(b-a)/1.2f,Math.Min(1,(h-.1f)/1.2f)),1.1f);if(b+.09f<a1)Front(b,b+.10f,y0,y1,.046f,Ink(MidWood));}
                    break;
            }
            ghost=was;state=kept;
        }
        // A pillar in the manner of the stop.
        private void Pillar(float x,float z,int first)
        {
            int stop=sign%looks.Length;if(stop==0){Tiled(x,z,first,7,27);return;}if(stop==2){Tiled(x,z,first,14,Red);return;}
            Put(x,z,0);Solid(-.4f,.4f,0,Tall,-.4f,.4f);bool was=ghost;ghost=true;
            void Trunk(float y0,float y1,float r0,float r1,int ink,int sides=14)=>Round(0,0,y0,y1,r0,r1,Ink(ink),Ink(ink),sides);
            switch(stop)
            {
                case 1:Trunk(0,.42f,.40f,.40f,White);Trunk(.42f,Tall,.26f,.26f,Cream);for(int i=0;i<4;i++){Put(x,z,i);Front(-.20f,.20f,.5f,2.5f,.275f,Cell(34).Cut(.1f,0,.45f,1));}Put(x,z,0);Trunk(2.62f,2.86f,.29f,.29f,Green);break;
                case 3:
                    // A trunk with four boughs that bear the ceiling.
                    Trunk(0,.10f,.40f,.38f,Graphite);Trunk(.10f,Tall-1.1f,.24f,.20f,MidWood);for(int i=0;i<4;i++){Put(x,z,i);var a=P(0,Tall-1.25f,.12f);var b=P(0,Tall-.02f,1.15f);var s=along*.07f;var u=Vector3.up*.16f;Face(a-s-u,a-s,b-s,b-s-u,along*-1,Ink(MidWood),1);Face(a+s-u,b+s-u,b+s,a+s,along,Ink(MidWood),1);Face(a-s-u,b-s-u,b+s-u,a+s-u,(out_-Vector3.up).normalized,Ink(LightWood),1);}Put(x,z,0);Trunk(Tall-1.1f,Tall,.20f,.14f,MidWood);break;
                case 4:Trunk(0,.16f,.40f,.40f,Graphite);Trunk(.16f,Tall,.30f,.30f,Black);foreach(float y in new[]{.7f,1.5f,2.3f,3.1f})Round(0,0,y,y+.05f,.315f,.315f,Ink(Purple),Ink(Black),16,1,1.6f);break;
                case 6:
                    // Two tubes of steel with a line of light between them.
                    foreach(float s in new[]{-.17f,.17f}){Round(s,0,0,Tall,.13f,.13f,Ink(Steel),Ink(Steel),14);Round(s,0,0,.18f,.16f,.16f,Ink(Graphite),Ink(Graphite),14);}Box(-.035f,.035f,.3f,Tall-.2f,-.05f,.05f,Ink(Sky),Ink(Sky),1.6f);break;
                case 7:
                    // Pale stone, square, with a band of gold.
                    for(float y=0;y<Tall-.01f;y+=1.2f){float b=Math.Min(Tall,y+1.2f);Box(-.36f,.36f,y,b,-.36f,.36f,Cell(3).Cut(0,0,.6f,(b-y)/1.2f),Cell(3).Cut(0,0,.6f,(b-y)/1.2f),1.05f);}Box(-.375f,.375f,2.60f,2.80f,-.375f,.375f,Ink(Gold));Box(-.39f,.39f,0,.14f,-.39f,.39f,Ink(Graphite));break;
                case 8:
                    // A red column of the palace on a stone, with painted brackets under the ceiling.
                    Trunk(0,.20f,.40f,.36f,White,16);Trunk(.20f,Tall-.62f,.27f,.25f,DarkRed,18);Trunk(Tall-.62f,Tall-.46f,.30f,.30f,PaintGreen,18);for(int k=0;k<3;k++){float r=.38f+k*.24f,y=Tall-.46f+k*.15f;int ink=new[]{Teal,Orange,PaintGreen}[k];Box(-r,r,y,y+.13f,-.10f,.10f,Ink(ink),1,true);Box(-.10f,.10f,y+.003f,y+.127f,-r,r,Ink(ink),1,true);}break;
                case 9:
                    // A slender stem that opens like a leaf.
                    Trunk(0,.10f,.34f,.30f,Graphite);Trunk(.10f,2.5f,.15f,.13f,White);for(int k=0;k<5;k++)Trunk(2.5f+k*(Tall-2.5f)/5,2.5f+(k+1)*(Tall-2.5f)/5,.13f+k*k*.034f,.13f+(k+1)*(k+1)*.034f,Yellow,18);break;
                case 10:
                    // Blocks piled a little askew.
                    for(int k=0;k<6;k++){float y=k*Tall/6,s=k%2==0?.30f:.24f,q=k%3==0?.04f:-.03f;Box(-s+q,s+q,y,y+Tall/6,-s,s,Ink(k%2==0?Graphite:White),1,true);if(k%2==1)Box(-s-.012f+q,s+.012f+q,y+.28f,y+.34f,-s-.012f,s+.012f,Ink(Purple),1.5f);}break;
                case 11:
                    // A white mast that opens into stays, like those over the terminal.
                    Trunk(0,.16f,.36f,.34f,Graphite);Trunk(.16f,Tall-1.0f,.20f,.15f,White,16);Trunk(1.9f,2.0f,.205f,.205f,Teal,16);for(int k=0;k<4;k++)Trunk(Tall-1.0f+k*.25f,Tall-.75f+k*.25f,.15f+k*k*.055f,.15f+(k+1)*(k+1)*.055f,White,18);break;
                default:
                    // A column of an old lecture hall.
                    Trunk(0,.22f,.40f,.38f,White,16);Trunk(.22f,Tall-.35f,.29f,.25f,Cream,16);Trunk(Tall-.35f,Tall-.22f,.27f,.36f,Gold,16);Box(-.40f,.40f,Tall-.22f,Tall,-.40f,.40f,Ink(White),1,true);break;
            }
            ghost=was;
        }
        // What only this platform has: under its ceiling, on its floor and along its long wall, where nobody has to pass.
        private void PlatformOwn(float edge,bool island)
        {
            int stop=sign%looks.Length,ink=Stop_.Accent;ghost=true;
            // A line in the floor in the colour of the stop.
            foreach(float z in new[]{8.0f,8.35f})Front3(StairWide+2.6f,W-.6f,z,z+.14f,.006f,Ink(ink));
            switch(stop)
            {
                case 0:foreach(float z in new[]{2.2f,9.8f})for(float x=2.4f;x+2<W;x+=2.0f)Face(new Vector3(x,Tall-.006f,z-.05f),new Vector3(x,Tall-.006f,z+.05f),new Vector3(x+1.9f,Tall-.006f,z+.05f),new Vector3(x+1.9f,Tall-.006f,z-.05f),Vector3.down,Ink(26),1,1.5f);break;
                case 1:ghost=false;if(!island)for(float x=30;x<W-2;x+=8.7f){Put(x,1.0f,0);Box(-1.1f,1.1f,0,.45f,-.28f,.28f,Ink(White));ghost=true;Box(-1.05f,1.05f,.45f,.85f,-.24f,.24f,Cell(34).Cut(0,0,1,.4f),Cell(34).Cut(0,0,.4f,.4f));ghost=false;foreach(float s in new[]{-1.45f,1.45f})Plant(x+s,1.0f,1.6f,N(4),White);}break;
                case 2:
                    // Awnings over stalls that are shut for now, and lanterns on a string.
                    ghost=false;turned=!MetroLine.Tracked(sign,level,false);if(!island)for(float x=29;x+3<W-1;x+=8.7f)
                    {
                        Put(x+1.5f,.62f,1);Box(-1.5f,1.5f,0,.62f,-.38f,.38f,Cell(11));racked=false;ghost=true;for(int i=0;i<4;i++)Crate(-1.45f+i*.74f,-.78f+i*.74f,.62f,-.34f,.34f,N(7));racked=true;
                        for(int i=0;i<10;i++){float a=-1.6f+i*.32f;var c=Ink(i%2==0?Red:Cream);Face(P(a,2.92f,-.55f),P(a,2.55f,.75f),P(a+.32f,2.55f,.75f),P(a+.32f,2.92f,-.55f),(Vector3.up*3+out_).normalized,c,1.1f);Face(P(a,2.92f,-.55f),P(a+.32f,2.92f,-.55f),P(a+.32f,2.55f,.75f),P(a,2.55f,.75f),(Vector3.up*-3-out_).normalized,c,.9f);Front(a,a+.32f,2.38f,2.55f,.75f,c);}ghost=false;
                    }
                    ghost=true;turned=false;for(float x=3.0f;x<W-1;x+=2.6f){Put(x,9.2f,0);Round(0,0,3.42f,Tall,.006f,.006f,Ink(Black),Ink(Black),4);Round(0,0,3.10f,3.26f,.08f,.15f,Ink(((int)(x/2.6f)&1)==0?Red:Warm),Ink(Black),12,1,1.35f);Round(0,0,3.26f,3.42f,.15f,.08f,Ink(((int)(x/2.6f)&1)==0?Red:Warm),Ink(Black),12,1,1.35f);}
                    break;
                case 3:for(float x=2.4f;x<W-.3f;x+=1.5f)foreach(float z in new[]{2.75f,edge-2.75f}){Put(x,z,0);Box(-.07f,.07f,Tall-.30f,Tall-.12f,-2.35f,2.35f,Ink(((int)(x/1.5f)&1)==0?MidWood:LightWood),1,true);}ghost=false;if(!island)for(float x=30;x<W-2;x+=8.7f)foreach(float s in new[]{-.8f,0,.8f})Plant(x+s,.9f,s==0?2.0f:1.5f,N(4),DarkWood);break;
                case 4:for(int i=0;i<360;i++){float x=R(StairWide+.1f,W-.1f),z=R(.2f,edge-.2f),s=R(.010f,.026f);Face(new Vector3(x-s,Tall-.004f,z-s),new Vector3(x-s,Tall-.004f,z+s),new Vector3(x+s,Tall-.004f,z+s),new Vector3(x+s,Tall-.004f,z-s),Vector3.down,Ink(i%5==0?Warm:Cold),1,2.1f);}break;
                case 6:
                    // Arrows of light in the floor along the way of the trains.
                    foreach(float z in new[]{5.75f})for(float x=11.7f;x<W-4;x+=7.8f)for(int i=0;i<3;i++)Front3(x+i*.5f-.6f,x+i*.5f-.3f,z-1.35f,z+1.35f,.007f,Ink(Sky));
                    for(float x=6;x<W-2;x+=9){Put(x,edge*.5f,2);Box(-3.4f,3.4f,3.50f,3.56f,-.03f,.03f,Ink(Sky),1.7f,true);}break;
                case 7:
                    // Frames like a colonnade.
                    for(float x=7.8f;x<W-2;x+=7.8f){Put(x,edge*.5f,2);foreach(float s in new[]{-.62f,.62f})Box(-edge*.5f+.2f,edge*.5f-.2f,Tall-.20f,Tall-.001f,s-.06f,s+.06f,Ink(Gold),1,true);}break;
                case 8:
                    // Painted beams from edge to edge, and lanterns of silk between them.
                    for(float x=7.8f;x<W-1;x+=3.9f){Put(x,edge*.5f,2);Box(-edge*.5f+.15f,edge*.5f-.15f,Tall-.34f,Tall-.002f,-.13f,.13f,Ink(PaintGreen),1,true);for(float a=-edge*.5f+.6f;a<edge*.5f-.9f;a+=1.25f){Box(a,a+.42f,Tall-.30f,Tall-.08f,-.136f,.136f,Ink(((int)((a+20)/1.25f)&1)==0?Red:Teal),1.05f);Box(a+.12f,a+.30f,Tall-.24f,Tall-.14f,-.140f,.140f,Ink(Yellow),1.1f);}}
                    for(float x=9.7f;x<W-2;x+=7.8f)foreach(float z in new[]{2.4f,edge-3.0f}){Put(x,z,0);Round(0,0,3.42f,Tall,.008f,.008f,Ink(Black),Ink(Black),4);Round(0,0,2.98f,3.38f,.17f,.17f,Ink(x%2<1?Red:Teal),Ink(Yellow),6,1,1.25f);Round(0,0,3.38f,3.42f,.20f,.20f,Ink(DarkWood),Ink(DarkWood),6);Round(0,0,2.94f,2.98f,.20f,.20f,Ink(DarkWood),Ink(DarkWood),6);}break;
                case 9:
                    // Leaves of thin metal under the ceiling.
                    for(float x=5;x<W-1;x+=1.7f){float z=edge*.5f+(float)Math.Sin(x*.9f)*(edge*.5f-3.2f),y=3.42f+.16f*(float)Math.Sin(x*2.3f);Put(x,z,0);Round(0,0,y+.02f,Tall,.004f,.004f,Ink(Steel),Ink(Steel),4);double t=x*2.1;for(int q=0;q<5;q++){double c0=t+q*.42,c1=c0+.40;foreach(bool up in new[]{true,false}){var o_=P(0,y,0);var b=P((float)Math.Cos(c0)*.34f,y+.03f,(float)Math.Sin(c0)*.34f);var c=P((float)Math.Cos(c1)*.34f,y+.03f,(float)Math.Sin(c1)*.34f);Face(o_,b,(b+c)*.5f,c,up?Vector3.up:Vector3.down,Ink(Yellow),1.1f);}}}break;
                case 10:
                    // Bars in three colours that step up and down.
                    int step=0;for(float x=3.4f;x<W-1;x+=1.3f,step++){Put(x,edge*.5f,2);float y=Tall-.16f-.10f*Math.Abs(step%6-3);Box(-edge*.5f+2.6f,edge*.5f-2.6f,y-.07f,y,-.035f,.035f,Ink(new[]{Purple,Teal,White}[step%3]),1.2f,true);}break;
                case 11:
                    // Lights in the floor like those of a runway, green where it begins and white to its end.
                    foreach(float z in new[]{8.0f,8.35f})for(float x=StairWide+3;x<W-1;x+=1.3f){float s=.05f;Front3(x-s,x+s,z+.07f-s,z+.07f+s,.012f,Ink(x<12?Mint:White),1.6f);}
                    // Panels like the slats of a wing.
                    for(float x=4.2f;x<W-1.5f;x+=2.6f){Put(x,edge*.5f,2);Box(-edge*.5f+2.4f,edge*.5f-2.4f,Tall-.16f,Tall-.10f,-.55f,.55f,Ink(White),1.1f,true);Box(-edge*.5f+2.4f,edge*.5f-2.4f,Tall-.17f,Tall-.09f,.55f,.60f,Ink(Teal),1.1f,true);}break;
                default:
                    // Pennants of the faculties.
                    int k=0;for(float x=3.0f;x<W-1;x+=2.6f,k++){Put(x,9.2f,2);Box(-.30f,.30f,3.86f,3.89f,-.012f,.012f,Ink(Gold));foreach(float y in new[]{0f,1f}){Box(-.27f+y*.06f,.27f-y*.06f,3.42f-y*.18f,3.86f-y*.44f,-.006f,.006f,Ink(new[]{DarkRed,Navy,DeepGreen}[k%3]),1,true);}Box(-.012f,.012f,3.89f,Tall,-.006f,.006f,Ink(Black));}
                    break;
            }
            ghost=false;
        }
    }

    public static partial class SpatialCityScenery
    {
        private readonly struct StairFront{public readonly Part Wall,Frame,Roof;public readonly int Shape;public StairFront(Part wall,Part frame,Part roof,int shape){Wall=wall;Frame=frame;Roof=roof;Shape=shape;}}
        private static readonly StairFront[] Fronts={new StairFront(Part.Trim,Part.Metal,Part.Metal,0),new StairFront(Part.Trim,Part.Trim,Part.RoofGreen,1),new StairFront(Part.Wall,Part.Metal,Part.Red,2),new StairFront(Part.Wood,Part.Wood,Part.Wood,3),new StairFront(Part.Dark,Part.Dark,Part.Dark,4),new StairFront(Part.Wall,Part.Trim,Part.RoofTile,1),
            new StairFront(Part.Panel,Part.Metal,Part.Metal,5),new StairFront(Part.WallGranite,Part.Trim,Part.Trim,6),new StairFront(Part.Lacquer,Part.Lacquer,Part.RoofTile,7),new StairFront(Part.Trim,Part.Trim,Part.LineYellow,5),new StairFront(Part.Dark,Part.Metal,Part.Dark,3),new StairFront(Part.Trim,Part.Metal,Part.Trim,5)};
        // The roof over the stairs: flat, rounded, striped, of beams, or dark with lights along its edge.
        private static void Canopy(Action<float,float,float,float,float,float,Part,bool> piece,StairFront f,float half,float length)
        {
            float side=half+.25f,from=-length-.3f,to=length+.62f;void P(float s0,float s1,float y0,float y1,float a0,float a1,Part part)=>piece(s0,s1,y0,y1,a0,a1,part,false);
            switch(f.Shape)
            {
                case 1:P(-side,side,2.6f,2.74f,from,to,f.Roof);for(int i=1;i<5;i++){float w=side*(float)Math.Cos(i*.33f);P(-w,w,2.74f+(i-1)*.12f,2.74f+i*.12f,from+.05f,to-.2f,f.Roof);}break;
                case 2:P(-side,side,2.6f,2.70f,from,to,Part.Trim);for(int i=0;i<9;i++){float w=(to-from)/9;P(-side-.03f,side+.03f,2.70f,2.80f,from+i*w,from+(i+1)*w,i%2==0?f.Roof:Part.Trim);foreach(float s in new[]{-side-.03f,side})P(s,s+.03f,2.38f,2.70f,from+i*w,from+(i+1)*w,i%2==0?f.Roof:Part.Trim);}break;
                case 3:P(-side,side,2.70f,2.74f,from,to,Part.ShopGlass);foreach(float s in new[]{-side,side-.12f})P(s,s+.12f,2.52f,2.70f,from,to,f.Roof);for(float a=from+.1f;a<to-.1f;a+=.45f)P(-side,side,2.74f,2.92f,a,a+.09f,f.Roof);break;
                case 4:P(-side,side,2.6f,2.86f,from,to,f.Roof);foreach(float s in new[]{-side-.02f,side})P(s,s+.02f,2.70f,2.74f,from,to,Part.Lamp);for(int i=0;i<14;i++){float a=from+.3f+i*(to-from-.6f)/13,s=side*.8f*(float)Math.Sin(i*2.4f);P(s-.05f,s+.05f,2.86f,2.90f,a-.05f,a+.05f,Part.Lamp);}break;
                case 5:
                    // A sail of glass that rises towards the street (+a / to).
                    for(int i=0;i<10;i++){float w=(to-from)/10,t=i/9f,y=2.62f+.9f*t*t;P(-side,side,y,y+.05f,from+i*w,from+(i+1)*w,Part.ShopGlass);foreach(float s in new[]{-side,side-.09f})P(s,s+.09f,2.5f,y+.05f,from+i*w,from+(i+1)*w,f.Roof);}P(-side,side,3.48f,3.62f,to-.08f,to+.02f,f.Roof);break;
                case 6:
                    // A heavy slab of stone with a cornice kept behind the front station sign.
                    P(-side,side,2.6f,3.0f,from,to,Part.WallGranite);P(-side-.12f,side+.12f,3.0f,3.14f,from-.12f,to+.02f,f.Roof);P(-side-.05f,side+.05f,2.5f,2.6f,from-.05f,to+.02f,Part.LineYellow);break;
                case 7:
                    // A roof of tiles, steeper towards its ridge, over a painted beam (cleared behind front station sign).
                    P(-side,side,2.46f,2.62f,from,to,Part.RoofGreen);P(-side-.05f,side+.05f,2.62f,2.70f,from-.1f,to+.02f,Part.Lacquer);for(int i=0;i<7;i++){float w=(side+.42f)*(1-i/7.6f);P(-w,w,2.70f+i*.11f,2.82f+i*.11f,from-.35f+i*.02f,to+.02f,f.Roof);}P(-.12f,.12f,3.44f,3.66f,from-.36f,to+.02f,Part.Trim);break;
                default:P(-side,side,2.6f,2.74f,from,to,f.Roof);foreach(float s in new[]{-side-.02f,side})P(s,s+.02f,2.64f,2.70f,from,to,Part.Panel);break;
            }
        }
        // The rest of the plot beside the stairs is a small square, another one at every stop.
        private static void Square(SpatialCityVenues.Site s)
        {
            float wide=s.HallWide,deep=s.Design.Deep-SpatialCityVenues.Front;bool row=s.Side>=2;Vector3 At(float x,float z){var p=s.Plot(x,z);return new Vector3(p.x,Base,p.z);}
            void Ground(float x0,float x1,float z0,float z1,Part part,float y){var p=At(x0,z0);var q=At(x1,z1);sheets.Add((Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z),Base+y,part));}
            void Block(float x0,float x1,float y0,float y1,float z0,float z1,Part part,bool solid=true){var p=At(x0,z0);var q=At(x1,z1);Slab(p.x,q.x,y0,y1,p.z,q.z,part,solid);}
            void Tub(float x,float z,bool along){var p=At(x,z);Planter(p.x,p.z,along==row);}
            void Seat(float x,float z){var p=At(x,z);Bench(p.x,p.z,1,!row);}
            Ground(-.2f,wide+.2f,2.6f+SpatialCityEntrances.Open,deep,Part.Pavement,.006f);const float mx=15,mz=8;
            switch(MetroLine.Stop(s))
            {
                case 1:Ground(9,wide-1,3,deep-1.5f,Part.Grass,.014f);{var c=At(mx,mz);Pool(c.x,c.z,2.2f);}foreach(var (x,z) in new[]{(10.5f,4.5f),(20.5f,4.5f),(10.5f,13.5f),(20.5f,13.5f)}){var t=At(x,z);Plant(t.x,t.z,5.5f);}Seat(12.5f,2.2f);Seat(17.5f,2.2f);break;
                case 2:
                    for(int i=0;i<3;i++)
                    {
                        float x=9.5f+i*4.6f;Block(x,x+3,0,.8f,8,9,Part.Wood);foreach(float a in new[]{x,x+2.92f})foreach(float z in new[]{7.6f,9.6f})Block(a,a+.08f,0,2.4f,z,z+.08f,Part.Metal);for(int k=0;k<6;k++)Block(x-.2f+k*.57f,x+.37f+k*.57f,2.4f,2.5f,7.2f,9.9f,(k+i)%2==0?i==1?Part.LineYellow:Part.Red:Part.Trim,false);
                        for(int k=0;k<4;k++)Block(x+.12f+k*.72f,x+.70f+k*.72f,.8f,.98f,8.12f,8.88f,new[]{Part.Red,Part.LineYellow,Part.RoofGreen}[(k+i)%3],false);
                    }
                    Tub(12,13.5f,true);Tub(18,13.5f,true);break;
                case 3:Ground(8.5f,wide-.5f,3,deep-1,Part.Grass,.014f);for(int i=0;i<9;i++){var t=At(10+i%3*5+(i/3%2)*1.2f,4.6f+i/3*4.2f);Plant(t.x,t.z,6+i%4*.8f);}Seat(11,2.0f);Seat(16,2.0f);break;
                case 4:
                    Block(mx-2,mx+2,0,.4f,mz-2,mz+2,Part.Dark);{var c=At(mx,mz);for(int i=0;i<5;i++){float h=2.4f+i*.9f;double t=i*2.4;var top=c+new Vector3((float)Math.Cos(t)*1.5f,h,(float)Math.Sin(t)*1.5f);bars.Add((c+Vector3.up*.4f,top,.06f,.04f,Part.Metal,8));bits.Add((top,Vector3.one*(.34f+.06f*(i%3)),Part.Lamp));}}
                    Seat(11,2.4f);Seat(19,2.4f);Tub(10.5f,13.5f,true);Tub(19.5f,13.5f,true);break;
                case 5:
                    // Books, larger than anybody could read.
                    {var part=new[]{Part.Red,Part.Panel,Part.RoofGreen,Part.Dark};for(int i=0;i<4;i++){float o=.18f*(i%2==0?1:-1);Block(mx-1.7f+o,mx+1.7f+o,i*.52f,i*.52f+.06f,mz-1.2f,mz+1.2f,part[i]);Block(mx-1.6f+o,mx+1.6f+o,i*.52f+.06f,i*.52f+.44f,mz-1.1f,mz+1.1f,Part.Trim);Block(mx-1.7f+o,mx+1.7f+o,i*.52f+.44f,i*.52f+.50f,mz-1.2f,mz+1.2f,part[i]);Block(mx-1.7f+o,mx-1.6f+o,i*.52f+.06f,i*.52f+.44f,mz-1.2f,mz+1.2f,part[i]);}}
                    foreach(float x in new[]{10.5f,19.5f}){Tub(x,4.5f,true);Tub(x,13.5f,true);}Seat(mx,3.0f);break;
                case 6:
                    // Wheels of an old engine, before the station.
                    Block(mx-3.4f,mx+3.4f,0,.35f,mz-.7f,mz+.7f,Part.WallGranite);for(int i=-1;i<2;i++){var c=At(mx+i*2.1f,mz)+Vector3.up*1.35f;var across=row?new Vector3(0,0,1):new Vector3(1,0,0);bars.Add((c-across*.09f,c+across*.09f,.95f,.95f,Part.Dark,22));bars.Add((c-across*.12f,c+across*.12f,.72f,.72f,Part.Red,22));bars.Add((c-across*.16f,c+across*.16f,.16f,.16f,Part.Metal,10));}
                    Seat(11,3);Seat(19,3);break;
                case 7:Ground(9,wide-1,4,deep-1.5f,Part.Grass,.014f);Block(mx-2.2f,mx+2.2f,0,.45f,mz-2.2f,mz+2.2f,Part.WallGranite);{var c=At(mx,mz);for(int i=0;i<8;i++){double t=i*Math.PI/4;bars.Add((c+new Vector3((float)Math.Cos(t)*1.8f,.45f,(float)Math.Sin(t)*1.8f),c+new Vector3((float)Math.Cos(t+.9)*.7f,4.6f,(float)Math.Sin(t+.9)*.7f),.07f,.05f,i%2==0?Part.LineYellow:Part.Panel,8));}}Seat(12,2.6f);Seat(18,2.6f);break;
                case 8:
                    // A stone lantern between pines.
                    Block(mx-.9f,mx+.9f,0,.4f,mz-.9f,mz+.9f,Part.WallGranite);Block(mx-.32f,mx+.32f,.4f,1.8f,mz-.32f,mz+.32f,Part.WallGranite);Block(mx-.75f,mx+.75f,1.8f,2.0f,mz-.75f,mz+.75f,Part.WallGranite);Block(mx-.42f,mx+.42f,2.0f,2.7f,mz-.42f,mz+.42f,Part.Lamp,false);for(int i=0;i<4;i++)Block(mx-1.0f+i*.24f,mx+1.0f-i*.24f,2.7f+i*.14f,2.86f+i*.14f,mz-1.0f+i*.24f,mz+1.0f-i*.24f,Part.WallGranite,false);
                    foreach(var (x,z) in new[]{(10.5f,12f),(19.5f,12f),(20f,5f)}){var t=At(x,z);Plant(t.x,t.z,5.5f);}Seat(11,2.4f);break;
                case 9:for(int i=0;i<6;i++){var t=At(10.5f+i%3*4.6f,5.2f+i/3*7);Plant(t.x,t.z,6.4f);}foreach(float x in new[]{12.8f,17.4f}){Seat(x,2.4f);Seat(x,8.8f);}Tub(9.4f,8.6f,false);break;
                case 10:
                    // A gate of three beams, a riddle to all who pass it.
                    Block(mx-3,mx-2.4f,0,5,mz-.3f,mz+.3f,Part.Metal);Block(mx+2.4f,mx+3,0,3.4f,mz-.3f,mz+.3f,Part.Metal);bars.Add((At(mx-2.7f,mz)+Vector3.up*5,At(mx+2.7f,mz)+Vector3.up*3.4f,.3f,.3f,Part.Metal,4));bars.Add((At(mx-2.7f,mz)+Vector3.up*3.1f,At(mx+2.7f,mz)+Vector3.up*3.3f,.2f,.2f,Part.Panel,4));Tub(10.5f,13.5f,true);Tub(19.5f,13.5f,true);Seat(12,3);Seat(18,3);break;
                default:
                    // A clock one can see from the crossing.
                    Block(mx-.9f,mx+.9f,0,.5f,mz-.9f,mz+.9f,Part.Curb);Block(mx-.16f,mx+.16f,.5f,4.4f,mz-.16f,mz+.16f,Part.Metal);Block(mx-.7f,mx+.7f,4.4f,5.8f,mz-.7f,mz+.7f,Part.Dark,false);Block(mx-.72f,mx+.72f,4.52f,5.68f,mz-.58f,mz+.58f,Part.Lamp,false);Block(mx-.58f,mx+.58f,4.52f,5.68f,mz-.72f,mz+.72f,Part.Lamp,false);
                    foreach(int d in new[]{-1,1}){Block(mx-.03f,mx+.03f,5.08f,5.55f,mz+d*.735f-.01f,mz+d*.735f+.01f,Part.Dark,false);Block(mx,mx+.34f,5.07f,5.13f,mz+d*.735f-.01f,mz+d*.735f+.01f,Part.Dark,false);Block(mx+d*.735f-.01f,mx+d*.735f+.01f,5.08f,5.55f,mz-.03f,mz+.03f,Part.Dark,false);Block(mx+d*.735f-.01f,mx+d*.735f+.01f,5.07f,5.13f,mz,mz+.34f,Part.Dark,false);}
                    Tub(10.5f,mz,false);Tub(19.5f,mz,false);Seat(12,3);Seat(18,3);break;
            }
        }
    }
}
