using System;
using Unity.Burst;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using UnityEngine;

namespace VectorLab.Research.Burst
{
    // Burst twin of the calm part of CarBodySkin.Bend: the few millimetres a body gives while driving, for all its
    // points at once. Only drawn, never read by the physics.
    public static unsafe class BurstCarBend
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallForRuntime(){CarBodySkin.CalmRunner=Run;CarBodySkin.CrushedRunner=RunCrushed;compared=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-compare-bend")>=0;}

        private static void Run(CarBodySkin s)
        {
            fixed(Vector3* rest=s.Rest,restNormals=s.RestNormals,tangents=s.Tangents,bitangents=s.Bitangents,moves=s.Moves,vertices=s.Vertices,normals=s.Normals)
            fixed(int* ids=s.Ids)
            fixed(float* weights=s.Weights,alongT=s.AlongT,alongB=s.AlongB,creased=s.Creased)
                new Job{Rest=rest,RestNormals=restNormals,Tangents=tangents,Bitangents=bitangents,Moves=moves,Vertices=vertices,Normals=normals,Ids=ids,Weights=weights,AlongT=alongT,AlongB=alongB,Creased=creased}
                    .Schedule(s.VertexCount,4096).Complete();
        }

        [BurstCompile(FloatMode=FloatMode.Fast,FloatPrecision=FloatPrecision.Standard)]
        private struct Job:IJobParallelFor
        {
            [NativeDisableUnsafePtrRestriction] public Vector3* Rest,RestNormals,Tangents,Bitangents,Moves,Vertices,Normals;
            [NativeDisableUnsafePtrRestriction] public int* Ids;
            [NativeDisableUnsafePtrRestriction] public float* Weights,AlongT,AlongB,Creased;
            public void Execute(int v)
            {
                int at=v*CarBodySkin.Influences;Vector3 move=default,dt=default,db=default;
                for(int k=0;k<CarBodySkin.Influences;k++)
                {
                    var m=Moves[Ids[at+k]];float w=Weights[at+k],t=AlongT[at+k],b=AlongB[at+k];
                    move.x+=m.x*w;move.y+=m.y*w;move.z+=m.z*w;dt.x+=m.x*t;dt.y+=m.y*t;dt.z+=m.z*t;db.x+=m.x*b;db.y+=m.y*b;db.z+=m.z*b;
                }
                var r=Rest[v];Vertices[v]=new Vector3(r.x+move.x,r.y+move.y,r.z+move.z);
                Vector3 a=Tangents[v],c=Bitangents[v];float ax=a.x+dt.x,ay=a.y+dt.y,az=a.z+dt.z,cx=c.x+db.x,cy=c.y+db.y,cz=c.z+db.z;
                float x=ay*cz-az*cy,y=az*cx-ax*cz,z=ax*cy-ay*cx,length=Mathf.Sqrt(x*x+y*y+z*z);
                Normals[v]=length>1e-4f?new Vector3(x/length,y/length,z/length):RestNormals[v];Creased[v]=0;
            }
        }

        // With -vector-compare-bend every crushed shape is also made by CarBodySkin itself, and the log tells how far apart the two are.
        private static bool compared;
        private static int shapes;private static float apart,tilted;
        private static void RunCrushed(CarBodySkin s)
        {
            var c=s.State;
            fixed(Vector3* rest=s.Rest,restNormals=s.RestNormals,tangents=s.Tangents,bitangents=s.Bitangents,vertices=s.Vertices,normals=s.Normals,offsets=c.Offsets,square=c.Square,skew=c.Skew,sheet=c.Sheet)
            fixed(CarBodySkin.Turn* turns=c.Turns)
            fixed(int* ids=s.Ids,owner=s.Owner,tips=c.Tips,nodeAt=c.NodeAt,wayAt=c.WayAt)
            fixed(float* weights=s.Weights,alongT=s.AlongT,alongB=s.AlongB,creased=s.Creased,ways=c.Ways,parts=c.Parts,partsT=c.PartsT,partsB=c.PartsB,partsZ=c.PartsZ)
                new CrushedJob{Rest=rest,RestNormals=restNormals,Tangents=tangents,Bitangents=bitangents,Vertices=vertices,Normals=normals,Offsets=offsets,Square=square,Skew=skew,Sheet=sheet,Turns=turns,Ids=ids,Owner=owner,Tips=tips,NodeAt=nodeAt,WayAt=wayAt,
                    Weights=weights,AlongT=alongT,AlongB=alongB,Creased=creased,Ways=ways,Parts=parts,PartsT=partsT,PartsB=partsB,PartsZ=partsZ,Shift=c.Shift,Since=c.Since,Main=c.Main,Split=s.Split?1:0}
                    .Schedule(s.VertexCount,512).Complete();
            if(compared)Compare(s);
        }
        private static void Compare(CarBodySkin s)
        {
            var at=(Vector3[])s.Vertices.Clone();var up=(Vector3[])s.Normals.Clone();s.Bend(0,s.VertexCount);
            for(int v=0;v<at.Length;v++){apart=Math.Max(apart,(at[v]-s.Vertices[v]).magnitude);tilted=Math.Max(tilted,(up[v]-s.Normals[v]).magnitude);}
            if(++shapes%200==0)Debug.Log(FormattableString.Invariant($"VECTOR LAB BEND {(apart<1e-4f&&tilted<.02f?"PASS":"FAIL")} | {shapes} crushed shapes, at most {apart*1000:F5} mm and {tilted:F5} of a normal apart"));
        }

        // Line by line what CarBodySkin.Bend does for a crushed car.
        [BurstCompile(FloatMode=FloatMode.Default,FloatPrecision=FloatPrecision.Standard)]
        private struct CrushedJob:IJobParallelFor
        {
            [NativeDisableUnsafePtrRestriction] public Vector3* Rest,RestNormals,Tangents,Bitangents,Vertices,Normals,Offsets,Square,Skew,Sheet;
            [NativeDisableUnsafePtrRestriction] public CarBodySkin.Turn* Turns;
            [NativeDisableUnsafePtrRestriction] public int* Ids,Owner,Tips,NodeAt,WayAt;
            [NativeDisableUnsafePtrRestriction] public float* Weights,AlongT,AlongB,Creased,Ways,Parts,PartsT,PartsB,PartsZ;
            public Vector3 Shift;public int Since,Main,Split;
            private bool Touched(int v)
            {
                for(int k=v*CarBodySkin.Influences;k<(v+1)*CarBodySkin.Influences;k++)if(NodeAt[Ids[k]]>Since)return true;
                for(int k=v*CarBodySkin.Ends;k<(v+1)*CarBodySkin.Ends;k++)if(WayAt[Tips[k]]>Since)return true;
                return false;
            }
            public void Execute(int v)
            {
                if(Since>=0&&!Touched(v))return;
                int at=v*CarBodySkin.Influences,part=Owner[Ids[at]];var q=Rest[v]+Shift;Vector3 t=Tangents[v],b=Bitangents[v],up=RestNormals[v];
                Vector3 p=default,wide=default,slant=default,dt=default,db=default,x=default,y=default,z=default;float sum=0,sumT=0,sumB=0;
                for(int k=0;k<CarBodySkin.Influences;k++)
                {
                    int id=Ids[at+k];if(Split!=0&&Owner[id]!=part)continue;
                    var turn=Turns[id];var here=turn.Apply(q)+Offsets[id]-q;float w=Weights[at+k],wt=AlongT[at+k],wb=AlongB[at+k];
                    p+=here*w;dt+=here*wt;db+=here*wb;x+=turn.X*w;y+=turn.Y*w;z+=turn.Z*w;sum+=w;sumT+=wt;sumB+=wb;if(Sheet!=null){wide+=Square[id]*w;slant+=Skew[id]*w;}
                }
                if(!(sum>1e-6f)){wide=new Vector3(1,1,1);slant=default;int id=Ids[at];var turn=Turns[id];p=turn.Apply(q)+Offsets[id]-q;x=turn.X;y=turn.Y;z=turn.Z;sum=1;dt=db=default;sumT=sumB=0;}
                p/=sum;dt=(dt-p*sumT)/sum;db=(db-p*sumB)/sum;x/=sum;y/=sum;z/=sum;
                float deeper=0;
                if(Split==0||part==Main)
                {
                    int row=v*CarBodySkin.Ends;float back=0,backT=0,backB=0;
                    for(int k=0;k<CarBodySkin.Ends;k++){float way=Ways[Tips[row+k]];if(way==0)continue;back+=way*Parts[row+k];backT+=way*PartsT[row+k];backB+=way*PartsB[row+k];deeper+=way*PartsZ[row+k];}
                    p.z+=back;dt.z+=backT;db.z+=backB;
                }
                var frame=new CarBodySkin.Turn(x,y,z);
                var alongT=frame.Apply(t)+dt;var alongB=frame.Apply(b)+db;var normal=SheetFolds.Upright(alongT,alongB,frame.Apply(up).normalized);var place=Rest[v]+p;
                if(Sheet!=null)
                {
                    Creased[v]=0;var way=Sheet[v];wide/=sum;if(deeper!=0){float along=Math.Max(.2f,(float)Math.Sqrt(wide.z)+deeper);wide.z=along*along;}
                    if(way.sqrMagnitude>.5f&&SheetFolds.Fold(q,way,wide,slant/sum,out var was,out float high,out float slope,out float crease))
                    {var lift=frame.Apply(way).normalized;place+=lift*high;normal=(normal-frame.Apply(was).normalized*(slope*Vector3.Dot(lift,normal))).normalized;Creased[v]=crease;}
                }
                Vertices[v]=place;Normals[v]=normal;
            }
        }
    }
}
