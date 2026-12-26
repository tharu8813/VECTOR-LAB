using System;
using UnityEngine;

namespace VectorLab.Research
{
    // First-stage massless vertical suspension. Synthetic flat-ground
    // support, not an unsprung wheel, raycast tire or production geometry.
    // No new mass, solver topology, persistent loads or PhysX coupling.
    public sealed class RefinedSuspensionSupport
    {
        public enum Corner { FrontLeft,FrontRight,RearLeft,RearRight }
        public const float Gravity=9.81f,SpringRate=35000f,Damping=3500f,MaxCompression=.24f,MaxForce=14000f;
        private static readonly int[,] mounts={{28,39},{29,40},{0,35},{1,36}};
        private readonly RefinedFrontChassis model;
        private readonly Vector3[] rest=new Vector3[4];
        private readonly float[] preload=new float[4];
        public float Spring { get; private set; }
        public float Damper { get; private set; }
        // Towards the springs of another car, so slowly that nothing jumps; share 1 is all the way.
        internal void Ease(CarSpec to,float share){Spring+=(to.SpringRate-Spring)*share;Damper+=(to.Damping-Damper)*share;}
        public float TotalMass { get; }
        public Vector3 RestCenterOfMass { get; }
        public readonly struct Sample
        {
            public readonly Vector3 Mount;
            public readonly float Compression,VerticalSpeed,Force;
            public readonly bool Attached;
            public Sample(Vector3 mount,float compression,float speed,float force,bool attached)
            {Mount=mount;Compression=compression;VerticalSpeed=speed;Force=force;Attached=attached;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        private static int Index(Corner c){int i=(int)c;if(i<0||i>=4)throw new ArgumentOutOfRangeException(nameof(c));return i;}
        public RefinedSuspensionSupport(RefinedFrontChassis model,CarSpec car=null)
        {
            car=car??CarSpec.Sedan;Spring=car.SpringRate;Damper=car.Damping;
            if(model==null||!model.RefineCabinSkin)throw new ArgumentException("Expected refined cabin");
            this.model=model;
            float mass=0;Vector3 moment=Vector3.zero;
            for(int i=0;i<model.NodeCount;i++){var n=model.Node(i);mass+=n.Mass;moment+=n.Position*n.Mass;}
            TotalMass=mass;RestCenterOfMass=moment/mass;
            for(int i=0;i<4;i++)
            {
                var a=model.Node(mounts[i,0]);var b=model.Node(mounts[i,1]);
                if(a.Fixed||b.Fixed)throw new InvalidOperationException("Suspension mount must be mobile");
                rest[i]=(a.Position+b.Position)*.5f;
            }
            float frontZ=(rest[0].z+rest[1].z)*.5f,rearZ=(rest[2].z+rest[3].z)*.5f;
            if(frontZ<=rearZ||rest[1].x<=rest[0].x||rest[3].x<=rest[2].x||
                Mathf.Abs(rest[0].z-rest[1].z)>1e-5f||Mathf.Abs(rest[2].z-rest[3].z)>1e-5f)
                throw new InvalidOperationException("Unsupported rest mount layout");
            float front=(RestCenterOfMass.z-rearZ)/(frontZ-rearZ);
            for(int axle=0;axle<2;axle++)
            {
                int i=axle*2;
                float right=(RestCenterOfMass.x-rest[i].x)/(rest[i+1].x-rest[i].x);
                float load=mass*Gravity*(axle==0?front:1-front);
                if(right<=0||right>=1||front<=0||front>=1)throw new InvalidOperationException("COM outside support polygon");
                preload[i]=load*(1-right)/Spring;preload[i+1]=load*right/Spring;
                if(preload[i]<=0||preload[i+1]<=0||preload[i]>=MaxCompression||preload[i+1]>=MaxCompression)
                    throw new InvalidOperationException("Rest load outside spring travel");
            }
        }
        public int MountNode(Corner c,int slot)=>mounts[Index(c),slot];
        public Vector3 RestMount(Corner c)=>rest[Index(c)];
        public float RestCompression(Corner c)=>preload[Index(c)];
        // Absolute ground elevation in the synthetic rest coordinate system.
        // No tensile support; clamp travel and cap vertical reaction.
        public Sample Evaluate(Corner corner,Func<int,Vector3> position,Func<int,Vector3> velocity,
            float groundHeight=0,bool attached=true)
        {
            int i=Index(corner);
            if(position==null||velocity==null||!Finite(groundHeight))throw new ArgumentException("Invalid suspension sample");
            var p=(position(mounts[i,0])+position(mounts[i,1]))*.5f;
            var v=(velocity(mounts[i,0])+velocity(mounts[i,1]))*.5f;
            if(!Finite(p)||!Finite(v))throw new ArgumentException("Nonfinite suspension pose");
            float raw=rest[i].y+preload[i]+groundHeight-p.y;
            float compression=Mathf.Clamp(raw,0,MaxCompression);
            float force=attached&&raw>0?Mathf.Clamp(Spring*compression-Damper*v.y,0,MaxForce):0;
            return new Sample(p,compression,v.y,force,attached);
        }
        // One outer-tick force sample applied as equal impulses at two mount
        // nodes. Their centroid gives the exact resultant moment. Ground
        // reaction is external; ApplyImpulse records its kinetic work.
        public Vector3 ApplyTick(NodeBeamSolver solver,RefinedComponentGraph graph,float dt,float[] groundHeights,Sample[] output)
        {
            if(solver==null||solver.NodeCount!=model.NodeCount||solver.BeamCount!=model.BeamCount||graph==null||
                !Finite(dt)||dt<=0||dt>1f/60||groundHeights==null||groundHeights.Length!=4||output==null||output.Length!=4)
                throw new ArgumentException("Invalid suspension tick");
            graph.Refresh();
            for(int i=0;i<4;i++)
            {
                bool attached=graph.IsAttached(mounts[i,0])&&graph.IsAttached(mounts[i,1]);
                output[i]=Evaluate((Corner)i,solver.Position,solver.Velocity,groundHeights[i],attached);
            }
            Vector3 total=Vector3.zero;
            for(int i=0;i<4;i++)
            {
                var impulse=Vector3.up*(output[i].Force*dt*.5f);
                solver.ApplyImpulse(mounts[i,0],impulse);solver.ApplyImpulse(mounts[i,1],impulse);
                total+=impulse*2;
            }
            return total;
        }
    }
}
