using System;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab
{
    public static class RefinedUnsprungSuspensionChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException(message);}
        public static void Run()
        {
            const float dt=1f/120;
            var model=new RefinedFrontChassis(refineCabinSkin:true);
            var rig=new RefinedUnsprungSuspension(model);
            var layout=new RefinedSuspensionSupport(model);
            var solver=rig.Solver;
            var road=new float[4];
            float restLoad=0,restTire=0;
            double worstMomentum=0,peakHubTravel=0;
            Require(Math.Abs(rig.TotalMass-1660)<.1f,"Added wheel mass contract");
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                var sample=rig.Evaluate(c,0);
                Require(sample.Attached&&sample.SpringForce>0&&sample.TireCompression>0&&sample.Velocity==0,"Rest wheel state");
                Require(Math.Abs(sample.TireForce-sample.SpringForce-RefinedUnsprungSuspension.WheelMass*RefinedSuspensionSupport.Gravity)<.1f,"Rest wheel force balance");
                restLoad+=sample.SpringForce;restTire+=sample.TireForce;
                Require(rig.Evaluate(c,-1).TireForce==0,"No tensile tire force");
                Require(rig.Evaluate(c,1).TireForce==RefinedUnsprungSuspension.MaxTireForce,"Tire reaction cap");
            }
            Require(Math.Abs(restLoad-layout.TotalMass*RefinedSuspensionSupport.Gravity)<.1f&&
                Math.Abs(restTire-rig.TotalMass*RefinedSuspensionSupport.Gravity)<.1f,"Rest external load balance");
            double Momentum()=>solver.Momentum().y+rig.WheelMomentum();
            void Advance()
            {
                double before=Momentum();
                var tick=rig.Step(dt,92,road);
                double error=Math.Abs(Momentum()-before-tick.GroundImpulse-tick.GravityImpulse);
                Require(!double.IsNaN(error)&&!double.IsInfinity(error)&&error<2,"Combined momentum balance");
                worstMomentum=Math.Max(worstMomentum,error);
                for(int i=0;i<4;i++)
                {
                    var c=(RefinedSuspensionSupport.Corner)i;
                    var state=rig.Evaluate(c,road[i]);
                    Require(!float.IsNaN(state.Height)&&!float.IsInfinity(state.Height)&&
                        !float.IsNaN(state.Velocity)&&!float.IsInfinity(state.Velocity)&&
                        state.SpringForce>=0&&state.SpringForce<=RefinedSuspensionSupport.MaxForce&&
                        state.TireForce>=0&&state.TireForce<=RefinedUnsprungSuspension.MaxTireForce,"Wheel state bounds");
                    peakHubTravel=Math.Max(peakHubTravel,Math.Abs(state.Height-rig.RestHubHeight(c)));
                }
            }
            road[3]=float.NaN;
            bool rejected=false;
            try{rig.Step(dt,92,road);}catch(ArgumentException){rejected=true;}
            Require(rejected&&solver.ElapsedTime==0&&Momentum()==0,"Invalid road partially advanced state");
            road[3]=0;rejected=false;
            try{rig.Step(dt,4,road);}catch(ArgumentException){rejected=true;}
            Require(rejected&&solver.ElapsedTime==0&&Momentum()==0,"Invalid material resolution advanced state");
            for(int i=0;i<24;i++)Advance();
            var fl=RefinedSuspensionSupport.Corner.FrontLeft;
            rig.Reset();
            road[0]=.04f;
            for(int i=0;i<24;i++)Advance();
            Require(peakHubTravel>.001,"Missing bump response");
            Require(Math.Abs(rig.HubHeight(fl)-rig.HubHeight(RefinedSuspensionSupport.Corner.FrontRight))>.001f,"Missing asymmetric wheel response");
            rig.Reset();for(int i=0;i<4;i++)road[i]=-1;
            for(int i=0;i<12;i++)Advance();
            for(int i=0;i<4;i++)Require(rig.Evaluate((RefinedSuspensionSupport.Corner)i,-1).TireForce==0,"Airborne tire support");
            rig.Reset();
            int node=layout.MountNode(fl,0);
            var group=new bool[model.NodeCount];group[node]=true;bool changed;
            do
            {
                changed=false;
                for(int i=0;i<model.CrushCount;i++)
                {
                    var c=model.Crush(i);if(group[c.A]==group[c.B])continue;
                    group[c.A]=group[c.B]=true;changed=true;
                }
            }while(changed);
            for(int i=0;i<model.BeamCount;i++){var b=model.Beam(i);if(group[b.A]!=group[b.B])solver.BreakBeam(i);}
            rig.RefreshAttachment();
            Require(!rig.Evaluate(fl,-1).Attached&&rig.Evaluate(fl,-1).SpringForce==0,"Detached wheel still coupled");
            for(int i=0;i<4;i++)Advance();
            Require(Math.Abs(rig.HubVelocity(fl)+4*dt*RefinedSuspensionSupport.Gravity)<.0001f,"Detached airborne wheel free fall");
            rig.Reset();
            Require(solver.ElapsedTime==0&&Momentum()==0,"Coupled reset");
            for(int i=0;i<4;i++)
            {
                var c=(RefinedSuspensionSupport.Corner)i;
                Require(rig.HubHeight(c)==rig.RestHubHeight(c)&&rig.HubVelocity(c)==0&&rig.Evaluate(c,0).Attached,"Wheel reset");
            }
            Debug.Log(FormattableString.Invariant($"VECTOR LAB UNSPRUNG SUSPENSION PASS | mass {rig.TotalMass:F2} kg | rest tire load {restTire:F2} N | 64 ticks | peak hub travel {peakHubTravel:F6} m | max momentum error {worstMomentum:F6} Ns"));
        }
    }
}
