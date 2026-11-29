using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class CoupledRestingChecks
    {
        internal static void Run()
        {
            // Sphere touches plane below and triangle above. Each vertex
            // carries -30 N, so both normal reactions must be 90 N.
            var s=new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,.2f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(new Vector3(0,0,.4f),3),
                new NodeBeamSolver.NodeSpec(new Vector3(3,0,.4f),3),
                new NodeBeamSolver.NodeSpec(new Vector3(0,3,.4f),3)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactPlanes:new[]{new StaticPlaneContact(Vector3.forward,0,0)},
                trackEnergy:true,constrainRestingContact:true,
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3)},coupledRestingContact:true);
            for(int i=1;i<4;i++)s.SetLoad(i,Vector3.back*30);
            for(int i=0;i<12;i++)s.Step(1f/120,16,Vector3.zero);
            Require(s.CoupledRestingRowCount>0&&s.CoupledRestingMaxResidual<.005,"Coupled acceleration convergence");
            Require(Math.Abs(s.StaticConstraintImpulse.z-9)<.01,"Coupled support impulse");
            Require((s.Momentum()-Vector3.back*9-s.ExternalContactImpulse).magnitude<.01,"Coupled momentum");
            Require(s.TotalContactKineticLoss<.001&&Math.Abs(s.EnergyBalanceResidual())<.001,"Coupled energy");
            for(int i=0;i<4;i++)Require(s.Velocity(i).magnitude<.001,"Loaded contact drift");
            Require(s.MaximumContactPenetration()<1e-5,"Coupled penetration");
            // Reverse the load: unilateral force cannot pull the triangle
            // back toward the sphere. No artificial adhesion.
            double rows=s.CoupledRestingRowCount;
            for(int i=1;i<4;i++)s.SetLoad(i,Vector3.forward*30);
            s.Step(1f/120,16,Vector3.zero);
            Require(s.CoupledRestingRowCount==rows&&s.Velocity(1).z>.08f,"Unilateral release");
            s.Reset();
            Require(s.CoupledRestingRowCount==0&&s.CoupledRestingMaxResidual==0&&
                s.FaceConstraintWork==0&&s.FaceConstraintSupportImpulse==Vector3.zero,"Coupled reset");
            Debug.Log("VECTOR LAB COUPLED RESTING PASS | 90 N shared support, unilateral release");
        }
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
