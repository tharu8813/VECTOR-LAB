using System;
using Unity.Burst;
using UnityEngine;

namespace VectorLab.Research.Burst
{
    // Burst-compiled twin of ManagedFaceSweepPrefilter. Same decisions, same
    // double-precision separation test (subtractions and compares only, so no
    // compiler can change the result) and the same 4x-margin degeneracy test.
    // Editor and player checks require identical flags and bit-identical
    // solver trajectories against the managed reference.
    public sealed unsafe class BurstFaceSweepPrefilter:IFaceSweepPrefilter
    {
        public static readonly BurstFaceSweepPrefilter Instance=new BurstFaceSweepPrefilter();
        // One set for each thread: the cars of the traffic step beside the player's.
        [ThreadStatic] private static byte[] patchState;
        [ThreadStatic] private static Vector3[] patchLo,patchHi;

        // Game code and players use the Burst prefilter for every driving session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InstallForRuntime()=>RefinedSpatialDrivingSession.DefaultFaceSweepPrefilter=Instance;

        public void Evaluate(FaceSweepLayout layout,Vector3[] positions,byte[] separated)
        {
            if(layout==null||positions==null||separated==null||separated.Length<layout.GroupCount)
                throw new ArgumentException("Invalid face sweep prefilter arguments");
            if(patchState==null||patchState.Length<layout.PatchCount)
            {patchState=new byte[layout.PatchCount];patchLo=new Vector3[layout.PatchCount];patchHi=new Vector3[layout.PatchCount];}
            fixed(Vector3* p=positions)
            fixed(byte* outFlags=separated,state=patchState)
            fixed(Vector3* lo=patchLo,hi=patchHi)
            fixed(int* query=layout.GroupQuery,patch=layout.GroupPatch,faceStart=layout.GroupFaceStart,faceCount=layout.GroupFaceCount)
            fixed(float* radius=layout.GroupRadius)
            fixed(int* fa=layout.FaceA,fb=layout.FaceB,fc=layout.FaceC)
            fixed(int* vStart=layout.PatchVertexStart,vCount=layout.PatchVertexCount,vertices=layout.PatchVertices)
            {
                var data=new Kernel.Data
                {
                    Positions=(float*)p,Separated=outFlags,PatchState=state,PatchLo=(float*)lo,PatchHi=(float*)hi,
                    GroupQuery=query,GroupPatch=patch,GroupFaceStart=faceStart,GroupFaceCount=faceCount,GroupRadius=radius,
                    FaceA=fa,FaceB=fb,FaceC=fc,PatchVertexStart=vStart,PatchVertexCount=vCount,PatchVertices=vertices,
                    GroupCount=layout.GroupCount,PatchCount=layout.PatchCount
                };
                Kernel.Evaluate(ref data);
            }
        }

        [BurstCompile]
        internal static class Kernel
        {
            public struct Data
            {
                public float* Positions,PatchLo,PatchHi,GroupRadius;
                public byte* Separated,PatchState;
                public int* GroupQuery,GroupPatch,GroupFaceStart,GroupFaceCount,FaceA,FaceB,FaceC,PatchVertexStart,PatchVertexCount,PatchVertices;
                public int GroupCount,PatchCount;
            }
            private const float Limit=ManagedFaceSweepPrefilter.CoordinateLimit;
            private const double DegenerateAbsolute=ManagedFaceSweepPrefilter.DegenerateAbsolute,DegenerateRelative=ManagedFaceSweepPrefilter.DegenerateRelative;
            private const double PlaneMargin=ManagedFaceSweepPrefilter.PlaneMargin;

            [BurstCompile(FloatMode=FloatMode.Strict,FloatPrecision=FloatPrecision.Standard)]
            public static void Evaluate(ref Data d)
            {
                for(int i=0;i<d.PatchCount;i++)d.PatchState[i]=0;
                for(int g=0;g<d.GroupCount;g++)d.Separated[g]=Separated(ref d,g)?(byte)1:(byte)0;
            }

            private static bool Bounded(float x,float y,float z)=>Math.Abs(x)<=Limit&&Math.Abs(y)<=Limit&&Math.Abs(z)<=Limit;

