#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace VectorLab.Research
{
    // Light of each time of day. Day is the scene's own light, untouched.
    public static class SpatialDaytime
    {
        public enum Time { Day, Evening, Night }
        public readonly struct Look
        {
            // Sun or moon above the horizon and its compass direction, degrees.
            public readonly float Elevation,Azimuth,Lux,Exposure;
            public readonly Color Tint;
            public readonly bool Headlights;
            public Look(float elevation,float azimuth,float lux,float exposure,Color tint,bool headlights)
            {Elevation=elevation;Azimuth=azimuth;Lux=lux;Exposure=exposure;Tint=tint;Headlights=headlights;}
        }
        public static Time Next(Time time)=>(Time)(((int)time+1)%3);
        // The moon is far brighter than a real one, so the road
        // beyond the headlights stays readable.
        public static Look For(Time time)=>time==Time.Night?new Look(38,325,7,1.4f,new Color(.72f,.82f,1),true):
            time==Time.Evening?new Look(7,325,60000,11.5f,Color.white,true):new Look(45,325,100000,13.5f,Color.white,false);
    }
    // Implemented for HDRP outside this assembly, which has no pipeline types.
    public interface IDaytimeRenderer
    {
        // Day gives the scene its original light back.
        void Apply(SpatialDaytime.Time time);
        // Clouds, fog and dull light of a rainy day.
        void Weather(bool rain);
        // Streets between houses get back the light that their walls throw around.
        void Streets(bool town);
        // Far is the narrow long beam, otherwise the wide light near the car.
        Light CreateHeadlight(Transform parent,string name,bool far);
        void SetBeam(Light far,bool high);
        // Red light on the road behind the car; strength 0 to 1.
        Light CreateTailLight(Transform parent);
        void SetTailLight(Light light,float strength);
        // Lamps of a map, lit after sunset.
        Light CreateFloodLight(Transform parent,Vector3 position,Vector3 direction);
        Light CreateMarkerLight(Transform parent,Vector3 position,Color color);
        void Release();
    }
}
#endif
