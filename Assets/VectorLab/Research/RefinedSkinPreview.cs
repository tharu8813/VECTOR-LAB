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
        [SerializeField] private bool drivingMode;
        [SerializeField] private Camera drivingCamera;
        private RefinedUnsprungSuspension drivingRig;
        private readonly RefinedDrivingPowertrain powertrain=new RefinedDrivingPowertrain();
        private readonly float[] drivingRoad=new float[4];
        private readonly RefinedTireDrive.Command[] drivingCommands=new RefinedTireDrive.Command[4];
        private readonly GameObject[] wheels=new GameObject[4];
        private RefinedSuspensionSupport drivingLayout;
        [SerializeField] private RefinedDrivingTrack.Mode drivingScenario;
        private RefinedDrivingTrack track;
        private GameObject roadObject,trackVisualRoot;
        private Material[] trackMarkMaterials;
        private bool outsideTrack;
        private Material roadMaterial,wheelMaterial,rimMaterial,rotorMaterial;
        private Mesh drivingWheelMesh;
        private int drivingSubsteps;
        private const int MaxDrivingTicksPerUpdate=4;
        private const double DrivingPhysicsBudgetMs=12;
        private long renderedTopology=-1;
        private bool renderedSedan,renderedHideBroken,beamGeometryDirty=true;
        private readonly int[] cachedPanelCounts=new int[5];
        private double framePhysicsMs;
        private float simulationRate;
        private float steering;
        private readonly float[] wheelAngles=new float[4];
        private Vector3 driveHeading=Vector3.forward;
        public void ConfigureDriving(Camera camera)
        {drivingMode=true;drivingCamera=camera;showBeams=false;autoRun=true;}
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
            bool roof=!drivingMode&&impact==Impact.Roof;
            if(drivingMode)
            {
                model=new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale);
                drivingLayout=new RefinedSuspensionSupport(model);
                track=new RefinedDrivingTrack(drivingScenario);
                drivingRig=new RefinedUnsprungSuspension(model,track.Obstacles);
                outsideTrack=false;
                solver=drivingRig.Solver;
                drivingSubsteps=Math.Max(112,drivingRig.MinimumSubsteps(Dt));
                if(drivingRig.MinimumSubsteps(Dt)==0)throw new InvalidOperationException("Driving material step guard");
                powertrain.Reset();steering=0;driveHeading=Vector3.forward;Array.Clear(wheelAngles,0,4);
            }
            else
            {
                model=new RefinedFrontChassis(refineCabinSkin:true);
                solver=model.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,
                    frontalWall:impact==Impact.Front,sideObstacle:impact==Impact.Left?-1:impact==Impact.Right?1:0,roofStriker:roof);
                if(solver.MinimumMaterialSubsteps(Dt)>Substeps||solver.MinimumMaterialSubsteps(Dt)==0)
                    throw new InvalidOperationException("Preview material step guard");
            }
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
            if(drivingMode)CreateDrivingVisuals();
            limit=drivingMode?int.MaxValue:roof?30:24;completed=0;accumulator=0;DroppedWallSeconds=0;failed=false;lastStepMs=lastRefreshMs=0;
            if(drivingMode)running=true;
            else if(roof)solver.ApplyImpulse(model.NodeCount,Vector3.down*(speed*PanelCoupon.StrikerMass));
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
            if(drivingMode)
            {
                for(int i=0;i<5;i++)
                {
                    if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))||Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1+i)))
                    {SelectTrack((RefinedDrivingTrack.Mode)i);return;}
                }
                if(Input.GetKeyDown(KeyCode.R)){ResetPreview();return;}
            }
            if(drivingMode&&Input.GetKeyDown(KeyCode.B)){showBeams=!showBeams;if(beamObject!=null){beamGeometryDirty=true;beamObject.SetActive(false);}}
            if(!running||solver==null||failed)return;
            try
            {
                float rate=drivingMode?1f:Mathf.Clamp(playbackRate,.1f,1f);
                accumulator+=Time.unscaledDeltaTime*rate;
                int maxTicks=drivingMode?MaxDrivingTicksPerUpdate:MaxTicksPerUpdate;
                float cap=Dt*maxTicks;
                if(accumulator>cap){DroppedWallSeconds+=(accumulator-cap)/rate;accumulator=cap;}
                int ticks=0;
                long frameStart=System.Diagnostics.Stopwatch.GetTimestamp();
                while(accumulator>=Dt&&ticks<maxTicks&&completed<limit)
                {
                    Tick();accumulator-=Dt;ticks++;
                    if(drivingMode&&(System.Diagnostics.Stopwatch.GetTimestamp()-frameStart)*1000.0/System.Diagnostics.Stopwatch.Frequency>=DrivingPhysicsBudgetMs)break;
                }
                framePhysicsMs=(System.Diagnostics.Stopwatch.GetTimestamp()-frameStart)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                if(drivingMode&&Time.unscaledDeltaTime>0)
                    simulationRate=Mathf.Lerp(simulationRate,ticks*Dt/Time.unscaledDeltaTime,1-Mathf.Exp(-3*Time.unscaledDeltaTime));
                if(ticks>0||(drivingMode&&beamGeometryDirty&&showBeams))Refresh();
                if(drivingMode&&track!=null&&!track.Contains((solver.Position(14)+solver.Position(15))*.5f))
                {outsideTrack=true;PausePreview();}
                if(completed>=limit)PausePreview();
            }
            catch(Exception e){StopOnError(e);}
        }
        private void Tick()
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            if(drivingMode)
            {
                bool gas=Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow);
                bool reverse=Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow);
                float desired=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-
                    (Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
                steering=Mathf.MoveTowards(steering,desired*26f,100f*Dt);
                float signed=Vector3.Dot(solver.Momentum()/drivingRig.SprungMass,DriveForward());
                powertrain.Step(Dt,signed,
                    drivingRig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearLeft),
                    drivingRig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearRight),
                    gas,reverse,Input.GetKey(KeyCode.Space),steering,drivingCommands);
                drivingRig.StepDriven(Dt,drivingSubsteps,drivingRoad,drivingCommands);
                for(int i=0;i<4;i++)wheelAngles[i]=(wheelAngles[i]+(float)(drivingRig.Drive.AngularSpeed((RefinedSuspensionSupport.Corner)i)*Dt*Mathf.Rad2Deg))%360f;
            }
            else solver.Step(Dt,Substeps,Vector3.zero);
            completed++;
            lastStepMs=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        private void StopOnError(Exception e){failed=true;PausePreview();Debug.LogException(e,this);}
        private void Refresh()
        {
            long start=System.Diagnostics.Stopwatch.GetTimestamp();
            components.Refresh();
            // Cosmetic skin uses component-aware weights and removes triangles
            // spanning separated structures. Research patches remain selectable.
            bool sedanVisible=showSedan&&sedanObject!=null;
            bool topologyChanged=!drivingMode||renderedTopology!=solver.TopologyRevision||renderedSedan!=sedanVisible||renderedHideBroken!=hideBrokenEdges;
            if(topologyChanged){visibleTriangles=0;visibleFallbackTriangles=0;}
            if(sedanObject!=null)
            {
                sedanObject.SetActive(sedanVisible);
                cutObject.SetActive(sedanVisible&&showCutEdges);
                if(sedanVisible)
                {
                    sedanBinding.LocalRotationAware=localSkinRotation;
                    sedanBinding.CopyVertices(solver,sedanVertices,components);
                    sedanMesh.vertices=sedanVertices;
                    if(topologyChanged)
                    {
                        visibleSedanTriangles=0;
                        for(int p=0;p<sedanAsset.panels.Length;p++)
                        {
                            int count=sedanBinding.CopyTriangles(sedanAsset.panels[p].indices,sedanIndexBuffers[p]);
                            sedanIndexCounts[p]=count;
                            sedanMesh.SetTriangles(sedanIndexBuffers[p],0,count,p,false);visibleSedanTriangles+=count/3;
                        }
                        fragmentCoverage.Refresh(sedanAsset,sedanBinding);
                    }
                    sedanMesh.RecalculateNormals();sedanMesh.RecalculateBounds();
                    // Before any triangle is removed there cannot be a cut edge.
                    // Keep updating the cut pose once topology has lost triangles.
                    bool missing=false;
                    for(int p=0;p<sedanIndexCounts.Length;p++)if(sedanIndexCounts[p]!=sedanAsset.panels[p].indices.Length){missing=true;break;}
                    if(!drivingMode||missing||topologyChanged)
                    {
                        cutSurface.Refresh(sedanVertices,sedanIndexBuffers,sedanIndexCounts);
                        cutMesh.Clear();cutMesh.SetVertices(cutSurface.Vertices);cutMesh.SetTriangles(cutSurface.Indices,0);
                        cutMesh.RecalculateNormals();cutMesh.RecalculateBounds();
                    }
                }
            }
            for(int p=0;p<5;p++)
            {
                var panel=(RefinedSkinBinding.Panel)p;
                var mesh=meshes[p];
                if(topologyChanged)
                {
                    int count;
                    if(sedanVisible)
                    {
                        visibleTriangles+=binding.CopyTriangles(panel,indices,hideBrokenEdges)/3;
                        count=fragmentCoverage.CopyFallbackTriangles(binding,components,panel,indices);
                        visibleFallbackTriangles+=count/3;
                    }
                    else{count=binding.CopyTriangles(panel,indices,hideBrokenEdges);visibleTriangles+=count/3;}
                    cachedPanelCounts[p]=count;
                    panels[p].SetActive(!sedanVisible||count>0);
                    // Assign vertices before the first index upload.
                    binding.CopyVertices(panel,vertices);mesh.vertices=vertices;
                    mesh.SetTriangles(indices,0,count,0,false);
                }
                else if(!sedanVisible||cachedPanelCounts[p]>0)
                {binding.CopyVertices(panel,vertices);mesh.vertices=vertices;}
                if(!sedanVisible||cachedPanelCounts[p]>0){mesh.RecalculateNormals();mesh.RecalculateBounds();}
            }
            if(topologyChanged)
            {
                brokenBeams=0;
                for(int i=0;i<model.BeamCount;i++)if(solver.IsBroken(i))brokenBeams++;
                beamGeometryDirty=true;
            }
            if(!drivingMode||showBeams)
            {
                for(int i=0;i<model.NodeCount;i++)beamVertices[i]=solver.Position(i);
                beamMesh.vertices=beamVertices;
                if(beamGeometryDirty)
                {
                    int indexCount=0;
                    for(int i=0;i<model.BeamCount;i++)
                    {
                        if(solver.IsBroken(i))continue;
                        var b=model.Beam(i);beamIndices[indexCount++]=b.A;beamIndices[indexCount++]=b.B;
                    }
                    beamMesh.SetIndices(beamIndices,0,indexCount,MeshTopology.Lines,0,false);
                    beamGeometryDirty=false;
                }
                beamMesh.RecalculateBounds();
            }
            beamObject.SetActive(showBeams);
            renderedTopology=solver.TopologyRevision;renderedSedan=sedanVisible;renderedHideBroken=hideBrokenEdges;
            if(striker!=null)striker.transform.localPosition=solver.Position(model.NodeCount);
            if(drivingMode)RefreshDrivingVisuals();
            lastRefreshMs=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        private void CreateSedan()
        {
            var asset=RefinedSedanAsset.Parse(sedanSource.text);sedanAsset=asset;
            if(drivingMode)for(int i=0;i<asset.vertices.Length;i++)asset.vertices[i]=RefinedDrivingVisualGeometry.AlignBodyVertex(asset.vertices[i]);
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
                if(drivingMode)
                {
                    // The eight source material groups are retained, including lamps.
                    var paint=sedanMaterials[i];
                    float metallic=i==0?.55f:i==4||i==7?.7f:0;
                    float gloss=i==0?.72f:i==3?.92f:i==5||i==6?.85f:.4f;
                    if(paint.HasProperty("_Metallic"))paint.SetFloat("_Metallic",metallic);
                    if(paint.HasProperty("_Glossiness"))paint.SetFloat("_Glossiness",gloss);
                    if(paint.HasProperty("_Smoothness"))paint.SetFloat("_Smoothness",gloss);
                }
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
            else if(!drivingMode&&solver.BoxCount==1)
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
        private Vector3 DriveForward()
        {
            Vector3 heading=(solver.Position(28)+solver.Position(29)-solver.Position(0)-solver.Position(1))*.5f;
            heading.y=0;
            if(heading.sqrMagnitude>.0001f)driveHeading=heading.normalized;
            return driveHeading;
        }
        private void CreateDrivingVisuals()
        {
            roadMaterial=MakeMaterial("Driving asphalt",new Color(.19f,.21f,.23f));
            wheelMaterial=MakeMaterial("Driving tires",new Color(.055f,.055f,.06f));
            rimMaterial=MakeMaterial("Driving alloy rims",new Color(.62f,.66f,.70f));
            rotorMaterial=MakeMaterial("Driving brake rotors",new Color(.22f,.23f,.25f));
            if(rimMaterial.HasProperty("_Metallic"))rimMaterial.SetFloat("_Metallic",.8f);
            if(rimMaterial.HasProperty("_Glossiness"))rimMaterial.SetFloat("_Glossiness",.66f);
            if(rimMaterial.HasProperty("_Smoothness"))rimMaterial.SetFloat("_Smoothness",.66f);
            roadObject=Primitive("Flat driving surface (visual only)",PrimitiveType.Cube,
                new Vector3(0,-.08f,(RefinedDrivingTrack.MinZ+RefinedDrivingTrack.MaxZ)*.5f),
                new Vector3(RefinedDrivingTrack.HalfWidth*2,.16f,RefinedDrivingTrack.MaxZ-RefinedDrivingTrack.MinZ));
            roadObject.GetComponent<Renderer>().sharedMaterial=roadMaterial;
            trackVisualRoot=new GameObject("Driving track visual geometry");
            trackVisualRoot.transform.SetParent(transform,false);
            trackMarkMaterials=new[]{
                MakeMaterial("White markings",new Color(.87f,.89f,.9f)),
                MakeMaterial("Yellow markings",new Color(.95f,.76f,.12f)),
                MakeMaterial("Orange markings",new Color(.98f,.35f,.06f)),
                MakeMaterial("Blue start marker",new Color(.18f,.55f,.92f))};
            foreach(var mark in track.Markings)
            {
                var obj=Primitive("Painted "+mark.Kind,PrimitiveType.Cube,mark.Center,mark.Size);
                obj.transform.SetParent(trackVisualRoot.transform,false);
                obj.GetComponent<Renderer>().sharedMaterial=trackMarkMaterials[(int)mark.Kind];
            }
            for(int i=0;i<solver.BoxCount;i++)
            {
                var box=solver.BoxGeometry(i);
                var obj=Primitive("Solid collision barrier "+i,PrimitiveType.Cube,(box.Min+box.Max)*.5f,box.Max-box.Min);
                obj.transform.SetParent(trackVisualRoot.transform,false);
            }
            var geometry=RefinedDrivingVisualGeometry.CreateWheel();
            drivingWheelMesh=new Mesh{name="Driving shared tire and alloy wheel"};
            drivingWheelMesh.vertices=geometry.Vertices;
            drivingWheelMesh.subMeshCount=geometry.Groups.Length;
            for(int i=0;i<geometry.Groups.Length;i++)drivingWheelMesh.SetTriangles(geometry.Groups[i],i,false);
            drivingWheelMesh.RecalculateNormals();drivingWheelMesh.RecalculateBounds();
            var materials=new[]{wheelMaterial,rimMaterial,rotorMaterial};
            for(int i=0;i<4;i++)
            {
                wheels[i]=new GameObject("Wheel "+((RefinedSuspensionSupport.Corner)i));
                wheels[i].transform.SetParent(transform,false);
                wheels[i].AddComponent<MeshFilter>().sharedMesh=drivingWheelMesh;
                wheels[i].AddComponent<MeshRenderer>().sharedMaterials=materials;
            }
        }
        private void RefreshDrivingVisuals()
        {
            Vector3 forward=DriveForward();
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                var sample=drivingRig.Evaluate(corner,0);
                var a=solver.Position(drivingLayout.MountNode(corner,0));
                var b=solver.Position(drivingLayout.MountNode(corner,1));
                var p=(a+b)*.5f;
                // Same local rail convention as RefinedTireDrive.
                var rail=i<2?b-a:a-b;rail.y=0;
                rail=rail.sqrMagnitude>1e-6f?rail.normalized:forward;
                var right=Vector3.Cross(Vector3.up,rail);
                p+=right*((i%2==0?-1:1)*RefinedDrivingVisualGeometry.VisualTrackOffset);
                p.y=sample.Height;
                wheels[i].SetActive(sample.Attached);
                wheels[i].transform.localPosition=p;
                // Geometry is already aligned to the X axle, so only steer and spin.
                wheels[i].transform.localRotation=Quaternion.LookRotation(rail)*Quaternion.Euler(0,i<2?steering:0,0)*Quaternion.Euler(wheelAngles[i],0,0);
            }
        }
        private void LateUpdate()
        {
            if(!drivingMode||solver==null||drivingCamera==null)return;
            var center=(solver.Position(14)+solver.Position(15))*.5f+Vector3.up*.6f;
            Vector3 forward=DriveForward();
            var target=transform.TransformPoint(center-forward*7+Vector3.up*3.4f);
            drivingCamera.transform.position=Vector3.Lerp(drivingCamera.transform.position,target,1-Mathf.Exp(-8*Time.unscaledDeltaTime));
            drivingCamera.transform.LookAt(transform.TransformPoint(center+forward*1.5f));
        }
        private void SelectTrack(RefinedDrivingTrack.Mode mode)
        {
            drivingScenario=mode;ResetPreview();
        }
        private void DrivingGui()
        {
            GUILayout.BeginArea(new Rect(12,12,460,340),GUI.skin.box);
            GUILayout.Label("VECTOR LAB / SOFTBODY DRIVE ALPHA");
            if(drivingRig!=null&&solver!=null)
            {
                var v=solver.Momentum()/drivingRig.SprungMass;
                string gear=powertrain.Gear<0?"R":powertrain.Gear.ToString();
                GUILayout.Label($"{new Vector3(v.x,0,v.z).magnitude*3.6f:F1} km/h | gear {gear} | engine {powertrain.EngineRpm:F0} RPM");
                GUILayout.Label($"Wheel {Math.Abs(drivingRig.Drive.Rpm(RefinedSuspensionSupport.Corner.RearLeft)):F0} RPM | torque {powertrain.WheelTorque:F0} Nm{(powertrain.Shifting?" | SHIFT":"")}");
                GUILayout.Label($"Steering {steering:F0} deg | broken beams {brokenBeams} | detached {DetachedNodes}");
                GUILayout.Label($"Physics {framePhysicsMs:F1} ms/frame | mesh {lastRefreshMs:F1} ms");
                GUILayout.Label($"Simulation {simulationRate:P0} realtime | dropped {DroppedWallSeconds:F1} s");
            }
            GUILayout.Label("WASD / arrows drive | Space brake | R reset | B beams");
            if(track!=null)
            {
                GUILayout.Label("Track: "+track.Name);
                GUILayout.Label(track.Instruction);
            }
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("1 Free"))SelectTrack(RefinedDrivingTrack.Mode.Free);
            if(GUILayout.Button("2 Brake"))SelectTrack(RefinedDrivingTrack.Mode.Braking);
            if(GUILayout.Button("3 Slalom"))SelectTrack(RefinedDrivingTrack.Mode.Slalom);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("4 Frontal"))SelectTrack(RefinedDrivingTrack.Mode.Frontal);
            if(GUILayout.Button("5 Offset"))SelectTrack(RefinedDrivingTrack.Mode.Offset);
            GUILayout.EndHorizontal();
            if(outsideTrack)GUILayout.Label("Outside test pad - press R to restart.");
            if(failed)GUILayout.Label("FAILED - check Console");
            if(GUILayout.Button("Reset vehicle"))ResetPreview();
            GUILayout.EndArea();
        }
        private void OnGUI()
        {
            if(drivingMode&&Application.isPlaying){DrivingGui();return;}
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
            binding=null;components=null;solver=null;model=null;drivingRig=null;drivingLayout=null;
            renderedTopology=-1;beamGeometryDirty=true;framePhysicsMs=0;simulationRate=0;Array.Clear(cachedPanelCounts,0,5);
            if(roadObject!=null){roadObject.SetActive(false);Destroy(roadObject);}roadObject=null;
            if(trackVisualRoot!=null){trackVisualRoot.SetActive(false);Destroy(trackVisualRoot);}trackVisualRoot=null;
            if(trackMarkMaterials!=null)foreach(var material in trackMarkMaterials)if(material!=null)Destroy(material);
            trackMarkMaterials=null;track=null;outsideTrack=false;
            for(int i=0;i<4;i++){if(wheels[i]!=null){wheels[i].SetActive(false);Destroy(wheels[i]);}wheels[i]=null;}
            if(roadMaterial!=null)Destroy(roadMaterial);roadMaterial=null;
            if(wheelMaterial!=null)Destroy(wheelMaterial);wheelMaterial=null;
            if(rimMaterial!=null)Destroy(rimMaterial);rimMaterial=null;
            if(rotorMaterial!=null)Destroy(rotorMaterial);rotorMaterial=null;
            if(drivingWheelMesh!=null)Destroy(drivingWheelMesh);drivingWheelMesh=null;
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
