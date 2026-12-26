using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Bends the car's skin with the nodes of the soft body. Shapes are kept in
    // the frame of the cabin, so an undamaged car only moves and turns as a
    // whole and nothing is recomputed until a node moves against the others.
    //
    // A vertex follows its eight nearest outer nodes. Weights fall smoothly to
    // zero at the ninth, so neighbouring vertices never tear apart. Along two
    // directions of the surface the change of these weights is stored as well;
    // it gives the bent normal of the original smooth shading directly.
    public sealed class CarBodySkin
    {
        public const int Influences=8;
        // Smaller movements against the cabin do not show, m.
        public const float Visible=.0012f;
        public readonly struct Turn
        {
            public readonly Vector3 X,Y,Z;
            public Turn(Vector3 x,Vector3 y,Vector3 z){X=x;Y=y;Z=z;}
            public static readonly Turn None=new Turn(new Vector3(1,0,0),new Vector3(0,1,0),new Vector3(0,0,1));
            public Vector3 Apply(Vector3 v)=>X*v.x+Y*v.y+Z*v.z;
            public Vector3 Back(Vector3 v)=>new Vector3(Vector3.Dot(X,v),Vector3.Dot(Y,v),Vector3.Dot(Z,v));
        }
        // Everything a vertex needs, for the managed and the Burst version.
        public readonly Vector3[] Rest,RestNormals,Tangents,Bitangents;
        // Per influence: node, weight, and its change along both tangents.
        public readonly int[] Ids;
        public readonly float[] Weights,AlongT,AlongB;
        public readonly Vector3[] Moves;
        // Owning part of each node: the lowest node number in it.
        public readonly int[] Owner;
        public readonly Vector3[] TurnX,TurnY,TurnZ,Anchors;
        public readonly Vector3[] Vertices,Normals;
        public bool Split { get; private set; }
        public int VertexCount=>Rest.Length;
        // Of the cabin, for the drawn object.
        public Vector3 Origin=>origin+Frame.Apply(shift);
        private Vector3 origin;
        private readonly Vector3 shift;
        public Turn Frame { get; private set; }=Turn.None;
        public long Bends { get; private set; }
        private readonly bool[] outer;
        private readonly Vector3[] live,bent;
        private readonly Vector3 cabinCenter;
        private readonly int[] bentOwner;
        private bool dirty=true;
        // Runs Bend over all vertices; the game installs a parallel one.
        // A few points only, perhaps on another thread: done at once.
        public bool Small;
        public static Action<CarBodySkin> Runner { get; set; }

        private static bool Outer(int i)=>i<IntegratedPowertrainChassis.LeftSubframe||i>=106;
        // Shift: from the frame of the vertices to the one on the ground. Fit: stretches the shape over the nodes to find those it hangs on.
        public CarBodySkin(RefinedFrontChassis model,Vector3[] vertices,Vector3[] normals,Vector3 shift=default,Vector3? fit=null)
        {
            this.shift=shift;var size=fit??new Vector3(1,1,1);
            if(model==null||vertices==null||normals==null||vertices.Length==0||vertices.Length!=normals.Length)throw new ArgumentException("Invalid car skin");
            int n=model.NodeCount,count=vertices.Length;
            Rest=vertices;RestNormals=normals;Tangents=new Vector3[count];Bitangents=new Vector3[count];
            Ids=new int[count*Influences];Weights=new float[Ids.Length];AlongT=new float[Ids.Length];AlongB=new float[Ids.Length];
            Moves=new Vector3[n];Owner=new int[n];TurnX=new Vector3[n];TurnY=new Vector3[n];TurnZ=new Vector3[n];Anchors=new Vector3[n];
            Vertices=new Vector3[count];Normals=new Vector3[count];outer=new bool[n];live=new Vector3[n];bent=new Vector3[n];bentOwner=new int[n];
            var near=new int[n];int outers=0;
            for(int i=0;i<n;i++){Anchors[i]=model.Node(i).Position;outer[i]=Outer(i);if(outer[i])near[outers++]=i;}
            for(int i=0;i<Cabin;i++)cabinCenter+=Anchors[i]/Cabin;
            var weights=new float[Influences];var shifted=new float[Influences];var distance=new float[Influences+1];var ids=new int[Influences+1];
            for(int v=0;v<count;v++)
            {
                var p=vertices[v]+shift;p=new Vector3(p.x*size.x,p.y*size.y,p.z*size.z);
                if(!(p.sqrMagnitude<100))throw new ArgumentException("Car vertex out of range");
                Nearest(p,near,outers,ids,distance);Weigh(p,ids,weights);
                var normal=normals[v];
                var t=Vector3.Cross(Math.Abs(normal.y)<.9f?new Vector3(0,1,0):new Vector3(1,0,0),normal).normalized;var b=Vector3.Cross(normal,t);
                Tangents[v]=t;Bitangents[v]=b;
                for(int k=0;k<Influences;k++){Ids[v*Influences+k]=ids[k];Weights[v*Influences+k]=weights[k];}
                const float step=.01f;
                for(int side=0;side<2;side++)
                {
                    var along=side==0?AlongT:AlongB;var way=side==0?t:b;
                    Weigh(p+way*step,ids,shifted);for(int k=0;k<Influences;k++)along[v*Influences+k]=shifted[k];
                    Weigh(p-way*step,ids,shifted);for(int k=0;k<Influences;k++)along[v*Influences+k]=(along[v*Influences+k]-shifted[k])/(2*step);
                }
            }
            for(int i=0;i<n;i++){TurnX[i]=Turn.None.X;TurnY[i]=Turn.None.Y;TurnZ[i]=Turn.None.Z;}
            Array.Copy(vertices,Vertices,count);Array.Copy(normals,Normals,count);
        }
        private const int Cabin=35;
        private void Nearest(Vector3 p,int[] near,int count,int[] ids,float[] distance)
        {
            for(int k=0;k<=Influences;k++)distance[k]=float.PositiveInfinity;
            for(int i=0;i<count;i++)
            {
                float d=(p-Anchors[near[i]]).sqrMagnitude;if(d>=distance[Influences])continue;
                int k=Influences;while(k>0&&d<distance[k-1]){distance[k]=distance[k-1];ids[k]=ids[k-1];k--;}
                distance[k]=d;ids[k]=near[i];
            }
        }
        // ids[8] is the ninth node, at whose distance every weight ends.
        private void Weigh(Vector3 p,int[] ids,float[] weights)
        {
            float reach=(p-Anchors[ids[Influences]]).magnitude,sum=0;
            for(int k=0;k<Influences;k++)
            {
                float d=Math.Max(.02f,(p-Anchors[ids[k]]).magnitude),w=Math.Max(0,1/d-1/Math.Max(reach,.021f));
                weights[k]=w*w;sum+=w*w;
            }
            // All nine equally far.
            if(!(sum>1e-12f)){for(int k=0;k<Influences;k++)weights[k]=1f/Influences;return;}
            for(int k=0;k<Influences;k++)weights[k]/=sum;
        }
        // Takes over the pose. True when the shape has to be drawn again.
        public bool Follow(Func<int,Vector3> position,RefinedComponentGraph parts)
        {
            Split=parts!=null&&parts.ComponentCount>1;int main=Split?parts.MainComponent:0;
            var center=Vector3.zero;int count=0;
            for(int i=0;i<live.Length;i++)
            {
                if(!outer[i])continue;
                live[i]=position(i);
                if(!(live[i].sqrMagnitude<1e12f))throw new InvalidOperationException("Nonfinite body node");
                Owner[i]=Split?parts.ComponentOf(i):0;
            }
            // Turned as the cabin is; nodes torn from it do not count.
            var restCenter=Vector3.zero;
            for(int i=0;i<Cabin;i++)if(Owner[i]==main){center+=live[i];restCenter+=Anchors[i];count++;}
            if(count<4){center=live[0];restCenter=Anchors[0];}else{center/=count;restCenter/=count;}
            Frame=Fit(main,Cabin,center,restCenter,Frame);
            origin=center-Frame.Apply(restCenter);
            bool changed=dirty;
            for(int i=0;i<live.Length;i++)
            {
                if(!outer[i])continue;
                live[i]=Frame.Back(live[i]-origin);Moves[i]=live[i]-Anchors[i];
                if((live[i]-bent[i]).sqrMagnitude>Visible*Visible||Owner[i]!=bentOwner[i])changed=true;
            }
            if(!changed)return false;
            for(int c=0;c<live.Length;c++)
            {
                TurnX[c]=Turn.None.X;TurnY[c]=Turn.None.Y;TurnZ[c]=Turn.None.Z;
                if(!Split||!outer[c]||Owner[c]!=c&&OwnedBefore(c)||Owner[c]==main)continue;
                int o=Owner[c];center=restCenter=Vector3.zero;count=0;
                for(int i=0;i<live.Length;i++)if(outer[i]&&Owner[i]==o){center+=live[i];restCenter+=Anchors[i];count++;}
                var turn=count<3?Turn.None:Fit(o,live.Length,center/count,restCenter/count,Turn.None);
                TurnX[o]=turn.X;TurnY[o]=turn.Y;TurnZ[o]=turn.Z;
            }
            Array.Copy(live,bent,live.Length);Array.Copy(Owner,bentOwner,Owner.Length);
            dirty=false;Bends++;
            if(Runner!=null&&!Small)Runner(this);else Bend(0,VertexCount);
            return true;
        }
        // True when a lower node already stands for this part.
        private bool OwnedBefore(int node){for(int i=0;i<node;i++)if(outer[i]&&Owner[i]==Owner[node])return true;return false;}
        // Rotation that lays the resting nodes of a part best over the live ones.
        private Turn Fit(int part,int nodes,Vector3 center,Vector3 restCenter,Turn start)
        {
            Vector3 ax=Vector3.zero,ay=Vector3.zero,az=Vector3.zero;
            for(int i=0;i<nodes;i++)
            {
                if(!outer[i]||Owner[i]!=part)continue;
                Vector3 q=Anchors[i]-restCenter,p=live[i]-center;ax+=p*q.x;ay+=p*q.y;az+=p*q.z;
            }
            var turn=start;
            // Turns towards the moment that is left until none is.
            for(int pass=0;pass<60;pass++)
            {
                var moment=Vector3.Cross(turn.X,ax)+Vector3.Cross(turn.Y,ay)+Vector3.Cross(turn.Z,az);
                float size=Math.Abs(Vector3.Dot(turn.X,ax)+Vector3.Dot(turn.Y,ay)+Vector3.Dot(turn.Z,az))+1e-9f;
                var w=moment/size;float angle=w.magnitude;if(!(angle>1e-7f))break;
                var axis=w/angle;angle=Math.Min(angle,1.5f);float s=(float)Math.Sin(angle),c=(float)Math.Cos(angle);
                Vector3 Rotate(Vector3 v)=>v*c+Vector3.Cross(axis,v)*s+axis*(Vector3.Dot(axis,v)*(1-c));
                var x=Rotate(turn.X).normalized;var y=Rotate(turn.Y);y=(y-x*Vector3.Dot(x,y)).normalized;
                turn=new Turn(x,y,Vector3.Cross(x,y));
            }
            return turn;
        }
        public void Bend(int from,int to)
        {
            for(int v=from;v<to;v++)
            {
                int at=v*Influences,part=Owner[Ids[at]];
                Vector3 move=Vector3.zero,dt=Vector3.zero,db=Vector3.zero;
                if(!Split)
                {
                    for(int k=0;k<Influences;k++){var m=Moves[Ids[at+k]];move+=m*Weights[at+k];dt+=m*AlongT[at+k];db+=m*AlongB[at+k];}
                    Vertices[v]=Rest[v]+move;Normals[v]=Upright(Tangents[v]+dt,Bitangents[v]+db,RestNormals[v]);continue;
                }
                // Only nodes of the part the nearest one belongs to.
                float sum=0,sumT=0,sumB=0;
                Vector3 x=TurnX[part],y=TurnY[part],z=TurnZ[part];
                Vector3 Turned(Vector3 q)=>x*q.x+y*q.y+z*q.z;
                for(int k=0;k<Influences;k++)
                {
                    int id=Ids[at+k];if(Owner[id]!=part)continue;
                    var a=Anchors[id];var m=Moves[id]+a-Turned(a);float w=Weights[at+k];
                    move+=m*w;dt+=m*AlongT[at+k];db+=m*AlongB[at+k];sum+=w;sumT+=AlongT[at+k];sumB+=AlongB[at+k];
                }
                if(!(sum>1e-6f)){int id=Ids[at];var a=Anchors[id];move=Moves[id]+a-Turned(a);sum=1;dt=db=Vector3.zero;sumT=sumB=0;}
                move/=sum;dt=(dt-move*sumT)/sum;db=(db-move*sumB)/sum;
                Vertices[v]=Turned(Rest[v]+shift)+move-shift;Normals[v]=Upright(Turned(Tangents[v])+dt,Turned(Bitangents[v])+db,Turned(RestNormals[v]));
            }
        }
        // Folded flat: keep the old direction instead of none.
        private static Vector3 Upright(Vector3 t,Vector3 b,Vector3 old)
        {
            var n=Vector3.Cross(t,b);float length=n.magnitude;return length>1e-4f?n/length:old;
        }
        // Triangles between parts that came apart are left out.
        public int CopyTriangles(int[] source,int[] destination)
        {
            if(!Split){Array.Copy(source,destination,source.Length);return source.Length;}
            int count=0;
            for(int i=0;i<source.Length;i+=3)
            {
                int a=source[i],b=source[i+1],c=source[i+2],part=Owner[Ids[a*Influences]];
                if(part!=Owner[Ids[b*Influences]]||part!=Owner[Ids[c*Influences]])continue;
                destination[count++]=a;destination[count++]=b;destination[count++]=c;
            }
            return count;
        }
        public Vector3 World(Vector3 local)=>Origin+Frame.Apply(local);
    }
}
