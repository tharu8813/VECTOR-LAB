using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Render-only double buffer. No physics state is written, no per-tick
    // array allocation. All body, hub and camera samples share one alpha.
    public sealed class SpatialRenderSnapshots
    {
        private sealed class Frame
        {
            public readonly Vector3[] Nodes;
            public readonly Vector3[] Hubs=new Vector3[4];
            public readonly SpatialWheelPose[] WheelPoses=new SpatialWheelPose[4];
            public readonly float[] Spins=new float[4],SpinSteps=new float[4],Radii=new float[4];
            public Vector3 Center,Heading;
            public float Speed,Steering;
            public long Topology;
            public int Ticks,Guides,DetachedMask;
            public Frame(int count){Nodes=new Vector3[count];}
        }
        private Frame previous,current;
        public bool HasCurrent { get; private set; }
        public bool HasPair { get; private set; }

        public SpatialRenderSnapshots(int nodeCount)
        {
            if(nodeCount<=0)throw new ArgumentOutOfRangeException(nameof(nodeCount));
            previous=new Frame(nodeCount);current=new Frame(nodeCount);
        }
        public void Invalidate(){HasCurrent=false;HasPair=false;}
        public void Capture(RefinedSpatialDrivingSession session,float[] spinAngles)
        {
            if(session==null||spinAngles==null||spinAngles.Length!=4||
                session.Rig.Solver.NodeCount!=current.Nodes.Length)
                throw new ArgumentException("Invalid spatial snapshot source");
            var swap=previous;previous=current;current=swap;
            var rig=session.Rig;var solver=rig.Solver;
            current.Ticks=session.Ticks;current.Topology=solver.TopologyRevision;
            current.Guides=rig.BrokenGuideCount;current.DetachedMask=0;
            current.Center=session.Center;current.Heading=session.Heading;
            current.Speed=session.ForwardSpeed;current.Steering=session.Steering;
            for(int i=0;i<current.Nodes.Length;i++)current.Nodes[i]=solver.Position(i);
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                current.Hubs[i]=rig.HubPosition(c);current.WheelPoses[i]=rig.WheelPose(c);
                current.Spins[i]=spinAngles[i];current.Radii[i]=rig.EffectiveTireRadius(c);
                current.SpinSteps[i]=(float)(rig.AngularSpeed(c)*RefinedSpatialDrivingSession.Dt*Mathf.Rad2Deg);
                if(rig.IsWheelDetached(c))current.DetachedMask|=1<<i;
            }
            // Do not blend across a fracture, guide release, reset, duplicate
            // capture or missing tick. The next continuous tick can blend again.
            HasPair=HasCurrent&&current.Ticks==previous.Ticks+1&&
                current.Topology==previous.Topology&&current.Guides==previous.Guides&&
                current.DetachedMask==previous.DetachedMask;
            HasCurrent=true;
        }
        private float Alpha(float value)
        {
            if(!HasCurrent)throw new InvalidOperationException("No render snapshot");
            if(float.IsNaN(value)||float.IsInfinity(value))throw new ArgumentException("Invalid render alpha");
            return HasPair?Mathf.Clamp01(value):1;
        }
        private static Vector3 Blend(Vector3 a,Vector3 b,float t)=>t<=0?a:t>=1?b:a+(b-a)*t;
        private static float Blend(float a,float b,float t)=>t<=0?a:t>=1?b:a+(b-a)*t;
        private static Vector3 Direction(Vector3 a,Vector3 b,float t)
        {
            if(t<=0)return a;if(t>=1)return b;
            var v=Blend(a,b,t);
            return v.sqrMagnitude>1e-6f?v.normalized:b;
        }
        public Vector3 Node(int i,float alpha)=>Blend(previous.Nodes[i],current.Nodes[i],Alpha(alpha));
        public Vector3 Hub(int i,float alpha)=>Blend(previous.Hubs[i],current.Hubs[i],Alpha(alpha));
        public Vector3 Center(float alpha)=>Blend(previous.Center,current.Center,Alpha(alpha));
        public Vector3 Heading(float alpha)=>Direction(previous.Heading,current.Heading,Alpha(alpha));
        public SpatialWheelPose WheelPose(int i,float alpha)
        {
            float t=Alpha(alpha);
            return t>=1?current.WheelPoses[i]:SpatialWheelPose.Blend(previous.WheelPoses[i],current.WheelPoses[i],t);
        }
        public float Speed(float alpha)=>Blend(previous.Speed,current.Speed,Alpha(alpha));
        public float Steering(float alpha)=>Blend(previous.Steering,current.Steering,Alpha(alpha));
        public float WheelRadius(int i,float alpha)=>Blend(previous.Radii[i],current.Radii[i],Alpha(alpha));
        public float WheelSpin(int i,float alpha)
        {
            float t=Alpha(alpha);
            if(t<=0)return previous.Spins[i];if(t>=1)return current.Spins[i];
            // Preserve real angular travel even if a tick crosses 360 degrees.
            return (previous.Spins[i]+current.SpinSteps[i]*t)%360f;
        }
    }
}
