using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class RestingVelocityChecks
    {
        internal static void Run()
        {
            var s=new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,.2f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(new Vector3(0,0,.4f),3),
                new NodeBeamSolver.NodeSpec(new Vector3(3,0,.4f),3),
                new NodeBeamSolver.NodeSpec(new Vector3(0,3,.4f),3)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactPlanes:new[]{new StaticPlaneContact(Vector3.forward,0,0)},
                trackEnergy:true,constrainRestingContact:true,
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3)},coupledRestingContact:true,
                velocityRestingContact:true,auditDiscreteStages:true);
            for(int i=1;i<4;i++)s.SetLoad(i,Vector3.back*30);
            for(int i=0;i<12;i++)s.Step(1f/120,128,Vector3.zero);
            Require(s.VelocityConstraintRows>0&&s.VelocityConstraintMaxResidual<1e-5,"Velocity row convergence");
            Near(s.VelocityConstraintSupportImpulse.z,9,.01,"Support impulse");
            Require((s.Momentum()-Vector3.back*9-s.ExternalContactImpulse).magnitude<.01,"Velocity momentum");
            for(int i=0;i<4;i++)Require(s.Velocity(i).magnitude<1e-4,"Loaded velocity drift");
            // Splitting the kick and inelastic velocity projection introduces
            // O(h) artificial loss even at rest. It is measured, not erased.
            Near(s.VelocityConstraintKineticLoss,.0029296875,.0002,"Kick projection loss");
            Near(s.StageResidualSum,s.EnergyBalanceResidual(),1e-4,"Stage reconstruction");
            Require(Math.Abs(s.EnergyBalanceResidual())<.004&&s.MaximumContactPenetration()<1e-5,"Loaded energy envelope");
            long rows=s.VelocityConstraintRows;
            for(int i=1;i<4;i++)s.SetLoad(i,Vector3.forward*30);
            s.Step(1f/120,128,Vector3.zero);
            Require(s.VelocityConstraintRows==rows&&s.Velocity(1).z>.08f,"No adhesion");
            s.Reset();Require(s.VelocityConstraintRows==0&&s.VelocityConstraintKineticLoss==0&&
                s.VelocityConstraintSupportImpulse==Vector3.zero&&s.StageResidualSum==0,"Velocity reset");
            Debug.Log("VECTOR LAB RESTING VELOCITY PASS | projected velocity and stage audit");
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
