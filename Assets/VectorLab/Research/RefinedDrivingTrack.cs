using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Flat test facility; visible markings are not physical obstacles.
    // The same box definitions are consumed by the solver and renderer.
    public sealed class RefinedDrivingTrack
    {
        public enum Mode { Free, Braking, Slalom, Frontal, Offset, CrashArea, Runway, Meadow, City, Circuit }
        public enum MarkKind { White, Yellow, Orange, Blue }
        public enum DriftCourse { None, Skidpad, FigureEight, Slalom }
        public readonly struct Mark
        {
            public readonly Vector3 Center,Size;
            public readonly MarkKind Kind;
            public readonly float Yaw;
            public Mark(float x,float z,float width,float length,MarkKind kind,float yaw=0)
            {Center=new Vector3(x,.008f,z);Size=new Vector3(width,.012f,length);Kind=kind;Yaw=yaw;}
        }
        // Visual ground pieces; asphalt pieces are also the full-grip area.
        public readonly struct Strip
        {
            public readonly Vector3 Center,Size;
            public readonly bool Grass;
            public Strip(float minX,float maxX,float minZ,float maxZ,bool grass=false)
            {
                const float depth=.16f;
                Center=new Vector3((minX+maxX)*.5f,(grass?-.02f:0)-depth*.5f,(minZ+maxZ)*.5f);
                Size=new Vector3(maxX-minX,depth,maxZ-minZ);Grass=grass;
            }
        }
        public const float HalfWidth=40,MinZ=-35,MaxZ=125;
        public const float RunwayLength=3000,RunwayHalfWidth=22.5f,RunwayBrakeZ=2700;
        // Asphalt around the test pad and the crash area; the courses keep to the small pad in its middle.
        public const float WideHalfWidth=300,WideMinZ=-250,WideMaxZ=550;
        public const float AirfieldHalfWidth=450,AirfieldMargin=350;
        public readonly bool Wide;
        // Area this track may be driven in; the pad constants unless it is larger.
        public readonly float BoundHalfWidth=HalfWidth,BoundMinZ=MinZ,BoundMaxZ=MaxZ;
        public readonly Strip[] Strips;
        // Null means the plain flat pad.
        public readonly SpatialTerrain Terrain;
        public RefinedSpatialRoad CreateRoad()=>Terrain==null?null:new RefinedSpatialRoad(Terrain);
        public readonly Mode Scenario;
        public readonly string Name,Instruction;
        public readonly StaticBoxContact[] Obstacles;
        public readonly Mark[] Markings;
        public readonly DriftCourse Course;
        private readonly Vector3[] path;
        public int CoursePointCount=>path.Length;
        public Vector3 CoursePoint(int i)=>path[i];
        public const float CourseHalfWidth=3;
        public const float SlalomAmplitude=4,SlalomWavelength=32;
        public RefinedDrivingTrack(Mode mode,DriftCourse course=DriftCourse.None,bool wide=false)
        {
            if((int)course<0||(int)course>3||course!=DriftCourse.None&&mode!=Mode.Free)throw new ArgumentException("Invalid drift course");
            if(wide&&mode!=Mode.Free&&mode!=Mode.CrashArea)throw new ArgumentException("Only the pad has two sizes");
            Scenario=mode;Course=course;Wide=wide;
            if(wide){BoundHalfWidth=WideHalfWidth;BoundMinZ=WideMinZ;BoundMaxZ=WideMaxZ;}
            if(mode==Mode.Runway){BoundHalfWidth=AirfieldHalfWidth;BoundMinZ=-AirfieldMargin;BoundMaxZ=RunwayLength+AirfieldMargin;}
            if(mode==Mode.Circuit){BoundHalfWidth=Circuit.BoundHalfWidth-5;BoundMinZ=Circuit.BoundMinZ+5;BoundMaxZ=Circuit.BoundMaxZ-5;}
            if(mode==Mode.Meadow){BoundHalfWidth=SpatialMeadow.HalfSize-5;BoundMinZ=-BoundHalfWidth;BoundMaxZ=BoundHalfWidth;}
            if(mode==Mode.City){BoundHalfWidth=(float)Math.Max(-SpatialCity.EdgeMinX,SpatialCity.EdgeMaxX)+15;BoundMinZ=(float)SpatialCity.EdgeMinZ-15;BoundMaxZ=(float)SpatialCity.EdgeMaxZ+15;if(SpatialCityHill.Here)BoundMaxZ=Math.Max(BoundMaxZ,(float)(SpatialCityHill.North+40));}
            float halfWidth=BoundHalfWidth,minZ=BoundMinZ,maxZ=BoundMaxZ;
            var strips=new List<Strip>();
            var marks=new List<Mark>();
            var boxes=new List<StaticBoxContact>();
            void Line(float x,float z,float width,float length,MarkKind kind=MarkKind.White)
                =>marks.Add(new Mark(x,z,width,length,kind));
            // Continuous painted safety boundary, not a physical barrier.
            // Flat paint would cut through the meadow's hills.
            if(mode!=Mode.Meadow&&mode!=Mode.City&&mode!=Mode.Circuit)
            {
            Line(-halfWidth+.3f,(minZ+maxZ)*.5f,.16f,maxZ-minZ,MarkKind.Yellow);
            Line(halfWidth-.3f,(minZ+maxZ)*.5f,.16f,maxZ-minZ,MarkKind.Yellow);
            Line(0,minZ+.3f,2*halfWidth,.16f,MarkKind.Yellow);
            Line(0,maxZ-.3f,2*halfWidth,.16f,MarkKind.Yellow);
            }
            // A grid of lines gives the wide asphalt a scale.
            if(wide)
            {
                for(int x=-200;x<=200;x+=100)if(x!=0)Line(x,(minZ+maxZ)*.5f,.15f,maxZ-minZ-4);
                for(int z=-200;z<maxZ;z+=100)if(z!=0)Line(0,z,2*halfWidth-4,.15f);
            }
            switch(mode)
            {
                case Mode.Free:
                    Name="Free driving";Instruction="Explore the flat pad; painted boundary is non-solid.";
                    if(course==DriftCourse.None)for(int z=0;z<=100;z+=10)Line(0,z,.12f,3);
                    break;
                case Mode.Braking:
                    Name="Braking straight";Instruction="Accelerate, then brake at the yellow line (40 m).";
                    Lane(4);
                    Line(0,40,8,.35f,MarkKind.Yellow);
                    for(int z=45;z<=100;z+=5)
                    {Line(-3.5f,z,1,.12f);Line(3.5f,z,1,.12f);}
                    break;
                case Mode.Slalom:
                    Name="Slalom";Instruction="Weave around alternating orange ground markers (non-solid).";
                    Lane(6);
                    for(int i=0;i<9;i++)
                    {float x=i%2==0?-2:2;float z=12+i*9;Line(x,z,1.25f,1.25f,MarkKind.Orange);}
                    break;
                case Mode.Frontal:
                    Name="Frontal collision";Instruction="Drive straight into the solid orange wall at 38 m.";
                    Lane(5);
                    boxes.Add(new StaticBoxContact(new Vector3(-5,0,38),new Vector3(5,2,39)));
                    Line(0,36,10,.3f,MarkKind.Yellow);
                    break;
                case Mode.Offset:
                    Name="Offset collision";Instruction="Aim straight for the narrow solid right-half barrier at 38 m.";
                    Lane(5);
                    boxes.Add(new StaticBoxContact(new Vector3(0,0,38),new Vector3(2.5f,2,39)));
                    Line(1.25f,36,2.5f,.3f,MarkKind.Yellow);
                    break;
                case Mode.CrashArea:
                    Name="Crash test area";Instruction="Wall ahead at 38 m, poles left, narrow barrier right, jump and bridge ramps far right, tilt ramp far left.";
                    boxes.Add(new StaticBoxContact(new Vector3(-5,0,38),new Vector3(5,2,39)));
                    for(int i=0;i<3;i++)boxes.Add(new StaticBoxContact(new Vector3(-12.22f,0,20+15*i),new Vector3(-11.78f,2,20.44f+15*i)));
                    boxes.Add(new StaticBoxContact(new Vector3(-23,0,10),new Vector3(-22,2,60)));
                    boxes.Add(new StaticBoxContact(new Vector3(10,0,75),new Vector3(12.5f,2,76)));
                    Line(0,36,10,.3f,MarkKind.Yellow);Line(11.25f,73,2.5f,.3f,MarkKind.Yellow);
                    for(int z=0;z<=30;z+=10)Line(0,z,.12f,3);
                    Terrain=new SpatialTerrain(new[]{
                        new SpatialTerrain.Ramp(20,2.5,40,1.2,10,2,2),      // jump
                        new SpatialTerrain.Ramp(31,2.5,40,1.2,12,10,12),    // bridge
                        new SpatialTerrain.Ramp(-31,.6,40,.8,8,4,8)});      // one side only
                    break;
                case Mode.Meadow:
                    Name="Meadow";Instruction="1 km of hills. Follow the dirt road or cut across the slippery grass.";
                    Terrain=SpatialTerrain.CreateMeadow();
                    break;
                case Mode.Circuit:
                    Name="Circuit";Instruction="Racing circuit, clockwise. Laps are timed at the line under the gantry.";
                    Terrain=SpatialTerrain.CreateCircuit();
                    break;
                case Mode.City:
                    Name="Town";Instruction="Town centre with traffic, signals and people on foot. Keep right and mind the crossings.";
                    Terrain=SpatialTerrain.CreateCity();marks.AddRange(SpatialCityScenery.CreateMarks());
                    break;
                case Mode.Runway:
                    Name="Runway";Instruction="3 km straight, yellow line every 500 m. Brake from top speed at the orange line (2,700 m).";
                    strips.Add(new Strip(-halfWidth,halfWidth,minZ,maxZ,grass:true));
                    strips.Add(new Strip(-RunwayHalfWidth,RunwayHalfWidth,-30,RunwayLength+30));
                    strips.Add(new Strip(SpatialRunwayScenery.ApronMinX,-RunwayHalfWidth,SpatialRunwayScenery.ApronMinZ,SpatialRunwayScenery.ApronMaxZ));
                    // Parallel taxiway with four links to drive back on.
                    strips.Add(new Strip(60,78,-30,RunwayLength+30));
                    Line(69,RunwayLength*.5f,.3f,RunwayLength+40,MarkKind.Yellow);
                    foreach(float z in new[]{0f,1000f,2000f,RunwayLength})
                    {strips.Add(new Strip(RunwayHalfWidth,60,z-12,z+12));Line(45,z,48,.3f,MarkKind.Yellow);}
                    foreach(int side in new[]{-1,1})
                    {
                        Line(side*(RunwayHalfWidth-1),RunwayLength*.5f,.9f,RunwayLength);
                        for(int i=0;i<4;i++)foreach(float z in new[]{25f,RunwayLength-25})
                            Line(side*(4+4*i),z,1.8f,30);
                    }
                    for(int z=75;z<RunwayLength-60;z+=60)Line(0,z,.9f,30);
                    for(int z=500;z<RunwayLength;z+=500)Line(0,z,2*RunwayHalfWidth-3,.6f,MarkKind.Yellow);
                    Line(0,RunwayBrakeZ,2*RunwayHalfWidth-3,1.5f,MarkKind.Orange);
                    break;
                default:throw new ArgumentOutOfRangeException(nameof(mode));
            }
            var points=new List<Vector3>();
            void Ring(float x,float z,float radius,int sign)
            {
                // Start at the shared tangent point on x=0.
                for(int i=0;i<=48;i++)
                {
                    double a=sign*2*Math.PI*i/48;
                    points.Add(new Vector3(x-(float)(x*Math.Cos(a)),0,z+radius*(float)Math.Sin(a)));
                }
            }
            switch(course)
            {
                case DriftCourse.Skidpad:
                    Name="Drift skidpad";Instruction="Follow the blue circle; painted course is non-solid.";
                    Ring(16,12,16,1);break;
                case DriftCourse.FigureEight:
                    Name="Drift figure eight";Instruction="Alternate the two tangent circles at their shared crossing.";
                    Ring(14,14,14,1);Ring(-14,14,14,1);break;
                case DriftCourse.Slalom:
                    Name="Drift slalom";Instruction="Follow the blue weaving line between orange markers.";
                    for(int i=0;i<=48;i++)
                    {
                        float z=8+2*i;
                        points.Add(new Vector3(SlalomAmplitude*(float)Math.Sin((z-8)*2*Math.PI/SlalomWavelength),0,z));
                    }
                    for(int i=0;i<6;i++)Line(0,16+16*i,1,1,MarkKind.Orange);
                    break;
            }
            path=points.ToArray();
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];var d=b-a;
                if(d.sqrMagnitude<1e-8f)continue;
                var center=(a+b)*.5f;
                marks.Add(new Mark(center.x,center.z,.18f,d.magnitude+.02f,MarkKind.Blue,
                    (float)(Math.Atan2(d.x,d.z)*180/Math.PI)));
            }
            if(mode!=Mode.Circuit)Line(0,4,3,.18f,MarkKind.Blue);
            if(mode==Mode.Runway)
            {
                var paved=new List<SpatialTerrain.Area>();
                foreach(var s in strips)
                    if(!s.Grass)paved.Add(new SpatialTerrain.Area(s.Center.x-s.Size.x*.5,s.Center.x+s.Size.x*.5,s.Center.z-s.Size.z*.5,s.Center.z+s.Size.z*.5));
                Terrain=new SpatialTerrain(paved:paved.ToArray());
            }
            Obstacles=boxes.ToArray();Markings=marks.ToArray();Strips=strips.ToArray();
            void Lane(float half)
            {
                Line(-half,52,.15f,112);Line(half,52,.15f,112);
                for(int z=8;z<=104;z+=8)Line(0,z,.12f,2.5f);
            }
        }
        // Nearest polyline distance, not lap progress or a collision constraint.
        public float CourseDistance(Vector3 point)
        {
            if(path.Length<2||float.IsNaN(point.x)||float.IsInfinity(point.x)||float.IsNaN(point.z)||float.IsInfinity(point.z))
                return float.PositiveInfinity;
            point.y=0;float best=float.PositiveInfinity;
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var d=path[i]-a;float length=d.sqrMagnitude;
                float t=length>1e-8f?Math.Max(0,Math.Min(1,Vector3.Dot(point-a,d)/length)):0;
                best=Math.Min(best,(point-a-d*t).sqrMagnitude);
            }
            return (float)Math.Sqrt(best);
        }
        public bool Contains(Vector3 point)
        {
            if(Scenario==Mode.City&&OuterLand.Here&&(point.x>OuterLand.RingEast+15||point.x<OuterLand.RingWest-15||point.z<OuterLand.RingSouth-15))return OuterLand.Open(point.x,point.z);
            return Math.Abs(point.x)<=BoundHalfWidth&&point.z>=BoundMinZ&&point.z<=BoundMaxZ;
        }
    }

    // Observational telemetry: no forces, rewards, lap counting or steering.
    // A qualified sample is only a documented research proxy for drift.
    public sealed class SpatialDriftMetrics
    {
        public const double MinimumForward=6,MinimumSlip=10,MaximumSlip=40;
        public readonly struct Totals
        {
            public readonly int Ticks,ValidTicks,QualifiedTicks;
            public readonly double Seconds,ValidSeconds,DriftSeconds,LongestDriftSeconds,PeakSlip,MeanAbsSlip,OnCourseSeconds;
            internal Totals(int ticks,int valid,int qualified,double seconds,double validSeconds,double drift,double longest,double peak,double mean,double onCourse)
            {Ticks=ticks;ValidTicks=valid;QualifiedTicks=qualified;Seconds=seconds;ValidSeconds=validSeconds;DriftSeconds=drift;
                LongestDriftSeconds=longest;PeakSlip=peak;MeanAbsSlip=mean;OnCourseSeconds=onCourse;}
        }
        private sealed class Accumulator
        {
            public int Ticks,Valid,Qualified;
            public double Time,ValidTime,Drift,Streak,Longest,Peak,SlipIntegral,OnCourse;
            public Totals Snapshot=>new Totals(Ticks,Valid,Qualified,Time,ValidTime,Drift,Longest,Peak,ValidTime>0?SlipIntegral/ValidTime:0,OnCourse);
        }
        private readonly Accumulator[] modes={new Accumulator(),new Accumulator()};
        public Totals Normal=>modes[0].Snapshot;
        public Totals Drift=>modes[1].Snapshot;
        public double LastSlip { get; private set; }
        public bool LastValid { get; private set; }
        public bool LastQualified { get; private set; }
        public double LastDistance { get; private set; }=double.PositiveInfinity;
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        public void Sample(double dt,bool drift,double forward,double lateral,double distance,bool healthy)
        {
            if(!(dt>0&&dt<=1))throw new ArgumentException("Invalid telemetry timestep");
            int index=drift?1:0;var a=modes[index];modes[1-index].Streak=0;
            a.Ticks++;a.Time+=dt;
            LastDistance=Finite(distance)&&distance>=0?distance:double.PositiveInfinity;
            bool onCourse=LastDistance<=RefinedDrivingTrack.CourseHalfWidth;
            if(onCourse)a.OnCourse+=dt;
            LastValid=healthy&&Finite(forward)&&Finite(lateral)&&forward>=MinimumForward&&forward<=300&&Math.Abs(lateral)<=300;
            LastSlip=LastValid?Math.Atan2(lateral,forward)*180/Math.PI:0;
            double abs=Math.Abs(LastSlip);
            if(LastValid){a.Valid++;a.ValidTime+=dt;a.Peak=Math.Max(a.Peak,abs);a.SlipIntegral+=abs*dt;}
            LastQualified=LastValid&&onCourse&&abs>=MinimumSlip&&abs<=MaximumSlip;
            if(LastQualified){a.Qualified++;a.Drift+=dt;a.Streak+=dt;a.Longest=Math.Max(a.Longest,a.Streak);}
            else a.Streak=0;
        }
        public void Reset()
        {
            modes[0]=new Accumulator();modes[1]=new Accumulator();
            LastSlip=0;LastValid=LastQualified=false;LastDistance=double.PositiveInfinity;
        }
    }

    // Ordered route observer and research driver; inputs go through the
    // ordinary session controls. Never changes position, velocity or forces.
    public sealed class SpatialCourseDriver
    {
        public enum Status { Approach, Running, Complete, Invalid }
        public const float StartRadius=1.5f,GateRadius=.75f,MaximumSampleSpeed=60;
        private readonly Vector3[] route;
        private readonly double[] lengths,curvature,signedCurvature;
        public const double NominalWheelbase=2.6,MaximumLateralAcceleration=4.0;
        private Vector3 previous;
        private bool hasPrevious;
        private int next;
        public int GateCount=>route.Length;
        public int PassedGates=>next;
        public double Length=>lengths[lengths.Length-1];
        public double Progress { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public Status State { get; private set; }
        public SpatialCourseDriver(RefinedDrivingTrack track)
        {
            if(track==null||track.CoursePointCount<2)throw new ArgumentException("Course required");
            var points=new List<Vector3>();
            for(int i=0;i<track.CoursePointCount;i++)
            {
                var p=track.CoursePoint(i);
                if(points.Count==0||(p-points[points.Count-1]).sqrMagnitude>1e-6f)points.Add(p);
            }
            route=points.ToArray();lengths=new double[route.Length];curvature=new double[route.Length];signedCurvature=new double[route.Length];
            for(int i=1;i<route.Length;i++)lengths[i]=lengths[i-1]+(route[i]-route[i-1]).magnitude;
            for(int i=1;i<route.Length-1;i++)
            {
                var a=route[i]-route[i-1];var b=route[i+1]-route[i];
                // Discrete circumcircle curvature from three consecutive points.
                double denominator=(double)a.magnitude*b.magnitude*(a+b).magnitude;
                signedCurvature[i]=denominator>1e-8?2*Vector3.Cross(a,b).y/denominator:0;
                curvature[i]=Math.Abs(signedCurvature[i]);
            }
            curvature[0]=curvature[1];curvature[route.Length-1]=curvature[route.Length-2];
            signedCurvature[0]=signedCurvature[1];signedCurvature[route.Length-1]=signedCurvature[route.Length-2];
            Reset();
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static bool Finite(Vector3 p)=>Finite(p.x)&&Finite(p.y)&&Finite(p.z);
        private static double Clamp(double x,double min,double max)=>Math.Max(min,Math.Min(max,x));
        public void Reset()
        {State=Status.Approach;next=0;Progress=ElapsedSeconds=0;hasPrevious=false;previous=Vector3.zero;}
        public void Sample(Vector3 point,double dt,bool healthy)
        {
            if(!(dt>0&&dt<=1))throw new ArgumentException("Invalid course timestep");
            if(State==Status.Complete||State==Status.Invalid)return;
            if(!healthy||!Finite(point)||Math.Abs(point.x)>RefinedDrivingTrack.HalfWidth||
                point.z<RefinedDrivingTrack.MinZ||point.z>RefinedDrivingTrack.MaxZ)
            {State=Status.Invalid;return;}
            point.y=0;
            var delta=hasPrevious?point-previous:Vector3.zero;
            if(hasPrevious&&delta.magnitude>MaximumSampleSpeed*dt+1e-4)
            {State=Status.Invalid;return;}
            previous=point;
            bool observed=hasPrevious;hasPrevious=true;
            if(State==Status.Approach)
            {
                if((point-route[0]).magnitude<=StartRadius)
                {next=1;State=Status.Running;}
                return;
            }
            ElapsedSeconds+=dt;
            var a=route[next-1];var b=route[next];var segment=b-a;
            float distance=segment.magnitude;var tangent=segment/distance;
            double along=Vector3.Dot(point-a,tangent);
            double across=(point-a-tangent*(float)along).magnitude;
            // Only the next ordered gate can advance, with forward movement
            // along its segment. Crossing another loop is not lap credit.
            if(observed&&Vector3.Dot(delta,tangent)>1e-5f&&along>=distance-GateRadius&&
                across<=GateRadius&&(point-b).magnitude<=GateRadius)
            {
                Progress=lengths[next];next++;
                if(next==route.Length){State=Status.Complete;return;}
            }
            else if(observed&&Vector3.Dot(delta,tangent)>0&&across<=RefinedDrivingTrack.CourseHalfWidth)
                Progress=Math.Max(Progress,lengths[next-1]+Clamp(along,0,Math.Max(0,distance-GateRadius)));
        }
        // Pure pursuit with a bounded speed target; no automatic handbrake,
        // countersteer or claim of sustained drifting.
        public RefinedSpatialDrivingSession.Input Command(Vector3 center,Vector3 heading,double forward)
        {
            if(State==Status.Complete||State==Status.Invalid||!Finite(center)||!Finite(heading)||
                !Finite(forward)||forward< -1||forward>MaximumSampleSpeed)
                return new RefinedSpatialDrivingSession.Input(brake:true);
            center.y=heading.y=0;
            if(heading.sqrMagnitude<1e-6f)return new RefinedSpatialDrivingSession.Input(brake:true);
            heading=heading.normalized;
            var target=route[0];
            double speedTarget=5.5;
            if(State==Status.Running)
            {
                double lookahead=Clamp(3+Math.Max(0,forward)*.45,3,7);
                double targetDistance=Math.Min(Length,Math.Max(lengths[next-1],Progress)+lookahead);
                int i=next;
                while(i<route.Length-1&&lengths[i]<targetDistance)i++;
                target=route[i-1]+(route[i]-route[i-1])*(float)Clamp(
                    (targetDistance-lengths[i-1])/(lengths[i]-lengths[i-1]),0,1);
                speedTarget=Clamp(Length-Progress,2,7.5);
            }
            var offset=target-center;var right=Vector3.Cross(Vector3.up,heading);
            double ahead=Vector3.Dot(offset,heading),side=Vector3.Dot(offset,right);
            double angle=Math.Atan2(2*2.6*side,Math.Max(1,offset.sqrMagnitude))*180/Math.PI;
            if(ahead<0){angle=side>=0?26:-26;speedTarget=Math.Min(speedTarget,2);}
            float steer=(float)Clamp(angle/RefinedDrivingHandling.SteeringLimit((float)forward),-1,1);
            float gas=(float)Clamp((speedTarget-forward)*.3,0,1);
            float brake=(float)Clamp((forward-speedTarget-.4)*.4,0,1);
            return new RefinedSpatialDrivingSession.Input(gas,0,brake,steer);
        }

        public double RouteCurvature(int point)=>curvature[point];
        public double ActiveSignedCurvature=>State==Status.Running?signedCurvature[next]:0;
        public readonly struct Plan
        {
            public readonly RefinedSpatialDrivingSession.Input Input;
            public readonly Vector3 Target;
            public readonly double TargetSpeed,Lookahead,Curvature,CrossTrack;
            public readonly bool GateRecovery;
            public Plan(RefinedSpatialDrivingSession.Input input,Vector3 target,double speed,double lookahead,double curvature,double crossTrack,bool recovery)
            {Input=input;Target=target;TargetSpeed=speed;Lookahead=lookahead;Curvature=curvature;CrossTrack=crossTrack;GateRecovery=recovery;}
        }
        private Vector3 AtDistance(double distance,int from)
        {
            int i=from;
            while(i<route.Length-1&&lengths[i]<distance)i++;
            return route[i-1]+(route[i]-route[i-1])*(float)Clamp((distance-lengths[i-1])/(lengths[i]-lengths[i-1]),0,1);
        }
        // An alternative read-only policy. Local projection is deliberately
        // independent of the monotone progress ledger, which cannot roll back.
        public Plan AdaptiveCommand(Vector3 center,Vector3 heading,double forward)
        {
            if(State==Status.Complete||State==Status.Invalid||!Finite(center)||!Finite(heading)||
                !Finite(forward)||forward< -1||forward>MaximumSampleSpeed)
                return new Plan(new RefinedSpatialDrivingSession.Input(brake:true),Vector3.zero,0,0,0,0,false);
            center.y=heading.y=0;
            if(heading.sqrMagnitude<1e-6f)
                return new Plan(new RefinedSpatialDrivingSession.Input(brake:true),Vector3.zero,0,0,0,0,false);
            heading=heading.normalized;
            var target=route[0];
            double speed=7.5,lookahead=0,bend=0,cross=0;
            bool recovery=false;
            if(State==Status.Approach)
            {
                double remaining=(target-center).magnitude;
                // Brake toward the entry envelope, while permitting a faster
                // straight approach than the original constant 5.5 m/s.
                speed=Math.Min(8.5,Math.Sqrt(6.5*6.5+2*2.0*remaining));
            }
            else
            {
                var a=route[next-1];var b=route[next];var d=b-a;
                double length=d.magnitude;var tangent=d/(float)length;
                double along=Vector3.Dot(center-a,tangent);
                cross=(center-a-tangent*(float)along).magnitude;
                double local=lengths[next-1]+Clamp(along,0,length);
                // Preview upcoming curvature to reduce speed before a bend.
                for(int i=Math.Max(0,next-1);i<route.Length&&lengths[i]<=local+10;i++)
                    bend=Math.Max(bend,curvature[i]);
                bend=Math.Max(bend,curvature[next]);
                speed=Math.Min(8.5,Math.Sqrt(MaximumLateralAcceleration/Math.Max(.001,bend)));
                speed=Math.Min(speed,Math.Sqrt(2*2.0*Math.Max(0,Length-local)+4));
                lookahead=Clamp((2.0+Math.Max(0,forward)*.32)/(1+4*bend),1.5,4.5);
                recovery=along>length+GateRadius*.25||cross>GateRadius*.65;
                if(recovery)
                {
                    // Reacquire the active gate, never target a later loop.
                    // Braking/steering remain subject to normal actuators.
                    target=b;speed=Math.Min(speed,2.5);
                    lookahead=(target-center).magnitude;
                }
                else target=AtDistance(Math.Min(Length,local+lookahead),next);
            }
            var offset=target-center;
            double ahead=Vector3.Dot(offset,heading),side=Vector3.Dot(offset,Vector3.Cross(Vector3.up,heading));
            double angle=Math.Atan2(2*NominalWheelbase*side,Math.Max(.25,offset.sqrMagnitude))*180/Math.PI;
            if(ahead<0){angle=side>=0?26:-26;speed=Math.Min(speed,2);}
            float steer=(float)Clamp(angle/RefinedDrivingHandling.SteeringLimit((float)forward),-1,1);
            float gas=(float)Clamp((speed-forward)*.4,0,1);
            float brake=(float)Clamp((forward-speed-.25)*.5,0,1);
            return new Plan(new RefinedSpatialDrivingSession.Input(gas,0,brake,steer),target,speed,lookahead,bend,cross,recovery);
        }

        public SpatialDriftFeedback.Result DriftFeedbackCommand(Vector3 center,Vector3 heading,double forward,
            double lateral,double yaw,double rearGrip,bool enabled,bool healthy)
        {
            var plan=AdaptiveCommand(center,heading,forward);
            return SpatialDriftFeedback.Evaluate(plan.Input,ActiveSignedCurvature,forward,lateral,yaw,rearGrip,
                enabled,healthy,State==Status.Running&&!plan.GateRecovery&&plan.TargetSpeed>=6);
        }
    }

    // Research driver policy, not a production stability controller.
    // Positive yaw/curvature turns right; an outward drift then has negative
    // body lateral velocity. No steering or force is applied outside Input.
    public static class SpatialDriftFeedback
    {
        public enum Phase { Base, Tracking, Recovery, Invalid }
        public const double TargetSlipDegrees=12,MinimumSpeed=6,MaximumSpeed=18,MinimumSlipDegrees=4;
        public const double MaximumCorrection=.45,MaximumTrackingSlipDegrees=35,MaximumTrackingYaw=1.5;
        public readonly struct Result
        {
            public readonly RefinedSpatialDrivingSession.Input Input;
            public readonly Phase State;
            public readonly double Slip,TargetSlip,TargetYaw,Correction,ThrottleFactor;
            public Result(RefinedSpatialDrivingSession.Input input,Phase state=Phase.Base,double slip=0,double targetSlip=0,
                double targetYaw=0,double correction=0,double throttleFactor=1)
            {Input=input;State=state;Slip=slip;TargetSlip=targetSlip;TargetYaw=targetYaw;Correction=correction;ThrottleFactor=throttleFactor;}
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp(double x,double min,double max)=>Math.Max(min,Math.Min(max,x));
        public static Result Evaluate(RefinedSpatialDrivingSession.Input baseline,double signedCurvature,double forward,
            double lateral,double yaw,double rearGrip,bool enabled,bool healthy,bool trackingAllowed)
        {
            if(!enabled)return new Result(baseline);
            if(!healthy||!Finite(forward)||!Finite(lateral)||!Finite(yaw)||!Finite(signedCurvature)||
                Math.Abs(forward)>300||Math.Abs(lateral)>300||Math.Abs(yaw)>20||Math.Abs(signedCurvature)>1||
                !(rearGrip>=0&&rearGrip<=1))
                return new Result(new RefinedSpatialDrivingSession.Input(brake:true),Phase.Invalid,throttleFactor:0);
            if(!trackingAllowed||baseline.Brake||baseline.Reverse||baseline.ParkingBrake||
                forward<MinimumSpeed||forward>MaximumSpeed||Math.Abs(signedCurvature)<.015)
                return new Result(baseline);
            double slip=Math.Atan2(lateral,forward),abs=Math.Abs(slip)*180/Math.PI;
            double turn=Math.Sign(signedCurvature);
            double target=-turn*TargetSlipDegrees*Math.PI/180;
            double targetYaw=Clamp(forward*signedCurvature,-.8,.8);
            // Excessive or wrong-way slide falls back to a bounded recovery
            // steer with no drive request. No automatic handbrake.
            if(abs>=MaximumTrackingSlipDegrees||Math.Abs(yaw)>=MaximumTrackingYaw||(abs>=10&&slip*turn>0))
            {
                double recover=RefinedDrivingHandling.RecoverySteer(forward,lateral,yaw,rearGrip);
                double correction=Clamp(recover-baseline.Steer,-MaximumCorrection,MaximumCorrection);
                return new Result(new RefinedSpatialDrivingSession.Input(0,0,baseline.BrakePedal,
                    (float)Clamp(baseline.Steer+correction,-1,1)),Phase.Recovery,slip,0,0,correction,0);
            }
            if(abs<MinimumSlipDegrees||slip*turn>=0)return new Result(baseline,slip:slip);
            double blend=Clamp((forward-MinimumSpeed)/2,0,1)*Clamp((abs-MinimumSlipDegrees)/4,0,1)*(.5+.5*rearGrip);
            double steerCorrection=Clamp((1.6*(slip-target)-.35*(yaw-targetYaw))*blend,-MaximumCorrection,MaximumCorrection);
            // Correct slip magnitude only within existing speed governor.
            // Zero baseline throttle remains zero, and no extra brake request.
            double gasFactor=Clamp(1+blend*(.45*(TargetSlipDegrees-abs)/TargetSlipDegrees-.25*Math.Abs(yaw-targetYaw)),.25,1.2);
            return new Result(new RefinedSpatialDrivingSession.Input((float)Clamp(baseline.ThrottlePedal*gasFactor,0,1),
                0,baseline.BrakePedal,(float)Clamp(baseline.Steer+steerCorrection,-1,1)),Phase.Tracking,
                slip,target,targetYaw,steerCorrection,gasFactor);
        }
    }

    // Stateful research driver, with a one-shot mechanical parking pulse.
    // Caller supplies only committed measurements once per physics tick.
    // Never modifies the solver, route observer or player controls.
    public sealed class SpatialDriftEntry
    {
        public enum Phase { Approach, Initiate, Sustain, Recover, Cooldown, Invalid, Prepare, Observe }
        public enum ObserveFeedbackComponents { Both, SlipOnly, YawOnly }
        public const double EntryMinimumSpeed=6,EntryMaximumSpeed=12,EntryMaximumSeconds=.16,
            SustainMaximumSeconds=1.5,RecoveryMinimumSeconds=.2,RecoveryMaximumSeconds=1,
            CooldownSeconds=.6,EntrySlipDegrees=8,StableSlipDegrees=4,StableYaw=.35;
        public readonly struct Tuning
        {
            public readonly double PrepareSeconds,PulseSeconds,ObserveSeconds,TurnBias,ObserveMinimumSpeed,ObserveThrottleScale,ObserveSteerGain,ProactiveReleaseSpeed,PulseTurnBias;
            public readonly bool ReverseObserveCorrection;
            public readonly ObserveFeedbackComponents ObserveComponents;
            public readonly double ObserveCorrectionCap,ObserveTaperStartSeconds,ObserveLateGainStartSeconds;
            public Tuning(double prepareSeconds,double pulseSeconds,double observeSeconds,double turnBias,double observeMinimumSpeed=EntryMinimumSpeed,
                double observeThrottleScale=.35,double observeSteerGain=0,double proactiveReleaseSpeed=EntryMinimumSpeed,double? pulseTurnBias=null,bool reverseObserveCorrection=false,ObserveFeedbackComponents observeComponents=ObserveFeedbackComponents.Both,double observeCorrectionCap=MaximumObserveSteerCorrection,double observeTaperStartSeconds=0,double observeLateGainStartSeconds=0)
            {
                double pulseBias=pulseTurnBias??turnBias;
                if(!((observeLateGainStartSeconds==0||(observeLateGainStartSeconds>=.05&&observeLateGainStartSeconds<observeSeconds&&
                    observeSteerGain>0&&observeSteerGain<1.6&&observeComponents==ObserveFeedbackComponents.SlipOnly&&reverseObserveCorrection&&observeTaperStartSeconds==0))&&
                    (observeTaperStartSeconds==0||(observeTaperStartSeconds>=.05&&observeTaperStartSeconds<observeSeconds&&observeSteerGain>0))&&
                    observeCorrectionCap>=MaximumObserveSteerCorrection&&observeCorrectionCap<=MaximumExperimentalObserveSteerCorrection&&
                    (observeCorrectionCap==MaximumObserveSteerCorrection||(observeSeconds>0&&observeSteerGain>0))&&pulseBias>=0&&pulseBias<=.35&&prepareSeconds>=0&&prepareSeconds<=.3&&pulseSeconds>=.08&&pulseSeconds<=.32&&
                    observeSeconds>=0&&observeSeconds<=.35&&turnBias>=0&&turnBias<=.35&&observeMinimumSpeed>=5.5&&observeMinimumSpeed<=EntryMinimumSpeed&&
                    observeThrottleScale>=.35&&observeThrottleScale<=1&&observeSteerGain>=0&&observeSteerGain<=1.6&&
                    proactiveReleaseSpeed>=EntryMinimumSpeed&&proactiveReleaseSpeed<=7&&
                    (proactiveReleaseSpeed==EntryMinimumSpeed||observeSeconds>0)&&
                    (observeComponents==ObserveFeedbackComponents.Both||
                     ((observeComponents==ObserveFeedbackComponents.SlipOnly||observeComponents==ObserveFeedbackComponents.YawOnly)&&observeSteerGain>0&&observeSeconds>0))))
                    throw new ArgumentException("Invalid drift entry tuning");
                PrepareSeconds=prepareSeconds;PulseSeconds=pulseSeconds;ObserveSeconds=observeSeconds;TurnBias=turnBias;ObserveMinimumSpeed=observeMinimumSpeed;
                ObserveThrottleScale=observeThrottleScale;ObserveSteerGain=observeSteerGain;ProactiveReleaseSpeed=proactiveReleaseSpeed;PulseTurnBias=pulseBias;ReverseObserveCorrection=reverseObserveCorrection;ObserveComponents=observeComponents;ObserveCorrectionCap=observeCorrectionCap;ObserveTaperStartSeconds=observeTaperStartSeconds;ObserveLateGainStartSeconds=observeLateGainStartSeconds;
            }
            public static Tuning Original=>new Tuning(0,EntryMaximumSeconds,0,.15);
        }
        public Tuning Settings { get; }
        public SpatialDriftEntry():this(Tuning.Original){}
        public SpatialDriftEntry(Tuning tuning)
        {
            // Revalidate default(struct) as well as explicitly constructed values.
            Settings=new Tuning(tuning.PrepareSeconds,tuning.PulseSeconds,tuning.ObserveSeconds,tuning.TurnBias,tuning.ObserveMinimumSpeed,tuning.ObserveThrottleScale,tuning.ObserveSteerGain,tuning.ProactiveReleaseSpeed,tuning.PulseTurnBias,tuning.ReverseObserveCorrection,tuning.ObserveComponents,tuning.ObserveCorrectionCap,tuning.ObserveTaperStartSeconds,tuning.ObserveLateGainStartSeconds);
        }
        [Flags]
        public enum Blocker { None=0,Course=1,GateRecovery=2,ParkingUnavailable=4,Brake=8,LowSpeed=16,HighSpeed=32,
            TargetSpeed=64,Curvature=128,Direction=256,Danger=512,Invalid=1024 }
        public Blocker LastBlockers { get; private set; }
        private double elapsed;
        private int direction;
        public Phase State { get; private set; }
        public int Attempts { get; private set; }
        public int Sustains { get; private set; }
        public int Recoveries { get; private set; }
        public double PhaseSeconds=>elapsed;
        public const double MaximumObserveSteerCorrection=.20,MaximumExperimentalObserveSteerCorrection=.35;
        public double LastObserveRawCorrection { get; private set; }
        public double LastObserveCappedCorrection { get; private set; }
        public double LastObserveTaperFactor { get; private set; }
        public double LastObserveEffectiveGain { get; private set; }
        public bool LastObserveCapLimited { get; private set; }
        public double LastObserveSteerCorrection { get; private set; }
        public bool LastProactiveRelease { get; private set; }
        public void Reset(){State=Phase.Approach;elapsed=0;direction=0;Attempts=Sustains=Recoveries=0;LastBlockers=Blocker.None;LastObserveSteerCorrection=LastObserveRawCorrection=LastObserveCappedCorrection=0;LastObserveCapLimited=false;LastObserveTaperFactor=0;LastObserveEffectiveGain=0;LastProactiveRelease=false;}
        private void Enter(Phase phase)
        {
            State=phase;elapsed=0;
            if(phase==Phase.Initiate)Attempts++;
            if(phase==Phase.Sustain)Sustains++;
            if(phase==Phase.Recover)Recoveries++;
        }
        private static bool Finite(double x)=>!double.IsNaN(x)&&!double.IsInfinity(x);
        private static double Clamp(double x,double min,double max)=>Math.Max(min,Math.Min(max,x));
        public RefinedSpatialDrivingSession.Input Step(double dt,SpatialCourseDriver.Plan plan,double curvature,
            double forward,double lateral,double yaw,double rearGrip,bool enabled,bool healthy,bool courseRunning,bool parkingAvailable)
        {
            if(!(dt>0&&dt<=.05))throw new ArgumentException("Invalid drift entry timestep");
            var input=plan.Input;
            LastObserveSteerCorrection=LastObserveRawCorrection=LastObserveCappedCorrection=0;LastObserveCapLimited=false;LastObserveTaperFactor=0;LastObserveEffectiveGain=0;LastProactiveRelease=false;
            if(!enabled){Reset();return input;}
            if(State==Phase.Invalid||!healthy||!Finite(curvature)||!Finite(forward)||!Finite(lateral)||!Finite(yaw)||
                Math.Abs(curvature)>1||Math.Abs(forward)>300||Math.Abs(lateral)>300||Math.Abs(yaw)>20||
                !(rearGrip>=0&&rearGrip<=1))
            {
                LastBlockers=Blocker.Invalid;
                if(State!=Phase.Invalid)Enter(Phase.Invalid);
                return new RefinedSpatialDrivingSession.Input(brake:true);
            }
            elapsed+=dt;
            double slip=Math.Atan2(lateral,Math.Max(.001,forward))*180/Math.PI;
            int turn=Math.Sign(curvature);
            LastBlockers=Blocker.None;
            if(!courseRunning)LastBlockers|=Blocker.Course;
            if(plan.GateRecovery)LastBlockers|=Blocker.GateRecovery;
            if(!parkingAvailable)LastBlockers|=Blocker.ParkingUnavailable;
            if(input.Brake||input.Reverse||input.ParkingBrake)LastBlockers|=Blocker.Brake;
            if(forward<EntryMinimumSpeed)LastBlockers|=Blocker.LowSpeed;
            if(forward>EntryMaximumSpeed)LastBlockers|=Blocker.HighSpeed;
            if(!(plan.TargetSpeed>=6))LastBlockers|=Blocker.TargetSpeed;
            if(Math.Abs(curvature)<.025)LastBlockers|=Blocker.Curvature;
            bool envelope=LastBlockers==Blocker.None;
            bool observeEnvelope=(LastBlockers&~Blocker.LowSpeed)==Blocker.None&&forward>=Settings.ObserveMinimumSpeed;
            bool stable=Math.Abs(slip)<=StableSlipDegrees&&Math.Abs(yaw)<=StableYaw;
            bool danger=Math.Abs(slip)>=35||Math.Abs(yaw)>=1.5;
            bool compatible=direction*slip<0&&Math.Abs(slip)>=EntrySlipDegrees;
            if(direction!=0&&turn!=direction)LastBlockers|=Blocker.Direction;
            if(danger)LastBlockers|=Blocker.Danger;
            if(State==Phase.Approach&&envelope&&stable&&input.Gas)
            {direction=turn;Enter(Settings.PrepareSeconds>0?Phase.Prepare:Phase.Initiate);}
            if(State==Phase.Prepare)
            {
                if(!envelope||turn!=direction||danger)Enter(Phase.Cooldown);
                else if(elapsed+dt>Settings.PrepareSeconds+1e-9)Enter(Phase.Initiate);
                else return new RefinedSpatialDrivingSession.Input(input.ThrottlePedal,0,0,
                    (float)Clamp(input.Steer+direction*Settings.TurnBias,-1,1));
            }
            if(State==Phase.Initiate)
            {
                if(!envelope||turn!=direction||danger)
                {
                    // Early release only, never extend the parking pulse below
                    // the normal entry speed. Other interlocks remain strict.
                    if(Settings.ObserveSeconds>0&&Settings.ObserveMinimumSpeed<EntryMinimumSpeed&&
                        !envelope&&observeEnvelope&&turn==direction&&!danger)Enter(Phase.Observe);
                    else Enter(Phase.Recover);
                }
                else if(compatible)Enter(Phase.Sustain);
                // Release early while still at or above the original speed floor.
                // This is a bounded experimental policy, not added braking or traction.
                else if(Settings.ProactiveReleaseSpeed>EntryMinimumSpeed&&forward<=Settings.ProactiveReleaseSpeed)
                {LastProactiveRelease=true;Enter(Phase.Observe);}
                else if(elapsed+dt>Settings.PulseSeconds+1e-9)Enter(Settings.ObserveSeconds>0?Phase.Observe:Phase.Recover);
                else return new RefinedSpatialDrivingSession.Input(0,0,0,
                    (float)Clamp(input.Steer+direction*Settings.PulseTurnBias,-1,1),parkingBrake:true);
            }
            if(State==Phase.Observe)
            {
                if(!observeEnvelope||turn!=direction||danger)Enter(Phase.Recover);
                else if(envelope&&compatible)Enter(Phase.Sustain);
                else if(elapsed+dt>Settings.ObserveSeconds+1e-9)Enter(Phase.Recover);
                else
                {
                    // Compare restoration of the existing speed-governed drive
                    // request and a bounded slip/yaw correction. Never increase
                    // throttle above the baseline request or keep parking on.
                    double targetSlip=-direction*SpatialDriftFeedback.TargetSlipDegrees*Math.PI/180;
                    double targetYaw=Clamp(forward*curvature,-.8,.8);
                    // Bounded research-only late slip gain: retain the existing cap,
                    // sign, gate fade and actuator; never boost the yaw term.
                    LastObserveEffectiveGain=Settings.ObserveLateGainStartSeconds>0&&elapsed>=Settings.ObserveLateGainStartSeconds?1.6:Settings.ObserveSteerGain;
                    double slipTerm=Settings.ObserveComponents==ObserveFeedbackComponents.YawOnly?0:LastObserveEffectiveGain*(slip*Math.PI/180-targetSlip);
                    double yawTerm=Settings.ObserveComponents==ObserveFeedbackComponents.SlipOnly?0:.35*(yaw-targetYaw);
                    double raw=Settings.ObserveSteerGain==0?0:(slipTerm-yawTerm)*(.5+.5*rearGrip);
                    double correction=Clamp(raw,-Settings.ObserveCorrectionCap,Settings.ObserveCorrectionCap);
                    LastObserveCapLimited=Math.Abs(raw)>Settings.ObserveCorrectionCap;
                    // Research-only polarity comparison: invert the complete bounded
                    // slip/yaw correction, not the baseline steering or physical forces.
                    if(Settings.ReverseObserveCorrection){correction=-correction;raw=-raw;}
                    LastObserveRawCorrection=raw;LastObserveCappedCorrection=correction;
                    // Optional research-only temporal fade after the common cap.
                    // Preserve the initial command, angle/slew limits and all phase guards.
                    LastObserveTaperFactor=Settings.ObserveTaperStartSeconds==0?1:
                        Clamp((Settings.ObserveSeconds-elapsed)/(Settings.ObserveSeconds-Settings.ObserveTaperStartSeconds),0,1);
                    correction*=LastObserveTaperFactor;
                    // Fade extra steer as the path approaches its gate recovery
                    // boundary. Existing gate and service-brake interlocks win.
                    if(Settings.ObserveSteerGain>0)
                        correction*=Clamp(1-plan.CrossTrack/(SpatialCourseDriver.GateRadius*.65),0,1);
                    float steer=(float)Clamp(input.Steer+correction,-1,1);
                    LastObserveSteerCorrection=(double)steer-input.Steer;
                    return new RefinedSpatialDrivingSession.Input(input.ThrottlePedal*(float)Settings.ObserveThrottleScale,0,0,steer);
                }
            }
            if(State==Phase.Sustain)
            {
                if(!envelope||turn!=direction||danger||!compatible||elapsed>=SustainMaximumSeconds)
                    Enter(Phase.Recover);
                else
                {
                    var feedback=SpatialDriftFeedback.Evaluate(input,curvature,forward,lateral,yaw,rearGrip,true,true,true);
                    if(feedback.State==SpatialDriftFeedback.Phase.Tracking)return feedback.Input;
                    Enter(Phase.Recover);
                }
            }
            if(State==Phase.Recover)
            {
                if(elapsed>=RecoveryMaximumSeconds||(elapsed>=RecoveryMinimumSeconds&&stable))Enter(Phase.Cooldown);
                else
                {
                    // Route recovery or driver service braking takes priority.
                    if(!courseRunning||plan.GateRecovery||input.Brake||input.Reverse||input.ParkingBrake)return input;
                    double recovery=RefinedDrivingHandling.RecoverySteer(forward,lateral,yaw,rearGrip);
                    double steer=Clamp(input.Steer+Clamp(recovery-input.Steer,-.45,.45),-1,1);
                    return new RefinedSpatialDrivingSession.Input(0,0,0,(float)steer);
                }
            }
            if(State==Phase.Cooldown&&elapsed>=CooldownSeconds)Enter(Phase.Approach);
            return input;
        }
    }
}
