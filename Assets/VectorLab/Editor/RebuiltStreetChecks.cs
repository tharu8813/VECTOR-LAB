using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // The old town made over with models: every model is there, stands where it belongs, and leaves room to walk.
    public static class RebuiltStreetChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Rebuilt streets: "+message);}
        // The widest free way on every pavement of the old town, each metre along it.
        private static List<(Vector3 At,float Free,float Walk)> Ways()
        {
            var list=new List<(Vector3,float,float)>();var field=SpatialCityScenery.CreateField();var ids=new int[SpatialObstacleField.Slots];
            foreach(var l in SpatialCity.Links)
            {
                if(l.Kind!=SpatialCity.Road.Street&&l.Kind!=SpatialCity.Road.Bays&&l.Kind!=SpatialCity.Road.Lane||!SpatialCity.OldTown(l.A.X,l.A.Z)||!SpatialCity.OldTown(l.B.X,l.B.Z))continue;
                Vector3 At(double across,double along)=>l.AlongZ?new Vector3((float)(l.At+across),0,(float)along):new Vector3((float)along,0,(float)(l.At+across));double half=SpatialCity.Half(l.Kind);
                foreach(int side in new[]{-1,1})
                {
                    var there=At(side*(half+1),(l.Begin+l.End)*.5);var block=SpatialCity.BlockAt(there.x,there.z);if(block==null)continue;
                    for(double a=l.Begin+1;a<l.End-1;a+=1)
                    {
                        float free=0,most=0;
                        for(double c=.05;c<block.Walk;c+=.05)
                        {
                            var p=At(side*(half+c),a);int n=field.Select(p.x,p.z,.05f,ids);bool shut=false;for(int k=0;k<n;k++){var b=field.Box(ids[k]);shut|=p.x>b.Min.x&&p.x<b.Max.x&&p.z>b.Min.z&&p.z<b.Max.z&&b.Max.y>.3f&&b.Min.y<1.8f;}
                            free=shut?0:free+.05f;most=Math.Max(most,free);
                        }
                        list.Add((At(side*half,a),most,(float)block.Walk));
                    }
                }
            }
            return list;
        }
        private static void Lay(bool old){SpatialCityScenery.OldStreets=old;SpatialCity.Use(SpatialCity.Plan.Town);SpatialCity.Use(SpatialCity.Plan.Seoul);}
        public static void Run()
        {
            var shapes=StreetModels.Parse(File.ReadAllBytes(StreetModels.Path)).Shapes;var before=SpatialCity.Current;bool was=SpatialCityScenery.OldStreets;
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
                Lay(true);Require(SpatialCityScenery.Models.Count==0,"The old streets have no models");var plain=Ways();
                Lay(false);var models=SpatialCityScenery.Models;var kinds=new Dictionary<string,int>();
                var solid=new Dictionary<(int,int),List<SpatialCityScenery.Building>>();
                foreach(var h in SpatialCityScenery.Buildings)if(h.Solid)for(int i=(int)Math.Floor(h.X0/40);i<=(int)Math.Floor(h.X1/40);i++)for(int j=(int)Math.Floor(h.Z0/40);j<=(int)Math.Floor(h.Z1/40);j++){if(!solid.TryGetValue((i,j),out var near))solid.Add((i,j),near=new List<SpatialCityScenery.Building>());near.Add(h);}
                foreach(var m in models)
                {
                    Require(shapes.ContainsKey(m.Name)&&m.Pieces>0&&m.Pieces<40,"No model "+m.Name+" of "+m.Pieces);kinds.TryGetValue(m.Name,out int n);kinds[m.Name]=n+1;
                    Require(Math.Abs(m.Way.magnitude-1)<.01f&&Math.Abs(m.Way.y)<.01f,"Way of "+m.Name);Require(SpatialCity.Curb(m.At.x,m.At.z,out _,out _)<-.15,"Off the road: "+m.Name+" "+m.At);
                    if(!solid.TryGetValue(((int)Math.Floor(m.At.x/40),(int)Math.Floor(m.At.z/40)),out var about))continue;
                    foreach(var h in about)Require(m.At.x<h.X0||m.At.x>h.X1||m.At.z<h.Z0||m.At.z>h.Z1||m.At.y>h.Top||m.At.y<h.Foot,"Not in a house: "+m.Name+" "+m.At);
                }
                foreach(string name in new[]{"Aircon","Gutter","CableBox","Insulators","Transformer","Planter","Bag","Chair","Pot","Crate","Cabinet"})Require(kinds.TryGetValue(name,out int n)&&n>=20,"Too few of "+name);
                int trees=0;foreach(var t in SpatialCityScenery.Trees)if(SpatialCityScenery.Rebuilt(t.Foot.x,t.Foot.z))trees++;Require(trees>=1000,"Trees: "+trees);
                // Nothing new narrows a way below a metre, or below what it was.
                var ways=Ways();Require(ways.Count==plain.Count&&ways.Count>5000,"Pavements: "+ways.Count);float least=9;
                for(int i=0;i<ways.Count;i++){var w=ways[i];Require(w.Free>=Math.Min(plain[i].Free,w.Walk<3?1:1.2f)-.051f,"Room to walk at "+w.At+": "+w.Free+" of "+w.Walk+", was "+plain[i].Free);if(w.Free<plain[i].Free)least=Math.Min(least,w.Free);}
                var text=new System.Text.StringBuilder();foreach(var pair in kinds)text.Append(' ').Append(pair.Key).Append(' ').Append(pair.Value);
                Debug.Log("VECTOR LAB REBUILT STREETS PASS | "+models.Count+" models,"+text+" | "+trees+" trees | "+ways.Count+" m of pavement, narrowest "+least.ToString("F2")+" m where something new stands");
            }
            finally{SpatialCityScenery.OldStreets=was;SpatialCity.Use(SpatialCity.Plan.Town);SpatialCity.Use(before);}
        }
    }
}
