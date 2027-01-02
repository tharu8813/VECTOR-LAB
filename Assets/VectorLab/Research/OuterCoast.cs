using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The west coast and approach to Inman Bridge: a highway toll plaza canopy, bridge office,
    // a small fishing harbour with breakwater, red lighthouse, wooden pier and moored boats,
    // plus a northern seaside promenade with observation deck and parasols.
    public static partial class SpatialCityScenery
    {
        private static void CoastThings()
        {
            if(!OuterLand.Here)return;
            var w=BridgeWay();if(w==null)return;
            void Solid(float a0,float a1,float y0,float y1,float b0,float b1)=>outerSolids.Add(new StaticBoxContact(new Vector3(a0,y0,b0),new Vector3(a1,y1,b1)));
            // Toll plaza outer columns (strictly outside the highway lanes so traffic is unobstructed).
            double tollS=Math.Max(80,w.BridgeFrom-130);
            foreach(int q in new[]{-1,1})
            {
                var p=OuterAt(w,tollS,q*(w.Half+2.6),0);
                Solid(p.x-1.2f,p.x+1.2f,p.y-1,p.y+10,p.z-1.2f,p.z+1.2f);
            }
            // Bridge management office on the north side of the approach.
            var office=OuterAt(w,tollS,-(w.Half+22),0);
            Solid(office.x-10,office.x+10,office.y-1,office.y+9,office.z-7,office.z+7);
            // Harbour warehouses on the southern shore.
            foreach(float z in new[]{-88f,-58})
            {
                float x=(float)OuterLand.ShoreX(z)+36,y=(float)OuterLand.Rise(x,z);
                Solid(x-7,x+7,y-1,y+6,z-5,z+5);
                if(!OldStreets&&SpatialCity.Curb(x-7.6f,z-1.5f,out _,out _)<-.2)
                {
                    var front=new Vector3(-1,0,0);
                    models.Add(new Model("Crate",new Vector3(x-7.6f,y,z-1.5f),front));
                    models.Add(new Model("Box",new Vector3(x-7.6f,y,z+1.2f),front,.95f));
                }
            }
            // Breakwater & lighthouse collision.
            float sea=(float)OuterLand.Sea;
            float bx0=(float)OuterLand.ShoreX(-115)+12,bx1=bx0-128;
            Solid(bx1-4,bx0,sea-2,sea+2.8f,-120,-110);
            Solid(bx1-5,bx1+5,sea-2,sea+2.8f,-120,-54);
            Solid(bx1-3,bx1+3,sea-1,sea+16,-57,-51);
            // Airport approach corridor: overhead gantry pillars, cargo logistics halls, airport hotel, and coastal tree avenues.
            var d=new Dice(7301);
            float ax=(float)OuterLand.AirportShiftX,az=(float)OuterLand.AirportShiftZ;
            foreach(float gx in new[]{-4040f+ax,-4520f+ax})
                foreach(int side in new[]{-1,1})
                    Solid(gx-.8f,gx+.8f,-1,10,az+side*11.2f-.8f,az+side*11.2f+.8f);
            // North cargo & logistics complex solids.
            foreach(float cx in new[]{-4160f+ax,-4360f+ax,-4560f+ax})
                Solid(cx-46,cx+46,-1,13,az+68,az+128);
            // South airport business hotel solid.
            Solid(-4410+ax,-4320+ax,-1,24,az-128,az-74);
            // Scenic coastal trees lining both sides of the Airport approach road.
            for(float x=-3880+ax;x>=-4800+ax;x-=26)
                foreach(int side in new[]{-1,1})
                {
                    float tz=az+side*15.5f+d.Range(-2.5f,2.5f);
                    if(OuterLand.Edge(x,tz,out _,out _)>3.5)
                        OuterTree(x,tz,d.Range(7.2f,11.2f),d.Next()<.45f?TreeShape.Kind.Cherry:TreeShape.Kind.Zelkova,d,false);
                }
        }

        private static void DrawCoast(OuterBuild on)
        {
            if(!OuterLand.Here)return;
            var w=BridgeWay();if(w==null)return;
            float sea=(float)OuterLand.Sea;

            // ---- Inman Bridge toll plaza canopy (high over the lanes, pillars outside road half-width) ----
            {
                double tollS=Math.Max(80,w.BridgeFrom-130);
                OuterLand.At(w,tollS,0,out double tx,out double tz,out double ty,out double dx,out double dz);
                var along=new Vector3((float)dx,0,(float)dz).normalized;
                var right=new Vector3(-along.z,0,along.x);
                var mid=new Vector3((float)tx,(float)ty,(float)tz);
                float span=(float)w.Half+3.4f;
                Vector3 P(float a,float b,float h)=>mid+along*a+right*b+Vector3.up*h;

                // Two outer support piers and toll booths outside the road edge.
                foreach(int q in new[]{-1,1})
                {
                    var foot=P(0,q*span,0);
                    on.On(Part.White,See.Wide,foot.x,foot.z).Rod(foot-Vector3.up*1.2f,foot+Vector3.up*8.8f,1.05f,.85f,10);
                    var booth=P(0,q*((float)w.Half+1.7f),0);
                    on.On(Part.Cladding,See.Middle,booth.x,booth.z).Box(booth.x-2.2f,booth.x+2.2f,booth.y,booth.y+3.0f,booth.z-1.1f,booth.z+1.1f,true);
                    on.On(Part.LitGlass,See.Middle,booth.x,booth.z).Box(booth.x-1.6f,booth.x+1.6f,booth.y+1.1f,booth.y+2.5f,booth.z-1.16f,booth.z+1.16f);
                }
                // Sweeping overhead toll canopy slab, blue hi-pass accent band and under-canopy lighting.
                const int cuts=10;
                for(int i=0;i<cuts;i++)
                {
                    float b0=-span-2+(2*span+4)*i/cuts,b1=-span-2+(2*span+4)*(i+1)/cuts;
                    float arch0=8.4f+1.4f*(float)Math.Sin(Math.PI*i/cuts),arch1=8.4f+1.4f*(float)Math.Sin(Math.PI*(i+1)/cuts);
                    var roof=on.On(Part.White,See.Wide,mid.x,mid.z);
                    roof.Quad(P(-4.6f,b0,arch0),P(-4.6f,b1,arch1),P(4.6f,b1,arch1),P(4.6f,b0,arch0),Vector3.up);
                    roof.Quad(P(-4.6f,b0,arch0-1.1f),P(4.6f,b0,arch0-1.1f),P(4.6f,b1,arch1-1.1f),P(-4.6f,b1,arch1-1.1f),Vector3.down);
                    var blue=on.On(Part.Blue,See.Wide,mid.x,mid.z);
                    foreach(int s in new[]{-1,1})blue.Quad(P(s*4.6f,b0,arch0-1.1f),P(s*4.6f,b0,arch0),P(s*4.6f,b1,arch1),P(s*4.6f,b1,arch1-1.1f),along*s);
                    if(i>0&&i<cuts-1)on.On(Part.Lamp,See.Middle,mid.x,mid.z).Quad(P(-1.2f,b0,arch0-1.14f),P(1.2f,b0,arch0-1.14f),P(1.2f,b1,arch1-1.14f),P(-1.2f,b1,arch1-1.14f),Vector3.down);
                }
                // Bridge management office beside the toll plaza.
                var off=OuterAt(w,tollS,-(w.Half+22),0);
                on.On(Part.WallStucco,See.Wide,off.x,off.z).Box(off.x-9.5f,off.x+9.5f,off.y-1,off.y+7.6f,off.z-6.5f,off.z+6.5f);
                on.On(Part.LitGlass,See.Middle,off.x,off.z).Box(off.x-8,off.x+8,off.y+1.8f,off.y+6.2f,off.z-6.6f,off.z+6.6f);
                on.On(Part.Blue,See.Wide,off.x,off.z).Box(off.x-10.2f,off.x+10.2f,off.y+7.6f,off.y+8.4f,off.z-7.2f,off.z+7.2f,true);
            }

            // ---- Southern fishing harbour: stone breakwater, red lighthouse, wooden pier, boats and boathouses ----
            {
                float bx0=(float)OuterLand.ShoreX(-115)+12,bx1=bx0-128;
                // Stone breakwater arm reaching out into the sea and hooking north to shelter the basin.
                on.On(Part.Ashlar,See.Wide,(bx0+bx1)*.5f,-115).Box(bx1-4,bx0,sea-2.5f,sea+2.4f,-119,-111,true);
                on.On(Part.Ashlar,See.Wide,bx1,-86).Box(bx1-4,bx1+4,sea-2.5f,sea+2.4f,-119,-54,true);
                // Red coastal lighthouse at the head of the breakwater.
                var lh=new Vector3(bx1,sea+2.4f,-54);
                on.On(Part.Ashlar,See.Wide,lh.x,lh.z).Rod(lh-Vector3.up*.5f,lh+Vector3.up*1.2f,3.1f,2.9f,14);
                on.On(Part.Red,See.Always,lh.x,lh.z).Rod(lh+Vector3.up*1.2f,lh+Vector3.up*11.5f,2.1f,1.45f,14,false);
                on.On(Part.White,See.Wide,lh.x,lh.z).Rod(lh+Vector3.up*11.5f,lh+Vector3.up*12.3f,1.95f,1.95f,14);
                on.On(Part.Lamp,See.Always,lh.x,lh.z).Rod(lh+Vector3.up*12.3f,lh+Vector3.up*14.0f,1.25f,1.25f,12,false);
                on.On(Part.Red,See.Always,lh.x,lh.z).Rod(lh+Vector3.up*14.0f,lh+Vector3.up*15.8f,1.5f,.18f,12);

                // Wooden fishing pier jutting from shore into the sheltered basin.
                float px0=(float)OuterLand.ShoreX(-70)+10,px1=px0-62,py=sea+1.6f;
                on.On(Part.Wood,See.Middle,(px0+px1)*.5f,-70).Box(px1,px0,py-.22f,py,-73.2f,-66.8f,true);
                for(float x=px1+2;x<=px0-2;x+=7.5f)foreach(float z in new[]{-72.8f,-67.2f})
                {
                    on.On(Part.Bark,See.Near,x,z).Rod(new Vector3(x,sea-2,z),new Vector3(x,py+.35f,z),.18f,.16f,8);
                    if((int)Math.Abs(x)%15<7&&z<-70)
                    {
                        on.On(Part.Metal,See.Near,x,z).Rod(new Vector3(x,py,z),new Vector3(x,py+4.2f,z),.07f,.05f,6);
                        on.On(Part.Lamp,See.Near,x,z).Box(x-.22f,x+.22f,py+4.1f,py+4.32f,z-.22f,z+.22f,true);
                    }
                }
                // Five moored fishing boats / coastal launches floating in the harbour basin.
                var boats=new[]{(px1+12,-57f,0.12f,Part.Blue),(px1+26,-56f,-0.08f,Part.Red),(px1+40,-58f,0.05f,Part.RoofGreen),(px1+18,-83f,3.05f,Part.Orange),(px1+36,-82f,3.22f,Part.Blue)};
                foreach(var (bx,bz,turn,trim) in boats)
                {
                    var boat=new MapBuilder();var cabin=new MapBuilder();var stripe=new MapBuilder();var dark=new MapBuilder();
                    boat.Box(-1.45f,1.45f,-.35f,.72f,-4.2f,3.2f,true);boat.Box(-1.05f,1.05f,-.25f,.85f,3.2f,4.9f,true);
                    stripe.Box(-1.50f,1.50f,.45f,.76f,-4.25f,3.25f,true);
                    cabin.Box(-1.05f,1.05f,.72f,2.35f,-2.2f,.6f,true);
                    dark.Box(-1.08f,1.08f,1.25f,2.05f,-1.8f,.64f,true);
                    var pos=new Vector3(bx,sea+.08f,bz);
                    on.On(Part.White,See.Middle,bx,bz).Append(boat,pos,turn,1,1);
                    on.On(Part.White,See.Middle,bx,bz).Append(cabin,pos,turn,1,1);
                    on.On(trim,See.Middle,bx,bz).Append(stripe,pos,turn,1,1);
                    on.On(Part.Dark,See.Near,bx,bz).Append(dark,pos,turn,1,1);
                    on.On(Part.Metal,See.Near,bx,bz).Rod(pos+Vector3.up*2.3f,pos+Vector3.up*4.8f,.05f,.03f,6);
                }
                // Two seaside harbour boathouses / fish market sheds on the shore.
                foreach(float z in new[]{-88f,-58})
                {
                    float x=(float)OuterLand.ShoreX(z)+36,y=(float)OuterLand.Rise(x,z);
                    on.On(z<-70?Part.WallRedBrick:Part.WallPlaster,See.Middle,x,z).Box(x-6.5f,x+6.5f,y-1.5f,y+4.2f,z-4.5f,z+4.5f);
                    on.On(z<-70?Part.Blue:Part.RoofRed,See.Middle,x,z).Box(x-7.1f,x+7.1f,y+4.2f,y+4.8f,z-5.0f,z+5.0f,true);
                    on.On(Part.LitGlass,See.Near,x,z).Box(x-6.56f,x-6.48f,y+1.2f,y+3.2f,z-3.2f,z+3.2f);
                }
            }

            // ---- Northern seaside promenade, observation deck and beach parasols (z = 185..345) ----
            {
                for(float z=185;z<345;z+=10)
                {
                    float x0=(float)OuterLand.ShoreX(z)+14,x1=(float)OuterLand.ShoreX(z+10)+14;
                    float y0=(float)OuterLand.Rise(x0,z)+.22f,y1=(float)OuterLand.Rise(x1,z+10)+.22f;
                    var deck=on.On(Part.Wood,See.Middle,x0,z+5);
                    deck.Quad(new Vector3(x0-2.5f,y0,z),new Vector3(x1-2.5f,y1,z+10),new Vector3(x1+2.5f,y1,z+10),new Vector3(x0+2.5f,y0,z),Vector3.up);
                    // Sea-side safety railing & coastal promenade lamps.
                    on.On(Part.Metal,See.Near,x0-2.4f,z+5).Rod(new Vector3(x0-2.4f,y0+1.0f,z),new Vector3(x1-2.4f,y1+1.0f,z+10),.04f,.04f,5,false);
                    on.On(Part.Metal,See.Near,x0-2.4f,z).Rod(new Vector3(x0-2.4f,y0-.5f,z),new Vector3(x0-2.4f,y0+1.02f,z),.05f,.05f,5);
                    if(((int)z)%30==5)
                    {
                        on.On(Part.Metal,See.Middle,x0+2.3f,z).Rod(new Vector3(x0+2.3f,y0-.4f,z),new Vector3(x0+2.3f,y0+5.2f,z),.09f,.06f,6);
                        on.On(Part.Lamp,See.Middle,x0+2.3f,z).Box(x0+1.95f,x0+2.65f,y0+5.1f,y0+5.3f,z-.25f,z+.25f,true);
                        on.On(Part.Wood,See.Near,x0+1.5f,z+4).Box(x0+1.1f,x0+1.9f,y0+.42f,y0+.52f,z+2.5f,z+5.5f,true);
                        foreach(float bz in new[]{z+2.85f,z+5.15f})on.On(Part.Metal,See.Near,x0+1.5f,bz).Box(x0+1.18f,x0+1.82f,y0-.05f,y0+.42f,bz-.06f,bz+.06f,true);
                    }
                }
                // Observation deck & pergola jutting toward the sunset sea at z = 265.
                float ox=(float)OuterLand.ShoreX(265)+8,oy=(float)OuterLand.Rise(ox,265)+.28f;
                on.On(Part.Wood,See.Middle,ox-6,265).Box(ox-15,ox+4,oy-.3f,oy,257,273,true);
                foreach(float px in new[]{ox-14,ox-6,ox+2})foreach(float pz in new[]{258f,272})
                    on.On(Part.Bark,See.Near,px,pz).Rod(new Vector3(px,sea-1,pz),new Vector3(px,oy,pz),.22f,.20f,8);
                foreach(float px in new[]{ox-11,ox-3})foreach(float pz in new[]{260f,270})
                    on.On(Part.Wood,See.Middle,px,pz).Rod(new Vector3(px,oy,pz),new Vector3(px,oy+3.2f,pz),.14f,.14f,8);
                on.On(Part.White,See.Middle,ox-7,265).Box(ox-12.2f,ox-1.8f,oy+3.15f,oy+3.4f,259,271,true);
                // Six colourful beach parasols along the dry sandy beach landward of the waterline.
                var shades=new[]{Part.Blue,Part.Red,Part.Orange,Part.RoofGreen,Part.Blue,Part.Red};
                for(int k=0;k<6;k++)
                {
                    float pz=200+k*24,px=(float)OuterLand.ShoreX(pz)+6,py=(float)OuterLand.Rise(px,pz);
                    on.On(Part.Wood,See.Near,px,pz).Rod(new Vector3(px,py-.2f,pz),new Vector3(px,py+2.4f,pz),.04f,.04f,6);
                    on.On(shades[k],See.Near,px,pz).Rod(new Vector3(px,py+2.05f,pz),new Vector3(px,py+2.55f,pz),1.45f,.1f,10);
                }
            }

            // ---- Sea channel landmarks flanking curved Inman Bridge: 2 container cargo ships + 2 rocky coastal islets ----
            {
                var ships=new[]{(-1680f,-220f,0.52f),(-2080f,-760f,3.62f)};
                var boxColors=new[]{Part.Red,Part.Blue,Part.Orange,Part.RoofGreen,Part.White};
                foreach(var (sx,sz,turn) in ships)
                {
                    var hull=new MapBuilder();var deck=new MapBuilder();var bridge=new MapBuilder();var glass=new MapBuilder();
                    hull.Box(-10,10,-1.5f,4.5f,-52,48,true);hull.Box(-7,7,-1.0f,5.5f,48,62,true);
                    deck.Box(-10.2f,10.2f,4.5f,5.1f,-52,48,true);
                    bridge.Box(-8.5f,8.5f,5.1f,18.5f,-46,-32,true);bridge.Box(-10.5f,10.5f,15.5f,17.8f,-43,-36,true);
                    glass.Box(-10.6f,10.6f,16.1f,17.3f,-42.5f,-35.8f);
                    var pos=new Vector3(sx,sea,sz);
                    on.On(Part.Dark,See.Always,sx,sz).Append(hull,pos,turn,1,1);
                    on.On(Part.Red,See.Always,sx,sz).Append(deck,pos,turn,1,1);
                    on.On(Part.White,See.Always,sx,sz).Append(bridge,pos,turn,1,1);
                    on.On(Part.LitGlass,See.Wide,sx,sz).Append(glass,pos,turn,1,1);
                    // Colorful stacked shipping containers on deck.
                    for(int r=0;r<4;r++)for(int c=0;c<4;c++)
                    {
                        var cb=new MapBuilder();float cx=-6.8f+c*4.5f,cz=-24f+r*16.5f,ch=4.8f+((r+c)%3)*2.6f;
                        cb.Box(cx-2.0f,cx+2.0f,5.1f,5.1f+ch,cz-6.8f,cz+6.8f,true);
                        on.On(boxColors[(r*3+c)%boxColors.Length],See.Always,sx,sz).Append(cb,pos,turn,1,1);
                    }
                }
                // Two layered rocky coastal islets with terraced cliffs and green hilltops flanking the bridge.
                foreach(var (ix,iz,ir,ih) in new[]{(-1520f,-680f,58f,24f),(-2320f,-220f,68f,29f)})
                {
                    on.On(Part.WallGranite,See.Always,ix,iz).Rod(new Vector3(ix,sea-2.5f,iz),new Vector3(ix,sea+ih*.36f,iz),ir*1.08f,ir*.84f,12);
                    on.On(Part.Ashlar,See.Always,ix,iz).Rod(new Vector3(ix+ir*.12f,sea+ih*.28f,iz-ir*.08f),new Vector3(ix+ir*.08f,sea+ih*.64f,iz-ir*.06f),ir*.76f,ir*.50f,11);
                    on.On(Part.Forest,See.Always,ix,iz).Rod(new Vector3(ix+ir*.08f,sea+ih*.56f,iz-ir*.06f),new Vector3(ix+ir*.05f,sea+ih,iz-ir*.04f),ir*.58f,ir*.14f,12);
                    on.On(Part.WallGranite,See.Always,ix,iz).Rod(new Vector3(ix-ir*.52f,sea-2,iz+ir*.34f),new Vector3(ix-ir*.48f,sea+ih*.42f,iz+ir*.32f),ir*.48f,ir*.26f,9);
                    on.On(Part.Forest,See.Always,ix,iz).Rod(new Vector3(ix-ir*.48f,sea+ih*.36f,iz+ir*.32f),new Vector3(ix-ir*.46f,sea+ih*.66f,iz+ir*.30f),ir*.34f,ir*.08f,9);
                }
            }

            // ---- Airport Island approach scenery: overhead gantries, cargo complex, airport hotel, solar farm ----
            {
                float y0=Lift0,ax=(float)OuterLand.AirportShiftX,az=(float)OuterLand.AirportShiftZ;
                // Two blue highway overhead gantries welcoming drivers to Inman International Airport.
                foreach(float gx in new[]{-4040f+ax,-4520f+ax})
                {
                    foreach(int side in new[]{-1,1})
                        on.On(Part.Metal,See.Wide,gx,az+side*11.2f).Rod(new Vector3(gx,y0-.5f,az+side*11.2f),new Vector3(gx,y0+8.6f,az+side*11.2f),.42f,.36f,10);
                    on.On(Part.Metal,See.Wide,gx,az).Box(gx-.35f,gx+.35f,y0+7.8f,y0+8.5f,az-11.6f,az+11.6f,true);
                    on.On(Part.Blue,See.Wide,gx,az).Box(gx-.45f,gx+.45f,y0+6.2f,y0+8.4f,az-8.5f,az+8.5f,true);
                    on.On(Part.White,See.Wide,gx,az).Box(gx-.48f,gx+.48f,y0+6.5f,y0+8.1f,az-7.8f,az-1.8f,true);
                    on.On(Part.Lamp,See.Middle,gx,az).Box(gx-.50f,gx+.50f,y0+8.4f,y0+8.65f,az-7.5f,az+7.5f,true);
                }
                // North side: 3 large Inman Airport Air Cargo & Logistics Terminals (항공화물청사).
                foreach(float cx in new[]{-4160f+ax,-4360f+ax,-4560f+ax})
                {
                    on.On(Part.Ashlar,See.Wide,cx,az+98).Box(cx-52,cx+52,y0-.2f,y0+.06f,az+58,az+136,true);
                    on.On(Part.Cladding,See.Wide,cx,az+98).Box(cx-44,cx+44,y0,y0+11.5f,az+70,az+126);
                    on.On(Part.Blue,See.Wide,cx,az+98).Box(cx-44.5f,cx+44.5f,y0+10.2f,y0+12.2f,az+69.5f,az+126.5f,true);
                    on.On(Part.LitGlass,See.Middle,cx,az+70).Box(cx-36,cx+36,y0+6.8f,y0+9.4f,az+69.6f,az+70.2f);
                    // Loading dock bays along the road-facing facade.
                    for(float dx=-32;dx<=32;dx+=10.5f)
                        on.On(Part.Dark,See.Middle,cx+dx,az+70).Box(cx+dx-3.2f,cx+dx+3.2f,y0,y0+4.2f,az+69.5f,az+70.3f);
                }
                // South side: Modern 6-story Inman Airport Business Hotel + Solar Power Farm.
                {
                    float hx=-4365f+ax,hz=az-102f;
                    on.On(Part.Ashlar,See.Wide,hx,hz).Box(hx-52,hx+52,y0-.2f,y0+.08f,hz-34,hz+38,true);
                    on.On(Part.WallGranite,See.Wide,hx,hz).Box(hx-42,hx+42,y0,y0+22.5f,hz-22,hz+22);
                    for(int fl=0;fl<5;fl++)
                        on.On(Part.LitGlass,See.Wide,hx,hz).Box(hx-42.4f,hx+42.4f,y0+4.2f+fl*3.4f,y0+6.4f+fl*3.4f,hz-22.4f,hz+22.4f);
                    on.On(Part.White,See.Wide,hx,hz).Box(hx-43.2f,hx+43.2f,y0+22.5f,y0+24.0f,hz-23.2f,hz+23.2f,true);
                    // Hotel entrance porte-cochere canopy & glowing roof sign.
                    on.On(Part.White,See.Middle,hx,hz+28).Box(hx-14,hx+14,y0+4.4f,y0+5.1f,hz+22,hz+32,true);
                    on.On(Part.Lamp,See.Middle,hx,hz+28).Box(hx-10,hx+10,y0+4.25f,y0+4.42f,hz+24,hz+30,true);
                    on.On(Part.Lamp,See.Wide,hx,hz).Box(hx-14,hx+14,y0+24.0f,y0+26.2f,hz+21.5f,hz+22.5f,true);
                }
                // Coastal Solar Panel Farm on the south meadow.
                for(float sx=-4030+ax;sx>=-4230+ax;sx-=28)
                    for(float sz=az-72;sz>=az-142;sz-=14)
                    {
                        on.On(Part.Metal,See.Middle,sx,sz).Rod(new Vector3(sx,y0-.2f,sz),new Vector3(sx,y0+1.4f,sz),.12f,.10f,6);
                        on.On(Part.Blue,See.Middle,sx,sz).Quad(new Vector3(sx-9,y0+1.1f,sz+2.8f),new Vector3(sx+9,y0+1.1f,sz+2.8f),new Vector3(sx+9,y0+2.5f,sz-2.8f),new Vector3(sx-9,y0+2.5f,sz-2.8f),new Vector3(0,.92f,.38f));
                    }
            }
        }
    }
}
