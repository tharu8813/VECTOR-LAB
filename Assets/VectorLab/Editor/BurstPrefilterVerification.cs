using System;
using UnityEditor;
using UnityEngine;
using VectorLab.Research;
using VectorLab.Research.Burst;

namespace VectorLab
{
    // Unity-only (not part of the .NET harness): the Burst face-sweep prefilter
    // must give the managed reference's flags and bit-identical trajectories.
    //   Unity.exe -batchmode -nographics -quit -executeMethod VectorLab.BurstPrefilterVerification.Run
    public static class BurstPrefilterVerification
    {
        [MenuItem("Vector Lab/Research/Verify Burst Face Sweep Prefilter")]
        public static void Run()
        {
            RefinedTireDriveChecks.CheckFaceSweepPrefilter(BurstFaceSweepPrefilter.Instance,"burst");
            AxialForceChecks.Run(BurstAxialForceKernel.Instance,"burst",BurstBendForceKernel.Instance);
            int states=0,mismatches=0;
            var session=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            for(int t=0;t<240;t++)
            {
                session.Step(new RefinedSpatialDrivingSession.Input(gas:t<160,brake:t>=160,steer:t>=80&&t<160?.8f:0));
                mismatches+=session.Rig.Solver.CompareFaceSweepPrefilters(ManagedFaceSweepPrefilter.Instance,BurstFaceSweepPrefilter.Instance);
                states++;
            }
            if(mismatches!=0)throw new InvalidOperationException($"Burst prefilter flags differ in {mismatches} groups");
            Debug.Log($"VECTOR LAB BURST PREFILTER PASS | flags identical over {states} driving states | trajectories bit-identical");
        }
    }
}
