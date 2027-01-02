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
        private int[] cellX=new int[64],cellZ=new int[64];
        // One bit for each item: read from the lowest up, they come out in order.
        private ulong[] found=new ulong[1];
        private int count;
        public TrafficSpatialHash(double cell=25,int buckets=4096)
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
            if(count==next.Length){Array.Resize(ref next,count*2);Array.Resize(ref positions,count*2);Array.Resize(ref cellX,count*2);Array.Resize(ref cellZ,count*2);Array.Resize(ref found,(count*2+63)/64);}
            int x=Cell(position.X),z=Cell(position.Z),b=Bucket(x,z);cellX[count]=x;cellZ[count]=z;
            positions[count]=position;next[count]=heads[b];heads[b]=count++;
        }

        // Replaces result with every item within radius, in ascending order.
        public void Query(TrafficVector center,double radius,List<int> result)
        {
            result.Clear();
            double reach=radius*radius;int hits=0,least=int.MaxValue,most=-1;
            int x0=Cell(center.X-radius),x1=Cell(center.X+radius),z0=Cell(center.Z-radius),z1=Cell(center.Z+radius);
            for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)
                for(int i=heads[Bucket(x,z)];i>=0;i=next[i])
                    // Different cells can share a bucket, so test the item's own cell.
                    if(cellX[i]==x&&cellZ[i]==z&&(positions[i]-center).SquareLength<=reach){found[i>>6]|=1UL<<(i&63);hits++;if(i<least)least=i;if(i>most)most=i;}
            if(hits==0)return;
            // Most sidewalk and narrow collision queries find at most two items.
            // Both indices are already known, even if their bits share a word.
            if(hits<=2)
            {
                found[least>>6]=found[most>>6]=0;
                result.Add(least);
                if(hits==2)result.Add(most);
                return;
            }
            for(int w=least>>6;w<=most>>6;w++)
            {
                ulong bits=found[w];if(bits==0)continue;found[w]=0;
                for(int i=w<<6;bits!=0;i++,bits>>=1)
                {
                    // Jumps over empty stretches.
                    while((bits&255)==0){bits>>=8;i+=8;}
                    if((bits&1)!=0)result.Add(i);
                }
            }
        }
    }
}
