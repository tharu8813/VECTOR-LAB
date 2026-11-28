using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class NodeFaceContactChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            Vector3 a=Vector3.zero,b=Vector3.right*3,c=Vector3.up*3,p=new Vector3(1,1,.25f);
            Require(NodeFaceContact.TryGeometry(p,a,b,c,out var g),"Interior projection");
            Near(g.Weights.x,1.0/3,1e-6,"Weight A");
            Near(g.Weights.y,1.0/3,1e-6,"Weight B");
            Near(g.Weights.z,1.0/3,1e-6,"Weight C");
            Near(g.Distance,.25,1e-6,"Signed distance");
            Require(!NodeFaceContact.TryGeometry(new Vector3(2,2,.1f),a,b,c,out _),"Outside face");
            var free=Pair(false);free.ApplyImpulse(0,Vector3.back*6);
            for(int i=0;i<4;i++)free.Step(Step,32,Vector3.zero);
            Near(free.Velocity(0).z,.681818,.002,"Mobile sphere rebound");
            for(int i=1;i<4;i++)Near(free.Velocity(i).z,-.818182,.002,"Distributed vertex impulse");
            Near(free.FaceContactKineticLoss,5.522727,.01,"Contact energy");
            Require((free.Momentum()-Vector3.back*6).magnitude<.001&&
                free.ExternalContactImpulse.magnitude<1e-6,"Internal momentum");
            Require(Math.Abs(free.EnergyBalanceResidual())<.02&&free.MaximumContactPenetration()<1e-5,"Face ledger");
            var fixedFace=Pair(true);fixedFace.ApplyImpulse(0,Vector3.back*6);
            for(int i=0;i<4;i++)fixedFace.Step(Step,32,Vector3.zero);
            Near(fixedFace.Velocity(0).z,1.5,.002,"Fixed face rebound");
            Near(fixedFace.ExternalContactImpulse.z,9,.002,"Fixed face support impulse");
            Near(fixedFace.FaceContactKineticLoss,6.75,.01,"Fixed face energy");
            Require(fixedFace.FaceContactSpec(0).Node==0&&fixedFace.FaceImpulseCount(0)==fixedFace.FaceContactImpulseCount,"Discrete face attribution");
            Near(fixedFace.FaceImpulseMagnitude(0),9,.002,"Discrete scalar impulse");
            Near(fixedFace.FaceQueryImpulse(0).z,9,.002,"Discrete vector impulse");
            Near(fixedFace.FaceKineticLoss(0),6.75,.01,"Discrete attributed loss");
            fixedFace.Reset();
            Require(fixedFace.FaceImpulseCount(0)==0&&fixedFace.FaceImpulseMagnitude(0)==0&&fixedFace.FaceKineticLoss(0)==0&&fixedFace.FaceQueryImpulse(0)==Vector3.zero,"Discrete face diagnostics reset");
            Require(fixedFace.FaceContactImpulseCount==0&&fixedFace.FaceContactKineticLoss==0&&
                fixedFace.ExternalContactImpulse==Vector3.zero,"Face reset");
            bool rejected=false;
            try {var bad=Pair(false);bad.ApplyImpulse(0,Vector3.back*6000);bad.Step(Step,1,Vector3.zero);}
            catch(InvalidOperationException){rejected=true;}
            Require(rejected,"Relative travel guard");

            // Actual A-ring corner positions and one engine sphere, isolated
            // from mount/beam forces so that crossing of the face is exercised.
            var model=new CasedPowertrainChassis();
            var full=model.CreateSolver(firewall:true);
            Require(full.FaceContactCount==16&&full.MaximumContactPenetration()<1e-5,"Full firewall topology");
            var n=model.Node(CasedPowertrainChassis.EngineStart);
            var patch=new NodeBeamSolver(new[]{n,model.Node(14),model.Node(15),model.Node(16),model.Node(17)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,surfaceContacts:new[]{
                    new NodeFaceContact.Spec(0,1,2,4),new NodeFaceContact.Spec(0,1,4,3)});
            patch.ApplyImpulse(0,Vector3.back*(n.Mass*2));
            for(int i=0;i<18;i++)patch.Step(Step,64,Vector3.zero);
            Require(patch.FaceContactImpulseCount>0&&patch.FaceContactKineticLoss>0,"Firewall patch contact");
            Require(patch.Velocity(1).z<-.01&&patch.Velocity(0).z>-2&&
                (patch.Momentum()-Vector3.back*(n.Mass*2)).magnitude<.01,"Firewall patch load transfer");
            Require(patch.MaximumContactPenetration()<1e-4&&Math.Abs(patch.EnergyBalanceResidual())<.1,"Firewall patch ledger");
            Debug.Log($"VECTOR LAB NODE FACE CONTACT PASS | mobile loss {free.FaceContactKineticLoss:F4} J | patch loss {patch.FaceContactKineticLoss:F4} J");
        }
        private static NodeBeamSolver Pair(bool fixedFace)
        {
            return new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,.25f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3,fixedFace),
                new NodeBeamSolver.NodeSpec(Vector3.right*3,3,fixedFace),
                new NodeBeamSolver.NodeSpec(Vector3.up*3,3,fixedFace)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3,.5f)});
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
