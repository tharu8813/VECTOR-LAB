using System.IO;
using UnityEngine;

namespace VectorLab.Research
{
    // Hydrants, bins, switch boxes, planters and covers, made by tools/StreetImport
    // from Poly Haven models (CC0). They stand on zero and face +Z.
    public static class StreetThings
    {
        public const string Path="Assets/VectorLab/Game/City/Resources/Street/Street.bytes";
        private static TownFleet all;
        // Load Unity assets on the main thread before dispatching mesh generation.
        public static void Preload()
        {
            if(all==null)
            {
#if UNITY_5_3_OR_NEWER
                var file=Resources.Load<TextAsset>("Street/Street");if(file==null)throw new FileNotFoundException("Street furniture is missing");all=TownFleet.Parse(file.bytes);Resources.UnloadAsset(file);
#else
                all=TownFleet.Parse(File.ReadAllBytes(Path));
#endif
            }
        }
        public static TownCar Of(string name)
        {
            Preload();
            var found=all.Find(name);if(found==null)throw new InvalidDataException("No such thing: "+name);return found.Body;
        }
        public static void Draw(MapBuilder on,string name,Vector3 at,Vector3 way)
        {var shape=Of(name);on.Thing(shape.Vertices,shape.Normals,shape.U,shape.V,shape.Indices[(int)TownCar.Look.Dark],at,way);}
    }
}
