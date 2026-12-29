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
                // Six colourful beach parasols along the sand below the promenade.
                var shades=new[]{Part.Blue,Part.Red,Part.Orange,Part.RoofGreen,Part.Blue,Part.Red};
                for(int k=0;k<6;k++)
                {
                    float pz=200+k*24,px=(float)OuterLand.ShoreX(pz)-6,py=(float)OuterLand.Rise(px,pz);
                    on.On(Part.Wood,See.Near,px,pz).Rod(new Vector3(px,py-.2f,pz),new Vector3(px,py+2.4f,pz),.04f,.04f,6);
                    on.On(shades[k],See.Near,px,pz).Rod(new Vector3(px,py+2.05f,pz),new Vector3(px,py+2.55f,pz),1.45f,.1f,10);
                }
            }
        }
    }
}
