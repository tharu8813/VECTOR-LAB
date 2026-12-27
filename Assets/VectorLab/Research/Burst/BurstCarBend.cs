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
        private static void InstallForRuntime()=>CarBodySkin.CalmRunner=Run;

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
    }
}
