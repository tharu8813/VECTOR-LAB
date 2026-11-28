using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Isolated, floor-supported cabin research coupon. Coordinates match the
    // coarse chassis cabin, but this is NOT a replacement full vehicle topology.
    public sealed class RefinedCabin
    {
        public enum Region { Floor, Pillar, Roof, Side, Brace }
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[21];
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly Region[] regions;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public float TotalMass=>1200;
        public bool Plastic { get; }

        // ring 0=C, 1=B, 2=A; each contains lower L/R, upper L/R,
        // mid-pillar L/R and roof center. Only the six floor nodes are fixed.
        public static int PillarMiddle(int ring,bool left)
        { if(ring<0||ring>2)throw new ArgumentOutOfRangeException(nameof(ring));return ring*7+(left?4:5); }
        public static int RoofMiddle(int ring)
        { if(ring<0||ring>2)throw new ArgumentOutOfRangeException(nameof(ring));return ring*7+6; }

        public RefinedCabin(bool plastic=true)
        {
            Plastic=plastic;
            var b=new List<NodeBeamSolver.BeamSpec>();
            var tags=new List<Region>();
            var joints=new List<NodeBeamSolver.BendSpec>();
            int Add(int a,int c,float stiffness,Region region,bool local=false)
            {
                int index=b.Count;
                b.Add(new NodeBeamSolver.BeamSpec(a,c,stiffness,local?300:800,
                    local?.008f:.04f,.3f,local&&plastic?12:0,local&&plastic?.15f:0));
                tags.Add(region);
                return index;
            }
            for(int ring=0;ring<3;ring++)
            {
                int o=ring*7;float z=(ring-1)*1.2f;
                for(int i=0;i<4;i++)
                    nodes[o+i]=new NodeBeamSolver.NodeSpec(new Vector3(i%2==0?-.72f:.72f,
                        i<2?.35f:1.25f,z),75,i<2);
                nodes[o+4]=new NodeBeamSolver.NodeSpec(new Vector3(-.72f,.8f,z),40);
                nodes[o+5]=new NodeBeamSolver.NodeSpec(new Vector3(.72f,.8f,z),40);
                nodes[o+6]=new NodeBeamSolver.NodeSpec(new Vector3(0,1.25f,z),20);
                for(int i=0;i<4;i++)
                for(int j=i+1;j<4;j++)
                    if(!(i==2&&j==3)&&i%2!=j%2)
                        Add(o+i,o+j,2000000,i<2&&j<2?Region.Floor:Region.Brace);
                for(int i=0;i<2;i++)
                {
                    int lower=Add(o+i,o+4+i,1200000,Region.Pillar,true);
                    int upper=Add(o+4+i,o+2+i,1200000,Region.Pillar,true);
                    joints.Add(new NodeBeamSolver.BendSpec(lower,upper,1200));
                }
                int l=Add(o+2,o+6,800000,Region.Roof,true);
                int r=Add(o+6,o+3,800000,Region.Roof,true);
                joints.Add(new NodeBeamSolver.BendSpec(l,r,1600));
            }
            for(int ring=0;ring<2;ring++)
            {
                int a=ring*7,c=a+7;
                for(int i=0;i<4;i++)
                for(int j=0;j<4;j++)
                    Add(a+i,c+j,2000000,i<2&&j<2?Region.Floor:
                        i>=2&&j>=2?Region.Roof:i%2==j%2?Region.Side:Region.Brace);
                for(int i=4;i<7;i++) Add(a+i,c+i,300000,i==6?Region.Roof:Region.Side);
                for(int i=2;i<4;i++)
                {
                    Add(a+6,c+i,300000,Region.Roof);
                    Add(a+i,c+6,300000,Region.Roof);
                }
            }
            beams=b.ToArray();regions=tags.ToArray();bends=joints.ToArray();
        }
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public Region BeamRegion(int i)=>regions[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public NodeBeamSolver CreateSolver(bool trackEnergy=false)=>new NodeBeamSolver(nodes,beams,bendSpecs:bends,trackEnergy:trackEnergy);

        public float InwardDisplacement(NodeBeamSolver solver,int ring,bool left)
        {
            Check(solver);
            int i=PillarMiddle(ring,left);
            return (left?1:-1)*(solver.Position(i).x-nodes[i].Position.x);
        }
        public float RoofDrop(NodeBeamSolver solver,int ring)
        {
            Check(solver);
            int i=RoofMiddle(ring);
            return nodes[i].Position.y-solver.Position(i).y;
        }
        public float MaxPermanentLengthChange(NodeBeamSolver solver,Region region)
        {
            Check(solver);
            float result=0;
            for(int i=0;i<beams.Length;i++) if(regions[i]==region)
                result=Mathf.Max(result,Mathf.Abs(solver.RestLength(i)-solver.OriginalLength(i)));
            return result;
        }
        public double KineticEnergy(NodeBeamSolver solver)
        {
            Check(solver);
            double sum=0;
            for(int i=0;i<nodes.Length;i++) sum+=.5*nodes[i].Mass*solver.Velocity(i).sqrMagnitude;
            return sum;
        }
        private void Check(NodeBeamSolver solver)
        {
            if(solver==null||solver.NodeCount!=nodes.Length||solver.BeamCount!=beams.Length||solver.BendCount!=bends.Length)
                throw new ArgumentException("Mismatched refined cabin topology.");
        }
    }
}
