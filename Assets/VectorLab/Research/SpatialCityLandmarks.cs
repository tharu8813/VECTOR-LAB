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
            if(z1>300)Palace(x0,x1,z0,z1);else if(z0<-300)Terminal(x0,x1,z0,z1);else if(b.I0==24)CityHall(x0,x1,z0,z1);else Square_(x0,x1,z0,z1);
        }
        private static void Ground_(float x0,float x1,float z0,float z1,Part part,float y=.010f)=>sheets.Add((x0,x1,z0,z1,Base+y,part));
        private static void Pillar(float x,float z,float y0,float y1,float r,Part part,bool solid=true)
        {
            bars.Add((new Vector3(x,Base+y0,z),new Vector3(x,Base+y1,z),r,r,part,10));if(solid)poles.Add(new StaticBoxContact(new Vector3(x-r,y0>2?Base+y0-.2f:-.5f,z-r),new Vector3(x+r,Base+Math.Min(y1,y0+3),z+r)));
        }

        // ---- a roof of tiles, as on old houses ----

        // Its slopes hang through and its corners rise; the ends are hipped below and upright above. "y" is the height of the eaves.
        private static void Tiled(float x0,float x1,float z0,float z1,float y,float rise,float lift,bool open=true)
        {
            bool alongX=x1-x0>=z1-z0;float l=(alongX?x1-x0:z1-z0)*.5f,d=(alongX?z1-z0:x1-x0)*.5f,mx=(x0+x1)*.5f,mz=(z0+z1)*.5f;const float gable=.52f;const int nu=12,nv=6;
            float H(float v)=>rise*(.62f*v+.38f*v*v);float L(float v)=>l-d*Math.Min(v,gable);
            // Along the ridge from -1 to 1, up the slope from 0 to 1, and which slope.
            Vector3 At(float u,float v,int s,bool end)
            {
                float a=end?s*L(v):u*L(v),c=end?u*d*(1-v):s*d*(1-v),bend=(float)Math.Pow(Math.Abs(u),5)*(1-v)*(1-v),o=bend*lift*.55f;a+=Math.Sign(a)*(end||Math.Abs(u)>.98f?o:0);c+=Math.Sign(c)*(!end||Math.Abs(u)>.98f?o:0);
                return new Vector3(mx+(alongX?a:c),Base+y+H(v)+bend*lift,mz+(alongX?c:a));
            }
            void Slope_(int s,bool end)
            {
                float top=end?gable:1;for(int k=0;k<nv;k++)for(int i=0;i<nu;i++)
                {
                    float u0=-1+2f*i/nu,u1=-1+2f*(i+1)/nu,v0=top*k/nv,v1=top*(k+1)/nv;Vector3 p=At(u0,v0,s,end),q=At(u1,v0,s,end),r=At(u1,v1,s,end),t=At(u0,v1,s,end);var n=Vector3.Cross(q-p,t-p).normalized;if(n.y<0)n=n*-1;slopes.Add((p,q,r,t,n,Part.RoofTile));
                    // Painted boards under the edge.
                    if(k<2){var low=Vector3.up*-.16f;slopes.Add((p+low,q+low,r+low,t+low,n*-1,Part.Lacquer));}
                }
                // A pale edge where the tiles end.
                for(int i=0;i<nu;i++){float u0=-1+2f*i/nu,u1=-1+2f*(i+1)/nu;Vector3 p=At(u0,0,s,end),q=At(u1,0,s,end);var low=Vector3.up*-.17f;var n=end?(alongX?new Vector3(s,0,0):new Vector3(0,0,s)):alongX?new Vector3(0,0,s):new Vector3(s,0,0);slopes.Add((p+low,p,q,q+low,n,Part.RoofGreen));}
            }
            foreach(int s in new[]{-1,1}){Slope_(s,false);Slope_(s,true);}
            // The upright ends, and white ridges with an ornament at either end.
            float g=L(1);foreach(int s in new[]{-1,1})
            {
                const int parts=4;for(int k=0;k<parts;k++)
                {
                    float v0=gable+(1-gable)*k/parts,v1=gable+(1-gable)*(k+1)/parts;Vector3 G(float v,int c){float a=s*(g-.35f),e=c*d*(1-v);return new Vector3(mx+(alongX?a:e),Base+y+H(v)-.05f,mz+(alongX?e:a));}
                    slopes.Add((G(v0,-1),G(v0,1),G(v1,1),G(v1,-1),alongX?new Vector3(s,0,0):new Vector3(0,0,s),Part.Lacquer));
                }
                foreach(int c in new[]{-1,1})
                {
                    Vector3 last=default;for(int k=0;k<=6;k++){float v=gable*k/6;var p=At(c,v,s,true)+Vector3.up*.12f;if(k>0)bars.Add((last,p,.17f,.17f,Part.Trim,6));last=p;}
                    var up=At(s,1,c,false);bars.Add((At(s,gable,c,false)+Vector3.up*.12f,up+Vector3.up*.1f,.17f,.17f,Part.Trim,6));
                }
                var tip=new Vector3(mx+(alongX?s*g:0),Base+y+rise,mz+(alongX?0:s*g));bits.Add((tip+Vector3.up*.55f,new Vector3(.55f,1.1f,.55f),Part.RoofTile));
            }
            bits.Add((new Vector3(mx,Base+y+rise+.2f,mz),alongX?new Vector3(g*2,.55f,.42f):new Vector3(.42f,.55f,g*2),Part.Trim));
            if(open)Box(x0+1.4f,x1-1.4f,y-.55f,y-.30f,z0+1.4f,z1-1.4f,Part.RoofGreen);
        }
        // A house of wood: posts in red, walls or open sides between them, beams in green and the roof over it. Doors look to "face".
        private static void Hanok(float x0,float x1,float z0,float z1,float from,float high,float rise,float over,bool walled,float bay=3.6f)
        {
            int nx=Math.Max(1,(int)Math.Round((x1-x0)/bay)),nz=Math.Max(1,(int)Math.Round((z1-z0)/bay));float top=from+high;
            for(int i=0;i<=nx;i++)for(int k=0;k<=nz;k++){if(i>0&&i<nx&&k>0&&k<nz)continue;Pillar(x0+(x1-x0)*i/nx,z0+(z1-z0)*k/nz,from,top,.24f,Part.Lacquer,!walled);}
            foreach(float z in new[]{z0,z1})Box(x0,x1,top-.75f,top,z-.2f,z+.2f,Part.RoofGreen);foreach(float x in new[]{x0,x1})Box(x-.2f,x+.2f,top-.75f,top,z0,z1,Part.RoofGreen);
            // Brackets under the eaves, painted in turn.
            for(int i=0;i<=nx*2;i++)foreach(int s in new[]{0,1}){float x=x0+(x1-x0)*i/(nx*2),z=s==0?z0-.55f:z1+.55f;Box(x-.17f,x+.17f,top-.05f,top+.5f,z-.55f,z+.55f,i%2==0?Part.RoofGreen:Part.LineYellow);}
            for(int k=0;k<=nz*2;k++)foreach(int s in new[]{0,1}){float z=z0+(z1-z0)*k/(nz*2),x=s==0?x0-.55f:x1+.55f;Box(x-.55f,x+.55f,top-.05f,top+.5f,z-.17f,z+.17f,k%2==0?Part.RoofGreen:Part.LineYellow);}
            if(walled)
            {
                Slab(x0+.12f,x1-.12f,from,top-.75f,z0+.12f,z1-.12f,Part.Wood,true);
                // Lattice doors in front, plaster at the sides.
                for(int i=0;i<nx;i++){float a=x0+(x1-x0)*i/nx+.34f,c=x0+(x1-x0)*(i+1)/nx-.34f;foreach(float z in new[]{z0+.10f,z1-.10f}){float o=z<(z0+z1)*.5f?-.03f:.03f;Box(a,c,from+.5f,top-1.1f,Math.Min(z,z+o),Math.Max(z,z+o),Part.LineYellow);for(int k=1;k<5;k++)Box(a+(c-a)*k/5-.03f,a+(c-a)*k/5+.03f,from+.5f,top-1.1f,Math.Min(z+o,z+2*o),Math.Max(z+o,z+2*o),Part.RoofGreen);Box(a,c,from,from+.5f,Math.Min(z,z+o*2),Math.Max(z,z+o*2),Part.Lacquer);}}
                for(int k=0;k<nz;k++){float a=z0+(z1-z0)*k/nz+.3f,c=z0+(z1-z0)*(k+1)/nz-.3f;Box(x0+.04f,x0+.12f,from+.9f,top-1.0f,a,c,Part.Wall);Box(x1-.12f,x1-.04f,from+.9f,top-1.0f,a,c,Part.Wall);}
            }
            Tiled(x0-over,x1+over,z0-over,z1+over,top+.45f,rise,over*.42f);
        }
        // A wall of stone with tiles on it.
        private static void OldWall(float x0,float x1,float z0,float z1,float high)
        {
            Slab(x0,x1,0,high*.42f,z0,z1,Part.WallGranite,true);Box(x0+.04f,x1-.04f,high*.42f,high,z0+.04f,z1-.04f,Part.Wall);bool alongX=x1-x0>z1-z0;float mx=(x0+x1)*.5f,mz=(z0+z1)*.5f,half=.75f,y=Base+high;
            foreach(int s in new[]{-1,1})
            {
                Vector3 P(float a,float c,float up)=>alongX?new Vector3(a,y+up,mz+c):new Vector3(mx+c,y+up,a);float a0=alongX?x0:z0,a1=alongX?x1:z1;var n=(alongX?new Vector3(0,1,s*.75f):new Vector3(s*.75f,1,0)).normalized;slopes.Add((P(a0,s*half,-.12f),P(a1,s*half,-.12f),P(a1,0,.45f),P(a0,0,.45f),n,Part.RoofTile));
                foreach(int e in new[]{0,1}){float a=e==0?a0:a1;slopes.Add((P(a,-half,-.12f),P(a,half,-.12f),P(a,0,.45f),P(a,0,.45f),alongX?new Vector3(e*2-1,0,0):new Vector3(0,0,e*2-1),Part.Wall));}
            }
            Box(alongX?x0:mx-.13f,alongX?x1:mx+.13f,high+.36f,high+.56f,alongX?mz-.13f:z0,alongX?mz+.13f:z1,Part.RoofTile);
        }
        // Rooms in a row under one roof round a court, open to the inside: posts and a wall behind.
        private static void Gallery(float x0,float x1,float z0,float z1,int open)
        {
            const float high=3.6f;bool alongX=x1-x0>z1-z0;int n=Math.Max(1,(int)Math.Round((alongX?x1-x0:z1-z0)/3.8f));float back=open==0?x1:open==1?x0:open==2?z1:z0;
            if(alongX)Slab(x0,x1,0,high,Math.Min(back,back+(open==2?-.3f:.3f)),Math.Max(back,back+(open==2?-.3f:.3f)),Part.Lacquer,true);else Slab(Math.Min(back,back+(open==0?-.3f:.3f)),Math.Max(back,back+(open==0?-.3f:.3f)),0,high,z0,z1,Part.Lacquer,true);
            Ground_(x0,x1,z0,z1,Part.Cobbles,.02f);
            for(int i=0;i<=n;i++){float t=i/(float)n;Pillar(alongX?x0+(x1-x0)*t:open==0?x0+.2f:x1-.2f,alongX?open==2?z0+.2f:z1-.2f:z0+(z1-z0)*t,0,high,.17f,Part.Lacquer);}
            if(alongX)Box(x0,x1,high-.4f,high,open==2?z0:z1-.4f,open==2?z0+.4f:z1,Part.RoofGreen);else Box(open==0?x0:x1-.4f,open==0?x0+.4f:x1,high-.4f,high,z0,z1,Part.RoofGreen);
            float y=Base+high,o=1.1f,mx=(x0+x1)*.5f,mz=(z0+z1)*.5f,half=(alongX?z1-z0:x1-x0)*.5f+o,a0=alongX?x0:z0,a1=alongX?x1:z1;foreach(int s in new[]{-1,1})
            {
                Vector3 P(float a,float c,float up)=>alongX?new Vector3(a,y+up,mz+c):new Vector3(mx+c,y+up,a);var way=(alongX?new Vector3(0,1,s*.5f):new Vector3(s*.5f,1,0)).normalized;slopes.Add((P(a0,s*half,0),P(a1,s*half,0),P(a1,0,half*.52f),P(a0,0,half*.52f),way,Part.RoofTile));slopes.Add((P(a0,s*half,-.12f),P(a1,s*half,-.12f),P(a1,0,half*.52f-.12f),P(a0,0,half*.52f-.12f),way*-1,Part.Lacquer));
                foreach(int e in new[]{0,1}){float a=e==0?a0:a1;if(s>0)slopes.Add((P(a,-half,0),P(a,half,0),P(a,0,half*.52f),P(a,0,half*.52f),alongX?new Vector3(e*2-1,0,0):new Vector3(0,0,e*2-1),Part.Wall));}
            }
            Box(alongX?x0:mx-.2f,alongX?x1:mx+.2f,high+half*.52f-.1f,high+half*.52f+.35f,alongX?mz-.2f:z0,alongX?mz+.2f:z1,Part.Trim);
        }
        private static void Steps(float x0,float x1,float z,int way,float high,int count,Part part){for(int k=0;k<count;k++){float a=z+way*(count-k-1)*.34f,c=z+way*(count-k)*.34f;Slab(x0,x1,0,high*(k+1)/count,Math.Min(a,c),Math.Max(a,c),part,true);}}

        // ---- the palace ----

        private static void Palace(float x0,float x1,float z0,float z1)
        {
            float m=(float)SpatialCity.RoadX[25],gate=z0+15;Ground_(x0,x1,z0,z1,Part.Sand,.006f);Ground_(x0,x1,z0,gate-6.5f,Part.Pavement,.012f);
            // The wall round all of it, with a watch tower at the south eastern corner.
            float w0=x0+2,w1=x1-2,s=gate,n=z1-2.5f;const float t=1.0f,high=4.6f;OldWall(w0,m-18.5f,s-t*.5f,s+t*.5f,high);OldWall(m+18.5f,w1,s-t*.5f,s+t*.5f,high);OldWall(w0-t*.5f,w0+t*.5f,s+t*.5f,n,high);OldWall(w1-t*.5f,w1+t*.5f,s+t*.5f,n,high);OldWall(w0+t*.5f,w1-t*.5f,n-t*.5f,n+t*.5f,high);
            Slab(w1-9,w1-1.6f,0,4.2f,s-11.5f,s-4,Part.WallGranite,true);Hanok(w1-7.7f,w1-2.9f,s-10.2f,s-5.3f,4.2f,2.8f,2.2f,1.4f,false,2.4f);
            // The great gate: three arches through a base of stone, a house of two storeys on it.
            const float half=18,deep=6.4f,stone=7.2f;float g0=gate-deep,g1=gate+deep;foreach(var (a,c) in new[]{(-half,-10.6f),(-6.4f,-3.0f),(3.0f,6.4f),(10.6f,half)})Slab(m+a,m+c,0,stone,g0,g1,Part.WallGranite,true);
            foreach(var (a,c,top) in new[]{(-10.6f,-6.4f,4.2f),(-3f,3f,5.2f),(6.4f,10.6f,4.2f)})
            {
                Box(m+a,m+c,top,stone,g0,g1,Part.WallGranite);float r=(c-a)*.5f,mid=m+(a+c)*.5f;const int parts=8;for(int k=0;k<parts;k++){double t0=Math.PI*k/parts,t1=Math.PI*(k+1)/parts;float p0=mid-(float)Math.Cos(t0)*r,p1=mid-(float)Math.Cos(t1)*r,low=top-r*.45f+(float)Math.Min(Math.Sin(t0),Math.Sin(t1))*r*.45f;if(top-low>.02f)Box(p0,p1,low,top,g0+.02f,g1-.02f,Part.WallGranite);}
                // Leaves of the gate, open.
                foreach(int e in new[]{-1,1})Slab(mid+e*r-e*.05f-.08f,mid+e*r-e*.05f+.08f,0,top-.9f,gate,gate+r,Part.Lacquer,false);
            }
            Box(m-half-.3f,m+half+.3f,stone,stone+.4f,g0-.3f,g1+.3f,Part.Trim);foreach(float z in new[]{g0,g1})for(float x=m-half;x<m+half;x+=2.4f)Box(x+.15f,x+2.1f,stone+.4f,stone+1.3f,z-.2f,z+.2f,Part.WallGranite);foreach(float x in new[]{m-half,m+half})Box(x-.2f,x+.2f,stone+.4f,stone+1.3f,g0,g1,Part.WallGranite);
            Hanok(m-12.6f,m+12.6f,gate-4.0f,gate+4.0f,stone+.4f,4.2f,2.7f,2.6f,false,4.2f);Box(m-10.4f,m+10.4f,stone+4.6f,stone+7.6f,gate-2.9f,gate+2.9f,Part.Lacquer);Hanok(m-10.4f,m+10.4f,gate-2.9f,gate+2.9f,stone+7.0f,2.6f,4.4f,2.7f,false,4.16f);
            Box(m-2.9f,m+2.9f,stone+7.2f,stone+8.9f,gate-3.5f,gate-3.2f,Part.Dark);Named(CityBoard.Gate,2,gate-3.52f,m,stone+8.05f,5.4f);
            // Two beasts of stone keep watch before it.
            foreach(int i in new[]{-1,1}){float x=m+i*22;float z=g0-3;Slab(x-1.1f,x+1.1f,0,1.3f,z-1.6f,z+1.6f,Part.WallGranite,true);Box(x-.75f,x+.75f,1.3f,2.3f,z-1.1f,z+1.1f,Part.Trim);Box(x-.65f,x+.65f,2.0f,3.3f,z-1.35f,z-.15f,Part.Trim);Box(x-.5f,x+.5f,2.5f,3.0f,z-1.6f,z-1.3f,Part.Trim);}
            // The way of the king: stone slabs from gate to gate.
            float second=gate+48,court=second+13,far=z1-72;Ground_(m-4.6f,m+4.6f,g1,second-5,Part.WallGranite,.018f);Ground_(m-1.6f,m+1.6f,g1,second-5,Part.Cobbles,.03f);
            // The second gate, and halls to either side that shut the inner courts off.
            Slab(m-13,m-7.0f,0,.9f,second-5.4f,second+5.4f,Part.WallGranite,true);Slab(m+7.0f,m+13,0,.9f,second-5.4f,second+5.4f,Part.WallGranite,true);
            {
                foreach(float x in new[]{-12f,-7.6f,-3.6f,3.6f,7.6f,12f})foreach(float z in new[]{-4f,0f,4f})Pillar(m+x,second+z,Math.Abs(x)>7?.9f:0,6.0f,.27f,Part.Lacquer);foreach(int i in new[]{-1,1})Slab(m+i*9.8f-2.2f,m+i*9.8f+2.2f,.9f,5.2f,second-.15f,second+.15f,Part.Lacquer,true);
                foreach(float z in new[]{-4f,4f})Box(m-12,m+12,5.3f,6,second+z-.2f,second+z+.2f,Part.RoofGreen);for(int i=0;i<=12;i++)foreach(int e in new[]{-1,1})Box(m-12+i*2-.17f,m-12+i*2+.17f,5.95f,6.5f,second+e*4.5f-.55f,second+e*4.5f+.55f,i%2==0?Part.RoofGreen:Part.LineYellow);Tiled(m-14.8f,m+14.8f,second-6.8f,second+6.8f,6.5f,4.3f,1.2f);
                Box(m-1.9f,m+1.9f,4.7f,5.7f,second-4.42f,second-4.22f,Part.Dark);Named(CityBoard.SecondGate,2,second-4.44f,m,5.2f,3.4f);
            }
            float c0=m-52,c1=m+52;Gallery(c0,m-14.6f,second-3,second+3,3);Gallery(m+14.6f,c1,second-3,second+3,3);Gallery(c0,c0+6,second+3,far,1);Gallery(c1-6,c1,second+3,far,0);Gallery(c0,m-9,far,far+6,2);Gallery(m+9,c1,far,far+6,2);
            // The court with its rough slabs, stones for the ranks along the way, and the throne hall on two terraces.
            Ground_(c0+6,c1-6,second+5.4f,far,Part.WallGranite,.014f);float hall=far-34,ter=hall-26;Ground_(m-2.2f,m+2.2f,second+5.4f,ter,Part.Cobbles,.026f);for(int k=0;k<9;k++)foreach(int i in new[]{-1,1}){float z=second+14+k*3.6f;if(z<ter-4)Slab(m+i*4.2f-.22f,m+i*4.2f+.22f,0,.95f,z-.12f,z+.12f,Part.Trim,true);}
            for(int k=0;k<2;k++){float e=(1-k)*3.2f;Slab(m-24-e,m+24+e,0,1.25f*(k+1),hall-17-e,hall+15+e,Part.WallGranite,true);float y=1.25f*(k+1);foreach(float z in new[]{hall-17-e+.2f,hall+15+e-.2f}){Box(m-24-e,m-4.4f,y+.65f,y+.8f,z-.1f,z+.1f,Part.Trim);Box(m+4.4f,m+24+e,y+.65f,y+.8f,z-.1f,z+.1f,Part.Trim);for(float x=5.0f;x<24+e;x+=2.7f)foreach(int i in new[]{-1,1})Box(m+i*x-.14f,m+i*x+.14f,y,y+1.05f,z-.14f,z+.14f,Part.Trim);}foreach(float x in new[]{m-24-e+.2f,m+24+e-.2f}){Box(x-.1f,x+.1f,y+.65f,y+.8f,hall-17-e,hall+15+e,Part.Trim);for(float z=hall-17-e;z<hall+15+e;z+=2.7f)Box(x-.14f,x+.14f,y,y+1.05f,z-.14f,z+.14f,Part.Trim);}}
            Steps(m-3.6f,m+3.6f,hall-20.2f,-1,1.25f,6,Part.WallGranite);for(int k=0;k<6;k++)Slab(m-3.6f,m+3.6f,1.25f,1.25f+1.25f*(k+1)/6,hall-17-(6-k)*.34f,hall-17-(5-k)*.34f,Part.WallGranite,true);
            Slab(m-16.5f,m+16.5f,2.5f,3.3f,hall-11.5f,hall+11.5f,Part.WallGranite,true);Hanok(m-15,m+15,hall-10.2f,hall+10.2f,3.3f,6.2f,3.6f,3.4f,true,4.4f);Box(m-11.4f,m+11.4f,9.8f,13.8f,hall-6.8f,hall+6.8f,Part.Lacquer);Hanok(m-11.4f,m+11.4f,hall-6.8f,hall+6.8f,13.0f,3.4f,6.8f,3.4f,false,3.8f);
            Box(m-2.7f,m+2.7f,13.4f,14.8f,hall-7.6f,hall-7.3f,Part.Dark);Named(CityBoard.Throne,2,hall-7.62f,m,14.1f,5);foreach(int i in new[]{-1,1}){var urn=new Vector3(m+i*18.4f,Base+2.5f,hall-14);bars.Add((urn,urn+Vector3.up*.7f,.5f,.75f,Part.Dark,12));bars.Add((urn+Vector3.up*.7f,urn+Vector3.up*1.3f,.75f,.4f,Part.Dark,12));}
            // Behind it the houses where the king worked and slept.
            float inner=far+20;foreach(var (x,z,w,d) in new[]{(0f,0f,17f,9f),(-24f,0f,11f,7.5f),(24f,0f,11f,7.5f),(0f,26f,24f,9f),(-34f,27f,13f,8f),(34f,27f,13f,8f)}){float a=m+x,e=inner+z;if(e+d*.5f+4>n)continue;Slab(a-w*.5f-1.4f,a+w*.5f+1.4f,0,.9f,e-d*.5f-1.4f,e+d*.5f+1.4f,Part.WallGranite,true);Hanok(a-w*.5f,a+w*.5f,e-d*.5f,e+d*.5f,.9f,3.3f,3.4f,1.7f,true,3.2f);}
            // The pavilion on the pond in the west.
            float px=m-80,pz=far-10,pw=22,pd=34;Slab(px-pw-.8f,px-pw,0,.55f,pz-pd-.8f,pz+pd+.8f,Part.WallGranite,true);Slab(px+pw,px+pw+.8f,0,.55f,pz-pd-.8f,pz+pd+.8f,Part.WallGranite,true);Slab(px-pw,px+pw,0,.55f,pz-pd-.8f,pz-pd,Part.WallGranite,true);Slab(px-pw,px+pw,0,.55f,pz+pd,pz+pd+.8f,Part.WallGranite,true);
            Ground_(px-pw,px+pw,pz-pd,pz+pd,Part.Water,.12f);Slab(px-11,px+13,0,.95f,pz-19,pz+15,Part.WallGranite,true);for(int i=0;i<5;i++)for(int k=0;k<7;k++){bool rim=i==0||i==4||k==0||k==6;float x=px-9+i*4.75f,z=pz-17+k*4.9f;if(rim)Slab(x-.42f,x+.42f,.95f,5,z-.42f,z+.42f,Part.Trim,true);else Pillar(x,z,.95f,5,.4f,Part.Trim);}
            Box(px-9.8f,px+10.8f,5,5.5f,pz-17.8f,pz+13.2f,Part.Lacquer);Hanok(px-9,px+10,pz-17,pz+12.4f,5.5f,4,7.4f,3,false,4.8f);Named(CityBoard.Pavilion,1,px+11.4f,pz-2.3f,9.3f,3.2f);Box(px+11.1f,px+11.38f,8.8f,9.8f,pz-4.1f,pz-.5f,Part.Dark);
            // Old trees in the gardens to both sides.
            for(int k=0;k<420;k++)
            {
                float x=dice.Range(w0+4,w1-4),z=dice.Range(gate+6,n-4);if(x>c0-4&&x<c1+4&&z>second-6&&z<far+9||Math.Abs(x-m)<26&&z<second||Math.Abs(x-m)<46&&z>far||Math.Abs(x-px)<pw+4&&Math.Abs(z-pz)<pd+4||!Room(x,z,6.5f))continue;Plant(x,z,dice.Range(6,11));
            }
            for(int k=0;k<6;k++)foreach(int i in new[]{-1,1})Bench(m+i*14,g1+6+k*5.5f,i);
        }

        // ---- the city hall and its lawn ----

        private static void CityHall(float x0,float x1,float z0,float z1)
        {
            Ground_(x0,x1,z0,z1,Part.Pavement,.004f);float mx=(x0+x1)*.5f;
            // The round lawn, cut from strips, with a ring of slabs around it.
            float lz=z0+33,rx=(x1-x0)*.5f-5,rz=29;const int strips=48;for(int k=0;k<strips;k++){float a=-rz+2*rz*k/strips,c=a+2*rz/strips,mid=(a+c)*.5f,w=rx*(float)Math.Sqrt(Math.Max(0,1-mid*mid/(rz*rz)));Ground_(mx-w,mx+w,lz+a,lz+c,Part.Grass,.020f);float o=(rx+2)*(float)Math.Sqrt(Math.Max(0,1-mid*mid/((rz+2)*(rz+2))));Ground_(mx-o,mx-w,lz+a,lz+c,Part.WallGranite,.016f);Ground_(mx+w,mx+o,lz+a,lz+c,Part.WallGranite,.016f);}
            for(int k=0;k<30;k++){double t=2*Math.PI*k/30;float x=mx+(rx+3.4f)*(float)Math.Cos(t),z=lz+(rz+3.4f)*(float)Math.Sin(t);if(k%3==0&&x>x0+1&&x<x1-1&&z>z0+1)Plant(x,z,dice.Range(5,7));}
            Pool(x1-9,z0+7,4.2f);foreach(int i in new[]{-1,1})for(int k=0;k<3;k++)Bench(mx+(i-.3f)*16+k*2.4f,z0+2.2f,1,false);
            // The old city hall of stone, the library today: a middle with a clock, wings with tall windows.
            float o0=lz+rz+6,o1=o0+13,w0=mx-37,w1=mx+37;var old=House(w0,w1,o0,o1,4,Style.Office,0,0);Slab(w0-.3f,w1+.3f,0,3.4f,o0-.3f,o1,Part.WallGranite,true);Box(w0-.4f,w1+.4f,old.Top-Base-.3f,old.Top-Base+.9f,o0-.5f,o1+.2f,Part.Trim);
            for(float x=w0+1.2f;x<w1;x+=3.1f)if(Math.Abs(x-mx)>7)Box(x-.28f,x+.28f,3.4f,old.Top-Base-.3f,o0-.42f,o0,Part.Trim);float top=old.Top-Base;
            Slab(mx-6.5f,mx+6.5f,0,top+4,o0-2.2f,o0+7,Part.Trim,true);Box(mx-7,mx+7,top+4,top+4.7f,o0-2.7f,o0+7.4f,Part.WallGranite);Box(mx-4.2f,mx+4.2f,top+4.7f,top+8.2f,o0-1.2f,o0+5.5f,Part.Trim);hips.Add((mx-4.7f,mx+4.7f,o0-1.7f,o0+6,Base+top+8.2f,3.2f,Part.RoofGreen));
            for(int k=0;k<3;k++){float x=mx-3.6f+k*3.6f;Box(x-1.1f,x+1.1f,0,3.6f,o0-2.28f,o0-2.2f,Part.Dark);Box(x-.9f,x+.9f,5,top+2.2f,o0-2.28f,o0-2.2f,Part.Panel);}
            Clock(mx,o0-1.26f,top+6.5f,1.25f);Named(CityBoard.Library,2,o0-2.3f,mx,4.35f,4.4f);foreach(int i in new[]{-1,1}){var f=new Vector3(mx+i*2.6f,Base+top+8.2f,o0-1);bars.Add((f,f+Vector3.up*5,.05f,.04f,Part.Metal,6));}
            // The new one behind it: a wave of glass that leans over the old roof.
            float back=z1-1,wing=39;var profile=new[]{(o1+7f,0f),(o1+6.2f,7f),(o1+4.6f,14f),(o1+2.2f,21f),(o1-1f,28f),(o1-3.6f,34f),(o1-4.4f,38.5f),(o1-3.2f,42f),(o1+.6f,44.6f),(o1+7f,45.4f),(o1+15f,44f),(back-2,40f),(back,34f),(back,0f)};
            const int cuts=13;for(int k=0;k+1<profile.Length;k++)for(int i=0;i<cuts;i++)
            {
                float a=mx-wing+2*wing*i/cuts,c=mx-wing+2*wing*(i+1)/cuts;Vector3 P(float x,int j){float u=(x-mx)/wing,sway=profile[j].Item2/45f*2.2f*(float)Math.Sin(u*3.1f+.6f);return new Vector3(x,Base+profile[j].Item2*(1-.10f*u*u),Math.Min(back,profile[j].Item1+(j<9?sway:0)));}
                Vector3 p=P(a,k),q=P(c,k),r=P(c,k+1),t=P(a,k+1);var n=Vector3.Cross(q-p,t-p).normalized;var middle=new Vector3(mx,Base+20,(o1+back)*.5f+4);if(Vector3.Dot(n,(p+r)*.5f-middle)<0)n=n*-1;slopes.Add((p,q,r,t,n,Part.TowerGlazing));
                if(k<12){bars.Add((p+n*.05f,t+n*.05f,.09f,.09f,Part.Metal,4));bars.Add((p+n*.05f,q+n*.05f,.07f,.07f,Part.Metal,4));}
            }
            foreach(int i in new[]{-1,1})
            {
                // Its ends, closed by glass from the middle out.
                Vector3 E(int j){float u=i,sway=profile[j].Item2/45f*2.2f*(float)Math.Sin(u*3.1f+.6f);return new Vector3(mx+i*wing,Base+profile[j].Item2*(1-.10f),Math.Min(back,profile[j].Item1+(j<9?sway:0)));}var c=new Vector3(mx+i*wing,Base+16,(o1+back)*.5f+5);for(int k=0;k+1<profile.Length;k++)slopes.Add((c,E(k),E(k+1),E(k+1),new Vector3(i,0,0),Part.TowerGlazing));
            }
            poles.Add(new StaticBoxContact(new Vector3(mx-wing,-.5f,o1+5.2f),new Vector3(mx+wing,Base+44,back)));
            Box(mx-6,mx+6,3.2f,3.5f,back,back+.9f,Part.Trim);Named(CityBoard.Hall,3,back+.12f,mx,6,9);Box(mx-4.7f,mx+4.7f,4.8f,7.2f,back,back+.1f,Part.Dark);Named(CityBoard.Lawn,2,z0+.44f,x0+7,1.15f,4);Slab(x0+4.8f,x0+9.2f,0,1.75f,z0+.46f,z0+.9f,Part.Trim,true);
        }
        private static void Clock(float x,float plane,float y,float r)
        {
            var c=new Vector3(x,Base+y,plane);bars.Add((c,c-Vector3.forward*.08f,r+.12f,r+.12f,Part.Dark,24));bars.Add((c-Vector3.forward*.08f,c-Vector3.forward*.10f,r,r,Part.Trim,24));bits.Add((c+new Vector3(0,r*.36f,-.12f),new Vector3(r*.09f,r*.76f,.03f),Part.Dark));bits.Add((c+new Vector3(r*.25f,0,-.12f),new Vector3(r*.54f,r*.1f,.03f),Part.Dark));
        }

        // ---- the square before the palace ----

        private static void Square_(float x0,float x1,float z0,float z1)
        {
            float s1=x0+36,mx=x0+17;Ground_(x0,x1,z0,z1,Part.Pavement,.004f);Ground_(x0,s1,z0,z1,Part.WallGranite,.008f);for(float z=z0+4;z<z1;z+=8)Ground_(x0+1,s1-1,z,z+.3f,Part.Dark,.012f);
            // The king on his throne, in gold, on a wide base.
            float kz=z1-45;Slab(mx-6,mx+6,0,.5f,kz-6,kz+6,Part.WallGranite,true);Slab(mx-4,mx+4,.5f,4.4f,kz-3.6f,kz+3.6f,Part.Trim,true);Box(mx-4.3f,mx+4.3f,4.4f,4.9f,kz-3.9f,kz+3.9f,Part.WallGranite);Named(CityBoard.King,2,kz-3.62f,mx,2.6f,5);
            const Part gold=Part.LineYellow;Box(mx-1.9f,mx+1.9f,4.9f,6.6f,kz-1.4f,kz+1.6f,gold);Box(mx-1.7f,mx+1.7f,6.6f,9.6f,kz+.9f,kz+1.7f,gold);{var hip=new Vector3(mx,Base+6.5f,kz);bars.Add((hip,hip+Vector3.up*2.3f,1.35f,.95f,gold,14));bars.Add((hip+Vector3.up*2.3f,hip+Vector3.up*2.9f,.95f,.34f,gold,14));bars.Add((hip+Vector3.up*2.75f,hip+Vector3.up*3.7f,.44f,.42f,gold,14));bars.Add((hip+Vector3.up*3.65f,hip+Vector3.up*4.1f,.47f,.33f,gold,14));bars.Add((hip+Vector3.up*3.95f,hip+Vector3.up*4.4f,.26f,.22f,gold,10));bars.Add((hip+Vector3.up*2.0f+Vector3.right*.95f,hip+Vector3.up*2.0f+new Vector3(1.6f,.5f,-.9f),.3f,.2f,gold,8));bars.Add((hip+Vector3.up*2.0f+Vector3.left*.95f,hip+new Vector3(-1.05f,1.0f,-1.2f),.3f,.2f,gold,8));foreach(int i in new[]{-1,1}){bars.Add((hip+new Vector3(i*.65f,.2f,-.2f),hip+new Vector3(i*.8f,.1f,-1.7f),.55f,.45f,gold,10));bars.Add((hip+new Vector3(i*.8f,.1f,-1.7f),hip+new Vector3(i*.8f,-1.55f,-1.8f),.45f,.4f,gold,10));}Box(mx-1.5f,mx-.6f,7.5f,8.2f,kz-1.5f,kz-1.1f,gold);}
            // The admiral stands high over a field of fountains.
            float az=z0+24;Slab(mx-3.4f,mx+3.4f,0,.6f,az-3.4f,az+3.4f,Part.WallGranite,true);Slab(mx-1.9f,mx+1.9f,.6f,9.6f,az-1.9f,az+1.9f,Part.Trim,true);Box(mx-2.4f,mx+2.4f,9.6f,10.2f,az-2.4f,az+2.4f,Part.WallGranite);Named(CityBoard.Admiral,2,az-1.92f,mx,7,3.4f);
            {var f=new Vector3(mx,Base+10.2f,az);const Part bronze=Part.Dark;foreach(int i in new[]{-1,1})bars.Add((f+new Vector3(i*.42f,0,0),f+new Vector3(i*.36f,2.4f,0),.36f,.44f,bronze,10));bars.Add((f+Vector3.up*1.5f,f+Vector3.up*4.5f,1.05f,.8f,bronze,14));bars.Add((f+Vector3.up*4.4f,f+Vector3.up*4.9f,.8f,.3f,bronze,12));bars.Add((f+Vector3.up*4.8f,f+Vector3.up*5.7f,.38f,.36f,bronze,12));bars.Add((f+Vector3.up*5.55f,f+Vector3.up*6.5f,.5f,.06f,bronze,12));bars.Add((f+new Vector3(.95f,4.1f,0),f+new Vector3(1.15f,2.3f,-.35f),.28f,.2f,bronze,8));bars.Add((f+new Vector3(-.95f,4.1f,0),f+new Vector3(-1.2f,2.7f,-.2f),.28f,.2f,bronze,8));bars.Add((f+new Vector3(1.2f,3.0f,-.4f),f+new Vector3(1.2f,.1f,-.6f),.07f,.05f,bronze,6));}
            Ground_(mx-9,mx+9,az-19,az-5,Part.Cobbles,.016f);for(int i=0;i<7;i++)for(int k=0;k<5;k++){var p=new Vector3(mx-7.5f+i*2.5f,Base,az-17+k*2.6f);float high=1.2f+((i*3+k*5)%4)*.45f;bars.Add((p,p+Vector3.up*high,.05f,.02f,Part.Panel,5));}
            // Beds and trees to both sides, benches between them.
            for(float z=z0+6;z<z1-4;z+=9){foreach(float x in new[]{x0+3,s1-3})if(Math.Abs(z-az)>5&&Math.Abs(z-kz)>7||x>mx+10||x<mx-10)Planter(x,z,false);}for(int k=0;k<7;k++)Bench(s1-6,z0+10+k*17,-1);
            // The theatre with its tall columns, and an office on either side of it.
            float t0=(z0+z1)*.5f-26,t1=t0+52,front=s1+9;Slab(front-5,x1-1,0,2.2f,t0,t1,Part.WallGranite,true);for(int k=0;k<7;k++)Slab(front-5-(7-k)*.36f,front-5-(6-k)*.36f,0,2.2f*(k+1)/8,t0+4,t1-4,Part.WallGranite,true);
            Slab(front+1.5f,x1-1.5f,2.2f,19,t0+1,t1-1,Part.Trim,true);for(int k=0;k<=8;k++){float z=t0+2+k*(t1-t0-4)/8;Slab(front-3.2f,front-2.0f,2.2f,19,z-.55f,z+.55f,Part.Trim,true);}Box(front-4.4f,x1-1,19,21.6f,t0-.6f,t1+.6f,Part.Trim);Box(front-4.9f,x1-.8f,21.6f,22.3f,t0-1,t1+1,Part.WallGranite);for(int k=0;k<8;k++){float z=t0+2+(k+.5f)*(t1-t0-4)/8;Box(front+1.44f,front+1.5f,2.8f,9.2f,z-2,z+2,Part.Panel);Box(front+1.42f,front+1.5f,10.4f,17.6f,z-1.6f,z+1.6f,Part.Dark);}
            Named(CityBoard.Theatre,0,front-4.42f,(t0+t1)*.5f,20.3f,9);
            {var h=House(s1+4,x1-1,z0+2,t0-7,21,Style.Glass,1|8,0);h.Shape=Shape.Tower;Crown(h,21);h=House(s1+4,x1-1,t1+7,z1-2,16,Style.Office,1|4,0);h.Shape=Shape.Tower;Crown(h,16);}
            Slab(x0+4.8f,x0+9.2f,0,1.75f,z0+.46f,z0+.9f,Part.Trim,true);Named(CityBoard.Square,2,z0+.44f,x0+7,1.15f,4);
        }

        // ---- the great station ----

        private static void Terminal(float x0,float x1,float z0,float z1)
        {
            float plaza=x1-46;Ground_(x0,x1,z0,z1,Part.Yard,.004f);Ground_(plaza,x1,z0,z1,Part.WallGranite,.010f);for(float z=z0+6;z<z1;z+=12)Ground_(plaza,x1,z,z+.35f,Part.Dark,.014f);
            // The old station: brick and pale stone, a dome over the middle and a clock over the way in.
            float o0=z0+6,o1=o0+66,front=plaza-1,back=front-24,mz=(o0+o1)*.5f;var brick=Part.WallRedBrick;
            Slab(back,front,0,1.1f,o0,o1,Part.WallGranite,true);Slab(back+.4f,front-.4f,1.1f,12.2f,o0+.4f,o1-.4f,brick,true);foreach(float y in new[]{1.1f,6.4f,11.4f})Box(back+.2f,front-.2f,y,y+.55f,o0+.2f,o1-.2f,Part.Trim);
            for(float z=o0+3.4f;z<o1-2;z+=4.2f)if(Math.Abs(z-mz)>11)foreach(float x in new[]{front-.42f,back+.3f}){Box(x,x+.12f,2.3f,5.8f,z-.95f,z+.95f,Part.Dark);Box(x-.02f,x+.16f,5.8f,6.2f,z-1.2f,z+1.2f,Part.Trim);Box(x,x+.12f,7.4f,10.7f,z-.85f,z+.85f,Part.Dark);Box(x-.02f,x+.16f,10.7f,11.0f,z-1.1f,z+1.1f,Part.Trim);foreach(int i in new[]{-1,1})Box(x-.02f,x+.15f,2.0f,11,z+i*1.75f-.18f,z+i*1.75f+.18f,Part.Trim);}
            // Steep roofs of slate over the wings, taller houses at the ends.
            hips.Add((back+.2f,front-.2f,o0+9,o1-9,Base+12.2f,3.4f,Part.RoofGreen));foreach(float z in new[]{o0+4.6f,o1-4.6f}){Slab(back+.1f,front+.5f,1.1f,14.2f,z-4.6f,z+4.6f,brick,true);Box(back-.1f,front+.7f,14.2f,14.8f,z-4.9f,z+4.9f,Part.Trim);hips.Add((back-.1f,front+.7f,z-4.9f,z+4.9f,Base+14.8f,3.4f,Part.RoofGreen));Box(front+.5f,front+.58f,2.2f,6,z-1.6f,z+1.6f,Part.Dark);Box(front+.5f,front+.58f,7.6f,12.2f,z-1.6f,z+1.6f,Part.Dark);}
            // The middle with its great round window.
            Slab(back+2,front+2.2f,0,16.4f,mz-10.5f,mz+10.5f,brick,true);foreach(int i in new[]{-1,1}){Slab(front+2.0f,front+3.0f,0,17.2f,mz+i*9.2f-1.5f,mz+i*9.2f+1.5f,Part.Trim,true);hips.Add((front-1.4f,front+3.2f,mz+i*9.2f-2,mz+i*9.2f+2,Base+17.2f,2.6f,Part.RoofGreen));}
            Box(front+1.9f,front+2.6f,16,16.9f,mz-10.8f,mz+10.8f,Part.Trim);{const int parts=14;const float r=6.4f;for(int k=0;k<parts;k++){double t0=Math.PI*k/parts,t1=Math.PI*(k+1)/parts;float a=mz-(float)Math.Cos(t0)*r,c=mz-(float)Math.Cos(t1)*r,y=(float)Math.Min(Math.Sin(t0),Math.Sin(t1))*r;if(y>.05f)Box(front+2.2f,front+2.3f,7.2f,7.2f+y,a,c,Part.Panel);var p=new Vector3(front+2.35f,Base+7.2f+(float)Math.Sin(t0)*r,a);var q=new Vector3(front+2.35f,Base+7.2f+(float)Math.Sin(t1)*r,c);bars.Add((p,q,.3f,.3f,Part.Trim,6));}for(int k=1;k<6;k++)Box(front+2.3f,front+2.42f,7.2f,7.2f+(float)Math.Sqrt(r*r-(k-3)*(k-3)*4.2f),mz+(k-3)*2.05f-.09f,mz+(k-3)*2.05f+.09f,Part.Trim);}
            for(int k=0;k<3;k++){float z=mz-4.4f+k*4.4f;Box(front+2.2f,front+2.3f,1.2f,5.2f,z-1.5f,z+1.5f,Part.Dark);}Box(front+2.2f,front+5.6f,5.6f,5.95f,mz-8,mz+8,Part.RoofGreen);foreach(int i in new[]{-1,1})Pillar(front+5,mz+i*6.8f,0,5.6f,.2f,Part.Trim);
            {
                // The dome: a drum with eight sides, a round roof of copper and a lantern on it.
                var c=new Vector3((front+back)*.5f+3,Base+16.4f,mz);bars.Add((c,c+Vector3.up*3.2f,8,8,Part.Trim,16));for(int k=0;k<16;k++){double t=2*Math.PI*k/16;var p=c+new Vector3((float)Math.Cos(t)*8.02f,0,(float)Math.Sin(t)*8.02f);bars.Add((p+Vector3.up*.6f,p+Vector3.up*2.6f,.42f,.42f,Part.Dark,6));}
                float last=8.5f,at=3.2f;for(int k=1;k<=8;k++){double t=Math.PI*.5*k/8;float r=8.5f*(float)Math.Cos(t),y=3.2f+7.4f*(float)Math.Sin(t);bars.Add((c+Vector3.up*at,c+Vector3.up*y,last,Math.Max(.9f,r),Part.RoofGreen,24));last=Math.Max(.9f,r);at=y;}
                bars.Add((c+Vector3.up*10.4f,c+Vector3.up*12.6f,1.1f,1.0f,Part.Trim,12));bars.Add((c+Vector3.up*12.6f,c+Vector3.up*14.6f,1.2f,.05f,Part.RoofGreen,12));
            }
            {var c=new Vector3(front+2.36f,Base+15.1f,mz);bars.Add((c,c+Vector3.right*.12f,1.15f,1.15f,Part.Dark,24));bars.Add((c+Vector3.right*.12f,c+Vector3.right*.15f,1.0f,1.0f,Part.Trim,24));bits.Add((c+new Vector3(.17f,.36f,0),new Vector3(.03f,.72f,.09f),Part.Dark));bits.Add((c+new Vector3(.17f,0,.24f),new Vector3(.03f,.1f,.5f),Part.Dark));}
            Named(CityBoard.OldStation,1,front+3.02f+2.6f,mz,5.77f+.9f,7);Box(front+5.4f,front+5.6f,5.95f,7.6f,mz-3.6f,mz+3.6f,Part.Dark);
            // The new one: glass under a roof that swings up over the square, carried by slanting posts.
            float n0=o1+9,n1=z1-3,f=plaza+2,b0=x0+66,nz=(n0+n1)*.5f;Slab(plaza-34,f-5,0,17,n0+3,n1-3,Part.Dark,true);
            foreach(var (sx,wx,a0,a1) in new[]{(f-5,1f,n0+3,n1-3)}){for(float z=a0;z<a1-.1f;z+=3.4f){float e=Math.Min(a1,z+3.4f);slopes.Add((new Vector3(sx+.05f,Base,z),new Vector3(sx+.05f,Base,e),new Vector3(sx+.05f,Base+17,e),new Vector3(sx+.05f,Base+17,z),new Vector3(wx,0,0),Part.TowerGlazing));Box(sx,sx+.25f,0,17,z-.08f,z+.08f,Part.Metal);}for(float y=4.2f;y<17;y+=4.2f)Box(sx,sx+.22f,y-.1f,y+.1f,a0,a1,Part.Metal);}
            {const int parts=14;float[] y=new float[parts+1],x=new float[parts+1];for(int k=0;k<=parts;k++){float t=k/(float)parts;x[k]=b0+(f+7-b0)*t;y[k]=17.4f+5.4f*(float)Math.Sin(t*Math.PI*.92f)+4.2f*t*t;}for(int k=0;k<parts;k++){Vector3 P(int j,float z,float up)=>new Vector3(x[j],Base+y[j]+up,z);var way=new Vector3(-(y[k+1]-y[k]),x[k+1]-x[k],0).normalized;slopes.Add((P(k,n0,.5f),P(k,n1,.5f),P(k+1,n1,.5f),P(k+1,n0,.5f),way,Part.Metal));slopes.Add((P(k,n0,0),P(k,n1,0),P(k+1,n1,0),P(k+1,n0,0),way*-1,Part.Trim));foreach(int e in new[]{0,1}){float z=e==0?n0:n1;slopes.Add((P(k,z,0),P(k,z,.5f),P(k+1,z,.5f),P(k+1,z,0),new Vector3(0,0,e*2-1),Part.Trim));}}
             slopes.Add((new Vector3(f+7,Base+y[parts],n0),new Vector3(f+7,Base+y[parts]+.5f,n0),new Vector3(f+7,Base+y[parts]+.5f,n1),new Vector3(f+7,Base+y[parts],n1),Vector3.right,Part.Trim));
             for(int k=0;k<=5;k++){float z=n0+4+k*(n1-n0-8)/5;var foot=new Vector3(f-1,Base,z);bars.Add((foot,new Vector3(f+4.5f,Base+21,z),.38f,.28f,Part.Trim,12));poles.Add(new StaticBoxContact(foot+new Vector3(-.4f,-.5f,-.4f),foot+new Vector3(.5f,3,.4f)));}}
            Box(f-4.7f,f-4.4f,9.6f,13.4f,nz-8.6f,nz+8.6f,Part.Dark);Named(CityBoard.Station,1,f-4.38f,nz,11.5f,14);for(int k=0;k<4;k++){float z=nz-9+k*6;Box(f-4.75f,f-4.6f,0,3.4f,z-2,z+2,Part.Panel);Box(f-4.8f,f-1.6f,3.5f,3.7f,z-2.4f,z+2.4f,Part.Trim);}Named(CityBoard.Trains,1,f-1.58f,nz,4.5f,5);Box(f-1.8f,f-1.6f,3.7f,5.2f,nz-2.7f,nz+2.7f,Part.Dark);
            // The hall goes on over the tracks on posts.
            float deck1=plaza-34,deck0=x0+14;Box(deck0,deck1,8.6f,9.4f,n0+8,n1-8,Part.Trim);for(float z=n0+8;z<n1-8.1f;z+=n1-n0-16.3f)Box(deck0,deck1,9.4f,16.4f,z,z+.3f,Part.Panel);Box(deck0,deck0+.3f,9.4f,16.4f,n0+8,n1-8,Part.Panel);Box(deck0-1,deck1+1,16.4f,17.1f,n0+7,n1-7,Part.Metal);for(float x=deck0+4;x<deck1;x+=8.2f)foreach(float z in new[]{n0+9,n1-9})Box(x-.06f,x+.06f,9.4f,16.4f,z<nz?n0+7.9f:n1-8.1f,z<nz?n0+8.1f:n1-7.9f,Part.Metal);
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
            foreach(var (track,from,cars,kind) in new[]{(0,y0+4f,5,0),(3,y0+12f,5,1),(4,y0+3f,5,0)}){float r=x0+13+track/2*21f+(track%2==0?-6.6f:6.6f);if(r+2.4f<back-1.4f)Express(r,from,cars,kind,y1-2);}
            // Before it people wait for the bus and for each other: trees in beds, lamps, benches.
            for(int k=0;k<9;k++){float z=z0+10+k*17.5f;foreach(float x in new[]{x1-4,x1-18})if(Math.Abs(z-mz)>9||x>x1-9)Planter(x,z,false);if(k%2==0)Bench(x1-11,z,1);if(k%3==1)Lamp(new Vector3(x1-24,Base,z),Vector3.right,PathLamp,.45f);}
            Pool(x1-22,n0-4,5);Slab(x1-1.2f,x1-.8f,0,1.75f,nz-2.3f,nz+2.3f,Part.Trim,true);Named(CityBoard.Bus,1,x1-.78f,nz,1.15f,4);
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
            Nose(at,at+6.5f,1);at+=6.5f;float start=z0;
            for(int c=0;c<cars&&at+18<most;c++)
            {
                float e=at+18;Box(x-w,x+w,floor,high,at,e,body);Box(x-w+.25f,x+w-.25f,high,high+.18f,at+.2f,e-.2f,Part.Metal);foreach(int i in new[]{-1,1}){float a=x+i*w;Box(Math.Min(a,a+i*.02f),Math.Max(a,a+i*.02f),2.0f,2.85f,at+.9f,e-.9f,Part.Dark);Box(Math.Min(a,a+i*.025f),Math.Max(a,a+i*.025f),1.35f,1.55f,at,e,stripe);Box(Math.Min(a,a+i*.03f),Math.Max(a,a+i*.03f),.9f,2.9f,at+1.2f,at+2.2f,Part.Metal);}
                foreach(float z in new[]{at+3,e-3})Box(x-1.1f,x+1.1f,.15f,.75f,z-1.4f,z+1.4f,Part.Dark);Box(x-.9f,x+.9f,.7f,3.5f,e,e+.35f,Part.Dark);at=e+.35f;
            }
            poles.Add(new StaticBoxContact(new Vector3(x-w,-.5f,start),new Vector3(x+w,Base+high,at)));
        }
    }
}
