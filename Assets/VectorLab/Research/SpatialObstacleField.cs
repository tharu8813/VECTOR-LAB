using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Any number of solid boxes on a map. The solver only ever holds the few
    // next to the car, so the cost does not grow with the size of the map.
    public sealed class SpatialObstacleField
    {
        public const int Slots=8;
        // From the car's center to a box face. The car reaches about 2.6 m and
        // moves at most .6 m per tick.
        public const float Reach=6;
        // Occupies an unused slot, far below any ground.
        // Boxes never change, so one for each slot serves all sessions; every car asks for them in every tick.
        private static readonly StaticBoxContact[] parked=new StaticBoxContact[64];
        internal static StaticBoxContact Parked(int slot)=>slot<parked.Length?parked[slot]??=Below(slot):Below(slot);
        private static StaticBoxContact Below(int slot)=>
            new StaticBoxContact(new Vector3(4*slot,-1002,0),new Vector3(4*slot+1,-1001,1));
        private const float Cell=16;
        private readonly StaticBoxContact[] boxes;
        private bool[] gone;
        private readonly Dictionary<long,List<int>> cells=new Dictionary<long,List<int>>();
        public int Count=>boxes.Length;
        public StaticBoxContact Box(int i)=>boxes[i];
        // Something that broke off is no longer in the way.
        public void Remove(int i){gone??=new bool[boxes.Length];gone[i]=true;}
        public bool Removed(int i)=>gone!=null&&gone[i];
        private static int Index(double v)=>(int)Math.Floor(v/Cell);
        private static long Key(int x,int z)=>((long)x<<32)|(uint)z;
        public SpatialObstacleField(StaticBoxContact[] boxes)
        {
            this.boxes=(StaticBoxContact[])(boxes??throw new ArgumentNullException(nameof(boxes))).Clone();
            for(int i=0;i<this.boxes.Length;i++)
            {
                var box=this.boxes[i]??throw new ArgumentException("Null obstacle");
                for(int z=Index(box.Min.z);z<=Index(box.Max.z);z++)
                for(int x=Index(box.Min.x);x<=Index(box.Max.x);x++)
                {
                    if(!cells.TryGetValue(Key(x,z),out var list))cells.Add(Key(x,z),list=new List<int>());
                    list.Add(i);
                }
            }
        }
        private double DistanceSquared(int i,double x,double z)
        {
            var b=boxes[i];
            double dx=Math.Max(0,Math.Max(b.Min.x-x,x-b.Max.x)),dz=Math.Max(0,Math.Max(b.Min.z-z,z-b.Max.z));
            return dx*dx+dz*dz;
        }
        // Boxes within reach, nearest first, at most ids.Length of them.
        public int Select(double x,double z,float reach,int[] ids)
        {
            int count=0;
            for(int cz=Index(z-reach);cz<=Index(z+reach);cz++)
            for(int cx=Index(x-reach);cx<=Index(x+reach);cx++)
            {
                if(!cells.TryGetValue(Key(cx,cz),out var list))continue;
                foreach(int id in list)
                {
                    if(gone!=null&&gone[id])continue;
                    double distance=DistanceSquared(id,x,z);
                    if(distance>(double)reach*reach||Array.IndexOf(ids,id,0,count)>=0)continue;
                    int at=count;
                    while(at>0&&DistanceSquared(ids[at-1],x,z)>distance)at--;
                    if(at==ids.Length)continue;
                    if(count<ids.Length)count++;
                    for(int k=count-1;k>at;k--)ids[k]=ids[k-1];
                    ids[at]=id;
                }
            }
            return count;
        }
    }
}
