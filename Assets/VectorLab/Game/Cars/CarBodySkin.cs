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
        // A crushed car trembles a little where its parts lie against each other. On creased metal nobody sees that much, and all of it is costly to draw anew.
        public const float VisibleCrushed=.005f;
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
        // The first skin of a car works out how the nodes have moved, for all skins of that car. Null for the first one.
        private readonly CarBodySkin lead;
        // Counts what the first one worked out; when each node last came out different, how far its end is pushed in, and everything.
        private int worked,anew,drawn=-1,since;
        private readonly int[] nodeAt,wayAt;
        private readonly float[] waysBefore;
        // The nodes and ends this skin hangs on.
        private int[] hangs,leans;
        private bool measures;
        // Everything is made anew each time, for checks.
        public bool Whole;
        // A crushed car whose nose still swings: nodes that moved less than this stay where they were drawn, and so does all that hangs on them only.
        private const float Holds=.0025f;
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
        // The nodes round each one, by which it is seen how that spot has turned. The sheet there turns with it instead of being
        // pulled out between nodes that went different ways, as rubber would be.
        private const int Neighbours=9;
        private readonly int[] around;
        private readonly Turn[] turns;
        // The end of the car a spot lies behind: the outermost nodes nearest to its line, and how much of their way it shares.
        // For nodes, and for vertices also the change of that along both tangents and along the car.
        private readonly int[] ends,tips;
        private readonly float[] shares,parts0,partsT,partsB,partsZ;
        private const int Ends=6;
        private const float Hull=.7f;
        private readonly Vector3[] offsets;
        private readonly float[] ways;
        // The way the skin folds out where it is sheet metal, zero where it is not. Null for none of it.
        private Vector3[] sheet;
        // How each spot is pushed together or drawn out, as a square of lengths in the frame it was made in: xx yy zz, xy yz zx.
        private readonly Vector3[] square,skew;
        public bool Folds=>sheet!=null;
        // Metal: 1 where the skin is sheet, 0 for glass and lamps. Points that lie on one another fold alike, or the seams would gape.
        public void MakeSheet(Func<int,bool> metal)
        {
            (lead??this).measures=true;sheet=new Vector3[VertexCount];var spots=new System.Collections.Generic.Dictionary<(int,int,int),(Vector3 Way,bool Metal)>();
            (int,int,int) Spot(int v)=>((int)Math.Round(Rest[v].x*2000),(int)Math.Round(Rest[v].y*2000),(int)Math.Round(Rest[v].z*2000));
            for(int v=0;v<VertexCount;v++){var at=Spot(v);bool m=metal(v);spots[at]=spots.TryGetValue(at,out var had)?(had.Way+RestNormals[v],had.Metal&&m):(RestNormals[v],m);}
            for(int v=0;v<VertexCount;v++)
            {
                var spot=spots[Spot(v)];if(!spot.Metal)continue;var q=Rest[v]+shift;var outward=(q-new Vector3(0,.55f,Math.Max(-1.6f,Math.Min(1.4f,q.z)))).normalized;
                var way=spot.Way;if(way.magnitude<.25f)way=outward;way=way.normalized;sheet[v]=Vector3.Dot(way,outward)<0?-way:way;
            }
        }
        // How far each spot is folded, 0 to 1, for the paint that cracks there.
        public float[] Creased{get;private set;}
        private bool dirty=true;
        private int main;
        // Nothing but the give of driving, a few millimetres: no spot turned, no end pushed in.
        private bool calm;
        // Runs Bend over all vertices; the game installs a parallel one.
        // A few points only, perhaps on another thread: done at once.
        public bool Small;
        public static Action<CarBodySkin> Runner { get; set; }
        // A quicker one for driving, when nothing is pushed in; null outside the game.
        public static Action<CarBodySkin> CalmRunner { get; set; }

        private static bool Outer(int i)=>i<IntegratedPowertrainChassis.LeftSubframe||i>=106;
        // Shift: from the frame of the vertices to the one on the ground. Fit: stretches the shape over the nodes to find those it hangs on.
        public CarBodySkin(RefinedFrontChassis model,Vector3[] vertices,Vector3[] normals,Vector3 shift=default,Vector3? fit=null,CarBodySkin first=null)
        {
            this.shift=shift;lead=first?.lead??first;var size=fit??new Vector3(1,1,1);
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
            around=new int[n*Neighbours];turns=new Turn[n];offsets=new Vector3[n];ways=new float[n];square=new Vector3[n];skew=new Vector3[n];Creased=new float[count];
            for(int i=0;i<n&&lead==null;i++)
            {
                turns[i]=Turn.None;for(int k=0;k<Neighbours;k++)
                {
                    int best=-1;float least=float.MaxValue;
                    for(int j=0;j<outers;j++){int id=near[j];float d=(Anchors[id]-Anchors[i]).sqrMagnitude;if(d>=least)continue;bool had=false;for(int m=0;m<k&&!had;m++)had=around[i*Neighbours+m]==id;if(!had){least=d;best=id;}}
                    around[i*Neighbours+k]=best;
                }
            }
            float nose=0,rear=0;foreach(var a in Anchors){nose=Math.Max(nose,a.z);rear=Math.Min(rear,a.z);}
            var front=new System.Collections.Generic.List<int>();var back=new System.Collections.Generic.List<int>();
            for(int i=0;i<outers;i++){float z=Anchors[near[i]].z;if(z>nose-.03f)front.Add(near[i]);else if(z<rear+.03f)back.Add(near[i]);}
            ends=new int[n*Ends];shares=new float[n*Ends];tips=new int[count*Ends];parts0=new float[count*Ends];partsT=new float[count*Ends];partsB=new float[count*Ends];partsZ=new float[count*Ends];
            var far=new float[Ends+1];var tip=new int[Ends+1];var some=new float[Ends];
            void Behind(Vector3 p)
            {
                var all=p.z>0?front:back;for(int k=0;k<=Ends;k++){far[k]=float.MaxValue;tip[k]=-1;}
                foreach(int id in all){float dx=Anchors[id].x-p.x,dy=Anchors[id].y-p.y,d=dx*dx+dy*dy;if(d>=far[Ends])continue;int k=Ends;while(k>0&&d<far[k-1]){far[k]=far[k-1];tip[k]=tip[k-1];k--;}far[k]=d;tip[k]=id;}
            }
            void Part(Vector3 p,float[] to,int at)
            {
                float room=Math.Abs(p.z>0?nose:rear)-Hull,s=(Math.Abs(p.z)-Hull)/room;for(int k=0;k<Ends;k++)to[at+k]=0;if(s<=0||tip[Ends]<0||room<.3f)return;
                s=s<1?(float)Math.Pow(s,1.7):1;float reach=0,sum=0;{float dx=Anchors[tip[Ends]].x-p.x,dy=Anchors[tip[Ends]].y-p.y;reach=Math.Max(.04f,dx*dx+dy*dy);}
                for(int k=0;k<Ends;k++){float dx=Anchors[tip[k]].x-p.x,dy=Anchors[tip[k]].y-p.y,w=Math.Max(0,1-(dx*dx+dy*dy)/reach);w*=w*w;to[at+k]=w;sum+=w;}
                for(int k=0;k<Ends;k++)to[at+k]=sum>1e-6f?to[at+k]*s/sum:s/Ends;
            }
            for(int i=0;i<n&&lead==null;i++){if(!outer[i])continue;Behind(Anchors[i]);Part(Anchors[i],shares,i*Ends);for(int k=0;k<Ends;k++)ends[i*Ends+k]=Math.Max(0,tip[k]);}
            for(int v=0;v<count;v++)
            {
                var p=vertices[v]+shift;p=new Vector3(p.x*size.x,p.y*size.y,p.z*size.z);Behind(p);int at=v*Ends;Part(p,parts0,at);for(int k=0;k<Ends;k++)tips[at+k]=Math.Max(0,tip[k]);
                const float step=.01f;
                void Along(Vector3 way,float[] to){Part(p+way*step,to,at);Part(p-way*step,some,0);for(int k=0;k<Ends;k++)to[at+k]=(to[at+k]-some[k])/(2*step);}
                Along(Tangents[v],partsT);Along(Bitangents[v],partsB);Along(new Vector3(0,0,1),partsZ);
            }
            Array.Copy(vertices,Vertices,count);Array.Copy(normals,Normals,count);
            if(lead==null){nodeAt=new int[n];wayAt=new int[n];waysBefore=new float[n];return;}
            if(lead.Moves.Length!=n)throw new ArgumentException("Skins of two cars");
            for(int i=0;i<n;i++)if((lead.Anchors[i]-Anchors[i]).sqrMagnitude>0)throw new ArgumentException("Skins of two cars");
            Moves=lead.Moves;Owner=lead.Owner;TurnX=lead.TurnX;TurnY=lead.TurnY;TurnZ=lead.TurnZ;Anchors=lead.Anchors;outer=lead.outer;live=lead.live;bent=lead.bent;bentOwner=lead.bentOwner;
            around=lead.around;turns=lead.turns;ends=lead.ends;shares=lead.shares;offsets=lead.offsets;ways=lead.ways;square=lead.square;skew=lead.skew;nodeAt=lead.nodeAt;wayAt=lead.wayAt;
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
        // Takes over the pose. True when the shape has to be drawn again. The first skin of a car goes first.
        public bool Follow(Func<int,Vector3> position,RefinedComponentGraph parts)
        {
            if(lead==null)Work(position,parts);
            else{Split=lead.Split;main=lead.main;calm=lead.calm;Frame=lead.Frame;origin=lead.origin;}
            int now=(lead??this).worked;if(drawn==now)return false;
            since=Whole||drawn<(lead??this).anew?-1:drawn;drawn=now;if(since>=0&&!Touched())return false;
            Bends++;
            if(calm&&CalmRunner!=null&&!Small)CalmRunner(this);else if(Runner!=null&&!Small)Runner(this);else Bend(0,VertexCount);
            return true;
        }
        // Whether anything it hangs on has come out different since it was drawn.
        private bool Touched()
        {
            if(hangs==null)
            {
                int[] Of(int[] all){var there=new bool[nodeAt.Length];int n=0;foreach(int i in all)if(!there[i]){there[i]=true;n++;}var list=new int[n];n=0;for(int i=0;i<there.Length;i++)if(there[i])list[n++]=i;return list;}
                hangs=Of(Ids);leans=Of(tips);
            }
            foreach(int i in hangs)if(nodeAt[i]>since)return true;
            foreach(int i in leans)if(wayAt[i]>since)return true;
            return false;
        }
        private bool Touched(int v)
        {
            for(int k=v*Influences;k<(v+1)*Influences;k++)if(nodeAt[Ids[k]]>since)return true;
            for(int k=v*Ends;k<(v+1)*Ends;k++)if(wayAt[tips[k]]>since)return true;
            return false;
        }
        private void Work(Func<int,Vector3> position,RefinedComponentGraph parts)
        {
            bool wasSplit=Split,wasCalm=calm;int wasMain=main;
            Split=parts!=null&&parts.ComponentCount>1;main=Split?parts.MainComponent:0;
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
            bool changed=dirty;float seen=calm?Visible:VisibleCrushed;
            for(int i=0;i<live.Length;i++)
            {
                if(!outer[i])continue;
                live[i]=Frame.Back(live[i]-origin);Moves[i]=live[i]-Anchors[i];
                if((live[i]-bent[i]).sqrMagnitude>seen*seen||Owner[i]!=bentOwner[i])changed=true;
            }
            if(!changed)return;
            bool all=dirty||wasCalm||Split!=wasSplit||main!=wasMain;
            for(int i=0;i<live.Length&&!all;i++)if(outer[i]&&Owner[i]==bentOwner[i]&&(live[i]-bent[i]).sqrMagnitude<Holds*Holds){live[i]=bent[i];Moves[i]=live[i]-Anchors[i];}
            Array.Copy(live,bent,live.Length);calm=!Split;for(int i=0;i<live.Length&&calm;i++)calm=!outer[i]||Moves[i].sqrMagnitude<6e-5f;worked++;Array.Copy(ways,waysBefore,ways.Length);if(!calm)Crumple();
            for(int i=0;i<ways.Length;i++)if(ways[i]!=waysBefore[i])wayAt[i]=worked;
            for(int c=0;c<live.Length;c++)
            {
                TurnX[c]=Turn.None.X;TurnY[c]=Turn.None.Y;TurnZ[c]=Turn.None.Z;
                if(!Split||!outer[c]||Owner[c]!=c&&OwnedBefore(c)||Owner[c]==main)continue;
                int o=Owner[c];center=restCenter=Vector3.zero;count=0;
                for(int i=0;i<live.Length;i++)if(outer[i]&&Owner[i]==o){center+=live[i];restCenter+=Anchors[i];count++;}
                var turn=count<3?Turn.None:Fit(o,live.Length,center/count,restCenter/count,Turn.None);
                TurnX[o]=turn.X;TurnY[o]=turn.Y;TurnZ[o]=turn.Z;
            }
            for(int i=0;i<live.Length&&!calm;i++)
            {
                if(!outer[i])continue;
                int o=Owner[i];bool own=Split&&o!=main;var whole=own?new Turn(TurnX[o],TurnY[o],TurnZ[o]):Turn.None;
                var turn=turns[i];Vector3 off=offsets[i],wide=square[i],slant=skew[i];
                turns[i]=Spot(i,whole);offsets[i]=live[i]-turns[i].Apply(Anchors[i]);
                if(Owner[i]!=bentOwner[i]||!Same(off,offsets[i])||!Same(turn.X,turns[i].X)||!Same(turn.Y,turns[i].Y)||!Same(turn.Z,turns[i].Z)||!Same(wide,square[i])||!Same(slant,skew[i]))nodeAt[i]=worked;
            }
            Array.Copy(Owner,bentOwner,Owner.Length);
            dirty=false;if(all||calm)anew=worked;
        }
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        // A car gives way from its end inwards: bumper, lamps and the edge of the bonnet first, the scuttle last. The solver pushes the
        // stiff nose back as a block and bends what is behind it; here the same way is shared out over the length of the front. What is
        // left over at the nodes is bent as everywhere else.
        private void Crumple()
        {
            for(int i=0;i<live.Length;i++){float inward=Anchors[i].z>0?-1:1,z=outer[i]&&Owner[i]==main?live[i].z-Anchors[i].z:0;ways[i]=z*inward>0?z:0;}
            for(int i=0;i<live.Length;i++)
            {
                if(!outer[i]||Owner[i]!=main)continue;float shared=0;for(int k=0;k<Ends;k++)shared+=ways[ends[i*Ends+k]]*shares[i*Ends+k];if(shared==0)continue;
                float inward=Anchors[i].z>0?-1:1,own=live[i].z-Anchors[i].z,left=(own-shared)*inward;live[i].z=Anchors[i].z+(left>0?0:own-shared);
            }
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
            return Settle(start,ax,ay,az);
        }
        private static Turn Settle(Turn turn,Vector3 ax,Vector3 ay,Vector3 az)
        {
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
        // How the sheet round a node has turned.
        private Turn Spot(int node,Turn start)
        {
            square[node]=new Vector3(1,1,1);skew[node]=Vector3.zero;Vector3 center=Vector3.zero,rest=Vector3.zero;int count=0;float moved=0;
            for(int k=0;k<Neighbours;k++)
            {
                int i=around[node*Neighbours+k];if(Owner[i]!=Owner[node])continue;center+=live[i];rest+=Anchors[i];count++;
            }
            if(count<4)return start;center/=count;rest/=count;
            Vector3 ax=Vector3.zero,ay=Vector3.zero,az=Vector3.zero;float flat=0;
            for(int k=0;k<Neighbours;k++)
            {
                int i=around[node*Neighbours+k];if(Owner[i]!=Owner[node])continue;
                Vector3 q=Anchors[i]-rest,p=live[i]-center;ax+=p*q.x;ay+=p*q.y;az+=p*q.z;flat+=q.sqrMagnitude;moved=Math.Max(moved,(p-start.Apply(q)).sqrMagnitude);
            }
            // Neighbours nearly on one line say nothing about the turn round it: held back a little to the whole part.
            float hold=flat*.04f;ax+=start.X*hold;ay+=start.Y*hold;az+=start.Z*hold;
            if(moved<1e-6f)return start;var turn=Settle(start,ax,ay,az);if(measures)Measure(node,turn,center,rest,flat);return turn;
        }
        // The even change of shape nearest to what the nodes round this one did.
        private void Measure(int node,Turn turn,Vector3 center,Vector3 rest,float size)
        {
            // Lengths of q, with a little of every direction so that a flat ring of nodes has an answer too.
            float hold=size*.06f,xx=hold,yy=hold,zz=hold,xy=0,yz=0,zx=0;Vector3 ax=turn.X*hold,ay=turn.Y*hold,az=turn.Z*hold;
            for(int k=0;k<Neighbours;k++)
            {
                int i=around[node*Neighbours+k];if(Owner[i]!=Owner[node])continue;Vector3 q=Anchors[i]-rest,p=live[i]-center;
                ax+=p*q.x;ay+=p*q.y;az+=p*q.z;xx+=q.x*q.x;yy+=q.y*q.y;zz+=q.z*q.z;xy+=q.x*q.y;yz+=q.y*q.z;zx+=q.z*q.x;
            }
            float a=yy*zz-yz*yz,b=yz*zx-xy*zz,c=xy*yz-yy*zx,det=xx*a+xy*b+zx*c;if(!(det>1e-12f))return;float d=xx*zz-zx*zx,e=xy*zx-xx*yz,f=xx*yy-xy*xy;
            Vector3 fx=(ax*a+ay*b+az*c)/det,fy=(ax*b+ay*d+az*e)/det,fz=(ax*c+ay*e+az*f)/det;
            square[node]=new Vector3(fx.sqrMagnitude,fy.sqrMagnitude,fz.sqrMagnitude);skew[node]=new Vector3(Vector3.Dot(fx,fy),Vector3.Dot(fy,fz),Vector3.Dot(fz,fx));
        }
        public void Bend(int from,int to)
        {
            if(calm)
            {
                for(int v=from;v<to;v++)
                {
                    int at=v*Influences;Vector3 move=Vector3.zero,dt=Vector3.zero,db=Vector3.zero;
                    for(int k=0;k<Influences;k++){var m=Moves[Ids[at+k]];move+=m*Weights[at+k];dt+=m*AlongT[at+k];db+=m*AlongB[at+k];}
                    Vertices[v]=Rest[v]+move;Normals[v]=Upright(Tangents[v]+dt,Bitangents[v]+db,RestNormals[v]);Creased[v]=0;
                }
                return;
            }
            for(int v=from;v<to;v++)
            {
                if(since>=0&&!Touched(v))continue;
                int at=v*Influences,part=Owner[Ids[at]];var q=Rest[v]+shift;Vector3 t=Tangents[v],b=Bitangents[v],up=RestNormals[v];
                Vector3 p=Vector3.zero,wide=Vector3.zero,slant=Vector3.zero,dt=Vector3.zero,db=Vector3.zero,x=Vector3.zero,y=Vector3.zero,z=Vector3.zero;float sum=0,sumT=0,sumB=0;
                for(int k=0;k<Influences;k++)
                {
                    // Only nodes of the part the nearest one belongs to.
                    int id=Ids[at+k];if(Split&&Owner[id]!=part)continue;
                    var turn=turns[id];var here=turn.Apply(q)+offsets[id]-q;float w=Weights[at+k],wt=AlongT[at+k],wb=AlongB[at+k];
                    p+=here*w;dt+=here*wt;db+=here*wb;x+=turn.X*w;y+=turn.Y*w;z+=turn.Z*w;sum+=w;sumT+=wt;sumB+=wb;if(sheet!=null){wide+=square[id]*w;slant+=skew[id]*w;}
                }
                if(!(sum>1e-6f)){wide=new Vector3(1,1,1);slant=Vector3.zero;int id=Ids[at];var turn=turns[id];p=turn.Apply(q)+offsets[id]-q;x=turn.X;y=turn.Y;z=turn.Z;sum=1;dt=db=Vector3.zero;sumT=sumB=0;}
                p/=sum;dt=(dt-p*sumT)/sum;db=(db-p*sumB)/sum;x/=sum;y/=sum;z/=sum;
                float deeper=0;
                if(!Split||part==main){int row=v*Ends;float back=0,backT=0,backB=0;for(int k=0;k<Ends;k++){float way=ways[tips[row+k]];if(way==0)continue;back+=way*parts0[row+k];backT+=way*partsT[row+k];backB+=way*partsB[row+k];deeper+=way*partsZ[row+k];}p.z+=back;dt.z+=backT;db.z+=backB;}
                Vector3 Turned(Vector3 a)=>x*a.x+y*a.y+z*a.z;
                var alongT=Turned(t)+dt;var alongB=Turned(b)+db;var normal=Upright(alongT,alongB,Turned(up).normalized);var place=Rest[v]+p;
                if(sheet!=null)
                {
                    Creased[v]=0;var way=sheet[v];wide/=sum;if(deeper!=0){float along=Math.Max(.2f,(float)Math.Sqrt(wide.z)+deeper);wide.z=along*along;}
                    if(way.sqrMagnitude>.5f&&Fold(q,way,wide,slant/sum,out var was,out float high,out float slope,out float crease))
                    {var lift=Turned(way).normalized;place+=lift*high;normal=(normal-Turned(was).normalized*(slope*Vector3.Dot(lift,normal))).normalized;Creased[v]=crease;}
                }
                Vertices[v]=place;Normals[v]=normal;
            }
        }
        // Sheet metal hardly becomes shorter: pushed together it lays itself into folds across that direction, flat between
        // sharp creases. How far they stand out follows from the length that is missing.
        public const float FoldLength=.23f,Steepest=.62f;
        private static readonly Vector3[] Ways={new Vector3(1,0,0),new Vector3(0,1,0),new Vector3(0,0,1),new Vector3(.7071f,0,.7071f),new Vector3(-.7071f,0,.7071f),new Vector3(0,.7071f,.7071f),new Vector3(0,-.7071f,.7071f)};
        private static bool Fold(Vector3 q,Vector3 way,Vector3 wide,Vector3 slant,out Vector3 was,out float high,out float slope,out float crease)
        {
            was=Vector3.zero;high=slope=crease=0;var t=Vector3.Cross(Math.Abs(way.y)<.9f?new Vector3(0,1,0):new Vector3(1,0,0),way).normalized;var b=Vector3.Cross(way,t);
            Vector3 Pulled(Vector3 a)=>new Vector3(wide.x*a.x+slant.x*a.y+slant.z*a.z,slant.x*a.x+wide.y*a.y+slant.y*a.z,slant.z*a.x+slant.y*a.y+wide.z*a.z);
            float tt=Vector3.Dot(t,Pulled(t)),bb=Vector3.Dot(b,Pulled(b)),tb=Vector3.Dot(t,Pulled(b)),half=(tt+bb)*.5f,root=(float)Math.Sqrt((tt-bb)*(tt-bb)*.25f+tb*tb);
            float missing=1-(float)Math.Sqrt(Math.Max(.05f,half-root));if(missing<.012f)return false;
            // The direction it was pushed together in.
            float angle=.5f*(float)Math.Atan2(2*tb,tt-bb)+(float)Math.PI*.5f;was=t*(float)Math.Cos(angle)+b*(float)Math.Sin(angle);
            float share=Math.Min(1,(missing-.012f)/.04f);missing=Math.Min(missing,.4f);float steep=share*Math.Min(Steepest,(float)Math.Sqrt(1/((1-missing)*(1-missing))-1)),sum=0;
            // No two folds of a crumpled sheet are alike.
            float drift=.42f*(float)Math.Sin(q.x*4.1f+q.y*3.7f+1.3f)+.33f*(float)Math.Sin(q.z*3.3f-q.x*3.1f)+.2f*(float)Math.Sin(q.y*6.9f+q.z*2.3f+.6f);
            for(int k=0;k<Ways.Length;k++)
            {
                float with=Vector3.Dot(was,Ways[k]),w=with*with;w*=w;w*=w;if(w<.02f)continue;
                float turn=Vector3.Dot(q,Ways[k])/FoldLength+drift+k*.37f;
                high+=w*(Crease(turn,out float one)*FoldLength+Crease(turn*2.63f+drift,out float two)*FoldLength*.1f);slope+=w*Math.Sign(with)*(one+two*.26f);sum+=w;
            }
            if(sum<=0)return false;high*=steep/sum;slope*=steep/sum;crease=Math.Min(1,steep*1.6f);return true;
        }
        // Up and down between creases with a slope of one, a little round at the creases.
        private static float Crease(float at,out float slope)
        {
            float f=at-(float)Math.Floor(at),up=f<.5f?f:1-f;slope=f<.5f?1:-1;float edge=Math.Min(up,.5f-up);
            const float round=.05f;if(edge<round){float in01=edge/round;slope*=in01;up=up<.25f?round*.5f+up*up/(2*round):.5f-round*.5f-(.5f-up)*(.5f-up)/(2*round);}
            return up-.25f;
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
