using System;

namespace VectorLab.Research
{
    // Buttons are maintained contacts, not sequential shift pulses.
    public sealed class SpatialHPattern
    {
        public const int PositionCount=7;
        public static int GearAt(int index)=>index==0?-1:index;
        public static int? DecodeMask(int mask)
        {
            if(mask<0||mask>127||(mask&(mask-1))!=0)return null;
            if(mask==0)return 0;
            for(int i=0;i<PositionCount;i++)if((mask&(1<<i))!=0)return GearAt(i);
            return null;
        }

        private int? previous,stable,pending;
        private int samples;
        private bool blocked;
        public int? StableGear=>stable;
        public bool Conflict=>blocked;
        public void Reset(){previous=stable=pending=null;samples=0;blocked=false;}
        public void Observe(int mask)
        {
            int? gear=DecodeMask(mask);
            if(!gear.HasValue)
            {
                blocked=true;previous=null;samples=0;stable=null;pending=0;return;
            }
            if(blocked&&gear.Value!=0)return;
            if(previous!=gear){previous=gear;samples=1;return;}
            if(samples<2)samples++;
            if(samples<2)return;
            if(gear.Value==0)blocked=false;
            if(stable!=gear){stable=gear;pending=gear;}
        }
        // Wait out the existing shift timer; an unsafe accepted attempt is not
        // retried while the lever remains in that position.
        public int? Take(int currentGear,bool shifting)
        {
            if(!pending.HasValue)return null;
            if(pending.Value==currentGear){pending=null;return null;}
            if(shifting)return null;
            int? result=pending;pending=null;return result;
        }
    }
}
