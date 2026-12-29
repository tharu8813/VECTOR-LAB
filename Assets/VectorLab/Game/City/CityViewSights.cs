#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Research
{
    // The great places of the centre: the lamps that shine on them at night, and in their halls.
    public sealed partial class CityView
    {
        // So much stronger by day, when the eye is used to the sun.
        private const float HallsByDay=260;
        private Light[] sightLamps=new Light[0];private int[] sightOrder=new int[0];private float[] sightAway=new float[0];private Vector3 sightsSeen=new Vector3(1e6f,0,0);private float sightsLit=-1;
        private void BuildSights(IDaytimeRenderer lights)
        {
            var all=SpatialCityScenery.Glows;if(lights==null||all.Count==0)return;sightLamps=new Light[Math.Min(18,all.Count)];sightOrder=new int[all.Count];sightAway=new float[all.Count];
            for(int i=0;i<sightLamps.Length;i++){var l=lights.CreateFloodLight(root.transform,Vector3.up,Vector3.up);l.name="Sight lamp";l.enabled=false;sightLamps[i]=l;}
        }
        private void ShowSights(Vector3 eye,float lamps)
        {
            if(sightLamps.Length==0)return;if((eye-sightsSeen).sqrMagnitude<4&&Mathf.Abs(lamps-sightsLit)<.01f)return;sightsSeen=eye;sightsLit=lamps;var all=SpatialCityScenery.Glows;
            for(int i=0;i<sightOrder.Length;i++){var g=all[i];sightOrder[i]=i;float d=(g.At-eye).sqrMagnitude;sightAway[i]=d>210*210||lamps<.05f&&!g.Always?float.MaxValue:d;}Array.Sort(sightAway,sightOrder);
            for(int i=0;i<sightLamps.Length;i++)
            {
                var l=sightLamps[i];bool on=sightAway[i]<float.MaxValue;if(l.enabled!=on)l.enabled=on;if(!on)continue;var g=all[sightOrder[i]];l.transform.localPosition=g.At;l.transform.localRotation=Quaternion.LookRotation(g.Way,Mathf.Abs(g.Way.y)>.98f?Vector3.forward:Vector3.up);
                l.range=g.Reach;l.spotAngle=g.Angle;l.innerSpotAngle=g.Angle*.35f;l.color=new Color(g.Tone.x,g.Tone.y,g.Tone.z);l.intensity=g.Strength*(g.Always?Mathf.Lerp(HallsByDay,1,lamps):lamps);
            }
        }
    }
}
#endif
