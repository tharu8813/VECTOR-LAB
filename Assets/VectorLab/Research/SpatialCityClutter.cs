using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What people leave standing around: things on roofs, rubbish put out at the kerb, scooters, cones and
    // works, pipes under the decks of the car park, leaves in the gutters and weeds in the joints.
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
                    if(pick>.40f||SpatialCityStation.Clear(foot.x,foot.z))continue;
                    // Only where nothing else stands.
                    bool taken=false;foreach(var p in poles)if(p.Max.x>foot.x-1.5f&&p.Min.x<foot.x+1.5f&&p.Max.z>foot.z-1.5f&&p.Min.z<foot.z+1.5f){taken=true;break;}
                    if(!taken)foreach(var t in things)if((t.At-foot).sqrMagnitude<3){taken=true;break;}
                    if(!taken)foreach(var s in seats)if(Math.Abs(s.Item1-foot.x)<2&&Math.Abs(s.Item2-foot.z)<2){taken=true;break;}
                    if(taken)continue;
                    if(pick<.15f){Rubbish(foot,along,d);Stop(foot,.45f,.8f,.6f,along);}
                    else if(pick<.29f){int count=1+d.Index(2);for(int k=0;k<count;k++)Scooter(foot+along*((k-(count-1)*.5f)*.95f)-road*.42f,Turned(road,d.Range(-.25f,.25f)),d.Index(4));Stop(foot-road*.42f,.8f,count*.5f,1.0f,along);}
                    else if(pick<.36f)for(int k=0;k<3;k++)Cone(foot+along*((k-1)*1.1f)+road*d.Range(-.1f,.1f));
                    else Works(foot,along,road);
                }
            }
        }
        private static void Stop(Vector3 foot,float deep,float wide,float high,Vector3 along)
        {
            var r=new Vector3(along.x>.5f?wide:deep,0,along.z>.5f?wide:deep);poles.Add(new StaticBoxContact(new Vector3(foot.x-r.x,-.5f,foot.z-r.z),new Vector3(foot.x+r.x,Base+high,foot.z+r.z)));
        }
        private static Vector3 Turned(Vector3 way,float by){float c=(float)Math.Cos(by),s=(float)Math.Sin(by);return new Vector3(way.x*c-way.z*s,0,way.x*s+way.z*c);}
        // Full bags, tied at the top, and flattened boxes beside them, on the evening before they are fetched.
        private static void Rubbish(Vector3 foot,Vector3 along,Dice d)
        {
            var across=Vector3.Cross(Vector3.up,along);int count=2+d.Index(4);
            for(int i=0;i<count;i++)
            {
                var at=foot+along*((i-(count-1)*.5f)*.38f+d.Range(-.06f,.06f))+across*d.Range(-.16f,.16f);float r=d.Range(.17f,.25f),h=r*d.Range(1.5f,2.1f);var top=at+new Vector3(d.Range(-.05f,.05f),h,d.Range(-.05f,.05f));
                var part=d.Next()<.5f?Part.LineWhite:d.Next()<.5f?Part.Dark:Part.Panel;
                Rod(at,at+(top-at)*.22f,r*.80f,r,part,9);Rod(at+(top-at)*.22f,at+(top-at)*.62f,r,r*.86f,part,9);Rod(at+(top-at)*.62f,at+(top-at)*.92f,r*.86f,r*.22f,part,9);Rod(at+(top-at)*.92f,top+Vector3.up*.05f,r*.14f,r*.34f,part,7);
            }
            if(d.Next()<.6f)for(int k=0;k<2+d.Index(3);k++)Lump(foot+along*(count*.19f+.32f)+Vector3.up*(k*.055f)+across*d.Range(-.05f,.05f),along.x>.5f?.44f:.6f,.05f,along.x>.5f?.6f:.44f,Part.Sand);
            if(d.Next()<.45f)Lump(foot-along*(count*.19f+.30f),.36f,d.Range(.26f,.42f),.36f,Part.Sand);
        }
        private static void Cone(Vector3 at)
        {
            Lump(at,.36f,.035f,.36f,Part.Dark);Vector3 P(float y)=>at+Vector3.up*y;float R(float y)=>.135f-.105f*(y-.03f)/.67f;
            Rod(P(.03f),P(.70f),R(.03f),R(.70f),Part.Red,10);Rod(P(.40f),P(.54f),R(.40f)+.004f,R(.54f)+.004f,Part.LineWhite,10);Rod(P(.23f),P(.31f),R(.23f)+.004f,R(.31f)+.004f,Part.LineWhite,10);
        }
        // An opened pavement: sand, the lifted stones in a pile, boards around it.
        private static void Works(Vector3 foot,Vector3 along,Vector3 road)
        {
            float x=along.x>.5f?.95f:.5f,z=along.x>.5f?.5f:.95f;sheets.Add((foot.x-x,foot.x+x,foot.z-z,foot.z+z,Base+.007f,Part.Sand));
            for(int i=0;i<9;i++)Lump(foot+along*(-.55f+(i%3)*.22f)+Vector3.up*(i/3*.062f),along.x>.5f?.2f:.1f,.06f,along.x>.5f?.1f:.2f,Part.Curb);
            foreach(float s in new[]{-1f,1f})
            {
                var end=foot+along*(s*1.15f);var across=Vector3.Cross(Vector3.up,along);
                foreach(float q in new[]{-.42f,.42f}){Rod(end+across*q,end+across*q+Vector3.up*.95f,.02f,.02f,Part.Metal,6);Rod(end+across*q-along*.2f+Vector3.up*.02f,end+across*q+along*.2f+Vector3.up*.02f,.02f,.02f,Part.Metal,6);}
                foreach(float y in new[]{.48f,.78f})for(int k=0;k<6;k++)
                {var c=end+across*((k-2.5f)*.17f)+Vector3.up*y;bits.Add((c,along.x>.5f?new Vector3(.025f,.16f,.17f):new Vector3(.17f,.16f,.025f),k%2==0?Part.LineYellow:Part.Dark));}
                Cone(end+road*.62f);
            }
            Stop(foot,.55f,1.2f,.9f,along);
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
            // Vents that turn in the wind, a duct on feet, dishes and an antenna near the edge.
            for(int k=0;k<2+d.Index(3);k++)
            {
                var p=new Vector3(d.Range(x0,x1),top,d.Range(z0,z1));metal.Rod(p,p+Vector3.up*.75f,.14f,.14f,8,false);metal.Rod(p+Vector3.up*.75f,p+Vector3.up*.95f,.20f,.27f,9,false);metal.Rod(p+Vector3.up*.95f,p+Vector3.up*1.12f,.27f,.06f,9);
            }
            {
                bool along=x1-x0>z1-z0;float at=along?d.Range(z0+.5f,z1-.5f):d.Range(x0+.5f,x1-.5f),a=(along?x0:z0)+.6f,b=(along?x1:z1)-.6f;a+=d.Next()*(b-a)*.4f;
                if(along)metal.Box(a,b,top+.35f,top+.80f,at-.3f,at+.3f,true);else metal.Box(at-.3f,at+.3f,top+.35f,top+.80f,a,b,true);
                for(float q=a+.3f;q<b;q+=2.5f){if(along)B(Part.Dark).Box(q-.04f,q+.04f,top,top+.36f,at-.26f,at+.26f);else B(Part.Dark).Box(at-.26f,at+.26f,top,top+.36f,q-.04f,q+.04f);}
            }
            if(low)for(int k=0;k<1+d.Index(3);k++)
            {
                int edge=d.Index(4);float along=d.Next();var p=new Vector3(edge<2?(edge==0?h.X0+.3f:h.X1-.3f):h.X0+.6f+(h.X1-h.X0-1.2f)*along,top+.9f,edge<2?h.Z0+.6f+(h.Z1-h.Z0-1.2f)*along:(edge==2?h.Z0+.3f:h.Z1-.3f));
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
                // High houses carry a mast with a red lamp and cooling towers.
                var p=new Vector3((x0+x1)*.5f+d.Range(-1,1),top,(z0+z1)*.5f+d.Range(-1,1));metal.Rod(p,p+Vector3.up*7.5f,.09f,.04f,6);for(int k=1;k<4;k++)metal.Rod(p+Vector3.up*(k*1.9f)-Vector3.right*.4f,p+Vector3.up*(k*1.9f)+Vector3.right*.4f,.02f,.02f,4);B(Part.Red).Rod(p+Vector3.up*7.5f,p+Vector3.up*7.75f,.1f,.1f,8);
                for(int k=0;k<2;k++){float x=d.Range(x0+1.2f,x1-1.2f),z=d.Range(z0+1.2f,z1-1.2f);B(Part.Trim).Box(x-1.1f,x+1.1f,top+.3f,top+2.4f,z-1.1f,z+1.1f,true);metal.Rod(new Vector3(x,top+2.4f,z),new Vector3(x,top+2.75f,z),.8f,.9f,14);B(Part.Dark).Rod(new Vector3(x,top+2.74f,z),new Vector3(x,top+2.76f,z),.8f,.8f,14);}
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
            for(int k=0;k<2+d.Index(3);k++)
            {
                double a=d.Next()*6.283;float r=d.Range(.38f,.6f),x=t.Foot.x+(float)Math.Cos(a)*r,z=t.Foot.z+(float)Math.Sin(a)*r;if(SpatialCity.Curb(x,z,out _,out _)>-.1)continue;
                on(Part.Leaves,x,z).Crown(new Vector3(x,Base+.05f,z),.05f,.05f,3,d.Range(.10f,.17f),d.Next);
            }
        }
    }
}
