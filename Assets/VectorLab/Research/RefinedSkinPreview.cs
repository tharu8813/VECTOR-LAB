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
        [SerializeField] private bool hideBrokenEdges=true;
        [SerializeField] private bool showBeams=true;
        [SerializeField] private bool autoRun;
        private const float Dt=1f/120;
        private const int Substeps=92, MaxTicksPerUpdate=2;
        private RefinedFrontChassis model;
        private NodeBeamSolver solver;
        private RefinedSkinBinding binding;
        private readonly Mesh[] meshes=new Mesh[5];
        private readonly GameObject[] panels=new GameObject[5];
        private readonly Vector3[] vertices=new Vector3[RefinedSkinBinding.VerticesPerPanel];
        private readonly int[] indices=new int[RefinedSkinBinding.IndicesPerPanel];
        private Material ownedMaterial;
        private bool running,failed;
        private int completed,limit;
        private float accumulator;
        public int CompletedTicks=>completed;
        public bool Running=>running;
        public bool Failed=>failed;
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
            Material material=skinMaterial;
            if(material==null)
            {
                var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")??Shader.Find("Unlit/Color");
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
            limit=roof?30:24;completed=0;accumulator=0;DroppedWallSeconds=0;failed=false;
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
                accumulator+=Time.unscaledDeltaTime;
                float cap=Dt*MaxTicksPerUpdate;
                if(accumulator>cap){DroppedWallSeconds+=accumulator-cap;accumulator=cap;}
                int ticks=0;
                while(accumulator>=Dt&&ticks<MaxTicksPerUpdate&&completed<limit)
                {Tick();accumulator-=Dt;ticks++;}
                if(ticks>0)Refresh();
                if(completed>=limit)PausePreview();
            }
            catch(Exception e){StopOnError(e);}
        }
        private void Tick(){solver.Step(Dt,Substeps,Vector3.zero);completed++;}
        private void StopOnError(Exception e){failed=true;PausePreview();Debug.LogException(e,this);}
        private void Refresh()
        {
            for(int p=0;p<5;p++)
            {
                var panel=(RefinedSkinBinding.Panel)p;
                binding.CopyVertices(panel,vertices);
                int count=binding.CopyTriangles(panel,indices,hideBrokenEdges);
                var mesh=meshes[p];mesh.vertices=vertices;
                mesh.SetTriangles(indices,0,count,0,false);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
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
            binding=null;solver=null;model=null;
            for(int p=0;p<5;p++)
            {
                if(panels[p]!=null)Destroy(panels[p]);
                if(meshes[p]!=null)Destroy(meshes[p]);
                panels[p]=null;meshes[p]=null;
            }
            if(ownedMaterial!=null)Destroy(ownedMaterial);
            ownedMaterial=null;
        }
    }
}
#endif
