using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Flat test facility; visible markings are not physical obstacles.
    // The same box definitions are consumed by the solver and renderer.
    public sealed class RefinedDrivingTrack
    {
        public enum Mode { Free, Braking, Slalom, Frontal, Offset }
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
        public const float HalfWidth=40,MinZ=-35,MaxZ=125;
        public readonly Mode Scenario;
        public readonly string Name,Instruction;
        public readonly StaticBoxContact[] Obstacles;
        public readonly Mark[] Markings;
        public readonly DriftCourse Course;
        private readonly Vector3[] path;
        public int CoursePointCount=>path.Length;
        public Vector3 CoursePoint(int i)=>path[i];
        public const float CourseHalfWidth=3;
        public RefinedDrivingTrack(Mode mode,DriftCourse course=DriftCourse.None)
        {
            if((int)course<0||(int)course>3||course!=DriftCourse.None&&mode!=Mode.Free)throw new ArgumentException("Invalid drift course");
            Scenario=mode;Course=course;
            var marks=new List<Mark>();
            var boxes=new List<StaticBoxContact>();
            void Line(float x,float z,float width,float length,MarkKind kind=MarkKind.White)
                =>marks.Add(new Mark(x,z,width,length,kind));
            // Continuous painted safety boundary, not a physical barrier.
            Line(-HalfWidth+.3f,(MinZ+MaxZ)*.5f,.16f,MaxZ-MinZ,MarkKind.Yellow);
            Line(HalfWidth-.3f,(MinZ+MaxZ)*.5f,.16f,MaxZ-MinZ,MarkKind.Yellow);
            Line(0,MinZ+.3f,2*HalfWidth,.16f,MarkKind.Yellow);
            Line(0,MaxZ-.3f,2*HalfWidth,.16f,MarkKind.Yellow);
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
                    Ring(14,14,14,1);Ring(-14,14,14,-1);break;
                case DriftCourse.Slalom:
                    Name="Drift slalom";Instruction="Follow the blue weaving line between orange markers.";
                    for(int i=0;i<=48;i++)
                    {
                        float z=8+2*i;
                        points.Add(new Vector3(4*(float)Math.Sin((z-8)*Math.PI/12),0,z));
                    }
                    for(int i=0;i<8;i++)Line(0,14+12*i,1,1,MarkKind.Orange);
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
            Line(0,4,3,.18f,MarkKind.Blue);
            Obstacles=boxes.ToArray();Markings=marks.ToArray();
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
        public bool Contains(Vector3 point)=>Math.Abs(point.x)<=HalfWidth&&point.z>=MinZ&&point.z<=MaxZ;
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
}
