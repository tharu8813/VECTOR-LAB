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
        private static readonly int[] AroundIds={Shader.PropertyToID("_VectorAround"),Shader.PropertyToID("_VectorAroundB")},AtIds={Shader.PropertyToID("_VectorAroundAt"),Shader.PropertyToID("_VectorAroundBAt")};
        private static readonly int ShareId=Shader.PropertyToID("_VectorAroundShare");
        // Two pictures that take turns: while one is seen, the other is taken from the new place, and then it fades in.
        // One alone jumped with every step, and glass saw its sides from different places while it was being taken.
        private sealed class Picture{public GameObject Item;public HDAdditionalReflectionData Data;public Vector3 At;}
        private Picture[] pictures;
        private DetailLevel level;
        private float since,mix,fade=.3f;
        // Which is seen; the first is mixed over the second.
        private int waiting,seen,live=1;
        private bool taking;
        private static readonly Vector3 Nowhere=new Vector3(1e5f,0,1e5f);
        public void Set(DetailLevel to)
        {
            if(to==level&&(pictures!=null)==(to!=DetailLevel.Off))return;
            level=to;
            if(to==DetailLevel.Off){Release();return;}
            if(pictures==null)
            {
                pictures=new Picture[2];
                // Waking up carries over settings of old versions and would undo these: so before them.
                for(int i=0;i<2;i++){var made=new GameObject("Surroundings "+i);made.AddComponent<ReflectionProbe>();pictures[i]=new Picture{Item=made,Data=made.AddComponent<HDAdditionalReflectionData>(),At=Nowhere};}
            }
            // The smaller one is asked first, and leaves its rest to the other.
            Prepare(pictures[0],to,Reach);Prepare(pictures[1],to,Reach*1.12f);
            waiting=seen=0;live=1;mix=1;since=99;taking=false;Weigh();
        }
        private static void Prepare(Picture picture,DetailLevel to,float reach)
        {
            var item=picture.Item;var data=picture.Data;item.SetActive(false);
            data.mode=ProbeSettings.Mode.Realtime;data.realtimeMode=ProbeSettings.RealtimeMode.OnDemand;data.timeSlicing=true;
            data.influenceVolume.shape=InfluenceShape.Sphere;data.influenceVolume.sphereRadius=reach;data.influenceVolume.sphereBlendDistance=reach*.5f;
            data.settingsRaw.proxySettings.useInfluenceVolumeAsProxyVolume=true;data.multiplier=1;data.weight=1;
            ref var settings=ref data.settingsRaw;
            settings.cubeResolution.useOverride=true;settings.cubeResolution.@override=to==DetailLevel.High?CubeReflectionResolution.CubeReflectionResolution512:to==DetailLevel.Medium?CubeReflectionResolution.CubeReflectionResolution256:CubeReflectionResolution.CubeReflectionResolution128;
            settings.cameraSettings.culling.cullingMask=~(1<<CarLayer|1<<MirrorLayer|1<<5);settings.cameraSettings.frustum.farClipPlaneRaw=to==DetailLevel.High?900:450;settings.cameraSettings.frustum.nearClipPlaneRaw=.25f;
            settings.cameraSettings.customRenderingSettings=true;
            void Feature(ref ProbeSettings s,FrameSettingsField field,bool on)
            {s.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;s.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(field,on);}
            // Small and blurred in most places: no fine work. The shadow of the sun comes with the higher levels.
            foreach(var field in new[]{FrameSettingsField.SSAO,FrameSettingsField.SSR,FrameSettingsField.SSGI,FrameSettingsField.ContactShadows,FrameSettingsField.Volumetrics,FrameSettingsField.VolumetricClouds,FrameSettingsField.MotionVectors,
                FrameSettingsField.RayTracing,FrameSettingsField.Refraction,FrameSettingsField.Distortion,FrameSettingsField.Decals})Feature(ref settings,field,false);
            Feature(ref settings,FrameSettingsField.ShadowMaps,to!=DetailLevel.Low);
            item.SetActive(true);picture.At=Nowhere;
        }
        // Once a frame: at is the middle of the car, or the head of somebody on foot.
        public void Follow(Vector3 at,float dt)
        {
            if(pictures==null)return;
            since+=dt;var place=at+Vector3.up*Height;float target=live;
            if(mix!=target){mix=seen<2?target:Mathf.MoveTowards(mix,target,dt/fade);}
            else if(waiting>0)waiting--;
            // Six frames for the sides and some to blur it; then it is ready to be seen.
            else if(taking){taking=false;live=1-live;seen++;}
            else
            {
                float moved=(place-pictures[live].At).magnitude;
                if(moved>.6f||since>.5f)
                {
                    // Slowly when somebody walks, quickly when the street flies past.
                    fade=Mathf.Lerp(.35f,.10f,moved/Mathf.Max(since,.02f)/12)*Mathf.Max(.001f,HdrpDaytimeRenderer.Knob("fade",1));
                    var next=pictures[1-live];next.At=place;next.Item.transform.position=place;next.Data.RequestRenderNextUpdate();since=0;waiting=8;taking=true;
                }
            }
            Weigh();
        }
        private void Weigh()
        {
            // The lower one comes in full before the upper one leaves, so that the sky never shines through.
            float lower=Mathf.Clamp01(mix/.3f),upper=1-Mathf.Clamp01((mix-.3f)/.7f);
            pictures[0].Data.weight=Mathf.Max(.001f,upper);pictures[1].Data.weight=Mathf.Max(.001f,lower);
            for(int i=0;i<2;i++)
            {
                var texture=pictures[i].Data.realtimeTexture;bool ready=texture!=null&&(seen>1||seen==1&&i==live);
                if(ready)Shader.SetGlobalTexture(AroundIds[i],texture);
                var at=pictures[i].At;Shader.SetGlobalVector(AtIds[i],new Vector4(at.x,at.y,at.z,ready?Reach:0));
            }
            Shader.SetGlobalFloat(ShareId,mix);
        }
        public void Release()
        {
            if(pictures!=null)foreach(var picture in pictures)if(picture.Item!=null)Object.Destroy(picture.Item);
            pictures=null;foreach(int id in AtIds)Shader.SetGlobalVector(id,Vector4.zero);
        }
    }
}
