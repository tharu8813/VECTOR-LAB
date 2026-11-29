using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Free-body coarse chassis, rotated around longitudinal Z before release.
    // No tires, road friction, occupant model or rollover initiation dynamics.
    public sealed class RoofDropFixture
    {
        public readonly ResearchChassis Chassis=new ResearchChassis();
        private readonly NodeBeamSolver.NodeSpec[] nodes;
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        public float InitialRollDegrees { get; }
        public float InitialClearance { get; }

        public RoofDropFixture(float rollDegrees,float clearance)
        {
            if(!Finite(rollDegrees)||Mathf.Abs(rollDegrees)>180||
                !Finite(clearance)||clearance<0||clearance>10)
                throw new ArgumentException("Invalid roof-drop initial pose.");
            InitialRollDegrees=rollDegrees;InitialClearance=clearance;
            nodes=new NodeBeamSolver.NodeSpec[Chassis.NodeCount];
            beams=new NodeBeamSolver.BeamSpec[Chassis.BeamCount];
            crush=new NodeBeamSolver.CrushSpec[Chassis.CrushCount];
            Vector3 center=Vector3.zero;
            for(int i=0;i<nodes.Length;i++)center+=Chassis.Node(i).Position*Chassis.Node(i).Mass;
            center/=Chassis.TotalMass;
            var rotation=Quaternion.AngleAxis(rollDegrees,Vector3.forward);
            var rotated=new Vector3[nodes.Length];
            float min=float.PositiveInfinity;
            for(int i=0;i<nodes.Length;i++)
            {
                rotated[i]=rotation*(Chassis.Node(i).Position-center);
                min=Mathf.Min(min,rotated[i].y-Chassis.Node(i).Radius);
            }
            for(int i=0;i<nodes.Length;i++)
            {
                var source=Chassis.Node(i);
                Vector3 position=rotated[i]+Vector3.up*(clearance-min);
                nodes[i]=new NodeBeamSolver.NodeSpec(position,source.Mass,false,source.Radius);
            }
            for(int i=0;i<beams.Length;i++)beams[i]=Chassis.Beam(i);
            for(int i=0;i<crush.Length;i++)crush[i]=Chassis.Crush(i);
        }

        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver CreateSolver(bool ground=true,bool continuous=false,bool constrained=true)
        {
            return new NodeBeamSolver(nodes,beams,compressionSpecs:crush,
                contactPlanes:ground?new[]{new StaticPlaneContact(Vector3.up,0,0)}:null,
                selfContactSettings:new SelfContactSettings(iterations:4),
                continuousStaticContact:continuous,continuousSelfContact:continuous,
                trackEnergy:true,constrainRestingContact:ground&&constrained);
        }

        // Add a rigid-body velocity field using current geometry. This is
        // additive impulse work, not a permanent angular velocity constraint.
        public void LaunchSpin(NodeBeamSolver solver,float radiansPerSecond)
        {
            if(!Finite(radiansPerSecond))throw new ArgumentException("Invalid angular velocity.");
            Vector3 center=Chassis.CenterOfMass(solver);
            for(int i=0;i<nodes.Length;i++)
            {
                Vector3 velocity=Vector3.Cross(Vector3.forward*radiansPerSecond,solver.Position(i)-center);
                solver.ApplyImpulse(i,velocity*nodes[i].Mass);
            }
        }

        // Angle between mean cabin pillar direction and world up. 180 degrees
        // is inverted; this unsigned inclination is not a full orientation.
        public float CabinInclination(NodeBeamSolver solver)
        {
            Vector3 up=Vector3.zero;
            for(int ring=1;ring<=3;ring++)
            for(int side=0;side<2;side++)
                up+=solver.Position(ring*4+side+2)-solver.Position(ring*4+side);
            if(up.sqrMagnitude<1e-10f)throw new InvalidOperationException("Undefined cabin up.");
            return Vector3.Angle(up,Vector3.up);
        }

        // Maximum shortening of the six coarse cabin pillar spans. Rigid
        // motion cancels. This is not a roof panel or occupant intrusion metric.
        public float MaxCabinHeightLoss(NodeBeamSolver solver)
        {
            float loss=0;
            for(int ring=1;ring<=3;ring++)
            for(int side=0;side<2;side++)
            {
                int a=ring*4+side,b=a+2;
                float rest=Vector3.Distance(nodes[a].Position,nodes[b].Position);
                loss=Mathf.Max(loss,rest-Vector3.Distance(solver.Position(a),solver.Position(b)));
            }
            return loss;
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
    }
}
