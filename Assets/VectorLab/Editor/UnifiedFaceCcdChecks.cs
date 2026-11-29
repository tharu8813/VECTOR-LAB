using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class UnifiedFaceCcdChecks
    {
        internal static void Run()
        {
            foreach(bool fixedFace in new[]{true,false})
            {
                var s=Pair(fixedFace);
                s.ApplyImpulse(0,Vector3.back*80);
                s.Step(.1f,1,Vector3.zero);
                Near(s.Velocity(0).z,fixedFace?20:9.090909,.005,"Swept face rebound");
                Near(s.FaceContactKineticLoss,fixedFace?1200:981.81818,.1,"Swept face loss");
                Require(s.SweptFaceContactCount==1&&s.SweptFaceUncertainCount==0&&s.TruncatedFaceDriftTime==0,"Face event count");
                Near(s.Position(0).z,fixedFace?1.3:.7,.0002,"Swept remaining drift");
                if(!fixedFace)
                    for(int i=1;i<4;i++)Near(s.Velocity(i).z,-10.909091,.005,"Moving vertex response");
                Require((s.Momentum()-Vector3.back*80-s.ExternalContactImpulse).magnitude<.02&&
                    Math.Abs(s.EnergyBalanceResidual())<.2&&s.MaximumContactPenetration()<1e-5,"Swept face ledger");
                Require(s.FaceImpulseCount(0)==1&&s.FaceImpulseCount(0)==s.FaceContactImpulseCount,"Swept face attribution");
                Near(s.FaceQueryImpulse(0).z,fixedFace?120:98.181818,.02,"Swept query impulse");
                Near(s.FaceImpulseMagnitude(0),fixedFace?120:98.181818,.02,"Swept scalar impulse");
                Near(s.FaceKineticLoss(0),s.FaceContactKineticLoss,.001,"Swept loss attribution");
                s.Reset();Require(s.FaceImpulseCount(0)==0&&s.FaceImpulseMagnitude(0)==0&&s.FaceKineticLoss(0)==0&&s.FaceQueryImpulse(0)==Vector3.zero,"Swept diagnostics reset");
                Require(s.SweptFaceContactCount==0&&s.SweptFaceQueryCount==0&&s.TruncatedFaceDriftTime==0,"CCD reset");
            }

            // Independent pair event at .4 of step, face at .45, upper plane
            // after rebound at .925. All nodes advance on the same clock.
            var combined=new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,2),2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3,true),
                new NodeBeamSolver.NodeSpec(Vector3.right*3,3,true),
                new NodeBeamSolver.NodeSpec(Vector3.up*3,3,true),
                new NodeBeamSolver.NodeSpec(new Vector3(8,1,0),2,false,.1f),
                new NodeBeamSolver.NodeSpec(new Vector3(9,1,0),3,true,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactPlanes:new[]{new StaticPlaneContact(Vector3.back,-2.3f,1)},
                selfContactSettings:new SelfContactSettings(1),continuousStaticContact:true,continuousSelfContact:true,
                trackEnergy:true,surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3,1)},continuousFaceContact:true);
            combined.ApplyImpulse(0,Vector3.back*80);combined.ApplyImpulse(4,Vector3.right*40);
            combined.Step(.1f,1,Vector3.zero);
            Near(combined.Position(0).z,1.8,.0003,"Face then plane position");
            Near(combined.Velocity(0).z,-40,.003,"Face then plane velocity");
            Near(combined.Position(4).x,7.6,.0003,"Earlier pair position");
            Near(combined.Velocity(4).x,-20,.003,"Earlier pair velocity");
            Require(combined.SweptFaceContactCount==1&&combined.SweptSelfContactCount==1&&combined.SweptContactCount==1&&
                combined.TruncatedSelfDriftTime==0&&combined.TruncatedFaceDriftTime==0,"Combined event counts");
            Require(Math.Abs(combined.EnergyBalanceResidual())<.2&&
                (combined.Momentum()-new Vector3(40,0,-80)-combined.ExternalContactImpulse).magnitude<.02,"Combined ledger");

            var grazing=new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(-.2f,0,2),2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3,true),
                new NodeBeamSolver.NodeSpec(Vector3.right*3,3,true),
                new NodeBeamSolver.NodeSpec(Vector3.up*3,3,true)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3)},
                continuousFaceContact:true);
            grazing.ApplyImpulse(0,Vector3.back*80);
            bool stopped=false;
            try{grazing.Step(.1f,1,Vector3.zero);}catch(InvalidOperationException){stopped=true;}
            Require(stopped&&grazing.SweptFaceUncertainCount>0&&grazing.TruncatedFaceDriftTime>0&&
                grazing.Position(0).z>0,"Grazing fail closed");
            var chassis=new CasedPowertrainChassis().CreateSolver(continuous:true,firewall:true);
            Require(chassis.FaceContactCount==16,"Firewall CCD configuration");
            Debug.Log("VECTOR LAB UNIFIED FACE CCD PASS | moving face, static, pair and uncertainty");
        }
        private static NodeBeamSolver Pair(bool fixedFace)=>new NodeBeamSolver(new[]{
            new NodeBeamSolver.NodeSpec(new Vector3(1,1,2),2,false,.2f),
            new NodeBeamSolver.NodeSpec(Vector3.zero,3,fixedFace),
            new NodeBeamSolver.NodeSpec(Vector3.right*3,3,fixedFace),
            new NodeBeamSolver.NodeSpec(Vector3.up*3,3,fixedFace)},
            Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,
            surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3,.5f)},continuousFaceContact:true);
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
