using System;
using System.Runtime.CompilerServices;

namespace VectorLab.Game.Traffic
{
    // The town works out millions of these each second, so every small step is put in place instead of being called.
    // Ground plane vector in metres. X is east (Unity x), Z is north (Unity z).
    public readonly struct TrafficVector:IEquatable<TrafficVector>
    {
        public readonly double X,Z;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public TrafficVector(double x,double z){X=x;Z=z;}
        public double Length{[MethodImpl(MethodImplOptions.AggressiveInlining)]get=>Math.Sqrt(X*X+Z*Z);}
        public double SquareLength{[MethodImpl(MethodImplOptions.AggressiveInlining)]get=>X*X+Z*Z;}
        public TrafficVector Normalized{[MethodImpl(MethodImplOptions.AggressiveInlining)]get{double l=Length;return l>1e-9?new TrafficVector(X/l,Z/l):new TrafficVector(0,1);}}
        // Points to the left of this direction, seen from above.
        public TrafficVector Left{[MethodImpl(MethodImplOptions.AggressiveInlining)]get=>new TrafficVector(-Z,X);}
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public static TrafficVector operator +(TrafficVector a,TrafficVector b)=>new TrafficVector(a.X+b.X,a.Z+b.Z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public static TrafficVector operator -(TrafficVector a,TrafficVector b)=>new TrafficVector(a.X-b.X,a.Z-b.Z);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public static TrafficVector operator *(TrafficVector a,double k)=>new TrafficVector(a.X*k,a.Z*k);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public static double Dot(TrafficVector a,TrafficVector b)=>a.X*b.X+a.Z*b.Z;
        // Positive when b points to the left of a.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public static double Cross(TrafficVector a,TrafficVector b)=>a.X*b.Z-a.Z*b.X;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public static TrafficVector Lerp(TrafficVector a,TrafficVector b,double t)=>a+(b-a)*t;
        // Angle in radians, counter-clockwise from +X.
        public static TrafficVector FromAngle(double angle)=>new TrafficVector(Math.Cos(angle),Math.Sin(angle));
        public double Angle=>Math.Atan2(Z,X);
        // Without these a comparison puts both on the heap first.
        public bool Equals(TrafficVector o)=>X.Equals(o.X)&&Z.Equals(o.Z);
        public override bool Equals(object o)=>o is TrafficVector v&&Equals(v);
        public override int GetHashCode()=>X.GetHashCode()*397^Z.GetHashCode();
    }

    public static class TrafficMath
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]public static double Clamp(double x,double low,double high)=>x<low?low:x>high?high:x;

        // Shortest time to cover a distance from speed v at acceleration a, never above top.
        public static double TravelTime(double distance,double v,double a,double top)
        {
            if(distance<=0)return 0;
            if(v>=top||a<=0)return distance/Math.Max(v>=top?v:Math.Max(v,.1),.1);
            double reach=(top*top-v*v)/(2*a);
            if(reach>=distance)return (Math.Sqrt(v*v+2*a*distance)-v)/a;
            return (top-v)/a+(distance-reach)/top;
        }
    }

    // SplitMix64. System.Random may differ between Unity's runtime and .NET,
    // and a seed must mean the same traffic in both.
    public sealed class TrafficRandom
    {
        private ulong state;
        public TrafficRandom(int seed){state=unchecked((ulong)seed*0x9E3779B97F4A7C15UL+0x1234567UL);}
        public ulong NextBits()
        {
            unchecked
            {
                state+=0x9E3779B97F4A7C15UL;ulong z=state;
                z=(z^(z>>30))*0xBF58476D1CE4E5B9UL;z=(z^(z>>27))*0x94D049BB133111EBUL;
                return z^(z>>31);
            }
        }
        public double Next()=>(NextBits()>>11)*(1.0/(1UL<<53));
        public double Range(double low,double high)=>low+(high-low)*Next();
        public int Index(int count)=>(int)(Next()*count);
    }
}
