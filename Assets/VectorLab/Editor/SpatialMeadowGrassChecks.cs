using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class SpatialMeadowGrassChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<int>();
            int total=0,most=0;float tallest=0;
            for(int pz=-63;pz<=63;pz+=3)
            for(int px=-63;px<=63;px+=2)
            {
                SpatialMeadowGrass.Fill(px,pz,v,n,t);
                Require(v.Count==n.Count&&t.Count==2*v.Count&&v.Count<65536,"Mesh arrays");
                for(int i=0;i<v.Count;i+=3)
                {
                    Require(t[2*i]==i&&t[2*i+1]==t[2*i+5]&&t[2*i+2]==t[2*i+4],"Both sides drawn");
                    for(int k=0;k<3;k++)
                    {
                        var p=v[i+k];double off=Math.Abs(p.x-SpatialMeadow.RoadX(p.z,out _));
                        double over=p.y-SpatialMeadow.Height(p.x,p.z,out _,out _);
                        Require(off>SpatialMeadow.RoadHalfWidth+.1,"No blade on the road at "+p);
                        Require(k<2?over<-.02&&over>-.1:over>.02&&over<SpatialMeadowGrass.MaxHeight+.06,"Blade height "+over+" at "+p);
                        Require(Math.Abs(p.x)<SpatialMeadow.HalfSize+.3&&Math.Abs(p.z)<SpatialMeadow.HalfSize+.3,"Inside the map");
                        if(k==2)tallest=Math.Max(tallest,(float)over);
                    }
                }
                total+=v.Count;most=Math.Max(most,v.Count);
            }
            Require(most==SpatialMeadowGrass.Tufts*SpatialMeadowGrass.Blades*3&&total>0,"Open grass is full");
            // Leaving and coming back finds the same blades.
            SpatialMeadowGrass.Fill(-7,9,v,n,t);var first=v.ToArray();
            SpatialMeadowGrass.Fill(-6,9,v,n,t);Require(v.Count!=first.Length||v[0]!=first[0],"Patches differ");
            SpatialMeadowGrass.Fill(-7,9,v,n,t);Require(v.Count==first.Length,"Same patch again");
            for(int i=0;i<first.Length;i++)Require(v[i]==first[i],"Same blades again");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB MEADOW GRASS PASS | {most} vertices in a full patch, tallest {tallest:F2} m"));
        }
    }
}
