using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The town that goes on beyond the ring road, as far as one sees: blocks with streets between them, shops
    // along the first of them, quarters of small houses, estates of flats that belong together, offices round
    // a centre of their own, and wooded hills behind it all. Nobody can get there, so everything is light to draw.
    public static partial class SpatialCityScenery
    {
        private const float BeyondFrom=58,BeyondTo=500,BlockX=96,BlockZ=84,Way=12,Climb=9;
        private enum Kind{Shops,Homes,Flats,Offices,Green}
        // Rows of trees seen from far away.
        private static readonly List<(Vector3 A,Vector3 B,float High,float U)> rows=new List<(Vector3,Vector3,float,float)>();
        private static int planted;
        // The dice of the town go on afterwards from "next", so that nothing else in it moves when this changes.
        private static void Beyond(uint next)
        {
            var kept=dice;dice=new Dice(SpatialCity.Seoul?8147:5521);rows.Clear();planted=0;int first=houses.Count;
            int i0=(int)Math.Floor((SpatialCity.EdgeMinX-BeyondTo)/BlockX),i1=(int)Math.Ceiling((SpatialCity.EdgeMaxX+BeyondTo)/BlockX),j0=(int)Math.Floor((SpatialCity.EdgeMinZ-BeyondTo)/BlockZ),j1=(int)Math.Ceiling((SpatialCity.EdgeMaxZ+BeyondTo)/BlockZ);
            for(int j=j0;j<j1;j++)for(int i=i0;i<i1;i++)Block(i*BlockX+Way*.5f,(i+1)*BlockX-Way*.5f,j*BlockZ+Way*.5f,(j+1)*BlockZ-Way*.5f);
            for(int h=first;h<houses.Count;h++)houses[h].Solid=false;
            kept.State=next;dice=kept;
        }
        private static double Out(double x,double z)=>SpatialCity.RingAt(x,z,out _,out _,out _);
        // Is all of it outside, not too far and not on a steep slope? And how high the ground reaches there.
        private static bool Ground(float x0,float x1,float z0,float z1,out float lat,out float high)
        {
            lat=float.MaxValue;high=float.MinValue;
            for(int q=0;q<=2;q++)for(int p=0;p<=2;p++)
            {float x=x0+(x1-x0)*p*.5f,z=z0+(z1-z0)*q*.5f;if(NearHill(x,z,34))return false;lat=Math.Min(lat,(float)Out(x,z));high=Math.Max(high,Hill(x,z));}
            return lat>=BeyondFrom&&lat<BeyondTo&&high<Climb;
        }
        // 1 in the middle of a quarter of offices, 0 far from it.
        private static double Busy(double x,double z)
        {
            double Near(double cx,double cz,double r)=>Math.Exp(-((x-cx)*(x-cx)+(z-cz)*(z-cz))/(2*r*r));
            return SpatialCity.Seoul?Math.Max(Near(2720,60,150),Math.Max(Near(-880,-90,130),Near(330,740,110))):Near(900,190,130);
        }
        private static Kind Choose(float x,float z,float lat)
        {
            double busy=Busy(x,z);float t=dice.Next();if(busy>.42)return Kind.Offices;
            // Quarters of one kind reach over several blocks.
            double same=Math.Sin(x*.0101+z*.0043+2)+Math.Sin(z*.0117-x*.0037+.6)+(t-.5)*.9;
            if(lat<135)return t<.62f?Kind.Shops:same>0?Kind.Flats:Kind.Homes;
            return t<.05f?Kind.Green:t>.95f?Kind.Offices:same>.35?Kind.Flats:same<-.25?Kind.Homes:Kind.Shops;
        }
        private static void Block(float x0,float x1,float z0,float z1)
        {
            float mx=(x0+x1)*.5f,mz=(z0+z1)*.5f;double mid=Out(mx,mz);if(mid<BeyondFrom-30||mid>BeyondTo+60)return;
            // Keep the eastern mountain tunnel corridor and southern gateway corridor completely free of apartments/city blocks.
            if(OuterLand.Here&&x1>OuterLand.RingEast+20&&z0<OuterLand.GateZ+520&&z1>OuterLand.GateZ-520)return;
            if(OuterLand.Here&&z0<OuterLand.RingSouth-20&&x0<OuterLand.SouthGateX+280&&x1>OuterLand.SouthGateX-280)return;
            // West and south of the small town lie hills, with a hamlet here and there.
            bool wild=!SpatialCity.Seoul&&mx<120&&mz<330;if(wild&&dice.Next()<.62f)return;
            bool whole=Ground(x0,x1,z0,z1,out float lat,out float high);var kind=wild?Kind.Homes:Choose(mx,mz,(float)mid);
            if(whole)
            {
                Floor(x0-Way*.5f,x1+Way*.5f,z0-Way*.5f,z1+Way*.5f,high,Part.Road,0);
                if(high>1.4f&&kind!=Kind.Flats)kind=Kind.Homes;
                if(kind==Kind.Flats){Estate(x0,x1,z0,z1,lat,high);return;}
                if(kind==Kind.Green){Playground(x0,x1,z0,z1,lat,high);return;}
            }
            const float lane=4;float hx=(x1-x0-lane)*.5f,hz=(z1-z0-lane)*.5f;
            for(int q=0;q<2;q++)for(int p=0;p<2;p++)
            {
                float a=x0+p*(hx+lane),n=z0+q*(hz+lane);if(!whole&&!Ground(a,a+hx,n,n+hz,out lat,out high))continue;
                Floor(a,a+hx,n,n+hz,high,Part.Yard,.05f);if(high>1.4f&&kind!=Kind.Flats)kind=Kind.Homes;
                Plot(kind,a,a+hx,n,n+hz,lat,wild);
            }
        }
        // Asphalt or paving as long as the land is flat; on a slope the houses stand between the trees.
        private static void Floor(float x0,float x1,float z0,float z1,float high,Part part,float over){if(high<1.4f)sheets.Add((x0,x1,z0,z1,Math.Max(high,Base)+.06f+over,part));}
        private static void Plot(Kind kind,float a,float c,float n,float f,float lat,bool wild)
        {
            bool city=SpatialCity.Seoul;float w=c-a,d=f-n;
            switch(kind)
            {
                case Kind.Shops:
                    // Two rows, back to back, wall to wall.
                    for(int row=0;row<2;row++)
                    {
                        float deep=dice.Range(13,15.5f),at=a;
                        while(at<c-1)
                        {
                            float wide=dice.Range(10,19);if(c-at-wide<9)wide=c-at;if(wide>24)wide*=.5f;bool last=at+wide>c-.1f;
                            int shops=1<<(row==0?2:3)|(at<a+.1f?1:0)|(last?2:0),floors=city?(lat<125?3+dice.Index(8):2+dice.Index(6)):2+dice.Index(lat<125?6:4);
                            House(at,at+wide-.25f,row==0?n:f-deep,row==0?n+deep:f,floors,Any(dice.Next()<.5f),shops,0);at+=wide;
                        }
                    }
                    break;
                case Kind.Offices:
                    double busy=Busy((a+c)*.5,(n+f)*.5);float e=dice.Range(1,5),g=dice.Range(1,4);
                    int storeys=busy>.42?(city?14:8)+dice.Index(city?18:9)+(int)(busy*busy*(city?30:8)):(city?7:5)+dice.Index(8);
                    if(storeys>=14)Tower(a+e,c-e,n+g,f-g,storeys,15,dice.Index(3));else House(a+e,c-e,n+g,f-g,storeys,Any(true),15,0);
                    break;
                case Kind.Flats:
                    // One tall house by itself where there is no room for an estate.
                    {var h=House(a+w*.5f-11,a+w*.5f+11,n+d*.5f-10,n+d*.5f+10,(city?19:12)+dice.Index(9),Style.Apartment,0,0);h.Seed=h.Seed/5*5;Cap(h);Greenery(a,c,n+1.5f,lat);}
                    break;
                default:
                    const float gap=2.2f;int across=wild?2:3;float hw=(w-gap*(across-1))/across,hd=(d-5)*.5f;
                    for(int q=0;q<2;q++)for(int p=0;p<across;p++)
                    {
                        if(dice.Next()<(wild?.35f:.05f))continue;float x=a+p*(hw+gap),z=n+q*(hd+5),i=dice.Range(0,wild?3:1.3f);bool cottage=dice.Next()<(wild?.8f:city?.10f:.32f);
                        var h=House(x+i,x+hw,z+(q==0?i:0),z+hd-(q==0?0:i),cottage?1+dice.Index(2):city?3+dice.Index(3):2+dice.Index(3),dice.Next()<.6f?Style.Brick:Style.Tile,0,0);h.Shape=cottage?Shape.Cottage:Shape.Villa;h.Door=q==0?2:3;
                    }
                    if(wild)Greenery(a,c,f+1,lat);
                    break;
            }
        }
        // Slabs of one height and one colour in two rows, with the number on the narrow sides and trees between them.
        private static void Estate(float x0,float x1,float z0,float z1,float lat,float high)
        {
            if(high<1.4f)sheets.Add((x0,x1,z0,z1,Math.Max(high,Base)+.11f,Part.Grass));
            bool city=SpatialCity.Seoul;const float deep=13;int floors=(city?16:12)+dice.Index(city?17:9),tone=dice.Index(2)==0?0:3,number=101+dice.Index(7);var accent=new[]{Part.RoofRed,Part.RoofGreen,Part.RoofTile,Part.Panel}[dice.Index(4)];
            for(int q=0;q<2;q++)
            {
                float n=z0+(z1-z0)*(q==0?.24f:.76f)-deep*.5f,at=x0+dice.Range(0,6);bool one=dice.Next()<.4f;
                for(int p=0;p<(one?1:2);p++)
                {
                    float length=one?dice.Range(56,68):dice.Range(30,35);var h=House(at,at+length,n,n+deep,floors+dice.Index(3),Style.Apartment,0,0);h.Seed=h.Seed/5*5+tone;Cap(h);at+=length+dice.Range(8,11);
                    foreach(int s in new[]{-1,1})
                    {
                        float wall=s<0?h.X0-.1f:h.X1+.1f;bits.Add((new Vector3(wall,(Base+h.Top)*.5f,n+deep*.5f),new Vector3(.3f,h.Top-Base,deep+.1f),Part.Wall));
                        float x=wall+s*.12f;bits.Add((new Vector3(x,h.Top-2.2f,n+deep*.5f),new Vector3(.2f,4.4f,deep+.2f),accent));
                        if(lat>300)continue;float y=h.Top-13;Figures(number.ToString(),4.2f,.82f,(u,v,g,t)=>bits.Add((new Vector3(x+s*.06f,y+v,n+deep*.5f+s*u),new Vector3(.08f,t,g),Part.Dark)));
                    }
                    number++;
                }
            }
            foreach(float z in new[]{z0+1.5f,(z0+z1)*.5f,z1-1.5f})Greenery(x0+2,x1-2,z,lat);
        }
        // What stands on the roof of a slab: the houses of the lifts under a light frame.
        private static void Cap(Building h)
        {
            float y=h.Top-Base,l=h.X1-h.X0,z=(h.Z0+h.Z1)*.5f;int n=l>45?3:2;
            for(int k=0;k<n;k++){float x=h.X0+l*(k+.5f)/n;Box(x-3,x+3,y,y+4.2f,z-3,z+3,Part.Wall);Box(x-4.2f,x+4.2f,y+4.2f,y+4.6f,z-4,z+4,Part.Trim);}
        }
        private static void Playground(float x0,float x1,float z0,float z1,float lat,float high)
        {
            if(high<1.4f){sheets.Add((x0,x1,z0,z1,Math.Max(high,Base)+.11f,Part.Grass));sheets.Add((x0+12,x1-12,z0+8,z1-24,Math.Max(high,Base)+.15f,Part.Sand));}
            House(x0+10,x1-10,z1-18,z1-6,4,Style.Tile,0,0);Greenery(x0,x1,z0+3,lat);Greenery(x0,x1,z1-2,lat);
        }
        // Trees that one could count near the road, further away only their picture.
        private static void Greenery(float x0,float x1,float z,float lat)
        {
            if(lat<150&&planted<240){for(float x=x0+3;x<x1-2;x+=dice.Range(9,14)){Plant(x,z,dice.Range(6,9.5f),false);planted++;}return;}
            float y=Hill((x0+x1)*.5f,z)-.6f;rows.Add((new Vector3(x0,y,z),new Vector3(x1,y,z+dice.Range(-1,1)),dice.Range(6.5f,9),dice.Next()));
        }
        private static void DrawBeyond(Func<Part,float,float,MapBuilder> on)
        {foreach(var r in rows)on(Part.TreeLine,(r.A.x+r.B.x)*.5f,(r.A.z+r.B.z)*.5f).Card(r.A,r.B,r.High,r.High,r.U,r.U+(r.B.x-r.A.x)/60);}
        // The ground floor of a house that nobody comes close to: pictures of lit shops with their signs over them.
        private static void FarShops(Building h,int side,float plane,float a0,float a1,float upper,Func<Part,MapBuilder> B)
        {
            var dice=new Dice(h.Seed*7+side*13+5);int count=Math.Max(1,(int)Math.Round((a1-a0)/dice.Range(4.4f,6.4f)));float w=(a1-a0)/count,s=side%2==0?-1:1;
            B(Part.Dark).Wall(side,plane,a0,a1,-6,upper,a0,a1,0,1);B(Part.Trim).Ledge(side,plane,a0,a1,upper-.16f,upper+.12f,0,.25f);
            for(int k=0;k<count;k++)
            {
                float l=a0+k*w+.22f,r=l+w-.44f;int sign=dice.Index(ShopKinds-Lobbies),fit=fits[sign];const float cell=.2f;float cu=fit%5*cell,cv=1-(fit/5+1)*cell;
                B(Part.Shop).Picture(side,plane+s*.08f,l,r,Base+.12f,Base+2.95f,cu+.002f,cu+cell-.002f,cv+.010f,cv+cell*.852f);
                B(Part.Trim).Wall(side,plane+s*.1f,(l+r)*.5f-.04f,(l+r)*.5f+.04f,Base+.12f,Base+2.95f,0,.1f,0,1);
                float wide=Math.Min(r-l,5),high=wide/6.5f,mid=(l+r)*.5f,y=Base+3.12f;
                int half=SignRows*2;float du=1f/SignCols,u=SignCols==4?(sign%2+(sign<half?0:2))*du:sign%2*du,v=1-(sign%half/2+1)/(float)SignRows,dv=1f/SignRows;B(Part.Sign).Picture(side,plane+s*.14f,mid-wide*.5f,mid+wide*.5f,y,y+high,u+du*.004f,u+du*.996f,v+dv*.03f,v+dv*.97f);
                // Boards that stand out over the pavement, and long ones flat on the wall.
                float bw=dice.Range(.8f,1.15f),by=upper+.5f;int stack=dice.Index(Math.Min(4,h.Floors+1));
                for(int q=0;q<stack&&by+bw*2<h.Top;q++)
                {
                    int kind=dice.Index(BannerKinds);float bu=kind%8/8f,bv=1-(kind/8+1)/4f,at=a0+k*w+.1f;
                    if(dice.Next()<.35f)B(Part.Banner).Picture(side,plane+s*.12f,at+.3f,at+.3f+bw,by,by+bw*2,bu+.0015f,bu+.1235f,bv+.002f,bv+.248f);
                    else foreach(int f in new[]{0,1}){float p0=plane+s*.2f,p1=plane+s*(.2f+bw);B(Part.Banner).Picture(side<2?2+f:f,at+(f==0?-.08f:.08f),Math.Min(p0,p1),Math.Max(p0,p1),by,by+bw*2,bu+.0015f,bu+.1235f,bv+.002f,bv+.248f);}
                    by+=bw*2+dice.Range(.1f,.7f);
                }
            }
        }
    }
}
