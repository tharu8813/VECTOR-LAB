using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Structural connectivity only: intact axial beams and persistent crush
    // links. Contacts, bend forces and rendering never create graph edges.
    public sealed class RefinedComponentGraph
    {
        public enum Attachment { Attached, Partial, Detached }
        private readonly RefinedFrontChassis model;
        private readonly NodeBeamSolver solver;
        private readonly int[] parent,sizes,cabinCounts;
        private readonly bool[] cutMask;
        private readonly int[,] panelNodes=new int[5,25];
        private long cachedRevision=-1;
        public long RebuildCount { get; private set; }
        public int MainComponent { get; private set; }
        public int ComponentCount { get; private set; }
        public int DetachedNodeCount { get; private set; }
        public RefinedComponentGraph(RefinedFrontChassis model,NodeBeamSolver solver)
        {
            if(model==null||solver==null||!model.RefineCabinSkin||solver.BeamCount!=model.BeamCount||
                (solver.NodeCount!=model.NodeCount&&solver.NodeCount!=model.NodeCount+1))
                throw new ArgumentException("Expected matching refined vehicle");
            this.model=model;this.solver=solver;
            parent=new int[model.NodeCount];sizes=new int[parent.Length];cabinCounts=new int[parent.Length];
            cutMask=new bool[parent.Length];
            for(int p=0;p<5;p++)for(int y=0;y<5;y++)for(int x=0;x<5;x++)
                panelNodes[p,y*5+x]=p<2?model.PanelNode((FrontPanelChassis.Panel)p,x,y):
                    model.PanelNode((MultiPanelChassis.Panel)(p-2),x,y);
            Refresh();
        }
        private int Find(int i)
        {
            while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}
            return i;
        }
        private void Join(int a,int b)
        {
            a=Find(a);b=Find(b);if(a==b)return;
            // Deterministic component ID: lowest node index.
            if(a>b){int tmp=a;a=b;b=tmp;}
            parent[b]=a;
        }
        public void Refresh()
        {
            long revision=solver.TopologyRevision;
            if(cachedRevision==revision)return;
            for(int i=0;i<parent.Length;i++){parent[i]=i;sizes[i]=0;cabinCounts[i]=0;}
            for(int i=0;i<model.BeamCount;i++)
                if(!solver.IsBroken(i)){var b=model.Beam(i);Join(b.A,b.B);}
            // Crush elements have no fracture flag in the current solver.
            for(int i=0;i<model.CrushCount;i++){var c=model.Crush(i);Join(c.A,c.B);}
            for(int i=0;i<parent.Length;i++)
            {
                int root=Find(i);sizes[root]++;
                if(i<35)cabinCounts[root]++;
            }
            MainComponent=0;ComponentCount=0;
            for(int i=0;i<parent.Length;i++)
            {
                if(sizes[i]==0)continue;
                ComponentCount++;
                if(cabinCounts[i]>cabinCounts[MainComponent]||
                    (cabinCounts[i]==cabinCounts[MainComponent]&&sizes[i]>sizes[MainComponent]))MainComponent=i;
            }
            DetachedNodeCount=parent.Length-sizes[MainComponent];
            cachedRevision=revision;RebuildCount++;
        }
        public int ComponentOf(int node)
        {
            if(node<0||node>=parent.Length)throw new ArgumentOutOfRangeException(nameof(node));
            return Find(node);
        }
        public int ComponentSize(int node)=>sizes[ComponentOf(node)];
        public bool IsAttached(int node)=>ComponentOf(node)==MainComponent;
        private static int PanelIndex(RefinedSkinBinding.Panel panel)
        {
            int p=(int)panel;if(p<0||p>=5)throw new ArgumentOutOfRangeException(nameof(panel));return p;
        }
        public int PanelAttachedNodes(RefinedSkinBinding.Panel panel)
        {
            int p=PanelIndex(panel),count=0;
            for(int i=0;i<25;i++)if(IsAttached(panelNodes[p,i]))count++;
            return count;
        }
        public Attachment PanelAttachment(RefinedSkinBinding.Panel panel)=>Classify(PanelAttachedNodes(panel),25);
        private static Attachment Classify(int count,int total)=>count==total?Attachment.Attached:count==0?Attachment.Detached:Attachment.Partial;
        public Attachment EngineAttachment=>RangeAttachment(IntegratedPowertrainChassis.EngineStart,IntegratedPowertrainChassis.TransmissionStart);
        public Attachment TransmissionAttachment=>RangeAttachment(IntegratedPowertrainChassis.TransmissionStart,106);
        private Attachment RangeAttachment(int start,int end)
        {
            int count=0;for(int i=start;i<end;i++)if(IsAttached(i))count++;
            return Classify(count,end-start);
        }
        // Explicit research command, not a natural collision result. Cut only
        // axial links crossing the panel boundary, preserving its internal beams.
        // Reject if a non-breakable crush link crosses the requested boundary.
        public int ReleasePanel(RefinedSkinBinding.Panel panel)
        {
            int p=PanelIndex(panel);Array.Clear(cutMask,0,cutMask.Length);
            for(int i=0;i<25;i++)cutMask[panelNodes[p,i]]=true;
            for(int i=0;i<model.CrushCount;i++)
            {
                var c=model.Crush(i);
                if(cutMask[c.A]!=cutMask[c.B])throw new InvalidOperationException("Panel has persistent crush attachment");
            }
            int count=0;
            for(int i=0;i<model.BeamCount;i++)
            {
                var b=model.Beam(i);
                if(cutMask[b.A]!=cutMask[b.B]&&solver.BreakBeam(i))count++;
            }
            Refresh();return count;
        }
    }
}
