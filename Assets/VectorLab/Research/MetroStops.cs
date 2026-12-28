using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What makes one stop of the underground different from the next: its colours and tiles, its pillars, the picture along its
    // walls, and in the street the roof over its stairs and the little square beside them. The halls themselves are all alike.
    // 0 the centre, 1 the park, 2 the market, 3 the forest, 4 the stars, 5 the university.
    public sealed partial class ShopRooms
    {
        private readonly struct Look
        {
            // Pictures of Goods.png for the floor, the walls and the ceiling of the platform, and the colour the stop is known by.
            public readonly int Floor,Wall,Ceiling,Accent,Seat;public Look(int floor,int wall,int ceiling,int accent,int seat){Floor=floor;Wall=wall;Ceiling=ceiling;Accent=accent;Seat=seat;}
        }
        private static readonly Look[] looks={new Look(1,7,8,26,Steel),new Look(3,4,8,Green,Steel),new Look(3,14,8,Orange,Red),new Look(0,11,8,DeepGreen,Steel),new Look(2,9,12,30,Navy),new Look(1,5,8,DarkRed,Steel)};
        private const int DarkRed=14,Sky=25,Teal=24,Purple=30,Mint=33;
        // For the halls of a station, whose sign is the number of the stop.
        private Look Stop_=>looks[sign%looks.Length];

        // A round face that looks out of the frame.
        private void Disc_(float a,float y,float w,float r,int ink,float glow=-1,int sides=16)
        {
            for(int i=0;i<sides;i++){double t0=2*Math.PI*i/sides,t1=2*Math.PI*(i+1)/sides;Vector3 b=P(a+(float)Math.Cos(t0)*r,y+(float)Math.Sin(t0)*r,w),c=P(a+(float)Math.Cos(t1)*r,y+(float)Math.Sin(t1)*r,w);Face(P(a,y,w),b,(b+c)*.5f,c,out_,Ink(ink),1,glow);}
        }
        // The picture of the stop along a wall, between two places in the frame that is set. The dice of the hall stay as they are.
        private void Mural(float a0,float a1,float y0,float y1)
        {
            uint kept=state;bool was=ghost;ghost=true;int stop=sign%looks.Length;float h=y1-y0,l=a1-a0;state=unchecked((uint)(stop+3)*2654435761u+(uint)(int)(l*100));for(int i=0;i<4;i++)R();
            Box(a0-.05f,a1+.05f,y0-.05f,y1+.05f,0,.03f,Ink(stop==3?DarkWood:stop==5?MidWood:Graphite));int back=stop==0?Navy:stop==1?Mint:stop==2?Cream:stop==3?DeepGreen:stop==4?Black:Cream;for(float a=a0;a<a1-.01f;a+=1.5f)Front(a,Math.Min(a1,a+1.5f),y0,y1,.034f,Ink(back));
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
                default:
                    // A column of an old lecture hall.
                    Trunk(0,.22f,.40f,.38f,White,16);Trunk(.22f,Tall-.35f,.29f,.25f,Cream,16);Trunk(Tall-.35f,Tall-.22f,.27f,.36f,Gold,16);Box(-.40f,.40f,Tall-.22f,Tall,-.40f,.40f,Ink(White),1,true);break;
            }
            ghost=was;
        }
        // What only this platform has: under its ceiling, on its floor and along its long wall, where nobody has to pass.
        private void PlatformOwn(float edge)
        {
            int stop=sign%looks.Length,ink=Stop_.Accent;ghost=true;
            // A line in the floor in the colour of the stop.
            foreach(float z in new[]{8.0f,8.35f})Front3(StairWide+2.6f,W-.6f,z,z+.14f,.006f,Ink(ink));
            Put(W,.01f,1);for(float x0=27.0f;x0+13<W;x0+=17.5f)Mural(W-x0-13,W-x0,.62f,2.32f);
            switch(stop)
            {
                case 0:foreach(float z in new[]{2.2f,9.8f})for(float x=2.4f;x+2<W;x+=2.0f)Face(new Vector3(x,Tall-.006f,z-.05f),new Vector3(x,Tall-.006f,z+.05f),new Vector3(x+1.9f,Tall-.006f,z+.05f),new Vector3(x+1.9f,Tall-.006f,z-.05f),Vector3.down,Ink(26),1,1.5f);break;
                case 1:ghost=false;for(float x=30;x<W-2;x+=8.7f){Put(x,1.0f,0);Box(-1.1f,1.1f,0,.45f,-.28f,.28f,Ink(White));ghost=true;Box(-1.05f,1.05f,.45f,.85f,-.24f,.24f,Cell(34).Cut(0,0,1,.4f),Cell(34).Cut(0,0,.4f,.4f));ghost=false;foreach(float s in new[]{-1.45f,1.45f})Plant(x+s,1.0f,1.6f,N(4),White);}break;
                case 2:
                    // Awnings over stalls that are shut for now, and lanterns on a string.
                    ghost=false;for(float x=29;x+3<W-1;x+=8.7f)
                    {
                        Put(x+1.5f,.62f,1);Box(-1.5f,1.5f,0,.62f,-.38f,.38f,Cell(11));racked=false;ghost=true;for(int i=0;i<4;i++)Crate(-1.45f+i*.74f,-.78f+i*.74f,.62f,-.34f,.34f,N(7));racked=true;
                        for(int i=0;i<10;i++){float a=-1.6f+i*.32f;var c=Ink(i%2==0?Red:Cream);Face(P(a,2.92f,-.55f),P(a,2.55f,.75f),P(a+.32f,2.55f,.75f),P(a+.32f,2.92f,-.55f),(Vector3.up*3+out_).normalized,c,1.1f);Face(P(a,2.92f,-.55f),P(a+.32f,2.92f,-.55f),P(a+.32f,2.55f,.75f),P(a,2.55f,.75f),(Vector3.up*-3-out_).normalized,c,.9f);Front(a,a+.32f,2.38f,2.55f,.75f,c);}ghost=false;
                    }
                    ghost=true;for(float x=3.0f;x<W-1;x+=2.6f){Put(x,9.2f,0);Round(0,0,3.42f,Tall,.006f,.006f,Ink(Black),Ink(Black),4);Round(0,0,3.10f,3.26f,.08f,.15f,Ink(((int)(x/2.6f)&1)==0?Red:Warm),Ink(Black),12,1,1.35f);Round(0,0,3.26f,3.42f,.15f,.08f,Ink(((int)(x/2.6f)&1)==0?Red:Warm),Ink(Black),12,1,1.35f);}
                    break;
                case 3:for(float x=2.4f;x<W-.3f;x+=1.5f){Put(x,2.75f,0);Box(-.07f,.07f,Tall-.30f,Tall-.12f,-2.45f,2.45f,Ink(((int)(x/1.5f)&1)==0?MidWood:LightWood),1,true);}ghost=false;for(float x=30;x<W-2;x+=8.7f)foreach(float s in new[]{-.8f,0,.8f})Plant(x+s,.9f,s==0?2.0f:1.5f,N(4),DarkWood);break;
                case 4:for(int i=0;i<360;i++){float x=R(StairWide+.1f,W-.1f),z=R(.2f,edge-.2f),s=R(.010f,.026f);Face(new Vector3(x-s,Tall-.004f,z-s),new Vector3(x-s,Tall-.004f,z+s),new Vector3(x+s,Tall-.004f,z+s),new Vector3(x+s,Tall-.004f,z-s),Vector3.down,Ink(i%5==0?Warm:Cold),1,2.1f);}break;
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
        private static readonly StairFront[] Fronts={new StairFront(Part.Trim,Part.Metal,Part.Metal,0),new StairFront(Part.Trim,Part.Trim,Part.RoofGreen,1),new StairFront(Part.Wall,Part.Metal,Part.Red,2),new StairFront(Part.Wood,Part.Wood,Part.Wood,3),new StairFront(Part.Dark,Part.Dark,Part.Dark,4),new StairFront(Part.Wall,Part.Trim,Part.RoofTile,1)};
        // The roof over the stairs: flat, rounded, striped, of beams, or dark with lights along its edge.
        private static void Canopy(Action<float,float,float,float,float,float,Part,bool> piece,StairFront f,float half,float length)
        {
            float side=half+.25f,from=-length-.3f,to=length+.8f;void P(float s0,float s1,float y0,float y1,float a0,float a1,Part part)=>piece(s0,s1,y0,y1,a0,a1,part,false);
            switch(f.Shape)
            {
                case 1:P(-side,side,2.6f,2.74f,from,to,f.Roof);for(int i=1;i<5;i++){float w=side*(float)Math.Cos(i*.33f);P(-w,w,2.74f+(i-1)*.12f,2.74f+i*.12f,from+.05f,to-.2f,f.Roof);}break;
                case 2:P(-side,side,2.6f,2.70f,from,to,Part.Trim);for(int i=0;i<9;i++){float w=(to-from)/9;P(-side-.03f,side+.03f,2.70f,2.80f,from+i*w,from+(i+1)*w,i%2==0?f.Roof:Part.Trim);foreach(float s in new[]{-side-.03f,side})P(s,s+.03f,2.38f,2.70f,from+i*w,from+(i+1)*w,i%2==0?f.Roof:Part.Trim);}break;
                case 3:P(-side,side,2.70f,2.74f,from,to,Part.ShopGlass);foreach(float s in new[]{-side,side-.12f})P(s,s+.12f,2.52f,2.70f,from,to,f.Roof);for(float a=from+.1f;a<to-.1f;a+=.45f)P(-side,side,2.74f,2.92f,a,a+.09f,f.Roof);break;
                case 4:P(-side,side,2.6f,2.86f,from,to,f.Roof);foreach(float s in new[]{-side-.02f,side})P(s,s+.02f,2.70f,2.74f,from,to,Part.Lamp);for(int i=0;i<14;i++){float a=from+.3f+i*(to-from-.6f)/13,s=side*.8f*(float)Math.Sin(i*2.4f);P(s-.05f,s+.05f,2.86f,2.90f,a-.05f,a+.05f,Part.Lamp);}break;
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
                default:
                    // A clock one can see from the crossing.
                    Block(mx-.9f,mx+.9f,0,.5f,mz-.9f,mz+.9f,Part.Curb);Block(mx-.16f,mx+.16f,.5f,4.4f,mz-.16f,mz+.16f,Part.Metal);Block(mx-.7f,mx+.7f,4.4f,5.8f,mz-.7f,mz+.7f,Part.Dark,false);Block(mx-.72f,mx+.72f,4.52f,5.68f,mz-.58f,mz+.58f,Part.Lamp,false);Block(mx-.58f,mx+.58f,4.52f,5.68f,mz-.72f,mz+.72f,Part.Lamp,false);
                    foreach(int d in new[]{-1,1}){Block(mx-.03f,mx+.03f,5.08f,5.55f,mz+d*.735f-.01f,mz+d*.735f+.01f,Part.Dark,false);Block(mx,mx+.34f,5.07f,5.13f,mz+d*.735f-.01f,mz+d*.735f+.01f,Part.Dark,false);Block(mx+d*.735f-.01f,mx+d*.735f+.01f,5.08f,5.55f,mz-.03f,mz+.03f,Part.Dark,false);Block(mx+d*.735f-.01f,mx+d*.735f+.01f,5.07f,5.13f,mz,mz+.34f,Part.Dark,false);}
                    Tub(10.5f,mz,false);Tub(19.5f,mz,false);Seat(12,3);Seat(18,3);break;
            }
        }
    }
}
