#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using UnityEngine;

namespace VectorLab.Research
{
    // Runs only in the dedicated temporary Windows smoke build.
    public sealed class RefinedDrivingPlayerSmoke : MonoBehaviour
    {
        [SerializeField] private RefinedSkinPreview preview;
        private int errors;
        public void Assign(RefinedSkinPreview target){preview=target;}
        private void OnLog(string message,string stack,LogType type)
        {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private IEnumerator Start()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-driving-smoke")<0)yield break;
            Application.logMessageReceived+=OnLog;
            var routine=Run();
            try
            {
                while(true)
                {
                    bool more=false;Exception failure=null;
                    try{more=routine.MoveNext();}catch(Exception e){failure=e;}
                    if(failure!=null){Debug.LogError("VECTOR LAB DRIVING PLAYER FAIL | "+failure);Application.Quit(1);yield break;}
                    if(!more)break;
                    yield return routine.Current;
                }
                if(errors!=0){Debug.LogError("VECTOR LAB DRIVING PLAYER FAIL | runtime errors "+errors);Application.Quit(1);}
                else{Debug.Log("VECTOR LAB DRIVING PLAYER PASS | five scenarios, mesh, launch, braking, reverse, steering, two barrier contacts, reset, lifecycle");Application.Quit(0);}
            }
            finally{Application.logMessageReceived-=OnLog;}
        }
        private void CheckMeshes()
        {
            int wheels=0,sedans=0;
            Mesh shared=null;
            foreach(var filter in preview.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!filter.gameObject.activeInHierarchy)continue;
                var mesh=filter.sharedMesh;
                Require(mesh!=null,"Missing active mesh");
                if(filter.name.StartsWith("Wheel ",StringComparison.Ordinal))
                {
                    wheels++;
                    Require(mesh.vertexCount==1040&&mesh.subMeshCount==3,"Wheel mesh dimensions");
                    if(shared==null)shared=mesh;else Require(shared==mesh,"Wheel mesh not shared");
                }
                if(filter.name=="Sedan cosmetic body")
                {sedans++;Require(mesh.vertexCount==2008&&mesh.subMeshCount==8,"Sedan mesh dimensions");}
            }
            Require(wheels==4&&sedans==1,"Rest wheel/body count");
            Require(preview.GetComponentsInChildren<Collider>(true).Length==0&&
                preview.GetComponentsInChildren<Rigidbody>(true).Length==0,"Unexpected PhysX objects");
        }
        private IEnumerator Run()
        {
            Require(preview!=null&&preview.IsDrivingMode&&preview.HasDrivingCamera&&preview.HasSedanSource,"Driving configuration");
            preview.PausePreview();
            yield return null;
            Require(preview.Initialized,"Initial driving state");
            for(int i=0;i<5;i++)
            {
                preview.ConfigureDrivingScenario((RefinedDrivingTrack.Mode)i);
                preview.PausePreview();
                yield return null;
                Require(preview.Initialized&&!preview.Running&&preview.CompletedTicks==0&&
                    preview.DrivingObstacleCount==(i>=3?1:0)&&preview.BrokenBeams==0&&preview.DetachedNodes==0,
                    "Scenario reset "+i);
                CheckMeshes();
                preview.StepDrivingForSmoke(true,false,false,0);
                Require(preview.Initialized&&preview.CompletedTicks==1,"Scenario step "+i);
            }
            preview.ConfigureDrivingScenario(RefinedDrivingTrack.Mode.Free);preview.PausePreview();
            yield return null;
            for(int i=0;i<120;i++)
            {
                preview.StepDrivingForSmoke(true,false,false,0);
                Require(preview.Initialized&&preview.CompletedTicks==i+1&&!preview.Running,"Drive tick "+i);
                if(i%12==11)yield return null;
            }
            float launch=preview.DrivingForwardSpeed;
            Require(launch>.5f,"Vehicle failed to accelerate");
            for(int i=0;i<120;i++)
            {
                preview.StepDrivingForSmoke(false,false,true,0);
                Require(preview.Initialized&&preview.CompletedTicks==121+i,"Brake tick "+i);
                if(i%12==11)yield return null;
            }
            Require(Math.Abs(preview.DrivingForwardSpeed)<launch*.4f,"Vehicle failed to brake");
            Debug.Log($"VECTOR LAB DRIVING PLAYER MOTION | launch {launch:F3} m/s | braked {preview.DrivingForwardSpeed:F3} m/s");
            // Reverse is driven through the automatic directional interlock.
            preview.ResetPreview();preview.PausePreview();yield return null;
            for(int i=0;i<150;i++)
            {
                preview.StepDrivingForSmoke(false,true,false,0);
                Require(preview.Initialized&&!preview.DrivingOutsideTrack,"Reverse tick "+i);
                if(i%12==11)yield return null;
            }
            Require(preview.DrivingGear==-1&&preview.DrivingForwardSpeed<-.3f,"Reverse motion");
            Debug.Log($"VECTOR LAB DRIVING PLAYER REVERSE | speed {preview.DrivingForwardSpeed:F3} m/s");

            // Mirrored steering on the free pad: start with forward motion,
            // then check the signed heading change, not just the input gauge.
            for(int direction=-1;direction<=1;direction+=2)
            {
                preview.ResetPreview();preview.PausePreview();yield return null;
                var initialHeading=preview.DrivingHeading;
                var initialRight=Vector3.Cross(Vector3.up,initialHeading);
                for(int i=0;i<180;i++)
                {
                    preview.StepDrivingForSmoke(true,false,false,i<90?0:direction);
                    Require(preview.Initialized&&!preview.DrivingOutsideTrack,"Steering tick "+i);
                    if(i%12==11)yield return null;
                }
                float yawProjection=Vector3.Dot(preview.DrivingHeading,initialRight);
                Require(preview.DrivingSteering*direction>=RefinedDrivingHandling.SteeringLimit(preview.DrivingForwardSpeed)-1f&&yawProjection*direction>.005f,
                    "Vehicle did not steer in commanded direction: "+yawProjection);
                Debug.Log($"VECTOR LAB DRIVING PLAYER STEERING | direction {direction} | heading projection {yawProjection:F4}");
            }

            // Drive from the normal spawn to each actual 38m track barrier.
            // No teleport, artificial fracture, or injected impact impulse.
            for(int scenario=3;scenario<=4;scenario++)
            {
                preview.ConfigureDrivingScenario((RefinedDrivingTrack.Mode)scenario);
                preview.PausePreview();yield return null;
                int ticks=0;
                float approachSpeed=0;
                while(preview.DrivingBoxHits==0&&ticks<1440)
                {
                    approachSpeed=preview.DrivingForwardSpeed;
                    preview.StepDrivingForSmoke(true,false,false,0);ticks++;
                    Require(preview.Initialized&&!preview.DrivingOutsideTrack,"Collision approach tick "+ticks);
                    if(ticks%12==0)yield return null;
                }
                Require(preview.DrivingBoxHits>0&&approachSpeed>.5f,"No physical barrier impulse: "+scenario);
                for(int i=0;i<24;i++)
                {
                    preview.StepDrivingForSmoke(false,false,true,0);
                    Require(preview.Initialized&&!preview.DrivingOutsideTrack,"Post-contact tick "+i);
                    if(i%12==11)yield return null;
                }
                // A contact must be real; fracture counts are diagnostic,
                // not artificially required for every speed or impact.
                Debug.Log($"VECTOR LAB DRIVING PLAYER COLLISION | scenario {scenario} | approach {approachSpeed:F3} m/s | hits {preview.DrivingBoxHits} | broken {preview.BrokenBeams} | detached {preview.DetachedNodes}");
                preview.ResetPreview();preview.PausePreview();yield return null;
                Require(preview.Initialized&&preview.DrivingBoxHits==0&&preview.BrokenBeams==0&&preview.DetachedNodes==0,
                    "Collision reset "+scenario);
                CheckMeshes();
            }

            preview.ConfigureDrivingScenario(RefinedDrivingTrack.Mode.Free);preview.PausePreview();yield return null;
            Require(preview.Initialized&&preview.CompletedTicks==0&&Math.Abs(preview.DrivingForwardSpeed)<.001f,"Reset motion");
            CheckMeshes();
            preview.enabled=false;yield return null;
            Require(!preview.Initialized&&preview.transform.childCount==0,"Disable cleanup");
            preview.enabled=true;preview.PausePreview();yield return null;
            Require(preview.Initialized&&preview.CompletedTicks==0,"Reenable");
            CheckMeshes();
        }
    }
}
#endif
