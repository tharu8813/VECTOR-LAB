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
        private const int VeilsAtOnce=1500;
        private readonly List<Renderer> veiled=new List<Renderer>();
        private int veiledTo;
        // Does the town rest?
        public bool Deep{get;private set;}
        // How many things of the town are not drawn now.
        public int Veiled=>veiledTo;
        // Everything that is drawn of town and stations, for the check.
        public Renderer[] Town=>root.transform.parent.GetComponentsInChildren<Renderer>(true);
        private void ShowDeep(Vector3 eye,bool jump)
        {
            bool deep=!deepOff&&eye.y<(Deep?DeepTo:DeepFrom);
            if(deep!=Deep)
            {
                Deep=deep;
                // Down again before all was back: what is left of the last time goes on being hidden.
                if(deep)Gather();
                // The figures have walked on meanwhile: their feet start anew.
                else foreach(var d in people)d.Moving=false;
            }
            int most=jump?int.MaxValue:VeilsAtOnce;
            if(Deep)for(;veiledTo<veiled.Count&&most-->0;veiledTo++){var r=veiled[veiledTo];if(r!=null)r.forceRenderingOff=true;}
            else if(veiledTo>0){for(;veiledTo>0&&most-->0;){var r=veiled[--veiledTo];if(r!=null)r.forceRenderingOff=false;}if(veiledTo==0)veiled.Clear();}
        }
        private void Gather()
        {
            var hidden=new HashSet<Renderer>();for(int i=0;i<veiledTo;i++)hidden.Add(veiled[i]);
            // Those who wait for a train come down the stairs and are seen again. Stairs and passages belong to the stations; the far ones
            // sleep, and what sleeps does not always know where it lies.
            var riders=new HashSet<Transform>();foreach(var d in passengers.Values)if(d.Root!=null)riders.Add(d.Root.transform);foreach(var ways in new[]{stairways,passages})if(ways!=null)foreach(var g in ways)if(g!=null)riders.Add(g.transform);
            veiled.RemoveRange(veiledTo,veiled.Count-veiledTo);float lowest=root.transform.position.y+StreetLowest;
            foreach(var r in root.transform.parent.GetComponentsInChildren<Renderer>(true))
            {
                if(hidden.Contains(r)||r.bounds.min.y<lowest)continue;bool rides=false;for(var t=r.transform;t!=null&&t!=root.transform&&!rides;t=t.parent)rides=riders.Contains(t);
                if(!rides)veiled.Add(r);
            }
        }
    }
}
#endif
