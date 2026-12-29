using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The shape of a train of the underground and the light in it. The lamps of the ceiling, the shade under the seats and in the
    // corners are worked out once for every corner of the mesh; the pictures are those of Goods.png and MetroSign.png.
    // One car: x along it, y up from its floor, z across it with the platform at -z; its middle is the middle of the car.
    public sealed class MetroTrain
    {
        private const float H=MetroLine.Half,I=MetroLine.Inside,Top=MetroLine.High,Long=MetroLine.Car*.5f,Body=Long-MetroLine.Gap,Room=Body-.10f,D=MetroLine.DoorHalf,Gang=MetroLine.Gang,GangTop=2.04f,DoorTop=2.04f,Slope=2.12f,Cove=.24f;
        private const int White=0,Cream=1,Soot=6,Black=7,Yellow=18,Blue=26,Navy=27,Pink=31,Silver=43,Steel=44,Grey=45,Dark=46,Graphite=47,Panels=34,Cold=52,Red=16,Green=21,Lamp=0;
        // How bright the car is: 1 is the light of a shop.
        public const float Bright=1.08f;
        // A face with four corners round it. Pictures above 99 are cells of the sheet laid in pieces of 1.2 m, others plain colours.
        public struct Face{public Vector3 A,B,C,E,N;public int Picture;public float Shade,Glow,Step;public bool Outside;}
        public readonly List<Face> Faces=new List<Face>();
        private readonly List<(Vector3 Lo,Vector3 Hi)> solids=new List<(Vector3,Vector3)>();
        private readonly List<MapBuilder> round=new List<MapBuilder>();
        private readonly List<(MapBuilder Shape,int Ink,bool Outside)> rods=new List<(MapBuilder,int,bool)>();
        private bool outside;
        // Soft seats, which need the light of the finished car.
        private readonly List<(Vector3 At,Vector3 Way,float Wide,float Deep,int Cloth)> seats=new List<(Vector3,Vector3,float,float,int)>();

        // ---- Pieces ----

        // Corners in order round the face: from A along to E, and up from A to B.
        private void Quad(int picture,Vector3 a,Vector3 b,Vector3 c,Vector3 e,Vector3 way,float step=0,float shade=1,float glow=-1)
        {
            var n=Vector3.Cross(b-a,c-a)+Vector3.Cross(c-a,e-a);if(n.sqrMagnitude<1e-10f)return;if(Vector3.Dot(n,way)<0)n=n*-1;Faces.Add(new Face{A=a,B=b,C=c,E=e,N=n.normalized,Picture=picture,Shade=shade,Glow=glow,Step=step,Outside=outside});
        }
        // Flat faces that look along an axis: across x, y and z.
        private void Side(int picture,float x0,float x1,float y0,float y1,float z,float way,float step=0,float shade=1,float glow=-1)
        {if(x1-x0>.001f&&y1-y0>.001f)Quad(picture,new Vector3(x0,y0,z),new Vector3(x0,y1,z),new Vector3(x1,y1,z),new Vector3(x1,y0,z),new Vector3(0,0,way),step,shade,glow);}
        private void End(int picture,float z0,float z1,float y0,float y1,float x,float way,float step=0,float shade=1,float glow=-1)
        {if(z1-z0>.001f&&y1-y0>.001f)Quad(picture,new Vector3(x,y0,z0),new Vector3(x,y1,z0),new Vector3(x,y1,z1),new Vector3(x,y0,z1),new Vector3(way,0,0),step,shade,glow);}
        private void Flat(int picture,float x0,float x1,float z0,float z1,float y,float way,float step=0,float shade=1,float glow=-1)
        {if(x1-x0>.001f&&z1-z0>.001f)Quad(picture,new Vector3(x0,y,z0),new Vector3(x0,y,z1),new Vector3(x1,y,z1),new Vector3(x1,y,z0),new Vector3(0,way,0),step,shade,glow);}
        // A box without the faces named in "but": u d on top and below, f b to +z and -z, r l to +x and -x.
        private void Box(int ink,float x0,float x1,float y0,float y1,float z0,float z1,string but="",float step=0,float glow=-1)
        {
            if(z0>z1)(z0,z1)=(z1,z0);if(x0>x1)(x0,x1)=(x1,x0);if(but.IndexOf('u')<0)Flat(ink,x0,x1,z0,z1,y1,1,step,1,glow);if(but.IndexOf('d')<0)Flat(ink,x0,x1,z0,z1,y0,-1,step,1,glow);if(but.IndexOf('f')<0)Side(ink,x0,x1,y0,y1,z1,1,step,1,glow);if(but.IndexOf('b')<0)Side(ink,x0,x1,y0,y1,z0,-1,step,1,glow);
            if(but.IndexOf('r')<0)End(ink,z0,z1,y0,y1,x1,1,step,1,glow);if(but.IndexOf('l')<0)End(ink,z0,z1,y0,y1,x0,-1,step,1,glow);
        }
        private void Solid(float x0,float x1,float y0,float y1,float z0,float z1)=>solids.Add((new Vector3(Math.Min(x0,x1),y0,Math.Min(z0,z1)),new Vector3(Math.Max(x0,x1),y1,Math.Max(z0,z1))));
        private void Rod(int ink,Vector3 a,Vector3 b,float r,int sides=8,bool cap=false){var m=new MapBuilder();m.Rod(a,b,r,r,sides,cap);rods.Add((m,ink,outside));}
        // Bars that make a number, for somebody who looks at it.
        private void Digit(int n,Vector3 middle,Vector3 right,Vector3 way,float high,int ink,float glow)
        {
            int b=new[]{0x3F,0x06,0x5B,0x4F,0x66,0x6D,0x7D,0x07,0x7F,0x6F}[n%10];float h=high*.5f,t=high*.13f,x=high*.28f;
            void Bar(float x0,float x1,float y0,float y1){Vector3 P(float u,float v)=>middle+right*u+Vector3.up*v;Quad(ink,P(x0,y0),P(x0,y1),P(x1,y1),P(x1,y0),way,0,1,glow);}
            if((b&1)!=0)Bar(-x,x,h-t,h);if((b&8)!=0)Bar(-x,x,-h,-h+t);if((b&64)!=0)Bar(-x+t,x-t,-t*.5f,t*.5f);if((b&2)!=0)Bar(x-t,x,t*.5f,h-t);if((b&4)!=0)Bar(x-t,x,-h+t,-t*.5f);if((b&16)!=0)Bar(-x,-x+t,-h+t,-t*.5f);if((b&32)!=0)Bar(-x,-x+t,t*.5f,h-t);
        }

        // ---- A car ----

        public MetroTrain(int car){Which=car;Shell();Doors();Benches();Ceiling();Ends();Below();if(car==0)Cab(-1);if(car==MetroLine.Cars-1)Cab(1);}
        // One leaf of the doors that open: all of them of that car.
        public MetroTrain(int car,int leaf){Which=car;Benches();Faces.Clear();rods.Clear();seats.Clear();for(int k=0;k<MetroLine.CarDoors;k++)if(MetroLine.AtPlatform(car,k))Leaf(MetroLine.DoorAt(k),leaf,-1);}
        public readonly int Which;

        private void Shell()
        {
            // The floor with a sill of steel in every door.
            Flat(103,-Room,Room,-I,I,0,1,.15f);
            // Darker along the seats.
            foreach(int side in new[]{-1,1})Flat(109,-Room,Room,Math.Min(side*.78f,side*(I-.12f)),Math.Max(side*.78f,side*(I-.12f)),.0025f,1,.15f);
            foreach(int side in new[]{-1,1})
            {
                float s=side;float from=-Body;
                for(int k=0;k<=MetroLine.CarDoors;k++)
                {
                    bool last=k==MetroLine.CarDoors;float to=last?Body:MetroLine.DoorAt(k)-D;bool end=k==0||last;float i0=from+.66f,i1=to-.66f;const float w0=.92f,w1=1.88f;
                    // Outside: bare steel with two bands in the colour of the line, and a dark band that joins the windows.
                    outside=true;void Out(int ink,float y0,float y1){Side(ink,from,to,y0,y1,s*H,s);}
                    Out(Dark,-.35f,-.02f);Out(113,-.02f,.34f);Out(Navy,.34f,.46f);Out(113,.46f,w0);Out(113,w1,2.18f);Out(Navy,2.18f,2.27f);Out(113,2.27f,2.62f);
                    if(end)Side(Black,from,to,w0,w1,s*H,s);else{Side(Black,from,i0,w0,w1,s*H,s);Side(Black,i1,to,w0,w1,s*H,s);}outside=false;
                    // Inside: a dark foot, light panels and a coving that carries maps and adverts.
                    float r0=k==0?-Room:from,r1=last?Room:to;void In(int ink,float y0,float y1)=>Side(ink,r0,r1,y0,y1,s*I,-s,.2f);In(Graphite,0,.10f);In(Panels,.10f,w0);In(Panels,w1,Slope);
                    if(end)In(Panels,w0,w1);else
                    {
                        Side(Panels,r0,i0,w0,w1,s*I,-s,.2f);Side(Panels,i1,r1,w0,w1,s*I,-s,.2f);float a=Math.Min(s*I,s*H),b=Math.Max(s*I,s*H);
                        Flat(Soot,i0,i1,a,b,w0,1,.3f);Flat(Soot,i0,i1,a,b,w1,-1,.3f);End(Soot,a,b,w0,w1,i0,1,.3f);End(Soot,a,b,w0,w1,i1,-1,.3f);
                        // The rubber round the pane.
                        foreach(float y in new[]{w0,w1-.035f})Box(Black,i0+.001f,i1-.001f,y+.001f,y+.034f,s*(H-.055f),s*(H-.030f));foreach(float x in new[]{i0,i1-.035f})Box(Black,x+.002f,x+.033f,w0+.036f,w1-.036f,s*(H-.055f),s*(H-.030f));
                    }
                    if(last)break;float door=MetroLine.DoorAt(k);from=door+D;
                    outside=true;Side(Dark,to,from,-.35f,-.02f,s*H,s);Side(113,to,from,DoorTop,2.18f,s*H,s);Side(Navy,to,from,2.18f,2.27f,s*H,s);Side(113,to,from,2.27f,2.62f,s*H,s);Side(Steel,to,from,-.02f,0,s*H,s);outside=false;
                    float z0=Math.Min(s*I,s*H),z1=Math.Max(s*I,s*H);Flat(Steel,to,from,z0,z1,0,1);Box(Yellow,to+.01f,from-.01f,0,.006f,s*(I-.11f),s*(I-.04f),"d",.3f);End(Steel,z0,z1,0,DoorTop,to,1,.3f);End(Steel,z0,z1,0,DoorTop,from,-1,.3f);Flat(Steel,to,from,z0,z1,DoorTop,-1);Side(Panels,to,from,DoorTop,Slope,s*I,-s,.2f);
                }
                Vector3 V(float x,float y,float z)=>new Vector3(x,y,s*z);Quad(White,V(-Room,Slope,I),V(-Room,Top,I-Cove),V(Room,Top,I-Cove),V(Room,Slope,I),new Vector3(0,-1,-s),.3f);
            }
            // The roof, rounded at its edges, with the coolers on it.
            outside=true;foreach(int side in new[]{-1,1}){float s=side;Quad(Silver,new Vector3(-Body,2.62f,s*H),new Vector3(-Body,2.80f,s*(H-.10f)),new Vector3(Body,2.80f,s*(H-.10f)),new Vector3(Body,2.62f,s*H),new Vector3(0,.5f,s));Quad(Silver,new Vector3(-Body,2.80f,s*(H-.10f)),new Vector3(-Body,2.90f,s*(H-.42f)),new Vector3(Body,2.90f,s*(H-.42f)),new Vector3(Body,2.80f,s*(H-.10f)),new Vector3(0,1,s));}
            Flat(Silver,-Body,Body,-H+.42f,H-.42f,2.90f,1);foreach(float x in new[]{-4.9f,4.9f}){Box(Grey,x-1.8f,x+1.8f,2.90f,3.18f,-.88f,.88f,"d");foreach(float z in new[]{-.4f,.4f})Box(Dark,x-1.3f,x+1.3f,3.18f,3.20f,z-.26f,z+.26f,"d");}outside=false;
        }
        private void Doors()
        {
            for(int k=0;k<MetroLine.CarDoors;k++)
            {
                float x=MetroLine.DoorAt(k);foreach(int side in new[]{-1,1})
                {
                    if(side>0||!MetroLine.AtPlatform(Which,k)){Leaf(x,0,side);Leaf(x,1,side);}
                    // A display over the door, lamps that blink when it moves, and the cock for emergencies beside it.
                    float s=side;Box(Graphite,x-.56f,x+.56f,2.075f,2.335f,s*(I-.15f),s*(I-.01f),side<0?"b":"f",.4f);foreach(float e in new[]{-1f,1f})Side(Red,x+e*.52f-.02f,x+e*.52f+.02f,2.18f,2.22f,s*(I-.153f),-s,0,1,1.1f);
                    float q=x+D+.09f;Box(Red,q-.05f,q+.05f,1.34f,1.52f,s*(I-.035f),s*I,side<0?"b":"f");Box(White,q-.03f,q+.03f,1.40f,1.46f,s*(I-.040f),s*(I-.035f),side<0?"b":"f");
                }
            }
        }
        // A leaf slides in the wall: thinner than it, so that it never lies in one plane with it.
        private void Leaf(float door,int leaf,int side)
        {
            float s=side,x0=leaf==0?door-D:door+.003f,x1=leaf==0?door-.003f:door+D,a=s*(H-.075f),b=s*(H-.035f);const float y0=.012f,y1=DoorTop-.012f,w0=.86f,w1=1.80f,e=.10f;
            Box(113,x0,x1,y0,w0,a,b,"u",.3f);Box(113,x0,x1,w1,y1,a,b,"d",.3f);Box(113,x0,x0+e,w0,w1,a,b,"udr",.3f);Box(113,x1-e,x1,w0,w1,a,b,"udl",.3f);
            Flat(Soot,x0+e,x1-e,Math.Min(a,b),Math.Max(a,b),w0,1);Flat(Soot,x0+e,x1-e,Math.Min(a,b),Math.Max(a,b),w1,-1);End(Soot,Math.Min(a,b),Math.Max(a,b),w0,w1,x0+e,1);End(Soot,Math.Min(a,b),Math.Max(a,b),w0,w1,x1-e,-1);
            // Rubber where both meet, a yellow line beside it, the band of the line outside.
            float m=leaf==0?x1:x0,o=leaf==0?-1:1;Box(Black,m-o*.0015f,m+o*.022f,y0+.004f,y1-.004f,s*(H-.079f),s*(H-.031f));Box(Yellow,m+o*.030f,m+o*.060f,y0+.02f,y1-.02f,s*(H-.078f),s*(H-.075f),side<0?"b":"f");
            outside=true;Box(Navy,x0+.001f,x1-.001f,.34f,.46f,s*(H-.035f),s*(H-.032f),side<0?"f":"b");outside=false;
        }
        private void Benches()
        {
            foreach(int side in new[]{-1,1})
            {
                float s=side,rail=H-.62f;for(int k=0;k<=MetroLine.CarDoors;k++)
                {
                    MetroLine.Bench(k,out float a,out float b);bool kept=k==0||k==MetroLine.CarDoors;string wall=side<0?"b":"f";
                    if(!MetroLine.Benched(k,side))
                    {
                        // Room for a wheelchair or a pram: a pad to lean on and a bar.
                        Box(Navy,a+.06f,b-.06f,.42f,1.02f,s*(I-.05f),s*I,wall,.2f);Rod(Silver,new Vector3(a+.06f,.80f,s*(I-.12f)),new Vector3(b-.06f,.80f,s*(I-.12f)),.016f);Blue_(a,b,s);
                    }
                    else
                    {
                        int n=MetroLine.SeatsOf(k);float w=(b-a)/n;int ink=kept?Pink:Blue;float front=H-MetroLine.SeatDeep,back=I;
                        for(int i=0;i<n;i++)
                        {
                            float x0=a+w*i+.008f,x1=a+w*(i+1)-.008f;if(RoomModels.Here){seats.Add((new Vector3((x0+x1)*.5f,0,s*front),new Vector3(0,0,-s),x1-x0,back-front-.004f,kept?1:0));continue;}Box(ink,x0,x1,.375f,.44f,s*(front+.012f),s*(back-.10f),"",.16f);Box(ink,x0,x1,.44f,.90f,s*(back-.075f),s*(back-.020f),wall+"d",.16f);
                            // A lighter field in the cloth of the back.
                            Box(kept?32:25,x0+.05f,x1-.05f,.62f,.82f,s*(back-.079f),s*(back-.075f),wall);
                        }
                        Box(Grey,a,b,.345f,.375f,s*front,s*back,wall,.16f);Box(Dark,a+.05f,b-.05f,.05f,.345f,s*(back-.20f),s*back,wall+"u",.2f);for(float x=a+.14f;x<b-.15f;x+=.09f)Box(Black,x,x+.045f,.12f,.27f,s*(back-.203f),s*(back-.20f),wall);
                        Solid(a,b,.345f,.44f,s*front,s*back);Solid(a,b,.44f,.90f,s*(back-.075f),s*back);Solid(a+.05f,b-.05f,.05f,.345f,s*(back-.20f),s*back);
                    }
                    // Screens at the ends of the bench with a post in front.
                    foreach(int e in new[]{0,1})
                    {
                        if(k==0&&e==0||k==MetroLine.CarDoors&&e==1)continue;float x=e==0?a-.026f:b+.026f,z=H-MetroLine.SeatDeep-.005f;Box(Silver,x-.012f,x+.012f,.36f,1.20f,s*(z+.03f),s*(I-.001f),wall,.2f);Solid(x-.012f,x+.012f,.36f,1.20f,s*(z+.03f),s*I);
                        Rod(Steel,new Vector3(x,0,s*z),new Vector3(x,Top,s*z),.017f,10);Rod(Steel,new Vector3(x,1.225f,s*z),new Vector3(x,1.225f,s*(I-.002f)),.014f);
                    }
                }
                // The bar for the straps runs through the car. Every other strap is shorter.
                Rod(Steel,new Vector3(-Room,1.98f,s*rail),new Vector3(Room,1.98f,s*rail),.015f,10);for(int i=0;i<=10;i++){float x=-Room+.35f+i*(Room*2-.7f)/10;Rod(Steel,new Vector3(x,1.98f,s*rail),new Vector3(x,Top,s*rail),.011f,6);}
                int number=0;for(float x=-Room+.62f;x<Room-.5f;x+=.34f)
                {
                    bool door=false;for(int k=0;k<MetroLine.CarDoors;k++)if(Math.Abs(x-MetroLine.DoorAt(k))<D+.10f)door=true;float low=number++%2==0?0:.07f,y=1.74f+low+(door?.05f:0),z=s*rail;
                    Box(Dark,x-.013f,x+.013f,y+.09f,2.0f,z-.005f,z+.005f,"d");Box(Dark,x-.022f,x+.022f,1.955f,2.004f,z-.020f,z+.020f);
                    // A ring with a flat grip.
                    Box(Cream,x-.056f,x+.056f,y-.012f,y+.012f,z-.011f,z+.011f);foreach(float e in new[]{-1f,1f}){float x0=x+e*.054f,x1=x+e*.012f;Vector3 P(float u,float v,float q)=>new Vector3(u,v,z+q);foreach(float q in new[]{-.007f,.007f})Quad(Cream,P(x0-e*.018f,y+.012f,q),P(x1-e*.016f,y+.098f,q),P(x1,y+.098f,q),P(x0,y+.012f,q),new Vector3(0,0,q));Quad(Cream,P(x0,y+.012f,-.007f),P(x1,y+.098f,-.007f),P(x1,y+.098f,.007f),P(x0,y+.012f,.007f),new Vector3(e,.3f,0));}
                }
            }
        }
        // The sign on the floor where the wheelchair stands.
        private void Blue_(float a,float b,float s){float x=(a+b)*.5f,z=I-.45f;Box(Navy,x-.26f,x+.26f,0,.005f,s*(z-.26f),s*(z+.26f),"d");Box(White,x-.075f,x-.025f,.005f,.008f,s*(z+.15f),s*(z+.20f),"d");Box(White,x-.065f,x-.035f,.005f,.008f,s*(z-.02f),s*(z+.135f),"d");Box(White,x-.034f,x+.09f,.005f,.008f,s*(z-.02f),s*(z+.012f),"d");Box(White,x+.091f,x+.12f,.005f,.008f,s*(z-.15f),s*(z+.012f),"d");
            for(int i=2;i<12;i++){double a0=Math.PI*(.12+i/7.0),a1=a0+Math.PI/7;Vector3 P(double t,float r)=>new Vector3(x-.03f+(float)Math.Cos(t)*r,.0082f,s*(z-.09f-(float)Math.Sin(t)*r*-1));Quad(White,P(a0,.095f),P(a0,.125f),P(a1,.125f),P(a1,.095f),Vector3.up);}
        }
        private void Ceiling()
        {
            // From the middle outwards: the panel with the outlets for cool air, the lamps, and the panel to the coving.
            const float duct=Top-.035f;Flat(White,-Room,Room,-.27f,.27f,duct,-1,.3f);foreach(int side in new[]{-1,1})
            {
                float s=side;void Strip(int ink,float z0,float z1,float y,float glow=-1)=>Flat(ink,-Room,Room,Math.Min(s*z0,s*z1),Math.Max(s*z0,s*z1),y,-1,.3f,1,glow);Strip(Black,.27f,.305f,duct);Strip(White,.305f,.40f,duct);Side(White,-Room,Room,duct,Top,s*.40f,s,.3f);
                Strip(White,.40f,.46f,Top);Strip(Lamp,.46f,.62f,Top,1.9f);Strip(White,.62f,I-Cove,Top);
            }
            // Loudspeakers for the announcements, and a camera.
            foreach(float x in new[]{-7.3f,-2.4f,2.4f,7.3f}){Rod(Grey,new Vector3(x,duct-.004f,0),new Vector3(x,duct+.004f,0),.10f,16,true);Rod(Dark,new Vector3(x,duct-.007f,0),new Vector3(x,duct-.003f,0),.08f,16,true);}
            Rod(Dark,new Vector3(0,duct-.05f,0),new Vector3(0,duct+.004f,0),.05f,14,true);
        }
        private void Ends()
        {
            foreach(int e in new[]{-1,1})
            {
                bool cab=e<0?Which==0:Which==MetroLine.Cars-1;float x=e*Room,o=e*Body;
                outside=true;foreach(float s in new[]{-1f,1f})End(Dark,Math.Min(s*Gang,s*H),Math.Max(s*Gang,s*H),-.35f,2.62f,o,e);End(Dark,-Gang,Gang,GangTop,2.62f,o,e);End(Dark,-Gang,Gang,-.35f,-.02f,o,e);if(cab)End(Dark,-Gang,Gang,-.02f,GangTop,o,e);outside=false;
                foreach(float s in new[]{-1f,1f})End(Panels,Math.Min(s*Gang,s*I),Math.Max(s*Gang,s*I),0,Top,x,-e,.2f);End(Panels,-Gang,Gang,GangTop,Top,x,-e,.2f);
                if(!cab)
                {
                    // The way through to the next car, always open.
                    foreach(float s in new[]{-1f,1f}){Side(Graphite,Math.Min(x,o),Math.Max(x,o),0,GangTop,s*Gang,-s,.1f);Box(Silver,x-e*.012f,x,0,GangTop+.04f,s*Gang,s*(Gang+.04f),e<0?"l":"r",.3f);}Flat(Graphite,Math.Min(x,o),Math.Max(x,o),-Gang,Gang,GangTop,-1,.1f);Flat(Steel,Math.Min(x,o),Math.Max(x,o),-Gang,Gang,0,1,.1f);Box(Silver,x-e*.012f,x,GangTop,GangTop+.04f,-Gang,Gang,e<0?"l":"r",.3f);
                }
                else
                {
                    // The door of the driver.
                    End(Steel,-Gang,Gang,0,GangTop,x,-e,.2f);Box(Silver,x-e*.02f,x,.02f,1.98f,-.40f,.40f,e<0?"l":"r",.2f);Box(Black,x-e*.024f,x-e*.02f,1.10f,1.72f,-.24f,.24f,e<0?"l":"r");Box(Graphite,x-e*.06f,x-e*.02f,.96f,1.0f,.24f,.36f,e<0?"l":"r");
                }
                // The number of the car over it, and a fire extinguisher in its case.
                Box(Navy,x-e*.03f,x,2.13f,2.33f,-.20f,.20f,e<0?"l":"r");Digit(Which+1,new Vector3(x-e*.033f,2.23f,0),new Vector3(0,0,-e),new Vector3(-e,0,0),.14f,White,1.05f);
                Box(Red,x-e*.14f,x,.98f,1.62f,-.98f,-.70f,e<0?"l":"r",.2f);Box(White,x-e*.144f,x-e*.14f,1.14f,1.46f,-.93f,-.75f,e<0?"l":"r");Solid(x-e*.14f,x,.98f,1.62f,-.98f,-.70f);
            }
        }
        private void Below()
        {
            outside=true;Box(Dark,-Body+.3f,Body-.3f,-.62f,-.35f,-1.15f,1.15f,"u");Flat(Dark,-Body,Body,-H,H,-.35f,-1);foreach(float x in new[]{-3.4f,-.6f,2.4f})foreach(float z in new[]{-1.28f,.62f})Box(Graphite,x-1.1f,x+1.1f,-.82f,-.36f,z,z+.66f,"u");
            foreach(float x in new[]{-MetroLine.Bogie,MetroLine.Bogie}){foreach(float z in new[]{-1.02f,.92f})Box(Graphite,x-1.45f,x+1.45f,-.50f,-.36f,z,z+.10f,"u");foreach(float w in new[]{-1.05f,1.05f})foreach(float z in new[]{-.72f,.72f})Rod(Grey,new Vector3(x+w,-.45f,z-.065f),new Vector3(x+w,-.45f,z+.065f),.40f,20,true);}outside=false;
        }
        // The nose with the place of the driver, in front of the first and behind the last car.
        private void Cab(int e)
        {
            outside=true;const float tip=1.55f;(float X,float Z,float Y0,float Y1)[] cut={(Body,H,-.35f,2.62f),(Body+.75f,H-.03f,-.40f,2.56f),(Body+1.18f,H-.20f,-.45f,2.05f),(Body+tip,H-.48f,-.48f,1.10f)};
            for(int i=0;i<3;i++)
            {
                var a=cut[i];var b=cut[i+1];Vector3 P((float X,float Z,float Y0,float Y1) c,float s,float y)=>new Vector3(e*c.X,y,s*c.Z);float A(float k,(float X,float Z,float Y0,float Y1) c)=>c.Y0+(c.Y1-c.Y0)*k;
                foreach(float s in new[]{-1f,1f}){float[] at={0,.235f,.275f,.42f,.76f,1};int[] ink={Dark,Navy,113,Black,113};for(int k=0;k<5;k++)Quad(ink[k],P(a,s,A(at[k],a)),P(a,s,A(at[k+1],a)),P(b,s,A(at[k+1],b)),P(b,s,A(at[k],b)),new Vector3(e*.3f,0,s));}
                Quad(i==0?Silver:Black,P(a,-1,a.Y1),P(a,1,a.Y1),P(b,1,b.Y1),P(b,-1,b.Y1),new Vector3(e*.5f,1,0));Quad(Dark,P(a,-1,a.Y0),P(a,1,a.Y0),P(b,1,b.Y0),P(b,-1,b.Y0),new Vector3(0,-1,0));
            }
            var f=cut[3];float x=e*f.X;End(Navy,-f.Z,f.Z,-.10f,.02f,x,e);End(113,-f.Z,f.Z,.02f,.62f,x,e);End(Black,-f.Z,f.Z,.62f,1.10f,x,e);End(Dark,-f.Z,f.Z,-.48f,-.10f,x,e);
            foreach(float s in new[]{-1f,1f}){Box(e<0?Red:Cold,x,x+e*.02f,.74f,.90f,s*.92f-.13f,s*.92f+.13f,e<0?"r":"l",0,2.1f);Box(e<0?Red:Cold,x,x+e*.02f,.74f,.90f,s*.60f-.10f,s*.60f+.10f,e<0?"r":"l",0,e<0?1.2f:2.1f);}Box(Dark,x,x+e*.35f,-.42f,-.18f,-.16f,.16f,e<0?"r":"l");Digit(1,new Vector3(x+e*.006f,.32f,0),new Vector3(0,0,e),new Vector3(e,0,0),.30f,Navy,.6f);outside=false;
        }

        // ---- Boards: where it goes, the line and adverts ----

        // says: first half it stands at that stop or comes to it, second half it has left that stop.
        public static MapBuilder Boards(int car,MetroTrack track,int says)
        {
            int n=track.Calls.Length,stop=track.Calls[says%n].Slot,here=says<n?stop:track.Calls[(says+1)%n].Slot,map=track.Line==0?ShopRooms.LineMap:track.Line==1?ShopRooms.SecondMap:ShopRooms.Network;var b=new MapBuilder();const float light=.80f;var slope=new Vector3(0,Top-Slope,-Cove).normalized;
            for(int k=0;k<MetroLine.CarDoors;k++)foreach(int side in new[]{-1,1})
            {
                float s=side;ShopRooms.Board(b,new Vector3(MetroLine.DoorAt(k),2.205f,s*(I-.154f)),Vector3.right*s,new Vector3(0,0,-s),.96f,map,light*1.05f);
                if(k<MetroLine.CarDoors-1){float m=MetroLine.DoorAt(k)+MetroLine.Pitch*.5f;var up=new Vector3(0,slope.y,slope.z*s);var way=new Vector3(0,slope.z,-slope.y*s);var at=new Vector3(m,(Slope+Top)*.5f,s*(I-Cove*.5f))+way*.006f;ShopRooms.Board(b,at,Vector3.right*s,way,up,2.3f,ShopRooms.StopStrip+here,light*1.1f);}
                if(k>0)ShopRooms.Board(b,new Vector3(MetroLine.DoorAt(k)-D-.32f,1.52f,s*(I-.004f)),Vector3.right*s,new Vector3(0,0,-s),.20f,ShopRooms.Sticker+(k+(side>0?1:0))%4,light);
            }
            foreach(int e in new[]{-1,1})foreach(int side in new[]{-1,1}){float s=side;ShopRooms.Board(b,new Vector3(e*(Room-.62f),1.52f,s*(I-.004f)),Vector3.right*s,new Vector3(0,0,-s),.56f,ShopRooms.Advert+(car*2+(e+1)/2+side+1)%4,light);ShopRooms.Board(b,new Vector3(e*2.9f,2.44f,s*(H+.006f)),Vector3.right*-s,new Vector3(0,0,s),1.05f,ShopRooms.GoesTo+stop,1.5f);}
            return b;
        }

        // ---- Between two cars ----

        // Folds of rubber that bend with the train: each corner belongs in part to the car before it and to the one behind.
        public static SpatialDrivingRoadPreset.SurfaceMesh Bellows(out float[] share)
        {
            const int folds=8;const float gap=MetroLine.Gap*2,wide=Gang,high=GangTop;var b=new MapBuilder();var shares=new List<float>();var ink=Mark(Graphite);var plate=Mark(Dark);
            // Round the passage, from the floor on one side over the top to the floor on the other.
            Vector3 At(int i,int corner,bool outer){float u=i/(folds*2f),fold=i%2==0?0:.045f,z=wide+fold+(outer?.10f:0),y=high+fold+(outer?.10f:0);float x=Body+gap*u;return corner==0?new Vector3(x,-.03f,-z):corner==1?new Vector3(x,y,-z):corner==2?new Vector3(x,y,z):new Vector3(x,-.03f,z);}
            for(int i=0;i<folds*2;i++)for(int c=0;c<3;c++)foreach(bool outer in new[]{false,true})
            {
                Vector3 p0=At(i,c,outer),p1=At(i,c+1,outer),p2=At(i+1,c+1,outer),p3=At(i+1,c,outer);var way=c==0?new Vector3(0,0,1):c==1?new Vector3(0,-1,0):new Vector3(0,0,-1);if(outer)way=way*-1;float L(int k,Vector3 p)=>(outer?.30f:.34f+.16f*Math.Max(0,p.y)/2)*(k%2==0?1:.55f);
                Vector3 T(int k,Vector3 p)=>new Vector3(ink.x,ink.y,L(k,p));b.Quad(p0,p1,p2,p3,way,T(i,p0),T(i,p1),T(i+1,p2),T(i+1,p3));
            }
            // The plate one walks on.
            for(int i=0;i<6;i++){float x0=Body+gap*i/6,x1=Body+gap*(i+1)/6;float l=i%2==0?.42f:.34f;var m=new Vector3(plate.x,plate.y,l);b.Quad(new Vector3(x0,.002f,-wide-.03f),new Vector3(x0,.002f,wide+.03f),new Vector3(x1,.002f,wide+.03f),new Vector3(x1,.002f,-wide-.03f),Vector3.up,m,m,m,m);}
            var mesh=b.ToMesh();share=new float[mesh.Vertices.Length];for(int i=0;i<share.Length;i++)share[i]=Math.Max(0,Math.Min(1,(mesh.Vertices[i].x-Body)/gap));return mesh;
        }

        // ---- Light ----

        private static Vector3 Mark(int ink)=>new Vector3(7/8f+(ink%8+.5f)/64,1-7/8f-(ink/8+.5f)/64,0);
        private readonly Dictionary<(int,int,int,int),float> known=new Dictionary<(int,int,int,int),float>();
        private static readonly Vector3[] rays=Rays(28);
        private static Vector3[] Rays(int n){var r=new Vector3[n];for(int i=0;i<n;i++){double u=(i+.5)/n,a=i*2.399963,s=Math.Sqrt(u);r[i]=new Vector3((float)(s*Math.Cos(a)),(float)Math.Sqrt(1-u),(float)(s*Math.Sin(a)));}return r;}
        // How far a ray gets before it meets a seat, a screen or the walls.
        private float Reach(Vector3 p,Vector3 d,float most,bool walls)
        {
            float best=most;foreach(var (lo,hi) in solids)
            {
                if(lo.x>p.x+most||hi.x<p.x-most)continue;float a=0,e=best;if(!Cut(p.x,d.x,lo.x,hi.x,ref a,ref e)||!Cut(p.y,d.y,lo.y,hi.y,ref a,ref e)||!Cut(p.z,d.z,lo.z,hi.z,ref a,ref e))continue;if(a>1e-4f&&a<best)best=a;
            }
            if(walls){void Wall(float at,float v,float lo,float hi){if(v>1e-5f)best=Math.Min(best,Math.Max(0,(hi-at)/v));else if(v<-1e-5f)best=Math.Min(best,Math.Max(0,(lo-at)/v));}Wall(p.x,d.x,-Room,Room);Wall(p.y,d.y,0,Top);Wall(p.z,d.z,-I,I);}return best;
        }
        private static bool Cut(float p,float v,float lo,float hi,ref float a,ref float e)
        {if(Math.Abs(v)<1e-6f)return p>=lo&&p<=hi;float t0=(lo-p)/v,t1=(hi-p)/v;if(t0>t1)(t0,t1)=(t1,t0);if(t0>a)a=t0;if(t1<e)e=t1;return a<e;}
        private float Raw(Vector3 p,Vector3 n)
        {
            p=p+n*.012f;p=new Vector3(Math.Max(-Room+.01f,Math.Min(Room-.01f,p.x)),Math.Max(.005f,Math.Min(Top-.004f,p.y)),Math.Max(-H+.01f,Math.Min(H-.01f,p.z)));double direct=0;
            foreach(float z in new[]{-.54f,.54f})for(int i=-5;i<=5;i++)
            {
                var l=new Vector3(Math.Max(-Room,Math.Min(Room,p.x+i*.46f+.05f)),Top,z);var d=l-p;float r=d.magnitude;if(r<.02f)continue;d=d*(1/r);float c=Vector3.Dot(d,n);if(c<=0||d.y<=0)continue;if(Reach(p,d,r-.01f,false)<r-.011f)continue;direct+=c*d.y/(r*r+.05);
            }
            var x=Vector3.Cross(n,Math.Abs(n.y)<.9f?Vector3.up:Vector3.right).normalized;var y=Vector3.Cross(x,n);double open=0;foreach(var r in rays){float t=Reach(p,x*r.x+n*r.y+y*r.z,2.2f,true);open+=t*t/(t*t+.45f);}return (float)(.075*Math.Min(9,direct)+.62*open/rays.Length);
        }
        private float Light(Vector3 p,Vector3 n)
        {
            int Q(float v)=>(int)Math.Round(v*500);var key=(Q(p.x),Q(p.y),Q(p.z),(int)Math.Round(n.x*3)*49+(int)Math.Round(n.y*3)*7+(int)Math.Round(n.z*3));if(!known.TryGetValue(key,out float l))known.Add(key,l=Raw(p,n));return l;
        }
        // The light on the bare floor in the middle of the car, against which all is measured, and any other place.
        public float LightAt(Vector3 p,Vector3 n)=>Light(p,n)*Bright;
        private static float Street(Vector3 n)=>.40f+.12f*n.y;
        public MapBuilder Build()
        {
            var to=new MapBuilder();foreach(var f in Faces)
            {
                float wide=Math.Max((f.E-f.A).magnitude,(f.C-f.B).magnitude),high=Math.Max((f.B-f.A).magnitude,(f.C-f.E).magnitude);bool tiled=f.Picture>=100;float step=f.Step>0&&!f.Outside&&f.Glow<0?f.Step:tiled?1.2f:99;if(tiled&&step<1.2f)step=1.2f/(float)Math.Ceiling(1.2f/step-.01f);
                int nx=Math.Max(1,(int)Math.Ceiling(wide/step-.01f)),ny=Math.Max(1,(int)Math.Ceiling(high/step-.01f));float Share(int i,float all,int n)=>tiled?Math.Min(1,i*step/all):i/(float)n;var ink=tiled?default:Mark(f.Picture);int cell=f.Picture-100;
                Vector3 P(float u,float v){var a=f.A+(f.E-f.A)*u;var b=f.B+(f.C-f.B)*u;return a+(b-a)*v;}
                float L(Vector3 p)=>f.Glow>=0?f.Glow:(f.Outside?Street(f.N):Light(p,f.N)*Bright)*f.Shade;
                for(int i=0;i<nx;i++)for(int k=0;k<ny;k++)
                {
                    float u0=Share(i,wide,nx),u1=Share(i+1,wide,nx),v0=Share(k,high,ny),v1=Share(k+1,high,ny);Vector3 a=P(u0,v0),b=P(u0,v1),c=P(u1,v1),d=P(u1,v0);
                    Vector3 T(Vector3 p,float s,float t){if(!tiled)return new Vector3(ink.x,ink.y,L(p));const float e=.0007f;return new Vector3(cell%8/8f+e+(.125f-2*e)*s,1-(cell/8+1)/8f+e+(.125f-2*e)*t,L(p));}
                    float s0=u0*wide/1.2f,t0=v0*high/1.2f;s0-=(float)Math.Floor(s0+1e-4f);t0-=(float)Math.Floor(t0+1e-4f);s0=Math.Max(0,s0);t0=Math.Max(0,t0);float s1=Math.Min(1,s0+(u1-u0)*wide/1.2f),t1=Math.Min(1,t0+(v1-v0)*high/1.2f);to.Quad(a,b,c,d,f.N,T(a,s0,t0),T(b,s0,t1),T(c,s1,t1),T(d,s1,t0));
                }
            }
            foreach(var q in seats)RoomModels.Seat(to,q.At,q.Way,q.Wide,q.Deep,.445f,.91f,q.Cloth,(p,n)=>Light(p,n)*Bright);
            foreach(var (shape,ink,open) in rods){var at=Mark(ink);to.Append(shape,(p,n)=>new Vector3(at.x,at.y,open?Street(n):Light(p,n)*Bright));}return to;
        }
    }
}
