using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The city bus: the body as it came, a little wider and higher so that people can stand in it, with two doors cut out of its
    // right side, and an inside of its own with seats, poles and buttons. Places are metres from its middle on the ground:
    // x to the right, z ahead.
    public sealed class BusModel
    {
        public const float Wide=1.06f,Tall=1.10f,Half=1.20f,Length=10.55f,High=2.94f,FrontAxle=3.24f,RearAxle=-3.16f;
        public const float Floor=.44f,Raised=.70f,Ceiling=2.44f,Inside=1.09f,Kerb=.15f;
        // The doors along the body, and how high they are.
        public const float FrontFrom=3.90f,FrontTo=4.74f,RearFrom=-2.50f,RearTo=-1.30f,DoorLow=.40f,DoorTop=2.46f;
        public const float DoorX=1.12f;
        public readonly struct Seat{public readonly float X,Z,Y;public Seat(float x,float z,float y=Floor){X=x;Z=z;Y=y;}}
        public static readonly Seat[] Seats=LaySeats();
        // Where people stand, and which way they look: at the windows.
        public static readonly Seat[] Stands={new Seat(.30f,-.75f),new Seat(.34f,1.75f),new Seat(.62f,-.95f),new Seat(.34f,.10f),new Seat(.34f,2.75f),new Seat(.34f,.95f),new Seat(.66f,2.85f),new Seat(.30f,-2.30f),new Seat(.34f,3.35f),new Seat(-.62f,2.95f)};
        // Yellow poles from the floor to the ceiling, and those of them with a button.
        public static readonly (float X,float Z,bool Button)[] Poles={(.44f,3.72f,false),(-.46f,2.62f,true),(.46f,2.55f,true),(-.46f,1.78f,true),(.46f,.94f,true),(-.46f,.10f,true),(.46f,-.62f,true),(-.46f,-1.58f,true),(.70f,-1.22f,true),(.70f,-2.58f,true),(-.46f,-2.56f,true)};
        private static Seat[] LaySeats()
        {
            var list=new List<Seat>();foreach(float z in new[]{2.15f,1.31f,.47f,-.37f,-1.21f,-2.05f})list.Add(new Seat(-.78f,z));foreach(float z in new[]{2.15f,1.31f,.47f})list.Add(new Seat(.78f,z));
            foreach(float x in new[]{-.80f,-.40f,.02f,.42f,.80f})list.Add(new Seat(x,-3.36f,Raised));return list.ToArray();
        }
        // The nearest button to somebody there.
        public static (float X,float Z) Button(double x,double z)
        {var best=Poles[1];double least=1e9;foreach(var p in Poles){if(!p.Button)continue;double d=(p.X-x)*(p.X-x)+(p.Z-z)*(p.Z-z);if(d<least){least=d;best=p;}}return(best.X,best.Z);}
        public const float ButtonHigh=1.38f;
        // The floor under somebody at that place, from the pavement up to the platform at the back.
        public static double Under(double x,double z)
        {
            if(x>Half-.12){double t=Math.Max(0,Math.Min(1,(x-(Half-.12))/.38));t=t*t*(3-2*t);return Floor+(Kerb-Floor)*t;}
            double r=Math.Max(0,Math.Min(1,(-2.72-z)/.24));return Floor+(Raised-Floor)*r;
        }
        public static bool FrontDoor(double x,double z)=>z>FrontFrom&&z<FrontTo&&x>.7;
        public static bool RearDoor(double x,double z)=>z>RearFrom&&z<RearTo&&x>.7;

        // ---- shape ----

        public TownCar Shell,Whole;
        // Front ahead, front behind, rear ahead, rear behind; each hangs on the upright line at its outer edge.
        public readonly TownCar[] Leaves=new TownCar[4];
        public readonly Vector3[] Hinges=new Vector3[4];
        public enum Stuff { Floor, Panel, Seat, Pole, Dark, Lamp, Button }
        public SpatialDrivingRoadPreset.SurfaceMesh[] Room;
        public static BusModel Of(TownCar body)
        {
            var m=new BusModel();int n=body.Vertices.Length;var hubs=(Vector3[])body.Hubs.Clone();for(int i=0;i<4;i++)hubs[i].x*=Wide;
            var big=new TownCar{Vertices=new Vector3[n],Normals=new Vector3[n],U=body.U,V=body.V,Hubs=hubs,Radius=body.Radius};for(int i=0;i<n;i++){var v=body.Vertices[i];var o=body.Normals[i];big.Vertices[i]=new Vector3(v.x*Wide,v.y*Tall,v.z);big.Normals[i]=new Vector3(o.x/Wide,o.y/Tall,o.z).normalized;}
            for(int k=0;k<TownCar.Looks;k++)big.Indices[k]=body.Indices[k];
            // What stood for the inside goes, also the ceiling: it has one of its own now.
            for(int k=0;k<TownCar.Looks;k++)
            {
                var kept=new List<int>();var list=big.Indices[k];for(int t=0;t<list.Length;t+=3)
                {
                    bool within=true;for(int c=0;c<3&&within;c++){var v=big.Vertices[list[t+c]];float slant=v.z>4.2f?(v.z-4.2f)*.62f:0;within=Math.Abs(v.x)<.985f*Wide-(v.y>2.2f?.02f:0)&&v.y>1.52f&&v.y<2.56f&&v.z>-4.99f&&v.z<4.66f-Math.Max(0,v.y-1.9f)*.35f;}
                    // The dark deck at the height of the sills, too, which hid that there was nothing below.
                    Vector3 p0=big.Vertices[list[t]],p1=big.Vertices[list[t+1]],p2=big.Vertices[list[t+2]];var flat=Vector3.Cross(p1-p0,p2-p0);float low=Math.Min(p0.y,Math.Min(p1.y,p2.y)),high=Math.Max(p0.y,Math.Max(p1.y,p2.y));
                    if(low>1.15f&&high<1.80f&&high-low<.2f&&Math.Abs(flat.y)>flat.magnitude*.8f&&Math.Min(p0.z,Math.Min(p1.z,p2.z))>-5.05f&&Math.Max(p0.z,Math.Max(p1.z,p2.z))<5.05f)within=true;
                    if(within&&k!=(int)TownCar.Look.Glass)continue;kept.Add(list[t]);kept.Add(list[t+1]);kept.Add(list[t+2]);
                }
                big.Indices[k]=kept.ToArray();
            }
            m.Whole=big;var shell=new TownCabin.Piece();var leaves=new[]{new TownCabin.Piece(),new TownCabin.Piece(),new TownCabin.Piece(),new TownCabin.Piece()};
            float frontMid=(FrontFrom+FrontTo)*.5f,rearMid=(RearFrom+RearTo)*.5f;var parts=new[]{(frontMid,FrontTo),(FrontFrom,frontMid),(rearMid,RearTo),(RearFrom,rearMid)};
            for(int k=0;k<TownCar.Looks;k++)
            {
                var list=big.Indices[k];for(int t=0;t<list.Length;t+=3)
                {
                    var rest=new List<TownCabin.Corner>();for(int c=0;c<3;c++){int i=list[t+c];rest.Add(new TownCabin.Corner{P=big.Vertices[i],N=big.Normals[i],U=big.U[i],V=big.V[i]});}
                    // Only the skin on the right.
                    if(rest[0].P.x<.72f||rest[1].P.x<.72f||rest[2].P.x<.72f){shell.Add(k,rest);continue;}
                    void Off(Vector3 way,float at){var off=TownCabin.Split(rest,way,at);if(off.Count>2)shell.Add(k,off);}
                    Off(Vector3.up,DoorLow);if(rest.Count>2)Off(Vector3.down,-DoorTop);
                    for(int d=0;d<4&&rest.Count>2;d++)
                    {
                        // Cut out of the middle; what is left on both sides goes on to the next door.
                        var part=new List<TownCabin.Corner>(rest);var ahead=TownCabin.Split(part,Vector3.back,-parts[d].Item2);var behind=part.Count>2?TownCabin.Split(part,Vector3.forward,parts[d].Item1):new List<TownCabin.Corner>();
                        if(part.Count<3)continue;leaves[d].Add(k,part);rest.Clear();if(ahead.Count>2){if(d%2==0||ahead.Count>2)Others(k,ahead,d);}if(behind.Count>2)rest.AddRange(behind);
                    }
                    if(rest.Count>2)shell.Add(k,rest);
                }
            }
            void Others(int k,List<TownCabin.Corner> piece,int after){for(int d=after+1;d<4;d++){var part=new List<TownCabin.Corner>(piece);var a=TownCabin.Split(part,Vector3.back,-parts[d].Item2);var b=part.Count>2?TownCabin.Split(part,Vector3.forward,parts[d].Item1):null;if(part.Count<3)continue;leaves[d].Add(k,part);if(a.Count>2)shell.Add(k,a);if(b!=null&&b.Count>2)shell.Add(k,b);return;}shell.Add(k,piece);}
            m.Shell=shell.Make(big);for(int d=0;d<4;d++)
            {
                m.Leaves[d]=leaves[d].Make(big);float far=0;foreach(var v in m.Leaves[d].Vertices)far=Math.Max(far,v.x);if(far==0)far=1.1f;m.Hinges[d]=new Vector3(far-.03f,0,d%2==0?parts[d].Item2:parts[d].Item1);
                // They are seen from the inside as well.
                m.Leaves[d]=Both(m.Leaves[d],m.Hinges[d]);
            }
            m.Room=Furnish();return m;
        }
        private static TownCar Both(TownCar a,Vector3 origin)
        {
            int n=a.Vertices.Length;var b=new TownCar{Vertices=new Vector3[n*2],Normals=new Vector3[n*2],U=new float[n*2],V=new float[n*2],Hubs=a.Hubs,Radius=a.Radius};
            for(int i=0;i<n;i++){b.Vertices[i]=a.Vertices[i]-origin;b.Vertices[n+i]=b.Vertices[i]-a.Normals[i]*.025f;b.Normals[i]=a.Normals[i];b.Normals[n+i]=a.Normals[i]*-1;b.U[i]=b.U[n+i]=a.U[i];b.V[i]=b.V[n+i]=a.V[i];}
            for(int k=0;k<TownCar.Looks;k++){var l=a.Indices[k];var o=new int[l.Length*2];for(int t=0;t<l.Length;t+=3){o[t]=l[t];o[t+1]=l[t+1];o[t+2]=l[t+2];o[l.Length+t]=n+l[t];o[l.Length+t+1]=n+l[t+2];o[l.Length+t+2]=n+l[t+1];}b.Indices[k]=o;}return b;
        }
        private const float Sill=1.63f,Lintel=2.42f,Back=-3.84f,Nose=4.62f;
        private static SpatialDrivingRoadPreset.SurfaceMesh[] Furnish()
        {
            var b=new MapBuilder[Enum.GetValues(typeof(Stuff)).Length];for(int i=0;i<b.Length;i++)b[i]=new MapBuilder();MapBuilder Of(Stuff s)=>b[(int)s];
            var floor=Of(Stuff.Floor);floor.Box(-Inside,Inside,Floor-.05f,Floor,-2.84f,4.72f,true);floor.Box(-Inside,Inside,Floor-.05f,Raised,Back,-2.84f);
            foreach(var (z0,z1) in new[]{(FrontFrom,FrontTo),(RearFrom,RearTo)})floor.Box(Inside-.01f,Half-.06f,Floor-.05f,Floor-.004f,z0,z1,true);
            var panel=Of(Stuff.Panel);
            // Walls up to the windows, the posts between them, and the ceiling. Nothing where the doors are.
            void Wall(float side,float z0,float z1,float y0,float y1){float x=side*Inside;panel.Box(Math.Min(x,x+side*.03f),Math.Max(x,x+side*.03f),y0,y1,z0,z1,true);}
            Wall(-1,Back,4.45f,Floor-.02f,Sill);Wall(1,Back,RearFrom,Floor-.02f,Sill);Wall(1,RearTo,FrontFrom,Floor-.02f,Sill);
            foreach(float z in new[]{3.88f,2.61f,1.33f,.04f,-1.25f,-2.54f,-3.80f})foreach(float side in new[]{-1f,1f})Wall(side,z-.055f,z+.055f,Sill,Ceiling);
            panel.Quad(new Vector3(-Inside,Ceiling,Back),new Vector3(Inside,Ceiling,Back),new Vector3(Inside-.04f,Ceiling,4.40f),new Vector3(-Inside+.04f,Ceiling,4.40f),Vector3.down);panel.Box(-Inside,Inside,Floor,Ceiling,Back-.03f,Back,true);
            // Over the wheels.
            foreach(float side in new[]{-1f,1f}){float x0=side<0?-Inside:.66f,x1=side<0?-.66f:Inside;panel.Box(x0,x1,Floor,1.02f,FrontAxle-.60f,FrontAxle+.58f);}
            // The driver's corner: a low wall behind the seat, the dashboard, the wheel, the box that reads the cards.
            var dark=Of(Stuff.Dark);panel.Box(-Inside,-.32f,Floor,1.45f,3.60f,3.64f);dark.Box(-Inside+.03f,-.16f,Floor,1.24f,4.50f,4.74f);dark.Box(-.16f,.42f,Floor,1.02f,4.60f,4.76f);
            dark.Box(-.92f,-.44f,Floor,.92f,3.76f,4.16f);dark.Box(-.92f,-.44f,.92f,1.62f,3.70f,3.80f);dark.Box(-.80f,-.56f,1.62f,1.84f,3.70f,3.78f);
            // The front wall and the ledge under the windscreen.
            dark.Box(-Inside,Inside,Floor,1.58f,4.78f,4.82f);
            dark.Box(-Inside,Inside,1.56f,1.68f,4.72f,4.97f,true);
            const float wheel=.23f;var hub=new Vector3(-.68f,1.27f,4.40f);var up=new Vector3(0,.86f,-.51f);var right=Vector3.right;var face=Vector3.Cross(up,right);for(int i=0;i<16;i++){double p=i*Math.PI/8,q=(i+1)*Math.PI/8;Vector3 At(double t)=>hub+right*((float)Math.Cos(t)*wheel)+Vector3.Cross(right,up)*((float)Math.Sin(t)*wheel);dark.Rod(At(p),At(q),.014f,.014f,6,false);if(i%5==0)dark.Rod(At(p),hub,.012f,.012f,5,false);}
            dark.Rod(hub,hub-up*.42f+new Vector3(0,0,.08f),.03f,.03f,6);
            Of(Stuff.Lamp).Box(-.14f,.02f,1.18f,1.36f,4.44f,4.49f);dark.Box(-.16f,.04f,Floor,1.16f,4.44f,4.52f);
            // Two bands of light along the ceiling.
            foreach(float x in new[]{-.55f,.55f})Of(Stuff.Lamp).Box(x-.06f,x+.06f,Ceiling-.02f,Ceiling+.01f,-3.6f,3.8f,true);
            var pole=Of(Stuff.Pole);foreach(var p in Poles){pole.Rod(new Vector3(p.X,p.Z<-2.84f?Raised:Floor,p.Z),new Vector3(p.X,Ceiling,p.Z),.016f,.016f,8,false);if(!p.Button)continue;dark.Box(p.X-.035f,p.X+.035f,ButtonHigh-.055f,ButtonHigh+.055f,p.Z-.035f,p.Z+.035f,true);Of(Stuff.Button).Box(p.X-.022f,p.X+.022f,ButtonHigh-.022f,ButtonHigh+.022f,p.Z-.044f,p.Z+.044f,true);}
            // Rails under the ceiling with loops to hold on to.
            foreach(float x in new[]{-.40f,.40f}){pole.Rod(new Vector3(x,Ceiling-.22f,-2.5f),new Vector3(x,Ceiling-.22f,3.4f),.014f,.014f,8);for(float z=-2.4f;z<=3.3f;z+=1.9f)pole.Rod(new Vector3(x,Ceiling-.22f,z),new Vector3(x,Ceiling,z),.010f,.010f,6,false);for(float z=-2.1f;z<=3.2f;z+=.48f){dark.Rod(new Vector3(x,Ceiling-.23f,z),new Vector3(x,Ceiling-.42f,z),.009f,.009f,5,false);pole.Box(x-.012f,x+.012f,Ceiling-.47f,Ceiling-.42f,z-.05f,z+.05f,true);}}
            var seat=Of(Stuff.Seat);foreach(var s in Seats)
            {
                float y=s.Y;const float w=.205f;seat.Box(s.X-w,s.X+w,y+.38f,y+.45f,s.Z-.20f,s.Z+.23f,true);seat.Box(s.X-w,s.X+w,y+.45f,y+1.02f,s.Z-.27f,s.Z-.20f,true);
                dark.Box(s.X-.05f,s.X+.05f,y,y+.38f,s.Z-.08f,s.Z+.02f);if(s.Y==Floor)pole.Rod(new Vector3(s.X-w,y+1.05f,s.Z-.24f),new Vector3(s.X+w,y+1.05f,s.Z-.24f),.013f,.013f,6);
            }
            return Array.ConvertAll(b,x=>x.ToMesh());
        }
        // How far a leaf has turned when the door is that far open, degrees about the upright line.
        public static float Swing(int leaf,float open){float t=open*open*(3-2*open);return (leaf%2==0?1:-1)*88*t;}
    }
}
