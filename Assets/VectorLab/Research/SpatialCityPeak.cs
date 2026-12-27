using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The shape of the top of Namsan: the round road about the tower, the car park west of it with its way in, and the terrace
    // with the pavilion south of it. Distances grow outwards and are negative on the asphalt or the paving.
    public static class SpatialCityPeak
    {
        // The car park: its middle, half its size, how round its corners are, the way in and the green strip in the middle.
        public const double LotX=SpatialCityHill.PeakX-65,LotZ=SpatialCityHill.PeakZ,LotHalfX=17,LotHalfZ=24,LotCorner=1.5,NeckX=SpatialCityHill.PeakX-41,NeckHalfX=9.5,NeckHalfZ=4.2,StripX=1,StripZ=16.7;
        public const double Bay=2.55,BayLong=5;
        // The terrace: where its middle lies and how far it is paved.
        public const double TerraceTurn=-Math.PI*70/180,TerraceOut=47,TerraceWide=9.5;
        public static readonly double TerraceX=SpatialCityHill.PeakX+TerraceOut*Math.Cos(TerraceTurn),TerraceZ=SpatialCityHill.PeakZ+TerraceOut*Math.Sin(TerraceTurn);

        private static double Box(double x,double z,double mx,double mz,double hx,double hz,double round,out double gx,out double gz)
        {
            x-=mx;z-=mz;double sx=x<0?-1:1,sz=z<0?-1:1,ax=Math.Abs(x)-hx+round,az=Math.Abs(z)-hz+round;
            if(ax>0&&az>0){double l=Math.Sqrt(ax*ax+az*az);gx=sx*ax/l;gz=sz*az/l;return l-round;}
            if(ax>az){gx=sx;gz=0;return ax-round;}gx=0;gz=sz;return az-round;
        }
        // Two areas become one, with a round corner between their edges.
        internal static void Join(ref double a,ref double gx,ref double gz,double b,double bx,double bz,double round)
        {
            if(a<round&&b<round&&a>-round&&b>-round&&(a>0||b>0||a>-1||b>-1))
            {double p=round-a,q=round-b,l=Math.Sqrt(p*p+q*q),at=round-l;if(at<Math.Min(a,b)){double nx=(p*gx+q*bx)/l,nz=(p*gz+q*bz)/l,n=Math.Sqrt(nx*nx+nz*nz);a=at;if(n>1e-6){gx=nx/n;gz=nz/n;}return;}}
            if(b<a){a=b;gx=bx;gz=bz;}
        }
        // The car park with its way in, without the strip in the middle.
        public static double Lot(double x,double z,out double gx,out double gz)
        {
            double d=Box(x,z,LotX,LotZ,LotHalfX,LotHalfZ,LotCorner,out gx,out gz),n=Box(x,z,NeckX,LotZ,NeckHalfX,NeckHalfZ,0,out double nx,out double nz);Join(ref d,ref gx,ref gz,n,nx,nz,4);return d;
        }
        // The strip is no asphalt.
        internal static void Cut(double x,double z,ref double d,ref double gx,ref double gz)
        {double s=-Box(x,z,LotX,LotZ,StripX,StripZ,.95,out double sx,out double sz);if(s>d){d=s;gx=-sx;gz=-sz;}}
        public static double Terrace(double x,double z)=>Math.Sqrt((x-TerraceX)*(x-TerraceX)+(z-TerraceZ)*(z-TerraceZ))-TerraceWide;
        // Metres to the edge of what is paved, kerbside paths and the terrace included.
        public static double Paved(double x,double z)
        {
            double a=SpatialCityHill.Edge(x,z,out _,out _)-SpatialCityHill.Verge,b=Terrace(x,z),d=Math.Min(a,b);const double round=2.5;if(a>round||b>round)return d;
            // The corner between them is round, so that a railing can follow it.
            double p=round-a,q=round-b;return Math.Min(d,round-Math.Sqrt(p*p+q*q));
        }
        private static double Smooth(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // How much the ground is level with the top, 0 to 1.
        internal static double Level(double x,double z)
        {
            double r=Math.Sqrt((x-SpatialCityHill.PeakX)*(x-SpatialCityHill.PeakX)+(z-SpatialCityHill.PeakZ)*(z-SpatialCityHill.PeakZ));if(r>130)return 0;
            double k=1-Smooth((r-SpatialCityHill.Round-SpatialCityHill.Verge)/8);k=Math.Max(k,1-Smooth((Lot(x,z,out _,out _)-SpatialCityHill.Verge-.6)/15));return Math.Max(k,1-Smooth((Terrace(x,z)-.6)/12));
        }

        // ---- Marked places ----

        public readonly struct Place{public readonly double X,Z,NoseX,NoseZ;public readonly int Row;public Place(double x,double z,double nx,double nz,int row){X=x;Z=z;NoseX=nx;NoseZ=nz;Row=row;}}
        // Four rows along z, two and two about a lane; the first leaves room for the way in. Cars stand with their noses to the kerb.
        public static List<Place> Places()
        {
            var list=new List<Place>();const double front=LotX+LotHalfX;double mid=BayLong*.5;
            for(int s=-1;s<=1;s+=2)for(int i=0;i<6;i++)list.Add(new Place(front-mid,LotZ+s*(7.4+(i+.5)*Bay),1,0,0));
            for(int i=0;i<13;i++){double z=LotZ+(i-6)*Bay;list.Add(new Place(LotX+StripX+mid,z,-1,0,1));list.Add(new Place(LotX-StripX-mid,z,1,0,2));}
            for(int i=0;i<18;i++)list.Add(new Place(LotX-LotHalfX+mid,LotZ+(i-8.5)*Bay,-1,0,3));return list;
        }
        // Taxis wait at the outer kerb of the round road, one behind the other, before the way over to the tower.
        public const double RankOut=SpatialCityHill.Round-1.25;
        public static List<Place> Rank()
        {
            var list=new List<Place>();for(int i=0;i<4;i++){double a=TerraceTurn-.62-i*.185;list.Add(new Place(SpatialCityHill.PeakX+RankOut*Math.Cos(a),SpatialCityHill.PeakZ+RankOut*Math.Sin(a),-Math.Sin(a),Math.Cos(a),4));}return list;
        }

        // ---- Edges as lines ----

        // Follows the line where "d" has that value from one point to the other, beginning the way (dx,dz) leads.
        public static List<(double X,double Z)> Follow(Func<double,double,double> d,double level,double x,double z,double dx,double dz,double toX,double toZ,double most=700)
        {
            const double step=.35,e=.02;var line=new List<(double,double)>();double side=0;void Slope(double px,double pz,out double gx,out double gz){gx=(d(px+e,pz)-d(px-e,pz))/(2*e);gz=(d(px,pz+e)-d(px,pz-e))/(2*e);double l=Math.Sqrt(gx*gx+gz*gz);if(l<1e-4){gx=1;gz=0;}else{gx/=l;gz/=l;}}
            for(double s=0;s<most;s+=step)
            {
                double gx=0,gz=0;for(int k=0;k<4;k++){Slope(x,z,out gx,out gz);double off=Math.Max(-.6,Math.Min(.6,d(x,z)-level));x-=gx*off;z-=gz*off;}
                if(side==0)side=-gz*dx+gx*dz<0?-1:1;line.Add((x,z));if(s>6&&(x-toX)*(x-toX)+(z-toZ)*(z-toZ)<step*step*2.2)break;x-=gz*side*step;z+=gx*side*step;
            }
            return line;
        }
        // Fewer points: straight stretches need none.
        public static List<(double X,double Z)> Thin(List<(double X,double Z)> line,double longest,double bend)
        {
            var list=new List<(double X,double Z)>{line[0]};int last=0;
            for(int i=2;i<line.Count;i++)
            {
                double ax=line[i].X-line[i-1].X,az=line[i].Z-line[i-1].Z,bx=line[last+1].X-line[last].X,bz=line[last+1].Z-line[last].Z,turn=Math.Abs(Math.Atan2(ax*bz-az*bx,ax*bx+az*bz)),far=Math.Sqrt((line[i].X-line[last].X)*(line[i].X-line[last].X)+(line[i].Z-line[last].Z)*(line[i].Z-line[last].Z));
                if(far<longest&&(turn<bend||far<.6))continue;last=i-1;list.Add(line[last]);
            }
            var end=line[line.Count-1];var was=list[list.Count-1];if((end.X-was.X)*(end.X-was.X)+(end.Z-was.Z)*(end.Z-was.Z)<.04&&list.Count>1)list.RemoveAt(list.Count-1);list.Add(end);return list;
        }
    }
}
