using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class SweptContactChecks
    {
        private const float Step=1f/120;
        internal static void Run()
        {
            var thin=new StaticBoxContact(new Vector3(-.025f,-1,-1),new Vector3(.025f,1,1),.5f);
            Require(SweptBoxContact.TryHit(thin,Vector3.left*2,Vector3.right*4,.1f,out var face),"Thin face missed");
            Near(face.Time,.46875,1e-6,"Face TOI");
            Require((face.Normal-Vector3.left).magnitude<1e-5f,"Face normal");
            Require(SweptBoxContact.TryHit(thin,new Vector3(-2,1.06f,0),Vector3.right*4,.1f,out var edge),"Edge missed");
            Near(edge.Time,.47375,1e-6,"Edge TOI");
            Require(SweptBoxContact.TryHit(thin,new Vector3(-2,1.06f,1.06f),Vector3.right*4,.1f,out var corner),"Corner missed");
            Near(corner.Time,.48052124,1e-6,"Corner TOI");
            Require(!SweptBoxContact.TryHit(thin,new Vector3(-2,1.08f,1.08f),Vector3.right*4,.1f,out _),
                "Inflated slab false corner hit");
            Require(!SweptBoxContact.TryHit(thin,new Vector3(-.125f,0,0),Vector3.left,.1f,out _),"Separating contact");

            var discrete=Single(false,thin);
            var swept=Single(true,thin);
            foreach(var s in new[]{discrete,swept})
            { s.ApplyImpulse(0,Vector3.right*960); s.Step(Step,1,Vector3.zero); }
            Require(discrete.Position(0).x>1.9f && discrete.BoxContactImpulseCount==0,"Discrete tunneling fixture");
            Near(swept.Position(0).x,-1.1875,.0001,"Remaining drift after impact");
            Near(swept.Velocity(0).x,-240,.001,"Swept rebound");
            Near(swept.ExternalContactImpulse.x,-1440,.01,"Swept impulse");
            Near(swept.TotalContactKineticLoss,172800,.1,"Swept kinetic loss");
            Near(swept.MechanicalEnergy()+swept.TotalContactKineticLoss,230400,.1,"Swept energy balance");
            Require(swept.SweptContactCount==1 && swept.TruncatedDriftTime==0,"Swept event diagnostics");
            swept.Reset();
            Require(swept.SweptContactCount==0 && swept.TruncatedDriftTime==0,"Swept reset");

            var left=new StaticBoxContact(new Vector3(-1,-1,-1),new Vector3(-.5f,1,1),1);
            var right=new StaticBoxContact(new Vector3(.5f,-1,-1),new Vector3(1,1,1),1);
            var corridor=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.zero,2,false,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactBoxes:new[]{right,left},continuousStaticContact:true);
            corridor.ApplyImpulse(0,Vector3.right*504);
            corridor.Step(Step,1,Vector3.zero);
            Require(corridor.SweptContactCount==3 && corridor.TruncatedDriftTime==0,"Multiple hits");
            Near(corridor.Position(0).x,.3,.0001,"Multi-hit position");
            Near(corridor.Velocity(0).x,-252,.001,"Multi-hit velocity");
            Near(corridor.TotalContactKineticLoss,0,.001,"Elastic multiple hit loss");
            corridor.Reset();
            corridor.ApplyImpulse(0,Vector3.right*9600);
            corridor.Step(Step,1,Vector3.zero);
            Require(corridor.SweptContactCount==8 && corridor.TruncatedDriftTime>0 &&
                corridor.MaximumContactPenetration()<1e-5f,"Event budget safety");

            var floor=new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.up,2,false,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),
                contactPlanes:new[]{new StaticPlaneContact(Vector3.up,0,.5f)},continuousStaticContact:true);
            floor.ApplyImpulse(0,Vector3.down*480); floor.Step(Step,1,Vector3.zero);
            Near(floor.Position(0).y,.65,.0001,"Swept plane remaining drift");
            Near(floor.Velocity(0).y,120,.001,"Swept plane rebound");
            Debug.Log("VECTOR LAB SWEPT CONTACT PASS | thin box, rounded corners, multi-hit and bounded drift");
        }
        private static NodeBeamSolver Single(bool continuous,StaticBoxContact box)=>
            new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(Vector3.left*2,2,false,.1f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactBoxes:new[]{box},continuousStaticContact:continuous);
        private static void Near(double a,double b,double tolerance,string message)
        { Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}"); }
        private static void Require(bool value,string message)
        { if(!value) throw new InvalidOperationException(message); }
    }
}
