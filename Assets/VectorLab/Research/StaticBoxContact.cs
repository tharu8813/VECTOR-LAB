using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Finite immovable axis-aligned solid box. Sphere centers outside use
    // nearest point on the box; centers inside exit via the nearest face.
    // Discrete endpoint test only, not swept collision detection.
    public sealed class StaticBoxContact
    {
        public Vector3 Min { get; }
        public Vector3 Max { get; }
        public float Restitution { get; }
        public float BounceThreshold { get; }
        public float StaticFriction { get; }
        public float KineticFriction { get; }
        // Of a box that stands for another car. It holds for one tick; zero for everything built.
        public Vector3 Velocity { get; private set; }
        public StaticBoxContact Moving(Vector3 velocity)
        {
            if(!Finite(velocity)||velocity.magnitude>300)throw new ArgumentException("Invalid box velocity.");
            return new StaticBoxContact(Min,Max,Restitution,BounceThreshold,StaticFriction,KineticFriction){Velocity=velocity};
        }

        public StaticBoxContact(Vector3 min, Vector3 max, float restitution = 0,
            float bounceThreshold = .2f, float staticFriction = 0, float kineticFriction = 0)
        {
            if (!Finite(min) || !Finite(max) || !Finite(max-min) ||
                max.x <= min.x || max.y <= min.y || max.z <= min.z ||
                !Finite(restitution) || restitution < 0 || restitution > 1 ||
                !Finite(bounceThreshold) || bounceThreshold < 0 ||
                !Finite(staticFriction) || !Finite(kineticFriction) ||
                kineticFriction < 0 || staticFriction < kineticFriction)
                throw new ArgumentException("Invalid static box.");
            Min = min; Max = max; Restitution = restitution; BounceThreshold = bounceThreshold;
            StaticFriction = staticFriction; KineticFriction = kineticFriction;
        }

        public StaticBoxContact Relative(Vector3 origin)=>
            new StaticBoxContact(Min-origin,Max-origin,Restitution,BounceThreshold,StaticFriction,KineticFriction){Velocity=Velocity};

        // Restrict the shortcut to ordinary bounded coordinates. Extreme
        // or invalid inputs must follow Geometry's original validation path.
        private static bool Bounded(Vector3 p) =>
            Math.Abs(p.x)<=1000000f&&Math.Abs(p.y)<=1000000f&&Math.Abs(p.z)<=1000000f;

        internal bool RejectSeparated(Vector3 p,Vector3 v,float mass,float radius,
            bool trackStart,Vector3 start)
        {
            if(!Bounded(p)||!Bounded(Min)||!Bounded(Max)||
                !Finite(v)||!Finite(mass)||mass<=0||!Finite(radius)||radius<0||
                (trackStart&&!Bounded(start)))return false;
            // Use the same rounded component subtraction as Geometry.
            // One axis strictly outside the radius certifies positive
            // clearance. Equality (including touching) takes exact path.
            return Min.x-p.x>radius||p.x-Max.x>radius||
                Min.y-p.y>radius||p.y-Max.y>radius||
                Min.z-p.z>radius||p.z-Max.z>radius;
        }

        public float Clearance(Vector3 position, float radius) => Geometry(position, radius).Clearance;

        private (float Clearance, Vector3 Normal) Geometry(Vector3 p, float radius)
        {
            if (!Finite(p) || !Finite(radius) || radius < 0)
                throw new ArgumentException("Invalid box contact geometry.");
            Vector3 nearest = new Vector3(Mathf.Clamp(p.x,Min.x,Max.x),
                Mathf.Clamp(p.y,Min.y,Max.y),Mathf.Clamp(p.z,Min.z,Max.z));
            Vector3 delta = p-nearest;
            // Distinguish inside from tiny exterior offsets without a distance epsilon.
            if (delta.x != 0 || delta.y != 0 || delta.z != 0)
            {
                double length = Math.Sqrt((double)delta.x*delta.x + (double)delta.y*delta.y + (double)delta.z*delta.z);
                if (double.IsInfinity(length) || length > float.MaxValue)
                    throw new InvalidOperationException("Box separation outside research envelope.");
                Vector3 n = new Vector3((float)(delta.x/length),(float)(delta.y/length),(float)(delta.z/length));
                return ((float)(length-radius),n);
            }
            // Deterministic tie-breaking: -X,+X,-Y,+Y,-Z,+Z.
            float distance = p.x-Min.x; Vector3 normal = Vector3.left;
            if (Max.x-p.x < distance) { distance=Max.x-p.x; normal=Vector3.right; }
            if (p.y-Min.y < distance) { distance=p.y-Min.y; normal=Vector3.down; }
            if (Max.y-p.y < distance) { distance=Max.y-p.y; normal=Vector3.up; }
            if (p.z-Min.z < distance) { distance=p.z-Min.z; normal=Vector3.back; }
            if (Max.z-p.z < distance) { distance=Max.z-p.z; normal=Vector3.forward; }
            return (-distance-radius,normal);
        }

        // Only flat face interiors: no support force on rounded edge/corner
        // regions, and no artificial attachment to the edge of a finite face.
        internal bool TryRestingFace(Vector3 p,float radius,float tolerance,out Vector3 normal)
        {
            normal=Vector3.zero;
            if(Mathf.Abs(Clearance(p,radius))>tolerance) return false;
            for(int axis=0;axis<3;axis++)
            {
                int j=(axis+1)%3,k=(axis+2)%3;
                if(p[j]<=Min[j]+tolerance||p[j]>=Max[j]-tolerance||
                    p[k]<=Min[k]+tolerance||p[k]>=Max[k]-tolerance) continue;
                if(Mathf.Abs(p[axis]-(Min[axis]-radius))<=tolerance)
                {normal[axis]=-1;return true;}
                if(Mathf.Abs(p[axis]-(Max[axis]+radius))<=tolerance)
                {normal[axis]=1;return true;}
            }
            return false;
        }

        public StaticPlaneContact.Result Resolve(Vector3 position, Vector3 velocity,
            float mass, float radius, bool allowRestitution = true)
        {
            if (!Finite(velocity) || !Finite(mass) || mass <= 0)
                throw new ArgumentException("Invalid box contact state.");
            var geometry = Geometry(position,radius);
            return StaticPlaneContact.ResolveNormal(position,velocity,mass,geometry.Clearance,
                geometry.Normal,Restitution,BounceThreshold,StaticFriction,KineticFriction,allowRestitution);
        }

        private static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);
        private static bool Finite(Vector3 v) => Finite(v.x) && Finite(v.y) && Finite(v.z);
    }
}
