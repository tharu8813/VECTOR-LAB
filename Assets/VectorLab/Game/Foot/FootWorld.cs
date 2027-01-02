using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What somebody on foot can bump into: the solid boxes of the map, cars and
    // other people. The same boxes and cars as the driving uses.
    public sealed class FootWorld
    {
        public struct Hull
        {
            public TrafficVector At,Velocity;
            public double Heading,HalfLength,HalfWidth,Spin;
            // The player's own car.
            public bool Own;
            // The height it stands at.
            public double Y;
            public TrafficVector Forward=>TrafficVector.FromAngle(Heading);
            // How fast the body moves at a point of the map.
            public TrafficVector SpeedAt(TrafficVector p)=>Velocity+(p-At).Left*Spin;
        }
        public const float CarTop=1.45f;
        public double MinX=-1e6,MaxX=1e6,MinZ=-1e6,MaxZ=1e6;
        // Where one may go at all within that, as not into the sea; null for everywhere.
        public Func<double,double,bool> Open;
        public readonly Func<double,double,double> Ground;
        public readonly SpatialObstacleField Field;
        public readonly StaticBoxContact[] Boxes;
        public readonly CityLife Life;
        public Hull Car;
        // The house the player is in or before: its walls and furniture count instead of its box.
        public Indoor House;
        // The own car stands above or below.
        public bool OtherStorey;
        public readonly List<Hull> Hulls=new List<Hull>();
        private readonly int[] near=new int[10],wide=new int[32];
        public FootWorld(Func<double,double,double> ground=null,SpatialObstacleField field=null,StaticBoxContact[] boxes=null,CityLife life=null)
        {Ground=ground??((x,z)=>0);Field=field;Boxes=boxes??Array.Empty<StaticBoxContact>();Life=life;}
        // The driven car as a box. A crushed nose is shorter.
        public static Hull Of(RefinedSpatialDrivingSession session)
        {
            var c=session.Center;var h=session.Heading;var v=session.Rig.Solver.Momentum()/session.Rig.SprungMass;
            double crush=Math.Max(0,Math.Min(1,session.FrontPermanentCrush)),angle=Math.Atan2(h.z,h.x);var f=TrafficVector.FromAngle(angle);
            return new Hull{At=new TrafficVector(c.x,c.z)-f*(crush*.5),Velocity=new TrafficVector(v.x,v.z),Heading=angle,HalfLength=2.45-crush*.5,HalfWidth=.96,Own=true,Y=c.y-.5};
        }
        // Cars around a point, where they are at this tick of the drive.
        // Under the ground no car of the street is in the way.
        public bool Below;
        // In the city, where stairs lead down from the street.
        public bool City;
        public void Gather(TrafficVector at,Hull own)
        {
            Car=own;Hulls.Clear();if(Below)return;
            bool tunnel=SpatialCityScenery.NearUnderpass(at.X,at.Z,12);
            bool storeys=tunnel||Life!=null&&Ground(at.X,at.Z)>2||SpatialCityParking.Inside(at.X,at.Z,8)&&Life!=null;
            double here=storeys?Ground(at.X,at.Z):0;
            OtherStorey=storeys&&Math.Abs(own.Y-here)>1.7;if(!OtherStorey)Hulls.Add(own);if(Life==null)return;
            foreach(var car in Life.Cars)
            {
                CityLife.Pose(car,Life.Alpha,out var p,out double heading,out var v);if((p-at).SquareLength>144)continue;
                double floor=tunnel?SpatialCity.TrafficHeight(p.X,car.Ground,p.Z,out _,out _):car.Ground;
                if(storeys&&Math.Abs(floor-here)>1.7)continue;
                Hulls.Add(new Hull{At=p,Velocity=car.Parked?default:v,Heading=heading,HalfLength=car.Body.Length*.5,HalfWidth=car.Body.Width*.5,Spin=car.Parked?0:car.Loose?car.Spin:car.Body.YawRate});
            }
        }
        public void Slope(double x,double z,out double dx,out double dz)
        {const double e=.12;dx=(Ground(x+e,z)-Ground(x-e,z))/(2*e);dz=(Ground(x,z+e)-Ground(x,z-e))/(2*e);}

        private static bool InTheWay(StaticBoxContact b,double y)=>b.Max.y>y+FootPlayer.Climb&&b.Min.y<y+FootPlayer.Tall;
        // The way out of a box and how far, for a circle at p. False when they do not touch.
        private static bool Out(double x,double z,double ex,double ez,double r,out double nx,out double nz,out double depth)
        {
            nx=nz=depth=0;double ax=Math.Abs(x)-ex,az=Math.Abs(z)-ez;if(ax>=r||az>=r)return false;
            double sx=x<0?-1:1,sz=z<0?-1:1;
            if(ax>0&&az>0){double l=Math.Sqrt(ax*ax+az*az);if(l>=r)return false;nx=sx*ax/l;nz=sz*az/l;depth=r-l;return true;}
            if(ax>az){nx=sx;depth=r-ax;}else{nz=sz;depth=r-az;}
            return true;
        }
        public static bool Touch(StaticBoxContact b,TrafficVector p,double r,out TrafficVector normal,out double depth)
        {
            double dx=p.X-(b.Min.x+b.Max.x)*.5,dz=p.Z-(b.Min.z+b.Max.z)*.5,ex=(b.Max.x-b.Min.x)*.5,ez=(b.Max.z-b.Min.z)*.5,far=Math.Sqrt(dx*dx+dz*dz);
            // Posts and trunks are round: a shoulder slips past them.
            if(Math.Max(ex,ez)<.4&&far>1e-6)
            {double reach=r+(ex+ez)*.55;depth=reach-far;normal=new TrafficVector(dx/far,dz/far);return depth>0;}
            // Rails along a curve stand at an angle; their bounds would be a wall in the air.
            if(b.Own!=null)
            {
                var at=b.Into(new Vector3((float)dx,0,(float)dz));bool on=Out(at.x,at.z,b.Own.Max.x,b.Own.Max.z,r,out double a,out double c,out depth);
                var back=b.Back(new Vector3((float)a,0,(float)c));normal=new TrafficVector(back.x,back.z);return on;
            }
            bool hit=Out(dx,dz,ex,ez,r,out double x,out double z,out depth);
            normal=new TrafficVector(x,z);return hit;
        }
        public static bool Touch(Hull h,TrafficVector p,double r,out TrafficVector normal,out double depth)
        {
            var d=p-h.At;var f=h.Forward;bool hit=Out(TrafficVector.Dot(d,f),TrafficVector.Dot(d,f.Left),h.HalfLength,h.HalfWidth,r,out double a,out double l,out depth);
            normal=f*a+f.Left*l;return hit;
        }
        // Solid boxes touching a circle that stands at height y.
        private readonly List<StaticBoxContact> solids=new List<StaticBoxContact>();
        public List<StaticBoxContact> Solids(TrafficVector p,double r,double y)
        {
            solids.Clear();foreach(var b in Boxes)if(InTheWay(b,y))solids.Add(b);
            House?.Solids(p.X,p.Z,(float)r+.05f,y,solids);bool tower=Life!=null&&SpatialCityTower.Near(p.X,p.Z,1);if(tower)SpatialCityTower.Solids(p.X,p.Z,(float)r+.05f,y,solids);if(City||Life!=null){SpatialCityEntrances.Solids(p.X,p.Z,(float)r+.05f,y,solids);SpatialCityScenery.OverpassLiftSolids(p.X,p.Z,(float)r+.05f,y,solids);}if(Field==null)return solids;
            int n=Field.Select(p.X,p.Z,(float)r+.05f,near);for(int i=0;i<n;i++)if(InTheWay(Field.Box(near[i]),y)&&(House==null||!House.Is(Field.Box(near[i])))&&!(tower&&SpatialCityTower.Opens(Field.Box(near[i]))))solids.Add(Field.Box(near[i]));
            return solids;
        }
        // Room for somebody to stand.
        public bool Free(TrafficVector p)
        {
            if(p.X<MinX||p.X>MaxX||p.Z<MinZ||p.Z>MaxZ)return false;
            const double r=FootPlayer.Radius-.01;
            foreach(var b in Solids(p,r,Ground(p.X,p.Z)))if(Touch(b,p,r,out _,out _))return false;
            foreach(var h in Hulls)if(Touch(h,p,r,out _,out _))return false;
            return true;
        }

        // How far a look from one point to another gets, 0 to 1. Posts and trees do not count: the view would jump.
        public float Sight(Vector3 from,Vector3 to,float room=.22f)
        {
            float best=1;var d=to-from;
            // A post or a tree far from the eye may stand before somebody; close to the eye it would cover half the picture.
            const double close=.58;
            void Box(double px,double py,double pz,double vx,double vy,double vz,double ex,double y0,double y1,double ez,double from_=0)
            {
                double a=0,b=best;
                bool Cut(double p,double v,double lo,double hi)
                {
                    if(Math.Abs(v)<1e-7)return p>lo&&p<hi;
                    double t0=(lo-p)/v,t1=(hi-p)/v;if(t0>t1)(t0,t1)=(t1,t0);a=Math.Max(a,t0);b=Math.Min(b,t1);return a<b;
                }
                if(Cut(px,vx,-ex-room,ex+room)&&Cut(pz,vz,-ez-room,ez+room)&&Cut(py,vy,y0-room,y1+room)&&a>from_)best=(float)a;
            }
            void Solid(StaticBoxContact s)
            {
                var c=(s.Min+s.Max)*.5f;float ex=(s.Max.x-s.Min.x)*.5f,ez=(s.Max.z-s.Min.z)*.5f;double late=Math.Max(ex,ez)<.45f?close:0;
                if(s.Own!=null){var p=s.Into(from-c);var v=s.Into(d);Box(p.x,from.y,p.z,v.x,d.y,v.z,s.Own.Max.x,s.Min.y,s.Max.y,s.Own.Max.z,late);return;}
                Box(from.x-c.x,from.y,from.z-c.z,d.x,d.y,d.z,ex,s.Min.y,s.Max.y,ez,late);
            }
            foreach(var s in Boxes)Solid(s);bool tower=Life!=null&&SpatialCityTower.Near(from.x,from.z,6);if(tower)foreach(var s in SpatialCityTower.Blinds())Solid(s);
            if(City||Life!=null)foreach(var s in SpatialCityEntrances.Blinds(from))Solid(s);
            if(Field!=null){int n=Field.Select(from.x,from.z,new Vector3(d.x,0,d.z).magnitude+1,wide);for(int i=0;i<n;i++)if((House==null||!House.Is(Field.Box(wide[i])))&&!(tower&&SpatialCityTower.Opens(Field.Box(wide[i]))))Solid(Field.Box(wide[i]));}
            if(House!=null)best=Math.Min(best,House.Sight(from,to,room));
            foreach(var h in Hulls)
            {
                var f=h.Forward;var p=new TrafficVector(from.x,from.z)-h.At;var v=new TrafficVector(d.x,d.z);float y=(float)Ground(h.At.X,h.At.Z);
                Box(TrafficVector.Dot(p,f),from.y,TrafficVector.Dot(p,f.Left),TrafficVector.Dot(v,f),d.y,TrafficVector.Dot(v,f.Left),h.HalfLength,y,y+CarTop,h.HalfWidth);
            }
            return best;
        }
    }
}
