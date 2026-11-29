using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Sweep-and-prune over sphere bounds spanning the entire remaining drift.
    // Rebuilt after each event; sorted pair keys preserve the reference tie order.
    public sealed class SweptContactBroadphase
    {
        public const int MaximumCandidates=2000000;
        private readonly float[] radii;
        private readonly Entry[] entries;
        private readonly List<long> pairs=new List<long>();
        private readonly EntryComparer[] comparers={new EntryComparer(0),new EntryComparer(1),new EntryComparer(2)};
        public long AxisChecks { get; private set; }

        private struct Entry
        {
            public int Id;
            public double X0,Y0,Z0,X1,Y1,Z1;
            public double Low(int a)=>a==0?X0:a==1?Y0:Z0;
            public double High(int a)=>a==0?X1:a==1?Y1:Z1;
        }
        private sealed class EntryComparer:IComparer<Entry>
        {
            private readonly int axis;
            public EntryComparer(int axis) { this.axis=axis; }
            public int Compare(Entry a,Entry b)
            {
                int c=a.Low(axis).CompareTo(b.Low(axis));
                return c!=0?c:a.Id.CompareTo(b.Id);
            }
        }
        public SweptContactBroadphase(float[] nodeRadii)
        {
            if(nodeRadii==null||nodeRadii.Length>8192) throw new ArgumentException("Invalid swept node count.");
            radii=(float[])nodeRadii.Clone();
            entries=new Entry[radii.Length];
            foreach(float r in radii)
                if(!Finite(r)||r<0) throw new ArgumentException("Invalid swept radius.");
        }

        // Pad for single-precision relative velocity subtraction and drift
        // multiplication in the narrowphase. This is a conservative practical
        // margin within the float research envelope, not exact arithmetic.
        private static (double Low,double High) Interval(float p,float v,float radius,float seconds)
        {
            double drift=(double)v*seconds, end=p+drift;
            double pad=1e-8+8*1.1920928955078125e-7*(Math.Abs((double)p)+Math.Abs(drift)+radius);
            return (Math.Min(p,end)-radius-pad,Math.Max(p,end)+radius+pad);
        }
        public IReadOnlyList<long> Build(Vector3[] positions,Vector3[] velocities,float seconds)
        {
            if(positions==null||velocities==null||positions.Length!=radii.Length||
                velocities.Length!=radii.Length||!Finite(seconds)||seconds<0)
                throw new ArgumentException("Invalid swept broadphase state.");
            pairs.Clear(); AxisChecks=0;
            int count=0;
            double minX=double.PositiveInfinity,minY=minX,minZ=minX;
            double maxX=double.NegativeInfinity,maxY=maxX,maxZ=maxX;
            for(int i=0;i<radii.Length;i++)
            {
                if(radii[i]==0) continue;
                var p=positions[i]; var v=velocities[i];
                if(!Finite(p)||!Finite(v)) throw new ArgumentException("Nonfinite swept state.");
                var x=Interval(p.x,v.x,radii[i],seconds);
                var y=Interval(p.y,v.y,radii[i],seconds);
                var z=Interval(p.z,v.z,radii[i],seconds);
                entries[count++]=new Entry{Id=i,X0=x.Low,X1=x.High,Y0=y.Low,Y1=y.High,Z0=z.Low,Z1=z.High};
                double cx=(x.Low+x.High)*.5,cy=(y.Low+y.High)*.5,cz=(z.Low+z.High)*.5;
                minX=Math.Min(minX,cx);maxX=Math.Max(maxX,cx);
                minY=Math.Min(minY,cy);maxY=Math.Max(maxY,cy);
                minZ=Math.Min(minZ,cz);maxZ=Math.Max(maxZ,cz);
            }
            if(count<2) return pairs;
            int axis=0;
            double span=maxX-minX;
            if(maxY-minY>span) { axis=1;span=maxY-minY; }
            if(maxZ-minZ>span) axis=2;
            Array.Sort(entries,0,count,comparers[axis]);
            for(int i=0;i<count;i++)
            {
                Entry a=entries[i];
                for(int j=i+1;j<count;j++)
                {
                    Entry b=entries[j];
                    if(b.Low(axis)>a.High(axis)) break;
                    AxisChecks++;
                    if(a.X0>b.X1||b.X0>a.X1||a.Y0>b.Y1||b.Y0>a.Y1||a.Z0>b.Z1||b.Z0>a.Z1) continue;
                    if(pairs.Count>=MaximumCandidates)
                        throw new InvalidOperationException("Swept candidate budget exceeded; reset and refine the step.");
                    int low=Math.Min(a.Id,b.Id),high=Math.Max(a.Id,b.Id);
                    pairs.Add(((long)low<<32)|(uint)high);
                }
            }
            pairs.Sort();
            return pairs;
        }
        private static bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
    }
}
