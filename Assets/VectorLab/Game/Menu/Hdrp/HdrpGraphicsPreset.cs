using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab.Game
{
    // High is the scene as it is. The others switch off costly camera
    // features and draw shadows less far.
    public sealed class HdrpGraphicsPreset:IGraphicsPresetRenderer
    {
        private Volume volume;
        private VolumeProfile profile;
        private HDShadowSettings shadows;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install(){if(RenderMaterials.IsHdrp)RefinedSkinPreview.GraphicsRenderer=new HdrpGraphicsPreset();}

        public void Apply(GraphicsPreset preset,Camera camera)
        {
            if(camera==null)return;
            if(!camera.TryGetComponent<HDAdditionalCameraData>(out var data))data=camera.gameObject.AddComponent<HDAdditionalCameraData>();
            // Not the temporal kind: the bending of the body has no motion vectors, so it would smear.
            data.antialiasing=preset==GraphicsPreset.Low?HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing:HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.SMAAQuality=HDAdditionalCameraData.SMAAQualityLevel.High;
            if(preset==GraphicsPreset.High&&volume==null)return;
            data.customRenderingSettings=preset!=GraphicsPreset.High;
            void Off(FrameSettingsField field,bool off)
            {
                data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=off;
                data.renderingPathCustomFrameSettings.SetEnabled(field,!off);
            }
            bool low=preset==GraphicsPreset.Low,reduced=preset!=GraphicsPreset.High;
            Off(FrameSettingsField.Volumetrics,reduced);Off(FrameSettingsField.ContactShadows,reduced);Off(FrameSettingsField.MotionBlur,reduced);
            Off(FrameSettingsField.SSAO,low);Off(FrameSettingsField.Bloom,low);
            if(volume==null)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();shadows=profile.Add<HDShadowSettings>();
                volume=new GameObject("Graphics preset").AddComponent<Volume>();
                volume.isGlobal=true;volume.priority=20;volume.sharedProfile=profile;
            }
            shadows.maxShadowDistance.Override(low?40:80);
            shadows.cascadeShadowSplitCount.Override(low?1:2);
            volume.weight=reduced?1:0;
        }
    }
}
