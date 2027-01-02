#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // On the platforms and in the trains nothing of the street can be seen, yet the engine would draw all of the town that lies
    // before the eye: it knows no ground in between. So the town rests as long as the eye is that deep. In the hall, from where
    // one sees out by the stairs, all of it is there.
    public sealed partial class CityView
    {
        // Under the floor of the halls. In between nothing changes, so that nobody makes it flicker on a stair.
        private const float DeepFrom=-5.6f,DeepTo=-5.3f;
        // Whatever reaches lower than this belongs to the stations: halls, passages and stairs.
        private const float StreetLowest=-3;
        // For comparing: -vector-town-below draws it all the same.
        private readonly bool deepOff=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-town-below")>=0;
        // So many things a picture: the town has tens of thousands, and all of them at once would be felt on the stairs.
        private const int VeilsAtOnce=1500,BackAtOnce=4000;
        private readonly List<Renderer> veiled=new List<Renderer>();
        // What has not been looked at yet on the way down.
        private readonly Stack<Transform> unseen=new Stack<Transform>();
        private readonly HashSet<Transform> spared=new HashSet<Transform>();
        // Does the town rest?
        public bool Deep{get;private set;}
        // How many things of the town are not drawn now.
        public int Veiled=>veiled.Count;
        // How many of those who ride or wait are not drawn because of it; none, for the check.
        public int PassengersVeiled{get{int n=0;foreach(var d in passengers.Values)if(d.Root!=null)foreach(var r in d.Root.GetComponentsInChildren<Renderer>(true))if(r.forceRenderingOff)n++;return n;}}
        // Everything that is drawn of town and stations, for the check.
        public Renderer[] Town=>root.transform.parent.GetComponentsInChildren<Renderer>(true);
        private void ShowDeep(Vector3 eye,bool jump)
        {
            bool deep=!deepOff&&eye.y<(Deep?DeepTo:DeepFrom);
            if(deep!=Deep)
            {
                Deep=deep;unseen.Clear();
                if(deep)foreach(Transform part in root.transform.parent)unseen.Push(part);
                // The figures have walked on meanwhile: their feet start anew.
                else foreach(var d in people)d.Moving=false;
            }
            // As long in seconds where pictures come slowly.
            int most=jump?int.MaxValue:(int)((Deep?VeilsAtOnce:BackAtOnce)*Mathf.Max(1,Time.unscaledDeltaTime*100));
            if(Deep){if(unseen.Count>0)Veil(most);}
            else for(;veiled.Count>0&&most-->0;){var r=veiled[veiled.Count-1];veiled.RemoveAt(veiled.Count-1);if(r!=null)r.forceRenderingOff=false;}
        }
        private void Veil(int most)
        {
            // Those who wait for a train come down the stairs and are seen again. Stairs and passages belong to the stations; the far ones
            // sleep, and what sleeps does not always know where it lies. Asked anew each time: somebody may have come meanwhile.
            spared.Clear();foreach(var d in passengers.Values)if(d.Root!=null)spared.Add(d.Root.transform);if(stairways!=null)foreach(var g in stairways)if(g!=null)spared.Add(g.transform);if(passages!=null)foreach(var g in passages)if(g!=null)spared.Add(g.transform);
            float lowest=root.transform.position.y+StreetLowest;
            while(unseen.Count>0&&most-->0)
            {
                var t=unseen.Pop();if(t==null||spared.Contains(t))continue;
                if(t.gameObject.activeInHierarchy&&t.TryGetComponent<Renderer>(out var r)&&r.enabled&&!r.forceRenderingOff&&r.bounds.min.y>=lowest){r.forceRenderingOff=true;veiled.Add(r);}
                for(int i=t.childCount-1;i>=0;i--)unseen.Push(t.GetChild(i));
            }
        }
    }
}
#endif
