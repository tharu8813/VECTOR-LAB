using System;
using Unity.Burst;
using UnityEngine;

namespace VectorLab.Research.Burst
{
    // Burst twin of the bending loop of NodeBeamSolver. Strict float mode, same order of operations.
    public sealed unsafe class BurstBendForceKernel:IBendForceKernel
    {
        public static readonly BurstBendForceKernel Instance=new BurstBendForceKernel();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallForRuntime()=>RefinedSpatialDrivingSession.DefaultBendForceKernel=Instance;

        public int Run(int start,in BendForceArrays s,ref double dampingLoss,ref long reuses)
        {
            int count=s.Joints.Length;if(start>=count)return count;
            fixed(NodeBeamSolver.BendJoint* joints=s.Joints)
            fixed(NodeBeamSolver.BeamSpec* beams=s.Beams)
            fixed(Vector3* axes=s.Axes,velocities=s.Velocities,forces=s.Forces)
            fixed(float* lengths=s.Lengths,original=s.Original,angles=s.FoldAngles,limits=s.FoldLimits)
            fixed(double* sines=s.FoldSines,cosines=s.FoldCosines,yields=s.YieldCosines)
            fixed(bool* broken=s.Broken)
            {
                var data=new Kernel.Data
                {
                    Joints=joints,Beams=beams,Axes=axes,Velocities=velocities,Forces=forces,Lengths=lengths,Original=original,FoldAngles=angles,FoldLimits=limits,
                    FoldSines=sines,FoldCosines=cosines,YieldCosines=yields,Broken=broken,TrackEnergy=s.TrackEnergy?1:0,Step=s.Step,DampingLoss=dampingLoss,Reuses=reuses,Start=start,Count=count
                };
                int next=Kernel.Run(ref data);dampingLoss=data.DampingLoss;reuses=data.Reuses;return next;
            }
        }

        [BurstCompile]
        internal static class Kernel
        {
            public struct Data
            {
                public NodeBeamSolver.BendJoint* Joints;
                public NodeBeamSolver.BeamSpec* Beams;
                public Vector3* Axes,Velocities,Forces;
                public float* Lengths,Original,FoldAngles,FoldLimits;
                public double* FoldSines,FoldCosines,YieldCosines;
                public bool* Broken;
                public int TrackEnergy; // bool fields cannot cross a Burst call
                public float Step;
                public double DampingLoss;
                public long Reuses;
                public int Start,Count;
            }
            private static float Clamp(float v)=>v<-1f?-1f:v>1f?1f:v;
            [BurstCompile(FloatMode=FloatMode.Strict,FloatPrecision=FloatPrecision.Standard)]
            public static int Run(ref Data d)
            {
                for(int i=d.Start;i<d.Count;i++)
                {
                    ref var j=ref d.Joints[i];int left=j.Spec.LeftBeam,right=j.Spec.RightBeam;
                    if(d.Broken[left]||d.Broken[right])continue;
                    float la=d.Lengths[left],lc=d.Lengths[right];
                    if(la<.5f*d.Original[left]||lc<.5f*d.Original[right]||!(la>1e-7f&&lc>1e-7f))return i;
                    Vector3 u=d.Axes[left],v=d.Axes[right];
                    if(d.Beams[left].A!=j.B){u.x=-u.x;u.y=-u.y;u.z=-u.z;}
                    if(d.Beams[right].A!=j.B){v.x=-v.x;v.y=-v.y;v.z=-v.z;}
                    float cosine=Clamp(u.x*v.x+u.y*v.y+u.z*v.z);
                    // Perpendicular to each arm in the plane of the joint.
                    float px=v.x-cosine*u.x,py=v.y-cosine*u.y,pz=v.z-cosine*u.z,qx=u.x-cosine*v.x,qy=u.y-cosine*v.y,qz=u.z-cosine*v.z;
                    float ka,kc;
                    if(!(j.Spec.PlasticRate>0||j.Spec.Damping>0))
                    {
                        ka=-j.Spec.Stiffness/la;kc=-j.Spec.Stiffness/lc;
                    }
                    else
                    {
                        float ox=u.x+v.x,oy=u.y+v.y,oz=u.z+v.z,open=ox*ox+oy*oy+oz*oz;float across,along;
                        Vector3 va=d.Velocities[j.A],vb=d.Velocities[j.B],vc=d.Velocities[j.C];
                        if(d.FoldAngles[i]==0&&open<=d.FoldLimits[i]){across=la;along=lc;}
                        else
                        {
                            double half=.5*Math.Sqrt(open);if(half>1)half=1;double rest=Math.Sqrt(1-half*half),sa=2*half*rest,ca=1-2*half*half;
                            double sf=d.FoldSines[i],cf=d.FoldCosines[i];if(j.Spec.PlasticRate>0&&ca*cf+sa*sf<d.YieldCosines[i])return i;
                            float sine=(float)sa;if(!(sine>.002f))sine=.002f;across=la*sine;along=lc*sine;
                            px/=across;py/=across;pz/=across;qx/=along;qy/=along;qz/=along;
                            float rate=(px*(va.x-vb.x)+py*(va.y-vb.y)+pz*(va.z-vb.z))+(qx*(vc.x-vb.x)+qy*(vc.y-vb.y)+qz*(vc.z-vb.z));
                            if(d.TrackEnergy!=0)d.DampingLoss+=(double)j.Spec.Damping*rate*rate*d.Step;
                            float moment=j.Spec.Stiffness*(float)(sa*cf-ca*sf)+j.Spec.Damping*rate;
                            ka=kc=-moment;goto apply;
                        }
                        px/=across;py/=across;pz/=across;qx/=along;qy/=along;qz/=along;
                        float turn=(px*(va.x-vb.x)+py*(va.y-vb.y)+pz*(va.z-vb.z))+(qx*(vc.x-vb.x)+qy*(vc.y-vb.y)+qz*(vc.z-vb.z));
                        float least=.5f*open*(2-.5f*open);if(!(least>4e-6f))least=4e-6f;float drag=j.Spec.Damping*turn/least;
                        if(d.TrackEnergy!=0)d.DampingLoss+=(double)drag*turn*d.Step;
                        ka=kc=-(j.Spec.Stiffness+drag);
                    }
                    apply:
                    d.Reuses++;
                    float ax=ka*px,ay=ka*py,az=ka*pz,cx=kc*qx,cy=kc*qy,cz=kc*qz;
                    Vector3 f=d.Forces[j.A];d.Forces[j.A]=new Vector3(f.x+ax,f.y+ay,f.z+az);
                    f=d.Forces[j.C];d.Forces[j.C]=new Vector3(f.x+cx,f.y+cy,f.z+cz);
                    f=d.Forces[j.B];d.Forces[j.B]=new Vector3(f.x-(ax+cx),f.y-(ay+cy),f.z-(az+cz));
                }
                return d.Count;
            }
        }
    }
}
