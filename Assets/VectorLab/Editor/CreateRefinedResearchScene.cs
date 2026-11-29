using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using VectorLab.Research;

namespace VectorLab
{
    // Separate generated scene. Never changes the normal driving scene,
    // player settings, physics settings, or build scene list.
    public static class CreateRefinedResearchScene
    {
        public const string ScenePath="Assets/VectorLab/RefinedResearch.unity";

        [MenuItem("Vector Lab/Research/Open Softbody Collision Lab")]
        public static void OpenOrCreate()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(ScenePath))
            {
                var existing=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                foreach(var root in existing.GetRootGameObjects())foreach(var preview in root.GetComponentsInChildren<RefinedSkinPreview>(true))
                    if(!preview.HasSedanSource){AssignSedan(preview);EditorSceneManager.MarkSceneDirty(existing);}
                return;
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            Populate(scene);
            if(!EditorSceneManager.SaveScene(scene,ScenePath))
                throw new InvalidOperationException("Could not save research scene");
            Debug.Log("VECTOR LAB RESEARCH SCENE CREATED | "+ScenePath);
        }

        private static void Populate(Scene scene)
        {
            if(!scene.IsValid()||!scene.isLoaded||scene.rootCount!=0)
                throw new InvalidOperationException("Expected empty research scene");
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.50f,.55f,.62f);
            RenderSettings.fog=false;
            var root=new GameObject("Refined Softbody Collision Lab");
            AssignSedan(root.AddComponent<RefinedSkinPreview>());
            var model=new RefinedFrontChassis(refineCabinSkin:true);
            Vector3 min=model.Node(0).Position,max=min;
            for(int i=1;i<model.NodeCount;i++)
            {
                min=Vector3.Min(min,model.Node(i).Position);
                max=Vector3.Max(max,model.Node(i).Position);
            }
            var center=(min+max)*.5f;
            float extent=(max-min).magnitude;
            var camera=new GameObject("Research Camera").AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.10f,.14f,.18f);
            camera.transform.position=center+new Vector3(1.05f,.70f,-1.15f)*extent;
            camera.transform.LookAt(center);
            camera.fieldOfView=42;
            camera.nearClipPlane=.05f;camera.farClipPlane=100;
            var light=new GameObject("Research Key Light").AddComponent<Light>();
            light.type=LightType.Directional;light.intensity=1.3f;
            light.transform.rotation=Quaternion.Euler(45,-35,0);
        }

        private static void AssignSedan(RefinedSkinPreview preview)
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/VectorLab/Sedan.json");
            if(asset==null)throw new InvalidOperationException("Missing Sedan.json");
            preview.SetSedanSource(asset);EditorUtility.SetDirty(preview);
        }

        // Edit-mode construction smoke, not a play-mode or graphics test.
        // An unsaved additive scene keeps tracked assets untouched.
        public static void RunSceneSmoke()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Scene smoke requires edit mode");
            var original=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                Populate(scene);
                int previews=0,cameras=0,lights=0;
                foreach(var root in scene.GetRootGameObjects())
                {
                    foreach(var preview in root.GetComponentsInChildren<RefinedSkinPreview>(true))
                    {previews++;if(!preview.HasSedanSource)throw new InvalidOperationException("Missing sedan source");}
                    cameras+=root.GetComponentsInChildren<Camera>(true).Length;
                    lights+=root.GetComponentsInChildren<Light>(true).Length;
                    if(root.GetComponentsInChildren<Collider>(true).Length!=0||
                        root.GetComponentsInChildren<Rigidbody>(true).Length!=0)
                        throw new InvalidOperationException("Unexpected PhysX component");
                }
                if(previews!=1||cameras!=1||lights!=1||scene.rootCount!=3)
                    throw new InvalidOperationException("Research scene hierarchy mismatch");
            }
            finally
            {
                if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
                EditorSceneManager.CloseScene(scene,true);
            }
            Debug.Log("VECTOR LAB RESEARCH SCENE SMOKE PASS | edit-mode hierarchy only");
        }
    }
}
