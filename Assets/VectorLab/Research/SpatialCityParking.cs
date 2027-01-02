using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The car parks: a building of three storeys and a roof with ramps between them, and open ones on the ground.
    // Each lies west of a street that runs in z, with a way in from the north and a way out in the south.
    public static class SpatialCityParking
    {
        public const float Storey=3.2f,Ramp=26,Ease=4;
        // Levels of the building, the roof among them.
        public const int Levels=4;
        // Seen from the front: how far back the parts of the building lie.
        public const float RowEast=.3f,Aisle=5.3f,RowWest=11.5f,Down=16.8f,Up=21.2f,Back=25.6f;
        // The same for an open one: the lane at the street, the double row, the lane behind it, the last row.
        public const float LotRow=7.5f,LotLane=17.7f,LotLast=23.7f,LotBack=28.7f,Bay=2.55f;
        public sealed class Site
        {
            public readonly double Edge,Middle,Walk;public readonly bool Tall;
            public Site(int road,double middle,double walk,bool tall){Edge=SpatialCity.RoadX[road]-SpatialCity.Half(SpatialCity.KindX(road));Middle=middle;Walk=walk;Tall=tall;}
            // The front stands behind the wide pavement everywhere.
            public float X1=>(float)(Edge-SpatialCity.PavementWidth);
            public float X0=>X1-(Tall?Back:LotBack);
            public float Half=>Tall?21.5f:19.5f;
            // The ways in and out lie so far from the middle.
            public double Way=>Tall?18:14.3;
            // A place by how far it lies behind the front and how far north of the middle.
            public Vector3 At(float back,float north,float y=0)=>new Vector3(X1-back,y,(float)Middle+north);
        }
        // A building comes first in every town; the city has two of them.
        private static Site[] Lie()=>SpatialCity.Seoul?
            new[]{new Site(8,250,SpatialCity.PavementWidth,true),new Site(8,-206,SpatialCity.PavementWidth,false),new Site(10,-104,SpatialCity.PavementWidth,false),new Site(2,250,SpatialCity.NarrowPavement,false),
                new Site(19,61,SpatialCity.PavementWidth,true),new Site(20,-107,SpatialCity.PavementWidth,false),new Site(15,67,SpatialCity.NarrowPavement,false),
                // One within a short walk of every quarter with shops, and of the large park.
                new Site(2,-224,SpatialCity.PavementWidth,false),new Site(17,-206,SpatialCity.PavementWidth,false),new Site(17,264,SpatialCity.PavementWidth,false),new Site(20,176,SpatialCity.PavementWidth,false),
                new Site(22,-16,SpatialCity.PavementWidth,false),new Site(20,349,SpatialCity.PavementWidth,false),
                // Round the new centre in the east.
                new Site(24,171,SpatialCity.PavementWidth,true),new Site(23,171,SpatialCity.PavementWidth,false),new Site(27,-203,SpatialCity.PavementWidth,true),new Site(28,-107,SpatialCity.PavementWidth,false),
                new Site(29,15,SpatialCity.PavementWidth,false),new Site(24,348,SpatialCity.PavementWidth,false)}:
            new[]{new Site(9,-130,SpatialCity.PavementWidth,true),new Site(9,-5,SpatialCity.PavementWidth,false),new Site(10,-130,SpatialCity.PavementWidth,false),new Site(5,-100,SpatialCity.NarrowPavement,false)};
        public static Site[] Sites{get;private set;}=Lie();
        private static Site[] towers=Array.FindAll(Sites,s=>s.Tall);
        internal static void Relay(){Sites=Lie();towers=Array.FindAll(Sites,s=>s.Tall);Spaces=Lay();}
        // One marked place: its middle on its level, and where the nose of a car points.
        public readonly struct Space
        {
            public readonly Vector3 At,Nose;public readonly int Site,Level,Column;public readonly bool Through;
            public Space(Vector3 at,Vector3 nose,int site,int level,int column,bool through){At=at;Nose=nose;Site=site;Level=level;Column=column;Through=through;}
        }
        public static Space[] Spaces{get;private set;}=Lay();
        private static Space[] Lay()
        {
            var list=new List<Space>();
            for(int s=0;s<Sites.Length;s++)
            {
                var site=Sites[s];
                if(site.Tall)
                {
                    for(int k=0;k<Levels;k++)for(int g=0;g<3;g++)for(int i=0;i<3;i++)
                    {
                        float north=-9.5f+g*8-1.25f+i*2.5f;int column=g*3+i;
                        list.Add(new Space(site.At(RowEast+2.5f,north+.25f,Height(k)),Vector3.right,s,k,column,false));list.Add(new Space(site.At(RowWest+2.6f,north+.25f,Height(k)),Vector3.left,s,k,column,false));
                    }
                    continue;
                }
                for(int i=0;i<7;i++)
                {
                    float north=(i-3)*Bay;list.Add(new Space(site.At(LotRow+2.6f,north,Ground),Vector3.right,s,0,i,true));list.Add(new Space(site.At(LotRow+7.6f,north,Ground),Vector3.right,s,0,i,true));list.Add(new Space(site.At(LotLast+2.4f,north,Ground),Vector3.left,s,0,i,false));
                }
            }
            return list.ToArray();
        }
        // Kept free for those who come and go: they swing in from behind and leave towards the front, always forward.
        public static readonly int[] Guests={3};
        public static bool Kept(Space s)
        {
            if(Sites[s.Site].Tall||Math.Abs(s.At.x-Sites[s.Site].At(LotLast+2.4f,0).x)<.1f)return false;
            foreach(int g in Guests)if(Math.Abs(s.Column-g)<2)return true;return false;
        }
        // Under a deck, where no rain falls.
        public static bool Covered(Vector3 p)=>Inside(p.x,p.z)&&p.y<Height(Levels-1)-.2f;
        private const float Ground=(float)SpatialCity.CurbHeight;
        public static float Height(int level)=>Ground+Storey*level;
        // The site a place lies on, with some room around it; -1 for none.
        public static int Of(double x,double z,double room=0)
        {
            for(int i=0;i<Sites.Length;i++){var s=Sites[i];if(x>s.X0-room&&x<s.Edge+room&&z>s.Middle-s.Half-room&&z<s.Middle+s.Half+room)return i;}
            return -1;
        }
        // Inside the walls of the building, from edge to edge of its decks.
        public static bool Inside(double x,double z,double room=0)=>Tower(x,z,room)!=null;
        // The building a place lies in, with some room around it; null for none.
        public static Site Tower(double x,double z,double room=0){foreach(var s in towers)if(x>s.X0-room&&x<s.X1+room&&Math.Abs(z-s.Middle)<s.Half+room)return s;return null;}
        // The way up a ramp: level at both ends, bent softly.
        public static double Climb(double s,out double slope)
        {
            const double g=Storey/(Ramp-Ease);slope=0;if(s<=0)return 0;if(s>=Ramp)return Storey;
            if(s<Ease){slope=g*s/Ease;return g*s*s/(2*Ease);}if(s>Ramp-Ease){double r=Ramp-s;slope=g*r/Ease;return Storey-g*r*r/(2*Ease);}
            slope=g;return g*(s-Ease*.5);
        }
        // What lies under somebody at that height inside the building: the highest floor that is not above them.
        public static double Floor(double x,double y,double z,out double dx,out double dz)
        {
            dx=dz=0;var s=Tower(x,z)??Sites[0];double back=s.X1-x,north=z-s.Middle,over=y+.6-Ground;
            if(back<Down-.1||Math.Abs(north)>=Ramp*.5){int k=(int)Math.Floor(over/Storey);return Ground+Storey*Math.Max(0,Math.Min(Levels-1,k));}
            // Up goes the one at the back towards the south, down the other one, also towards the south.
            bool up=back>Up-.1;double rise=Climb(up?Ramp*.5-north:north+Ramp*.5,out double slope);dz=up?-slope:slope;
            int level=(int)Math.Floor((over-rise)/Storey);return Ground+Storey*Math.Max(0,Math.Min(Levels-2,level))+rise;
        }
        public static int LevelAt(Vector3 p)=>Inside(p.x,p.z)?Math.Max(0,Math.Min(Levels-1,(int)Math.Floor((p.y+.6-Ground)/Storey))):0;
        // How far a look gets before a wall of the building stops it, 0 to 1.
        public static float Sight(Vector3 from,Vector3 to,float room)
        {
            var s=Tower(from.x,from.z,30);if(s==null)return 1;float best=1;var d=to-from;float top=Height(Levels-1);
            void Wall(float b0,float b1,float n0,float n1,float y0,float y1)
            {
                float a=0,e=best;bool Cut(float p,float v,float lo,float hi){if(Math.Abs(v)<1e-6f)return p>lo&&p<hi;float t0=(lo-p)/v,t1=(hi-p)/v;if(t0>t1)(t0,t1)=(t1,t0);a=Math.Max(a,t0);e=Math.Min(e,t1);return a<e;}
                if(Cut(from.x,d.x,s.X1-b1-room,s.X1-b0+room)&&Cut(from.z,d.z,(float)s.Middle+n0-room,(float)s.Middle+n1+room)&&Cut(from.y,d.y,y0-room,y1+room)&&a>0)best=a;
            }
            Wall(Back-.3f,Back,-s.Half,s.Half,0,top+1.1f);foreach(float b in new[]{Down-.2f,Up-.2f})Wall(b,b+.2f,-13,13,0,top+1);
            for(int k=1;k<Levels;k++){float y=Height(k);Wall(0,Down-.2f,-s.Half,s.Half,y-.28f,y);foreach(float e in new[]{-1f,1f})Wall(Down-.2f,Back,e>0?13:-s.Half,e>0?s.Half:-13,y-.28f,y);}
            Wall(Up,Back,-13,-12.8f,0,Height(1)-.3f);Wall(Down,Up,12.8f,13,0,Height(1)-.3f);
            for(int k=0;k<Levels;k++){float y=Height(k);foreach(float e in new[]{-1f,1f})Wall(0,Back,e>0?s.Half-.3f:-s.Half,e>0?s.Half:-s.Half+.3f,y-.28f,y+1.05f);Wall(0,.3f,k==0?-14.6f:-s.Half,k==0?14.6f:s.Half,y-.28f,y+1.05f);}
            return best;
        }
    }

    public static partial class SpatialCityScenery
    {
        // Faces that are neither upright nor level.
        private static List<(Vector3 A,Vector3 B,Vector3 C,Vector3 D,Vector3 Way,Part Part)> slopes=new List<(Vector3,Vector3,Vector3,Vector3,Vector3,Part)>();
        private static void CarParks(SpatialCity.Block b,Before since)
        {
            foreach(var s in SpatialCityParking.Sites)
            {
                float mx=(s.X0+s.X1)*.5f,z0=(float)s.Middle-s.Half,z1=(float)s.Middle+s.Half;if(mx<b.X0||mx>b.X1||s.Middle<b.Z0||s.Middle>b.Z1)continue;
                if(s.X0<b.X0+b.Walk||z0<b.Z0+b.Walk||z1>b.Z1-b.Walk||Math.Abs(b.X1-s.Edge)>.01)throw new InvalidOperationException("No room for a car park");
                Vacate(s.X0-.2f,(float)b.X1,z0-.2f,z1+.2f,since);if(s.Tall)Garage(s);else Lot(s);
            }
        }
        // Slab by how far it lies behind the front and north of the middle.
        private static void Block(SpatialCityParking.Site s,float b0,float b1,float y0,float y1,float n0,float n1,Part part,bool solid=false)=>Slab(s.X1-b1,s.X1-b0,y0,y1,(float)s.Middle+n0,(float)s.Middle+n1,part,solid);
        private static void Solid(SpatialCityParking.Site s,float b0,float b1,float y0,float y1,float n0,float n1)=>poles.Add(new StaticBoxContact(new Vector3(s.X1-b1,y0,(float)s.Middle+n0),new Vector3(s.X1-b0,y1,(float)s.Middle+n1)));
        private static void Sheet(SpatialCityParking.Site s,float b0,float b1,float n0,float n1,float y,Part part)=>sheets.Add((s.X1-b1,s.X1-b0,(float)s.Middle+n0,(float)s.Middle+n1,y,part));
        // The machine for the tickets, the raised arm behind it and the bar that shows how high a car may be.
        private static void Gate(SpatialCityParking.Site s,bool into,bool bar)
        {
            float z=(float)(into?s.Way:-s.Way),side=into?-1:1,b=bar?-1.2f:.9f;
            Block(s,b-.2f,b+.2f,0,1.25f,z+side*2.95f-.2f,z+side*2.95f+.2f,Part.Red,true);Block(s,b-.21f,b+.21f,.85f,1.1f,z+side*2.95f-.21f,z+side*2.95f-.02f*side,Part.Dark);
            var foot=s.At(b+.7f,z+side*2.95f,Base);Block(s,b+.55f,b+.85f,0,1.05f,z+side*2.95f-.15f,z+side*2.95f+.15f,Part.LineYellow,true);
            for(int i=0;i<6;i++){var way=new Vector3(0,.97f,-side*.24f);var p=foot+Vector3.up*.95f+way*(i*.45f);bars.Add((p,p+way*.45f,.045f,.045f,i%2==0?Part.LineWhite:Part.Red,6));}
        }
        // White P on dark, as large as asked, read from the street.
        private static void Letter(Vector3 middle,Vector3 way,float tall,string text="P")
        {
            var across=new Vector3(Math.Abs(way.x),0,Math.Abs(way.z));float wide=tall*(.35f+.75f*text.Length);bits.Add((middle,across*wide+Vector3.up*(tall*1.5f)+(new Vector3(1,0,1)-across)*.1f,Part.Dark));
            Digits(text,middle+Vector3.Cross(Vector3.up,way)*.054f,way,tall);
        }
        private static void Garage(SpatialCityParking.Site s)
        {
            const float back=SpatialCityParking.Back,down=SpatialCityParking.Down,up=SpatialCityParking.Up,h=SpatialCityParking.Storey;float half=s.Half,roof=h*(SpatialCityParking.Levels-1);
            Sheet(s,0,back,-half,half,Base+.008f,Part.Yard);
            for(int k=1;k<SpatialCityParking.Levels;k++)
            {
                float y=h*k;Block(s,0,down-.2f,y-.28f,y,-half,half,Part.Yard);Block(s,down-.2f,back,y-.28f,y,13,half,Part.Yard);Block(s,down-.2f,back,y-.28f,y,-half,-13,Part.Yard);
                // Beams under the deck.
                for(int i=0;i<4;i++)Block(s,.3f,down-.2f,y-.62f,y-.28f,-12.2f+i*8,-11.8f+i*8,Part.Trim);
            }
            // The ramps, bent at both ends, seen from above and below.
            const int parts=13;
            for(int k=0;k+1<SpatialCityParking.Levels;k++)foreach(bool climbs in new[]{true,false})
            {
                float b0=climbs?up:down,b1=climbs?back-.3f:up-.2f;
                for(int i=0;i<parts;i++)
                {
                    float r0=SpatialCityParking.Ramp*i/parts,r1=SpatialCityParking.Ramp*(i+1)/parts,y0=Base+h*k+(float)SpatialCityParking.Climb(r0,out _)+.006f,y1=Base+h*k+(float)SpatialCityParking.Climb(r1,out _)+.006f;
                    float n0=climbs?13-r0:r0-13,n1=climbs?13-r1:r1-13;Vector3 a=s.At(b0,n0,y0),b=s.At(b1,n0,y0),c=s.At(b1,n1,y1),d=s.At(b0,n1,y1),thick=Vector3.up*-.26f;
                    slopes.Add((a,b,c,d,Vector3.up,Part.Pavement));slopes.Add((a+thick,b+thick,c+thick,d+thick,Vector3.down,Part.Trim));
                }
            }
            // Walls between and behind them, and edges all round that a car does not break through.
            Block(s,back-.3f,back,0,roof+1.1f,-half,half,Part.Wall);Solid(s,back-.3f,back,-.5f,Base+roof+1.1f,-half,half);
            foreach(float b in new[]{down-.2f,up-.2f}){Block(s,b,b+.2f,0,roof+1,-13,13,Part.Trim);Solid(s,b,b+.2f,-.5f,Base+roof+1,-13,13);}
            foreach(float e in new[]{-1f,1f})Solid(s,0,back,-.5f,Base+roof+1.05f,e>0?half-.3f:-half,e>0?half:-half+.3f);
            Solid(s,0,.3f,-.5f,Base+roof+1.05f,-14.6f,14.6f);foreach(float e in new[]{-1f,1f}){Solid(s,0,.3f,Base+2.7f,Base+roof+1.05f,e>0?14.6f:-half,e>0?half:-14.6f);Solid(s,0,.3f,-.5f,Base+2.7f,e>0?21.2f:-half,e>0?half:-21.2f);}
            for(int k=0;k<SpatialCityParking.Levels;k++)
            {
                float y=h*k,low=k==0?0:y-.3f;foreach(float e in new[]{-1f,1f})Block(s,0,back,low,y+1.05f,e>0?half-.3f:-half,e>0?half:-half+.3f,Part.Wall);
                if(k==0)Block(s,0,.3f,0,1.05f,-14.6f,14.6f,Part.Wall);else Block(s,-.02f,.3f,y-.3f,y+1.05f,-half,half,Part.Wall);
                if(k+1<SpatialCityParking.Levels)foreach(float e in new[]{-1f,1f})foreach(float b in new[]{0f,back-.5f})Block(s,b,b+.5f,y,y+h,e>0?half-.5f:-half,e>0?half:-half+.5f,Part.Trim);
            }
            // Nobody drives under the lowest ramps or into the openings of the roof.
            Block(s,up,back-.3f,0,h-.45f,-13,-12.8f,Part.Wall,true);Block(s,down,up-.2f,0,h-.45f,12.8f,13,Part.Wall,true);
            foreach(bool climbs in new[]{true,false})
            {
                float b0=climbs?up:down,b1=climbs?back-.3f:up-.2f,n0=climbs?12.8f:-13;Block(s,b0,b1,roof,roof+1,n0,n0+.2f,Part.Trim);Solid(s,b0,b1,Base+roof-.4f,Base+roof+1,n0,n0+.2f);
            }
            // Slender fins in front.
            for(float n=-half+.6f;n<half;n+=1.15f)Block(s,-.22f,-.06f,h-.3f,roof+1.1f,n-.03f,n+.03f,Part.Metal);
            // Pillars with a yellow foot and the number of the storey.
            for(int i=0;i<4;i++)foreach(float b in new[]{SpatialCityParking.Aisle-.55f,SpatialCityParking.RowWest+.1f})
            {
                float n=-12+8*i;Block(s,b,b+.45f,0,roof,n-.22f,n+.22f,Part.Trim);Solid(s,b,b+.45f,-.5f,Base+roof-.3f,n-.22f,n+.22f);
                for(int k=0;k+1<SpatialCityParking.Levels;k++)
                {
                    Block(s,b-.012f,b+.462f,h*k,h*k+.95f,n-.232f,n+.232f,Part.LineYellow);Block(s,b-.016f,b+.466f,h*k+.35f,h*k+.6f,n-.236f,n+.236f,Part.Dark);
                    foreach(float e in new[]{-1f,1f})Letter(s.At(b+.225f,n+e*.25f,Base+h*k+1.75f),new Vector3(-e,0,0),.34f,(k+1)+"F");
                }
            }
            for(int k=0;k<SpatialCityParking.Levels;k++)
            {
                float y=Base+h*k+(k==0?.016f:.006f);
                for(int g=0;g<3;g++)for(int i=0;i<4;i++){float n=-11.75f+g*8+i*2.5f;Sheet(s,.35f,SpatialCityParking.Aisle-.1f,n-.05f,n+.05f,y,Part.LineWhite);Sheet(s,SpatialCityParking.RowWest+.1f,down-.3f,n-.05f,n+.05f,y,Part.LineWhite);}
                // Where the ramps begin and end.
                foreach(float e in new[]{-13.4f,13.1f})Sheet(s,down,back-.4f,e,e+.3f,y,Part.LineYellow);
                if(k+1<SpatialCityParking.Levels)for(float n=-18;n<19;n+=4.5f)foreach(float b in new[]{3f,8.4f,14f})bits.Add((s.At(b,n,Base+h*k+2.86f),new Vector3(.14f,.05f,1.3f),Part.Lamp));
                else
                {
                    // Roof-deck light poles and night illumination so the top parking deck is never pitch black.
                    foreach(float n in new[]{-12f,0f,12f})
                    {
                        var foot=s.At(8.4f,n,Base+h*k);
                        bars.Add((foot,foot+Vector3.up*4.4f,.07f,.05f,Part.Metal,8));
                        bits.Add((foot+Vector3.up*4.42f,new Vector3(.95f,.07f,.28f),Part.Metal));
                        bits.Add((foot+Vector3.up*4.36f,new Vector3(.75f,.05f,.22f),Part.Lamp));
                        lanterns.Add(new Lantern(foot,Vector3.right,4.3f,0));
                    }
                }
            }
            Letter(s.At(-.3f,0,Base+roof+3.2f),new Vector3(0,0,1),2.6f);foreach(float n in new[]{-.8f,.8f})Block(s,-.26f,-.16f,roof+.9f,roof+1.6f,n-.05f,n+.05f,Part.Metal);
            foreach(bool into in new[]{true,false})
            {
                Gate(s,into,false);float n=(float)(into?s.Way:-s.Way);var a=s.At(-.5f,n-2.9f,Base+2.45f);bars.Add((a,a+Vector3.forward*5.8f,.07f,.07f,Part.LineYellow,8));
                foreach(float e in new[]{-2.6f,2.6f})bars.Add((s.At(-.5f,n+e,Base+2.45f),s.At(-.1f,n+e,Base+3),.02f,.02f,Part.Metal,5));
            }
        }
        private static void Lot(SpatialCityParking.Site s)
        {
            const float row=SpatialCityParking.LotRow,lane=SpatialCityParking.LotLane,last=SpatialCityParking.LotLast,back=SpatialCityParking.LotBack,bay=SpatialCityParking.Bay;float half=s.Half;
            Sheet(s,0,back-.2f,-half+.2f,half-.2f,Base+.008f,Part.Road);
            // Low walls towards the neighbours; a hedge at the street with a gap for those on foot.
            Block(s,back-.2f,back,0,1.2f,-half,half,Part.Wall,true);foreach(float e in new[]{-1f,1f})Block(s,1,back,0,1.2f,e>0?half-.2f:-half,e>0?half:-half+.2f,Part.Wall,true);
            foreach(float e in new[]{-1f,1f})
            {
                float n0=e>0?1.2f:-10.6f,n1=e>0?10.6f:-1.2f;Block(s,.2f,1.2f,0,.3f,n0,n1,Part.Curb,true);Sheet(s,.3f,1.1f,n0+.1f,n1-.1f,Base+.31f,Part.Grass);
                for(float n=n0+.6f;n<n1-.3f;n+=.85f)bushes.Add((s.At(.7f,n,Base+.55f),.42f));
            }
            for(int i=0;i<=7;i++)
            {
                float n=(i-3.5f)*bay;Sheet(s,row,lane,n-.05f,n+.05f,Base+.016f,Part.LineWhite);Sheet(s,last,back-.3f,n-.05f,n+.05f,Base+.016f,Part.LineWhite);
            }
            Sheet(s,row+5.05f,row+5.15f,-3.5f*bay,3.5f*bay,Base+.016f,Part.LineWhite);
            // Stops for the wheels at the back, two lamps over the middle.
            for(int i=0;i<7;i++)Block(s,back-.75f,back-.6f,0,.1f,(i-3)*bay-.8f,(i-3)*bay+.8f,Part.LineYellow);
            foreach(float e in new[]{-1f,1f})
            {
                float n=e*3.5f*bay+e*.35f;var foot=s.At(row+5.1f,n,Base);bars.Add((foot,foot+Vector3.up*6.2f,.07f,.05f,Part.Metal,8));poles.Add(new StaticBoxContact(foot+new Vector3(-.09f,-.5f,-.09f),foot+new Vector3(.09f,6,.09f)));
                foreach(float w in new[]{-1f,1f}){bits.Add((foot+new Vector3(w*.75f,6.2f,0),new Vector3(1.2f,.07f,.3f),Part.Metal));bits.Add((foot+new Vector3(w*.85f,6.15f,0),new Vector3(.8f,.04f,.24f),Part.Lamp));}
            }
            Gate(s,true,false);Gate(s,false,false);
            var sign=s.At(.7f,-10.0f,Base);bars.Add((sign,sign+Vector3.up*3.6f,.06f,.06f,Part.Metal,8));poles.Add(new StaticBoxContact(sign+new Vector3(-.08f,-.5f,-.08f),sign+new Vector3(.08f,3.6f,.08f)));
            foreach(float e in new[]{-1f,1f})Letter(sign+new Vector3(0,3.5f,e*.06f),new Vector3(-e,0,0),.95f);
        }
    }
}