            private static bool Separated(ref Data d,int g)
            {
                float r=d.GroupRadius[g];
                float* p=d.Positions+3*d.GroupQuery[g];
                if(!Bounded(p[0],p[1],p[2])||float.IsNaN(r)||float.IsInfinity(r)||r>Limit)return false;
                int patch=d.GroupPatch[g];
                float lx,ly,lz,hx,hy,hz;
                if(patch>=0)
                {
                    if(d.PatchState[patch]==0)
                    {
                        int start=d.PatchVertexStart[patch],end=start+d.PatchVertexCount[patch];
                        float* v0=d.Positions+3*d.PatchVertices[start];
                        lx=hx=v0[0];ly=hy=v0[1];lz=hz=v0[2];
                        byte state=1;
                        for(int k=start;k<end;k++)
                        {
                            float* v=d.Positions+3*d.PatchVertices[k];
                            if(!Bounded(v[0],v[1],v[2])){state=3;break;}
                            lx=Math.Min(lx,v[0]);ly=Math.Min(ly,v[1]);lz=Math.Min(lz,v[2]);
                            hx=Math.Max(hx,v[0]);hy=Math.Max(hy,v[1]);hz=Math.Max(hz,v[2]);
                        }
                        float* lo=d.PatchLo+3*patch;float* hi=d.PatchHi+3*patch;
                        lo[0]=lx;lo[1]=ly;lo[2]=lz;hi[0]=hx;hi[1]=hy;hi[2]=hz;
                        d.PatchState[patch]=state;
                    }
                    if(d.PatchState[patch]==3)return false;
                    float* l=d.PatchLo+3*patch;float* h=d.PatchHi+3*patch;
                    lx=l[0];ly=l[1];lz=l[2];hx=h[0];hy=h[1];hz=h[2];
                }
                else
                {
                    if(d.GroupFaceCount[g]!=1)return false;
                    int f=d.GroupFaceStart[g];
                    float* a=d.Positions+3*d.FaceA[f];float* b=d.Positions+3*d.FaceB[f];float* c=d.Positions+3*d.FaceC[f];
                    if(!Bounded(a[0],a[1],a[2])||!Bounded(b[0],b[1],b[2])||!Bounded(c[0],c[1],c[2]))return false;
                    lx=Math.Min(a[0],Math.Min(b[0],c[0]));ly=Math.Min(a[1],Math.Min(b[1],c[1]));lz=Math.Min(a[2],Math.Min(b[2],c[2]));
                    hx=Math.Max(a[0],Math.Max(b[0],c[0]));hy=Math.Max(a[1],Math.Max(b[1],c[1]));hz=Math.Max(a[2],Math.Max(b[2],c[2]));
                }
                double pad=(double)r+.002;
                if(!((double)p[0]-hx>pad||lx-(double)p[0]>pad||
                    (double)p[1]-hy>pad||ly-(double)p[1]>pad||
                    (double)p[2]-hz>pad||lz-(double)p[2]>pad))
                    return PlanesSeparated(ref d,g,p,r);
                if(patch>=0)
                {
                    if(d.PatchState[patch]==1)d.PatchState[patch]=MembersValid(ref d,g)?(byte)2:(byte)3;
                    return d.PatchState[patch]==2;
                }
                return MembersValid(ref d,g);
            }

            private static bool PlanesSeparated(ref Data d,int g,float* p,float r)
            {
                if(!MembersValid(ref d,g))return false;
                double limit=r+PlaneMargin;
                int first=d.GroupFaceStart[g],last=first+d.GroupFaceCount[g];
                for(int f=first;f<last;f++)
                {
                    float* a=d.Positions+3*d.FaceA[f];float* b=d.Positions+3*d.FaceB[f];float* c=d.Positions+3*d.FaceC[f];
                    double abx=(double)b[0]-a[0],aby=(double)b[1]-a[1],abz=(double)b[2]-a[2];
                    double acx=(double)c[0]-a[0],acy=(double)c[1]-a[1],acz=(double)c[2]-a[2];
                    double nx=aby*acz-abz*acy,ny=abz*acx-abx*acz,nz=abx*acy-aby*acx;
                    double length=Math.Sqrt(nx*nx+ny*ny+nz*nz);
                    double distance=Math.Abs(nx*((double)p[0]-a[0])+ny*((double)p[1]-a[1])+nz*((double)p[2]-a[2]))/length;
                    if(!(distance>limit))return false;
                }
                return true;
            }
            private static bool MembersValid(ref Data d,int g)
            {
                int first=d.GroupFaceStart[g],last=first+d.GroupFaceCount[g];
                for(int f=first;f<last;f++)
                {
                    float* a=d.Positions+3*d.FaceA[f];float* b=d.Positions+3*d.FaceB[f];float* c=d.Positions+3*d.FaceC[f];
                    float abx=b[0]-a[0],aby=b[1]-a[1],abz=b[2]-a[2];
                    float acx=c[0]-a[0],acy=c[1]-a[1],acz=c[2]-a[2];
                    float cx=aby*acz-abz*acy,cy=abz*acx-abx*acz,cz=abx*acy-aby*acx;
                    double aa=(double)abx*abx+(double)aby*aby+(double)abz*abz;
                    double bb=(double)acx*acx+(double)acy*acy+(double)acz*acz;
                    double det=(double)cx*cx+(double)cy*cy+(double)cz*cz;
                    if(!(det>=DegenerateAbsolute&&det>=DegenerateRelative*aa*bb)||double.IsInfinity(det))return false;
                }
                return true;
            }
        }
    }
}
