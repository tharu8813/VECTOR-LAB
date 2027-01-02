using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace VectorLab.Game
{
    // Mist that lies on the ground: before sunrise and a while after it, thinner in the evening, and where rain has fallen on
    // a warm road. In wisps, a few metres high, drifting slowly. Goes with the light in the mist: without that there is none.
    public sealed class GroundMist
    {
        // Set with the sky.
        private static double sunHeight;private static bool morning;private static float raining;
        public static void Sky(double height,double angle,float cover){sunHeight=height;morning=angle>90&&angle<270;raining=cover;}
        private static float Wanted=>Thickness(sunHeight,morning,Shader.GetGlobalFloat("_VectorWetRoad"),raining);
        // Height of the sun, whether it is the morning, water on the road, and rain that beats it down.
        public static float Thickness(double sunHeight,bool morning,float wet,float rain)
        {
            float Bell(double from,double top,double to)=>(float)(sunHeight<=from||sunHeight>=to?0:sunHeight<top?VectorLab.Research.SpatialSkyClock.Smooth((sunHeight-from)/(top-from)):VectorLab.Research.SpatialSkyClock.Smooth((to-sunHeight)/(to-top)));
            float air=morning?Bell(-30,2,24):.42f*Bell(-40,-6,7);air=Math.Max(air,sunHeight<=-20?.24f:0);
            float after=wet*(1-rain)*.5f;return Math.Min(1,air*(1-.7f*rain)+after*(1-air));
        }
        private const int Grain=32;
        private static readonly Vector3 Size=new Vector3(280,9,280);
        private LocalVolumetricFog fog;
        private Texture3D wisps;
        private Vector3 drift;private float seen;
        public void Follow(Vector3 at,float dt)
        {
            seen=Mathf.MoveTowards(seen,HdrpGraphicsPreset.Shafts?Wanted*HdrpDaytimeRenderer.Knob("mist",1):0,dt/6);if(Time.frameCount<200)seen=HdrpGraphicsPreset.Shafts?Wanted*HdrpDaytimeRenderer.Knob("mist",1):0;
            if(seen<.01f){if(fog!=null)fog.gameObject.SetActive(false);return;}
            if(fog==null)
            {
                if(wisps==null)
                {
                    wisps=new Texture3D(Grain,Grain,Grain,TextureFormat.RGBA32,false){name="Wisps of mist",wrapMode=TextureWrapMode.Repeat};var bits=new Color32[Grain*Grain*Grain];
                    for(int z=0;z<Grain;z++)for(int y=0;y<Grain;y++)for(int x=0;x<Grain;x++)
                    {float n=.6f*Noise(x,y,z,4)+.28f*Noise(x,y,z,8)+.12f*Noise(x,y,z,16);byte a=(byte)(255*Mathf.SmoothStep(0,1,Mathf.Clamp01((n-.30f)/.42f)));bits[(z*Grain+y)*Grain+x]=new Color32(255,255,255,a);}
                    wisps.SetPixels32(bits);wisps.Apply(false,true);
                }
                fog=new GameObject("Mist on the ground").AddComponent<LocalVolumetricFog>();
            }
            fog.gameObject.SetActive(true);drift+=new Vector3(.55f,.03f,.32f)*dt;fog.transform.position=new Vector3(at.x,at.y+Size.y*.5f-2.2f,at.z);
            var p=fog.parameters;p.albedo=new Color(.93f,.95f,.98f);p.meanFreePath=Mathf.Lerp(420,HdrpDaytimeRenderer.Knob("mistthick",75),Mathf.Pow(seen,.6f));p.size=Size;p.blendingMode=LocalVolumetricFogBlendingMode.Additive;
            p.positiveFade=new Vector3(.2f,.75f,.2f);p.negativeFade=new Vector3(.2f,0,.2f);p.distanceFadeStart=70;p.distanceFadeEnd=135;p.falloffMode=LocalVolumetricFogFalloffMode.Linear;
            // The wisps stay where they are while the box goes along with the car.
            var tiles=new Vector3(6,.5f,6);p.textureTiling=tiles;p.volumeMask=wisps;p.maskMode=LocalVolumetricFogMaskMode.Texture;p.textureScrollingSpeed=Vector3.zero;
            var place=fog.transform.position-drift;p.textureOffset=new Vector3(Mathf.Repeat(place.x/Size.x*tiles.x,1),Mathf.Repeat(place.y/Size.y*tiles.y,1),Mathf.Repeat(place.z/Size.z*tiles.z,1));fog.parameters=p;
        }
        // Noise that repeats at the edges.
        private static float Noise(int x,int y,int z,int cells)
        {
            float Point(int a,int b,int c){unchecked{uint h=(uint)(a%cells*73856093^b%cells*19349663^c%cells*83492791^cells*2654435);h^=h>>13;h*=1274126177;h^=h>>16;return (h&0xffff)/65535f;}}
            float fx=x*cells/(float)Grain,fy=y*cells/(float)Grain,fz=z*cells/(float)Grain;int ix=(int)fx,iy=(int)fy,iz=(int)fz;float S(float t)=>t*t*(3-2*t);fx=S(fx-ix);fy=S(fy-iy);fz=S(fz-iz);
            float Row(int b,int c)=>Mathf.Lerp(Point(ix,b,c),Point(ix+1,b,c),fx);return Mathf.Lerp(Mathf.Lerp(Row(iy,iz),Row(iy+1,iz),fy),Mathf.Lerp(Row(iy,iz+1),Row(iy+1,iz+1),fy),fz);
        }
        public void Release(){if(fog!=null)UnityEngine.Object.Destroy(fog.gameObject);if(wisps!=null)UnityEngine.Object.Destroy(wisps);fog=null;wisps=null;}
    }
}
