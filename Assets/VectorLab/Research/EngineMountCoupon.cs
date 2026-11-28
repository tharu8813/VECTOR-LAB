using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Extract exact current engine casing and outgoing beams from the
    // assembly. Replace external endpoints with fixed supports. No contacts:
    // this isolates tensile load paths rather than simulating a car crash.
    public sealed class EngineMountCoupon
    {
        private readonly NodeBeamSolver.NodeSpec[] nodes;
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly int[] sourceIndices;
        public int BeamCount=>beams.Length;
        public int NodeCount=>nodes.Length;
        public EngineMountCoupon()
        {
            var chassis=new CasedPowertrainChassis();
            var ns=new List<NodeBeamSolver.NodeSpec>();
            var bs=new List<NodeBeamSolver.BeamSpec>();
            var source=new List<int>();
            var map=new Dictionary<int,int>();
            for(int i=CasedPowertrainChassis.EngineStart;i<CasedPowertrainChassis.TransmissionStart;i++)
            {map.Add(i,ns.Count);ns.Add(chassis.Node(i));}
            for(int i=0;i<chassis.BeamCount;i++)
            {
                var b=chassis.Beam(i);
                if(!IsEngine(b.A)&&!IsEngine(b.B))continue;
                int a=Map(b.A,chassis,map,ns),z=Map(b.B,chassis,map,ns);
                bs.Add(new NodeBeamSolver.BeamSpec(a,z,b.Stiffness,b.Damping,b.YieldStrain,
                    b.BreakStrain,b.PlasticRate,b.MaxPlasticStrain,b.TensionOnly));
                source.Add(i);
            }
            nodes=ns.ToArray();beams=bs.ToArray();sourceIndices=source.ToArray();
        }
        private static bool IsEngine(int i)=>i>=CasedPowertrainChassis.EngineStart&&i<CasedPowertrainChassis.TransmissionStart;
        private static int Map(int i,CasedPowertrainChassis chassis,Dictionary<int,int> map,List<NodeBeamSolver.NodeSpec> ns)
        {
            if(map.TryGetValue(i,out int local))return local;
            var n=chassis.Node(i);local=ns.Count;map.Add(i,local);
            ns.Add(new NodeBeamSolver.NodeSpec(n.Position,n.Mass,true));
            return local;
        }
        public NodeBeamSolver CreateSolver()=>new NodeBeamSolver(nodes,beams,trackEnergy:true);
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public int SourceIndex(int i)=>sourceIndices[i];
        public bool IsAttachment(int i)=>beams[i].A>=8||beams[i].B>=8;
        public int Attachments(NodeBeamSolver s)
        {
            int count=0;for(int i=0;i<beams.Length;i++)if(IsAttachment(i)&&!s.IsBroken(i))count++;
            return count;
        }
        public void SetPull(NodeBeamSolver s,float newtons)
        {
            if(float.IsNaN(newtons)||float.IsInfinity(newtons)||newtons<0)
                throw new ArgumentException("Invalid tensile load.");
            for(int i=0;i<8;i++)s.SetLoad(i,Vector3.forward*(newtons/8));
        }
    }
}
