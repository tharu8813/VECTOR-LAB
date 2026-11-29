using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class NodeFaceBoundaryChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            Vector3 a=Vector3.zero,b=Vector3.right*3,c=Vector3.up*3;
            var edge=NodeFaceContact.ClosestGeometry(new Vector3(1.5f,-.15f,.2f),a,b,c);
            Require(edge.Kind==NodeFaceContact.Feature.Edge,"Edge classification");
            Near(edge.Distance,.25,1e-6,"Edge distance");
            Near(edge.Weights.x,.5,1e-6,"Edge A weight");Near(edge.Weights.y,.5,1e-6,"Edge B weight");
            Require((edge.Normal-new Vector3(0,-.6f,.8f)).magnitude<1e-5,"Edge normal");
            var corner=NodeFaceContact.ClosestGeometry(new Vector3(-.15f,-.2f,0),a,b,c);
            Require(corner.Kind==NodeFaceContact.Feature.Vertex&&corner.Weights==Vector3.right,"Vertex classification");
            Near(corner.Distance,.25,1e-6,"Vertex distance");
            var rot=Quaternion.Euler(32,17,49);var shift=new Vector3(4,-3,5);
            var rotated=NodeFaceContact.ClosestGeometry(rot*new Vector3(1.5f,-.15f,.2f)+shift,
                rot*a+shift,rot*b+shift,rot*c+shift);
            Near(rotated.Distance,.25,1e-5,"Rigid geometry distance");
            Require((rotated.Normal-rot*edge.Normal).magnitude<1e-5,"Rigid normal");
            var reversed=NodeFaceContact.ClosestGeometry(new Vector3(1.5f,-.15f,.2f),c,b,a);
            Require((reversed.Point-edge.Point).magnitude<1e-6,"Winding invariant closest point");
            Impact(new Vector3(1.5f,-.15f,.2f),edge.Normal,true,3,1);
            Impact(new Vector3(-.15f,-.2f,0),corner.Normal,true,3,1);
            Impact(new Vector3(1.5f,-.15f,.2f),edge.Normal,false,2.25,.25f);
            Seam(.02f);Seam(0);
            var full=new CasedPowertrainChassis().CreateSolver(firewall:true);
            Require(full.FacePatchCount==8&&full.FaceContactCount==16,"Firewall patch grouping");
            bool rejected=false;
            try {Pair(new Vector3(1.5f,-.06f,.08f),true);}
            catch(ArgumentException){rejected=true;}
            Require(rejected,"Initial edge overlap rejection");
            Debug.Log("VECTOR LAB NODE FACE BOUNDARY PASS | edge, vertex, moving support and shared seam");
        }
        private static NodeBeamSolver Pair(Vector3 p,bool fixedFace)
        {
            return new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(p,2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3,fixedFace),
                new NodeBeamSolver.NodeSpec(Vector3.right*3,3,fixedFace),
                new NodeBeamSolver.NodeSpec(Vector3.up*3,3,fixedFace)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3,.5f)});
        }
        private static void Impact(Vector3 p,Vector3 normal,bool fixedFace,double loss,float outgoing)
        {
            var s=Pair(p,fixedFace);s.ApplyImpulse(0,-4*normal);
            for(int i=0;i<4;i++)s.Step(Step,64,Vector3.zero);
            Near(Vector3.Dot(s.Velocity(0),normal),outgoing,.003,"Boundary rebound");
            Near(s.FaceContactKineticLoss,loss,.01,"Boundary energy loss");
            Require(s.FaceContactImpulseCount==1,"Unexpected duplicate boundary impulse");
            Require((s.Momentum()+4*normal-s.ExternalContactImpulse).magnitude<.002,"Boundary momentum ledger");
            if(!fixedFace)
            {
                Near(Vector3.Dot(s.Velocity(1),normal),-.75,.003,"Mobile edge A");
                Near(Vector3.Dot(s.Velocity(2),normal),-.75,.003,"Mobile edge B");
                Require(s.Velocity(3).magnitude<1e-6,"Unused vertex impulse");
            }
            Require(Math.Abs(s.EnergyBalanceResidual())<.02&&s.MaximumContactPenetration()<1e-5,"Boundary ledger");
        }
        private static void Seam(float offset)
        {
            // First triangle lies across the shared diagonal from the
            // sphere's projected center. Closest patch selection must not
            // let that triangle's edge create a false lateral impulse.
            var s=new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1+offset,.25f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3,true),
                new NodeBeamSolver.NodeSpec(new Vector3(2,0,0),3,true),
                new NodeBeamSolver.NodeSpec(new Vector3(2,2,0),3,true),
                new NodeBeamSolver.NodeSpec(new Vector3(0,2,0),3,true)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,surfaceContacts:new[]{
                    new NodeFaceContact.Spec(0,1,2,3,.5f,patch:0),
                    new NodeFaceContact.Spec(0,1,3,4,.5f,patch:0)});
            Require(s.FacePatchCount==1,"Shared seam grouping");
            s.ApplyImpulse(0,Vector3.back*4);
            for(int i=0;i<4;i++)s.Step(Step,32,Vector3.zero);
            Require(s.FaceContactImpulseCount==1,"Shared seam duplicate impulse");
            Require(Math.Abs(s.Velocity(0).x)<1e-5&&Math.Abs(s.Velocity(0).y)<1e-5,"False seam lateral impulse");
            Near(s.Velocity(0).z,1,.002,"Seam rebound");
            Near(s.FaceContactKineticLoss,3,.01,"Seam loss");
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
