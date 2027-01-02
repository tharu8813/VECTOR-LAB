using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What the great places of the centre are drawn with: fronts with depth, arches, and the wooden houses of a palace with their painted
    // beams, brackets, rafters and roofs of tiles. Things that only tell from near are kept apart, so that they come and go with the eye.
    public static partial class SpatialCityScenery
    {
        private readonly struct Work_{public readonly float X,Z;public readonly bool Fine;public readonly Action<Func<Part,MapBuilder>> Draw;public Work_(float x,float z,bool fine,Action<Func<Part,MapBuilder>> draw){X=x;Z=z;Fine=fine;Draw=draw;}}
        private static readonly List<Work_> works=new List<Work_>();
        private static void Work(float x,float z,bool fine,Action<Func<Part,MapBuilder>> draw)=>works.Add(new Work_(x,z,fine,draw));
        private static void DrawWorks(Func<Part,float,float,bool,MapBuilder> on){foreach(var w in works)w.Draw(p=>on(p,w.X,w.Z,w.Fine));}

        // Floors above the ground that somebody can walk on: level, or a ramp where there are steps. High at the end to which "Way" points: 0 -x, 1 +x, 2 -z, 3 +z, -1 level.
        private readonly struct Raise{public readonly float X0,X1,Z0,Z1,Low,High;public readonly int Way;public Raise(float x0,float x1,float z0,float z1,float low,float high,int way){X0=x0;X1=x1;Z0=z0;Z1=z1;Low=low;High=high;Way=way;}}
        private static readonly List<Raise> raises=new List<Raise>();
        // The highest of them that somebody at this height stands on; NaN on the open ground.
        public static double RaisedFloor(double x,double y,double z)
        {
            if(!SpatialCity.Seoul)return double.NaN;Lay();if(raises.Count==0)return double.NaN;double best=double.NaN;foreach(var r in raises)
            {
                if(x<r.X0||x>r.X1||z<r.Z0||z>r.Z1)continue;double t=r.Way<0?1:r.Way==0?(r.X1-x)/(r.X1-r.X0):r.Way==1?(x-r.X0)/(r.X1-r.X0):r.Way==2?(r.Z1-z)/(r.Z1-r.Z0):(z-r.Z0)/(r.Z1-r.Z0),h=Base+r.Low+(r.High-r.Low)*t;
                if(h<y+1.3&&!(best>=h))best=h;
            }
            return best;
        }
        // Lamps that shine on the great places, or in their halls. Always: by day as well.
        public readonly struct Glow_{public readonly Vector3 At,Way;public readonly float Strength,Reach,Angle;public readonly bool Always;public readonly Vector3 Tone;public Glow_(Vector3 at,Vector3 way,float strength,float reach,float angle,Vector3 tone,bool always){At=at;Way=way;Strength=strength;Reach=reach;Angle=angle;Tone=tone;Always=always;}}
        private static readonly List<Glow_> glows=new List<Glow_>();
        public static IReadOnlyList<Glow_> Glows{get{Lay();return glows;}}
        private static readonly Vector3 Warm=new Vector3(1,.80f,.52f),Pale=new Vector3(1,.93f,.82f);
        private static void Shine(float x,float y,float z,float tx,float ty,float tz,float strength,float reach=34,float angle=70,Vector3? tone=null,bool always=false)=>glows.Add(new Glow_(new Vector3(x,Base+y,z),new Vector3(tx-x,ty-y,tz-z).normalized,strength,reach,angle,tone??Warm,always));

        // Pieces of a picture, by its dots from the top left: 2048 by 2048.
        private readonly struct Patch{public readonly float U0,U1,V0,V1;public Patch(float x,float y,float w,float h,float inset=1.5f){U0=(x+inset)/2048;U1=(x+w-inset)/2048;V1=1-(y+inset)/2048;V0=1-(y+h-inset)/2048;}}
        private static readonly Patch ArmPatch=new Patch(1536,1536,512,128),ArmEnd=new Patch(1536,1664,128,128),GreenPatch=new Patch(1672,1672,112,112),RafterEnd=new Patch(1792,1664,128,128),RedPatch=new Patch(1928,1672,112,112),CarpetPatch=new Patch(1536,1792,512,256),CeilingPatch=new Patch(1024,1536,512,512),PeaksPatch=new Patch(0,1536,1024,512),
            DoorPatch=new Patch(0,448,1024,768),LeafPatch=new Patch(0,448,256,768),WindowPatch=new Patch(1024,448,512,768),GatePatch=new Patch(1536,448,512,768);
        private static Patch BeamPatch(int bay)=>new Patch((bay&1)*1024,0,1024,192);

        // Kept free: stairs of the underground, houses that one can enter, ways into stations.
        private static bool Taken(float x,float z,float r)
        {
            foreach(var e in SpatialCityEntrances.All)if(e.Across){var o=e.Station.Across;if(x+r>o.X0-.1f&&x-r<o.X1+.1f&&z+r>o.Z0-.1f&&z-r<o.Z1+.1f)return true;}
            foreach(var v in SpatialCityVenues.All)if(!v.Loose&&x+r>v.GX0-.2f&&x-r<v.GX1+.2f&&z+r>v.GZ0-.2f&&z-r<v.GZ1+.2f)return true;return SpatialCityEntrances.Before(x,z);
        }
        private static void Light(float x,float z,Vector3 way,float tall=PathLamp,float reach=.45f){if(!Taken(x,z,1))Lamp(new Vector3(x,Base,z),way,tall,reach);}

        // One front of something: along it from left to right for those who look at it, up, and out of it.
        private sealed class Face
        {
            private readonly Func<Part,MapBuilder> on;public readonly Vector3 O,R,N;
            public Face(Func<Part,MapBuilder> on,Vector3 o,int side){this.on=on;O=o;N=MapBuilder.Normal(side);R=Vector3.Cross(Vector3.up,N*-1);}
            public Face At(float a,float y,float d)=>new Face(on,O+R*a+Vector3.up*y+N*d,R,N);
            private Face(Func<Part,MapBuilder> on,Vector3 o,Vector3 r,Vector3 n){this.on=on;O=o;R=r;N=n;}
            public MapBuilder On(Part p)=>on(p);
            public Vector3 P(float a,float y,float d)=>O+R*a+Vector3.up*y+N*d;
            public void Box(Part part,float a0,float a1,float y0,float y1,float d0,float d1,bool bottom=true)
            {var p=P(a0,y0,d0);var q=P(a1,y1,d1);on(part).Box(Math.Min(p.x,q.x),Math.Max(p.x,q.x),p.y,q.y,Math.Min(p.z,q.z),Math.Max(p.z,q.z),bottom);}
            public void Quad(Part part,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 way)=>on(part).Quad(a,b,c,d,way);
            public void Picture(Part part,in Patch u,float a0,float a1,float y0,float y1,float d)=>on(part).Quad(P(a0,y0,d),P(a0,y1,d),P(a1,y1,d),P(a1,y0,d),N,new Vector3(u.U0,u.V0,0),new Vector3(u.U0,u.V1,0),new Vector3(u.U1,u.V1,0),new Vector3(u.U1,u.V0,0));
            // A piece of wood, painted all round.
            public void Painted(in Patch u,float a0,float a1,float y0,float y1,float d0,float d1)
            {
                var b=on(Part.Dancheong);Vector3 x0=new Vector3(u.U0,u.V0,0),x1=new Vector3(u.U0,u.V1,0),x2=new Vector3(u.U1,u.V1,0),x3=new Vector3(u.U1,u.V0,0);
                b.Quad(P(a0,y0,d1),P(a0,y1,d1),P(a1,y1,d1),P(a1,y0,d1),N,x0,x1,x2,x3);b.Quad(P(a0,y0,d0),P(a0,y0,d1),P(a1,y0,d1),P(a1,y0,d0),Vector3.down,x0,x1,x2,x3);
                bool deep=d1-d0>a1-a0;b.Quad(P(a0,y0,d0),P(a0,y1,d0),P(a0,y1,d1),P(a0,y0,d1),R*-1,x0,x1,x2,x3);b.Quad(P(a1,y0,d0),P(a1,y1,d0),P(a1,y1,d1),P(a1,y0,d1),R,x0,x1,x2,x3);if(deep)b.Quad(P(a0,y1,d0),P(a0,y1,d1),P(a1,y1,d1),P(a1,y1,d0),Vector3.up,x0,x1,x2,x3);
            }
            public void Rod(Part part,Vector3 a,Vector3 b,float ra,float rb,int sides=8,bool cap=false)=>on(part).Rod(a,b,ra,rb,sides,cap);
        }
        // The four sides of a rectangle, each with its middle at the ground of the floor.
        private static IEnumerable<(int Side,Vector3 Middle,float Half)> Sides(float x0,float x1,float z0,float z1,float y)
        {float mx=(x0+x1)*.5f,mz=(z0+z1)*.5f;yield return (2,new Vector3(mx,y,z0),(x1-x0)*.5f);yield return (3,new Vector3(mx,y,z1),(x1-x0)*.5f);yield return (0,new Vector3(x0,y,mz),(z1-z0)*.5f);yield return (1,new Vector3(x1,y,mz),(z1-z0)*.5f);}

        // ---- arches ----

        // A wall with vaulted ways through it, from "a0" to "a1" along the front and "deep" behind it. Each way: its middle, half its width, and where its round part begins.
        private static void Vaulted(Func<Part,MapBuilder> on,Vector3 o,int side,float a0,float a1,float top,float deep,Part stone,Part ring,params (float At,float Half,float Spring)[] ways)
        {
            var front=new Face(on,o,side);const int parts=20;foreach(bool back in new[]{false,true})
            {
                float d=back?-deep:0;var way=back?front.N*-1:front.N;float at=a0;foreach(var w in ways)
                {
                    front.Quad(stone,front.P(at,0,d),front.P(at,top,d),front.P(w.At-w.Half,top,d),front.P(w.At-w.Half,0,d),way);at=w.At+w.Half;
                    for(int k=0;k<parts;k++)
                    {
                        double t0=Math.PI*(1-k/(double)parts),t1=Math.PI*(1-(k+1)/(double)parts);float p=w.At+(float)Math.Cos(t0)*w.Half,q=w.At+(float)Math.Cos(t1)*w.Half,y0=w.Spring+(float)Math.Sin(t0)*w.Half,y1=w.Spring+(float)Math.Sin(t1)*w.Half;
                        front.Quad(stone,front.P(p,y0,d),front.P(p,top,d),front.P(q,top,d),front.P(q,y1,d),way);
                        // The skin of the vault, seen from below.
                        if(!back)front.Quad(stone,front.P(p,y0,0),front.P(q,y1,0),front.P(q,y1,-deep),front.P(p,y0,-deep),front.R*-(float)Math.Cos((t0+t1)*.5)+Vector3.up*-(float)Math.Sin((t0+t1)*.5));
                    }
                    if(!back)foreach(int e in new[]{-1,1})front.Quad(stone,front.P(w.At+e*w.Half,0,0),front.P(w.At+e*w.Half,w.Spring,0),front.P(w.At+e*w.Half,w.Spring,-deep),front.P(w.At+e*w.Half,0,-deep),front.R*-e);
                    // Cut stones round the opening, with joints between them.
                    const int stones=13;float wide=w.Half*.24f+.16f,b0=w.Half;for(int k=0;k<stones;k++)
                    {
                        double t0=Math.PI*(k+.03)/stones,t1=Math.PI*(k+.97)/stones;float o1=k==stones/2?wide*1.35f:wide,rise=back?-.05f:.05f;Vector3 V(double t,float r,float f)=>front.P(w.At-(float)Math.Cos(t)*r,w.Spring+(float)Math.Sin(t)*r,d+f);
                        front.Quad(ring,V(t0,b0,rise),V(t0,b0+o1,rise),V(t1,b0+o1,rise),V(t1,b0,rise),way);front.Quad(ring,V(t0,b0+o1,0),V(t0,b0+o1,rise),V(t1,b0+o1,rise),V(t1,b0+o1,0),front.R*-(float)Math.Cos((t0+t1)*.5)+Vector3.up*(float)Math.Sin((t0+t1)*.5));
                        front.Quad(ring,V(t0,b0,0),V(t0,b0+o1,0),V(t0,b0+o1,rise),V(t0,b0,rise),front.R*-1);front.Quad(ring,V(t1,b0,0),V(t1,b0+o1,0),V(t1,b0+o1,rise),V(t1,b0,rise),front.R);front.Quad(ring,V(t0,b0,-.02f),V(t0,b0,rise),V(t1,b0,rise),V(t1,b0,-.02f),front.R*(float)Math.Cos((t0+t1)*.5)+Vector3.up*-(float)Math.Sin((t0+t1)*.5));
                    }
                }
                front.Quad(stone,front.P(at,0,d),front.P(at,top,d),front.P(a1,top,d),front.P(a1,0,d),way);
            }
            foreach(int e in new[]{-1,1}){float a=e<0?a0:a1;front.Quad(stone,front.P(a,0,0),front.P(a,top,0),front.P(a,top,-deep),front.P(a,0,-deep),front.R*e);}
        }

        // ---- a roof of tiles ----

        // Its slopes hang through and its corners rise. "Hip": how far up its ends slope before they stand upright; 1 is a roof that slopes on all sides.
        private sealed class TileRoof
        {
            public float X0,X1,Z0,Z1,Y,Rise,Lift,Hip=.52f;public bool Through;
            public bool AlongX=>X1-X0>=Z1-Z0;public float L=>(AlongX?X1-X0:Z1-Z0)*.5f;public float D=>(AlongX?Z1-Z0:X1-X0)*.5f;
            public float Height(float v)=>Rise*(.60f*v+.40f*v*v);public float Long(float v)=>L-D*Math.Min(v,Hip);
            // The place on a slope: along the eaves from the middle, up from 0 to 1; which slope, and whether at the end.
            public Vector3 At(float along,float v,int s,bool end)
            {
                float most=end?D*(1-v):Long(v),u=most>.01f?Math.Max(-1,Math.Min(1,along/most)):0,a=end?s*Long(v):along,c=end?along:s*D*(1-v),bend=(float)Math.Pow(Math.Abs(u),4.5)*(1-v)*(1-v),o=bend*Lift*.45f;
                // The corners swing out as well.
                float oa=end?s*o:Math.Abs(u)>.6f?Math.Sign(u)*o*(Math.Abs(u)-.6f)/.4f:0,oc=!end?s*o:Math.Abs(u)>.6f?Math.Sign(u)*o*(Math.Abs(u)-.6f)/.4f:0;a+=oa;c+=oc;
                float mx=(X0+X1)*.5f,mz=(Z0+Z1)*.5f;return new Vector3(mx+(AlongX?a:c),Base+Y+Height(v)+bend*Lift,mz+(AlongX?c:a));
            }
            public Vector3 Way(int s,bool end)=>end==AlongX?new Vector3(s,0,0):new Vector3(0,0,s);
            public float Half(bool end)=>end?D:L;
        }
        // "over": how far the eaves reach beyond the beams, "wall": the height at which the boards under them meet the house.
        private static void DrawRoof(Func<Part,MapBuilder> on,TileRoof r,float over)
        {
            const int nu=20,nv=7;foreach(int s in new[]{-1,1})foreach(bool end in new[]{false,true})
            {
                float top=end?r.Hip:1,half=r.Half(end);var p=new Vector3[nv+1,nu+1];var where=new Vector3[nv+1,nu+1];for(int k=0;k<=nv;k++)
                {
                    float v=top*k/nv,most=end?r.D*(1-v):r.Long(v);for(int i=0;i<=nu;i++){double q=-1+2.0*i/nu;float a=most*(float)(Math.Sign(q)*(1-Math.Pow(1-Math.Abs(q),1.5)));p[k,i]=r.At(a,v,s,end);where[k,i]=new Vector3(a,(k==0?0:where[k-1,i].y+(p[k,i]-p[k-1,i]).magnitude),0);}
                }
                if(end&&r.Hip>=.999f)for(int i=0;i<=nu;i++)p[nv,i]=r.At(0,1,s,true);
                on(Part.Giwa).Sheet(p,Vector3.up+r.Way(s,end)*.5f,(k,i)=>where[k,i]);
                // The painted boards below, from the edge to the beams, and the ends of the tiles.
                float inner=r.Through?.999f:Math.Min(.9f*top,(over+.35f)/r.D);var under=new Vector3[4,nu+1];for(int k=0;k<4;k++)for(int i=0;i<=nu;i++){float v=inner*k/3;double q=-1+2.0*i/nu;float a=(end?r.D*(1-v):r.L-r.D*v)*(float)(Math.Sign(q)*(1-Math.Pow(1-Math.Abs(q),1.5)));under[k,i]=r.At(a,v,s,end)+Vector3.up*-.30f;where[k,i]=new Vector3(a/4.8f,0,0);}
                on(Part.Dancheong).Sheet(under,Vector3.down,(k,i)=>new Vector3(where[k,i].x,1-(1406-188*k/3f)/2048,0));
                var edge=new Vector3[2,nu+1];for(int i=0;i<=nu;i++){edge[0,i]=under[0,i]+Vector3.up*-.02f;edge[1,i]=p[0,i]+Vector3.up*.03f;}on(Part.Dancheong).Sheet(edge,r.Way(s,end),(k,i)=>new Vector3(where[0,i].x,1-(k==0?1534:1410)/2048f,0));
            }
            // Upright ends of boards under a white ridge.
            float g=r.Long(1);if(r.Hip<.999f)foreach(int s in new[]{-1,1})
            {
                const int parts=5;Vector3 G(float v,int c){var q=r.At(0,v,s,true);float side=c*r.D*(1-v),mx=(r.X0+r.X1)*.5f,mz=(r.Z0+r.Z1)*.5f,a=s*(g-.45f);return new Vector3(mx+(r.AlongX?a:side),Base+r.Y+r.Height(v)-.06f,mz+(r.AlongX?side:a));}var way=r.Way(s,true);
                for(int k=0;k<parts;k++){float v0=r.Hip+(1-r.Hip)*k/parts,v1=r.Hip+(1-r.Hip)*(k+1)/parts;on(Part.Lacquer).Quad(G(v0,-1),G(v0,1),G(v1,1),G(v1,-1),way);foreach(int c in new[]{-1,1}){var low=G(v0,c)+way*.12f;var high=G(v1,c)+way*.12f;on(Part.Dancheong).Quad(low,high,high+Vector3.up*-.55f,low+Vector3.up*-.55f,way,new Vector3(GreenPatch.U0,GreenPatch.V0,0),new Vector3(GreenPatch.U1,GreenPatch.V0,0),new Vector3(GreenPatch.U1,GreenPatch.V1,0),new Vector3(GreenPatch.U0,GreenPatch.V1,0));}}
            }
            // Ridges: plastered white with a line of tiles on top.
            void Ridge(IReadOnlyList<Vector3> line,float high,float wide)
            {
                for(int k=0;k+1<line.Count;k++)
                {
                    var a=line[k];var b=line[k+1];var d=b-a;var o=Vector3.Cross(Vector3.up,d).normalized*(wide*.5f);var up=Vector3.up*high;foreach(int e in new[]{-1,1})on(Part.Trim).Quad(a+o*e+up*-.4f,b+o*e+up*-.4f,b+o*e+up,a+o*e+up,o*e);
                    on(Part.Dark).Rod(a+up,b+up,wide*.62f,wide*.62f,6,true);foreach(int e in new[]{-1,1})on(Part.Dark).Rod(a+up*.42f+o*e*1.02f,b+up*.42f+o*e*1.02f,.028f,.028f,4,false);
                }
                foreach(int e in new[]{0,1}){var a=e==0?line[0]:line[line.Count-1];var b=e==0?line[1]:line[line.Count-2];var d=(a-b).normalized;var o=Vector3.Cross(Vector3.up,d).normalized*(wide*.5f);on(Part.Trim).Quad(a+o+Vector3.up*(high*-.4f),a-o+Vector3.up*(high*-.4f),a-o+Vector3.up*high,a+o+Vector3.up*high,d);}
            }
            var ridge=new List<Vector3>();for(int k=0;k<=8;k++){float a=g*(-1+k/4f);var p=r.At(0,1,1,false);var along=r.AlongX?Vector3.right:Vector3.forward;ridge.Add(p+along*a+Vector3.up*(.28f*(float)Math.Pow(Math.Abs(a)/Math.Max(.1f,g),3)));}if(g>.5f)Ridge(ridge,.52f,.40f);
            foreach(int s in new[]{-1,1})foreach(int c in new[]{-1,1})
            {
                var hip=new List<Vector3>();float reach=Math.Min(1,r.Hip);for(int k=0;k<=8;k++){float v=.05f+(reach-.05f)*k/8;hip.Add(r.At(c*r.D*(1-v),v,s,true));}Ridge(hip,.30f,.34f);
                if(r.Hip<.999f){var fall=new List<Vector3>();for(int k=0;k<=5;k++){float v=r.Hip-.12f+(1.12f-r.Hip)*k/5;fall.Add(r.At(s*(g-.02f),Math.Min(1,v),c,false));}Ridge(fall,.34f,.34f);}
            }
        }
        // What is seen of a roof only from near: every roll of tiles, the rafters with their painted ends, and the beasts on its hips.
        private static void DrawRoofNear(Func<Part,MapBuilder> on,TileRoof r,float over,int beasts,bool rafters=true)
        {
            foreach(int s in new[]{-1,1})foreach(bool end in new[]{false,true})
            {
                float half=r.Half(end),top=end?r.Hip:1;var way=r.Way(s,end);var side=Vector3.Cross(Vector3.up,way);
                for(float a=(float)Math.Ceiling((-half+.12f)/.3f-.5f)*.3f+.15f;a<half-.10f;a+=.3f)
                {
                    // Straight up until the hip cuts it off.
                    float last=top;if(end)last=Math.Min(last,1-Math.Abs(a)/r.D);else if(Math.Abs(a)>r.Long(1))last=Math.Min(top,(r.L-Math.Abs(a))/r.D);if(last<.04f)continue;int parts=last>.5f?6:last>.2f?4:2;var p=new Vector3[parts+1,4];
                    for(int k=0;k<=parts;k++){var m=r.At(a,last*k/parts,s,end);var q=r.At(a,Math.Min(1,last*k/parts+.02f),s,end)-r.At(a,last*k/parts,s,end);var up=Vector3.Cross(q,side).normalized;if(up.y<0)up=up*-1;for(int i=0;i<4;i++){double t=Math.PI*(.02+.96*i/3);p[k,i]=m+side*((float)Math.Cos(t)*.080f)+up*((float)Math.Sin(t)*.085f-.004f);}}
                    float length=(p[parts,0]-p[0,0]).magnitude;on(Part.Giwa).Sheet(p,Vector3.up+way*.5f,(k,i)=>new Vector3(.12f+.02f*i,length*k/parts,0));
                    on(Part.Dark).Disc((p[0,0]+p[0,3])*.5f+way*.012f+Vector3.up*.030f,way,.075f,8);
                }
                if(!rafters)continue;float inner=(over+.30f)/r.D,mid=over*.36f/r.D;
                for(float a=(float)Math.Ceiling((-half+.3f)/.44f)*.44f;a<half-.2f;a+=.44f)
                {
                    float limit=end?1-Math.Abs(a)/r.D:(r.L-Math.Abs(a))/r.D;if(limit<mid+.02f)continue;float into=Math.Min(inner,limit);var low=Vector3.up*-.42f;var from=r.At(a,into,s,end)+low;var to=r.At(a,mid,s,end)+low;var tip=r.At(a,.05f/r.D+.012f,s,end)+Vector3.up*-.345f;var b=r.At(a,mid+.05f,s,end)+Vector3.up*-.345f;
                    on(Part.Lacquer).Rod(from,to,.085f,.080f,6,false);var d=(to-from).normalized;Medal(to+d*.004f,d,.080f,RafterEnd);
                    // The square ones that carry the edge.
                    var h=Vector3.up*.05f;var o=side*.05f;var g=GreenPatch;void Four(Vector3 q0,Vector3 q1,Vector3 q2,Vector3 q3,Vector3 n)=>on(Part.Dancheong).Quad(q0,q1,q2,q3,n,new Vector3(g.U0,g.V0,0),new Vector3(g.U0,g.V1,0),new Vector3(g.U1,g.V1,0),new Vector3(g.U1,g.V0,0));Four(b-o-h,b+o-h,tip+o-h,tip-o-h,Vector3.down);Four(b-o-h,b-o+h,tip-o+h,tip-o-h,side*-1);Four(b+o-h,b+o+h,tip+o+h,tip+o-h,side);
                    var e_=ArmEnd;on(Part.Dancheong).Quad(tip-o-h,tip-o+h,tip+o+h,tip+o-h,way,new Vector3(e_.U0,e_.V0,0),new Vector3(e_.U0,e_.V1,0),new Vector3(e_.U1,e_.V1,0),new Vector3(e_.U1,e_.V0,0));
                }
                void Medal(Vector3 at,Vector3 n,float size,Patch u){var x=side*size;var y=Vector3.Cross(n,side)*size;on(Part.Dancheong).Quad(at-x-y,at-x+y,at+x+y,at+x-y,n,new Vector3(u.U0,u.V0,0),new Vector3(u.U0,u.V1,0),new Vector3(u.U1,u.V1,0),new Vector3(u.U1,u.V0,0));}
            }
            float g_=r.Long(1);foreach(int s in new[]{-1,1})
            {
                var end=r.At(0,1,1,false)+(r.AlongX?Vector3.right:Vector3.forward)*(s*(g_-.25f));if(g_>.5f)on(Part.Giwa).Figure(SpatialCitySculpture.Ridge,end+Vector3.up*.30f,r.AlongX?(s>0?(float)Math.PI*.5f:-(float)Math.PI*.5f):s>0?0:(float)Math.PI,Math.Min(1.25f,.55f+r.Rise*.14f));
                foreach(int c in new[]{-1,1})
                {
                    Vector3 On_(float v)=>r.At(c*r.D*(1-v),v,s,true);var tip=On_(.05f);var in_=On_(.12f)-tip;float turn=(float)Math.Atan2(in_.x,in_.z);on(Part.Giwa).Figure(SpatialCitySculpture.Dragon,tip+Vector3.up*.16f,turn,1.15f);
                    float length=0,step=.55f;for(int k=0;k<beasts;k++){length+=step;float v=.05f+length/(r.D*1.55f);if(v>r.Hip-.14f)break;var at=On_(v);on(Part.Giwa).Figure(SpatialCitySculpture.Beast,at+Vector3.up*.42f,turn,.92f);}
                }
            }
        }

        // ---- houses of wood ----

        // How each bay between two posts is closed.
        private enum Bay { Open, Doors, Window, Way, Plank }
        // Posts on round stones with painted beams over them, brackets, and the roof. "bay" tells for the side and the number of the bay, from the left, what is in it.
        private static void WoodHouse(float x0,float x1,float z0,float z1,float from,float high,int nx,int nz,float rise,float over,int tiers,Func<int,int,Bay> bay,float hip=.52f,int beasts=5,float post=.24f,float beam=.62f,bool ceiling=true)
        {
            float mx=(x0+x1)*.5f,mz=(z0+z1)*.5f,top=from+high,zone=.18f+.27f*tiers;var roof=new TileRoof{X0=x0-over,X1=x1+over,Z0=z0-over,Z1=z1+over,Y=top+zone-.10f*over+.25f,Rise=rise,Lift=over*.34f,Hip=hip};
            // The slope passes over the brackets: what is left between them and it is closed by boards.
            float shut=roof.Y+roof.Height(over/roof.D)-.30f-(top+zone),drop=Math.Max(0,shut)*.62f;roof.Y-=drop;shut=Math.Max(.05f,shut-drop)+.10f;
            Work(mx,mz,false,on=>
            {
                foreach(var (side,middle,half) in Sides(x0,x1,z0,z1,Base))
                {
                    var f=new Face(on,middle,side);int n=side>1?nx:nz;float w=2*half/n;
                    for(int i=0;i<n;i++)
                    {
                        float a=-half+i*w,c=a+w,p=a+post,q=c-post;f.Painted(BeamPatch(i),p-.05f,q+.05f,top-beam,top-.02f,-.17f,.17f);f.On(Part.Dancheong).Quad(f.P(a,top-beam,-.17f),f.P(a,top,-.17f),f.P(c,top,-.17f),f.P(c,top-beam,-.17f),f.N*-1,new Vector3(BeamPatch(i).U0,BeamPatch(i).V0,0),new Vector3(BeamPatch(i).U0,BeamPatch(i).V1,0),new Vector3(BeamPatch(i).U1,BeamPatch(i).V1,0),new Vector3(BeamPatch(i).U1,BeamPatch(i).V0,0));
                        var what=bay(side,i);float low=from+.02f,up=top-beam;if(what==Bay.Doors||what==Bay.Window||what==Bay.Plank)
                        {
                            // Narrow boards over the doors where the posts are tall.
                            float lintel=Math.Min(up,low+Math.Max(2.5f,w*.92f));var u=what==Bay.Doors?DoorPatch:what==Bay.Window?WindowPatch:GatePatch;foreach(float d in new[]{-.05f})f.Picture(Part.Dancheong,u,p-.06f,q+.06f,low,lintel,d);
                            f.On(Part.Dancheong).Quad(f.P(p-.06f,low,-.11f),f.P(p-.06f,lintel,-.11f),f.P(q+.06f,lintel,-.11f),f.P(q+.06f,low,-.11f),f.N*-1,new Vector3(u.U0,u.V0,0),new Vector3(u.U0,u.V1,0),new Vector3(u.U1,u.V1,0),new Vector3(u.U1,u.V0,0));
                            if(up-lintel>.12f){f.Box(Part.Lacquer,p-.06f,q+.06f,lintel,lintel+.12f,-.12f,.05f);var l=new Patch(0,474,1024,250);if(up-lintel>.3f){f.Picture(Part.Dancheong,l,p-.06f,q+.06f,lintel+.12f,up,-.05f);f.On(Part.Lacquer).Quad(f.P(p-.06f,lintel+.12f,-.11f),f.P(p-.06f,up,-.11f),f.P(q+.06f,up,-.11f),f.P(q+.06f,lintel+.12f,-.11f),f.N*-1);}}
                            f.Box(Part.Lacquer,p-.06f,q+.06f,low-.02f,low+.14f,-.12f,.07f);
                        }
                    }
                    // The boards between the brackets, a plank below them and one above.
                    float g=(top+zone-(top+.14f));f.Box(Part.Lacquer,-half-.22f,half+.22f,top-.02f,top+.14f,-.24f,.24f);int repeats=Math.Max(1,(int)Math.Round(half*2/(g*1.05f)));f.On(Part.Dancheong).Quad(f.P(-half,top+.14f,.03f),f.P(-half,top+zone+.20f,.03f),f.P(half,top+zone+.20f,.03f),f.P(half,top+.14f,.03f),f.N,new Vector3(0,1-444/2048f,0),new Vector3(0,1-196/2048f,0),new Vector3(repeats*.125f,1-196/2048f,0),new Vector3(repeats*.125f,1-444/2048f,0));
                    if(shut>.2f)f.Quad(Part.Lacquer,f.P(-half,top+zone+.20f,.03f),f.P(-half,top+zone+shut,.03f),f.P(half,top+zone+shut,.03f),f.P(half,top+zone+.20f,.03f),f.N);
                    f.On(Part.Lacquer).Quad(f.P(-half,top+.14f,-.03f),f.P(-half,top+zone+shut,-.03f),f.P(half,top+zone+shut,-.03f),f.P(half,top+.14f,-.03f),f.N*-1);
                }
                for(int i=0;i<=nx;i++)for(int k=0;k<=nz;k++){if(i>0&&i<nx&&k>0&&k<nz)continue;var foot=new Vector3(x0+(x1-x0)*i/nx,Base+from,z0+(z1-z0)*k/nz);on(Part.Lacquer).Rod(foot+Vector3.up*.16f,foot+Vector3.up*(high-.02f),post,post*.94f,14,false);on(Part.Ashlar).Rod(foot,foot+Vector3.up*.17f,post*1.75f,post*1.35f,14);}
                if(ceiling)on(Part.Lacquer).Quad(new Vector3(x0,Base+top+.12f,z0),new Vector3(x0,Base+top+.12f,z1),new Vector3(x1,Base+top+.12f,z1),new Vector3(x1,Base+top+.12f,z0),Vector3.down);
                DrawRoof(on,roof,over);
            });
            Work(mx,mz,true,on=>
            {
                // Brackets: arms that cross and reach further out with every tier, blocks on their ends.
                foreach(var (side,middle,half) in Sides(x0,x1,z0,z1,Base))
                {
                    var f=new Face(on,middle,side);int n=Math.Max(2,(side>1?nx:nz)*2);for(int i=0;i<=n;i++)
                    {
                        float a=-half+2*half*i/n,y=top+.14f;f.Painted(ArmEnd,a-.17f,a+.17f,y,y+.13f,-.17f,.17f);for(int t=0;t<tiers;t++)
                        {
                            float d=.24f*t,w=.30f+.12f*(tiers-t),b=y+.13f+.25f*t;f.Painted(ArmPatch,a-w,a+w,b,b+.14f,d-.055f,d+.055f);f.Painted(ArmPatch,a-.06f,a+.06f,b,b+.15f,-.10f,d+.36f);foreach(float e in new[]{-w+.07f,0,w-.07f})f.Painted(ArmEnd,a+e-.075f,a+e+.075f,b+.14f,b+.25f,d-.075f,d+.075f);
                            // A tongue that points down and out.
                            f.Quad(Part.Dancheong,f.P(a-.055f,b+.02f,d+.36f),f.P(a+.055f,b+.02f,d+.36f),f.P(a+.03f,b-.09f,d+.52f),f.P(a-.03f,b-.09f,d+.52f),f.N+Vector3.up);f.Quad(Part.Dancheong,f.P(a-.055f,b,d+.36f),f.P(a+.055f,b,d+.36f),f.P(a+.03f,b-.10f,d+.52f),f.P(a-.03f,b-.10f,d+.52f),Vector3.down);
                        }
                    }
                }
                DrawRoofNear(on,roof,over,beasts);
            });
        }
        // The walls of such a house as somebody meets them; open bays stay open.
        private static void WoodSolids(float x0,float x1,float z0,float z1,float from,float high,int nx,int nz,Func<int,int,Bay> bay,float post=.24f)
        {
            foreach(var (side,middle,half) in Sides(x0,x1,z0,z1,Base))
            {
                var n=MapBuilder.Normal(side);var right=Vector3.Cross(Vector3.up,n*-1);int count=side>1?nx:nz;float w=2*half/count;for(int i=0;i<count;i++)
                {
                    var what=bay(side,i);if(what==Bay.Open||what==Bay.Way)continue;var a=middle+right*(-half+i*w);var b=middle+right*(-half+(i+1)*w);poles.Add(new StaticBoxContact(new Vector3(Math.Min(a.x,b.x)-.12f,Base+from-.4f,Math.Min(a.z,b.z)-.12f),new Vector3(Math.Max(a.x,b.x)+.12f,Base+from+high,Math.Max(a.z,b.z)+.12f)));
                }
            }
            for(int i=0;i<=nx;i++)for(int k=0;k<=nz;k++){if(i>0&&i<nx&&k>0&&k<nz)continue;float x=x0+(x1-x0)*i/nx,z=z0+(z1-z0)*k/nz;poles.Add(new StaticBoxContact(new Vector3(x-post,Base+from-.4f,z-post),new Vector3(x+post,Base+from+3,z+post)));}
        }
        // A base of dressed stone with a rim, that one can stand on.
        private static void Plinth(float x0,float x1,float z0,float z1,float low,float high,bool walk=true,bool solid=true,Part paved=Part.Plaza)
        {
            if(solid)poles.Add(new StaticBoxContact(new Vector3(x0,-.5f,z0),new Vector3(x1,Base+high,z1)));if(walk)raises.Add(new Raise(x0,x1,z0,z1,high,high,-1));
            Work((x0+x1)*.5f,(z0+z1)*.5f,false,on=>
            {
                foreach(var (side,middle,half) in Sides(x0,x1,z0,z1,Base)){var f=new Face(on,middle,side);f.Quad(Part.Ashlar,f.P(-half,low,0),f.P(-half,high-.16f,0),f.P(half,high-.16f,0),f.P(half,low,0),f.N);f.Box(Part.Ashlar,-half-.06f,half+.06f,high-.16f,high-.003f,-.5f,.06f);f.Box(Part.Ashlar,-half-.05f,half+.05f,low,low+.10f,-.1f,.05f,false);}
                on(paved).Quad(new Vector3(x0,Base+high,z0),new Vector3(x0,Base+high,z1),new Vector3(x1,Base+high,z1),new Vector3(x1,Base+high,z0),Vector3.up);
            });
        }
        // Steps up to something, between cheeks of stone. "way" is the side they lead up to, 0 -x, 1 +x, 2 -z, 3 +z; "at" where they end.
        private static void Stair(float a0,float a1,float at,int way,float low,float high,Part part=Part.Ashlar,bool cheeks=true,float tread=.36f)
        {
            int count=Math.Max(1,(int)Math.Ceiling((high-low)/.17f));float run=count*tread,s=way%2==1?-1:1;bool x=way<2;float from=at+s*run;
            for(int k=0;k<count;k++){float p=from-s*k*tread,q=p-s*tread,top=low+(high-low)*(k+1)/count;float l=Math.Min(p,q),h=Math.Max(p,q);if(x)Slab(l,h,low,top-.001f*(count-k),a0,a1,part,false);else Slab(a0,a1,low,top-.001f*(count-k),l,h,part,false);}
            float lo=Math.Min(at,from),hi=Math.Max(at,from);raises.Add(x?new Raise(lo,hi,a0,a1,low,high,way):new Raise(a0,a1,lo,hi,low,high,way));
            // The steps themselves stop a car; nobody on foot, whose floor rises with them.
            for(int k=0;k<count;k++){float p=from-s*k*tread,q=p-s*tread,top=low+(high-low)*(k+1)/count,l=Math.Min(p,q),h=Math.Max(p,q);poles.Add(x?new StaticBoxContact(new Vector3(l,-.5f,a0),new Vector3(h,Base+top,a1)):new StaticBoxContact(new Vector3(a0,-.5f,l),new Vector3(a1,Base+top,h)));}
            if(cheeks)foreach(float c in new[]{a0-.32f,a1})for(int k=0;k<4;k++){float t0=k/4f,t1=(k+1)/4f,p=from+(at-from)*t0,q=from+(at-from)*t1,y=low+(high-low)*t1+.16f;if(x)Slab(Math.Min(p,q),Math.Max(p,q),low,y,c,c+.32f,part,true);else Slab(c,c+.32f,low,y,Math.Min(p,q),Math.Max(p,q),part,true);}
        }
        // A railing of stone: posts with buds, a round rail on little vases. Along x or z at "at".
        private static void StoneRail(bool alongX,float at,float a0,float a1,float y,bool beasts=false)
        {
            if(a1-a0<.6f)return;int n=Math.Max(1,(int)Math.Round((a1-a0)/2.1f));poles.Add(alongX?new StaticBoxContact(new Vector3(a0,Base+y-.3f,at-.12f),new Vector3(a1,Base+y+.95f,at+.12f)):new StaticBoxContact(new Vector3(at-.12f,Base+y-.3f,a0),new Vector3(at+.12f,Base+y+.95f,a1)));
            Vector3 P(float a,float h)=>alongX?new Vector3(a,Base+y+h,at):new Vector3(at,Base+y+h,a);
            Work(alongX?(a0+a1)*.5f:at,alongX?at:(a0+a1)*.5f,false,on=>
            {
                var b=on(Part.Statue);for(int i=0;i<=n;i++){var p=P(a0+(a1-a0)*i/n,0);b.Box(p.x-.13f,p.x+.13f,p.y,p.y+.92f,p.z-.13f,p.z+.13f);b.Box(p.x-.16f,p.x+.16f,p.y+.92f,p.y+1.0f,p.z-.16f,p.z+.16f,true);b.Rod(p+Vector3.up*1.0f,p+Vector3.up*1.10f,.09f,.13f,8,false);b.Rod(p+Vector3.up*1.10f,p+Vector3.up*1.28f,.13f,.03f,8);}
                b.Rod(P(a0,.80f),P(a1,.80f),.085f,.085f,8,false);
            });
            Work(alongX?(a0+a1)*.5f:at,alongX?at:(a0+a1)*.5f,true,on=>
            {
                var b=on(Part.Statue);for(int i=0;i<n;i++)for(int k=1;k<3;k++){var p=P(a0+(a1-a0)*(i+k/3f)/n,0);b.Rod(p,p+Vector3.up*.42f,.10f,.06f,8,false);b.Rod(p+Vector3.up*.42f,p+Vector3.up*.74f,.06f,.15f,8,false);}
                if(beasts)for(int i=0;i<=n;i+=2){var p=P(a0+(a1-a0)*i/n,1.0f);on(Part.Statue).Figure(SpatialCitySculpture.Beast,p,alongX?0:(float)Math.PI*.5f,.95f);}
            });
        }
    }
}
