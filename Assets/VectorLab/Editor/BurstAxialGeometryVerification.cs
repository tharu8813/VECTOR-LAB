using UnityEditor;
using VectorLab.Research;
using VectorLab.Research.Burst;

namespace VectorLab
{
    public static class BurstAxialGeometryVerification
    {
        [MenuItem("Vector Lab/Research/Verify Burst Axial Geometry")]
        public static void Run()
        {
            AxialGeometryChecks.Run(BurstAxialGeometryKernel.Instance);
            UnityEngine.Debug.Log("VECTOR LAB BURST AXIAL GEOMETRY PARITY PASS");
        }
    }
}
