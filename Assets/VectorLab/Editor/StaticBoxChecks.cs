using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class StaticBoxChecks
    {
        private const float Step = 1f/120f;
        internal static void Run()
        {
            var box = new StaticBoxContact(-Vector3.one,Vector3.one,.5f);
            var face = box.Resolve(new Vector3(-1.1f,0,0),Vector3.right*4,2,.2f);
            VectorNear(face.Position,new Vector3(-1.2f,0,0),1e-5f,"Face projection");
            VectorNear(face.Velocity,Vector3.left*2,1e-5f,"Face rebound");
            Near(face.KineticLoss,12,1e-5,"Face energy");
            var edgeNormal = new Vector3(1,1,0).normalized;
            var edge = box.Resolve(new Vector3(1.1f,1.1f,0),-edgeNormal*4,2,.2f);
            VectorNear(edge.Position,new Vector3(1,1,0)+edgeNormal*.2f,1e-5f,"Edge projection");
            VectorNear(edge.Velocity,edgeNormal*2,1e-5f,"Edge rebound");
            var cornerNormal = Vector3.one.normalized;
            var corner = box.Resolve(Vector3.one*1.1f,-cornerNormal*4,2,.2f);
            VectorNear(corner.Position,Vector3.one+cornerNormal*.2f,1e-5f,"Corner projection");
            VectorNear(corner.Velocity,cornerNormal*2,1e-5f,"Corner rebound");
            Near(corner.KineticLoss,12,1e-4,"Corner energy");
            var inside = box.Resolve(new Vector3(.9f,0,0),Vector3.left,2,.2f);
            VectorNear(inside.Position,new Vector3(1.2f,0,0),1e-5f,"Inside exit");
            VectorNear(inside.Velocity,Vector3.right*.5f,1e-5f,"Inside response");
            var miss = box.Resolve(new Vector3(1.3f,1.3f,0),Vector3.left,2,.2f);
            Require(miss.Impulse == Vector3.zero && miss.Correction == 0,"False corner hit.");
            var rough = new StaticBoxContact(-Vector3.one,Vector3.one,0,staticFriction:.6f,kineticFriction:.4f);
            var scrape = rough.Resolve(new Vector3(0,1.1f,0),new Vector3(4,-2,0),2,.2f);
            VectorNear(scrape.Velocity,Vector3.right*3.2f,1e-5f,"Box friction");
            Near(scrape.FrictionKineticLoss,5.76,1e-5,"Box friction energy");

            var hit = Single(new Vector3(-2,0,0),box);
            hit.ApplyImpulse(0,Vector3.right*8);
            for (int i=0;i<120;i++) hit.Step(Step,8,Vector3.zero);
            VectorNear(hit.Velocity(0),Vector3.left*2,.001f,"Solver box rebound");
            Near(hit.ExternalContactImpulse.x,-12,.001,"Box impulse");
            Near(hit.TotalContactKineticLoss,12,.001,"Box loss");
            Require(hit.BoxContactImpulseCount==1 && hit.MaximumContactPenetration()<1e-6,"Box diagnostics");
            hit.Reset();
            Require(hit.BoxContactImpulseCount==0 && hit.ContactImpulseCount==0 &&
                hit.ExternalContactImpulse==Vector3.zero && hit.TotalContactKineticLoss==0,"Box reset");

            var bypass = Single(new Vector3(-2,1.3f,0),box);
            bypass.ApplyImpulse(0,Vector3.right*8);
            for (int i=0;i<120;i++) bypass.Step(Step,8,Vector3.zero);
            Require(bypass.BoxContactImpulseCount==0 && bypass.Position(0).x>1.9f,"Finite obstacle bypass failed.");

            // A box face serves as a finite wall for a two-node self-contact stack.
            var wall = new StaticBoxContact(new Vector3(-1,-1,-1),new Vector3(0,1,1));
            var pair = new NodeBeamSolver(new[] {
                new NodeBeamSolver.NodeSpec(Vector3.right*.2f,2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.right*.65f,2,false,.2f)
            },Array.Empty<NodeBeamSolver.BeamSpec>(),
                selfContactSettings:new SelfContactSettings(iterations:16),contactBoxes:new[]{wall});
            pair.ApplyImpulse(1,Vector3.left*6);
            for (int i=0;i<120;i++)
            {
                pair.Step(Step,8,Vector3.zero);
                Near(pair.MechanicalEnergy()+pair.TotalContactKineticLoss,9,.002,"Box/pair energy");
                Require(pair.MaximumContactPenetration()<2e-6,"Box/pair overlap");
            }
            Near(pair.ExternalContactImpulse.x,6,.002,"Box/pair momentum");
            Require(pair.BoxContactImpulseCount>0 && pair.SelfContactImpulseCount>0,"Combined contact missing.");
            bool rejected=false;
            try { Single(Vector3.zero,box); } catch(ArgumentException) { rejected=true; }
            Require(rejected,"Initial box overlap accepted.");
            Debug.Log("VECTOR LAB BOX CONTACT PASS | face, edge, corner, friction, bypass and combined self-contact");
        }

        private static NodeBeamSolver Single(Vector3 p,StaticBoxContact box) =>
            new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(p,2,false,.2f)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),contactBoxes:new[]{box});
        private static void VectorNear(Vector3 a,Vector3 b,float tolerance,string message)
        { Require((a-b).magnitude<=tolerance,message); }
        private static void Near(double a,double b,double tolerance,string message)
        { Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}"); }
        private static void Require(bool ok,string message)
        { if(!ok) throw new InvalidOperationException(message); }
    }
}
