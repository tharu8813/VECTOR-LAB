using System;

namespace VectorLab.Research
{
    // Where rain water stands on the ground: a film on everything, hollows in the
    // road that fill and dry slowly, and the gutter along the kerbs, which carries off
    // what runs from the road. The wheels and the picture of the road read the same
    // numbers: the pictures PuddleMask, DirtPuddleMask and GutterMask are drawn by
    // tools/SurfaceMaps from the formulas below, and WetRoad.shader fills them as Filled does.
    // The depths are estimates; no road was measured for them.
    public static class GroundWater
    {
        // Side of the picture of the asphalt, m.
        public const double Tile=24;
        // Water at its most, mm: the film of heavy rain, the deepest hollow, the gutter at the kerb.
        public const float FilmDepth=.8f,HollowDepth=7,GutterDepth=22;
        // Drawn and wet width of the gutter, m.
        public const double GutterWidth=.25;

        // ---- how much of a hollow is under water ----

        // Deep is 0 on the level road and 1 in the middle of a hollow. It fills from its middle and shrinks back to it.
        public static float Filled(float deep,float level)
        {
            if(!(level>0)||!(deep>0))return 0;
            double t=(deep*1.02+.34*level-(1-level))/.35;t=Math.Max(0,Math.Min(1,t));return (float)(t*t*(3-2*t))*deep;
        }

        // ---- where the hollows are ----

        public static float Asphalt(double x,double z){asphalt??=new Grid(512,512,AsphaltDeep);return asphalt.At(x/Tile,z/Tile);}
        // Across the dirt road and along it, as its picture lies.
        public static float Dirt(double x,double z)
        {
            double u=(x-SpatialMeadow.RoadX(z,out _))/SpatialDrivingRoadPreset.RoadPictureWidth+.5;if(!(u>0&&u<1))return 0;
            dirt??=new Grid(256,512,DirtDeep);return dirt.At(u,(z+SpatialMeadow.HalfSize)/SpatialDrivingRoadPreset.RoadPictureLength);
        }
        // From the kerb outwards, m.
        public static float Gutter(double fromKerb)=>fromKerb<0||fromKerb>=GutterWidth?0:(float)(1-fromKerb/GutterWidth);
        public static double AsphaltDeep(double u,double v)=>Smooth(.545,.60,Fbm(u,v,5,5,5,71));
        // In the ruts that the wheels have worn.
        public static double DirtDeep(double u,double v)
        {
            double x=(u-.5)*9.2,d=Math.Abs(x+.35*(Noise(.5,v,1,3,5)-.5)),rut=Math.Max(0,1-Math.Abs(d-1.15)/.62);
            return Smooth(.50,.60,Fbm(u,v,3,8,4,141))*Smooth(.15,.55,rut);
        }

        // The numbers of the pictures, looked up.
        private sealed class Grid
        {
            private readonly int w,h;private readonly float[] at;
            public Grid(int w,int h,Func<double,double,double> f)
            {this.w=w;this.h=h;at=new float[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++)at[y*w+x]=(float)f((x+.5)/w,(y+.5)/h);}
            public float At(double u,double v)
            {
                u=(u-Math.Floor(u))*w-.5;v=(v-Math.Floor(v))*h-.5;int x=(int)Math.Floor(u),y=(int)Math.Floor(v);float a=(float)(u-x),b=(float)(v-y);
                int x0=x<0?w-1:x,x1=x+1>=w?0:x+1,y0=y<0?h-1:y,y1=y+1>=h?0:y+1;
                float low=at[y0*w+x0]*(1-a)+at[y0*w+x1]*a,high=at[y1*w+x0]*(1-a)+at[y1*w+x1]*a;return low+(high-low)*b;
            }
        }
        private static Grid asphalt,dirt;

        // ---- noise, as in tools/SurfaceMaps/surfaces.cjs ----

        private static double Hash(int x,int y,int s)
        {uint h=unchecked((uint)x*374761393u^(uint)y*668265263u^(uint)s*1274126177u);h=unchecked((h^(h>>13))*1274126177u);h^=h>>16;return h/4294967296.0;}
        private static double Noise(double u,double v,int nx,int ny,int s)
        {
            double x=u*nx,y=v*ny;int i=(int)Math.Floor(x),j=(int)Math.Floor(y);double a=x-i,b=y-j;a=a*a*(3-2*a);b=b*b*(3-2*b);
            int i0=((i%nx)+nx)%nx,i1=(i0+1)%nx,j0=((j%ny)+ny)%ny,j1=(j0+1)%ny;
            double low=Hash(i0,j0,s)+(Hash(i1,j0,s)-Hash(i0,j0,s))*a,high=Hash(i0,j1,s)+(Hash(i1,j1,s)-Hash(i0,j1,s))*a;return low+(high-low)*b;
        }
        private static double Fbm(double u,double v,int nx,int ny,int octaves,int s)
        {double sum=0,a=.5,t=0;for(int o=0;o<octaves;o++){sum+=a*Noise(u,v,nx<<o,ny<<o,s+o*17);t+=a;a*=.5;}return sum/t;}
        private static double Smooth(double a,double b,double x){x=Math.Max(0,Math.Min(1,(x-a)/(b-a)));return x*x*(3-2*x);}
    }
}
