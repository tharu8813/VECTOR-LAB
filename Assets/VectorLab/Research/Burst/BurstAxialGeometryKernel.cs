using System;
using Unity.Burst;
using UnityEngine;

namespace VectorLab.Research.Burst
{
    // Geometry only: all constitutive updates and ordered force reductions
    // remain in the original solver. Strict mode is not a substitute for
    // editor/player parity verification.
    public sealed unsafe class BurstAxialGeometryKernel:IAxialGeometryKernel
    {
        public static readonly BurstAxialGeometryKernel Instance=new BurstAxialGeometryKernel();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()=>RefinedSpatialDrivingSession.ExperimentalAxialGeometryKernel=Instance;

        public void Evaluate(NodeBeamSolver.BeamSpec[] beams,Vector3[] positions,bool[] broken,
            Vector3[] initialDirections,float[] lengths,Vector3[] axes)
        {
            if(beams.Length==0)return;
            fixed(NodeBeamSolver.BeamSpec* b=beams)
            fixed(Vector3* p=positions,initial=initialDirections,axis=axes)
            fixed(bool* dead=broken)
            fixed(float* len=lengths)
            {
                var data=new Kernel.Data{Beams=b,Positions=p,Broken=dead,Initial=initial,Lengths=len,Axes=axis,Count=beams.Length};
                Kernel.Evaluate(ref data);
                if(data.NativeCompiled!=1)
                    throw new InvalidOperationException("Burst axial kernel executed managed fallback; native compilation required");
            }
        }

        [BurstCompile]
        internal static class Kernel
        {
            public struct Data
            {
                public NodeBeamSolver.BeamSpec* Beams;
                public Vector3* Positions,Initial,Axes;
                public bool* Broken;
                public float* Lengths;
                public int Count,NativeCompiled;
            }

            // This call is removed only by Burst. Managed fallback must fail
            // the experiment rather than being reported as native timing.
            [BurstDiscard]
            private static void MarkManaged(ref int nativeCompiled)=>nativeCompiled=0;

            [BurstCompile(CompileSynchronously=true,FloatMode=FloatMode.Strict,FloatPrecision=FloatPrecision.Standard)]
            public static void Evaluate(ref Data d)
            {
                d.NativeCompiled=1;
                MarkManaged(ref d.NativeCompiled);
                for(int i=0;i<d.Count;i++)
                {
                    if(d.Broken[i])continue;
                    var b=d.Beams[i];
                    Vector3 a=d.Positions[b.A],z=d.Positions[b.B];
                    float x=z.x-a.x,y=z.y-a.y,w=z.z-a.z;
                    float length=(float)Math.Sqrt(x*x+y*y+w*w);
                    d.Lengths[i]=length;
                    d.Axes[i]=length>1e-7f?new Vector3(x/length,y/length,w/length):d.Initial[i];
                }
            }
        }
    }
}
