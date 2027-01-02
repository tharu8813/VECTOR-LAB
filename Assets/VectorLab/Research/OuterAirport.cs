using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Inman airport: a long terminal under a waving roof on masts, a pier with aircraft on both sides, the control tower, hangars
    // for the freight, the lamps and lines of the apron, and the car parks before it. The names on the aircraft are nobody's.
    public static partial class SpatialCityScenery
    {
        public readonly struct Airliner
        {
            public readonly Vector3 At;public readonly float Turn;public readonly int Look;public Airliner(double x,double z,double turn,int look){At=new Vector3((float)x,Lift0,(float)z);Turn=(float)turn;Look=look;}
        }
        private const float Ax=(float)OuterLand.AirportShiftX,Az=(float)OuterLand.AirportShiftZ;
        public const float PierEnd=-5640+Ax,PierHalf=18,JetLong=62,JetSpan=58,TowerX=-5478+Ax,TowerZ=430+Az,TowerHigh=62;
        private static List<Airliner> jets;
        // Where they stand, their noses towards the building; the turn is that of the frame, 0 towards +z.
        public static IReadOnlyList<Airliner> Jets
        {
            get
            {
                if(jets!=null)return jets;var list=new List<Airliner>();int look=0;const double gap=12+JetLong*.5;
                foreach(double x in new[]{-5470.0+Ax,-5536+Ax,-5602+Ax})foreach(int s in new[]{-1,1})list.Add(new Airliner(x,Az+s*(PierHalf+gap),s>0?Math.PI:0,look++));list.Add(new Airliner(PierEnd-gap,Az,Math.PI*.5,look++));
                foreach(double z in new[]{126.0,196})foreach(int s in new[]{-1,1})list.Add(new Airliner(OuterLand.TerminalX0-gap,Az+s*z,Math.PI*.5,look++));list.Add(new Airliner(-5860+Ax,Az-330,Math.PI,look++));list.Add(new Airliner(-5860+Ax,Az+330,0,look++));return jets=list;
            }
        }
        private static readonly (float X0,float X1,float Z0,float Z1,float High)[] hangars={(-5760+Ax,-5680+Ax,-636+Az,-560+Az,24),(-5660+Ax,-5580+Ax,-636+Az,-560+Az,24),(-5540+Ax,-5450+Ax,-636+Az,-576+Az,15)};
        // The station of the railway under the forecourt: the stairs with their roofs, and the pavement round them, a hand higher than the rest.
        private static void AirportStation()
        {
            foreach(var e in SpatialCityEntrances.All)
            {
                if(!e.Station.Far)continue;Subway(e);const float f=SpatialCityEntrances.Front;
                void Pave(float s0,float s1,float a0,float a1){var p=e.At(s0,f-a0);var q=e.At(s1,f-a1);Slab(p.x,q.x,-.07f,-.003f,p.z,q.z,Part.Curb,false);}
                foreach(int s in new[]{-1,1})Pave(s*(SpatialCityEntrances.Half+.02f),s*2.5f,-4.9f,5.2f);Pave(-SpatialCityEntrances.Half-.02f,SpatialCityEntrances.Half+.02f,f-SpatialCityEntrances.From,5.2f);Pave(-SpatialCityEntrances.Half-.02f,SpatialCityEntrances.Half+.02f,-4.9f,f-SpatialCityEntrances.Open);
            }
        }
        private static void AirportThings()
        {
            AirportStation();
            float x0=(float)OuterLand.TerminalX0,x1=(float)OuterLand.TerminalX1,half=(float)OuterLand.TerminalHalf;void Solid(float a0,float a1,float y0,float y1,float b0,float b1)=>outerSolids.Add(new StaticBoxContact(new Vector3(a0,y0,b0),new Vector3(a1,y1,b1)));
            // South and north wings of the terminal stay solid; central concourse (local z = -90..90) is walkable inside.
            const float hallZ=90;
            Solid(x0,x1,-1,24,Az-half,Az-hallZ);Solid(x0,x1,-1,24,Az+hallZ,Az+half);
            // West apron wall of the concourse (x0..x0+4) and front wall segments between open entrance doors.
            Solid(x0,x0+4,-1,20,Az-hallZ,Az+hallZ);
            for(float lz=-hallZ;lz<hallZ;lz+=30)
            {
                float z=Az+lz;
                // Door opening is 6 m wide centred at z + 15; wall spans [z, z+12] and [z+18, z+30].
                Solid(x1-.35f,x1+.35f,-1,20,z,z+12);Solid(x1-.35f,x1+.35f,-1,20,z+18,z+30);
                Solid(x1-.35f,x1+.35f,3.3f,20,z+12,z+18);
            }
            // Interior obstacles: central information desk, 4 check-in islands, security booths, shops/cafes, atrium columns and seating.
            Solid(-5325+Ax,-5319+Ax,-1,1.3f,Az-6,Az+6);
            foreach(float cz in new[]{-62f,-22,22,62})Solid(-5360+Ax,-5334+Ax,-1,1.6f,Az+cz-3.4f,Az+cz+3.4f);
            foreach(float sz in new[]{-42f,-26,-10,10,26,42})Solid(-5394+Ax,-5386+Ax,-1,2.6f,Az+sz-2.2f,Az+sz+2.2f);
            Solid(-5374+Ax,-5324+Ax,-1,4,Az-89.5f,Az-80);Solid(-5374+Ax,-5324+Ax,-1,4,Az+80,Az+89.5f);
            foreach(float cx in new[]{-5314f+Ax,-5374+Ax})for(float cz=-75;cz<=75;cz+=30)Solid(cx-.65f,cx+.65f,-1,18,Az+cz-.65f,Az+cz+.65f);
            foreach(float bz in new[]{-44f,44})Solid(-5322+Ax,-5316+Ax,-1,1.0f,Az+bz-6,Az+bz+6);
            Solid(PierEnd,x0,-1,13,Az-PierHalf,Az+PierHalf);Solid(TowerX-5,TowerX+5,-1,TowerHigh,TowerZ-5,TowerZ+5);Solid(TowerX-14,TowerX+14,-1,9,TowerZ-11,TowerZ+11);
            foreach(var h in hangars)Solid(h.X0,h.X1,-1,h.High,h.Z0,h.Z1);for(float lz=-half+15;lz<half;lz+=30)Solid(x1+13.6f,x1+14.4f,-1,7,Az+lz-.4f,Az+lz+.4f);
            foreach(var j in Jets)
            {
                float c=(float)Math.Cos(j.Turn),s=(float)Math.Sin(j.Turn);Vector3 To(float x,float y,float z)=>j.At+new Vector3(x*c+z*s,y,-x*s+z*c);var along=To(0,0,1)-j.At;
                outerSolids.Add(StaticBoxContact.Turned(To(0,5.4f,0),new Vector3(JetLong*.5f-3,2.7f,2.7f),along));foreach(var (x,z) in new[]{(0f,24f),(-5.2f,-3f),(5.2f,-3f)}){var p=To(x,0,z);outerSolids.Add(new StaticBoxContact(p-new Vector3(.9f,.6f,.9f),p+new Vector3(.9f,2.6f,.9f)));}
                foreach(int q in new[]{-1,1})outerSolids.Add(StaticBoxContact.Turned(To(q*10,2.6f,3),new Vector3(2.6f,1.6f,1.6f),along));
            }
            foreach(var p in ApronMasts()){Solid(p.x-.4f,p.x+.4f,-1,6,p.z-.4f,p.z+.4f);lanterns.Add(new Lantern(p,Vector3.left,14,2));}
            // Night lighting pools along the terminal forecourt kerb and central esplanade.
            for(float lz=-half+30;lz<half;lz+=60)lanterns.Add(new Lantern(new Vector3(x1+14,Lift0,Az+lz),Vector3.left,6.5f,2));
            for(float x=-5200+Ax;x<=-4920+Ax;x+=70)foreach(int s in new[]{-1,1})lanterns.Add(new Lantern(new Vector3(x,Lift0,Az+s*10),new Vector3(0,0,-s),6.5f,1.5f));
            // Airport hotel (north) and business/rental centre (south), plus central plaza gateway columns.
            Solid(-5210+Ax,-5070+Ax,-1,38,Az+458,Az+518);Solid(-5210+Ax,-5070+Ax,-1,20,Az-518,Az-458);
            foreach(int s in new[]{-1,1})Solid(-5212+Ax,-5206+Ax,-1,12,Az+s*14-2.5f,Az+s*14+2.5f);
            for(float x=-5200+Ax;x<=-4920+Ax;x+=35)foreach(int s in new[]{-1,1})Solid(x-1.2f,x+1.2f,-1,4,Az+s*10-1.2f,Az+s*10+1.2f);
        }
        private static IEnumerable<Vector3> ApronMasts(){foreach(float z in new[]{-450f,-330,330,430,560})yield return new Vector3((float)OuterLand.TerminalX0-22,Lift0,Az+z);foreach(float x in new[]{-5503f+Ax,-5569+Ax})foreach(int s in new[]{-1,1})yield return new Vector3(x,Lift0,Az+s*(PierHalf+3));}

        // ---- the terminal ----

        // How high the roof lies: from the apron up to a crest and out over the road in front, in slow waves along the building.
        private static float RoofAt(float x,float z){double t=(x-OuterLand.TerminalX0)/(OuterLand.TerminalX1-OuterLand.TerminalX0);return (float)(15+13*Math.Sin(Math.PI*Math.Min(1.15,Math.Max(-.1,t*.86)))+1.6*Math.Cos((z-Az)*Math.PI/67.5));}
        private static void DrawAirport(OuterBuild on)
        {
            float x0=(float)OuterLand.TerminalX0,x1=(float)OuterLand.TerminalX1,half=(float)OuterLand.TerminalHalf,g=Lift0;const float bay=10;
            for(float lz=-half;lz<half-1;lz+=bay)
            {
                float z=Az+lz,e=z+bay,m=(z+e)*.5f,lm=lz+bay*.5f;var glass=on.On(Part.LitGlass,See.Wide,x1,m);var white=on.On(Part.White,See.Wide,x1,m);var bars=on.On(Part.White,See.Middle,x1,m);
                // Glass from the ground to the roof at the front and towards the apron, with posts and rails before it.
                bool inHall=lm>-90&&lm<90;
                foreach(int side in new[]{1,-1})
                {
                    float x=side>0?x1:x0,o=x+side*.25f;
                    if(inHall&&side>0)
                    {
                        // Transparent double-sided glass matched cleanly to the 6m solid door openings (no invisible 1.9m wall mismatch).
                        var pane=on.On(Part.ShopGlass,See.Wide,x1,m);
                        float slot=(lm+270)%30;
                        if(Math.Abs(slot-15)<4.5f)
                        {
                            // Door bay [z..e] (10m) has 2m glass sidelights on each edge and a 6m open doorway (y >= g+3.2f) in the center.
                            pane.Quad(new Vector3(x,g,z),new Vector3(x,RoofAt(x,z),z),new Vector3(x,RoofAt(x,z+2),z+2),new Vector3(x,g,z+2),Vector3.right);
                            pane.Quad(new Vector3(x,g,z+2),new Vector3(x,RoofAt(x,z+2),z+2),new Vector3(x,RoofAt(x,z),z),new Vector3(x,g,z),Vector3.left);
                            pane.Quad(new Vector3(x,g+3.2f,z+2),new Vector3(x,RoofAt(x,z+2),z+2),new Vector3(x,RoofAt(x,e-2),e-2),new Vector3(x,g+3.2f,e-2),Vector3.right);
                            pane.Quad(new Vector3(x,g+3.2f,e-2),new Vector3(x,RoofAt(x,e-2),e-2),new Vector3(x,RoofAt(x,z+2),z+2),new Vector3(x,g+3.2f,z+2),Vector3.left);
                            pane.Quad(new Vector3(x,g,e-2),new Vector3(x,RoofAt(x,e-2),e-2),new Vector3(x,RoofAt(x,e),e),new Vector3(x,g,e),Vector3.right);
                            pane.Quad(new Vector3(x,g,e),new Vector3(x,RoofAt(x,e),e),new Vector3(x,RoofAt(x,e-2),e-2),new Vector3(x,g,e-2),Vector3.left);
                        }
                        else
                        {
                            pane.Quad(new Vector3(x,g,z),new Vector3(x,RoofAt(x,z),z),new Vector3(x,RoofAt(x,e),e),new Vector3(x,g,e),Vector3.right);
                            pane.Quad(new Vector3(x,g,e),new Vector3(x,RoofAt(x,e),e),new Vector3(x,RoofAt(x,z),z),new Vector3(x,g,z),Vector3.left);
                        }
                    }
                    else if(inHall&&side<0)
                    {
                        // Apron-facing panoramic glass wall viewable from inside the concourse.
                        var pane=on.On(Part.ShopGlass,See.Wide,x0,m);
                        pane.Quad(new Vector3(x,g,z),new Vector3(x,RoofAt(x,z),z),new Vector3(x,RoofAt(x,e),e),new Vector3(x,g,e),Vector3.left);
                        pane.Quad(new Vector3(x,g,e),new Vector3(x,RoofAt(x,e),e),new Vector3(x,RoofAt(x,z),z),new Vector3(x,g,z),Vector3.right);
                    }
                    else glass.Quad(new Vector3(x,g,z),new Vector3(x,RoofAt(x,z),z),new Vector3(x,RoofAt(x,e),e),new Vector3(x,g,e),Vector3.right*side);
                    if(Math.Abs(lm)<PierHalf&&side<0)continue;bars.Box(Math.Min(x,o),Math.Max(x,o),g,RoofAt(x,z),z-.14f,z+.14f);foreach(float y in new[]{6.2f,10.4f,14.6f,18.8f})if(y<RoofAt(x,m)-1)bars.Box(Math.Min(x,o),Math.Max(x,o),y-.1f,y+.1f,z,e,true);
                    // The dark floor between both levels (outside the tall central concourse).
                    if(!inHall)on.On(Part.Curb,See.Middle,x,m).Box(Math.Min(x,x+side*.32f),Math.Max(x,x+side*.32f),g+5.2f,g+6.1f,z,e,true);
                }
                const int rows=12;var top=new Vector3[rows+1,2];var under=new Vector3[rows+1,2];for(int i=0;i<=rows;i++){float x=x0-9+(x1+16-x0+9)*i/rows;top[i,0]=new Vector3(x,RoofAt(x,z)+.9f,z);top[i,1]=new Vector3(x,RoofAt(x,e)+.9f,e);under[i,0]=new Vector3(x,RoofAt(x,z),z);under[i,1]=new Vector3(x,RoofAt(x,e),e);}
                white.Sheet(top,Vector3.up);white.Sheet(under,Vector3.down);white.Quad(top[0,0],top[0,1],under[0,1],under[0,0],Vector3.left);white.Quad(top[rows,0],top[rows,1],under[rows,1],under[rows,0],Vector3.right);
            }
            foreach(int q in new[]{-1,1})
            {
                float z=Az+q*half;const int cuts=12;for(int i=0;i<cuts;i++)
                {
                    float a=x0+(x1-x0)*i/cuts,b=x0+(x1-x0)*(i+1)/cuts;on.On(Part.LitGlass,See.Wide,a,z).Quad(new Vector3(a,g,z),new Vector3(a,RoofAt(a,z),z),new Vector3(b,RoofAt(b,z),z),new Vector3(b,g,z),Vector3.forward*q);on.On(Part.White,See.Middle,a,z).Box(a-.14f,a+.14f,g,RoofAt(a,z),Math.Min(z,z+q*.25f),Math.Max(z,z+q*.25f));
                    on.On(Part.Curb,See.Middle,a,z).Box(a,b,g+5.2f,g+6.1f,Math.Min(z,z+q*.32f),Math.Max(z,z+q*.32f),true);
                }
                const int rows=12;for(int i=0;i<rows;i++){float a=x0-9+(x1+25-x0)*i/rows,b=x0-9+(x1+25-x0)*(i+1)/rows;on.On(Part.White,See.Wide,a,z).Quad(new Vector3(a,RoofAt(a,z),z),new Vector3(a,RoofAt(a,z)+.9f,z),new Vector3(b,RoofAt(b,z)+.9f,z),new Vector3(b,RoofAt(b,z),z),Vector3.forward*q);}
            }
            // Masts through the roof with cables, as if it hung from them.
            for(float lz=-half+45;lz<half;lz+=60)
            {
                float z=Az+lz,x=x1-22,foot=RoofAt(x,z)+.5f;var head=new Vector3(x+5,foot+20,z);var mast=on.On(Part.White,See.Wide,x,z);mast.Rod(new Vector3(x,foot-1,z),head,.7f,.35f,8);
                foreach(var to in new[]{new Vector3(x1+13,0,z-20),new Vector3(x1+13,0,z+20),new Vector3(x-46,0,z-20),new Vector3(x-46,0,z+20)})mast.Rod(head,new Vector3(to.x,RoofAt(to.x,Math.Max(Az-half,Math.Min(Az+half,to.z)))+.9f,Math.Max(Az-half,Math.Min(Az+half,to.z))),.09f,.09f,4,false);
            }
            // The canopy over the kerb, the doors and what is written above them.
            for(float lz=-half+15;lz<half;lz+=30)
            {
                float z=Az+lz;
                on.On(Part.White,See.Middle,x1,z).Rod(new Vector3(x1+14,g-.2f,z),new Vector3(x1+14,g+6.6f,z),.36f,.3f,10,false);on.On(Part.Cladding,See.Middle,x1,z).Box(x1+.3f,x1+17,g+6.6f,g+6.95f,z-15,z+15,true);on.On(Part.Lamp,See.Middle,x1,z).Box(x1+3,x1+13,g+6.56f,g+6.6f,z-.2f,z+.2f,true);
                if(lz>-90&&lz<90)
                {
                    // Open automatic sliding glass doors into the central terminal concourse.
                    var frame=on.On(Part.White,See.Middle,x1,z);foreach(float o in new[]{-3.1f,3.0f})frame.Box(x1-.15f,x1+.22f,g,g+3.2f,z+o,z+o+.14f);frame.Box(x1-.15f,x1+.22f,g+3.15f,g+3.4f,z-3.1f,z+3.14f,true);
                    foreach(int s in new[]{-1,1})on.On(Part.ShopGlass,See.Near,x1,z+s*4.2f).Box(x1-.04f,x1+.04f,g+.05f,g+3.1f,z+s*3.15f,z+s*5.3f);
                }
                else
                {
                    on.On(Part.Dark,See.Middle,x1,z).Box(x1+.02f,x1+.12f,g,g+3,z-3,z+3);var frame=on.On(Part.White,See.Middle,x1,z);foreach(float o in new[]{-3f,-.05f,2.9f})frame.Box(x1+.02f,x1+.2f,g,g+3,z+o,z+o+.1f);frame.Box(x1+.02f,x1+.2f,g+3,g+3.25f,z-3,z+3,true);
                }
                // Its number in the yellow of all airports.
                on.On(Part.LineYellow,See.Middle,x1,z).Box(x1+3.2f,x1+3.3f,g+4.6f,g+6.2f,z-1.1f,z+1.1f,true);int gate=(int)((lz+half)/30)+1;Figures_(on.On(Part.Dark,See.Near,x1,z),gate.ToString(),new Vector3(x1+3.34f,g+4.85f,z),1.1f,.1f);
            }
            Letters_(on.On(Part.Blue,See.Wide,x1,Az),"인만공항",new Vector3(x1+16.6f,RoofAt(x1+16,Az-44)+1.2f,Az-62),7.6f,.5f);Letters_(on.On(Part.Blue,See.Wide,x1,Az),"INMAN AIRPORT",new Vector3(x1+16.6f,RoofAt(x1+16,Az+30)+1.2f,Az-20),5.2f,.42f);
            // ---- walkable terminal interior concourse ----
            {
                const float hz=90;float ix0=x0+4,ix1=x1,mx=(ix0+ix1)*.5f;
                // Polished granite floor & decorative walkway strips across the concourse.
                for(float lz=-hz;lz<hz;lz+=30)
                {
                    float z=Az+lz;
                    on.On(Part.Plaza,See.Middle,mx,z+15).Quad(new Vector3(ix0,g+.025f,z),new Vector3(ix0,g+.025f,z+30),new Vector3(ix1,g+.025f,z+30),new Vector3(ix1,g+.025f,z),Vector3.up);
                    on.On(Part.Ashlar,See.Near,mx,z+15).Quad(new Vector3(ix0+8,g+.050f,z+12),new Vector3(ix0+8,g+.050f,z+18),new Vector3(ix1-2,g+.050f,z+18),new Vector3(ix1-2,g+.050f,z+12),Vector3.up);
                }
                // Interior partition walls closing the north and south wings.
                foreach(int q in new[]{-1,1})
                {
                    float wz=Az+q*hz;var wall=on.On(Part.White,See.Middle,mx,wz);
                    wall.Quad(new Vector3(ix0,g,wz),new Vector3(ix0,RoofAt(ix0,wz),wz),new Vector3(ix1,RoofAt(ix1,wz),wz),new Vector3(ix1,g,wz),Vector3.forward*-q);
                    on.On(Part.Wood,See.Middle,mx,wz).Box(ix0+2,ix1-2,g,g+4.2f,wz-q*.25f,wz-q*.05f,true);
                }
                // Two rows of tall cylindrical atrium columns and suspended ceiling light strips.
                foreach(float cx in new[]{-5314f+Ax,-5374+Ax})for(float lcz=-75;lcz<=75;lcz+=30)
                {
                    float cz=Az+lcz,top=RoofAt(cx,cz);
                    on.On(Part.White,See.Middle,cx,cz).Rod(new Vector3(cx,g,cz),new Vector3(cx,top,cz),.58f,.48f,14,false);
                    on.On(Part.Metal,See.Near,cx,cz).Rod(new Vector3(cx,g,cz),new Vector3(cx,g+1.6f,cz),.63f,.63f,14);
                }
                for(float lx=-5396+Ax;lx<=-5312+Ax;lx+=21)for(float llz=-78;llz<=78;llz+=18)
                {
                    float lz=Az+llz,ly=RoofAt(lx,lz)-.45f;
                    on.On(Part.Lamp,See.Middle,lx,lz).Box(lx-.45f,lx+.45f,ly,ly+.12f,lz-6.5f,lz+6.5f,true);
                }
                // Central information desk facing the main entrance doors.
                {
                    float dx=-5322+Ax;
                    on.On(Part.Wood,See.Near,dx,Az).Box(dx-2.6f,dx+2.6f,g,g+1.05f,Az-5.6f,Az+5.6f,true);
                    on.On(Part.Ashlar,See.Near,dx,Az).Box(dx-2.9f,dx+2.9f,g+1.05f,g+1.16f,Az-5.9f,Az+5.9f,true);
                    on.On(Part.Blue,See.Near,dx,Az).Box(dx-1.4f,dx+1.4f,g+3.4f,g+4.1f,Az-4.2f,Az+4.2f,true);
                    on.On(Part.Lamp,See.Near,dx,Az).Box(dx-1.2f,dx+1.2f,g+3.32f,g+3.40f,Az-4.0f,Az+4.0f,true);
                    foreach(float pz in new[]{-3.8f,3.8f})on.On(Part.Metal,See.Near,dx,Az+pz).Rod(new Vector3(dx,g+1.15f,Az+pz),new Vector3(dx,g+3.45f,Az+pz),.08f,.08f,8);
                }
                // Four check-in islands (A, B, C, D) with counters, baggage scales, airline accent bands and overhead zone signs.
                var zoneAccent=new[]{Part.Blue,Part.Red,Part.Orange,Part.RoofGreen};
                float[] zoneZ={-62f,-22,22,62};
                for(int zi=0;zi<4;zi++)
                {
                    float cz=Az+zoneZ[zi];var accent=zoneAccent[zi];
                    on.On(Part.Cladding,See.Middle,-5347+Ax,cz).Box(-5359+Ax,-5335+Ax,g,g+1.08f,cz-3.1f,cz+3.1f,true);
                    on.On(Part.Ashlar,See.Near,-5347+Ax,cz).Box(-5359.3f+Ax,-5334.7f+Ax,g+1.08f,g+1.18f,cz-3.25f,cz+3.25f,true);
                    // Baggage conveyor belts running through the centre of each island.
                    on.On(Part.Dark,See.Near,-5347+Ax,cz).Box(-5359.5f+Ax,-5335+Ax,g+.18f,g+.55f,cz-.7f,cz+.7f,true);
                    // Airline check-in desk monitors & accent dividers.
                    for(float cx=-5357+Ax;cx<=-5337+Ax;cx+=4)foreach(int s in new[]{-1,1})
                    {
                        on.On(Part.Dark,See.Near,cx,cz+s*2.4f).Box(cx-.35f,cx+.35f,g+1.18f,g+1.62f,cz+s*2.3f-.06f,cz+s*2.3f+.06f,true);
                        on.On(accent,See.Near,cx+2,cz+s*2.8f).Box(cx+1.85f,cx+2.15f,g,g+1.35f,cz+s*2.1f,cz+s*3.2f,true);
                    }
                    // Overhead check-in island sign canopy.
                    on.On(accent,See.Middle,-5347+Ax,cz).Box(-5358+Ax,-5336+Ax,g+3.9f,g+4.75f,cz-1.6f,cz+1.6f,true);
                    on.On(Part.Lamp,See.Middle,-5347+Ax,cz).Box(-5357+Ax,-5337+Ax,g+3.82f,g+3.90f,cz-1.4f,cz+1.4f,true);
                    foreach(float px in new[]{-5356f+Ax,-5338+Ax})on.On(Part.Metal,See.Middle,px,cz).Rod(new Vector3(px,g+1.15f,cz),new Vector3(px,g+3.95f,cz),.14f,.14f,8);
                }
                // Large Flight Information Display Boards (FIDS) hung above the departure concourse.
                foreach(float lfz in new[]{-36f,0,36})
                {
                    float fx=-5378+Ax,fz=Az+lfz;
                    on.On(Part.Dark,See.Middle,fx,fz).Box(fx-.25f,fx+.25f,g+4.2f,g+7.4f,fz-5.5f,fz+5.5f,true);
                    on.On(Part.Blue,See.Middle,fx,fz).Box(fx+.24f,fx+.30f,g+6.7f,g+7.3f,fz-5.3f,fz+5.3f);
                    for(int r=0;r<6;r++){float ry=g+4.5f+r*.36f;on.On(r%2==0?Part.LineYellow:Part.Lamp,See.Near,fx,fz).Box(fx+.26f,fx+.31f,ry,ry+.14f,fz-4.8f,fz+4.8f);}
                    foreach(float pz in new[]{-4.5f,4.5f})on.On(Part.Metal,See.Middle,fx,fz+pz).Rod(new Vector3(fx,g+7.4f,fz+pz),new Vector3(fx,RoofAt(fx,fz+pz),fz+pz),.09f,.09f,6);
                }
                // Departure security screening lanes along the west concourse edge (leading toward the pier).
                foreach(float lsz in new[]{-42f,-26,-10,10,26,42})
                {
                    float sx=-5390+Ax,sz=Az+lsz;
                    on.On(Part.Cladding,See.Middle,sx,sz).Box(sx-3.5f,sx+3.5f,g,g+1.1f,sz-2.0f,sz-1.1f,true);
                    on.On(Part.Dark,See.Near,sx,sz).Box(sx-3.6f,sx+3.6f,g+.75f,g+1.65f,sz-1.9f,sz-1.2f,true);
                    // Metal detector portal arch.
                    foreach(float o in new[]{.5f,1.7f})on.On(Part.Metal,See.Near,sx,sz+o).Box(sx-.35f,sx+.35f,g,g+2.35f,sz+o-.1f,sz+o+.1f,true);
                    on.On(Part.Metal,See.Near,sx,sz+1.1f).Box(sx-.35f,sx+.35f,g+2.25f,g+2.45f,sz+.4f,sz+1.8f,true);
                    on.On(Part.Blue,See.Near,sx,sz+1.1f).Box(sx+.30f,sx+.38f,g+2.28f,g+2.42f,sz+.5f,sz+1.7f);
                }
                // North & south concourse retail: Duty-Free shop & Terminal Cafe.
                foreach(int q in new[]{-1,1})
                {
                    float sz=Az+q*84.5f;var brand=q>0?Part.Orange:Part.Gold;
                    on.On(Part.Wood,See.Middle,-5349+Ax,sz).Box(-5373+Ax,-5325+Ax,g,g+3.6f,sz-4.2f,sz+4.2f,true);
                    on.On(Part.LitGlass,See.Middle,-5349+Ax,sz).Box(-5371+Ax,-5327+Ax,g+.9f,g+3.1f,sz-q*4.28f,sz-q*4.18f);
                    on.On(brand,See.Middle,-5349+Ax,sz).Box(-5373.2f+Ax,-5324.8f+Ax,g+3.4f,g+4.1f,sz-4.4f,sz+4.4f,true);
                    on.On(Part.Ashlar,See.Near,-5349+Ax,sz).Box(-5372+Ax,-5326+Ax,g,g+1.05f,sz-q*4.9f,sz-q*4.2f,true);
                }
                // Passenger waiting benches & indoor planters near entrances.
                foreach(float lbz in new[]{-44f,44})
                {
                    float bx=-5319+Ax,bz=Az+lbz;
                    foreach(int s in new[]{-1,1})
                    {
                        on.On(Part.Dark,See.Near,bx,bz).Box(bx+s*1.2f-.45f,bx+s*1.2f+.45f,g+.44f,g+.54f,bz-5.4f,bz+5.4f,true);
                        on.On(Part.Metal,See.Near,bx,bz).Box(bx+s*1.2f-.38f,bx+s*1.2f+.38f,g,g+.44f,bz-5.0f,bz+5.0f,true);
                    }
                    // Indoor planter boxes with trees at both ends of the bench rows.
                    foreach(float ez in new[]{bz-7.2f,bz+7.2f})
                    {
                        on.On(Part.Ashlar,See.Near,bx,ez).Box(bx-1.4f,bx+1.4f,g,g+.65f,ez-1.2f,ez+1.2f,true);
                        on.On(Part.Bark,See.Near,bx,ez).Rod(new Vector3(bx,g+.6f,ez),new Vector3(bx,g+2.8f,ez),.16f,.11f,8);
                        on.On(Part.Leaves,See.Near,bx,ez).Rod(new Vector3(bx,g+2.3f,ez),new Vector3(bx,g+4.6f,ez),1.3f,.6f,10);
                    }
                }
            }
            // ---- the pier and the bridges to the aircraft ----
            for(float x=PierEnd;x<x0-1;x+=10)
            {
                float e=Math.Min(x0,x+10);foreach(int q in new[]{-1,1})
                {
                    float z=Az+q*PierHalf;on.On(Part.Curb,See.Wide,x,z).Quad(new Vector3(x,g,z),new Vector3(x,g+4,z),new Vector3(e,g+4,z),new Vector3(e,g,z),Vector3.forward*q);on.On(Part.LitGlass,See.Wide,x,z).Quad(new Vector3(x,g+4,z),new Vector3(x,g+10.5f,z),new Vector3(e,g+10.5f,z),new Vector3(e,g+4,z),Vector3.forward*q);
                    on.On(Part.White,See.Middle,x,z).Box(x-.12f,x+.12f,g+4,g+10.5f,Math.Min(z,z+q*.25f),Math.Max(z,z+q*.25f));on.On(Part.White,See.Middle,x,z).Box(x,e,g+3.8f,g+4.1f,Math.Min(z,z+q*.3f),Math.Max(z,z+q*.3f),true);
                }
                var roof=new Vector3[7,2];for(int i=0;i<=6;i++){float z=Az-PierHalf-1.5f+(PierHalf*2+3)*i/6,y=g+10.5f+2.6f*(float)Math.Sin(Math.PI*i/6);roof[i,0]=new Vector3(x,y,z);roof[i,1]=new Vector3(e,y,z);}on.On(Part.White,See.Wide,x,Az).Sheet(roof,Vector3.up);
            }
            on.On(Part.LitGlass,See.Wide,PierEnd,Az).Quad(new Vector3(PierEnd,g,Az-PierHalf),new Vector3(PierEnd,g+10.6f,Az-PierHalf),new Vector3(PierEnd,g+10.6f,Az+PierHalf),new Vector3(PierEnd,g,Az+PierHalf),Vector3.left);{var end=on.On(Part.White,See.Wide,PierEnd,Az);for(int i=0;i<6;i++){float a=Az-PierHalf-1.5f+(PierHalf*2+3)*i/6,b=a+(PierHalf*2+3)/6;end.Quad(new Vector3(PierEnd,g+10.5f,a),new Vector3(PierEnd,g+10.5f+2.6f*(float)Math.Sin(Math.PI*i/6),a),new Vector3(PierEnd,g+10.5f+2.6f*(float)Math.Sin(Math.PI*(i+1)/6),b),new Vector3(PierEnd,g+10.5f,b),Vector3.left);}}
            var shape=new Dictionary<(Part,int),MapBuilder>();foreach(var j in Jets)
            {
                foreach(var (part,near,mesh) in JetShape(j.Look))on.On(part,near?See.Near:See.Wide,j.At.x,j.At.z).Append(mesh,j.At,j.Turn,1,1);
                float c=(float)Math.Cos(j.Turn),s=(float)Math.Sin(j.Turn);Vector3 To(float x,float y,float z)=>j.At+new Vector3(x*c+z*s,y,-x*s+z*c);
                // The line it came in on.
                var line=on.On(Part.LineYellow,See.Middle,j.At.x,j.At.z);line.Quad(To(-.12f,.03f,-52),To(-.12f,.03f,26),To(.12f,.03f,26),To(.12f,.03f,-52),Vector3.up);line.Quad(To(-3,.03f,25.8f),To(-3,.03f,26.1f),To(3,.03f,26.1f),To(3,.03f,25.8f),Vector3.up);if(j.At.x<-5800+Ax)continue;
                // From the building to the door behind the cockpit, on one leg with wheels.
                var arm=new Dictionary<Part,MapBuilder>();MapBuilder A(Part p){if(!arm.TryGetValue(p,out var m))arm.Add(p,m=new MapBuilder());return m;}float front=JetLong*.5f+12;
                A(Part.Cladding).Box(-9,-6.4f,4.1f,7,17,front,true);A(Part.Cladding).Box(-9,-3.1f,4.1f,7,17,19.6f,true);A(Part.Dark).Box(-6.45f,-6.38f,5,6.4f,20.5f,front-2);A(Part.Dark).Box(-9.02f,-8.95f,5,6.4f,18,front-2);foreach(int q in new[]{-1,1})A(Part.Metal).Rod(new Vector3(-7.7f+q*1.1f,0,21),new Vector3(-7.7f+q*1.1f,4.1f,21),.18f,.18f,6,false);A(Part.Dark).Rod(new Vector3(-9.4f,.5f,21),new Vector3(-6,.5f,21),.5f,.5f,10);
                foreach(var p in arm)on.On(p.Key,See.Middle,j.At.x,j.At.z).Append(p.Value,j.At,j.Turn,1,1);
            }
            // ---- the control tower ----
            {
                var white=on.On(Part.White,See.Always,TowerX,TowerZ);Vector3 T(float y)=>new Vector3(TowerX,y,TowerZ);white.Rod(T(g),T(TowerHigh-6),5,3.6f,16,false);white.Rod(T(TowerHigh-6),T(TowerHigh-1),3.6f,8.6f,16,false);white.Rod(T(TowerHigh-1),T(TowerHigh+.2f),8.8f,8.8f,16);on.On(Part.LitGlass,See.Always,TowerX,TowerZ).Rod(T(TowerHigh+.2f),T(TowerHigh+5),7.4f,8.6f,16,false);white.Rod(T(TowerHigh+5),T(TowerHigh+6),9.2f,8.8f,16);
                for(int k=0;k<8;k++){double a=k*Math.PI/4;var o=new Vector3((float)Math.Cos(a),0,(float)Math.Sin(a));white.Rod(T(TowerHigh+.2f)+o*7.45f,T(TowerHigh+5)+o*8.65f,.12f,.12f,4,false);}var metal=on.On(Part.Metal,See.Wide,TowerX,TowerZ);metal.Rod(T(TowerHigh+6),T(TowerHigh+17),.25f,.08f,6);metal.Rod(T(TowerHigh+6)+Vector3.right*4,T(TowerHigh+10)+Vector3.right*4,.12f,.06f,5);on.On(Part.Red,See.Wide,TowerX,TowerZ).Rod(T(TowerHigh+17),T(TowerHigh+17.6f),.3f,.3f,8);
                for(float y=12;y<TowerHigh-10;y+=9)on.On(Part.Dark,See.Middle,TowerX,TowerZ).Box(TowerX+3.4f,TowerX+4.9f,y,y+3,TowerZ-.7f,TowerZ+.7f);on.On(Part.Cladding,See.Wide,TowerX,TowerZ).Box(TowerX-14,TowerX+14,g-.2f,g+8,TowerZ-11,TowerZ+11);foreach(int q in new[]{-1,1})on.On(Part.Dark,See.Middle,TowerX,TowerZ).Box(TowerX-12,TowerX+12,g+3.4f,g+5.4f,TowerZ+Math.Min(q*11,q*11.05f),TowerZ+Math.Max(q*11,q*11.05f));
            }
            // ---- hangars and freight ----
            foreach(var h in hangars)
            {
                float mx=(h.X0+h.X1)*.5f,mz=(h.Z0+h.Z1)*.5f;on.On(Part.Cladding,See.Wide,mx,mz).Box(h.X0,h.X1,g-.2f,g+h.High*.8f,h.Z0,h.Z1);var roof=new Vector3[9,2];for(int i=0;i<=8;i++){float x=h.X0-.6f+(h.X1-h.X0+1.2f)*i/8,y=g+h.High*.8f+h.High*.2f*(float)Math.Sin(Math.PI*i/8);roof[i,0]=new Vector3(x,y,h.Z0-.6f);roof[i,1]=new Vector3(x,y,h.Z1+.6f);}on.On(Part.White,See.Wide,mx,mz).Sheet(roof,Vector3.up);
                foreach(int q in new[]{-1,1}){float z=q<0?h.Z0-.05f:h.Z1+.05f;for(int i=0;i<8;i++)on.On(Part.Cladding,See.Wide,mx,mz).Quad(new Vector3(roof[i,0].x,g+h.High*.8f,z),new Vector3(roof[i,0].x,roof[i,0].y,z),new Vector3(roof[i+1,0].x,roof[i+1,0].y,z),new Vector3(roof[i+1,0].x,g+h.High*.8f,z),Vector3.forward*q);}
                bool low=h.High<20;int doors=low?6:4;for(int k=0;k<doors;k++){float w=(h.X1-h.X0-6)/doors,x=h.X0+3+k*w;on.On(k%2==0&&!low?Part.Dark:Part.Metal,See.Wide,mx,mz).Box(x+(low?2:.1f),x+w-(low?2:.1f),g,g+(low?4.6f:h.High*.7f),h.Z1,h.Z1+.2f);}on.On(Part.Blue,See.Wide,mx,mz).Box(h.X0-.06f,h.X1+.06f,g+h.High*.72f,g+h.High*.78f,h.Z0-.06f,h.Z1+.06f,true);
            }
            // Loads under nets and trolleys beside them.
            var d=new Dice(77);for(int k=0;k<34;k++){float x=-5545+Ax+d.Next()*95,z=-566+Az+d.Next()*16;on.On(k%3==0?Part.Blue:k%3==1?Part.Cladding:Part.Orange,See.Near,x,z).Box(x-1.2f,x+1.2f,g+.5f,g+.5f+d.Range(1,1.7f),z-1,z+1);on.On(Part.Dark,See.Near,x,z).Box(x-1.35f,x+1.35f,g+.25f,g+.5f,z-1.15f,z+1.15f,true);}
            // ---- lamps and lines of the apron ----
            foreach(var p in ApronMasts()){on.On(Part.Metal,See.Wide,p.x,p.z).Rod(p,p+Vector3.up*26,.4f,.2f,8);on.On(Part.Metal,See.Middle,p.x,p.z).Box(p.x-1.8f,p.x+1.8f,p.y+25.4f,p.y+26.2f,p.z-.25f,p.z+.25f,true);on.On(Part.Lamp,See.Wide,p.x,p.z).Box(p.x-1.7f,p.x+1.7f,p.y+25.3f,p.y+25.4f,p.z-.22f,p.z+.22f,true);}
            foreach(int q in new[]{-1,1})for(float x=-5970+Ax;x<-5430+Ax;x+=60){float e=Math.Min(-5430+Ax,x+60),z=Az+q*260;on.On(Part.LineYellow,See.Middle,x,z).Quad(new Vector3(x,g+.03f,z-.12f),new Vector3(x,g+.03f,z+.12f),new Vector3(e,g+.03f,z+.12f),new Vector3(e,g+.03f,z-.12f),Vector3.up);}
            for(float lz=-600;lz<720;lz+=60){float z=Az+lz,lx=-5760+Ax;on.On(Part.LineYellow,See.Middle,lx,z).Quad(new Vector3(lx-.12f,g+.03f,z),new Vector3(lx-.12f,g+.03f,z+60),new Vector3(lx+.12f,g+.03f,z+60),new Vector3(lx+.12f,g+.03f,z),Vector3.up);}
            // The bays of the car parks.
            foreach(var (x,z,s) in ParkRows())for(int k=0;k<=ParkBays;k++){float a=x+k*2.6f;on.On(Part.LineWhite,See.Near,a,z).Quad(new Vector3(a-.05f,g+.03f,z),new Vector3(a-.05f,g+.03f,z+s*5),new Vector3(a+.05f,g+.03f,z+s*5),new Vector3(a+.05f,g+.03f,z),Vector3.up);}
            // ---- forecourt furniture: bollards, trolley bays, bus shelters and wayfinding totems ----
            for(float lz=-half+30;lz<half-10;lz+=30)
            {
                float z=Az+lz;
                // Stainless bollards and a luggage trolley bay between terminal doors.
                for(int k=-2;k<=2;k++)on.On(Part.Metal,See.Near,x1+2.2f,z+k*1.6f).Rod(new Vector3(x1+2.2f,g,z+k*1.6f),new Vector3(x1+2.2f,g+.88f,z+k*1.6f),.09f,.09f,8);
                on.On(Part.Blue,See.Near,x1+10.5f,z).Box(x1+9.5f,x1+11.5f,g+2.15f,g+2.3f,z-2.2f,z+2.2f,true);
                foreach(float s in new[]{-2f,2f})on.On(Part.Metal,See.Near,x1+10.5f,z+s).Rod(new Vector3(x1+10.5f,g,z+s),new Vector3(x1+10.5f,g+2.2f,z+s),.06f,.06f,6);
                on.On(Part.Metal,See.Near,x1+10.5f,z).Box(x1+9.9f,x1+11.1f,g+.15f,g+.95f,z-1.5f,z+1.5f,true);
            }
            // Bus & taxi shelters along the forecourt kerb and info totems.
            foreach(float lz in new[]{-150f,-65,65,150})
            {
                float sx=x1+24.5f,z=Az+lz;
                on.On(Part.Cladding,See.Middle,sx,z).Box(sx-1.8f,sx+1.8f,g+2.75f,g+2.95f,z-6.5f,z+6.5f,true);
                on.On(Part.LitGlass,See.Middle,sx,z).Box(sx-1.5f,sx-1.38f,g+.2f,g+2.75f,z-6f,z+6f);
                foreach(float o in new[]{-6f,-2,2,6})on.On(Part.Metal,See.Middle,sx,z+o).Rod(new Vector3(sx-1.45f,g,z+o),new Vector3(sx-1.45f,g+2.8f,z+o),.08f,.08f,6);
                on.On(Part.Wood,See.Near,sx,z).Box(sx-1.1f,sx-.3f,g+.44f,g+.52f,z-4.5f,z+4.5f,true);
                on.On(Part.Blue,See.Middle,sx,z+7.8f).Box(sx-.35f,sx+.35f,g,g+3.4f,z+7.45f,z+8.15f);
                on.On(Part.LineYellow,See.Near,sx,z+7.8f).Box(sx+.34f,sx+.38f,g+2.3f,g+3.1f,z+7.5f,z+8.1f);
            }
            // ---- central landscaped esplanade between north and south car parks ----
            {
                // Welcome arch gateway facing arrivals from the bridge.
                float gx=-5209+Ax;
                foreach(int s in new[]{-1,1})on.On(Part.White,See.Wide,gx,Az+s*14).Box(gx-1.8f,gx+1.8f,g,g+11.5f,Az+s*14-1.6f,Az+s*14+1.6f);
                on.On(Part.Blue,See.Wide,gx,Az).Box(gx-1.4f,gx+1.4f,g+9.4f,g+12.2f,Az-15.8f,Az+15.8f,true);
                on.On(Part.Lamp,See.Middle,gx,Az).Box(gx-1.2f,gx+1.2f,g+9.3f,g+9.42f,Az-13f,Az+13f,true);
                // Raised granite planters with grass, ornamental trees, benches and avenue lamps.
                for(float x=-5200+Ax;x<=-4920+Ax;x+=35)
                {
                    on.On(Part.Curb,See.Middle,x,Az).Box(x-12,x+12,g,g+.45f,Az-20,Az+20,true);
                    on.On(Part.Grass,See.Middle,x,Az).Quad(new Vector3(x-11.5f,g+.46f,Az-19.5f),new Vector3(x-11.5f,g+.46f,Az+19.5f),new Vector3(x+11.5f,g+.46f,Az+19.5f),new Vector3(x+11.5f,g+.46f,Az-19.5f),Vector3.up);
                    foreach(int s in new[]{-1,1})
                    {
                        float tz=Az+s*10;
                        on.On(Part.Bark,See.Middle,x,tz).Rod(new Vector3(x,g+.45f,tz),new Vector3(x,g+4.2f,tz),.32f,.22f,8);
                        on.On(Part.Leaves,See.Middle,x,tz).Rod(new Vector3(x,g+3.6f,tz),new Vector3(x,g+7.8f,tz),2.4f,1.4f,10);
                        on.On(Part.Leaves,See.Middle,x,tz).Rod(new Vector3(x,g+7.4f,tz),new Vector3(x,g+9.4f,tz),1.5f,.4f,8);
                        // Avenue street lamp on the outer verge of the esplanade.
                        float lz=Az+s*27;
                        on.On(Part.Metal,See.Middle,x,lz).Rod(new Vector3(x,g,lz),new Vector3(x,g+9.5f,lz),.16f,.10f,6);
                        on.On(Part.Lamp,See.Middle,x,lz).Box(x-.7f,x+.7f,g+9.35f,g+9.55f,lz-.35f,lz+.35f,true);
                    }
                    on.On(Part.Wood,See.Near,x,Az).Box(x-2.4f,x+2.4f,g+.88f,g+.98f,Az-21.4f,Az-20.6f,true);
                    on.On(Part.Wood,See.Near,x,Az).Box(x-2.4f,x+2.4f,g+.88f,g+.98f,Az+20.6f,Az+21.4f,true);
                }
                // Covered pedestrian walkways connecting car parks toward the terminal.
                foreach(int s in new[]{-1,1})for(float x=-5226+Ax;x<-5058+Ax;x+=14)
                {
                    float wz=Az+s*32;
                    on.On(Part.LitGlass,See.Middle,x+7,wz).Box(x,x+14,g+3.3f,g+3.48f,wz-2.2f,wz+2.2f,true);
                    on.On(Part.Metal,See.Middle,x,wz).Rod(new Vector3(x,g,wz-2),new Vector3(x,g+3.35f,wz-2),.08f,.08f,6);
                    on.On(Part.Metal,See.Middle,x,wz).Rod(new Vector3(x,g,wz+2),new Vector3(x,g+3.35f,wz+2),.08f,.08f,6);
                }
            }
            // Car park lighting masts.
            foreach(int q in new[]{-1,1})for(float lz=q*110;Math.Abs(lz)<360;lz+=q*80)foreach(float x in new[]{-5180f+Ax,-5090+Ax,-4960+Ax})
            {
                float z=Az+lz;
                on.On(Part.Metal,See.Middle,x,z).Rod(new Vector3(x,g,z),new Vector3(x,g+14,z),.22f,.14f,6);
                on.On(Part.Lamp,See.Middle,x,z).Box(x-1.2f,x+1.2f,g+13.8f,g+14.1f,z-.35f,z+.35f,true);
            }
            // ---- airport hotel (north of parking) ----
            {
                float hx0=-5210+Ax,hx1=-5070+Ax,hz0=458+Az,hz1=518+Az,hmx=(hx0+hx1)*.5f,hmz=(hz0+hz1)*.5f;
                on.On(Part.White,See.Wide,hmx,hmz).Box(hx0,hx1,g,g+36,hz0,hz1);
                on.On(Part.LitGlass,See.Wide,hmx,hmz).Box(hx0+4,hx1-4,g+5,g+33,hz0-.15f,hz1+.15f);
                on.On(Part.LitGlass,See.Wide,hmx,hmz).Box(hx0-.15f,hx1+.15f,g+5,g+33,hz0+4,hz1-4);
                for(float y=9;y<34;y+=4.2f)on.On(Part.White,See.Middle,hmx,hmz).Box(hx0-.25f,hx1+.25f,y,y+.55f,hz0-.25f,hz1+.25f,true);
                on.On(Part.Blue,See.Wide,hmx,hmz).Box(hx0-.3f,hx1+.3f,g+34.2f,g+36.4f,hz0-.3f,hz1+.3f,true);
                on.On(Part.Lamp,See.Wide,hmx,hmz).Box(hx0+6,hx1-6,g+35.8f,g+36.5f,hz0-.38f,hz0-.26f,true);
                // Entrance canopy facing the airport road.
                on.On(Part.Cladding,See.Middle,hmx,hz0-5).Box(hmx-16,hmx+16,g+4.5f,g+5.1f,hz0-9,hz0,true);
                foreach(float ox in new[]{-14f,14f})on.On(Part.White,See.Middle,hmx+ox,hz0-8).Rod(new Vector3(hmx+ox,g,hz0-8),new Vector3(hmx+ox,g+4.6f,hz0-8),.35f,.35f,8);
            }
            // ---- airport business & rental car centre (south of parking) ----
            {
                float bx0=-5210+Ax,bx1=-5070+Ax,bz0=-518+Az,bz1=-458+Az,bmx=(bx0+bx1)*.5f,bmz=(bz0+bz1)*.5f;
                on.On(Part.Cladding,See.Wide,bmx,bmz).Box(bx0,bx1,g,g+18,bz0,bz1);
                on.On(Part.LitGlass,See.Wide,bmx,bmz).Box(bx0+5,bx1-5,g+3.5f,g+15.5f,bz0-.15f,bz1+.15f);
                for(float y=7.5f;y<16;y+=4f)on.On(Part.White,See.Middle,bmx,bmz).Box(bx0-.22f,bx1+.22f,y,y+.45f,bz0-.22f,bz1+.22f,true);
                on.On(Part.Orange,See.Wide,bmx,bmz).Box(bx0-.25f,bx1+.25f,g+16.8f,g+18.2f,bz0-.25f,bz1+.25f,true);
            }
        }
        private const int ParkBays=60;
        // Rows of bays from a line on, to one side.
        private static IEnumerable<(float X,float Z,int Side)> ParkRows()
        {
            foreach(int q in new[]{-1,1})for(int r=0;r<8;r++){float z=Az+q*(70+r*40);foreach(float x in new[]{-5226f+Ax,-5052+Ax})foreach(int s in new[]{-1,1})yield return (x,z,s);}
        }
        // Where cars stand outside of the city, for the traffic: middle and direction.
        public static List<ParkingBay> OuterBays()
        {
            var list=new List<ParkingBay>();if(!OuterLand.Here)return list;foreach(var (x,z,s) in ParkRows())for(int k=0;k<ParkBays;k++)
            {
                var at=new Vector3(x+(k+.5f)*2.6f,0,z+s*2.6f);float lz=z-Az;if(Math.Abs(at.x-(-5040+Ax))<11||Math.Abs(lz)<120&&(k%3==0)||Math.Abs(lz)>=120)if((k*7+(int)lz)%11!=0||Math.Abs(at.x-(-5040+Ax))<11)continue;list.Add(new ParkingBay(at,new Vector3(0,0,-s)));
            }
            for(int k=0;k<9;k++)list.Add(new ParkingBay(new Vector3((float)(OuterLand.CircuitX+50)+k*3,0,(float)(OuterLand.CircuitZ-446)),new Vector3(0,0,-1)));for(int k=0;k<7;k++)list.Add(new ParkingBay(new Vector3((float)(OuterLand.ProvingX-44)+k*3,0,(float)(OuterLand.ProvingZ+550)),new Vector3(0,0,1)));return list;
        }

        // ---- an aircraft ----

        private static readonly Part[] tails={Part.Blue,Part.Red,Part.RoofGreen,Part.Orange,Part.Blue,Part.Dark};
        private static readonly Dictionary<int,List<(Part,bool,MapBuilder)>> jetShapes=new Dictionary<int,List<(Part,bool,MapBuilder)>>();
        // Its nose towards +z, its wheels on the ground.
        internal static List<(Part Part,bool Near,MapBuilder Mesh)> JetShape(int look)
        {
            look%=tails.Length;lock(jetShapes){if(jetShapes.TryGetValue(look,out var ready))return ready;}
            var tail=tails[look];var own=new Dictionary<(Part,bool),MapBuilder>();MapBuilder B(Part p,bool near=false){if(!own.TryGetValue((p,near),out var m))own.Add((p,near),m=new MapBuilder());return m;}
            const float y=5.5f,r=2.75f;const int round=16;var ends=new (float Z,float R,float Y)[]{(31,.12f,-.75f),(30.3f,.95f,-.65f),(28.8f,1.75f,-.45f),(26.4f,2.4f,-.2f),(23,2.7f,-.03f),(19,r,0),(-12,r,0),(-18,2.5f,.25f),(-24,1.75f,.85f),(-29,.8f,1.6f),(-31,.25f,1.95f)};
            var skin=new Vector3[ends.Length,round];for(int i=0;i<ends.Length;i++)for(int k=0;k<round;k++){double a=k*2*Math.PI/round;skin[i,k]=new Vector3(ends[i].R*(float)Math.Cos(a),y+ends[i].Y+ends[i].R*(float)Math.Sin(a),ends[i].Z);}B(Part.White).Loft(skin);
            // A band of windows on each side, the panes of the cockpit, a line of colour below.
            foreach(int q in new[]{-1,1})
            {
                for(float z=-14;z<21;z+=1.1f)B(Part.Dark,true).Quad(new Vector3(q*(r+.012f),y+.45f,z),new Vector3(q*(r+.0f),y+.9f,z),new Vector3(q*(r+.0f),y+.9f,z+.5f),new Vector3(q*(r+.012f),y+.45f,z+.5f),Vector3.right*q);
                B(tail).Quad(new Vector3(q*(r+.02f),y-.35f,-15),new Vector3(q*(r+.02f),y-.1f,-15),new Vector3(q*(r+.02f),y-.1f,20),new Vector3(q*(r+.02f),y-.35f,20),Vector3.right*q);
                B(Part.Dark).Quad(new Vector3(q*.05f,y+1.03f,29.05f),new Vector3(q*.05f,y+1.62f,27.7f),new Vector3(q*1.6f,y+1.3f,27.2f),new Vector3(q*1.45f,y+.78f,28.6f),new Vector3(q*.4f,.6f,1));
                // Wings with a break at the engine, small ones at the tail.
                Fin(B(Part.White),new Vector3(q*2.2f,y-1.5f,9),new Vector3(q*2.2f,y-1.5f,-4.5f),new Vector3(q*10,y-.9f,2.2f),new Vector3(q*10,y-.9f,-5.4f),Vector3.up*.85f,Vector3.up*.55f);Fin(B(Part.White),new Vector3(q*10,y-.9f,2.2f),new Vector3(q*10,y-.9f,-5.4f),new Vector3(q*28.2f,y+.7f,-9.6f),new Vector3(q*28.2f,y+.7f,-12),Vector3.up*.55f,Vector3.up*.2f);
                Fin(B(tail),new Vector3(q*28.2f,y+.7f,-9.7f),new Vector3(q*28.2f,y+.7f,-12),new Vector3(q*28.9f,y+2.7f,-11.7f),new Vector3(q*28.9f,y+2.7f,-12.9f),Vector3.right*.2f,Vector3.right*.1f);Fin(B(Part.White),new Vector3(q*1.1f,y+1.5f,-24),new Vector3(q*1.1f,y+1.5f,-29),new Vector3(q*10,y+2.2f,-29.4f),new Vector3(q*10,y+2.2f,-31.6f),Vector3.up*.4f,Vector3.up*.15f);
                Vector3 E(float z,float up=0)=>new Vector3(q*10,2.65f+up,z);B(Part.White).Rod(E(5.6f),E(6.6f),1.62f,1.5f,14,false);B(Part.White).Rod(E(5.6f),E(.8f),1.62f,1.2f,14,false);B(Part.Dark).Rod(E(6.2f),E(6.25f),1.42f,1.42f,14);B(Part.Metal).Rod(E(.9f),E(-.9f),.8f,.25f,10);B(Part.Dark).Rod(E(.95f),E(.9f),1.15f,1.15f,12);Fin(B(Part.White),E(3.6f,1.3f),E(-.6f,1.1f),new Vector3(q*10,y-.7f,.6f),new Vector3(q*10,y-.7f,-3.4f),Vector3.right*.34f,Vector3.right*.34f);
                B(Part.Metal,true).Rod(new Vector3(q*4.6f,y-1.6f,-3),new Vector3(q*5.2f,1,-3),.2f,.16f,7,false);foreach(float z in new[]{-3.8f,-2.2f})foreach(float x in new[]{-.42f,.42f})B(Part.Dark).Rod(new Vector3(q*5.2f+x-.2f,.62f,z),new Vector3(q*5.2f+x+.2f,.62f,z),.62f,.62f,12);
                B(Part.Dark).Rod(new Vector3(q*.38f-.15f,.5f,24),new Vector3(q*.38f+.15f,.5f,24),.5f,.5f,12);
            }
            B(Part.Metal,true).Rod(new Vector3(0,3.2f,24),new Vector3(0,.6f,24),.15f,.12f,7,false);Fin(B(tail),new Vector3(0,y+2.2f,-19.5f),new Vector3(0,y+1.9f,-28.6f),new Vector3(0,y+10.6f,-28.4f),new Vector3(0,y+10.6f,-31.6f),Vector3.right*.5f,Vector3.right*.2f);
            var list=new List<(Part,bool,MapBuilder)>();foreach(var p in own)list.Add((p.Key.Item1,p.Key.Item2,p.Value));lock(jetShapes)jetShapes[look]=list;return list;
        }
        // A wing from its front and rear edge at the root to those at the tip; it is so thick at both.
        private static void Fin(MapBuilder b,Vector3 a0,Vector3 a1,Vector3 b0,Vector3 b1,Vector3 thickA,Vector3 thickB)
        {
            Vector3 ta=thickA*.5f,tb=thickB*.5f;Vector3 am=a0+(a1-a0)*.35f,bm=b0+(b1-b0)*.35f;foreach(int q in new[]{-1,1}){b.Quad(a0,am+ta*q,bm+tb*q,b0,thickA*q);b.Quad(am+ta*q,a1,b1,bm+tb*q,thickA*q);}var way=b0-a0;b.Quad(b0,bm+tb,b1,bm-tb,way);
        }

        // ---- writing from bars, facing +x and running towards +z ----

        private static readonly Dictionary<char,string> strokes=new Dictionary<char,string>
        {
            // Pairs of points in a field of 10 by 10, y up; o x y r is a circle.
            ['인']="o 3 7 2,8 4 8 10,2 3 2 0,2 0 8 0",['만']="1 5 1 9,1 9 5 9,5 9 5 5,5 5 1 5,7.5 3.6 7.5 10,7.5 7 9.5 7,2 3 2 0,2 0 8 0",['공']="2 9.5 8 9.5,8 9.5 7.6 6.8,5 7 5 5,0.6 5 9.4 5,o 5 1.9 1.9",['항']="2.6 10 4.2 10,1 8.6 5.8 8.6,o 3.4 6.2 1.6,7.6 3.8 7.6 10,7.6 7 9.6 7,o 5 1.6 1.7",
            ['I']="3 0 3 10",['N']="1 0 1 10,1 10 6 0,6 0 6 10",['M']="0.6 0 0.6 10,0.6 10 3.5 4,3.5 4 6.4 10,6.4 10 6.4 0",['A']="0.4 0 3.4 10,3.4 10 6.4 0,1.6 3.6 5.2 3.6",['R']="1 0 1 10,1 10 5 10,5 10 6 8.6,6 8.6 6 7,6 7 5 5.4,5 5.4 1 5.4,3.6 5.4 6.2 0",['P']="1 0 1 10,1 10 5 10,5 10 6 8.6,6 8.6 6 7,6 7 5 5.4,5 5.4 1 5.4",['O']="2 0 5 0,5 0 6.4 2,6.4 2 6.4 8,6.4 8 5 10,5 10 2 10,2 10 0.6 8,0.6 8 0.6 2,0.6 2 2 0",['T']="0.4 10 6.4 10,3.4 10 3.4 0",
            ['0']="1 0 5 0,5 0 5 10,5 10 1 10,1 10 1 0",['1']="3 0 3 10,3 10 1.4 8.4",['2']="1 10 5 10,5 10 5 5.4,5 5.4 1 4.6,1 4.6 1 0,1 0 5 0",['3']="1 10 5 10,5 10 5 0,5 0 1 0,1.6 5 5 5",['4']="1 10 1 4,1 4 5.4 4,4.4 10 4.4 0",['5']="5 10 1 10,1 10 1 5.4,1 5.4 5 5.4,5 5.4 5 0,5 0 1 0",['6']="5 10 1 10,1 10 1 0,1 0 5 0,5 0 5 5.4,5 5.4 1 5.4",['7']="1 10 5 10,5 10 2.6 0",['8']="1 0 5 0,5 0 5 10,5 10 1 10,1 10 1 0,1 5 5 5",['9']="5 0 5 10,5 10 1 10,1 10 1 4.6,1 4.6 5 4.6",
        };
        private static void Figures_(MapBuilder b,string text,Vector3 middle,float high,float thick){float wide=text.Length*high*.62f;Letters_(b,text,middle-Vector3.forward*(wide*.5f),high,thick);}
        internal static void Letters_(MapBuilder b,string text,Vector3 at,float high,float thick)
        {
            float u=high*.1f;foreach(char c in text)
            {
                bool wide=c>255;if(strokes.TryGetValue(c,out var lines))foreach(string one in lines.Split(','))
                {
                    var p=one.Split(' ');float N(int i)=>float.Parse(p[i],System.Globalization.CultureInfo.InvariantCulture);Vector3 P(float x,float y)=>at+new Vector3(0,y*u,x*u);
                    void Bar(Vector3 a,Vector3 e){var way=(e-a).normalized;var side=Vector3.Cross(Vector3.right,way)*(thick*.5f);a-=way*(thick*.4f);e+=way*(thick*.4f);var deep=Vector3.right*(thick*.5f);b.Quad(a-side+deep,a+side+deep,e+side+deep,e-side+deep,Vector3.right);b.Quad(a-side-deep,a+side-deep,e+side-deep,e-side-deep,Vector3.left);foreach(int q in new[]{-1,1})b.Quad(a+side*q-deep,a+side*q+deep,e+side*q+deep,e+side*q-deep,side*q);}
                    if(p[0]=="o"){for(int k=0;k<14;k++){double s=k*Math.PI/7,t=(k+1)*Math.PI/7;Bar(P(N(1)+N(3)*(float)Math.Cos(s),N(2)+N(3)*(float)Math.Sin(s)),P(N(1)+N(3)*(float)Math.Cos(t),N(2)+N(3)*(float)Math.Sin(t)));}}else Bar(P(N(0),N(1)),P(N(2),N(3)));
                }
                at+=Vector3.forward*(high*(c==' '?.4f:wide?1.1f:.78f));
            }
        }
    }
}
