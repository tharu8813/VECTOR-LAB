using UnityEngine;

namespace VectorLab.Research
{
    public struct BendForceArrays
    {
        public NodeBeamSolver.BendJoint[] Joints;
        public Vector3[] Axes,Velocities,Forces;
        public float[] Lengths,Original,FoldAngles,FoldLimits;
        public double[] FoldSines,FoldCosines,YieldCosines;
        public NodeBeamSolver.BeamSpec[] Beams;
        public bool[] Broken;
        public bool TrackEnergy;
        public float Step;
    }
    // Forces of the bending joints from index start on, in order, with the lengths and directions the axial forces left behind.
    // Returns the first joint that must fold further, has collapsed or has no direction, untouched, or the joint count: the
    // solver does that one itself. Same order of operations, so the results are the same to the last bit.
    public interface IBendForceKernel
    {
        int Run(int start,in BendForceArrays data,ref double dampingLoss,ref long reuses);
    }
}
