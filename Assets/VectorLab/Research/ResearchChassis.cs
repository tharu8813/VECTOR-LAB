using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Synthetic five-ring sedan skeleton. SI units, not a calibrated body-in-white.
    // X lateral, Y up, Z longitudinal (front positive).
    public sealed class ResearchChassis
    {
        public enum Zone { RearBumper, RearCrush, CabinFloor, CabinRoof, CabinPillars, CabinSide, CabinBraces, FrontCrush, FrontBumper, RearRetention, FrontRetention }
        private readonly NodeBeamSolver.NodeSpec[] nodes;
        private readonly NodeBeamSolver.BeamSpec[] beams;
        private readonly NodeBeamSolver.CrushSpec[] crush;
        private readonly Zone[] beamZones, crushZones;
        public int NodeCount => nodes.Length;
        public int BeamCount => beams.Length;
        public int CrushCount => crush.Length;
        public float TotalMass { get; }
        public float Length => 4.2f;
        public float Width => 1.44f;
        public float NodeRadius => .1f;

        public bool Retained { get; }
        public ResearchChassis(bool retained = true)
        {
            Retained=retained;
            nodes=new NodeBeamSolver.NodeSpec[20];
            var structural=new List<NodeBeamSolver.BeamSpec>();
            var tags=new List<Zone>();
            var rails=new List<NodeBeamSolver.CrushSpec>();
            var railTags=new List<Zone>();
            float[] longitudinal={-2.1f,-1.2f,0,1.2f,2.1f};
            float mass=0;
            for(int ring=0;ring<5;ring++)
            {
                bool end=ring==0||ring==4;
                for(int i=0;i<4;i++)
                {
                    float m=end?37.5f:100;
                    nodes[ring*4+i]=new NodeBeamSolver.NodeSpec(
                        new Vector3(i%2==0?-.72f:.72f,i<2?.35f:1.25f,longitudinal[ring]),m,false,NodeRadius);
                    mass+=m;
                }
                for(int a=0;a<4;a++)
                for(int b=a+1;b<4;b++)
                {
                    Zone zone=end?(ring==0?Zone.RearBumper:Zone.FrontBumper):
                        a<2&&b<2?Zone.CabinFloor:a>=2&&b>=2?Zone.CabinRoof:
                        a%2==b%2?Zone.CabinPillars:Zone.CabinBraces;
                    AddBeam(structural,tags,ring*4+a,ring*4+b,end?500000:2000000,zone);
                }
            }
            for(int ring=1;ring<3;ring++)
            for(int a=0;a<4;a++)
            for(int b=0;b<4;b++)
            {
                Zone zone=a<2&&b<2?Zone.CabinFloor:a>=2&&b>=2?Zone.CabinRoof:
                    a%2==b%2?Zone.CabinSide:Zone.CabinBraces;
                AddBeam(structural,tags,ring*4+a,(ring+1)*4+b,2000000,zone);
            }
            // Deliberately no axial parallel links across crush spans.
            // Four identical crush links at each end, with optional elastic tension on unload.
            foreach(int ring in new[]{0,3})
            for(int i=0;i<4;i++)
            {
                rails.Add(new NodeBeamSolver.CrushSpec(ring*4+i,(ring+1)*4+i,
                    1000000,8000,25000,.35f,200000,.75f,retained?300000:0));
                railTags.Add(ring==0?Zone.RearCrush:Zone.FrontCrush);
                if(retained)
                    for(int j=0;j<4;j++) if(i!=j)
                    {
                        structural.Add(new NodeBeamSolver.BeamSpec(ring*4+i,(ring+1)*4+j,
                            100000,0,.04f,.8f,0,0,tensionOnly:true));
                        tags.Add(ring==0?Zone.RearRetention:Zone.FrontRetention);
                    }
            }
            beams=structural.ToArray();beamZones=tags.ToArray();
            crush=rails.ToArray();crushZones=railTags.ToArray();TotalMass=mass;
        }

        private static void AddBeam(List<NodeBeamSolver.BeamSpec> beams,List<Zone> tags,
            int a,int b,float stiffness,Zone zone)
        {
            beams.Add(new NodeBeamSolver.BeamSpec(a,b,stiffness,0,.04f,.3f,0,0));
            tags.Add(zone);
        }
        public NodeBeamSolver.NodeSpec Node(int i)=>nodes[i];
        public NodeBeamSolver.BeamSpec Beam(int i)=>beams[i];
        public NodeBeamSolver.CrushSpec Crush(int i)=>crush[i];
        public Zone BeamZone(int i)=>beamZones[i];
        public Zone CrushZone(int i)=>crushZones[i];

        // Optional full-width wall .25 m beyond the front or rear node centers.
        // With .1 m radii the initial clearance is .15 m.
        public NodeBeamSolver CreateSolver(bool wall=false,bool rearImpact=false)
        {
            float sign=rearImpact?-1:1;
            var planes=wall?new[]{new StaticPlaneContact(Vector3.back*sign,-2.35f,0)}:null;
            return new NodeBeamSolver(nodes,beams,compressionSpecs:crush,
                contactPlanes:planes,selfContactSettings:new SelfContactSettings(iterations:4));
        }

        // Half-width rigid barrier analogue, not a standardized crash test.
        // Front node centers on only one side initially face the finite box.
        public NodeBeamSolver CreateOffsetImpactSolver(bool left)
        {
            var barrier=new StaticBoxContact(
                new Vector3(left?-2:0,-1,2.35f),new Vector3(left?0:2,2,2.85f));
            return new NodeBeamSolver(nodes,beams,compressionSpecs:crush,
                contactBoxes:new[]{barrier},selfContactSettings:new SelfContactSettings(iterations:4));
        }

        // Narrow rigid side obstacle initially addresses the B-ring only.
        // This is a sideways-moving free chassis, not a moving deformable sled test.
        public NodeBeamSolver CreateSideImpactSolver(bool left,bool trackEnergy=false,bool continuous=false,bool constrainResting=false)
        {
            var barrier=new StaticBoxContact(
                new Vector3(left?-1.47f:.97f,-1,-.35f),
                new Vector3(left?-.97f:1.47f,2,.35f));
            return new NodeBeamSolver(nodes,beams,compressionSpecs:crush,
                contactBoxes:new[]{barrier},selfContactSettings:new SelfContactSettings(iterations:4),continuousStaticContact:continuous,continuousSelfContact:continuous,trackEnergy:trackEnergy,constrainRestingContact:constrainResting);
        }

        public void LaunchSide(NodeBeamSolver solver,float speed,bool left)
        {
            CheckSolver(solver);
            if(float.IsNaN(speed)||float.IsInfinity(speed)||speed<0)
                throw new ArgumentException("Invalid side launch speed.");
            for(int i=0;i<nodes.Length;i++)
                solver.ApplyImpulse(i,Vector3.right*(left?-1:1)*nodes[i].Mass*speed);
        }

        public Vector3 CenterOfMass(NodeBeamSolver solver)
        {
            CheckSolver(solver);
            Vector3 sum=Vector3.zero;
            for(int i=0;i<nodes.Length;i++) sum+=solver.Position(i)*nodes[i].Mass;
            return sum/TotalMass;
        }

        public readonly struct SideDeformation
        {
            // Signed inward displacement of B-ring nodes relative to the
            // matching A/C midpoint, and signed transverse width loss.
            public readonly float LowerIntrusion,UpperIntrusion,LowerWidthLoss,UpperWidthLoss;
            public SideDeformation(float lower,float upper,float lowerWidth,float upperWidth)
            {LowerIntrusion=lower;UpperIntrusion=upper;LowerWidthLoss=lowerWidth;UpperWidthLoss=upperWidth;}
            public float PeakInward => Mathf.Max(0,Mathf.Max(LowerIntrusion,UpperIntrusion));
            public float PeakWidthLoss => Mathf.Max(0,Mathf.Max(LowerWidthLoss,UpperWidthLoss));
        }

        public SideDeformation MeasureSideDeformation(NodeBeamSolver solver,bool left)
        {
            CheckSolver(solver);
            return MeasureSideGeometry(solver.Position,left,Width);
        }

        // Index contract: five rings of four nodes, same layout as ResearchChassis.
        // Rigid translation/rotation cancels; A/C deformation is not removed.
        public static SideDeformation MeasureSideGeometry(Func<int,Vector3> position,bool left,float restWidth)
        {
            if(position==null||float.IsNaN(restWidth)||float.IsInfinity(restWidth)||restWidth<=0)
                throw new ArgumentException("Invalid cabin reference geometry.");
            Vector3 lateral=Vector3.zero;
            foreach(int ring in new[]{4,12})
                lateral+=position(ring+1)-position(ring)+position(ring+3)-position(ring+2);
            if(float.IsNaN(lateral.sqrMagnitude)||float.IsInfinity(lateral.sqrMagnitude)||lateral.sqrMagnitude<1e-10f)
                throw new InvalidOperationException("Undefined lateral cabin reference.");
            lateral=lateral.normalized;
            int side=left?0:1;
            float sign=left?1:-1;
            float lower=sign*Vector3.Dot(position(8+side)-(position(4+side)+position(12+side))*.5f,lateral);
            float upper=sign*Vector3.Dot(position(10+side)-(position(6+side)+position(14+side))*.5f,lateral);
            return new SideDeformation(lower,upper,restWidth-Vector3.Distance(position(8),position(9)),
                restWidth-Vector3.Distance(position(10),position(11)));
        }

        public double SideCrushWork(NodeBeamSolver solver,Zone zone,bool left)
        {
            CheckSolver(solver);
            double work=0;
            for(int i=0;i<crush.Length;i++)
                if(crushZones[i]==zone && (nodes[crush[i].A].Position.x<0)==left)
                    work+=solver.CrushAbsorbedWork(i);
            return work;
        }

        public double MeanSidePermanentCrush(NodeBeamSolver solver,Zone zone,bool left)
        {
            CheckSolver(solver);
            double sum=0;int count=0;
            for(int i=0;i<crush.Length;i++)
                if(crushZones[i]==zone && (nodes[crush[i].A].Position.x<0)==left)
                {sum+=solver.CrushPermanentCompression(i);count++;}
            return count>0?sum/count:0;
        }

        // Signed yaw of the longitudinal cabin centerline projected onto XZ.
        // Not a rigid-body orientation or an occupant injury metric.
        public float CabinYawDegrees(NodeBeamSolver solver)
        {
            CheckSolver(solver);
            Vector3 direction=Vector3.zero;
            for(int i=0;i<4;i++) direction+=solver.Position(12+i)-solver.Position(4+i);
            if(direction.x*direction.x+direction.z*direction.z<1e-10f)
                throw new InvalidOperationException("Undefined projected cabin heading.");
            return Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg;
        }

        public void Launch(NodeBeamSolver solver,float speed,bool rear=false)
        {
            CheckSolver(solver);
            if(float.IsNaN(speed)||float.IsInfinity(speed)||speed<0)
                throw new ArgumentException("Invalid chassis launch speed.");
            for(int i=0;i<nodes.Length;i++)
                solver.ApplyImpulse(i,Vector3.forward*(rear?-1:1)*nodes[i].Mass*speed);
        }

        public double ZoneCrushWork(NodeBeamSolver solver,Zone zone)
        {
            CheckSolver(solver);
            double result=0;
            for(int i=0;i<crush.Length;i++) if(crushZones[i]==zone) result+=solver.CrushAbsorbedWork(i);
            return result;
        }
        public double MeanPermanentCrush(NodeBeamSolver solver,Zone zone)
        {
            CheckSolver(solver);
            double sum=0;int n=0;
            for(int i=0;i<crush.Length;i++) if(crushZones[i]==zone)
            { sum+=solver.CrushPermanentCompression(i);n++; }
            return n>0?sum/n:0;
        }
        public float CabinMaxAbsStrain(NodeBeamSolver solver)
        {
            CheckSolver(solver);
            float maximum=0;
            for(int i=0;i<beams.Length;i++)
            {
                if(beamZones[i]==Zone.FrontBumper||beamZones[i]==Zone.RearBumper||
                    beamZones[i]==Zone.FrontRetention||beamZones[i]==Zone.RearRetention) continue;
                var b=beams[i];
                maximum=Mathf.Max(maximum,Mathf.Abs(Vector3.Distance(solver.Position(b.A),solver.Position(b.B))/
                    solver.OriginalLength(i)-1));
            }
            return maximum;
        }
        private void CheckSolver(NodeBeamSolver solver)
        {
            if(solver==null||solver.NodeCount!=nodes.Length||solver.BeamCount!=beams.Length||solver.CrushCount!=crush.Length)
                throw new ArgumentException("Solver does not match chassis topology counts.");
        }
    }
}
