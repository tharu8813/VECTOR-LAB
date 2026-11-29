using System;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using VectorLab.Research;

namespace VectorLab
{
    // Phase 0: switch the project to HDRP and keep the generated scenes and
    // materials usable. Batch entry points:
    //   VectorLab.RenderPipelineSetup.ConfigureHdrp
    // Rendered output is checked in the packaged spatial player with
    // -vector-spatial-startup-check -vector-render-png <path>.
    public static class RenderPipelineSetup
    {
        public const string Folder="Assets/VectorLab/Rendering";
        public const string PipelinePath=Folder+"/VectorLabHDRP.asset";
        public const string VolumePath=Folder+"/DaylightVolume.asset";
        // Clear midday sun and the matching fixed camera exposure (EV100),
        // so batch renders and players do not depend on auto-exposure history.
        public const float SunLux=100000f,DaylightExposure=14.5f;

        [MenuItem("Vector Lab/Render/Configure HDRP")]
        public static void ConfigureHdrp()
        {
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/VectorLab","Rendering");
            var asset=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(PipelinePath);
            if(asset==null)
            {
                asset=ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(asset,PipelinePath);
            }
            // HDRP only renders correctly in linear colour space; gamma gave a near-black frame.
            PlayerSettings.colorSpace=ColorSpace.Linear;
            GraphicsSettings.defaultRenderPipeline=asset;
            // Every quality level follows the default asset until phase 7 adds presets.
            int current=QualitySettings.GetQualityLevel();
            for(int i=0;i<QualitySettings.names.Length;i++)
            {
                QualitySettings.SetQualityLevel(i,false);
                QualitySettings.renderPipeline=null;
            }
            QualitySettings.SetQualityLevel(current,false);
            DaylightProfile();
            int converted=ConvertMaterials();
            AssetDatabase.SaveAssets();
            int scenes=UpdateSavedScenes();
            AssetDatabase.SaveAssets();
            Debug.Log($"VECTOR LAB HDRP CONFIGURED | {PipelinePath} | materials converted {converted} | scenes updated {scenes}");
        }

        public static bool IsHdrp=>GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset;

        public static void ResetKeywords(Material material)
        {
            if(material!=null&&IsHdrp&&material.shader!=null&&material.shader.name.StartsWith("HDRP/",StringComparison.Ordinal))
                HDShaderUtils.ResetMaterialKeywords(material);
        }

        private static VolumeProfile DaylightProfile()
        {
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if(profile!=null)return profile;
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/VectorLab","Rendering");
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,VolumePath);
            var exposure=profile.Add<Exposure>(true);
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(DaylightExposure);
            var sky=profile.Add<VisualEnvironment>(true);
            sky.skyType.Override((int)SkyType.PhysicallyBased);
            profile.Add<PhysicallyBasedSky>(true);
            foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // Physical sun, fixed daylight exposure and a sky background. Built-in
        // pipeline scenes are left unchanged.
        public static void ApplySceneLighting(Scene scene,Light sun,Camera camera)
        {
            if(!IsHdrp)return;
            if(sun!=null&&sun.type==LightType.Directional)
            {
                sun.lightUnit=LightUnit.Lux;
                sun.intensity=SunLux;
                sun.shadows=LightShadows.Soft;
                if(!sun.TryGetComponent<HDAdditionalLightData>(out _))sun.gameObject.AddComponent<HDAdditionalLightData>();
            }
            if(camera!=null&&!camera.TryGetComponent<HDAdditionalCameraData>(out _))
                camera.gameObject.AddComponent<HDAdditionalCameraData>();
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<Volume>(out var existing)&&existing.sharedProfile==DaylightProfile())return;
            var previous=SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(scene);
            var volume=new GameObject("HDRP Daylight Volume").AddComponent<Volume>();
            volume.isGlobal=true;volume.sharedProfile=DaylightProfile();
            if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
        }

        // Built-in Standard / Unlit materials under Assets/VectorLab -> HDRP Lit / Unlit.
        private static int ConvertMaterials()
        {
            int converted=0;
            foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/VectorLab"}))
            {
                var path=AssetDatabase.GUIDToAssetPath(guid);
                var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null||material.shader==null)continue;
                string name=material.shader.name;
                if(name=="Standard"||name=="Universal Render Pipeline/Lit")
                {
                    var color=material.HasProperty("_Color")?material.GetColor("_Color"):Color.white;
                    if(material.HasProperty("_BaseColor")&&name!="Standard")color=material.GetColor("_BaseColor");
                    float smoothness=material.HasProperty("_Glossiness")?material.GetFloat("_Glossiness"):
                        material.HasProperty("_Smoothness")?material.GetFloat("_Smoothness"):.5f;
                    float metallic=material.HasProperty("_Metallic")?material.GetFloat("_Metallic"):0;
                    material.shader=Shader.Find("HDRP/Lit");
                    RenderMaterials.SetColor(material,color);
                    material.SetFloat("_Smoothness",smoothness);material.SetFloat("_Metallic",metallic);
                }
                else if(name=="Unlit/Color")
                {
                    var color=material.GetColor("_Color");
                    material.shader=Shader.Find("HDRP/Unlit");
                    RenderMaterials.SetColor(material,color);
                }
                else continue;
                ResetKeywords(material);
                EditorUtility.SetDirty(material);converted++;
            }
            return converted;
        }

        // Saved scenes in the repository (generated ones are recreated by their menus).
        private static int UpdateSavedScenes()
        {
            int updated=0;
            var setup=EditorSceneManager.GetSceneManagerSetup();
            foreach(var guid in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/VectorLab"}))
            {
                var path=AssetDatabase.GUIDToAssetPath(guid);
                var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                Light sun=null;Camera camera=null;
                foreach(var root in scene.GetRootGameObjects())
                {
                    if(sun==null)foreach(var light in root.GetComponentsInChildren<Light>(true))if(light.type==LightType.Directional){sun=light;break;}
                    if(camera==null)camera=root.GetComponentInChildren<Camera>(true);
                }
                ApplySceneLighting(scene,sun,camera);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Could not save "+path);
                updated++;
            }
            // Batch mode starts from an untitled scene, which cannot be restored.
            if(setup.Length>0&&Array.TrueForAll(setup,s=>!string.IsNullOrEmpty(s.path)))
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            return updated;
        }
    }
}
