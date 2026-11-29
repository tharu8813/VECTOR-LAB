using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PredictiveRestingChecks
    {
        private const float H=.001f;
        internal static void Run()
        {
            foreach(bool face in new[]{false,true})
            {
                // Positive clearance permits approach until the end of drift.
                // The predicted constraint must not stop a sphere too early.
                var s=Fixture(face);
                float gap=s.Position(0).z-.2f;
                s.ApplyImpulse(0,Vector3.back*.06f);
                float expected=-gap/H;
                s.Step(H,1,Vector3.zero);
                // The predicted velocity is the drift velocity. At exact
                // tangency the existing inelastic cleanup may stop the node.
                // Float rounding can leave it just outside the surface.
                Near(s.Position(0).z,.2,2e-6,"Predicted end clearance");
                double reaction=(s.StaticConstraintImpulse+s.FaceConstraintSupportImpulse).z;
                double impact=(s.ContactImpulse+s.FaceContactSupportImpulse).z;
                Near(reaction,2*(expected+.03),.0006,"Predictive support impulse");
                bool touched=s.ContactImpulseCount+s.FaceContactImpulseCount>0;
                Near(s.Velocity(0).z,touched?0:expected,3e-4,"Post-cleanup velocity");
                Near(impact,touched?-2*expected:0,.0006,"Cleanup impact impulse");
                Near(s.TotalContactKineticLoss,touched?expected*expected:0,2e-5,"Cleanup kinetic loss");
                Near(s.ExternalContactImpulse.z,2*(s.Velocity(0).z+.03),.0006,"Total support momentum");
                Require(s.CoupledRestingRowCount>0&&s.MaximumContactPenetration()<2e-6,"Approaching contact");
                s.Reset();
                Require(s.PredictiveConstraintMaxTarget==0&&s.CoupledRestingRowCount==0,"Predictive reset");

                // A smaller closing speed cannot reach the surface.
                s.ApplyImpulse(0,Vector3.back*.02f);
                s.Step(H,1,Vector3.zero);
                Near(s.Velocity(0).z,-.01,1e-6,"Free approach velocity");
                Require(s.CoupledRestingRowCount==0&&s.ExternalContactImpulse==Vector3.zero,"No premature reaction");
                s.Reset();
                s.ApplyImpulse(0,Vector3.forward*.06f);
                s.Step(H,1,Vector3.zero);
                Near(s.Velocity(0).z,.03,1e-6,"Separating velocity");
                Require(s.CoupledRestingRowCount==0&&s.ExternalContactImpulse==Vector3.zero,"No adhesion");
            }
            Debug.Log("VECTOR LAB PREDICTIVE RESTING PASS | static and fixed-face gap, free approach, separation");
        }
        private static NodeBeamSolver Fixture(bool face)
        {
            float z=face?0:2;
            return new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,.20002f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(new Vector3(0,0,z),3,true),
                new NodeBeamSolver.NodeSpec(new Vector3(3,0,z),3,true),
                new NodeBeamSolver.NodeSpec(new Vector3(0,3,z),3,true)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),
                contactPlanes:new[]{new StaticPlaneContact(Vector3.forward,face?-2:0,0)},
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3)},
                trackEnergy:true,constrainRestingContact:true,coupledRestingContact:true,
                predictiveRestingContact:true,auditDiscreteStages:true);
        }
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
