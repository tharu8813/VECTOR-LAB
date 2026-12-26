using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Shared by the .NET harness, the editor and the player.
    public static class AxialForceChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Axial force kernel: "+message);}
        public static void Run(IAxialForceKernel kernel,string name)
        {
            if(kernel==null)throw new ArgumentNullException(nameof(kernel));
            var area=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea);
            RefinedSpatialDrivingSession Create(IAxialForceKernel k)
            {
                var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:area.CreateRoad(),breakable:true,
                    experimentalAbs:true,experimentalTcs:true,obstacles:area.Obstacles);
                s.Rig.Solver.AxialForceKernel=k;return s;
            }
            var a=Create(null);var b=Create(kernel);var x=a.Rig.Solver;var y=b.Rig.Solver;
            int ticks=0,broken=0;
            // Full throttle into the wall: yielding, breaking and debris.
            for(;ticks<780;ticks++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:ticks<620,reverse:ticks>=620);
                a.Step(input);b.Step(input);
                for(int i=0;i<x.NodeCount;i++)
                    Require(Same(x.LocalPosition(i),y.LocalPosition(i))&&Same(x.Velocity(i),y.Velocity(i)),name+" node "+i+" at tick "+ticks);
            }
            Require(x.AxialDampingLoss==y.AxialDampingLoss&&x.AxialPlasticLoss==y.AxialPlasticLoss&&x.FractureEnergyLoss==y.FractureEnergyLoss,name+" energy ledger");
            for(int i=0;i<x.BeamCount;i++)
            {Require(x.IsBroken(i)==y.IsBroken(i)&&x.RestLength(i)==y.RestLength(i),name+" beam "+i);if(x.IsBroken(i))broken++;}
            Require(broken>0&&y.AxialForceKernelPasses>0&&x.AxialForceKernelPasses==0,name+" coverage "+broken);
            Debug.Log("VECTOR LAB AXIAL FORCE KERNEL PASS | "+name+" | "+ticks+" ticks identical | broken beams "+broken);
        }
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
    }
}
