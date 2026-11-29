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
        private readonly Vector3[] displacements,current,offsets;
        private readonly Frame restFrame;
        private readonly int[] vertexComponents;
        private readonly int[] roots,frameA,frameB;
        private readonly Frame[] componentRestFrames,componentCurrentFrames;
        private readonly bool[] componentFrameValid;
        public int DetachedRotationFrames { get; private set; }
        public bool ComponentRotationValid(int component)=>componentFrameValid[component];
        public int VertexComponent(int vertex)=>vertexComponents[vertex];
        public bool ComponentFilteringActive { get; private set; }
        public bool RotationAware { get; }
        // Experimental local correction; global/fragment mode remains the default.
        public bool LocalRotationAware { get; set; }
        public int LocalRotationVertices { get; private set; }
        public bool RotationFrameValid { get; private set; }
        private readonly struct Frame
        {
            public readonly Vector3 Right,Up,Forward;
            public Frame(Vector3 right,Vector3 up,Vector3 forward){Right=right;Up=up;Forward=forward;}
            public Vector3 RotateFrom(Frame source,Vector3 v)=>Right*Vector3.Dot(source.Right,v)+Up*Vector3.Dot(source.Up,v)+Forward*Vector3.Dot(source.Forward,v);
            public bool Same(Frame other)=>Right.Equals(other.Right)&&Up.Equals(other.Up)&&Forward.Equals(other.Forward);
        }
        // A common body frame from the five structural cabin rings. Using
        // the same frame for all vertices avoids different corrections at seams.
        private static bool TryFrame(Vector3[] p,out Frame frame)
        {
            frame=default;
            Vector3 lateral=Vector3.zero,longitudinal=Vector3.zero;
            for(int ring=0;ring<5;ring++)
            {
                int i=ring*7;
                lateral+=p[i+1]-p[i]+p[i+3]-p[i+2];
            }
            for(int i=0;i<7;i++)longitudinal+=p[28+i]-p[i];
            if(!Finite(lateral)||!Finite(longitudinal)||lateral.sqrMagnitude<1e-8f||longitudinal.sqrMagnitude<1e-8f)return false;
            Vector3 right=lateral.normalized;
            Vector3 forward=longitudinal-right*Vector3.Dot(longitudinal,right);
            // Reject nearly parallel or collapsed axes, not merely zero length.
            if(!Finite(forward)||forward.sqrMagnitude<Mathf.Max(1e-8f,1e-4f*longitudinal.sqrMagnitude))return false;
            forward=forward.normalized;
            Vector3 up=Vector3.Cross(forward,right).normalized;
            forward=Vector3.Cross(right,up).normalized;
            if(!Finite(up)||!Finite(forward)||up.sqrMagnitude<.99f||forward.sqrMagnitude<.99f)return false;
            frame=new Frame(right,up,forward);return true;
        }
        private static bool Exterior(int i)=>i<IntegratedPowertrainChassis.LeftSubframe||i>=106;
        private static bool TryAxes(Vector3 a,Vector3 b,out Frame frame)
        {
            frame=default;
            if(!Finite(a)||!Finite(b)||!Finite(a.sqrMagnitude)||!Finite(b.sqrMagnitude)||
                a.sqrMagnitude<1e-8f||b.sqrMagnitude<1e-8f)return false;
            var right=a.normalized;
            var forward=b-right*Vector3.Dot(b,right);
            if(!Finite(forward)||forward.sqrMagnitude<Mathf.Max(1e-8f,1e-4f*b.sqrMagnitude))return false;
            forward=forward.normalized;
            var up=Vector3.Cross(forward,right).normalized;
            forward=Vector3.Cross(right,up).normalized;
            if(!Finite(up)||!Finite(forward)||up.sqrMagnitude<.99f||forward.sqrMagnitude<.99f)return false;
            frame=new Frame(right,up,forward);return true;
        }
        // Choose a deterministic, well-spaced rest triangle for each detached
        // exterior component. The same anchors define its live frame; no
        // current-position reselection that could cause orientation jumps.
        private void RefreshDetachedFrames(RefinedComponentGraph graph)
        {
            DetachedRotationFrames=0;Array.Clear(componentFrameValid,0,componentFrameValid.Length);
            if(!RotationAware||!ComponentFilteringActive)return;
            for(int i=0;i<anchors.Length;i++){roots[i]=-1;frameA[i]=-1;frameB[i]=-1;}
            for(int i=0;i<anchors.Length;i++)
            {
                if(!Exterior(i))continue;
                int c=graph.ComponentOf(i);
                if(c!=graph.MainComponent&&roots[c]<0)roots[c]=i;
            }
            for(int c=0;c<anchors.Length;c++)
            {
                int root=roots[c];if(root<0)continue;
                float best=0;
                for(int i=0;i<anchors.Length;i++)
                {
                    if(!Exterior(i)||graph.ComponentOf(i)!=c)continue;
                    float d=(anchors[i]-anchors[root]).sqrMagnitude;
                    if(d>best){best=d;frameA[c]=i;}
                }
                if(frameA[c]<0||best<1e-8f)continue;
                var axis=anchors[frameA[c]]-anchors[root];
                best=0;
                for(int i=0;i<anchors.Length;i++)
                {
                    if(!Exterior(i)||graph.ComponentOf(i)!=c)continue;
                    float area=Vector3.Cross(axis,anchors[i]-anchors[root]).sqrMagnitude;
                    if(area>best){best=area;frameB[c]=i;}
                }
                if(frameB[c]<0)continue;
                var other=anchors[frameB[c]]-anchors[root];
                if(!TryAxes(axis,other,out componentRestFrames[c]))continue;
                var liveA=current[frameA[c]]-current[root];
                var liveB=current[frameB[c]]-current[root];
                // Collapsed geometry cannot supply a meaningful orientation.
                if(liveA.sqrMagnitude<axis.sqrMagnitude*1e-4f||liveB.sqrMagnitude<other.sqrMagnitude*1e-4f)continue;
                if(!TryAxes(liveA,liveB,out componentCurrentFrames[c]))continue;
                componentFrameValid[c]=true;DetachedRotationFrames++;
            }
        }
        // A vertex-local frame uses only positive-weight anchors in the
        // owning component. Deterministic rest selection avoids switching
        // orientation references as the pose moves. Never mix fragments.
        private bool TryLocalFrame(int vertex,int component,RefinedComponentGraph graph,
            out Frame source,out Frame target)
        {
            source=target=default;
            int root=ids[vertex,0],a=-1,b=-1;
            float best=0;
            for(int k=1;k<Influences;k++)
            {
                int n=ids[vertex,k];
                if(weights[vertex,k]<=0||(ComponentFilteringActive&&graph.ComponentOf(n)!=component))continue;
                float d=(anchors[n]-anchors[root]).sqrMagnitude;
                if(d>best){best=d;a=n;}
            }
            if(a<0||best<1e-8f)return false;
            var axis=anchors[a]-anchors[root];best=0;
            for(int k=1;k<Influences;k++)
            {
                int n=ids[vertex,k];
                if(n==a||weights[vertex,k]<=0||(ComponentFilteringActive&&graph.ComponentOf(n)!=component))continue;
                float area=Vector3.Cross(axis,anchors[n]-anchors[root]).sqrMagnitude;
                if(area>best){best=area;b=n;}
            }
            if(b<0)return false;
            var other=anchors[b]-anchors[root];
            if(!TryAxes(axis,other,out source))return false;
            var liveA=current[a]-current[root];var liveB=current[b]-current[root];
            if(liveA.sqrMagnitude<axis.sqrMagnitude*1e-4f||liveB.sqrMagnitude<other.sqrMagnitude*1e-4f||
                Vector3.Cross(liveA,liveB).sqrMagnitude<best*1e-4f)return false;
            return TryAxes(liveA,liveB,out target);
        }
        public int VertexCount=>rest.Length;
        public int AnchorId(int vertex,int influence)=>ids[vertex,influence];
        public float Weight(int vertex,int influence)=>weights[vertex,influence];
        public Vector3 RestVertex(int i)=>rest[i];
        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        private static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        public RefinedSedanBinding(RefinedFrontChassis model,Vector3[] source,bool rotationAware=false)
        {
            if(model==null||!model.RefineCabinSkin||source==null||source.Length==0||source.Length>100000)
                throw new ArgumentException("Expected refined cabin and bounded sedan mesh");
            rest=new Vector3[source.Length];anchors=new Vector3[model.NodeCount];
            displacements=new Vector3[model.NodeCount];current=new Vector3[model.NodeCount];offsets=new Vector3[source.Length];
            RotationAware=rotationAware;vertexComponents=new int[source.Length];
            roots=new int[model.NodeCount];frameA=new int[model.NodeCount];frameB=new int[model.NodeCount];
            componentRestFrames=new Frame[model.NodeCount];componentCurrentFrames=new Frame[model.NodeCount];componentFrameValid=new bool[model.NodeCount];
            ids=new int[source.Length,Influences];weights=new float[source.Length,Influences];
            for(int i=0;i<anchors.Length;i++)anchors[i]=model.Node(i).Position;
            if(!TryFrame(anchors,out restFrame))throw new InvalidOperationException("Undefined rest body frame");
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
                if(distances[0]<=1e-12f)weights[v,0]=1;
                else
                {
                    double sum=0;
                    for(int k=0;k<Influences;k++)sum+=1.0/distances[k];
                    for(int k=0;k<Influences;k++)weights[v,k]=(float)((1.0/distances[k])/sum);
                }
                Vector3 centroid=Vector3.zero;
                for(int k=0;k<Influences;k++)centroid+=anchors[ids[v,k]]*weights[v,k];
                offsets[v]=rest[v]-centroid;
            }
        }
        public void CopyVertices(NodeBeamSolver solver,Vector3[] destination,RefinedComponentGraph components=null)
        {
            if(solver==null||(solver.NodeCount!=anchors.Length&&solver.NodeCount!=anchors.Length+1))
                throw new ArgumentException("Mismatched sedan solver");
            CopyVertices(solver.Position,destination,components);
        }
        // Public pose seam permits deterministic geometry tests without mutating physics.
        public void CopyVertices(Func<int,Vector3> position,Vector3[] destination,RefinedComponentGraph components=null)
        {
            if(position==null||destination==null||destination.Length!=rest.Length)
                throw new ArgumentException("Invalid sedan pose buffer");
            for(int i=0;i<anchors.Length;i++)
            {
                if(i>=IntegratedPowertrainChassis.LeftSubframe&&i<106)continue;
                current[i]=position(i);
                displacements[i]=current[i]-anchors[i];
                if(!Finite(displacements[i]))throw new InvalidOperationException("Nonfinite body displacement");
            }
            Frame frame=default;
            ComponentFilteringActive=components!=null&&components.ComponentCount>1;
            // Global correction is only meaningful while all cabin anchors
            // belong to the same main component.
            bool cabinIntact=true;
            if(ComponentFilteringActive)for(int i=0;i<35;i++)if(!components.IsAttached(i)){cabinIntact=false;break;}
            RotationFrameValid=RotationAware&&cabinIntact&&TryFrame(current,out frame);
            bool correct=RotationFrameValid&&!frame.Same(restFrame);
            RefreshDetachedFrames(components);
            LocalRotationVertices=0;
            for(int v=0;v<rest.Length;v++)
            {
                Vector3 delta=Vector3.zero;
                int component=components==null?0:components.ComponentOf(ids[v,0]);
                vertexComponents[v]=component;
                Vector3 offset=offsets[v];
                if(ComponentFilteringActive)
                {
                    // Deterministic nearest-anchor ownership; coincident
                    // vertices have identical ownership and weights.
                    float sum=0;Vector3 centroid=Vector3.zero;
                    for(int k=0;k<Influences;k++)
                    {
                        int id=ids[v,k];if(components.ComponentOf(id)!=component)continue;
                        float w=weights[v,k];sum+=w;delta+=displacements[id]*w;centroid+=anchors[id]*w;
                    }
                    if(sum<=0)throw new InvalidOperationException("Missing owning anchor weight");
                    delta/=sum;offset=rest[v]-centroid/sum;
                }
                else for(int k=0;k<Influences;k++)delta+=displacements[ids[v,k]]*weights[v,k];
                // Keep local weighted deformation; rotate only the rest offset
                // between the vertex and its weighted anchor centroid.
                // Degenerate frame falls back to displacement-only skinning.
                if(RotationAware&&LocalRotationAware&&TryLocalFrame(v,component,components,out Frame localRest,out Frame localLive))
                {
                    LocalRotationVertices++;
                    if(!localLive.Same(localRest))delta+=localLive.RotateFrom(localRest,offset)-offset;
                }
                else if(correct&&(!ComponentFilteringActive||component==components.MainComponent))delta+=frame.RotateFrom(restFrame,offset)-offset;
                else if(ComponentFilteringActive&&componentFrameValid[component]&&!componentCurrentFrames[component].Same(componentRestFrames[component]))
                    delta+=componentCurrentFrames[component].RotateFrom(componentRestFrames[component],offset)-offset;
                destination[v]=rest[v]+delta;
                if(!Finite(destination[v]))throw new InvalidOperationException("Nonfinite sedan vertex");
            }
        }
        // Call after CopyVertices with the same component snapshot. Preserve
        // winding and material groups; never draw cross-component triangles.
        public int CopyTriangles(int[] source,int[] destination)
        {
            if(source==null||destination==null||source.Length%3!=0||destination.Length<source.Length)
                throw new ArgumentException("Invalid sedan index buffer");
            int count=0;
            for(int i=0;i<source.Length;i+=3)
            {
                int a=source[i],b=source[i+1],c=source[i+2];
                if(a<0||b<0||c<0||a>=VertexCount||b>=VertexCount||c>=VertexCount)throw new ArgumentException("Invalid sedan index");
                if(vertexComponents[a]!=vertexComponents[b]||vertexComponents[a]!=vertexComponents[c])continue;
                destination[count++]=a;destination[count++]=b;destination[count++]=c;
            }
            return count;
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
