using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedCutSurfaceChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            // Two triangles in separate material groups, with duplicated
            // coincident seam vertices (as in the real sedan asset).
            var rest=new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.right,Vector3.zero,Vector3.down};
            var groups=new[]{new[]{0,1,2},new[]{3,4,5}};
            var cut=new RefinedCutSurface(rest,groups);
            var counts=new[]{3,3};
            cut.Refresh(rest,groups,counts);
            Require(cut.CutEdges==0&&cut.Vertices.Count==0,"Original boundary is not a cut");
            counts[1]=0;cut.Refresh(rest,groups,counts);
            Require(cut.CutEdges==1&&cut.Vertices.Count==8&&cut.Indices.Count==12,"Single exposed welded edge");
            Require(Vector3.Distance(cut.Vertices[0],rest[0])==0&&Vector3.Distance(cut.Vertices[1],rest[1])==0,"Edge position");
            Require(Math.Abs(Vector3.Distance(cut.Vertices[0],cut.Vertices[3])-RefinedCutSurface.Thickness)<1e-6f,"Sheet thickness");
            for(int i=0;i<cut.Indices.Count;i+=3)
            {
                var a=cut.Vertices[cut.Indices[i]];var b=cut.Vertices[cut.Indices[i+1]];var c=cut.Vertices[cut.Indices[i+2]];
                Require(Vector3.Cross(b-a,c-a).sqrMagnitude>0,"Degenerate generated triangle");
            }
            var rotation=Quaternion.AngleAxis(73,new Vector3(1,2,3));var shift=new Vector3(.2f,.3f,-.4f);
            var pose=new Vector3[rest.Length];
            for(int i=0;i<pose.Length;i++)pose[i]=rotation*rest[i]+shift;
            var originalCut=cut.Vertices.ToArray();cut.Refresh(pose,groups,counts);
            for(int i=0;i<originalCut.Length;i++)
                Require(Vector3.Distance(cut.Vertices[i],rotation*originalCut[i]+shift)<1e-5f,"Cut rigid transform");
            counts[0]=0;counts[1]=3;cut.Refresh(rest,groups,counts);
            Require(cut.CutEdges==1&&Vector3.Distance(cut.Vertices[0],rest[3])==0,"Other side survives");
            counts[1]=0;cut.Refresh(rest,groups,counts);Require(cut.CutEdges==0,"Both sides gone");
            counts[0]=3;counts[1]=0;
            cut.Refresh(new Vector3[rest.Length],groups,counts);Require(cut.CutEdges==0,"Collapsed cut");
            var nonmanifold=new RefinedCutSurface(rest,new[]{groups[0],groups[1],groups[0]});
            nonmanifold.Refresh(rest,new[]{groups[0],groups[1],groups[0]},new[]{3,0,0});
            Require(nonmanifold.CutEdges==0,"Nonmanifold edge must not fabricate a cut");
            counts[1]=3;cut.Refresh(rest,groups,counts);Require(cut.CutEdges==0,"Reset removes cut");
            Debug.Log("VECTOR LAB CUT SURFACE PASS | welded seam, original boundary, rigid transform, collapse, nonmanifold and reset");
        }
    }
}
