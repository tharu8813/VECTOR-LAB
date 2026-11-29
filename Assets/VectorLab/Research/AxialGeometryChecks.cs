using System;
using UnityEngine;

namespace VectorLab.Research
{
    public static class AxialGeometryChecks
    {
        public static void Run(IAxialGeometryKernel kernel)
        {
            bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
            var beams=new[]{
                new NodeBeamSolver.BeamSpec(0,1,1000,0,.01f,.5f,0,0),
                new NodeBeamSolver.BeamSpec(0,2,1000,0,.01f,.5f,0,0),
                new NodeBeamSolver.BeamSpec(1,2,1000,0,.01f,.5f,0,0)};
            var pos=new[]{Vector3.zero,new Vector3(1,2,-3),Vector3.zero};
            var initial=new[]{Vector3.right,Vector3.up,Vector3.forward};
            var broken=new[]{false,false,true};
            var lengths=new[]{-1f,-1f,-1f};var axes=new[]{Vector3.zero,Vector3.zero,Vector3.left};
            var expected=(float[])lengths.Clone();var expectedAxes=(Vector3[])axes.Clone();
            ManagedAxialGeometryKernel.Instance.Evaluate(beams,pos,broken,initial,expected,expectedAxes);
            kernel.Evaluate(beams,pos,broken,initial,lengths,axes);
            for(int i=0;i<beams.Length;i++)
                if(lengths[i]!=expected[i]||!Same(axes[i],expectedAxes[i]))
                    throw new InvalidOperationException("Axial geometry fixture mismatch "+i);
            if(lengths[0]<=0||lengths[1]!=0||!Same(axes[1],Vector3.up)||lengths[2]!=-1||!Same(axes[2],Vector3.left))
                throw new InvalidOperationException("Axial geometry fixture coverage");

            var reference=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            var candidate=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip);
            candidate.Rig.Solver.AxialGeometryKernel=kernel;
            for(int t=0;t<96;t++)
            {
                var input=new RefinedSpatialDrivingSession.Input(gas:t<72,brake:t>=72,steer:t>=36&&t<72?.6f:0);
                reference.Step(input);candidate.Step(input);
                SpatialBenchmarkPlan.RequireAxialParity(reference,candidate);
            }
            if(candidate.Rig.Solver.AxialGeometryBatches<=0||reference.Rig.Solver.AxialGeometryBatches!=0)
                throw new InvalidOperationException("Axial kernel batch coverage");
            reference.Reset();candidate.Reset();
            if(candidate.Rig.Solver.AxialGeometryBatches!=0)
                throw new InvalidOperationException("Axial kernel reset");
            candidate.Rig.Solver.AxialGeometryKernel=null;
            reference.Step(default);candidate.Step(default);
            SpatialBenchmarkPlan.RequireAxialParity(reference,candidate);
            if(candidate.Rig.Solver.AxialGeometryBatches!=0)
                throw new InvalidOperationException("Disabled kernel ran");
            var parallel=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,1,true),
                new NodeBeamSolver.NodeSpec(Vector3.right,1)},new[]{beams[0]},axialGeometryWorkers:2);
            bool rejected=false;
            try{parallel.AxialGeometryKernel=kernel;}catch(InvalidOperationException){rejected=true;}
            if(!rejected)throw new InvalidOperationException("Parallel conflict not rejected");
            Console.WriteLine("VECTOR LAB AXIAL GEOMETRY KERNEL PASS | live, collapsed, broken, driving, reset, disable, worker conflict");
        }
    }
}
