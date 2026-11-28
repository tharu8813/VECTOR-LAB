using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The five-skin dense vehicle plus the previously verified cased
    // powertrain topology. Synthetic mass and load paths, not a CAD model.
    public sealed class IntegratedPowertrainChassis
    {
        public const int LeftSubframe=88,RightSubframe=89,EngineStart=90,TransmissionStart=98;
        public const float SkeletonScale=1192.5f/1432.5f;
        private readonly FrontPanelChassis body=new FrontPanelChassis();
        private readonly CasedPowertrainChassis source=new CasedPowertrainChassis();
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[106];
        private readonly NodeBeamSolver.BeamSpec[] beams=new NodeBeamSolver.BeamSpec[454];
        private readonly NodeBeamSolver.BendSpec[] bends=new NodeBeamSolver.BendSpec[45];
        private readonly NodeBeamSolver.CrushSpec[] crush=new NodeBeamSolver.CrushSpec[8];
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public float TotalMass=>1500;
        public IntegratedPowertrainChassis()
        {
            for(int i=0;i<body.NodeCount;i++)
            {
                var n=body.Node(i);
                nodes[i]=new NodeBeamSolver.NodeSpec(n.Position,i<43?n.Mass*SkeletonScale:n.Mass,false,n.Radius);
            }
            for(int i=29;i<source.NodeCount;i++)nodes[Map(i)]=source.Node(i);
            for(int i=0;i<body.BeamCount;i++)beams[i]=body.Beam(i);
            for(int i=109;i<source.BeamCount;i++)
            {
                var b=source.Beam(i);
                beams[body.BeamCount+i-109]=new NodeBeamSolver.BeamSpec(Map(b.A),Map(b.B),b.Stiffness,b.Damping,
                    b.YieldStrain,b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain,b.TensionOnly);
            }
            for(int i=0;i<bends.Length;i++)bends[i]=body.Bend(i);
            for(int i=0;i<crush.Length;i++)crush[i]=body.Crush(i);
        }
        private static int Map(int i)=>i>=29?88+i-29:i>=21?35+i-21:(i/7)*14+i%7;
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public bool IsMount(int i)=>i>=377&&source.IsMount(109+i-377);
        private static bool EngineNode(int i)=>i>=EngineStart&&i<TransmissionStart;
        public bool IsEngineAttachment(int i)=>EngineNode(beams[i].A)!=EngineNode(beams[i].B);
        public int EngineAttachmentCount(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=0;i<BeamCount;i++)if(IsEngineAttachment(i)&&!s.IsBroken(i))count++;
            return count;
        }
        public int ReleaseEngine(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=0;i<BeamCount;i++)if(IsEngineAttachment(i)&&s.BreakBeam(i))count++;
            return count;
        }
        public NodeBeamSolver CreateSolver(bool frontalWall=false,bool skinContact=true,bool firewall=true,bool engineHood=false,bool engineUnderbody=false,bool localizedUnderbodyObstacle=false,int sideObstacle=0,bool engineFascia=false,int obliqueWall=0,int offsetFront=0,bool rejectDiscreteFaceBounds=false,bool localFaceProjectionEnergy=false,bool localStaticSelfProjectionEnergy=false,bool cacheFaceTravel=false,bool cacheFaceBounds=false)
        {
            if(sideObstacle< -1||sideObstacle>1||obliqueWall< -1||obliqueWall>1||offsetFront< -1||offsetFront>1||
                ((frontalWall?1:0)+(localizedUnderbodyObstacle?1:0)+(sideObstacle!=0?1:0)+(obliqueWall!=0?1:0)+(offsetFront!=0?1:0)>1))
                throw new ArgumentException("Choose one obstacle mode; signed modes are -1, 0 or 1.");
            var pose=(NodeBeamSolver.NodeSpec[])nodes.Clone();
            var faces=new List<NodeFaceContact.Spec>();
            if(skinContact)body.AppendInternalContacts(pose,faces);
            if(firewall)
                foreach(var f in CasedPowertrainChassis.FirewallContacts())
                    faces.Add(new NodeFaceContact.Spec(Map(f.Node),Map(f.A),Map(f.B),Map(f.C),
                        restitution:f.Restitution,bounceThreshold:f.BounceThreshold,patch:f.Patch));
            if(engineHood)
                for(int i=EngineStart;i<TransmissionStart;i++)
                    for(int j=0;j<8;j++)
                        faces.Add(new NodeFaceContact.Spec(i,
                            body.TriangleIndex(FrontPanelChassis.Panel.Hood,3*j),
                            body.TriangleIndex(FrontPanelChassis.Panel.Hood,3*j+1),
                            body.TriangleIndex(FrontPanelChassis.Panel.Hood,3*j+2),patch:1));
            if(engineUnderbody)
                for(int i=EngineStart;i<TransmissionStart;i++)
                {
                    // Two deformable strips share the real subframe nodes.
                    // Rear A-ring floor -> subframe -> front-ring floor.
                    faces.Add(new NodeFaceContact.Spec(i,28,29,RightSubframe,patch:2));
                    faces.Add(new NodeFaceContact.Spec(i,28,RightSubframe,LeftSubframe,patch:2));
                    faces.Add(new NodeFaceContact.Spec(i,LeftSubframe,RightSubframe,40,patch:2));
                    faces.Add(new NodeFaceContact.Spec(i,LeftSubframe,40,39,patch:2));
                }
            if(engineFascia)
                for(int i=EngineStart;i<TransmissionStart;i++)
                    for(int j=0;j<8;j++)
                        faces.Add(new NodeFaceContact.Spec(i,
                            body.TriangleIndex(FrontPanelChassis.Panel.Bumper,3*j),
                            body.TriangleIndex(FrontPanelChassis.Panel.Bumper,3*j+1),
                            body.TriangleIndex(FrontPanelChassis.Panel.Bumper,3*j+2),patch:3));
            // Keep the exterior contact radii identical in matched face-enabled/disabled runs.
            if(sideObstacle!=0||obliqueWall!=0||offsetFront!=0)
                for(int i=43;i<88;i++)
                {
                    var n=pose[i];pose[i]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass,false,FrontPanelChassis.ContactRadius);
                }
            StaticPlaneContact[] planes=null;
            if(frontalWall)
            {
                for(int i=43;i<88;i++)
                {
                    var n=pose[i];pose[i]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass,false,FrontPanelChassis.ContactRadius);
                }
                float leading=float.NegativeInfinity;
                foreach(var n in pose)leading=Mathf.Max(leading,n.Position.z+n.Radius);
                planes=new[]{new StaticPlaneContact(Vector3.back,-(leading+.15f),0)};
            }
            if(obliqueWall!=0)
            {
                // Mirror the outward approach direction by twenty degrees.
                Vector3 approach=new Vector3(obliqueWall*.3420201433f,0,.9396926208f).normalized;
                float leading=float.NegativeInfinity;
                foreach(var n in pose)leading=Mathf.Max(leading,Vector3.Dot(n.Position,approach)+n.Radius);
                planes=new[]{new StaticPlaneContact(-approach,-(leading+.15f),0)};
            }
            // Match the earlier cased powertrain localized rigid obstacle.
            // Only the lower engine corners face it in the initial pose.
            var boxes=localizedUnderbodyObstacle?new[]{new StaticBoxContact(
                new Vector3(-.33f,-.2f,1.39f),new Vector3(.33f,.35f,1.91f))}:null;
            if(sideObstacle!=0)
            {
                float leading=float.NegativeInfinity;
                foreach(var n in pose)leading=Mathf.Max(leading,sideObstacle*n.Position.x+n.Radius);
                float near=leading+.15f,far=near+.5f;
                boxes=new[]{new StaticBoxContact(
                    new Vector3(sideObstacle<0?-far:near,.2f,-.22f),
                    new Vector3(sideObstacle<0?-near:far,1.4f,.22f))};
            }
            if(offsetFront!=0)
            {
                float leading=float.NegativeInfinity;
                foreach(var n in pose)leading=Mathf.Max(leading,n.Position.z+n.Radius);
                float near=leading+.15f;
                // Narrow overlap block excludes the centreline in the rest pose.
                boxes=new[]{new StaticBoxContact(
                    new Vector3(offsetFront<0?-1.2f:.1f,.15f,near),
                    new Vector3(offsetFront<0?-.1f:1.2f,1.6f,near+.5f))};
            }
            // Explicit skin/skeleton and engine/firewall, hood, underbody and fascia patches.
            // Underbody is a synthetic open support surface, not a solid casing.
            // No general self collision.
            return new NodeBeamSolver(pose,beams,bendSpecs:bends,compressionSpecs:crush,
                trackEnergy:true,surfaceContacts:faces.ToArray(),contactPlanes:planes,contactBoxes:boxes,
                constrainRestingContact:frontalWall||localizedUnderbodyObstacle||sideObstacle!=0||obliqueWall!=0||offsetFront!=0,
                rejectDiscreteFaceBounds:rejectDiscreteFaceBounds,localFaceProjectionEnergy:localFaceProjectionEnergy,localStaticSelfProjectionEnergy:localStaticSelfProjectionEnergy,cacheFaceTravel:cacheFaceTravel,cacheFaceBounds:cacheFaceBounds);
        }
        public Vector3 ComponentCenter(NodeBeamSolver s,bool engine)
        {
            Check(s);int start=engine?EngineStart:TransmissionStart;Vector3 sum=Vector3.zero;
            for(int i=start;i<start+8;i++)sum+=s.Position(i);
            return sum/8;
        }
        public Vector3 ComponentMomentum(NodeBeamSolver s,bool engine)
        {
            Check(s);int start=engine?EngineStart:TransmissionStart;Vector3 sum=Vector3.zero;
            for(int i=start;i<start+8;i++)sum+=s.Velocity(i)*nodes[i].Mass;
            return sum;
        }
        public float EngineReferenceGap(NodeBeamSolver s)
        {
            Check(s);Vector3 front=Vector3.zero,middle=Vector3.zero;
            for(int i=0;i<4;i++){front+=s.Position(28+i)*.25f;middle+=s.Position(14+i)*.25f;}
            Vector3 axis=front-middle;
            if(axis.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined dense cabin axis.");
            axis=axis.normalized;float gap=float.PositiveInfinity;
            for(int i=EngineStart;i<TransmissionStart;i++)
                gap=Mathf.Min(gap,Vector3.Dot(s.Position(i)-front,axis)-nodes[i].Radius);
            return gap;
        }
        public float MaxMountStrain(NodeBeamSolver s)
        {
            Check(s);float maximum=0;
            for(int i=377;i<BeamCount;i++)if(IsMount(i)&&!s.IsBroken(i))
            {
                var b=beams[i];maximum=Mathf.Max(maximum,Mathf.Abs(
                    Vector3.Distance(s.Position(b.A),s.Position(b.B))/s.OriginalLength(i)-1));
            }
            return maximum;
        }
        // Aggregate over engine query nodes; single-surface fixtures
        // isolate the individual surface. Combined mode is not per-patch telemetry.
        public long EngineFaceHits(NodeBeamSolver s)
        {Check(s);long count=0;for(int i=EngineStart;i<TransmissionStart;i++)count+=s.NodeFaceImpulseCount(i);return count;}
        private void Check(NodeBeamSolver s)
        {if(s==null||s.NodeCount!=NodeCount||s.BeamCount!=BeamCount||s.BendCount!=BendCount||
            s.CrushCount!=CrushCount)throw new ArgumentException("Mismatched integrated powertrain topology.");}
    }
}
