using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Game.Menu;
using VectorLab.Research;

namespace VectorLab.Game
{
    // What stands around the car, for paint, chrome and glass to mirror: a picture to all six sides
    // that follows it, one side each frame. Further away the sky is mirrored alone, as before.
    // Whoever stands or walks looks at reflections closely: there one picture is kept up to date without a pause.
    public sealed class HdrpSurroundings
    {
        // The player's car stays out of the picture that it mirrors; the mirrors' own glass too.
        public const int CarLayer=CarView.Layer,MirrorLayer=CarView.MirrorLayer;
        // Of the volume with the settings for these small pictures alone.
        public const int SmallLayer=28;
        public const float Reach=70,Height=1.5f;
        private static readonly int[] AroundIds={Shader.PropertyToID("_VectorAround"),Shader.PropertyToID("_VectorAroundB")},AtIds={Shader.PropertyToID("_VectorAroundAt"),Shader.PropertyToID("_VectorAroundBAt")};
        private static readonly int ShareId=Shader.PropertyToID("_VectorAroundShare");
        private static readonly int GlassReflectionStepsId=Shader.PropertyToID("_VectorGlassReflectionSteps");
        private static readonly int[] NewIds={Shader.PropertyToID("_VectorAroundNew"),Shader.PropertyToID("_VectorAroundBNew")};
        // Six sides, one a frame, and one frame to blur it all for paint.
        private const int Sides=6,Steps=7;
        // Metres a second up to which one picture will do: its sides are then seen from nearly the same place.
        private const float Walking=4;
        // Two pictures that take turns: while one is seen, the other is taken from the new place, and then it fades in.
        // One alone jumped with every step, and glass saw its sides from different places while it was being taken.
        private sealed class Picture{public GameObject Item;public HDAdditionalReflectionData Data;public Vector3 At,Next;public int Done;}
        private Picture[] pictures;
        private DetailLevel level;
        private float since,mix,fade=.3f;
        // Which is seen; the first is mixed over the second.
        private int waiting,seen,live=1;
        private bool taking;
        // Which side of the one picture is next, when the last round began, and how fast the place moves.
        private int step;
        private float round,speed;
        private Vector3 last=Nowhere;
        private static readonly Vector3 Nowhere=new Vector3(1e5f,0,1e5f);
        // One side is a few hundred points wide: what is a few points high in it need not be drawn as finely as in the large picture.
        private static float Fineness=>HdrpDaytimeRenderer.Knob("aroundlod",.5f);
        private static float Far(DetailLevel to)=>to==DetailLevel.High?900:HdrpDaytimeRenderer.Knob("aroundfar",450);
        private Vector2 asked;
        public void Set(DetailLevel to)
        {
            Shader.SetGlobalInt(GlassReflectionStepsId,to==DetailLevel.High?32:to==DetailLevel.Medium?20:to==DetailLevel.Low?12:0);
            bool alive=pictures!=null&&pictures[0]?.Item!=null&&pictures[1]?.Item!=null;
            var tried=new Vector2(Fineness,Far(to));if(to==level&&tried==asked&&alive==(to!=DetailLevel.Off))return;
            level=to;asked=tried;
            if(to==DetailLevel.Off){Release();return;}
            if(!alive)
            {
                Release();
                pictures=new Picture[2];
                // Waking up carries over settings of old versions and would undo these: so before them.
                for(int i=0;i<2;i++){var made=new GameObject("Surroundings "+i);made.AddComponent<ReflectionProbe>();pictures[i]=new Picture{Item=made,Data=made.AddComponent<HDAdditionalReflectionData>(),At=Nowhere};}
            }
            // The smaller one is asked first, and leaves its rest to the other.
            Prepare(pictures[0],to,Reach);Prepare(pictures[1],to,Reach*1.12f);
            waiting=seen=0;live=1;mix=1;since=99;taking=false;step=0;round=speed=0;last=Nowhere;Weigh();
        }
        private static void Prepare(Picture picture,DetailLevel to,float reach)
        {
            var item=picture.Item;var data=picture.Data;item.SetActive(false);
            data.mode=ProbeSettings.Mode.Realtime;data.realtimeMode=ProbeSettings.RealtimeMode.OnDemand;data.timeSlicing=true;
            data.influenceVolume.shape=InfluenceShape.Sphere;data.influenceVolume.sphereRadius=reach;data.influenceVolume.sphereBlendDistance=reach*.5f;
            data.settingsRaw.proxySettings.useInfluenceVolumeAsProxyVolume=true;data.multiplier=1;data.weight=1;
            ref var settings=ref data.settingsRaw;
            settings.cubeResolution.useOverride=true;settings.cubeResolution.@override=to==DetailLevel.High?CubeReflectionResolution.CubeReflectionResolution512:to==DetailLevel.Medium?CubeReflectionResolution.CubeReflectionResolution256:CubeReflectionResolution.CubeReflectionResolution128;
            settings.cameraSettings.culling.cullingMask=~(1<<CarLayer|1<<MirrorLayer|1<<5);settings.cameraSettings.frustum.farClipPlaneRaw=Far(to);settings.cameraSettings.frustum.nearClipPlaneRaw=.25f;
            settings.cameraSettings.customRenderingSettings=true;settings.cameraSettings.volumes.layerMask=1|1<<SmallLayer;
            void Feature(ref ProbeSettings s,FrameSettingsField field,bool on)
            {s.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;s.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(field,on);}
            // Small and blurred in most places: no fine work. The shadow of the sun comes with the higher levels.
            foreach(var field in new[]{FrameSettingsField.SSAO,FrameSettingsField.SSR,FrameSettingsField.SSGI,FrameSettingsField.ContactShadows,FrameSettingsField.Volumetrics,FrameSettingsField.VolumetricClouds,FrameSettingsField.MotionVectors,
                FrameSettingsField.RayTracing,FrameSettingsField.Refraction,FrameSettingsField.Distortion,FrameSettingsField.Decals})Feature(ref settings,field,false);
            settings.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.LODBiasMode]=true;settings.cameraSettings.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.LODBias]=true;
            settings.cameraSettings.renderingPathCustomFrameSettings.lodBiasMode=LODBiasMode.ScaleQualitySettings;settings.cameraSettings.renderingPathCustomFrameSettings.lodBias=Fineness;
            Feature(ref settings,FrameSettingsField.ShadowMaps,to!=DetailLevel.Low);
            item.SetActive(true);picture.At=picture.Next=Nowhere;picture.Done=0;
        }
        private void Capture(Picture picture,float pressure)
        {
            // Set one range for all six faces, never change it partway through a cube.
            ref var settings=ref picture.Data.settingsRaw;
            settings.cameraSettings.frustum.farClipPlaneRaw=Mathf.Lerp(asked.y,Mathf.Min(asked.y,160),pressure);
            // The secondary cube has its own shadow pass, separate from the main camera.
            settings.cameraSettings.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.ShadowMaps,
                level!=DetailLevel.Low && pressure<.65f);
            picture.Data.RequestRenderNextUpdate();
        }
        // Once a frame: at is the middle of the car, or the head of somebody on foot.
        public void Follow(Vector3 at,float dt,float pressure=0)
        {
            if(pictures==null||pictures[0]?.Item==null||pictures[1]?.Item==null)return;
            since+=dt;round+=dt;var place=at+Vector3.up*Height;float target=live;
            float went=(place-last).magnitude;last=place;if(dt>0)speed=went>5?99:Mathf.Lerp(speed,Mathf.Min(99,went/dt),1-Mathf.Exp(-dt*8));
            if(step>0){Refresh();Weigh();return;}
            if(mix!=target){mix=seen<2?target:Mathf.MoveTowards(mix,target,dt/fade);}
            else if(waiting>0)waiting--;
            // Six frames for the sides and some to blur it; then it is ready to be seen.
            else if(taking){taking=false;live=1-live;seen++;}
            else
            {
                float moved=(place-pictures[live].At).magnitude;
                if(seen>1&&speed<Walking&&moved<1.5f)
                {
                    // About fifteen rounds a second are plenty; a faster game rests between them.
                    if(round>=Mathf.Lerp(Pause,.75f,pressure)){round=0;since=0;var now=pictures[live];now.Next=place;now.Item.transform.position=place;Capture(now,pressure);Refresh();}
                    Weigh();return;
                }
                if(moved>Mathf.Lerp(.6f,5f,pressure)||since>.5f)
                {
                    // Slowly when somebody walks, quickly when the street flies past.
                    fade=Mathf.Lerp(.16f,.06f,moved/Mathf.Max(since,.02f)/12)*Mathf.Max(.001f,HdrpDaytimeRenderer.Knob("fade",1));
                    var next=pictures[1-live];next.At=next.Next=place;next.Done=0;next.Item.transform.position=place;Capture(next,pressure);since=0;waiting=Steps;taking=true;
                }
            }
            Weigh();
        }
        private float Pause=>level==DetailLevel.High?.055f:level==DetailLevel.Medium?.066f:.1f;
        // One more side of the picture is new. Glass is told which, for each was seen from where the place was then.
        private void Refresh()
        {
            var now=pictures[live];step++;now.Done=Mathf.Min(step,Sides);
            if(step<Steps)return;
            step=0;now.At=now.Next;now.Done=0;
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
                at=pictures[i].Next;Shader.SetGlobalVector(NewIds[i],new Vector4(at.x,at.y,at.z,pictures[i].Done));
            }
            Shader.SetGlobalFloat(ShareId,mix);
        }
        public void Release()
        {
            if(pictures!=null)foreach(var picture in pictures)if(picture.Item!=null)Object.Destroy(picture.Item);
            pictures=null;Shader.SetGlobalInt(GlassReflectionStepsId,0);foreach(int id in AtIds)Shader.SetGlobalVector(id,Vector4.zero);
        }
    }
}
