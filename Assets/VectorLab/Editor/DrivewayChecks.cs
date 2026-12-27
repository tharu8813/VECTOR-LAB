using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    // No sign, pole or anything else stands in the way into a car park, a petrol station, a fire station or a garage.
    public static class DrivewayChecks
    {
        private static string F(FormattableString s)=>FormattableString.Invariant(s);
        private static string Look(string town)
        {
            var field=SpatialCityScenery.CreateField();var stands=SpatialCityScenery.Stands;int bad=0,ways=0;string where="";var hits=new int[64];
            void Way(string what,Vector3 from,Vector3 to,float half)
            {
                ways++;var seen=new HashSet<int>();var d=to-from;d.y=0;float l=d.magnitude;d/=l;var right=Vector3.Cross(Vector3.up,d);
                for(float s=0;s<=l;s+=.5f)
                {
                    var p=from+d*s;int n=field.Select(p.x,p.z,half+.5f,hits);
                    for(int i=0;i<n;i++)
                    {
                        var b=field.Box(hits[i]);if(b.Max.y<.35f||b.Min.y>2.6f||seen.Contains(hits[i]))continue;var c=(b.Min+b.Max)*.5f-from;var e=(b.Max-b.Min)*.5f;c.y=0;
                        float along=Vector3.Dot(c,d),aside=Math.Abs(Vector3.Dot(c,right)),ea=Math.Abs(d.x)*e.x+Math.Abs(d.z)*e.z,es=Math.Abs(right.x)*e.x+Math.Abs(right.z)*e.z;if(along+ea<0||along-ea>l||aside-es>half)continue;
                        seen.Add(hits[i]);bad++;string thing="solid";foreach(var t in stands)if(t.Solid==hits[i])thing=t.Boards.Count>0?"sign "+t.Boards[0].Plate:t.Lantern>=0?"lamp":t.Heads.Count>0?"signal":"post "+t.Thing;
                        where+=F($"\n   {town} {what} at {from.x:F1}/{from.z:F1}: {thing} {b.Min.x:F1}..{b.Max.x:F1} {b.Min.z:F1}..{b.Max.z:F1} high {b.Max.y:F1}");
                    }
                }
            }
            foreach(var s in SpatialCityStation.Drives)Way("way in",new Vector3((float)s.Edge+.4f,0,(float)s.Z),new Vector3((float)(s.Edge-s.Walk)-.6f,0,(float)s.Z),2.5f);
            foreach(var v in SpatialCityVenues.All)foreach(var g in v.Design.Doors)if(!g.Glass){var a=v.At(g.X,-.6f);var b=v.At(g.X,-v.Design.Setback-.5f);for(int i=0;i<40&&SpatialCity.Curb(b.x,b.z,out _,out _)<.3;i++)b+=(b-a).normalized*.5f;Way(v.Sort+" door",a,b,Math.Max(1.4f,g.Half-.2f));}
            Debug.Log(F($"DRIVEWAYS | {town}: {ways} ways, {bad} things in them{where}"));if(bad>0)throw new InvalidOperationException(F($"Driveways: {bad} things stand in {ways} ways of the {town}{where}"));return F($"{town} {ways} ways clear");
        }
        public static void Run()
        {
            string bad="",text="";foreach(bool seoul in new[]{false,true}){if(seoul)SpatialCity.Use(SpatialCity.Plan.Seoul);try{text+=Look(seoul?"Seoul":"old town")+"; ";}catch(InvalidOperationException e){bad+=e.Message;}finally{if(seoul)SpatialCity.Use(SpatialCity.Plan.Town);}}
            if(bad!="")throw new InvalidOperationException(bad);Debug.Log("VECTOR LAB DRIVEWAYS PASS | "+text);
        }
    }
}
