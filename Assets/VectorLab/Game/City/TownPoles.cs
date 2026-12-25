using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Traffic;
using Turn=VectorLab.Research.TownPeople.Turn;

namespace VectorLab.Research
{
    // Street lamps and signals that snap off at the foot when a car pushes hard
    // enough, and then fall as stiff bodies onto the ground, houses and cars.
    // The cars themselves do not feel a pole that has come off.
    public sealed class TownPoles
    {
        public const double Dt=1/240.0;
        public sealed class Pole
        {
            public int Number;
            public SpatialCityScenery.Stand Stand;
            // Of the center of mass; the foot is where the pole stood.
            public Vector3 Position,Before,Velocity,Spin;
            public Turn Turned=Turn.None,TurnedBefore=Turn.None;
            public bool Asleep;
            internal Vector3 Middle;
            public Vector3[] Points;
            internal float[] Radii;
            public float Mass,Age;
            internal float Reach,Rest;
            internal readonly float[] Inverse=new float[9];
            internal readonly List<SpatialCityScenery.Building> Walls=new List<SpatialCityScenery.Building>();
            public Vector3 Center=>Middle;
            public Vector3 Foot=>Position-Turned*Middle;
            public Vector3 At(Vector3 local)=>Position+Turned*(local-Middle);
        }
        // How fast a car underneath stops a pole from rocking, 1/s and rad/s2.
        private const float Yield=2.5f,Grip=.8f;
        private struct Hull{public Vector3 Center,Forward,Speed;public float Spin;}
        private readonly IReadOnlyList<SpatialCityScenery.Stand> stands;
        private readonly float[] load;
        private readonly SpatialObstacleField[] fields;
        public readonly List<Pole> Fallen=new List<Pole>();
        private readonly List<Hull> hulls=new List<Hull>();
        private readonly bool[] broken;
        // The hardest blow against the ground or a wall since it was last read, Ns, and where.
        public float Clang{get;private set;}
        public Vector3 ClangAt{get;private set;}
        public float TakeClang(){float c=Clang;Clang=0;return c;}
        public bool IsBroken(int stand)=>broken[stand];
        public TownPoles(params SpatialObstacleField[] fields)
        {this.fields=fields;stands=SpatialCityScenery.Stands;load=new float[stands.Count];broken=new bool[stands.Count];}
        // Pushes fade within a few hundredths of a second, so only a real blow adds up.
        public bool Push(int solid,Vector3 push,double h,SpatialObstacleField extra=null)
        {
            int k=SpatialCityScenery.StandOf(solid);if(k<0||broken[k])return false;
            push.y=0;load[k]=load[k]*(float)Math.Exp(-h/.06)+push.magnitude;
            if(load[k]<stands[k].Limit)return false;
            Break(k,push,extra);return true;
        }
        public Pole Break(int k,Vector3 push,SpatialObstacleField extra=null)
        {
            if(broken[k])throw new InvalidOperationException("Pole is down already");
            broken[k]=true;var s=stands[k];foreach(var f in fields)f.Remove(s.Solid);extra?.Remove(s.Solid);
            var p=new Pole{Number=k,Stand=s};var points=new List<Vector3>();var radii=new List<float>();var masses=new List<float>();
            void Add(Vector3 at,float r,float m){points.Add(at-s.Foot);radii.Add(r);masses.Add(m);}
            foreach(var rod in s.Rods)
            {
                // Tapered steel tubes weigh about in line with their thickness.
                float length=(rod.B-rod.A).magnitude;int n=Math.Max(2,(int)Math.Ceiling(length/.4f)+1);
                for(int i=0;i<n;i++){float t=i/(n-1f),r=rod.Ra+(rod.Rb-rod.Ra)*t;Add(rod.A+(rod.B-rod.A)*t,r,length/n*r*175);}
            }
            foreach(var h in s.Heads)
            {
                var side=Vector3.Cross(Vector3.up,h.Way)*(h.Walkers?.19f:.62f);var c=h.Center-h.Way*.12f;float weight=h.Walkers?4:8;
                foreach(int a in new[]{-1,1})Add(c+side*a,h.Walkers?.12f:.2f,weight);
            }
            if(s.Lantern>=0){var l=SpatialCityScenery.Lanterns[s.Lantern];foreach(int a in new[]{-1,1})Add(l.Head+l.Way*(.38f*a)+Vector3.up*.045f,.05f,5);}
            p.Points=points.ToArray();p.Radii=radii.ToArray();
            for(int i=0;i<points.Count;i++){p.Mass+=masses[i];p.Middle+=points[i]*masses[i];}
            p.Middle=p.Middle/p.Mass;p.Position=p.Before=s.Foot+p.Middle;
            float xx=0,yy=0,zz=0,xy=0,xz=0,yz=0;
            for(int i=0;i<points.Count;i++)
            {
                var d=points[i]-p.Middle;float m=masses[i],own=m*radii[i]*radii[i];p.Reach=Math.Max(p.Reach,d.magnitude+radii[i]);
                xx+=m*(d.y*d.y+d.z*d.z)+own;yy+=m*(d.x*d.x+d.z*d.z)+own;zz+=m*(d.x*d.x+d.y*d.y)+own;xy-=m*d.x*d.y;xz-=m*d.x*d.z;yz-=m*d.y*d.z;
            }
            float a0=yy*zz-yz*yz,a1=xz*yz-xy*zz,a2=xy*yz-xz*yy,det=xx*a0+xy*a1+xz*a2;var q=p.Inverse;
            q[0]=a0/det;q[1]=q[3]=a1/det;q[2]=q[6]=a2/det;q[4]=(xx*zz-xz*xz)/det;q[5]=q[7]=(xy*xz-xx*yz)/det;q[8]=(xx*yy-xy*xy)/det;
            foreach(var b in SpatialCityScenery.Buildings)
                if(b.Solid&&b.X0<p.Position.x+14&&b.X1>p.Position.x-14&&b.Z0<p.Position.z+14&&b.Z1>p.Position.z-14)p.Walls.Add(b);
            // The last push tears the foot loose.
            var kick=push*Math.Min(1,p.Mass*2.5f/Math.Max(1e-3f,push.magnitude));if(push.sqrMagnitude>0)Apply(p,Vector3.up*.5f-p.Middle,kick);
            Fallen.Add(p);return p;
        }
        private static Vector3 Turning(Pole p,Vector3 v)
        {
            var b=p.Turned.Back*v;var q=p.Inverse;
            return p.Turned*new Vector3(q[0]*b.x+q[1]*b.y+q[2]*b.z,q[3]*b.x+q[4]*b.y+q[5]*b.z,q[6]*b.x+q[7]*b.y+q[8]*b.z);
        }
        private static void Apply(Pole p,Vector3 arm,Vector3 j){p.Velocity+=j/p.Mass;p.Spin+=Turning(p,Vector3.Cross(arm,j));}
        public void ClearCars()=>hulls.Clear();
        public void Car(TrafficVector at,double heading,TrafficVector speed,double spin)
        {
            if(Fallen.Count==0)return;
            hulls.Add(new Hull{Center=new Vector3((float)at.X,(float)SpatialCity.Height(at.X,at.Z,out _,out _),(float)at.Z),Forward=new Vector3((float)Math.Cos(heading),0,(float)Math.Sin(heading)),Speed=new Vector3((float)speed.X,0,(float)speed.Z),Spin=(float)spin});
        }
        // One tick of the drive.
        public void Step()
        {
            foreach(var p in Fallen)
            {
                p.Before=p.Position;p.TurnedBefore=p.Turned;p.Age+=(float)(2*Dt);
                if(p.Asleep)
                {
                    foreach(var h in hulls)if(Moves(h)&&Near(h,p)&&Touched(p,h)){p.Asleep=false;p.Rest=0;break;}
                    if(p.Asleep)continue;
                }
                for(int i=0;i<2;i++)Move(p,(float)Dt);
            }
        }
        private static bool Moves(Hull h)=>h.Speed.sqrMagnitude>.04f;
        private static bool Near(Hull h,Pole p){float r=p.Reach+3;var d=h.Center-p.Position;return d.x*d.x+d.z*d.z<r*r;}
        private static bool Touched(Pole p,Hull h){for(int i=0;i<p.Points.Length;i++)if(Inside(h,p.At(p.Points[i]),p.Radii[i],out _,out _))return true;return false;}
        // The outline of a car: body, and a shorter, narrower cabin on top. Low things pass below.
        private static bool Inside(Hull h,Vector3 at,float radius,out Vector3 normal,out float depth)
        {
            normal=Vector3.up;depth=0;var d=at-h.Center;var right=Vector3.Cross(Vector3.up,h.Forward);float x=Vector3.Dot(d,right),z=Vector3.Dot(d,h.Forward),y=d.y;
            if(y<.2f||y>1.5f+radius)return false;bool cabin=y>.95f+radius;
            float half=(cabin?.68f:.93f)+radius,front=(cabin?.95f:2.4f)+radius,rear=(cabin?-1.7f:-2.4f)-radius;
            if(x<-half||x>half||z<rear||z>front)return false;
            // Over the bonnet and the boot the way out is up.
            bool under=z<.95f&&z>-1.7f&&Math.Abs(x)<.68f;float top=(under?1.45f:.95f)+radius-y;depth=top;
            void Try(float room,Vector3 way,ref Vector3 n,ref float best){if(room<best){best=room;n=way;}}
            Try(half-x,right,ref normal,ref depth);Try(x+half,-right,ref normal,ref depth);Try(front-z,h.Forward,ref normal,ref depth);Try(z-rear,-h.Forward,ref normal,ref depth);
            return depth>0;
        }
        private void Touch(Pole p,Vector3 arm,Vector3 normal,float depth,Vector3 moving,float friction,bool settle,bool loud)
        {
            var v=p.Velocity+Vector3.Cross(p.Spin,arm)-moving;float into=Vector3.Dot(v,normal);
            float want=into<-1.5f?-into*.18f:0;var turn=Turning(p,Vector3.Cross(arm,normal));float k=1/p.Mass+Vector3.Dot(Vector3.Cross(turn,arm),normal);
            // Overlap is taken back by moving, not by speed, so that nothing keeps swinging.
            if(settle&&depth>.004f)
            {
                float room=Math.Min(.05f,(depth-.004f)*.2f)/k;p.Position+=normal*(room/p.Mass);Rotate(p,turn*room);
            }
            float j=(want-into)/k;if(j<=0)return;Apply(p,arm,normal*j);
            if(loud&&into<-.8f&&-into/k>Clang){Clang=-into/k;ClangAt=p.Position+arm;}
            v=p.Velocity+Vector3.Cross(p.Spin,arm)-moving;var slide=v-normal*Vector3.Dot(v,normal);float s=slide.magnitude;if(s<1e-4f)return;
            var way=slide/s;turn=Turning(p,Vector3.Cross(arm,way));k=1/p.Mass+Vector3.Dot(Vector3.Cross(turn,arm),way);
            Apply(p,arm,way*-Math.Min(friction*j,s/k));
        }
        private static void Rotate(Pole p,Vector3 by)
        {
            float angle=by.magnitude;if(angle<1e-7f)return;float s=(float)Math.Sin(angle*.5f)/angle;
            var q=new Turn(by.x*s,by.y*s,by.z*s,(float)Math.Cos(angle*.5f))*p.Turned;p.Turned=Turn.Blend(q,q,0);
        }
        private void Move(Pole p,float h)
        {
            p.Velocity+=Vector3.down*(9.81f*h);p.Velocity=p.Velocity*(1-.05f*h);p.Spin=p.Spin*(1-.25f*h);
            bool held=false;Vector3 turning=Vector3.zero;
            for(int pass=0;pass<4;pass++)for(int n=0;n<p.Points.Length;n++)
            {
                // From either end in turn, so that a lying pole does not creep.
                int i=pass%2==0?n:p.Points.Length-1-n;var arm=p.Turned*(p.Points[i]-p.Middle);var at=p.Position+arm;float r=p.Radii[i];
                float ground=at.y<1?(float)SpatialCity.Height(at.x,at.z,out _,out _):0;
                if(at.y-r<ground)Touch(p,arm,Vector3.up,ground+r-at.y,Vector3.zero,.55f,pass==3,pass==0);
                foreach(var b in p.Walls)
                {
                    float x0=at.x-b.X0+r,x1=b.X1+r-at.x,z0=at.z-b.Z0+r,z1=b.Z1+r-at.z;if(x0<=0||x1<=0||z0<=0||z1<=0||at.y>b.Top)continue;
                    var way=Vector3.left;float depth=x0;if(x1<depth){depth=x1;way=Vector3.right;}if(z0<depth){depth=z0;way=Vector3.back;}if(z1<depth){depth=z1;way=Vector3.forward;}
                    Touch(p,arm,way,depth,Vector3.zero,.4f,pass==3,pass==0);
                }
                foreach(var c in hulls)
                    if(Near(c,p)&&Inside(c,at,r,out var normal,out float deep)){held=true;turning=Vector3.down*c.Spin;Touch(p,arm,normal,deep,c.Speed+Vector3.Cross(turning,at-c.Center),.3f,pass==3,pass==0);}
            }
            if(held)
            {
                // The sheet metal below gives and takes up the rocking and the rolling: part with the speed, part like dry friction.
                var rest=p.Spin-turning;float rate=rest.magnitude;p.Spin=turning+rest*(Math.Max(0,rate*(1-Yield*h)-Grip*h)/Math.Max(1e-6f,rate));
            }
            float fast=p.Velocity.magnitude;if(fast>40)p.Velocity=p.Velocity*(40/fast);float round=p.Spin.magnitude;if(round>25){p.Spin=p.Spin*(25/round);round=25;}
            p.Position+=p.Velocity*h;
            Rotate(p,p.Spin*h);
            p.Rest=fast<.2f&&round<.35f?p.Rest+h:0;
            if(p.Rest>1||p.Age>30){p.Asleep=true;p.Velocity=p.Spin=Vector3.zero;}
        }
        // Whether a falling pole comes down on somebody standing there.
        public bool Hits(TrafficVector who,out TrafficVector push)
        {
            push=default;
            foreach(var p in Fallen)
            {
                if(p.Asleep)continue;double dx=who.X-p.Position.x,dz=who.Z-p.Position.z;if(dx*dx+dz*dz>(p.Reach+1)*(p.Reach+1))continue;
                for(int i=0;i<p.Points.Length;i++)
                {
                    var arm=p.Turned*(p.Points[i]-p.Middle);var at=p.Position+arm;if(at.y>1.9f||at.y<.25f)continue;double x=at.x-who.X,z=at.z-who.Z;if(x*x+z*z>.16)continue;
                    var v=p.Velocity+Vector3.Cross(p.Spin,arm);if(v.sqrMagnitude<2.5f)continue;
                    push=new TrafficVector(Math.Max(-3,Math.Min(3,v.x*.5f)),Math.Max(-3,Math.Min(3,v.z*.5f)));return true;
                }
            }
            return false;
        }
    }
}
