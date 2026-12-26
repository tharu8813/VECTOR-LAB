using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // The racing circuit: a closed line of straights and arcs over gentle hills, with raised kerbs in the
    // bends and gravel outside them. Closed-form so physics and drawing read exactly the same ground.
    // The car starts at the origin on the main straight, heading +z; the line runs clockwise.
    public static class Circuit
    {
        public const double HalfWidth=6.5,KerbWidth=1.2,KerbHeight=.045,Ripple=.006,RippleLength=.9;
        // From the middle of the road: a car whose middle is further out has left the track.
        public const double TrackLimit=HalfWidth+KerbWidth+.8;
        public const double GravelFrom=10,GravelTo=22,BarrierAt=24;
        // Further from the road than this nobody asks how far.
        public const double Reach=40;
        // The line that is timed, m along the course; just ahead of the car at the start.
        public const double LineAt=5;
        public const float BoundHalfWidth=900,BoundMinZ=-900,BoundMaxZ=900;
        public const float GrassGrip=.55f,GravelGrip=.42f;
        // Flat paved ground beside the main straight: the pit lane.
        public const double PitMinX=5,PitMaxX=30,PitMinZ=-260,PitMaxZ=260;
        // Upper bound used to skip body parts that cannot reach the ground, away from kerbs.
        public const double MaxCurvature=.012;

        public readonly struct Piece
        {
            // Bend is 0 on a straight, else 1/radius, positive to the right. Turned is the angle of an arc.
            public readonly double X,Z,WayX,WayZ,From,Length,Bend,CenterX,CenterZ;
            public Piece(double x,double z,double wayX,double wayZ,double from,double length,double bend)
            {
                X=x;Z=z;WayX=wayX;WayZ=wayZ;From=from;Length=length;Bend=bend;
                CenterX=bend==0?0:x+wayZ/bend;CenterZ=bend==0?0:z-wayX/bend;
            }
            public double To=>From+Length;
            public double Turned=>Math.Abs(Bend)*Length;
        }
        public readonly struct Spot
        {
            // Along the course, and to the right of its middle.
            public readonly double Along,Side,WayX,WayZ,Bend;
            public Spot(double along,double side,double wayX,double wayZ,double bend){Along=along;Side=side;WayX=wayX;WayZ=wayZ;Bend=bend;}
        }
        public readonly struct Span
        {
            public readonly double From,To;
            // Outside of the bend: 1 right, -1 left.
            public readonly int Outside;
            public Span(double from,double to,int outside){From=from;To=to;Outside=outside;}
        }
        // Corners with the radius that rounds each of them.
        private static readonly double[,] corners=
        {
            {0,560,70},{240,650,80},{420,440,60},{650,480,75},{720,150,130},{500,-40,38},{700,-250,55},{560,-560,100},{150,-640,160},
            {-240,-560,90},{-560,-650,85},{-680,-250,120},{-450,-60,50},{-650,220,80},{-420,520,75},{-200,330,60},{-300,60,60},{-150,-160,60},{-220,-400,50},{0,-400,50},
        };
        public static readonly IReadOnlyList<Piece> Pieces;
        public static readonly double Length;
        // Where kerbs run on both sides, where gravel lies and where the big bends are.
        public static readonly IReadOnlyList<Span> Kerbs,Gravel;
        private const double Cell=16;
        private static readonly int across,down;
        private static readonly int[][] near;
        static Circuit()
        {
            int n=corners.GetLength(0);var list=new List<Piece>();double s=0,x=0,z=0;
            double[] Way(int i,out double length)
            {
                int j=(i+1)%n;double dx=corners[j,0]-corners[i,0],dz=corners[j,1]-corners[i,1];length=Math.Sqrt(dx*dx+dz*dz);return new[]{dx/length,dz/length};
            }
            void Straight(double toX,double toZ,double[] way)
            {
                double length=(toX-x)*way[0]+(toZ-z)*way[1];if(length<-1e-9)throw new InvalidOperationException("Circuit corners overlap");
                if(length>1e-6){list.Add(new Piece(x,z,way[0],way[1],s,length,0));s+=length;}
                x=toX;z=toZ;
            }
            // The line starts in the middle of the straight between the last corner and the first.
            for(int i=0;i<n;i++)
            {
                var a=Way((i+n-1)%n,out _);var b=Way(i,out _);
                double cross=a[1]*b[0]-a[0]*b[1],turn=Math.Atan2(cross,a[0]*b[0]+a[1]*b[1]),radius=corners[i,2],cut=radius*Math.Tan(Math.Abs(turn)*.5);
                Straight(corners[i,0]-a[0]*cut,corners[i,1]-a[1]*cut,a);
                double length=radius*Math.Abs(turn);list.Add(new Piece(x,z,a[0],a[1],s,length,Math.Sign(turn)/radius));s+=length;
                x=corners[i,0]+b[0]*cut;z=corners[i,1]+b[1]*cut;
            }
            Straight(0,0,Way(n-1,out _));Pieces=list;Length=s;
            var kerbs=new List<Span>();var gravel=new List<Span>();
            foreach(var p in list)
            {
                if(p.Bend==0)continue;double from=p.From-12,to=p.To+14;
                if(kerbs.Count>0&&from<kerbs[kerbs.Count-1].To+6)kerbs[kerbs.Count-1]=new Span(kerbs[kerbs.Count-1].From,to,0);else kerbs.Add(new Span(from,to,0));
                if(p.Turned>.6)gravel.Add(new Span(p.From+Math.Min(12,p.Length*.2),p.To+22,p.Bend>0?-1:1));
            }
            Kerbs=kerbs;Gravel=gravel;
            // Which pieces can be the nearest one, for each square of the map.
            across=(int)Math.Ceiling(2*BoundHalfWidth/Cell)+8;down=(int)Math.Ceiling((BoundMaxZ-BoundMinZ)/Cell)+8;near=new int[across*down][];
            var some=new List<int>();double half=Cell*Math.Sqrt(.5);
            for(int j=0;j<down;j++)for(int i=0;i<across;i++)
            {
                double cx=-BoundHalfWidth+(i-3.5)*Cell,cz=BoundMinZ+(j-3.5)*Cell,best=Reach+half;var far=new double[list.Count];
                for(int k=0;k<far.Length;k++){far[k]=Distance(list[k],cx,cz);best=Math.Min(best,far[k]+half);}
                some.Clear();for(int k=0;k<far.Length;k++)if(far[k]<=Math.Min(best,Reach)+half)some.Add(k);
                near[j*across+i]=some.Count==0?null:some.ToArray();
            }
        }
        private static double Distance(in Piece p,double x,double z)
        {
            if(On(p,x,z,out double t,out double side)&&t>=0&&t<=p.Length)return Math.Abs(side);
            At(p,p.Length,out double ex,out double ez,out _,out _);
            return Math.Sqrt(Math.Min((x-p.X)*(x-p.X)+(z-p.Z)*(z-p.Z),(x-ex)*(x-ex)+(z-ez)*(z-ez)));
        }
        // Foot of a point on one piece, also beyond its ends.
        private static bool On(in Piece p,double x,double z,out double along,out double side)
        {
            double dx=x-p.X,dz=z-p.Z;
            if(p.Bend==0){along=dx*p.WayX+dz*p.WayZ;side=dx*p.WayZ-dz*p.WayX;return true;}
            double rx=x-p.CenterX,rz=z-p.CenterZ,r=Math.Sqrt(rx*rx+rz*rz),radius=1/p.Bend,sign=Math.Sign(p.Bend);along=side=0;if(r<1e-6)return false;
            // From the start of the arc round its centre.
            double ax=(p.X-p.CenterX)*p.Bend*sign,az=(p.Z-p.CenterZ)*p.Bend*sign;rx/=r;rz/=r;
            double angle=Math.Atan2(sign*(az*rx-ax*rz),ax*rx+az*rz);
            if(angle<-.5*(2*Math.PI-p.Turned))angle+=2*Math.PI;
            along=angle*Math.Abs(radius);side=radius-sign*r;return true;
        }
        private static void At(in Piece p,double t,out double x,out double z,out double wayX,out double wayZ)
        {
            if(p.Bend==0){wayX=p.WayX;wayZ=p.WayZ;x=p.X+t*wayX;z=p.Z+t*wayZ;return;}
            double a=t*p.Bend,c=Math.Cos(a),s=Math.Sin(a);wayX=p.WayX*c+p.WayZ*s;wayZ=p.WayZ*c-p.WayX*s;
            x=p.CenterX-wayZ/p.Bend;z=p.CenterZ+wayX/p.Bend;
        }
        public static double Wrap(double along){along%=Length;return along<0?along+Length:along;}
        // A place so far along the course and so far to its right.
        public static void At(double along,double side,out double x,out double z,out double wayX,out double wayZ)
        {
            along=Wrap(along);int low=0,high=Pieces.Count-1;while(low<high){int m=(low+high+1)/2;if(Pieces[m].From<=along)low=m;else high=m-1;}
            At(Pieces[low],along-Pieces[low].From,out x,out z,out wayX,out wayZ);x+=side*wayZ;z-=side*wayX;
        }
        // The nearest place on the course; false when it is out of reach.
        public static bool Nearest(double x,double z,out Spot spot)
        {
            spot=default;double u=(x+BoundHalfWidth)/Cell+4,v=(z-BoundMinZ)/Cell+4;if(!(u>=0&&v>=0&&u<across&&v<down))return false;
            var some=near[(int)v*across+(int)u];if(some==null)return false;double best=Reach;int found=-1;double at=0,off=0;
            foreach(int k in some)
            {
                var p=Pieces[k];if(!On(p,x,z,out double t,out double side)||t<-1e-6||t>p.Length+1e-6)continue;
                double d=Math.Abs(side);if(d<best){best=d;found=k;at=t;off=side;}
            }
            if(found<0)return false;var on=Pieces[found];At(on,at,out _,out _,out double wx,out double wz);
            spot=new Spot(Wrap(on.From+at),off,wx,wz,on.Bend);return true;
        }

        // ---- The ground ----

        private static double Smooth(double v,double from,double to,out double slope)
        {
            double t=(v-from)/(to-from);if(t<=0||t>=1){slope=0;return t<=0?0:1;}
            slope=6*t*(1-t)/(to-from);return t*t*(3-2*t);
        }
        // The hills alone. Flat around the pits and the stand.
        public static double Hills(double x,double z,out double dx,out double dz)
        {
            double ox=x<-60?x+60:x>90?x-90:0,oz=z<-290?z+290:z>290?z-290:0,far=Math.Sqrt(ox*ox+oz*oz),fade=Smooth(far,0,150,out double dfade);
            if(fade==0){dx=dz=0;return 0;}
            double a=x/135+.7,b=z/160+.4,c=(x+z)/105+1.1,sa=Math.Sin(a),ca=Math.Cos(a),sb=Math.Sin(b),cb=Math.Cos(b),cc=Math.Cos(c);
            double y=8*sa*cb+3.5*Math.Sin(c),hx=8*ca*cb/135+3.5*cc/105,hz=-8*sa*sb/160+3.5*cc/105;
            dx=hx*fade+y*dfade*ox/far;dz=hz*fade+y*dfade*oz/far;return y*fade;
        }
        // How much of a kerb there is so far along: 1 in a bend, falling to 0 at the ends.
        public static double Kerb(double along,out double slope)
        {
            foreach(var k in Kerbs)
            {
                if(along<=k.From||along>=k.To)continue;
                double a=Smooth(along,k.From,k.From+5,out double da),b=Smooth(along,k.To-5,k.To,out double db);slope=da*(1-b)-a*db;return a*(1-b);
            }
            slope=0;return 0;
        }
        // Height of a full kerb across its width.
        private static double Profile(double out_,out double slope)
        {
            double a=Smooth(out_,0,.3,out double da),b=Smooth(out_,KerbWidth-.3,KerbWidth,out double db);slope=da*(1-b)-a*db;return a*(1-b);
        }
        public static double Height(double x,double z,out double dx,out double dz)
        {
            double y=Hills(x,z,out dx,out dz);
            if(!Nearest(x,z,out var at))return y;
            double out_=Math.Abs(at.Side)-HalfWidth;if(out_<=0||out_>=KerbWidth)return y;
            double share=Kerb(at.Along,out double dshare);if(share<=0)return y;
            double shape=Profile(out_,out double dshape),wave=2*Math.PI/RippleLength,full=KerbHeight+Ripple*Math.Sin(wave*at.Along),dfull=Ripple*wave*Math.Cos(wave*at.Along);
            // Along the course and away from it, as directions on the map.
            double along=shape*(dshare*full+share*dfull)/(1-at.Bend*at.Side),away=dshape*share*full*Math.Sign(at.Side);
            dx+=along*at.WayX+away*at.WayZ;dz+=along*at.WayZ-away*at.WayX;return y+shape*share*full;
        }
        // False where a kerb is within reach; its edges are too sharp to bound.
        public static bool TryPlane(double x,double z,double reach,out double y,out double dx,out double dz)
        {
            y=dx=dz=0;
            if(Nearest(x,z,out var at))
            {
                double off=Math.Abs(at.Side);
                if(off+reach>HalfWidth&&off-reach<HalfWidth+KerbWidth)
                {double wide=reach*1.6+1;foreach(var k in Kerbs)if(at.Along+wide>k.From&&at.Along-wide<k.To)return false;}
            }
            y=Hills(x,z,out dx,out dz);return true;
        }
        public static bool InPit(double x,double z)=>x>=PitMinX&&x<=PitMaxX&&z>=PitMinZ&&z<=PitMaxZ;
        public static bool OnGravel(in Spot at)
        {
            double off=Math.Abs(at.Side);if(off<GravelFrom||off>GravelTo)return false;
            foreach(var g in Gravel)if(at.Along>=g.From&&at.Along<=g.To&&Math.Sign(at.Side)==g.Outside)return true;
            return false;
        }
        public static float Grip(double x,double z)
        {
            if(InPit(x,z))return 1;if(!Nearest(x,z,out var at))return GrassGrip;double off=Math.Abs(at.Side);
            if(off<=HalfWidth||off<=HalfWidth+KerbWidth&&Kerb(at.Along,out _)>.05)return 1;
            return OnGravel(at)?GravelGrip:GrassGrip;
        }
    }
}
