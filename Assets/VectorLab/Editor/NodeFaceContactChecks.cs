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
            BoundsChecks();
            LocalEnergyChecks();
            TravelCacheChecks();
            SharedBoundsCacheChecks();
            Debug.Log($"VECTOR LAB NODE FACE CONTACT PASS | mobile loss {free.FaceContactKineticLoss:F4} J | patch loss {patch.FaceContactKineticLoss:F4} J");
        }
        private static void SharedBoundsCacheChecks()
        {
            // One far query and two opposing mobile queries share an
            // ordered triangle. Earlier contact can move its vertices
            // before a later query in the same sweep.
            NodeBeamSolver Make(bool cache)=>new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,2),2,false,.2f),
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,.25f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,-.25f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3),
                new NodeBeamSolver.NodeSpec(Vector3.right*3,3),
                new NodeBeamSolver.NodeSpec(Vector3.up*3,3)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,3,4,5),
                    new NodeFaceContact.Spec(1,3,4,5),new NodeFaceContact.Spec(2,3,4,5)},
                rejectDiscreteFaceBounds:true,cacheFaceBounds:cache);
            var a=Make(false);var b=Make(true);
            foreach(var s in new[]{a,b})
            {s.ApplyImpulse(1,Vector3.back*6);s.ApplyImpulse(2,Vector3.forward*5);}
            for(int frame=0;frame<12;frame++)
            {
                a.Step(Step,32,Vector3.zero);b.Step(Step,32,Vector3.zero);
                for(int i=0;i<a.NodeCount;i++)
                    Require(Same(a.Position(i),b.Position(i))&&Same(a.Velocity(i),b.Velocity(i)),"Shared bounds exact state");
                Require(a.DiscreteFaceGeometryQueries==b.DiscreteFaceGeometryQueries&&
                    a.DiscreteFaceBoundsRejected==b.DiscreteFaceBoundsRejected&&
                    a.ContactProjectionEnergy==b.ContactProjectionEnergy&&a.FaceContactKineticLoss==b.FaceContactKineticLoss,
                    "Shared bounds exact contact ledger");
                for(int i=0;i<a.FaceContactCount;i++)
                    Require(a.FaceImpulseCount(i)==b.FaceImpulseCount(i)&&Same(a.FaceQueryImpulse(i),b.FaceQueryImpulse(i)),
                        "Shared bounds face attribution");
            }
            Require(b.UniqueFaceBounds==1&&b.FaceBoundsReuses>0&&b.FaceBoundsInvalidations>0&&
                b.FaceImpulseCount(0)==0&&b.FaceImpulseCount(1)>0&&b.FaceImpulseCount(2)>0&&
                b.FaceBoundsBuilds+b.FaceBoundsReuses==12*32*4*3,"Shared bounds rebuild and reuse coverage");
            Debug.Log($"VECTOR LAB SHARED BOUNDS CACHE PASS | builds {b.FaceBoundsBuilds} reuses {b.FaceBoundsReuses} invalidations {b.FaceBoundsInvalidations}");
            b.Reset();
            Require(b.FaceBoundsBuilds==0&&b.FaceBoundsReuses==0&&b.FaceBoundsInvalidations==0,"Shared bounds reset");
            b.Step(Step,1,Vector3.zero);
            Require(b.FaceBoundsBuilds==4&&b.FaceBoundsReuses==8,"Shared bounds reset usability");
        }
        private static void TravelCacheChecks()
        {
            NodeBeamSolver Make(bool cache)=>new NodeBeamSolver(new[]{
                new NodeBeamSolver.NodeSpec(new Vector3(1,1,.25f),2,false,.2f),
                new NodeBeamSolver.NodeSpec(Vector3.zero,3,true),
                new NodeBeamSolver.NodeSpec(Vector3.right*3,3,true),
                new NodeBeamSolver.NodeSpec(Vector3.up*3,3,true),
                new NodeBeamSolver.NodeSpec(new Vector3(3,3,0),3,true)},
                Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,
                surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3,patch:0),
                    new NodeFaceContact.Spec(0,2,4,3,patch:0)},cacheFaceTravel:cache);
            var a=Make(false);var b=Make(true);
            a.ApplyImpulse(0,Vector3.back*6);b.ApplyImpulse(0,Vector3.back*6);
            for(int i=0;i<12;i++)
            {
                a.Step(Step,32,Vector3.zero);b.Step(Step,32,Vector3.zero);
                Require(Same(a.Position(0),b.Position(0))&&Same(a.Velocity(0),b.Velocity(0))&&
                    a.FaceContactImpulseCount==b.FaceContactImpulseCount&&a.ContactProjectionEnergy==b.ContactProjectionEnergy,
                    "Cached travel exact state");
            }
            Require(b.FaceContactImpulseCount>0&&b.UniqueFaceTravelPairs==4&&
                a.FaceTravelPairChecks==12*32*6&&b.FaceTravelPairChecks==12*32*4&&
                a.FaceTravelVelocityEvaluations==12*32*8&&b.FaceTravelVelocityEvaluations==12*32*5,
                "Cached travel count closure");
            foreach(bool cache in new[]{false,true})
            {
                // Acceleration, not only initial velocity, must reach the guard.
                var s=Make(cache);
                bool threw=false;
                try{s.Step(Step,1,Vector3.back*1000);}
                catch(InvalidOperationException ex){threw=ex.Message.Contains("Face contact relative travel");}
                Require(threw,"Cached travel acceleration guard");
                s.Reset();Require(s.FaceTravelPairChecks==0&&s.FaceTravelVelocityEvaluations==0,"Cached travel reset");
                s.Step(Step,32,Vector3.zero);
                Require(s.FaceTravelPairChecks>0,"Cached travel reset usability");
            }
            // Opposite directed pairs have different query radii. The first
            // direction permits .04 m travel, the reverse must reject it.
            foreach(bool cache in new[]{false,true})
            {
                var directed=new NodeBeamSolver(new[]{
                    new NodeBeamSolver.NodeSpec(new Vector3(0,0,.3f),2,false,.2f),
                    new NodeBeamSolver.NodeSpec(Vector3.zero,2,false,.1f),
                    new NodeBeamSolver.NodeSpec(Vector3.right,3,true),
                    new NodeBeamSolver.NodeSpec(Vector3.up,3,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(1,0,.3f),3,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(0,1,.3f),3,true)},
                    Array.Empty<NodeBeamSolver.BeamSpec>(),surfaceContacts:new[]{
                        new NodeFaceContact.Spec(0,1,2,3),
                        new NodeFaceContact.Spec(1,0,4,5)},cacheFaceTravel:cache);
                if(cache)Require(directed.UniqueFaceTravelPairs==6,"Opposite directed pairs must be distinct");
                directed.ApplyImpulse(0,Vector3.forward*9.6f);
                bool rejected=false;
                try{directed.Step(Step,1,Vector3.zero);}
                catch(InvalidOperationException ex){rejected=ex.Message.Contains("Face contact relative travel");}
                Require(rejected&&directed.FaceTravelPairChecks==4,"Reverse smaller-radius travel guard");
                directed.Reset();
                directed.ApplyImpulse(0,Vector3.forward*4);
                directed.Step(Step,1,Vector3.zero);
                Require(directed.FaceTravelPairChecks==6,"Both directed pairs safe below limit");
            }
            Debug.Log("VECTOR LAB FACE TRAVEL CACHE PASS | shared vertices, acceleration, directed radii and reset");
        }
        private static void LocalEnergyChecks()
        {
            // A sphere attached to a straight bend, moving-axis twist and
            // crush link hits a fixed face. A separate moving elastic pair
            // contributes energy outside the projection's incident union.
            foreach(bool breakSpoke in new[]{false,true})
            {
                NodeBeamSolver Make(bool local)=>new NodeBeamSolver(new[]{
                    new NodeBeamSolver.NodeSpec(new Vector3(0,0,.25f),2,false,.2f),
                    new NodeBeamSolver.NodeSpec(new Vector3(0,0,1.25f),2,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(.5f,0,.25f),2,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(.5f,0,1.25f),2,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(-.5f,0,.25f),2,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(0,0,-.75f),2,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(-2,-2,0),3,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(2,-2,0),3,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(0,2,0),3,true),
                    new NodeBeamSolver.NodeSpec(new Vector3(5,0,0),2),
                    new NodeBeamSolver.NodeSpec(new Vector3(6,0,0),2)},
                    new[]{
                        new NodeBeamSolver.BeamSpec(0,1,100,0,.1f,.9f,0,0),
                        new NodeBeamSolver.BeamSpec(0,2,100,0,.1f,.9f,0,0),
                        new NodeBeamSolver.BeamSpec(1,3,100,0,.1f,.9f,0,0),
                        new NodeBeamSolver.BeamSpec(0,4,100,0,.1f,.9f,0,0),
                        new NodeBeamSolver.BeamSpec(9,10,100,0,.1f,.9f,0,0)},
                    bendSpecs:new[]{new NodeBeamSolver.BendSpec(1,3,10)},
                    compressionSpecs:new[]{new NodeBeamSolver.CrushSpec(0,5,200,5,20,.4f,100,.5f,100)},
                    twistSpecs:new[]{new NodeBeamSolver.TwistSpec(0,1,2,10)},
                    trackEnergy:true,surfaceContacts:new[]{new NodeFaceContact.Spec(0,6,7,8)},
                    localFaceProjectionEnergy:local);
                var a=Make(false);var b=Make(true);
                foreach(var s in new[]{a,b})
                {
                    s.ApplyImpulse(0,new Vector3(0,1,-6));
                    s.ApplyImpulse(10,Vector3.right*2);
                }
                double peakBend=0,peakTwist=0,peakCrush=0,peakDifference=0;
                long beforeBreak=0;
                for(int frame=0;frame<18;frame++)
                {
                    if(frame==6&&breakSpoke)
                    {
                        beforeBreak=b.LocalFacePotentialEvaluations;
                        Require(beforeBreak>0,"Mixed projection before fracture");
                        a.BreakBeam(1);b.BreakBeam(1);
                        Require(!b.BendActive(0)&&!b.TwistActive(0),"Mixed fracture disables joints");
                        a.ApplyImpulse(0,Vector3.back*2);b.ApplyImpulse(0,Vector3.back*2);
                    }
                    a.Step(Step,128,Vector3.zero);b.Step(Step,128,Vector3.zero);
                    for(int i=0;i<a.NodeCount;i++)
                        Require(Same(a.Position(i),b.Position(i))&&Same(a.Velocity(i),b.Velocity(i)),"Mixed local state equivalence");
                    peakBend=Math.Max(peakBend,b.BendingEnergy());peakTwist=Math.Max(peakTwist,b.TwistEnergy());
                    peakCrush=Math.Max(peakCrush,b.CrushCompression(0));
                    peakDifference=Math.Max(peakDifference,Math.Abs(a.ContactProjectionEnergy-b.ContactProjectionEnergy));
                    Near(a.EnergyBalanceResidual(),b.EnergyBalanceResidual(),1e-8,"Mixed local ledger");
                    Near(a.ContactProjectionEnergy,b.ContactProjectionEnergy,1e-8,"Mixed local projection");
                    Require(a.FrozenPotentialEvaluations==b.FrozenPotentialEvaluations+b.LocalFacePotentialEvaluations,
                        "Mixed evaluation accounting");
                }
                Require(peakBend>0&&peakTwist>0&&peakCrush>.01&&b.LocalFacePotentialEvaluations>beforeBreak&&
                    b.FaceContactImpulseCount>0,"Mixed element engagement");
                // Three axial links, one crush, one bend and one twist
                // incident to sphere 0; the distant axial pair is excluded.
                Require(b.LocalFacePotentialTerms==6*b.LocalFacePotentialEvaluations,"Mixed unique incident terms");
                Require(a.FaceContactKineticLoss==b.FaceContactKineticLoss&&a.FractureEnergyLoss==b.FractureEnergyLoss,
                    "Mixed contact/fracture ledger");
                Debug.Log($"VECTOR LAB MIXED LOCAL ENERGY PASS | fracture {breakSpoke} evaluations {b.LocalFacePotentialEvaluations} terms {b.LocalFacePotentialTerms} max difference {peakDifference:R} J");
                b.Reset();Require(b.LocalFacePotentialEvaluations==0&&b.LocalFacePotentialTerms==0&&b.BendActive(0)&&b.TwistActive(0),"Mixed local reset");
            }
        }
        private static void BoundsChecks()
        {
            // Fixed triangle, plus a far triangle in the same patch first.
            // Test interior, edge, vertex, both face sides, and large-world
            // fallback. The old path remains the numerical oracle.
            foreach(Vector3 origin in new[]{Vector3.zero,new Vector3(1001,0,0),new Vector3(4097,0,0)})
            foreach(Vector3 start in new[]{new Vector3(1,1,.25f),new Vector3(-.12f,1,.25f),
                new Vector3(-.12f,-.12f,.25f),new Vector3(1,1,-.25f)})
            {
                NodeBeamSolver Make(bool reject)=>new NodeBeamSolver(new[]{
                    new NodeBeamSolver.NodeSpec(origin+start,2,false,.2f),
                    new NodeBeamSolver.NodeSpec(origin+Vector3.right*8,3,true),
                    new NodeBeamSolver.NodeSpec(origin+Vector3.right*11,3,true),
                    new NodeBeamSolver.NodeSpec(origin+new Vector3(8,3,0),3,true),
                    new NodeBeamSolver.NodeSpec(origin,3,true),
                    new NodeBeamSolver.NodeSpec(origin+Vector3.right*3,3,true),
                    new NodeBeamSolver.NodeSpec(origin+Vector3.up*3,3,true)},
                    Array.Empty<NodeBeamSolver.BeamSpec>(),trackEnergy:true,surfaceContacts:new[]{
                        new NodeFaceContact.Spec(0,1,2,3,.5f,patch:0),
                        new NodeFaceContact.Spec(0,4,5,6,.5f,patch:0)},rejectDiscreteFaceBounds:reject);
                var a=Make(false);var b=Make(true);
                Vector3 impulse=(start.z>0?Vector3.back:Vector3.forward)*6;
                a.ApplyImpulse(0,impulse);b.ApplyImpulse(0,impulse);
                for(int i=0;i<12;i++)
                {
                    a.Step(Step,32,Vector3.zero);b.Step(Step,32,Vector3.zero);
                    Require(Same(a.Position(0),b.Position(0))&&Same(a.Velocity(0),b.Velocity(0))&&
                        a.FaceContactKineticLoss==b.FaceContactKineticLoss&&
                        a.FaceImpulseCount(1)==b.FaceImpulseCount(1),"Bounds feature equivalence");
                }
                Require(b.FaceImpulseCount(0)==0&&b.FaceImpulseCount(1)>0,"Bounds feature engagement");
                Require(a.DiscreteFaceGeometryQueries==b.DiscreteFaceGeometryQueries+b.DiscreteFaceBoundsRejected,
                    "Bounds candidate accounting");
                if(origin.x<4096)Require(b.DiscreteFaceBoundsRejected>0,"Far triangle rejection");
                else Require(b.DiscreteFaceBoundsRejected==0,"Large-coordinate fallback");
                b.Reset();Require(b.DiscreteFaceBoundsRejected==0&&b.DiscreteFaceGeometryQueries==0,"Bounds reset");
            }
            foreach(float z in new[]{.201f,.203f})
            {
                var s=new NodeBeamSolver(new[]{
                    new NodeBeamSolver.NodeSpec(new Vector3(1,1,z),2,false,.2f),
                    new NodeBeamSolver.NodeSpec(Vector3.zero,3,true),
                    new NodeBeamSolver.NodeSpec(Vector3.right*3,3,true),
                    new NodeBeamSolver.NodeSpec(Vector3.up*3,3,true)},
                    Array.Empty<NodeBeamSolver.BeamSpec>(),surfaceContacts:new[]{new NodeFaceContact.Spec(0,1,2,3)},
                    rejectDiscreteFaceBounds:true);
                s.Step(Step,1,Vector3.zero);
                Require(s.FaceContactImpulseCount==0&&s.DiscreteFaceGeometryQueries+s.DiscreteFaceBoundsRejected==4,
                    "Bounds margin accounting");
                Require(z<.202f?s.DiscreteFaceBoundsRejected==0:s.DiscreteFaceBoundsRejected==4,"Bounds margin classification");
            }
            Debug.Log("VECTOR LAB BOUNDS FEATURES PASS | interior, edge, vertex, both sides, margin, large coordinates");
        }
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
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
