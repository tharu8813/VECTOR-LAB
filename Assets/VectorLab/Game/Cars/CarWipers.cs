#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The two wipers of an imported car, laid on its windscreen as it is bent now.
    internal sealed class CarWipers
    {
        private const int Steps=10,Ring=4;
        private readonly WindscreenMap glass;
        private readonly CarBodySkin skin;
        private readonly Mesh mesh;
        private readonly GameObject item;
        private readonly Vector3[] vertices;
        private float drawn=-1;
        private long bends=-1;
        public CarWipers(WindscreenMap glass,CarBodySkin skin,Transform pane,Material material)
        {
            this.glass=glass;this.skin=skin;
            int rings=2*(Steps+1+2);vertices=new Vector3[rings*Ring];
            var indices=new System.Collections.Generic.List<int>();
            void Tube(int first,int count)
            {
                for(int r=0;r<count-1;r++)for(int k=0;k<Ring;k++)
                {int a=(first+r)*Ring+k,b=(first+r)*Ring+(k+1)%Ring;indices.AddRange(new[]{a,b,a+Ring,b,b+Ring,a+Ring});}
                foreach(int r in new[]{first,first+count-1}){int a=r*Ring;indices.AddRange(new[]{a,a+1,a+2,a,a+2,a+3});}
            }
            for(int w=0;w<2;w++){Tube(w*(Steps+3),Steps+1);Tube(w*(Steps+3)+Steps+1,2);}
            mesh=new Mesh{name="Car wipers"};mesh.MarkDynamic();mesh.vertices=vertices;mesh.SetTriangles(indices,0);
            item=new GameObject("Car wipers");item.transform.SetParent(pane,false);
            item.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=item.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void Pose(float sweep)
        {
            if(sweep==drawn&&skin.Bends==bends)return;
            drawn=sweep;bends=skin.Bends;
            for(int w=0;w<2;w++)
            {
                var blade=CarControls.Blades[w];int first=w*(Steps+3);
                void Place(int ring,float share,float lift,float half,float tall)
                {
                    blade.At(sweep,share,out float u,out float v);glass.At(u,v,skin.Vertices,skin.Normals,out var p,out var n);
                    blade.At(sweep,share+.02f,out u,out v);glass.At(u,v,skin.Vertices,skin.Normals,out var next,out _);
                    if(n.y<0)n=-n;
                    var side=Vector3.Cross(n,next-p).normalized*half;p+=n*lift;int at=(first+ring)*Ring;
                    vertices[at]=p-side;vertices[at+1]=p-side*.6f+n*tall;vertices[at+2]=p+side*.6f+n*tall;vertices[at+3]=p+side;
                }
                for(int i=0;i<=Steps;i++)Place(i,CarControls.Rubber+(1-CarControls.Rubber)*i/Steps,.002f,.0065f,.013f);
                // The arm presses on the middle of the blade.
                Place(Steps+1,-.04f,.010f,.011f,.014f);Place(Steps+2,.58f,.016f,.007f,.010f);
            }
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        public void Release(){UnityEngine.Object.Destroy(mesh);}
    }
}
#endif
