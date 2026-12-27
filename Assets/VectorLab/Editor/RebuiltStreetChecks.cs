using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The street made over with models: every model is there, stands where it belongs, and leaves room to walk.
    public static class RebuiltStreetChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Rebuilt street: "+message);}
        public static void Run()
        {
            var shapes=StreetModels.Parse(File.ReadAllBytes(StreetModels.Path)).Shapes;var before=SpatialCity.Current;
            foreach(var pair in shapes)
            {
                int last=int.MaxValue;
                foreach(var parts in pair.Value)
                {
                    int faces=0;float low=9;foreach(var p in parts){faces+=p.Triangles.Length/3;foreach(var v in p.Vertices){low=Math.Min(low,v.y);Require(!float.IsNaN(v.x+v.y+v.z)&&Math.Abs(v.x)<2&&Math.Abs(v.y)<4&&Math.Abs(v.z)<2,"Size of "+pair.Key);}}
                    Require(faces>0&&faces<=last,"Shapes further away are plainer: "+pair.Key);Require(low>-.1f,"Stands on zero: "+pair.Key+" "+low);last=faces;
                }
            }
            try
            {
                SpatialCity.Use(SpatialCity.Plan.Seoul);SpatialCityScenery.CreateMeshes();var models=SpatialCityScenery.Models;var kinds=new Dictionary<string,int>();
                foreach(var m in models)
                {
                    Require(shapes.ContainsKey(m.Name),"No model "+m.Name);kinds.TryGetValue(m.Name,out int n);kinds[m.Name]=n+1;
                    Require(Math.Abs(m.Way.magnitude-1)<.01f&&Math.Abs(m.Way.y)<.01f,"Way of "+m.Name);Require(SpatialCity.Curb(m.At.x,m.At.z,out _,out _)<-.3,"Off the road: "+m.Name+" "+m.At);
                    if(m.At.y>SpatialCityScenery.Base+.5f)continue;
                    foreach(var h in SpatialCityScenery.Buildings)Require(!h.Solid||m.At.x<h.X0||m.At.x>h.X1||m.At.z<h.Z0||m.At.z>h.Z1,"Not in a house: "+m.Name+" "+m.At);
                }
                foreach(string name in new[]{"Aircon","Gutter","CableBox","Insulators","Transformer","Planter","Bag","Chair","Pot","Crate"})Require(kinds.ContainsKey(name),"Nothing of "+name);
                int trees=0;foreach(var t in SpatialCityScenery.Trees)if(SpatialCityScenery.Rebuilt(t.Foot.x,t.Foot.z))trees++;Require(trees>=6,"Trees: "+trees);
                // Along both pavements there is a way of a metre between the kerb and the shops.
                var field=SpatialCityScenery.CreateField();var ids=new int[SpatialObstacleField.Slots];
                foreach(float side in new[]{-1f,1f})for(float x=901;x<966;x+=.25f)
                {
                    float free=0,most=0;for(float d=6.3f;d<10.2f;d+=.05f)
                    {
                        float z=-60+side*d;int n=field.Select(x,z,.05f,ids);bool shut=false;for(int k=0;k<n;k++){var b=field.Box(ids[k]);shut|=x>b.Min.x&&x<b.Max.x&&z>b.Min.z&&z<b.Max.z&&b.Max.y>.3f;}
                        free=shut?0:free+.05f;most=Math.Max(most,free);
                    }
                    Require(most>=1,"Room to walk at "+x+" "+side+": "+most);
                }
                var text=new System.Text.StringBuilder();foreach(var pair in kinds)text.Append(' ').Append(pair.Key).Append(' ').Append(pair.Value);
                Debug.Log("VECTOR LAB REBUILT STREET PASS | "+models.Count+" models,"+text+" | "+trees+" trees");
            }
            finally{SpatialCity.Use(before);}
        }
    }
}
