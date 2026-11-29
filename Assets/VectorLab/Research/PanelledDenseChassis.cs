using System;
using UnityEngine;

namespace VectorLab.Research
{
    // One mobile roof skin patch mounted on the reference-matched dense
    // chassis. No fixed supports or duplicate collision representation.
    // Synthetic topology: not a calibrated shell or a full vehicle body.
    public sealed class PanelledDenseChassis
    {
        public const int SkinStart=43,SkinCount=9,StrikerIndex=52;
        public const float SkinMass=13.5f,RoofOffset=.18f,SkinContactRadius=.04f;
        private static readonly int[] Rim={0,1,2,5,8,7,6,3};
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[52];
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        private readonly int[] triangles;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public int MountStart { get; }
        public int SkinBeamStart { get; }
        public int TriangleCount=>triangles.Length/3;
        public float TotalMass=>1500f;

        public PanelledDenseChassis(float mountBreakStrain=.6f)
        {
            var chassis=new DenseCabinChassis(referenceMatched:true);
            var panel=new PanelCoupon(mountBreakStrain:mountBreakStrain);
            for(int i=0;i<chassis.NodeCount;i++)nodes[i]=chassis.Node(i);
            // Each skin node takes its mass from the corresponding roof
            // node. This preserves total mass and x/z first moments. The
            // upward skin offset intentionally raises COM by 1.62 mm.
            for(int i=0;i<SkinCount;i++)
            {
                int donor=RoofNode(i);
                var n=nodes[donor];float mass=panel.Node(i).Mass;
                if(n.Mass<=mass)throw new InvalidOperationException("Insufficient donor mass.");
                nodes[donor]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass-mass,false,n.Radius);
                nodes[SkinStart+i]=new NodeBeamSolver.NodeSpec(n.Position+Vector3.up*RoofOffset,mass);
            }
            SkinBeamStart=chassis.BeamCount;MountStart=SkinBeamStart+panel.MountStart;
            beams=new NodeBeamSolver.BeamSpec[chassis.BeamCount+panel.BeamCount];
            bends=new NodeBeamSolver.BendSpec[chassis.BendCount+panel.BendCount];
            crush=new NodeBeamSolver.CrushSpec[chassis.CrushCount];
            for(int i=0;i<chassis.BeamCount;i++)beams[i]=chassis.Beam(i);
            for(int i=0;i<chassis.BendCount;i++)bends[i]=chassis.Bend(i);
            for(int i=0;i<crush.Length;i++)crush[i]=chassis.Crush(i);
            for(int i=0;i<panel.BeamCount;i++)
            {
                var b=panel.Beam(i);
                // Retain coupon spring parameters as an explicit experiment;
                // new member lengths change force/strain response.
                beams[SkinBeamStart+i]=new NodeBeamSolver.BeamSpec(Map(b.A),Map(b.B),
                    b.Stiffness,b.Damping,b.YieldStrain,b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain,b.TensionOnly);
            }
            for(int i=0;i<panel.BendCount;i++)
            {
                var b=panel.Bend(i);
                bends[chassis.BendCount+i]=new NodeBeamSolver.BendSpec(SkinBeamStart+b.LeftBeam,
                    SkinBeamStart+b.RightBeam,b.Stiffness);
            }
            triangles=new int[panel.TriangleCount*3];
            for(int i=0;i<triangles.Length;i++)triangles[i]=SkinStart+panel.TriangleIndex(i);
        }
        public static int RoofNode(int skin)
        {
            if(skin<0||skin>=SkinCount)throw new ArgumentOutOfRangeException(nameof(skin));
            int ring=1+skin/3,local=skin%3;
            return ring*7+(local==0?2:local==1?6:3);
        }
        private static int Map(int i)=>i<PanelCoupon.PanelNodes?SkinStart+i:RoofNode(Rim[i-PanelCoupon.AnchorStart]);
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public int TriangleIndex(int i)=>triangles[i];

