using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Separate three-panel prototype. Side patches cover the central cabin,
    // not articulated production doors. All attachments are elastic links.
    public sealed class MultiPanelChassis
    {
        public enum Panel { Roof, Left, Right }
        public const int StrikerIndex=70;
        private const int SkeletonCount=43,PanelSize=9,LinksPerPanel=44;
        public const float Offset=.18f,ContactRadius=.04f;
        private static readonly int[] Rim={0,1,2,5,8,7,6,3};
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[70];
        private readonly NodeBeamSolver.BeamSpec[] beams=new NodeBeamSolver.BeamSpec[305];
        private readonly NodeBeamSolver.BendSpec[] bends=new NodeBeamSolver.BendSpec[33];
        private readonly NodeBeamSolver.CrushSpec[] crush=new NodeBeamSolver.CrushSpec[8];
        private readonly PanelCoupon coupon;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public float TotalMass=>1500;

        public MultiPanelChassis(float mountBreakStrain=.6f)
        {
            var roof=new PanelledDenseChassis(mountBreakStrain);
            coupon=new PanelCoupon(mountBreakStrain:mountBreakStrain);
            for(int i=0;i<roof.NodeCount;i++)nodes[i]=roof.Node(i);
            for(int i=0;i<roof.BeamCount;i++)beams[i]=roof.Beam(i);
            for(int i=0;i<roof.BendCount;i++)bends[i]=roof.Bend(i);
            for(int i=0;i<crush.Length;i++)crush[i]=roof.Crush(i);
            foreach(Panel panel in new[]{Panel.Left,Panel.Right})
            {
                int start=Start(panel),beamStart=BeamStart(panel);
                for(int i=0;i<PanelSize;i++)
                {
                    int donor=Donor(panel,i);var n=nodes[donor];
                    float mass=coupon.Node(i).Mass;
                    if(n.Mass<=mass)throw new InvalidOperationException("Insufficient panel donor mass.");
                    nodes[donor]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass-mass,false,n.Radius);
                    nodes[start+i]=new NodeBeamSolver.NodeSpec(n.Position+Outward(panel)*Offset,mass);
                }
                for(int i=0;i<coupon.BeamCount;i++)
                {
                    var b=coupon.Beam(i);
                    beams[beamStart+i]=new NodeBeamSolver.BeamSpec(Map(panel,b.A),Map(panel,b.B),
                        b.Stiffness,b.Damping,b.YieldStrain,b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain,b.TensionOnly);
                }
                for(int i=0;i<coupon.BendCount;i++)
                {
                    var b=coupon.Bend(i);
                    bends[15+(int)panel*6+i]=new NodeBeamSolver.BendSpec(beamStart+b.LeftBeam,
                        beamStart+b.RightBeam,b.Stiffness);
                }
            }
        }
        private static void Validate(Panel p)
        {if((int)p<0||(int)p>2)throw new ArgumentOutOfRangeException(nameof(p));}
        public static int Start(Panel p){Validate(p);return SkeletonCount+(int)p*PanelSize;}
        public static int BeamStart(Panel p){Validate(p);return 173+(int)p*LinksPerPanel;}
        public static int MountStart(Panel p)=>BeamStart(p)+20;
        public static Vector3 Outward(Panel p)
        {Validate(p);return p==Panel.Roof?Vector3.up:p==Panel.Left?Vector3.left:Vector3.right;}
        public static int Donor(Panel p,int local)
        {
            Validate(p);
            if(local<0||local>=PanelSize)throw new ArgumentOutOfRangeException(nameof(local));
            if(p==Panel.Roof)return PanelledDenseChassis.RoofNode(local);
            int side=p==Panel.Left?0:1,column=local%3;
            return (1+local/3)*7+side+(column==0?0:column==1?4:2);
        }
        private static int Map(Panel p,int i)=>i<9?Start(p)+i:Donor(p,Rim[i-9]);
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.BendSpec Bend(int i)=>bends[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public int TriangleIndex(Panel p,int index)
        {
            Validate(p);
            if(index<0||index>=24)throw new ArgumentOutOfRangeException(nameof(index));
            // Mirror winding on right so rendered normals point outward.
            if(p==Panel.Right&&index%3!=0)index=index%3==1?index+1:index-1;
            return Start(p)+coupon.TriangleIndex(index);
        }
        public NodeBeamSolver CreateSolver(Panel? target=null,bool exterior=true,bool internalContact=true)
        {
            var pose=new NodeBeamSolver.NodeSpec[NodeCount+(target.HasValue?1:0)];
            Array.Copy(nodes,pose,NodeCount);
            var faces=new List<NodeFaceContact.Spec>();
            if(target.HasValue)
            {
                Panel p=target.Value;Vector3 offset=Outward(p)*.29f+
                    (p==Panel.Roof?Vector3.right:Vector3.up)*.07f+Vector3.forward*.04f;
                pose[StrikerIndex]=new NodeBeamSolver.NodeSpec(nodes[Start(p)+4].Position+offset,
                    PanelCoupon.StrikerMass,false,PanelCoupon.StrikerRadius);
                if(exterior)
                    for(int j=0;j<8;j++)faces.Add(new NodeFaceContact.Spec(StrikerIndex,
                        TriangleIndex(p,j*3),TriangleIndex(p,j*3+1),TriangleIndex(p,j*3+2),patch:0));
            }
            if(internalContact)
                foreach(Panel p in new[]{Panel.Roof,Panel.Left,Panel.Right})
                    for(int i=0;i<PanelSize;i++)
                    {
                        int id=Start(p)+i;var n=pose[id];
                        pose[id]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass,false,ContactRadius);
                        for(int j=0;j<8;j++)
                            faces.Add(new NodeFaceContact.Spec(id,Donor(p,TriangleIndex(p,j*3)-Start(p)),
                                Donor(p,TriangleIndex(p,j*3+1)-Start(p)),Donor(p,TriangleIndex(p,j*3+2)-Start(p)),patch:0));
                    }
            // Each skin interacts only with its corresponding skeleton
            // patch; no skin/skin, environmental or striker/skeleton contact.
            return new NodeBeamSolver(pose,beams,bendSpecs:bends,compressionSpecs:crush,
                trackEnergy:true,surfaceContacts:faces.ToArray());
        }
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
        public long InternalHits(NodeBeamSolver s,Panel p)
        {
            Check(s);long n=0;
            for(int i=Start(p);i<Start(p)+PanelSize;i++)n+=s.NodeFaceImpulseCount(i);
            return n;
        }
        public float Dent(NodeBeamSolver s,Panel p)
        {
            Check(s);float dent=PanelCoupon.MeasureDent(i=>s.Position(Start(p)+i));
            return p==Panel.Right?-dent:dent;
        }
        public float CenterGap(NodeBeamSolver s,Panel p)
        {
            Check(s);
            Vector3 x=s.Position(Donor(p,2))-s.Position(Donor(p,0))+
                s.Position(Donor(p,8))-s.Position(Donor(p,6));
            Vector3 z=s.Position(Donor(p,6))-s.Position(Donor(p,0))+
                s.Position(Donor(p,8))-s.Position(Donor(p,2));
            Vector3 n=Vector3.Cross(z,x);
            if(n.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined skin reference.");
            return Vector3.Dot(s.Position(Start(p)+4)-s.Position(Donor(p,4)),n.normalized)*(p==Panel.Right?-1:1);
        }
        public Vector3 SkeletonMomentum(NodeBeamSolver s)
        {
            Check(s);Vector3 sum=Vector3.zero;
            for(int i=0;i<SkeletonCount;i++)sum+=nodes[i].Mass*s.Velocity(i);
            return sum;
        }
        private void Check(NodeBeamSolver s)
        {
            if(s==null||(s.NodeCount!=NodeCount&&s.NodeCount!=NodeCount+1)||s.BeamCount!=BeamCount||
                s.BendCount!=BendCount||s.CrushCount!=CrushCount)
                throw new ArgumentException("Mismatched multi-panel topology.");
        }
    }
}
