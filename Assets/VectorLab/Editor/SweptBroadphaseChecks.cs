using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class SweptBroadphaseChecks
    {
        internal static void Run()
        {
            var rng=new System.Random(519);
            var p=new Vector3[192];var v=new Vector3[p.Length];var r=new float[p.Length];
            for(int i=0;i<p.Length;i++)
            {
                p[i]=RandomVector(rng,4);v[i]=RandomVector(rng,120);
                r[i]=i%17==0?0:.05f+(float)rng.NextDouble()*.25f;
            }
            var broadphase=new SweptContactBroadphase(r);
            for(int frame=0;frame<5;frame++)
            {
                float h=.005f+frame*.008f;
                var list=broadphase.Build(p,v,h);
                var set=new HashSet<long>(list);
                Require(set.Count==list.Count,"Duplicate swept candidate");
                for(int i=1;i<list.Count;i++) Require(list[i-1]<list[i],"Unsorted swept candidate");
                for(int a=0;a<p.Length;a++)
                for(int b=a+1;b<p.Length;b++)
                    if(r[a]>0&&r[b]>0&&SweptSpherePair.TryHit(p[a],p[b],(v[b]-v[a])*h,r[a],r[b],out _))
                        Require(set.Contains(((long)a<<32)|(uint)b),"Swept broadphase missed TOI");
                for(int i=0;i<p.Length;i++) p[i]+=v[i]*h;
            }
            // Long crossing trajectories have disjoint endpoint bounds but overlapping swept bounds.
            var crossing=new SweptContactBroadphase(new[]{.1f,.1f});
            Require(crossing.Build(new[]{Vector3.left,Vector3.right},
                new[]{Vector3.right*240,Vector3.left*120},1f/120).Count==1,"Crossing path omitted");

            var fast=Fixture(true);var reference=Fixture(false);
            foreach(var s in new[]{fast,reference})
            {
                s.ApplyImpulse(0,Vector3.left*480);
                s.Step(1f/120,1,Vector3.zero);
            }
            for(int i=0;i<3;i++)
                Require((fast.Position(i)-reference.Position(i)).magnitude<1e-5f &&
                    (fast.Velocity(i)-reference.Velocity(i)).magnitude<1e-5f,"Unified CCD reference mismatch");
            Require(fast.SweptSelfContactCount==reference.SweptSelfContactCount &&
                fast.SweptContactCount==reference.SweptContactCount &&
                Math.Abs(fast.TotalContactKineticLoss-reference.TotalContactKineticLoss)<.001 &&
                fast.SweptSelfCandidateChecks<reference.SweptSelfCandidateChecks,"Unified CCD diagnostics mismatch");

            int small=Grid(8),large=Grid(16),biggest=Grid(20);
            Require(small==448&&large==3840&&biggest==7600,"Grid swept count mismatch");
            var nodes=new NodeBeamSolver.NodeSpec[4096];
            for(int i=0;i<nodes.Length;i++)
                nodes[i]=new NodeBeamSolver.NodeSpec(new Vector3(i%16,(i/16)%16,i/256),1,false,.1f);
            var sparse=new NodeBeamSolver(nodes,Array.Empty<NodeBeamSolver.BeamSpec>(),
                selfContactSettings:new SelfContactSettings(iterations:1),continuousSelfContact:true);
            sparse.Step(1f/120,1,Vector3.zero);
            Require(sparse.SweptSelfCandidateChecks==0&&sparse.SweptBoundsChecks>0&&
                sparse.SweptSelfContactCount==0,"Large sparse CCD fixture");
            sparse.Reset();
            Require(sparse.SweptBoundsChecks==0&&sparse.LastSweptCandidateCount==0,"Broadphase reset");
            Debug.Log($"VECTOR LAB SWEPT BROADPHASE PASS | 512: {small} | 4096: {large} | 8000: {biggest}");
        }
        private static Vector3 RandomVector(System.Random r,float scale)=>new Vector3(
            (float)(r.NextDouble()*2-1)*scale,(float)(r.NextDouble()*2-1)*scale,(float)(r.NextDouble()*2-1)*scale);
        private static int Grid(int side)
        {
            int n=side*side*side;
            var p=new Vector3[n];var v=new Vector3[n];var radii=new float[n];
            for(int i=0;i<n;i++)
            {
                p[i]=new Vector3(i%side,(i/side)%side,i/(side*side));v[i]=Vector3.right*120;radii[i]=.1f;
            }
            return new SweptContactBroadphase(radii).Build(p,v,1f/120).Count;
        }
        private static NodeBeamSolver Fixture(bool spatial)=>new NodeBeamSolver(new[]{
            new NodeBeamSolver.NodeSpec(Vector3.right*.6f,2,false,.1f),
            new NodeBeamSolver.NodeSpec(Vector3.right*1.6f,2,false,.1f),
            new NodeBeamSolver.NodeSpec(new Vector3(10,10,10),2,false,.1f)},
            Array.Empty<NodeBeamSolver.BeamSpec>(),
            contactPlanes:new[]{new StaticPlaneContact(Vector3.right,0,1)},
            selfContactSettings:new SelfContactSettings(1,useSpatialHash:spatial),
            continuousStaticContact:true,continuousSelfContact:true);
        private static void Require(bool ok,string message)
        { if(!ok) throw new InvalidOperationException(message); }
    }
}
