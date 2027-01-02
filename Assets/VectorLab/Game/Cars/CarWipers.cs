#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // The two wipers of an imported car, laid on its windscreen as it is bent now:
    // rubber lip and spoiler, the arm beside it with its hinge, the clip and the cap on the axle.
    internal sealed class CarWipers
    {
        // Across the blade and off the glass, m.
        private static readonly float[,] Rubber={{-.0014f,.0005f},{-.0024f,.0050f},{-.0085f,.0066f},{-.0080f,.0092f},{-.0015f,.0165f},{.0035f,.0125f},{.0082f,.0078f},{.0024f,.0050f},{.0014f,.0005f}},
            Bar={{-1,-.45f},{-.72f,.55f},{-.38f,1},{.38f,1},{.72f,.55f},{1,-.45f},{.6f,-1},{-.6f,-1}};
        // Share of the length, beside the line, off the glass, and half its size across and up.
        private static readonly float[,] Arm={{-.012f,0,.017f,.0125f,.0065f},{.045f,-.002f,.019f,.0125f,.0065f},{.130f,-.006f,.021f,.0118f,.0068f},{.142f,-.007f,.022f,.0135f,.0080f},{.172f,-.008f,.023f,.0135f,.0080f},{.184f,-.009f,.024f,.0085f,.0050f},{.300f,-.013f,.026f,.0070f,.0040f},{.420f,-.012f,.025f,.0062f,.0036f},{.500f,-.006f,.022f,.0060f,.0036f},{.560f,0,.019f,.0060f,.0036f}},
            Clip={{.505f,0,.0125f,.0085f,.0050f},{.512f,0,.0140f,.0102f,.0070f},{.598f,0,.0140f,.0102f,.0070f},{.608f,0,.0125f,.0080f,.0045f}};
        private const int Steps=16,Round=16;
        private const float CapRadius=.0185f;
        private readonly WindscreenMap glass;
        private readonly CarBodySkin skin;
        private readonly Mesh mesh;
        private readonly GameObject item;
        private readonly Vector3[] vertices;
        private float drawn=-1;
        private long bends=-1;
        private int at;
        public CarWipers(WindscreenMap glass,CarBodySkin skin,Transform pane,Material material)
        {
            this.glass=glass;this.skin=skin;var indices=new List<int>();int count=0;
            void Tube(int rings,int ring)
            {
                for(int r=0;r<rings-1;r++)for(int k=0;k<ring;k++)
                {int a=count+r*ring+k,b=count+r*ring+(k+1)%ring;indices.AddRange(new[]{a,b,a+ring,b,b+ring,a+ring});}
                for(int k=1;k<ring-1;k++){indices.AddRange(new[]{count,count+k+1,count+k});int e=count+(rings-1)*ring;indices.AddRange(new[]{e,e+k,e+k+1});}
                count+=rings*ring;
            }
            for(int w=0;w<2;w++){Tube(Steps+1,Rubber.GetLength(0));Tube(Arm.GetLength(0),Bar.GetLength(0));Tube(Clip.GetLength(0),Bar.GetLength(0));Tube(4,Round);}
            vertices=new Vector3[count];
            mesh=new Mesh{name="Car wipers"};mesh.MarkDynamic();mesh.vertices=vertices;mesh.SetTriangles(indices,0);
            item=new GameObject("Car wipers"){layer=CarView.Layer};item.transform.SetParent(pane,false);
            item.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=item.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // The place on the glass, the way off it and to the side of the blade.
        private void Frame(CarControls.Blade blade,float sweep,float share,out Vector3 p,out Vector3 n,out Vector3 side)
        {
            blade.At(sweep,share,out float u,out float v);glass.At(u,v,skin.Vertices,skin.Normals,out p,out n);
            blade.At(sweep,share+.03f,out u,out v);glass.At(u,v,skin.Vertices,skin.Normals,out var next,out _);
            if(n.y<0)n=-n;side=Vector3.Cross(n,next-p).normalized;
        }
        private void Bars(CarControls.Blade blade,float sweep,float[,] rows,int way)
        {
            for(int i=0;i<rows.GetLength(0);i++)
            {
                Frame(blade,sweep,rows[i,0],out var p,out var n,out var side);
                for(int k=0;k<Bar.GetLength(0);k++)vertices[at++]=p+side*(way*rows[i,1]+Bar[k,0]*rows[i,3])+n*(rows[i,2]+Bar[k,1]*rows[i,4]);
            }
        }
        public void Pose(float sweep)
        {
            if(sweep==drawn&&skin.Bends==bends)return;
            drawn=sweep;bends=skin.Bends;at=0;
            for(int w=0;w<2;w++)
            {
                var blade=CarControls.Blades[w];
                for(int i=0;i<=Steps;i++)
                {
                    float t=(float)i/Steps,end=Math.Min(1,Math.Min(t,1-t)*Steps/1.5f+.45f);
                    Frame(blade,sweep,CarControls.Rubber+(1-CarControls.Rubber)*t,out var p,out var n,out var side);
                    for(int k=0;k<Rubber.GetLength(0);k++)vertices[at++]=p+side*(Rubber[k,0]*end)+n*(Rubber[k,1]*(k==0||k==8?1:end));
                }
                // The arm lies below its blade when both rest.
                Bars(blade,sweep,Arm,1);Bars(blade,sweep,Clip,1);
                Frame(blade,sweep,0,out var foot,out var up,out var across);var along=Vector3.Cross(across,up);
                for(int r=0;r<4;r++)for(int k=0;k<Round;k++)
                {
                    double a=-2*Math.PI*k/Round;float wide=r==0?1:r==1?1:r==2?.86f:.5f,high=r==0?-.004f:r==1?.021f:r==2?.0265f:.028f;
                    vertices[at++]=foot+(across*(float)Math.Cos(a)+along*(float)Math.Sin(a))*(CapRadius*wide)+up*high;
                }
            }
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        public void Release(){UnityEngine.Object.Destroy(mesh);}
    }
}
#endif
