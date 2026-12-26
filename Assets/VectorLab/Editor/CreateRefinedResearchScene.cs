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

        public const string DrivingScenePath="Assets/VectorLab/SoftbodyDriving.unity";
        [MenuItem("Vector Lab/Open Softbody Driving Alpha")]
        public static void OpenDrivingAlpha()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(DrivingScenePath))
            {
                EditorSceneManager.OpenScene(DrivingScenePath,OpenSceneMode.Single);
                return;
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            PopulateDriving(scene);
            if(!EditorSceneManager.SaveScene(scene,DrivingScenePath))throw new InvalidOperationException("Could not save driving scene");
            Debug.Log("VECTOR LAB SOFTBODY DRIVING ALPHA CREATED | "+DrivingScenePath);
        }

        public const string SpatialDrivingScenePath="Assets/VectorLab/SpatialDriving.unity";
        [MenuItem("Vector Lab/Open Spatial Driving Experiment")]
        public static void OpenSpatialDriving()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(File.Exists(SpatialDrivingScenePath))
            {
                EditorSceneManager.OpenScene(SpatialDrivingScenePath,OpenSceneMode.Single);return;
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            PopulateDriving(scene,true);
            if(!EditorSceneManager.SaveScene(scene,SpatialDrivingScenePath))throw new InvalidOperationException("Could not save spatial scene");
            Debug.Log("VECTOR LAB SPATIAL DRIVING SCENE CREATED | "+SpatialDrivingScenePath);
        }
        private static RefinedSkinPreview PopulateDriving(Scene scene,bool spatial=false)
        {
            Populate(scene);
            RefinedSkinPreview preview=null;Camera camera=null;
            foreach(var root in scene.GetRootGameObjects())
            {
                if(root.TryGetComponent<RefinedSkinPreview>(out var p))preview=p;
                if(root.TryGetComponent<Camera>(out var c))camera=c;
            }
            if(preview==null||camera==null)throw new InvalidOperationException("Missing driving scene components");
            preview.name=spatial?"Spatial driving experiment":"Softbody driving alpha";
            if(spatial)preview.ConfigureSpatialDriving(camera);else preview.ConfigureDriving(camera);
            var surface=RenderMaterials.Surface();var line=RenderMaterials.Unlit();
            if(surface==null||line==null)throw new InvalidOperationException("Missing driving shader for the active render pipeline");
            preview.ConfigureDrivingShaders(surface,line);
            camera.transform.position=new Vector3(0,4,-7);
            camera.transform.LookAt(new Vector3(0,.8f,1.5f));
            camera.farClipPlane=250;
            EditorUtility.SetDirty(preview);
            return preview;
        }
        // Batch mode starts with an untitled scene, and Unity refuses to add a
        // scene next to it. Replace it there; keep the user's scenes otherwise.
        private static Scene NewTemporaryScene()
        {
            var active=SceneManager.GetActiveScene();
            bool untitled=SceneManager.sceneCount==1&&string.IsNullOrEmpty(active.path)&&!active.isDirty;
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,untitled?NewSceneMode.Single:NewSceneMode.Additive);
        }
        // Fixed-path generated players are replaced on every build. IL2CPP refuses
        // to build over a folder that holds a Mono build (and vice versa).
        internal static void ResetBuildFolder(string folder)
        {
            var full=Path.GetFullPath(folder);
            var builds=Path.GetFullPath("Builds")+Path.DirectorySeparatorChar;
            if(!full.StartsWith(builds,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing to clear a folder outside Builds: "+full);
            if(Directory.Exists(full))Directory.Delete(full,true);
            Directory.CreateDirectory(full);
        }
        private static void CloseTemporaryScene(Scene scene)
        {
            if(scene.IsValid()&&scene.isLoaded&&SceneManager.sceneCount>1)EditorSceneManager.CloseScene(scene,true);
        }

        [MenuItem("Vector Lab/Build Windows Driving Alpha")]
        public static void BuildDrivingWindows()=>BuildDrivingWindows(false);
        [MenuItem("Vector Lab/Build Windows Spatial Experiment")]
        public static void BuildSpatialDrivingWindows()=>BuildDrivingWindows(true);
        // Only the opt-in FFB smoke build stages a DLL; never overwrite an
        // installed plugin or enable a physical device. The temporary asset
        // folder is removed by the build's finally block.
        private static void StageFfbSmokePlugin(string folder,string source)
        {
            if(!File.Exists(source))throw new FileNotFoundException("FFB smoke DLL missing",source);
            foreach(string guid in AssetDatabase.FindAssets("VectorLabFfbDiscovery"))
            {
                string existing=AssetDatabase.GUIDToAssetPath(guid);
                if(string.Equals(Path.GetFileName(existing),"VectorLabFfbDiscovery.dll",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Remove the existing FFB plugin before an isolated smoke build: "+existing);
            }
            if(string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets/VectorLab",Path.GetFileName(folder))))
                throw new InvalidOperationException("Could not create temporary plugin folder");
            string path=folder+"/VectorLabFfbDiscovery.dll";
            File.Copy(source,path,false);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(path) as PluginImporter;
            if(importer==null)throw new InvalidOperationException("FFB DLL was not imported as a native plugin");
            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithEditor(false);
            importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64,true);
            importer.SetPlatformData(BuildTarget.StandaloneWindows64,"CPU","x86_64");
            importer.SaveAndReimport();
        }

        private static void BuildDrivingWindows(bool spatial)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Build requires edit mode");
            // Always use a fresh output directory, so stale executables cannot pass packaging.
            string folder=Environment.GetEnvironmentVariable(spatial?"VECTOR_LAB_SPATIAL_BUILD_DIR":"VECTOR_LAB_DRIVING_BUILD_DIR");
            if(string.IsNullOrEmpty(folder))folder=Path.Combine("Builds",spatial?"SpatialDriving":"SoftbodyDriving",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
            folder=Path.GetFullPath(folder);
            if(Directory.Exists(folder)&&Directory.GetFileSystemEntries(folder).Length!=0)
                throw new InvalidOperationException("Driving build output must be empty: "+folder);
            string path=AssetDatabase.GenerateUniqueAssetPath(spatial?"Assets/VectorLab/SpatialReleaseTemp.unity":"Assets/VectorLab/DrivingReleaseTemp.unity");
            var original=SceneManager.GetActiveScene();
            var scene=NewTemporaryScene();
            string pluginFolder=null;
            try
            {
                string ffbDll=Environment.GetEnvironmentVariable("VECTOR_LAB_FFB_SMOKE_DLL");
                if(spatial&&!string.IsNullOrEmpty(ffbDll))
                {
                    pluginFolder=AssetDatabase.GenerateUniqueAssetPath("Assets/VectorLab/FfbSmokePluginTemp");
                    StageFfbSmokePlugin(pluginFolder,Path.GetFullPath(ffbDll));
                }
                PopulateDriving(scene,spatial);
                if(!EditorSceneManager.SaveScene(scene,path))throw new InvalidOperationException("Could not save temporary release scene");
                Directory.CreateDirectory(folder);
                var exe=Path.Combine(folder,"VectorLab.exe");
                // The project default is IL2CPP (6.4x faster physics ticks than Mono in
                // the player). VECTOR_LAB_SCRIPTING_BACKEND=Mono|IL2CPP and
                // VECTOR_LAB_IL2CPP_CONFIG=Debug|Release|Master override one build;
                // project settings are restored afterwards.
                var target=UnityEditor.Build.NamedBuildTarget.Standalone;
                var previousBackend=PlayerSettings.GetScriptingBackend(target);
                var previousConfig=PlayerSettings.GetIl2CppCompilerConfiguration(target);
                // Restore even if configuration validation or a setter fails.
                UnityEditor.Build.Reporting.BuildReport report;
                try
                {
                string requested=Environment.GetEnvironmentVariable("VECTOR_LAB_SCRIPTING_BACKEND");
                if(string.Equals(requested,"IL2CPP",StringComparison.OrdinalIgnoreCase))
                    PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);
                else if(string.Equals(requested,"Mono",StringComparison.OrdinalIgnoreCase))
                    PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.Mono2x);
                else if(!string.IsNullOrEmpty(requested))
                    throw new InvalidOperationException("Unknown VECTOR_LAB_SCRIPTING_BACKEND "+requested);
                string config=Environment.GetEnvironmentVariable("VECTOR_LAB_IL2CPP_CONFIG");
                if(!string.IsNullOrEmpty(config))
                {
                    if(!Enum.TryParse<Il2CppCompilerConfiguration>(config,true,out var parsed))
                        throw new InvalidOperationException("Unknown VECTOR_LAB_IL2CPP_CONFIG "+config);
                    PlayerSettings.SetIl2CppCompilerConfiguration(target,parsed);
                }
                Debug.Log("VECTOR LAB PLAYER BACKEND | "+PlayerSettings.GetScriptingBackend(target));
                // VECTOR_LAB_DEVELOPMENT=1: a player that tells where its time goes (-vector-markers).
                var options=BuildOptions.StrictMode|(Environment.GetEnvironmentVariable("VECTOR_LAB_DEVELOPMENT")=="1"?BuildOptions.Development:0);
                report=BuildPipeline.BuildPlayer(new[]{path},exe,BuildTarget.StandaloneWindows64,options);
                }
                finally
                {
                    PlayerSettings.SetScriptingBackend(target,previousBackend);
                    PlayerSettings.SetIl2CppCompilerConfiguration(target,previousConfig);
                }
                if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded||!File.Exists(exe))
                    throw new InvalidOperationException("Driving release build failed: "+report.summary.totalErrors);
                Debug.Log((spatial?"VECTOR LAB SPATIAL BUILD PASS | ":"VECTOR LAB DRIVING RELEASE BUILD PASS | ")+exe);
            }
            finally
            {
                if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
                CloseTemporaryScene(scene);
                try
                {
                    if(File.Exists(path)&&!AssetDatabase.DeleteAsset(path))
                        throw new InvalidOperationException("Could not remove temporary release scene "+path);
                }
                finally
                {
                    if(pluginFolder!=null&&AssetDatabase.IsValidFolder(pluginFolder)&&!AssetDatabase.DeleteAsset(pluginFolder))
                        throw new InvalidOperationException("Could not remove temporary FFB plugin "+pluginFolder);
                }
            }
        }

        public static void BuildDrivingPlayerSmoke()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Build requires edit mode");
            string path=AssetDatabase.GenerateUniqueAssetPath("Assets/VectorLab/DrivingSmokeTemp.unity");
            var original=SceneManager.GetActiveScene();
            var scene=NewTemporaryScene();
            try
            {
                var preview=PopulateDriving(scene);
                var runner=new GameObject("Driving player smoke").AddComponent<RefinedDrivingPlayerSmoke>();
                runner.Assign(preview);
                if(!EditorSceneManager.SaveScene(scene,path))throw new InvalidOperationException("Could not save temporary driving scene");
                ResetBuildFolder("Builds/DrivingSmoke");
                var report=BuildPipeline.BuildPlayer(new[]{path},"Builds/DrivingSmoke/VectorLab.exe",
                    BuildTarget.StandaloneWindows64,BuildOptions.StrictMode|BuildOptions.Development);
                if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                    throw new InvalidOperationException("Driving player build failed: "+report.summary.totalErrors);
                Debug.Log("VECTOR LAB DRIVING PLAYER BUILD PASS");
            }
            finally
            {
                if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
                CloseTemporaryScene(scene);
                if(File.Exists(path)&&!AssetDatabase.DeleteAsset(path))
                    throw new InvalidOperationException("Could not remove temporary driving scene "+path);
            }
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
            RenderPipelineSetup.ApplySceneLighting(scene,light,camera);
        }

        private static void AssignSedan(RefinedSkinPreview preview)
        {
            var asset=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/VectorLab/Sedan.json");
            if(asset==null)throw new InvalidOperationException("Missing Sedan.json");
            preview.SetSedanSource(asset);EditorUtility.SetDirty(preview);
        }

        // Build a temporary scene, never the user's saved research or driving scene.
        public static void BuildResearchPlayerSmoke()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Build requires edit mode");
            string path=AssetDatabase.GenerateUniqueAssetPath("Assets/VectorLab/RefinedResearchSmokeTemp.unity");
            var original=SceneManager.GetActiveScene();
            var scene=NewTemporaryScene();
            try
            {
                Populate(scene);
                RefinedSkinPreview preview=null;
                foreach(var root in scene.GetRootGameObjects())
                {
                    var candidate=root.GetComponent<RefinedSkinPreview>();
                    if(candidate!=null)preview=candidate;
                }
                if(preview==null)throw new InvalidOperationException("Missing smoke preview");
                var runner=new GameObject("Research player smoke").AddComponent<RefinedResearchPlayerSmoke>();
                runner.Assign(preview);
                if(!EditorSceneManager.SaveScene(scene,path))throw new InvalidOperationException("Could not save temporary smoke scene");
                ResetBuildFolder("Builds/ResearchSmoke");
                var report=BuildPipeline.BuildPlayer(new[]{path},"Builds/ResearchSmoke/VectorLab.exe",
                    BuildTarget.StandaloneWindows64,BuildOptions.StrictMode|BuildOptions.Development);
                if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                    throw new InvalidOperationException("Research player build failed: "+report.summary.totalErrors);
                Debug.Log("VECTOR LAB RESEARCH PLAYER BUILD PASS");
            }
            finally
            {
                if(original.IsValid()&&original.isLoaded)SceneManager.SetActiveScene(original);
                CloseTemporaryScene(scene);
                if(File.Exists(path)&&!AssetDatabase.DeleteAsset(path))
                    throw new InvalidOperationException("Could not remove temporary smoke scene "+path);
            }
        }

        // Edit-mode construction smoke, not a play-mode or graphics test.
        // An unsaved additive scene keeps tracked assets untouched.
        public static void RunSceneSmoke()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Scene smoke requires edit mode");
            var original=SceneManager.GetActiveScene();
            var scene=NewTemporaryScene();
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
                CloseTemporaryScene(scene);
            }
            Debug.Log("VECTOR LAB RESEARCH SCENE SMOKE PASS | edit-mode hierarchy only");
        }
    }
}
