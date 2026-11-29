using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Experimental five-section cabin. Retain original end rings and crush
    // links. No powertrain, body skin, or claim of mesh-independent stiffness.
    public sealed class DenseCabinChassis
    {
        public const int Rings=5,NodesPerRing=7,RearStart=35,FrontStart=39;
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[43];
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        private static readonly float[] RingWeights={.75f,.5f,.5f,.5f,.75f};
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public float TotalMass=>1500f;

        // Optional reference-matched tangent calibration, not measured material.
        public bool ReferenceMatched { get; }
        public DenseCabinChassis(bool referenceMatched=false)
        {
            ReferenceMatched=referenceMatched;
            var source=new RefinedChassis();
            var cabin=new RefinedCabin();
            var links=new List<NodeBeamSolver.BeamSpec>();
            var joints=new List<NodeBeamSolver.BendSpec>();
            for(int ring=0;ring<Rings;ring++)
            {
                int o=ring*NodesPerRing;
                for(int i=0;i<NodesPerRing;i++)
                {
                    var n=source.Node(i);
                    nodes[o+i]=new NodeBeamSolver.NodeSpec(
                        new Vector3(n.Position.x,n.Position.y,(ring-2)*.6f),
                        n.Mass*RingWeights[ring],false,n.Radius);
                }
                var map=new Dictionary<int,int>();
                for(int i=0;i<cabin.BeamCount;i++)
                {
                    var b=cabin.Beam(i);
                    if(b.A>=7||b.B>=7)continue;
                    map.Add(i,links.Count);
                    links.Add(Remap(b,o+b.A,o+b.B,RingWeights[ring],referenceMatched?.9038082f:1f));
                }
                for(int i=0;i<cabin.BendCount;i++)
                {
                    var j=cabin.Bend(i);
                    if(map.TryGetValue(j.LeftBeam,out int left)&&map.TryGetValue(j.RightBeam,out int right))
                        joints.Add(new NodeBeamSolver.BendSpec(left,right,j.Stiffness*RingWeights[ring]*(referenceMatched?1.6746849f:1f)));
                }
            }
            // Shorter longitudinal members preserve nominal EA and
            // damping-length product. Diagonal angles change, so the
            // effective cabin stiffness still needs calibration.
            for(int ring=0;ring<Rings-1;ring++)
            for(int i=0;i<cabin.BeamCount;i++)
            {
                var b=cabin.Beam(i);
                if(b.A>=7||b.B<7||b.B>=14)continue;
                int a=ring*7+b.A,other=ring*7+b.B;
                float scale=Vector3.Distance(cabin.Node(b.A).Position,cabin.Node(b.B).Position)/
                    Vector3.Distance(nodes[a].Position,nodes[other].Position);
                float calibration=1;
                if(referenceMatched)
                    calibration=b.A==b.B-7?1.1243302f:
                        Mathf.Abs(nodes[a].Position.y-nodes[other].Position.y)>1e-5f?.8225776f:.9357506f;
                links.Add(Remap(b,a,other,scale,calibration));
            }
            for(int i=0;i<8;i++)nodes[RearStart+i]=source.Node(21+i);
            for(int i=cabin.BeamCount;i<source.BeamCount;i++)
            {
                var b=source.Beam(i);
                links.Add(Remap(b,Map(b.A),Map(b.B),1));
            }
            crush=new NodeBeamSolver.CrushSpec[source.CrushCount];
            for(int i=0;i<crush.Length;i++)
            {
                var q=source.Crush(i);
                crush[i]=new NodeBeamSolver.CrushSpec(Map(q.A),Map(q.B),q.Elastic,q.Yield,q.Hardening,
                    q.DenseStart,q.DenseHardening,q.Stroke,q.TensionStiffness);
            }
            beams=links.ToArray();bends=joints.ToArray();
        }
        private static int Map(int i)=>i>=21?RearStart+i-21:(i/7)*14+i%7;
        private static NodeBeamSolver.BeamSpec Remap(NodeBeamSolver.BeamSpec b,int a,int c,float scale,float calibration=1)=>
            new NodeBeamSolver.BeamSpec(a,c,b.Stiffness*scale*calibration,b.Damping*scale,b.YieldStrain,
                b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain,b.TensionOnly);
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public NodeBeamSolver CreateSolver(bool wall=false)=>new NodeBeamSolver(nodes,beams,bendSpecs:bends,
            compressionSpecs:crush,contactPlanes:wall?new[]{new StaticPlaneContact(Vector3.back,-2.35f,0)}:null,
            selfContactSettings:new SelfContactSettings(iterations:4),trackEnergy:true,constrainRestingContact:wall);
        public void Launch(NodeBeamSolver solver,Vector3 velocity)
        {
            if(solver==null||solver.NodeCount!=NodeCount||solver.BeamCount!=BeamCount)
                throw new ArgumentException("Mismatched dense cabin topology.");
            for(int i=0;i<nodes.Length;i++)solver.ApplyImpulse(i,velocity*nodes[i].Mass);
        }
    }
}
