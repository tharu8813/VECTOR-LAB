#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using UnityEngine;

namespace VectorLab.Research
{
    // Only attached to the dedicated temporary smoke build scene.
    public sealed class RefinedResearchPlayerSmoke : MonoBehaviour
    {
        [SerializeField] private RefinedSkinPreview preview;
        public void Assign(RefinedSkinPreview target){preview=target;}
        private int runtimeErrors;
        private void OnLog(string message,string stack,LogType type)
        {
            if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)runtimeErrors++;
        }
        private IEnumerator Start()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-research-smoke")<0)yield break;
            Application.logMessageReceived+=OnLog;
            var routine=Run();
            try
            {
                while(true)
                {
                    bool more=false;Exception failure=null;
                    try{more=routine.MoveNext();}
                    catch(Exception e){failure=e;}
                    if(failure!=null)
                    {
                        Debug.LogError("VECTOR LAB RESEARCH PLAYER FAIL | "+failure);
                        Application.Quit(1);yield break;
                    }
                    if(!more)break;
                    yield return routine.Current;
                }
                if(runtimeErrors!=0){Debug.LogError("VECTOR LAB RESEARCH PLAYER FAIL | runtime errors "+runtimeErrors);Application.Quit(1);}
                else{Debug.Log("VECTOR LAB RESEARCH PLAYER PASS | actual Unity player mesh/lifecycle | four impacts and five panel releases");Application.Quit(0);}
            }
            finally{Application.logMessageReceived-=OnLog;}
        }
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private Mesh FindMesh(string childName,bool active=true)
        {
            Mesh found=null;
            foreach(var filter in preview.GetComponentsInChildren<MeshFilter>(true))
            {
                if(filter.gameObject.name!=childName||filter.gameObject.activeSelf!=active)continue;
                Require(found==null,"Duplicate mesh "+childName);
                found=filter.sharedMesh;
            }
            Require(found!=null,"Missing mesh "+childName);
            return found;
        }
        private static int Triangles(Mesh mesh)
        {
            int count=0;
            for(int i=0;i<mesh.subMeshCount;i++)
            {
                Require(mesh.GetTopology(i)==MeshTopology.Triangles,"Unexpected mesh topology");
                count+=checked((int)mesh.GetIndexCount(i))/3;
                foreach(int index in mesh.GetIndices(i))Require(index>=0&&index<mesh.vertexCount,"Invalid uploaded index");
            }
            foreach(var v in mesh.vertices)Require(!float.IsNaN(v.x)&&!float.IsInfinity(v.x)&&
                !float.IsNaN(v.y)&&!float.IsInfinity(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.z),"Nonfinite uploaded vertex");
            return count;
        }
        private void CheckRest()
        {
            Require(preview.Initialized&&!preview.Running&&preview.CompletedTicks==0&&preview.DetachedNodes==0&&
                preview.BrokenBeams==0&&preview.VisibleSedanTriangles==1010&&preview.VisibleFallbackTriangles==0&&preview.CutEdges==0,"Rest diagnostics");
            var sedan=FindMesh("Sedan cosmetic body");
            Require(sedan.vertexCount==2008&&sedan.subMeshCount==8&&Triangles(sedan)==1010,"Rest sedan mesh");
            Require(Triangles(FindMesh("Cosmetic cut sheet edges"))==0,"Rest cut mesh");
            Require(preview.GetComponentsInChildren<Collider>(true).Length==0&&
                preview.GetComponentsInChildren<Rigidbody>(true).Length==0,"Unexpected PhysX objects after deferred destruction");
        }
        private IEnumerator Run()
        {
            yield return null;
            Require(preview!=null&&preview.HasSedanSource,"Missing serialized preview");
            CheckRest();
            foreach(RefinedSkinPreview.Impact impact in Enum.GetValues(typeof(RefinedSkinPreview.Impact)))
            {
                preview.ConfigureImpact(impact,3f);
                yield return null;
                CheckRest();
                var rest=FindMesh("Sedan cosmetic body").vertices;
                for(int i=0;i<preview.TickLimit;i++)
                {
                    preview.StepPreview();
                    Require(preview.Initialized&&preview.CompletedTicks==i+1&&!preview.Running,"Step lifecycle");
                }
                var sedan=FindMesh("Sedan cosmetic body");
                Require(Triangles(sedan)==preview.VisibleSedanTriangles,"Uploaded impact index count");
                var moved=sedan.vertices;float displacement=0;
                for(int i=0;i<moved.Length;i++)displacement=Math.Max(displacement,Vector3.Distance(moved[i],rest[i]));
                Require(displacement>.0001f,"Impact did not deform/move uploaded mesh");
                preview.StepPreview();Require(preview.CompletedTicks==preview.TickLimit,"Tick limit");
                Debug.Log(FormattableString.Invariant($"VECTOR LAB RESEARCH PLAYER IMPACT | {impact} | ticks {preview.CompletedTicks} | displacement {displacement:F6}"));
            }
            foreach(RefinedSkinBinding.Panel panel in Enum.GetValues(typeof(RefinedSkinBinding.Panel)))
            {
                preview.ConfigureImpact(RefinedSkinPreview.Impact.Front,3f);
                yield return null;
                CheckRest();
                Require(preview.ReleasePanelPreview(panel)>0&&preview.Initialized&&preview.DetachedNodes==25,"Panel release lifecycle");
                Require(preview.ReleasePanelPreview(panel)==0,"Repeated release");
                Require(Triangles(FindMesh("Sedan cosmetic body"))==preview.VisibleSedanTriangles&&preview.VisibleSedanTriangles<1010,"Released sedan indices");
                Require(preview.CutEdges>0&&Triangles(FindMesh("Cosmetic cut sheet edges"))==preview.CutEdges*4,"Uploaded cut indices");
                if(panel==RefinedSkinBinding.Panel.Hood)
                    Require(preview.VisibleFallbackTriangles==32&&Triangles(FindMesh("Hood"))==32,"Uploaded hood fallback");
                else Require(preview.VisibleFallbackTriangles==0,"Unexpected fallback");
                Debug.Log($"VECTOR LAB RESEARCH PLAYER PANEL | {panel} | cut {preview.CutEdges} | fallback {preview.VisibleFallbackTriangles}");
            }
            preview.ResetPreview();yield return null;CheckRest();
            preview.enabled=false;yield return null;
            Require(!preview.Initialized&&preview.transform.childCount==0,"Disable cleanup");
            preview.enabled=true;yield return null;CheckRest();
        }
    }
}
#endif
