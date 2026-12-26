using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The steering wheel of the player's car: a leather rim, flat at the bottom, thicker where the thumbs
    // lie, a soft pad in the middle, two spokes with keys and rollers, two metal struts below, and paddles behind.
    // About its own middle: x right, y up in its plane, d towards the driver.
    public static partial class CarCabin
    {
        private const float RimRadius=.178f,RimFlat=.157f;
        // From the middle of the wheel to the middle of its rim. Degrees from the right hand side over the top.
        public static float RimAt(double degrees)
        {
            double down=-Math.Sin(degrees*Math.PI/180);if(down<=0)return RimRadius;
            return (float)(RimRadius*Math.Pow(1+Math.Pow(down*RimRadius/RimFlat,28),-1/28.0));
        }
        private static float Hump(double degrees,double at,double wide){double x=(degrees-at)/wide;return (float)Math.Exp(-x*x);}
        public static CarModel.Part Wheel()
        {
            var kit=new Kit();var way=CarModel.SteeringColumn*-1;var up=new Vector3(0,.899f,.438f);
            Vector3 P(double x,double y,double d)=>new Vector3((float)x,0,0)+up*(float)y+way*(float)d;
            // A point of the rim: how far along it, how far round it (0 outside, 90 to the driver), how far off its skin.
            Vector3 Rim(double along,double round,double off)
            {
                double a=along*Math.PI/180,r=RimAt(along),slope=(RimAt(along+.5)-RimAt(along-.5))/(Math.PI/180),c=Math.Cos(a),s=Math.Sin(a);
                double nx=r*c+slope*s,ny=r*s-slope*c,n=Math.Sqrt(nx*nx+ny*ny);
                double folded=Math.Abs(Math.IEEERemainder(along-90,360)),thick=.0143+.0019*Hump(folded,52,13)+.0008*Hump(folded,122,12);
                double x=(thick+off)*Math.Cos(round*Math.PI/180)/n,d=(thick*1.04+off)*Math.Sin(round*Math.PI/180);return P(r*c+nx*x,r*s+ny*x,d);
            }
            void Arc(string name,double from,double to,double off)
            {
                int rows=Math.Max(2,(int)Math.Ceiling((to-from)/4)+1);var p=new Vector3[rows,14];
                for(int i=0;i<rows;i++)for(int k=0;k<14;k++)p[i,k]=Rim(from+(to-from)*i/(rows-1),k*360.0/14,off);
                kit[name].Loft(p);
            }
            // A rounded plate or key: middle, half sizes, foot, face and how round its edge is.
            void Pad(string name,double x,double y,double w,double h,double low,double high,double edge,double square=4)
            {
                var steps=new[]{(0.0,low),(0,high-edge),(edge*.3,high-edge*.3),(edge,high),(Math.Min(w,h)*.999,high)};var p=new Vector3[steps.Length,24];
                for(int i=0;i<steps.Length;i++)for(int k=0;k<24;k++)
                {double a=k*Math.PI/12;p[i,k]=P(x+(w-steps[i].Item1)*Bow(Math.Cos(a),square),y+(h-steps[i].Item1)*Bow(Math.Sin(a),square),steps[i].Item2);}
                kit[name].Loft(p);
            }
            // Leather over the top and the sides, black lacquer below, a bright ring where they meet.
            Arc(Soft,-46,226,0);Arc(Gloss,226,314,-.0002);foreach(double m in new[]{-46.0,226})Arc(Metal,m-.55,m+.55,.0007);
            foreach(double m in new[]{24.0,156})Arc(Black,m-.35,m+.35,.0005);
            // The seam runs along the inside, where the leather is drawn together.
            for(double m=-43;m<222;m+=2.1)if(Math.Abs(m-24)>1.6&&Math.Abs(m-156)>1.6)kit[Thread].Rod(Rim(m,139,.0002),Rim(m+1.15,146,.0002),.00065f,.00065f,5,false);
            // The pad, narrower towards the bottom, with a bright line round its foot.
            void Hub(string name,double grow,params (double Size,double Deep)[] steps)
            {
                var p=new Vector3[steps.Length,40];
                for(int i=0;i<steps.Length;i++)for(int k=0;k<40;k++)
                {double a=k*Math.PI/20,y=Bow(Math.Sin(a),3),x=Bow(Math.Cos(a),3)*(1-.16*Math.Max(0,-y));p[i,k]=P(x*(.055+grow)*steps[i].Size,(y*(.045+grow)-.003)*steps[i].Size,steps[i].Deep);}
                kit[name].Loft(p);
            }
            Hub(Soft,0,(.9,-.022),(1,-.012),(1,.012),(.985,.0185),(.95,.0222),(.88,.0252),(.7,.0278),(.45,.0293),(.2,.0299),(.002,.03));
            Hub(Metal,.0022,(.9,-.010),(1,-.004),(1,.0085),(.93,.0100));
            // Its sign: a V in a ring.
            for(int k=0;k<28;k++){double a=k*Math.PI/14,b=(k+1)*Math.PI/14;kit[Metal].Rod(P(.0125*Math.Cos(a),.002+.0125*Math.Sin(a),.0302),P(.0125*Math.Cos(b),.002+.0125*Math.Sin(b),.0302),.0011f,.0011f,6,false);}
            foreach(int s in new[]{-1,1})kit[Metal].Rod(P(s*.0062,.0085,.0302),P(0,-.0062,.0302),.0013f,.0011f,6);
            foreach(int s in new[]{-1,1})
            {
                // Spoke: high at the pad, slim in the middle, wider again where it meets the rim.
                const int rows=12,cols=20;var p=new Vector3[rows,cols];
                for(int i=0;i<rows;i++)
                {
                    double t=i/(rows-1.0),x=.046+.121*t,h=.0225-.0060*Math.Sin(Math.PI*Math.Min(1,t*1.15))+.002*t*t,middle=.0035*(1-t),half=.0074-.0012*t;
                    for(int k=0;k<cols;k++){double a=k*2*Math.PI/cols;p[i,k]=P(s*x,h*Bow(Math.Sin(a),3.4),middle+half*Bow(Math.Cos(a),3.4));}
                }
                kit[Black].Loft(p);
                Pad(Metal,s*.0955,0,.0325,.0143,.004,.0118,.0016,5);Pad(Gloss,s*.0955,0,.0312,.0130,.004,.0126,.0012,5);
                foreach(int v in new[]{-1,1})
                {
                    Pad(Black,s*.0775,v*.0062,.0088,.0050,.008,.0146,.0012);Pad(Black,s*.1155,v*.0062,.0072,.0050,.008,.0146,.0012);
                    Pad(Mark,s*.0775,v*.0062,.0021,.0005,.013,.0149,.0002);Pad(Mark,s*.1155,v*.0062,.0005,.0019,.013,.0149,.0002);if(v>0)Pad(Mark,s*.0775,v*.0062,.0005,.0021,.013,.0149,.0002);
                }
                // The roller between the keys, ribbed.
                kit[Metal].Rod(P(s*.0975,-.0088,.0108),P(s*.0975,.0088,.0108),.0056f,.0056f,16);for(int k=-3;k<=3;k++)kit[Black].Rod(P(s*.0975,k*.0024-.0003,.0108),P(s*.0975,k*.0024+.0003,.0108),.0059f,.0059f,16,false);
                // Strut to the flat piece of the rim.
                var q=new Vector3[8,12];
                for(int i=0;i<8;i++)
                {
                    double t=i/7.0,wide=.0058+.0042*Math.Pow(2*t-1,2),x=s*(.017+.013*t),y=-.038-(RimFlat-.046)*t;
                    for(int k=0;k<12;k++){double a=k*Math.PI/6;q[i,k]=P(x+wide*Bow(Math.Cos(a),3),y,.004-.004*t+.0052*Bow(Math.Sin(a),3));}
                }
                kit[Metal].Loft(q);
                // Paddle behind the spoke, for the finger tips.
                var f=new Vector3[5,16];
                for(int i=0;i<5;i++)for(int k=0;k<16;k++)
                {double[] size={1,1,.93,.6,.01},deep={-.0265,-.0235,-.0225,-.0222,-.0220};double a=k*Math.PI/8,y=.031+.030*size[i]*Bow(Math.Sin(a),4);f[i,k]=P(s*(.108+.20*(y-.031)+.0165*size[i]*Bow(Math.Cos(a),4)),y,deep[i]);}
                kit[Metal].Loft(f);kit[Black].Rod(P(s*.050,.008,-.016),P(s*.104,.012,-.0245),.007f,.005f,10);
            }
            // The column behind it.
            kit[Black].Rod(P(0,-.003,-.018),P(0,-.003,-.045),.040f,.034f,28,false);kit[Black].Rod(P(0,-.003,-.045),P(0,-.003,-.17),.034f,.032f,28,false);
            return kit.Join(255);
        }
        // Between a circle (2) and a square: the sine or cosine of a rounded box.
        private static double Bow(double c,double square)=>Math.Sign(c)*Math.Pow(Math.Abs(c),2/square);
    }
}
