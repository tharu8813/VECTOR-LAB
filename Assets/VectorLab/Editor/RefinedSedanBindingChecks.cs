using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedSedanBindingChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        private static bool Same(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        public static void Run()
        {
            var asset=RefinedSedanAsset.Parse(File.ReadAllText("Assets/VectorLab/Sedan.json"));
            int triangles=0;foreach(var p in asset.panels)triangles+=p.indices.Length/3;
            Require(asset.vertices.Length==2008&&asset.panels.Length==8&&triangles==1010,"Sedan source topology");
            var m=new RefinedFrontChassis(refineCabinSkin:true);
            var binding=new RefinedSedanBinding(m,asset.vertices);
            var vertices=new Vector3[binding.VertexCount];
            var s=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse,roofStriker:true);
            binding.CopyVertices(s,vertices);
            var rest=(Vector3[])vertices.Clone();
            var coincident=new Dictionary<Vector3,int>();
            for(int i=0;i<vertices.Length;i++)
            {
                Require(Same(rest[i],asset.vertices[i]+RefinedSedanBinding.AssetOffset),"Rest pose");
                float total=0;
                for(int k=0;k<RefinedSedanBinding.Influences;k++)
                {
                    int id=binding.AnchorId(i,k);float w=binding.Weight(i,k);
                    Require(id>=0&&id<m.NodeCount&&(id<IntegratedPowertrainChassis.LeftSubframe||id>=106)&&w>=0&&w<=1,"Anchor/weight bounds");
                    total+=w;
                }
                Require(Math.Abs(total-1)<1e-6,"Normalized weights");
                if(!coincident.ContainsKey(asset.vertices[i]))coincident.Add(asset.vertices[i],i);
            }
            Vector3 shift=new Vector3(.25f,-.125f,.5f);
            binding.CopyVertices(i=>m.Node(i).Position+shift,vertices);
            for(int i=0;i<vertices.Length;i++)Require(Vector3.Distance(vertices[i],rest[i]+shift)<1e-5,"Rigid translation");
            binding.CopyVertices(i=>m.Node(i).Position+(i>=88&&i<106?shift:Vector3.zero),vertices);
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Powertrain motion leaked to body");
            // Match a prescribed rigid transform of every physical anchor.
            // The old displacement-only path remains available for comparison.
            var corrected=new RefinedSedanBinding(m,asset.vertices,rotationAware:true);
            var legacyVertices=new Vector3[vertices.Length];
            float worstRotationError=0,worstLegacyError=0;
            foreach(var rotation in new[]{Quaternion.AngleAxis(90,Vector3.up),
                Quaternion.AngleAxis(37,new Vector3(1,2,3)),Quaternion.AngleAxis(180,Vector3.forward)})
            {
                Vector3 Pose(int i)=>rotation*m.Node(i).Position+shift;
                corrected.CopyVertices(Pose,vertices);
                binding.CopyVertices(Pose,legacyVertices);
                Require(corrected.RotationFrameValid,"Rigid frame invalid");
                for(int i=0;i<vertices.Length;i++)
                {
                    var expected=rotation*rest[i]+shift;
                    worstRotationError=Math.Max(worstRotationError,Vector3.Distance(vertices[i],expected));
                    worstLegacyError=Math.Max(worstLegacyError,Vector3.Distance(legacyVertices[i],expected));
                    Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Rotation seam");
                }
            }
            Require(worstRotationError<.00002f&&worstLegacyError>.01f,"Rigid transform correction");
            corrected.CopyVertices(i=>shift,vertices);
            binding.CopyVertices(i=>shift,legacyVertices);
            Require(!corrected.RotationFrameValid,"Collapsed frame accepted");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],legacyVertices[i]),"Collapsed frame fallback");
            corrected.CopyVertices(i=>new Vector3(m.Node(i).Position.x+m.Node(i).Position.z*.001f,0,0),vertices);
            Require(!corrected.RotationFrameValid,"Collinear frame accepted");
            corrected.CopyVertices(s,vertices);
            Require(corrected.RotationFrameValid,"Frame did not recover");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Corrected rest pose");
            double initial=s.ElapsedTime;
            s.ApplyImpulse(m.NodeCount,Vector3.down*(3*PanelCoupon.StrikerMass));
            for(int i=0;i<30;i++)s.Step(1f/120,92,Vector3.zero);
            double elapsed=s.ElapsedTime,energy=s.EnergyBalanceResidual();
            binding.CopyVertices(s,vertices);
            float displacement=0;
            for(int i=0;i<vertices.Length;i++)
            {
                displacement=Math.Max(displacement,Vector3.Distance(vertices[i],rest[i]));
                Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Duplicate vertex seam");
            }
            Require(displacement>.001f&&elapsed>initial&&s.ElapsedTime==elapsed&&s.EnergyBalanceResidual()==energy,"Roof deformation / read-only binding");
            corrected.CopyVertices(s,vertices);
            Require(corrected.RotationFrameValid&&s.ElapsedTime==elapsed&&s.EnergyBalanceResidual()==energy,"Corrected impact pose or solver mutation");
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],vertices[coincident[asset.vertices[i]]]),"Corrected impact seam");
            s.Reset();corrected.CopyVertices(s,vertices);
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Corrected reset");
            binding.CopyVertices(s,vertices);
            for(int i=0;i<vertices.Length;i++)Require(Same(vertices[i],rest[i]),"Reset restores sedan mesh");
            bool rejected=false;
            try{binding.CopyVertices(s,new Vector3[1]);}catch(ArgumentException){rejected=true;}
            Require(rejected,"Invalid output buffer accepted");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SEDAN BINDING PASS | {vertices.Length} vertices | {triangles} triangles | roof displacement {displacement:F5} m | rigid error {worstLegacyError:F6}->{worstRotationError:F6} m"));
        }
    }
}
