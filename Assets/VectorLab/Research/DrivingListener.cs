using System;
using UnityEngine;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // What surrounds the ears of the player: house walls at both sides that send sound back
    // and the three cars that are heard best. Only reads the town and the boxes of a map.
    public sealed class DrivingListener
    {
        // Farther walls answer too late and too softly to matter, farther cars are drowned by the own one.
        public const float WallReach=45,CarReach=90;
        // Lower things let the sound pass over them.
        public const float WallHeight=2;
        private readonly int[] ids=new int[3];private readonly double[] near=new double[3];
        private double wallLeft,wallRight;private bool side;
        public void Reset(){Array.Clear(ids,0,3);wallLeft=wallRight=0;}

        // Metres from a point sideways to the first box, 0 for none.
        public static float Wall(StaticBoxContact[] boxes,Vector3 from,Vector3 way,float reach=WallReach)
        {
            if(boxes==null)return 0;float best=reach;bool met=false;
            foreach(var b in boxes)
            {
                if(b.Max.y-b.Min.y<WallHeight||b.Max.y<from.y)continue;float a=0,e=best;
                bool Cut(float p,float v,float lo,float hi)
                {
                    if(Math.Abs(v)<1e-6f)return p>lo&&p<hi;
                    float t0=(lo-p)/v,t1=(hi-p)/v;if(t0>t1)(t0,t1)=(t1,t0);a=Math.Max(a,t0);e=Math.Min(e,t1);return a<e;
                }
                if(Cut(from.x,way.x,b.Min.x,b.Max.x)&&Cut(from.z,way.z,b.Min.z,b.Max.z)&&a>0){best=a;met=true;}
            }
            return met?best:0;
        }
        public static float TownWall(Vector3 from,Vector3 way,float reach=WallReach)
        {
            from.y=Math.Max(WallHeight,from.y);const float room=.35f;float share=Mathf.Min(SpatialCityScenery.Sight(from,from+way*reach,room),SpatialCityParking.Sight(from,from+way*reach,room));return share<1?share*reach+room:0;
        }
        // Ear and going are the place and the velocity of the listener, ahead is where the car points.
        public void Surround(ref DrivingSynth.State state,CityLife city,StaticBoxContact[] boxes,Vector3 ear,Vector3 going,Vector3 car,Vector3 ahead)
        {
            ahead.y=0;ahead=ahead.sqrMagnitude>1e-6f?ahead.normalized:Vector3.forward;var right=new Vector3(ahead.z,0,-ahead.x);
            // One side a frame is enough: the synthesizer lets them glide.
            side=!side;var way=side?right:right*-1;double wall=city!=null?TownWall(ear,way):Wall(boxes,ear,way);if(side)wallRight=wall;else wallLeft=wall;
            state.Tunnel=0;
            state.WallLeft=wallLeft;state.WallRight=wallRight;
            if(city==null){Array.Clear(ids,0,3);return;}
            state.Tunnel=SpatialCityScenery.TunnelSound(ear,right,out double half,out double offset);
            if(state.Tunnel>0)
            {
                // Keep the ordinary wall probes intact for when the road opens up.
                state.WallLeft=Math.Max(1,half+offset);
                state.WallRight=Math.Max(1,half-offset);
            }
            // Those heard already keep their place unless another one is clearly nearer.
            int a=0,b=0,c=0;double da=CarReach,db=CarReach,dc=CarReach;
            for(int i=0;i<city.Cars.Count;i++)
            {
                var x=city.Cars[i];if(x.Parked||x.Hidden||x.Empty)continue;var p=x.Body.Position;double dx=p.X-ear.x,dz=p.Z-ear.z;if(Math.Abs(dx)>CarReach||Math.Abs(dz)>CarReach)continue;
                double d=Math.Sqrt(dx*dx+dz*dz);int id=i+1;if(ids[0]==id||ids[1]==id||ids[2]==id)d*=.8;
                if(d<da){c=b;dc=db;b=a;db=da;a=id;da=d;}else if(d<db){c=b;dc=db;b=id;db=d;}else if(d<dc){c=id;dc=d;}
            }
            // Everyone stays in the slot they have; the new ones fill the free ones.
            for(int k=0;k<3;k++)if(ids[k]!=a&&ids[k]!=b&&ids[k]!=c)ids[k]=0;
            void Seat(int id){if(id==0||ids[0]==id||ids[1]==id||ids[2]==id)return;for(int k=0;k<3;k++)if(ids[k]==0){ids[k]=id;return;}}
            Seat(a);Seat(b);Seat(c);
            state.NearA=Pass(city,ids[0],ear,going,car,ahead,right);state.NearB=Pass(city,ids[1],ear,going,car,ahead,right);state.NearC=Pass(city,ids[2],ear,going,car,ahead,right);
        }
        private static DrivingSynth.Passer Pass(CityLife city,int id,Vector3 ear,Vector3 going,Vector3 car,Vector3 ahead,Vector3 right)
        {
            if(id<=0||id>city.Cars.Count)return default;
            var entry=city.Cars[id-1];
            CityLife.Pose(entry,city.Alpha,out var p,out _,out var v);
            double x=p.X-car.x,z=p.Z-car.z,ex=p.X-ear.x,ez=p.Z-ear.z,d=Math.Sqrt(ex*ex+ez*ez);
            // Buses and vans carry a deeper diesel/commercial note; passenger cars vary slightly by unit.
            double pitch=entry.Bus!=null?.62:entry.Kind==CityLife.Kind.Van?.82:1+((id%5)-2)*.045;
            return new DrivingSynth.Passer{Id=id,Right=x*right.x+z*right.z,Ahead=x*ahead.x+z*ahead.z,Speed=Math.Sqrt(v.X*v.X+v.Z*v.Z),
                Closing=d<.1?0:-((v.X-going.x)*ex+(v.Z-going.z)*ez)/d,Pitch=pitch};
        }
    }
}
