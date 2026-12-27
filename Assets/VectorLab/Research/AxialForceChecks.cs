using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Shared by the .NET harness, the editor and the player.
    public static class AxialForceChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Axial force kernel: "+message);}
        // The bending joints with a kernel of their own come along where there is one.
        public static void Run(IAxialForceKernel kernel,string name,IBendForceKernel bends=null)
        {
            if(kernel==null)throw new ArgumentNullException(nameof(kernel));
            var area=new RefinedDrivingTrack(RefinedDrivingTrack.Mode.CrashArea);
            RefinedSpatialDrivingSession Create(IAxialForceKernel k,IBendForceKernel b)
            {
                var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:area.CreateRoad(),breakable:true,
                    experimentalAbs:true,experimentalTcs:true,obstacles:area.Obstacles);
                s.Rig.Solver.AxialForceKernel=k;s.Rig.Solver.BendForceKernel=b;return s;
            }
            var a=Create(null,null);var b=Create(kernel,bends);var x=a.Rig.Solver;var y=b.Rig.Solver;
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
            int folded=0;for(int i=0;i<x.BendCount;i++){Require(x.FoldAngle(i)==y.FoldAngle(i),name+" fold "+i);if(x.FoldAngle(i)>0)folded++;}
            Require(x.BendDampingLoss==y.BendDampingLoss&&x.BendPlasticLoss==y.BendPlasticLoss&&x.BendGeometryReuses==y.BendGeometryReuses,name+" bending ledger");
            Require(folded>0&&(bends==null||y.BendForceKernelPasses>0)&&x.BendForceKernelPasses==0,name+" folds "+folded);
            Require(broken>0&&y.AxialForceKernelPasses>0&&x.AxialForceKernelPasses==0,name+" coverage "+broken);
            Debug.Log("VECTOR LAB AXIAL FORCE KERNEL PASS | "+name+" | "+ticks+" ticks identical | broken beams "+broken+" | folded joints "+folded+(bends==null?"":" with their kernel"));
        }
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
    }
}
