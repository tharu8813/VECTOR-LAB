#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Standalone research preview. Add to an empty GameObject in a test
    // scene; never attaches colliders, rigidbodies or the driving controller.
    [AddComponentMenu("Vector Lab/Research/Refined Skin Preview")]
    public sealed class RefinedSkinPreview : MonoBehaviour
    {
        public enum Impact { Front, Left, Right, Roof }
        [SerializeField] private Impact impact=Impact.Front;
        [SerializeField,Range(2.5f,3.5f)] private float speed=3f;
        [SerializeField] private Material skinMaterial;
        [SerializeField] private TextAsset sedanSource;
        [SerializeField] private bool showSedan=true;
        public void SetSedanSource(TextAsset source){sedanSource=source;}
        public bool HasSedanSource=>sedanSource!=null;
        [SerializeField] private bool hideBrokenEdges=true;
        [SerializeField] private bool showBeams=true;
        [SerializeField] private bool autoRun;
        [SerializeField] private bool showControls=true;
        [SerializeField,Range(.1f,1f)] private float playbackRate=.25f;
        private const float Dt=1f/120;
        private const int Substeps=92, MaxTicksPerUpdate=2;
        private RefinedFrontChassis model;
        private NodeBeamSolver solver;
        private RefinedSkinBinding binding;
        private RefinedComponentGraph components;
        private RefinedSkinBinding.Panel releaseTarget;
        private int commandedCuts;
        private readonly Mesh[] meshes=new Mesh[5];
        private readonly GameObject[] panels=new GameObject[5];
        private readonly Vector3[] vertices=new Vector3[RefinedSkinBinding.VerticesPerPanel];
        private readonly int[] indices=new int[RefinedSkinBinding.IndicesPerPanel];
        private Material ownedMaterial,obstacleMaterial,beamMaterial;
        private GameObject obstacle,striker,beamObject;
        private Mesh beamMesh,sedanMesh;
        private GameObject sedanObject;
        private Material[] sedanMaterials;
        private RefinedSedanBinding sedanBinding;
        private Vector3[] sedanVertices;
        private RefinedSedanAsset sedanAsset;
        private int[][] sedanIndexBuffers;
        private int[] sedanIndexCounts;
        private RefinedCutSurface cutSurface;
        private GameObject cutObject;
        private Mesh cutMesh;
        private Material cutMaterial;
        [SerializeField] private bool showCutEdges=true;
        [SerializeField] private bool localSkinRotation;
        private int visibleSedanTriangles,visibleFallbackTriangles;
        private RefinedFragmentCoverage fragmentCoverage;
        private Vector3[] beamVertices;
        private int[] beamIndices;
        private int visibleTriangles,brokenBeams;
        private double lastStepMs,lastRefreshMs;
        private bool running,failed;
        private int completed,limit;
        private float accumulator;
        public int CompletedTicks=>completed;
        public bool Running=>running;
        public bool Failed=>failed;
        public int TickLimit=>limit;
        public int VisibleTriangles=>visibleTriangles;
        public int BrokenBeams=>brokenBeams;
        public int VisibleSedanTriangles=>visibleSedanTriangles;
        public int VisibleFallbackTriangles=>visibleFallbackTriangles;
        public int CutEdges=>cutSurface==null?0:cutSurface.CutEdges;
        public int DetachedNodes=>components==null?0:components.DetachedNodeCount;
        public bool Initialized=>solver!=null&&!failed;
        public void ConfigureImpact(Impact choice,float launchSpeed)
        {
            if((int)choice<0||(int)choice>3||float.IsNaN(launchSpeed)||float.IsInfinity(launchSpeed)||launchSpeed<2.5f||launchSpeed>3.5f)
                throw new ArgumentException("Invalid research impact");
            impact=choice;speed=launchSpeed;ResetPreview();
        }
        public int ReleasePanelPreview(RefinedSkinBinding.Panel panel)
        {
            if(!Initialized||running||!isActiveAndEnabled)return 0;
            try{int count=components.ReleasePanel(panel);commandedCuts+=count;Refresh();return count;}
            catch(Exception e){StopOnError(e);return 0;}
        }
        public double LastStepMs=>lastStepMs;
        public double LastRefreshMs=>lastRefreshMs;
        public double DroppedWallSeconds { get; private set; }

        private void OnEnable()
        {
            if(!Application.isPlaying)return;
            try{Initialize();running=autoRun;}
            catch(Exception e){failed=true;running=false;Debug.LogException(e,this);Release();}
        }
        private void Initialize()
        {
            Release();
            if(float.IsNaN(speed)||float.IsInfinity(speed)||speed<2.5f||speed>3.5f)
                throw new InvalidOperationException("Preview speed outside research range");
            if((int)impact<0||(int)impact>3)throw new InvalidOperationException("Unknown impact");
            model=new RefinedFrontChassis(refineCabinSkin:true);
            bool roof=impact==Impact.Roof;
            solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,
                frontalWall:impact==Impact.Front,sideObstacle:impact==Impact.Left?-1:impact==Impact.Right?1:0,roofStriker:roof);
            if(solver.MinimumMaterialSubsteps(Dt)>Substeps||solver.MinimumMaterialSubsteps(Dt)==0)
                throw new InvalidOperationException("Preview material step guard");
            binding=new RefinedSkinBinding(model,solver);
            components=new RefinedComponentGraph(model,solver);commandedCuts=0;
            Material material=skinMaterial;
            if(material==null)
            {
                var shader=Shader.Find("Universal Render Pipeline/Lit");
                if(shader==null)shader=Shader.Find("Standard");
                if(shader==null)shader=Shader.Find("Unlit/Color");
                if(shader==null)throw new InvalidOperationException("Assign a preview material");
                ownedMaterial=new Material(shader){name="Research skin (runtime)"};
                material=ownedMaterial;
            }
            for(int p=0;p<5;p++)
            {
                var child=new GameObject(((RefinedSkinBinding.Panel)p).ToString());
                panels[p]=child;child.transform.SetParent(transform,false);
                var mesh=new Mesh{name="Research "+child.name};
                meshes[p]=mesh;mesh.MarkDynamic();
                child.AddComponent<MeshFilter>().sharedMesh=mesh;
                child.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            CreateResearchVisuals();
            if(sedanSource!=null)CreateSedan();
            limit=roof?30:24;completed=0;accumulator=0;DroppedWallSeconds=0;failed=false;lastStepMs=lastRefreshMs=0;
            if(roof)solver.ApplyImpulse(model.NodeCount,Vector3.down*(speed*PanelCoupon.StrikerMass));
            else
            {
                var direction=impact==Impact.Left?Vector3.left:impact==Impact.Right?Vector3.right:Vector3.forward;
                for(int i=0;i<model.NodeCount;i++)solver.ApplyImpulse(i,direction*(speed*model.Node(i).Mass));
            }
            Refresh();
        }
        [ContextMenu("Research/Reset (Play Mode)")]
        public void ResetPreview()
        {
            if(!Application.isPlaying||!isActiveAndEnabled)return;
            running=false;
            try{Initialize();}
            catch(Exception e){failed=true;Debug.LogException(e,this);Release();}
        }
        [ContextMenu("Research/Run")]
        public void RunPreview(){if(solver!=null&&!failed&&completed<limit)running=true;}
        [ContextMenu("Research/Pause")]
        public void PausePreview(){running=false;accumulator=0;}
        [ContextMenu("Research/Step One Tick")]
        public void StepPreview()
        {
            PausePreview();
            if(solver==null||failed||completed>=limit)return;
            try{Tick();Refresh();}
            catch(Exception e){StopOnError(e);}
        }
        private void Update()
        {
            if(!running||solver==null||failed)return;
            try
            {
                float rate=Mathf.Clamp(playbackRate,.1f,1f);
                accumulator+=Time.unscaledDeltaTime*rate;
                float cap=Dt*MaxTicksPerUpdate;
                if(accumulator>cap){DroppedWallSeconds+=(accumulator-cap)/rate;accumulator=cap;}
                int ticks=0;
                while(accumulator>=Dt&&ticks<MaxTicksPerUpdate&&completed<limit)
                {Tick();accumulator-=Dt;ticks++;}
                if(ticks>0)Refresh();
                if(completed>=limit)PausePreview();
            }
            catch(Exception e){StopOnError(e);}
        }
        private void Tick()
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            solver.Step(Dt,Substeps,Vector3.zero);completed++;
            lastStepMs=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        private void StopOnError(Exception e){failed=true;PausePreview();Debug.LogException(e,this);}
        private void Refresh()
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            visibleTriangles=0;visibleFallbackTriangles=0;
            components.Refresh();
            // Cosmetic skin uses component-aware weights and removes triangles
            // spanning separated structures. Research patches remain selectable.
            bool sedanVisible=showSedan&&sedanObject!=null;
            if(sedanObject!=null)
            {
                sedanObject.SetActive(sedanVisible);
                cutObject.SetActive(sedanVisible&&showCutEdges);
                if(sedanVisible)
                {
                    sedanBinding.LocalRotationAware=localSkinRotation;
                    sedanBinding.CopyVertices(solver,sedanVertices,components);
                    sedanMesh.vertices=sedanVertices;visibleSedanTriangles=0;
                    for(int p=0;p<sedanAsset.panels.Length;p++)
                    {
                        int count=sedanBinding.CopyTriangles(sedanAsset.panels[p].indices,sedanIndexBuffers[p]);
                        sedanIndexCounts[p]=count;
                        sedanMesh.SetTriangles(sedanIndexBuffers[p],0,count,p,false);visibleSedanTriangles+=count/3;
                    }
                    sedanMesh.RecalculateNormals();sedanMesh.RecalculateBounds();
                    fragmentCoverage.Refresh(sedanAsset,sedanBinding);
                    cutSurface.Refresh(sedanVertices,sedanIndexBuffers,sedanIndexCounts);
                    cutMesh.Clear();cutMesh.SetVertices(cutSurface.Vertices);cutMesh.SetTriangles(cutSurface.Indices,0);
                    cutMesh.RecalculateNormals();cutMesh.RecalculateBounds();
                }
            }
            for(int p=0;p<5;p++)
            {
                var panel=(RefinedSkinBinding.Panel)p;
                binding.CopyVertices(panel,vertices);
                int count;
                if(sedanVisible)
                {
                    visibleTriangles+=binding.CopyTriangles(panel,indices,hideBrokenEdges)/3;
                    count=fragmentCoverage.CopyFallbackTriangles(binding,components,panel,indices);
                    visibleFallbackTriangles+=count/3;
                }
                else{count=binding.CopyTriangles(panel,indices,hideBrokenEdges);visibleTriangles+=count/3;}
                panels[p].SetActive(!sedanVisible||count>0);
                var mesh=meshes[p];mesh.vertices=vertices;
                mesh.SetTriangles(indices,0,count,0,false);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
            int indexCount=0;brokenBeams=0;
            for(int i=0;i<model.NodeCount;i++)beamVertices[i]=solver.Position(i);
            for(int i=0;i<model.BeamCount;i++)
            {
                if(solver.IsBroken(i)){brokenBeams++;continue;}
                var b=model.Beam(i);beamIndices[indexCount++]=b.A;beamIndices[indexCount++]=b.B;
            }
            beamMesh.vertices=beamVertices;
            beamMesh.SetIndices(beamIndices,0,indexCount,MeshTopology.Lines,0,false);
            beamMesh.RecalculateBounds();beamObject.SetActive(showBeams);
            if(striker!=null)striker.transform.localPosition=solver.Position(model.NodeCount);
            lastRefreshMs=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        private void CreateSedan()
        {
            var asset=RefinedSedanAsset.Parse(sedanSource.text);sedanAsset=asset;
            sedanIndexBuffers=new int[asset.panels.Length][];
            sedanIndexCounts=new int[asset.panels.Length];
            var sourceGroups=new int[asset.panels.Length][];
            for(int p=0;p<sourceGroups.Length;p++)sourceGroups[p]=asset.panels[p].indices;
            cutSurface=new RefinedCutSurface(asset.vertices,sourceGroups);
            fragmentCoverage=new RefinedFragmentCoverage(model);
            sedanBinding=new RefinedSedanBinding(model,asset.vertices,rotationAware:true);
            sedanVertices=new Vector3[sedanBinding.VertexCount];
            sedanBinding.CopyVertices(solver,sedanVertices);
            sedanObject=new GameObject("Sedan cosmetic body");sedanObject.transform.SetParent(transform,false);
            sedanMesh=new Mesh{name="Research sedan body"};sedanMesh.MarkDynamic();
            if(sedanVertices.Length>65535)sedanMesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            sedanMesh.vertices=sedanVertices;sedanMesh.subMeshCount=asset.panels.Length;
            sedanMaterials=new Material[asset.panels.Length];
            for(int i=0;i<asset.panels.Length;i++)
            {
                var p=asset.panels[i];sedanIndexBuffers[i]=new int[p.indices.Length];sedanMesh.SetTriangles(p.indices,i,false);
                sedanMaterials[i]=MakeMaterial("Sedan research paint "+i,new Color(p.color.r,p.color.g,p.color.b,p.color.a));
            }
            sedanMesh.RecalculateNormals();sedanMesh.RecalculateBounds();
            sedanObject.AddComponent<MeshFilter>().sharedMesh=sedanMesh;
            sedanObject.AddComponent<MeshRenderer>().sharedMaterials=sedanMaterials;
            cutObject=new GameObject("Cosmetic cut sheet edges");cutObject.transform.SetParent(transform,false);
            cutMesh=new Mesh{name="Research cut sheet edges"};cutMesh.MarkDynamic();
            cutMesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            cutMaterial=MakeMaterial("Exposed sheet edge",new Color(.55f,.57f,.60f));
            cutObject.AddComponent<MeshFilter>().sharedMesh=cutMesh;
            cutObject.AddComponent<MeshRenderer>().sharedMaterial=cutMaterial;
        }
        private Material MakeMaterial(string name,Color color,bool lines=false)
        {
            var shader=lines?Shader.Find("Unlit/Color"):Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)shader=Shader.Find("Standard");
            if(shader==null)throw new InvalidOperationException("Research visualization shader unavailable");
            return new Material(shader){name=name,color=color};
        }
        private GameObject Primitive(string name,PrimitiveType type,Vector3 center,Vector3 size)
        {
            var obj=GameObject.CreatePrimitive(type);obj.name=name;obj.transform.SetParent(transform,false);
            obj.transform.localPosition=center;obj.transform.localScale=size;
            var collider=obj.GetComponent<Collider>();if(collider!=null){collider.enabled=false;Destroy(collider);}
            obj.GetComponent<Renderer>().sharedMaterial=obstacleMaterial;
            return obj;
        }
        private void CreateResearchVisuals()
        {
            obstacleMaterial=MakeMaterial("Research obstacle",new Color(.82f,.42f,.12f));
            beamMaterial=MakeMaterial("Research beams",new Color(.10f,.85f,.95f),true);
            if(solver.PlaneCount==1)
            {
                var plane=solver.PlaneGeometry(0);
                // Only the front-wall scenario uses a plane; the slab is a finite display of the infinite plane.
                obstacle=Primitive("Front wall (visual only)",PrimitiveType.Cube,
                    plane.Normal*(plane.Offset-.12f)+Vector3.up*.95f,new Vector3(3.6f,2.4f,.24f));
            }
            else if(solver.BoxCount==1)
            {
                var box=solver.BoxGeometry(0);
                obstacle=Primitive("Side obstacle (visual only)",PrimitiveType.Cube,(box.Min+box.Max)*.5f,box.Max-box.Min);
            }
            if(solver.NodeCount>model.NodeCount)
                striker=Primitive("Roof striker (visual only)",PrimitiveType.Sphere,solver.Position(model.NodeCount),Vector3.one*(2*PanelCoupon.StrikerRadius));
            beamObject=new GameObject("Structural beams");beamObject.transform.SetParent(transform,false);
            beamMesh=new Mesh{name="Research beam lines"};beamMesh.MarkDynamic();
            beamObject.AddComponent<MeshFilter>().sharedMesh=beamMesh;
            beamObject.AddComponent<MeshRenderer>().sharedMaterial=beamMaterial;
            beamVertices=new Vector3[model.NodeCount];beamIndices=new int[model.BeamCount*2];
        }
        private void OnGUI()
        {
            if(!showControls||!Application.isPlaying)return;
            GUILayout.BeginArea(new Rect(12,12,365,700),GUI.skin.box);
            GUILayout.Label("VECTOR LAB / SOFTBODY RESEARCH");
            GUILayout.Label(failed?"FAILED - check Console":solver==null?"Not initialized":$"{impact} | {completed}/{limit} ticks | {speed:F1} m/s");
            GUILayout.BeginHorizontal();
            foreach(Impact choice in new[]{Impact.Front,Impact.Left,Impact.Right,Impact.Roof})
                if(GUILayout.Button(choice.ToString())){impact=choice;ResetPreview();}
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            foreach(float value in new[]{2.5f,3f,3.5f})
                if(GUILayout.Button(value.ToString("F1")+" m/s")){speed=value;ResetPreview();}
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(running?"Pause":"Run")){if(running)PausePreview();else RunPreview();}
            if(GUILayout.Button("Step"))StepPreview();if(GUILayout.Button("Reset"))ResetPreview();
            GUILayout.EndHorizontal();
            bool sedan=sedanObject!=null&&GUILayout.Toggle(showSedan,"Sedan cosmetic body (component cuts)");
            bool beams=GUILayout.Toggle(showBeams,"Structural beams");
            bool tears=GUILayout.Toggle(hideBrokenEdges,"Hide broken-edge triangles");
            bool cuts=GUILayout.Toggle(showCutEdges,"Cosmetic sheet cut edges");
            bool local=GUILayout.Toggle(localSkinRotation,"Experimental local skin rotation");
            if(beams!=showBeams||tears!=hideBrokenEdges||cuts!=showCutEdges||local!=localSkinRotation||(sedanObject!=null&&sedan!=showSedan))
            {showBeams=beams;hideBrokenEdges=tears;showCutEdges=cuts;localSkinRotation=local;if(sedanObject!=null)showSedan=sedan;if(solver!=null&&!failed){try{Refresh();}catch(Exception e){StopOnError(e);}}}
            GUILayout.Label($"Playback {playbackRate:P0} (visual replay)");
            playbackRate=GUILayout.HorizontalSlider(playbackRate,.1f,1f);
            GUILayout.Label($"Research patch triangles {visibleTriangles}/160 | broken beams {brokenBeams}");
            if(showSedan&&sedanBinding!=null)
            {
                GUILayout.Label($"Sedan triangles {visibleSedanTriangles}/1010 | fallback {visibleFallbackTriangles}");
                GUILayout.Label(sedanBinding.RotationFrameValid?"Main body rotation correction active":"Body frame unavailable: displacement fallback");
                GUILayout.Label($"Detached rotation frames: {sedanBinding.DetachedRotationFrames}");
                GUILayout.Label($"New sheet cut edges: {cutSurface.CutEdges}");
                if(localSkinRotation)GUILayout.Label($"Valid local frames: {sedanBinding.LocalRotationVertices}/{sedanBinding.VertexCount}");
            }
            GUILayout.Label($"Last step {lastStepMs:F2} ms | mesh {lastRefreshMs:F2} ms");
            GUILayout.Label($"Dropped wall time {DroppedWallSeconds:F3} s");
            if(components!=null)
            {
                GUILayout.Label($"Components {components.ComponentCount} | detached nodes {components.DetachedNodeCount}");
                for(int p=0;p<5;p++)
                {
                    var panel=(RefinedSkinBinding.Panel)p;
                    GUILayout.Label($"{panel}: {components.PanelAttachment(panel)} ({components.PanelAttachedNodes(panel)}/25)");
                }
                GUILayout.Label($"Engine {components.EngineAttachment} | transmission {components.TransmissionAttachment}");
                if(components.DetachedNodeCount>0&&showSedan)GUILayout.Label("Component cuts: cosmetic open surfaces");
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("<"))releaseTarget=(RefinedSkinBinding.Panel)(((int)releaseTarget+4)%5);
                GUILayout.Label(releaseTarget.ToString());
                if(GUILayout.Button(">"))releaseTarget=(RefinedSkinBinding.Panel)(((int)releaseTarget+1)%5);
                GUILayout.EndHorizontal();
                bool enabled=GUI.enabled;GUI.enabled=enabled&&!running&&!failed;
                if(GUILayout.Button("Commanded release (research only)"))
                {
                    ReleasePanelPreview(releaseTarget);
                }
                GUI.enabled=enabled;
                GUILayout.Label($"Commanded boundary cuts: {commandedCuts}");
            }
            GUILayout.Label("Synthetic model / no PhysX coupling");
            GUILayout.EndArea();
        }
        private void OnDrawGizmos()
        {
            if(!showBeams||solver==null||model==null||failed)return;
            for(int i=0;i<model.BeamCount;i++)
            {
                if(solver.IsBroken(i))continue;
                var b=model.Beam(i);
                Gizmos.color=Color.cyan;
                Gizmos.DrawLine(transform.TransformPoint(solver.Position(b.A)),transform.TransformPoint(solver.Position(b.B)));
            }
            if(solver.NodeCount>model.NodeCount)
            {
                Gizmos.color=Color.yellow;
                Gizmos.DrawWireSphere(transform.TransformPoint(solver.Position(model.NodeCount)),PanelCoupon.StrikerRadius);
            }
        }
        private void OnDisable(){running=false;Release();}
        private void Release()
        {
            binding=null;components=null;solver=null;model=null;
            for(int p=0;p<5;p++)
            {
                if(panels[p]!=null){panels[p].SetActive(false);Destroy(panels[p]);}
                if(meshes[p]!=null)Destroy(meshes[p]);
                panels[p]=null;meshes[p]=null;
            }
            if(ownedMaterial!=null)Destroy(ownedMaterial);
            ownedMaterial=null;
            foreach(var obj in new[]{obstacle,striker,beamObject})if(obj!=null){obj.SetActive(false);Destroy(obj);}
            obstacle=striker=beamObject=null;
            if(beamMesh!=null)Destroy(beamMesh);beamMesh=null;
            if(obstacleMaterial!=null)Destroy(obstacleMaterial);obstacleMaterial=null;
            if(beamMaterial!=null)Destroy(beamMaterial);beamMaterial=null;
            beamVertices=null;beamIndices=null;
            if(sedanObject!=null){sedanObject.SetActive(false);Destroy(sedanObject);}sedanObject=null;
            if(sedanMesh!=null)Destroy(sedanMesh);sedanMesh=null;
            if(sedanMaterials!=null)foreach(var mat in sedanMaterials)if(mat!=null)Destroy(mat);
            sedanMaterials=null;sedanBinding=null;sedanVertices=null;sedanAsset=null;sedanIndexBuffers=null;sedanIndexCounts=null;fragmentCoverage=null;
            if(cutObject!=null){cutObject.SetActive(false);Destroy(cutObject);}cutObject=null;
            if(cutMesh!=null)Destroy(cutMesh);cutMesh=null;
            if(cutMaterial!=null)Destroy(cutMaterial);cutMaterial=null;cutSurface=null;visibleSedanTriangles=visibleFallbackTriangles=0;
        }
    }
}
#endif
