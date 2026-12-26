#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace VectorLab.Research
{
    // The named times of day. SpatialSkyClock has the light of every hour between them.
    public static class SpatialDaytime
    {
        public enum Time { Day, Evening, Night }
        public static Time Next(Time time)=>(Time)(((int)time+1)%3);
        public static Time At(double hour)=>(Time)SpatialSkyClock.Named(hour);
        public static double Hour(Time time)=>SpatialSkyClock.HourOf((int)time);

        // Brightness of a white surface on the screen, for things drawn without the pipeline's light.
        public static Color White(in SpatialSkyClock.Look look,float cover)
        {
            var white=look.Mix(new Vector3(1.35f,1.36f,1.38f),new Vector3(.75f,.62f,.52f),new Vector3(.17f,.20f,.25f))*Mathf.Lerp(1,look.Mix(.85f,.85f,2.1f),cover);
            return new Color(white.x,white.y,white.z);
        }
    }
    // Implemented for HDRP outside this assembly, which has no pipeline types.
    public interface IDaytimeRenderer
    {
        // The light of one moment. Cover closes the sky with rain clouds, 0 to 1.
        void Show(in SpatialSkyClock.Look look,float cover);
        // Streets between houses get back the light that their walls throw around.
        void Streets(bool town);
        // Mask of a wetting road between dry (0) and the given picture (1); null while there is no water.
        Texture WetMask(Texture soaked,float film,float puddles,float dry);
        // Steps by which the eye has closed (more) or opened (less) against the exposure of the hour.
        void Eyes(float stops);
        // Far is the narrow long beam, otherwise the wide light near the car.
        Light CreateHeadlight(Transform parent,string name,bool far);
        void SetBeam(Light far,bool high);
        // Red light on the road behind the car; strength 0 to 1.
        Light CreateTailLight(Transform parent);
        void SetTailLight(Light light,float strength);
        // Lamps of a map, lit after sunset. Of those that throw shadows only the nearest do.
        Light CreateFloodLight(Transform parent,Vector3 position,Vector3 direction,bool shadows=false);
        // For comparing pictures: off, no lamp throws a shadow.
        void LampsShade(bool on);
        Light CreateMarkerLight(Transform parent,Vector3 position,Color color);
        void Release();
    }
}
#endif
