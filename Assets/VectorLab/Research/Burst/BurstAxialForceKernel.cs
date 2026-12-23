using System;
using Unity.Burst;
using UnityEngine;

namespace VectorLab.Research.Burst
{
    // Burst twin of ManagedAxialForceKernel. Strict float mode, same order of
    // operations; the player check requires bit-identical trajectories.
    public sealed unsafe class BurstAxialForceKernel:IAxialForceKernel
    {
        public static readonly BurstAxialForceKernel Instance=new BurstAxialForceKernel();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallForRuntime()=>RefinedSpatialDrivingSession.DefaultAxialForceKernel=Instance;

        public int Run(int start,in AxialForceArrays s,ref double dampingLoss)
        {
            int count=s.Beams.Length;
            if(start>=count)return count;
            fixed(NodeBeamSolver.BeamSpec* beams=s.Beams)
            fixed(Vector3* positions=s.Positions,velocities=s.Velocities,initial=s.Initial,forces=s.Forces,bendAxes=s.BendAxes)
            fixed(float* original=s.Original,rest=s.Rest,bendLengths=s.BendLengths)
            fixed(bool* broken=s.Broken)
            {
                var data=new Kernel.Data
                {
                    Beams=beams,Positions=positions,Velocities=velocities,Initial=initial,Forces=forces,BendAxes=bendAxes,
                    Original=original,Rest=rest,BendLengths=bendLengths,Broken=broken,CacheBend=s.CacheBend?1:0,TrackEnergy=s.TrackEnergy?1:0,Step=s.Step,
                    DampingLoss=dampingLoss,Start=start,Count=count
                };
                int next=Kernel.Run(ref data);dampingLoss=data.DampingLoss;return next;
            }
        }

        [BurstCompile]
        internal static class Kernel
        {
            public struct Data
            {
                public NodeBeamSolver.BeamSpec* Beams;
                public Vector3* Positions,Velocities,Initial,Forces,BendAxes;
                public float* Original,Rest,BendLengths;
                public bool* Broken;
                public int CacheBend,TrackEnergy; // bool fields cannot cross a Burst call
                public float Step;
                public double DampingLoss;
                public int Start,Count;
            }
            [BurstCompile(FloatMode=FloatMode.Strict,FloatPrecision=FloatPrecision.Standard)]
            public static int Run(ref Data d)
            {
                for(int i=d.Start;i<d.Count;i++)
                {
                    if(d.Broken[i])continue;
                    var b=d.Beams[i];
                    Vector3 a=d.Positions[b.A],z=d.Positions[b.B];
                    float dx=z.x-a.x,dy=z.y-a.y,dz=z.z-a.z;
                    float length=(float)Math.Sqrt(dx*dx+dy*dy+dz*dz);
                    float x,y,w;
                    if(length>1e-7f){x=dx/length;y=dy/length;w=dz/length;}
                    else {var initial=d.Initial[i];x=initial.x;y=initial.y;w=initial.z;}
                    float original=d.Original[i],rest=d.Rest[i];
                    float strain=(length-original)/original;
                    if((b.TensionOnly?strain:Math.Abs(strain))>=b.BreakStrain)return i;
                    if(!(b.TensionOnly&&length<=rest))
                    {
                        float excess=Math.Abs((length-rest)/original)-b.YieldStrain;
                        if(excess>0f&&b.PlasticRate>0f)return i;
                    }
                    if(d.CacheBend!=0){d.BendLengths[i]=length;d.BendAxes[i]=new Vector3(x,y,w);}
                    if(b.TensionOnly&&length<=rest)continue;
                    Vector3 va=d.Velocities[b.A],vb=d.Velocities[b.B];
                    float speed=(vb.x-va.x)*x+(vb.y-va.y)*y+(vb.z-va.z)*w;
                    if(d.TrackEnergy!=0)d.DampingLoss+=(double)b.Damping*speed*speed*d.Step;
                    float force=b.Stiffness*(length-rest)+b.Damping*speed;
                    float fx=x*force,fy=y*force,fz=w*force;
                    Vector3 fa=d.Forces[b.A];d.Forces[b.A]=new Vector3(fa.x+fx,fa.y+fy,fa.z+fz);
                    Vector3 fb=d.Forces[b.B];d.Forces[b.B]=new Vector3(fb.x-fx,fb.y-fy,fb.z-fz);
                }
                return d.Count;
            }
        }
    }
}
