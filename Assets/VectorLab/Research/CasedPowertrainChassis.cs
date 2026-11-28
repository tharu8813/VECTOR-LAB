using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Stiff, deformable corner-node casings, not rigid bodies or solid surfaces.
    // Keep the existing lumped model as a separate benchmark.
    public sealed class CasedPowertrainChassis
    {
        public const int LeftSubframe=29, RightSubframe=30, EngineStart=31, TransmissionStart=39;
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[47];
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        private readonly int firstMount,lastMount;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public float TotalMass=>1500;
        public CasedPowertrainChassis()
        {
            var chassis=new RefinedChassis();
            for(int i=0;i<chassis.NodeCount;i++)
            {
                var n=chassis.Node(i);
                nodes[i]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass*.84f,false,n.Radius);
            }
            nodes[LeftSubframe]=new NodeBeamSolver.NodeSpec(new Vector3(-.55f,.35f,1.65f),20,false,.08f);
            nodes[RightSubframe]=new NodeBeamSolver.NodeSpec(new Vector3(.55f,.35f,1.65f),20,false,.08f);
            var list=new List<NodeBeamSolver.BeamSpec>();
            for(int i=0;i<chassis.BeamCount;i++)list.Add(chassis.Beam(i));
            bends=new NodeBeamSolver.BendSpec[chassis.BendCount];
            for(int i=0;i<bends.Length;i++)bends[i]=chassis.Bend(i);
            crush=new NodeBeamSolver.CrushSpec[chassis.CrushCount];
            for(int i=0;i<crush.Length;i++)crush[i]=chassis.Crush(i);
            AddCasing(nodes,list,EngineStart,new Vector3(0,.65f,1.65f),new Vector3(.25f,.16f,.18f),140,.08f);
            AddCasing(nodes,list,TransmissionStart,new Vector3(0,.55f,.65f),new Vector3(.14f,.12f,.22f),60,.07f);
            firstMount=list.Count;
            // Corner bits: x=1, y=2, z=4. Lower rear/front pairs.
            AddLink(list,EngineStart,14,180000,1200,.45f);
            AddLink(list,EngineStart+1,15,180000,1200,.45f);
            AddLink(list,EngineStart+4,LeftSubframe,180000,1200,.45f);
            AddLink(list,EngineStart+5,RightSubframe,180000,1200,.45f);
            AddLink(list,TransmissionStart,7,100000,800,.45f);
            AddLink(list,TransmissionStart+1,8,100000,800,.45f);
            AddLink(list,TransmissionStart+4,14,100000,800,.45f);
            AddLink(list,TransmissionStart+5,15,100000,800,.45f);
            lastMount=list.Count;
            for(int i=0;i<4;i++)AddLink(list,EngineStart+i,TransmissionStart+4+i,150000,250,.5f);
            foreach(int i in new[]{LeftSubframe,RightSubframe})
            foreach(int j in new[]{14,15,7,8})AddLink(list,i,j,400000,600,.4f);
            AddLink(list,LeftSubframe,RightSubframe,400000,600,.4f);
            beams=list.ToArray();
        }
        private static void AddLink(List<NodeBeamSolver.BeamSpec> list,int a,int b,float k,float c,float failure)
            =>list.Add(new NodeBeamSolver.BeamSpec(a,b,k,c,.08f,failure,0,0));
        private static void AddCasing(NodeBeamSolver.NodeSpec[] dst,List<NodeBeamSolver.BeamSpec> links,
            int start,Vector3 center,Vector3 half,float mass,float radius)
        {
            for(int i=0;i<8;i++)
                dst[start+i]=new NodeBeamSolver.NodeSpec(center+new Vector3(
                    (i&1)==0?-half.x:half.x,(i&2)==0?-half.y:half.y,(i&4)==0?-half.z:half.z),mass/8,false,radius);
            for(int i=0;i<8;i++)
            for(int j=i+1;j<8;j++)AddLink(links,start+i,start+j,4000000,600,.25f);
        }
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public bool IsMount(int i)=>i>=firstMount&&i<lastMount;
        private static bool EngineNode(int i)=>i>=EngineStart&&i<TransmissionStart;

        // Structural connectivity, not contact: an isolated engine may
        // still touch other parts. Count all surviving outgoing paths,
        // including engine/transmission links and any future crush links.
        public bool IsEngineAttachment(int i)=>EngineNode(beams[i].A)!=EngineNode(beams[i].B);

        // Synthetic internal-separation loading: forward force on engine,
        // opposite force distributed by mass on every remaining node.
        // Zero net applied force (up to float rounding); not a crash pulse.
        public void SetBalancedEnginePull(NodeBeamSolver s,float newtons)
        {
            Check(s);
            if(float.IsNaN(newtons)||float.IsInfinity(newtons)||newtons<0)
                throw new ArgumentException("Invalid balanced pull.");
            double engineMass=0,restMass=0;
            for(int i=0;i<nodes.Length;i++)
                if(EngineNode(i))engineMass+=nodes[i].Mass;else restMass+=nodes[i].Mass;
            for(int i=0;i<nodes.Length;i++)
            {
                double fraction=EngineNode(i)?nodes[i].Mass/engineMass:-nodes[i].Mass/restMass;
                s.SetLoad(i,Vector3.forward*(float)(newtons*fraction));
            }
        }

        public int EngineAttachmentCount(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=0;i<beams.Length;i++)
                if(!s.IsBroken(i)&&EngineNode(beams[i].A)!=EngineNode(beams[i].B))count++;
            foreach(var q in crush)if(EngineNode(q.A)!=EngineNode(q.B))count++;
            return count;
        }
        // Controlled fixture, not a material failure prediction. Sever only
        // links crossing the engine boundary; preserve internal casing and
        // transmission mounts. Contact definitions stay active.
        public int ReleaseEngine(NodeBeamSolver s)
        {
            Check(s);
            foreach(var q in crush)
                if(EngineNode(q.A)!=EngineNode(q.B))
                    throw new InvalidOperationException("Cannot release an engine with an outgoing crush link.");
            int released=0;
            for(int i=0;i<beams.Length;i++)
                if(EngineNode(beams[i].A)!=EngineNode(beams[i].B)&&s.BreakBeam(i))released++;
            return released;
        }
        public Vector3 ComponentMomentum(NodeBeamSolver s,bool engine)
        {
            Check(s);int start=engine?EngineStart:TransmissionStart;
            Vector3 result=Vector3.zero;
            for(int i=0;i<8;i++)result+=s.Velocity(start+i)*nodes[start+i].Mass;
            return result;
        }
        public void ImpulseEngine(NodeBeamSolver s,Vector3 velocityChange)
        {
            Check(s);
            if(float.IsNaN(velocityChange.sqrMagnitude)||float.IsInfinity(velocityChange.sqrMagnitude))
                throw new ArgumentException("Invalid engine velocity change.");
            for(int i=EngineStart;i<TransmissionStart;i++)
                s.ApplyImpulse(i,velocityChange*nodes[i].Mass);
        }
        public NodeBeamSolver CreateSolver(bool underbodyObstacle=false,bool continuous=false,bool firewall=false)
        {
            // Localized block beneath engine only, not a road plane. At rest
            // the lowest engine spheres are .06 m above the obstacle.
            var boxes=underbodyObstacle?new[]{new StaticBoxContact(
                new Vector3(-.33f,-.2f,1.39f),new Vector3(.33f,.35f,1.91f))}:null;
            return new NodeBeamSolver(nodes,beams,bendSpecs:bends,compressionSpecs:crush,
                contactBoxes:boxes,selfContactSettings:new SelfContactSettings(iterations:4),
                continuousStaticContact:continuous,continuousSelfContact:continuous,
                trackEnergy:true,constrainRestingContact:underbodyObstacle,
                surfaceContacts:firewall?FirewallContacts():null,continuousFaceContact:firewall&&continuous);
        }
        // Separate longitudinal fixtures: full-width wall contacts the
        // bumper first; narrow obstacle can directly contact the engine
        // through the sparse front-ring opening. No physical bumper skin.
        public NodeBeamSolver CreateLongitudinalImpactSolver(bool localizedEngineBlock=false,bool firewall=true,bool coupledResting=false,bool velocityResting=false,bool predictiveResting=false)
        {
            var planes=localizedEngineBlock?null:new[]{new StaticPlaneContact(Vector3.back,-2.35f,0)};
            var boxes=localizedEngineBlock?new[]{new StaticBoxContact(
                new Vector3(-.33f,.4f,1.97f),new Vector3(.33f,.9f,2.07f))}:null;
            return new NodeBeamSolver(nodes,beams,bendSpecs:bends,compressionSpecs:crush,
                contactPlanes:planes,contactBoxes:boxes,selfContactSettings:new SelfContactSettings(iterations:4),
                trackEnergy:true,constrainRestingContact:true,
                surfaceContacts:firewall?FirewallContacts():null,coupledRestingContact:coupledResting||velocityResting||predictiveResting,
                velocityRestingContact:velocityResting,auditDiscreteStages:true,predictiveRestingContact:predictiveResting);
        }

        // Two triangles on the deformable A-ring, tested only against engine
        // corner spheres. No additional mass, stiffness or shell material.
        public static NodeFaceContact.Spec[] FirewallContacts()
        {
            var result=new NodeFaceContact.Spec[16];
            for(int i=0;i<8;i++)
            {
                result[2*i]=new NodeFaceContact.Spec(EngineStart+i,14,15,17,patch:0);
                result[2*i+1]=new NodeFaceContact.Spec(EngineStart+i,14,17,16,patch:0);
            }
            return result;
        }
        public static NodeBeamSolver CreateIsolatedEngine()
        {
            var p=new NodeBeamSolver.NodeSpec[8];var list=new List<NodeBeamSolver.BeamSpec>();
            AddCasing(p,list,0,Vector3.zero,new Vector3(.25f,.16f,.18f),140,.08f);
            return new NodeBeamSolver(p,list.ToArray(),trackEnergy:true);
        }
        public void Launch(NodeBeamSolver s,Vector3 velocity)
        {
            Check(s);
            for(int i=0;i<nodes.Length;i++)s.ApplyImpulse(i,velocity*nodes[i].Mass);
        }
        public Vector3 ComponentCenter(NodeBeamSolver s,bool engine)
        {
            Check(s);return Center(s,engine?EngineStart:TransmissionStart);
        }
        private static Vector3 Center(NodeBeamSolver s,int start)
        {
            Vector3 sum=Vector3.zero;
            for(int i=0;i<8;i++)sum+=s.Position(start+i);
            return sum/8;
        }
        public Vector3 ComponentAngularMomentum(NodeBeamSolver s,bool engine)
        {
            Check(s);int start=engine?EngineStart:TransmissionStart;
            Vector3 center=Center(s,start),result=Vector3.zero;
            for(int i=0;i<8;i++)
                result+=Vector3.Cross(s.Position(start+i)-center,s.Velocity(start+i)*nodes[start+i].Mass);
            return result;
        }
        public Vector3 ComponentWidthAxis(NodeBeamSolver s,bool engine)
        {
            Check(s);int start=engine?EngineStart:TransmissionStart;
            Vector3 width=Vector3.zero;
            for(int i=0;i<8;i+=2)width+=s.Position(start+i+1)-s.Position(start+i);
            if(width.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined casing axis.");
            return width.normalized;
        }
        // Signed gap from engine sphere envelope to A-ring reference plane,
        // not collision against a real firewall or an occupant intrusion metric.
        public float EngineReferenceGap(NodeBeamSolver s)
        {
            Check(s);Vector3 front=Vector3.zero,middle=Vector3.zero;
            for(int i=0;i<4;i++){front+=s.Position(14+i)*.25f;middle+=s.Position(7+i)*.25f;}
            Vector3 axis=front-middle;
            if(axis.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined cabin axis.");
            axis=axis.normalized;float gap=float.PositiveInfinity;
            for(int i=0;i<8;i++)gap=Mathf.Min(gap,Vector3.Dot(s.Position(EngineStart+i)-front,axis)-nodes[EngineStart+i].Radius);
            return gap;
        }
        public float MaxMountStrain(NodeBeamSolver s)
        {
            Check(s);float result=0;
            for(int i=firstMount;i<lastMount;i++)if(!s.IsBroken(i))
            {
                var b=beams[i];
                result=Mathf.Max(result,Mathf.Abs(Vector3.Distance(s.Position(b.A),s.Position(b.B))/s.OriginalLength(i)-1));
            }
            return result;
        }
        public int BrokenMounts(NodeBeamSolver s)
        {
            Check(s);int result=0;
            for(int i=firstMount;i<lastMount;i++)if(s.IsBroken(i))result++;
            return result;
        }
        private void Check(NodeBeamSolver s)
        {
            if(s==null||s.NodeCount!=NodeCount||s.BeamCount!=BeamCount||s.BendCount!=BendCount||s.CrushCount!=CrushCount)
                throw new ArgumentException("Mismatched cased chassis topology.");
        }
    }
}
