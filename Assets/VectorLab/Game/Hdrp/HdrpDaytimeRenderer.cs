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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {if(RenderMaterials.IsHdrp)RefinedSkinPreview.DaytimeRenderer=new HdrpDaytimeRenderer();}

        public void Apply(SpatialDaytime.Time time)
        {
            if(sun==null)
            {
                foreach(var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(light.type==LightType.Directional){sun=light;break;}
                if(sun==null)return;
                dayRotation=sun.transform.rotation;dayIntensity=sun.intensity;dayColor=sun.color;
            }
            if(time==SpatialDaytime.Time.Day)
            {
                sun.transform.rotation=dayRotation;sun.intensity=dayIntensity;sun.color=dayColor;
                if(volume!=null)volume.weight=0;
                return;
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
            exposure.fixedExposure.Override(look.Exposure);volume.weight=1;
        }
        public Light CreateHeadlight(Transform parent,string name,bool far)
        {
            var light=new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent,false);
            light.type=LightType.Spot;light.gameObject.AddComponent<HDAdditionalLightData>();
            light.lightUnit=LightUnit.Candela;light.intensity=far?40000:800;
            light.spotAngle=far?22:80;light.innerSpotAngle=far?2:20;light.range=far?150:30;
            light.color=new Color(1,.95f,.86f);light.shadows=LightShadows.None;
            return light;
        }
        public void Release()
        {
            if(sun!=null)Apply(SpatialDaytime.Time.Day);
            if(volume!=null)Object.Destroy(volume.gameObject);
            if(profile!=null)Object.Destroy(profile);
            volume=null;profile=null;exposure=null;sun=null;
        }
    }
}
