using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Batch "certainly separated" decision for every discrete face-contact
    // group at the start of a sweep. A group marked 1 is one the solver's own
    // per-group code would skip with no observable effect: its node is outside
    // the group's patch (or single triangle) bounds by more than radius + 2 mm,
    // computed with the same double-precision arithmetic, and every member
    // triangle is non-degenerate with a 4x margin over the solver's threshold.
    // Anything uncertain is 0 and goes through the original path, so results
    // are bit-identical. The managed version is the reference; a Burst version
    // (Unity only) must produce the same flags.
    public sealed class FaceSweepLayout
    {
        public readonly int GroupCount,PatchCount;
        // Per group: query node, its radius, patch id (-1 for single-face groups), member faces.
        public readonly int[] GroupQuery,GroupPatch,GroupFaceStart,GroupFaceCount;
        public readonly float[] GroupRadius;
        // Member triangles, flattened in group order (A, B, C node indices).
        public readonly int[] FaceA,FaceB,FaceC;
        // Patch vertex lists, flattened.
        public readonly int[] PatchVertexStart,PatchVertexCount,PatchVertices;
        // Per node: groups whose flag depends on its position (query node,
        // patch vertex or member triangle vertex). A face response moves only
        // its four nodes, so only these flags go stale.
        public readonly int[] NodeGroupStart,NodeGroupCount,NodeGroups;
        public FaceSweepLayout(int[] groupQuery,float[] groupRadius,int[] groupPatch,int[] groupFaceStart,int[] groupFaceCount,
            int[] faceA,int[] faceB,int[] faceC,int[] patchVertexStart,int[] patchVertexCount,int[] patchVertices,int nodeCount)
        {
            GroupQuery=groupQuery;GroupRadius=groupRadius;GroupPatch=groupPatch;GroupFaceStart=groupFaceStart;GroupFaceCount=groupFaceCount;
            FaceA=faceA;FaceB=faceB;FaceC=faceC;
            PatchVertexStart=patchVertexStart;PatchVertexCount=patchVertexCount;PatchVertices=patchVertices;
            GroupCount=groupQuery.Length;PatchCount=patchVertexStart.Length;
            var dependents=new System.Collections.Generic.SortedSet<int>[nodeCount];
            void Add(int node,int group){(dependents[node]??=new System.Collections.Generic.SortedSet<int>()).Add(group);}
            for(int g=0;g<GroupCount;g++)
            {
                Add(groupQuery[g],g);
                for(int f=groupFaceStart[g];f<groupFaceStart[g]+groupFaceCount[g];f++){Add(faceA[f],g);Add(faceB[f],g);Add(faceC[f],g);}
                int patch=groupPatch[g];
                if(patch>=0)for(int k=patchVertexStart[patch];k<patchVertexStart[patch]+patchVertexCount[patch];k++)Add(patchVertices[k],g);
            }
            NodeGroupStart=new int[nodeCount];NodeGroupCount=new int[nodeCount];
            var flat=new System.Collections.Generic.List<int>();
            for(int n=0;n<nodeCount;n++)
            {
                NodeGroupStart[n]=flat.Count;
                if(dependents[n]!=null)flat.AddRange(dependents[n]);
                NodeGroupCount[n]=flat.Count-NodeGroupStart[n];
            }
            NodeGroups=flat.ToArray();
        }
        // Clear the flags that depend on a node whose position just changed.
        public void Invalidate(int node,byte[] separated)
        {
            for(int k=NodeGroupStart[node],end=k+NodeGroupCount[node];k<end;k++)separated[NodeGroups[k]]=0;
        }
    }

    public interface IFaceSweepPrefilter
    {
        // Writes 1 to separated[g] only for groups certainly separated at these positions.
        void Evaluate(FaceSweepLayout layout,Vector3[] positions,byte[] separated);
    }

    public sealed class ManagedFaceSweepPrefilter:IFaceSweepPrefilter
    {
        public static readonly ManagedFaceSweepPrefilter Instance=new ManagedFaceSweepPrefilter();
        // Same bounds as NodeFaceContact: coordinates beyond 4 km fall back to exact geometry.
        public const float CoordinateLimit=NodeFaceContact.CoordinateLimit;
        // Margin over NodeFaceContact.ValidateSeparatedTriangle's thresholds
        // (1e-16 absolute, 1e-10 relative) so float rounding differences in
        // another compiler cannot turn a degenerate face into a skipped one.
        public const double DegenerateAbsolute=4e-16,DegenerateRelative=4e-10;
        // A node farther than radius + this margin from every member's plane is
        // farther still from the triangles, so the per-group path would find
        // no contact (distance to a plane is a lower bound on distance to a
        // triangle in it). The margin dwarfs float rounding in either kernel.
        public const double PlaneMargin=1e-4;
        // Per-patch scratch, rebuilt lazily in each evaluation: 0 unknown,
        // 1 box built, 2 box built and every member triangle certainly valid,
        // 3 box built but a member is unbounded or possibly degenerate.
        private byte[] patchState;private Vector3[] patchLo,patchHi;

        public void Evaluate(FaceSweepLayout layout,Vector3[] positions,byte[] separated)
        {
            if(patchState==null||patchState.Length<layout.PatchCount)
            {patchState=new byte[layout.PatchCount];patchLo=new Vector3[layout.PatchCount];patchHi=new Vector3[layout.PatchCount];}
            Array.Clear(patchState,0,layout.PatchCount);
            for(int g=0;g<layout.GroupCount;g++)separated[g]=Separated(layout,positions,g)?(byte)1:(byte)0;
        }

        private static bool Bounded(Vector3 v)=>Math.Abs(v.x)<=CoordinateLimit&&Math.Abs(v.y)<=CoordinateLimit&&Math.Abs(v.z)<=CoordinateLimit;

        private bool Separated(FaceSweepLayout layout,Vector3[] positions,int g)
        {
            float radius=layout.GroupRadius[g];
            var p=positions[layout.GroupQuery[g]];
            if(!Bounded(p)||float.IsNaN(radius)||float.IsInfinity(radius)||radius>CoordinateLimit)return false;
            int patch=layout.GroupPatch[g];
            Vector3 lo,hi;
            if(patch>=0)
            {
                if(patchState[patch]==0)
                {
                    int start=layout.PatchVertexStart[patch],end=start+layout.PatchVertexCount[patch];
                    lo=hi=positions[layout.PatchVertices[start]];
                    bool bounded=true;
                    for(int k=start;k<end;k++)
                    {
                        var v=positions[layout.PatchVertices[k]];
                        if(!Bounded(v)){bounded=false;break;}
                        lo=new Vector3(Math.Min(lo.x,v.x),Math.Min(lo.y,v.y),Math.Min(lo.z,v.z));
                        hi=new Vector3(Math.Max(hi.x,v.x),Math.Max(hi.y,v.y),Math.Max(hi.z,v.z));
                    }
                    patchLo[patch]=lo;patchHi[patch]=hi;patchState[patch]=bounded?(byte)1:(byte)3;
                }
                if(patchState[patch]==3)return false;
                lo=patchLo[patch];hi=patchHi[patch];
            }
            else
            {
                if(layout.GroupFaceCount[g]!=1)return false;
                int f=layout.GroupFaceStart[g];
                Vector3 a=positions[layout.FaceA[f]],b=positions[layout.FaceB[f]],c=positions[layout.FaceC[f]];
                if(!Bounded(a)||!Bounded(b)||!Bounded(c))return false;
                lo=new Vector3(Math.Min(a.x,Math.Min(b.x,c.x)),Math.Min(a.y,Math.Min(b.y,c.y)),Math.Min(a.z,Math.Min(b.z,c.z)));
                hi=new Vector3(Math.Max(a.x,Math.Max(b.x,c.x)),Math.Max(a.y,Math.Max(b.y,c.y)),Math.Max(a.z,Math.Max(b.z,c.z)));
            }
            double pad=(double)radius+.002;
            if(!((double)p.x-hi.x>pad||lo.x-(double)p.x>pad||
                (double)p.y-hi.y>pad||lo.y-(double)p.y>pad||
                (double)p.z-hi.z>pad||lo.z-(double)p.z>pad))
                return PlanesSeparated(layout,positions,g,p,radius);
            // Groups sharing a patch have the same ordered member triangles,
            // so their validity is computed once per evaluation.
            if(patch>=0)
            {
                if(patchState[patch]==1)patchState[patch]=MembersValid(layout,positions,g)?(byte)2:(byte)3;
                return patchState[patch]==2;
            }
            return MembersValid(layout,positions,g);
        }
        // Inside the bounds: skip only if every member triangle is certainly
        // valid and the node is beyond radius + margin from each member's plane.
        private static bool PlanesSeparated(FaceSweepLayout layout,Vector3[] positions,int g,Vector3 p,float radius)
        {
            if(!MembersValid(layout,positions,g))return false;
            double limit=radius+PlaneMargin;
            int first=layout.GroupFaceStart[g],last=first+layout.GroupFaceCount[g];
            for(int f=first;f<last;f++)
            {
                Vector3 a=positions[layout.FaceA[f]],b=positions[layout.FaceB[f]],c=positions[layout.FaceC[f]];
                double abx=(double)b.x-a.x,aby=(double)b.y-a.y,abz=(double)b.z-a.z;
                double acx=(double)c.x-a.x,acy=(double)c.y-a.y,acz=(double)c.z-a.z;
                double nx=aby*acz-abz*acy,ny=abz*acx-abx*acz,nz=abx*acy-aby*acx;
                double length=Math.Sqrt(nx*nx+ny*ny+nz*nz);
                double distance=Math.Abs(nx*((double)p.x-a.x)+ny*((double)p.y-a.y)+nz*((double)p.z-a.z))/length;
                if(!(distance>limit))return false;
            }
            return true;
        }
        private static bool MembersValid(FaceSweepLayout layout,Vector3[] positions,int g)
        {
            int first=layout.GroupFaceStart[g],last=first+layout.GroupFaceCount[g];
            for(int f=first;f<last;f++)
            {
                Vector3 a=positions[layout.FaceA[f]],b=positions[layout.FaceB[f]],c=positions[layout.FaceC[f]];
                Vector3 ab=b-a,ac=c-a,cross=Vector3.Cross(ab,ac);
                double aa=Dot(ab,ab),bb=Dot(ac,ac),determinant=Dot(cross,cross);
                if(!(determinant>=DegenerateAbsolute&&determinant>=DegenerateRelative*aa*bb)||double.IsInfinity(determinant))return false;
            }
            return true;
        }
        private static double Dot(Vector3 a,Vector3 b)=>(double)a.x*b.x+(double)a.y*b.y+(double)a.z*b.z;
    }
}
