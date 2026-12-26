using System;

namespace VectorLab.Research
{
    // Rolling grass hills with a winding dirt road, flat around the start.
    // Closed-form so physics and drawing read exactly the same ground.
    public static class SpatialMeadow
    {
        public const float HalfSize=1000,RoadHalfWidth=4,RoadGrip=.75f,GrassGrip=.6f;
        // Upper bounds used to skip body parts that cannot reach the ground.
        public const double MaxSlope=.4,MaxCurvature=.06;
        private static double Smooth(double v,double from,double to,out double slope)
        {
            double t=(v-from)/(to-from);
            if(t<=0||t>=1){slope=0;return t<=0?0:1;}
            slope=6*t*(1-t)/(to-from);return t*t*(3-2*t);
        }
        // The road leaves the start straight ahead, then winds.
        public static double RoadX(double z,out double slope)
        {
            double wave=35*Math.Sin(z/70),w=Smooth(Math.Abs(z),20,140,out double dw);
            slope=35/70.0*Math.Cos(z/70)*w+wave*dw*Math.Sign(z);
            return wave*w;
        }
        public static double Height(double x,double z,out double dx,out double dz)
        {
            double distance=Math.Sqrt(x*x+z*z),fade=Smooth(distance,12,70,out double dfade);
            if(fade==0){dx=dz=0;return 0;}
            double a=x/38+.4,b=z/47+1.1,c=(x+z)/61+2,d=x/23-z/31;
            double sa=Math.Sin(a),ca=Math.Cos(a),sb=Math.Sin(b),cb=Math.Cos(b),cc=Math.Cos(c),cd=Math.Cos(d);
            double y=3*sa*sb+2.2*Math.Sin(c)+1.2*Math.Sin(d);
            double hx=3*ca*sb/38+2.2*cc/61+1.2*cd/23,hz=3*sa*cb/47+2.2*cc/61-1.2*cd/31;
            // Small bumps in the grass, none on the road.
            double off=x-RoadX(z,out double roadSlope),grass=Smooth(Math.Abs(off),RoadHalfWidth,RoadHalfWidth+6,out double dgrass);
            if(grass>0)
            {
                const double height=.035,px=1.7,pz=2.1;
                double sx=Math.Sin(x/px),cx=Math.Cos(x/px),sz=Math.Sin(z/pz),cz=Math.Cos(z/pz),bump=height*sx*sz,side=dgrass*Math.Sign(off);
                y+=bump*grass;
                hx+=height*cx*sz/px*grass+bump*side;
                hz+=height*sx*cz/pz*grass-bump*side*roadSlope;
            }
            dx=hx*fade+(distance>0?y*dfade*x/distance:0);
            dz=hz*fade+(distance>0?y*dfade*z/distance:0);
            return y*fade;
        }
        public static float Grip(double x,double z)=>Math.Abs(x-RoadX(z,out _))<=RoadHalfWidth?RoadGrip:GrassGrip;
    }
}
