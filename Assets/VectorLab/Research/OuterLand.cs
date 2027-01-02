using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // The land around the city, all in the one world: the west coast and airport island, and an eastern river basin that curls into a
    // reservoir, with villages, the circuit and the proving ground branching from its roads. Those roads leave the fixed city ring.
    // The ground, the wheels, the traffic, the drawing and the maps all ask here. Closed-form, metres, heights over the streets of the city.
    // There are no kerbs out here: a road ends in its verge.
    public static partial class OuterLand
    {
        public const double West=-7200,East=5700,South=-2000,North=2000;
        // The water, and how far outside of the ring the city itself still lays out its ground.
        public const double Sea=-3.2,Rim=45;
        public const double Mouth=11,Verge=2.6;
        private const double Step=4,Blend=26,Cell=32,Reach=58,Fillet=12;

        public enum Kind { Highway, Country, Village, Drive }
        public struct Point{public double X,Z,Dx,Dz,Y;}
        public sealed class Node
        {
            public int Id;public double X,Z,Y;
            // Leaves the ring here, at that side of the city.
            public int Gate=-1;
            // Cars turn here round a circle.
            public double Loop,LoopX,LoopZ;
        }
        public sealed class Way
        {
            public int Id;public Node A,B;public Kind Kind;public string Name;public Point[] Points;
            public int Lanes;public double Lane,Shoulder,Limit;
            // On the bridge from here to there, m along it; the same number twice where there is none.
            public double BridgeFrom,BridgeTo;
            public double Half=>Lanes*Lane+Shoulder;
            public double Length=>(Points.Length-1)*Pace;
            // The points lie evenly, so near to Step as the length allows.
            public double Pace;
            public bool OnBridge(double s)=>s>BridgeFrom&&s<BridgeTo;
        }
        // Paved ground beside the roads: car parks, runways, aprons, the asphalt of the proving ground.
        public sealed class Pad
        {
            public string Name;public double X0,X1,Z0,Z1,Round;public bool Walk;
            // Lies on the land as it is instead of being level.
            public bool Sloped;
        }
        private static Node[] nodes=Array.Empty<Node>();private static Way[] ways=Array.Empty<Way>();private static Pad[] pads=Array.Empty<Pad>();
        public static IReadOnlyList<Node> Nodes=>nodes;
        public static IReadOnlyList<Way> Ways=>ways;
        public static IReadOnlyList<Pad> Pads=>pads;
        public static bool Here{get;private set;}
        public static double RingEast{get;private set;}
        public static double RingWest{get;private set;}
        public static double GateZ{get;private set;}
        private static Dictionary<(int,int),List<(int Way,int At)>> near;

        // ---- where the places are ----

        // The circuit lies turned by half a circle, so that the way to the paddock comes from the road in the south.
        public const double CircuitX=4650,CircuitZ=1080,CircuitHalfX=745,CircuitSouth=700,CircuitNorth=700,CircuitFade=110;
        public static void ToCircuit(double x,double z,out double lx,out double lz){lx=CircuitX-x;lz=CircuitZ-z;}
        public static void FromCircuit(double lx,double lz,out double x,out double z){x=CircuitX-lx;z=CircuitZ-lz;}
        // The proving ground keeps its directions.
        public const double ProvingX=4550,ProvingZ=-960;
        public static bool OnCircuit(double x,double z)=>Here&&Math.Abs(x-CircuitX)<CircuitHalfX&&z>CircuitZ-CircuitSouth&&z<CircuitZ+CircuitNorth;
        public static bool OnProving(double x,double z)=>Here&&Math.Abs(x-ProvingX)<RefinedDrivingTrack.WideHalfWidth&&z>ProvingZ+RefinedDrivingTrack.WideMinZ&&z<ProvingZ+RefinedDrivingTrack.WideMaxZ;
        // The island and what lies on it.
        public const double IslandX=-5250,IslandHalfX=1600,IslandHalfZ=1680,IslandRound=420;
        public const double RunwayX=-6150,RunwayHalfLength=1500,FarRunwayX=-6560,TaxiX=-5990;
        public const double TerminalX0=-5420,TerminalX1=-5300,TerminalHalf=270;
        public static bool OnIsland(double x,double z)=>Here&&IslandEdge(x,z)<0;
        // Water of the reservoir between the fields.
        public const double PondX=3760,PondZ=-300,PondR=120,PondLevel=-1.1;

        internal static double Smooth(double t){t=t<0?0:t>1?1:t;return t*t*(3-2*t);}
        internal static void Forget(){Here=false;nodes=Array.Empty<Node>();ways=Array.Empty<Way>();pads=Array.Empty<Pad>();near=null;}
        // The places where the boulevard meets the ring in the east and in the west.
        internal static void Lay(double ringEast,double ringWest,double z0)
        {
            Forget();RingEast=ringEast;RingWest=ringWest;GateZ=z0;var n=new List<Node>();var w=new List<Way>();var p=new List<Pad>();
            Node At(double x,double z,int gate=-1,double loop=0,double lx=0,double lz=0){var a=new Node{Id=n.Count,X=x,Z=z,Gate=gate,Loop=loop,LoopX=lx,LoopZ=lz};n.Add(a);return a;}
            void Road(string name,Kind kind,Node a,Node b,params double[] bends)
            {
                var way=new Way{Id=w.Count,A=a,B=b,Kind=kind,Name=name};
                switch(kind)
                {
                    case Kind.Highway:way.Lanes=3;way.Lane=3.5;way.Shoulder=2.2;way.Limit=27.8;break;
                    case Kind.Country:way.Lanes=2;way.Lane=3.4;way.Shoulder=1;way.Limit=19.4;break;
                    case Kind.Village:way.Lanes=1;way.Lane=3.2;way.Shoulder=.5;way.Limit=13.9;break;
                    default:way.Lanes=1;way.Lane=3.3;way.Shoulder=.6;way.Limit=8.3;break;
                }
                way.Points=Bent(a,b,bends,out way.Pace);w.Add(way);
            }
            // ---- the east ----
            var east=At(RingEast,GateZ,0);
            var j1=At(3400,40);var j2=At(4170,40);var j3=At(4550,40);var j4=At(4550,-240);
            Road("East",Kind.Country,east,j1,2800,110,420,3080,40,420);
            Road("East",Kind.Country,j1,j2);
            Road("East",Kind.Country,j2,j3);
            // The loop of the northern village, back to the same road.
            Road("Sunny",Kind.Village,j1,j2,3650,300,90,3540,470,90,3590,760,90,3810,800,80,3950,560,110,4170,420,110);
            // To the paddock of the circuit, between its two arms.
            var paddock=At(4790,545,-1,15,4790,578);
            Road("Circuit",Kind.Drive,j3,paddock,4790,40,60);
            Road("Proving",Kind.Village,j3,j4);
            var gate=At(4550,-318,-1,15,4550,-352);Road("Proving",Kind.Drive,j4,gate);
            // The southern village, round the reservoir and back.
            Road("Pine",Kind.Village,j1,j4,3650,-160,100,3880,-170,140,4000,-400,140,3890,-760,120,4240,-640,120,4340,-240,110);
            // ---- the west ----
            var shore=At(RingWest,GateZ,2);
            var land=At(-3900,0);var a1=At(-4860,0);var a2=At(-5262,420);var parking=At(-5040,250,-1,15,-5040,216);var a3=At(-5040,420);
            Road("Bridge",Kind.Highway,shore,land,-1500,110,1300,-2100,-60,1500,-3000,-60,1500,-3500,0,1300);
            Road("Airport",Kind.Country,land,a1);
            // Round the car parks: along the front of the terminal on the far side.
            Road("Airport",Kind.Village,a1,a3,-4860,420,40);
            Road("Airport",Kind.Village,a3,a2);
            Road("Terminal",Kind.Drive,a2,a1,-5262,-420,60,-4860,-420,60);
            Road("Parking",Kind.Drive,a3,parking);
            // Through the gate to the runway where cars are driven.
            var field=At(-5262,640,-1,15,-5262,674);Road("Airfield",Kind.Drive,a2,field);
            nodes=n.ToArray();ways=w.ToArray();
            void Paved(string name,double x0,double x1,double z0,double z1,double round=6)=>p.Add(new Pad{Name=name,X0=x0,X1=x1,Z0=z0,Z1=z1,Round=round});
            Paved("Paddock",4690,4822,538,640);p[p.Count-1].Sloped=true;
            // From there to the main straight, behind the stand.
            Paved("PitWay",4694,4706,630,792,3);p[p.Count-1].Sloped=true;Paved("Entry",4655,4706,778,792,3);p[p.Count-1].Sloped=true;
            Paved("Proving",ProvingX-RefinedDrivingTrack.WideHalfWidth,ProvingX+RefinedDrivingTrack.WideHalfWidth,ProvingZ+RefinedDrivingTrack.WideMinZ,ProvingZ+RefinedDrivingTrack.WideMaxZ,12);
            Paved("Gate",4500,4600,-420,-316);
            Paved("Runway",RunwayX-30,RunwayX+30,-RunwayHalfLength-60,RunwayHalfLength+60,4);
            Paved("FarRunway",FarRunwayX-30,FarRunwayX+30,-RunwayHalfLength-60,RunwayHalfLength+60,4);
            Paved("Taxiway",TaxiX-11.5,TaxiX+11.5,-RunwayHalfLength-30,RunwayHalfLength+30,4);
            foreach(double z in new[]{-1488.0,-760,0,760,1488})Paved("Link",FarRunwayX+20,TaxiX+5,z-12,z+12,4);
            Paved("Apron",TaxiX+5,TerminalX0-1,-640,760,16);
            Paved("Apron",TerminalX0-10,-5242,600,760,16);
            Paved("CarPark",-5236,-4884,40,392,8);Paved("CarPark",-5236,-4884,-392,-40,8);Paved("ParkWay",-5046,-5034,-420,-388,2);
            Paved("Forecourt",TerminalX1-6,-5262-w.Find(r=>r.Name=="Terminal").Half,-330,330,4);p[p.Count-1].Walk=true;
            pads=p.ToArray();Here=true;
            near=new Dictionary<(int,int),List<(int,int)>>();
            // Heights: every road follows the land, evenly, and all of them meet level at a crossing.
            foreach(var a in nodes)a.Y=a.Gate>=0?0:Math.Max(.1,Ground(a.X,a.Z));
            foreach(var way in ways)Rises(way);
            foreach(var way in ways)for(int i=0;i<way.Points.Length;i++)
            {
                var q=way.Points[i];
                for(int u=(int)Math.Floor((q.X-Reach)/Cell);u<=(int)Math.Floor((q.X+Reach)/Cell);u++)for(int v=(int)Math.Floor((q.Z-Reach)/Cell);v<=(int)Math.Floor((q.Z+Reach)/Cell);v++)
                {if(!near.TryGetValue((u,v),out var l))near.Add((u,v),l=new List<(int,int)>());if(i%3==0||i==way.Points.Length-1)l.Add((way.Id,i));}
            }
        }
        // Straights between the corners, each rounded with its radius, as points at even steps.
        private static Point[] Bent(Node a,Node b,double[] bends,out double pace)
        {
            int n=bends.Length/3+2;var c=new double[n,3];c[0,0]=a.X;c[0,1]=a.Z;c[n-1,0]=b.X;c[n-1,1]=b.Z;for(int i=0;i<n-2;i++)for(int k=0;k<3;k++)c[i+1,k]=bends[i*3+k];
            var pieces=new List<(double X,double Z,double Dx,double Dz,double Length,double Bend)>();double x=c[0,0],z=c[0,1],all=0;
            for(int i=1;i<n;i++)
            {
                double dx=c[i,0]-c[i-1,0],dz=c[i,1]-c[i-1,1],l=Math.Sqrt(dx*dx+dz*dz);dx/=l;dz/=l;double turn=0,cut=0;
                if(i<n-1){double ex=c[i+1,0]-c[i,0],ez=c[i+1,1]-c[i,1],m=Math.Sqrt(ex*ex+ez*ez);ex/=m;ez/=m;turn=Math.Atan2(dx*ez-dz*ex,dx*ex+dz*ez);cut=c[i,2]*Math.Tan(Math.Abs(turn)*.5);}
                double run=(c[i,0]-x)*dx+(c[i,1]-z)*dz-cut;if(run<-1e-6)throw new InvalidOperationException(FormattableString.Invariant($"Bends of a road overlap at {c[i,0]:F0} {c[i,1]:F0}"));
                pieces.Add((x,z,dx,dz,run,0));all+=run;x+=dx*run;z+=dz*run;if(i==n-1||Math.Abs(turn)<1e-9)continue;
                double bend=Math.Sign(turn)/c[i,2],arc=c[i,2]*Math.Abs(turn);pieces.Add((x,z,dx,dz,arc,bend));all+=arc;double q=Math.Cos(turn),s=Math.Sin(turn);x=c[i,0]+(dx*q-dz*s)*cut;z=c[i,1]+(dx*s+dz*q)*cut;
            }
            int count=Math.Max(4,(int)Math.Round(all/Step));pace=all/count;var points=new Point[count+1];int at=0;double from=0;
            for(int i=0;i<=count;i++)
            {
                double s=Math.Min(all,i*pace);while(at+1<pieces.Count&&s>from+pieces[at].Length)from+=pieces[at++].Length;var p=pieces[at];double t=s-from;
                if(p.Bend==0){points[i]=new Point{X=p.X+p.Dx*t,Z=p.Z+p.Dz*t,Dx=p.Dx,Dz=p.Dz};continue;}
                // The middle of the bend lies to the left for a positive one.
                double a_=t*p.Bend,co=Math.Cos(a_),si=Math.Sin(a_),wx=p.Dx*co-p.Dz*si,wz=p.Dx*si+p.Dz*co,cx=p.X-p.Dz/p.Bend,cz=p.Z+p.Dx/p.Bend;points[i]=new Point{X=cx+wz/p.Bend,Z=cz-wx/p.Bend,Dx=wx,Dz=wz};
            }
            return points;
        }
        // The deck rises to the ships' passage between the two tall towers.
        public const double SpanX=-2550,SpanHigh=36,SpanHalf=230;
        private static void Rises(Way way)
        {
            var p=way.Points;int n=p.Length;var y=new double[n];double level=Math.Min(34,way.Length*.2);int hold=Math.Max(2,(int)(level/way.Pace));double steep=way.Kind==Kind.Highway?.034:.055;
            way.BridgeFrom=way.BridgeTo=0;
            if(way.Name=="Bridge")
            {
                for(int i=0;i<n;i++){double s=i*way.Pace;if(way.BridgeFrom==0&&p[i].X<ShoreX(p[i].Z)+40)way.BridgeFrom=s;if(p[i].X>IslandX+IslandHalfX-70)way.BridgeTo=s;}
                double a=way.BridgeFrom,b=way.BridgeTo,m=0;for(int i=0;i<n;i++)if(p[i].X>SpanX)m=i*way.Pace;
                // Up and down at an even slope with long round crests.
                for(int i=0;i<n;i++){double s=i*way.Pace,up=Smooth((s-a)/(m-SpanHalf-a)),down=Smooth((b-s)/(b-m-SpanHalf));double high=s<m?up:down;y[i]=s<a?Math.Max(0,Ground(p[i].X,p[i].Z)-.14)*Smooth((s-60)/80):way.B.Y+(SpanHigh-way.B.Y)*high;if(s<a)y[i]*=Smooth((a-s)/120);}
            }
            else if(way.Name=="East"&&way.A.Gate>=0)
            {
                // Keep the Eastern mountain tunnel road smooth along the valley floor while the 75m mountain rises above it.
                for(int i=0;i<n;i++)y[i]=Low+.6*Smooth((i*way.Pace-120)/200)*Smooth((way.Length-i*way.Pace-80)/180);
            }
            else for(int i=0;i<n;i++)y[i]=Ground(p[i].X,p[i].Z);
            if(way.Name!="Bridge")
            {
                // Level at both ends, then over to the height of the land.
                for(int i=0;i<n;i++){double s=i*way.Pace,run=Math.Min(130,way.Length*.35);y[i]=way.A.Y+(y[i]-way.A.Y)*Smooth((s-(way.A.Gate>=0?Rim+8:0)-level)/run);y[i]=way.B.Y+(y[i]-way.B.Y)*Smooth((way.Length-s-level)/run);}
                double most=steep*way.Pace;for(int i=hold+1;i<n-hold-1;i++)y[i]=Math.Max(y[i-1]-most,Math.Min(y[i-1]+most,y[i]));for(int i=n-hold-2;i>hold;i--)y[i]=Math.Max(y[i+1]-most,Math.Min(y[i+1]+most,y[i]));
            }
            for(int pass=0;pass<120;pass++){var q=(double[])y.Clone();double Q(int i)=>i<0?way.A.Y:i>=n?way.B.Y:q[i];for(int i=0;i<n;i++)y[i]=(Q(i-2)+2*Q(i-1)+2*Q(i)+2*Q(i+1)+Q(i+2))/8;}
            for(int i=0;i<n;i++){double s=i*way.Pace;y[i]=way.A.Y+(y[i]-way.A.Y)*Smooth((way.A.Gate>=0?s-Rim-8:s)/level);p[i].Y=way.B.Y+(y[i]-way.B.Y)*Smooth((way.Length-s)/level);}
        }

        // ---- the bare land ----

        // Where the sea begins, and metres to the shore of the island, negative on it.
        public static double ShoreX(double z)=>-1290+90*Math.Sin(z/470+.8)+42*Math.Sin(z/190)+18*Math.Sin(z/88);
        public const double RiverHalfWidth=35,RiverLevel=-1.1;
        // A slow north-south watercourse bows east to meet the reservoir.
        public static double RiverX(double z)=>3100+65*Math.Sin(z/620+.35)+25*Math.Sin(z/185-.2)+600*Math.Exp(-Math.Pow((z+300)/350,2));
        public static double RiverDistance(double x,double z)
        {
            double slope=(RiverX(z+.5)-RiverX(z-.5));
            return Math.Abs(x-RiverX(z))/Math.Sqrt(1+slope*slope);
        }
        public static double IslandEdge(double x,double z)
        {double qx=Math.Abs(x-IslandX)-IslandHalfX+IslandRound,qz=Math.Abs(z)-IslandHalfZ+IslandRound;double a=Math.Max(qx,0),b=Math.Max(qz,0);return Math.Sqrt(a*a+b*b)+Math.Min(0,Math.Max(qx,qz))-IslandRound;}
        // How much of the mountains round the city stays there: none on the side of the countryside, and none where the way to the bridge begins.
        internal static double Wooded(double x,double z)
        {
            if(x>2300)return 1-Smooth((x-2300)/350)*(1-Smooth((Math.Abs(z)-1250)/500));
            if(x<-760)return Math.Max(Smooth((Math.Abs(z-110)-330)/260)*Smooth((x-ShoreX(z)-10)/360),0);
            return 1;
        }
        private static double Hollow(double d,double from,double to)=>Smooth((d-from)/(to-from));
        // The land without roads, without anything built. In the south and the north of the city it is what the city says.
        public static double Ground(double x,double z)
        {
            if(x<SpatialCity.EdgeMinX-300)
            {
                // The shelf falls slowly from the shore; the island rises out of it and is level.
                double shore=x-ShoreX(z);if(shore>0)return SpatialCityScenery.Hill(x,z);double main=Math.Max(-9,Low+.14+shore*.06),isle=IslandEdge(x,z),up=isle<-62?Low:isle<0?-2.6+(Low+2.6)*Smooth(-isle/62):Math.Max(-9,-2.6-isle*.06);
                return Math.Max(main,up);
            }
            double seam=SpatialCity.EdgeMaxX+590;
            // Massive forested Eastern Mountain Range stretching long north-south, separating Seoul from the countryside villages (pierced by the 440m East tunnel).
            double mtDx=Math.Abs(x-2940);
            double mountain=0;
            if(mtDx<380)
            {
                double across=Smooth(1-mtDx/380.0);
                // Undulating multi-peak ridge running far north and south across the entire horizon.
                double ridge=.82+.22*Math.Sin(z*.0048+.5)+.14*Math.Cos(x*.015-z*.009)+.08*Math.Sin(z*.023+x*.014);
                double flank=Smooth(Math.Min(1,(Math.Abs(z-40)+180)/420.0));
                mountain=(84+22*flank)*across*across*ridge*Smooth((1600-Math.Abs(z))/400);
            }
            if(x<=seam)return SpatialCityScenery.Hill(x,z)+mountain;
            double open=Smooth((x-seam)/320),y=5.5*Math.Sin(x/205+.3)*Math.Cos(z/240+.4)+3.2*Math.Sin((x+z)/150+1)+2;
            // Level where something large stands; low round the reservoir; hills all round.
            double cx=Math.Max(0,Math.Abs(x-CircuitX)-CircuitHalfX),cz=z<CircuitZ?Math.Max(0,CircuitZ-CircuitSouth-z):Math.Max(0,z-CircuitZ-CircuitNorth),off=Math.Sqrt(cx*cx+cz*cz);y*=Hollow(off,20,260);
            if(off<CircuitFade){ToCircuit(x,z,out double lx,out double lz);y+=Circuit.Hills(lx,lz,out _,out _)*(1-Smooth(off/CircuitFade));}
            double px=Math.Max(0,Math.Abs(x-ProvingX)-RefinedDrivingTrack.WideHalfWidth),pz=Math.Max(0,Math.Max(ProvingZ+RefinedDrivingTrack.WideMinZ-z,z-ProvingZ-RefinedDrivingTrack.WideMaxZ));y*=Hollow(Math.Sqrt(px*px+pz*pz),14,200);
            double d=Math.Sqrt((x-PondX)*(x-PondX)+(z-PondZ)*(z-PondZ));y=y*Hollow(d,PondR+20,PondR+170)-3.6*(1-Smooth((d-PondR+22)/34));
            double river=1-Smooth((RiverDistance(x,z)-18)/64);y-=5.2*river;
            double far=Math.Max(Smooth((Math.Abs(z+60)-1330)/560),Smooth((x-5470)/330)),wave=.72+.2*Math.Sin(x*.0083+z*.0051+1)+.12*Math.Sin(x*.021-z*.0157)+.06*Math.Sin(z*.043+x*.031);
            // The hills behind the circuit begin where its own ground ends.
            if(z>0)far*=Hollow(off,20,200);
            y=Low+y*open*(1-far)+135*far*wave+mountain;return open>=1?y:SpatialCityScenery.Hill(x,z)*(1-open)+y*open+mountain*(1-open);
        }
        private const double Low=.1;

        // ---- the roads ----

        // Beyond this line everything belongs to the land outside. The city keeps the ring and the houses round it.
        public static bool Beyond(double x,double z)=>Here&&(x>RingEast+Rim||x<RingWest-Rim);
        // Close outside of the ring, where one of the roads leaves it.
        public static bool AtGate(double x,double z)=>Here&&Math.Abs(z-GateZ)<50&&(x>RingEast-2&&x<RingEast+Rim+2||x<RingWest+2&&x>RingWest-Rim-2);
        // Within so many metres of one of the roads or of what is paved, from the ring on.
        public static bool NearRoad(double x,double z,double room)=>Here&&(x>RingEast+2||x<RingWest-2)&&Edge(x,z,out _,out _)<room;
        // May one drive there? Between the ring and the open land only the road itself, and nowhere in the sea.
        public static bool Open(double x,double z,double room=0)
        {
            if(!Here||x<West+20||x>East-20||z<South+20||z>North-20)return false;
            double pondX=x-PondX,pondZ=z-PondZ;
            if((RiverDistance(x,z)<RiverHalfWidth||pondX*pondX+pondZ*pondZ<PondR*PondR)&&Edge(x,z,out _,out _)>0)return false;
            if(x>RingEast-20&&x<3050||x<RingWest+20&&x>-1210)return Math.Abs(z-GateZ)<90;
            return x>=3050||x<=-1210&&Rise(x,z)>Sea-1.1;
        }
        private static bool Slot(Way w,int best,double x,double z,out double s,out double left,out double y,out double tx,out double tz,out double rise)
        {
            s=left=y=tx=tz=rise=0;var p=w.Points;int lo=Math.Max(0,best-3),hi=Math.Min(p.Length-2,best+2);double far=1e18;
            for(int i=lo;i<=hi;i++)
            {
                var a=p[i];var b=p[i+1];double f0=(x-a.X)*a.Dx+(z-a.Z)*a.Dz,f1=(x-b.X)*b.Dx+(z-b.Z)*b.Dz;if(f0<0&&i>0||f1>0&&i<p.Length-2)continue;
                double k=f0<=0?0:f1>=0?1:f0/(f0-f1),qx=x-a.X-(b.X-a.X)*k,qz=z-a.Z-(b.Z-a.Z)*k,d=qx*qx+qz*qz;if(d>=far)continue;
                far=d;s=(i+k)*w.Pace;y=a.Y+(b.Y-a.Y)*k;rise=(b.Y-a.Y)/w.Pace;tx=a.Dx+(b.Dx-a.Dx)*k;tz=a.Dz+(b.Dz-a.Dz)*k;double l=Math.Sqrt(tx*tx+tz*tz);tx/=l;tz/=l;left=(tx*qz-tz*qx)<0?-Math.Sqrt(d):Math.Sqrt(d);
            }
            return far<1e17;
        }
        // The nearest road: which, metres along it and to the left of its middle. False when none is within reach.
        public static bool Find(double x,double z,out Way way,out double s,out double left)
        {
            way=null;s=left=0;if(!Here||!near.TryGetValue(((int)Math.Floor(x/Cell),(int)Math.Floor(z/Cell)),out var list))return false;double least=double.PositiveInfinity;
            for(int k=0;k<list.Count;)
            {
                int id=list[k].Way,best=-1;double far=Reach*Reach;for(;k<list.Count&&list[k].Way==id;k++){var q=ways[id].Points[list[k].At];double d=(x-q.X)*(x-q.X)+(z-q.Z)*(z-q.Z);if(d<far){far=d;best=list[k].At;}}
                if(best<0||!Slot(ways[id],best,x,z,out double s_,out double l_,out _,out _,out _,out _))continue;double e=Math.Abs(l_)-ways[id].Half;if(e>=least)continue;least=e;way=ways[id];s=s_;left=l_;
            }
            return way!=null;
        }
        public static void At(Way w,double s,double left,out double x,out double z,out double y,out double tx,out double tz)
        {
            var p=w.Points;double k=Math.Max(0,Math.Min(p.Length-1.0001,s/w.Pace));int i=(int)k;k-=i;var a=p[i];var b=p[i+1];tx=a.Dx+(b.Dx-a.Dx)*k;tz=a.Dz+(b.Dz-a.Dz)*k;double l=Math.Sqrt(tx*tx+tz*tz);tx/=l;tz/=l;
            x=a.X+(b.X-a.X)*k-tz*left;z=a.Z+(b.Z-a.Z)*k+tx*left;y=a.Y+(b.Y-a.Y)*k;
        }
        // Two edges that meet are joined by a round corner; both positive on the land.
        private static void Join(ref double a,ref double ax,ref double az,double b,double bx,double bz,double r)
        {
            if(a<r&&b<r&&(a>0||b>0||a>-r&&b>-r)&&Math.Abs(ax*bx+az*bz)<.8){double p=r-a,q=r-b,l=Math.Sqrt(p*p+q*q),at=r-l;if(at<Math.Min(a,b)){ax=(p*ax+q*bx)/l;az=(p*az+q*bz)/l;a=at;return;}}
            if(b<a){a=b;ax=bx;az=bz;}
        }
        private static double Of(Pad p,double x,double z,out double gx,out double gz)
        {
            double px=x-(p.X0+p.X1)*.5,pz=z-(p.Z0+p.Z1)*.5,r=p.Round,qx=Math.Abs(px)-(p.X1-p.X0)*.5+r,qz=Math.Abs(pz)-(p.Z1-p.Z0)*.5+r,sx=px<0?-1:1,sz=pz<0?-1:1;
            if(qx>0&&qz>0){double l=Math.Sqrt(qx*qx+qz*qz);gx=sx*qx/l;gz=sz*qz/l;return l-r;}if(qx>qz){gx=sx;gz=0;return qx-r;}gx=0;gz=sz;return qz-r;
        }
        // Metres to the edge of what is paved, negative on it, with the way in which that grows.
        public static double Edge(double x,double z,out double gx,out double gz)=>Edge(x,z,false,out gx,out gz);
        // Where cars drive only: the paving before the terminal belongs to those on foot.
        public static double Kerb(double x,double z,out double gx,out double gz)=>Edge(x,z,true,out gx,out gz);
        private static double Edge(double x,double z,bool cars,out double gx,out double gz)
        {
            double best=Reach;gx=1;gz=0;if(!Here)return best;
            if(near.TryGetValue(((int)Math.Floor(x/Cell),(int)Math.Floor(z/Cell)),out var list))for(int k=0;k<list.Count;)
            {
                int id=list[k].Way,at=-1;double far=Reach*Reach;for(;k<list.Count&&list[k].Way==id;k++){var q=ways[id].Points[list[k].At];double d=(x-q.X)*(x-q.X)+(z-q.Z)*(z-q.Z);if(d<far){far=d;at=list[k].At;}}
                if(at<0||!Slot(ways[id],at,x,z,out double s,out double left,out _,out double tx,out double tz,out _))continue;var w=ways[id];
                // Beyond the end of a road there is no more of it.
                double e=Math.Abs(left)-w.Half,side=left<0?-1:1,nx=-tz*side,nz=tx*side;
                if(s<=0||s>=w.Length){var q=w.Points[s<=0?0:w.Points.Length-1];double on=(x-q.X)*q.Dx+(z-q.Z)*q.Dz,off=(x-q.X)*-q.Dz+(z-q.Z)*q.Dx;e=Math.Max(Math.Abs(off)-w.Half,Math.Abs(on));if(Math.Abs(on)>Math.Abs(off)-w.Half){nx=q.Dx*Math.Sign(on);nz=q.Dz*Math.Sign(on);}else{nx=-q.Dz*Math.Sign(off);nz=q.Dx*Math.Sign(off);}}
                Join(ref best,ref gx,ref gz,e,nx,nz,Fillet);
            }
            foreach(var p in pads)
            {
                if(cars&&p.Walk||x<p.X0-Reach||x>p.X1+Reach||z<p.Z0-Reach||z>p.Z1+Reach)continue;double e=Of(p,x,z,out double nx,out double nz);Join(ref best,ref gx,ref gz,e,nx,nz,8);
            }
            return best;
        }
        // The ground as it is: the land, drawn to the height of the roads near them, and the shape of what is built on it.
        public static double Rise(double x,double z)
        {
            double y=Ground(x,z);if(x<RingEast+110&&x>RingWest-110)y=Math.Max(y,SpatialCityScenery.Base);double sum=0,high=0,least=1e9;
            if(near.TryGetValue(((int)Math.Floor(x/Cell),(int)Math.Floor(z/Cell)),out var list))for(int k=0;k<list.Count;)
            {
                int id=list[k].Way,at=-1;double far=Reach*Reach;for(;k<list.Count&&list[k].Way==id;k++){var q=ways[id].Points[list[k].At];double d=(x-q.X)*(x-q.X)+(z-q.Z)*(z-q.Z);if(d<far){far=d;at=list[k].At;}}
                if(at<0||!Slot(ways[id],at,x,z,out double s,out double left,out double road,out _,out _,out _))continue;var w=ways[id];double e=Math.Max(0,Math.Sqrt(Math.Max(0,left*left))-w.Half);
                // From the deck of the bridge it goes straight down.
                if(w.OnBridge(s)&&e>.8)continue;
                if(e>42)continue;double share=1/(e*e+.004)*Smooth((42-e)/22);sum+=share;high+=share*road;least=Math.Min(least,e);
            }
            if(sum>0)y+=(high/sum-y)*(1-Smooth((least-Verge)/Blend));
            foreach(var p in pads)
            {
                if(x<p.X0-Blend||x>p.X1+Blend||z<p.Z0-Blend||z>p.Z1+Blend||p.Sloped)continue;double e=Of(p,x,z,out _,out _);y+=(PadY-y)*(1-Smooth((e-1)/(Blend-2)));
            }
            return y;
        }

        // ---- what carries the wheels ----

        private static SpatialTerrain ramps;
        private static SpatialTerrain Ramps=>ramps??=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea).Terrain;
        // The kerbs of the city run out along the first metres.
        private static double Kerbed(double x)=>1-Smooth((Math.Max(x-RingEast,RingWest-x)-Rim)/6);
        private static double Top(double x,double z)
        {
            double y=Rise(x,z),k=Kerbed(x);if(k<=0)return y;double t=.5+Edge(x,z,out _,out _)/SpatialCity.CurbWidth;return y+(SpatialCity.CurbHeight*Smooth(t)-y)*k;
        }
        public static double Height(double x,double z,out double dx,out double dz)
        {
            dx=dz=0;
            // Level ground is by far the most of what is driven on.
            if(Level(x,z,.5,out double y))return y;
            if(OnProving(x,z)){double h=Ramps.Height(x-ProvingX,z-ProvingZ,out dx,out dz);return PadY+h;}
            const double e=.05;
            if(Find(x,z,out var w,out double s,out double left)&&Math.Abs(left)<w.Half-.1&&Kerbed(x)<=0&&s>40&&s<w.Length-40)
            {
                At(w,s,0,out _,out _,out y,out double tx,out double tz);At(w,s+1,0,out _,out _,out double y1,out _,out _);At(w,s-1,0,out _,out _,out double y0,out _,out _);double rise=(y1-y0)*.5;dx=tx*rise;dz=tz*rise;return y;
            }
            y=Top(x,z);dx=(Top(x+e,z)-Top(x-e,z))/(2*e);dz=(Top(x,z+e)-Top(x,z-e))/(2*e);
            if(OnCircuit(x,z)){ToCircuit(x,z,out double lx,out double lz);double kerb=Circuit.Height(lx,lz,out double ax,out double az)-Circuit.Hills(lx,lz,out double bx,out double bz);if(kerb!=0){y+=kerb;dx-=ax-bx;dz-=az-bz;}}
            return y;
        }
        // The island and everything paved on level ground lie this high.
        public const double PadY=Low;
        // Level all round that place, without anything that rises or falls: on the island and on the proving ground.
        public static bool Level(double x,double z,double reach,out double y)
        {
            y=PadY;
            // All of the island is as high as its roads, but for the first metres of the way down from the bridge.
            if(x<IslandX+IslandHalfX)return IslandEdge(x,z)<-90-reach&&(x<-3990-reach||Math.Abs(z)>70+reach);
            if(!OnProving(x-reach-1,z-reach-1)||!OnProving(x+reach+1,z+reach+1))return false;double lx=x-ProvingX,lz=z-ProvingZ;return !(Math.Abs(lx)<40+reach&&lz>30-reach&&lz<90+reach);
        }
        public static float Grip(double x,double z)
        {
            if(Edge(x,z,out _,out _)<.15)return 1;if(OnCircuit(x,z)){ToCircuit(x,z,out double lx,out double lz);return Circuit.Grip(lx,lz);}
            return SpatialTerrain.GrassGrip+.05f;
        }
    }
}
