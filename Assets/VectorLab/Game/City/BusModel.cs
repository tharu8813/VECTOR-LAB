using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The city bus, as large as those in the streets of Seoul: eleven and a half metres long, two and a half wide, a good three
    // high. The body as it came is stretched to that, its windows more than the rest, two doors are cut out of its right side,
    // and it has an inside of its own: seats, poles, straps, the driver's place, buttons and boards. Places are metres from its
    // middle on the ground: x to the right, z ahead.
    public sealed class BusModel
    {
        public const float Wide=1.104f,Long=1.09f,Half=1.25f,Length=11.5f,High=3.20f,FrontAxle=3.24f*Long,RearAxle=-3.16f*Long;
        public const float Floor=.42f,Raised=.70f,Ceiling=2.68f,Inside=1.14f,Kerb=.15f;
        // The doors along the body, and how high they are.
        public const float FrontFrom=4.25f,FrontTo=5.17f,RearFrom=-2.73f,RearTo=-1.42f,DoorLow=.38f,DoorTop=2.70f;
        public const float DoorX=1.17f;
        // Where one goes in the bus: beside the driver, as far ahead as the aisle leads, the edge of the platform at the back, and the line of the aisle.
        public const float Entry=4.62f,AisleFront=3.86f,Step=-3.12f,AisleBack=-3.02f,Aisle=0;
        // How high something of the body as it came stands now: little is changed up to the sills, the windows are taller, the roof is higher.
        public static float Up(float y)=>y<=1.482f?y*1.05f:y<=2.2f?1.5561f+(y-1.482f)*1.5376f:2.66f+(y-2.2f)*1.1416f;
        private static float Upward(float y)=>y<=1.482f?1.05f:y<=2.2f?1.5376f:1.1416f;
        public readonly struct Seat{public readonly float X,Z,Y;public Seat(float x,float z,float y=Floor){X=x;Z=z;Y=y;}}
        public static readonly Seat[] Seats=LaySeats();
        // Where people stand, and which way they look: at the windows.
        public static readonly Seat[] Stands={new Seat(.34f,-.75f),new Seat(.36f,2.05f),new Seat(.74f,-1.02f),new Seat(.36f,.35f),new Seat(.36f,2.95f),new Seat(.36f,1.20f),new Seat(.74f,-.25f),new Seat(.36f,-2.40f),new Seat(.36f,3.62f),new Seat(-.60f,3.30f),new Seat(-.36f,-1.15f),new Seat(-.36f,.75f)};
        // Yellow poles from the floor to the ceiling, and those of them with a button.
        public static readonly (float X,float Z,bool Button)[] Poles={(.48f,4.06f,false),(-.52f,2.96f,true),(.52f,2.86f,true),(-.52f,2.06f,true),(.52f,1.26f,true),(-.52f,.46f,true),(.52f,-.42f,true),(-.52f,-1.14f,true),(.76f,-1.34f,true),(.76f,-2.82f,true),(-.52f,-2.74f,true),(-.52f,-3.90f,true),(.52f,-3.90f,true)};
        private static Seat[] LaySeats()
        {
            // One behind the other on the left, three on the right before the place for prams and wheelchairs; on the platform two and two, and five across the back.
            var list=new List<Seat>();foreach(float z in new[]{2.46f,1.66f,.86f,.06f,-.74f,-1.54f,-2.34f})list.Add(new Seat(-.82f,z));foreach(float z in new[]{2.46f,1.66f,.86f})list.Add(new Seat(.82f,z));
            foreach(float x in new[]{-.88f,.88f,-.44f,.44f})list.Add(new Seat(x,-3.62f,Raised));foreach(float x in new[]{-.88f,-.44f,0,.44f,.88f})list.Add(new Seat(x,-4.46f,Raised));return list.ToArray();
        }
        // The first two on each side are kept for those who need them.
        public static bool Kept(Seat s)=>s.Z>1.5f;
        // The nearest button to somebody there.
        public static (float X,float Z) Button(double x,double z)
        {var best=Poles[1];double least=1e9;foreach(var p in Poles){if(!p.Button)continue;double d=(p.X-x)*(p.X-x)+(p.Z-z)*(p.Z-z);if(d<least){least=d;best=p;}}return(best.X,best.Z);}
        public const float ButtonHigh=1.36f;
        // The floor under somebody at that place, from the pavement up to the platform at the back.
        public static double Under(double x,double z)
        {
            if(x>Half-.12){double t=Math.Max(0,Math.Min(1,(x-(Half-.12))/.38));t=t*t*(3-2*t);return Floor+(Kerb-Floor)*t;}
            double r=Math.Max(0,Math.Min(1,(Step+.12-z)/.24));return Floor+(Raised-Floor)*r;
        }
        public static bool FrontDoor(double x,double z)=>z>FrontFrom&&z<FrontTo&&x>.7;
        public static bool RearDoor(double x,double z)=>z>RearFrom&&z<RearTo&&x>.7;

        // ---- shape ----

        public TownCar Shell,Whole;
        // Front ahead, front behind, rear ahead, rear behind; each hangs on the upright line at its outer edge.
        public readonly TownCar[] Leaves=new TownCar[4];
        public readonly Vector3[] Hinges=new Vector3[4];
        public enum Stuff { Floor, Panel, Seat, Pole, Dark, Lamp, Button, Shell, Kept, Edge, Steel, Pane, Paper, Print }
        public SpatialDrivingRoadPreset.SurfaceMesh[] Room;
        // The wheels grow with the arches.
        public const float Rim=1.05f;
        public static TownCar Wheel(TownCar w){var to=new TownCar{Vertices=Array.ConvertAll(w.Vertices,v=>new Vector3(v.x*Rim,v.y*Rim,v.z*Rim)),Normals=w.Normals,U=w.U,V=w.V,Hubs=w.Hubs,Radius=w.Radius*Rim};for(int k=0;k<TownCar.Looks;k++)to.Indices[k]=w.Indices[k];return to;}
        public static BusModel Of(TownCar body)
        {
            var m=new BusModel();int n=body.Vertices.Length;var hubs=(Vector3[])body.Hubs.Clone();for(int i=0;i<4;i++)hubs[i]=new Vector3(hubs[i].x*Wide,hubs[i].y*Rim,hubs[i].z*Long);
            var big=new TownCar{Vertices=new Vector3[n],Normals=new Vector3[n],U=body.U,V=body.V,Hubs=hubs,Radius=body.Radius*Rim};for(int i=0;i<n;i++){var v=body.Vertices[i];var o=body.Normals[i];big.Vertices[i]=new Vector3(v.x*Wide,Up(v.y),v.z*Long);big.Normals[i]=new Vector3(o.x/Wide,o.y/Upward(v.y),o.z/Long).normalized;}
            for(int k=0;k<TownCar.Looks;k++)big.Indices[k]=body.Indices[k];
            // What stood for the inside goes, also the ceiling: it has one of its own now.
            for(int k=0;k<TownCar.Looks;k++)
            {
                var kept=new List<int>();var list=big.Indices[k];for(int t=0;t<list.Length;t+=3)
                {
                    bool within=true;for(int c=0;c<3&&within;c++){var v=body.Vertices[list[t+c]];v=new Vector3(v.x*1.06f,v.y*1.10f,v.z);float slant=v.z>4.2f?(v.z-4.2f)*.62f:0;within=Math.Abs(v.x)<1.044f-(v.y>2.2f?.02f:0)&&v.y>1.52f&&v.y<2.56f&&v.z>-4.99f&&v.z<4.66f-Math.Max(0,v.y-1.9f)*.35f;}
                    // The dark deck at the height of the sills, too, which hid that there was nothing below.
                    Vector3 Old(int i){var v=body.Vertices[list[i]];return new Vector3(v.x*1.06f,v.y*1.10f,v.z);}Vector3 p0=Old(t),p1=Old(t+1),p2=Old(t+2);var flat=Vector3.Cross(p1-p0,p2-p0);float low=Math.Min(p0.y,Math.Min(p1.y,p2.y)),high=Math.Max(p0.y,Math.Max(p1.y,p2.y));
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
        private const float Sill=1.55f,Lintel=2.30f,Back=-4.86f,Nose=5.04f;
        private static SpatialDrivingRoadPreset.SurfaceMesh[] Furnish()
        {
            var b=new MapBuilder[Enum.GetValues(typeof(Stuff)).Length];for(int i=0;i<b.Length;i++)b[i]=new MapBuilder();MapBuilder Of(Stuff s)=>b[(int)s];
            var floor=Of(Stuff.Floor);var panel=Of(Stuff.Panel);var dark=Of(Stuff.Dark);var pole=Of(Stuff.Pole);var edge=Of(Stuff.Edge);var steel=Of(Stuff.Steel);var lamp=Of(Stuff.Lamp);var pane=Of(Stuff.Pane);var paper=Of(Stuff.Paper);var print=Of(Stuff.Print);var shell=Of(Stuff.Shell);
            // ---- floor: dark, with a yellow edge at the doors and at the step, and a grid of steel at the way in ----
            floor.Box(-Inside,Inside,Floor-.05f,Floor,Step,5.16f,true);floor.Box(-Inside,Inside,Floor-.05f,Raised,Back,Step);edge.Box(-.60f,.60f,Raised-.05f,Raised+.004f,Step-.05f,Step+.006f,true);
            foreach(var (z0,z1) in new[]{(FrontFrom,FrontTo),(RearFrom,RearTo)}){floor.Box(Inside-.01f,Half-.06f,Floor-.05f,Floor-.004f,z0,z1,true);edge.Box(Inside-.07f,Inside-.01f,Floor-.004f,Floor+.004f,z0,z1,true);}
            for(float z=FrontFrom+.06f;z<FrontTo-.05f;z+=.09f)steel.Box(.30f,1.02f,Floor,Floor+.004f,z,z+.03f);
            // ---- walls up to the windows, a ledge, the posts, and nothing where the doors are ----
            void Wall(float side,float z0,float z1,float y0,float y1){float x=side*Inside;panel.Box(Math.Min(x,x+side*.03f),Math.Max(x,x+side*.03f),y0,y1,z0,z1,true);}
            void Ledge(float side,float z0,float z1){float x=side*Inside;dark.Box(Math.Min(x,x-side*.035f),Math.Max(x,x-side*.035f),Sill-.035f,Sill+.012f,z0,z1,true);dark.Box(Math.Min(x,x-side*.012f),Math.Max(x,x-side*.012f),Floor,Floor+.14f,z0,z1,true);}
            foreach(var (side,z0,z1) in new[]{(-1f,Back,4.90f),(1f,Back,RearFrom),(1f,RearTo,FrontFrom)}){Wall(side,z0,z1,Floor-.02f,Sill);Ledge(side,z0,z1);}
            foreach(float z in new[]{3.88f,2.61f,1.33f,.04f,-1.25f,-2.54f,-3.80f})foreach(float side in new[]{-1f,1f}){float at=z*Long;if(side>0&&(at>FrontFrom-.02f||at>RearFrom-.02f&&at<RearTo+.02f))continue;Wall(side,at-.055f,at+.055f,Sill,Ceiling);}
            // Rolled up blinds under the lintel, and the slope from there to the ceiling with the notices on it.
            foreach(float side in new[]{-1f,1f})
            {
                float x=side*(Inside-.005f),top=side*(Inside-.30f);void Slope(MapBuilder to,float z0,float z1,float t0,float t1,float off){Vector3 At(float t,float z)=>new Vector3(x+(top-x)*t-side*off,Lintel+(Ceiling-Lintel)*t-off*.8f,z);var n=new Vector3(-side*.79f,-.62f,0);to.Quad(At(t0,z0),At(t0,z1),At(t1,z1),At(t1,z0),n);}
                Slope(panel,Back,4.90f,0,1,0);dark.Rod(new Vector3(side*(Inside-.03f),Lintel-.03f,Back+.1f),new Vector3(side*(Inside-.03f),Lintel-.03f,4.15f),.028f,.028f,8);
                int k=0;for(float z=-4.4f;z<3.6f;z+=.98f,k++){Slope(k%3==1?print:paper,z,z+.80f,.20f,.84f,.004f);Slope(k%3==1?paper:print,z+.05f,z+.50f,.60f,.74f,.007f);Slope(k%3==1?paper:dark,z+.05f,z+.62f,.36f,.42f,.007f);}
            }
            panel.Quad(new Vector3(-Inside+.29f,Ceiling,Back),new Vector3(Inside-.29f,Ceiling,Back),new Vector3(Inside-.29f,Ceiling,4.90f),new Vector3(-Inside+.29f,Ceiling,4.90f),Vector3.down);panel.Box(-Inside,Inside,Floor,Sill+.02f,Back-.03f,Back,true);
            // ---- the ceiling: two bands of light, the grilles of the air conditioning, hatches ----
            foreach(float x in new[]{-.62f,.62f}){for(float z=-4.55f;z<4.2f;z+=1.46f)lamp.Box(x-.075f,x+.075f,Ceiling-.022f,Ceiling+.01f,z,z+1.36f,true);panel.Box(x-.10f,x-.075f,Ceiling-.03f,Ceiling,-4.6f,4.3f,true);panel.Box(x+.075f,x+.10f,Ceiling-.03f,Ceiling,-4.6f,4.3f,true);}
            foreach(float z in new[]{-3.4f,-1.2f,1.0f,3.0f}){dark.Box(-.20f,.20f,Ceiling-.018f,Ceiling+.01f,z-.22f,z+.22f,true);for(float y=-.18f;y<.2f;y+=.06f)steel.Box(-.19f,.19f,Ceiling-.024f,Ceiling-.016f,z+y,z+y+.016f,true);}
            // ---- over the wheels ----
            foreach(float side in new[]{-1f,1f}){float x0=side<0?-Inside:.62f,x1=side<0?-.62f:Inside;panel.Box(x0,x1,Floor,1.00f,FrontAxle-.62f,FrontAxle+.60f);dark.Box(x0,x1,1.00f,1.02f,FrontAxle-.62f,FrontAxle+.60f,true);}
            // ---- the driver's place: a wall with a pane behind it and a low door beside, the dashboard, the wheel, the mirror, the box and the readers for the cards ----
            const float dx=-.70f;panel.Box(-Inside,-.36f,Floor,1.30f,3.98f,4.02f,true);pane.Box(-Inside,-.36f,1.30f,2.25f,3.995f,4.005f,true);pole.Rod(new Vector3(-.36f,Floor,4.0f),new Vector3(-.36f,Ceiling,4.0f),.018f,.018f,8,false);pole.Rod(new Vector3(-Inside,1.32f,4.0f),new Vector3(-.36f,1.32f,4.0f),.014f,.014f,8,false);
            panel.Box(-.36f,-.33f,Floor+.10f,1.16f,4.06f,4.62f,true);pole.Rod(new Vector3(-.345f,1.18f,4.06f),new Vector3(-.345f,1.18f,4.62f),.014f,.014f,8,false);
            dark.Box(-Inside+.02f,-.30f,Floor,1.16f,4.98f,Nose+.14f);dark.Box(-Inside+.02f,-.26f,1.16f,1.30f,4.90f,Nose+.16f);dark.Box(-.98f,-.42f,1.30f,1.42f,5.00f,5.10f);lamp.Box(-.90f,-.74f,1.315f,1.395f,4.992f,4.998f);lamp.Box(-.66f,-.50f,1.315f,1.395f,4.992f,4.998f);dark.Box(-.26f,.60f,Floor,.98f,5.06f,5.24f);
            dark.Box(-Inside,Inside,Floor,1.50f,5.22f,5.27f);dark.Box(-Inside,Inside,1.48f,1.60f,5.16f,5.42f,true);
            // His seat on its spring, with arms and a rest for the head.
            dark.Box(dx-.20f,dx+.20f,Floor,Floor+.20f,4.16f,4.50f);steel.Box(dx-.12f,dx+.12f,Floor+.20f,Floor+.34f,4.22f,4.44f);dark.Box(dx-.24f,dx+.24f,Floor+.34f,Floor+.46f,4.12f,4.58f,true);dark.Box(dx-.23f,dx+.23f,Floor+.46f,Floor+1.10f,4.05f,4.15f,true);dark.Box(dx-.13f,dx+.13f,Floor+1.13f,Floor+1.34f,4.06f,4.13f,true);
            const float wheel=.235f;var hub=new Vector3(dx,1.24f,4.76f);var up=new Vector3(0,.86f,-.51f);var right=Vector3.right;for(int i=0;i<20;i++){double p=i*Math.PI/10,q=(i+1)*Math.PI/10;Vector3 At(double t)=>hub+right*((float)Math.Cos(t)*wheel)+Vector3.Cross(right,up)*((float)Math.Sin(t)*wheel);dark.Rod(At(p),At(q),.015f,.015f,6,false);if(i%5==0)dark.Rod(At(p),hub,.013f,.013f,5,false);}
            dark.Rod(hub,hub-up*.42f+new Vector3(0,0,.08f),.035f,.035f,6);
            dark.Box(-.25f,-.02f,Floor,1.02f,4.80f,5.04f,true);steel.Box(-.24f,-.03f,1.02f,1.10f,4.82f,5.02f,true);dark.Box(-.13f,.03f,1.14f,1.36f,4.72f,4.78f,true);lamp.Box(-.11f,.01f,1.20f,1.33f,4.714f,4.722f);dark.Rod(new Vector3(-.05f,1.02f,4.80f),new Vector3(-.05f,1.18f,4.76f),.018f,.018f,6);
            dark.Box(-.24f,.24f,2.16f,2.34f,4.90f,4.93f,true);steel.Box(-.22f,.22f,2.18f,2.32f,4.894f,4.902f,true);
            // The reader at the rear door, and the bin beside it.
            dark.Box(.70f,.82f,1.10f,1.32f,RearTo+.05f,RearTo+.11f,true);lamp.Box(.715f,.805f,1.17f,1.29f,RearTo+.044f,RearTo+.052f);steel.Rod(new Vector3(.94f,Floor,RearTo+.24f),new Vector3(.94f,Floor+.46f,RearTo+.24f),.10f,.12f,12);
            // ---- glass screens beside the doors, waist high ----
            foreach(var z in new[]{RearTo+.04f,RearFrom-.05f,FrontFrom-.05f}){float to=z>0?.48f:.76f;pane.Box(to,Inside,.92f,1.75f,z-.006f,z+.006f,true);panel.Box(to,Inside,Floor+.12f,.92f,z-.012f,z+.012f,true);pole.Rod(new Vector3(to,.92f,z),new Vector3(Inside,.92f,z),.013f,.013f,6,false);pole.Rod(new Vector3(to,1.76f,z),new Vector3(Inside,1.76f,z),.013f,.013f,6,false);}
            // The place for a pram or a wheelchair: a padded board, a rail, and its sign on the floor.
            dark.Box(Inside-.06f,Inside,.78f,1.40f,-.60f,.30f,true);pole.Rod(new Vector3(Inside-.10f,1.02f,-1.22f),new Vector3(Inside-.10f,1.02f,.34f),.015f,.015f,8,false);print.Box(.52f,1.02f,Floor,Floor+.003f,-1.10f,.10f);paper.Rod(new Vector3(.77f,Floor+.003f,-.50f),new Vector3(.77f,Floor+.005f,-.50f),.17f,.17f,20);
            // ---- poles, each with a red button in its box; more of them on the posts between the windows ----
            foreach(var p in Poles)
            {
                pole.Rod(new Vector3(p.X,p.Z<Step?Raised:Floor,p.Z),new Vector3(p.X,Ceiling,p.Z),.017f,.017f,10,false);dark.Rod(new Vector3(p.X,p.Z<Step?Raised:Floor,p.Z),new Vector3(p.X,(p.Z<Step?Raised:Floor)+.03f,p.Z),.035f,.035f,10);if(p.Button)Bell(new Vector3(p.X,ButtonHigh+(p.Z<Step?Raised-Floor:0),p.Z),false);
            }
            foreach(float z in new[]{2.61f,.04f,-3.80f})foreach(float side in new[]{-1f,1f})Bell(new Vector3(side*(Inside-.02f),1.78f,z*Long),true);
            void Bell(Vector3 p,bool wall){dark.Box(p.x-(wall?.018f:.034f),p.x+(wall?.018f:.034f),p.y-.06f,p.y+.06f,p.z-.036f,p.z+.036f,true);if(wall)Of(Stuff.Button).Box(p.x-.026f,p.x+.026f,p.y-.024f,p.y+.024f,p.z-.024f,p.z+.024f,true);else Of(Stuff.Button).Box(p.x-.024f,p.x+.024f,p.y-.024f,p.y+.024f,p.z-.044f,p.z+.044f,true);edge.Box(p.x-(wall?.021f:.026f),p.x+(wall?.021f:.026f),p.y+.032f,p.y+.046f,p.z-(wall?.026f:.039f),p.z+(wall?.026f:.039f),true);}
            // ---- rails under the ceiling with straps to hold on to: a band and a ring ----
            foreach(float x in new[]{-.46f,.46f})
            {
                const float rail=Ceiling-.30f;pole.Rod(new Vector3(x,rail,-3.0f),new Vector3(x,rail,3.9f),.016f,.016f,10);for(float z=-2.9f;z<=3.9f;z+=1.7f)pole.Rod(new Vector3(x,rail,z),new Vector3(x,Ceiling,z),.011f,.011f,6,false);
                for(float z=-2.7f;z<=3.75f;z+=.43f){dark.Box(x-.014f,x+.014f,rail-.21f,rail+.018f,z-.004f,z+.004f,true);var c=new Vector3(x,rail-.27f,z);for(int i=0;i<8;i++){double p=i*Math.PI/4,q=(i+1)*Math.PI/4;Vector3 At(double t)=>c+new Vector3(0,(float)Math.Cos(t)*.058f,(float)Math.Sin(t)*.050f);shell.Rod(At(p),At(q),.009f,.009f,5,false);}}
            }
            // ---- seats: a shell, a cushion that dips towards the back, a leaning back with a rest for the head, a grip on top ----
            foreach(var s in Seats)
            {
                float y=s.Y;const float w=.208f;var cloth=Of(Kept(s)?Stuff.Kept:Stuff.Seat);
                void Lean(MapBuilder to,float x0,float x1,float y0,float y1,float z0,float z1,float thick)
                {
                    // A slab from the lower edge to the upper one, that thick towards the back.
                    var a=new Vector3(x0,y0,z0);var c=new Vector3(x1,y0,z0);var d=new Vector3(x1,y1,z1);var e=new Vector3(x0,y1,z1);var back=new Vector3(0,(z1-z0)*thick/(y1-y0),-thick);var n=new Vector3(0,(z0-z1)/(y1-y0),1).normalized;to.Quad(a,c,d,e,n);to.Quad(a+back,c+back,d+back,e+back,n*-1);to.Quad(e,d,d+back,e+back,Vector3.up);to.Quad(a,c,c+back,a+back,Vector3.down);to.Quad(a,e,e+back,a+back,Vector3.left);to.Quad(c,d,d+back,c+back,Vector3.right);
                }
                shell.Box(s.X-w-.012f,s.X+w+.012f,y+.35f,y+.395f,s.Z-.22f,s.Z+.235f,true);cloth.Box(s.X-w+.012f,s.X+w-.012f,y+.395f,y+.45f,s.Z-.19f,s.Z+.225f,true);
                Lean(shell,s.X-w-.012f,s.X+w+.012f,y+.36f,y+1.04f,s.Z-.215f,s.Z-.285f,.035f);Lean(cloth,s.X-w+.016f,s.X+w-.016f,y+.44f,y+.84f,s.Z-.185f,s.Z-.232f,.04f);Lean(cloth,s.X-w+.05f,s.X+w-.05f,y+.86f,y+1.01f,s.Z-.236f,s.Z-.254f,.035f);
                if(s.Y==Floor||s.Z>-4){dark.Box(s.X-.045f,s.X+.045f,y,y+.35f,s.Z-.10f,s.Z,true);dark.Box(s.X-.13f,s.X+.13f,y,y+.02f,s.Z-.16f,s.Z+.08f);var g=new Vector3(s.X,y+1.10f,s.Z-.315f);pole.Rod(g+new Vector3(-.13f,0,0),g+new Vector3(.13f,0,0),.012f,.012f,6);foreach(float q in new[]{-.13f,.13f})pole.Rod(g+new Vector3(q,0,0),g+new Vector3(q,-.09f,.01f),.012f,.012f,6,false);}
                else shell.Box(s.X-w-.01f,s.X+w+.01f,y,y+.35f,s.Z-.18f,s.Z+.20f);
            }
            // ---- the board over the aisle behind the driver: the line with its stops, the lit one is set in the view ----
            dark.Box(-.62f,.62f,BoardLow,BoardLow+.24f,BoardZ,BoardZ+.05f,true);foreach(float x in new[]{-.5f,.5f})steel.Rod(new Vector3(x,BoardLow+.24f,BoardZ+.025f),new Vector3(x,Ceiling,BoardZ+.025f),.012f,.012f,6,false);
            return Array.ConvertAll(b,x=>x.ToMesh());
        }
        public const float BoardLow=2.26f,BoardZ=3.72f;
        // How far a leaf has turned when the door is that far open, degrees about the upright line.
        public static float Swing(int leaf,float open){float t=open*open*(3-2*open);return (leaf%2==0?1:-1)*88*t;}
    }
}
