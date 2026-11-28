// Standalone research harness ONLY. Never place in Assets or a Unity assembly.
// Approximate Unity float math semantics; not an implementation of Unity/PhysX.
using System;
namespace UnityEngine
{
    public struct Vector3 : IEquatable<Vector3>
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 zero=>new Vector3(0,0,0);
        public static Vector3 one=>new Vector3(1,1,1);
        public static Vector3 right=>new Vector3(1,0,0);
        public static Vector3 left=>new Vector3(-1,0,0);
        public static Vector3 up=>new Vector3(0,1,0);
        public static Vector3 down=>new Vector3(0,-1,0);
        public static Vector3 forward=>new Vector3(0,0,1);
        public static Vector3 back=>new Vector3(0,0,-1);
        public float this[int i]
        {
            get=>i switch{0=>x,1=>y,2=>z,_=>throw new IndexOutOfRangeException()};
            set{switch(i){case 0:x=value;break;case 1:y=value;break;case 2:z=value;break;default:throw new IndexOutOfRangeException();}}
        }
        public float sqrMagnitude=>x*x+y*y+z*z;
        public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized {get{float m=magnitude;return m>1e-5f?this/m:zero;}}
        public void Normalize(){this=normalized;}
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator -(Vector3 a)=>new Vector3(-a.x,-a.y,-a.z);
        public static Vector3 operator *(Vector3 a,float s)=>new Vector3(a.x*s,a.y*s,a.z*s);
        public static Vector3 operator *(float s,Vector3 a)=>a*s;
        public static Vector3 operator /(Vector3 a,float s)=>new Vector3(a.x/s,a.y/s,a.z/s);
        public static bool operator ==(Vector3 a,Vector3 b)=>(a-b).sqrMagnitude<9.99999944e-11f;
        public static bool operator !=(Vector3 a,Vector3 b)=>!(a==b);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
        public static float Angle(Vector3 a,Vector3 b)
        {
            float d=MathF.Sqrt(a.sqrMagnitude*b.sqrMagnitude);
            return d<1e-15f?0:MathF.Acos(Mathf.Clamp(Dot(a,b)/d,-1,1))*Mathf.Rad2Deg;
        }
        public bool Equals(Vector3 b)=>x.Equals(b.x)&&y.Equals(b.y)&&z.Equals(b.z);
        public override bool Equals(object o)=>o is Vector3 b&&Equals(b);
        public override int GetHashCode()=>HashCode.Combine(x,y,z);
        public override string ToString()=>FormattableString.Invariant($"({x:R},{y:R},{z:R})");
    }
    public static class Mathf
    {
        public const float PI=3.14159274f;
        public const float Deg2Rad=PI/180f,Rad2Deg=180f/PI;
        public static float Abs(float x)=>MathF.Abs(x);
        public static float Max(float a,float b)=>MathF.Max(a,b);
        public static float Min(float a,float b)=>MathF.Min(a,b);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static float Sqrt(float x)=>MathF.Sqrt(x);
        public static float Exp(float x)=>MathF.Exp(x);
        public static float Sign(float x)=>x>=0?1f:-1f;
        public static float Clamp(float x,float lo,float hi)=>x<lo?lo:x>hi?hi:x;
        public static float Clamp01(float x)=>Clamp(x,0,1);
        public static float Atan2(float y,float x)=>MathF.Atan2(y,x);
    }
    public readonly struct Quaternion
    {
        private readonly Vector3 axis;
        private readonly float angle;
        private Quaternion(float angle,Vector3 axis){this.angle=angle;this.axis=axis;}
        public static Quaternion AngleAxis(float degrees,Vector3 axis)=>new Quaternion(degrees*Mathf.Deg2Rad,axis.normalized);
        public static Vector3 operator *(Quaternion q,Vector3 v)
        {
            if(q.axis.sqrMagnitude==0)return v;
            float c=MathF.Cos(q.angle),s=MathF.Sin(q.angle);
            return v*c+Vector3.Cross(q.axis,v)*s+q.axis*(Vector3.Dot(q.axis,v)*(1-c));
        }
    }
    public static class Debug
    {
        public static void Log(object message)=>Console.WriteLine(message);
        public static void LogWarning(object message)=>Console.WriteLine("WARNING: "+message);
    }
}
