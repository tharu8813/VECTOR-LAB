using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Free 1500 kg chassis: refined cabin at indices 0..20, original rear
    // ring at 21..24, front ring at 25..28. Synthetic research topology.
    public sealed class RefinedChassis
    {
        private readonly RefinedCabin cabin;
        private readonly NodeBeamSolver.NodeSpec[] nodes;
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public float TotalMass=>1500;
        public bool Plastic=>cabin.Plastic;
        public RefinedChassis(bool plastic=true)
        {
            cabin=new RefinedCabin(plastic);
            var coarse=new ResearchChassis();
            nodes=new NodeBeamSolver.NodeSpec[29];
            for(int i=0;i<cabin.NodeCount;i++)
            {
                var n=cabin.Node(i);
                nodes[i]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass,false,.1f);
            }
            for(int i=0;i<4;i++)
            {
                nodes[21+i]=coarse.Node(i);
                nodes[25+i]=coarse.Node(16+i);
            }
            var list=new List<NodeBeamSolver.BeamSpec>();
            for(int i=0;i<cabin.BeamCount;i++)list.Add(cabin.Beam(i));
            bends=new NodeBeamSolver.BendSpec[cabin.BendCount];
            for(int i=0;i<bends.Length;i++)bends[i]=cabin.Bend(i);
            // Copy only the original end rings and tension-only retention ties.
            // All original cabin links are replaced, not duplicated.
            for(int i=0;i<coarse.BeamCount;i++)
            {
                var region=coarse.BeamZone(i);
                if(region!=ResearchChassis.Zone.FrontBumper&&region!=ResearchChassis.Zone.RearBumper&&
                    region!=ResearchChassis.Zone.FrontRetention&&region!=ResearchChassis.Zone.RearRetention)continue;
                var b=coarse.Beam(i);
                list.Add(new NodeBeamSolver.BeamSpec(Map(b.A),Map(b.B),b.Stiffness,b.Damping,
                    b.YieldStrain,b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain,b.TensionOnly));
            }
            beams=list.ToArray();
            crush=new NodeBeamSolver.CrushSpec[coarse.CrushCount];
            for(int i=0;i<crush.Length;i++)
            {
                var q=coarse.Crush(i);
                crush[i]=new NodeBeamSolver.CrushSpec(Map(q.A),Map(q.B),q.Elastic,q.Yield,
                    q.Hardening,q.DenseStart,q.DenseHardening,q.Stroke,q.TensionStiffness);
            }
        }
        private static int Map(int i)=>i<4?21+i:i>=16?25+i-16:((i-4)/4)*7+(i-4)%4;
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public NodeBeamSolver CreateRoofDrop(float rollDegrees,float clearance,bool continuous=false,bool ground=true)
        {
            if(float.IsNaN(rollDegrees)||float.IsInfinity(rollDegrees)||Mathf.Abs(rollDegrees)>180||
                float.IsNaN(clearance)||float.IsInfinity(clearance)||clearance<0||clearance>10)
                throw new ArgumentException("Invalid refined drop pose.");
            Vector3 com=Vector3.zero;
            foreach(var node in nodes)com+=node.Position*node.Mass;
            com/=TotalMass;
            var pose=new NodeBeamSolver.NodeSpec[nodes.Length];
            var rotation=Quaternion.AngleAxis(rollDegrees,Vector3.forward);
            var rotated=new Vector3[nodes.Length];
            float low=float.PositiveInfinity;
            for(int i=0;i<nodes.Length;i++)
            {
                rotated[i]=rotation*(nodes[i].Position-com);
                low=Mathf.Min(low,rotated[i].y-nodes[i].Radius);
            }
            for(int i=0;i<nodes.Length;i++)
                pose[i]=new NodeBeamSolver.NodeSpec(rotated[i]+Vector3.up*(clearance-low),nodes[i].Mass,false,nodes[i].Radius);
            return new NodeBeamSolver(pose,beams,bendSpecs:bends,compressionSpecs:crush,
                contactPlanes:ground?new[]{new StaticPlaneContact(Vector3.up,0,0)}:null,
                selfContactSettings:new SelfContactSettings(iterations:4),continuousStaticContact:continuous,
                continuousSelfContact:continuous,trackEnergy:true,constrainRestingContact:ground);
        }
        public Vector3 CenterOfMass(NodeBeamSolver solver)
        {
            Check(solver);
            Vector3 result=Vector3.zero;
            for(int i=0;i<nodes.Length;i++)result+=solver.Position(i)*nodes[i].Mass;
            return result/TotalMass;
        }
        public readonly struct RoofGeometry
        {
            public readonly float InwardSag,HeightLoss;
            public RoofGeometry(float sag,float height){InwardSag=sag;HeightLoss=height;}
        }
        // Local roof sag relative to the midpoint of its roof corners and
        // projected on the same ring's mean pillar direction. Rigid motion
        // cancels; the corners and pillars themselves are deformable references.
        public static RoofGeometry MeasureGeometry(Func<int,Vector3> position)
        {
            if(position==null)throw new ArgumentNullException(nameof(position));
            float sag=0,height=0;
            for(int ring=0;ring<3;ring++)
            {
                int a=ring*7;
                Vector3 left=position(a+2)-position(a),right=position(a+3)-position(a+1);
                Vector3 up=left+right;
                if(up.sqrMagnitude<1e-10f||float.IsNaN(up.sqrMagnitude)||float.IsInfinity(up.sqrMagnitude))
                    throw new InvalidOperationException("Undefined local roof direction.");
                Vector3 delta=(position(a+2)+position(a+3))*.5f-position(a+6);
                sag=Mathf.Max(sag,Vector3.Dot(delta,up.normalized));
                height=Mathf.Max(height,Mathf.Max(.9f-left.magnitude,.9f-right.magnitude));
            }
            return new RoofGeometry(sag,height);
        }
        public RoofGeometry MeasureRoof(NodeBeamSolver solver){Check(solver);return MeasureGeometry(solver.Position);}
        public float MaxLocalPlasticLengthChange(NodeBeamSolver solver)
        {
            Check(solver);
            float maximum=0;
            for(int i=0;i<cabin.BeamCount;i++)
                maximum=Mathf.Max(maximum,Mathf.Abs(solver.RestLength(i)-solver.OriginalLength(i)));
            return maximum;
        }
        private void Check(NodeBeamSolver s)
        {
            if(s==null||s.NodeCount!=NodeCount||s.BeamCount!=BeamCount||s.BendCount!=BendCount||s.CrushCount!=CrushCount)
                throw new ArgumentException("Mismatched refined chassis topology.");
        }
    }
}
