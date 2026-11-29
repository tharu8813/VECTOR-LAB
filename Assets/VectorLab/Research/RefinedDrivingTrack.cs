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
        public readonly struct Mark
        {
            public readonly Vector3 Center,Size;
            public readonly MarkKind Kind;
            public Mark(float x,float z,float width,float length,MarkKind kind)
            {Center=new Vector3(x,.008f,z);Size=new Vector3(width,.012f,length);Kind=kind;}
        }
        public const float HalfWidth=40,MinZ=-35,MaxZ=125;
        public readonly Mode Scenario;
        public readonly string Name,Instruction;
        public readonly StaticBoxContact[] Obstacles;
        public readonly Mark[] Markings;
        public RefinedDrivingTrack(Mode mode)
        {
            Scenario=mode;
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
                    for(int z=0;z<=100;z+=10)Line(0,z,.12f,3);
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
            Line(0,4,3,.18f,MarkKind.Blue);
            Obstacles=boxes.ToArray();Markings=marks.ToArray();
            void Lane(float half)
            {
                Line(-half,52,.15f,112);Line(half,52,.15f,112);
                for(int z=8;z<=104;z+=8)Line(0,z,.12f,2.5f);
            }
        }
        public bool Contains(Vector3 point)=>Math.Abs(point.x)<=HalfWidth&&point.z>=MinZ&&point.z<=MaxZ;
    }
}
