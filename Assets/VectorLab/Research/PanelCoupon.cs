using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Synthetic 0.6 x 0.6 m panel with independent mounting links.
    // Membrane springs and straight bending joints, not a shell FEM.
    public sealed class PanelCoupon
    {
        public const int PanelNodes=9,Center=4,AnchorStart=9;
        private static readonly int[] Rim={0,1,2,5,8,7,6,3};
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[17];
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly int[] triangles;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int MountStart { get; }
        public int TriangleCount=>triangles.Length/3;
        public float PanelMass=>13.5f;
        public float MountBreakStrain { get; }
        public PanelCoupon(bool plastic=true,float mountBreakStrain=.6f)
        {
            if(float.IsNaN(mountBreakStrain)||float.IsInfinity(mountBreakStrain)||
                mountBreakStrain<=0||mountBreakStrain>1)
                throw new ArgumentException("Invalid synthetic mount failure strain.");
            MountBreakStrain=mountBreakStrain;
            var links=new List<NodeBeamSolver.BeamSpec>();
            var joints=new List<NodeBeamSolver.BendSpec>();
            var indices=new Dictionary<int,int>();
            var surface=new List<int>();
            for(int z=0;z<3;z++)for(int x=0;x<3;x++)
                nodes[z*3+x]=new NodeBeamSolver.NodeSpec(new Vector3((x-1)*.3f,0,(z-1)*.3f),1.5f);
            for(int i=0;i<Rim.Length;i++)
                nodes[AnchorStart+i]=new NodeBeamSolver.NodeSpec(nodes[Rim[i]].Position+Vector3.down*.2f,1,true);
            for(int a=0;a<PanelNodes;a++)for(int b=a+1;b<PanelNodes;b++)
            {
                if(Math.Abs(a%3-b%3)>1||Math.Abs(a/3-b/3)>1)continue;
                indices.Add(a*PanelNodes+b,links.Count);
                links.Add(new NodeBeamSolver.BeamSpec(a,b,80000,60,.012f,.4f,plastic?15:0,plastic?.18f:0));
            }
            for(int i=0;i<3;i++)
            {
                joints.Add(new NodeBeamSolver.BendSpec(indices[(i*3)*PanelNodes+i*3+1],
                    indices[(i*3+1)*PanelNodes+i*3+2],40));
                joints.Add(new NodeBeamSolver.BendSpec(indices[i*PanelNodes+i+3],indices[(i+3)*PanelNodes+i+6],40));
            }
            for(int z=0;z<2;z++)for(int x=0;x<2;x++)
            {
                int a=z*3+x,b=a+1,c=a+3,d=c+1;
                // Upward winding. Surface topology for later contact/mesh
                // binding; no surface collision is enabled in this coupon.
                surface.Add(a);surface.Add(c);surface.Add(d);
                surface.Add(a);surface.Add(d);surface.Add(b);
            }
            MountStart=links.Count;
            for(int i=0;i<Rim.Length;i++)for(int offset=-1;offset<=1;offset++)
                links.Add(new NodeBeamSolver.BeamSpec(Rim[i],AnchorStart+(i+offset+8)%8,
                    120000,100,Mathf.Min(.1f,mountBreakStrain*.5f),mountBreakStrain,0,0));
            beams=links.ToArray();bends=joints.ToArray();triangles=surface.ToArray();
        }
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public int TriangleIndex(int i)=>triangles[i];
        public NodeBeamSolver CreateSolver()=>new NodeBeamSolver(nodes,beams,bendSpecs:bends,trackEnergy:true);
        // Additional mobile spherical striker, distinct from the original
        // fixed-support pressure coupon. All skin triangles share one patch.
        public const int StrikerIndex=17;
        public const float StrikerMass=6f,StrikerRadius=.09f;
        public NodeBeamSolver CreateImpactSolver(bool contact=true,bool mirror=false)
        {
            var impactNodes=new NodeBeamSolver.NodeSpec[NodeCount+1];
            Array.Copy(nodes,impactNodes,NodeCount);
            impactNodes[StrikerIndex]=new NodeBeamSolver.NodeSpec(
                new Vector3(mirror?-.07f:.07f,.29f,.04f),StrikerMass,false,StrikerRadius);
            NodeFaceContact.Spec[] faces=null;
            if(contact)
            {
                faces=new NodeFaceContact.Spec[TriangleCount];
                for(int i=0;i<faces.Length;i++)
                    faces[i]=new NodeFaceContact.Spec(StrikerIndex,triangles[3*i],triangles[3*i+1],
                        triangles[3*i+2],patch:0);
            }
            return new NodeBeamSolver(impactNodes,beams,bendSpecs:bends,trackEnergy:true,surfaceContacts:faces);
        }
        public int IntactMounts(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=MountStart;i<BeamCount;i++)if(!s.IsBroken(i))count++;
            return count;
        }
        public int Release(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=MountStart;i<BeamCount;i++)if(s.BreakBeam(i))count++;
            return count;
        }
        public float Dent(NodeBeamSolver s){Check(s);return MeasureDent(s.Position);}
        public static float MeasureDent(Func<int,Vector3> position)
        {
            if(position==null)throw new ArgumentNullException(nameof(position));
            Vector3 mean=Vector3.zero;
            foreach(int i in Rim)mean+=position(i);
            mean/=8;
            Vector3 x=position(2)-position(0)+position(8)-position(6);
            Vector3 z=position(6)-position(0)+position(8)-position(2);
            Vector3 normal=Vector3.Cross(z,x);
            if(normal.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined panel normal.");
            return Vector3.Dot(mean-position(Center),normal.normalized);
        }
        public float MaxPermanentLengthChange(NodeBeamSolver s)
        {
            Check(s);float maximum=0;
            for(int i=0;i<MountStart;i++)maximum=Mathf.Max(maximum,Mathf.Abs(s.RestLength(i)-s.OriginalLength(i)));
            return maximum;
        }
        private void Check(NodeBeamSolver s)
        {
            if(s==null||(s.NodeCount!=NodeCount&&s.NodeCount!=NodeCount+1)||s.BeamCount!=BeamCount||s.BendCount!=BendCount)
                throw new ArgumentException("Mismatched panel coupon topology.");
        }
    }
}
