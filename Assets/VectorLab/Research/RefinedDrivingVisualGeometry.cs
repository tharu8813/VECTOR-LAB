using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Pure cosmetic geometry shared by the Unity preview and headless checks.
    // Wheel coordinates: +X axle, +Y up, +Z forward. No mass/contact changes.
    public static class RefinedDrivingVisualGeometry
    {
        public const float TireHalfWidth=.12f,VisualTrackOffset=.10f;
        public const int Segments=40;
        public sealed class WheelMesh
        {
            public readonly Vector3[] Vertices;
            public readonly int[][] Groups;
            internal WheelMesh(Vector3[] vertices,int[][] groups){Vertices=vertices;Groups=groups;}
        }
        // Original Sedan.json arches are centered at +/-1.24, span +/- .41.
        // Move the arch interval rigidly to +/-1.65, preserve nose/tail ends,
        // and continuously stretch/compress adjacent cosmetic body regions.
        // Never mutate the source asset used by the collision lab.
        public static Vector3 AlignBodyVertex(Vector3 source)
        {
            float z=Math.Abs(source.z);
            float aligned=z<=.83f?z*(1.24f/.83f):
                z<=1.65f?z+.41f:
                z<=2.266f?2.06f+(z-1.65f)*(.206f/.616f):z;
            return new Vector3(source.x,source.y,source.z<0?-aligned:aligned);
        }
        // Move only the first ten tire profile rings. Preserve the bead,
        // alloy and brake geometry; this is a radial cosmetic approximation.
        public const int TireVertexCount=10*Segments;
        public static void DeformTire(Vector3[] source,Vector3[] destination,float radius)
        {
            if(source==null||destination==null||source.Length!=destination.Length||
                source.Length<TireVertexCount||ReferenceEquals(source,destination)||
                !(radius>=.225f&&radius<=RefinedUnsprungSuspension.Radius))
                throw new ArgumentException("Invalid visual tire deformation");
            Array.Copy(source,destination,source.Length);
            if(radius==RefinedUnsprungSuspension.Radius)return;
            const float bead=.225f;
            float scale=(radius-bead)/(RefinedUnsprungSuspension.Radius-bead);
            for(int i=0;i<TireVertexCount;i++)
            {
                var p=source[i];
                float radial=(float)Math.Sqrt(p.y*p.y+p.z*p.z);
                if(radial<=bead)continue;
                float factor=(bead+(radial-bead)*scale)/radial;
                destination[i]=new Vector3(p.x,p.y*factor,p.z*factor);
            }
        }
        public static WheelMesh CreateWheel()
        {
            var v=new List<Vector3>();
            var groups=new[]{new List<int>(),new List<int>(),new List<int>()};
            // Closed tire cross-section, rounded shoulders and sidewalls.
            // The outer radius exactly matches the research tire radius.
            Ring(groups[0],new[]{(-.12f,.225f),(-.12f,.278f),(-.105f,.309f),(-.075f,RefinedUnsprungSuspension.Radius),
                (.075f,RefinedUnsprungSuspension.Radius),(.105f,.309f),(.12f,.278f),(.12f,.225f),(.092f,.225f),(-.092f,.225f)});
            // Alloy barrel and inner lip; both sides use the same geometry.
            Ring(groups[1],new[]{(-.113f,.195f),(-.113f,.228f),(.113f,.228f),(.113f,.195f),(.085f,.195f),(-.085f,.195f)});
            // Dark brake rotor and metallic center hub.
            Ring(groups[2],new[]{(-.025f,.032f),(-.025f,.172f),(.025f,.172f),(.025f,.032f)});
            Ring(groups[1],new[]{(-.119f,.012f),(-.119f,.063f),(.119f,.063f),(.119f,.012f)});
            for(int side=-1;side<=1;side+=2)
                for(int spoke=0;spoke<5;spoke++)
                {
                    double angle=spoke*2*Math.PI/5;
                    var radial=new Vector3(0,(float)Math.Cos(angle),(float)Math.Sin(angle));
                    var tangent=new Vector3(0,-radial.z,radial.y);
                    // A tapered raised spoke, double-sided closed solid.
                    Vector3 P(float x,float radius,float width)=>new Vector3(x,0,0)+radial*radius+tangent*width;
                    float inner=side*.073f,outer=side*.108f;
                    int start=v.Count;
                    v.Add(P(inner,.048f,-.022f));v.Add(P(inner,.202f,-.031f));
                    v.Add(P(inner,.202f,.031f));v.Add(P(inner,.048f,.022f));
                    v.Add(P(outer,.048f,-.022f));v.Add(P(outer,.202f,-.031f));
                    v.Add(P(outer,.202f,.031f));v.Add(P(outer,.048f,.022f));
                    var faces=new[]{0,3,2,1,4,5,6,7,0,1,5,4,1,2,6,5,2,3,7,6,3,0,4,7};
                    for(int q=0;q<faces.Length;q+=4)
                    {
                        int a=start+faces[q],b=start+faces[q+1],c=start+faces[q+2],d=start+faces[q+3];
                        // Faces above are oriented for +X outer face.
                        if(side<0){int swap=b;b=d;d=swap;}
                        Quad(groups[1],a,b,c,d);
                    }
                }
            return new WheelMesh(v.ToArray(),new[]{groups[0].ToArray(),groups[1].ToArray(),groups[2].ToArray()});
            void Quad(List<int> dst,int a,int b,int c,int d)
            {dst.Add(a);dst.Add(b);dst.Add(c);dst.Add(a);dst.Add(c);dst.Add(d);}
            void Ring(List<int> dst,(float x,float r)[] profile)
            {
                int start=v.Count;
                foreach(var p in profile)
                    for(int j=0;j<Segments;j++)
                    {
                        double angle=j*2*Math.PI/Segments;
                        v.Add(new Vector3(p.x,p.r*(float)Math.Cos(angle),p.r*(float)Math.Sin(angle)));
                    }
                for(int i=0;i<profile.Length;i++)
                    for(int j=0;j<Segments;j++)
                    {
                        int a=start+i*Segments+j,b=start+i*Segments+(j+1)%Segments;
                        int c=start+((i+1)%profile.Length)*Segments+(j+1)%Segments,d=start+((i+1)%profile.Length)*Segments+j;
                        Quad(dst,a,b,c,d);
                    }
            }
        }
    }
}
