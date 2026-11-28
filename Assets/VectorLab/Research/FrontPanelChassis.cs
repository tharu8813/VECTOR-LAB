using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Extends the cabin skin prototype with hood and front fascia patches.
    // The four-corner supporting surfaces are synthetic, not solid engine
    // compartment geometry or calibrated crash structures.
    public sealed class FrontPanelChassis
    {
        public enum Panel { Hood, Bumper }
        public const int StrikerIndex=88;
        public const float Offset=.18f,ContactRadius=.04f;
        private const int BaseNodes=70,BaseBeams=305,LinksPerPanel=36;
        private static readonly int[] Rim={0,1,2,5,8,7,6,3};
        // Lower/upper row or rear/front row, left then right.
        private static readonly int[][] Corners={new[]{30,31,41,42},new[]{39,40,41,42}};
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[88];
        private readonly NodeBeamSolver.BeamSpec[] beams=new NodeBeamSolver.BeamSpec[377];
        private readonly NodeBeamSolver.BendSpec[] bends=new NodeBeamSolver.BendSpec[45];
        private readonly NodeBeamSolver.CrushSpec[] crush=new NodeBeamSolver.CrushSpec[8];
        private readonly MultiPanelChassis cabin;
        private readonly PanelCoupon coupon;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public float TotalMass=>1500;
        public FrontPanelChassis()
        {
            cabin=new MultiPanelChassis();coupon=new PanelCoupon();
            for(int i=0;i<cabin.NodeCount;i++)nodes[i]=cabin.Node(i);
            for(int i=0;i<cabin.BeamCount;i++)beams[i]=cabin.Beam(i);
            for(int i=0;i<cabin.BendCount;i++)bends[i]=cabin.Bend(i);
            for(int i=0;i<crush.Length;i++)crush[i]=cabin.Crush(i);
            foreach(Panel p in new[]{Panel.Hood,Panel.Bumper})
            {
                int start=Start(p),bs=BeamStart(p);
                int[] corners=Corners[(int)p];
                // Bilinear interpolation distributes nine 1.5 kg skin
                // masses equally to the four supporting corner donors.
                foreach(int id in corners)
                {
                    var n=nodes[id];
                    if(n.Mass<=3.375f)throw new InvalidOperationException("Insufficient front donor mass.");
                    nodes[id]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass-3.375f,false,n.Radius);
                }
                for(int i=0;i<9;i++)
                    nodes[start+i]=new NodeBeamSolver.NodeSpec(Interpolate(p,i,id=>nodes[id].Position)+Outward(p)*Offset,1.5f);
                for(int i=0;i<20;i++)
                {
                    var b=coupon.Beam(i);
                    beams[bs+i]=new NodeBeamSolver.BeamSpec(start+b.A,start+b.B,b.Stiffness,b.Damping,
                        b.YieldStrain,b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain,b.TensionOnly);
                }
                for(int i=0;i<6;i++)
                {
                    var b=coupon.Bend(i);
                    bends[33+(int)p*6+i]=new NodeBeamSolver.BendSpec(bs+b.LeftBeam,bs+b.RightBeam,b.Stiffness);
                }
                // Two distinct supports per rim node, selected symmetrically:
                // edge midpoints use their two edge corners, corner nodes use
                // their own corner and the diagonally opposite corner.
                int[,] anchors={{0,3},{0,1},{1,2},{1,3},{3,0},{2,3},{2,1},{0,2}};
                for(int i=0;i<8;i++)for(int j=0;j<2;j++)
                    beams[bs+20+2*i+j]=new NodeBeamSolver.BeamSpec(start+Rim[i],corners[anchors[i,j]],
                        120000,100,.1f,.6f,0,0);
            }
        }
        private static void Validate(Panel p)
        {if((int)p<0||(int)p>1)throw new ArgumentOutOfRangeException(nameof(p));}
        public static int Start(Panel p){Validate(p);return BaseNodes+(int)p*9;}
        public static int BeamStart(Panel p){Validate(p);return BaseBeams+(int)p*LinksPerPanel;}
        public static int MountStart(Panel p)=>BeamStart(p)+20;
        public static Vector3 Outward(Panel p){Validate(p);return p==Panel.Hood?Vector3.up:Vector3.forward;}
        private static Vector3 Interpolate(Panel p,int local,Func<int,Vector3> pos)
        {
            int[] c=Corners[(int)p];float u=(local%3)*.5f,v=(local/3)*.5f;
            return pos(c[0])*((1-u)*(1-v))+pos(c[1])*(u*(1-v))+pos(c[2])*((1-u)*v)+pos(c[3])*(u*v);
        }
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public int TriangleIndex(Panel p,int index)
        {
            Validate(p);if(index<0||index>=24)throw new ArgumentOutOfRangeException(nameof(index));
            if(p==Panel.Bumper&&index%3!=0)index=index%3==1?index+1:index-1;
            return Start(p)+coupon.TriangleIndex(index);
        }
        public NodeBeamSolver CreateSolver(Panel? target=null,bool exterior=true,bool internalContact=true,bool frontalWall=false)
        {
            if(frontalWall&&target.HasValue)throw new ArgumentException("Choose wall or striker, not both.");
            var pose=new NodeBeamSolver.NodeSpec[NodeCount+(target.HasValue?1:0)];
            Array.Copy(nodes,pose,NodeCount);
            var faces=new List<NodeFaceContact.Spec>();
            if(target.HasValue)
            {
                Panel p=target.Value;
                pose[StrikerIndex]=new NodeBeamSolver.NodeSpec(nodes[Start(p)+4].Position+
                    Outward(p)*.29f+Vector3.right*.07f+(p==Panel.Hood?Vector3.forward:Vector3.up)*.04f,
                    PanelCoupon.StrikerMass,false,PanelCoupon.StrikerRadius);
                if(exterior)for(int j=0;j<8;j++)
                    faces.Add(new NodeFaceContact.Spec(StrikerIndex,TriangleIndex(p,j*3),
                        TriangleIndex(p,j*3+1),TriangleIndex(p,j*3+2),patch:0));
            }
            if(internalContact)AppendInternalContacts(pose,faces);
            StaticPlaneContact[] planes=null;
            if(frontalWall)
            {
                // Same exterior collision radii whether internal contact
                // is enabled or disabled. Equal initial leading clearance.
                for(int i=43;i<NodeCount;i++)EnableRadius(pose,i);
                float leading=float.NegativeInfinity;
                foreach(var n in pose)leading=Mathf.Max(leading,n.Position.z+n.Radius);
                planes=new[]{new StaticPlaneContact(Vector3.back,-(leading+.15f),0)};
            }
            return new NodeBeamSolver(pose,beams,bendSpecs:bends,compressionSpecs:crush,
                trackEnergy:true,surfaceContacts:faces.ToArray(),contactPlanes:planes,
                constrainRestingContact:frontalWall);
        }
        internal void AppendInternalContacts(NodeBeamSolver.NodeSpec[] pose,List<NodeFaceContact.Spec> faces)
        {
                foreach(MultiPanelChassis.Panel p in new[]{MultiPanelChassis.Panel.Roof,MultiPanelChassis.Panel.Left,MultiPanelChassis.Panel.Right})
                    for(int i=0;i<9;i++)
                    {
                        int id=MultiPanelChassis.Start(p)+i;EnableRadius(pose,id);
                        for(int j=0;j<8;j++)
                            faces.Add(new NodeFaceContact.Spec(id,
                                MultiPanelChassis.Donor(p,cabin.TriangleIndex(p,j*3)-MultiPanelChassis.Start(p)),
                                MultiPanelChassis.Donor(p,cabin.TriangleIndex(p,j*3+1)-MultiPanelChassis.Start(p)),
                                MultiPanelChassis.Donor(p,cabin.TriangleIndex(p,j*3+2)-MultiPanelChassis.Start(p)),patch:0));
                    }
                foreach(Panel p in new[]{Panel.Hood,Panel.Bumper})
                {
                    int[] c=Corners[(int)p];
                    for(int i=0;i<9;i++)
                    {
                        int id=Start(p)+i;EnableRadius(pose,id);
                        faces.Add(new NodeFaceContact.Spec(id,c[0],c[2],c[3],patch:0));
                        faces.Add(new NodeFaceContact.Spec(id,c[0],c[3],c[1],patch:0));
                    }
                }
            
        }
        private static void EnableRadius(NodeBeamSolver.NodeSpec[] pose,int id)
        {var n=pose[id];pose[id]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass,false,ContactRadius);}
        public int IntactMounts(NodeBeamSolver s,Panel p)
        {
            Check(s);int count=0;
            for(int i=MountStart(p);i<BeamStart(p)+LinksPerPanel;i++)if(!s.IsBroken(i))count++;
            return count;
        }
        public int Release(NodeBeamSolver s,Panel p)
        {
            Check(s);int count=0;
            for(int i=MountStart(p);i<BeamStart(p)+LinksPerPanel;i++)if(s.BreakBeam(i))count++;
            return count;
        }
        public float Dent(NodeBeamSolver s,Panel p)
        {Check(s);return PanelCoupon.MeasureDent(i=>s.Position(Start(p)+i))*(p==Panel.Hood?1:-1);}
        public float CenterGap(NodeBeamSolver s,Panel p)
        {
            Check(s);int[] c=Corners[(int)p];
            Vector3 u=s.Position(c[1])-s.Position(c[0])+s.Position(c[3])-s.Position(c[2]);
            Vector3 v=s.Position(c[2])-s.Position(c[0])+s.Position(c[3])-s.Position(c[1]);
            Vector3 normal=Vector3.Cross(v,u);
            if(normal.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined front support normal.");
            return Vector3.Dot(s.Position(Start(p)+4)-Interpolate(p,4,s.Position),normal.normalized)*(p==Panel.Hood?1:-1);
        }
        public long InternalHits(NodeBeamSolver s,Panel p)
        {Check(s);long count=0;for(int i=Start(p);i<Start(p)+9;i++)count+=s.NodeFaceImpulseCount(i);return count;}
        public Vector3 SkeletonMomentum(NodeBeamSolver s)
        {Check(s);Vector3 sum=Vector3.zero;for(int i=0;i<43;i++)sum+=nodes[i].Mass*s.Velocity(i);return sum;}
        private void Check(NodeBeamSolver s)
        {if(s==null||(s.NodeCount!=NodeCount&&s.NodeCount!=NodeCount+1)||s.BeamCount!=BeamCount||
            s.BendCount!=BendCount||s.CrushCount!=CrushCount)throw new ArgumentException("Mismatched front skin topology.");}
    }
}
