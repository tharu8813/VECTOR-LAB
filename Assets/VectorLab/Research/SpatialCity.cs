using System;

namespace VectorLab.Research
{
    // Streets of a Korean town centre: a grid with one avenue each way, seen from
    // above. Closed-form, so wheels, people and drawing use the same kerbs.
    // The car starts in the outer lane of the avenue at x=0, facing +z.
    public static class SpatialCity
    {
        public static readonly double[] RoadX={-185.25,-95.25,-5.25,84.75,174.75},RoadZ={-190,-70,60,180,300};
        public const int Avenue=2,Roads=5,Blocks=Roads-1;
        public const double LaneWidth=3.5,Gutter=.4,PavementWidth=4.2,CurbHeight=.14;
        // The wheel climbs the kerb over this width; the drawn edge stands in its middle.
        public const double CurbWidth=.4,Corner=4,OuterCorner=13.4;
        public static int LanesEachWay(int road)=>road==Avenue?2:1;
        public static double Half(int road)=>LanesEachWay(road)*LaneWidth+Gutter+Bay(road);
        // Room for cars parked along both sides.
        public static double Bay(int road)=>road==1||road==3?2.3:0;
        // From the middle of a crossing to the stop lines, as RoadNetworkBuilder places them.
        public static double StopRadius(int i,int j)=>Math.Max(LanesEachWay(i),LanesEachWay(j))*LaneWidth+6+(Bay(i)>0||Bay(j)>0?2.3:0);
        public const double CrosswalkNear=5.2,CrosswalkFar=1.2;
        public static double CrosswalkMiddle(int i,int j)=>StopRadius(i,j)-(CrosswalkNear+CrosswalkFar)*.5;
        public static bool Signalled(int i,int j)=>i>0&&j>0&&i<Roads-1&&j<Roads-1;
        // Paved block between the roads i and i+1, j and j+1, kerb to kerb.
        public static void Block(int i,int j,out double x0,out double x1,out double z0,out double z1)
        {x0=RoadX[i]+Half(i);x1=RoadX[i+1]-Half(i+1);z0=RoadZ[j]+Half(j);z1=RoadZ[j+1]-Half(j+1);}
        public static double MinX=>RoadX[0]-Half(0);
        public static double MaxX=>RoadX[Roads-1]+Half(Roads-1);
        public static double MinZ=>RoadZ[0]-Half(0);
        public static double MaxZ=>RoadZ[Roads-1]+Half(Roads-1);

        private static double Rounded(double x,double z,double x0,double x1,double z0,double z1,double r,out double gx,out double gz)
        {
            double px=x-(x0+x1)*.5,pz=z-(z0+z1)*.5,qx=Math.Abs(px)-(x1-x0)*.5+r,qz=Math.Abs(pz)-(z1-z0)*.5+r;
            double sx=px<0?-1:1,sz=pz<0?-1:1;
            if(qx>0&&qz>0){double l=Math.Sqrt(qx*qx+qz*qz);gx=sx*qx/l;gz=sz*qz/l;return l-r;}
            if(qx>qz){gx=sx;gz=0;return qx-r;}
            gx=0;gz=sz;return qz-r;
        }
        private static int Cell(double[] roads,double v)
        {
            if(v<roads[0]||v>=roads[Roads-1])return -1;
            int i=0;while(v>=roads[i+1])i++;return i;
        }
        // Metres to the nearest kerb: positive on the road, negative on the pavement.
        public static double Curb(double x,double z,out double gx,out double gz)
        {
            double d=-Rounded(x,z,MinX,MaxX,MinZ,MaxZ,OuterCorner,out gx,out gz);gx=-gx;gz=-gz;
            int i=Cell(RoadX,x),j=Cell(RoadZ,z);if(i<0||j<0)return d;
            Block(i,j,out double x0,out double x1,out double z0,out double z1);
            double inner=Rounded(x,z,x0,x1,z0,z1,Corner,out double hx,out double hz);
            if(inner<d){d=inner;gx=hx;gz=hz;}
            return d;
        }
        public static double Height(double x,double z,out double dx,out double dz)
        {
            double t=.5-Curb(x,z,out double gx,out double gz)/CurbWidth;
            if(t<=0||t>=1){dx=dz=0;return t<=0?0:CurbHeight;}
            double slope=-6*t*(1-t)/CurbWidth*CurbHeight;dx=gx*slope;dz=gz*slope;
            return CurbHeight*t*t*(3-2*t);
        }
        public static bool TryLevel(double x,double z,double reach,out double y)
        {
            double d=Curb(x,z,out _,out _);y=d>0?0:CurbHeight;
            return Math.Abs(d)>reach+CurbWidth*.5;
        }
    }
}
