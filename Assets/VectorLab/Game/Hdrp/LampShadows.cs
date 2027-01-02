#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace VectorLab.Game
{
    // The lamps of a map nearest to the player throw shadows, only as many as the picture settings allow. A shadow comes and goes slowly.
    public sealed class LampShadows : MonoBehaviour
    {
        private const float Fade=1.6f;
        public static bool Off;
        private static LampShadows one;
        private readonly List<(Light Light,HDAdditionalLightData Data)> lamps=new List<(Light,HDAdditionalLightData)>();
        // By the place of the lamp: the few lights of a town move from lantern to lantern.
        private readonly Dictionary<Vector3Int,float> strength=new Dictionary<Vector3Int,float>();
        private readonly List<Vector3Int> chosen=new List<Vector3Int>(),old=new List<Vector3Int>();
        private readonly HashSet<Vector3Int> claimed=new HashSet<Vector3Int>();
        public static void Add(Light light)
        {
            if(one==null)one=new GameObject("Lamp shadows").AddComponent<LampShadows>();
            // The lantern itself is nearer than the near plane.
            var data=light.GetComponent<HDAdditionalLightData>();data.SetShadowResolutionOverride(true);data.SetShadowResolution(1024);data.shadowNearPlane=.6f;data.shadowDimmer=0;one.lamps.Add((light,data));
        }
        private static Vector3Int Place(Light light)=>Vector3Int.RoundToInt(light.transform.position*2);
        private void LateUpdate()
        {
            lamps.RemoveAll(l=>l.Light==null);if(lamps.Count==0){Destroy(gameObject);return;}
            // Round the car or whoever walks, and not where the eye looks: else shadows came and went with every turn of the view.
            var middle=HdrpGraphicsPreset.Middle;
            int budget=Off?0:HdrpGraphicsPreset.ShadowLamps;
            chosen.Clear();
            for(int n=0;n<budget;n++)
            {
                Light best=null;float near=float.MaxValue;
                foreach(var (light,_) in lamps)
                {
                    if(!light.enabled||chosen.Contains(Place(light)))continue;
                    // One that has a shadow already keeps it for a little longer.
                    float away=(light.transform.position-middle).magnitude;if(away>light.range*1.2f)continue;
                    if(strength.ContainsKey(Place(light)))away-=1.5f;if(away<near){near=away;best=light;}
                }
                if(best==null)break;chosen.Add(Place(best));
            }
            float step=Time.unscaledDeltaTime*Fade;old.Clear();old.AddRange(strength.Keys);
            foreach(var at in chosen)if(!strength.ContainsKey(at)){strength[at]=0;old.Add(at);}
            foreach(var at in old){float now=Mathf.MoveTowards(strength[at],chosen.Contains(at)?1:0,step);if(now<=0&&!chosen.Contains(at))strength.Remove(at);else strength[at]=now;}
            // Cap total active shadow-casting lights (chosen + fading) to budget and allow at most one light per quantized cell.
            int active=0;claimed.Clear();
            foreach(var (light,data) in lamps)
            {
                // Every lantern lights the mist where the player wants the best of it.
                bool misty=HdrpGraphicsPreset.Mist==Menu.DetailLevel.High;if(data.affectsVolumetric!=misty)data.affectsVolumetric=misty;
                var cell=Place(light);
                float dim=0;bool on=light.enabled&&active<budget&&strength.TryGetValue(cell,out dim)&&claimed.Add(cell);
                if(on)active++;
                if((light.shadows!=LightShadows.None)!=on)data.EnableShadows(on);
                if(on)data.shadowDimmer=dim;
            }
        }
    }
}
#endif
