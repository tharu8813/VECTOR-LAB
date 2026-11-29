using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class SweptSelfContactChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            Require(SweptSpherePair.TryHit(Vector3.zero,Vector3.right*2,Vector3.left*3,.1f,.1f,out var head),"Head-on TOI missing");
            Near(head.Time,.6,1e-6,"Head-on TOI");
            Require((head.Normal-Vector3.right).magnitude<1e-6,"Head-on normal");
            Require(SweptSpherePair.TryHit(Vector3.zero,new Vector3(2,.12f,0),Vector3.left*3,.1f,.1f,out var oblique),"Oblique TOI missing");
            Near(oblique.Time,.6133333333,1e-6,"Oblique TOI");
            Require(!SweptSpherePair.TryHit(Vector3.zero,new Vector3(2,.21f,0),Vector3.left*3,.1f,.1f,out _),"Grazing miss falsely hit");
            Require(!SweptSpherePair.TryHit(Vector3.zero,Vector3.right*.2f,Vector3.right,.1f,.1f,out _),"Separating pair hit");

            var pair=Create(new[]{new NodeBeamSolver.NodeSpec(Vector3.left,2,false,.1f),
                new NodeBeamSolver.NodeSpec(Vector3.right,3,false,.1f)},.5f);
            pair.ApplyImpulse(0,Vector3.right*480); pair.ApplyImpulse(1,Vector3.left*360);
            pair.Step(Step,1,Vector3.zero);
            Near(pair.Velocity(0).x,-84,.001,"Unequal A rebound");
            Near(pair.Velocity(1).x,96,.001,"Unequal B rebound");
            Near(pair.Position(0).x,-.08,.0001,"Unequal A drift");
            Near(pair.Position(1).x,.72,.0001,"Unequal B drift");
            Near(pair.Momentum().x,120,.001,"Pair momentum");
            Near(pair.SelfContactKineticLoss,58320,.1,"Pair kinetic loss");
            Near(pair.MechanicalEnergy()+pair.TotalContactKineticLoss,79200,.1,"Pair energy balance");
            Require(pair.SweptSelfContactCount==1 && pair.TruncatedSelfDriftTime==0,"Pair event count");
            pair.Reset();
            Require(pair.SweptSelfContactCount==0 && pair.SweptSelfCandidateChecks==0 &&
                pair.TruncatedSelfDriftTime==0,"Reset diagnostics");

            var chain=Create(new[]{new NodeBeamSolver.NodeSpec(Vector3.left,2,false,.1f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,2,false,.1f),
                new NodeBeamSolver.NodeSpec(Vector3.right,2,false,.1f)},1);
            chain.ApplyImpulse(0,Vector3.right*480); chain.Step(Step,1,Vector3.zero);
            Require(chain.SweptSelfContactCount==2 && chain.TruncatedSelfDriftTime==0,"Global event chain");
            Near(chain.Velocity(0).x,0,.001,"First node stopped");
            Near(chain.Velocity(1).x,0,.001,"Middle node stopped");
            Near(chain.Velocity(2).x,240,.001,"Third node rebound");
            Near(chain.Position(2).x,1.4,.0001,"Third node remaining drift");
            Near(chain.MechanicalEnergy(),57600,.1,"Elastic chain energy");

            var anchored=Create(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,2,true,.1f),
                new NodeBeamSolver.NodeSpec(Vector3.right,3,false,.1f)},.5f);
            anchored.ApplyImpulse(1,Vector3.left*720); anchored.Step(Step,1,Vector3.zero);
            Require(anchored.Position(0)==Vector3.zero && anchored.Velocity(0)==Vector3.zero,"Anchor moved");
            Near(anchored.Velocity(1).x,120,.001,"Anchor rebound");
            Near(anchored.ExternalContactImpulse.x,1080,.01,"Anchor support impulse");
            Near(anchored.SelfContactKineticLoss,64800,.1,"Anchor energy loss");
            var linked=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.left,2,false,.1f),
                new NodeBeamSolver.NodeSpec(Vector3.right,2,false,.1f)},
                new[]{new NodeBeamSolver.BeamSpec(0,1,100,0,.3f,.9f,0,0)},
                selfContactSettings:new SelfContactSettings(1),continuousSelfContact:true);
            linked.ApplyImpulse(0,Vector3.right*240);
            linked.Step(Step,1,Vector3.zero);
            Require(linked.SweptSelfContactCount==0,"Intact link entered CCD");
            bool rejected=false;
            try { new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.up,2,false,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactPlanes:new[]{new StaticPlaneContact(Vector3.up,0,0)},
                selfContactSettings:new SelfContactSettings(),continuousSelfContact:true); }
            catch(ArgumentException) { rejected=true; }
            Require(rejected,"Static obstacles without static CCD not rejected");
            Debug.Log("VECTOR LAB SWEPT SELF CONTACT PASS | TOI, high-speed momentum, energy, chain and fixed support");
        }
        private static NodeBeamSolver Create(NodeBeamSolver.NodeSpec[] nodes,float e)=>
            new NodeBeamSolver(nodes,Array.Empty<NodeBeamSolver.BeamSpec>(),
                selfContactSettings:new SelfContactSettings(e),continuousSelfContact:true);
        private static void Near(double a,double b,double tolerance,string message)
        { Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}"); }
        private static void Require(bool value,string message)
        { if(!value) throw new InvalidOperationException(message); }
    }
}