        public NodeBeamSolver CreateSolver(bool striker=false,bool contact=true,bool internalRoofContact=false)
        {
            var pose=new NodeBeamSolver.NodeSpec[NodeCount+(striker?1:0)];
            Array.Copy(nodes,pose,NodeCount);
            var faces=new System.Collections.Generic.List<NodeFaceContact.Spec>();
            if(striker)
            {
                pose[StrikerIndex]=new NodeBeamSolver.NodeSpec(
                    nodes[SkinStart+4].Position+new Vector3(.07f,.29f,.04f),
                    PanelCoupon.StrikerMass,false,PanelCoupon.StrikerRadius);
                if(contact)
                {
                    for(int i=0;i<TriangleCount;i++)
                        faces.Add(new NodeFaceContact.Spec(StrikerIndex,triangles[3*i],triangles[3*i+1],
                            triangles[3*i+2],patch:0));
                }
            }
            if(internalRoofContact)
            {
                // One patch per skin node, eight triangles of mobile roof
                // skeleton. Contacts remain active even after mount failure.
                for(int i=0;i<SkinCount;i++)
                {
                    int id=SkinStart+i;var n=pose[id];
                    pose[id]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass,false,SkinContactRadius);
                    for(int j=0;j<TriangleCount;j++)
                        faces.Add(new NodeFaceContact.Spec(id,RoofTriangleIndex(j*3),
                            RoofTriangleIndex(j*3+1),RoofTriangleIndex(j*3+2),patch:0));
                }
            }
            // Discrete, two-sided node/triangle approximation, not a solid
            // roof or general skin/skin contact. Striker/skeleton and
            // environmental collision are still outside this fixture.
            return new NodeBeamSolver(pose,beams,bendSpecs:bends,compressionSpecs:crush,
                trackEnergy:true,surfaceContacts:faces.ToArray());
        }
        public int RoofTriangleIndex(int i)=>RoofNode(triangles[i]-SkinStart);
        // Signed gap at the central station along the local roof normal.
        // A diagnostic for crossing, not a complete collision predicate.
        public float CenterRoofGap(NodeBeamSolver s)
        {
            Check(s);
            Vector3 x=s.Position(RoofNode(2))-s.Position(RoofNode(0))+
                s.Position(RoofNode(8))-s.Position(RoofNode(6));
            Vector3 z=s.Position(RoofNode(6))-s.Position(RoofNode(0))+
                s.Position(RoofNode(8))-s.Position(RoofNode(2));
            Vector3 normal=Vector3.Cross(z,x);
            if(normal.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined roof normal.");
            return Vector3.Dot(s.Position(SkinStart+4)-s.Position(RoofNode(4)),normal.normalized);
        }
        public long InternalRoofImpulseCount(NodeBeamSolver s)
        {
            Check(s);long count=0;
            for(int i=SkinStart;i<NodeCount;i++)count+=s.NodeFaceImpulseCount(i);
            return count;
        }
        public int IntactMounts(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=MountStart;i<BeamCount;i++)if(!s.IsBroken(i))count++;
            return count;
        }
        public int ReleasePanel(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=MountStart;i<BeamCount;i++)if(s.BreakBeam(i))count++;
            return count;
        }
        public float Dent(NodeBeamSolver s)
        {Check(s);return PanelCoupon.MeasureDent(i=>s.Position(SkinStart+i));}
        public Vector3 PanelMomentum(NodeBeamSolver s)
        {
            Check(s);Vector3 p=Vector3.zero;
            for(int i=SkinStart;i<NodeCount;i++)p+=s.Velocity(i)*nodes[i].Mass;
            return p;
        }
        public Vector3 ChassisMomentum(NodeBeamSolver s)
        {
            Check(s);Vector3 p=Vector3.zero;
            for(int i=0;i<SkinStart;i++)p+=s.Velocity(i)*nodes[i].Mass;
            return p;
        }
        public float PanelRestChange(NodeBeamSolver s)
        {
            Check(s);float max=0;
            for(int i=SkinBeamStart;i<MountStart;i++)
                max=Mathf.Max(max,Mathf.Abs(s.RestLength(i)-s.OriginalLength(i)));
            return max;
        }
        private void Check(NodeBeamSolver s)
        {
            if(s==null||(s.NodeCount!=NodeCount&&s.NodeCount!=NodeCount+1)||
                s.BeamCount!=BeamCount||s.BendCount!=BendCount||s.CrushCount!=CrushCount)
                throw new ArgumentException("Mismatched panelled chassis topology.");
        }
    }
}
