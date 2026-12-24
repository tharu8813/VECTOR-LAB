#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The umbrellas as they are drawn; whoever makes one keeps its meshes and materials.
    internal sealed class UmbrellaView
    {
        private static readonly Color[] Colours={new Color(.05f,.05f,.055f),new Color(.07f,.10f,.20f),new Color(.45f,.06f,.07f),new Color(.80f,.80f,.78f),new Color(.09f,.24f,.19f),new Color(.72f,.55f,.18f)};
        private readonly Mesh canopy,stick;
        private readonly Material frame;
        private readonly Material[] cloths=new Material[CityUmbrellas.Kinds];
        private readonly Func<string,Color,Material> make;
        private readonly List<Material> materials;
        public UmbrellaView(Func<string,Color,Material> make,List<Mesh> meshes,List<Material> materials)
        {
            this.make=make;this.materials=materials;
            Mesh Of(string name,SpatialDrivingRoadPreset.SurfaceMesh s){var m=new Mesh{name=name,vertices=s.Vertices,normals=s.Normals,triangles=s.High};m.RecalculateBounds();meshes.Add(m);return m;}
            canopy=Of("Umbrella",CityUmbrellas.Canopy());stick=Of("Umbrella frame",CityUmbrellas.Frame());frame=Look("Umbrella frame",new Color(.12f,.12f,.125f),.5f,.6f);
        }
        private Material Look(string name,Color color,float metallic,float smooth)
        {
            var m=make(name,color);materials.Add(m);if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);
            foreach(string s in new[]{"_Smoothness","_Glossiness"})if(m.HasProperty(s))m.SetFloat(s,smooth);return m;
        }
        public Transform New(int kind,Transform parent)
        {
            if(cloths[kind]==null)cloths[kind]=Look("Umbrella cloth "+kind,Colours[kind],0,.42f);
            var item=new GameObject("Umbrella").transform;item.SetParent(parent,false);
            foreach(var (mesh,look) in new[]{(canopy,cloths[kind]),(stick,frame)})
            {var part=new GameObject(mesh.name);part.transform.SetParent(item,false);part.AddComponent<MeshFilter>().sharedMesh=mesh;part.AddComponent<MeshRenderer>().sharedMaterial=look;}
            return item;
        }
        // In the raised hand of somebody, in the frame of the figure.
        public static void Hold(Transform umbrella,TownPeople.Person who,TownPeople.Turn[] turns,Vector3 pelvis)
        {CityUmbrellas.Hold(who,turns,pelvis,out var palm,out var way);umbrella.localPosition=palm;umbrella.localRotation=Quaternion.FromToRotation(Vector3.up,way);}
    }
}
#endif
