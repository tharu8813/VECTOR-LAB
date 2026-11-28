using System;
using System.IO;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    internal static class PanelImpactChecks
    {
        private const float Step=1f/120;
        private readonly struct Result
        {
            public readonly double Peak,Remaining,Plastic,Rest,Loss,Residual,Raw;
            public Result(double peak,double remaining,double plastic,double rest,double loss,double residual,double raw)
            {Peak=peak;Remaining=remaining;Plastic=plastic;Rest=rest;Loss=loss;Residual=residual;Raw=raw;}
        }
        internal static void Run()
        {
            var m=new PanelCoupon();
            string dir="Logs/NodeBeamChecks";Directory.CreateDirectory(dir);
            var open=m.CreateImpactSolver(false);
            open.ApplyImpulse(PanelCoupon.StrikerIndex,Vector3.down*(6*PanelCoupon.StrikerMass));
            for(int i=0;i<18;i++)open.Step(Step,128,Vector3.zero);
            Near(open.Position(PanelCoupon.StrikerIndex).y,.29-.9,.001,"Open control trajectory");
            Require(open.FaceContactImpulseCount==0&&Math.Abs(m.Dent(open))<1e-6&&
                open.AxialPlasticLoss==0,"Open control panel response");

            var low=Impact(m,3,128,false,Path.Combine(dir,"panel-impact-3.csv"));
            var high=Impact(m,6,128,false,Path.Combine(dir,"panel-impact-6.csv"));
            var fine=Impact(m,6,256,false,Path.Combine(dir,"panel-impact-6-fine.csv"));
            var elastic=Impact(new PanelCoupon(false),6,128,false,Path.Combine(dir,"panel-impact-elastic.csv"));
            // The two triangulations on opposite sides are not necessarily
            // mirror-identical; this checks a bounded response, not equality.
            var mirror=Impact(m,6,128,true,Path.Combine(dir,"panel-impact-6-mirror.csv"));
            Near(low.Peak,.06861,.008,"Low impact reference");
            Near(high.Peak,.10273,.012,"High impact reference");
            Require(high.Peak>low.Peak+.02&&high.Plastic>low.Plastic+4&&high.Rest>.001,"Impact severity");
            Require(elastic.Plastic==0&&elastic.Rest==0,"Elastic panel yielded");
            Near(high.Peak,fine.Peak,.002,"Peak dent refinement");
            Near(high.Plastic,fine.Plastic,.3,"Impact plastic refinement");
            Near(high.Rest,fine.Rest,.0003,"Permanent length refinement");
            Require(fine.Residual<high.Residual*.8&&fine.Raw<high.Raw*.8,"Energy refinement");
            Near(high.Peak,mirror.Peak,.02,"Mirrored fixture response");
            Debug.Log($"VECTOR LAB PANEL IMPACT PASS | dent {low.Peak:F5}/{high.Peak:F5} m | plastic {high.Plastic:F3} J | ledger {high.Residual:P3}/{fine.Residual:P3}");
        }

        private static Result Impact(PanelCoupon model,float speed,int substeps,bool mirror,string path)
        {
            var s=model.CreateImpactSolver(true,mirror);
            Require(s.FaceContactCount==8&&s.FacePatchCount==1,"Panel patch topology");
            s.ApplyImpulse(PanelCoupon.StrikerIndex,Vector3.down*(speed*PanelCoupon.StrikerMass));
            double initial=s.AppliedImpulseWork,peak=0,remaining=0,residual=0,raw=0,first=-1;
            using(var csv=new StreamWriter(path))
            {
                csv.WriteLine("time_s,dent_m,striker_y_m,striker_vy_m_s,face_impulses,face_loss_j,plastic_j,damping_j,projection_j,ledger_j,raw_j,rest_change_m,penetration_m");
                for(int frame=0;frame<=120;frame++)
                {
                    double t=frame*(double)Step,e=s.EnergyBalanceResidual(),r=e+s.ContactProjectionEnergy;
                    remaining=model.Dent(s);peak=Math.Max(peak,remaining);
                    residual=Math.Max(residual,Math.Abs(e)/initial);raw=Math.Max(raw,Math.Abs(r)/initial);
                    if(first<0&&s.FaceContactImpulseCount>0)first=t;
                    float penetration=s.MaximumContactPenetration();
                    csv.WriteLine(FormattableString.Invariant($"{t:R},{remaining:R},{s.Position(PanelCoupon.StrikerIndex).y:R},{s.Velocity(PanelCoupon.StrikerIndex).y:R},{s.FaceContactImpulseCount},{s.FaceContactKineticLoss:R},{s.AxialPlasticLoss:R},{s.AxialDampingLoss:R},{s.ContactProjectionEnergy:R},{e:R},{r:R},{model.MaxPermanentLengthChange(s):R},{penetration:R}"));
                    Require(penetration<.001,"Panel surface penetration");
                    for(int i=0;i<s.BeamCount;i++)Require(!s.IsBroken(i),"Unexpected low-speed panel fracture");
                    for(int i=PanelCoupon.AnchorStart;i<model.NodeCount;i++)
                        Require(s.Position(i)==model.Node(i).Position,"Panel support moved");
                    if(frame<120)s.Step(Step,substeps,Vector3.zero);
                }
            }
            Near(first,.2/speed,Step+.001,"Striker first contact");
            Require(s.FaceContactImpulseCount>0&&s.FaceContactKineticLoss>0&&s.AxialDampingLoss>0&&
                s.Velocity(PanelCoupon.StrikerIndex).y>0&&residual<.03&&raw<.03,"Panel impact envelope");
            // Fixed beam supports exchange momentum with the fixture;
            // ExternalContactImpulse does not include their reactions.
            var result=new Result(peak,remaining,s.AxialPlasticLoss,model.MaxPermanentLengthChange(s),
                s.FaceContactKineticLoss,residual,raw);
            Debug.Log($"VECTOR LAB PANEL IMPACT | {speed:F0} m/s {substeps} | mirror {mirror} | dent {peak:F5} m | final {remaining:F5} m | plastic {result.Plastic:F3} J | loss {result.Loss:F3} J | ledger {residual:P3} | raw {raw:P3}");
            s.Reset();
            Require(s.FaceContactImpulseCount==0&&s.FaceContactKineticLoss==0&&s.AxialPlasticLoss==0&&
                model.MaxPermanentLengthChange(s)==0&&Math.Abs(s.EnergyBalanceResidual())<1e-6,"Impact reset");
            return result;
        }
        private static void Near(double a,double b,double tol,string message)
        {Require(Math.Abs(a-b)<=tol,$"{message}: {a:R} vs {b:R}");}
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
    }
}
