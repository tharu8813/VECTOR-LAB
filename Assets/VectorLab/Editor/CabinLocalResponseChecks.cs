using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class CabinLocalResponseChecks
    {
        private const float Step=1f/120;
        private static readonly Vector3 Gravity=Vector3.down*9.81f;
        private sealed class Model
        {
            public readonly string Label;
            public readonly int Rings;
            public readonly NodeBeamSolver.NodeSpec[] Nodes;
            public readonly NodeBeamSolver.BeamSpec[] Beams;
            public readonly NodeBeamSolver.BendSpec[] Bends;
            public readonly NodeBeamSolver.CrushSpec[] Crush;
            public Model(int mode)
            {
                var a=new RefinedChassis();var b=new DenseCabinChassis(mode==2);
                bool dense=mode!=0;Rings=dense?5:3;
                Label=mode==0?"coarse":mode==1?"dense":"dense-matched";
                Nodes=new NodeBeamSolver.NodeSpec[dense?b.NodeCount:a.NodeCount];
                Beams=new NodeBeamSolver.BeamSpec[dense?b.BeamCount:a.BeamCount];
                Bends=new NodeBeamSolver.BendSpec[dense?b.BendCount:a.BendCount];
                Crush=new NodeBeamSolver.CrushSpec[dense?b.CrushCount:a.CrushCount];
                for(int i=0;i<Nodes.Length;i++)Nodes[i]=dense?b.Node(i):a.Node(i);
                for(int i=0;i<Beams.Length;i++)Beams[i]=dense?b.Beam(i):a.Beam(i);
                for(int i=0;i<Bends.Length;i++)Bends[i]=dense?b.Bend(i):a.Bend(i);
                for(int i=0;i<Crush.Length;i++)Crush[i]=dense?b.Crush(i):a.Crush(i);
            }
            public NodeBeamSolver SideSolver(bool left)=>new NodeBeamSolver(Nodes,Beams,bendSpecs:Bends,compressionSpecs:Crush,
                contactBoxes:new[]{new StaticBoxContact(new Vector3(left?-1.47f:.97f,-1,-.35f),
                    new Vector3(left?-.97f:1.47f,2,.35f))},selfContactSettings:new SelfContactSettings(iterations:4),
                trackEnergy:true,constrainRestingContact:true);
            public NodeBeamSolver RoofSolver(float height)
            {
                Vector3 center=Vector3.zero;
                foreach(var n in Nodes)center+=n.Position*n.Mass;
                center/=1500;
                var q=Quaternion.AngleAxis(180,Vector3.forward);
                var pose=new NodeBeamSolver.NodeSpec[Nodes.Length];
                float low=float.PositiveInfinity;
                for(int i=0;i<Nodes.Length;i++)
                    low=Mathf.Min(low,(q*(Nodes[i].Position-center)).y-Nodes[i].Radius);
                for(int i=0;i<Nodes.Length;i++)
                {
                    var n=Nodes[i];
                    pose[i]=new NodeBeamSolver.NodeSpec(q*(n.Position-center)+Vector3.up*(height-low),n.Mass,false,n.Radius);
                }
                return new NodeBeamSolver(pose,Beams,bendSpecs:Bends,compressionSpecs:Crush,
                    contactPlanes:new[]{new StaticPlaneContact(Vector3.up,0,0)},selfContactSettings:new SelfContactSettings(iterations:4),
                    trackEnergy:true,constrainRestingContact:true);
            }
        }
        private readonly struct Result
        {
            public readonly double Local,Common,Closure,Plastic,Residual;
            public Result(double local,double common,double closure,double plastic,double residual)
            {Local=local;Common=common;Closure=closure;Plastic=plastic;Residual=residual;}
        }
        internal static void Run()
        {
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            using(var csv=new StreamWriter(Path.Combine(dir,"cabin-local-response.csv")))
            {
                csv.WriteLine("model,case,substeps,peak_local_m,peak_common_m,peak_closure_m,plastic_j,peak_ledger_relative,peak_raw_relative,peak_momentum_error_ns,peak_penetration_m,first_contact_s");
                for(int mode=0;mode<3;mode++)
                {
                    var m=new Model(mode);Geometry(m);
                    var side=Side(m,true,128,csv);
                    var low=Roof(m,.2f,128,csv);
                    var high=Roof(m,.5f,128,csv);
                    Require(high.Local>low.Local&&high.Plastic>=low.Plastic,"Roof severity response");
                    if(mode==2)
                    {
                        var mirror=Side(m,false,128,csv);
                        var fine=Side(m,true,256,csv);
                        var roofFine=Roof(m,.5f,256,csv);
                        Near(side.Local,mirror.Local,.003,"Side mirror");
                        Near(side.Closure,mirror.Closure,.003,"Width mirror");
                        Near(side.Local,fine.Local,.003,"Side refinement");
                        Near(high.Local,roofFine.Local,.004,"Roof refinement");
                        Near(high.Closure,roofFine.Closure,.004,"Pillar refinement");
                    }
                }
            }
            Debug.Log("VECTOR LAB CABIN LOCAL RESPONSE PASS | matched side and roof diagnostics");
        }
        private static void Geometry(Model m)
        {
            var q=Quaternion.Euler(23,37,-18);var shift=new Vector3(3,-4,8);
            Func<int,Vector3> rigid=i=>q*m.Nodes[i].Position+shift;
            var side=CabinDeformationMetrics.MeasureSide(rigid,m.Rings,true);
            var roof=CabinDeformationMetrics.MeasureRoof(rigid,m.Rings);
            Near(side.Inward,0,1e-5,"Rigid side");Near(side.WidthLoss,0,1e-5,"Rigid width");
            Near(roof.InwardSag,0,1e-5,"Rigid roof");Near(roof.HeightLoss,0,1e-5,"Rigid pillar");
            int target=(m.Rings/2)*7+4;
            var def=CabinDeformationMetrics.MeasureSide(i=>q*(m.Nodes[i].Position+
                (i==target?Vector3.right*.05f:Vector3.zero))+shift,m.Rings,true,true);
            Near(def.Inward,.05,1e-5,"Known side displacement");
            if(m.Rings==5)
            {
                Func<int,Vector3> local=i=>q*(m.Nodes[i].Position+
                    (i==13?Vector3.down*.05f:Vector3.zero))+shift;
                Near(CabinDeformationMetrics.MeasureRoof(local,5).InwardSag,.05,1e-5,"Extra roof station");
                Near(CabinDeformationMetrics.MeasureRoof(local,5,true).InwardSag,0,1e-5,"Common station isolation");
            }
        }
        private static Result Side(Model m,bool left,int substeps,StreamWriter csv)
        {
            var s=m.SideSolver(left);
            for(int i=0;i<m.Nodes.Length;i++)s.ApplyImpulse(i,Vector3.right*(left?-3:3)*m.Nodes[i].Mass);
            return Sample(m,s,left?"side-left":"side-right",false,left,0,48,substeps,csv);
        }
        private static Result Roof(Model m,float height,int substeps,StreamWriter csv)
        {
            return Sample(m,m.RoofSolver(height),height<.3f?"roof-20cm":"roof-50cm",true,true,height,120,substeps,csv);
        }
        private static Result Sample(Model m,NodeBeamSolver s,string label,bool roof,bool left,float height,
            int frames,int substeps,StreamWriter csv)
        {
            double local=0,common=0,closure=0,residual=0,raw=0,momentum=0,penetration=0,first=-1;
            Vector3 initialMomentum=s.Momentum(),gravity=roof?Gravity:Vector3.zero;
            double scale=roof?1500*9.81*height:s.AppliedImpulseWork;
            for(int frame=0;frame<=frames;frame++)
            {
                double t=frame*(double)Step;
                if(roof)
                {
                    var a=CabinDeformationMetrics.MeasureRoof(s.Position,m.Rings);
                    var b=CabinDeformationMetrics.MeasureRoof(s.Position,m.Rings,true);
                    local=Math.Max(local,a.InwardSag);common=Math.Max(common,b.InwardSag);closure=Math.Max(closure,a.HeightLoss);
                }
                else
                {
                    var a=CabinDeformationMetrics.MeasureSide(s.Position,m.Rings,left);
                    var b=CabinDeformationMetrics.MeasureSide(s.Position,m.Rings,left,true);
                    local=Math.Max(local,a.Inward);common=Math.Max(common,b.Inward);closure=Math.Max(closure,a.WidthLoss);
                }
                double e=s.EnergyBalanceResidual();
                residual=Math.Max(residual,Math.Abs(e)/scale);
                raw=Math.Max(raw,Math.Abs(e+s.ContactProjectionEnergy)/scale);
                momentum=Math.Max(momentum,(s.Momentum()-initialMomentum-gravity*(1500*(float)t)-s.ExternalContactImpulse).magnitude);
                penetration=Math.Max(penetration,s.MaximumContactPenetration());
                if(first<0&&s.ContactImpulseCount>0)first=t;
                for(int i=0;i<s.BeamCount;i++)Require(!s.IsBroken(i),"Unexpected local-response fracture");
                if(frame<frames)s.Step(Step,substeps,gravity);
            }
            csv.WriteLine(FormattableString.Invariant($"{m.Label},{label},{substeps},{local:R},{common:R},{closure:R},{s.AxialPlasticLoss:R},{residual:R},{raw:R},{momentum:R},{penetration:R},{first:R}"));
            csv.Flush();
            Debug.Log($"VECTOR LAB CABIN LOCAL | {m.Label} {label} {substeps} | local {local:F5} m | common {common:F5} m | closure {closure:F5} m | plastic {s.AxialPlasticLoss:F2} J | ledger {residual:P3} | raw {raw:P3}");
            Require(first>0&&local>.001&&local<.3&&closure<.3&&common<=local+1e-6&&
                residual<.05&&momentum<25&&penetration<.001,"Local response envelope");
            if(roof)Near(first,Math.Sqrt(2*height/9.81),Step+.001,"Roof first contact");
            else Near(first,.15/3,Step+.001,"Side first contact");
            var result=new Result(local,common,closure,s.AxialPlasticLoss,residual);
            s.Reset();
            Require(s.AxialPlasticLoss==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6&&s.ContactImpulseCount==0,"Local reset");
            return result;
        }
        private static void Near(double a,double b,double tolerance,string message)
        {Require(Math.Abs(a-b)<=tolerance,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
