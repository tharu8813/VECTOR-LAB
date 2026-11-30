using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // Structural proxy using actual broken beams, not collision speed.
    // Classification uses the existing fixed engine/transmission node ranges.
    // Fractions are synthetic functional limits, not stress-derived torque ratings.
    public sealed class SpatialPowertrainStructure
    {
        public enum LinkKind { Other,EngineMount,TransmissionMount,Coupling,EngineCase,TransmissionCase }
        private readonly NodeBeamSolver solver;
        private readonly RefinedComponentGraph graph;
        private readonly int[][] links=new int[5][];
        private long revision=-1;
        private Status cached;
        public readonly struct Status
        {
            public readonly double EngineMountFraction,TransmissionMountFraction,CouplingFraction,EngineCaseFraction,TransmissionCaseFraction;
            public readonly bool EngineAvailable,TransmissionAvailable;
            public double EngineFactor=>EngineAvailable?Math.Min(EngineMountFraction,EngineCaseFraction):0;
            public double TransferFactor=>EngineAvailable&&TransmissionAvailable?
                Math.Min(CouplingFraction,Math.Min(TransmissionMountFraction,TransmissionCaseFraction)):0;
            public Status(double engineMount,double transmissionMount,double coupling,double engineCase,double transmissionCase,
                bool engineAttached,bool transmissionAttached)
            {
                EngineMountFraction=engineMount;TransmissionMountFraction=transmissionMount;CouplingFraction=coupling;
                EngineCaseFraction=engineCase;TransmissionCaseFraction=transmissionCase;
                EngineAvailable=engineAttached&&engineMount>0&&engineCase>0;
                TransmissionAvailable=transmissionAttached&&transmissionMount>0&&transmissionCase>0&&coupling>0;
            }
        }
        private static int Part(int n)=>n>=IntegratedPowertrainChassis.EngineStart&&n<IntegratedPowertrainChassis.TransmissionStart?1:
            n>=IntegratedPowertrainChassis.TransmissionStart&&n<106?2:0;
        public static LinkKind Classify(NodeBeamSolver.BeamSpec beam)
        {
            int a=Part(beam.A),b=Part(beam.B);
            if(a==b)return a==1?LinkKind.EngineCase:a==2?LinkKind.TransmissionCase:LinkKind.Other;
            if(a!=0&&b!=0)return LinkKind.Coupling;
            return a==1||b==1?LinkKind.EngineMount:LinkKind.TransmissionMount;
        }
        public SpatialPowertrainStructure(RefinedFrontChassis model,NodeBeamSolver solver,RefinedComponentGraph graph)
        {
            if(model==null||solver==null||graph==null||model.BeamCount!=solver.BeamCount)
                throw new ArgumentException("Invalid powertrain structure");
            this.solver=solver;this.graph=graph;
            var groups=new List<int>[links.Length];
            for(int i=0;i<groups.Length;i++)groups[i]=new List<int>();
            for(int i=0;i<model.BeamCount;i++)
            {
                int kind=(int)Classify(model.Beam(i));
                if(kind!=0)groups[kind-1].Add(i);
            }
            for(int i=0;i<groups.Length;i++)
            {
                links[i]=groups[i].ToArray();
                if(links[i].Length==0)throw new InvalidOperationException("Missing powertrain link group");
            }
        }
        public void Invalidate()=>revision=-1;
        public Status Read()
        {
            long current=solver.TopologyRevision;
            if(current==revision)return cached;
            graph.Refresh();
            double Fraction(LinkKind kind)
            {
                var group=links[(int)kind-1];int intact=0;
                foreach(int i in group)if(!solver.IsBroken(i))intact++;
                return (double)intact/group.Length;
            }
            cached=new Status(Fraction(LinkKind.EngineMount),Fraction(LinkKind.TransmissionMount),Fraction(LinkKind.Coupling),
                Fraction(LinkKind.EngineCase),Fraction(LinkKind.TransmissionCase),
                graph.EngineAttachment!=RefinedComponentGraph.Attachment.Detached,
                graph.TransmissionAttachment!=RefinedComponentGraph.Attachment.Detached);
            revision=current;return cached;
        }
    }
}
