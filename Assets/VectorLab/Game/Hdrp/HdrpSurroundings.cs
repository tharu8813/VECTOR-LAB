using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab.Game
{
    // What stands around the car, for paint, chrome and glass to mirror: a picture to all six sides
    // that follows it, one side each frame. Further away the sky is mirrored alone, as before.
    public sealed class HdrpSurroundings
    {
        // The player's car stays out of the picture that it mirrors; the mirrors' own glass too.
        public const int CarLayer=CarView.Layer,MirrorLayer=CarView.MirrorLayer;
        public const float Reach=70,Height=1.5f;
        private static readonly int AroundId=Shader.PropertyToID("_VectorAround"),AtId=Shader.PropertyToID("_VectorAroundAt");
        private GameObject item;
        private ReflectionProbe probe;
        private HDAdditionalReflectionData data;
        private DetailLevel level;
        private Vector3 taken;
        private float since;
        private int waiting,seen;
        public void Set(DetailLevel to)
        {
            if(to==level&&(item!=null)==(to!=DetailLevel.Off))return;
            level=to;
            if(to==DetailLevel.Off){Release();return;}
            if(item==null)
            {
                // Waking up carries over settings of old versions and would undo these: so before them.
                item=new GameObject("Surroundings");probe=item.AddComponent<ReflectionProbe>();data=item.AddComponent<HDAdditionalReflectionData>();
            }
            item.SetActive(false);
            data.mode=ProbeSettings.Mode.Realtime;data.realtimeMode=ProbeSettings.RealtimeMode.OnDemand;data.timeSlicing=true;
            data.influenceVolume.shape=InfluenceShape.Sphere;data.influenceVolume.sphereRadius=Reach;data.influenceVolume.sphereBlendDistance=Reach*.5f;
            data.settingsRaw.proxySettings.useInfluenceVolumeAsProxyVolume=true;data.multiplier=1;data.weight=1;
            ref var settings=ref data.settingsRaw;
            settings.cubeResolution.useOverride=true;settings.cubeResolution.@override=to==DetailLevel.High?CubeReflectionResolution.CubeReflectionResolution512:to==DetailLevel.Medium?CubeReflectionResolution.CubeReflectionResolution256:CubeReflectionResolution.CubeReflectionResolution128;
            settings.cameraSettings.culling.cullingMask=~(1<<CarLayer|1<<MirrorLayer|1<<5);settings.cameraSettings.frustum.farClipPlaneRaw=to==DetailLevel.High?900:450;settings.cameraSettings.frustum.nearClipPlaneRaw=.25f;
            settings.cameraSettings.customRenderingSettings=true;
            void Feature(ref ProbeSettings s,FrameSettingsField field,bool on)
            {s.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;s.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(field,on);}
            // Small and blurred in most places: no fine work. The shadow of the sun comes with the higher levels.
            foreach(var field in new[]{FrameSettingsField.SSAO,FrameSettingsField.SSR,FrameSettingsField.SSGI,FrameSettingsField.ContactShadows,FrameSettingsField.Volumetrics,FrameSettingsField.MotionVectors,
                FrameSettingsField.RayTracing,FrameSettingsField.Refraction,FrameSettingsField.Distortion,FrameSettingsField.Decals})Feature(ref settings,field,false);
            Feature(ref settings,FrameSettingsField.ShadowMaps,to!=DetailLevel.Low);
            item.SetActive(true);waiting=seen=0;since=99;
        }
        // Once a frame: at is the middle of the car, or the eye of somebody on foot.
        public void Follow(Vector3 at,float dt)
        {
            if(item==null)return;
            since+=dt;var place=at+Vector3.up*Height;float moved=(place-taken).sqrMagnitude;
            // Six frames for the sides and some to blur it; nothing new while one is on its way.
            if(waiting>0)waiting--;
            else if(moved>.36f||since>.5f)
            {
                taken=place;since=0;item.transform.position=place;data.RequestRenderNextUpdate();waiting=8;seen++;
            }
            var picture=data.realtimeTexture;bool ready=picture!=null&&seen>1;
            if(ready)Shader.SetGlobalTexture(AroundId,picture);
            Shader.SetGlobalVector(AtId,new Vector4(taken.x,taken.y,taken.z,ready?Reach:0));
        }
        public void Release()
        {
            if(item!=null)Object.Destroy(item);item=null;data=null;probe=null;Shader.SetGlobalVector(AtId,Vector4.zero);
        }
    }
}
