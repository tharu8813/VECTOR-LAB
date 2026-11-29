using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class EnergyLedgerChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            var free=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,2)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true);
            free.ApplyImpulse(0,Vector3.right*2);
            free.ApplyImpulse(0,Vector3.left);
            Near(free.AppliedImpulseWork,.25,1e-6,"Signed impulse work");
            free.SetLoad(0,Vector3.right*4);
            for(int i=0;i<120;i++) free.Step(Step,32,Vector3.down*2);
            Near(free.AppliedLoadWork,6,0.003,"Load work");
            Near(free.GravityWork,4,.003,"Gravity work");
            Require(Math.Abs(free.EnergyBalanceResidual())<.005,"Free force work residual");

            var coarse=Pair(12,.3f,.9f,0,0); var fine=Pair(12,.3f,.9f,0,0);
            RunPair(coarse,2,8);RunPair(fine,2,32);
            Near(fine.AxialDampingLoss,.99837,.003,"Damping reference");
            Require(Math.Abs(fine.EnergyBalanceResidual())<.002 &&
                Math.Abs(fine.EnergyBalanceResidual())<Math.Abs(coarse.EnergyBalanceResidual())*.6,"Damping refinement");
            var plastic=Pair(0,.025f,.9f,20,.4f);RunPair(plastic,8,32);
            Near(plastic.AxialPlasticLoss,15.35893,.08,"Plastic energy");
            Require(Math.Abs(plastic.EnergyBalanceResidual())<.08,"Plastic energy balance");
            var fracture=Pair(0,.005f,.015f,0,0);RunPair(fracture,4,32);
            Require(fracture.IsBroken(0)&&fracture.FractureEnergyLoss>.2,"Fracture release");
            Near(fracture.FractureEnergyLoss,.23922,.02,"Fracture energy reference");
            Require(Math.Abs(fracture.EnergyBalanceResidual())<.03,"Fracture residual");

            // A loaded node at a wall; projection removes temporary spring
            // extension. It is signed numerical work, not physical dissipation.
            var wall=new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(Vector3.zero,2,true),
                new NodeBeamSolver.NodeSpec(Vector3.right,2,false,.1f)},
                new[]{new NodeBeamSolver.BeamSpec(0,1,2000,0,.3f,.9f,0,0)},
                contactPlanes:new[]{new StaticPlaneContact(Vector3.left,-1.1f,0)},trackEnergy:true);
            wall.SetLoad(1,Vector3.right*100);
            for(int i=0;i<120;i++)wall.Step(Step,8,Vector3.zero);
            Require(wall.ContactProjectionEnergy<0&&wall.ContactNormalLoss>0&&
                Math.Abs(wall.AppliedLoadWork)<.01,"Wall projection ledger");
            // This is a nonphysical repeated discrete contact kick loss; the
            // residual must expose it, not be silently forced to zero.
            Require(wall.RestingConstraintNormalLoss>2&&wall.UnclassifiedContactNormalLoss<.02,"Resting kick partition");
            Require(wall.EnergyBalanceResidual()>0,"Contact integration error hidden");
            wall.Reset();
            Require(wall.AppliedImpulseWork==0&&wall.AppliedLoadWork==0&&wall.GravityWork==0&&
                wall.AxialPlasticLoss==0&&wall.AxialDampingLoss==0&&wall.FractureEnergyLoss==0&&
                wall.ContactProjectionEnergy==0&&wall.RestingConstraintNormalLoss==0&&Math.Abs(wall.EnergyBalanceResidual())<1e-8,"Ledger reset");
            var disabled=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,1)},Array.Empty<NodeBeamSolver.BeamSpec>());
            bool rejected=false;
            try {disabled.EnergyBalanceResidual();}catch(InvalidOperationException){rejected=true;}
            Require(rejected,"Disabled ledger returned misleading residual");
            Debug.Log($"VECTOR LAB ENERGY LEDGER PASS | damping residual {coarse.EnergyBalanceResidual():F6} -> {fine.EnergyBalanceResidual():F6} J | plastic {plastic.AxialPlasticLoss:F3} J");
        }
        private static NodeBeamSolver Pair(float damping,float yield,float fracture,float rate,float limit)=>
            new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,2,true),
                new NodeBeamSolver.NodeSpec(Vector3.right,2)},
                new[]{new NodeBeamSolver.BeamSpec(0,1,2000,damping,yield,fracture,rate,limit)},trackEnergy:true);
        private static void RunPair(NodeBeamSolver s,float impulse,int substeps)
        {s.ApplyImpulse(1,Vector3.right*impulse);for(int i=0;i<120;i++)s.Step(Step,substeps,Vector3.zero);}
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
