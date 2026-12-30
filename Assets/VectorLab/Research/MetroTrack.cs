using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace VectorLab.Research
{
    // The edge of a platform where the trains of one line in one direction call. Its own numbers are those of a platform with
    // the track before it: x along the way of the trains, z towards the track. The other side of an island is the same thing
    // turned round, never a mirror picture, so that the doors open to the right everywhere.
    public sealed class MetroCall
    {
        public SpatialCityVenues.Site Site;public MetroTrack Track;
        // The number of the station, the storey, which edge of it, and which stop of its track it is.
        public int Station,Level,Index,Id,Way;public bool Back;
        public float W=>Site.PlatformWide;public float D=>Site.HallDeep;public float Edge=>D-MetroLine.Edge;
        public Vector3 Right=>Back?Site.Right*-1:Site.Right;public Vector3 Into=>Back?Site.Into*-1:Site.Into;
        public float Y=>Site.LevelY(Level);
        public Vector3 At(float x,float z,float y=0)=>Back?Site.At(W-x,Edge-z,Y+y):Site.At(x,z,Y+y);
        public Vector3 Middle=>At(W*.5f,D-MetroLine.Edge*.5f);
        // Between its own numbers and those of the room; the same way there and back.
        public void Turn(double x,double z,out double a,out double b){if(Back){a=W-x;b=Edge-z;}else{a=x;b=z;}}
        public double Turn(double heading)=>Back?Math.IEEERemainder(heading+Math.PI,2*Math.PI):heading;
        public int Next=>Track.Calls[(Index+1)%Track.Calls.Length].Station;
        public double Since(double time)=>Track.Since(Index,time);
        // The board with the stops before and after, and the one that says where it goes.
        public int Slot=>MetroLine.Slot(Track.Line,Way,Station);
    }
    // One direction of one line of the underground: a ring of track from stop to stop with bends and dips, and the times at which
    // its trains run on it. Everything follows from the time alone, so whoever looks sees the same train in the same place.
    // The two directions of a line lie side by side, on either side of one middle line, as far apart as an island is wide.
    public sealed class MetroTrack
    {
        public readonly struct Pose
        {
            public readonly Vector3 At,Way;public Pose(Vector3 at,Vector3 way){At=at;Way=way;}
            // To the side away from the platform, and up.
            public Vector3 Side=>new Vector3(-Way.z,0,Way.x).normalized;
            public Vector3 Up=>Vector3.Cross(Side,Way);
            public Vector3 Point(Vector3 local)=>At+Way*local.x+Up*local.y+Side*local.z;
        }
        // The straight piece on either side of the middle of a platform, of which the station itself takes the first part, and how
        // tight the bends may be.
        public const float Hall=MetroLine.Tunnel+MetroLine.Platform*.5f,Straight=Hall+9,Tight=53;
        public const double Pull=1.15;public readonly double Fast;
        // The roof of a tunnel over the floor of the cars, and how much lower another one has to lie that passes below it.
        public const float Roof=3.1f,Under=4.28f,Wide=5.2f;
        private const float Grain=1;
        private static MetroTrack[] all;private static SpatialCityVenues.Site[] of;
        // Every direction of every line, the first line first; none when a town has no stops. The first is the one that was always there.
        public static MetroTrack[] All{get{lock(TownLock.Key()){var sites=SpatialCityVenues.All;if(of!=sites){all=Make(sites);of=sites;}return all;}}}
        public static MetroTrack Current{get{var a=All;return a.Length>0?a[0]:null;}}
        // The edges at which one can get on in a station, by storeys.
        public static List<MetroCall> At(SpatialCityVenues.Site site){var list=new List<MetroCall>();foreach(var t in All)foreach(var c in t.Calls)if(c.Site==site)list.Add(c);list.Sort((a,b)=>a.Level!=b.Level?a.Level-b.Level:a.Back.CompareTo(b.Back));return list;}
        // Trains are counted through all lines.
        public static MetroTrack OfTrain(int number){foreach(var t in All)if(number>=t.First&&number<t.First+t.Trains)return t;return null;}

        public readonly SpatialCityVenues.Site[] Stops;public readonly MetroCall[] Calls;
        // Which line, which way round, and the number of its first train.
        public readonly int Line,Way;public int First { get; private set; }
        // Where the middle of each platform lies along the track, and the length of the whole ring.
        public readonly double[] Mark;public readonly double Length;
        // Seconds for each way to the next stop; when the first train stands at each stop; the ring; the number of trains and the time between two.
        public readonly double[] Run,Due;public readonly double Loop,Round;public readonly int Trains;
        private readonly double phase;
        private readonly List<Vector3> points=new List<Vector3>();
        private readonly double grain;

        // ---- Where they lie ----

        private struct Dot{public double X,Z,Way;}
        // One way from a stop to the next: along the middle between both tracks, and how deep it dips.
        private sealed class Leg
        {
            public Vector3 From,To;public double H0,H1;public float[] Y0=new float[2],Y1=new float[2];public int A,B;public List<Dot>[] Ways=new List<Dot>[4];public double[] Long=new double[4];
            public int Pick;public float Dip;
        }
        private static Vector3 Heart(SpatialCityVenues.Site s)=>s.At(s.PlatformWide*.5f,(s.HallDeep-MetroLine.Edge)*.5f,0);
        private static MetroTrack[] Make(SpatialCityVenues.Site[] sites)
        {
            var stops=new Dictionary<int,SpatialCityVenues.Site>();foreach(var s in sites)if(s.Sort==SpatialCityVenues.Sort.Metro)stops[s.Number]=s;if(stops.Count<MetroLine.Here)return Array.Empty<MetroTrack>();
            var lines=MetroLine.Routes;var legs=new List<Leg>();var first=new int[lines.Length];var counts=new int[lines.Length];
            for(int l=0;l<lines.Length;l++)
            {
                first[l]=legs.Count;var line=lines[l];bool linear=MetroLine.Linear(l);int count=linear?line.Length-1:line.Length;counts[l]=count;
                for(int i=0;i<count;i++)
                {
                    var a=line[i];var b=line[(i+1)%line.Length];var s=stops[a.Stop];var e=stops[b.Stop];var w=a.Turned?s.Right*-1:s.Right;var v=b.Turned?e.Right*-1:e.Right;
                    var leg=new Leg{From=Heart(s)+w*Straight,To=Heart(e)-v*Straight,H0=Math.Atan2(w.z,w.x),H1=Math.Atan2(v.z,v.x),A=a.Stop,B=b.Stop};
                    for(int way=0;way<2;way++){leg.Y0[way]=s.At(0,0,s.LevelY(MetroLine.LevelOf(a.Stop,l,a.Turned!=(way==1)))).y;leg.Y1[way]=e.At(0,0,e.LevelY(MetroLine.LevelOf(b.Stop,l,b.Turned!=(way==1)))).y;}
                    float r=Tight+s.HallDeep*.5f;for(int k=0;k<4;k++){leg.Ways[k]=Bend(leg.From,w,leg.To,v,k,r,out leg.Long[k]);}legs.Add(leg);
                }
            }
            Settle(legs,stops);
            var list=new List<MetroTrack>();int trains=0,calls=0;
            for(int l=0;l<lines.Length;l++)
            {
                var own=legs.GetRange(first[l],counts[l]);
                if(MetroLine.Linear(l)){var t=new MetroTrack(l,0,lines[l],stops,own,true){First=trains};trains+=t.Trains;foreach(var c in t.Calls)c.Id=calls++;list.Add(t);}
                else for(int way=0;way<2;way++){var t=new MetroTrack(l,way,lines[l],stops,own,false){First=trains};trains+=t.Trains;foreach(var c in t.Calls)c.Id=calls++;list.Add(t);}
            }
            return list.ToArray();
        }
        // How deep a track lies on its way: level near the stations, then down below the cellars and up again; on a long way it is down as soon as on a short one.
        private const double Slope=700;
        private static float Deep(Leg g,int way,double run,double l,float dip)
        {
            double s=Math.Min(1,Math.Max(0,Math.Min(run,l-run)-26)/Math.Min(Slope,(l-52)*.42)),u=Math.Max(0,Math.Min(1,(run-26)/(l-52)));s=s*s*(3-2*s);u=u*u*(3-2*u);return (float)(g.Y0[way]+(g.Y1[way]-g.Y0[way])*u-dip*s);
        }
        private static Vector3 Beside(in Dot d,double off)=>new Vector3((float)(d.X-Math.Sin(d.Way)*off),0,(float)(d.Z+Math.Cos(d.Way)*off));
        // Which bends and which dip each way takes so that no two tunnels touch and none runs through a station.
        private static void Settle(List<Leg> legs,Dictionary<int,SpatialCityVenues.Site> stops)
        {
            float half=0;foreach(var s in stops.Values)half=s.HallDeep*.5f;int n=legs.Count;var wishes=new List<(int Way,float Dip,double Cost)>[n];
            for(int i=0;i<n;i++)
            {
                var list=wishes[i]=new List<(int,float,double)>();for(int k=0;k<4;k++)if(legs[i].Ways[k]!=null){double l=legs[i].Long[k];for(float dip=0;dip<=Math.Min(34,(l-52)*.42*.078/1.5);dip+=1.5f)if(Steep(i,k,dip)<.082&&Clear(i,k,dip))list.Add((k,dip,l+dip*3+(dip<6?(6-dip)*8:0)));}
                list.Sort((a,b)=>a.Cost.CompareTo(b.Cost));
            }
            // The inner one of two tracks has less way for the same depth.
            double Steep(int i,int k,float dip)
            {
                var g=legs[i];var ps=g.Ways[k];double most=0;foreach(int way in new[]{0,1})for(int q=8;q<ps.Count;q+=8){double l=g.Long[k],n_=ps.Count-1,flat=(Beside(ps[q],way==0?half:-half)-Beside(ps[q-8],way==0?half:-half)).magnitude;most=Math.Max(most,Math.Abs(Deep(g,way,l*q/n_,l,dip)-Deep(g,way,l*(q-8)/n_,l,dip))/flat);}
                return most;
            }
            // Below every platform that is not its own.
            bool Clear(int i,int k,float dip)
            {
                var g=legs[i];double run=0;var ps=g.Ways[k];for(int q=0;q<ps.Count;q+=2)
                {
                    run=g.Long[k]*q/(ps.Count-1);foreach(int way in new[]{0,1})
                    {
                        var p=Beside(ps[q],way==0?half:-half);float y=Deep(g,way,run,g.Long[k],dip);foreach(var e in stops)
                        {
                            var s=e.Value;if(e.Key==g.A&&run<60||e.Key==g.B&&g.Long[k]-run<60)continue;var c=s.Corner;float dx=p.x-c.x,dz=p.z-c.z,a=dx*s.Right.x+dz*s.Right.z,b=dx*s.Into.x+dz*s.Into.z;const float room=3.2f;
                            if(a>-MetroLine.Tunnel-room&&a<s.PlatformWide+MetroLine.Tunnel+room&&b>-MetroLine.Edge-room&&b<s.HallDeep+room&&y+Roof+.3f>s.LevelY(s.Halls.Length-1)-MetroLine.Track)return false;
                        }
                    }
                }
                return true;
            }
            // Where two ways come close to one another, whatever their depth.
            var near=new Dictionary<(int,int,int,int),List<(int,int,int,int)>>();
            List<(int,int,int,int)> Near(int i,int ki,int j,int kj)
            {
                if(near.TryGetValue((i,ki,j,kj),out var list))return list;list=new List<(int,int,int,int)>();near.Add((i,ki,j,kj),list);var cells=new Dictionary<(int,int),List<(int Q,int Way,Vector3 P)>>();var a=legs[i].Ways[ki];var b=legs[j].Ways[kj];const float cell=6;
                for(int q=0;q<a.Count;q+=2)for(int way=0;way<2;way++){var p=Beside(a[q],way==0?half:-half);var c=((int)Math.Floor(p.x/cell),(int)Math.Floor(p.z/cell));if(!cells.TryGetValue(c,out var l))cells.Add(c,l=new List<(int,int,Vector3)>());l.Add((q,way,p));}
                for(int q=0;q<b.Count;q+=2)for(int way=0;way<2;way++){var p=Beside(b[q],way==0?half:-half);int x=(int)Math.Floor(p.x/cell),z=(int)Math.Floor(p.z/cell);for(int u=-1;u<=1;u++)for(int v=-1;v<=1;v++)if(cells.TryGetValue((x+u,z+v),out var l))foreach(var o in l)if((o.P-p).sqrMagnitude<(Wide+.8f)*(Wide+.8f))list.Add((o.Q,o.Way,q,way));}
                return list;
            }
            bool Fits(int i,(int Way,float Dip,double Cost) a,int j,(int Way,float Dip,double Cost) b)
            {
                var g=legs[i];var h=legs[j];double lg=g.Long[a.Way],lh=h.Long[b.Way];int ng=g.Ways[a.Way].Count-1,nh=h.Ways[b.Way].Count-1;foreach(var (q,w,r,v) in Near(i,a.Way,j,b.Way))if(Math.Abs(Deep(g,w,lg*q/ng,lg,a.Dip)-Deep(h,v,lh*r/nh,lh,b.Dip))<Under)return false;return true;
            }
            // Whoever has the fewest ways left chooses first, and takes from the others what no longer fits.
            var chosen=new int[n];var left=new List<int>[n];for(int i=0;i<n;i++){chosen[i]=-1;left[i]=new List<int>();for(int c=0;c<wishes[i].Count;c++)left[i].Add(c);}int tries=0;
            bool Try(int done)
            {
                if(done==n)return true;int i=-1;for(int k=0;k<n;k++)if(chosen[k]<0&&(i<0||left[k].Count<left[i].Count))i=k;var kept=(List<int>[])left.Clone();
                foreach(int c in kept[i])
                {
                    if(tries++>20000)return false;chosen[i]=c;bool ok=true;for(int j=0;j<n&&ok;j++){if(chosen[j]>=0)continue;var mine=wishes[i][c];left[j]=kept[j].FindAll(o=>Fits(i,mine,j,wishes[j][o]));ok=left[j].Count>0;}
                    if(ok&&Try(done+1))return true;chosen[i]=-1;for(int j=0;j<n;j++)left[j]=kept[j];
                }
                return false;
            }
            if(!Try(0)){string text="";for(int i=0;i<n;i++)text+=" "+legs[i].A+"-"+legs[i].B+":"+wishes[i].Count;for(int i=0;i<n;i++)for(int j=0;j<i;j++){int can=0;foreach(var a in wishes[j])foreach(var b in wishes[i])if(Fits(j,a,i,b))can++;if(can*4<wishes[i].Count*wishes[j].Count)text+=" | "+legs[j].A+"-"+legs[j].B+" with "+legs[i].A+"-"+legs[i].B+" "+can;}throw new InvalidOperationException("The tunnels of the underground have no room beside each other after "+tries+" tries:"+text);}
            for(int i=0;i<n;i++){legs[i].Pick=wishes[i][chosen[i]].Way;legs[i].Dip=wishes[i][chosen[i]].Dip;}
        }
        // Compact teardrop turnaround loop behind a linear terminus: from anchor + Left(w)*off heading +w to anchor - Left(w)*off heading -w.
        private static void AddTurnaround(Action<Vector3> add,Vector3 anchor,Vector3 w,double off,float y,float dip=0)
        {
            double r=Tight+1,h=Math.Atan2(w.z,w.x),cosA=(r+off)/(2*r),a=Math.Acos(cosA),d=Math.Sqrt(4*r*r-(r+off)*(r+off));
            double lx=-Math.Sin(h),lz=Math.Cos(h),wx=Math.Cos(h),wz=Math.Sin(h);
            double l1=a*r,l2=(Math.PI+2*a)*r,total=l1*2+l2;
            float YAt(double s){if(dip==0)return y;double u=Math.Min(1,Math.Min(s,total-s)/(total*.38));return y-dip*(float)(u*u*(3-2*u));}
            void Arc(double cx,double cz,double t0,double t1,double s0){int steps=Math.Max(8,(int)Math.Ceiling(Math.Abs(t1-t0)*r/1.5));double len=Math.Abs(t1-t0)*r;for(int k=0;k<=steps;k++){double f=k/(double)steps,t=t0+(t1-t0)*f;add(new Vector3((float)(cx+Math.Cos(t)*r),YAt(s0+len*f),(float)(cz+Math.Sin(t)*r)));}}
            Arc(anchor.x+lx*(off+r),anchor.z+lz*(off+r),h-Math.PI*.5,h-Math.PI*.5+a,0);
            Arc(anchor.x+wx*d,anchor.z+wz*d,h+Math.PI*.5+a,h-Math.PI*.5-a,l1);
            Arc(anchor.x-lx*(off+r),anchor.z-lz*(off+r),h+Math.PI*.5-a,h+Math.PI*.5,l1+l2);
        }
        private MetroTrack(int number,int way,(int Stop,bool Turned)[] line,Dictionary<int,SpatialCityVenues.Site> stops,List<Leg> legs,bool linear)
        {
            Line=number;Way=way;Fast=MetroLine.Fast(number);int m=line.Length,n=linear?m*2-2:m;Calls=new MetroCall[n];Stops=new SpatialCityVenues.Site[n];
            if(linear)
            {
                for(int i=0;i<m;i++){var s=line[i];bool back=s.Turned;Calls[i]=new MetroCall{Site=stops[s.Stop],Track=this,Station=s.Stop,Index=i,Way=i==m-1?1:0,Back=back,Level=MetroLine.LevelOf(s.Stop,number,back)};Stops[i]=stops[s.Stop];}
                for(int i=m;i<n;i++){int k=n-i;var s=line[k];bool back=!s.Turned;Calls[i]=new MetroCall{Site=stops[s.Stop],Track=this,Station=s.Stop,Index=i,Way=1,Back=back,Level=MetroLine.LevelOf(s.Stop,number,back)};Stops[i]=stops[s.Stop];}
            }
            else
            {
                // The other way round the stops come in the opposite order, beginning with the same one.
                for(int i=0;i<n;i++){var s=line[way==0?i:(n-i)%n];bool back=s.Turned!=(way==1);Calls[i]=new MetroCall{Site=stops[s.Stop],Track=this,Station=s.Stop,Index=i,Way=way,Back=back,Level=MetroLine.LevelOf(s.Stop,number,back)};Stops[i]=stops[s.Stop];}
            }
            var marks=new double[n];var raw=new List<Vector3>();double far=0;void Add(Vector3 p){if(raw.Count>0){double d=(p-raw[raw.Count-1]).magnitude;if(d<1e-4)return;far+=d;}raw.Add(p);}
            void AddLeg(Leg g,int dir,double off){var ps=g.Ways[g.Pick];double l=g.Long[g.Pick];for(int k=0;k<ps.Count;k++){int q=dir==0?k:ps.Count-1-k;var p=Beside(ps[q],dir==0?off:-off);p.y=Deep(g,dir,l*q/(ps.Count-1),l,g.Dip);Add(p);}}
            if(linear)
            {
                for(int i=0;i<m-1;i++){var c=Calls[i];var mid=c.Middle;var w=c.Right;Add(mid-w*Straight);Add(mid);marks[i]=far;Add(mid+w*Straight);AddLeg(legs[i],0,c.D*.5);}
                // End terminus stop, teardrop turnaround behind it, then return bypass straight into the last leg reversed.
                {var c=Calls[m-1];var mid=c.Middle;var w=c.Right;var s=c.Site;var heart=Heart(s);double off=c.D*.5;float dip=number==1?5.5f:number==2?6.5f:0f;Add(mid-w*Straight);Add(mid);marks[m-1]=far;Add(mid+w*Straight);AddTurnaround(Add,heart+w*Straight,w,off,mid.y,dip);var backMid=new Vector3(heart.x,mid.y,heart.z)-c.Into*(float)off;Add(backMid+w*Straight);Add(backMid-w*Straight);AddLeg(legs[m-2],1,off);}
                // Return intermediate stops.
                for(int i=m;i<n;i++){int k=n-i;var c=Calls[i];var mid=c.Middle;var w=c.Right;Add(mid-w*Straight);Add(mid);marks[i]=far;Add(mid+w*Straight);AddLeg(legs[k-1],1,c.D*.5);}
                // Start terminus return bypass and teardrop turnaround behind it back to Calls[0].
                {var c=Calls[0];var mid=c.Middle;var w=c.Right;var s=c.Site;var heart=Heart(s);double off=c.D*.5;var backMid=new Vector3(heart.x,mid.y,heart.z)-c.Into*(float)off;Add(backMid+w*Straight);Add(backMid-w*Straight);AddTurnaround(Add,heart-w*Straight,w*-1,off,mid.y);}
            }
            else
            {
                for(int i=0;i<n;i++){var c=Calls[i];var mid=c.Middle;var w=c.Right;Add(mid-w*Straight);Add(mid);marks[i]=far;Add(mid+w*Straight);AddLeg(legs[way==0?i:(n-1-i)%n],way,c.D*.5);}
            }
            Add(raw[0]);Length=far;Mark=marks;
            // Even steps along it.
            int count=(int)Math.Ceiling(Length/Grain);grain=Length/count;double walked=0;int piece=0;for(int i=0;i<count;i++){double want=i*grain;while(piece<raw.Count-2&&walked+(raw[piece+1]-raw[piece]).magnitude<want){walked+=(raw[piece+1]-raw[piece]).magnitude;piece++;}float t=(float)((want-walked)/Math.Max(1e-6,(raw[piece+1]-raw[piece]).magnitude));points.Add(raw[piece]+(raw[piece+1]-raw[piece])*t);}
            Run=new double[n];Due=new double[n];double time=0;for(int i=0;i<n;i++){Due[i]=time;double l=(Mark[(i+1)%n]-Mark[i]+Length)%Length;Run[i]=l>Fast*Fast/Pull?l/Fast+Fast/Pull:2*Math.Sqrt(l/Pull);time+=MetroLine.Stands+Run[i];}
            // The trains of the four directions do not all come at once.
            Loop=time;Trains=Math.Max(1,(int)Math.Round(Loop/MetroLine.Often(number)));Round=Loop/Trains;phase=way*Round*.5+number*Round*.27;
        }
        // Arcs with a straight line between them, from one place and way to another: one of the four there are, null when it cannot be.
        private static List<Dot> Bend(Vector3 a,Vector3 va,Vector3 b,Vector3 vb,int which,double r,out double length)
        {
            // 1 turns to the left. The middles of both circles.
            int s0=(which&1)==0?1:-1,s1=(which&2)==0?1:-1;length=0;double ax=a.x-va.z*r*s0,az=a.z+va.x*r*s0,bx=b.x-vb.z*r*s1,bz=b.z+vb.x*r*s1,dx=bx-ax,dz=bz-az,d=Math.Sqrt(dx*dx+dz*dz);if(s0!=s1&&d<2*r)return null;
            double way=Math.Atan2(dz,dx);if(s0!=s1)way+=s0*Math.Asin(2*r/d);
            double Turn(double from,double to,int s){double t=(to-from)*s%(2*Math.PI);if(t<-1e-9)t+=2*Math.PI;if(t>2*Math.PI-1e-6)t=0;return t;}
            double h0=Math.Atan2(va.z,va.x),h1=Math.Atan2(vb.z,vb.x),t0=Turn(h0,way,s0),t1=Turn(way,h1,s1),line=s0==s1?d:Math.Sqrt(Math.Max(0,d*d-4*r*r));length=(t0+t1)*r+line;if(length<110)return null;
            // Even steps, so that the place along it follows from the number.
            int n=(int)Math.Ceiling(length/1.5);var list=new List<Dot>(n+1);double sx=ax+Math.Sin(way)*r*s0,sz=az-Math.Cos(way)*r*s0;for(int i=0;i<=n;i++)
            {
                double at=length*i/n;if(at<t0*r){double h=h0+s0*at/r;list.Add(new Dot{X=ax+Math.Sin(h)*r*s0,Z=az-Math.Cos(h)*r*s0,Way=h});}
                else if(at<=t0*r+line){double u=at-t0*r;list.Add(new Dot{X=sx+Math.Cos(way)*u,Z=sz+Math.Sin(way)*u,Way=way});}
                else{double h=way+s1*(at-t0*r-line)/r;list.Add(new Dot{X=bx+Math.Sin(h)*r*s1,Z=bz-Math.Cos(h)*r*s1,Way=h});}
            }
            return list;
        }
        public Vector3 At(double s)
        {
            double k=s/grain,n=points.Count;k%=n;if(k<0)k+=n;int i=(int)k%points.Count;float t=(float)(k-Math.Floor(k));return points[i]+(points[(i+1)%points.Count]-points[i])*t;
        }
        // A car rests on two pairs of wheels.
        public Pose Car(double train,int car)
        {double s=train+(car-(MetroLine.Cars-1)*.5)*MetroLine.Car;const double w=MetroLine.Bogie;var a=At(s-w);var b=At(s+w);return new Pose((a+b)*.5f,(b-a).normalized);}

        // One over the radius of the bend there.
        public double Bend(double s){var a=At(s+4)-At(s-4);var b=At(s+12)-At(s+4);double t=Math.IEEERemainder(Math.Atan2(b.z,b.x)-Math.Atan2(a.z,a.x),2*Math.PI);return Math.Abs(t)/8;}

        // ---- Times ----

        // How far a train has come on its way between two stops, and how fast it is.
        private double Rolls(int leg,double t,out double speed)
        {
            double l=(Mark[(leg+1)%Stops.Length]-Mark[leg]+Length)%Length,all=Run[leg],up=Math.Min(all*.5,Fast/Pull);if(t<=0){speed=0;return 0;}if(t>=all){speed=0;return l;}
            if(t<up){speed=Pull*t;return .5*Pull*t*t;}if(t>all-up){double q=all-t;speed=Pull*q;return l-.5*Pull*q*q;}speed=Pull*up;return .5*Pull*up*up+speed*(t-up);
        }
        // Where the middle of a train is; the stop where it stands or that it left; and the time since it came to stand there.
        public double Train(int number,double time,out int stop,out double since,out double speed)
        {
            double t=(time+phase+number*Round)%Loop;if(t<0)t+=Loop;stop=0;for(int i=0;i<Stops.Length;i++)if(t>=Due[i])stop=i;since=t-Due[stop];double s=(Mark[stop]+Rolls(stop,since-MetroLine.Stands,out speed))%Length;return s;
        }
        // The time since the last train came to stand at a stop; the next one comes after Round.
        public double Since(int stop,double time){double t=(time+phase-Due[stop])%Round;return t<0?t+Round:t;}
        // The train that stands there or was the last to do so.
        public int Last(int stop,double time){for(int i=0;i<Trains;i++){double t=(time+phase+i*Round-Due[stop])%Loop;if(t<0)t+=Loop;if(t<Round-1e-6)return i;}return 0;}
        public int Stop(SpatialCityVenues.Site s)=>Array.IndexOf(Stops,s);
    }
}
