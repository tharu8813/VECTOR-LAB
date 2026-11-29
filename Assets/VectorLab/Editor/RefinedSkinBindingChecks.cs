using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedSkinBindingChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        public static void Run()
        {
            var m=new RefinedFrontChassis(refineCabinSkin:true);
            var front=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,frontalWall:true);
            float leading=float.NegativeInfinity;
            for(int i=0;i<m.NodeCount;i++)leading=Mathf.Max(leading,m.Node(i).Position.z+m.Node(i).Radius);
            Require(front.PlaneCount==1&&front.BoxCount==0,"Front obstacle count");
            var plane=front.PlaneGeometry(0);
            Require(Same(plane.Normal,Vector3.back)&&plane.Offset==-(leading+.15f),"Front obstacle geometry");
            foreach(int sign in new[]{-1,1})
            {
                var side=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,sideObstacle:sign);
                leading=float.NegativeInfinity;
                for(int i=0;i<m.NodeCount;i++)leading=Mathf.Max(leading,sign*m.Node(i).Position.x+m.Node(i).Radius);
                float near=leading+.15f,far=near+.5f;
                Require(side.PlaneCount==0&&side.BoxCount==1,"Side obstacle count");
                var box=side.BoxGeometry(0);
                Require(Same(box.Min,new Vector3(sign<0?-far:near,.2f,-.22f))&&
                    Same(box.Max,new Vector3(sign<0?-near:far,1.4f,.22f)),"Side obstacle geometry");
            }
            var s=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,roofStriker:true);
            Require(s.PlaneCount==0&&s.BoxCount==0&&s.NodeCount==m.NodeCount+1,"Roof obstacle geometry");
            var b=new RefinedSkinBinding(m,s);
            var v=new Vector3[RefinedSkinBinding.VerticesPerPanel];
            var t=new int[RefinedSkinBinding.IndicesPerPanel];
            for(int p=0;p<5;p++)
            {
                var panel=(RefinedSkinBinding.Panel)p;
                b.CopyVertices(panel,v);
                var seen=new System.Collections.Generic.HashSet<int>();
                for(int i=0;i<v.Length;i++)
                {
                    int id=b.NodeId(panel,i);
                    Require(id>=0&&id<m.NodeCount&&seen.Add(id)&&Same(v[i],m.Node(id).Position),"Rest binding");
                }
                Require(b.CopyTriangles(panel,t)==96,"Rest triangle count");
                for(int i=0;i<96;i+=3)
                {
                    var normal=Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]);
                    Require(normal.sqrMagnitude>0,"Degenerate rest triangle");
                    for(int j=0;j<3;j++)
                    {
                        int k=i+j;
                        Require(t[k]==b.TriangleIndex(panel,k),"Triangle order");
                        var edge=m.Beam(b.EdgeBeam(panel,k));
                        int a=b.NodeId(panel,t[k]),c=b.NodeId(panel,t[i+(j+1)%3]);
                        Require((edge.A==a&&edge.B==c)||(edge.A==c&&edge.B==a),"Edge mapping");
                    }
                }
                int broken=b.EdgeBeam(panel,0);
                int expected=0;
                for(int i=0;i<96;i+=3)
                    if(b.EdgeBeam(panel,i)!=broken&&b.EdgeBeam(panel,i+1)!=broken&&b.EdgeBeam(panel,i+2)!=broken)expected+=3;
                Require(s.BreakBeam(broken)&&expected<96,"Commanded fracture setup");
                double elapsed=s.ElapsedTime,energy=s.EnergyBalanceResidual();
                Require(b.CopyTriangles(panel,t)==expected,"Fracture visibility");
                int cursor=0;
                for(int i=0;i<96;i+=3)
                    if(b.EdgeBeam(panel,i)!=broken&&b.EdgeBeam(panel,i+1)!=broken&&b.EdgeBeam(panel,i+2)!=broken)
                        for(int k=0;k<3;k++)Require(t[cursor++]==b.TriangleIndex(panel,i+k),"Retained triangle order");
                Require(b.CopyTriangles(panel,t,false)==96,"Unfiltered topology");
                Require(s.IsBroken(broken)&&s.ElapsedTime==elapsed&&s.EnergyBalanceResidual()==energy,"Binding mutated solver");
                s.Reset();
                Require(b.CopyTriangles(panel,t)==96&&!s.IsBroken(broken),"Reset restores visible topology");
            }
            const RefinedSkinBinding.Panel roof=RefinedSkinBinding.Panel.Roof;
            b.CopyVertices(roof,v);
            float initial=Vector3.Distance(v[12],v[0]);
            s.ApplyImpulse(m.NodeCount,Vector3.down*(3*PanelCoupon.StrikerMass));
            for(int i=0;i<30;i++)s.Step(1f/120,92,Vector3.zero);
            b.CopyVertices(roof,v);
            Require(Math.Abs(Vector3.Distance(v[12],v[0])-initial)>.0001,"Expected local deformation");
            for(int i=0;i<v.Length;i++)Require(Same(v[i],s.Position(b.NodeId(roof,i))),"Deformed vertex mismatch");
            s.Reset();b.CopyVertices(roof,v);
            for(int i=0;i<v.Length;i++)Require(Same(v[i],m.Node(b.NodeId(roof,i)).Position),"Rest vertices after reset");
            Debug.Log("VECTOR LAB REFINED SKIN BINDING PASS | five patches, 125 vertices, 160 triangles, fracture filtering and reset");
        }
    }
}
