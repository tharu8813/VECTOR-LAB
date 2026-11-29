using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Cosmetic displacement skinning of the existing sedan asset. No contact
    // geometry, mass, tearing or solver state changes. Rest offset is explicit.
    public sealed class RefinedSedanBinding
    {
        public const int Influences=8;
        public static readonly Vector3 AssetOffset=new Vector3(0,.7f,0);
        private readonly Vector3[] rest,anchors;
        private readonly int[,] ids;
        private readonly float[,] weights;
        private readonly Vector3[] displacements;
        public int VertexCount=>rest.Length;
        public int AnchorId(int vertex,int influence)=>ids[vertex,influence];
        public float Weight(int vertex,int influence)=>weights[vertex,influence];
        public Vector3 RestVertex(int i)=>rest[i];
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public RefinedSedanBinding(RefinedFrontChassis model,Vector3[] source)
        {
            if(model==null||!model.RefineCabinSkin||source==null||source.Length==0||source.Length>100000)
                throw new ArgumentException("Expected refined cabin and bounded sedan mesh");
            rest=new Vector3[source.Length];anchors=new Vector3[model.NodeCount];
            displacements=new Vector3[model.NodeCount];
            ids=new int[source.Length,Influences];weights=new float[source.Length,Influences];
            for(int i=0;i<anchors.Length;i++)anchors[i]=model.Node(i).Position;
            var distances=new float[Influences];
            for(int v=0;v<source.Length;v++)
            {
                rest[v]=source[v]+AssetOffset;
                if(!Finite(rest[v])||rest[v].sqrMagnitude>100)throw new ArgumentException("Invalid sedan vertex");
                for(int k=0;k<Influences;k++){distances[k]=float.PositiveInfinity;ids[v,k]=-1;}
                for(int n=0;n<anchors.Length;n++)
                {
                    // Exclude subframe/engine/transmission: cosmetic body must
                    // not follow detached internal powertrain nodes.
                    if(n>=IntegratedPowertrainChassis.LeftSubframe&&n<106)continue;
                    float d=(rest[v]-anchors[n]).sqrMagnitude;
                    int k=0;while(k<Influences&&d>=distances[k])k++;
                    if(k==Influences)continue;
                    for(int j=Influences-1;j>k;j--){distances[j]=distances[j-1];ids[v,j]=ids[v,j-1];}
                    distances[k]=d;ids[v,k]=n;
                }
                if(ids[v,Influences-1]<0)throw new InvalidOperationException("Insufficient anchors");
                if(distances[0]<=1e-12f){weights[v,0]=1;continue;}
                double sum=0;
                for(int k=0;k<Influences;k++)sum+=1.0/distances[k];
                for(int k=0;k<Influences;k++)weights[v,k]=(float)((1.0/distances[k])/sum);
            }
        }
        public void CopyVertices(NodeBeamSolver solver,Vector3[] destination)
        {
            if(solver==null||(solver.NodeCount!=anchors.Length&&solver.NodeCount!=anchors.Length+1))
                throw new ArgumentException("Mismatched sedan solver");
            CopyVertices(solver.Position,destination);
        }
        // Public pose seam permits deterministic geometry tests without mutating physics.
        public void CopyVertices(Func<int,Vector3> position,Vector3[] destination)
        {
            if(position==null||destination==null||destination.Length!=rest.Length)
                throw new ArgumentException("Invalid sedan pose buffer");
            for(int i=0;i<anchors.Length;i++)
            {
                if(i>=IntegratedPowertrainChassis.LeftSubframe&&i<106)continue;
                displacements[i]=position(i)-anchors[i];
                if(!Finite(displacements[i]))throw new InvalidOperationException("Nonfinite body displacement");
            }
            for(int v=0;v<rest.Length;v++)
            {
                Vector3 delta=Vector3.zero;
                for(int k=0;k<Influences;k++)delta+=displacements[ids[v,k]]*weights[v,k];
                destination[v]=rest[v]+delta;
                if(!Finite(destination[v]))throw new InvalidOperationException("Nonfinite sedan vertex");
            }
        }
    }

    [Serializable]
    public sealed class RefinedSedanAsset
    {
        [Serializable] public sealed class Panel
        {
            public Paint color;
            public int[] indices;
        }
        [Serializable] public struct Paint { public float r,g,b,a; }
        public Vector3[] vertices;
        public Panel[] panels;
        public static RefinedSedanAsset Parse(string json)
        {
#if UNITY_5_3_OR_NEWER
            var asset=JsonUtility.FromJson<RefinedSedanAsset>(json);
#else
            var asset=System.Text.Json.JsonSerializer.Deserialize<RefinedSedanAsset>(json,
                new System.Text.Json.JsonSerializerOptions{IncludeFields=true});
#endif
            if(asset==null||asset.vertices==null||asset.vertices.Length==0||asset.vertices.Length>100000||
                asset.panels==null||asset.panels.Length==0||asset.panels.Length>64)
                throw new ArgumentException("Invalid sedan asset");
            foreach(var p in asset.panels)
            {
                if(p==null||p.indices==null||p.indices.Length==0||p.indices.Length%3!=0)
                    throw new ArgumentException("Invalid sedan panel");
                foreach(int i in p.indices)if(i<0||i>=asset.vertices.Length)throw new ArgumentException("Invalid sedan triangle index");
                foreach(float c in new[]{p.color.r,p.color.g,p.color.b,p.color.a})
                    if(float.IsNaN(c)||float.IsInfinity(c)||c<0||c>1)throw new ArgumentException("Invalid sedan paint");
            }
            return asset;
        }
    }
}
