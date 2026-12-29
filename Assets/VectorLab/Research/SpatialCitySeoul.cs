using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What stands in Seoul: towers along the boulevards, tall flats in estates, quarters of small
    // houses with shops behind them, and a skyline with a tower on a hill in the north.
    public static partial class SpatialCityScenery
    {
        internal static void Forget(){buildings=null;guests.Clear();rooms.Clear();screens.Clear();}

        // False for what looks the same as in the other town.
        private static bool BuildSeoul(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            switch(b.Use)
            {
                case SpatialCity.District.Towers:Towers(b,x0,x1,z0,z1);return true;
                case SpatialCity.District.Estate:TallFlats(b.Id,x0,x1,z0,z1);return true;
                case SpatialCity.District.Homes:Villas(x0,x1,z0,z1);return true;
                case SpatialCity.District.Centre:Quarter(b,x0,x1,z0,z1);return true;
                case SpatialCity.District.Landmark:Landmark(b,x0,x1,z0,z1);return true;
            }
            return false;
        }
        private static bool Wide(SpatialCity.Road road)=>SpatialCity.Lanes(road)>2;
        // A box by its height above the pavement that nobody can run into.
        private static void Box(float x0,float x1,float y0,float y1,float z0,float z1,Part part)=>
            bits.Add((new Vector3((x0+x1)*.5f,Base+(y0+y1)*.5f,(z0+z1)*.5f),new Vector3(Math.Abs(x1-x0),y1-y0,Math.Abs(z1-z0)),part));

        // ---- towers ----

        internal const float Plaza=6;
        private static bool Grand(SpatialCity.Road road)=>road==SpatialCity.Road.Boulevard;
        private static void Towers(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            sheets.Add((x0,x1,z0,z1,Base+.004f,Part.Pavement));
            int nx=Math.Max(1,(int)Math.Round((x1-x0)/38)),nz=Math.Max(1,(int)Math.Round((z1-z0)/42));const float gap=6;
            bool west=Grand(SpatialCity.KindX(b.I0)),east=Grand(SpatialCity.KindX(b.I1)),south=Grand(SpatialCity.KindZ(b.J0)),north=Grand(SpatialCity.KindZ(b.J1));
            float w=(x1-x0-gap*(nx-1))/nx,d=(z1-z0-gap*(nz-1))/nz;
            for(int q=0;q<nz;q++)for(int p=0;p<nx;p++)
            {
                float a=x0+p*(w+gap),c=a+w,n=z0+q*(d+gap),f=n+d;int street=(p==0?1:0)|(p==nx-1?2:0)|(q==0?4:0)|(q==nz-1?8:0);
                bool l=west&&p==0,r=east&&p==nx-1,s=south&&q==0,t=north&&q==nz-1,first=l||r||s||t,corner=(l||r)&&(s||t);
                // An open place in front of the towers at a boulevard, with trees on it.
                if(l){Trees(true,a+Plaza*.5f,n,f);a+=Plaza;}if(r){Trees(true,c-Plaza*.5f,n,f);c-=Plaza;}
                if(s){Trees(false,n+Plaza*.5f,a,c);n+=Plaza;}if(t){Trees(false,f-Plaza*.5f,a,c);f-=Plaza;}
                // The tallest of all stands at the middle crossing.
                bool tallest=corner&&l&&t&&b.I0==SpatialCity.AvenueX;
                Tower(a,c,n,f,tallest?74:corner?44+dice.Index(12):first?22+dice.Index(17):11+dice.Index(12),street,tallest?2:dice.Index(3));
            }
            for(int p=1;p<nx;p++)for(float z=z0+8;z<z1-7;z+=10)Planter(x0+p*(w+gap)-gap*.5f,z,false);
            // Ways down to the underground at the crossing of the boulevards.
            foreach(var e in SpatialCityEntrances.All)if(e.X>x0&&e.X<x1&&e.Z>z0&&e.Z<z1)Subway(e);
            void Trees(bool alongZ,float at,float from,float to)
            {
                bool under=(west||east)&&(south||north);
                for(float v=from+7;v<to-6;v+=9)
                {
                    float x=alongZ?at:v,z=alongZ?v:at;
                    // The corner with the stairs stays free.
                    if(under&&(west?x<x0+Plaza+20:x>x1-Plaza-20)&&(south?z<z0+Plaza+20:z>z1-Plaza-20))continue;Planter(x,z,!alongZ);
                }
            }
        }
        // Kind 0 stands on a low base with shops, 1 goes up straight from the street, 2 gets narrower in steps.
        private static void Tower(float a,float c,float n,float f,int floors,int street,int kind)
        {
            float t=dice.Next();var style=kind==2||t<.6f?Style.Glass:t<.86f?Style.Office:Style.Tile;float w=c-a,d=f-n;
            Building House_(float inset,int high,int shops){var h=House(a+inset,c-inset,n+inset,f-inset,high,style,shops,0);h.Shape=Shape.Tower;return h;}
            Building top;
            if(kind==0)
            {
                House(a,c,n,f,1+dice.Index(3),dice.Next()<.6f?Style.Office:Style.Tile,street,0);float inset=Math.Min(w,d)*dice.Range(.09f,.16f);
                top=House_(inset,floors,0);if(dice.Next()<.6f)Fins(top,14);
            }
            else if(kind==1){top=House_(0,floors,street);if(style!=Style.Glass||dice.Next()<.4f)Fins(top,8);}
            else
            {
                float step=Math.Min(w,d)*(floors>60?.085f:.1f);House_(0,Math.Max(4,(int)(floors*.45f)),street);House_(step,(int)(floors*.72f),0);
                if(floors>60)House_(step*2,(int)(floors*.88f),0);top=House_(step*(floors>60?3:2),floors,0);
            }
            Crown(top,floors);
        }
        // Slender ribs from above the base to over the roof.
        private static void Fins(Building h,float from)
        {
            float top=h.Top-Base+1.6f;var part=h.Style==Style.Glass?Part.Metal:Part.Trim;
            foreach(int side in new[]{0,1,2,3})
            {
                float a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1;int count=Math.Max(2,(int)Math.Round((a1-a0)/6.4f));
                for(int k=0;k<=count;k++)
                {
                    float at=a0+(a1-a0)*k/count,plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,o=side%2==0?-.42f:.42f;
                    if(side<2)Box(Math.Min(plane,plane+o),Math.Max(plane,plane+o),from,top,at-.16f,at+.16f,part);else Box(at-.16f,at+.16f,from,top,Math.Min(plane,plane+o),Math.Max(plane,plane+o),part);
                }
            }
        }
        // A screen around the machines on the roof, and on the tall ones a mast with red lamps.
        private static void Crown(Building h,int floors)
        {
            float y=h.Top-Base,high=floors>60?16:floors>30?dice.Range(5,9):dice.Range(3,5),e=.5f;var part=h.Style!=Style.Glass?Part.Trim:floors%3==0?Part.Dark:Part.Metal;
            Box(h.X0+e,h.X1-e,y,y+high,h.Z0+e,h.Z0+e+.3f,part);Box(h.X0+e,h.X1-e,y,y+high,h.Z1-e-.3f,h.Z1-e,part);
            Box(h.X0+e,h.X0+e+.3f,y,y+high,h.Z0+e+.3f,h.Z1-e-.3f,part);Box(h.X1-e-.3f,h.X1-e,y,y+high,h.Z0+e+.3f,h.Z1-e-.3f,part);
            // A bright line along its upper edge.
            foreach(float z in new[]{h.Z0+e-.06f,h.Z1-e+.06f})Box(h.X0+e,h.X1-e,y+high-.35f,y+high-.1f,z-.05f,z+.05f,Part.Lamp);
            foreach(float x in new[]{h.X0+e-.06f,h.X1-e+.06f})Box(x-.05f,x+.05f,y+high-.35f,y+high-.1f,h.Z0+e,h.Z1-e,Part.Lamp);
            if(floors<30)return;
            var foot=new Vector3((h.X0+h.X1)*.5f,h.Top,(h.Z0+h.Z1)*.5f);float mast=high+(floors>60?38:12);bars.Add((foot,foot+Vector3.up*mast,floors>60?.9f:.3f,.12f,Part.Metal,8));
            foreach(float k in new[]{.55f,1})bits.Add((foot+Vector3.up*mast*k,Vector3.one*(floors>60?1.3f:.6f),Part.Red));
        }
        // Stairs that go down under a glass roof, open towards "way", with the number of the exit.
        private static void Subway(SpatialCityEntrances.Entrance e)
        {
            float x=e.X,z=e.Z;bool alongZ=e.AlongZ;int way=e.Way,number=e.Number;var look_=Fronts[MetroLine.Stop(e.Station)%Fronts.Length];const float half=1.7f,length=3.6f;
            void Piece(float s0,float s1,float y0,float y1,float a0,float a1,Part part,bool solid=false)
            {
                float b0=Math.Min(way*a0,way*a1),b1=Math.Max(way*a0,way*a1);
                if(alongZ)Slab(x+s0,x+s1,y0,y1,z+b0,z+b1,part,solid);else Slab(x+b0,x+b1,y0,y1,z+s0,z+s1,part,solid);
            }
            foreach(float s in new[]{-half,half-.14f}){Piece(s,s+.14f,0,1.05f,-length,length,look_.Wall,true);Piece(s+.04f,s+.10f,1.05f,2.5f,-length,length,Part.ShopGlass);}
            Piece(-half,half,0,2.5f,-length-.14f,-length,look_.Wall,true);Canopy(Piece,look_,half,length);
            for(float a=-length;a<=length+.1f;a+=length)foreach(float s in new[]{-half,half-.14f})Piece(s,s+.14f,1.05f,2.6f,a-.07f,a+.07f,look_.Frame);
            // Real steps go down here; posts keep the cars out, and a board over the front carries the name of the station.
            foreach(float s in new[]{-.52f,.52f}){Piece(s-.06f,s+.06f,0,.86f,length-.16f,length-.04f,Part.Metal,true);Piece(s-.063f,s+.063f,.68f,.76f,length-.163f,length-.037f,Part.LineYellow);}
            Piece(-1.3f,1.3f,2.74f,3.20f,length+.66f,length+.78f,Part.Panel);
            // Light along the roof, a grating and rough tiles before the steps, a plan of the lines and posters on the back.
            foreach(float s in new[]{-half+.15f,half-.21f})Piece(s,s+.06f,2.34f,2.40f,-length+.2f,length-.2f,Part.Lamp);Piece(-half+.2f,half-.2f,.0f,.014f,length+.03f,length+.24f,Part.Metal);Piece(-.60f,.60f,.0f,.012f,length+.30f,length+.90f,Part.Tactile);
            {int back=alongZ?way>0?2:3:way>0?0:1;var o=alongZ?new Vector3(x,Base,z-way*(length+.14f)):new Vector3(x-way*(length+.14f),Base,z);Work(x,z,true,on=>{var f=new Face(on,o,back);f.Box(Part.Metal,-1.45f,1.45f,.55f,2.32f,0,.04f);f.Picture(Part.Boards,new Patch(1536,512,512,768),-1.38f,-.32f,.62f,2.25f,.045f);f.Picture(Part.Boards,PosterPatch(number&3),-.24f,.54f,.85f,2.02f,.045f);f.Picture(Part.Boards,PosterPatch(number+1&3),.60f,1.38f,.85f,2.02f,.045f);});}
            var post=alongZ?new Vector3(x+half+.1f,Base,z+way*(length+.9f)):new Vector3(x+way*(length+.9f),Base,z+half+.1f);
            bars.Add((post,post+Vector3.up*3.5f,.05f,.05f,Part.Metal,8));poles.Add(new StaticBoxContact(post+new Vector3(-.06f,-.5f,-.06f),post+new Vector3(.06f,3.5f,.06f)));
            foreach(int s in new[]{-1,1}){var look=alongZ?new Vector3(0,0,s):new Vector3(s,0,0);if(s>0)bits.Add((post+Vector3.up*3.25f,alongZ?new Vector3(.95f,.95f,.1f):new Vector3(.1f,.95f,.95f),Part.LineYellow));Digits(number.ToString(),post+Vector3.up*3.25f+look*.055f,Vector3.Cross(look,Vector3.up),.6f);}
        }

        // ---- quarters ----

        // Shops and offices of four to nine storeys, taller along the wide roads, with more houses in the yard behind them.
        private static void Quarter(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            void Side(bool alongZ,float from,float to,float near,float far,int front,SpatialCity.Road road,int first,int last)=>Row(alongZ,from,to,near,far,front,Wide(road)?9:4,Wide(road)?9:5,Wide(road)?27:21,first,last);
            Side(true,z0,z1,x0,x0+Depth,0,SpatialCity.KindX(b.I0),2,3);Side(true,z0,z1,x1,x1-Depth,1,SpatialCity.KindX(b.I1),2,3);
            Side(false,x0+Depth+.5f,x1-Depth-.5f,z0,z0+Depth,2,SpatialCity.KindZ(b.J0),-1,-1);Side(false,x0+Depth+.5f,x1-Depth-.5f,z1,z1-Depth,3,SpatialCity.KindZ(b.J1),-1,-1);
            float a=x0+Depth+5,c=x1-Depth-5,n=z0+Depth+5,f=z1-Depth-5;if(c-a<22||f-n<14)return;
            int across=c-a>36?2:1,deep=f-n>32?2:1;float w=(c-a-4*(across-1))/across,d=(f-n-4*(deep-1))/deep;
            for(int q=0;q<deep;q++)for(int p=0;p<across;p++)House(a+p*(w+4),a+p*(w+4)+w,n+q*(d+4),n+q*(d+4)+d,6+dice.Index(8),Any(false),0,0);
        }
        // Rows of small blocks of flats, back to back, with narrow ways between them.
        private static void Villas(float x0,float x1,float z0,float z1)
        {
            sheets.Add((x0,x1,z0,z1,Base+.004f,Part.Yard));const float way=5,back=1.2f;
            int pairs=Math.Max(1,(int)((z1-z0+way)/(23+back+way)));float deep=(z1-z0-way*(pairs-1)-back*pairs)/(2*pairs);
            for(int k=0;k<pairs;k++)for(int side=0;side<2;side++)
            {
                float n=z0+k*(2*deep+back+way)+side*(deep+back),at=x0;
                while(at<x1-1)
                {
                    float wide=dice.Range(11,15);if(x1-at-wide<10)wide=x1-at<20?x1-at:(x1-at)*.5f;
                    float inset=dice.Range(.8f,1.7f);var h=House(at+.6f,at+wide-.6f,side==0?n+inset:n,side==0?n+deep:n+deep-inset,3+dice.Index(3),dice.Next()<.62f?Style.Brick:Style.Tile,0,0);
                    h.Shape=Shape.Villa;h.Door=side==0?2:3;Pot(at+1.4f,side==0?n+.45f:n+deep-.45f);if(dice.Next()<.5f)Pot(at+wide-1.4f,side==0?n+.45f:n+deep-.45f);at+=wide;
                }
            }
        }
        // An estate of tall slabs among trees, each with its number on the narrow side.
        private static void TallFlats(int estate,float x0,float x1,float z0,float z1)
        {
            const float deep=13.5f;int rows=Math.Max(1,(int)((z1-z0-8)/40)),across=Math.Max(1,(int)((x1-x0-8)/58));float step=(z1-z0)/rows,wide=(x1-x0)/across;int number=101+100*(estate%9);
            for(int q=0;q<rows;q++)for(int p=0;p<across;p++)
            {
                float length=Math.Min(wide-14,dice.Range(40,50)),a=x0+p*wide+(wide-length)*.5f+(q%2==0?-3:3),n=z0+q*step+(step-deep)*.5f;
                var h=House(a,a+length,n,n+deep,24+dice.Index(13),Style.Apartment,0,0);
                foreach(int s in new[]{-1,1})
                {
                    // The narrow sides have no windows, only the number of the house.
                    float wall=s<0?h.X0-.1f:h.X1+.1f;bits.Add((new Vector3(wall,(Base+h.Top)*.5f,n+deep*.5f),new Vector3(.3f,h.Top-Base,deep+.1f),Part.Wall));
                    float x=s<0?h.X0-.28f:h.X1+.28f,y=h.Top-9;
                    Figures(number.ToString(),4.2f,.82f,(u,v,g,t)=>bits.Add((new Vector3(x,y+v,n+deep*.5f+s*u),new Vector3(.08f,t,g),Part.Dark)));
                }
                number++;
            }
            for(int q=0;q<=rows;q++)
            {
                float z=q==0?z0+4:q==rows?z1-4:z0+q*step;if(q>0&&q<rows)sheets.Add((x0,x1,z-1.6f,z+1.6f,Base+.012f,Part.Cobbles));
                for(float x=x0+5;x<x1-4;x+=dice.Range(6,9))foreach(float s in q>0&&q<rows?new[]{-4f,4f}:new[]{0f})if(Room(x,z+s,4))Plant(x+dice.Range(-1,1),z+s,dice.Range(5.5f,9));
            }
        }

        // ---- around the city ----

        // The hill with the tower on it, straight ahead in the north, as seen from the start.
        private const float PeakX=(float)SpatialCityHill.PeakX,PeakZ=(float)SpatialCityHill.PeakZ,PeakHigh=(float)SpatialCityHill.PeakHigh;
        // How far the bare hill rises over the city.
        internal static double Slope(double x,double z)=>Math.Max(0,Lift(x,z,SpatialCity.RingAt(x,z,out _,out _,out _)));
        private static float SeoulHill(double x,double z,double lat)=>(float)(Base-.5+Math.Min(1,(lat-44)/30)*.6+(SpatialCityHill.Around(x,z)?SpatialCityHill.Rise(x,z):Lift(x,z,lat)));
        private static double Lift(double x,double z,double lat)
        {
            double Smooth(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
            double dx=(x-PeakX)/1.35,dz=z-PeakZ,near=Math.Exp(-(dx*dx+dz*dz)/(2*135*135));
            // Mountains at the edge of the land in the south and the north west.
            double far=Math.Max(Smooth((-z-760)/300),Smooth((-x-840)/330)*Smooth((z+100)/500)),wave=.72+.2*Math.Sin(x*.0083+z*.0051+1)+.12*Math.Sin(x*.021-z*.0157)+.06*Math.Sin(z*.043+x*.031);
            // Lower ones close the view on the other sides, behind the last houses.
            far=Math.Max(far,.40*Smooth((lat-410)/190));
            // The hill with the tower stands alone; a valley lies behind it.
            far*=Smooth((Math.Sqrt(dx*dx+dz*dz)-290)/200)*OuterLand.Wooded(x,z);
            return Smooth((lat-60)/140)*(PeakHigh*near*(.94+.06*wave)+165*far*wave);
        }
        private static void SeoulSurroundings()
        {
            const float walk=(float)SpatialCity.PavementWidth;double ring=SpatialCity.Half(SpatialCity.Road.Ring);
            float ox0=(float)SpatialCity.MinX-walk,ox1=(float)SpatialCity.MaxX+walk,oz0=(float)SpatialCity.MinZ-walk,oz1=(float)SpatialCity.MaxZ+walk;
            // Offices and shops on the outer side of the last streets, open where streets go on to the ring.
            void Edge(int side,float from,float to,float near,float far,int front)
            {
                var cuts=new List<float>();foreach(var g in SpatialCity.Gates)if(g.Side==side){cuts.Add((float)(g.At-g.Half)-walk);cuts.Add((float)(g.At+g.Half)+walk);}
                cuts.Sort();float at=from;int half=side%2==1?0:2;
                for(int k=0;k<=cuts.Count;k+=2){float end=k<cuts.Count?cuts[k]:to;Row(side%2==0,at,end,near,far,front,7,10,27,k==0?-2:half,k<cuts.Count?half+1:-2);if(k<cuts.Count)at=cuts[k+1];}
            }
            Edge(2,oz0-Depth,oz1+Depth,ox0,ox0-Depth,1);Edge(0,oz0-Depth,oz1+Depth,ox1,ox1+Depth,0);Edge(3,ox0+.5f,ox1-.5f,oz0,oz0-Depth,3);Edge(1,ox0+.5f,ox1-.5f,oz1,oz1+Depth,2);
            int first=houses.Count;
            // Flats between these and the ring wherever there is room.
            void Flats(float x,float z,float w,float d)
            {
                foreach(float a in new[]{x-w*.5f,x+w*.5f})foreach(float c in new[]{z-d*.5f,z+d*.5f})if(SpatialCity.RingAt(a,c,out _,out _,out _)>-ring-7||NearGate(a,c,16))return;
                House(x-w*.5f,x+w*.5f,z-d*.5f,z+d*.5f,24+dice.Index(12),Style.Apartment,0,0);
            }
            foreach(float x in new[]{ox0-Depth-34,ox1+Depth+34})for(float z=oz0+4;z<oz1;z+=44)Flats(x,z,38,13);
            foreach(float z in new[]{oz0-Depth-22,oz1+Depth+22})for(float x=ox0+20;x<ox1;x+=58)Flats(x,z,44,13);
            int count=0;for(int k=0;k<4200&&count<620;k++)
            {
                float s=dice.Next()*(float)SpatialCity.RingLength,across=-(float)ring-4-80*dice.Next()*dice.Next();SpatialCity.RingPoint(s,across,out double tx,out double tz,out _,out _);float x=(float)tx,z=(float)tz;
                if(x>ox0-Depth-4&&x<ox1+Depth+4&&z>oz0-Depth-4&&z<oz1+Depth+4||NearGate(x,z,7.5f)||SpatialCity.RingAt(x,z,out _,out _,out _)>-ring-3.4)continue;
                bool taken=false;for(int h=first;h<houses.Count&&!taken;h++){var b=houses[h];taken=x>b.X0-3.5f&&x<b.X1+3.5f&&z>b.Z0-3.5f&&z<b.Z1+3.5f;}
                if(taken||!Room(x,z,4.2f))continue;Plant(x,z,dice.Range(5.5f,10));count++;
            }
            // Outside: walls against the noise, a line of trees, and the city that goes on in all directions.
            screens.Clear();
            foreach(var part in new[]{(2490f,-60f,2490f,60f),(2490f,170f,2460f,360f),(1450f,490f,1280f,490f),(620f,490f,240f,490f),(-330f,490f,-480f,490f),(-650f,250f,-650f,170f),(-650f,40f,-650f,-260f)})
            {
                SpatialCity.RingAt(part.Item1,part.Item2,out double at0,out _,out _);SpatialCity.RingAt(part.Item3,part.Item4,out double at1,out _,out _);if(at1<at0)at1+=SpatialCity.RingLength;screens.Add((at0,at1));
            }
            for(int k=0;k<560;k++)
            {
                double s=dice.Next()*SpatialCity.RingLength,across=ring+(Screened(s)?6:4.5)+36*dice.Next();SpatialCity.RingPoint(s,across,out double x,out double z,out _,out _);
                if(SpatialCity.RingAt(x,z,out _,out _,out _)<across-.5||NearHill(x,z,9)||!Room((float)x,(float)z,3.6f))continue;Plant((float)x,(float)z,dice.Range(6,11),false);
            }
            Beyond(1098963533);
            HillRoad();Closed();
        }
    }
}
