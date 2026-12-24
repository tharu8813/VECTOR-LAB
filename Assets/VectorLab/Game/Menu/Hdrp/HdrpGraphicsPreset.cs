using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab.Game
{
    // Turns the player's choices into camera features, shadow limits and the
    // rendered resolution.
    public sealed class HdrpGraphicsPreset:IGraphicsPresetRenderer
    {
        private Volume volume;
        private VolumeProfile profile;
        private HDShadowSettings shadows;
        private VisualEnvironment sky;
        private HDAdditionalLightData sun;
        private int sunLevel,sunSize;
        private bool sunOwnSize;
        private static float percent=100;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if(!RenderMaterials.IsHdrp)return;
            RefinedSkinPreview.GraphicsRenderer=new HdrpGraphicsPreset();
            DynamicResolutionHandler.SetDynamicResScaler(()=>percent,DynamicResScalePolicyType.ReturnsPercentage);
        }
        public void SetScale(float scale){percent=Mathf.Clamp(scale*100,GraphicsOptions.MinScale*100,100);}
        public void Apply(GraphicsOptions picture,Camera camera)
        {
            if(camera==null)return;
            if(!camera.TryGetComponent<HDAdditionalCameraData>(out var data))data=camera.gameObject.AddComponent<HDAdditionalCameraData>();
            // Not the temporal kind: the bending of the body has no motion vectors, so it would smear.
            data.antialiasing=picture.AntiAliasing==AntiAliasing.Off?HDAdditionalCameraData.AntialiasingMode.None:
                picture.AntiAliasing==AntiAliasing.Fast?HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing:HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.SMAAQuality=HDAdditionalCameraData.SMAAQualityLevel.High;
            data.allowDynamicResolution=picture.AutoScale||picture.Scale<1;
            data.customRenderingSettings=true;
            void Feature(FrameSettingsField field,bool on)
            {
                data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=!on;
                data.renderingPathCustomFrameSettings.SetEnabled(field,on);
            }
            // The haze is not volumetric, and motion blur would smear the car for the same reason as above.
            Feature(FrameSettingsField.Volumetrics,false);Feature(FrameSettingsField.MotionBlur,false);
            Feature(FrameSettingsField.ContactShadows,picture.ContactShadows);
            // Only the ambient occlusion looks back at earlier frames.
            Feature(FrameSettingsField.SSAO,picture.AmbientOcclusion);Feature(FrameSettingsField.MotionVectors,picture.AmbientOcclusion);
            Feature(FrameSettingsField.Bloom,picture.Bloom);
            Feature(FrameSettingsField.ShadowMaps,picture.Shadows!=DetailLevel.Off);
            if(volume==null)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();shadows=profile.Add<HDShadowSettings>();sky=profile.Add<VisualEnvironment>();
                volume=new GameObject("Graphics options").AddComponent<Volume>();
                volume.isGlobal=true;volume.priority=20;volume.sharedProfile=profile;
            }
            bool low=picture.Shadows<=DetailLevel.Low,reduced=picture.Shadows!=DetailLevel.High;
            shadows.maxShadowDistance.Override(low?40:80);shadows.cascadeShadowSplitCount.Override(low?1:2);shadows.active=reduced;
            sky.cloudType.Override(0);sky.active=!picture.Clouds;
            SizeSunShadow(low?1024:reduced?1024:0);
        }
        // Zero gives back the size the scene was made with.
        private void SizeSunShadow(int size)
        {
            if(sun==null)
            {
                foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(light.type==LightType.Directional&&light.TryGetComponent(out sun))break;
                if(sun==null)return;
                sunOwnSize=sun.shadowResolution.useOverride;sunLevel=sun.shadowResolution.level;sunSize=sun.shadowResolution.@override;
            }
            sun.SetShadowResolutionOverride(size>0||sunOwnSize);
            if(size>0)sun.SetShadowResolution(size);
            else if(sunOwnSize)sun.SetShadowResolution(sunSize);
            else sun.SetShadowResolutionLevel(sunLevel);
        }
    }
}
