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
                Near(s.Velocity(0).z,expected,3e-4,"Predicted end velocity");
                Near(s.Position(0).z,.2,2e-6,"Predicted end clearance");
                Near(s.ExternalContactImpulse.z,2*(expected+.03),.0006,"Predictive support impulse");
                Require(s.CoupledRestingRowCount>0&&s.MaximumContactPenetration()<2e-6,"Approaching contact");
                Require(s.ContactImpulseCount==0&&s.FaceContactImpulseCount==0||
                    s.TotalContactKineticLoss<1e-7,"No significant cleanup impact");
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
