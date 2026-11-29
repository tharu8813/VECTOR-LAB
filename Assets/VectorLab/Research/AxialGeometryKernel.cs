using UnityEngine;

namespace VectorLab.Research
{
    // Trusted synchronous kernels: inputs are read-only, output arrays belong
    // to the solver. Write every live beam, leave broken beams untouched.
    public interface IAxialGeometryKernel
    {
        void Evaluate(NodeBeamSolver.BeamSpec[] beams,Vector3[] positions,bool[] broken,
            Vector3[] initialDirections,float[] lengths,Vector3[] axes);
    }

    public sealed class ManagedAxialGeometryKernel:IAxialGeometryKernel
    {
        public static readonly ManagedAxialGeometryKernel Instance=new ManagedAxialGeometryKernel();
        public void Evaluate(NodeBeamSolver.BeamSpec[] beams,Vector3[] positions,bool[] broken,
            Vector3[] initialDirections,float[] lengths,Vector3[] axes)
        {
            for(int i=0;i<beams.Length;i++)
            {
                if(broken[i])continue;
                var b=beams[i];Vector3 delta=positions[b.B]-positions[b.A];
                float length=delta.magnitude;
                lengths[i]=length;
                axes[i]=length>1e-7f?delta/length:initialDirections[i];
            }
        }
    }
}
