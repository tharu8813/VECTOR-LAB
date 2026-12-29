using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What stands out of a front and on a roof: piers, fins, hoods, railings, a storey set back at the top, copings,
    // condensers, ducts and tanks. Only to be seen: nothing here is solid. All of it comes from the seed of the house.
    public static partial class SpatialCityScenery
    {
        private static bool Dressed(Building h)=>h.Solid&&h.Venue==null&&h.Shape!=Shape.Cottage;
        // The front of one side, above the shops.
        private static void Relief(Building h,int side,float plane,float a0,float a1,int bays,float upper,Part body,Func<Part,MapBuilder> B)
        {
            if(!Dressed(h))return;
            int kind=(h.Seed/7)%3;float bay=(a1-a0)/bays,scale=bay/BayWidth,top=h.Top;bool shops=(h.Shops>>side&1)!=0;
            // Signs hang on the lowest storey over a shop.
            float from=upper+(shops?FloorHeight*.96f:0);int first=shops?1:0,floors=h.Floors-h.From;var o=OpeningOf(h.Style);
            if(top-from<FloorHeight)return;
            void Pier(float at,float half,float y0,float y1,float deep,Part part)=>B(part).Ledge(side,plane,Math.Max(a0,at-half),Math.Min(a1,at+half),y0,y1,0,deep);
            if(h.Style==Style.Apartment)
            {
                // Balcony railings along the projecting apartment slabs break up repetitive concrete bands.
                var m=B(Part.Metal);
                for(int f=first;f<Math.Min(floors,8);f++)
                {
                    float y=upper+f*FloorHeight;
                    m.Rod(On(side,plane,a0+.08f,.45f,y+1.02f),On(side,plane,a1-.08f,.45f,y+1.02f),.018f,.018f,4,false);
                    m.Rod(On(side,plane,a0+.08f,.45f,y+.56f),On(side,plane,a1-.08f,.45f,y+.56f),.012f,.012f,4,false);
                    int posts=Math.Max(2,bays*2);
                    for(int p=0;p<=posts;p++)
                    {
                        float a=a0+.08f+(a1-a0-.16f)*p/posts;
                        m.Rod(On(side,plane,a,.45f,y+.04f),On(side,plane,a,.45f,y+1.02f),.011f,.011f,4,false);
                    }
                }
                return;
            }
            switch(h.Style)
            {
                case Style.Office:
                    if(kind<2){int step=kind==0?1:bays>5?3:2;float half=(kind==0?.13f:.24f),deep=kind==0?.15f:.3f;for(int k=0;k<=bays;k+=step)Pier(a0+k*bay,half,from,top-.12f,deep,body);if(bays%step!=0)Pier(a1,half,from,top-.12f,deep,body);}
                    // Hoods against the sun over each row of windows, framed by solid corner piers.
                    else
                    {
                        Pier(a0,.20f,from,top-.12f,.14f,body);Pier(a1,.20f,from,top-.12f,.14f,body);
                        for(int f=first;f<floors;f++)B(Part.Trim).Ledge(side,plane,a0+.1f,a1-.1f,upper+f*FloorHeight+o.Y1+.03f,upper+f*FloorHeight+o.Y1+.10f,0,.42f);
                    }
                    break;
                case Style.Glass:
                    if(kind==0)for(int k=0;k<=bays*2;k++)Pier(a0+k*bay*.5f,.035f,from,top,.16f,Part.Metal);
                    else if(kind==1){for(int f=first;f<=floors;f++)B(Part.Metal).Ledge(side,plane,a0,a1,upper+f*FloorHeight-.10f,upper+f*FloorHeight+.02f,0,.22f);for(int k=0;k<=bays;k+=2)Pier(a0+k*bay,.05f,from,top,.12f,Part.Metal);}
                    else for(int k=0;k<=bays;k++)Pier(a0+k*bay,k%4==0?.2f:.04f,from,top,k%4==0?.26f:.09f,k%4==0?Part.Trim:Part.Metal);
                    break;
                case Style.Tile:
                case Style.Brick:
                    // Corner pilasters soften 90° box silhouettes; brick buildings also get a stone belt course and top cornice.
                    Pier(a0,.18f,from,top-.10f,.055f,Part.Trim);Pier(a1,.18f,from,top-.10f,.055f,Part.Trim);
                    if(h.Style==Style.Brick)
                    {
                        B(Part.Trim).Ledge(side,plane,a0-.04f,a1+.04f,top-.24f,top-.08f,0,.15f);
                        if(!shops&&upper>Base)B(Part.Trim).Ledge(side,plane,a0-.03f,a1+.03f,upper-.14f,upper+.04f,0,.11f);
                    }
                    // Asymmetric rainwater downspout tucked near one edge of alternating masonry facades.
                    if((h.Seed+side)%3==0&&a1-a0>4f)
                    {
                        float pipeA=(h.Seed&1)==0?a0+.28f:a1-.28f;float yStart=shops?upper+.12f:Base+.12f;
                        var m=B(Part.Metal);m.Rod(On(side,plane,pipeA,.075f,yStart),On(side,plane,pipeA,.075f,top-.16f),.042f,.042f,6,false);
                        for(float y=yStart+1.8f;y<top-.8f;y+=3.3f){var p=On(side,plane,pipeA,.04f,y);m.Box(p.x-.055f,p.x+.055f,y-.03f,y+.03f,p.z-.055f,p.z+.055f,true);}
                    }
                    for(int f=first;f<Math.Min(floors,7);f++)for(int k=0;k<bays;k++)
                    {
                        float l=a0+(k*BayWidth+o.X0)*scale,r=a0+(k*BayWidth+o.X1)*scale,y=upper+f*FloorHeight;
                        // A lintel or a small hood over the window, and on some houses a rail before it.
                        if(kind!=1)B(Part.Trim).Ledge(side,plane,l-.14f,r+.14f,y+o.Y1+.02f,y+o.Y1+(kind==0?.17f:.09f),0,kind==0?.05f:.26f);
                        if(kind==1&&f<5)
                        {
                            var m=B(Part.Metal);foreach(float up in new[]{.12f,.52f,.9f})m.Rod(On(side,plane,l-.05f,.13f,y+o.Y0+up),On(side,plane,r+.05f,.13f,y+o.Y0+up),.013f,.013f,4,false);
                            for(int n=0;n<=4;n++){float a=l-.05f+(r-l+.1f)*n/4;m.Rod(On(side,plane,a,.13f,y+o.Y0+.12f),On(side,plane,a,.13f,y+o.Y0+.9f),.009f,.009f,4,false);}
                            foreach(float a in new[]{l-.05f,r+.05f})m.Rod(On(side,plane,a,0,y+o.Y0+.52f),On(side,plane,a,.13f,y+o.Y0+.52f),.013f,.013f,4,false);
                        }
                    }
                    break;
            }
        }
        // Whether a higher part of the same building stands on this roof.
        private static bool Carries(Building h)
        {foreach(var o in houses)if(o!=h&&o.Solid&&o.Top>h.Top&&o.X0<h.X1-.3f&&o.X1>h.X0+.3f&&o.Z0<h.Z1-.3f&&o.Z1>h.Z0+.3f)return true;return false;}
        // The laws on daylight make the top storeys step back: where the last one stands, if the house has one.
        private static bool SetBack(Building h,out float x0,out float x1,out float z0,out float z1)
        {
            x0=h.X0;x1=h.X1;z0=h.Z0;z1=h.Z1;float wide=x1-x0,deep=z1-z0;var d=new Dice(h.Seed*17+3);
            if(!Dressed(h)||h.Floors<4||wide<12||deep<12||d.Next()>.45f||Carries(h))return false;
            float inX=d.Range(2.2f,Math.Min(4.2f,wide*.22f)),inZ=d.Range(2.2f,Math.Min(4.2f,deep*.22f));x0+=inX;x1-=inX;z0+=inZ;z1-=inZ;return true;
        }
        // Rim, storey set back, and what a caretaker would find on the roof.
        private static void RoofScape(Building h,Part body,Part front,bool photo,Func<Part,MapBuilder> B)
        {
            var d=new Dice(h.Seed*13+5);float top=h.Top,x0=h.X0,x1=h.X1,z0=h.Z0,z1=h.Z1;const float wall=.22f;
            // With its lid as high as the rails on it expect, see Roof.
            const float rise=.88f;
            void Rim(MapBuilder b,float l,float r,float n,float f,float y,float up)
            {
                b.Box(l-.06f,r+.06f,y-.1f,y+up,n-.06f,n+wall);b.Box(l-.06f,r+.06f,y-.1f,y+up,f-wall,f+.06f);b.Box(l-.06f,l+wall,y-.1f,y+up,n+wall,f-wall);b.Box(r-wall,r+.06f,y-.1f,y+up,n+wall,f-wall);
                // The coping lies on it like a lid and throws a line of shadow.
                var c=B(h.Style==Style.Glass?Part.Metal:Part.Trim);const float over=.13f,thick=.07f;
                c.Box(l-over,r+over,y+up,y+up+thick,n-over,n+wall+.05f,true);c.Box(l-over,r+over,y+up,y+up+thick,f-wall-.05f,f+over,true);c.Box(l-over,l+wall+.05f,y+up,y+up+thick,n+wall+.05f,f-wall-.05f,true);c.Box(r-wall-.05f,r+over,y+up,y+up+thick,n+wall+.05f,f-wall-.05f,true);
            }
            Rim(B(photo?body:h.Style==Style.Brick?Part.Trim:Part.Wall),x0,x1,z0,z1,top,rise);
            if(Carries(h))return;
            if(SetBack(h,out x0,out x1,out z0,out z1))
            {
                for(int side=0;side<4;side++)
                {
                    float plane=side==0?x0:side==1?x1:side==2?z0:z1,a0=side<2?z0:x0,a1=side<2?z1:x1;int bays=Math.Max(2,(int)Math.Round((a1-a0)/BayWidth));
                    Front(B(front),B(Part.Trim),h.Style,side,plane,a0,a1,top,1,bays,side/4f,(h.Seed%4)/4f,photo?B(body):null);
                }
                top+=FloorHeight;B(Part.Yard).Quad(new Vector3(x0,top,z0),new Vector3(x0,top,z1),new Vector3(x1,top,z1),new Vector3(x1,top,z0),Vector3.up);
                Rim(B(photo?body:h.Style==Style.Brick?Part.Trim:Part.Wall),x0,x1,z0,z1,top,.5f);
            }
            float w=x1-x0,q=z1-z0;if(w<6||q<6)return;
            // House over the stairs, with its door and a lid that hangs over.
            float hx=Math.Min(2.3f,w*.24f),hz=Math.Min(2.1f,q*.24f),rx=d.Range(x0+hx+.6f,x1-hx-.6f),rz=d.Range(z0+hz+.6f,z1-hz-.6f),hut=2.5f+.7f*d.Next();
            B(photo?body:Part.Wall).Box(rx-hx,rx+hx,top,top+hut,rz-hz,rz+hz);B(Part.Trim).Box(rx-hx-.2f,rx+hx+.2f,top+hut,top+hut+.14f,rz-hz-.2f,rz+hz+.2f,true);
            int door=d.Index(4);float plate=door==0?rx-hx:door==1?rx+hx:door==2?rz-hz:rz+hz,mid=door<2?rz:rx;B(Part.Dark).Ledge(door,plate,mid-.48f,mid+.48f,top+.05f,top+2.1f,0,.03f);
            var m=B(Part.Metal);float roof=top+hut+.14f;
            if(h.Floors<=8)
            {
                // Water tank on legs, on the stair house as on most of them.
                float r=.62f+.3f*d.Next();for(int k=0;k<4;k++)m.Rod(new Vector3(rx+(k<2?-1:1)*r*.6f,roof,rz+(k%2==0?-1:1)*r*.6f),new Vector3(rx+(k<2?-1:1)*r*.6f,roof+.5f,rz+(k%2==0?-1:1)*r*.6f),.035f,.035f,4,false);
                var t=B(h.Seed%3==0?Part.Metal:Part.Trim);t.Rod(new Vector3(rx,roof+.5f,rz),new Vector3(rx,roof+1.7f,rz),r,r*.97f,14);t.Rod(new Vector3(rx,roof+1.7f,rz),new Vector3(rx,roof+1.95f,rz),r*.97f,r*.35f,14);
            }
            // Condensers stand in rows on rails, with a fan each.
            int units=2+d.Index(h.Style==Style.Brick?3:7);bool alongX=d.Next()<.5f;float ux=d.Range(x0+1.2f,x1-1.2f),uz=d.Range(z0+1.2f,z1-1.2f);
            for(int k=0;k<units;k++)
            {
                float x=ux+(alongX?k*1.12f:0),z=uz+(alongX?0:k*1.12f);if(x>x1-.9f||z>z1-.9f)break;if(Math.Abs(x-rx)<hx+.7f&&Math.Abs(z-rz)<hz+.7f)continue;
                float sx=alongX?.46f:.2f,sz=alongX?.2f:.46f;var c=B(k%3==2?Part.Metal:Part.Trim);c.Box(x-sx,x+sx,top+.14f,top+1.15f,z-sz,z+sz,true);
                B(Part.Dark).Disc(new Vector3(x+(alongX?0:sx+.006f),top+.78f,z+(alongX?sz+.006f:0)),alongX?Vector3.forward:Vector3.right,.3f,12);
                m.Box(x-sx,x+sx,top+.02f,top+.14f,z-sz-.03f,z-sz+.03f);
            }
        }
    }
}
