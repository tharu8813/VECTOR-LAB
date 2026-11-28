using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class UnifiedSweptContactChecks
    {
        private const float Step=1f/120f;
        internal static void Run()
        {
            foreach(bool box in new[]{false,true})
            {
                var elastic=Fixture(box,1,1.6f);
                elastic.ApplyImpulse(0,Vector3.left*480);
                elastic.Step(Step,1,Vector3.zero);
                Verify(elastic,1.4,1.8,0,240,960,0,box);
                var dissipative=Fixture(box,.5f,1);
                dissipative.ApplyImpulse(0,Vector3.left*480);
                dissipative.Step(Step,1,Vector3.zero);
                Verify(dissipative,.8,1.05,0,120,720,43200,box);
                var reverse=Fixture(box,0,1.6f);
                reverse.ApplyImpulse(1,Vector3.left*480);
                reverse.Step(Step,1,Vector3.zero);
                Verify(reverse,.1,.8,0,0,480,57600,box);
                reverse.Reset();
                Require(reverse.SweptContactCount==0 && reverse.SweptSelfContactCount==0 &&
                    reverse.ExternalContactImpulse==Vector3.zero && reverse.TotalContactKineticLoss==0 &&
                    reverse.TruncatedSelfDriftTime==0,"Unified reset");
            }
            var corridor=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,2,false,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactBoxes:new[]{
                    new StaticBoxContact(new Vector3(-1,-1,-1),new Vector3(-.5f,1,1),1),
                    new StaticBoxContact(new Vector3(.5f,-1,-1),new Vector3(1,1,1),1)},
                selfContactSettings:new SelfContactSettings(1),continuousStaticContact:true,continuousSelfContact:true);
            corridor.ApplyImpulse(0,Vector3.right*9600);
            corridor.Step(Step,1,Vector3.zero);
            Require(corridor.SweptContactCount==32 && corridor.SweptSelfContactCount==0 &&
                corridor.TruncatedSelfDriftTime>0 && corridor.TruncatedDriftTime==0 &&
                corridor.MaximumContactPenetration()<1e-5f,"Unified event budget");
            Near(corridor.MechanicalEnergy(),23040000,10,"Truncated elastic energy");
            Debug.Log("VECTOR LAB UNIFIED SWEPT CONTACT PASS | plane/box to pair, pair to obstacle, impulse and energy");
        }
        private static NodeBeamSolver Fixture(bool box,float restitution,float rear)=>
            new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(Vector3.right*.6f,2,false,.1f),
                new NodeBeamSolver.NodeSpec(Vector3.right*rear,2,false,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),
                contactPlanes:box?null:new[]{new StaticPlaneContact(Vector3.right,0,restitution)},
                contactBoxes:box?new[]{new StaticBoxContact(new Vector3(-1,-1,-1),new Vector3(0,1,1),restitution)}:null,
                selfContactSettings:new SelfContactSettings(1),continuousStaticContact:true,continuousSelfContact:true);
        private static void Verify(NodeBeamSolver s,double x0,double x1,double v0,double v1,double impulse,double loss,bool box)
        {
            Near(s.Position(0).x,x0,.0002,"First position");
            Near(s.Position(1).x,x1,.0002,"Second position");
            Near(s.Velocity(0).x,v0,.002,"First velocity");
            Near(s.Velocity(1).x,v1,.002,"Second velocity");
            Near(s.ExternalContactImpulse.x,impulse,.01,"External impulse");
            Near(s.Momentum().x,-480+impulse,.01,"Momentum ledger");
            Near(s.TotalContactKineticLoss,loss,.2,"Energy loss");
            Near(s.MechanicalEnergy()+s.TotalContactKineticLoss,57600,.2,"Energy ledger");
            Require(s.SweptContactCount==1 && s.SweptSelfContactCount==1 &&
                s.BoxContactImpulseCount==(box?1:0) && s.TruncatedSelfDriftTime==0 &&
                s.MaximumContactPenetration()<1e-5f,"Unified event diagnostics");
        }
        private static void Near(double a,double b,double tolerance,string message)
        { Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}"); }
        private static void Require(bool ok,string message)
        { if(!ok) throw new InvalidOperationException(message); }
    }
}
