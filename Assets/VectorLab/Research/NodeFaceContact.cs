using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Explicit two-sided sphere/triangle interior contacts only.
    // Edges, vertices, face crossing and continuous collision are not covered.
    public static class NodeFaceContact
    {
        public readonly struct Spec
        {
            public readonly int Node,A,B,C;
            public readonly float Restitution,BounceThreshold;
            public Spec(int node,int a,int b,int c,float restitution=0,float bounceThreshold=.2f)
            {Node=node;A=a;B=b;C=c;Restitution=restitution;BounceThreshold=bounceThreshold;}
            internal void Validate(int count)
            {
                if(Node<0||Node>=count||A<0||A>=count||B<0||B>=count||C<0||C>=count||
                    Node==A||Node==B||Node==C||A==B||B==C||C==A||
                    !Finite(Restitution)||Restitution<0||Restitution>1||!Finite(BounceThreshold)||BounceThreshold<0)
                    throw new ArgumentException("Invalid explicit face contact.");
            }
        }
        public readonly struct Geometry
        {
            public readonly Vector3 Normal,Weights;
            public readonly float Distance;
            public Geometry(Vector3 normal,Vector3 weights,float distance)
            {Normal=normal;Weights=weights;Distance=distance;}
        }
        // Orthogonal projection in the triangle plane; barycentric weights
        // define the contact point and distribute impulse to moving vertices.
        public static bool TryGeometry(Vector3 p,Vector3 a,Vector3 b,Vector3 c,out Geometry geometry)
        {
            geometry=default;
            Vector3 ab=b-a,ac=c-a,ap=p-a;
            Vector3 cross=Vector3.Cross(ab,ac);
            double aa=Dot(ab,ab),bb=Dot(ac,ac),abac=Dot(ab,ac);
            double determinant=Dot(cross,cross);
            if(double.IsNaN(determinant)||double.IsInfinity(determinant)||
                determinant<1e-16||determinant<1e-10*aa*bb)
                throw new InvalidOperationException("Degenerate triangle contact face; reset required.");
            Vector3 normal=cross/(float)Math.Sqrt(determinant);
            double u=(Dot(ap,ab)*bb-Dot(ap,ac)*abac)/determinant;
            double v=(Dot(ap,ac)*aa-Dot(ap,ab)*abac)/determinant;
            double w=1-u-v;
            if(double.IsNaN(u)||double.IsInfinity(u)||double.IsNaN(v)||double.IsInfinity(v))
                throw new InvalidOperationException("Nonfinite triangle contact projection.");
            if(u<0||v<0||w<0)return false;
            float distance=Vector3.Dot(ap,normal);
            if(!Finite(distance))throw new InvalidOperationException("Nonfinite triangle contact distance.");
            geometry=new Geometry(normal,new Vector3((float)w,(float)u,(float)v),distance);
            return true;
        }
        private static double Dot(Vector3 a,Vector3 b)=>(double)a.x*b.x+(double)a.y*b.y+(double)a.z*b.z;
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
    }
}
