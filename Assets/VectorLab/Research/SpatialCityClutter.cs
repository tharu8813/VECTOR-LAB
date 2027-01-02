using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What people leave standing around: things on roofs, a few scooters at the kerb, pipes under the decks of the car park, leaves in the gutters and weeds in the joints.
    public static partial class SpatialCityScenery
    {
        // After everything else, so that numbers of solids stay.
        private static void Clutter()
        {
            foreach(var l in SpatialCity.Links)if(l.Kind!=SpatialCity.Road.Lane)KerbClutter(l);
            foreach(var s in SpatialCityParking.Sites)if(s.Tall)Pipes(s);
            foreach(var s in SpatialCityStation.Sites)StationClutter(s);
        }
        private static void Rod(Vector3 a,Vector3 b,float ra,float rb,Part part,int sides=8)=>bars.Add((a,b,ra,rb,part,sides));
        private static void Lump(Vector3 at,float x,float y,float z,Part part)=>bits.Add((at+Vector3.up*(y*.5f),new Vector3(x,y,z),part));

        // ---- At the kerb ----

        private static void KerbClutter(SpatialCity.Link l)
        {
            double from=l.Begin,to=l.End,half=SpatialCity.Half(l.Kind);if(to-from<20)return;
            Vector3 At(double across,double along)=>l.AlongZ?new Vector3((float)(l.At+across),Base,(float)along):new Vector3((float)along,Base,(float)(l.At+across));
            int spaces=Math.Max(1,(int)Math.Round((to-from-6)/9.0));double step=(to-from-6)/spaces;var d=new Dice((int)(l.At*53+from*29)+(l.AlongZ?11:3));
            foreach(int side in new[]{-1,1})
            {
                var there=At(side*(half+1),(from+to)*.5);var block=SpatialCity.BlockAt(there.x,there.z);if(block==null||block.Walk<3)continue;
                Vector3 road=l.AlongZ?Vector3.right*-side:Vector3.forward*-side,along=l.AlongZ?Vector3.forward:Vector3.right;
                for(int n=0;n<spaces;n++)
                {
                    float pick=d.Next();var foot=At(side*(half+.72),from+3+(n+.5)*step);
                    if(pick>.08f||BridgeApproach(foot)||SpatialCityStation.Clear(foot.x,foot.z)||SpatialCityEntrances.Before(foot.x,foot.z))continue;
                    // Only where nothing else stands.
                    bool taken=false;foreach(var p in poles)if(p.Max.x>foot.x-1.5f&&p.Min.x<foot.x+1.5f&&p.Max.z>foot.z-1.5f&&p.Min.z<foot.z+1.5f){taken=true;break;}
                    if(!taken)foreach(var t in things)if((t.At-foot).sqrMagnitude<3){taken=true;break;}
                    if(!taken)foreach(var s in seats)if(Math.Abs(s.Item1-foot.x)<2&&Math.Abs(s.Item2-foot.z)<2){taken=true;break;}
                    if(taken)continue;
                    // Side by side and square to the kerb.
                    for(int k=0;k<2;k++)Scooter(foot+along*((k-.5f)*.95f)-road*.42f,road,d.Index(4));Stop(foot-road*.42f,.8f,1,1.0f,along);
                }
            }
        }
        private static void Stop(Vector3 foot,float deep,float wide,float high,Vector3 along)
        {
            var r=new Vector3(along.x>.5f?wide:deep,0,along.z>.5f?wide:deep);poles.Add(new StaticBoxContact(new Vector3(foot.x-r.x,-.5f,foot.z-r.z),new Vector3(foot.x+r.x,Base+high,foot.z+r.z)));
        }
        // A delivery scooter on its stand, with the box for the food behind the seat.
        private static void Scooter(Vector3 at,Vector3 way,int look)
        {
            var side=Vector3.Cross(Vector3.up,way);var body=look switch{0=>Part.Red,1=>Part.LineWhite,2=>Part.Panel,_=>Part.Dark};var box=look==0?Part.LineWhite:look==1?Part.Panel:Part.Red;
            Vector3 P(float f,float u,float s=0)=>at+way*f+Vector3.up*u+side*s;
            foreach(float w in new[]{-.62f,.62f})
            {
                Rod(P(w,.235f,-.05f),P(w,.235f,.05f),.235f,.235f,Part.Dark,16);Rod(P(w,.235f,-.056f),P(w,.235f,.056f),.135f,.135f,Part.Metal,12);
                // Mudguard.
                for(int k=0;k<4;k++){double a=Math.PI*(.22+k*.17),b=a+Math.PI*.17;Rod(P(w+.27f*(float)Math.Cos(a),.235f+.27f*(float)Math.Sin(a)),P(w+.27f*(float)Math.Cos(b),.235f+.27f*(float)Math.Sin(b)),.055f,.055f,w>0?body:Part.Dark,6);}
            }
            // Footboard, engine, body under the seat, shield, fork and handlebar.
            Rod(P(-.12f,.26f),P(.34f,.27f),.12f,.11f,body,8);Rod(P(-.72f,.30f,.07f),P(-.2f,.30f,.07f),.085f,.10f,Part.Metal,8);Rod(P(-.80f,.58f),P(-.10f,.52f),.13f,.155f,body,10);Rod(P(-.30f,.30f),P(-.36f,.60f),.13f,.14f,body,8);
            Rod(P(-.66f,.74f),P(-.02f,.70f),.115f,.125f,Part.Dark,10);Rod(P(.33f,.26f),P(.46f,.86f),.13f,.12f,body,8);Rod(P(.62f,.235f),P(.44f,.98f),.035f,.035f,Part.Metal,6);
            Rod(P(.42f,1.0f,-.33f),P(.42f,1.0f,.33f),.016f,.016f,Part.Dark,6);foreach(float s in new[]{-1f,1f}){Rod(P(.42f,1.0f,s*.24f),P(.41f,1.0f,s*.36f),.022f,.022f,Part.Dark,7);Rod(P(.42f,1.0f,s*.2f),P(.40f,1.2f,s*.29f),.006f,.006f,Part.Metal,4);Rod(P(.40f,1.2f,s*.24f),P(.40f,1.2f,s*.34f),.045f,.045f,Part.Dark,8);}
            Rod(P(.46f,.86f),P(.44f,1.02f),.10f,.085f,body,8);Rod(P(.53f,.90f),P(.56f,.90f),.07f,.065f,Part.Metal,10);
            // The box follows the scooter, so it is made of upright bars set close.
            var mid=P(-.72f,.80f);Rod(mid,mid+Vector3.up*.44f,.29f,.29f,box,4);Rod(mid+Vector3.up*.44f,mid+Vector3.up*.47f,.30f,.27f,Part.Dark,4);Rod(P(-.2f,.18f,-.02f),P(-.26f,.02f,-.2f),.014f,.014f,Part.Metal,5);
        }

        // ---- Under the decks of the car park ----

        private static void Pipes(SpatialCityParking.Site s)
        {
            float h=SpatialCityParking.Storey,half=s.Half-.4f;
            for(int k=0;k+1<SpatialCityParking.Levels;k++)
            {
                float under=Base+h*(k+1)-.28f;
                // Red water pipe with sprinklers, a bright duct with its joints, cable trays and the pipe for rain.
                Rod(s.At(5.2f,-half,under-.12f),s.At(5.2f,half,under-.12f),.055f,.055f,Part.Red,8);
                for(float n=-half+1.5f;n<half;n+=3.2f)foreach(float b in new[]{2.6f,5.2f,7.8f})
                {
                    if(b!=5.2f)Rod(s.At(5.2f,n,under-.12f),s.At(b,n,under-.12f),.022f,.022f,Part.Red,6);
                    Rod(s.At(b,n,under-.12f),s.At(b,n,under-.25f),.012f,.012f,Part.Metal,5);Rod(s.At(b,n,under-.25f),s.At(b,n,under-.262f),.035f,.035f,Part.Metal,8);
                }
                for(float n=-half;n<half-.1f;n+=2.4f)
                {
                    float e=Math.Min(half,n+2.4f);bits.Add((s.At(12.2f,(n+e)*.5f,under-.17f),new Vector3(.62f,.30f,e-n-.02f),Part.Metal));bits.Add((s.At(12.2f,e,under-.17f),new Vector3(.68f,.36f,.045f),Part.Metal));
                    foreach(float w in new[]{-.36f,.36f})Rod(s.At(12.2f+w,(n+e)*.5f,under),s.At(12.2f+w,(n+e)*.5f,under-.34f),.006f,.006f,Part.Metal,4);
                }
                bits.Add((s.At(9.6f,0,under-.09f),new Vector3(.22f,.03f,half*2),Part.Metal));for(int c=0;c<3;c++)Rod(s.At(9.53f+c*.07f,-half,under-.06f),s.At(9.53f+c*.07f,half,under-.06f),.016f,.016f,Part.Cable,5);
                // Rubber at the pillars, where doors and bumpers meet them; an extinguisher in its red box.
                for(int i=0;i<4;i++)foreach(float b in new[]{SpatialCityParking.Aisle-.55f,SpatialCityParking.RowWest+.1f})
                {
                    float n=-12+8*i,low=Base+h*k;foreach(float x in new[]{-.02f,.47f})foreach(float z in new[]{-.24f,.24f})Rod(s.At(b+x,n+z,low+.12f),s.At(b+x,n+z,low+.9f),.03f,.03f,Part.Dark,5);
                    if(i%2==0){Rod(s.At(b+.1f,n+.31f,low+.02f),s.At(b+.1f,n+.31f,low+.42f),.075f,.075f,Part.Red,10);Rod(s.At(b+.1f,n+.31f,low+.42f),s.At(b+.1f,n+.31f,low+.52f),.035f,.02f,Part.Dark,8);}
                    if(i==1)Rod(s.At(b+.52f,n-.12f,low),s.At(b+.52f,n-.12f,low+h-.28f),.05f,.05f,Part.Trim,8);
                }
                // Rubber stops for the wheels in front of the walls.
                for(int g=0;g<3;g++)for(int i=0;i<3;i++){float n=-10.5f+g*8+i*2.5f;foreach(float w in new[]{-.55f,.55f})bits.Add((s.At(.75f,n+w,Base+h*k+.055f),new Vector3(.15f,.10f,.55f),Part.Dark));}
            }
        }

        // ---- At the pumps ----

        private static void StationClutter(SpatialCityStation.Site s)
        {
            float mz=(float)SpatialCityStation.MiddleZ;Vector3 M(float x,float y,float z)=>s.Move(x,Base+y,mz+z);
            void Slab_(float x0,float x1,float y0,float y1,float z0,float z1,Part part){var a=M(x0,y0,z0);var b=M(x1,y1,z1);bits.Add(((a+b)*.5f,b-a,part));}
            foreach(float x in new[]{274f,267.4f})foreach(float e in new[]{-1f,1f})
            {
                // Bucket with a squeegee, extinguisher and a bin at every island, a red foot on the columns, warning stripes at the ends.
                Rod(M(x+.05f,.16f,e*5.9f),M(x+.05f,.46f,e*5.9f),.12f,.15f,Part.Panel,10);Rod(M(x+.05f,.3f,e*5.9f),M(x+.18f,.95f,e*5.95f),.010f,.010f,Part.Metal,5);
                Rod(M(x-.22f,.16f,e*6.25f),M(x-.22f,.60f,e*6.25f),.08f,.08f,Part.Red,10);Rod(M(x-.22f,.60f,e*6.25f),M(x-.22f,.70f,e*6.25f),.04f,.02f,Part.Dark,8);
                Slab_(x-.2f,x+.2f,.16f,.86f,e*.55f-.18f,e*.55f+.18f,Part.Metal);Slab_(x-.21f,x+.21f,.86f,.92f,e*.55f-.19f,e*.55f+.19f,Part.Dark);
                Slab_(x-.21f,x+.21f,.16f,1.05f,e*1.6f-.21f,e*1.6f+.21f,Part.Red);Slab_(x-.215f,x+.215f,1.05f,1.12f,e*1.6f-.215f,e*1.6f+.215f,Part.LineWhite);
                for(int k=0;k<5;k++)Slab_(x-.55f+k*.22f,x-.33f+k*.22f,.02f,.165f,e*7.40f-.008f,e*7.40f+.008f,k%2==0?Part.LineYellow:Part.Dark);
                // Drain in the concrete and pipes along the underside of the roof.
                Rod(M(x+.12f,1.1f,e*1.85f),M(x+.12f,5.05f,e*1.85f),.035f,.035f,Part.Metal,7);
            }
            // Ribs under the roof, and channels that catch what is spilt.
            for(float z=-9.6f;z<10;z+=1.6f)Slab_(261.2f,280.2f,5.05f,5.10f,z-.03f,z+.03f,Part.Curb);
            foreach(float e in new[]{-10.7f,10.7f}){Slab_(261,280,.0f,.02f,e-.09f,e+.09f,Part.Metal);for(float x=261.1f;x<280;x+=.12f)Slab_(x,x+.05f,.018f,.023f,e-.08f,e+.08f,Part.Dark);}
            // Painted ground: a bay at every pump, arrows from the way in to the way out.
            void Paint(float x0,float x1,float z0,float z1,Part part){var a=M(x0,0,z0);var b=M(x1,0,z1);sheets.Add((Math.Min(a.x,b.x),Math.Max(a.x,b.x),Math.Min(a.z,b.z),Math.Max(a.z,b.z),Base+.021f,part));}
            foreach(float x in new[]{274f,267.4f})foreach(float w in new[]{-1f,1f})
            {
                float near=x+w*.75f,far=x+w*2.95f;foreach(float e in new[]{-1f,1f}){Paint(near,far,e*4.5f-2.6f,e*4.5f-2.52f,Part.LineWhite);Paint(near,far,e*4.5f+2.52f,e*4.5f+2.6f,Part.LineWhite);}
                Paint(Math.Min(far,far+w*.08f),Math.Max(far,far+w*.08f),-7.1f,7.1f,Part.LineWhite);
            }
            foreach(float e in new[]{-1f,1f})
            {
                float z=e*12,tip=e>0?-1:1,from=282.6f;Paint(from-.8f,from+.8f,z-.09f,z+.09f,Part.LineWhite);
                for(int k=0;k<8;k++){float half=.44f*(1-k/8f);float a=from-tip*.0f+(e>0?-.8f-k*.09f:.8f+k*.09f);Paint(Math.Min(a,a+(e>0?-.09f:.09f)),Math.Max(a,a+(e>0?-.09f:.09f)),z-half,z+half,Part.LineWhite);}
            }
            // Coping, a coloured band and a dark foot on the walls round the yard; a line of light under the edge of the roof.
            foreach(float e in new[]{-1f,1f})
            {
                float z=e*17.6f,inner=e*17.49f;float wide=s.X1-s.X0-1;Slab_(252,252+wide,1.70f,1.77f,z-.15f,z+.15f,Part.Curb);Slab_(252,252+wide,1.22f,1.40f,Math.Min(inner,z),Math.Max(inner,z),Part.Red);Slab_(252,252+wide,1.12f,1.16f,Math.Min(inner,z),Math.Max(inner,z),Part.LineWhite);Slab_(252,252+wide,0,.22f,Math.Min(inner,z),Math.Max(inner,z),Part.Dark);
                for(float x=254.8f;x<251+wide;x+=2.8f)Slab_(x-.02f,x+.02f,.22f,1.7f,Math.Min(inner,z),Math.Max(inner,z),Part.Dark);
                Slab_(261,280.4f,5.02f,5.06f,e*10.68f-.03f,e*10.68f+.03f,Part.Lamp);
            }
            Slab_(280.53f,280.59f,5.02f,5.06f,-10.6f,10.6f,Part.Lamp);
            // Vacuum cleaner and air for tyres at the wall, gas bottles and stacked goods before the shop.
            var v=M(263,0,-16.6f);Lump(v,.6f,1.5f,.5f,Part.Panel);Lump(v+Vector3.up*1.5f,.66f,.08f,.56f,Part.Metal);Rod(M(263.32f,1.1f,-16.6f),M(263.75f,.25f,-16.4f),.035f,.035f,Part.Dark,7);Rod(M(263.75f,.25f,-16.4f),M(263.5f,.05f,-15.8f),.035f,.035f,Part.Dark,7);
            poles.Add(new StaticBoxContact(new Vector3(v.x-.32f,-.5f,v.z-.28f),new Vector3(v.x+.32f,Base+1.6f,v.z+.28f)));
            var c=M(265,0,-16.7f);Lump(c,.36f,1.15f,.3f,Part.Red);Rod(c+new Vector3(.18f,.9f,0),c+new Vector3(.34f,.35f,.1f),.014f,.014f,Part.Dark,6);poles.Add(new StaticBoxContact(new Vector3(c.x-.2f,-.5f,c.z-.16f),new Vector3(c.x+.2f,Base+1.2f,c.z+.16f)));
            for(int k=0;k<6;k++)Lump(M(259.15f,(k/3)*.27f,-5.6f+(k%3)*.42f),.36f,.26f,.38f,k%2==0?Part.Panel:Part.Red);
            foreach(float z in new[]{-3.2f,3.2f}){Rod(M(259.95f,0,z),M(259.95f,.85f,z),.055f,.055f,Part.LineYellow,9);}
        }

        // ---- Drawn straight into the pictures' meshes: roofs, leaves and weeds ----

        private static void DrawClutter(Func<Part,float,float,MapBuilder> on)
        {
            foreach(var h in buildings)if(h.Solid&&h.Shape!=Shape.Cottage)Roof(h,part=>on(part,(h.X0+h.X1)*.5f,(h.Z0+h.Z1)*.5f));
            foreach(var t in trees)Fallen(t,on);
        }
        private static void DrawClutterRoofs(int from,int to,Func<Part,float,float,MapBuilder> on)
        {
            for(int i=from;i<to;i++){var h=buildings[i];if(h.Solid&&h.Shape!=Shape.Cottage)Roof(h,part=>on(part,(h.X0+h.X1)*.5f,(h.Z0+h.Z1)*.5f));}
        }
        private static void DrawClutterTrees(int from,int to,Func<Part,float,float,MapBuilder> on)
        {
            for(int i=from;i<to;i++)Fallen(trees[i],on);
        }
        private static void Roof(Building h,Func<Part,MapBuilder> B)
        {
            var d=new Dice(h.Seed*13+7);float top=h.Top,x0=h.X0+.9f,x1=h.X1-.9f,z0=h.Z0+.9f,z1=h.Z1-.9f;if(x1-x0<4||z1-z0<4)return;
            var metal=B(Part.Metal);bool low=h.Floors<8;
            // Rail on the parapet: posts and two bars, seen against the sky from below.
            if(h.Seed%3!=1)
            {
                float y=top+.95f;var corner=new[]{new Vector3(h.X0+.08f,y,h.Z0+.08f),new Vector3(h.X1-.08f,y,h.Z0+.08f),new Vector3(h.X1-.08f,y,h.Z1-.08f),new Vector3(h.X0+.08f,y,h.Z1-.08f)};
                for(int k=0;k<4;k++)
                {
                    Vector3 a=corner[k],b=corner[(k+1)%4];foreach(float up in new[]{.28f,.55f})metal.Rod(a+Vector3.up*up,b+Vector3.up*up,.022f,.022f,5,false);
                    int n=Math.Max(2,(int)((b-a).magnitude/2.2f));for(int i=0;i<n;i++){var p=a+(b-a)*(i/(float)n);metal.Rod(p,p+Vector3.up*.55f,.022f,.022f,4,false);}
                }
            }
            // Vents that turn in the wind, a duct on feet, dishes and an antenna near the edge; on the highest roof there is.
            if(SetBack(h,out float l,out float r,out float n0,out float f0)){x0=l+.7f;x1=r-.7f;z0=n0+.7f;z1=f0-.7f;top+=FloorHeight;if(x1-x0<4||z1-z0<4)return;}
            for(int k=0;k<2+d.Index(3);k++)
            {
                var p=new Vector3(d.Range(x0,x1),top,d.Range(z0,z1));metal.Rod(p,p+Vector3.up*.75f,.14f,.14f,8,false);metal.Rod(p+Vector3.up*.75f,p+Vector3.up*.95f,.20f,.27f,9,false);metal.Rod(p+Vector3.up*.95f,p+Vector3.up*1.12f,.27f,.06f,9);
            }
            {
                bool along=x1-x0>z1-z0;float at=along?d.Range(z0+.5f,z1-.5f):d.Range(x0+.5f,x1-.5f),a=(along?x0:z0)+.6f,b=(along?x1:z1)-.6f;a+=d.Next()*(b-a)*.4f;
                if(along)metal.Box(a,b,top+.35f,top+.80f,at-.3f,at+.3f,true);else metal.Box(at-.3f,at+.3f,top+.35f,top+.80f,a,b,true);
                for(float q=a+.3f;q<b;q+=2.5f){if(along)B(Part.Dark).Box(q-.04f,q+.04f,top,top+.36f,at-.26f,at+.26f);else B(Part.Dark).Box(at-.26f,at+.26f,top,top+.36f,q-.04f,q+.04f);}
            }
            if(low)
            {
                // Iconic Seoul green waterproof urethane rooftop floor and stainless water tank on low/mid buildings.
                if(h.Seed%2==0)B(Part.RoofGreen).Quad(new Vector3(x0-.3f,top+.03f,z0-.3f),new Vector3(x0-.3f,top+.03f,z1+.3f),new Vector3(x1+.3f,top+.03f,z1+.3f),new Vector3(x1+.3f,top+.03f,z0-.3f),Vector3.up);
                if(h.Seed%3==0){float wx=d.Range(x0+1f,x1-1f),wz=d.Range(z0+1f,z1-1f);metal.Rod(new Vector3(wx,top+.35f,wz),new Vector3(wx,top+1.85f,wz),.62f,.62f,12);metal.Rod(new Vector3(wx,top+1.85f,wz),new Vector3(wx,top+2.12f,wz),.62f,.15f,12);B(Part.Dark).Box(wx-.55f,wx+.55f,top,top+.35f,wz-.55f,wz+.55f,true);}
            }
            if(low)for(int k=0;k<1+d.Index(3);k++)
            {
                int edge=d.Index(4);float along=d.Next();var p=new Vector3(edge<2?(edge==0?h.X0+.3f:h.X1-.3f):h.X0+.6f+(h.X1-h.X0-1.2f)*along,h.Top+.9f,edge<2?h.Z0+.6f+(h.Z1-h.Z0-1.2f)*along:(edge==2?h.Z0+.3f:h.Z1-.3f));
                if(d.Next()<.55f)
                {
                    // A dish looks to the south-east, up.
                    var way=new Vector3(.55f,.62f,-.56f);metal.Rod(p,p+Vector3.up*.45f,.025f,.025f,5);var c=p+Vector3.up*.5f;B(Part.Trim).Rod(c,c+way*.10f,.06f,.36f,14,false);B(Part.Trim).Rod(c+way*.10f,c+way*.012f,.355f,.055f,14,false);metal.Rod(c-Vector3.up*.2f,c+way*.42f,.012f,.012f,4);metal.Rod(c+way*.38f,c+way*.48f,.035f,.035f,6);
                }
                else
                {
                    metal.Rod(p,p+Vector3.up*2.3f,.02f,.014f,5);var c=p+Vector3.up*2.1f;float turn=d.Next()*3.14f;var way=new Vector3((float)Math.Cos(turn),0,(float)Math.Sin(turn));var across=Vector3.Cross(Vector3.up,way);
                    metal.Rod(c-way*.5f,c+way*.5f,.010f,.010f,4);for(int i=0;i<7;i++){float s=.30f-.025f*i;var q=c+way*(-.45f+i*.15f);metal.Rod(q-across*s,q+across*s,.006f,.006f,3);}
                }
            }
            if(!low)
            {
                // High houses carry a mast with an illuminated aviation obstruction beacon and cooling towers.
                var p=new Vector3((x0+x1)*.5f+d.Range(-1,1),top,(z0+z1)*.5f+d.Range(-1,1));metal.Rod(p,p+Vector3.up*7.5f,.09f,.04f,6);for(int k=1;k<4;k++)metal.Rod(p+Vector3.up*(k*1.9f)-Vector3.right*.4f,p+Vector3.up*(k*1.9f)+Vector3.right*.4f,.02f,.02f,4);B(Part.Red).Rod(p+Vector3.up*7.45f,p+Vector3.up*7.62f,.11f,.11f,8);B(Part.Lamp).Rod(p+Vector3.up*7.62f,p+Vector3.up*7.88f,.12f,.10f,8);
                for(int k=0;k<2;k++){float x=d.Range(x0+1.2f,x1-1.2f),z=d.Range(z0+1.2f,z1-1.2f);B(Part.Trim).Box(x-1.1f,x+1.1f,top+.3f,top+2.4f,z-1.1f,z+1.1f,true);metal.Rod(new Vector3(x,top+2.4f,z),new Vector3(x,top+2.75f,z),.8f,.9f,14);B(Part.Dark).Rod(new Vector3(x,top+2.74f,z),new Vector3(x,top+2.76f,z),.8f,.8f,14);}
            }
        }
        private static Dictionary<(int,int),List<Building>> clutterShopGrid;
        private static void PrepareClutterShopGrid()
        {
            const float cell=64;
            var grid=new Dictionary<(int,int),List<Building>>();
            foreach(var h in buildings)if(h.Solid&&h.Shops!=0)
            {
                int x0=(int)Math.Floor((h.X0-7)/cell),x1=(int)Math.Floor((h.X1+7)/cell),z0=(int)Math.Floor((h.Z0-7)/cell),z1=(int)Math.Floor((h.Z1+7)/cell);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){if(!grid.TryGetValue((x,z),out var l))grid.Add((x,z),l=new List<Building>());l.Add(h);}
            }
            clutterShopGrid=grid;
        }
        private static void ClearClutterShopGrid()=>clutterShopGrid=null;
        // Shops put their sacks and cartons out at the trees along the kerb, where the cart of the town picks them up. Not in the streets of offices only.
        private static void Rubbish(Tree t,Func<Part,float,float,MapBuilder> on)
        {
            var d=new Dice((int)(t.Foot.x*53)*17^(int)(t.Foot.z*91));if(d.Next()>.16f)return;
            // Towards the wall is where people walk: everything lies along the kerb.
            double kerb=SpatialCity.Curb(t.Foot.x,t.Foot.z,out double kx,out double kz);if(kerb>-.3||kerb<-1.6)return;
            bool shops=false;
            var grid=clutterShopGrid;
            if(grid!=null)
            {
                int cx=(int)Math.Floor(t.Foot.x/64f),cz=(int)Math.Floor(t.Foot.z/64f);
                if(grid.TryGetValue((cx,cz),out var list))foreach(var h in list)if(h.X0-7<t.Foot.x&&h.X1+7>t.Foot.x&&h.Z0-7<t.Foot.z&&h.Z1+7>t.Foot.z){shops=true;break;}
            }
            else foreach(var h in buildings)if(h.Solid&&h.Shops!=0&&h.X0-7<t.Foot.x&&h.X1+7>t.Foot.x&&h.Z0-7<t.Foot.z&&h.Z1+7>t.Foot.z){shops=true;break;}
            if(!shops)return;
            bool alongZ=Math.Abs(kx)>Math.Abs(kz);int count=2+d.Index(4);float at=.85f,side=d.Next()<.5f?-1:1;
            for(int k=0;k<count;k++)
            {
                float off=(d.Next()-.5f)*.24f,s=side*at;var p=new Vector3(t.Foot.x+(alongZ?off:s),Base,t.Foot.z+(alongZ?s:off));if(SpatialCity.Curb(p.x,p.z,out _,out _)>-.2)return;
                if(d.Next()<.66f)
                {
                    // A sack that sags under its own weight, tied at the top and leaning a little.
                    float r=d.Range(.17f,.25f),high=r*d.Range(1.5f,2.0f);var lean=new Vector3(d.Next()-.5f,0,d.Next()-.5f)*(r*.5f);var b=on(d.Next()<.6f?Part.Trim:Part.Dark,p.x,p.z);
                    var ring=new[]{(0f,.72f),(.10f,.95f),(.34f,1f),(.62f,.80f),(.82f,.42f),(.90f,.13f),(1.08f,.24f)};
                    for(int q=0;q+1<ring.Length;q++)b.Rod(p+lean*ring[q].Item1+Vector3.up*(high*ring[q].Item1),p+lean*ring[q+1].Item1+Vector3.up*(high*ring[q+1].Item1),r*ring[q].Item2,r*ring[q+1].Item2,9,q==ring.Length-2);
                    at+=r*1.75f;
                }
                else
                {
                    // Cartons, some folded flat and stacked.
                    float w=d.Range(.18f,.27f),l=d.Range(.15f,.22f),y=d.Next()<.4f?.10f:d.Range(.22f,.40f);on(Part.Wood,p.x,p.z).Box(p.x-(alongZ?l:w),p.x+(alongZ?l:w),p.y,p.y+y,p.z-(alongZ?w:l),p.z+(alongZ?w:l));
                    at+=w*2+.05f;
                }
            }
        }
        // Dry leaves under a tree, most of them against the kerb, and grass that grows in the joints.
        private static void Fallen(Tree t,Func<Part,float,float,MapBuilder> on)
        {
            if(!Raised(t.Foot)||SpatialCity.RingAt(t.Foot.x,t.Foot.z,out _,out _,out _)>-14)return;
            var d=new Dice((int)(t.Foot.x*77)*31^(int)(t.Foot.z*77));int count=8+d.Index(20);
            for(int i=0;i<count;i++)
            {
                double a=d.Next()*6.283,r=.4+2.4*Math.Sqrt(d.Next());float x=t.Foot.x+(float)(Math.Cos(a)*r),z=t.Foot.z+(float)(Math.Sin(a)*r);
                double kerb=SpatialCity.Curb(x,z,out _,out _);float y=kerb>-.05?(kerb>.03?-1:.012f):Base+.008f;if(y<0&&kerb<.4)continue;if(kerb>.4)y=.012f;
                float s=d.Range(.022f,.042f),turn=d.Next()*6.283f,lift=d.Range(0,.018f);var u=new Vector3((float)Math.Cos(turn)*s,0,(float)Math.Sin(turn)*s);var v=new Vector3(-u.z*.7f,lift,u.x*.7f);var p=new Vector3(x,y,z);
                on(d.Next()<.6f?Part.Bark:d.Next()<.5f?Part.Sand:Part.LineYellow,x,z).Quad(p-u,p+v,p+u,p-new Vector3(v.x,-lift*.5f,v.z),Vector3.up);
            }
            Rubbish(t,on);
            for(int k=0;k<2+d.Index(3);k++)
            {
                double a=d.Next()*6.283;float r=d.Range(.38f,.6f),x=t.Foot.x+(float)Math.Cos(a)*r,z=t.Foot.z+(float)Math.Sin(a)*r;if(SpatialCity.Curb(x,z,out _,out _)>-.1)continue;
                on(Part.Leaves,x,z).Weed(new Vector3(x,Base,z),d.Range(.09f,.20f),d.Next);
            }
        }
    }
}
