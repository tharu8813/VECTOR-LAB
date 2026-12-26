using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What stands in each part of the town: shops, homes, offices, parks, a school,
    // and the green belt with the ring road around them.
    public static partial class SpatialCityScenery
    {
        private const float Depth=17;
        private static bool Busy(SpatialCity.Road road)=>road==SpatialCity.Road.Avenue||road==SpatialCity.Road.Bays;
        private static void Fill(SpatialCity.Block b){var since=new Before(true);Build(b);Stations(b,since);CarParks(b,since);Venues(b,since);}
        private static void Build(SpatialCity.Block b)
        {
            float walk=(float)b.Walk,x0=(float)b.X0+walk,x1=(float)b.X1-walk,z0=(float)b.Z0+walk,z1=(float)b.Z1-walk;
            if(SpatialCity.Seoul&&BuildSeoul(b,x0,x1,z0,z1))return;
            switch(b.Use)
            {
                case SpatialCity.District.Park:Park(b,x0,x1,z0,z1);break;
                case SpatialCity.District.Garden:Garden(x0,x1,z0,z1);break;
                case SpatialCity.District.Estate:
                    // Slab blocks of flats among trees.
                    for(int k=0;k<4;k++)
                    {
                        float z=z0+7+k*(z1-z0-14-13)/3f;int floors=14+dice.Index(5);
                        House(x0+8+(k%2)*6,x1-14+(k%2)*6,z,z+13,floors,Style.Apartment,0,0);
                        for(int t=0;t<5;t++)if(k<3)Plant(x0+6+t*(x1-x0-12)/4+dice.Range(-1,1),z+13+(z1-z0-79)/6f+dice.Range(-1,1),dice.Range(5,8));
                    }
                    break;
                case SpatialCity.District.School:School(x0,x1,z0,z1);break;
                case SpatialCity.District.Homes:Homes(b,x0,x1,z0,z1);break;
                case SpatialCity.District.Offices:Offices(b,x0,x1,z0,z1);break;
                default:
                    void Side(bool alongZ,float from,float to,float near,float far,int front,bool avenue,int first,int last)=>Row(alongZ,from,to,near,far,front,avenue?5:2,avenue?8:4,avenue?26:21,first,last);
                    Side(true,z0,z1,x0,x0+Depth,0,b.I0==SpatialCity.AvenueX,2,3);Side(true,z0,z1,x1,x1-Depth,1,b.I1==SpatialCity.AvenueX,2,3);
                    Side(false,x0+Depth+.5f,x1-Depth-.5f,z0,z0+Depth,2,b.J0==SpatialCity.AvenueZ,-1,-1);
                    Side(false,x0+Depth+.5f,x1-Depth-.5f,z1,z1-Depth,3,b.J1==SpatialCity.AvenueZ,-1,-1);
                    break;
            }
        }

        // ---- homes ----

        private static void Homes(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            const float deep=12.5f;
            bool left=Busy(SpatialCity.KindX(b.I0))||b.I0==3,right=Busy(SpatialCity.KindX(b.I1))||b.I1==3||b.I1==SpatialCity.HomesEnd,low=Busy(SpatialCity.KindZ(b.J0)),high=Busy(SpatialCity.KindZ(b.J1));
            // Small shops with flats above them along the wider streets.
            if(left)Row(true,z0,z1,x0,x0+deep,0,1,3,17,low?2:-2,high?3:-2);
            if(right)Row(true,z0,z1,x1,x1-deep,1,1,3,17,low?2:-2,high?3:-2);
            float a=x0+(left?deep+.6f:0),c=x1-(right?deep+.6f:0);
            if(low)Row(false,a,c,z0,z0+deep,2,2,3,17,left?-1:-2,right?-1:-2);else Plots(a,c,z0,1,2,!left,!right);
            if(high)Row(false,a,c,z1,z1-deep,3,2,3,17,left?-1:-2,right?-1:-2);else Plots(a,c,z1,-1,3,!left,!right);
            // Yards behind the houses, closed by a wall towards the lanes at both ends.
            float n=z0+15,f=z1-15,middle=(n+f)*.5f+dice.Range(-1.5f,1.5f);
            // A house that looks at the lane there where the yard is deep enough, with a gate beside it.
            float End(float wall,int into,int side)
            {
                float room=f-n;
                if(room<12){Slab(wall,wall+into*.2f,0,1.5f,n,f,Part.Wall,true);return wall+into*.2f;}
                float wide=Math.Min(room-4,dice.Range(11,14)),at=n+(dice.Next()<.5f?.6f:room-wide-.6f),deep=dice.Range(8.5f,10.5f);bool villa=dice.Next()<.6f;
                var h=House(Math.Min(wall+into*1.1f,wall+into*(1.1f+deep)),Math.Max(wall+into*1.1f,wall+into*(1.1f+deep)),at,at+wide,villa?2+dice.Index(3):1+dice.Index(2),dice.Next()<.6f?Style.Brick:Style.Tile,0,0);
                h.Shape=villa?Shape.Villa:Shape.Cottage;h.Door=side;Pot(wall+into*.55f,at+wide*.12f);Pot(wall+into*.55f,at+wide*.88f);
                foreach(var part in new[]{(n,at-.2f),(at+wide+.2f,f)})
                {
                    if(part.Item2-part.Item1<1)continue;float gate=part.Item2-part.Item1>4?part.Item1+.6f:part.Item2;
                    if(gate>part.Item1)Slab(wall,wall+into*.2f,0,1.4f,part.Item1,gate,Part.Wall,true);if(gate+3<part.Item2)Slab(wall,wall+into*.2f,0,1.4f,gate+3,part.Item2,Part.Wall,true);
                }
                return wall+into*(deep+1.6f);
            }
            float a1=left?a:End(a,1,0),c1=right?c:End(c,-1,1);
            Slab(a1,c1,0,1.5f,middle-.09f,middle+.09f,Part.Wall,true);
            for(float x=a1+3;x<c1-3;x+=dice.Range(5,9))
            {
                float z=middle+(dice.Next()<.5f?-1:1)*dice.Range(1.8f,Math.Max(2,(f-n)*.5f-1.5f));float t=dice.Next();
                if(t<.55f)Plant(x,z,dice.Range(3.6f,6));
                else if(t<.8f){Slab(x-1.4f,x+1.4f,0,2.2f,z-1,z+1,Part.Wall,true);sheets.Add((x-1.6f,x+1.6f,z-1.2f,z+1.2f,Base+2.24f,Part.RoofRed));}
                // A bed of vegetables.
                else sheets.Add((x-2,x+2,z-1.1f,z+1.1f,Base+.012f,Part.Grass));
            }
        }
        // Houses standing alone along a lane, "way" being the side of the yard.
        private static void Plots(float a,float c,float z,int way,int front,bool openLow,bool openHigh)
        {
            float at=a;
            while(at<c-1)
            {
                float width=dice.Range(10.5f,14.5f),left=c-at;if(left-width<9.5f)width=left>19?left*.5f:left;
                bool villa=dice.Next()<.55f;float inset=villa?dice.Range(1,1.7f):dice.Range(2.3f,3.3f),deep=villa?dice.Range(10.8f,12.4f):dice.Range(8.2f,10.2f),gap=villa?.65f:1;
                float n=z+way*inset,f=n+way*deep;var h=House(at+gap,at+width-gap,Math.Min(n,f),Math.Max(n,f),villa?3+dice.Index(2):1+dice.Index(2),dice.Next()<.62f?Style.Brick:Style.Tile,0,0);
                h.Shape=villa?Shape.Villa:Shape.Cottage;h.Door=front;
                float wall=z+way*.1f;
                if(!villa)
                {
                    // Garden wall with a gate wide enough for a car.
                    float gate=at+(dice.Next()<.5f?.8f:width-3.8f),high=dice.Range(1.2f,1.7f);
                    Slab(at,gate,0,high,wall,wall+way*.2f,Part.Wall,true);Slab(gate+3,at+width,0,high,wall,wall+way*.2f,Part.Wall,true);
                    foreach(float post in new[]{gate-.12f,gate+3.12f})Slab(post-.16f,post+.16f,0,high+.25f,wall-way*.04f,wall+way*.28f,Part.Trim,false);
                    if(dice.Next()<.7f)Plant(gate<at+3?at+width-1.6f:at+1.6f,z+way*1.5f,dice.Range(3,4.4f));
                }
                else
                {
                    // Plants in pots along the front.
                    for(int k=0;k<3;k++)Pot(at+gap+.6f+dice.Next()*(width-2*gap-1.2f),wall+way*.35f);
                }
                if(at>a+1)Slab(at-.08f,at+.08f,0,1.45f,z+way*.3f,z+way*14.6f,Part.Wall,true);
                else if(openLow)Slab(at,at+.16f,0,1.45f,z+way*(villa?3:.3f),z+way*15,Part.Wall,true);
                at+=width;if(at>=c-1&&openHigh)Slab(at-.16f,at,0,1.45f,z+way*(villa?3:.3f),z+way*15,Part.Wall,true);
            }
        }
        private static void Pot(float x,float z)
        {
            float r=dice.Range(.17f,.27f),high=dice.Range(.26f,.42f);var foot=new Vector3(x,Base,z);
            bars.Add((foot,foot+Vector3.up*high,r*.8f,r,dice.Next()<.6f?Part.RoofRed:Part.Curb,10));bushes.Add((foot+Vector3.up*(high+r*1.1f),r*1.7f));
        }
        // Clipped bushes in a row.
        private static void Hedge(float x0,float x1,float z)
        {for(float x=x0;x<=x1;x+=.75f)bushes.Add((new Vector3(x,Base+.42f,z),.52f));}
        // Door with a small roof, and balconies on the front of flats.
        private static void DrawDoor(Building h,Func<Part,float,float,MapBuilder> on)
        {
            float cx=(h.X0+h.X1)*.5f,cz=(h.Z0+h.Z1)*.5f;int side=h.Door;float plane=side==0?h.X0:side==1?h.X1:side==2?h.Z0:h.Z1,a0=side<2?h.Z0:h.X0,a1=side<2?h.Z1:h.X1,at=a0+(a1-a0)*(h.Seed%3==0?.28f:h.Seed%3==1?.5f:.72f);
            MapBuilder B(Part p)=>on(p,cx,cz);
            B(Part.Trim).Ledge(side,plane,at-.95f,at+.95f,0,Base+2.5f,0,.10f);B(Part.Dark).Ledge(side,plane,at-.7f,at+.7f,Base+.05f,Base+2.25f,.09f,.13f);
            B(Part.Trim).Ledge(side,plane,at-1.2f,at+1.2f,Base+2.5f,Base+2.66f,0,.95f);B(Part.Lamp).Ledge(side,plane,at-.14f,at+.14f,Base+2.47f,Base+2.5f,.3f,.55f);
            if(h.Shape!=Shape.Villa)return;
            int bays=Math.Max(2,(int)Math.Round((a1-a0)/BayWidth));float w=(a1-a0)/bays;int pick=h.Seed%2;
            for(int f=1;f<h.Floors;f++)for(int k=pick;k<bays;k+=2)
            {
                float l=a0+k*w+.12f,r=l+w-.24f,y=Base+f*FloorHeight;
                B(Part.Trim).Ledge(side,plane,l,r,y-.1f,y+.06f,0,.8f);B(Part.Wall).Ledge(side,plane,l,r,y+.06f,y+.30f,.72f,.8f);
                for(int bar=0;bar<=8;bar++){float p=l+.03f+(r-l-.06f)*bar/8;B(Part.Metal).Ledge(side,plane,p-.015f,p+.015f,y+.30f,y+1.05f,.745f,.775f,false);}
                B(Part.Metal).Ledge(side,plane,l,r,y+1.05f,y+1.1f,.73f,.79f);
            }
        }
        // A roof that slopes to all four sides.
        private static void Hip(MapBuilder b,float x0,float x1,float z0,float z1,float y,float rise)
        {
            float half=Math.Min(x1-x0,z1-z0)*.5f;bool wide=x1-x0>=z1-z0;float cx=(x0+x1)*.5f,cz=(z0+z1)*.5f;
            var a=wide?new Vector3(x0+half,y+rise,cz):new Vector3(cx,y+rise,z0+half);var c=wide?new Vector3(x1-half,y+rise,cz):new Vector3(cx,y+rise,z1-half);
            Vector3 p00=new Vector3(x0,y,z0),p10=new Vector3(x1,y,z0),p11=new Vector3(x1,y,z1),p01=new Vector3(x0,y,z1);
            // Pictures run up the slope in metres.
            void Side(Vector3 l,Vector3 r,Vector3 tr,Vector3 tl)
            {
                var along=(r-l).normalized;Vector3 U(Vector3 p){var d=p-l;float s=Vector3.Dot(d,along);return new Vector3(s,(d-along*s).magnitude,0);}
                b.Quad(l,r,tr,tl,(l+r)*.5f-new Vector3(cx,y,cz)+Vector3.up*3,U(l),U(r),U(tr),U(tl));
            }
            if(wide){Side(p00,p10,c,a);Side(p01,p11,c,a);Side(p00,p01,a,a);Side(p10,p11,c,c);}
            else{Side(p00,p01,c,a);Side(p10,p11,c,a);Side(p00,p10,a,a);Side(p01,p11,c,c);}
        }
        // Concrete poles with cables on one side of a lane, lamps on the other.
        private static void Cables(SpatialCity.Link l)
        {
            double half=SpatialCity.Half(l.Kind)+.4,length=l.End-l.Begin;int side=(l.A.Id+l.B.Id)%2==0?1:-1,n=Math.Max(1,(int)Math.Round(length/24));
            Vector3 At(double across,double along,float y)=>l.AlongZ?new Vector3((float)(l.At+across),y,(float)along):new Vector3((float)along,y,(float)(l.At+across));
            Vector3 last=default;var across=l.AlongZ?Vector3.right:Vector3.forward;
            for(int k=0;k<=n;k++)
            {
                var foot=At(side*half,l.Begin+length*k/n,Base);const float tall=8.6f;
                bars.Add((foot-Vector3.up*.3f,foot+Vector3.up*tall,.16f,.11f,Part.Curb,8));poles.Add(new StaticBoxContact(new Vector3(foot.x-.15f,-.5f,foot.z-.15f),new Vector3(foot.x+.15f,3,foot.z+.15f)));
                foreach(float y in new[]{tall-.35f,tall-1.1f})bars.Add((foot+Vector3.up*y-across*.75f,foot+Vector3.up*y+across*.75f,.045f,.045f,Part.Metal,6));
                if(k%3==1)bars.Add((foot+Vector3.up*(tall-2.6f)+across*(side*.36f),foot+Vector3.up*(tall-1.75f)+across*(side*.36f),.24f,.24f,Part.Metal,10));
                if(k>0)
                {
                    foreach(float a in new[]{-.68f,0,.68f})Cable(last+Vector3.up*(tall-.28f)+across*a,foot+Vector3.up*(tall-.28f)+across*a,.38f);
                    foreach(float a in new[]{-.6f,.6f})Cable(last+Vector3.up*(tall-1.03f)+across*a,foot+Vector3.up*(tall-1.03f)+across*a,.55f);
                    Cable(last+Vector3.up*(tall-1.9f),foot+Vector3.up*(tall-1.9f),.7f);
                }
                // One to a house on either side.
                foreach(int s in new[]{-1,1})if(k<n)
                {
                    var middle=At(side*half,l.Begin+length*(k+.5)/n,0);var there=At(s*(half+3.6),l.Begin+length*(k+.25+.5*dice.Next())/n,Base+4.7f);
                    foreach(var h in houses)if(there.x>h.X0-3&&there.x<h.X1+3&&there.z>h.Z0-3&&there.z<h.Z1+3)
                    {
                        there.y=Math.Min(h.Top-.4f,Base+6.2f);there.x=Math.Max(h.X0-.02f,Math.Min(h.X1+.02f,there.x));there.z=Math.Max(h.Z0-.02f,Math.Min(h.Z1+.02f,there.z));
                        Cable(foot+Vector3.up*(tall-1.1f),there,.45f);break;
                    }
                }
                last=foot;
            }
            int lamps=Math.Max(1,(int)Math.Round(length/26));
            for(int k=0;k<lamps;k++)Lamp(At(-side*half,l.Begin+length*(k+.5)/lamps,Base),across*side,5.4f,1.1f);
        }
        private static void Cable(Vector3 a,Vector3 b,float sag)
        {
            const int n=5;var last=a;
            for(int k=1;k<=n;k++){float t=k/(float)n;var p=a+(b-a)*t-Vector3.up*(sag*4*t*(1-t));bars.Add((last,p,.013f,.013f,Part.Cable,3));last=p;}
        }

        // ---- offices ----

        private static void Offices(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            sheets.Add((x0,x1,z0,z1,Base+.004f,Part.Pavement));
            float mx=x0+(x1-x0)*dice.Range(.42f,.58f),mz=z0+(z1-z0)*dice.Range(.42f,.58f);const float lane=6.5f,set=2.6f;int open=dice.Index(7),kind=dice.Index(3);
            for(int k=0;k<4;k++)
            {
                float a=k%2==0?x0+set:mx+lane,c=k%2==0?mx-lane:x1-set,n=k<2?z0+set:mz+lane,f=k<2?mz-lane:z1-set;int street=(k%2==0?1:2)|(k<2?4:8);
                bool station=b.I0==SpatialCityStation.Column&&b.J0==SpatialCityStation.Row&&k==1;int built=houses.Count;
                if(k==open){if(station)throw new InvalidOperationException("The petrol station needs this place");Court(a,c,n,f);continue;}
                float t=dice.Next();bool avenue=b.J0==SpatialCity.AvenueZ&&k<2||b.J1==SpatialCity.AvenueZ&&k>1;
                if(t<.62f||avenue)
                {
                    // A tower over a low base with shops.
                    House(a,c,n,f,1+dice.Index(2),dice.Next()<.6f?Style.Office:Style.Tile,street,0);
                    float w=(c-a)*dice.Range(.10f,.2f),d=(f-n)*dice.Range(.10f,.2f);
                    var tower=House(a+w,c-w,n+d,f-d,(avenue?14:9)+dice.Index(12),(k+kind)%3==0?Style.Office:(k+kind)%3==1?Style.Glass:Style.Tile,0,0);tower.Shape=Shape.Tower;
                }
                else if(t<.84f)
                {
                    // Two slabs with a gap between them.
                    float cut=a+(c-a)*dice.Range(.44f,.56f);House(a,cut-1.8f,n,f,4+dice.Index(5),Any(true),street&~2,0);House(cut+1.8f,c,n+(k<2?0:3),f-(k<2?3:0),4+dice.Index(5),Any(true),street&~1,0);
                }
                else House(a,c,n,f,6+dice.Index(4),Any(true),street,0);
                // In place of the houses that would stand here, so that the rest of the town stays as it is.
                if(station){houses.RemoveRange(built,houses.Count-built);Station(SpatialCityStation.Sites[0]);}
            }
            // Trees and benches along the paths that cross inside.
            for(float x=x0+9;x<x1-8;x+=11)if(Math.Abs(x-mx)>5)foreach(float s in new[]{-1f,1f})Planter(x,mz+s*3.6f,true);
            for(float z=z0+9;z<z1-8;z+=11)if(Math.Abs(z-mz)>5)foreach(float s in new[]{-1f,1f})Planter(mx+s*3.6f,z,false);
            Pool(mx,mz,2.6f);
        }
        private static void Planter(float x,float z,bool alongX)
        {
            float hx=alongX?1.9f:.8f,hz=alongX?.8f:1.9f;Slab(x-hx,x+hx,0,.45f,z-hz,z+hz,Part.Curb,true);sheets.Add((x-hx+.12f,x+hx-.12f,z-hz+.12f,z+hz-.12f,Base+.46f,Part.Grass));
            var t=new Tree(new Vector3(x,Base+.4f,z),dice.Range(4,5.6f));trees.Add(t);foreach(float s in new[]{-1.25f,1.25f})bushes.Add((new Vector3(x+(alongX?s:0),Base+.75f,z+(alongX?0:s)),.5f));
        }
        // Lawn with trees between the towers.
        private static void Court(float a,float c,float n,float f)
        {
            PathLamps(true,(n+f)*.5f,a,c,1.8f);
            sheets.Add((a,c,n,f,Base+.012f,Part.Grass));float mx=(a+c)*.5f,mz=(n+f)*.5f;
            sheets.Add((mx-1.4f,mx+1.4f,n,f,Base+.02f,Part.Pavement));sheets.Add((a,c,mz-1.4f,mz+1.4f,Base+.02f,Part.Pavement));
            for(float x=a+4;x<c-3;x+=7)for(float z=n+4;z<f-3;z+=7)if(Math.Abs(x-mx)>2.6f&&Math.Abs(z-mz)>2.6f&&dice.Next()<.75f)Plant(x+dice.Range(-1.4f,1.4f),z+dice.Range(-1.4f,1.4f),dice.Range(5,8.5f));
            foreach(float s in new[]{-1f,1f}){Bench(mx+s*2,n+5,s);Bench(mx+s*2,f-5,s);}
            foreach(float z in new[]{n+.6f,f-.6f}){Hedge(a+.6f,mx-2.2f,z);Hedge(mx+2.2f,c-.6f,z);}
        }
        private static void Pool(float x,float z,float r)
        {
            pools.Add((x,z,r));int n=Math.Max(8,(int)(r*2.2f));float half=(float)(Math.PI*r/n)*.8f+.15f;
            for(int k=0;k<n;k++){double t=2*Math.PI*k/n;float px=x+(r-.2f)*(float)Math.Cos(t),pz=z+(r-.2f)*(float)Math.Sin(t);poles.Add(new StaticBoxContact(new Vector3(px-half,-.5f,pz-half),new Vector3(px+half,Base+.5f,pz+half)));}
        }

        // ---- green places ----

        private static bool Room(float x,float z,float gap)
        {foreach(var t in trees){float dx=t.Foot.x-x,dz=t.Foot.z-z;if(dx*dx+dz*dz<gap*gap)return false;}return true;}
        private static void Park(SpatialCity.Block b,float x0,float x1,float z0,float z1)
        {
            float mx=(x0+x1)*.5f,mz=(z0+z1)*.5f,y=Base+.01f;bool large=x1-x0>150;
            // Two paths that cross, and a pond in one half of the large one.
            sheets.Add((mx-2.4f,mx+2.4f,z0,z1,y,Part.Cobbles));sheets.Add((x0,x1,mz-2.2f,mz+2.2f,y,Part.Cobbles));
            Pool(mx,mz,4.2f);float px=x0+(x1-x0)*.24f,pz=z0+(z1-z0)*.72f,pr=large?16:0;
            if(large)
            {
                Pool(px,pz,pr);Pavilion(px+pr+7,pz,3.2f);sheets.Add((px+pr+1,px+pr+13,pz-5,pz+5,y,Part.Cobbles));
                // A field to play on, and a second path.
                sheets.Add((mx+16,x1-14,z0+10,mz-9,y,Part.Sand));Goal(mx+17.5f,(z0+10+mz-9)*.5f,1);Goal(x1-15.5f,(z0+10+mz-9)*.5f,-1);
                sheets.Add((mx+(x1-mx)*.5f-1.5f,mx+(x1-mx)*.5f+1.5f,mz,z1,y,Part.Cobbles));
            }
            for(int k=0;k<(large?230:46);k++)
            {
                float x=dice.Range(x0+1,x1-1),z=dice.Range(z0+1,z1-1);
                if(Math.Abs(x-mx)<3||Math.Abs(z-mz)<3||(x-mx)*(x-mx)+(z-mz)*(z-mz)<130)continue;
                if(large&&((x-px)*(x-px)+(z-pz)*(z-pz)<(pr+3)*(pr+3)||x>px+pr&&x<px+pr+14&&Math.Abs(z-pz)<6||x>mx+14&&x<x1-12&&z>z0+8&&z<mz-7||Math.Abs(x-mx-(x1-mx)*.5f)<2.6f&&z>mz))continue;
                if(Room(x,z,large?5:4))Plant(x,z,dice.Range(6,large?12:10));
            }
            foreach(float z in new[]{z0+.6f,z1-.6f}){Hedge(x0+3,mx-3.4f,z);Hedge(mx+3.4f,x1-3,z);}
            foreach(int side in new[]{0,1}){PathLamps(true,mz,side==0?x0:mx+7,side==0?mx-7:x1,2.7f);PathLamps(false,mx,side==0?z0:mz+7,side==0?mz-7:z1,2.9f);}
            for(int k=0;k<4;k++)foreach(float s in new[]{-1f,1f})Bench(mx+s*3.4f,z0+9+k*(z1-z0-18)/3,s);
            if(large)for(int k=0;k<9;k++)foreach(float s in new[]{-1f,1f}){float x=x0+12+k*(x1-x0-24)/8;if(Math.Abs(x-mx)>9)Bench(x,mz+s*3.1f,s,false);}
        }
        // Low lamps in turn on both sides of a path.
        private static void PathLamps(bool alongX,float middle,float from,float to,float half)
        {
            int n=Math.Max(1,(int)((to-from)/21));for(int k=0;k<n;k++)
            {
                float at=from+(k+.5f)*(to-from)/n,s=k%2==0?1:-1;if(SpatialCityVenues.Of(alongX?at:middle+s*half,alongX?middle+s*half:at,.8)>=0)continue;Lamp(alongX?new Vector3(at,Base,middle+s*half):new Vector3(middle+s*half,Base,at),alongX?new Vector3(0,0,-s):new Vector3(-s,0,0),PathLamp,.45f);
            }
        }
        public const float PathLamp=4.1f;
        private static void Pavilion(float x,float z,float r)
        {
            Slab(x-r,x+r,0,.4f,z-r,z+r,Part.Curb,true);
            foreach(float a in new[]{-1f,1f})foreach(float c in new[]{-1f,1f})bars.Add((new Vector3(x+a*(r-.35f),Base+.4f,z+c*(r-.35f)),new Vector3(x+a*(r-.35f),Base+2.9f,z+c*(r-.35f)),.13f,.13f,Part.Bark,8));
            bits.Add((new Vector3(x,Base+2.95f,z),new Vector3(2*r+.4f,.2f,2*r+.4f),Part.Bark));hips.Add((x-r-.8f,x+r+.8f,z-r-.8f,z+r+.8f,Base+3.05f,1.7f,Part.RoofTile));
        }
        private static void Goal(float x,float z,float into)
        {
            Vector3 P(float back,float y,float along)=>new Vector3(x-into*back,Base+y,z+along);
            foreach(float s in new[]{-2.5f,2.5f}){bars.Add((P(0,0,s),P(0,2.1f,s),.05f,.05f,Part.Trim,8));bars.Add((P(0,2.1f,s),P(1.4f,0,s),.03f,.03f,Part.Trim,6));}
            bars.Add((P(0,2.1f,-2.55f),P(0,2.1f,2.55f),.05f,.05f,Part.Trim,8));bars.Add((P(1.4f,.04f,-2.5f),P(1.4f,.04f,2.5f),.03f,.03f,Part.Trim,6));
        }
        private static void Garden(float x0,float x1,float z0,float z1)
        {
            float mz=(z0+z1)*.5f,y=Base+.01f;sheets.Add((x0,x1,mz-1.6f,mz+1.6f,y,Part.Cobbles));foreach(float p in new[]{.3f,.7f})sheets.Add((x0+(x1-x0)*p-1.3f,x0+(x1-x0)*p+1.3f,z0,z1,y,Part.Cobbles));
            PathLamps(true,mz,x0,x1,2.1f);float px=x0+(x1-x0)*.5f;Pavilion(px,z1-9,2.6f);sheets.Add((px-9,px+9,z0+4,mz-4,y,Part.Sand));
            // Swings and a slide.
            foreach(float s in new[]{-6.5f,-2.5f})foreach(float e in new[]{-1f,1f})bars.Add((new Vector3(px+s+e*.05f,Base,z0+10+e),new Vector3(px+s,Base+2.3f,z0+10),.05f,.05f,Part.RoofRed,6));
            bars.Add((new Vector3(px-6.6f,Base+2.3f,z0+10),new Vector3(px-2.4f,Base+2.3f,z0+10),.05f,.05f,Part.RoofRed,6));
            foreach(float s in new[]{-5.4f,-3.6f}){foreach(float e in new[]{-.2f,.2f})bars.Add((new Vector3(px+s+e,Base+2.3f,z0+10),new Vector3(px+s+e,Base+.5f,z0+10),.012f,.012f,Part.Metal,4));bits.Add((new Vector3(px+s,Base+.48f,z0+10),new Vector3(.5f,.04f,.2f),Part.Dark));}
            Slab(px+3,px+4.2f,0,1.7f,z0+8,z0+9.2f,Part.RoofGreen,true);bars.Add((new Vector3(px+3.6f,Base+1.7f,z0+9.2f),new Vector3(px+3.6f,Base+.2f,z0+13),.32f,.32f,Part.RoofRed,8));
            for(int k=0;k<90;k++)
            {
                float x=dice.Range(x0+1,x1-1),z=dice.Range(z0+1,z1-1);if(Math.Abs(z-mz)<3||Math.Abs(x-px)<11&&z<mz||Math.Abs(x-px)<6&&z>mz)continue;
                bool path=false;foreach(float p in new[]{.3f,.7f})path|=Math.Abs(x-x0-(x1-x0)*p)<2.4f;if(!path&&Room(x,z,4.4f))Plant(x,z,dice.Range(5,8.5f));
            }
            for(int k=0;k<6;k++)foreach(float s in new[]{-1f,1f})Bench(x0+8+k*(x1-x0-16)/5,mz+s*2.4f,s,false);
        }
        private static void School(float x0,float x1,float z0,float z1)
        {
            // Class rooms along the far side, the playground in front of them.
            var h=House(x0+10,x1-34,z1-15,z1-3,4,Style.Tile,0,0);House(x1-28,x1-6,z1-22,z1-4,2,Style.Brick,0,0);h.Door=2;
            Slab((x0+x1)*.5f-16,(x0+x1)*.5f-8,3.1f,3.4f,z1-18.5f,z1-15,Part.Trim,false);foreach(float s in new[]{-15.6f,-8.4f})Slab((x0+x1)*.5f+s-.2f,(x0+x1)*.5f+s+.2f,0,3.1f,z1-18.3f,z1-17.9f,Part.Trim,true);
            sheets.Add((x0+5,x1-8,z0+4,z1-24,Base+.01f,Part.Sand));float mz=(z0+4+z1-24)*.5f;Goal(x0+7,mz,1);Goal(x1-10,mz,-1);
            // A low wall with an iron fence on it, open at the gate.
            float gate=x0+(x1-x0)*.62f;
            void Fence(float a,float c,float n,float f)
            {
                Slab(a,c,0,.6f,n,f,Part.Wall,true);bool wide=c-a>f-n;float length=wide?c-a:f-n;int posts=Math.Max(1,(int)(length/2.5f));
                Vector3 P(float t,float y)=>wide?new Vector3(a+length*t,Base+y,(n+f)*.5f):new Vector3((a+c)*.5f,Base+y,n+length*t);
                foreach(float y in new[]{.85f,1.6f})bars.Add((P(0,y),P(1,y),.025f,.025f,Part.RoofGreen,4));for(int k=0;k<=posts;k++)bars.Add((P(k/(float)posts,.6f),P(k/(float)posts,1.7f),.035f,.035f,Part.RoofGreen,4));
            }
            Fence(x0,gate,z0,z0+.25f);Fence(gate+7,x1,z0,z0+.25f);Fence(x0,x0+.25f,z0+.25f,z1);Fence(x1-.25f,x1,z0+.25f,z1);Fence(x0+.25f,x1-.25f,z1-.25f,z1);
            foreach(float p in new[]{gate-.35f,gate+7.35f})Slab(p-.35f,p+.35f,0,2.4f,z0-.05f,z0+.65f,Part.Brick,false);
            for(float x=x0+4;x<x1-3;x+=8)if(Math.Abs(x-gate-3.5f)>5)Plant(x,z0+2.2f,dice.Range(5,7.5f));for(float z=z0+10;z<z1-24;z+=8)Plant(x1-4,z,dice.Range(5,7.5f));
        }

        // ---- around the town ----

        public const float Barrier=1.45f;
        // Stretches of the ring with a wall against the noise outside; elsewhere there is a rail.
        private static readonly List<(double From,double To)> screens=new List<(double,double)>();
        private static bool NearGate(float x,float z,float room)
        {
            foreach(var g in SpatialCity.Gates)
            {
                bool alongZ=g.Side%2==1;float off=(float)Math.Abs((alongZ?x:z)-g.At),out_=alongZ?z:x;
                if((g.Side<2)==(out_>(alongZ?SpatialCity.MiddleZ:SpatialCity.MiddleX))&&off<g.Half+room)return true;
            }
            return false;
        }
        private static void Surroundings()
        {
            if(SpatialCity.Seoul){SeoulSurroundings();return;}
            const float walk=(float)SpatialCity.PavementWidth;
            float ox0=(float)SpatialCity.MinX-walk,ox1=(float)SpatialCity.MaxX+walk,oz0=(float)SpatialCity.MinZ-walk,oz1=(float)SpatialCity.MaxZ+walk;
            // Houses on the outer side of the last streets, with openings where streets go on to the ring.
            void Edge(int side,float from,float to,float near,float far,int front,int low,int more,float widest)
            {
                var cuts=new List<float>();foreach(var g in SpatialCity.Gates)if(g.Side==side){cuts.Add((float)(g.At-g.Half)-walk);cuts.Add((float)(g.At+g.Half)+walk);}
                cuts.Sort();float at=from;int half=side%2==1?0:2;
                for(int k=0;k<=cuts.Count;k+=2)
                {
                    float end=k<cuts.Count?cuts[k]:to;Row(side%2==0,at,end,near,far,front,low,more,widest,k==0?-2:half,k<cuts.Count?half+1:-2);if(k<cuts.Count)at=cuts[k+1];
                }
            }
            Edge(2,oz0-Depth,oz1+Depth,ox0,ox0-Depth,1,2,3,18);Edge(0,oz0-Depth,oz1+Depth,ox1,ox1+Depth,0,4,6,26);
            Edge(3,ox0+.5f,ox1-.5f,oz0,oz0-Depth,3,2,4,21);Edge(1,ox0+.5f,ox1-.5f,oz1,oz1+Depth,2,2,4,21);
            int first=houses.Count;
            // Blocks of flats between the last street and the ring, in the east and in both northern corners.
            void Flats(float x,float z,float w,float d)
            {
                foreach(float a in new[]{x-w*.5f,x+w*.5f})foreach(float c in new[]{z-d*.5f,z+d*.5f})if(SpatialCity.RingAt(a,c,out _,out _,out _)>-19||NearGate(a,c,16))return;
                House(x-w*.5f,x+w*.5f,z-d*.5f,z+d*.5f,13+dice.Index(8),Style.Apartment,0,0);
            }
            for(float z=oz0-6;z<oz1+10;z+=37)Flats(ox1+Depth+38+dice.Range(-3,3),z,42,13);
            for(float x=ox0+4;x<ox1;x+=58)if(x<-120||x>120)Flats(x+20,oz1+Depth+30,40,13);
            // Woods and single trees on the rest.
            var solid=houses;int count=0;
            for(int k=0;k<5200&&count<760;k++)
            {
                float s=dice.Next()*(float)SpatialCity.RingLength,across=-(float)SpatialCity.Half(SpatialCity.Road.Ring)-4-95*dice.Next()*dice.Next();
                SpatialCity.RingPoint(s,across,out double tx,out double tz,out _,out _);float x=(float)tx,z=(float)tz;
                if(x>ox0-Depth-4&&x<ox1+Depth+4&&z>oz0-Depth-4&&z<oz1+Depth+4||NearGate(x,z,7.5f)||SpatialCity.RingAt(x,z,out _,out _,out _)>-SpatialCity.Half(SpatialCity.Road.Ring)-3.4)continue;
                // Clearings, so that it does not become one even wood.
                if(Math.Sin(x*.035+1)*Math.Sin(z*.041)+.35*Math.Sin((x-z)*.09)<-.12&&dice.Next()<.9f)continue;
                bool taken=false;for(int h=first;h<solid.Count&&!taken;h++){var b=solid[h];taken=x>b.X0-3.5f&&x<b.X1+3.5f&&z>b.Z0-3.5f&&z<b.Z1+3.5f;}
                if(taken||!Room(x,z,4.2f))continue;Plant(x,z,dice.Range(5.5f,11));count++;
            }
            // Outside the ring: walls against the noise in front of more flats, trees and hills elsewhere.
            screens.Clear();double at0=0;
            foreach(var part in new[]{(560f,-200f,660f,-60f),(660f,120f,640f,290f),(420f,400f,230f,400f),(-330f,415f,-520f,415f)})
            {
                SpatialCity.RingAt(part.Item1,part.Item2,out at0,out _,out _);SpatialCity.RingAt(part.Item3,part.Item4,out double at1,out _,out _);if(at1<at0)at1+=SpatialCity.RingLength;screens.Add((at0,at1));
            }
            for(int k=0;k<620;k++)
            {
                double s=dice.Next()*SpatialCity.RingLength,across=SpatialCity.Half(SpatialCity.Road.Ring)+(Screened(s)?6:4.5)+42*dice.Next();SpatialCity.RingPoint(s,across,out double x,out double z,out _,out _);
                if(SpatialCity.RingAt(x,z,out _,out _,out _)<across-.5||!Room((float)x,(float)z,3.6f))continue;Plant((float)x,(float)z,dice.Range(6,12),false);
            }
            // The town goes on beyond, mostly in the north and east.
            for(int k=0;k<420;k++)
            {
                double s=dice.Next()*SpatialCity.RingLength,across=70+240*dice.Next()*dice.Next();SpatialCity.RingPoint(s,across,out double tx,out double tz,out _,out _);float x=(float)tx,z=(float)tz,w=dice.Range(13,24),d=dice.Range(11,17);
                if(SpatialCity.RingAt(x,z,out _,out _,out _)<across-1||x<120&&z<330&&dice.Next()<.93f)continue;
                bool close=false;for(int h=first;h<houses.Count&&!close;h++)close=!houses[h].Solid&&Math.Abs((houses[h].X0+houses[h].X1)*.5f-x)<34&&Math.Abs((houses[h].Z0+houses[h].Z1)*.5f-z)<30;if(close)continue;
                // Not on the slopes.
                if(Hill(x,z)>13)continue;
                bool flats=dice.Next()<.7f;var b=House(x-w*.5f,x+w*.5f,z-d*.5f,z+d*.5f,flats?13+dice.Index(12):6+dice.Index(12),flats?Style.Apartment:Any(true),0,0);b.Solid=false;
            }
            Closed();
        }
        private static bool Screened(double s)
        {s%=SpatialCity.RingLength;foreach(var w in screens)if(s>=w.From&&s<=w.To||s+SpatialCity.RingLength>=w.From&&s+SpatialCity.RingLength<=w.To)return true;return false;}
        // Where the rail on the inner side of the ring stands: along the bends, clear of the crossings.
        private static bool Railed(double s)
        {
            if(SpatialCity.RingCurvature(s)==0&&SpatialCity.RingCurvature(s+18)==0&&SpatialCity.RingCurvature(s-18)==0)return false;
            SpatialCity.RingPoint(s,0,out double x,out double z,out _,out _);return !NearGate((float)x,(float)z,22);
        }
        // Solid boxes along the rails: short ones that turn with the bends, so that a car slides along them.
        private static void Closed()
        {
            double half=SpatialCity.Half(SpatialCity.Road.Ring);
            foreach(bool outer in new[]{true,false})
            {
                double lat=outer?half+Barrier:-half-Barrier;const double step=1.5;
                for(double s=0;s<SpatialCity.RingLength;)
                {
                    bool bend=SpatialCity.RingCurvature(s)!=0;SpatialCity.RingPoint(s,lat,out double x,out double z,out double dx,out double dz);
                    bool square=Math.Min(Math.Abs(dx),Math.Abs(dz))<1e-6;double length=!bend&&square&&SpatialCity.RingCurvature(s+8)==0?8:step;
                    if(outer||Railed(s+length*.5))
                    {
                        // On the outside of a bend the pieces have further to reach.
                        double reach=length*.5*(SpatialCity.Seoul?1+Math.Abs(lat*SpatialCity.RingCurvature(s+length*.5)):1)+.05;
                        SpatialCity.RingPoint(s+length*.5,lat,out x,out z,out dx,out dz);float top=outer?3.6f:Base+.85f;
                        poles.Add(StaticBoxContact.Turned(new Vector3((float)x,(top-1)*.5f,(float)z),new Vector3(SpatialCity.Seoul?(float)reach:(float)length*.5f+.05f,(top+1)*.5f,.14f),new Vector3((float)dx,0,(float)dz)));
                    }
                    s+=length;
                }
            }
        }
        // All of it stands behind the rail, where no car that slides along the rail gets caught.
        private const double Behind=Barrier+.5;
        // Tall lamps on both sides in turn, chevrons in the bends, and signs that show the way before each crossing.
        private static void FurnishRing()
        {
            double half=SpatialCity.Half(SpatialCity.Road.Ring);int n=(int)(SpatialCity.RingLength/32);
            for(int k=0;k<n;k++)
            {
                double s=(k+.5)*SpatialCity.RingLength/n;int side=k%2==0?1:-1;SpatialCity.RingPoint(s,side*(half+Behind),out double x,out double z,out double dx,out double dz);
                if(NearGate((float)x,(float)z,side>0?16:6))continue;Lamp(new Vector3((float)x,Base,(float)z),new Vector3((float)-dz,0,(float)dx)*side,9.2f,3.6f);
            }
            void Sign(double s,int side,Plate plate,int picture,float size,float high)
            {
                if(side>0&&Screened(s))high=Math.Max(high,4.4f);
                SpatialCity.RingPoint(s,side*(half+Behind),out double x,out double z,out double dx,out double dz);
                // On the right of those who come: along the ring outside, against it inside.
                Post(new Vector3((float)x,Base,(float)z),new Vector3((float)-dx,0,(float)-dz)*side,plate,picture,size,high);
            }
            // The town lies to the left for those who drive against the clock, and to the right for the others.
            foreach(var c in SpatialCity.Crossings)
            {
                if(!c.OnRing)continue;SpatialCity.RingAt(c.X,c.Z,out double s,out _,out _);
                int homes=c.X<-200?1:0;Sign(s-78,1,Plate.Guide,homes,3.4f,4.6f);Sign(s+78,-1,Plate.Guide,2+homes,3.4f,4.6f);Sign(s+40,1,Plate.Round,2,.8f,2.6f);Sign(s-40,-1,Plate.Round,2,.8f,2.6f);
            }
            for(double s=0;s<SpatialCity.RingLength;s+=26)
            {
                if(SpatialCity.RingCurvature(s)==0||SpatialCity.RingCurvature(s+26)==0)continue;SpatialCity.RingPoint(s,0,out double x,out double z,out _,out _);if(NearGate((float)x,(float)z,20))continue;
                // Pictures 6 and 7 point to the right and to the left.
                bool left=SpatialCity.RingCurvature(s)>0;if(left)Sign(s,1,Plate.Square,7,.8f,1.75f);else Sign(s,-1,Plate.Square,7,.8f,1.75f);
            }
        }
        private static void Post(Vector3 foot,Vector3 way,Plate plate,int picture,float size,float high)
        {
            bool guide=plate==Plate.Guide;var post=Pole(foot,guide?.09f:.045f,guide?LampLimit:WalkerLimit);float top=high+(guide?size*.25f:size*.5f);
            post.Rods.Add((foot,foot+Vector3.up*top,guide?.09f:.035f,guide?.08f:.035f));post.Boards.Add(new Board(foot+Vector3.up*high+way*(guide?.11f:.055f),way,plate,picture,size));
        }
        private static void RoadSigns(SpatialCity.Link l)
        {
            if(SpatialCity.Seoul&&Wide(l.Kind))Overhead(l);
            double half=SpatialCity.Half(l.Kind);bool homes=l.A.X<SpatialCity.RoadX[SpatialCity.HomesEnd]-1&&l.B.X<SpatialCity.RoadX[SpatialCity.HomesEnd]+1;
            void Sign(bool up,double off,Plate plate,int picture)
            {
                // Beside the lane of those who drive that way, right behind the crossing they come from.
                int side=(l.AlongZ?1:-1)*(up?1:-1);double along=up?l.Begin+off:l.End-off,across=l.At+side*(half+(homes?.4:.6));
                Post(l.AlongZ?new Vector3((float)across,Base,(float)along):new Vector3((float)along,Base,(float)across),l.AlongZ?new Vector3(0,0,up?-1:1):new Vector3(up?-1:1,0,0),plate,picture,.62f,2.45f);
            }
            if(l.Kind==SpatialCity.Road.Lane)
            {
                foreach(bool up in new[]{true,false}){if((up?l.A:l.B).Arms>2&&(up?l.A:l.B).Signalled||(l.A.Id+(up?0:1))%4==0)Sign(up,5.5,Plate.Round,0);if((up?l.B:l.A).Arms==3&&!(up?l.B:l.A).Arm[l.AlongZ?up?1:3:up?0:2])Sign(up,l.End-l.Begin-1.4,Plate.Yield,5);}
                return;
            }
            if(l.A.X<-300&&l.B.X<-300&&!l.AlongZ&&l.At<-60&&l.At>-80){Sign(true,7.5,Plate.Warning,4);Sign(false,7.5,Plate.Warning,4);return;}
            int k=l.A.Id+l.B.Id;foreach(bool up in new[]{true,false})if((k+(up?0:2))%3==0)Sign(up,7.5,Plate.Round,l.Kind==SpatialCity.Road.Bays?0:1);else if((k+(up?0:2))%3==1&&l.Kind==SpatialCity.Road.Street)Sign(up,7.5,Plate.Round,3);
        }
        // Pictures: small ones in two rows of four above, wide ones two by two below.
        private static void DrawBoard(MapBuilder b,Board s,Vector3 shift,bool back)
        {
            var c=s.Center+shift;var right=-Vector3.Cross(Vector3.up,s.Way).normalized;float u0=(s.Picture%4)*.25f,v0=.5f+s.Picture/4*.25f;
            if(s.Plate==Plate.Guide||s.Plate==Plate.Overhead)
            {
                float w=s.Size*.5f,h=s.Size*.25f;Vector3 P(float x,float y,float z)=>c+right*(x*w)+Vector3.up*(y*h)+s.Way*z;
                if(back){b.Quad(P(-1,-1,-.03f),P(-1,1,-.03f),P(1,1,-.03f),P(1,-1,-.03f),-s.Way);return;}
                float row=s.Plate==Plate.Overhead?.5f:.25f;u0=(s.Picture%2)*.5f;v0=s.Picture/2*row;b.Quad(P(-1,-1,0),P(-1,1,0),P(1,1,0),P(1,-1,0),s.Way,new Vector3(u0,v0,0),new Vector3(u0,v0+row,0),new Vector3(u0+.5f,v0+row,0),new Vector3(u0+.5f,v0,0));return;
            }
            int corners=s.Plate==Plate.Round?16:s.Plate==Plate.Square?4:3;float r=s.Size*.5f*(s.Plate==Plate.Square?1.2f:s.Plate==Plate.Round?1:1.15f);double turn=s.Plate==Plate.Square?Math.PI/4:s.Plate==Plate.Yield?-Math.PI/2:Math.PI/2;
            b.Plate(c+(back?s.Way*-.012f:Vector3.zero),back?-s.Way:s.Way,right,r,corners,turn,u0+.125f,v0+.125f,.125f*(s.Plate==Plate.Square?1.2f:1));
        }
    }
}
