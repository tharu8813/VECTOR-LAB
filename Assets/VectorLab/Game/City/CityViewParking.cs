#if UNITY_5_3_OR_NEWER
using UnityEngine;

namespace VectorLab.Research
{
    // The light under the decks of the car park at night, on the storey one looks at.
    public sealed partial class CityView
    {
        private Light[] parkLights;
        private void ShowPark(Vector3 eye,float lamps)
        {
            if(dayLights==null)return;
            if(Deep){if(parkLights!=null)foreach(var l in parkLights)if(l.enabled)l.enabled=false;return;}
            var site=SpatialCityParking.Tower(eye.x,eye.z,55);bool near=site!=null&&(lamps>.02f||SpatialCityParking.Inside(eye.x,eye.z,14));
            if(parkLights==null)
            {
                if(!near)return;parkLights=new Light[6];
                for(int i=0;i<parkLights.Length;i++){var l=parkLights[i]=dayLights.CreateFloodLight(root.transform,Vector3.zero,Vector3.down);l.name="Car park light";l.range=11;l.spotAngle=150;l.color=new Color(.93f,.97f,1);l.enabled=false;}
            }
            bool inside=SpatialCityParking.Inside(eye.x,eye.z,3);int level=inside?SpatialCityParking.LevelAt(eye):0;
            for(int i=0;i<parkLights.Length;i++)
            {
                // From the street two storeys are seen, from inside only one.
                var l=parkLights[i];int storey=inside?level:i/3;bool on=near&&storey<SpatialCityParking.Levels-1;if(l.enabled!=on)l.enabled=on;if(!on)continue;
                var p=inside?site.At(i%2==0?5.6f:14f,(i/2-1)*13,SpatialCityParking.Height(storey)+2.8f):site.At(8.4f,(i%3-1)*13,SpatialCityParking.Height(storey)+2.8f);
                l.transform.localPosition=p;l.intensity=inside?Mathf.Lerp(HallByDay*3,1700,lamps):2300*lamps;
            }
        }
    }
}
#endif
