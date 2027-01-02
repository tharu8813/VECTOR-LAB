using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The city hall with its round lawn, and the square before the palace with its two statues, its fountains and its theatre.
    public static partial class SpatialCityScenery
    {
        private static readonly Patch LitRoom=new Patch(1024,1664,512,384);
        private static Patch BannerPatch(int k)=>new Patch(k*256,768,256,768);
        private static Patch PosterPatch(int k)=>new Patch(1024+k*256,1280,256,384);
        private static Patch SignPatch(int k)=>new Patch(1024+(k%2)*512,(k/2)*128,512,128);
        private static bool Often(float a,float b,float share){double v=Math.Sin(a*12.9898+b*78.233)*43758.5453;return v-Math.Floor(v)<share;}

        // A row of windows in a wall, each deep in it, with a sill, a frame and its panes; "arch" for round heads.
        private static void Windows(Face f,float a0,float a1,float y0,float y1,int n,float half,float low,float high,float deep,Part wall,Part trim,bool arch=false,float lit=.35f,Predicate<int> blind=null)
        {
            float w=(a1-a0)/n;for(int i=0;i<n;i++)
            {
                float a=a0+i*w,c=a+w,m=(a+c)*.5f,l=m-half,r=m+half,spring=arch?high-half:high;void Q(float p,float q,float b,float t)=>f.Quad(wall,f.P(p,b,0),f.P(p,t,0),f.P(q,t,0),f.P(q,b,0),f.N);if(blind!=null&&blind(i)){if(a<-6.9f)Q(a,-6.9f,y0,y1);if(c>6.9f)Q(6.9f,c,y0,y1);continue;}
                Q(a,l,y0,y1);Q(r,c,y0,y1);if(low>y0)Q(l,r,y0,low);foreach(int e in new[]{-1,1}){float x=e<0?l:r;f.Quad(trim,f.P(x,low,0),f.P(x,spring,0),f.P(x,spring,-deep),f.P(x,low,-deep),f.R*-e);}
                if(!arch){Q(l,r,high,y1);f.Quad(trim,f.P(l,high,0),f.P(l,high,-deep),f.P(r,high,-deep),f.P(r,high,0),Vector3.down);}
                else for(int k=0;k<10;k++){double t0=Math.PI*(1-k/10.0),t1=Math.PI*(1-(k+1)/10.0);float p=m+(float)Math.Cos(t0)*half,q=m+(float)Math.Cos(t1)*half,u=spring+(float)Math.Sin(t0)*half,v=spring+(float)Math.Sin(t1)*half;f.Quad(wall,f.P(p,u,0),f.P(p,y1,0),f.P(q,y1,0),f.P(q,v,0),f.N);f.Quad(trim,f.P(p,u,0),f.P(q,v,0),f.P(q,v,-deep),f.P(p,u,-deep),f.R*-(float)Math.Cos((t0+t1)*.5)+Vector3.up*-1);}
                f.Quad(trim,f.P(l,low,0),f.P(l,low,-deep),f.P(r,low,-deep),f.P(r,low,0),Vector3.up);if(low>y0+.1f)f.Box(trim,l-.14f,r+.14f,low-.13f,low,-.05f,.13f);
                var o=f.P(m,low,0);if(Often(o.x+o.z*.37f,low+i,lit))f.Picture(Part.Rooms,LitRoom,l,r,low,high,-deep);else f.Quad(Part.TowerGlazing,f.P(l,low,-deep),f.P(l,high,-deep),f.P(r,high,-deep),f.P(r,low,-deep),f.N);
                // The frame, seen from a good way off as well.
                float s=.05f;f.Box(trim,m-s*.7f,m+s*.7f,low,high,-deep,-deep+.07f);foreach(float x in new[]{l,r-s})f.Box(trim,x,x+s,low,high,-deep,-deep+.08f);int bars_=Math.Max(1,(int)Math.Round((high-low)/1.3f));for(int k=1;k<=bars_;k++){float y=low+(high-low)*k/bars_-s*.5f;f.Box(trim,l,r,y-s*.5f,y+s*.5f,-deep,-deep+.07f);}
            }
        }
        // A ledge that runs along a front, in steps, with small blocks under it.
        private static void Cornice(Face f,float half,float y,float size,Part part,bool blocks=true)
        {
            f.Box(part,-half-size*.5f,half+size*.5f,y,y+size*.35f,-.1f,size*.45f);f.Box(part,-half-size*.8f,half+size*.8f,y+size*.35f,y+size*.75f,-.1f,size*.8f);f.Box(part,-half-size,half+size,y+size*.75f,y+size,-.1f,size);
            if(blocks&&size>.35f)for(float a=-half;a<=half;a+=.62f)f.Box(part,a-.11f,a+.11f,y-size*.02f,y+size*.36f,size*.40f,size*.72f);
        }
        // Balls and rings turned on a wheel.
        private static void Turned(MapBuilder b,Vector3 foot,params (float R,float Y)[] line)
        {
            const int n=24;var p=new Vector3[line.Length,n+1];for(int k=0;k<line.Length;k++)for(int i=0;i<=n;i++){double t=2*Math.PI*i/n;p[k,i]=foot+new Vector3((float)Math.Cos(t)*line[k].R,line[k].Y,(float)Math.Sin(t)*line[k].R);}
            for(int i=0;i<n;i+=6){var q=new Vector3[line.Length,7];for(int k=0;k<line.Length;k++)for(int j=0;j<7;j++)q[k,j]=p[k,i+j];double t=2*Math.PI*(i+3)/n;b.Sheet(q,new Vector3((float)Math.Cos(t),.35f,(float)Math.Sin(t)));}
        }
        // Water thrown up from a nozzle.
        private static void Jet(float x,float z,float y,float high,float wide=.32f)=>Work(x,z,true,on=>
        {
            var b=on(Part.Spray);var foot=new Vector3(x,Base+y,z);foreach(bool falls in new[]{false,true}){int n=falls?10:6,m=falls?6:3;var p=new Vector3[m+1,n+1];for(int k=0;k<=m;k++)for(int i=0;i<=n;i++){double t=2*Math.PI*i/n;float v=k/(float)m,r=falls?.05f+wide*(float)Math.Sqrt(1-v):.028f+.045f*v,h=falls?high*(.12f+.88f*(1-(1-v)*(1-v))):high*v;p[k,i]=foot+new Vector3((float)Math.Cos(t)*r,h,(float)Math.Sin(t)*r);}b.Sheet(p,Vector3.up*.1f+Vector3.right,(k,i)=>new Vector3((falls?3:0)+i/(float)n,k/(float)m,0));}
            on(Part.Metal).Rod(foot+Vector3.up*-.04f,foot+Vector3.up*.05f,.05f,.035f,8);
        });
        // A round basin with a ring of jets round a high one.
        private static void Fountain(float x,float z,float r,float high)
        {
            Pool(x,z,r);Work(x,z,false,on=>{var b=on(Part.Ashlar);var c=new Vector3(x,Base,z);Turned(b,c,(.55f,.1f),(.42f,.5f),(.30f,.8f),(.36f,.95f),(1.15f,1.12f),(1.25f,1.22f),(1.12f,1.24f),(.9f,1.17f));on(Part.Water).Disc(c+Vector3.up*1.19f,Vector3.up,1.06f,20);});Jet(x,z,1.2f,high,.55f);
            int n=(int)(r*2.4f);for(int k=0;k<n;k++){double t=2*Math.PI*k/n;Jet(x+(r-1.0f)*(float)Math.Cos(t),z+(r-1.0f)*(float)Math.Sin(t),.32f,high*.5f);}
        }
        // Flowers in rows between low hedges, in a bed of stone.
        private static void FlowerBed(float x0,float x1,float z0,float z1,int kind)
        {
            Slab(x0,x1,0,.30f,z0,z1,Part.Ashlar,true);sheets.Add((x0+.12f,x1-.12f,z0+.12f,z1-.12f,Base+.305f,Part.Soil));float area=(x1-x0)*(z1-z0);for(float a=x0+.35f;a<x1-.2f;a+=.55f)foreach(float z in new[]{z0+.32f,z1-.32f})bushes.Add((new Vector3(a,Base+.42f,z),.26f));
            Work((x0+x1)*.5f,(z0+z1)*.5f,true,on=>
            {
                var colours=new[]{Part.Red,Part.LineYellow,Part.Trim};int n=(int)(area*16);for(int k=0;k<n;k++){double u=Math.Sin(k*12.9898+kind*4.1)*43758.5453,v=Math.Sin(k*39.346+kind*7.7)*24634.6345;u-=Math.Floor(u);v-=Math.Floor(v);float x=x0+.3f+(x1-x0-.6f)*(float)u,z=z0+.5f+(z1-z0-1f)*(float)v,h=.40f+.14f*(float)((u*7.3+v*3.1)%1);var at=new Vector3(x,Base+h,z);on(colours[(kind+(int)(v*3))%3]).Disc(at,new Vector3((float)(u*13%1)-.5f,1.2f,(float)(v*17%1)-.5f).normalized,.058f,5);if(k%2==0)on(Part.Forest).Rod(at+Vector3.up*-.16f,at,.012f,.010f,3,false);}
            });
        }
        // A tall mast with a flag, its foot in stone.
        private static void Mast(float x,float z,float tall,int picture,float y=0)
        {
            poles.Add(new StaticBoxContact(new Vector3(x-.2f,Base+y-.6f,z-.2f),new Vector3(x+.2f,Base+y+3,z+.2f)));Work(x,z,false,on=>{var foot=new Vector3(x,Base+y,z);on(Part.Ashlar).Box(x-.32f,x+.32f,Base+y,Base+y+.42f,z-.32f,z+.32f);on(Part.Trim).Rod(foot,foot+Vector3.up*tall,.085f,.045f,10);on(Part.Gold).Rod(foot+Vector3.up*tall,foot+Vector3.up*(tall+.22f),.09f,.03f,8);var u=new Patch(picture*384,512,384,256);Flag(on(Part.Boards),foot+Vector3.up*(tall-.15f),Vector3.right,2.7f,1.8f,u,x+z);});
        }

        // ---- schools ----

        // What makes a yard a school: flags on the poles, a box for the porter, a board at the gate, beds before the house, a roof for bicycles, lamps on the way in; a clock tower on the university.
        private static void SchoolYard(SpatialCitySchools.Campus c,float left,float right,float top)
        {
            bool Open(float u0,float u1,float v0,float v1){var p=c.At(u0,v0);var q=c.At(u1,v1);float a=Math.Min(p.x,q.x)-.4f,b=Math.Max(p.x,q.x)+.4f,n=Math.Min(p.z,q.z)-.4f,f=Math.Max(p.z,q.z)+.4f;foreach(var s in poles)if(s.Max.x>a&&s.Min.x<b&&s.Max.z>n&&s.Min.z<f&&s.Max.y>Base+.1f)return false;foreach(var h in houses)if(h.X1>a&&h.X0<b&&h.Z1>n&&h.Z0<f)return false;return u0>.5f&&u1<c.Wide-.5f&&v0>.5f&&v1<c.Deep-.5f;}
            var out_=c.Into*-1;float gate=c.Gate,front=c.Front;for(int k=0;k<3;k++){var at=c.At(gate+7+k*.9f,front-6.2f,Base+7.9f-k*.5f);int n=k;Work(at.x,at.z,false,on=>{Flag(on(Part.Boards),at,out_,1.5f,1.0f,n==1?new Patch(0,512,384,256):n==0?new Patch(384,512,384,256):new Patch(768,512,256,170),n*1.7f);on(Part.Gold).Rod(at+Vector3.up*.08f,at+Vector3.up*.22f,.06f,.03f,8);});}
            int look=c.Side;foreach(int e in new[]{-1,1})
            {
                float u=gate+e*6.4f;if(Open(u-1.2f,u+1.2f,1.1f,3.5f)){var m=c.At(u,2.3f);poles.Add(new StaticBoxContact(new Vector3(m.x-1.1f,-.5f,m.z-1.1f),new Vector3(m.x+1.1f,Base+2.6f,m.z+1.1f)));Work(m.x,m.z,false,on=>{foreach(var (side,middle,h) in Sides(m.x-1.1f,m.x+1.1f,m.z-1.1f,m.z+1.1f,Base)){var f=new Face(on,middle,side);f.Box(Part.WallWhiteTile,-h,h,0,1.0f,-.1f,0,false);f.Box(Part.Trim,-h,h,2.25f,2.6f,-.1f,.02f);foreach(float a in new[]{-h,h-.09f,-.04f})f.Box(Part.Dark,a,a+.09f,1.0f,2.25f,-.09f,.01f);f.Quad(Part.TowerGlazing,f.P(-h,1.0f,-.05f),f.P(-h,2.25f,-.05f),f.P(h,2.25f,-.05f),f.P(h,1.0f,-.05f),f.N);}on(Part.RoofTile).Box(m.x-1.35f,m.x+1.35f,Base+2.6f,Base+2.76f,m.z-1.35f,m.z+1.35f,true);});break;}
            }
            foreach(int e in new[]{1,-1}){float u=gate+e*9.8f;if(!Open(u-1.1f,u+1.1f,1.3f,1.7f))continue;var m=c.At(u,1.5f);Notice(m.x,m.z,look^1,new Patch(1024,512,512,768),1.4f,1.9f);break;}
            // Beds along the front of the house, left and right of the door.
            int beds=0;for(float u=left+2;u<right-6;u+=7.2f){if(Math.Abs(u+3-gate)<9.5f||!Open(u,u+6,front-1.6f,front-.35f))continue;var p=c.At(u,front-1.6f);var q=c.At(u+6,front-.35f);FlowerBed(Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z),beds++);}
            for(float v=14;v<front-8;v+=18)foreach(int e in new[]{-1,1}){if(((int)v/18%2==0)!=(e<0))continue;var p=c.At(gate+e*3.7f,v+3.5f);if(Open(gate+e*3.7f-.3f,gate+e*3.7f+.3f,v+3.2f,v+3.8f))Light(p.x,p.z,c.Right*-e);}
            // Bicycles under a roof of their own at the fence.
            for(float v=9;v<front;v+=6)foreach(float u in new[]{3.6f,c.Wide-6.2f})
            {
                if(!Open(u,u+2.6f,v,v+9))continue;var p=c.At(u,v);var q=c.At(u+2.6f,v+9);float ax=Math.Min(p.x,q.x),bx=Math.Max(p.x,q.x),az=Math.Min(p.z,q.z),bz=Math.Max(p.z,q.z);bool row=bz-az>bx-ax;Box(ax,bx,2.3f,2.42f,az,bz,Part.RoofGreen);for(int k=0;k<4;k++){float t=k/3f;var a=row?new Vector3((ax+bx)*.5f,Base,az+.3f+(bz-az-.6f)*t):new Vector3(ax+.3f+(bx-ax-.6f)*t,Base,(az+bz)*.5f);bars.Add((a,a+Vector3.up*2.3f,.05f,.05f,Part.Metal,8));poles.Add(new StaticBoxContact(a+new Vector3(-.06f,-.5f,-.06f),a+new Vector3(.06f,2.3f,.06f)));}
                Work((ax+bx)*.5f,(az+bz)*.5f,true,on=>{for(int k=0;k<11;k++){float t=(k+.5f)/11;var a=row?new Vector3((ax+bx)*.5f,Base,az+(bz-az)*t):new Vector3(ax+(bx-ax)*t,Base,(az+bz)*.5f);var o=row?new Vector3(.45f,0,0):new Vector3(0,0,.45f);var b=on(Part.Metal);b.Rod(a-o,a-o+Vector3.up*.75f,.02f,.02f,6,false);b.Rod(a+o,a+o+Vector3.up*.75f,.02f,.02f,6,false);b.Rod(a-o+Vector3.up*.75f,a+o+Vector3.up*.75f,.02f,.02f,6);}});v=front;break;
            }
            if(c.Sort!=SpatialCityVenues.Sort.University)return;
            // The tower with its clock, over the door of the main house.
            var t0=c.At(gate,front+8);Work(t0.x,t0.z,false,on=>{foreach(var (side,middle,h) in Sides(t0.x-4,t0.x+4,t0.z-4,t0.z+4,Base+top)){var f=new Face(on,middle,side);Windows(f,-h,h,0,7.4f,3,.7f,1.6f,6.4f,.4f,Part.WallGranite,Part.Trim,true,.3f);f.Quad(Part.WallGranite,f.P(-h,7.4f,0),f.P(-h,12.6f,0),f.P(h,12.6f,0),f.P(h,7.4f,0),f.N);foreach(int e in new[]{-1,1})f.Box(Part.Trim,e*(h-.5f)-.5f,e*(h-.5f)+.5f,0,12.6f,0,.25f);Cornice(f,h,7.2f,.5f,Part.Trim,false);Cornice(f,h,12.5f,.9f,Part.Trim);Dial(f.At(0,10.1f,0),1.7f);f.Quad(Part.RoofGreen,f.P(-h-.6f,13.4f,.6f),f.P(0,20,-h),f.P(0,20,-h),f.P(h+.6f,13.4f,.6f),f.N+Vector3.up*.6f);}on(Part.Gold).Rod(new Vector3(t0.x,Base+top+19.8f,t0.z),new Vector3(t0.x,Base+top+22.4f,t0.z),.10f,.03f,8);});
            foreach(int e in new[]{-1,1}){var a=c.At(gate+e*7,front-9);Shine(a.x,.5f,a.z,t0.x,top+9,t0.z,9000,60,60);}
        }

        // ---- the city hall and its lawn ----

        private static void CityHall(float x0,float x1,float z0,float z1)
        {
            Ground_(x0,x1,z0,z1,Part.Plaza,.004f);float mx=x1-37,lz=z0+33;const float rx=33,rz=29;const int strips=48;
            for(int k=0;k<strips;k++){float a=-rz+2*rz*k/strips,c=a+2*rz/strips,mid=(a+c)*.5f,w=rx*(float)Math.Sqrt(Math.Max(0,1-mid*mid/(rz*rz)));Ground_(mx-w-.25f,mx+w+.25f,lz+a,lz+c,Part.Grass,.020f);}
            // A ring of dressed stone round the lawn, a darker one round that.
            Work(mx,lz,false,on=>{const int n=96;Vector3 E(int i,float o,float y){double t=2*Math.PI*i/n;return new Vector3(mx+(rx+o)*(float)Math.Cos(t),Base+y,lz+(rz+o)*(float)Math.Sin(t));}for(int i=0;i<n;i++){on(Part.Ashlar).Quad(E(i,-.35f,.06f),E(i,1.5f,.06f),E(i+1,1.5f,.06f),E(i+1,-.35f,.06f),Vector3.up);var way=E(i,1,0)-new Vector3(mx,Base,lz);on(Part.Ashlar).Quad(E(i,1.5f,0),E(i,1.5f,.06f),E(i+1,1.5f,.06f),E(i+1,1.5f,0),way);on(Part.Ashlar).Quad(E(i,-.35f,0),E(i,-.35f,.06f),E(i+1,-.35f,.06f),E(i+1,-.35f,0),way*-1);on(Part.WallGranite).Quad(E(i,1.5f,.022f),E(i,2.4f,.022f),E(i+1,2.4f,.022f),E(i+1,1.5f,.022f),Vector3.up);if(i%6==0)on(Part.Lamp).Disc(E(i,.6f,.066f),Vector3.up,.11f,10);}});
            for(int k=0;k<36;k++){double t=2*Math.PI*k/36;float x=mx+(rx+5.2f)*(float)Math.Cos(t),z=lz+(rz+4.6f)*(float)Math.Sin(t);if(k%2==0&&x>x0+1&&x<x1-1&&z>z0+2&&z<lz+rz+2)Plant(x,z,dice.Range(5,7));}
            Fountain(x1-9,z0+7.5f,4.6f,2.6f);foreach(int i in new[]{-1,1})for(int k=0;k<3;k++)Bench(mx+(i-.3f)*16+k*2.4f,z0+2.2f,1,false);foreach(float x in new[]{mx-30,mx-10,mx+10})FlowerBed(x-4,x+4,z0+.5f,z0+1.7f,(int)(x*.1f)&3);
            for(int k=0;k<5;k++)Light(x0+3+k*(x1-x0-6)/4,z0+4.6f,new Vector3(0,0,1));foreach(int i in new[]{-1,1})for(int k=0;k<3;k++)Light(i<0?mx-rx-3.2f:mx+rx+2.9f,lz-14+k*14,new Vector3(-i,0,0));Bollards(true,z0+.25f,x0+1,x1-1,2.0f,a=>Math.Abs(a-x0-7)>3);

            // The old city hall of stone, the library today: a middle with a clock, wings with tall windows between piers.
            float o0=lz+rz+6,o1=o0+13,mo=(o0+o1)*.5f;const float half=37,ground=4.6f,top=16.2f;poles.Add(new StaticBoxContact(new Vector3(mx-half,-.5f,o0),new Vector3(mx-7,Base+top,o1)));poles.Add(new StaticBoxContact(new Vector3(mx+7,-.5f,o0),new Vector3(mx+half,Base+top,o1)));poles.Add(new StaticBoxContact(new Vector3(mx-7,-.5f,o0+1),new Vector3(mx+7,Base+top+12,o1)));
            foreach(int i in new[]{-1,1})poles.Add(new StaticBoxContact(new Vector3(mx+(i<0?-7f:5.6f),-.5f,o0-2.4f),new Vector3(mx+(i<0?-5.6f:7f),Base+top,o0+1)));
            Work(mx,mo,false,on=>
            {
                foreach(var (side,middle,h) in Sides(mx-half,mx+half,o0,o1,Base))
                {
                    var f=new Face(on,middle,side);int n=side>1?18:3;bool front=side==2;Predicate<int> behind=i=>front&&i>6&&i<11;
                    Windows(f,-h,h,.0f,ground,n,1.05f,1.35f,3.75f,.38f,Part.Ashlar,Part.Trim,true,.4f,behind);Windows(f,-h,h,ground,8.4f,n,.95f,ground+.9f,8.0f,.42f,Part.WallGranite,Part.Trim,false,.45f,behind);
                    // The upper floors: the same wall goes on, two more rows in front of it.
                    var up=f.At(0,0,.012f);Windows(up,-h,h,8.4f,12.2f,n,.95f,8.9f,11.6f,.42f,Part.WallGranite,Part.Trim,false,.45f,behind);Windows(up,-h,h,12.2f,top,n,.95f,12.7f,15.2f,.42f,Part.WallGranite,Part.Trim,true,.3f,behind);
                    float w=2*h/n;for(int i=0;i<=n;i++){float a=-h+i*w;if(front&&Math.Abs(a)<6.8f)continue;a=Math.Max(-h+.32f,Math.Min(h-.32f,a));f.Box(Part.Trim,a-.32f,a+.32f,ground+.3f,top-.2f,0,.30f);f.Box(Part.Trim,a-.42f,a+.42f,ground+.3f,ground+.8f,0,.40f);f.Box(Part.Trim,a-.42f,a+.42f,top-.8f,top-.2f,0,.40f);f.Box(Part.Ashlar,a-.42f,a+.42f,0,ground,0,.22f);}
                    if(front)foreach(int e in new[]{-1,1})f.Box(Part.Ashlar,e<0?-h-.3f:6.9f,e<0?-6.9f:h+.3f,0,.7f,0,.34f,false);else f.Box(Part.Ashlar,-h-.3f,h+.3f,0,.7f,0,.34f,false);Cornice(f,h,ground-.15f,.42f,Part.Ashlar,false);Cornice(f,h,top-.1f,.85f,Part.Trim);
                    // A parapet with openings.
                    f.Box(Part.Trim,-h,h,top+.75f,top+.95f,-.45f,.05f);f.Box(Part.Trim,-h,h,top+1.55f,top+1.75f,-.45f,.10f);for(float a=-h+.2f;a<h;a+=.5f)f.Box(Part.Trim,a-.09f,a+.09f,top+.95f,top+1.55f,-.32f,-.12f);for(int i=0;i<=n;i+=2){float a=Math.Max(-h+.3f,Math.Min(h-.3f,-h+i*w));f.Box(Part.Trim,a-.3f,a+.3f,top+.75f,top+1.95f,-.5f,.14f);}
                }
                // A low roof of copper behind it, with dormers.
                float r0=top+.8f,r1=top+4.4f;foreach(var (side,middle,h) in Sides(mx-half+1.2f,mx+half-1.2f,o0+1.2f,o1-1.2f,Base)){var f=new Face(on,middle,side);f.Quad(Part.RoofGreen,f.P(-h,r0,0),f.P(-h+2.6f,r1,-2.6f),f.P(h-2.6f,r1,-2.6f),f.P(h,r0,0),f.N+Vector3.up);for(float a=-h+1;a<h;a+=.9f)if(Math.Abs(a)<h-2.7f)f.Rod(Part.RoofGreen,f.P(a,r0,.02f),f.P(a,r1,-2.58f),.045f,.045f,4);if(side<2)continue;for(int i=0;i<11;i++){float a=(i-5)*6.1f;if(Math.Abs(a)<8||Math.Abs(a)>h-3)continue;f.Box(Part.Trim,a-.8f,a+.8f,r0+.5f,r0+2.3f,-2f,-.35f);f.Box(Part.RoofGreen,a-1.0f,a+1.0f,r0+2.3f,r0+2.55f,-2.4f,-.2f);f.Quad(Part.TowerGlazing,f.P(a-.55f,r0+.8f,-.34f),f.P(a-.55f,r0+2.0f,-.34f),f.P(a+.55f,r0+2.0f,-.34f),f.P(a+.55f,r0+.8f,-.34f),f.N);f.Box(Part.Trim,a-.03f,a+.03f,r0+.8f,r0+2f,-.36f,-.31f);}}
                on(Part.RoofGreen).Quad(new Vector3(mx-half+3.8f,Base+r1,o0+3.8f),new Vector3(mx-half+3.8f,Base+r1,o1-3.8f),new Vector3(mx+half-3.8f,Base+r1,o1-3.8f),new Vector3(mx+half-3.8f,Base+r1,o0+3.8f),Vector3.up);

                // The middle comes forward: three arches lead into a porch with lit doors, tall windows above, the clock over all.
                const float wide=7,high=20.4f;float p0=o0-2.4f;Vaulted(on,new Vector3(mx,Base,p0),2,-wide,wide,5.6f,3.2f,Part.Ashlar,Part.Trim,(-3.9f,1.35f,2.75f),(0,1.35f,2.75f),(3.9f,1.35f,2.75f));
                var c=new Face(on,new Vector3(mx,Base,p0),2);c.Quad(Part.Ashlar,c.P(-wide,0,-3.3f),c.P(-wide,5.6f,-3.3f),c.P(wide,5.6f,-3.3f),c.P(wide,0,-3.3f),c.N);foreach(float a in new[]{-3.9f,0,3.9f}){c.Picture(Part.Rooms,LitRoom,a-1.2f,a+1.2f,.05f,3.0f,-3.27f);foreach(float x in new[]{-1.25f,-.04f,1.17f})c.Box(Part.Wood,a+x,a+x+.08f,0,3.1f,-3.3f,-3.18f);c.Box(Part.Wood,a-1.25f,a+1.25f,3.0f,3.14f,-3.3f,-3.18f);c.Box(Part.Lamp,a-.16f,a+.16f,4.05f,4.35f,-1.8f,-1.48f);c.Rod(Part.Dark,c.P(a,4.35f,-1.64f),c.P(a,5.2f,-1.64f),.02f,.02f,4);}
                foreach(int side in new[]{0,1}){var e=new Face(on,new Vector3(mx+(side==0?-wide:wide),Base,o0+2.3f),side);e.Quad(Part.WallGranite,e.P(-4.7f,5.6f,0),e.P(-4.7f,high,0),e.P(4.7f,high,0),e.P(4.7f,5.6f,0),e.N);Cornice(e,4.7f,high-.1f,.9f,Part.Trim);}
                {var e=new Face(on,new Vector3(mx,Base,o0+7),3);e.Quad(Part.WallGranite,e.P(-wide,top,0),e.P(-wide,high,0),e.P(wide,high,0),e.P(wide,top,0),e.N);Cornice(e,wide,high-.1f,.9f,Part.Trim);}
                Windows(c,-wide+.9f,wide-.9f,5.6f,high,3,1.15f,6.9f,17.4f,.55f,Part.WallGranite,Part.Trim,true,.99f);foreach(int e in new[]{-1,1}){c.Quad(Part.WallGranite,c.P(e*wide-(e>0?.9f:0),5.6f,0),c.P(e*wide-(e>0?.9f:0),high,0),c.P(e*wide+(e<0?.9f:0),high,0),c.P(e*wide+(e<0?.9f:0),5.6f,0),c.N);}
                foreach(float a in new[]{-6.3f,-2.03f,2.03f,6.3f}){c.Box(Part.Trim,a-.42f,a+.42f,6.0f,18.6f,0,.42f);c.Box(Part.Trim,a-.58f,a+.58f,6.0f,6.7f,0,.56f);c.Box(Part.Trim,a-.58f,a+.58f,18.0f,18.7f,0,.56f);foreach(float g in new[]{-.2f,0,.2f})c.Box(Part.WallGranite,a+g-.045f,a+g+.045f,6.9f,17.8f,.40f,.45f);}
                Cornice(c,wide,5.45f,.5f,Part.Ashlar);Cornice(c,wide,high-.1f,.9f,Part.Trim);c.Box(Part.Trim,-wide,wide,high+.8f,high+1.8f,-9.4f,0);
                // The clock tower: a square house with rounded openings, a drum and a dome of copper.
                float t0=high+1.8f,t1=t0+5.2f;foreach(var (side,middle,h) in Sides(mx-3.6f,mx+3.6f,p0+1.1f,p0+8.3f,Base)){var f=new Face(on,middle,side);f.Quad(Part.WallGranite,f.P(-h,t0,0),f.P(-h,t1,0),f.P(h,t1,0),f.P(h,t0,0),f.N);foreach(int e in new[]{-1,1}){f.Box(Part.Trim,e*(h-.45f)-.45f,e*(h-.45f)+.45f,t0,t1,0,.22f);}Cornice(f,h,t1-.1f,.7f,Part.Trim);
                    float cy=t0+2.7f;var at=f.P(0,cy,0);on(Part.Trim).Rod(at,at+f.N*.16f,1.95f,1.85f,32);on(Part.Dark).Rod(at+f.N*.16f,at+f.N*.18f,1.62f,1.62f,32);on(Part.Lamp).Rod(at+f.N*.18f,at+f.N*.20f,1.55f,1.55f,32);for(int k=0;k<12;k++){double t=Math.PI*k/6;float s=(float)Math.Sin(t),q=(float)Math.Cos(t),w=k%3==0?.09f:.05f;var p=f.P(s*1.36f,cy+q*1.36f,.205f);var x=f.R*(q*w)+Vector3.up*(-s*w);var y=f.R*(s*.14f)+Vector3.up*(q*.14f);f.Quad(Part.Dark,p-x-y,p-x+y,p+x+y,p+x-y,f.N);}
                    foreach(var (turn,l,w) in new[]{(5.3f,.92f,.085f),(1.05f,1.34f,.055f)}){float s=(float)Math.Sin(turn),q=(float)Math.Cos(turn);var p=f.P(0,cy,.215f);var x=f.R*(q*w)+Vector3.up*(-s*w);var y=f.R*(s*l)+Vector3.up*(q*l);f.Quad(Part.Dark,p-x-y*.16f,p-x+y,p+x+y,p+x-y*.16f,f.N);}}
                var d=new Vector3(mx,Base+t1+.6f,p0+4.7f);Turned(on(Part.Trim),d,(3.35f,0),(3.35f,.5f),(3.0f,.6f),(3.0f,2.0f),(3.3f,2.1f),(3.3f,2.4f));for(int k=0;k<12;k++){double t=Math.PI*k/6;var o=new Vector3((float)Math.Cos(t),0,(float)Math.Sin(t));on(Part.Dark).Disc(d+o*3.03f+Vector3.up*1.32f,o,.36f,12);}
                var dome=new (float,float)[9];for(int k=0;k<9;k++){double t=Math.PI*.5*k/8;dome[k]=(Math.Max(.45f,3.25f*(float)Math.Cos(t)),2.4f+3.3f*(float)Math.Sin(t));}Turned(on(Part.RoofGreen),d,dome);for(int k=0;k<12;k++){double t=Math.PI*(k+.5)/6;var o=new Vector3((float)Math.Cos(t),0,(float)Math.Sin(t));for(int j=0;j<7;j++)on(Part.RoofGreen).Rod(d+o*dome[j].Item1+Vector3.up*dome[j].Item2,d+o*dome[j+1].Item1+Vector3.up*dome[j+1].Item2,.07f,.07f,5,false);}
                Turned(on(Part.Trim),d,(.62f,5.6f),(.62f,5.8f),(.44f,5.9f),(.44f,6.9f),(.62f,7.0f),(.60f,7.15f));Turned(on(Part.RoofGreen),d,(.62f,7.15f),(.44f,7.6f),(.12f,8.0f),(.05f,9.6f));
                // The words of the city over the way in.
                c.Picture(Part.Boards,new Patch(0,1664,1024,192),-6.2f,6.2f,18.75f,20.1f,.06f);
            });
            Named(CityBoard.Library,2,o0-2.45f,mx,5.15f+.95f,3.6f);foreach(int i in new[]{-1,1}){Mast(mx+i*9.2f,o0-3.6f,11,i<0?0:1);FlowerBed(mx+i*20-7,mx+i*20+7,o0-2.2f,o0-.8f,i+2);Work(mx+i*18,o0,false,on=>{var f=new Face(on,new Vector3(mx+i*18.6f,Base,o0),2);f.Picture(Part.Boards,BannerPatch(i<0?0:1),-1.0f,1.0f,7.2f,14.2f,.46f);foreach(float y in new[]{7.2f,14.2f})f.Rod(Part.Metal,f.P(-1.1f,y,.44f),f.P(1.1f,y,.44f),.05f,.05f,6);});}
            Wave(mx,o1,z1-1,x0,x1);
            Named(CityBoard.Lawn,2,z0+.44f,x0+7,1.15f,4);Slab(x0+4.8f,x0+9.2f,0,1.75f,z0+.46f,z0+.9f,Part.Ashlar,true);Notice(x1-5,o0-4,0,new Patch(1536,512,512,768),1.5f,2.1f);
            foreach(int i in new[]{-1,1}){Shine(mx+i*12,.4f,o0-7,mx+i*14,9,o0,7000,30,100);Shine(mx+i*30,.4f,o0-6,mx+i*28,9,o0,6000,30,100);Shine(mx+i*4.6f,20.6f,o0-3.2f,mx,26,o0+1,2400,18,110);Shine(mx+i*18,17.8f,o1-1,mx+i*16,36,o1+3,8000,40,100,new Vector3(.62f,.80f,1));}Shine(mx,4.8f,o0-1.0f,mx,0,o0-.7f,500,9,120);foreach(int i in new[]{-1,1})Shine(mx+i*5,.4f,o0-10,mx+i*2,12,o0-2,7000,32,80);
        }
        // The new house behind it: a wave of glass between floors of steel that leans over the old roof, with a hall that one can walk into from the street behind.
        private static void Wave(float mx,float o1,float back,float x0,float x1)
        {
            const float wing=39,lobby=15,tall=6.2f,deep=9;var profile=new[]{(o1+7f,0f),(o1+6.2f,7f),(o1+4.6f,14f),(o1+2.2f,21f),(o1-1f,28f),(o1-3.6f,34f),(o1-4.4f,38.5f),(o1-3.2f,42f),(o1+.6f,44.6f),(o1+7f,45.4f),(o1+15f,44f),(back-2,40f),(back,34f),(back,0f)};
            float total=0;var sum=new float[profile.Length];for(int k=1;k<profile.Length;k++){float dz=profile[k].Item1-profile[k-1].Item1,dy=profile[k].Item2-profile[k-1].Item2;total+=(float)Math.Sqrt(dz*dz+dy*dy);sum[k]=total;}
            (float Z,float Y) Along(float s){int k=1;while(k<sum.Length-1&&sum[k]<s)k++;float t=Math.Max(0,Math.Min(1,(s-sum[k-1])/(sum[k]-sum[k-1])));return (profile[k-1].Item1+(profile[k].Item1-profile[k-1].Item1)*t,profile[k-1].Item2+(profile[k].Item2-profile[k-1].Item2)*t);}
            const int rows=34,cuts=26;Vector3 P(int i,float s,float o){float x=mx-wing+2*wing*i/cuts,u=(x-mx)/wing;var (z,y)=Along(s);var (za,ya)=Along(Math.Max(0,s-.6f));var (zb,yb)=Along(Math.Min(total,s+.6f));float l=(float)Math.Sqrt((zb-za)*(zb-za)+(yb-ya)*(yb-ya));float nz=-(yb-ya)/l,ny=(zb-za)/l;float sway=z<back-8?y/45f*2.2f*(float)Math.Sin(u*3.1f+.6f):0;return new Vector3(x,Base+y*(1-.10f*u*u)+ny*o,Math.Min(back+Math.Max(0,o)*(z>back-.1f?1:0),z+sway)+(z>back-.1f?0:nz*o));}
            bool Hall(int i,float s){float a=mx-wing+2*wing*i/cuts,c=a+2*wing/cuts;return a>=mx-lobby-.1f&&c<=mx+lobby+.1f&&s>total-tall-.05f;}float low=total-tall;
            Work(mx,(o1+back)*.5f,false,on=>
            {
                for(int k=0;k<rows;k++)
                {
                    // Rows as high as a floor; the last one ends above the hall.
                    float s0=k==rows-1?low:low*k/(rows-1),s1=k==rows-1?total:low*(k+1)/(rows-1);for(int i=0;i<cuts;i++)
                    {
                        if(Hall(i,s1-.2f))continue;var a=P(i,s0,0);var b=P(i+1,s0,0);var c=P(i+1,s1,0);var d=P(i,s1,0);var n=Vector3.Cross(b-a,d-a).normalized;var inner=new Vector3(mx,Base+20,(o1+back)*.5f+4);if(Vector3.Dot(n,(a+c)*.5f-inner)<0)n=n*-1;
                        if(Often(i*1.7f+k,k*3.1f,.24f)){var u=LitRoom;float cut=(k+i)%2*.5f;on(Part.Rooms).Quad(a,b,c,d,n,new Vector3(u.U0+(u.U1-u.U0)*cut,u.V0,0),new Vector3(u.U0+(u.U1-u.U0)*(cut+.5f),u.V0,0),new Vector3(u.U0+(u.U1-u.U0)*(cut+.5f),u.V1,0),new Vector3(u.U0+(u.U1-u.U0)*cut,u.V1,0));}else on(Part.TowerGlazing).Quad(a,b,c,d,n);
                        on(Part.Metal).Rod(P(i,s0,.05f),P(i,s1,.05f),.055f,.055f,4,false);
                        // The edge of the floor stands out before the glass and gives it a shadow.
                        var e0=P(i,s0,.55f);var e1=P(i+1,s0,.55f);var up=new Vector3(0,.10f,0);on(Part.Trim).Quad(a+up,b+up,e1+up,e0+up,Vector3.up);on(Part.Trim).Quad(a-up,b-up,e1-up,e0-up,Vector3.down);on(Part.Trim).Quad(e0-up,e0+up,e1+up,e1-up,n);
                    }
                }
                foreach(int i in new[]{0,cuts})
                {
                    // Its ends: glass with the lines of the floors.
                    var way=new Vector3(i==0?-1:1,0,0);var c=new Vector3(P(i,0,0).x,Base+16,(o1+back)*.5f+5);for(int k=0;k<rows;k++){float s0=total*k/rows,s1=total*(k+1)/rows;var a=P(i,s0,0);var b=P(i,s1,0);on(Part.TowerGlazing).Quad(c,a,b,b,way);on(Part.Trim).Rod(a,b,.16f,.16f,5,false);}
                    for(float y=3.6f;y<40;y+=3.6f){float f0=1e9f,f1=-1e9f;for(int k=0;k<rows*3;k++){var a=P(i,total*k/(rows*3f),0);var b=P(i,total*(k+1)/(rows*3f),0);if((a.y-Base-y)*(b.y-Base-y)<=0){float z=(a.z+b.z)*.5f;f0=Math.Min(f0,z);f1=Math.Max(f1,z);}}if(f1>f0)on(Part.Trim).Box(Math.Min(c.x,c.x+way.x*.28f),Math.Max(c.x,c.x+way.x*.28f),Base+y-.10f,Base+y+.10f,f0,f1,true);}
                }
                // The hall behind the street front.
                var h=new Face(on,new Vector3(mx,Base,back),3);h.Quad(Part.Ashlar,h.P(-lobby,0,-deep),h.P(-lobby,tall,-deep),h.P(lobby,tall,-deep),h.P(lobby,0,-deep),h.N);h.Quad(Part.Trim,h.P(-lobby,tall-.3f,0),h.P(-lobby,tall-.3f,-deep),h.P(lobby,tall-.3f,-deep),h.P(lobby,tall-.3f,0),Vector3.down);h.Box(Part.Trim,-lobby,lobby,tall-.32f,tall+.02f,-.2f,.35f);
                foreach(int e in new[]{-1,1})h.Quad(Part.Ashlar,h.P(e*lobby,0,0),h.P(e*lobby,tall,0),h.P(e*lobby,tall,-deep),h.P(e*lobby,0,-deep),h.R*-e);on(Part.Plaza).Quad(h.P(-lobby,.014f,.2f),h.P(-lobby,.014f,-deep),h.P(lobby,.014f,-deep),h.P(lobby,.014f,.2f),Vector3.up);
                // Its glass, with a wide way in left open in the middle.
                for(int k=0;k<10;k++){float a=-lobby+k*3,c=a+3;bool door=k==4||k==5;float y=door?2.7f:.0f;foreach(float s in new[]{1f,-1f})h.Quad(Part.ShopGlass,h.P(a,y,s*.01f),h.P(a,tall-.3f,s*.01f),h.P(c,tall-.3f,s*.01f),h.P(c,y,s*.01f),h.N*s);h.Box(Part.Metal,a-.05f,a+.05f,0,tall-.3f,-.12f,.12f);if(door)h.Box(Part.Metal,a,c,2.6f,2.78f,-.1f,.1f);}h.Box(Part.Metal,lobby-.05f,lobby+.05f,0,tall-.3f,-.12f,.12f);h.Box(Part.Trim,-4.6f,4.6f,2.95f,3.15f,.0f,2.6f);foreach(int e in new[]{-1,1})h.Rod(Part.Metal,h.P(e*4.2f,3.15f,2.4f),h.P(e*4.2f,5.2f,.1f),.03f,.03f,6);
                foreach(float a in new[]{-10f,-5f,5f,10f})h.Rod(Part.Trim,h.P(a,0,-3.2f),h.P(a,tall-.3f,-3.2f),.34f,.34f,20);
                for(int i=0;i<9;i++)for(int k=0;k<3;k++)h.Box(Part.Lamp,-13.2f+i*3.3f-.6f,-13.2f+i*3.3f+.6f,tall-.36f,tall-.31f,-1.6f-k*2.8f-.12f,-1.6f-k*2.8f+.12f);
                // Desk, garden on the wall, boards, and lifts.
                h.Box(Part.Wood,-3.4f,3.4f,0,1.05f,-6.9f,-6.1f);h.Box(Part.Ashlar,-3.55f,3.55f,1.05f,1.12f,-7.0f,-6.0f);h.Picture(Part.Boards,SignPatch(1),-1.4f,1.4f,3.0f,3.7f,-deep+.08f);foreach(int e in new[]{-1,1}){h.Box(Part.Metal,e*6.2f-1.1f,e*6.2f+1.1f,0,2.5f,-deep,-deep+.06f);h.Box(Part.Dark,e*6.2f-.012f,e*6.2f+.012f,0,2.4f,-deep,-deep+.07f);h.Box(Part.Lamp,e*6.2f-.25f,e*6.2f+.25f,2.6f,2.72f,-deep,-deep+.05f);for(int k=0;k<2;k++)h.Picture(Part.Boards,PosterPatch(k+(e>0?2:0)),e*(11+k*1.9f)-.75f,e*(11+k*1.9f)+.75f,1.0f,3.2f,-deep+.03f);
                    h.Box(Part.Wood,e*11.6f-1.1f,e*11.6f+1.1f,.38f,.46f,-5.6f,-5.05f);foreach(float q in new[]{-.9f,.9f})h.Box(Part.Metal,e*11.6f+q-.04f,e*11.6f+q+.04f,0,.38f,-5.55f,-5.1f);}
            });
            Work(mx,back,true,on=>{var h=new Face(on,new Vector3(mx,Base,back-deep),3);for(int k=0;k<520;k++){float a=(k%2==0?-1:1)*(8.0f+(float)Math.Abs(Math.Sin(k*3.7))*1.0f),y=.4f+(float)Math.Abs(Math.Sin(k*1.31))*4.6f;var at=h.P(a,y,.06f);on(Part.Forest).Disc(at,new Vector3((float)Math.Sin(k)*.7f,.3f,1).normalized,.16f,6);}});
            Named(CityBoard.Hall,3,back+.38f,mx,tall+1.4f,8);Box(mx-4.15f,mx+4.15f,tall+.3f,tall+2.5f,back+.05f,back+.36f,Part.Dark);
            // What is solid: all but the hall (aligned to the ground-level glass profile at o1 + 7.0f).
            float f0=o1+7.0f;poles.Add(new StaticBoxContact(new Vector3(mx-wing,-.5f,f0),new Vector3(mx+wing,Base+44,back-deep)));foreach(int e in new[]{-1,1})poles.Add(new StaticBoxContact(new Vector3(e<0?mx-wing:mx+lobby,-.5f,back-deep),new Vector3(e<0?mx-lobby:mx+wing,Base+44,back)));poles.Add(new StaticBoxContact(new Vector3(mx-lobby,Base+tall-.3f,back-deep),new Vector3(mx+lobby,Base+40,back)));
            foreach(int e in new[]{-1,1})poles.Add(new StaticBoxContact(new Vector3(e<0?mx-lobby:mx+3,-.5f,back-.1f),new Vector3(e<0?mx-3:mx+lobby,Base+tall,back+.1f)));foreach(float a in new[]{-10f,-5f,5f,10f})poles.Add(new StaticBoxContact(new Vector3(mx+a-.34f,-.5f,back-3.54f),new Vector3(mx+a+.34f,Base+tall,back-2.86f)));poles.Add(new StaticBoxContact(new Vector3(mx-3.5f,-.5f,back-7),new Vector3(mx+3.5f,Base+1.12f,back-6)));foreach(int e in new[]{-1,1})poles.Add(new StaticBoxContact(new Vector3(mx+e*11.6f-1.1f,-.5f,back-5.6f),new Vector3(mx+e*11.6f+1.1f,Base+.46f,back-5.05f)));
            foreach(int e in new[]{-1,1})Shine(mx+e*7,tall-.5f,back-4,mx+e*7,0,back-4.4f,520,14,150,Pale,true);
        }

        // ---- the square before the palace ----

        private static void Square_(float x0,float x1,float z0,float z1)
        {
            float s1=x0+36,mx=x0+17;Ground_(x0,x1,z0,z1,Part.Plaza,.004f);Ground_(mx-3.6f,mx+3.6f,z0+2,z1-2,Part.Ashlar,.010f);for(float z=z0+4;z<z1;z+=8)Ground_(x0+1,s1-1,z,z+.3f,Part.WallGranite,.013f);
            // The king on his throne, in gold, on a wide base with steps, pictures and lamps.
            float kz=z1-45;for(int k=0;k<3;k++)Slab(mx-6.6f+k*.5f,mx+6.6f-k*.5f,0,.16f*(k+1),kz-6.6f+k*.5f,kz+6.6f-k*.5f,Part.Ashlar,true);poles.Add(new StaticBoxContact(new Vector3(mx-3.7f,-.5f,kz-3.4f),new Vector3(mx+3.7f,Base+11,kz+3.4f)));
            Work(mx,kz,false,on=>
            {
                foreach(var (side,middle,h) in Sides(mx-3.5f,mx+3.5f,kz-3.2f,kz+3.2f,Base)){var f=new Face(on,middle,side);f.Quad(Part.Ashlar,f.P(-h,.48f,0),f.P(-h,4.3f,0),f.P(h,4.3f,0),f.P(h,.48f,0),f.N);f.Box(Part.Ashlar,-h-.25f,h+.25f,.48f,.95f,0,.25f);Cornice(f,h,4.2f,.6f,Part.Ashlar,false);if(side==2)continue;f.Box(Part.Bronze,-h+.6f,h-.6f,1.5f,3.8f,0,.05f);for(int k=0;k<5;k++){float a=-h+1.2f+k*(2*h-2.4f)/4;f.Box(Part.Bronze,a-.24f,a+.24f,1.7f,3.0f,.05f,.13f);f.Rod(Part.Bronze,f.P(a,3.2f,.02f),f.P(a,3.2f,.15f),.19f,.15f,10);}}
                on(Part.Ashlar).Quad(new Vector3(mx-3.6f,Base+4.75f,kz-3.3f),new Vector3(mx-3.6f,Base+4.75f,kz+3.3f),new Vector3(mx+3.6f,Base+4.75f,kz+3.3f),new Vector3(mx+3.6f,Base+4.75f,kz-3.3f),Vector3.up);on(Part.Gold).Box(mx-2.7f,mx+2.7f,Base+4.75f,Base+5.0f,kz-2.6f,kz+2.6f);on(Part.Gold).Figure(SpatialCitySculpture.King,new Vector3(mx,Base+5.0f,kz),0,3.0f);
            });
            Named(CityBoard.King,2,kz-3.24f,mx,2.6f,5);foreach(int i in new[]{-1,1}){Shine(mx+i*4.6f,.7f,kz-7.5f,mx,8.4f,kz,2300,22,55,Pale);Shine(mx+i*5,.7f,kz+5,mx,8,kz,1300,18,70,Pale);FlowerBed(mx+i*9.4f-1.2f,mx+i*9.4f+1.2f,kz-6,kz+6,i+1);}
            // The admiral stands high over a field of fountains.
            float az=z0+24;for(int k=0;k<3;k++)Slab(mx-4.2f+k*.45f,mx+4.2f-k*.45f,0,.17f*(k+1),az-4.2f+k*.45f,az+4.2f-k*.45f,Part.Ashlar,true);poles.Add(new StaticBoxContact(new Vector3(mx-2.2f,-.5f,az-2.2f),new Vector3(mx+2.2f,Base+17,az+2.2f)));
            Work(mx,az,false,on=>
            {
                foreach(var (side,middle,h) in Sides(mx-1.9f,mx+1.9f,az-1.9f,az+1.9f,Base)){var f=new Face(on,middle,side);f.Quad(Part.Ashlar,f.P(-h-.35f,.5f,.35f),f.P(-h,9.4f,0),f.P(h,9.4f,0),f.P(h+.35f,.5f,.35f),f.N);f.Box(Part.Ashlar,-h-.6f,h+.6f,.5f,1.5f,0,.6f);Cornice(f,h,9.2f,.8f,Part.Ashlar,false);f.Box(Part.Bronze,-h+.1f,h-.1f,2.1f,4.1f,.1f,.32f);for(int k=0;k<4;k++){float a=-h+.5f+k*(2*h-1)/3;f.Box(Part.Bronze,a-.17f,a+.17f,2.3f,3.4f,.3f,.40f);f.Rod(Part.Bronze,f.P(a,3.6f,.28f),f.P(a,3.6f,.42f),.15f,.12f,8);}}
                on(Part.Ashlar).Quad(new Vector3(mx-2.6f,Base+9.98f,az-2.6f),new Vector3(mx-2.6f,Base+9.98f,az+2.6f),new Vector3(mx+2.6f,Base+9.98f,az+2.6f),new Vector3(mx+2.6f,Base+9.98f,az-2.6f),Vector3.up);on(Part.Bronze).Figure(SpatialCitySculpture.Admiral,new Vector3(mx,Base+9.98f,az),0,3.1f);
            });
            Named(CityBoard.Admiral,2,az-2.18f,mx,6.6f,3.3f);foreach(int i in new[]{-1,1})Shine(mx+i*4.4f,.8f,az-4.6f,mx,13,az,5200,26,60,Pale);
            Ground_(mx-9,mx+9,az-19,az-5,Part.WallGranite,.018f);for(int i=0;i<7;i++)for(int k=0;k<5;k++){float x=mx-7.5f+i*2.5f,z=az-17+k*2.6f;Jet(x,z,.03f,1.3f+((i*3+k*5)%4)*.45f,.26f);Work(x,z,true,on=>on(Part.Metal).Disc(new Vector3(x,Base+.024f,z),Vector3.up,.16f,12));}
            // Subtle night uplighting across the Gwangdeokmun floor fountain.
            foreach(int i in new[]{-1,1})Shine(mx+i*5,.4f,az-12,mx+i*2,3.5f,az-12,1800,16,80,Pale);
            // Water runs beside the way in a shallow bed, the years of the kings cut in stone along it.
            foreach(float x in new[]{x0+7.2f,s1-7.6f}){float a=az+8,b=kz-9;Ground_(x-.35f,x+.35f,a,b,Part.Water,.022f);foreach(float e in new[]{-.55f,.35f})Slab(x+e,x+e+.2f,0,.07f,a,b,Part.Ashlar,false);}
            // Beds and trees to both sides, benches between them, lamps, flags of the city and boards.
            for(float z=z0+6;z<z1-4;z+=9)foreach(float x in new[]{x0+3,s1-3})Planter(x,z,false);for(int k=0;k<7;k++)Bench(s1-5.4f,z0+10+k*17,-1);for(int k=0;k<6;k++){Light(x0+5.2f,z0+10.5f+k*18,Vector3.right);Light(s1-5.2f,z0+19.5f+k*18,Vector3.left);}
            for(int k=0;k<4;k++)foreach(int i in new[]{-1,1}){float z=az+12+k*9;if(z>kz-10)continue;Pennant(mx+i*6.6f,z,6.6f,3+(k+(i>0?2:0))%4,i>0);}Notice(mx+7,z0+3.2f,2,new Patch(1536,512,512,768),1.5f,2.1f);Bollards(true,z0+.3f,x0+1,s1-1,1.9f,a=>Math.Abs(a-x0-7)>3);Bollards(true,z1-.5f,x0+1,s1-1,1.9f);
            Theatre((z0+z1)*.5f-26,(z0+z1)*.5f+26,s1+9,x1-1);
            {float t0=(z0+z1)*.5f-26,t1=t0+52;var h=House(s1+4,x1-1,z0+2,t0-7,21,Style.Glass,1|8,0);h.Shape=Shape.Tower;Crown(h,21);h=House(s1+4,x1-1,t1+7,z1-2,16,Style.Office,1|4,0);h.Shape=Shape.Tower;Crown(h,16);}
            Slab(x0+4.8f,x0+9.2f,0,1.75f,z0+.46f,z0+.9f,Part.Ashlar,true);Named(CityBoard.Square,2,z0+.44f,x0+7,1.15f,4);
        }
        // The theatre: wide steps, tall columns under a roof with coffers, and behind them a front of doors and lattice with light inside.
        private static void Theatre(float t0,float t1,float front,float back)
        {
            const float floor=2.2f,high=19;float mz=(t0+t1)*.5f,half=(t1-t0)*.5f,rim=front-5,wall=front+1.5f;Plinth(rim,back,t0,t1,0,floor);Stair(t0+4,t1-4,rim,1,0,floor);
            // Safety guardrails along the unstaircased 2.2m terrace wings and north/south edges.
            foreach(int e in new[]{-1,1}){float zEdge=e<0?t0+.12f:t1-.12f;Box(rim+.1f,wall,floor,floor+1.05f,zEdge-.06f,zEdge+.06f,Part.Metal);Box(rim+.06f,rim+.18f,floor,floor+1.05f,e<0?t0+.12f:t1-4,e<0?t0+4:t1-.12f,Part.Metal);}
            poles.Add(new StaticBoxContact(new Vector3(wall,-.5f,t0+1),new Vector3(back,Base+high+3,t1-1)));
            const int bays=8;float w=(2*half-4)/bays;for(int k=0;k<=bays;k++){float z=t0+2+k*w;poles.Add(new StaticBoxContact(new Vector3(front-3.25f,-.5f,z-.62f),new Vector3(front-2.0f,Base+high,z+.62f)));}
            Work((front+back)*.5f,mz,false,on=>
            {
                var f=new Face(on,new Vector3(front-2.6f,Base,mz),0);for(int k=0;k<=bays;k++)
                {
                    float a=-half+2+k*w;f.Box(Part.Ashlar,a-.85f,a+.85f,floor,floor+.5f,-.85f,.85f);f.Box(Part.Ashlar,a-.72f,a+.72f,floor+.5f,floor+.75f,-.72f,.72f);var foot=f.P(a,floor+.75f,0);on(Part.Trim).Rod(foot,foot+Vector3.up*(high-floor-1.75f),.60f,.52f,20,false);for(int j=0;j<16;j++){double t=Math.PI*j/8;var o=new Vector3((float)Math.Cos(t),0,(float)Math.Sin(t));on(Part.Trim).Rod(foot+o*.585f,foot+Vector3.up*(high-floor-1.75f)+o*.505f,.055f,.045f,4,false);}
                    foreach(var (y,s) in new[]{(high-1.0f,.62f),(high-.7f,.78f),(high-.38f,.95f)})f.Box(Part.Trim,a-s,a+s,y,y+.34f,-s,s);
                }
                // The roof: a deep beam, coffers below with lamps, a ledge that turns up at its ends as on old houses.
                float r0=front-4.6f;foreach(var (side,middle,h) in Sides(r0,back,t0-.6f,t1+.6f,Base)){var e=new Face(on,middle,side);e.Quad(Part.Trim,e.P(-h,high,0),e.P(-h,high+2.3f,0),e.P(h,high+2.3f,0),e.P(h,high,0),e.N);Cornice(e,h,high+2.1f,1.0f,Part.Trim);e.Box(Part.Trim,-h,h,high,high+.3f,-.3f,.14f);for(float a=-h+1.2f;a<h-.6f;a+=1.8f)e.Box(Part.Ashlar,a-.6f,a+.6f,high+.75f,high+1.75f,0,.05f);}
                on(Part.Yard).Quad(new Vector3(r0-.8f,Base+high+3.1f,t0-1.4f),new Vector3(r0-.8f,Base+high+3.1f,t1+1.4f),new Vector3(back+.8f,Base+high+3.1f,t1+1.4f),new Vector3(back+.8f,Base+high+3.1f,t0-1.4f),Vector3.up);for(int k=0;k<7;k++){float z=t0+5+k*6.6f;on(Part.Metal).Box(back-9,back-5.4f,Base+high+3.1f,Base+high+4.7f,z,z+3.6f);on(Part.Dark).Disc(new Vector3(back-7.2f,Base+high+4.72f,z+1.8f),Vector3.up,1.2f,16);}on(Part.TowerGlazing).Box(back-19,back-12,Base+high+3.1f,Base+high+4.4f,mz-15,mz+15);on(Part.Trim).Quad(new Vector3(r0,Base+high,t0-.6f),new Vector3(r0,Base+high,t1+.6f),new Vector3(back,Base+high,t1+.6f),new Vector3(back,Base+high,t0-.6f),Vector3.down);
                for(int k=0;k<bays;k++)for(int j=0;j<2;j++){float a=-half+2+(k+.5f)*w,d=-1.9f+j*2.5f;f.Box(Part.Dark,a-w*.36f,a+w*.36f,high-.02f,high-.005f,d-.95f,d+.95f);f.Box(Part.Lamp,a-.38f,a+.38f,high-.07f,high-.02f,d-.38f,d+.38f);}
                // The front behind the columns.
                var b=new Face(on,new Vector3(wall,Base,mz),0);foreach(var (side,middle,h) in Sides(wall,back,t0+1,t1-1,Base)){var e=new Face(on,middle,side);if(side!=0){Windows(e,-h,h,floor,high,side>1?6:12,.55f,11.2f,17.4f,.4f,Part.WallGranite,Part.Trim,false,.3f);e.Box(Part.Ashlar,-h,h,0,floor+1.2f,-.1f,.12f,false);}}
                for(int k=0;k<bays;k++)
                {
                    float a=-half+2+k*w,c=a+w;b.Box(Part.Trim,a-.5f,a+.5f,floor,high,-.9f,.10f);b.Box(Part.Trim,a+.5f,c-.5f,9.4f,10.6f,-.9f,.06f);b.Box(Part.Trim,a+.5f,c-.5f,17.8f,high,-.9f,.02f);
                    // Doors of glass and brass with a bright hall behind them.
                    b.Picture(Part.Rooms,LitRoom,a+.5f,c-.5f,floor,9.4f,-.88f);int n=4;float q=(w-1)/n;for(int j=0;j<=n;j++)b.Box(Part.Gold,a+.5f+j*q-.05f,a+.5f+j*q+.05f,floor,9.4f,-.8f,-.62f);foreach(float y in new[]{floor+2.5f,floor+4.6f})b.Box(Part.Gold,a+.5f,c-.5f,y,y+.12f,-.8f,-.62f);for(int j=0;j<n;j++)b.Rod(Part.Metal,b.P(a+.5f+(j+.86f)*q,floor+.9f,-.56f),b.P(a+.5f+(j+.86f)*q,floor+1.6f,-.56f),.022f,.022f,6);
                    // Lattice over it.
                    b.Picture(Part.Rooms,LitRoom,a+.5f,c-.5f,10.6f,17.8f,-.70f);for(int j=0;j<=14;j++){float x=a+.5f+j*(w-1)/14;b.Box(Part.Dark,x-.045f,x+.045f,10.6f,17.8f,-.45f,-.34f);}for(int j=0;j<=18;j++){float y=10.6f+j*.4f;b.Box(Part.Dark,a+.5f,c-.5f,y-.04f,y+.04f,-.44f,-.35f);}
                }
                b.Box(Part.Trim,half-2.5f,half-1.0f,floor,high,-.9f,.10f);b.Box(Part.Trim,-half+1,-half+2,floor,high,-.9f,.10f);
                foreach(int k in new[]{1,3,4,6}){float a=-half+2+(k+.5f)*w;f.Picture(Part.Boards,BannerPatch(k%4),a-1.15f,a+1.15f,high-8.6f,high-1.7f,.1f);f.On(Part.Dark).Quad(f.P(a-1.15f,high-8.6f,.09f),f.P(a-1.15f,high-1.7f,.09f),f.P(a+1.15f,high-1.7f,.09f),f.P(a+1.15f,high-8.6f,.09f),f.N*-1);foreach(float y in new[]{high-8.6f,high-1.7f})f.Rod(Part.Metal,f.P(a-1.25f,y,.1f),f.P(a+1.25f,y,.1f),.045f,.045f,6);}
                // Place performance posters on the unstepped flanking plinth walls outside the grand staircase.
                for(int k=0;k<4;k++){float a=(k<2?-half+1.2f+k*1.6f:half-2.8f+(k-2)*1.6f);f.Picture(Part.Boards,PosterPatch(k),a-.7f,a+.7f,.35f,1.95f,2.44f);f.Box(Part.Dark,a-.78f,a+.78f,.28f,2.02f,2.39f,2.43f);}
            });
            Named(CityBoard.Theatre,0,front-4.62f,mz,20.35f,8);foreach(int i in new[]{-1,1}){Shine(front-1,floor+.3f,mz+i*8,front-1,high,mz+i*11,3600,24,130);Shine(front-1,floor+.3f,mz+i*19,front-1,high,mz+i*18,3600,24,130);Light(rim-7.5f,mz+i*25.4f,Vector3.left);}
        }
    }
}
