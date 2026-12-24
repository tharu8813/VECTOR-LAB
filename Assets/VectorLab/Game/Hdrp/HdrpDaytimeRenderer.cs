using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using VectorLab.Research;

namespace VectorLab.Game
{
    public sealed class HdrpDaytimeRenderer:IDaytimeRenderer
    {
        private Light sun;
        private Quaternion dayRotation;
        private float dayIntensity;
        private Color dayColor;
        private Volume volume;
        private VolumeProfile profile;
        private Exposure exposure;
        private Volume cloudVolume;
        private VolumeProfile cloudProfile;
        private CloudLayer clouds;
        private Texture2D cloudMap;
        // Size of the picture made by tools/CloudMap/clouds.cjs, one byte per pixel.
        private const int CloudWidth=2048,CloudHeight=512;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {if(RenderMaterials.IsHdrp)RefinedSkinPreview.DaytimeRenderer=new HdrpDaytimeRenderer();}

        private bool rain;
        private Volume rainVolume;
        private VolumeProfile rainProfile;
        private Exposure rainExposure;
        private CloudLayer rainClouds;
        private Texture2D rainMap;
        public void Weather(bool on)
        {
            rain=on;if(rainVolume!=null)rainVolume.weight=on?1:0;
        }
        // A closed grey sky takes most of the sun; what is left comes from everywhere.
        private void Overcast(SpatialDaytime.Time time)
        {
            if(!rain)return;
            if(rainVolume==null)
            {
                rainProfile=ScriptableObject.CreateInstance<VolumeProfile>();rainExposure=rainProfile.Add<Exposure>();rainExposure.mode.Override(ExposureMode.Fixed);
                var picture=Resources.Load<TextAsset>("VectorLabClouds");
                if(picture!=null)
                {
                    var bytes=picture.bytes;for(int i=0;i<bytes.Length;i++)bytes[i]=(byte)(178+bytes[i]*.30f);
                    rainMap=new Texture2D(CloudWidth,CloudHeight,TextureFormat.R8,false,true){name="Rain clouds",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                    rainMap.LoadRawTextureData(bytes);rainMap.Apply(false,true);Resources.UnloadAsset(picture);
                    rainProfile.Add<VisualEnvironment>().cloudType.Override((int)CloudType.CloudLayer);rainClouds=rainProfile.Add<CloudLayer>();rainClouds.opacity.Override(1);
                    var layer=rainClouds.layerA;layer.cloudMap.Override(rainMap);layer.opacityR.Override(1);layer.opacityG.Override(0);layer.opacityB.Override(0);layer.opacityA.Override(0);
                    layer.altitude.Override(1400);layer.lighting.Override(true);layer.thickness.Override(.7f);layer.distortionMode.Override(CloudDistortionMode.Procedural);
                    layer.scrollSpeed.Override(new WindParameter.WindParamaterValue{mode=WindParameter.WindOverrideMode.Custom,customValue=90,multiplyValue=1});
                }
                var mist=rainProfile.Add<Fog>();mist.enabled.Override(true);mist.colorMode.Override(FogColorMode.SkyColor);mist.meanFreePath.Override(420);
                mist.baseHeight.Override(0);mist.maximumHeight.Override(400);mist.maxFogDistance.Override(6000);mist.enableVolumetricFog.Override(false);
                var grade=rainProfile.Add<ColorAdjustments>();grade.saturation.Override(-22);grade.contrast.Override(4);
                rainProfile.Add<WhiteBalance>().temperature.Override(-14);
                rainVolume=new GameObject("Rain").AddComponent<Volume>();rainVolume.isGlobal=true;rainVolume.priority=25;rainVolume.sharedProfile=rainProfile;
            }
            rainVolume.weight=1;
            bool night=time==SpatialDaytime.Time.Night;
            if(sun.TryGetComponent<HDAdditionalLightData>(out var veiled))veiled.shadowDimmer=.55f;
            sun.intensity*=night?.45f:.22f;sun.color=Color.Lerp(sun.color,new Color(.86f,.92f,1),.6f);
            rainExposure.fixedExposure.Override(night?.45f:SpatialDaytime.For(time).Exposure-(time==SpatialDaytime.Time.Day?3.5f:2.9f));
        }
        public void Apply(SpatialDaytime.Time time)
        {
            if(sun==null)
            {
                foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(light.type==LightType.Directional){sun=light;break;}
                if(sun==null)return;
                // Short shadows under small things that the shadow map misses.
                if(sun.TryGetComponent<HDAdditionalLightData>(out var data)){data.useContactShadow.useOverride=true;data.useContactShadow.@override=true;}
                dayRotation=sun.transform.rotation;dayIntensity=sun.intensity;dayColor=sun.color;
            }
            if(!rain&&sun.TryGetComponent<HDAdditionalLightData>(out var clear))clear.shadowDimmer=1;
            ShowClouds(time);
            if(time==SpatialDaytime.Time.Day)
            {
                sun.transform.rotation=dayRotation;sun.intensity=dayIntensity;sun.color=dayColor;
                if(volume!=null)volume.weight=0;
                Overcast(time);return;
            }
            if(volume==null)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();
                exposure=profile.Add<Exposure>();
                exposure.mode.Override(ExposureMode.Fixed);
                volume=new GameObject("Time of day").AddComponent<Volume>();
                volume.isGlobal=true;volume.priority=10;volume.sharedProfile=profile;
            }
            var look=SpatialDaytime.For(time);
            sun.transform.rotation=Quaternion.Euler(look.Elevation,look.Azimuth,0);
            sun.intensity=look.Lux;sun.color=look.Tint;
            exposure.fixedExposure.Override(look.Exposure);volume.weight=1;Overcast(time);
        }
        // Drifting clouds painted on the sky, lit by the sun or moon.
        private void ShowClouds(SpatialDaytime.Time time)
        {
            if(cloudVolume==null)
            {
                var picture=Resources.Load<TextAsset>("VectorLabClouds");
                if(picture==null)return;
                cloudMap=new Texture2D(CloudWidth,CloudHeight,TextureFormat.R8,false,true){name="Clouds",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                cloudMap.LoadRawTextureData(picture.bytes);cloudMap.Apply(false,true);Resources.UnloadAsset(picture);
                cloudProfile=ScriptableObject.CreateInstance<VolumeProfile>();
                cloudProfile.Add<VisualEnvironment>().cloudType.Override((int)CloudType.CloudLayer);
                clouds=cloudProfile.Add<CloudLayer>();
                clouds.opacity.Override(1);
                var layer=clouds.layerA;
                layer.cloudMap.Override(cloudMap);
                layer.opacityR.Override(.9f);layer.opacityG.Override(0);layer.opacityB.Override(0);layer.opacityA.Override(0);
                layer.altitude.Override(2500);layer.lighting.Override(true);layer.thickness.Override(.45f);
                layer.distortionMode.Override(CloudDistortionMode.Procedural);
                layer.scrollSpeed.Override(new WindParameter.WindParamaterValue{mode=WindParameter.WindOverrideMode.Custom,customValue=45,multiplyValue=1});
                // Haze over the far hills, deeper corners and a little more contrast.
                var haze=cloudProfile.Add<Fog>();
                haze.enabled.Override(true);haze.colorMode.Override(FogColorMode.SkyColor);haze.meanFreePath.Override(3200);
                haze.baseHeight.Override(0);haze.maximumHeight.Override(320);haze.maxFogDistance.Override(8000);haze.enableVolumetricFog.Override(false);
                cloudProfile.Add<ScreenSpaceAmbientOcclusion>().intensity.Override(1.1f);
                var grade=cloudProfile.Add<ColorAdjustments>();grade.contrast.Override(6);grade.saturation.Override(4);
                cloudVolume=new GameObject("Clouds").AddComponent<Volume>();
                cloudVolume.isGlobal=true;cloudVolume.priority=9;cloudVolume.sharedProfile=cloudProfile;
            }
            clouds.layerA.rotation.Override(time==SpatialDaytime.Time.Evening?140:time==SpatialDaytime.Time.Night?250:40);
        }
        private IndirectLightingController bounce;
        public void Streets(bool town)
        {
            if(cloudProfile==null)return;
            if(bounce==null){bounce=cloudProfile.Add<IndirectLightingController>();}
            bounce.indirectDiffuseLightingMultiplier.Override(town?1.7f:1);
        }
        public Light CreateTailLight(Transform parent)=>
            Lamp(parent,"Tail light",LightType.Spot,new Color(1,.08f,.05f),0,165,8);
        public void SetTailLight(Light light,float strength)=>light.intensity=45*strength;
        public Light CreateFloodLight(Transform parent,Vector3 position,Vector3 direction)
        {
            var light=Lamp(parent,"Flood light",LightType.Spot,new Color(1,.84f,.6f),12000,130,60);
            light.transform.localPosition=position;light.transform.localRotation=Quaternion.LookRotation(direction,Vector3.up);
            return light;
        }
        public Light CreateMarkerLight(Transform parent,Vector3 position,Color color)
        {
            var light=Lamp(parent,"Marker light",LightType.Point,color,14,0,7);
            light.transform.localPosition=position;return light;
        }
        private static Light Lamp(Transform parent,string name,LightType type,Color color,float candela,float angle,float range)
        {
            var light=new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent,false);light.type=type;
            var data=light.gameObject.AddComponent<HDAdditionalLightData>();
            // No mist around the many small lamps.
            data.affectsVolumetric=false;
            light.lightUnit=LightUnit.Candela;light.intensity=candela;light.color=color;light.range=range;light.shadows=LightShadows.None;
            if(type==LightType.Spot){light.spotAngle=angle;light.innerSpotAngle=angle*.25f;}
            return light;
        }
        public Light CreateHeadlight(Transform parent,string name,bool far)
        {
            var light=new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent,false);
            light.type=LightType.Spot;var data=light.gameObject.AddComponent<HDAdditionalLightData>();
            light.lightUnit=LightUnit.Candela;light.intensity=far?60000:3500;
            light.spotAngle=far?26:85;light.innerSpotAngle=far?2:15;light.range=far?180:45;
            light.color=new Color(1,.95f,.86f);light.shadows=LightShadows.None;
            if(far)
            {
                // The near plane leaves out the car's own nose.
                data.SetShadowResolutionOverride(true);data.SetShadowResolution(512);data.shadowNearPlane=.7f;data.EnableShadows(true);
            }
            return light;
        }
        // Low beams end about 60 m ahead, high beams far down the road.
        public void SetBeam(Light far,bool high){far.intensity=high?85000:34000;far.range=high?260:130;}
        public void Release()
        {
            rain=false;if(sun!=null)Apply(SpatialDaytime.Time.Day);
            if(rainVolume!=null)Object.Destroy(rainVolume.gameObject);if(rainProfile!=null)Object.Destroy(rainProfile);if(rainMap!=null)Object.Destroy(rainMap);
            rainVolume=null;rainProfile=null;rainClouds=null;rainMap=null;rainExposure=null;
            if(volume!=null)Object.Destroy(volume.gameObject);
            if(profile!=null)Object.Destroy(profile);
            if(cloudVolume!=null)Object.Destroy(cloudVolume.gameObject);
            if(cloudProfile!=null)Object.Destroy(cloudProfile);
            if(cloudMap!=null)Object.Destroy(cloudMap);
            volume=cloudVolume=null;profile=cloudProfile=null;exposure=null;clouds=null;sun=null;
        }
    }
}
