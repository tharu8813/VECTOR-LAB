using System;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // The pavement as people walk on it: over its whole width, and round the trees, lamps, benches,
    // bicycles and goods that stand there.
    public sealed partial class CityLife
    {
        public sealed partial class Person
        {
            // Solids near by, by their number, and where they were looked up.
            internal readonly int[] Things=new int[10];
            internal int ThingCount;
            internal TrafficVector ThingsAt=new TrafficVector(1e9,1e9);
            // The side on which they go round something, and until when they keep to it.
            internal int Aside;
            internal double AsideUntil;
            // How near they have come to the next goal, and when.
            internal TrafficVector Nears;
            internal double Least=1e9,LeastAt;
        }
        // Half a body, for looking ahead and for touching.
        private const double Berth=.34,Shoulder=.24;

        private void LookRound(Person p)
        {
            if((steps+p.Look)%8!=0&&(p.Position-p.ThingsAt).SquareLength<1)return;p.ThingsAt=p.Position;
            float from=p.Ride!=null?(float)p.Ride.Ground:0;double y=SpatialCity.Height(p.Position.X,from,p.Position.Z,out _,out _);
            int n=solids.Select(p.Position.X,p.Position.Z,5.4f,p.Things),kept=0;for(int i=0;i<n;i++){var b=solids.Box(p.Things[i]);if(b.Max.y>y+.3&&b.Min.y<y+1.7)p.Things[kept++]=p.Things[i];}p.ThingCount=kept;
        }
        // Whoever is on the way into a house or to a seat goes up to it; out of a house everybody gets.
        private static bool InWay(Person p,StaticBoxContact b,in Goal goal)
        {
            if(!goal.Plain&&!goal.Gate&&!goal.OnRoad&&FootWorld.Touch(b,goal.P,.3,out _,out _))return false;
            return Math.Max(b.Max.x-b.Min.x,b.Max.z-b.Min.z)<3||p.Position.X<=b.Min.x||p.Position.X>=b.Max.x||p.Position.Z<=b.Min.z||p.Position.Z>=b.Max.z;
        }
        private bool Taken(Person p,in Goal goal)
        {for(int i=0;i<p.ThingCount;i++){var b=solids.Box(p.Things[i]);if(InWay(p,b,goal)&&FootWorld.Touch(b,goal.P,Berth,out _,out _))return true;}return false;}
        // How far the way is free in that direction, up to reach.
        private double Open(Person p,TrafficVector way,double reach,in Goal goal)
        {
            double free=reach;for(int i=0;i<p.ThingCount;i++)
            {
                var b=solids.Box(p.Things[i]);if(!InWay(p,b,goal))continue;double x=p.Position.X-(b.Min.x+b.Max.x)*.5,z=p.Position.Z-(b.Min.z+b.Max.z)*.5,ex=(b.Max.x-b.Min.x)*.5,ez=(b.Max.z-b.Min.z)*.5,vx=way.X,vz=way.Z;
                if(Math.Max(ex,ez)<.4)
                {
                    double r=Berth+(ex+ez)*.55,along=-(x*vx+z*vz);if(along<=0)continue;double past=x*x+z*z-along*along;if(past>=r*r)continue;free=Math.Min(free,Math.Max(0,along-Math.Sqrt(r*r-past)));continue;
                }
                if(b.Own!=null){var at=b.Into(new Vector3((float)x,0,(float)z));var v=b.Into(new Vector3((float)vx,0,(float)vz));x=at.x;z=at.z;vx=v.x;vz=v.z;ex=b.Own.Max.x;ez=b.Own.Max.z;}
                ex+=Berth;ez+=Berth;double ax=Math.Abs(x)-ex,az=Math.Abs(z)-ez;
                // Close to it already: only the way deeper into it is shut.
                if(ax<0&&az<0){if(ax>az?x*vx<-.05*Math.Abs(x):z*vz<-.05*Math.Abs(z))free=0;continue;}
                double t0=0,t1=free;void Cut(double q,double v,double e){if(Math.Abs(v)<1e-9){if(Math.Abs(q)>=e)t1=-1;return;}double a=(-e-q)/v,c=(e-q)/v;if(a>c)(a,c)=(c,a);t0=Math.Max(t0,a);t1=Math.Min(t1,c);}
                Cut(x,vx,ex);Cut(z,vz,ez);if(t0<t1)free=Math.Min(free,t0);
            }
            return free;
        }
        private static TrafficVector Turned(TrafficVector v,double by){double c=Math.Cos(by),s=Math.Sin(by);return new TrafficVector(v.X*c-v.Z*s,v.X*s+v.Z*c);}
        // Round what stands in the way, on the side that is nearer to where they want to go.
        private void Round(Person p,ref TrafficVector wish,in Goal goal,double left,bool road)
        {
            double pace=wish.Length;if(pace<.15)return;var way=wish*(1/pace);
            void Veers(double to,double slower,ref TrafficVector wish_){p.Veer+=TrafficMath.Clamp(to-p.Veer,-4.5*Dt,4.5*Dt);if(Math.Abs(p.Veer)>.01||slower<1)wish_=Turned(way,p.Veer)*(pace*slower);}
            if(p.ThingCount==0||Lost(p)>16){Veers(0,1,ref wish);return;}double reach=Math.Min(Math.Max(left,.4),pace>2.2?4.5:2.6);
            if(Open(p,way,reach,goal)>=reach){Veers(0,1,ref wish);return;}
            double best=double.MaxValue,free=0,turn=0;int side=0;bool keeps=World.Time<p.AsideUntil;
            for(int k=0;k<=8;k++)for(int s=-1;s<=1;s+=2)
            {
                if(k==0&&s>0)continue;double by=k*.24;var d=Turned(way,s*by);double o=Open(p,d,reach,goal),least=by>.9?Math.Min(reach,1.1):reach,cost=by+2.4*(1-Math.Min(1,o/least))+(o<.35?1.5:0);if(k>0&&keeps&&s!=p.Aside)cost+=1.2;
                if(!road){var at=p.Position+d*Math.Min(Math.Max(o,.3),1.1);if(SpatialCity.Curb(at.X,at.Z,out _,out _)>-.35)cost+=2.2;}
                if(cost<best){best=cost;turn=s*by;free=o;side=k==0?0:s;}
            }
            if(side!=0){p.Aside=side;p.AsideUntil=World.Time+1.3;}Veers(turn,free<.5?.6:1,ref wish);
        }
        private static bool IsBuilding(StaticBoxContact b)=>Math.Max(b.Max.x-b.Min.x,b.Max.z-b.Min.z)>=3;
        private void EnsureLook(Person p)
        {
            if((p.Position-p.ThingsAt).SquareLength<.25&&p.ThingCount>0)return;
            p.ThingsAt=p.Position;
            float from=p.Ride!=null?(float)p.Ride.Ground:0;double y=SpatialCity.Height(p.Position.X,from,p.Position.Z,out _,out _);
            int n=solids.Select(p.Position.X,p.Position.Z,5.4f,p.Things),kept=0;for(int i=0;i<n;i++){var b=solids.Box(p.Things[i]);if(b.Max.y>y+.3&&b.Min.y<y+1.7)p.Things[kept++]=p.Things[i];}p.ThingCount=kept;
        }
        internal double EscapeRoom(Person p,TrafficVector dir,double reach)
        {
            EnsureLook(p);
            double free=reach;
            for(int i=0;i<p.ThingCount;i++)
            {
                var b=solids.Box(p.Things[i]);
                double x=p.Position.X-(b.Min.x+b.Max.x)*.5,z=p.Position.Z-(b.Min.z+b.Max.z)*.5,ex=(b.Max.x-b.Min.x)*.5,ez=(b.Max.z-b.Min.z)*.5,vx=dir.X,vz=dir.Z;
                if(Math.Max(ex,ez)<.4)
                {
                    double r=Berth+(ex+ez)*.55,along=-(x*vx+z*vz);if(along<=0)continue;double past=x*x+z*z-along*along;if(past>=r*r)continue;free=Math.Min(free,Math.Max(0,along-Math.Sqrt(r*r-past)));continue;
                }
                if(b.Own!=null){var at=b.Into(new Vector3((float)x,0,(float)z));var v=b.Into(new Vector3((float)vx,0,(float)vz));x=at.x;z=at.z;vx=v.x;vz=v.z;ex=b.Own.Max.x;ez=b.Own.Max.z;}
                ex+=Berth;ez+=Berth;double ax=Math.Abs(x)-ex,az=Math.Abs(z)-ez;
                if(ax<0&&az<0){if(ax>az?x*vx<0:z*vz<0)return 0;continue;}
                double t0=0,t1=free;void Cut(double q,double v,double e){if(Math.Abs(v)<1e-9){if(Math.Abs(q)>=e)t1=-1;return;}double a=(-e-q)/v,c=(e-q)/v;if(a>c)(a,c)=(c,a);t0=Math.Max(t0,a);t1=Math.Min(t1,c);}
                Cut(x,vx,ex);Cut(z,vz,ez);if(t0<t1)free=Math.Min(free,t0);
            }
            return free;
        }
        // Whatever pushes them, nobody ends up inside a tree or clips through a building wall.
        private void Firm(Person p,in Goal goal)
        {
            if(p.Within)return;
            bool entering=goal.Into!=0||goal.Do==Act.Enter||goal.Do==Act.Shop;
            bool dodge=p.Doing==Doing.Dodge;
            if(dodge)EnsureLook(p);
            for(int i=0;i<p.ThingCount;i++)
            {
                var b=solids.Box(p.Things[i]);
                bool wall=IsBuilding(b);
                if(!wall&&Lost(p)>16)continue;
                if(wall&&entering&&FootWorld.Touch(b,goal.P,.3,out _,out _))continue;
                if(!wall&&!InWay(p,b,goal))continue;
                if(!FootWorld.Touch(b,p.Position,Shoulder,out var out_,out double deep))continue;
                double push=Math.Min(deep,2*Dt);
                p.Position+=out_*push;double into=TrafficVector.Dot(p.Velocity,out_);if(into<0)p.Velocity-=out_*into;
            }
        }
        private double Lost(Person p)=>World.Time-p.LeastAt;
        // Who does not get any nearer tries the other side, and in the end squeezes through.
        private void Nearer(Person p,in Goal goal,double left,bool held)
        {
            if((goal.P-p.Nears).SquareLength>.01||left<p.Least-.3||held){p.Nears=goal.P;p.Least=left;p.LeastAt=World.Time;return;}
            double lost=Lost(p);if(lost>6&&lost-Dt<=6||lost>11&&lost-Dt<=11){p.Aside=p.Aside==0?1:-p.Aside;p.AsideUntil=World.Time+4;}
        }
        // Everybody has a line of their own along a street, and it wanders over the whole pavement.
        private static double Wander(int look,double along)
        {
            double at=along/13+look*.731;double whole=Math.Floor(at),t=at-whole;t=t*t*(3-2*t);
            double Value(double k){double v=Math.Sin(look*12.9898+k*78.233)*43758.5453;return v-Math.Floor(v);}
            return Value(whole)*(1-t)+Value(whole+1)*t;
        }
        private void Spread(Person p,ref TrafficVector wish,in Goal goal,double left)
        {
            if(!goal.Plain||left<4||p.Ride!=null)return;double pace=wish.Length;if(pace<.3)return;
            var b=SpatialCity.BlockAt(p.Position.X,p.Position.Z);if(b==null)return;double inset=-SpatialCity.Curb(p.Position.X,p.Position.Z,out double gx,out double gz);if(inset<.3||inset>b.Walk+.1||-SpatialCity.Curb(goal.P.X,goal.P.Z,out _,out _)>b.Walk+.1)return;
            // Only along the kerb.
            var road=new TrafficVector(gx,gz);var way=wish*(1/pace);double out_=TrafficVector.Dot(way,road);if(Math.Abs(out_)>.4)return;way=(way-road*out_).Normalized;
            double low=b.Walk<3?.85:1.25,high=b.Walk-.48,want=p.Bike!=null&&p.Bike.On?Lane(p,way,road,inset,low,high-.1):low+(high-low)*Wander(p.Look,Math.Abs(way.X)>Math.Abs(way.Z)?p.Position.X:p.Position.Z);
            wish=way*pace-road*(TrafficMath.Clamp((want-inset)*.6,-.3,.3)*pace);
        }
    }
}
