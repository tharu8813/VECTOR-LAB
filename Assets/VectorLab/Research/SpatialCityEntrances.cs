using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The ways down to the underground at the crossings of the boulevards: stairs under a glass roof and a passage
    // under the pavement. From there one comes out before the gates of the nearest station.
    public static class SpatialCityEntrances
    {
        // Half the width of the stairs; how far from the front edge of the roof they begin and end, where the ground
        // closes over them, where the passage ends, and from where on one is on the way to the station.
        public const float Half=1.56f,Front=3.6f,From=.5f,To=6.5f,Open=7.06f,End=12,Leaves=9,Deep=3.3f,Lid=.5f;
        public sealed class Entrance
        {
            // The middle of the roof, the way it opens, and the number on its post.
            public float X,Z;public bool AlongZ;public int Way,Number;
            public SpatialCityVenues.Site Station;
            public Vector3 Into=>AlongZ?new Vector3(0,0,-Way):new Vector3(-Way,0,0);
            public Vector3 Right=>Vector3.Cross(Vector3.up,Into);
            // From the middle of the front edge: to the right of whoever goes in, ahead, and up from the pavement.
            public Vector3 At(float side,float ahead,float up=0)=>new Vector3(X,SpatialCityScenery.Base+up,Z)+Right*side+Into*(ahead-Front);
            public void Local(double x,double z,out float side,out float ahead){float dx=(float)x-X,dz=(float)z-Z;var r=Right;var i=Into;side=dx*r.x+dz*r.z;ahead=dx*i.x+dz*i.z+Front;}
            internal readonly List<StaticBoxContact> Walls=new List<StaticBoxContact>();internal StaticBoxContact Roof;
            internal StaticBoxContact Box(float s0,float s1,float a0,float a1,float y0,float y1){var p=At(s0,a0,y0);var q=At(s1,a1,y1);return new StaticBoxContact(new Vector3(Math.Min(p.x,q.x),Math.Min(p.y,q.y),Math.Min(p.z,q.z)),new Vector3(Math.Max(p.x,q.x),Math.Max(p.y,q.y),Math.Max(p.z,q.z)));}
        }
        private static Entrance[] all;
        internal static void Forget()=>all=null;
        public static Entrance[] All=>all??=Lay();
        private static Entrance[] Lay()
        {
            var list=new List<Entrance>();foreach(var site in SpatialCityVenues.All)
            {
                if(!site.Sunk)continue;
                foreach(float side in new[]{4f,site.HallWide-4})
                {
                    var c=site.At(side,Front+1);
                    Add(c.x,c.z,site.Side>=2,site.Side%2==0?-1:1,site);
                }
            }
            if(!SpatialCity.Seoul)return list.ToArray();const float plaza=SpatialCityScenery.Plaza;
            foreach(var b in SpatialCity.Blocks)
            {
                if(b.Use!=SpatialCity.District.Towers||SpatialCity.OldTown(b))continue;
                bool west=b.I0==SpatialCity.AvenueX,east=b.I1==SpatialCity.AvenueX,south=b.J0==SpatialCity.AvenueZ,north=b.J1==SpatialCity.AvenueZ;if(!(west||east)||!(south||north))continue;
                float walk=(float)b.Walk,x0=(float)b.X0+walk,x1=(float)b.X1-walk,z0=(float)b.Z0+walk,z1=(float)b.Z1-walk;
                Add(west?x0+plaza*.5f:x1-plaza*.5f,south?z0+plaza+9:z1-plaza-9,true,south?1:-1,null);
                Add(west?x0+plaza+9:x1-plaza-9,south?z0+plaza*.5f:z1-plaza*.5f,false,west?1:-1,null);
            }
            return list.ToArray();
            void Add(float x,float z,bool alongZ,int way,SpatialCityVenues.Site station)
            {
                station??=SpatialCityVenues.Nearest(SpatialCityVenues.Sort.Metro,x,z);if(station==null)return;
                int number=1;foreach(var other in list)if(other.Station==station)number++;
                var e=new Entrance{X=x,Z=z,AlongZ=alongZ,Way=way,Number=number,Station=station};
                // Earth beside the stairs, the end of the passage, and the pavement over it.
                foreach(int s in new[]{-1,1})e.Walls.Add(e.Box(s*Half,s*(Half+.35f),From-.05f,End,-Deep-1,0));e.Walls.Add(e.Box(-Half-.35f,Half+.35f,End,End+.4f,-Deep-1,0));e.Roof=e.Box(-Half-.35f,Half+.35f,Open,End+.4f,-Lid,-.01f);list.Add(e);
            }
        }
        // Where the ground is open, as it lies on the map.
        public static IEnumerable<(float X0,float X1,float Z0,float Z1)> Wells()
        {foreach(var e in All){var p=e.At(-Half,From);var q=e.At(Half,Open);yield return (Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z));}}
        public static Entrance Exit(SpatialCityVenues.Site station,int number)
        {foreach(var e in All)if(e.Station==station&&e.Number==number)return e;return null;}
        public static Entrance Near(double x,double z,double reach){Entrance found=null;double best=reach*reach;foreach(var e in All){double dx=e.X-x,dz=e.Z-z,d=dx*dx+dz*dz;if(d<best){best=d;found=e;}}return found;}
        // The one whose stairs or passage somebody at that height is in.
        public static Entrance Of(double x,double y,double z)
        {
            var e=Near(x,z,13);if(e==null)return null;e.Local(x,z,out float s,out float a);
            return Math.Abs(s)<=Half+.14f&&a>From&&(a<=Open||a<End+.3f&&y<SpatialCityScenery.Base-Deep*.5f)?e:null;
        }
        // The steps under somebody, a ramp to walk on; NaN beside them.
        public static double Floor(double x,double y,double z)
        {var e=Of(x,y,z);if(e==null)return double.NaN;e.Local(x,z,out _,out float a);return SpatialCityScenery.Base-Deep*Math.Max(0,Math.Min(1,(a-From)/(To-From)));}
        public static void Solids(double x,double z,float reach,double y,List<StaticBoxContact> into)
        {
            var e=Near(x,z,14);if(e==null||y>SpatialCityScenery.Base-.02)return;
            foreach(var b in e.Walls)if(b.Max.y>y+FootPlayer.Climb&&b.Min.y<y+FootPlayer.Tall&&x>b.Min.x-reach&&x<b.Max.x+reach&&z>b.Min.z-reach&&z<b.Max.z+reach)into.Add(b);
        }
        // What stops the camera there.
        public static IEnumerable<StaticBoxContact> Blinds(Vector3 from)
        {var e=Near(from.x,from.z,16);if(e==null)yield break;foreach(var b in e.Walls)yield return b;yield return e.Roof;}
    }

    public sealed partial class ShopRooms
    {
        // The stairs and the passage seen from the front edge of the roof; zero is the pavement and all of it lies below.
        private void MetroWay()
        {
            const float deep=SpatialCityEntrances.Deep,from=SpatialCityEntrances.From,to=SpatialCityEntrances.To,open=SpatialCityEntrances.Open,end=SpatialCityEntrances.End,lid=SpatialCityEntrances.Lid;
            // Daylight falls in from the street, lamps shine in the passage.
            ghost=true;ambient=.42f;lamps.Clear();foreach(float z in new[]{.6f,2.8f})lamps.Add(new Vector3(W*.5f,1.6f,z));foreach(float z in new[]{8.0f,9.9f,11.4f})foreach(float x in new[]{W*.3f,W*.7f})lamps.Add(new Vector3(x,-lid-.05f,z));lamps.Add(new Vector3(W*.5f,-1.2f,5.2f));
            const int steps=22;const float rise=deep/steps,run=(to-from)/steps;
            for(int i=0;i<steps;i++)
            {
                float z=from+i*run,y=-i*rise-.002f,z1=z+run;Face(new Vector3(0,y,z),new Vector3(0,y,z1),new Vector3(W,y,z1),new Vector3(W,y,z),Vector3.up,Cell(11).Cut(0,0,1,.25f),1.05f);
                Face(new Vector3(0,y+.003f,z1-.045f),new Vector3(0,y+.003f,z1),new Vector3(W,y+.003f,z1),new Vector3(W,y+.003f,z1-.045f),Vector3.up,Ink(i==0||i==steps-1?18:47),1.0f);
                Face(new Vector3(0,y-rise,z1),new Vector3(0,y,z1),new Vector3(W,y,z1),new Vector3(W,y-rise,z1),Vector3.forward,Ink(45),.95f);
            }
            Panel(new Vector3(0,-deep,to),Vector3.right,Vector3.forward,W,end-to,Vector3.up,1,1.2f);Panel(new Vector3(0,-lid,open),Vector3.right,Vector3.forward,W,end-open,Vector3.down,13,1.2f);
            Panel(new Vector3(.005f,-deep,from),Vector3.forward,Vector3.up,end-from,deep,Vector3.right,7,1.2f);Panel(new Vector3(W-.005f,-deep,end),Vector3.back,Vector3.up,end-from,deep,Vector3.left,7,1.2f);Panel(new Vector3(0,-deep,end-.01f),Vector3.right,Vector3.up,W,deep-lid,Vector3.back,7,1.2f);
            // The edge of the pavement over the way in, with a board, and the wall that carries the ground at the front.
            Face(new Vector3(0,-lid,open),new Vector3(0,0,open),new Vector3(W,0,open),new Vector3(W,-lid,open),Vector3.back,Ink(27),1);
            Put(W*.5f,open,0);Plate(0,-lid*.5f,.02f,2.6f,ToTrains,1.35f,Navy,.02f);
            // Rails along both walls.
            foreach(int s in new[]{0,1})
            {
                float x0=s==0?.05f:W-.10f,x1=x0+.05f;var way=s==0?Vector3.right:Vector3.left;float xi=s==0?x1:x0;Vector3 R(float x,float z,float up)=>new Vector3(x,-deep*Math.Max(0,Math.Min(1,(z-from)/(to-from)))+up,z);
                for(float z=from;z<to+.79f;z+=.8f){float b=Math.Min(to+.8f,z+.8f);if(z<to&&b>to)b=to;Face(R(x0,z,.92f),R(x0,b,.92f),R(x1,b,.92f),R(x1,z,.92f),Vector3.up,Ink(Steel),1.15f);Face(R(xi,z,.86f),R(xi,z,.92f),R(xi,b,.92f),R(xi,b,.86f),way,Ink(Steel),1);Face(R(x0,z,.86f),R(x0,b,.86f),R(x1,b,.86f),R(x1,z,.86f),Vector3.down,Ink(Steel),.7f);}
            }
            // Lamps, a band in the colour of the line, and what hangs on the walls.
            for(float z=open+.5f;z<end-.9f;z+=1.5f)foreach(float x in new[]{W*.3f,W*.7f})Face(new Vector3(x-.07f,-lid-.004f,z),new Vector3(x-.07f,-lid-.004f,z+1.1f),new Vector3(x+.07f,-lid-.004f,z+1.1f),new Vector3(x+.07f,-lid-.004f,z),Vector3.down,Ink(Cold),1,1.9f);
            foreach(int s in new[]{0,1}){float l=end-open;if(s==0)Put(.006f,open+l*.5f,2);else Put(W-.006f,open+l*.5f,3);Box(-l*.5f,l*.5f,-lid-.32f,-lid-.10f,0,.012f,Ink(27));Box(-l*.5f,l*.5f,-deep,-deep+.14f,0,.014f,Ink(Graphite));}
            Put(W*.5f,end-.012f,0);Box(-W*.5f,W*.5f,-lid-.32f,-lid-.10f,0,.012f,Ink(27));Box(-W*.5f,W*.5f,-deep,-deep+.14f,0,.014f,Ink(Graphite));Plate(0,-1.75f,.03f,2.5f,LineMap);
            Put(.006f,8.7f,2);LightBox(0,-1.85f,.9f,sign);Put(.006f,10.5f,2);LightBox(0,-1.85f,.9f,sign+2);Put(W-.006f,9.5f,3);Plate(0,-1.6f,.03f,2.6f,StopName+sign);
            // The name of the station over the roof, for those on the street.
            Put(W*.5f,-.785f,0);if(!plan)Board(Boards,P(0,2.97f,0),along,out_,2.35f,StopName+sign,1.3f);
            ghost=false;
        }
    }
}
