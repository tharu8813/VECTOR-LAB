using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // Streets of a Korean town, seen from above: the old centre in the middle, homes
    // along narrow lanes in the west, offices and a park in the east, and a faster
    // ring road with gentle bends around it all. Closed-form, so wheels, people and
    // drawing use the same kerbs. Everything is level.
    // The car starts in the outer lane of the avenue at x=0, facing +z.
    // There is one town at a time: Use lays out another one of the plans, see SpatialCityPlans.
    public static partial class SpatialCity
    {
        public enum Road { Street, Bays, Avenue, Lane, Ring, Main, Boulevard }
        public enum District { Centre, Homes, Offices, Park, Garden, Estate, School, Towers, Landmark }
        public static double[] RoadX{get;private set;}
        public static double[] RoadZ{get;private set;}
        private static Road[] kindX,kindZ;
        public static Road KindX(int i)=>kindX[i];
        public static Road KindZ(int j)=>kindZ[j];
        public static int AvenueX{get;private set;}
        public static int AvenueZ{get;private set;}
        public static int HomesEnd{get;private set;}
        public const double LaneWidth=3.5,NarrowLane=3,Gutter=.4,PavementWidth=4.2,NarrowPavement=2.2,CurbHeight=.14;
        // The wheel climbs the kerb over this width; the drawn edge stands in its middle.
        public const double CurbWidth=.4,Corner=4,OuterCorner=13.4;
        public static int Lanes(Road road)=>road==Road.Ring?ringLanes:road==Road.Boulevard?5:road==Road.Main?3:road==Road.Avenue?2:1;
        public static double Width(Road road)=>road==Road.Lane?NarrowLane:road==Road.Boulevard||road==Road.Main?CityLane:LaneWidth;
        // Room for cars parked along both sides.
        public static double Bay(Road road)=>road==Road.Bays?2.3:0;
        public static double Half(Road road)=>Lanes(road)*Width(road)+Gutter+Bay(road);
        // Speed limits in m/s.
        public static double Limit(Road road)=>road==Road.Ring?19.4:road==Road.Avenue||road==Road.Main||road==Road.Boulevard?14:road==Road.Lane?8.3:11.1;
        public const double CrosswalkNear=5.2,CrosswalkFar=1.2;

        // Sides and arms are counted +x, +z, -x, -z.
        public sealed class Crossing
        {
            public int Id;
            public double X,Z;
            public bool Signalled,OnRing;
            public readonly bool[] Arm=new bool[4];
            // The street that runs in z and the one that runs in x.
            public Road AlongZ,AlongX;
            public double HalfX=>Half(AlongZ);
            public double HalfZ=>Half(AlongX);
            // From the middle to the stop lines, as RoadNetworkBuilder places them.
            public double Stop;
            // People cross at the signals inside the town.
            public bool Walkers=>Signalled&&!OnRing;
            // Three lanes each way and more: left turns have a green arrow of their own.
            public bool Arrows=>Signalled&&Math.Max(Lanes(AlongX),Lanes(AlongZ))>2;
            // A side street at such a road: its middle line goes on, so that everybody can only turn right.
            public bool Divided=>!Signalled&&Arms>2&&Math.Max(Lanes(AlongX),Lanes(AlongZ))>2;
            // Without signals they have marked crossings where a street or a road with parked cars meets a
            // lane or ends at another; never over the avenue. Arm as above.
            public bool Zebra(int arm)
            {
                if(Signalled||OnRing||Arms<3||!Arm[arm]||Lanes(AlongX)>1||Lanes(AlongZ)>1||AlongX==Road.Lane&&AlongZ==Road.Lane)return false;
                bool z=arm%2==1;double way=arm<2?CrosswalkMiddle:-CrosswalkMiddle,side=(z?HalfX:HalfZ)+1.5;
                return z?BlockAt(X-side,Z+way)!=null&&BlockAt(X+side,Z+way)!=null:BlockAt(X+way,Z-side)!=null&&BlockAt(X+way,Z+side)!=null;
            }
            public bool Crossable(int arm)=>Walkers?Arm[arm]:Zebra(arm);
            public double CrosswalkMiddle=>Stop-(CrosswalkNear+CrosswalkFar)*.5;
            public int Arms{get{int n=0;foreach(bool a in Arm)n+=a?1:0;return n;}}
        }
        // A straight street between two crossings.
        public sealed class Link
        {
            public Crossing A,B;
            public Road Kind;
            public bool AlongZ;
            // Where its middle lies across, and its ends along.
            public double At,From,To;
            public double Begin=>From+A.Stop;
            public double End=>To-B.Stop;
        }
        // A stretch of the ring between two crossings, in metres along it. To may pass the start again.
        public sealed class Bend{public Crossing A,B;public double From,To;}
        // Paved from kerb to kerb, between the roads I0 and I1, J0 and J1.
        public sealed class Block
        {
            public int Id,I0,I1,J0,J1;
            public double X0,X1,Z0,Z1,Walk;
            public District Use;
        }
        // Where a street leaves the town for the ring. Side as for arms.
        public sealed class Gate{public int Side;public double At,Half;public Crossing Rim,Out;}

        public static Crossing[] Crossings{get;private set;}
        public static Link[] Links{get;private set;}
        public static Bend[] Bends{get;private set;}
        public static Block[] Blocks{get;private set;}
        public static Gate[] Gates{get;private set;}
        private static int[,] blockOf,crossingOf;
        public static double MinX{get;private set;}
        public static double MaxX{get;private set;}
        public static double MinZ{get;private set;}
        public static double MaxZ{get;private set;}
        // Around the ring road with its kerbs.
        public static double EdgeMinX{get;private set;}
        public static double EdgeMaxX{get;private set;}
        public static double EdgeMinZ{get;private set;}
        public static double EdgeMaxZ{get;private set;}
        public static double Length{get;private set;}

        // Is there a street on the line i in x between RoadZ[k] and RoadZ[k+1], or on the line j in z?
        private static bool HasZ(int i,int k)=>k>=0&&k<RoadZ.Length-1&&plan.HasZ(i,k);
        private static bool HasX(int j,int k)=>k>=0&&k<RoadX.Length-1&&plan.HasX(j,k);

        private static void LayOut()
        {
            Length=RingLength=0;
            int nx=RoadX.Length,nz=RoadZ.Length;
            MinX=RoadX[0]-Half(kindX[0]);MaxX=RoadX[nx-1]+Half(kindX[nx-1]);MinZ=RoadZ[0]-Half(kindZ[0]);MaxZ=RoadZ[nz-1]+Half(kindZ[nz-1]);
            // Cells without a street between them make one block.
            blockOf=new int[nx-1,nz-1];for(int j=0;j<nz-1;j++)for(int i=0;i<nx-1;i++)blockOf[i,j]=-1;
            var blocks=new List<Block>();
            for(int j=0;j<nz-1;j++)for(int i=0;i<nx-1;i++)
            {
                if(blockOf[i,j]>=0)continue;
                int i1=i+1,j1=j+1;while(i1<nx-1&&!HasZ(i1,j))i1++;while(j1<nz-1&&!HasX(j1,i))j1++;
                var b=new Block{Id=blocks.Count,I0=i,I1=i1,J0=j,J1=j1,X0=RoadX[i]+Half(kindX[i]),X1=RoadX[i1]-Half(kindX[i1]),Z0=RoadZ[j]+Half(kindZ[j]),Z1=RoadZ[j1]-Half(kindZ[j1]),
                    Use=plan.Use(i,j),Walk=plan.Walk(i,j)};
                for(int q=j;q<j1;q++)for(int p=i;p<i1;p++)
                {
                    if(blockOf[p,q]>=0||p>i&&HasZ(p,q)||q>j&&HasX(q,p))throw new InvalidOperationException("Blocks are rectangles");
                    blockOf[p,q]=b.Id;
                }
                blocks.Add(b);
            }
            Blocks=blocks.ToArray();

            Lay(out ringPieces);foreach(var p in ringPieces)RingLength+=p.Length;
            var crossings=new List<Crossing>();crossingOf=new int[nx,nz];
            for(int j=0;j<nz;j++)for(int i=0;i<nx;i++)
            {
                crossingOf[i,j]=-1;var c=new Crossing{X=RoadX[i],Z=RoadZ[j],AlongZ=kindX[i],AlongX=kindZ[j]};
                c.Arm[0]=HasX(j,i);c.Arm[1]=HasZ(i,j);c.Arm[2]=HasX(j,i-1);c.Arm[3]=HasZ(i,j-1);
                bool x=c.Arm[0]||c.Arm[2],z=c.Arm[1]||c.Arm[3];if(!x||!z)continue;
                c.Id=crossings.Count;crossingOf[i,j]=c.Id;crossings.Add(c);
            }
            var gates=new List<Gate>();
            void Open(int side,int line)
            {
                bool z=side%2==1;var rim=crossings[z?crossingOf[line,side==1?nz-1:0]:crossingOf[side==0?nx-1:0,line]];var kind=z?kindX[line]:kindZ[line];
                rim.Arm[side]=true;double at=z?RoadX[line]:RoadZ[line];double out_=RingAcross(side,at);
                var c=new Crossing{Id=crossings.Count,X=z?at:out_,Z=z?out_:at,OnRing=true,AlongZ=z?kind:Road.Ring,AlongX=z?Road.Ring:kind};
                for(int a=0;a<4;a++)c.Arm[a]=a!=side;
                crossings.Add(c);gates.Add(new Gate{Side=side,At=at,Half=Half(kind),Rim=rim,Out=c});
            }
            foreach(var (side,line) in plan.Gates)Open(side,line);
            Gates=gates.ToArray();Crossings=crossings.ToArray();
            foreach(var c in Crossings)
            {
                bool old=OldTown(c.X,c.Z)&&c.X<RoadX[nx-1]+1;double west=RoadX[OldLine],south=Seoul?OldSouth:RoadZ[0];
                c.Signalled=!old?c.OnRing||c.Arms>2&&Math.Min(Lanes(c.AlongX),Lanes(c.AlongZ))>1:c.OnRing||c.AlongX!=Road.Lane&&c.AlongZ!=Road.Lane&&(c.Arms==4||c.Arms==3&&c.X>west&&c.X<RoadX[nx-1]&&c.Z>south&&c.Z<RoadZ[nz-1]);
                // Where a wide road ends at a narrow one nobody could go on without a signal.
                bool wideX=Lanes(c.AlongX)>2,wideZ=Lanes(c.AlongZ)>2;if(!c.Signalled&&c.Arms==3&&wideX!=wideZ&&(wideX?!(c.Arm[0]&&c.Arm[2]):!(c.Arm[1]&&c.Arm[3])))c.Signalled=true;
                c.Stop=Math.Max(Lanes(c.AlongX)*Width(c.AlongX),Lanes(c.AlongZ)*Width(c.AlongZ))+6+Math.Max(Bay(c.AlongX),Bay(c.AlongZ));
            }
            var links=new List<Link>();
            for(int i=0;i<nx;i++){int a=-1;for(int j=0;j<nz;j++){int c=crossingOf[i,j];if(c>=0&&a>=0&&HasZ(i,j-1))Join(a,c,true,kindX[i]);if(c>=0)a=c;}}
            for(int j=0;j<nz;j++){int a=-1;for(int i=0;i<nx;i++){int c=crossingOf[i,j];if(c>=0&&a>=0&&HasX(j,i-1))Join(a,c,false,kindZ[j]);if(c>=0)a=c;}}
            foreach(var g in Gates)
            {
                bool z=g.Side%2==1,up=g.Side<2;Join(up?g.Rim.Id:g.Out.Id,up?g.Out.Id:g.Rim.Id,z,z?g.Rim.AlongZ:g.Rim.AlongX);
            }
            void Join(int a,int b,bool z,Road kind)
            {
                var A=Crossings[a];var B=Crossings[b];links.Add(new Link{A=A,B=B,AlongZ=z,Kind=kind,At=z?A.X:A.Z,From=z?A.Z:A.X,To=z?B.Z:B.X});
            }
            Links=links.ToArray();
            // Opposite the boulevard a road goes on up the hill.
            SpatialCityHill.Forget();foreach(var g in Gates)if(Seoul&&g.Side==1&&g.At==RoadX[AvenueX]){g.Out.Arm[1]=true;SpatialCityHill.Lay(g.Out.X,g.Out.Z);}
            // At the east, west and south boulevards, roads go on into the land outside.
            OuterLand.Forget();if(Seoul)
            {
                Crossing east=null,west=null,south=null;
                foreach(var g in Gates)
                {
                    if(g.At==RoadZ[AvenueZ]){if(g.Side==0)east=g.Out;else if(g.Side==2)west=g.Out;}
                    else if(g.Side==3&&g.At==RoadX[25])south=g.Out;
                }
                if(east!=null&&west!=null&&south!=null)
                {
                    east.Arm[0]=west.Arm[2]=south.Arm[3]=true;
                    OuterLand.Lay(east.X,west.X,east.Z,south.X,south.Z);
                }
            }
            var order=new List<Crossing>();foreach(var g in Gates)order.Add(g.Out);
            double Along(Crossing c){RingAt(c.X,c.Z,out double s,out _,out _);return s;}
            order.Sort((a,b)=>Along(a).CompareTo(Along(b)));var bends=new List<Bend>();
            for(int k=0;k<order.Count;k++){var next=order[(k+1)%order.Count];bends.Add(new Bend{A=order[k],B=next,From=Along(order[k]),To=Along(next)+(k+1==order.Count?RingLength:0)});}
            Bends=bends.ToArray();
            foreach(var l in Links)Length+=l.To-l.From;Length+=RingLength;
            EdgeMinX=EdgeMinZ=1e9;EdgeMaxX=EdgeMaxZ=-1e9;double h=Half(Road.Ring);
            for(double s=0;s<RingLength;s+=2){RingPoint(s,h,out double x,out double z,out _,out _);EdgeMinX=Math.Min(EdgeMinX,x);EdgeMaxX=Math.Max(EdgeMaxX,x);EdgeMinZ=Math.Min(EdgeMinZ,z);EdgeMaxZ=Math.Max(EdgeMaxZ,z);}
        }

        // ---- the ring road ----

        // A straight or a part of a circle; Turn is +1 for a bend to the left, seen along the ring, against the clock.
        private struct RingPiece{public double X,Z,Dx,Dz,Length,From,Radius,Cx,Cz;public int Turn;}
        private static RingPiece[] ringPieces;
        public static double RingLength{get;private set;}
        // Corners of the course and the radius of the bend that replaces each.
        private static void Lay(out RingPiece[] pieces)
        {
            var course=plan.Course;
            int n=course.GetLength(0);var list=new List<RingPiece>();var start=new double[n,2];var end=new double[n,2];var turn=new double[n];
            for(int k=0;k<n;k++)
            {
                int a=(k+n-1)%n,b=(k+1)%n;double ux=course[k,0]-course[a,0],uz=course[k,1]-course[a,1],vx=course[b,0]-course[k,0],vz=course[b,1]-course[k,1];
                double lu=Math.Sqrt(ux*ux+uz*uz),lv=Math.Sqrt(vx*vx+vz*vz);ux/=lu;uz/=lu;vx/=lv;vz/=lv;
                turn[k]=Math.Atan2(ux*vz-uz*vx,ux*vx+uz*vz);double t=course[k,2]*Math.Tan(Math.Abs(turn[k])*.5);
                start[k,0]=course[k,0]-ux*t;start[k,1]=course[k,1]-uz*t;end[k,0]=course[k,0]+vx*t;end[k,1]=course[k,1]+vz*t;
            }
            double from=0;
            for(int k=0;k<n;k++)
            {
                int b=(k+1)%n;double dx=start[b,0]-end[k,0],dz=start[b,1]-end[k,1],l=Math.Sqrt(dx*dx+dz*dz);dx/=l;dz/=l;
                if((course[b,0]-course[k,0])*dx+(course[b,1]-course[k,1])*dz<0)throw new InvalidOperationException("Bends of the ring overlap");
                list.Add(new RingPiece{X=end[k,0],Z=end[k,1],Dx=dx,Dz=dz,Length=l,From=from});from+=l;
                double r=course[b,2];int side=turn[b]>0?1:-1;
                // The centre lies to the left of the way for a left bend.
                list.Add(new RingPiece{X=start[b,0],Z=start[b,1],Dx=dx,Dz=dz,Turn=side,Radius=r,Cx=start[b,0]-dz*r*side,Cz=start[b,1]+dx*r*side,Length=r*Math.Abs(turn[b]),From=from});from+=r*Math.Abs(turn[b]);
            }
            pieces=list.ToArray();
        }
        // A place on the ring: metres along it, and across, positive to the outside. With the way it runs there.
        public static void RingPoint(double s,double across,out double x,out double z,out double dx,out double dz)
        {
            s%=RingLength;if(s<0)s+=RingLength;int k=ringPieces.Length-1;while(k>0&&ringPieces[k].From>s)k--;
            var p=ringPieces[k];double t=s-p.From;dx=p.Dx;dz=p.Dz;x=p.X+dx*t;z=p.Z+dz*t;
            if(p.Turn!=0)
            {
                double a=t/p.Radius*p.Turn,c=Math.Cos(a),q=Math.Sin(a);dx=p.Dx*c-p.Dz*q;dz=p.Dx*q+p.Dz*c;
                x=p.Cx+dz*p.Radius*p.Turn;z=p.Cz-dx*p.Radius*p.Turn;
            }
            x+=dz*across;z-=dx*across;
        }
        public static double RingCurvature(double s)
        {s%=RingLength;if(s<0)s+=RingLength;int k=ringPieces.Length-1;while(k>0&&ringPieces[k].From>s)k--;return ringPieces[k].Turn==0?0:ringPieces[k].Turn/ringPieces[k].Radius;}
        // Metres from the middle of the ring road, positive outside, with the direction in which that grows.
        public static double RingAt(double x,double z,out double s,out double nx,out double nz)
        {
            double best=double.PositiveInfinity,result=0;s=0;nx=1;nz=0;
            for(int k=0;k<ringPieces.Length;k++)
            {
                var p=ringPieces[k];
                if(p.Turn==0)
                {
                    double t=(x-p.X)*p.Dx+(z-p.Z)*p.Dz,across=(x-p.X)*p.Dz-(z-p.Z)*p.Dx;
                    if(t<-1e-9||t>p.Length+1e-9||Math.Abs(across)>=best)continue;
                    best=Math.Abs(across);result=across;s=p.From+t;nx=p.Dz;nz=-p.Dx;
                }
                else
                {
                    double ax=x-p.Cx,az=z-p.Cz,r=Math.Sqrt(ax*ax+az*az);if(r<1e-9||Math.Abs(r-p.Radius)>=best)continue;
                    double fx=p.X-p.Cx,fz=p.Z-p.Cz,a=Math.Atan2(fx*az-fz*ax,fx*ax+fz*az)*p.Turn;if(a<-1e-9)a+=2*Math.PI;if(a*p.Radius>p.Length+1e-9)continue;
                    best=Math.Abs(r-p.Radius);result=(r-p.Radius)*p.Turn;s=p.From+a*p.Radius;nx=ax/r*p.Turn;nz=az/r*p.Turn;
                }
            }
            return result;
        }
        // Where a street in the direction of that side meets the ring, which runs square to it there.
        private static double RingAcross(int side,double at)
        {
            foreach(var p in ringPieces)
            {
                if(p.Turn!=0)continue;bool alongX=Math.Abs(p.Dz)<1e-9,alongZ=Math.Abs(p.Dx)<1e-9;if(side%2==1?!alongX:!alongZ)continue;
                double a=side%2==1?p.X:p.Z,b=a+(side%2==1?p.Dx:p.Dz)*p.Length,line=side%2==1?p.Z:p.X;
                if((side<2)!=line>0||at<Math.Min(a,b)+35||at>Math.Max(a,b)-35)continue;
                return line;
            }
            throw new InvalidOperationException("No straight part of the ring in front of a gate");
        }

        // ---- kerbs ----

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
            if(v<roads[0]||v>=roads[roads.Length-1])return -1;
            int i=0;while(v>=roads[i+1])i++;return i;
        }
        // The block a place belongs to, up to the middle of the streets around it; null outside.
        public static Block BlockAt(double x,double z){int i=Cell(RoadX,x),j=Cell(RoadZ,z);return i<0||j<0?null:Blocks[blockOf[i,j]];}
        public static Crossing CrossingAt(int i,int j)=>crossingOf[i,j]<0?null:Crossings[crossingOf[i,j]];
        private static double OfBlock(int i,int j,double x,double z,out double gx,out double gz)
        {
            if(i<0||j<0||i>=RoadX.Length-1||j>=RoadZ.Length-1){gx=gz=0;return double.PositiveInfinity;}
            var b=Blocks[blockOf[i,j]];return Rounded(x,z,b.X0,b.X1,b.Z0,b.Z1,Corner,out gx,out gz);
        }
        // Two kerbs that meet at a right angle, both positive on the land, joined by a round corner.
        private static void Meet(ref double a,ref double ax,ref double az,double b,double bx,double bz,double r)
        {
            if(a<r&&b<r)
            {
                double p=r-a,q=r-b,l=Math.Sqrt(p*p+q*q);ax=(p*ax+q*bx)/l;az=(p*az+q*bz)/l;a=r-l;return;
            }
            if(b<a){a=b;ax=bx;az=bz;}
        }
        // Metres to the nearest kerb: positive on the road, negative on the pavement.
        public static double Curb(double x,double z,out double gx,out double gz)
        {
            double d=double.PositiveInfinity;gx=gz=0;
            bool inside=x>MinX&&x<MaxX&&z>MinZ&&z<MaxZ;
            if(inside)
            {
                int i=Cell(RoadX,x),j=Cell(RoadZ,z);
                if(i<0)i=x<0?-1:RoadX.Length-1;if(j<0)j=z<0?-1:RoadZ.Length-1;
                d=OfBlock(i,j,x,z,out gx,out gz);if(d<=0)return d;
                // On the road: the kerbs across it may be nearer.
                int a=i<0?0:i>=RoadX.Length-1?i-1:x-RoadX[i]<RoadX[i+1]-x?i-1:i+1,b=j<0?0:j>=RoadZ.Length-1?j-1:z-RoadZ[j]<RoadZ[j+1]-z?j-1:j+1;
                for(int k=0;k<3;k++)
                {
                    double other=OfBlock(k==1?i:a,k==0?j:b,x,z,out double ox,out double oz);
                    if(other<d){d=other;gx=ox;gz=oz;}
                }
                if(x-MinX>OuterCorner+2&&MaxX-x>OuterCorner+2&&z-MinZ>OuterCorner+2&&MaxZ-z>OuterCorner+2)return d;
            }
            double land=Outskirts(x,z,out double lx,out double lz);
            if(-land<d){d=-land;gx=-lx;gz=-lz;}
            return d;
        }
        // Land around the town up to the ring, and beyond it: positive there.
        private static double Outskirts(double x,double z,out double gx,out double gz)
        {
            if(OuterLand.Beyond(x,z))return OuterLand.Kerb(x,z,out gx,out gz);
            // Up on the hill only its own road counts.
            if(z>SpatialCityHill.GateZ+45&&SpatialCityHill.Around(x,z)){double road=SpatialCityHill.Edge(x,z,out gx,out gz);if(road<4)return road;}
            double a=Rounded(x,z,MinX,MaxX,MinZ,MaxZ,OuterCorner,out gx,out gz);
            double strip=double.PositiveInfinity,sx=0,sz=0;
            foreach(var g in Gates)
            {
                bool alongZ=g.Side%2==1;double away=alongZ?z-(MinZ+MaxZ)*.5:x-(MinX+MaxX)*.5;if((g.Side<2)!=away>0)continue;
                double off=(alongZ?x:z)-g.At,s=Math.Abs(off)-g.Half;if(s>=strip)continue;
                strip=s;sx=alongZ?off<0?-1:1:0;sz=alongZ?0:off<0?-1:1;
            }
            Meet(ref a,ref gx,ref gz,strip,sx,sz,Corner);
            // A boulevard is wider than that corner is round: it ends at the ring all the same.
            if(a<-OuterCorner&&strip>-OuterCorner)return a;
            double ring=RingAt(x,z,out _,out double nx,out double nz),half=Half(Road.Ring);
            Meet(ref a,ref gx,ref gz,-ring-half,-nx,-nz,Corner);
            // Whichever kerb of the ring is nearer.
            double outer=ring-half,ox=nx,oz=nz;if(ring>-half&&SpatialCityHill.Around(x,z)){double road=SpatialCityHill.Edge(x,z,out double hx,out double hz);Meet(ref outer,ref ox,ref oz,road,hx,hz,SpatialCityHill.Mouth);}
            if(ring>-half&&OuterLand.AtGate(x,z)){double road=OuterLand.Edge(x,z,out double hx,out double hz);Meet(ref outer,ref ox,ref oz,road,hx,hz,OuterLand.Mouth);}
            if(outer>a){a=outer;gx=ox;gz=oz;}
            return a;
        }
        public static double Height(double x,double z,out double dx,out double dz)
        {
            if(OuterLand.Beyond(x,z))return OuterLand.Height(x,z,out dx,out dz);
            if(SpatialCityScenery.UnderpassHeight(x,10,z,out double uy,out dx,out dz))return uy;
            if(SpatialCityHill.Around(x,z)){double y=SpatialCityHill.Rise(x,z,out double hx,out double hz);if(y!=0||hx!=0||hz!=0){y+=Kerbs(x,z,out dx,out dz);dx+=hx;dz+=hz;return y;}}
            return Kerbs(x,z,out dx,out dz);
        }
        private static double Kerbs(double x,double z,out double dx,out double dz)
        {
            double t=.5-Curb(x,z,out double gx,out double gz)/CurbWidth;
            if(SpatialCityStation.Way(x,z)>0)
            {
                // Over a lowered kerb.
                double At(double px,double pz){double q=.5-Curb(px,pz,out _,out _)/CurbWidth,h=q<=0?0:q>=1?CurbHeight:CurbHeight*q*q*(3-2*q);return SpatialCityStation.Lowered(px,pz,h);}
                const double e=.01;dx=(At(x+e,z)-At(x-e,z))/(2*e);dz=(At(x,z+e)-At(x,z-e))/(2*e);return At(x,z);
            }
            if(t<=0||t>=1){dx=dz=0;return t<=0?0:CurbHeight;}
            double slope=-6*t*(1-t)/CurbWidth*CurbHeight;dx=gx*slope;dz=gz*slope;
            return CurbHeight*t*t*(3-2*t);
        }
         // Traffic follows the bore even when an unbodied car has no previous elevation.
        public static double TrafficHeight(double x,double previous,double z,out double dx,out double dz)
            =>SpatialCityScenery.UnderpassHeight(x,double.NegativeInfinity,z,out double road,out dx,out dz)?road:Height(x,previous,z,out dx,out dz);
        // What carries somebody at that height: inside the car park that is one of its storeys.
        public static double Height(double x,double y,double z,out double dx,out double dz)
        {
            if(SpatialCityScenery.UnderpassHeight(x,y,z,out double uy,out dx,out dz))return uy;
            if(SpatialCityParking.Inside(x,z))return SpatialCityParking.Floor(x,y,z,out dx,out dz);
            if(SpatialCityTower.Near(x,z)){double floor=SpatialCityTower.Floor(x,y,z,out dx,out dz);if(!double.IsNaN(floor))return floor;}return Height(x,z,out dx,out dz);
        }
        public static bool TryLevel(double x,double z,double reach,out double y)
        {
            if(OuterLand.Beyond(x,z))return OuterLand.Level(x,z,reach,out y);
            double d=Curb(x,z,out _,out _);y=d>0?0:CurbHeight;if(SpatialCityHill.Around(x,z))return false;
            if(SpatialCityStation.Beside(x,z,reach)||SpatialCityParking.Inside(x,z,reach)||SpatialCityScenery.NearUnderpass(x,z,reach))return false;
            return Math.Abs(d)>reach+CurbWidth*.5;
        }
    }
}
