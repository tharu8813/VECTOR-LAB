using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Smooth analytic height field. Local tangent-plane approximation for a
    // spherical tire, not a triangle mesh or exact closest-point query.
    public sealed class RefinedSpatialRoad
    {
        public enum Profile { Flat, Grade, Bank, Ripple }
        public Profile Shape { get; }
        public float Amplitude { get; }
        public float Wavelength { get; }
        public float Grip { get; }
        public readonly struct Sample
        {
            public readonly Vector3 Point,Normal;
            public readonly float Grip;
            public Sample(Vector3 point,Vector3 normal,float grip)
            {Point=point;Normal=normal;Grip=grip;}
        }
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        public RefinedSpatialRoad(Profile shape=Profile.Flat,float amplitude=0,float wavelength=8,float grip=1)
        {
            if((int)shape<0||(int)shape>3||!Finite(amplitude)||Math.Abs(amplitude)>.5f||
                !Finite(wavelength)||wavelength<4||wavelength>100||!Finite(grip)||grip<0||grip>2)
                throw new ArgumentException("Invalid spatial road");
            Shape=shape;Amplitude=amplitude;Wavelength=wavelength;Grip=grip;
        }
        public Sample At(Vector3 position)
        {
            if(!Finite(position.x)||!Finite(position.y)||!Finite(position.z))throw new ArgumentException("Invalid road query");
            float height=0,dx=0,dz=0;
            switch(Shape)
            {
                case Profile.Grade:height=Amplitude*position.z;dz=Amplitude;break;
                case Profile.Bank:height=Amplitude*position.x;dx=Amplitude;break;
                case Profile.Ripple:
                    float k=2*Mathf.PI/Wavelength;
                    height=Amplitude*Mathf.Sin(k*position.z)*Mathf.Cos(k*position.x);
                    dx=-Amplitude*k*Mathf.Sin(k*position.z)*Mathf.Sin(k*position.x);
                    dz=Amplitude*k*Mathf.Cos(k*position.z)*Mathf.Cos(k*position.x);
                    break;
            }
            if(!Finite(height)||!Finite(dx)||!Finite(dz))throw new InvalidOperationException("Invalid road surface");
            return new Sample(new Vector3(position.x,height,position.z),new Vector3(-dx,1,-dz).normalized,Grip);
        }
    }
}
