using System;
using System.Collections.Generic;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What hides people and cars from each other in the town: houses and the bodies of cars, the
    // player's among them. Trees, poles and people are too thin to hide anybody for long and are left out.
    public sealed class CitySight : ITrafficSight
    {
        private const double Cell=40;
        private readonly CityLife life;
        private readonly Dictionary<long,List<int>> cells=new Dictionary<long,List<int>>();
        private readonly TrafficSpatialHash cars;
        private readonly List<int> near=new List<int>();
        public long Looks{get;private set;}
        private static int Index(double v)=>(int)Math.Floor(v/Cell);
        private static long Key(int x,int z)=>((long)x<<32)|(uint)z;
        public CitySight(CityLife life):this(life,new TrafficSpatialHash(12)){}
        internal CitySight(CityLife life,TrafficSpatialHash positions)
        {
            cars=positions;
            this.life=life;var all=SpatialCityScenery.Buildings;
            for(int i=0;i<all.Count;i++)
            {
                var h=all[i];if(!h.Solid)continue;
                for(int x=Index(h.X0);x<=Index(h.X1);x++)for(int z=Index(h.Z0);z<=Index(h.Z1);z++)
                {if(!cells.TryGetValue(Key(x,z),out var list))cells.Add(Key(x,z),list=new List<int>());list.Add(i);}
            }
        }
        // Where the cars are now. Once a step, before anybody looks.
        public void Gather(){cars.Clear();foreach(var car in life.Cars)cars.Add(car.Body.Position);}

        // Cuts a segment that starts at p and runs along v with a box around the origin; a to b is the part inside.
        private static bool Cut(double px,double pz,double vx,double vz,double x0,double x1,double z0,double z1,out double a,out double b)
        {
            a=0;b=1;
            if(Math.Abs(vx)<1e-9){if(px<=x0||px>=x1)return false;}
            else{double t0=(x0-px)/vx,t1=(x1-px)/vx;if(t0>t1){double t=t0;t0=t1;t1=t;}if(t0>a)a=t0;if(t1<b)b=t1;if(a>=b)return false;}
            if(Math.Abs(vz)<1e-9)return pz>z0&&pz<z1;
            {double t0=(z0-pz)/vz,t1=(z1-pz)/vz;if(t0>t1){double t=t0;t0=t1;t1=t;}if(t0>a)a=t0;if(t1<b)b=t1;return a<b;}
        }
        public bool PastHouses(TrafficVector from,double fromHeight,TrafficVector to,double toHeight)
        {
            var d=to-from;var all=SpatialCityScenery.Buildings;
            int x0=Index(Math.Min(from.X,to.X)),x1=Index(Math.Max(from.X,to.X)),z0=Index(Math.Min(from.Z,to.Z)),z1=Index(Math.Max(from.Z,to.Z));
            for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)
            {
                // Long looks: only cells the line passes.
                if((x1>x0||z1>z0)&&!Cut(from.X,from.Z,d.X,d.Z,x*Cell,(x+1)*Cell,z*Cell,(z+1)*Cell,out _,out _))continue;
                if(!cells.TryGetValue(Key(x,z),out var list))continue;
                foreach(int i in list)
                {
                    var h=all[i];if(!Cut(from.X,from.Z,d.X,d.Z,h.X0,h.X1,h.Z0,h.Z1,out double a,out double b))continue;
                    if(Math.Min(fromHeight+(toHeight-fromHeight)*a,fromHeight+(toHeight-fromHeight)*b)<h.Top)return false;
                }
            }
            return true;
        }
        // Bodies as two boxes each: the whole length up to the bonnet or the side of the load bed, and the cabin.
        private static bool Hides(TrafficVehicle body,in CarKind model,TrafficVector from,double fromHeight,TrafficVector d,double rise)
        {
            var f=body.Forward;var r=from-body.Position;double px=TrafficVector.Dot(r,f),pz=TrafficVector.Dot(r,f.Left),vx=TrafficVector.Dot(d,f),vz=TrafficVector.Dot(d,f.Left),l=body.Length*.5-.1,w=body.Width*.5-.05;
            bool Box(double x0,double x1,double half,double top)=>Cut(px,pz,vx,vz,x0,x1,-half,half,out double a,out double b)&&Math.Min(fromHeight+rise*a,fromHeight+rise*b)<top;
            return Box(-l,l,w,model.Hood)||Box(model.Back,model.Front,w*.76,model.High-.04);
        }
        public bool Clear(TrafficVector from,double fromHeight,TrafficVector to,double toHeight,TrafficVehicle self,TrafficVehicle other)
        {
            Looks++;var d=to-from;double length=d.Length;if(length<.5)return true;
            if(!PastHouses(from,fromHeight,to,toHeight))return false;
            var way=d*(1/length);double rise=toHeight-fromHeight;
            bool Off(TrafficVehicle b){var r=b.Position-from;double s=TrafficVector.Dot(r,way);return Math.Abs(TrafficVector.Cross(way,r))>2.7||s<-2.7||s>length+2.7;}
            var me=life.Player;if(me!=self&&me!=other&&!Off(me)&&Hides(me,TownFleet.Models[life.PlayerModel],from,fromHeight,d,rise))return false;
            cars.Query(from+d*.5,length*.5+2.7,near);
            foreach(int i in near)
            {
                var car=life.Cars[i];if(car.Body==self||car.Body==other||Off(car.Body))continue;
                if(Hides(car.Body,TownFleet.Models[car.Model],from,fromHeight,d,rise))return false;
            }
            return true;
        }
    }
}
