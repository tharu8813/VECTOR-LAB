using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Separate lumped powertrain and subframe mass on the refined free chassis.
    // No rigid engine casing, driveline torque, firewall surface or wheel coupling.
    public sealed class PowertrainChassis
    {
        public const int Engine=29,Transmission=30,LeftSubframe=31,RightSubframe=32;
        private readonly NodeBeamSolver.NodeSpec[] nodes=new NodeBeamSolver.NodeSpec[33];
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.BendSpec[] bends;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        private readonly int firstMount,lastMount;
        public int NodeCount=>nodes.Length;
        public int BeamCount=>beams.Length;
        public int BendCount=>bends.Length;
        public int CrushCount=>crush.Length;
        public float TotalMass=>1500;
        public PowertrainChassis()
        {
            var chassis=new RefinedChassis();
            // Redistribute 240 kg of existing lumped mass, not add it twice.
            for(int i=0;i<chassis.NodeCount;i++)
            {
                var n=chassis.Node(i);
                nodes[i]=new NodeBeamSolver.NodeSpec(n.Position,n.Mass*.84f,false,n.Radius);
            }
            nodes[Engine]=new NodeBeamSolver.NodeSpec(new Vector3(0,.65f,1.65f),140,false,.2f);
            nodes[Transmission]=new NodeBeamSolver.NodeSpec(new Vector3(0,.55f,.65f),60,false,.16f);
            nodes[LeftSubframe]=new NodeBeamSolver.NodeSpec(new Vector3(-.55f,.35f,1.65f),20,false,.08f);
            nodes[RightSubframe]=new NodeBeamSolver.NodeSpec(new Vector3(.55f,.35f,1.65f),20,false,.08f);
            var list=new List<NodeBeamSolver.BeamSpec>();
            for(int i=0;i<chassis.BeamCount;i++)list.Add(chassis.Beam(i));
            bends=new NodeBeamSolver.BendSpec[chassis.BendCount];
            for(int i=0;i<bends.Length;i++)bends[i]=chassis.Bend(i);
            crush=new NodeBeamSolver.CrushSpec[chassis.CrushCount];
            for(int i=0;i<crush.Length;i++)crush[i]=chassis.Crush(i);
            firstMount=list.Count;
            foreach(int i in new[]{LeftSubframe,RightSubframe,14,15})
                list.Add(new NodeBeamSolver.BeamSpec(Engine,i,180000,1200,.08f,.45f,0,0));
            foreach(int i in new[]{7,8,14,15})
                list.Add(new NodeBeamSolver.BeamSpec(Transmission,i,100000,800,.08f,.45f,0,0));
            lastMount=list.Count;
            list.Add(new NodeBeamSolver.BeamSpec(Engine,Transmission,600000,1000,.08f,.5f,0,0));
            foreach(int i in new[]{LeftSubframe,RightSubframe})
            foreach(int j in new[]{14,15,7,8})
                list.Add(new NodeBeamSolver.BeamSpec(i,j,400000,600,.08f,.4f,0,0));
            list.Add(new NodeBeamSolver.BeamSpec(LeftSubframe,RightSubframe,400000,600,.08f,.4f,0,0));
            beams=list.ToArray();
        }
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public bool IsMount(int i)=>i>=firstMount&&i<lastMount;
        public NodeBeamSolver CreateSolver(bool frontalWall=false)
        {
            return new NodeBeamSolver(nodes,beams,bendSpecs:bends,compressionSpecs:crush,
                contactPlanes:frontalWall?new[]{new StaticPlaneContact(Vector3.back,-2.35f,0)}:null,
                selfContactSettings:new SelfContactSettings(iterations:4),trackEnergy:true,
                constrainRestingContact:frontalWall);
        }
        public void Launch(NodeBeamSolver s,float speed)
        {
            Check(s);
            if(float.IsNaN(speed)||float.IsInfinity(speed)||speed<0)throw new ArgumentException("Invalid speed.");
            for(int i=0;i<nodes.Length;i++)s.ApplyImpulse(i,Vector3.forward*(nodes[i].Mass*speed));
        }
        public Vector3 CenterOfMass(NodeBeamSolver s)
        {
            Check(s);Vector3 sum=Vector3.zero;
            for(int i=0;i<nodes.Length;i++)sum+=s.Position(i)*nodes[i].Mass;
            return sum/TotalMass;
        }
        // Axial moment of inertia through the mass center for the given world axis.
        // Lumped point masses only; sphere radii are collision proxies.
        public double MomentOfInertia(NodeBeamSolver s,Vector3 axis)
        {
            Check(s);
            if(float.IsNaN(axis.sqrMagnitude)||float.IsInfinity(axis.sqrMagnitude)||axis.sqrMagnitude<1e-10f)
                throw new ArgumentException("Invalid inertia axis.");
            axis=axis.normalized;Vector3 center=CenterOfMass(s);
            double result=0;
            for(int i=0;i<nodes.Length;i++)
                result+=nodes[i].Mass*(double)Vector3.Cross(axis,s.Position(i)-center).sqrMagnitude;
            return result;
        }
        // Positive means the engine center moved closer to the A-ring
        // reference plane along the deformed cabin longitudinal axis.
        // Not a physical firewall penetration depth.
        public float EngineApproach(NodeBeamSolver s)
        {
            Check(s);
            Vector3 front=Vector3.zero,middle=Vector3.zero;
            for(int i=0;i<4;i++){front+=s.Position(14+i)*.25f;middle+=s.Position(7+i)*.25f;}
            Vector3 axis=front-middle;
            if(axis.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined cabin axis.");
            return .45f-Vector3.Dot(s.Position(Engine)-front,axis.normalized);
        }
        public float MaxMountStrain(NodeBeamSolver s)
        {
            Check(s);float strain=0;
            for(int i=firstMount;i<lastMount;i++)
            {
                var b=beams[i];
                if(!s.IsBroken(i))strain=Mathf.Max(strain,Mathf.Abs(Vector3.Distance(s.Position(b.A),s.Position(b.B))/s.OriginalLength(i)-1));
            }
            return strain;
        }
        public int BrokenMounts(NodeBeamSolver s)
        {
            Check(s);int count=0;
            for(int i=firstMount;i<lastMount;i++)if(s.IsBroken(i))count++;
            return count;
        }
        private void Check(NodeBeamSolver s)
        {
            if(s==null||s.NodeCount!=NodeCount||s.BeamCount!=BeamCount||s.BendCount!=BendCount||s.CrushCount!=CrushCount)
                throw new ArgumentException("Mismatched powertrain chassis topology.");
        }
    }
}
