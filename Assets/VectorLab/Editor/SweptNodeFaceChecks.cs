using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class SweptNodeFaceChecks
    {
        private static readonly Vector3 A=Vector3.zero,B=Vector3.right*3,C=Vector3.up*3,Z=Vector3.zero;
        internal static void Run()
        {
            var face=Hit(new Vector3(1,1,2),Vector3.back*4,.2f,.45);
            Near(face.Weights.x,1.0/3,1e-6,"Interior weight");
            Require((face.Normal-Vector3.forward).magnitude<1e-5,"Interior normal");
            // Both endpoints are clear, so an endpoint-only check misses this.
            Require(NodeFaceContact.ClosestGeometry(new Vector3(1,1,-2),A,B,C).Distance>.2f,"Clear final endpoint");
            var edge=Hit(new Vector3(1.5f,-.12f,2),Vector3.back*4,.2f,.46);
            Require(edge.Weights.z==0&&Math.Abs(edge.Weights.x-.5)<1e-6,"Edge weights");
            var vertex=Hit(new Vector3(-.12f,-.09f,2),Vector3.back*4,.25f,.45);
            Require(vertex.Weights==Vector3.right,"Vertex weight");

            var moving=SweptNodeFace.Query(new Vector3(1,1,2),A,B,C,Vector3.back*3,
                Vector3.forward,Vector3.forward,Vector3.forward,.2f);
            CheckHit(moving,.45,"Moving triangle");
            // All vertices drift independently. B/C move toward the sphere
            // faster, producing a tilted triangle during the interval.
            var deform=SweptNodeFace.Query(new Vector3(1,1,2),A,B,C,Vector3.back*3,
                Z,Vector3.forward,Vector3.forward,.2f);
            // plane z=t*(x+y)/3; distance=(2-3t-2t/3)/sqrt(1+2t^2/9)
            double lo=0,hi=.6;
            for(int i=0;i<60;i++)
            {
                double t=(lo+hi)*.5;
                if((2-11*t/3)/Math.Sqrt(1+2*t*t/9)>.2)lo=t;else hi=t;
            }
            CheckHit(deform,hi,"Deforming triangle");
            Require(deform.Normal.z>.9f&&deform.Normal.x<0&&deform.Normal.y<0,"Deforming normal");

            var common=new Vector3(5,-4,3);
            var translated=SweptNodeFace.Query(new Vector3(1,1,2),A,B,C,Vector3.back*4+common,
                common,common,common,.2f);
            CheckHit(translated,.45,"Common drift invariance");
            var miss=SweptNodeFace.Query(new Vector3(5,5,2),A,B,C,Vector3.back*4,Z,Z,Z,.2f);
            Require(miss.State==SweptNodeFace.Status.Miss,"Outside swept triangle");
            var away=SweptNodeFace.Query(new Vector3(1,1,2),A,B,C,Vector3.forward,Z,Z,Z,.2f);
            Require(away.State==SweptNodeFace.Status.Miss,"Separating miss");
            var budget=SweptNodeFace.Query(new Vector3(1,1,2),A,B,C,Vector3.back*4,Z,Z,Z,.2f,maxSamples:1);
            Require(budget.State==SweptNodeFace.Status.Uncertain,"Budget must fail closed");
            var degenerate=SweptNodeFace.Query(new Vector3(1,1,2),A,B,B,Vector3.back*4,Z,Z,Z,.2f);
            Require(degenerate.State==SweptNodeFace.Status.Uncertain,"Degenerate sample must fail closed");
            var tangent=SweptNodeFace.Query(new Vector3(-.2f,0,2),A,B,C,Vector3.back*4,Z,Z,Z,.2f);
            Require(tangent.State!=SweptNodeFace.Status.Miss,"Grazing query cannot be silently missed");
            var initial=SweptNodeFace.Query(new Vector3(1,1,.1f),A,B,C,Z,Z,Z,Z,.2f);
            Require(initial.State==SweptNodeFace.Status.Candidate&&initial.Time==0,"Initial overlap");
            Debug.Log($"VECTOR LAB SWEPT NODE FACE PASS | face {face.Time:F8} | edge {edge.Time:F8} | deform {deform.Time:F8}");
        }
        private static SweptNodeFace.Result Hit(Vector3 p,Vector3 dp,float radius,double expected)
        {
            var hit=SweptNodeFace.Query(p,A,B,C,dp,Z,Z,Z,radius);
            CheckHit(hit,expected,"Static triangle");
            return hit;
        }
        private static void CheckHit(SweptNodeFace.Result r,double expected,string message)
        {
            Require(r.State==SweptNodeFace.Status.Candidate,message+" not candidate");
            Near(r.Time,expected,2e-6,message+" time");
            Require(Math.Abs(r.Weights.x+r.Weights.y+r.Weights.z-1)<1e-6&&
                Math.Abs(r.Normal.magnitude-1)<1e-5,message+" geometry");
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
