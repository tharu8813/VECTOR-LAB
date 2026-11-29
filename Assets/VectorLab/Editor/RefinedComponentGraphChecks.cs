using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedComponentGraphChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            var m=new RefinedFrontChassis(refineCabinSkin:true);
            var s=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,roofStriker:true);
            var g=new RefinedComponentGraph(m,s);
            var skin=new RefinedSkinBinding(m,s);
            var indices=new int[96];
            Require(g.ComponentCount==1&&g.DetachedNodeCount==0&&g.EngineAttachment==RefinedComponentGraph.Attachment.Attached&&
                g.TransmissionAttachment==RefinedComponentGraph.Attachment.Attached,"Rest connectivity");
            long initial=g.RebuildCount;
            for(int i=0;i<20;i++)g.Refresh();
            Require(g.RebuildCount==initial,"Unchanged connectivity must not rebuild");
            for(int p=0;p<5;p++)
            {
                var panel=(RefinedSkinBinding.Panel)p;
                int node=skin.NodeId(panel,0);
                Require(g.PanelAttachment(panel)==RefinedComponentGraph.Attachment.Attached,"Initial panel attachment");
                var members=new bool[m.NodeCount];
                for(int i=0;i<25;i++)members[skin.NodeId(panel,i)]=true;
                int expected=0;
                for(int i=0;i<m.BeamCount;i++){var b=m.Beam(i);if(members[b.A]!=members[b.B])expected++;}
                long revision=s.TopologyRevision,rebuilds=g.RebuildCount;
                Require(expected>0&&g.ReleasePanel(panel)==expected,"Release boundary count");
                Require(s.TopologyRevision==revision+expected&&g.RebuildCount==rebuilds+1,"Fracture revision and one rebuild");
                Require(g.PanelAttachment(panel)==RefinedComponentGraph.Attachment.Detached&&g.PanelAttachedNodes(panel)==0&&
                    g.ComponentSize(node)==25&&g.ComponentCount==2&&g.DetachedNodeCount==25,"Detached panel connectivity");
                for(int i=0;i<m.BeamCount;i++)
                {
                    var b=m.Beam(i);
                    Require(s.IsBroken(i)==(members[b.A]!=members[b.B]),"Unexpected beam fracture");
                }
                Require(skin.CopyTriangles(panel,indices)==96,"Intact separated panel geometry");
                revision=s.TopologyRevision;rebuilds=g.RebuildCount;
                Require(g.ReleasePanel(panel)==0,"Repeated release");
                Require(s.TopologyRevision==revision&&g.RebuildCount==rebuilds,"No-op cut invalidated cache");
                double elapsed=s.ElapsedTime,energy=s.EnergyBalanceResidual();
                g.Refresh();
                Require(s.ElapsedTime==elapsed&&s.EnergyBalanceResidual()==energy,"Graph modified solver");
                s.Reset();g.Refresh();
                Require(s.TopologyRevision==revision+1&&g.RebuildCount==rebuilds+1,"Reset invalidation");
                Require(g.ComponentCount==1&&g.DetachedNodeCount==0&&g.PanelAttachedNodes(panel)==25,"Reset connectivity");
                // Isolate one panel node; remaining skin stays attached.
                for(int i=0;i<m.BeamCount;i++){var b=m.Beam(i);if(b.A==node||b.B==node)s.BreakBeam(i);}
                g.Refresh();
                Require(g.PanelAttachment(panel)==RefinedComponentGraph.Attachment.Partial&&g.PanelAttachedNodes(panel)==24&&
                    g.ComponentSize(node)==1&&g.DetachedNodeCount==1,"Partial panel separation");
                Require(skin.CopyTriangles(panel,indices)<96,"Broken triangle filtering");
                s.Reset();g.Refresh();
            }
            // Release engine from all other nodes without disconnecting its internal cage.
            int engineCuts=0;
            for(int i=0;i<m.BeamCount;i++)
            {
                var b=m.Beam(i);
                bool Engine(int n)=>n>=IntegratedPowertrainChassis.EngineStart&&n<IntegratedPowertrainChassis.TransmissionStart;
                if(Engine(b.A)!=Engine(b.B)&&s.BreakBeam(i))engineCuts++;
            }
            g.Refresh();
            Require(engineCuts>0&&g.EngineAttachment==RefinedComponentGraph.Attachment.Detached&&
                g.ComponentSize(IntegratedPowertrainChassis.EngineStart)==8&&g.DetachedNodeCount==8&&
                g.TransmissionAttachment==RefinedComponentGraph.Attachment.Attached,"Engine separation");
            s.Reset();g.Refresh();
            Require(g.ComponentCount==1&&g.DetachedNodeCount==0,"Engine reset");
            Debug.Log($"VECTOR LAB COMPONENT GRAPH PASS | five panel releases/partial fractures | engine boundary cuts {engineCuts} | reset");
        }
    }
}
