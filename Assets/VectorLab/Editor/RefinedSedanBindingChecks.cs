using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedSedanBindingChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        public static void Run()
        {
            var asset=RefinedSedanAsset.Parse(File.ReadAllText("Assets/VectorLab/Sedan.json"));
            int triangles=0;foreach(var p in asset.panels)triangles+=p.indices.Length/3;
            Require(asset.vertices.Length==2008&&asset.panels.Length==8&&triangles==1010,"Sedan source topology");
            var m=new RefinedFrontChassis(refineCabinSkin:true);
            var binding=new RefinedSedanBinding(m,asset.vertices);
            var vertices=new Vector3[binding.VertexCount];
            var s=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,roofStriker:true);
            binding.CopyVertices(s,vertices);
            var rest=(Vector3[])vertices.Clone();
            var coincident=new Dictionary<Vector3,int>();
            for(int i=0;i<vertices.Length;i++)
            {
                Require(Same(rest[i],asset.vertices[i]+RefinedSedanBinding.AssetOffset),"Rest pose");
                float total=0;
                for(int k=0;k<RefinedSedanBinding.Influences;k++)
                {
                    int id=binding.AnchorId(i,k);float w=binding.Weight(i,k);
                    Require(id>=0&&id<m.NodeCount&&(id<IntegratedPowertrainChassis.LeftSubframe||id>=106)&&w>=0&&w<=1,"Anchor/weight bounds");
                    total+=w;
                }
                Require(Math.Abs(total-1)<1e-6,"Normalized weights");
                if(!coincident.ContainsKey(asset.vertices[i]))coincident.Add(asset.vertices[i],i);
            }
            Vector3 shift=new Vector3(.25f,-.125f,.5f);
            binding.CopyVertices(i=>m.Node(i).Position+shift,vertices);
            for(int i=0;i<vertices.Length;i++)Require(Vector3.Distance(vertices[i],rest[i]+shift)<1e-5,"Rigid translation");
            binding.CopyVertices(i=>m.Node(i).Position+(i>=88&&i<106?shift:Vector3.zero),vertices);
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Powertrain motion leaked to body");
            // Match a prescribed rigid transform of every physical anchor.
            // The old displacement-only path remains available for comparison.
            var corrected=new RefinedSedanBinding(m,asset.vertices,rotationAware:true);
            var legacyVertices=new Vector3[vertices.Length];
            float worstRotationError=0,worstLegacyError=0;
            foreach(var rotation in new[]{Quaternion.AngleAxis(90,Vector3.up),
                Quaternion.AngleAxis(37,new Vector3(1,2,3)),Quaternion.AngleAxis(180,Vector3.forward)})
            {
                Vector3 Pose(int i)=>rotation*m.Node(i).Position+shift;
                corrected.CopyVertices(Pose,vertices);
                binding.CopyVertices(Pose,legacyVertices);
                Require(corrected.RotationFrameValid,"Rigid frame invalid");
                for(int i=0;i<vertices.Length;i++)
                {
                    var expected=rotation*rest[i]+shift;
                    worstRotationError=Math.Max(worstRotationError,Vector3.Distance(vertices[i],expected));
                    worstLegacyError=Math.Max(worstLegacyError,Vector3.Distance(legacyVertices[i],expected));
                    Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Rotation seam");
                }
            }
            Require(worstRotationError<.00002f&&worstLegacyError>.01f,"Rigid transform correction");
            corrected.CopyVertices(i=>shift,vertices);
            binding.CopyVertices(i=>shift,legacyVertices);
            Require(!corrected.RotationFrameValid,"Collapsed frame accepted");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],legacyVertices[i]),"Collapsed frame fallback");
            corrected.CopyVertices(i=>new Vector3(m.Node(i).Position.x+m.Node(i).Position.z*.001f,0,0),vertices);
            Require(!corrected.RotationFrameValid,"Collinear frame accepted");
            corrected.CopyVertices(s,vertices);
            Require(corrected.RotationFrameValid,"Frame did not recover");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Corrected rest pose");
            // Rotate only the eight anchors of one exterior vertex, leaving
            // the cabin and all other nodes at rest. Select a non-cabin
            // neighborhood with a meaningful offset from its weighted center.
            int localVertex=-1;float bestOffset=0;Vector3 localOffset=Vector3.zero;
            for(int i=0;i<vertices.Length;i++)
            {
                bool exteriorOnly=true;Vector3 center=Vector3.zero;
                for(int k=0;k<RefinedSedanBinding.Influences;k++)
                {
                    int id=corrected.AnchorId(i,k);float w=corrected.Weight(i,k);
                    if(id<35&&w>0)exteriorOnly=false;
                    center+=m.Node(id).Position*w;
                }
                var offset=rest[i]-center;
                if(!exteriorOnly||offset.sqrMagnitude<=bestOffset)continue;
                // Ensure the chosen fixture actually has a well-conditioned
                // local rest triangle rather than a one-node or line stencil.
                var root=m.Node(corrected.AnchorId(i,0)).Position;
                Vector3 axis=Vector3.zero;float far=0;
                for(int k=1;k<RefinedSedanBinding.Influences;k++)
                {
                    if(corrected.Weight(i,k)<=0)continue;
                    var v=m.Node(corrected.AnchorId(i,k)).Position-root;
                    if(v.sqrMagnitude>far){far=v.sqrMagnitude;axis=v;}
                }
                if(far<1e-6f)continue;
                float area=0;
                for(int k=1;k<RefinedSedanBinding.Influences;k++)
                {
                    if(corrected.Weight(i,k)<=0)continue;
                    var v=m.Node(corrected.AnchorId(i,k)).Position-root;
                    area=Math.Max(area,Vector3.Cross(axis,v).sqrMagnitude);
                }
                if(area<far*far*.001f)continue;
                bestOffset=offset.sqrMagnitude;localVertex=i;localOffset=offset;
            }
            Require(localVertex>=0&&bestOffset>.0001f,"Local exterior fixture");
            var localMask=new bool[m.NodeCount];
            for(int k=0;k<RefinedSedanBinding.Influences;k++)if(corrected.Weight(localVertex,k)>0)localMask[corrected.AnchorId(localVertex,k)]=true;
            var localAxis=Mathf.Abs(Vector3.Dot(localOffset.normalized,Vector3.up))<.8f?Vector3.up:Vector3.right;
            var localRotation=Quaternion.AngleAxis(65,localAxis);
            var pivot=m.Node(corrected.AnchorId(localVertex,0)).Position;
            Vector3 LocalPose(int n)=>localMask[n]?pivot+localRotation*(m.Node(n).Position-pivot):m.Node(n).Position;
            var localExpected=pivot+localRotation*(rest[localVertex]-pivot);
            corrected.CopyVertices(LocalPose,legacyVertices);
            float globalError=Vector3.Distance(legacyVertices[localVertex],localExpected);
            corrected.LocalRotationAware=true;
            corrected.CopyVertices(LocalPose,vertices);
            float localError=Vector3.Distance(vertices[localVertex],localExpected);
            Require(corrected.LocalRotationVertices>0&&localError<.00002f&&globalError>.001f,"Local rotation improvement");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Local rotation seam");
            foreach(var rotation in new[]{Quaternion.AngleAxis(37,new Vector3(1,2,3)),Quaternion.AngleAxis(180,Vector3.forward)})
            {
                corrected.CopyVertices(i=>rotation*m.Node(i).Position+shift,vertices);
                for(int i=0;i<vertices.Length;i++)Require(Vector3.Distance(vertices[i],rotation*rest[i]+shift)<.00002f,"Local rigid transform");
            }
            corrected.CopyVertices(i=>shift,vertices);binding.CopyVertices(i=>shift,legacyVertices);
            Require(corrected.LocalRotationVertices==0,"Collapsed local frames accepted");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],legacyVertices[i]),"Collapsed local fallback");
            corrected.CopyVertices(s,vertices);
            Require(corrected.LocalRotationVertices>0,"Local frame recovery");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Local rest pose");
            corrected.LocalRotationAware=false;
            Debug.Log(FormattableString.Invariant($"VECTOR LAB LOCAL SKIN PASS | vertex {localVertex} | local rigid neighborhood error {globalError:F8}->{localError:F8} m"));
            double initial=s.ElapsedTime;
            s.ApplyImpulse(m.NodeCount,Vector3.down*(3*PanelCoupon.StrikerMass));
            for(int i=0;i<30;i++)s.Step(1f/120,92,Vector3.zero);
            double elapsed=s.ElapsedTime,energy=s.EnergyBalanceResidual();
            binding.CopyVertices(s,vertices);
            float displacement=0;
            for(int i=0;i<vertices.Length;i++)
            {
                displacement=Math.Max(displacement,Vector3.Distance(vertices[i],rest[i]));
                Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Duplicate vertex seam");
            }
            Require(displacement>.001f&&elapsed>initial&&s.ElapsedTime==elapsed&&s.EnergyBalanceResidual()==energy,"Roof deformation / read-only binding");
            corrected.CopyVertices(s,vertices);
            Require(corrected.RotationFrameValid&&s.ElapsedTime==elapsed&&s.EnergyBalanceResidual()==energy,"Corrected impact pose or solver mutation");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Corrected impact seam");
            s.Reset();corrected.CopyVertices(s,vertices);
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Corrected reset");
            binding.CopyVertices(s,vertices);
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Reset restores sedan mesh");
            // Use actual panel release state with a prescribed separation
            // displacement to isolate render ownership from collision timing.
            var graph=new RefinedComponentGraph(m,s);
            var skin=new RefinedSkinBinding(m,s);
            var coverage=new RefinedFragmentCoverage(m);
            var fallbackIndices=new int[96];
            int hybridCases=0,fallbackCases=0,totalCutEdges=0;
            var sourceGroups=new int[asset.panels.Length][];
            var activeGroups=new int[asset.panels.Length][];
            var activeCounts=new int[asset.panels.Length];
            for(int i=0;i<sourceGroups.Length;i++){sourceGroups[i]=asset.panels[i].indices;activeGroups[i]=new int[sourceGroups[i].Length];}
            var cutSurface=new RefinedCutSurface(asset.vertices,sourceGroups);
            int splitCases=0,totalRemoved=0,totalDetachedTriangles=0,rotatedVertices=0;
            float worstDetachedError=0;
            foreach(var panel in new[]{RefinedSkinBinding.Panel.Hood,RefinedSkinBinding.Panel.Bumper,
                RefinedSkinBinding.Panel.Roof,RefinedSkinBinding.Panel.Left,RefinedSkinBinding.Panel.Right})
            {
                Require(graph.ReleasePanel(panel)>0,"Panel release setup");
                Vector3 separation=new Vector3(.4f,.7f,-.3f);
                double splitEnergy=s.EnergyBalanceResidual(),splitElapsed=s.ElapsedTime;
                corrected.CopyVertices(i=>m.Node(i).Position+(graph.IsAttached(i)?Vector3.zero:separation),vertices,graph);
                Require(corrected.ComponentFilteringActive,"Component filtering not active");
                int detachedVertices=0,removed=0,detachedTriangles=0;
                for(int i=0;i<vertices.Length;i++)
                {
                    int owner=graph.ComponentOf(corrected.AnchorId(i,0));
                    bool attached=owner==graph.MainComponent;
                    if(!attached)detachedVertices++;
                    Require(corrected.VertexComponent(i)==owner,"Vertex component ownership");
                    Require(Vector3.Distance(vertices[i],rest[i]+(attached?Vector3.zero:separation))<.00002f,"Cross-component weight leakage");
                    Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Separated vertex seam");
                }
                foreach(var group in asset.panels)
                {
                    var output=new int[group.indices.Length];
                    int count=corrected.CopyTriangles(group.indices,output),cursor=0;
                    for(int i=0;i<group.indices.Length;i+=3)
                    {
                        int a=group.indices[i],b=group.indices[i+1],c=group.indices[i+2];
                        int owner=corrected.VertexComponent(a);
                        if(owner!=corrected.VertexComponent(b)||owner!=corrected.VertexComponent(c)){removed++;continue;}
                        Require(cursor+2<count&&output[cursor++]==a&&output[cursor++]==b&&output[cursor++]==c,"Retained material triangle order");
                        if(owner!=graph.MainComponent)detachedTriangles++;
                    }
                    Require(cursor==count,"Triangle count mismatch");
                }
                Require(s.ElapsedTime==splitElapsed&&s.EnergyBalanceResidual()==splitEnergy,"Component skin modified physics");
                if(detachedVertices>0&&removed>0&&detachedTriangles>0)splitCases++;
                totalRemoved+=removed;totalDetachedTriangles+=detachedTriangles;
                for(int i=0;i<sourceGroups.Length;i++)activeCounts[i]=corrected.CopyTriangles(sourceGroups[i],activeGroups[i]);
                cutSurface.Refresh(vertices,activeGroups,activeCounts);
                Require(cutSurface.Vertices.Count==cutSurface.CutEdges*8&&cutSurface.Indices.Count==cutSurface.CutEdges*12,"Cut buffer accounting");
                totalCutEdges+=cutSurface.CutEdges;
                Debug.Log($"VECTOR LAB SEDAN CUT | {panel} | new edges {cutSurface.CutEdges}");
                coverage.Refresh(asset,corrected);
                int ownerId=graph.ComponentOf(skin.NodeId(panel,0));
                Require(coverage.DetailedTriangles(ownerId)==detachedTriangles,"Detailed component coverage");
                int fallback=0;
                for(int p=0;p<5;p++)
                {
                    var patch=(RefinedSkinBinding.Panel)p;
                    int count=coverage.CopyFallbackTriangles(skin,graph,patch,fallbackIndices);
                    Require(count==(patch==panel&&detachedTriangles==0?96:0),"Unexpected fallback coverage");
                    for(int k=0;k<count;k++)Require(graph.ComponentOf(skin.NodeId(patch,fallbackIndices[k]))==ownerId,"Fallback bridges components");
                    fallback+=count/3;
                }
                Require(detachedTriangles+fallback>0,"Invisible detached panel");
                hybridCases++;if(fallback>0)fallbackCases++;
                Debug.Log($"VECTOR LAB HYBRID PANEL | {panel} | detailed {detachedTriangles} | fallback {fallback} | removed {removed}");
                // An internal edge break must remove its fallback triangles.
                if(fallback>0)
                {
                    int edge=skin.EdgeBeam(panel,0);
                    Require(s.BreakBeam(edge),"Fallback fracture setup");
                    graph.Refresh();corrected.CopyVertices(s,vertices,graph);coverage.Refresh(asset,corrected);
                    Require(coverage.CopyFallbackTriangles(skin,graph,panel,fallbackIndices)<96,"Broken fallback triangle retained");
                    s.Reset();graph.Refresh();Require(graph.ReleasePanel(panel)>0,"Restore independent rotation fixture");
                }
                // Different rigid motion for the main body and the detached
                // panel, including a large roll and an oblique rotation.
                var mainRotation=Quaternion.AngleAxis(37,new Vector3(1,2,3));
                var detachedRotation=Quaternion.AngleAxis(137,new Vector3(2,-1,3));
                Vector3 SplitPose(int i)=>graph.IsAttached(i)?mainRotation*m.Node(i).Position+shift:
                    detachedRotation*m.Node(i).Position+separation;
                corrected.CopyVertices(SplitPose,vertices,graph);
                Require(corrected.RotationFrameValid&&corrected.DetachedRotationFrames==1,"Independent rotation frames");
                for(int i=0;i<vertices.Length;i++)
                {
                    bool attached=corrected.VertexComponent(i)==graph.MainComponent;
                    var expected=attached?mainRotation*rest[i]+shift:detachedRotation*rest[i]+separation;
                    float error=Vector3.Distance(vertices[i],expected);
                    Require(error<.00002f,"Independent rigid rotation accuracy");
                    if(!attached){rotatedVertices++;worstDetachedError=Math.Max(worstDetachedError,error);}
                    Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Independent rotation seam");
                }
                corrected.LocalRotationAware=true;
                corrected.CopyVertices(SplitPose,vertices,graph);
                Require(corrected.LocalRotationVertices>0,"Split local frames");
                for(int i=0;i<vertices.Length;i++)
                {
                    bool attached=corrected.VertexComponent(i)==graph.MainComponent;
                    var expected=attached?mainRotation*rest[i]+shift:detachedRotation*rest[i]+separation;
                    Require(Vector3.Distance(vertices[i],expected)<.00002f,"Component-local rotation accuracy");
                    Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Component-local seam");
                }
                corrected.LocalRotationAware=false;
                // Degenerate detached pose must not reuse an earlier frame.
                Vector3 CollapsedPose(int i)=>graph.IsAttached(i)?m.Node(i).Position:separation;
                corrected.CopyVertices(CollapsedPose,vertices,graph);
                binding.CopyVertices(CollapsedPose,legacyVertices,graph);
                Require(corrected.DetachedRotationFrames==0,"Collapsed detached frame accepted");
                for(int i=0;i<vertices.Length;i++)
                    Require(Same(vertices[i],legacyVertices[i]),"Collapsed component fallback");
                corrected.CopyVertices(SplitPose,vertices,graph);
                Require(corrected.DetachedRotationFrames==1,"Detached frame recovery");
                s.Reset();graph.Refresh();corrected.CopyVertices(s,vertices,graph);
                Require(!corrected.ComponentFilteringActive&&corrected.DetachedRotationFrames==0,"Reset filtering and frames");
                for(int i=0;i<sourceGroups.Length;i++)activeCounts[i]=corrected.CopyTriangles(sourceGroups[i],activeGroups[i]);
                cutSurface.Refresh(vertices,activeGroups,activeCounts);
                Require(cutSurface.CutEdges==0,"Restored sedan cut surface");
                coverage.Refresh(asset,corrected);
                for(int p=0;p<5;p++)Require(coverage.CopyFallbackTriangles(skin,graph,(RefinedSkinBinding.Panel)p,fallbackIndices)==0,"Reset fallback");
                for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Separated mesh reset");
                foreach(var group in asset.panels)
                    Require(corrected.CopyTriangles(group.indices,new int[group.indices.Length])==group.indices.Length,"Reset triangle topology");
            }
            Require(splitCases>0&&totalRemoved>0&&totalDetachedTriangles>0&&rotatedVertices>0,"Expected visible separated geometry");
            Require(hybridCases==5,"Hybrid panel coverage");
            Require(totalCutEdges>0,"No actual sedan cut edges");
            Debug.Log($"VECTOR LAB SEDAN CUT PASS | {totalCutEdges} edges across five panel releases | reset");
            Debug.Log($"VECTOR LAB HYBRID SKIN PASS | {hybridCases}/5 panel releases | fallback used in {fallbackCases} cases");
            // A single isolated exterior node cannot define an orientation.
            int isolated=m.PanelNode(FrontPanelChassis.Panel.Hood,0,0);
            for(int i=0;i<m.BeamCount;i++){var edge=m.Beam(i);if(edge.A==isolated||edge.B==isolated)s.BreakBeam(i);}
            graph.Refresh();Require(graph.ComponentSize(isolated)==1,"Singleton setup");
            corrected.CopyVertices(s,vertices,graph);
            Require(corrected.DetachedRotationFrames==0&&!corrected.ComponentRotationValid(graph.ComponentOf(isolated)),"Singleton frame accepted");
            s.Reset();graph.Refresh();corrected.CopyVertices(s,vertices,graph);
            Debug.Log(FormattableString.Invariant($"VECTOR LAB DETACHED ROTATION PASS | {rotatedVertices} detached vertex samples | max error {worstDetachedError:F8} m | collapse and singleton fallback"));
            Debug.Log($"VECTOR LAB SEDAN COMPONENT SKIN PASS | {splitCases}/5 cases with retained detached triangles and cuts | removed {totalRemoved} | detached triangles {totalDetachedTriangles}");
            bool rejected=false;
            try{binding.CopyVertices(s,new Vector3[1]);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Invalid output buffer accepted");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SEDAN BINDING PASS | {vertices.Length} vertices | {triangles} triangles | roof displacement {displacement:F5} m | rigid error {worstLegacyError:F6}->{worstRotationError:F6} m"));
        }
    }
}
