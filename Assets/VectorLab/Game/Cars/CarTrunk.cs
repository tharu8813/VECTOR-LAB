using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What the player keeps in the car, and where each thing stands: places are looked for on the floor of the boot itself, so every car has its own room.
    public sealed class CarTrunk
    {
        public const int Most=16;
        // As high as anything that is kept there.
        private const float Tall=.175f;
        public sealed class Thing{public TownItem Item;public int Slot;}
        public readonly List<Thing> Things=new List<Thing>();
        // In the frame of the car, those in easy reach first.
        public Vector3[] Slots{get;private set;}=Array.Empty<Vector3>();
        // Open to the sky: what lies there is always seen.
        public bool Bare{get;private set;}
        public bool Full=>Things.Count>=Slots.Length;

        // Another car, or the same one again: everything finds a place in it, and what does not is still kept.
        public void Fit(CarModel car,int lid)
        {
            Slots=lid<car.Panels.Length&&!car.Panels[lid].Fixed?Look(car,lid):Array.Empty<Vector3>();Bare=lid<car.Panels.Length&&car.Panels[lid].HingeA.y<car.Panels[lid].Latch.y-.2f&&Math.Abs(car.Panels[lid].HingeB.x-car.Panels[lid].HingeA.x)>.3f;
            for(int i=0;i<Things.Count;i++)Things[i].Slot=i<Slots.Length?i:-1;
        }
        public Thing Put(TownItem item){if(item==null||Full)return null;var t=new Thing{Item=item,Slot=Free()};Things.Add(t);return t;}
        // The one nearest to the hand. What had no place yet moves up.
        public Thing Take(TownItem item)
        {
            Thing found=null;foreach(var t in Things)if(t.Item==item&&(found==null||t.Slot>=0&&(found.Slot<0||t.Slot<found.Slot)))found=t;if(found==null)return null;
            Things.Remove(found);foreach(var t in Things)if(t.Slot<0){t.Slot=Free();break;}return found;
        }
        private int Free(){for(int s=0;s<Slots.Length;s++){bool used=false;foreach(var t in Things)used|=t.Slot==s;if(!used)return s;}return -1;}

        private static Vector3[] Look(CarModel car,int lid)
        {
            var h=car.Panels[lid];float ground=-car.Shift.y,way=h.Latch.z>0?1:-1,end=h.Latch.z,limit=Math.Min(h.HingeA.y,h.Latch.y)+.05f,middle=Math.Abs(h.HingeB.x-h.HingeA.x)>.3f?0:(h.HingeA.x+h.Latch.x)*.5f;
            float half=Math.Abs(h.HingeB.x-h.HingeA.x)>.3f?Math.Abs(h.HingeB.x-h.HingeA.x)*.5f:Math.Abs(h.HingeA.x-h.Latch.x)*.5f;
            // Only what lies about there is asked.
            var near=new List<Vector3>();var v=car.Body.Vertices;
            foreach(var g in car.Body.Groups)for(int t=0;t<g.Indices.Length;t+=3)
            {
                Vector3 a=v[g.Indices[t]],b=v[g.Indices[t+1]],c=v[g.Indices[t+2]];float z0=Math.Min(a.z,Math.Min(b.z,c.z)),z1=Math.Max(a.z,Math.Max(b.z,c.z));if(way>0?z1<end-1.1f:z0>end+1.1f)continue;near.Add(a);near.Add(b);near.Add(c);
            }
            // The floor below that place, and what lies over it.
            float Floor(float x,float z,out float over)
            {
                float best=float.NaN;over=9;for(int pass=0;pass<2;pass++)for(int t=0;t<near.Count;t+=3)
                {
                    Vector3 a=near[t],b=near[t+1],c=near[t+2];if(x<Math.Min(a.x,Math.Min(b.x,c.x))||x>Math.Max(a.x,Math.Max(b.x,c.x))||z<Math.Min(a.z,Math.Min(b.z,c.z))||z>Math.Max(a.z,Math.Max(b.z,c.z)))continue;
                    float det=(b.x-a.x)*(c.z-a.z)-(c.x-a.x)*(b.z-a.z);if(Math.Abs(det)<1e-10f)continue;float m=((x-a.x)*(c.z-a.z)-(c.x-a.x)*(z-a.z))/det,n=((b.x-a.x)*(z-a.z)-(x-a.x)*(b.z-a.z))/det;if(m<-1e-4f||n<-1e-4f||m+n>1.0001f)continue;
                    float y=a.y+(b.y-a.y)*m+(c.y-a.y)*n;if(pass==0){if(y<limit&&(float.IsNaN(best)||y>best))best=y;}else if(y>best+.02f)over=Math.Min(over,y-best);
                }
                return best;
            }
            var found=new List<(Vector3 At,float Far)>();
            for(float in_=.09f;in_<1f;in_+=.025f)for(int side=0;side<33;side++)
            {
                // From the middle outwards, close together, each with room around it.
                float x=(side+1)/2*.06f*(side%2==0?1:-1);if(Math.Abs(x)>half-.10f)continue;bool taken=false;foreach(var f in found)taken|=Math.Abs(f.At.x-middle-x)<.225f&&Math.Abs(f.At.z-end+way*in_)<.205f;if(taken)continue;float z=end-way*in_,y=Floor(middle+x,z,out float over);if(!(y-ground>.22f)||over<Tall)continue;bool level=true;
                foreach(float dx in new[]{-.085f,.085f})foreach(float dz in new[]{-.075f,.075f}){float q=Floor(middle+x+dx,z+dz,out float up);if(!(Math.Abs(q-y)<.012f)||up<Tall*.8f)level=false;}
                if(level)found.Add((new Vector3(middle+x,y+.002f,z),in_+Math.Abs(x)*.45f));
            }
            found.Sort((a,b)=>a.Far!=b.Far?a.Far.CompareTo(b.Far):a.At.x.CompareTo(b.At.x));if(found.Count>Most)found.RemoveRange(Most,found.Count-Most);return found.ConvertAll(f=>f.At).ToArray();
        }
    }
    // One thing on its way from the bag into the boot, or back: where it is, how the hands and the back go with it.
    public static class TrunkMotion
    {
        public const float Long=1.55f,Grip=.62f;
        private static float Ease(float t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
        // Share of the whole motion, 0 to 1; taken out it runs backwards. Side, front and slot are places in one frame.
        public static Vector3 Path(float t,bool putting,Vector3 side,Vector3 front,Vector3 slot)
        {
            if(!putting)t=1-t;if(t<=.20f)return side+(front-side)*Ease(t/.20f);if(t>=Grip)return slot;
            // Over the edge in a bow, and down.
            float k=Ease((t-.20f)/(Grip-.20f)),high=Math.Max(front.y,slot.y+.30f)+.06f;var over=new Vector3((front.x+slot.x)*.5f,high,(front.z+slot.z)*.5f);var a=front+(over-front)*k;var b=over+(slot-over)*k;return a+(b-a)*k;
        }
        // In the hands, and not yet or no longer in the bag or on the floor.
        public static bool Held(float t,bool putting)=>putting?t<Grip:t>1-Grip;
        public static bool Seen(float t,bool putting)=>putting?t>.06f:t<.94f;
        // 0 upright to 1 bent down over it.
        public static float Bend(float t,bool putting){if(!putting)t=1-t;return Ease((t-.16f)/(Grip-.24f))*(1-Ease((t-Grip-.02f)/(1-Grip-.02f)));}
        // The hands reach for it before they hold it and come back empty.
        public static bool Reaches(float t,bool putting)=>putting?t<Grip+.10f:t>.12f;
    }
}
