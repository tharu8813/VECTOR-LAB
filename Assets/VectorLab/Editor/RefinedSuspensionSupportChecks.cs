using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedSuspensionSupportChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            const float dt=1f/120;
            var m=new RefinedFrontChassis(refineCabinSkin:true);
            var s=m.CreateSolverForPreset(RefinedFrontChassis.SolverPreset.FastResearchBendReuse);
            var graph=new RefinedComponentGraph(m,s);
            var support=new RefinedSuspensionSupport(m);
            var samples=new RefinedSuspensionSupport.Sample[4];
            var heights=new float[4];
            float sum=0;Vector3 torque=Vector3.zero;
            Require(Math.Abs(support.TotalMass-1500)<.1f,"Suspension mass");
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                var rest=support.Evaluate(corner,s.Position,s.Velocity);
                Require(rest.Force>0&&rest.Compression>0&&rest.Compression<RefinedSuspensionSupport.MaxCompression,"Rest preload");
                sum+=rest.Force;torque+=Vector3.Cross(rest.Mount-support.RestCenterOfMass,Vector3.up*rest.Force);
                Vector3 Rest(int n)=>m.Node(n).Position;
                Vector3 Zero(int n)=>Vector3.zero;
                var bump=support.Evaluate(corner,Rest,Zero,.02f);
                Require(Math.Abs(bump.Force-rest.Force-700)<.1f,"Ground bump response");
                Require(support.Evaluate(corner,Rest,n=>Vector3.down).Force>rest.Force,"Compression damping");
                Require(support.Evaluate(corner,Rest,n=>Vector3.up*10).Force==0,"No tensile damping");
                Require(support.Evaluate(corner,n=>Rest(n)+Vector3.up,Zero).Force==0,"Airborne support");
                Require(support.Evaluate(corner,Rest,n=>Vector3.down*100,10).Force==RefinedSuspensionSupport.MaxForce,"Force cap");
                Require(support.Evaluate(corner,Rest,Zero,0,false).Force==0,"Detached mount support");
            }
            Require(Math.Abs(sum-support.TotalMass*RefinedSuspensionSupport.Gravity)<.1f&&torque.magnitude<.1f,"Static force and moment balance");
            var before=s.Momentum();
            heights[3]=float.NaN;bool rejected=false;
            try{support.ApplyTick(s,graph,dt,heights,samples);}catch(ArgumentException){rejected=true;}
            Require(rejected&&(s.Momentum()-before).sqrMagnitude==0,"Invalid tick partially applied");
            heights[3]=0;
            var impulse=support.ApplyTick(s,graph,dt,heights,samples);
            Require((s.Momentum()-before-impulse).magnitude<.01f&&Math.Abs(impulse.y-sum*dt)<.01f,"Nodal impulse balance");
            for(int i=0;i<4;i++)
            {
                var corner=(RefinedSuspensionSupport.Corner)i;
                for(int k=0;k<2;k++)
                {
                    int n=support.MountNode(corner,k);
                    Require(Vector3.Distance(s.Velocity(n)*m.Node(n).Mass,Vector3.up*(samples[i].Force*dt*.5f))<.01f,"Mount impulse distribution");
                }
            }
            Require(s.AppliedImpulseWork>0,"Impulse work accounting");
            s.Reset();graph.Refresh();
            Require(s.MinimumMaterialSubsteps(dt)>0&&s.MinimumMaterialSubsteps(dt)<=92,"Material step guard");
            float maxMomentumError=0;
            for(int frame=0;frame<12;frame++)
            {
                var p0=s.Momentum();var reaction=support.ApplyTick(s,graph,dt,heights,samples);
                s.Step(dt,92,Vector3.down*RefinedSuspensionSupport.Gravity);
                var expected=p0+reaction+Vector3.down*(support.TotalMass*RefinedSuspensionSupport.Gravity*dt);
                float error=(s.Momentum()-expected).magnitude;
                Require(!float.IsNaN(error)&&!float.IsInfinity(error)&&error<2,"Coupled gravity/reaction momentum");
                maxMomentumError=Math.Max(maxMomentumError,error);
            }
            s.Reset();graph.Refresh();
            // Cut a mount's component boundary, including all nodes linked
            // by persistent crush elements (which cannot be fractured).
            int node=support.MountNode(RefinedSuspensionSupport.Corner.FrontLeft,0);
            var group=new bool[m.NodeCount];group[node]=true;
            bool changed;
            do
            {
                changed=false;
                for(int i=0;i<m.CrushCount;i++)
                {
                    var c=m.Crush(i);
                    if(group[c.A]==group[c.B])continue;
                    group[c.A]=group[c.B]=true;changed=true;
                }
            }while(changed);
            for(int i=0;i<m.BeamCount;i++){var b=m.Beam(i);if(group[b.A]!=group[b.B])s.BreakBeam(i);}
            graph.Refresh();Require(!graph.IsAttached(node),"Mount separation fixture");
            support.ApplyTick(s,graph,dt,heights,samples);
            Require(!samples[0].Attached&&samples[0].Force==0,"Separated mount still receives ground load");
            s.Reset();graph.Refresh();support.ApplyTick(s,graph,dt,heights,samples);
            Require(samples[0].Attached&&samples[0].Force>0,"Mount reset");
            Debug.Log(FormattableString.Invariant($"VECTOR LAB SUSPENSION SUPPORT PASS | mass {support.TotalMass:F2} kg | rest load {sum:F2} N | moment {torque.magnitude:F5} Nm | 12 coupled ticks max momentum error {maxMomentumError:F6} Ns"));
        }
    }
}
