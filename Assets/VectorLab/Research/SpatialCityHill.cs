using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // Namsan, the hill with the tower in the north of the city: a road that leaves the ring opposite the great boulevard, winds once
    // round the hill at an even slope and ends in a round place at the top, where one drives around the foot of the tower.
    // The ground, the kerbs and the drawing all ask here. Heights are metres over the streets of the city.
    public static class SpatialCityHill
    {
        public const double PeakX=-70,PeakZ=850,PeakHigh=125;
        // The place at the top: its height, the island round the tower and how far the paving for cars reaches.
        public const double Top=106,Island=23,Round=37,Verge=2.8;
        // How round the corners are where the road leaves the ring.
        public const double Mouth=9;
        // Half the road, and the lane in the middle of each side.
        public const double Half=3.9,Lane=3.3,Slope=.082;
        private const double Step=2,Blend=15,Tight=27,Cell=16,Reach=46;
        public static bool Here=>Points!=null;
        public struct Point{public double X,Z,Dx,Dz,Y;}
        // The middle of the road, every two metres, from the middle of the ring to the edge of the place.
        public static Point[] Points{get;private set;}
        public static double Length=>(Points.Length-1)*Step;
        // The road goes round behind the peak: how far north it comes.
        public static double North{get;private set;}
        public static double GateX{get;private set;}
        public static double GateZ{get;private set;}
        private static Dictionary<(int,int),List<int>> near;
        private static double x0,x1,z0,z1;

        private static double Smooth(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        internal static void Forget(){Points=null;near=null;}
        internal static void Lay(double gateX,double gateZ)
        {
            GateX=gateX;GateZ=gateZ;var list=new List<Point>();double x=gateX,z=gateZ,a=Math.PI*.5;bool inwards=false;
            for(int k=0;k<2000;k++)
            {
                list.Add(new Point{X=x,Z=z,Dx=Math.Cos(a),Dz=Math.Sin(a)});double rx=PeakX-x,rz=PeakZ-z,r=Math.Sqrt(rx*rx+rz*rz);if(r<=Round-1.5)break;
                double want=Math.PI*.5;
                if(z>gateZ+70)
                {
                    const double e=1;double gx=(Bare(x+e,z)-Bare(x-e,z))/(2*e),gz=(Bare(x,z+e)-Bare(x,z-e))/(2*e),g=Math.Sqrt(gx*gx+gz*gz);inwards|=r<88;
                    if(inwards)want=Math.Atan2(rz,rx);
                    else if(g>.02)
                    {
                        // Against the clock round the hill, as steep as it may be.
                        double up=Math.Atan2(gz,gx),climb=Math.Asin(Math.Min(1,Slope/g));want=up-(Math.PI*.5-climb);
                    }
                }
                double turn=Math.IEEERemainder(want-a,2*Math.PI),most=Step/Tight;a+=Math.Max(-most,Math.Min(most,turn*.16));x+=Math.Cos(a)*Step;z+=Math.Sin(a)*Step;
            }
            // Its height follows the hill, smoothed; level where it begins and where it ends.
            int n=list.Count;var y=new double[n];for(int i=0;i<n;i++)y[i]=i<18?0:Math.Min(Top,Bare(list[i].X,list[i].Z));for(int i=n-20;i<n;i++)y[i]=Top;
            for(int i=n-21;i>30;i--)y[i]=Math.Max(y[i],y[i+1]-Slope*Step);for(int i=19;i<n-20;i++)y[i]=Math.Min(y[i],y[i-1]+.092*Step);
            for(int pass=0;pass<60;pass++){var q=(double[])y.Clone();for(int i=14;i<n-5;i++)y[i]=(q[i-2]+q[i-1]*2+q[i]*2+q[i+1]*2+q[i+2])/8;}
            var p=list.ToArray();for(int i=0;i<n;i++)p[i].Y=y[i];
            near=new Dictionary<(int,int),List<int>>();x0=z0=1e9;x1=z1=-1e9;
            for(int i=0;i<n;i++)
            {
                x0=Math.Min(x0,p[i].X-Reach);x1=Math.Max(x1,p[i].X+Reach);z0=Math.Min(z0,p[i].Z);z1=Math.Max(z1,p[i].Z+Reach);
                for(int u=(int)Math.Floor((p[i].X-Reach)/Cell);u<=(int)Math.Floor((p[i].X+Reach)/Cell);u++)for(int v=(int)Math.Floor((p[i].Z-Reach)/Cell);v<=(int)Math.Floor((p[i].Z+Reach)/Cell);v++)
                {if(!near.TryGetValue((u,v),out var l))near.Add((u,v),l=new List<int>());if(i%3==0||i==n-1)l.Add(i);}
            }
            x0=Math.Min(x0,PeakX-120);x1=Math.Max(x1,PeakX+120);z1=Math.Max(z1,PeakZ+120);z0=gateZ+5;North=PeakZ+Round;foreach(var q in p)North=Math.Max(North,q.Z);Points=p;
        }
        // The hill as it was before anybody built on it, with the flat top.
        private static double Bare(double x,double z)
        {
            double y=SpatialCityScenery.Slope(x,z),r=Math.Sqrt((x-PeakX)*(x-PeakX)+(z-PeakZ)*(z-PeakZ));if(r<230){double lid=Top-Math.Max(0,r-46)*.16,k=Math.Max(0,Math.Min(1,.5+.5*(lid-y)/6));y=lid+(y-lid)*k-6*k*(1-k)*.5;y=Math.Max(0,y);}if(r>=96)return y;return y+(Top-y)*Smooth((96-r)/42);
        }
        // May the road or the place at the top be near?
        public static bool Around(double x,double z)=>Points!=null&&x>x0&&x<x1&&z>z0&&z<z1;
        // The nearest place on the road: metres along it and to the left of it; false when it is far away.
        public static bool Find(double x,double z,out double s,out double left,out double y,out double tx,out double tz,out double rise)
        {
            s=left=y=tx=tz=rise=0;if(!Around(x,z)||!near.TryGetValue(((int)Math.Floor(x/Cell),(int)Math.Floor(z/Cell)),out var list))return false;
            int best=-1;double far=Reach*Reach;foreach(int i in list){double ax=x-Points[i].X,az=z-Points[i].Z,d=ax*ax+az*az;if(d<far){far=d;best=i;}}if(best<0)return false;
            // Between the points before and after it.
            int lo=Math.Max(0,best-3),hi=Math.Min(Points.Length-2,best+2);far=1e18;
            for(int i=lo;i<=hi;i++)
            {
                // Square to the way as it turns from one point to the next, so that nothing jumps where they meet.
                var a=Points[i];var b=Points[i+1];double f0=(x-a.X)*a.Dx+(z-a.Z)*a.Dz,f1=(x-b.X)*b.Dx+(z-b.Z)*b.Dz;if(f0<0&&i>0||f1>0&&i<Points.Length-2)continue;
                double k=f0<=0?0:f1>=0?1:f0/(f0-f1),px=x-a.X-(b.X-a.X)*k,pz=z-a.Z-(b.Z-a.Z)*k,d=px*px+pz*pz;if(d>=far)continue;
                far=d;s=(i+k)*Step;y=a.Y+(b.Y-a.Y)*k;rise=(b.Y-a.Y)/Step;tx=a.Dx+(b.Dx-a.Dx)*k;tz=a.Dz+(b.Dz-a.Dz)*k;double l=Math.Sqrt(tx*tx+tz*tz);tx/=l;tz/=l;left=(tx*pz-tz*px)<0?-Math.Sqrt(d):Math.Sqrt(d);
            }
            return far<1e17;
        }
        public static void At(double s,double left,out double x,out double z,out double y,out double tx,out double tz)
        {
            double k=Math.Max(0,Math.Min(Points.Length-1.0001,s/Step));int i=(int)k;k-=i;var a=Points[i];var b=Points[i+1];tx=a.Dx+(b.Dx-a.Dx)*k;tz=a.Dz+(b.Dz-a.Dz)*k;double l=Math.Sqrt(tx*tx+tz*tz);tx/=l;tz/=l;
            x=a.X+(b.X-a.X)*k-tz*left;z=a.Z+(b.Z-a.Z)*k+tx*left;y=a.Y+(b.Y-a.Y)*k;
        }
        // Metres to the edge of the road or of the place, negative on them, with the way in which that grows.
        public static double Edge(double x,double z,out double gx,out double gz)
        {
            double best=double.PositiveInfinity;gx=gz=0;
            if(Find(x,z,out double s,out double left,out _,out double tx,out double tz,out _)&&s<Length-.01){best=Math.Abs(left)-Half;double side=left<0?-1:1;gx=-tz*side;gz=tx*side;}
            double rx=x-PeakX,rz=z-PeakZ,r=Math.Sqrt(rx*rx+rz*rz);if(r>Round+90||r<1e-6)return best;
            double outer=r-Round,inner=Island-r,nx=rx/r,nz=rz/r;bool ring=outer>inner;double d=ring?outer:inner;if(!ring){nx=-nx;nz=-nz;}
            // The car park and its way in.
            else if(rx<-20){double lot=SpatialCityPeak.Lot(x,z,out double lx,out double lz);SpatialCityPeak.Join(ref d,ref nx,ref nz,lot,lx,lz,6);SpatialCityPeak.Cut(x,z,ref d,ref nx,ref nz);}
            if(ring)
            {
                // A round corner where the road runs into the place.
                const double c=10;if(best<c&&d<c&&best>-c&&d>-c&&(best>0||d>0||best>-1||d>-1)){double p=c-best,q=c-d,l=Math.Sqrt(p*p+q*q),at=c-l;double hx=(p*gx+q*nx)/l,hz=(p*gz+q*nz)/l;double low=Math.Min(best,d);if(at<low){gx=hx;gz=hz;return at;}}
            }
            if(d<best){gx=nx;gz=nz;return d;}return best;
        }
        // The ground there without kerbs; 0 in the city.
        public static double Rise(double x,double z,out double dx,out double dz)
        {
            dx=dz=0;if(!Around(x,z))return OuterLand.Beyond(x,z)?OuterLand.Height(x,z,out dx,out dz):0;
            if(Find(x,z,out _,out double left,out double y,out double tx,out double tz,out double rise)&&Math.Abs(left)<=Half+Verge)
            {double r2=(x-PeakX)*(x-PeakX)+(z-PeakZ)*(z-PeakZ);if(r2>(Round+Verge)*(Round+Verge)){dx=tx*rise;dz=tz*rise;return y;}}
            double here=Rise(x,z);const double e=.05;dx=(Rise(x+e,z)-Rise(x-e,z))/(2*e);dz=(Rise(x,z+e)-Rise(x,z-e))/(2*e);return here;
        }
        public static double Rise(double x,double z)
        {
            if(!Around(x,z))return OuterLand.Beyond(x,z)?OuterLand.Height(x,z,out _,out _):0;double y=Bare(x,z);
            if(Find(x,z,out _,out double left,out double road,out _,out _,out _)){double k=1-Smooth((Math.Abs(left)-Half-Verge)/Blend);y+=(road-y)*k;}
            return y+(Top-y)*SpatialCityPeak.Level(x,z);
        }
    }
}
