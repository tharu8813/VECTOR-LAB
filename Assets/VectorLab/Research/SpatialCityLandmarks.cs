using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The places by which everybody knows the new centre: the palace at the end of the boulevard, the square before its gate, the city
    // hall behind its round lawn, and the great station with the old one beside it. All are drawn here, after what is to be seen there.
    public static partial class SpatialCityScenery
    {
        // Names on CitySign.png, two in a row, eight rows; tools/SurfaceMaps/citysign.cjs draws them.
        public enum CityBoard { Station, OldStation, Hall, Gate, Throne, Theatre, Library, Pavilion, SecondGate, Square, Lawn, Trains, King, Admiral, Palace, Bus }
        private static void CityName(MapBuilder b,int side,float plane,float middle,float y,float wide,int sign){float high=wide/4,u=sign%2*.5f,v=1-(sign/2+1)/8f;const float e=.001f;b.Picture(side,plane,middle-wide*.5f,middle+wide*.5f,y-high*.5f,y+high*.5f,u+e,u+.5f-e,v+e,v+.125f-e);}
        private static void Named(CityBoard what,int side,float plane,float middle,float y,float wide)=>plates.Add((side,plane,middle,Base+y,wide,(int)what,true));
        private static void Landmark(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            // As with the schools, the dice of the town go on as they did under the first landmarks, so that nothing else moves when one of these changes.
            bool palace=z1>300,station=z0<-300,hall=b.I0==24;var kept=dice;for(int k=palace?959:station?17:hall?10:32;k>0;k--)kept.Next();dice=new Dice(4200+b.I0*10+b.J0);
            try{if(palace)Palace(x0,x1,z0,z1);else if(station)Terminal(x0,x1,z0,z1);else if(hall)CityHall(x0,x1,z0,z1);else Square_(x0,x1,z0,z1);}finally{dice=kept;}
        }
        private static void Ground_(float x0,float x1,float z0,float z1,Part part,float y=.010f)=>sheets.Add((x0,x1,z0,z1,Base+y,part));
        private static void Pillar(float x,float z,float y0,float y1,float r,Part part,bool solid=true)
        {
            bars.Add((new Vector3(x,Base+y0,z),new Vector3(x,Base+y1,z),r,r,part,10));if(solid)poles.Add(new StaticBoxContact(new Vector3(x-r,y0>2?Base+y0-.2f:-.5f,z-r),new Vector3(x+r,Base+Math.Min(y1,y0+3),z+r)));
        }

        // ---- the great station ----

        private static void Terminal(float x0,float x1,float z0,float z1)
        {
            float plaza=x1-46;Ground_(x0,plaza,z0,z1,Part.Yard,.004f);Ground_(plaza,x1,z0,z1,Part.Plaza,.006f);
            float o0=z0+6,o1=o0+66,front=plaza-1,back=front-24,mz=(o0+o1)*.5f;OldStation(back,front,o0,o1);
            // The new one: a hall of glass under a roof that swings up over the square, carried by slanting posts.
            float n0=o1+9,n1=z1-3,f=plaza+2,b0=x0+66,nz=(n0+n1)*.5f;Func<float,float> stationRoof=at=>{float t=(at-b0)/(f+7-b0);return 17.4f+5.4f*(float)Math.Sin(t*Math.PI*.92f)+4.2f*t*t;};Concourse(plaza-34,f-5,n0+3,n1-3,nz,stationRoof);
            {const int parts=14;float[] y=new float[parts+1],x=new float[parts+1];for(int k=0;k<=parts;k++){float t=k/(float)parts;x[k]=b0+(f+7-b0)*t;y[k]=stationRoof(x[k]);}for(int k=0;k<parts;k++){Vector3 P(int j,float z,float up)=>new Vector3(x[j],Base+y[j]+up,z);var way=new Vector3(-(y[k+1]-y[k]),x[k+1]-x[k],0).normalized;slopes.Add((P(k,n0,.5f),P(k,n1,.5f),P(k+1,n1,.5f),P(k+1,n0,.5f),way,Part.Metal));slopes.Add((P(k,n0,0),P(k,n1,0),P(k+1,n1,0),P(k+1,n0,0),way*-1,Part.Trim));foreach(int e in new[]{0,1}){float z=e==0?n0:n1;slopes.Add((P(k,z,0),P(k,z,.5f),P(k+1,z,.5f),P(k+1,z,0),new Vector3(0,0,e*2-1),Part.Trim));}}
             slopes.Add((new Vector3(f+7,Base+y[parts],n0),new Vector3(f+7,Base+y[parts]+.5f,n0),new Vector3(f+7,Base+y[parts]+.5f,n1),new Vector3(f+7,Base+y[parts],n1),Vector3.right,Part.Trim));
             float colTop=stationRoof(f+4.5f)+.05f;
             for(int k=0;k<=5;k++){float z=n0+4+k*(n1-n0-8)/5;var foot=new Vector3(f-1,Base,z);bars.Add((foot,new Vector3(f+4.5f,Base+colTop,z),.38f,.28f,Part.Trim,12));poles.Add(new StaticBoxContact(foot+new Vector3(-.4f,-.5f,-.4f),foot+new Vector3(.5f,3,.4f)));}}
            Box(f-4.7f,f-4.4f,9.6f,13.4f,nz-8.6f,nz+8.6f,Part.Dark);Named(CityBoard.Station,1,f-4.38f,nz,11.5f,14);
            // The hall goes on over the tracks on structural platform piers, with glazed concourse walls.
            float deck1=plaza-34,deck0=x0+14;Box(deck0,deck1,8.6f,9.4f,n0+8,n1-8,Part.Trim);
            for(float z=n0+8;z<n1-8.1f;z+=n1-n0-16.3f){Box(deck0,deck1,9.4f,10.4f,z,z+.3f,Part.Trim);Box(deck0,deck1,10.4f,15.6f,z+.04f,z+.26f,Part.LitGlass);Box(deck0,deck1,15.6f,16.4f,z,z+.3f,Part.Trim);}
            Box(deck0,deck0+.3f,9.4f,16.4f,n0+8,n1-8,Part.LitGlass);Box(deck0-1,deck1+1,16.4f,17.1f,n0+7,n1-7,Part.Metal);
            for(float x=deck0+4;x<deck1;x+=8.2f)foreach(float z in new[]{n0+9,n1-9})Box(x-.08f,x+.08f,9.4f,16.4f,z<nz?n0+7.9f:n1-8.1f,z<nz?n0+8.1f:n1-7.9f,Part.Metal);
            for(int k=0;k<4;k++){float pm=x0+13+k*21f;if(pm<deck0||pm>deck1)continue;foreach(float pz in new[]{n0+12,nz,n1-12})Pillar(pm,pz,.95f,8.65f,.48f,Part.Trim,true);}
            // Tracks from one end of the yard to the other: beds of stones, rails, platforms with roofs, and trains that wait.
            float y0=z0+1.5f,y1=z1-1.5f;Slab(x0,x0+.3f,0,2.6f,z0,z1,Part.Wall,true);foreach(float z in new[]{z0,z1-.3f})Slab(x0+.3f,z<nz-40?back-1:deck1,0,2.6f,z,z+.3f,Part.Wall,true);Slab(deck1+.02f,deck1+.3f,0,2.6f,o1+1,n0+3,Part.Wall,true);Slab(back-1.2f,back-.9f,0,2.6f,z0,o1+1,Part.Wall,true);Slab(back-1.2f,deck1+.3f,0,2.6f,o1+.8f,o1+1.1f,Part.Wall,true);
            for(int k=0;k<4;k++)
            {
                float m=x0+13+k*21f;foreach(int i in new[]{-1,1})
                {
                    float r=m+i*6.6f;if(r+2.4f>back-1.4f)continue;Ground_(r-2.1f,r+2.1f,y0,y1,Part.Cobbles,.02f);foreach(float e in new[]{-.72f,.72f})Box(r+e-.04f,r+e+.04f,.06f,.20f,y0,y1,Part.Metal);for(float z=y0+.6f;z<y1;z+=1.6f)Box(r-1.25f,r+1.25f,.02f,.07f,z-.13f,z+.13f,Part.Wood);foreach(float z in new[]{y0+.6f,y1-.6f}){Box(r-1.2f,r+1.2f,.6f,1.1f,z-.2f,z+.2f,Part.Red);foreach(float e in new[]{-.8f,.8f})Box(r+e-.1f,r+e+.1f,0,1.1f,z-.15f,z+.15f,Part.Metal);}
                }
                if(m+4.4f>back-1.4f)continue;Slab(m-4,m+4,0,.95f,y0+10,y1-6,Part.Pavement,true);foreach(float e in new[]{-3.7f,3.4f})Box(m+e,m+e+.3f,.95f,.965f,y0+10,y1-6,Part.LineYellow);
                for(float z=y0+16;z<y1-10;z+=9){Pillar(m,z,.95f,4.9f,.16f,Part.Metal,false);bars.Add((new Vector3(m,Base+4.5f,z),new Vector3(m-3.6f,Base+5.3f,z),.09f,.07f,Part.Metal,6));bars.Add((new Vector3(m,Base+4.5f,z),new Vector3(m+3.6f,Base+5.3f,z),.09f,.07f,Part.Metal,6));if((int)(z/9)%2==0)Box(m-1.6f,m+1.6f,4.2f,4.28f,z-.12f,z+.12f,Part.Lamp);}
                foreach(int i in new[]{-1,1})slopes.Add((new Vector3(m,Base+5.0f,y0+12),new Vector3(m,Base+5.0f,y1-8),new Vector3(m+i*4,Base+5.5f,y1-8),new Vector3(m+i*4,Base+5.5f,y0+12),new Vector3(-i*.12f,1,0).normalized,Part.RoofTile));foreach(int i in new[]{-1,1})slopes.Add((new Vector3(m,Base+4.9f,y0+12),new Vector3(m,Base+4.9f,y1-8),new Vector3(m+i*4,Base+5.4f,y1-8),new Vector3(m+i*4,Base+5.4f,y0+12),new Vector3(i*.12f,-1,0).normalized,Part.Trim));
            }
            // Overhead catenary masts and contact wires across the electrified rail yard.
            for(float cz=y0+18;cz<y1-14;cz+=28)
            {
                if(cz>n0+6&&cz<n1-6)continue;
                Pillar(x0+2,cz,0,6.6f,.14f,Part.Metal,false);
                float endX=Math.Min(back-2.4f,x0+13+3*21f+9f);
                Pillar(endX,cz,0,6.6f,.14f,Part.Metal,false);
                bars.Add((new Vector3(x0+2,Base+6.2f,cz),new Vector3(endX,Base+6.2f,cz),.06f,.06f,Part.Metal,6));
                bars.Add((new Vector3(x0+2,Base+5.7f,cz),new Vector3(endX,Base+5.7f,cz),.035f,.035f,Part.Metal,5));
            }
            foreach(var (track,from,cars,kind) in new[]{(0,y0+4f,5,0),(3,y0+12f,5,1),(4,y0+3f,5,0)}){float r=x0+13+track/2*21f+(track%2==0?-6.6f:6.6f);if(r+2.4f<back-1.4f)Express(r,from,cars,kind,y1-2);}
            // Before it people wait for the bus and for each other: trees in beds, lamps, benches, flags, a fountain with jets.
            for(int k=0;k<9;k++){float z=z0+10+k*17.5f;foreach(float x in new[]{x1-4,x1-18})if(Math.Abs(z-mz)>9||x>x1-9)Planter(x,z,false);if(k%2==0)Bench(x1-11,z,1);else Bench(x1-14.6f,z+4,-1);if(k%3==1)Light(x1-24,z,Vector3.right);else if(k%3==0)Light(x1-8.4f,z+6,Vector3.left);}
            Fountain(x1-24,n0-4.5f,5,2.4f);for(int k=0;k<3;k++)Mast(x1-31,mz+13+k*4,11,k==1?0:1);Notice(x1-27,nz-12,1,new Patch(1536,512,512,768),1.5f,2.1f);foreach(int i in new[]{-1,1})FlowerBed(x1-31,x1-23.5f,mz+i*17-.9f,mz+i*17+.9f,i+1);Bollards(false,x1-.35f,z0+1,z1-1,2.0f,a=>Math.Abs(a-nz)>3.4f);
            Slab(x1-1.2f,x1-.8f,0,1.75f,nz-2.3f,nz+2.3f,Part.Ashlar,true);Named(CityBoard.Bus,1,x1-.78f,nz,1.15f,4);
            foreach(int i in new[]{-1,1}){Shine(front+14,.5f,mz+i*9,front,8,mz+i*7,8500,34,85);Shine(front+9,.5f,mz+i*26,front,7,mz+i*25,6000,28,95);Shine(f+3,.5f,nz+i*20,f-2,20,nz+i*18,5200,34,100,Pale);}
        }
        // The old station: brick with bands of pale stone, great round windows, a dome of copper and a clock over the way in.
        private static void OldStation(float back,float front,float o0,float o1)
        {
            const float wall=12.2f;float mz=(o0+o1)*.5f,mx=(back+front)*.5f;var brick=Part.WallRedBrick;poles.Add(new StaticBoxContact(new Vector3(back,-.5f,o0),new Vector3(front,Base+wall+3,o1)));poles.Add(new StaticBoxContact(new Vector3(back,-.5f,mz-10.5f),new Vector3(front-.6f,Base+24,mz+10.5f)));
            foreach(int i in new[]{-1,1})poles.Add(new StaticBoxContact(new Vector3(front-1,-.5f,mz+i*9.2f-1.6f),new Vector3(front+3.0f,Base+17,mz+i*9.2f+1.6f)));foreach(float z in new[]{mz-6.6f,mz-2.2f,mz+2.2f,mz+6.6f})poles.Add(new StaticBoxContact(new Vector3(front-1,-.5f,z-.65f),new Vector3(front+2.2f,Base+17,z+.65f)));
            foreach(int i in new[]{-1,1})poles.Add(new StaticBoxContact(new Vector3(front+5.3f,-.5f,mz+i*7.6f-.3f),new Vector3(front+5.9f,Base+5.6f,mz+i*7.6f+.3f)));
            Work(mx,mz,false,on=>
            {
                // Low wings between two taller houses at the ends.
                void House_(float a0,float a1,float d,float high,int across,int along,bool ends)
                {
                    foreach(var (side,middle,h) in Sides(back+.4f-d,front-.4f+d,a0,a1,Base))
                    {
                        if(side>1&&!ends)continue;var f=new Face(on,middle,side);int n=side>1?across:along;Windows(f,-h,h,1.1f,6.4f,n,.92f,2.2f,5.5f,.36f,brick,Part.Trim,true,.35f);Windows(f,-h,h,6.4f,high,n,.84f,7.5f,high-1.6f,.36f,brick,Part.Trim,false,.3f);
                        f.Box(Part.Ashlar,-h-.25f,h+.25f,0,1.1f,-.2f,.25f,false);f.Box(Part.Trim,-h-.14f,h+.14f,6.2f,6.62f,-.1f,.16f);Cornice(f,h,high-.1f,.7f,Part.Trim);float w=2*h/n;
                        for(int i=0;i<n;i++){float m=-h+(i+.5f)*w;f.Box(Part.Trim,m-1.12f,m+1.12f,5.5f,5.78f,0,.14f);f.Box(Part.Trim,m-.17f,m+.17f,5.35f,6.0f,0,.20f);f.Box(Part.Trim,m-1.12f,m+1.12f,high-1.6f,high-1.28f,0,.14f);foreach(int e in new[]{-1,1})f.Box(Part.Trim,m+e*1.02f-.13f,m+e*1.02f+.13f,7.5f,high-1.6f,0,.09f);}
                        for(int i=0;i<=n;i++){float a=Math.Max(-h+.22f,Math.Min(h-.22f,-h+i*w));f.Box(brick,a-.22f,a+.22f,1.1f,high-.1f,0,.16f);}
                        // Pale stones at the corners, long and short.
                        foreach(int e in new[]{-1,1})for(int k=0;k<(int)((high-1.2f)/.62f);k++){float l=k%2==0?.72f:.46f;f.Box(Part.Trim,e<0?-h-.03f:h-l,e<0?-h+l:h+.03f,1.12f+k*.62f,1.12f+k*.62f+.56f,0,.19f);}
                    }
                }
                void Slate(float a0,float a1,float d,float y,float rise)
                {
                    foreach(var (side,middle,h) in Sides(back-.2f-d,front+.2f+d,a0,a1,Base)){var f=new Face(on,middle,side);float inw=rise*.62f;f.Quad(Part.RoofGreen,f.P(-h,y,0),f.P(-h+inw,y+rise,-inw),f.P(h-inw,y+rise,-inw),f.P(h,y,0),f.N+Vector3.up*.6f);for(float a=-h+.8f;a<h;a+=.8f){float t=Math.Min(1,(h-Math.Abs(a))/inw);f.Rod(Part.RoofGreen,f.P(a,y,.02f),f.P(a,y+rise*t,.02f-inw*t),.04f,.04f,4);}f.Box(Part.Trim,-h+inw-.1f,h-inw+.1f,y+rise-.1f,y+rise+.16f,-inw-.12f,-inw+.12f);}
                    float g=rise*.62f;on(Part.RoofGreen).Quad(new Vector3(back-.2f-d+g,Base+y+rise,a0+g),new Vector3(back-.2f-d+g,Base+y+rise,a1-g),new Vector3(front+.2f+d-g,Base+y+rise,a1-g),new Vector3(front+.2f+d-g,Base+y+rise,a0+g),Vector3.up);
                }
                House_(o0+9.2f,mz-10.5f,0,wall,5,3,false);House_(mz+10.5f,o1-9.2f,0,wall,5,3,false);Slate(o0+8,mz-9,0,wall+.5f,3.0f);Slate(mz+9,o1-8,0,wall+.5f,3.0f);foreach(float z in new[]{o0+4.6f,o1-4.6f}){House_(z-4.6f,z+4.6f,.5f,14.2f,5,2,true);Slate(z-4.9f,z+4.9f,.4f,14.7f,3.6f);}
                foreach(int e in new[]{-1,1})for(int k=0;k<2;k++){float z=mz+e*(14.4f+k*5.6f);on(Part.Trim).Box(front-2.6f,front-.7f,Base+wall+1f,Base+wall+2.9f,z-.8f,z+.8f,true);on(Part.RoofGreen).Box(front-3f,front-.5f,Base+wall+2.9f,Base+wall+3.15f,z-1,z+1,true);on(Part.TowerGlazing).Quad(new Vector3(front-.69f,Base+wall+1.25f,z-.5f),new Vector3(front-.69f,Base+wall+2.6f,z-.5f),new Vector3(front-.69f,Base+wall+2.6f,z+.5f),new Vector3(front-.69f,Base+wall+1.25f,z+.5f),Vector3.right);}

                // The middle: three doors under a canopy, one great round window, the clock, a gable between two turrets.
                const float high=16.6f;var c=new Face(on,new Vector3(front+2.2f,Base,mz),1);Vaulted(on,new Vector3(front+2.2f,Base,mz),1,-9,9,6.4f,2.8f,Part.Ashlar,Part.Trim,(-4.4f,1.5f,3.0f),(0,1.5f,3.0f),(4.4f,1.5f,3.0f));
                c.Quad(Part.WallPlaster,c.P(-9,0,-2.85f),c.P(-9,6.4f,-2.85f),c.P(9,6.4f,-2.85f),c.P(9,0,-2.85f),c.N);foreach(float a in new[]{-4.4f,0,4.4f}){c.Picture(Part.Rooms,LitRoom,a-1.35f,a+1.35f,.05f,3.1f,-2.82f);foreach(float x in new[]{-1.4f,-.05f,1.3f})c.Box(Part.Wood,a+x,a+x+.1f,0,3.2f,-2.85f,-2.72f);foreach(float y in new[]{1.0f,3.1f})c.Box(Part.Wood,a-1.4f,a+1.4f,y,y+.12f,-2.85f,-2.72f);c.Box(Part.Lamp,a-.15f,a+.15f,4.2f,4.5f,-1.5f,-1.2f);}
                Arch(c,0,8.0f,6.2f,.9f);
                foreach(int e in new[]{-1,1}){var t=new Vector3(front+1.4f,Base,mz+e*9.2f);foreach(var (side,middle,h) in Sides(t.x-1.6f,t.x+1.6f,t.z-1.6f,t.z+1.6f,Base)){var f=new Face(on,middle,side);f.Quad(brick,f.P(-h,1.1f,0),f.P(-h,17.2f,0),f.P(h,17.2f,0),f.P(h,1.1f,0),f.N);f.Box(Part.Ashlar,-h-.2f,h+.2f,0,1.1f,-.1f,.2f,false);foreach(float y in new[]{3.2f,5.4f,7.6f,9.8f,12.0f,14.2f})f.Box(Part.Trim,-h-.06f,h+.06f,y,y+.45f,-.1f,.07f);foreach(float y in new[]{8.4f,12.8f}){f.Box(Part.Trim,-.55f,.55f,y,y+.98f,0,.08f);f.Quad(Part.TowerGlazing,f.P(-.38f,y+.12f,.085f),f.P(-.38f,y+.86f,.085f),f.P(.38f,y+.86f,.085f),f.P(.38f,y+.12f,.085f),f.N);}Cornice(f,h,17.1f,.6f,Part.Trim);f.Quad(Part.RoofGreen,f.P(-h-.4f,17.7f,.4f),f.P(0,21.4f,-1.6f),f.P(0,21.4f,-1.6f),f.P(h+.4f,17.7f,.4f),f.N+Vector3.up*.4f);}on(Part.Gold).Rod(new Vector3(t.x,Base+21.2f,t.z),new Vector3(t.x,Base+22.6f,t.z),.07f,.02f,6);}
                foreach(int side in new[]{0,2,3}){float sx0=back+2,sx1=front+1.2f;var f=side==0?new Face(on,new Vector3(sx0,Base,mz),0):new Face(on,new Vector3((sx0+sx1)*.5f,Base,side==2?mz-10.4f:mz+10.4f),side);float h=side==0?10.4f:(sx1-sx0)*.5f;float yLow=side==0?0:6;f.Quad(brick,f.P(-h,yLow,0),f.P(-h,high,0),f.P(h,high,0),f.P(h,yLow,0),f.N);if(side==0)f.Box(Part.Ashlar,-h-.2f,h+.2f,0,1.1f,-.2f,.2f,false);Cornice(f,h,high-.1f,.8f,Part.Trim);}
                on(Part.RoofGreen).Quad(new Vector3(back+1.4f,Base+high+.7f,mz-11),new Vector3(back+1.4f,Base+high+.7f,mz+11),new Vector3(front+2.0f,Base+high+.7f,mz+11),new Vector3(front+2.0f,Base+high+.7f,mz-11),Vector3.up);
                Cornice(c,8,high-.1f,.8f,Part.Trim);c.Box(Part.Trim,-7.6f,7.6f,high+.7f,high+1.5f,-.6f,.1f);
                void Arch(Face w,float a,float y,float r,float depth)
                {
                    const int parts=24;for(int k=0;k<parts;k++){double t0=Math.PI*(1-k/(double)parts),t1=Math.PI*(1-(k+1)/(double)parts);float p=a+(float)Math.Cos(t0)*r,q=a+(float)Math.Cos(t1)*r,u=y+(float)Math.Sin(t0)*r,v=y+(float)Math.Sin(t1)*r;w.Quad(brick,w.P(p,u,0),w.P(p,high,0),w.P(q,high,0),w.P(q,v,0),w.N);var inn=w.R*-(float)Math.Cos((t0+t1)*.5)+Vector3.up*-(float)Math.Sin((t0+t1)*.5);w.Quad(Part.Trim,w.P(p,u,0),w.P(q,v,0),w.P(q,v,-depth),w.P(p,u,-depth),inn);
                        // Two rings of stone round it, one further out than the other.
                        foreach(var (ra,rb,o) in new[]{(1.0f,1.09f,.22f),(1.09f,1.17f,.12f)}){Vector3 V(double t,float g,float z)=>w.P(a+(float)Math.Cos(t)*r*g,y+(float)Math.Sin(t)*r*g,z);w.Quad(Part.Trim,V(t0,ra,o),V(t0,rb,o),V(t1,rb,o),V(t1,ra,o),w.N);w.Quad(Part.Trim,V(t0,rb,0),V(t0,rb,o),V(t1,rb,o),V(t1,rb,0),inn*-1);w.Quad(Part.Trim,V(t0,ra,0),V(t0,ra,o),V(t1,ra,o),V(t1,ra,0),inn);}
                        // The pane, in slices like a fan.
                        var o_=w.P(a,y,-depth);var pic=LitRoom;Vector3 T(double t)=>new Vector3(pic.U0+(pic.U1-pic.U0)*(.5f+.5f*(float)Math.Cos(t)),pic.V0+(pic.V1-pic.V0)*(float)Math.Sin(t),0);w.On(Part.Rooms).Quad(o_,w.P(p,u,-depth),w.P(q,v,-depth),w.P(q,v,-depth),w.N,T(0)+new Vector3(-(pic.U1-pic.U0)*.5f,0,0),T(t0),T(t1),T(t1));}
                    foreach(int e in new[]{-1,1})w.Quad(brick,w.P(e<0?a-9:a+r,6.4f,0),w.P(e<0?a-9:a+r,high,0),w.P(e<0?a-r:a+9,high,0),w.P(e<0?a-r:a+9,6.4f,0),w.N);w.Quad(brick,w.P(a-r,6.4f,0),w.P(a-r,y,0),w.P(a+r,y,0),w.P(a+r,6.4f,0),w.N);w.Quad(Part.Trim,w.P(a-r,y,0),w.P(a-r,y,-depth),w.P(a+r,y,-depth),w.P(a+r,y,0),Vector3.up);w.Box(Part.Trim,a-r-.5f,a+r+.5f,y-.3f,y,-.1f,.3f);
                    for(int k=1;k<8;k++){double t=Math.PI*k/8;w.Rod(Part.Trim,w.P(a,y,-depth+.06f),w.P(a+(float)Math.Cos(t)*r,y+(float)Math.Sin(t)*r,-depth+.06f),.08f,.08f,5);}foreach(float g in new[]{.36f,.70f})for(int k=0;k<16;k++){double t0=Math.PI*k/16,t1=Math.PI*(k+1)/16;w.Rod(Part.Trim,w.P(a+(float)Math.Cos(t0)*r*g,y+(float)Math.Sin(t0)*r*g,-depth+.07f),w.P(a+(float)Math.Cos(t1)*r*g,y+(float)Math.Sin(t1)*r*g,-depth+.07f),.07f,.07f,5);}
                }
                // The clock in the gable.
                {float y=high+1.5f;c.Box(Part.Trim,-2.6f,2.6f,y,y+3.6f,-.9f,.1f);c.Quad(Part.Trim,c.P(-3.1f,y+3.6f,.12f),c.P(0,y+5.2f,.12f),c.P(0,y+5.2f,.12f),c.P(3.1f,y+3.6f,.12f),c.N);foreach(int e in new[]{-1,1})c.Quad(Part.RoofGreen,c.P(e*3.2f,y+3.55f,.3f),c.P(0,y+5.3f,.3f),c.P(0,y+5.3f,-1.1f),c.P(e*3.2f,y+3.55f,-1.1f),Vector3.up+c.R*(e*.5f));Dial(c.At(0,y+1.9f,.1f),1.35f);}
                // The canopy of iron and glass.
                c.Box(Part.Metal,-8,8,5.7f,5.9f,0,3.6f);c.Box(Part.RoofGreen,-8.1f,8.1f,5.6f,6.0f,3.55f,3.75f);for(int k=0;k<=8;k++)c.Box(Part.Metal,-8+k*2-.05f,-8+k*2+.05f,5.5f,5.7f,0,3.6f);foreach(int e in new[]{-1,1}){c.Rod(Part.Metal,c.P(e*7.6f,0,3.4f),c.P(e*7.6f,5.6f,3.4f),.11f,.09f,12);c.Rod(Part.Metal,c.P(e*7.6f,0,3.4f),c.P(e*7.6f,.5f,3.4f),.22f,.16f,12);}
                // The dome: a drum with windows, ribs of copper and a lantern.
                var d=new Vector3(mx+2,Base+high+.7f,mz);Turned(on(Part.Trim),d,(8.4f,0),(8.4f,.5f),(7.9f,.6f),(7.9f,3.0f),(8.5f,3.1f),(8.5f,3.5f));for(int k=0;k<16;k++){double t=2*Math.PI*k/16;var o=new Vector3((float)Math.Cos(t),0,(float)Math.Sin(t));var r=Vector3.Cross(Vector3.up,o);var p=d+o*7.96f;on(Part.TowerGlazing).Quad(p-r*.62f+Vector3.up*.9f,p-r*.62f+Vector3.up*2.6f,p+r*.62f+Vector3.up*2.6f,p+r*.62f+Vector3.up*.9f,o);foreach(int e in new[]{-1,1})on(Part.Trim).Rod(p+r*(e*.78f)+Vector3.up*.6f,p+r*(e*.78f)+Vector3.up*3.0f,.13f,.13f,6,false);on(Part.Trim).Rod(p-r*.7f+Vector3.up*2.65f,p+r*.7f+Vector3.up*2.65f,.09f,.09f,5);}
                var line=new (float,float)[11];for(int k=0;k<=10;k++){double t=Math.PI*.5*k/10;line[k]=(Math.Max(1.0f,8.3f*(float)Math.Cos(t)),3.5f+7.2f*(float)Math.Sin(t));}Turned(on(Part.RoofGreen),d,line);for(int k=0;k<24;k++){double t=2*Math.PI*k/24;var o=new Vector3((float)Math.Cos(t),0,(float)Math.Sin(t));for(int j=0;j<9;j++)on(Part.RoofGreen).Rod(d+o*line[j].Item1+Vector3.up*line[j].Item2,d+o*line[j+1].Item1+Vector3.up*line[j+1].Item2,.09f,.09f,4,false);}
                Turned(on(Part.Trim),d,(1.3f,10.5f),(1.3f,10.8f),(1.0f,10.9f),(1.0f,12.6f),(1.35f,12.7f),(1.3f,12.95f));for(int k=0;k<8;k++){double t=Math.PI*k/4;var o=new Vector3((float)Math.Cos(t),0,(float)Math.Sin(t));on(Part.Dark).Disc(d+o*1.02f+Vector3.up*11.8f,o,.26f,8);}Turned(on(Part.RoofGreen),d,(1.4f,12.95f),(1.05f,13.6f),(.35f,14.2f),(.05f,16.2f));
            });
            Named(CityBoard.OldStation,1,front+5.98f,mz,6.65f,5.6f);Box(front+5.75f,front+5.95f,5.9f,7.4f,mz-2.9f,mz+2.9f,Part.Dark);
        }
        // The face of a clock on a front, ten past ten.
        private static void Dial(Face f,float r)
        {
            void Ring(Part p,float d0,float d1,float size)=>f.Rod(p,f.P(0,0,d0),f.P(0,0,d1),size,size,32,true);Ring(Part.Dark,0,.12f,r*1.14f);Ring(Part.Lamp,.12f,.14f,r);for(int k=0;k<12;k++)Hand(Math.PI*k/6,r*.72f,r*.90f,k%3==0?.055f:.03f,.145f);Hand(5.3,-r*.12f,r*.52f,.06f,.155f);Hand(1.05,-r*.14f,r*.78f,.04f,.16f);
            void Hand(double t,float a,float b,float w,float d){float s=(float)Math.Sin(t),q=(float)Math.Cos(t);w*=r;f.Quad(Part.Dark,f.P(s*a-q*w,q*a+s*w,d),f.P(s*b-q*w,q*b+s*w,d),f.P(s*b+q*w,q*b-s*w,d),f.P(s*a+q*w,q*a-s*w,d),f.N);}
        }
        // The hall of the new station, open to the square: counters, shops, benches, the board of the trains and the gates to them.
        private static void Concourse(float x0,float x1,float z0,float z1,float mz,Func<float,float> roof)
        {
            const float high=17,floor=.03f;float half=(z1-z0)*.5f,deep=x1-x0,mx=(x0+x1)*.5f;Ground_(x0,x1+.2f,z0,z1,Part.Plaza,floor);
            poles.Add(new StaticBoxContact(new Vector3(x0-.4f,-.5f,z0),new Vector3(x0,Base+high,z1)));foreach(float z in new[]{z0,z1})poles.Add(new StaticBoxContact(new Vector3(x0,-.5f,z-.15f),new Vector3(x1,Base+high,z+.15f)));
            // Doors: five gaps in the glass between the posts outside, always open.
            var doors=new[]{mz-27.2f,mz-13.6f,mz,mz+13.6f,mz+27.2f};float at=z0;foreach(float d in doors){poles.Add(new StaticBoxContact(new Vector3(x1-.1f,-.5f,at),new Vector3(x1+.2f,Base+high,d-1.9f)));poles.Add(new StaticBoxContact(new Vector3(x1-.1f,Base+2.9f,d-1.9f),new Vector3(x1+.2f,Base+high,d+1.9f)));at=d+1.9f;}poles.Add(new StaticBoxContact(new Vector3(x1-.1f,-.5f,at),new Vector3(x1+.2f,Base+high,z1)));
            void Solid(Face f,float a0,float a1,float y,float d0,float d1){var p=f.P(a0,0,d0);var q=f.P(a1,0,d1);poles.Add(new StaticBoxContact(new Vector3(Math.Min(p.x,q.x),-.5f,Math.Min(p.z,q.z)),new Vector3(Math.Max(p.x,q.x),Base+y,Math.Max(p.z,q.z))));}
            var b=new Face(null,new Vector3(x0,Base,mz),1);foreach(int e in new[]{-1,1}){Solid(b,e*23-9,e*23+9,1.1f,3.0f,3.8f);for(int k=0;k<3;k++)Solid(b,e*9f-2.4f,e*9f+2.4f,.46f,11.5f+k*3.4f,12.6f+k*3.4f);}Solid(b,-2,2,1.1f,15,17.4f);
            foreach(int e in new[]{-1,1})for(int k=0;k<4;k++){float a=x0+.6f+k*(deep-1.2f)/4,c=a+(deep-1.2f)/4-.4f;poles.Add(new StaticBoxContact(new Vector3(a,-.5f,e<0?z0:z1-2.7f),new Vector3(c,Base+3.3f,e<0?z0+2.7f:z1)));}foreach(float a in new[]{-30f,-15f,15f,30f}){float z=mz+a;poles.Add(new StaticBoxContact(new Vector3(mx-.5f,-.5f,z-.5f),new Vector3(mx+.5f,Base+high,z+.5f)));}for(int k=0;k<=8;k++)Solid(b,-10+k*2.5f-.18f,-10+k*2.5f+.18f,1.05f,1.6f,3.0f);
            Work(mx,mz,false,on=>
            {
                var g=new Face(on,new Vector3(x1,Base,mz),1);int n=(int)Math.Round(2*half/2.0);float w=2*half/n;bool Door(float a){foreach(float d in doors)if(Math.Abs(a-(d-mz)*-1)<1.9f||Math.Abs(a+(d-mz)*-1)<1.9f)return true;return false;}
                // Panes two metres wide in frames of steel, a band of doors, fins that stand out.
                for(int i=0;i<n;i++){float a=-half+i*w,c=a+w;for(int k=0;k<4;k++){float y0=k==0?0:k*4.25f,y1=(k+1)*4.25f;if(k==0&&Door((a+c)*.5f))y0=2.9f;foreach(int s in new[]{-1,1})g.Quad(Part.ShopGlass,g.P(a,y0,s*.01f),g.P(a,y1,s*.01f),g.P(c,y1,s*.01f),g.P(c,y0,s*.01f),g.N*s);}}
                for(int i=0;i<=n;i++){float a=-half+i*w;bool foot=Door(a);g.Box(Part.Metal,a-.05f,a+.05f,foot?2.9f:0,high,-.16f,.10f);if(i%4==0&&!foot)g.Box(Part.Trim,a-.09f,a+.09f,0,high,-.7f,.34f);}foreach(float y in new[]{2.9f,4.25f,8.5f,12.75f,16.9f})g.Box(Part.Metal,-half,half,y-.08f,y+.08f,-.12f,.12f);
                foreach(float d in doors){float a=d-mz;foreach(int s in new[]{-1,1}){float e=s*a;if(s<0&&Array.IndexOf(doors,mz-a)>=0)continue;g.Box(Part.Trim,e-2.6f,e+2.6f,3.1f,3.4f,0,2.8f);g.Box(Part.Lamp,e-2.2f,e+2.2f,3.06f,3.1f,.4f,2.4f);foreach(int q in new[]{-1,1}){g.Box(Part.Metal,e+q*1.95f-.06f,e+q*1.95f+.06f,0,2.9f,-.5f,.5f);foreach(int o in new[]{-1,1})g.Quad(Part.ShopGlass,g.P(e+q*1.85f,.05f,-.9f),g.P(e+q*1.85f,2.8f,-.9f),g.P(e+q*1.85f,2.8f,.9f),g.P(e+q*1.85f,.05f,.9f),g.R*o);}}}
                // The back of the hall: stone, the gates to the trains, over them the great board and the names of the platforms.
                var f=new Face(on,new Vector3(x0,Base,mz),1);foreach(var (a,c,y) in new[]{(-half,-10f,0f),(10f,half,0f),(-10f,10f,3.6f)})f.Quad(Part.Ashlar,f.P(a,y,0),f.P(a,high,0),f.P(c,high,0),f.P(c,y,0),f.N);f.Quad(Part.Rooms,f.P(-half,high,0),f.P(-half,roof(x0),0),f.P(half,roof(x0),0),f.P(half,high,0),f.N);
                // Up to the roof: glass at the front, walls at the ends.
                for(int i=0;i<n;i++){float a=-half+i*w;foreach(int s in new[]{-1,1})g.Quad(Part.ShopGlass,g.P(a,high,s*.01f),g.P(a,roof(x1),s*.01f),g.P(a+w,roof(x1),s*.01f),g.P(a+w,high,s*.01f),g.N*s);g.Box(Part.Metal,a-.05f,a+.05f,high,roof(x1),-.16f,.10f);}foreach(float z in new[]{z0,z1})for(int k=0;k<8;k++){float p=x0+(x1-x0)*k/8,q=x0+(x1-x0)*(k+1)/8;foreach(int s in new[]{-1,1})on(Part.Trim).Quad(new Vector3(p,Base+high-.05f,z+s*.14f),new Vector3(p,Base+roof(p),z+s*.14f),new Vector3(q,Base+roof(q),z+s*.14f),new Vector3(q,Base+high-.05f,z+s*.14f),new Vector3(0,0,s));}
                f.Box(Part.Dark,-10.6f,10.6f,3.6f,4.4f,0,.06f);foreach(int e in new[]{-1,1})f.Box(Part.Dark,e*10.3f-.3f,e*10.3f+.3f,0,3.6f,0,.06f);
                // Behind the gates a bright passage with stairs up to the platforms on both sides and a plan of the lines between them.
                const float inner=-9;f.Quad(Part.Plaza,f.P(-10,floor,inner),f.P(-10,floor,0),f.P(10,floor,0),f.P(10,floor,inner),Vector3.up);f.Quad(Part.Trim,f.P(-10,3.6f,inner),f.P(-10,3.6f,0),f.P(10,3.6f,0),f.P(10,3.6f,inner),Vector3.down);f.Quad(Part.WallWhiteTile,f.P(-10,0,inner),f.P(-10,3.6f,inner),f.P(10,3.6f,inner),f.P(10,0,inner),f.N);foreach(int e in new[]{-1,1}){f.Quad(Part.WallWhiteTile,f.P(e*10,0,0),f.P(e*10,3.6f,0),f.P(e*10,3.6f,inner),f.P(e*10,0,inner),f.R*-e);for(int k=0;k<14;k++)f.Box(Part.Ashlar,e*6.4f-2.6f,e*6.4f+2.6f,0,.17f*(k+1),k==13?inner:-3.6f-(k+1)*.38f,-3.6f-k*.38f);foreach(float o in new[]{-2.6f,0,2.6f})f.Rod(Part.Metal,f.P(e*6.4f+o,.95f,-3.6f),f.P(e*6.4f+o,3.35f,inner+.1f),.03f,.03f,8);f.Picture(Part.Boards,SignPatch(e<0?2:3),e*6.4f-2.2f,e*6.4f+2.2f,2.75f,3.5f,-3.3f);f.Box(Part.Dark,e*6.4f-2.25f,e*6.4f+2.25f,2.72f,3.55f,-3.42f,-3.32f);for(int k=0;k<3;k++)f.Box(Part.Lamp,e*5f-3.8f,e*5f+3.8f,3.54f,3.6f,-1.2f-k*2.6f,-1.0f-k*2.6f);}f.Picture(Part.Boards,new Patch(1536,512,512,768),-1.3f,1.3f,.5f,3.4f,inner+.03f);f.Picture(Part.Boards,new Patch(0,1536,1024,128),-8,8,4.5f,6.5f,.10f);f.Box(Part.Dark,-8.2f,8.2f,4.4f,6.6f,0,.09f);
                f.Box(Part.Dark,-8.3f,8.3f,7.3f,15.8f,.2f,.55f);f.Picture(Part.Boards,new Patch(0,0,1024,512),-8,8,7.55f,15.55f,.56f);for(int k=0;k<=8;k++){float a=-10+k*2.5f;f.Box(Part.Metal,a-.16f,a+.16f,0,1.0f,1.65f,2.95f);f.Box(Part.Dark,a-.17f,a+.17f,1.0f,1.04f,1.65f,2.95f);f.Box(Part.Lamp,a-.05f,a+.05f,1.04f,1.05f,2.55f,2.75f);if(k<8)foreach(int s in new[]{-1,1}){float m=a+1.25f;f.Quad(Part.ShopGlass,f.P(m+s*.12f,.2f,2.2f),f.P(m+s*.12f,1.3f,2.2f),f.P(m+s*1.05f,1.1f,2.2f),f.P(m+s*1.05f,.3f,2.2f),f.N);}}
                foreach(int e in new[]{-1,1})
                {
                    // Tickets on one side, words for travellers on the other: desks with glass, lit from above.
                    float a0=e*23-9,a1=e*23+9;f.Box(Part.Wood,a0,a1,floor,1.05f,3.05f,3.7f);f.Box(Part.Ashlar,a0-.05f,a1+.05f,1.05f,1.12f,2.95f,3.8f);for(int k=0;k<=6;k++){float a=a0+k*3;f.Box(Part.Metal,a-.03f,a+.03f,1.12f,2.5f,3.3f,3.36f);if(k==6)continue;foreach(int s in new[]{-1,1})f.Quad(Part.ShopGlass,f.P(a,1.32f,3.33f),f.P(a,2.5f,3.33f),f.P(a+3,2.5f,3.33f),f.P(a+3,1.32f,3.33f),f.N*s);f.Box(Part.Dark,a+1.1f,a+1.9f,1.14f,1.55f,3.05f,3.12f);f.Box(Part.Lamp,a+.6f,a+2.4f,3.42f,3.47f,2.2f,2.4f);}
                    f.Box(Part.Trim,a0-.3f,a1+.3f,3.47f,4.5f,0,3.9f);f.Picture(Part.Boards,SignPatch(e<0?0:1),e*23-2.9f,e*23+2.9f,3.55f,4.42f+.58f*0,3.92f);f.Box(Part.WallPlaster,a0,a1,0,3.4f,.05f,.10f);for(int k=0;k<3;k++)f.Picture(Part.Boards,PosterPatch(k+1),a0+2.2f+k*6,a0+3.4f+k*6,1.1f,2.9f,.12f);for(int k=0;k<4;k++)f.Picture(Part.Boards,PosterPatch(k),a0+2+k*4.2f,a0+3.6f+k*4.2f,5.4f,7.8f,.05f);
                    // Benches in rows, bins, machines for tickets.
                    for(int k=0;k<3;k++){float d=11.5f+k*3.4f;f.Box(Part.Wood,e*9-2.4f,e*9+2.4f,.40f,.46f,d,d+1.1f);f.Box(Part.Wood,e*9-2.4f,e*9+2.4f,.46f,.86f,d+.52f,d+.58f);foreach(float a in new[]{-2.1f,0,2.1f})f.Box(Part.Metal,e*9+a-.05f,e*9+a+.05f,0,.40f,d+.15f,d+.95f);}
                    // Shops along the two ends.
                    var s_=new Face(on,new Vector3(mx,Base,e<0?z0:z1),e<0?3:2);s_.Quad(Part.Ashlar,s_.P(-deep*.5f,0,.16f),s_.P(-deep*.5f,high,.16f),s_.P(deep*.5f,high,.16f),s_.P(deep*.5f,0,.16f),s_.N);for(int k=0;k<4;k++){float a=-deep*.5f+.6f+k*(deep-1.2f)/4,c=a+(deep-1.2f)/4-.4f;const float dp=2.7f;s_.Quad(Part.WallPlaster,s_.P(a,0,.18f),s_.P(a,3.3f,.18f),s_.P(c,3.3f,.18f),s_.P(c,0,.18f),s_.N);foreach(float o in new[]{a,c-.14f})s_.Box(Part.Dark,o,o+.14f,0,3.3f,.16f,dp);s_.Box(Part.Dark,a,c,3.3f,4.6f,.16f,dp);s_.Picture(Part.Boards,SignPatch(4+k%4),(a+c)*.5f-2.1f,(a+c)*.5f+2.1f,3.42f,4.47f,dp+.01f);s_.Box(Part.Lamp,a+.4f,c-.4f,3.24f,3.3f,1.5f,1.7f);s_.Box(k%2==0?Part.Wood:Part.Trim,a+.14f,c-1.5f,0,1.02f,dp-.75f,dp-.1f);s_.Box(Part.Ashlar,a+.14f,c-1.45f,1.02f,1.08f,dp-.8f,dp-.05f);
                        // Shelves with goods, a glass case on the counter, a till.
                        for(int j=0;j<4;j++){float y=.55f+j*.62f;s_.Box(Part.Wood,a+.2f,c-.2f,y,y+.04f,.18f,.62f);var tone=new[]{Part.Red,Part.LineYellow,Part.RoofGreen,Part.Panel,Part.Wood,Part.Trim};for(float o=a+.3f;o<c-.5f;){float wide=.16f+.12f*(Math.Abs((int)(o*37+j*5))%3),tall=.16f+.09f*(Math.Abs((int)(o*53+j*3))%4);s_.Box(tone[Math.Abs((int)(o*91+j*7+k*3))%6],o,o+wide,y+.04f,y+.04f+tall,.24f,.54f);o+=wide+.05f;}}
                        foreach(int q in new[]{-1,1})s_.Quad(Part.ShopGlass,s_.P(a+.4f,1.08f,dp-.12f),s_.P(a+.4f,1.5f,dp-.12f),s_.P(c-2.7f,1.5f,dp-.12f),s_.P(c-2.7f,1.08f,dp-.12f),s_.N*q);s_.Box(Part.Metal,a+.4f,c-2.7f,1.48f,1.51f,dp-.6f,dp-.1f);for(float o=a+.55f;o<c-2.9f;o+=.34f)s_.Box((int)(o*17+k)%2==0?Part.LineYellow:Part.Wood,o,o+.22f,1.09f,1.21f,dp-.5f,dp-.22f);s_.Box(Part.Dark,c-2.3f,c-1.9f,1.08f,1.4f,dp-.5f,dp-.3f);}
                }
                // A round desk for questions, columns that spread to the roof, rows of lamps high up, signs that hang.
                f.Box(Part.Wood,-2,2,floor,1.0f,15,17.4f);f.Box(Part.Ashlar,-2.1f,2.1f,1.0f,1.08f,14.9f,17.5f);f.Box(Part.Dark,-1.7f,1.7f,2.7f,3.5f,16,16.4f);f.Picture(Part.Boards,SignPatch(1),-1.6f,1.6f,2.75f,3.45f+.0f,16.42f);foreach(int e in new[]{-1,1})f.Rod(Part.Metal,f.P(e*1.5f,1.0f,16.2f),f.P(e*1.5f,2.7f,16.2f),.05f,.05f,8);
                foreach(float a in new[]{-30f,-15f,15f,30f}){var p=new Vector3(mx,Base,mz+a);on(Part.Trim).Rod(p,p+Vector3.up*10,.50f,.36f,20,false);on(Part.Metal).Rod(p,p+Vector3.up*.9f,.53f,.52f,20,false);foreach(int e in new[]{-1,1})foreach(int o in new[]{-1,1}){float tipY=roof(mx+e*7)+.05f;on(Part.Trim).Rod(p+Vector3.up*9.8f,p+new Vector3(e*7,tipY,o*5),.22f,.13f,10,false);}}
                for(int k=0;k<6;k++)for(int j=0;j<4;j++){float a=-31+k*12.4f,d=5+j*6.6f;float rx=roof(x0+d)+.05f;f.Box(Part.Lamp,a-2.6f,a+2.6f,16.2f,16.3f,d-.12f,d+.12f);foreach(int e in new[]{-1,1})f.Rod(Part.Metal,f.P(a+e*2.4f,16.3f,d),f.P(a+e*2.4f,rx,d),.015f,.015f,4);}
                foreach(int e in new[]{-1,1}){f.Box(Part.Dark,e*14-3.1f,e*14+3.1f,4.9f,6.55f,20,20.3f);f.Picture(Part.Boards,SignPatch(e<0?2:3),e*14-3,e*14+3,5.0f,6.45f,20.32f);foreach(float q in new[]{-2.6f,2.6f})f.Rod(Part.Metal,f.P(e*14+q,6.5f,20.15f),f.P(e*14+q,17.6f,20.15f),.025f,.025f,5);}
            });
            foreach(int i in new[]{-1,1})Shine(x0+15,8,mz+i*12,x0+15,22,mz+i*12,3800,30,150,Pale);foreach(int i in new[]{-1,1})foreach(float d in new[]{8f,22f})Shine(x0+d,14.5f,mz+i*17,x0+d,0,mz+i*17,9000,30,130,Pale,true);
        }
        // A fast train of so many cars, its nose to the south.
        private static void Express(float x,float z0,int cars,int kind,float most)
        {
            const float w=1.48f,floor=.55f,high=3.75f;float at=z0;Part body=kind==0?Part.Trim:Part.Panel,stripe=kind==0?Part.RoofTile:Part.Red;
            void Nose(float tip,float full,int way)
            {
                // Long and round: slices that grow.
                float lastW=.5f,lastH=1.3f,lz=tip;for(int k=1;k<=7;k++){float t=k/7f,z=tip+(full-tip)*t,s=(float)Math.Sin(t*Math.PI*.5),wide=.5f+(w-.5f)*(float)Math.Pow(s,.7),h=1.3f+(high-1.3f)*(float)Math.Pow(s,1.15);Vector3 P(float px,float y,float pz)=>new Vector3(x+px,Base+y,pz);var up=new Vector3(0,Math.Abs(z-lz),-way*(h-lastH)*Math.Sign(1)).normalized;slopes.Add((P(-lastW,lastH,lz),P(lastW,lastH,lz),P(wide,h,z),P(-wide,h,z),new Vector3(0,1,way>0?-.5f:.5f).normalized,k is 4 or 5?Part.Dark:body));foreach(int i in new[]{-1,1})slopes.Add((P(i*lastW,floor,lz),P(i*lastW,lastH,lz),P(i*wide,h,z),P(i*wide,floor,z),new Vector3(i,0,way>0?-.3f:.3f).normalized,k<3?Part.Dark:body));lastW=wide;lastH=h;lz=z;}
                slopes.Add((new Vector3(x-.5f,Base+floor,tip),new Vector3(x+.5f,Base+floor,tip),new Vector3(x+.5f,Base+1.3f,tip),new Vector3(x-.5f,Base+1.3f,tip),new Vector3(0,0,-way),Part.Dark));
            }
            Nose(at,at+6.5f,1);
            // Front headlights on the southern nose.
            foreach(int s in new[]{-1,1})Box(x+s*.52f-.14f,x+s*.52f+.14f,1.05f,1.25f,at+.15f,at+.65f,Part.Lamp);
            at+=6.5f;float start=z0;
            for(int c=0;c<cars&&at+25<most;c++)
            {
                float e=at+18;Box(x-w,x+w,floor,high,at,e,body);Box(x-w+.25f,x+w-.25f,high,high+.18f,at+.2f,e-.2f,Part.Metal);
                foreach(int i in new[]{-1,1})
                {
                    float a=x+i*w,lo=Math.Min(a,a+i*.022f),hi=Math.Max(a,a+i*.022f);
                    // Framed glowing passenger windows along each car.
                    Box(lo,hi,1.98f,2.87f,at+2.4f,e-1.1f,Part.Dark);
                    for(float wz=at+2.7f;wz<e-1.8f;wz+=1.85f)Box(Math.Min(a,a+i*.03f),Math.Max(a,a+i*.03f),2.05f,2.80f,wz,wz+1.45f,Part.LitGlass);
                    Box(Math.Min(a,a+i*.025f),Math.Max(a,a+i*.025f),1.35f,1.55f,at,e,stripe);
                    Box(Math.Min(a,a+i*.03f),Math.Max(a,a+i*.03f),.9f,2.9f,at+1.0f,at+2.1f,Part.Metal);
                }
                // Bogies with wheel discs.
                foreach(float z in new[]{at+3,e-3})
                {
                    Box(x-1.1f,x+1.1f,.24f,.72f,z-1.35f,z+1.35f,Part.Dark);
                    foreach(float wz in new[]{z-.85f,z+.85f})foreach(int s in new[]{-1,1})bars.Add((new Vector3(x+s*.92f,Base+.42f,wz),new Vector3(x+s*1.12f,Base+.42f,wz),.34f,.34f,Part.Metal,10));
                }
                // Pantograph on lead and rear cars.
                if(c==0||c==cars-1){float pz=(at+e)*.5f;bars.Add((new Vector3(x,Base+high+.18f,pz-.5f),new Vector3(x,Base+high+1.25f,pz+.35f),.04f,.04f,Part.Metal,6));bars.Add((new Vector3(x,Base+high+1.25f,pz+.35f),new Vector3(x,Base+high+1.9f,pz-.2f),.04f,.04f,Part.Metal,6));Box(x-.85f,x+.85f,high+1.88f,high+1.96f,pz-.26f,pz-.14f,Part.Metal);}
                Box(x-.9f,x+.9f,.7f,3.5f,e,e+.35f,Part.Dark);at=e+.35f;
            }
            // Aerodynamic tail nose and red taillights at the northern end.
            if(at+6.5f<most){Nose(at+6.5f,at,-1);foreach(int s in new[]{-1,1})Box(x+s*.52f-.14f,x+s*.52f+.14f,1.05f,1.25f,at+5.85f,at+6.35f,Part.Red);at+=6.5f;}
            poles.Add(new StaticBoxContact(new Vector3(x-w,-.5f,start),new Vector3(x+w,Base+high,at)));
        }
    }
}
