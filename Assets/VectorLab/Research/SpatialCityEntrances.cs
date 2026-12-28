using System;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The ways down to the underground: stairs under a glass roof, and passages from their feet to the hall with the gates.
    // All of it lies where one walks through it; nobody is taken anywhere.
    public static class SpatialCityEntrances
    {
        // Half the width of the stairs; how far from the front edge of the roof they begin and end, where the ground closes
        // over them and where they meet the passage. How deep the hall lies, how high a passage is, and how wide.
        public const float Half=1.56f,Front=3.6f,From=.5f,To=8.7f,Open=7.06f,End=9.5f,Deep=4.88f,Lid=.5f,High=3f,Wide=3.3f;
        // From the front of a plot to the hall behind the stairs that begin there.
        public const float Behind=1+End+Wide;
        // Where the front wall of a hall is open to the passage, from its left corner.
        public const float OpenFrom=8.2f,OpenTo=30;
        public sealed class Entrance
        {
            // The middle of the roof, the way it opens, and the number on its post.
            public float X,Z;public bool AlongZ;public int Way,Number;
            // On the other side of the street, and where its corridor comes into the passage before the hall, from the left corner of that.
            public bool Across;public float Corridor;
            public SpatialCityVenues.Site Station;
            public Vector3 Into=>AlongZ?new Vector3(0,0,-Way):new Vector3(-Way,0,0);
            public Vector3 Right=>Vector3.Cross(Vector3.up,Into);
            // From the middle of the front edge: to the right of whoever goes in, ahead, and up from the pavement.
            public Vector3 At(float side,float ahead,float up=0)=>new Vector3(X,SpatialCityScenery.Base+up,Z)+Right*side+Into*(ahead-Front);
            public void Local(double x,double z,out float side,out float ahead){float dx=(float)x-X,dz=(float)z-Z;var r=Right;var i=Into;side=dx*r.x+dz*r.z;ahead=dx*i.x+dz*i.z+Front;}
            public static float Down(float ahead)=>Deep*Math.Max(0,Math.Min(1,(ahead-From)/(To-From)));
            internal readonly List<StaticBoxContact> Walls=new List<StaticBoxContact>();internal StaticBoxContact Roof;
            internal StaticBoxContact Box(float s0,float s1,float a0,float a1,float y0,float y1){var p=At(s0,a0,y0);var q=At(s1,a1,y1);return Between(p,q);}
        }
        internal static StaticBoxContact Between(Vector3 p,Vector3 q)=>new StaticBoxContact(new Vector3(Math.Min(p.x,q.x),Math.Min(p.y,q.y),Math.Min(p.z,q.z)),new Vector3(Math.Max(p.x,q.x),Math.Max(p.y,q.y),Math.Max(p.z,q.z)));
        // The passages of one station in the numbers of its hall: zero is the front left corner, and they lie before it.
        public sealed class Passages
        {
            public SpatialCityVenues.Site Station;
            public readonly List<(float X0,float X1,float Z0,float Z1)> Floors=new List<(float,float,float,float)>();
            // Where a wall is left out: the feet of the stairs and the front of the hall.
            internal readonly List<(float X0,float X1,float Z0,float Z1)> Gaps=new List<(float,float,float,float)>();
            // Walls between two corners, and the way they face: to the street (0), into the house (1), right (2) or left (3).
            public readonly List<(float X0,float Z0,float X1,float Z1,int Faces)> Walls=new List<(float,float,float,float,int)>();
            // Pieces of floor that do not cover each other.
            public readonly List<(float X0,float X1,float Z0,float Z1)> Pieces=new List<(float,float,float,float)>();
            public readonly List<Entrance> Exits=new List<Entrance>();
            internal readonly List<StaticBoxContact> Solids=new List<StaticBoxContact>(),Lids=new List<StaticBoxContact>();
            internal float MinX,MaxX,MinZ,MaxZ;
            public bool Around(Vector3 p,float room)=>p.x>MinX-room&&p.x<MaxX+room&&p.z>MinZ-room&&p.z<MaxZ+room;
            public bool Holds(double x,double z,float room=0){Local(x,z,out float a,out float b);foreach(var f in Floors)if(a>f.X0-room&&a<f.X1+room&&b>f.Z0-room&&b<f.Z1+room)return true;return false;}
            public void Local(double x,double z,out float a,out float b){var c=Station.Corner;float dx=(float)x-c.x,dz=(float)z-c.z;var r=Station.Right;var i=Station.Into;a=dx*r.x+dz*r.z;b=dx*i.x+dz*i.z;}
            // The way of somebody from the street to the hall by one of the stairs, "side" to the right of the middle: before the
            // roof, the foot of the stairs, and the bends of the passage up to where the hall is open.
            public List<Vector3> WayIn(Entrance e,float side)
            {
                var way=new List<Vector3>();void Add(Vector3 p){Local(p.x,p.z,out float a,out float b);way.Add(new Vector3(a,0,b));}
                Add(e.At(side,-.7f));Add(e.At(side,From));Add(e.At(side,To));Add(e.At(side,End+.5f));var foot=e.At(0,End);Local(foot.x,foot.z,out float x,out float z);const float middle=-Wide*.5f;
                if(Station.Loose){float spine=x<MetroLine.Concourse*.5f?Spine(true):Spine(false);if(!e.AlongZ)way.Add(new Vector3(spine,0,z));way.Add(new Vector3(spine,0,middle+side*.6f));x=spine;}
                else if(e.Across){way.Add(new Vector3(e.Corridor,0,z));way.Add(new Vector3(e.Corridor,0,middle+side*.6f));x=e.Corridor;}
                way.Add(new Vector3(Math.Max(OpenFrom+1.6f,Math.Min(22,x+(x>8?-2.5f:0))),0,middle+side*.6f));return way;
            }
            internal float Spine(bool left){foreach(var e in Exits)if(e.AlongZ){Local(e.X,e.Z,out float a,out _);if(a<MetroLine.Concourse*.5f==left)return a;}return left?-5:MetroLine.Concourse+5;}
        }
        private static Entrance[] all;
        private static Passages[] ways;
        internal static void Forget(){all=null;ways=null;}
        public static Entrance[] All=>Volatile.Read(ref all)??TownLock.Once(ref all,Lay);
        public static Passages[] Ways=>Volatile.Read(ref ways)??TownLock.Once(ref ways,Dig);
        public static Passages Of(SpatialCityVenues.Site site){foreach(var w in Ways)if(w.Station==site)return w;return null;}
        private static Entrance[] Lay()
        {
            var list=new List<Entrance>();foreach(var site in SpatialCityVenues.All)
            {
                if(!site.Sunk)continue;
                if(site.Loose){foreach(var c in Corners())Add(c.X,c.Z,c.AlongZ,c.Way,site);continue;}
                // One on the plot itself; the other side of the street has one of its own, so that nobody has to cross it.
                var c0=site.Plot(4,Front+1);Add(c0.x,c0.z,site.Side>=2,site.Side%2==0?-1:1,site);var far=site.Across;if(far==null)continue;Add(far.X,far.Z,far.AlongZ,far.Way,site);var last=list[list.Count-1];last.Across=true;last.Corridor=far.Corridor;
            }
            return list.ToArray();
            void Add(float x,float z,bool alongZ,int way,SpatialCityVenues.Site station)
            {
                int number=1;foreach(var other in list)if(other.Station==station)number++;
                var e=new Entrance{X=x,Z=z,AlongZ=alongZ,Way=way,Number=number,Station=station};
                // Earth beside the stairs, and the pavement over their lower end.
                foreach(int s in new[]{-1,1})e.Walls.Add(e.Box(s*Half,s*(Half+.35f),From-.05f,End,-Deep-.2f,0));e.Roof=e.Box(-Half-.35f,Half+.35f,Open,End,-Lid,-.01f);list.Add(e);
            }
        }
        // The stairs at the corners of the crossing of the boulevards.
        internal static List<(float X,float Z,bool AlongZ,int Way)> Corners()
        {
            var list=new List<(float,float,bool,int)>();if(!SpatialCity.Seoul)return list;const float plaza=SpatialCityScenery.Plaza;
            foreach(var b in SpatialCity.Blocks)
            {
                if(b.Use!=SpatialCity.District.Towers||SpatialCity.OldTown(b))continue;
                bool west=b.I0==SpatialCity.AvenueX,east=b.I1==SpatialCity.AvenueX,south=b.J0==SpatialCity.AvenueZ,north=b.J1==SpatialCity.AvenueZ;if(!(west||east)||!(south||north))continue;
                float walk=(float)b.Walk,x0=(float)b.X0+walk,x1=(float)b.X1-walk,z0=(float)b.Z0+walk,z1=(float)b.Z1-walk;
                list.Add((west?x0+plaza*.5f:x1-plaza*.5f,south?z0+plaza+9:z1-plaza-9,true,south?1:-1));
                list.Add((west?x0+plaza+9:x1-plaza-9,south?z0+plaza*.5f:z1-plaza*.5f,false,west?1:-1));
            }
            return list;
        }
        private static Passages[] Dig()
        {
            var list=new List<Passages>();foreach(var site in SpatialCityVenues.All)
            {
                if(!site.Sunk)continue;var w=new Passages{Station=site};list.Add(w);foreach(var e in All)if(e.Station==site)w.Exits.Add(e);
                (float,float,float,float) Rect(Vector3 p,Vector3 q){w.Local(p.x,p.z,out float a,out float b);w.Local(q.x,q.z,out float c,out float d);return (Math.Min(a,c),Math.Max(a,c),Math.Min(b,d),Math.Max(b,d));}
                foreach(var e in w.Exits)w.Gaps.Add(Rect(e.At(-Half,End-1),e.At(Half,End+.01f)));w.Gaps.Add((OpenFrom,OpenTo,-.01f,1));
                if(!site.Loose)
                {
                    w.Floors.Add((2.2f,OpenTo,-Wide,0));const float half=Wide*.5f+.15f;
                    foreach(var e in w.Exits){if(!e.Across)continue;var foot=e.At(0,End);w.Local(foot.x,foot.z,out float a,out float b);w.Floors.Add((e.Corridor-half,e.Corridor+half,b-half,-Wide));w.Floors.Add((Math.Min(a,e.Corridor),Math.Max(a,e.Corridor),b-half,b+half));}
                }
                else
                {
                    const float half=Wide*.5f+.15f;float left=w.Spine(true),right=w.Spine(false);w.Floors.Add((left-half,right+half,-Wide,0));
                    foreach(var e in w.Exits)
                    {
                        var foot=e.At(0,End);w.Local(foot.x,foot.z,out float a,out float b);float spine=a<MetroLine.Concourse*.5f?left:right;
                        if(e.AlongZ)w.Floors.Add((spine-half,spine+half,Math.Min(b,-Wide),Math.Max(b,0)));else w.Floors.Add((Math.Min(a,spine),Math.Max(a,spine),b-half,b+half));
                    }
                }
                Outline(w);
            }
            return list.ToArray();
        }
        // Pieces of floor and the walls around all of them together.
        private static void Outline(Passages w)
        {
            var xs=new SortedSet<float>();var zs=new SortedSet<float>();foreach(var list in new[]{w.Floors,w.Gaps})foreach(var f in list){xs.Add(f.X0);xs.Add(f.X1);zs.Add(f.Z0);zs.Add(f.Z1);}
            var x=new List<float>(xs);var z=new List<float>(zs);bool In(List<(float X0,float X1,float Z0,float Z1)> list,float a,float b){foreach(var f in list)if(a>f.X0&&a<f.X1&&b>f.Z0&&b<f.Z1)return true;return false;}
            bool Inside(int i,int k)=>i>=0&&k>=0&&i<x.Count-1&&k<z.Count-1&&In(w.Floors,(x[i]+x[i+1])*.5f,(z[k]+z[k+1])*.5f);
            bool Free(int i,int k)=>Inside(i,k)||i>=0&&k>=0&&i<x.Count-1&&k<z.Count-1&&In(w.Gaps,(x[i]+x[i+1])*.5f,(z[k]+z[k+1])*.5f);
            for(int k=0;k<z.Count-1;k++)
            {
                int from=-1;for(int i=0;i<x.Count;i++){bool on=Inside(i,k);if(on&&from<0)from=i;if(!on&&from>=0){w.Pieces.Add((x[from],x[i],z[k],z[k+1]));from=-1;}}
                foreach(int d in new[]{-1,1}){from=-1;for(int i=0;i<x.Count;i++){bool on=Inside(i,k)&&!Free(i,k+d);if(on&&from<0)from=i;if(!on&&from>=0){float at=d<0?z[k]:z[k+1];w.Walls.Add((x[from],at,x[i],at,d<0?1:0));from=-1;}}}
            }
            for(int i=0;i<x.Count-1;i++)foreach(int d in new[]{-1,1})
            {int from=-1;for(int k=0;k<z.Count;k++){bool on=Inside(i,k)&&!Free(i+d,k);if(on&&from<0)from=k;if(!on&&from>=0){float at=d<0?x[i]:x[i+1];w.Walls.Add((at,z[from],at,z[k],d<0?2:3));from=-1;}}}
            // Thin, for the hall may lie right behind one.
            const float thick=.12f;var s=w.Station;float low=-.2f,top=High;w.MinX=w.MinZ=float.MaxValue;w.MaxX=w.MaxZ=float.MinValue;
            foreach(var e in w.Walls){float ax=e.Faces==2?-thick:e.Faces==3?thick:0,az=e.Faces==1?-thick:e.Faces==0?thick:0;w.Solids.Add(Between(s.At(e.X0,e.Z0,s.LevelY(0)+low),s.At(e.X1+ax,e.Z1+az,s.LevelY(0)+top)));}
            foreach(var p in w.Pieces){w.Lids.Add(Between(s.At(p.X0,p.Z0,s.LevelY(0)+High),s.At(p.X1,p.Z1,s.LevelY(0)+High+.3f)));foreach(var q in new[]{s.At(p.X0,p.Z0),s.At(p.X1,p.Z1)}){w.MinX=Math.Min(w.MinX,q.x);w.MaxX=Math.Max(w.MaxX,q.x);w.MinZ=Math.Min(w.MinZ,q.z);w.MaxZ=Math.Max(w.MaxZ,q.z);}}
        }
        // Where the ground is open, as it lies on the map.
        public static IEnumerable<(float X0,float X1,float Z0,float Z1)> Wells()
        {foreach(var e in All){var p=e.At(-Half,From);var q=e.At(Half,Open);yield return (Math.Min(p.x,q.x),Math.Max(p.x,q.x),Math.Min(p.z,q.z),Math.Max(p.z,q.z));}}
        public static Entrance Exit(SpatialCityVenues.Site station,int number)
        {foreach(var e in All)if(e.Station==station&&e.Number==number)return e;return null;}
        // Nothing may stand on the pavement right before the stairs, where people come out.
        public static bool Before(double x,double z)
        {foreach(var e in All){e.Local(x,z,out float side,out float ahead);if(Math.Abs(side)<Half+1&&ahead<Front*2+.5f&&ahead>-9)return true;}return false;}
        public static Entrance Near(double x,double z,double reach){Entrance found=null;double best=reach*reach;foreach(var e in All){double dx=e.X-x,dz=e.Z-z,d=dx*dx+dz*dz;if(d<best){best=d;found=e;}}return found;}
        private static Passages Around(double x,double z,float room){foreach(var w in Ways)if(x>w.MinX-room&&x<w.MaxX+room&&z>w.MinZ-room&&z<w.MaxZ+room)return w;return null;}
        // Is a height that of the hall, neither the street nor the platform?
        private static bool Level(double y)=>y<SpatialCityScenery.Base-Deep*.5f&&y>SpatialCityScenery.Base-Deep-1.5f;
        // The one whose stairs somebody at that height is on.
        public static Entrance Of(double x,double y,double z)
        {
            if(y<SpatialCityScenery.Base-Deep-1.5f)return null;var e=Near(x,z,13);if(e==null)return null;e.Local(x,z,out float s,out float a);
            return Math.Abs(s)<=Half+.14f&&a>From&&(a<=Open||a<=End&&y<SpatialCityScenery.Base-Deep*.5f)?e:null;
        }
        // The passages somebody at that height is in.
        public static Passages Through(double x,double y,double z){if(!Level(y))return null;var w=Around(x,z,.2f);return w!=null&&w.Holds(x,z,.12f)?w:null;}
        // The floor under somebody, a ramp to walk on where there are steps; NaN beside it.
        public static double Floor(double x,double y,double z)
        {
            var e=Of(x,y,z);if(e!=null){e.Local(x,z,out _,out float a);return SpatialCityScenery.Base-Entrance.Down(a);}
            return Through(x,y,z)!=null?SpatialCityScenery.Base-Deep:double.NaN;
        }
        public static void Solids(double x,double z,float reach,double y,List<StaticBoxContact> into)
        {
            if(y>SpatialCityScenery.Base-.02||y<SpatialCityScenery.Base-Deep-1.5f)return;
            void All_(List<StaticBoxContact> from){foreach(var b in from)if(b.Max.y>y+FootPlayer.Climb&&b.Min.y<y+FootPlayer.Tall&&x>b.Min.x-reach&&x<b.Max.x+reach&&z>b.Min.z-reach&&z<b.Max.z+reach)into.Add(b);}
            var e=Near(x,z,14);if(e!=null)All_(e.Walls);var w=Around(x,z,reach+.3f);if(w!=null)All_(w.Solids);
        }
        // What stops the camera there.
        public static IEnumerable<StaticBoxContact> Blinds(Vector3 from)
        {
            if(from.y<SpatialCityScenery.Base-Deep-1)yield break;var e=Near(from.x,from.z,18);if(e!=null){foreach(var b in e.Walls)yield return b;yield return e.Roof;}
            if(from.y>SpatialCityScenery.Base)yield break;var w=Around(from.x,from.z,10);if(w==null)yield break;foreach(var b in w.Solids)yield return b;foreach(var b in w.Lids)yield return b;
        }
    }
}
