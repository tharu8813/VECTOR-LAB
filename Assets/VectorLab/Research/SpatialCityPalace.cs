using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The palace at the end of the boulevard: its great gate behind a terrace, the court with the throne hall that one can walk into,
    // the houses behind it and the pavilion on the pond.
    public static partial class SpatialCityScenery
    {
        // A wall of large stones with tiles on it, in pieces, so that no more of it is drawn than one sees.
        private static void OldWall(float x0,float x1,float z0,float z1,float high)
        {
            bool alongX=x1-x0>z1-z0;float a0=alongX?x0:z0,a1=alongX?x1:z1;poles.Add(new StaticBoxContact(new Vector3(x0,-.5f,z0),new Vector3(x1,Base+high+.3f,z1)));int parts=Math.Max(1,(int)Math.Round((a1-a0)/30));
            for(int i=0;i<parts;i++)
            {
                float p=a0+(a1-a0)*i/parts,q=a0+(a1-a0)*(i+1)/parts,bx0=alongX?p:x0,bx1=alongX?q:x1,bz0=alongX?z0:p,bz1=alongX?z1:q;float mx=(bx0+bx1)*.5f,mz=(bz0+bz1)*.5f;
                Work(mx,mz,false,on=>
                {
                    foreach(var (side,middle,half) in Sides(bx0,bx1,bz0,bz1,Base))
                    {
                        var f=new Face(on,middle,side);bool long_=side>1==alongX;f.Quad(Part.Ashlar,f.P(-half,0,0),f.P(-half,high,0),f.P(half,high,0),f.P(half,0,0),f.N);if(!long_)continue;f.Box(Part.Ashlar,-half,half,0,.42f,0,.07f,false);
                        float w=(alongX?z1-z0:x1-x0)*.5f;f.Quad(Part.Giwa,f.P(-half,high-.02f,.34f),f.P(-half,high+.52f,-w),f.P(half,high+.52f,-w),f.P(half,high-.02f,.34f),f.N+Vector3.up);f.On(Part.Dancheong).Quad(f.P(-half,high-.20f,.345f),f.P(-half,high+.02f,.345f),f.P(half,high+.02f,.345f),f.P(half,high-.20f,.345f),f.N,new Vector3(0,1-1500/2048f,0),new Vector3(0,1-1412/2048f,0),new Vector3(half*2/4.8f,1-1412/2048f,0),new Vector3(half*2/4.8f,1-1500/2048f,0));
                        f.Quad(Part.Dark,f.P(-half,high-.20f,0),f.P(-half,high-.20f,.34f),f.P(half,high-.20f,.34f),f.P(half,high-.20f,0),Vector3.down);
                    }
                    var a=alongX?new Vector3(bx0,Base+high+.60f,mz):new Vector3(mx,Base+high+.60f,bz0);var b=alongX?new Vector3(bx1,Base+high+.60f,mz):new Vector3(mx,Base+high+.60f,bz1);on(Part.Trim).Box(alongX?bx0:mx-.14f,alongX?bx1:mx+.14f,Base+high+.40f,Base+high+.60f,alongX?mz-.14f:bz0,alongX?mz+.14f:bz1);on(Part.Dark).Rod(a,b,.13f,.13f,6,true);
                });
            }
        }
        // Rooms in a row round a court, open to the inside: posts, painted beams and a wall of brick with windows behind.
        private static void Corridor(float x0,float x1,float z0,float z1,int open)
        {
            const float high=3.5f,over=1.1f;bool alongX=x1-x0>z1-z0;int n=Math.Max(1,(int)Math.Round((alongX?x1-x0:z1-z0)/3.8f));float mx=(x0+x1)*.5f,mz=(z0+z1)*.5f;int back=open^1;
            var box=back==0?(x0,x0+.3f,z0,z1):back==1?(x1-.3f,x1,z0,z1):back==2?(x0,x1,z0,z0+.3f):(x0,x1,z1-.3f,z1);poles.Add(new StaticBoxContact(new Vector3(box.Item1,-.5f,box.Item3),new Vector3(box.Item2,Base+high+1,box.Item4)));Ground_(x0,x1,z0,z1,Part.Plaza,.02f);
            Vector3 Post(int i,bool rear){float t=i/(float)n,p=rear?.16f:.22f;return alongX?new Vector3(x0+(x1-x0)*t,Base,(open==2)!=rear?z0+p:z1-p):new Vector3((open==0)!=rear?x0+p:x1-p,Base,z0+(z1-z0)*t);}
            for(int i=0;i<=n;i++){var p=Post(i,false);poles.Add(new StaticBoxContact(p+new Vector3(-.17f,-.6f,-.17f),p+new Vector3(.17f,3,.17f)));}
            var roof=new TileRoof{X0=alongX?x0:x0-over,X1=alongX?x1:x1+over,Z0=alongX?z0-over:z0,Z1=alongX?z1+over:z1,Y=high+.16f,Rise=2.5f,Lift=.0f,Hip=.02f,Through=true};
            Work(mx,mz,false,on=>
            {
                foreach(var (side,middle,half) in Sides(x0,x1,z0,z1,Base))
                {
                    if(side!=open&&side!=back){var e=new Face(on,middle,side);e.Quad(Part.Lacquer,e.P(-half,high-.5f,0),e.P(-half,high+.5f,0),e.P(half,high+.5f,0),e.P(half,high-.5f,0),e.N);continue;}
                    var f=new Face(on,middle,side);float w=2*half/n;for(int i=0;i<n;i++)
                    {
                        float a=-half+i*w,c=a+w;f.Painted(BeamPatch(i),a,c,high-.46f,high,side==back?-.24f:-.38f,side==back?0:-.06f);if(side!=back)continue;
                        foreach(float d in new[]{0f,-.3f}){var u=WindowPatch;f.On(Part.Dancheong).Quad(f.P(a,0,d),f.P(a,high-.46f,d),f.P(c,high-.46f,d),f.P(c,0,d),d==0?f.N:f.N*-1,new Vector3(u.U0,u.V0,0),new Vector3(u.U0,u.V1,0),new Vector3(u.U1,u.V1,0),new Vector3(u.U1,u.V0,0));}
                    }
                }
                for(int i=0;i<=n;i++){var p=Post(i,false);on(Part.Lacquer).Rod(p+Vector3.up*.14f,p+Vector3.up*(high-.04f),.17f,.16f,12,false);on(Part.Ashlar).Rod(p,p+Vector3.up*.15f,.28f,.22f,10);var q=Post(i,true);on(Part.Lacquer).Rod(q,q+Vector3.up*(high-.04f),.17f,.16f,8,false);}
                DrawRoof(on,roof,over);
            });
            Work(mx,mz,true,on=>DrawRoofNear(on,roof,over,0,false));
        }
        // A pennant on a tall pole, a square of stone at its foot.
        private static void Pennant(float x,float z,float tall,int picture,bool alongX)
        {
            poles.Add(new StaticBoxContact(new Vector3(x-.16f,-.5f,z-.16f),new Vector3(x+.16f,Base+3,z+.16f)));Work(x,z,false,on=>
            {
                var foot=new Vector3(x,Base,z);on(Part.Ashlar).Box(x-.24f,x+.24f,Base,Base+.34f,z-.24f,z+.24f);on(Part.Lacquer).Rod(foot,foot+Vector3.up*tall,.045f,.030f,8);on(Part.Bronze).Rod(foot+Vector3.up*tall,foot+Vector3.up*(tall+.26f),.06f,.005f,6);
                var u=picture==0?new Patch(768,512,256,256):picture<3?new Patch((picture-1)*384,512,384,256):new Patch((picture-3)*256,768,256,768);float wide=picture==0?1.25f:picture<3?2.1f:1.15f,high=picture==0?1.25f:picture<3?1.4f:3.3f;Flag(on(Part.Boards),foot+Vector3.up*(tall-.12f),alongX?Vector3.right:Vector3.back,wide,high,u,x*.7f+z);
            });
        }
        // Cloth that hangs from the upper end of a pole and moves in the wind, as it was when somebody looked.
        private static void Flag(MapBuilder b,Vector3 top,Vector3 along,float wide,float high,Patch u,float turn)
        {
            const int n=8;var across=Vector3.Cross(Vector3.up,along);foreach(int s in new[]{-1,1}){var p=new Vector3[2,n+1];for(int i=0;i<=n;i++){float t=i/(float)n;var at=top+along*(wide*t)+across*((float)Math.Sin(t*5.2+turn)*.13f*t*(float)Math.Min(1,wide)+.004f*s)+Vector3.up*(-.10f*t*t*wide);p[0,i]=at+Vector3.up*-high;p[1,i]=at;}
            // It reads from left to right on both sides.
            bool turned=Vector3.Dot(Vector3.Cross(Vector3.up,across*(-s)),along)<0;b.Sheet(p,across*s,(k,i)=>new Vector3(turned?u.U1+(u.U0-u.U1)*i/n:u.U0+(u.U1-u.U0)*i/n,k==0?u.V0:u.V1,0));}
        }
        // A board with words before a place, its face to "side".
        private static void Notice(float x,float z,int side,Patch u,float wide,float high,float low=.55f)
        {
            bool row=side>1;Slab(x-(row?wide*.5f+.12f:.10f),x+(row?wide*.5f+.12f:.10f),0,.12f,z-(row?.10f:wide*.5f+.12f),z+(row?.10f:wide*.5f+.12f),Part.Ashlar,true);poles.Add(new StaticBoxContact(new Vector3(x-(row?wide*.5f:.08f),0,z-(row?.08f:wide*.5f)),new Vector3(x+(row?wide*.5f:.08f),Base+low+high,z+(row?.08f:wide*.5f))));
            Work(x,z,false,on=>{var f=new Face(on,new Vector3(x,Base,z),side);foreach(float a in new[]{-wide*.5f-.05f,wide*.5f-.01f})f.Box(Part.Dark,a,a+.06f,0,low+high+.06f,-.05f,.05f);f.Box(Part.Dark,-wide*.5f,wide*.5f,low-.04f,low+high+.05f,-.04f,.03f);f.Picture(Part.Boards,u,-wide*.5f,wide*.5f,low,low+high,.034f);});
        }
        // Posts of stone with a ball on top that keep the cars out.
        private static void Bollards(bool alongX,float at,float a0,float a1,float step,Predicate<float> free=null)
        {
            int n=Math.Max(1,(int)Math.Round((a1-a0)/step));for(int i=0;i<=n;i++){float a=a0+(a1-a0)*i/n;if(free!=null&&!free(a))continue;var p=alongX?new Vector3(a,Base,at):new Vector3(at,Base,a);if(SpatialCityStation.Clear(p.x,p.z)||SpatialCityEntrances.Before(p.x,p.z))continue;poles.Add(new StaticBoxContact(p+new Vector3(-.14f,-.6f,-.14f),p+new Vector3(.14f,.80f,.14f)));Work(p.x,p.z,true,on=>{var b=on(Part.Statue);b.Rod(p,p+Vector3.up*.58f,.15f,.13f,12,false);b.Rod(p+Vector3.up*.58f,p+Vector3.up*.62f,.16f,.16f,12);b.Rod(p+Vector3.up*.62f,p+Vector3.up*.74f,.10f,.13f,12,false);b.Rod(p+Vector3.up*.74f,p+Vector3.up*.84f,.13f,.04f,12);});}
        }
        private static void Board_(int side,float plane,float middle,float y,float wide,CityBoard what)
        {
            // The frame round a name under the eaves.
            float h=wide*.125f+.09f,w=wide*.5f+.12f;if(side<2)Box(plane+(side==0?.02f:-.16f),plane+(side==0?.16f:-.02f),y-h,y+h,middle-w,middle+w,Part.Dark);else Box(middle-w,middle+w,y-h,y+h,plane+(side==2?.02f:-.16f),plane+(side==2?.16f:-.02f),Part.Dark);Named(what,side,plane,middle,y,wide);
        }

        private static void Palace(float x0,float x1,float z0,float z1)
        {
            float m=(float)SpatialCity.RoadX[25],gate=z0+21;float w0=x0+2,w1=x1-2,s=gate,n=z1-2.5f;const float t=1.0f,high=4.6f;float second=gate+48,far=z1-72,c0=m-52,c1=m+52,hall=far-34;
            // Sand on the ways, grass in the gardens to both sides, slabs before the gate.
            Ground_(x0,x1,z0,z1,Part.Sand,.006f);Ground_(x0,x1,z0,gate-6.4f,Part.Plaza,.012f);foreach(int i in new[]{-1,1}){float a=i<0?w0+3:c1+9,b=i<0?c0-9:w1-3;for(int k=0;k<3;k++){float q0=gate+7+k*(n-gate-14)/3,q1=q0+(n-gate-14)/3-5;Ground_(a,b,q0,q1,Part.Grass,.014f);}float g0_=i<0?c0+4:m+22,g1_=i<0?m-22:c1-4;Ground_(g0_,g1_,gate+12,second-9,Part.Grass,.014f);}
            OldWall(w0,m-18.4f,s-t*.5f,s+t*.5f,high);OldWall(m+18.4f,w1,s-t*.5f,s+t*.5f,high);OldWall(w0-t*.5f,w0+t*.5f,s+t*.5f,n,high);OldWall(w1-t*.5f,w1+t*.5f,s+t*.5f,n,high);OldWall(w0+t*.5f,w1-t*.5f,n-t*.5f,n+t*.5f,high);
            // The watch tower at the corner.
            Plinth(w1-9,w1-1.6f,s-11.5f,s-4,0,4.2f,false);WoodHouse(w1-7.9f,w1-2.7f,s-10.4f,s-5.1f,4.2f,2.7f,2,2,2.3f,1.4f,1,(side,i)=>Bay.Open,.52f,3,.17f,.42f);

            // The great gate: three vaulted ways through a base of stone, a house of two storeys on it.
            const float half=18,deep=6.4f,stone=7.2f;float g0=gate-deep,g1=gate+deep;foreach(var (a,c) in new[]{(-half,-10.6f),(-6.4f,-3.0f),(3.0f,6.4f),(10.6f,half)})poles.Add(new StaticBoxContact(new Vector3(m+a,-.5f,g0),new Vector3(m+c,Base+stone,g1)));foreach(var (a,c) in new[]{(-10.6f,-6.4f),(-3f,3f),(6.4f,10.6f)})poles.Add(new StaticBoxContact(new Vector3(m+a,Base+4.2f,g0),new Vector3(m+c,Base+stone,g1)));
            Work(m,gate,false,on=>
            {
                Vaulted(on,new Vector3(m,Base,g0),2,-half,half,stone,2*deep,Part.Ashlar,Part.Statue,(-8.5f,2.1f,2.15f),(0f,3f,2.35f),(8.5f,2.1f,2.15f));foreach(int side in new[]{2,3}){var f=new Face(on,new Vector3(m,Base,side==2?g0:g1),side);foreach(var (a,c) in new[]{(-half,-10.95f),(-6.05f,-3.35f),(3.35f,6.05f),(10.95f,half)})f.Box(Part.Ashlar,a-(a<-17?.10f:0),c+(c>17?.10f:0),0,.62f,0,.10f,false);
                    f.Box(Part.Ashlar,-half-.22f,half+.22f,stone-.02f,stone+.34f,-.5f,.22f);f.Box(Part.Ashlar,-half-.12f,half+.12f,stone-.26f,stone-.02f,-.3f,.12f);
                    // The parapet of brick with its slits and a tiled top.
                    for(int k=0;k<15;k++){float a=-half+k*2.4f+.06f,c=a+2.28f;f.Box(Part.WallDarkBrick,a,c,stone+.34f,stone+1.30f,-.30f,.06f);f.Box(Part.Dark,a-.05f,c+.05f,stone+1.30f,stone+1.42f,-.40f,.16f);foreach(float e in new[]{a+.5f,a+1.14f,a+1.78f})f.Box(Part.Dark,e-.09f,e+.09f,stone+.68f,stone+.98f,-.31f,.068f);}
                    // Spouts for the rain.
                    foreach(float a in new[]{-15.5f,-4.7f,4.7f,15.5f}){f.Box(Part.Ashlar,a-.18f,a+.18f,stone-.75f,stone-.42f,0,.62f);f.Box(Part.Dark,a-.09f,a+.09f,stone-.70f,stone-.50f,.60f,.625f);}}
                foreach(int side in new[]{0,1}){var f=new Face(on,new Vector3(m+(side==0?-half:half),Base,gate),side);f.Box(Part.Ashlar,-deep-.2f,deep+.2f,stone-.02f,stone+.34f,-.5f,.22f);for(int k=0;k<5;k++){float a=-deep+.4f+k*2.4f;f.Box(Part.WallDarkBrick,a,a+2.28f,stone+.34f,stone+1.30f,-.30f,.06f);f.Box(Part.Dark,a-.05f,a+2.33f,stone+1.30f,stone+1.42f,-.40f,.16f);}}
                on(Part.Plaza).Quad(new Vector3(m-half,Base+stone+.33f,g0),new Vector3(m-half,Base+stone+.33f,g1),new Vector3(m+half,Base+stone+.33f,g1),new Vector3(m+half,Base+stone+.33f,g0),Vector3.up);
                // The leaves of the gate stand open inside the ways.
                foreach(var (at,r,h) in new[]{(-8.5f,2.1f,3.4f),(0f,3f,4.2f),(8.5f,2.1f,3.4f)})foreach(int e in new[]{-1,1}){var f=new Face(on,new Vector3(m+at+e*(r-.09f),Base,gate+r*.5f+.2f),e<0?1:0);f.Box(Part.Lacquer,-r*.5f,r*.5f,.05f,h,-.07f,0);f.Picture(Part.Dancheong,GatePatch,-r*.5f,r*.5f,.05f,h,.004f);}
            });
            WoodHouse(m-12.6f,m+12.6f,gate-4.0f,gate+4.0f,stone+.34f,3.7f,5,2,4.3f,2.7f,2,(side,i)=>Bay.Plank,1,7);
            WoodHouse(m-10.4f,m+10.4f,gate-2.9f,gate+2.9f,stone+6.2f,2.9f,5,2,4.7f,2.8f,2,(side,i)=>side<2?Bay.Plank:Bay.Doors,1,7);Board_(2,gate-3.75f,m,stone+7.75f,5.0f,CityBoard.Gate);

            // The terrace before it, with railings, and the way of the king in its middle.
            float front=z0+3.2f;Ground_(m-12,m+12,front,g0,Part.Plaza,.20f);Ground_(m-2.6f,m+2.6f,front,g0,Part.Ashlar,.215f);raises.Add(new Raise(m-12,m+12,front,g0,.20f,.20f,-1));for(int k=0;k<2;k++)Slab(m-12.3f+k*.3f,m+12.3f-k*.3f,0,.10f*(k+1)-.002f,front-.36f*(2-k),front-.36f*(1-k),Part.Ashlar,false);foreach(int i in new[]{-1,1}){Slab(m+i*12,m+i*12.35f,0,.22f,front,g0,Part.Ashlar,false);StoneRail(false,m+i*12.2f,front,g0-1.6f,.20f,true);}
            Bollards(true,z0+1.1f,x0+3,x1-3,1.7f,a=>Math.Abs(a-m)>1.6f);
            foreach(int i in new[]{-1,1})
            {
                // The beasts that keep fire away, on their stands.
                float x=m+i*21.5f,z=g0-3.4f;poles.Add(new StaticBoxContact(new Vector3(x-1.25f,-.5f,z-1.7f),new Vector3(x+1.25f,Base+3.4f,z+1.7f)));
                Work(x,z,false,on=>{var b=on(Part.Ashlar);b.Box(x-1.35f,x+1.35f,Base,Base+.24f,z-1.8f,z+1.8f);b.Box(x-1.12f,x+1.12f,Base+.24f,Base+1.12f,z-1.55f,z+1.55f);b.Box(x-1.28f,x+1.28f,Base+1.12f,Base+1.34f,z-1.72f,z+1.72f,true);foreach(var (side,middle,h) in Sides(x-1.12f,x+1.12f,z-1.55f,z+1.55f,Base)){var f=new Face(on,middle,side);f.Box(Part.Ashlar,-h+.18f,h-.18f,.40f,.98f,0,.035f);}on(Part.Statue).Figure(SpatialCitySculpture.Haetae,new Vector3(x,Base+1.33f,z+.12f),i*-.16f,1.12f);});
                for(int k=0;k<4;k++)Pennant(m+i*13.4f,front+1.2f+k*3.0f,5.2f,0,i>0);Pennant(m+i*30,z0+5,8,1,i>0);
                Notice(m+i*28,g0-1.2f,2,i<0?new Patch(1024,512,512,768):new Patch(1536,512,512,768),1.5f,2.1f);foreach(float a in new[]{34f,41f})if(i<0||a<40)Bench(m+i*a,g0-2.4f,1,false);
                foreach(float a in new[]{25f,46f})Light(m+i*a,z0+4.5f,new Vector3(0,0,1));
            }
            // Where the tickets are sold, inside the gate.
            Slab(m+27,m+33,0,.18f,gate+12,gate+15.5f,Part.Ashlar,true);WoodHouse(m+27.6f,m+32.4f,gate+12.6f,gate+15,.18f,2.6f,2,1,1.6f,.8f,0,(side,i)=>side==2?Bay.Window:Bay.Doors,.52f,0,.13f,.34f);WoodSolids(m+27.6f,m+32.4f,gate+12.6f,gate+15,.18f,2.6f,2,1,(side,i)=>Bay.Doors,.13f);

            // The way of the king: stone slabs from gate to gate. Then the second gate, open in the middle.
            Ground_(m-5.4f,m+5.4f,g1,second-5,Part.Court,.018f);Ground_(m-1.8f,m+1.8f,g1,second-5,Part.Ashlar,.05f);foreach(int i in new[]{-1,1}){Plinth(Math.Min(m+i*2.9f,m+i*13),Math.Max(m+i*2.9f,m+i*13),second-5.4f,second+5.4f,0,.72f);foreach(int e in new[]{2,3})Stair(m+i*9.6f-1.8f,m+i*9.6f+1.8f,second+(e==2?5.4f:-5.4f),e,0,.72f);}
            Bay Gates(int side,int i)=>side<2?Bay.Plank:Bay.Open;WoodHouse(m-12,m+12,second-4,second+4,0,5.9f,5,2,4.6f,2.6f,2,Gates,.52f,5,.27f);WoodSolids(m-12,m+12,second-4,second+4,0,5.9f,5,2,Gates,.27f);
            foreach(int i in new[]{-1,1}){float a=m+i*7.2f;poles.Add(new StaticBoxContact(new Vector3(a-4.7f,-.5f,second-.15f),new Vector3(a+4.7f,Base+5.2f,second+.15f)));}
            Work(m,second,false,on=>
            {
                foreach(int side in new[]{2,3}){var f=new Face(on,new Vector3(m,Base,second+(side==2?-.12f:.12f)),side);foreach(int i in new[]{-1,1})for(int k=0;k<2;k++){float a=i*(4.8f+k*4.8f)-2.35f;f.Picture(Part.Dancheong,GatePatch,a,a+4.7f,.72f,4.9f,0);f.Box(Part.Lacquer,a,a+4.7f,4.9f,5.3f,-.1f,.06f);}}
                foreach(float x in new[]{-12f,-7.2f,-2.4f,2.4f,7.2f,12f})on(Part.Lacquer).Rod(new Vector3(m+x,Base,second),new Vector3(m+x,Base+6,second),.27f,.25f,14,false);
                foreach(int e in new[]{-1,1}){var f=new Face(on,new Vector3(m+e*2.10f,Base,second+1.2f),e<0?1:0);f.Box(Part.Lacquer,-1.1f,1.1f,.05f,4.9f,-.07f,0);f.Picture(Part.Dancheong,GatePatch,-1.1f,1.1f,.05f,4.9f,.004f);}
            });
            Board_(2,second-4.85f,m,5.35f,3.4f,CityBoard.SecondGate);
            Corridor(c0,m-14.6f,second-3,second+3,3);Corridor(m+14.6f,c1,second-3,second+3,3);Corridor(c0,c0+6,second+3,far,1);Corridor(c1-6,c1,second+3,far,0);Corridor(c0,m-9,far,far+6,2);Corridor(m+9,c1,far,far+6,2);

            // The court with its rough slabs, stones for the ranks along the way, and the throne hall on two terraces.
            Ground_(c0+6,c1-6,second+5.4f,far,Part.Court,.014f);float ter=hall-20.2f;Ground_(m-4.4f,m+4.4f,second+5.4f,ter,Part.Statue,.030f);Ground_(m-1.6f,m+1.6f,second+5.4f,ter,Part.Ashlar,.055f);
            for(int k=0;k<9;k++)foreach(int i in new[]{-1,1}){float z=second+14+k*3.6f,x=m+i*6;if(z>ter-5)continue;poles.Add(new StaticBoxContact(new Vector3(x-.24f,-.5f,z-.14f),new Vector3(x+.24f,Base+1,z+.14f)));Work(x,z,true,on=>{var b=on(Part.Ashlar);b.Box(x-.36f,x+.36f,Base,Base+.12f,z-.26f,z+.26f);b.Box(x-.22f,x+.22f,Base+.12f,Base+.98f,z-.11f,z+.11f);b.Box(x-.17f,x+.17f,Base+.98f,Base+1.04f,z-.08f,z+.08f);on(Part.Dark).Box(x-.045f,x+.045f,Base+.42f,Base+.86f,z-.115f,z-.109f);});}
            for(int k=0;k<2;k++)
            {
                float e=(1-k)*3.2f,y=1.25f*(k+1),a0=m-24-e,a1=m+24+e,b0=hall-17-e,b1=hall+15+e;Plinth(a0,a1,b0,b1,y-1.25f,y,true,true,Part.Ashlar);Stair(m-3.6f,m+3.6f,b0,3,y-1.25f,y);
                foreach(float z in new[]{b0+.25f,b1-.25f}){bool gap=z<hall;StoneRail(true,z,a0+.2f,gap?m-4.1f:a1-.2f,y,true);if(gap)StoneRail(true,z,m+4.1f,a1-.2f,y,true);}foreach(int i in new[]{-1,1}){float x=i<0?a0+.25f:a1-.25f;Stair(hall-1.6f,hall+1.6f,i<0?a0:a1,i<0?1:0,y-1.25f,y);StoneRail(false,x,b0+.25f,hall-2.1f,y,true);StoneRail(false,x,hall+2.1f,b1-.25f,y,true);}
            }
            const float floor=3.3f;Plinth(m-16.6f,m+16.6f,hall-11.7f,hall+11.7f,2.5f,floor,true,true,Part.Ashlar);foreach(float a in new[]{-6f,0f,6f})Stair(m+a-1.7f,m+a+1.7f,hall-11.7f,3,2.5f,floor,Part.Ashlar,false);
            Bay Throne(int side,int i)=>side==2?i>0&&i<4?Bay.Way:Bay.Doors:side==3?Bay.Doors:Bay.Window;WoodHouse(m-15,m+15,hall-10.2f,hall+10.2f,floor,5.3f,5,4,5.0f,3.2f,3,Throne,1,7,.30f,.70f,false);WoodSolids(m-15,m+15,hall-10.2f,hall+10.2f,floor,5.3f,5,4,Throne,.30f);
            WoodHouse(m-11.4f,m+11.4f,hall-6.8f,hall+6.8f,10.7f,3.1f,5,3,5.6f,3.3f,3,(side,i)=>Bay.Window,.52f,7,.24f,.6f);Board_(2,hall-7.9f,m,12.35f,4.4f,CityBoard.Throne);ThroneRoom(m,hall,floor);
            foreach(int i in new[]{-1,1})
            {
                // Burners for incense on three feet, and vats of water against fire.
                foreach(var (x,z,y,wide) in new[]{(m+i*18.6f,hall-14.2f,2.5f,.80f),(m+i*26,hall-25,0f,1.05f)}){poles.Add(new StaticBoxContact(new Vector3(x-wide,-.5f,z-wide),new Vector3(x+wide,Base+y+1.4f,z+wide)));Work(x,z,false,on=>{var b=on(Part.Bronze);var c=new Vector3(x,Base+y,z);for(int k=0;k<3;k++){double a=k*2.094;var o=new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a));b.Rod(c+o*(wide*.62f),c+o*(wide*.70f)+Vector3.up*.42f,.07f,.11f,8);}
                    float last=wide*.35f,at=.30f;foreach(var (r,h) in new[]{(.78f,.42f),(1f,.66f),(1f,.86f),(.80f,1.02f),(.92f,1.10f)}){b.Rod(c+Vector3.up*at,c+Vector3.up*h,last,wide*r,20,h>1.05f);last=wide*r;at=h;}foreach(int e in new[]{-1,1}){b.Rod(c+new Vector3(e*wide*.90f,.95f,0),c+new Vector3(e*wide*1.08f,1.34f,0),.05f,.05f,6);b.Rod(c+new Vector3(e*wide*1.08f,1.34f,0),c+new Vector3(e*wide*.80f,1.36f,0),.05f,.05f,6);}});}
            }
            // Behind it the houses where the king worked and slept.
            float inner=far+20;foreach(var (x,z,w,d) in new[]{(0f,0f,17f,9f),(-24f,0f,11f,7.5f),(24f,0f,11f,7.5f),(0f,26f,24f,9f),(-34f,27f,13f,8f),(34f,27f,13f,8f)})
            {
                float a=m+x,e=inner+z;if(e+d*.5f+4>n)continue;int nx=Math.Max(3,(int)Math.Round(w/3.2f)),nz=2;bool great=w>15;Plinth(a-w*.5f-1.5f,a+w*.5f+1.5f,e-d*.5f-1.5f,e+d*.5f+1.5f,0,.9f);Stair(a-1.6f,a+1.6f,e-d*.5f-1.5f,3,0,.9f);
                Bay Room(int side,int i)=>side<2?Bay.Window:side==3&&i%2==0?Bay.Window:Bay.Doors;WoodHouse(a-w*.5f,a+w*.5f,e-d*.5f,e+d*.5f,.9f,3.3f,nx,nz,3.4f,1.9f,great?1:0,Room,.52f,great?5:3,.20f,.50f);WoodSolids(a-w*.5f,a+w*.5f,e-d*.5f,e+d*.5f,.9f,3.3f,nx,nz,Room,.20f);
            }
            Pavilion(m-80,far-10);
            // Old trees in the gardens to both sides, shrubs along the ways, benches and lamps under them.
            for(int k=0;k<420;k++)
            {
                float x=dice.Range(w0+4,w1-4),z=dice.Range(gate+6,n-4);if(x>c0-6&&x<c1+6&&z>second-9&&z<far+9||Math.Abs(x-m)<20&&z<second||Math.Abs(x-m)<46&&z>far||Math.Abs(x-(m-80))<28&&Math.Abs(z-far+10)<41||x>m+24&&x<m+36&&z<gate+19||!Room(x,z,6.5f))continue;Plant(x,z,dice.Range(6,11));
            }
            for(int k=0;k<6;k++)foreach(int i in new[]{-1,1}){Bench(m+i*14,g1+6+k*5.5f,i);if(k%2==0)Light(m+i*17,g1+8.5f+k*5.5f,new Vector3(-i,0,0));}
            foreach(int i in new[]{-1,1})for(int k=0;k<9;k++){float x=m+i*(8.2f+.4f*(k%3)),z=g1+4+k*3.7f;if(Room(x,z,.8f))bushes.Add((new Vector3(x,Base+.38f,z),.42f+.10f*(k%3)));}
            // At night the walls, the eaves and the hall stand in the light.
            foreach(int i in new[]{-1,1}){Shine(m+i*23,.4f,g0-7.5f,m+i*21.3f,3,g0-3,1500,14,80);Shine(m+i*34,.4f,gate-4,m+i*36,3.2f,gate,1500,20,150);Shine(m+i*5,.4f,g0-8,m+i*9,7,g0,9000,30,95);Shine(m+i*15,.4f,g0-7,m+i*12,9,gate,9000,34,80);Shine(m+i*11,stone+.6f,g0+1.2f,m+i*5,stone+7,gate-3,2600,22,95);Shine(m+i*8,.4f,second-10,m+i*5,6,second,4200,26,95);Shine(m+i*12,1.6f,hall-19,m+i*8,9,hall-8,9000,34,90);Shine(m+i*20,2.8f,hall-13,m+i*9,13,hall-4,3200,34,60);}
        }
        // The great hall from inside: tall red posts, a painted ceiling, and the throne on its dais before the screen of the five peaks.
        private static void ThroneRoom(float m,float hall,float floor)
        {
            foreach(float x in new[]{-9f,-3f,3f,9f})foreach(float z in new[]{-4.4f,4.4f}){float r=.36f;poles.Add(new StaticBoxContact(new Vector3(m+x-r,Base+floor-.3f,hall+z-r),new Vector3(m+x+r,Base+floor+3,hall+z+r)));Work(m,hall,false,on=>{var p=new Vector3(m+x,Base+floor,hall+z);on(Part.Ashlar).Rod(p,p+Vector3.up*.18f,.62f,.50f,14);on(Part.Lacquer).Rod(p+Vector3.up*.17f,p+Vector3.up*7.3f,r,r*.94f,16,false);});}
            float back=hall+5.6f;Plinth(m-3.8f,m+3.8f,back-2.6f,back+2.2f,floor,floor+1.0f,false,false);poles.Add(new StaticBoxContact(new Vector3(m-3.8f,Base+floor-.3f,back-2.6f),new Vector3(m+3.8f,Base+floor+2.4f,back+2.2f)));
            Work(m,hall,false,on=>
            {
                // The ceiling over the outer aisle, and the higher one in the middle.
                float low=floor+5.42f,up=floor+7.3f;void Fields(float a0,float a1,float b0,float b1,float y){int na=Math.Max(1,(int)Math.Round((a1-a0)/1.7f)),nb=Math.Max(1,(int)Math.Round((b1-b0)/1.7f));var u=CeilingPatch;for(int i=0;i<na;i++)for(int k=0;k<nb;k++){float p=a0+(a1-a0)*i/na,q=a0+(a1-a0)*(i+1)/na,r=b0+(b1-b0)*k/nb,t=b0+(b1-b0)*(k+1)/nb;on(Part.Dancheong).Quad(new Vector3(p,Base+y,r),new Vector3(p,Base+y,t),new Vector3(q,Base+y,t),new Vector3(q,Base+y,r),Vector3.down,new Vector3(u.U0,u.V0,0),new Vector3(u.U0,u.V1,0),new Vector3(u.U1,u.V1,0),new Vector3(u.U1,u.V0,0));}}
                Fields(m-15,m+15,hall-10.2f,hall-4.4f,low);Fields(m-15,m+15,hall+4.4f,hall+10.2f,low);Fields(m-15,m-9,hall-4.4f,hall+4.4f,low);Fields(m+9,m+15,hall-4.4f,hall+4.4f,low);Fields(m-9,m+9,hall-4.4f,hall+4.4f,up);
                foreach(var (side,o,h) in new[]{(3,new Vector3(m,Base,hall-4.4f),9f),(2,new Vector3(m,Base,hall+4.4f),9f),(1,new Vector3(m-9,Base,hall),4.4f),(0,new Vector3(m+9,Base,hall),4.4f)}){var f=new Face(on,o,side);int n=(int)Math.Round(h*2/6);n=Math.Max(1,n);for(int i=0;i<n;i++){float a=-h+2*h*i/n,c=-h+2*h*(i+1)/n;f.Picture(Part.Dancheong,BeamPatch(i),a,c,low-.7f,low+.1f,.05f);f.Box(Part.Lacquer,a,c,low-.72f,low-.70f,-.3f,.05f);f.Picture(Part.Dancheong,new Patch((i&1)*1024,196,1024,248),a,c,low+.1f,up,.03f);f.On(Part.Dancheong).Quad(f.P(a,low-.7f,-.3f),f.P(a,low+.1f,-.3f),f.P(c,low+.1f,-.3f),f.P(c,low-.7f,-.3f),f.N*-1,new Vector3(BeamPatch(i).U0,BeamPatch(i).V0,0),new Vector3(BeamPatch(i).U0,BeamPatch(i).V1,0),new Vector3(BeamPatch(i).U1,BeamPatch(i).V1,0),new Vector3(BeamPatch(i).U1,BeamPatch(i).V0,0));}}
                // The dais with its red cloth, the screen, the throne, and the canopy over it.
                var d=new Face(on,new Vector3(m,Base+floor+1.0f,back),2);var cloth=CarpetPatch;on(Part.Dancheong).Quad(d.P(-1.7f,.012f,2.5f),d.P(-1.7f,.012f,-1.2f),d.P(1.7f,.012f,-1.2f),d.P(1.7f,.012f,2.5f),Vector3.up,new Vector3(cloth.U0,cloth.V0,0),new Vector3(cloth.U1,cloth.V0,0),new Vector3(cloth.U1,cloth.V1,0),new Vector3(cloth.U0,cloth.V1,0));
                for(int k=0;k<5;k++)d.Box(Part.Lacquer,-1.3f,1.3f,-1.0f,-1.0f+.2f*(k+1),2.6f,2.6f+.30f*(5-k));foreach(int e in new[]{-1,1}){d.Box(Part.Gold,e*1.42f-.06f,e*1.42f+.06f,-1f,.28f,2.6f,2.72f);d.Box(Part.Lacquer,e*2.7f-1.1f,e*2.7f+1.1f,.38f,.46f,2.42f,2.52f);for(int k=0;k<6;k++)d.Box(Part.Lacquer,e*2.7f-1.05f+k*.42f-.03f,e*2.7f-1.05f+k*.42f+.03f,0,.40f,2.44f,2.50f);d.Box(Part.Lacquer,e*3.72f-.05f,e*3.72f+.05f,.38f,.46f,-1.9f,2.5f);}
                d.Box(Part.Lacquer,-2.75f,2.75f,.0f,2.95f,-1.72f,-1.60f);d.Picture(Part.Dancheong,PeaksPatch,-2.6f,2.6f,.18f,2.80f,-1.595f);
                d.Box(Part.Lacquer,-.62f,.62f,.0f,.52f,-.55f,.45f);d.Box(Part.Gold,-.64f,.64f,.46f,.52f,-.57f,.47f);d.Box(Part.Red,-.54f,.54f,.52f,.62f,-.42f,.42f);d.Box(Part.Lacquer,-.62f,.62f,.52f,1.62f,-.58f,-.48f);d.Box(Part.Gold,-.40f,.40f,.80f,1.42f,-.475f,-.465f);on(Part.Gold).Figure(SpatialCitySculpture.Dragon,d.P(0,1.60f,-.53f),0,.9f);foreach(int e in new[]{-1,1}){d.Box(Part.Lacquer,e*.58f-.05f,e*.58f+.05f,.52f,.94f,-.5f,.42f);on(Part.Gold).Figure(SpatialCitySculpture.Dragon,d.P(e*.58f,.92f,.32f),0,.42f);d.Box(Part.Gold,e*1.9f-.03f,e*1.9f+.03f,0,1.5f,.9f,.96f);on(Part.Lamp).Rod(d.P(e*1.9f,1.5f,.93f),d.P(e*1.9f,1.85f,.93f),.10f,.12f,10);}
                d.Painted(BeamPatch(0),-2.9f,2.9f,4.35f,4.95f,-1.9f,1.9f);foreach(int e in new[]{-1,1})foreach(float z in new[]{-1.75f,1.75f})d.Rod(Part.Lacquer,d.P(e*2.75f,0,z),d.P(e*2.75f,4.4f,z),.11f,.10f,10);for(int k=0;k<9;k++)d.Painted(ArmEnd,-2.9f+k*.70f,-2.62f+k*.70f,4.95f,5.25f,1.6f,1.95f);
                // Doors that hang from the eaves, folded up out of the way.
                var g=new Face(on,new Vector3(m,Base+floor,hall-10.2f),2);for(int i=0;i<12;i++){float a=-9+i*1.5f+.06f,c=a+1.38f;if(i%4==0)a+=.3f;if(i%4==3)c-=.3f;var u=LeafPatch;foreach(int e in new[]{0,1})on(Part.Dancheong).Quad(g.P(a,4.30f+.06f*e,.25f),g.P(a,4.38f+.06f*e,2.6f),g.P(c,4.38f+.06f*e,2.6f),g.P(c,4.30f+.06f*e,.25f),e==0?Vector3.down:Vector3.up,new Vector3(u.U0,u.V1,0),new Vector3(u.U0,u.V0,0),new Vector3(u.U1,u.V0,0),new Vector3(u.U1,u.V1,0));}
            });
            Shine(m,floor+6.6f,hall-1,m,floor+1.5f,hall+5.5f,900,16,110,Warm,true);foreach(int i in new[]{-1,1})Shine(m+i*7,floor+5.0f,hall-7,m+i*6,floor,hall-3,380,13,140,Warm,true);
        }
        // The pavilion where the king gave his feasts: on tall pillars of stone, on an island in a pond.
        private static void Pavilion(float px,float pz)
        {
            const float pw=22,pd=34;foreach(var (a0,a1,b0,b1) in new[]{(px-pw-.8f,px-pw,pz-pd-.8f,pz+pd+.8f),(px+pw,px+pw+.8f,pz-pd-.8f,pz-9.6f),(px+pw,px+pw+.8f,pz-6.4f,pz+pd+.8f),(px-pw,px+pw,pz-pd-.8f,pz-pd),(px-pw,px+pw,pz+pd,pz+pd+.8f)})Plinth(a0,a1,b0,b1,0,.55f,false);
            Ground_(px-pw,px+pw,pz-pd,pz+pd,Part.Water,.12f);const float ground=.95f;Plinth(px-11,px+13,pz-19,pz+15,0,ground,true,true,Part.Ashlar);Plinth(px+13,px+pw+.8f,pz-9.6f,pz-6.4f,0,ground,true);Stair(pz-9.4f,pz-6.6f,px+pw+.8f,0,0,ground);
            foreach(float z in new[]{pz-9.5f,pz-6.5f})StoneRail(true,z,px+13,px+pw+.8f,ground,true);StoneRail(true,pz-18.8f,px-10.8f,px+12.8f,ground,true);StoneRail(true,pz+14.8f,px-10.8f,px+12.8f,ground,true);StoneRail(false,px-10.8f,pz-18.8f,pz+14.8f,ground,true);StoneRail(false,px+12.8f,pz-18.8f,pz-9.7f,ground,true);StoneRail(false,px+12.8f,pz-6.3f,pz+14.8f,ground,true);
            for(int i=0;i<5;i++)for(int k=0;k<7;k++)
            {
                bool rim=i==0||i==4||k==0||k==6;float x=px-9+i*4.75f,z=pz-17+k*4.9f;poles.Add(new StaticBoxContact(new Vector3(x-.42f,Base+.5f,z-.42f),new Vector3(x+.42f,Base+5,z+.42f)));
                Work(px,pz,false,on=>{var b=on(Part.Ashlar);if(rim){b.Box(x-.42f,x+.42f,Base+ground,Base+5,z-.42f,z+.42f);b.Box(x-.50f,x+.50f,Base+ground,Base+ground+.22f,z-.5f,z+.5f);b.Box(x-.50f,x+.50f,Base+4.7f,Base+5,z-.5f,z+.5f);}else b.Rod(new Vector3(x,Base+ground,z),new Vector3(x,Base+5,z),.44f,.37f,16,false);});
            }
            Work(px,pz,false,on=>
            {
                on(Part.Lacquer).Box(px-10.2f,px+11.2f,Base+5.02f,Base+5.5f,pz-18.2f,pz+13.6f,false);var u=CeilingPatch;for(int i=0;i<9;i++)for(int k=0;k<14;k++){float a=px-10.2f+i*21.4f/9,c=a+21.4f/9,p=pz-18.2f+k*31.8f/14,q=p+31.8f/14;on(Part.Dancheong).Quad(new Vector3(a,Base+5.02f,p),new Vector3(a,Base+5.02f,q),new Vector3(c,Base+5.02f,q),new Vector3(c,Base+5.02f,p),Vector3.down,new Vector3(u.U0,u.V0,0),new Vector3(u.U0,u.V1,0),new Vector3(u.U1,u.V1,0),new Vector3(u.U1,u.V0,0));}
                foreach(var (side,middle,half) in Sides(px-10.1f,px+11.1f,pz-18.1f,pz+13.5f,Base)){var f=new Face(on,middle,side);f.Picture(Part.Dancheong,BeamPatch(1),-half,half,5.02f,5.5f,.115f);f.Box(Part.Lacquer,-half,half,6.3f,6.42f,-.12f,0);int n=(int)(half*2/1.05f);for(int k=0;k<=n;k++){float a=-half+2*half*k/n;f.Box(Part.Lacquer,a-.05f,a+.05f,5.5f,6.32f,-.11f,-.01f);}f.Box(Part.RoofGreen,-half,half,5.62f,6.02f,-.08f,-.04f);}
            });
            WoodHouse(px-9,px+10,pz-17,pz+12.4f,5.5f,3.7f,5,7,7.2f,3.1f,2,(side,i)=>Bay.Open,.52f,7,.24f,.55f);Board_(1,px+10.95f,pz-2.3f,8.55f,3.2f,CityBoard.Pavilion);
            foreach(int i in new[]{-1,1}){Shine(px+i*9,1.3f,pz+i*12,px,5,pz,2600,26,120);Shine(px+20,.8f,pz+i*13,px+6,8,pz,5200,34,80);}
        }
    }
}
