using System;
using System.Collections.Generic;

namespace VectorLab.Game.Traffic
{
    // Fixed table of square cells holding indices. Rebuilt every tick without allocating.
    public sealed class TrafficSpatialHash
    {
        private readonly double cell;
        private readonly int[] heads;
        private int[] next=new int[64];
        private TrafficVector[] positions=new TrafficVector[64];
        private int count;
        public TrafficSpatialHash(double cell=25,int buckets=1024)
        {
            if(!(cell>0)||buckets<1||(buckets&(buckets-1))!=0)throw new ArgumentException("Cell must be positive and buckets a power of two.");
            this.cell=cell;heads=new int[buckets];Clear();
        }
        public void Clear(){count=0;for(int i=0;i<heads.Length;i++)heads[i]=-1;}
        private int Cell(double x)=>(int)Math.Floor(x/cell);
        private int Bucket(int x,int z)=>unchecked((int)(((uint)x*73856093u^(uint)z*19349663u)&(uint)(heads.Length-1)));

        // Items are numbered in the order they are added.
        public void Add(TrafficVector position)
        {
            if(count==next.Length){Array.Resize(ref next,count*2);Array.Resize(ref positions,count*2);}
            int b=Bucket(Cell(position.X),Cell(position.Z));
            positions[count]=position;next[count]=heads[b];heads[b]=count++;
        }

        // Replaces result with every item within radius, in ascending order.
        public void Query(TrafficVector center,double radius,List<int> result)
        {
            result.Clear();
            int x0=Cell(center.X-radius),x1=Cell(center.X+radius),z0=Cell(center.Z-radius),z1=Cell(center.Z+radius);
            for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)
                for(int i=heads[Bucket(x,z)];i>=0;i=next[i])
                    // Different cells can share a bucket, so test the item's own cell.
                    if(Cell(positions[i].X)==x&&Cell(positions[i].Z)==z&&(positions[i]-center).SquareLength<=radius*radius)result.Add(i);
            result.Sort();
        }
    }
}
