using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // A crash bends the car once. Afterwards the metal keeps its shape
    // instead of swinging about like jelly.
    public static class SpatialCrashSettleChecks
    {
        private static void Require(bool ok,string message)
        {if(!ok)throw new InvalidOperationException("Crash settle: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private readonly struct Result
        {
            // Means over the hood and bumper skin in cm, seen from the car:
            // dent, way travelled from .15 s and from .5 s to 1.5 s, change of shape from .3 s on.
            public readonly double Dent,Way,LateWay,Drift;public readonly int Folds;
            public Result(double dent,double way,double late,double drift,int folds){Dent=dent;Way=way;LateWay=late;Drift=drift;Folds=folds;}
        }
        private static Result Crash(float speed,bool pole,bool yielding)
        {
            float z=Math.Max(60,.45f*speed*speed);
            var box=pole?new StaticBoxContact(new Vector3(-.15f,-.6f,z),new Vector3(.25f,3,z+.4f)):
                new StaticBoxContact(new Vector3(-3,0,z),new Vector3(3,2,z+1));
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,experimentalAbs:true,
                experimentalTcs:true,obstacles:new[]{box},yieldingStructure:yielding);
            s.RoadHandling=true;s.Powertrain.ForwardSpeedLimit=70;var solver=s.Rig.Solver;var model=s.Rig.Model;
            bool touched=false;
            for(int t=0;t<4000&&!touched;t++)
            {
                var x=s.Step(new RefinedSpatialDrivingSession.Input(gas:s.ForwardSpeed<speed));
                touched=(x.ObstacleBodyImpulse+x.ObstacleHubImpulse).sqrMagnitude>0;
            }
            Require(touched,"Obstacle reached");
            var skin=new List<int>();
            for(int p=0;p<2;p++)for(int y=0;y<RefinedFrontChassis.Grid;y++)for(int x=0;x<RefinedFrontChassis.Grid;x++)
                skin.Add(model.PanelNode((FrontPanelChassis.Panel)p,x,y));
            Vector3[] Shape()
            {
                var a=s.Rig.Attitude();var right=Vector3.Cross(a.Up,a.Forward).normalized;var origin=Vector3.zero;int count=0;
                for(int i=0;i<43;i++)if(model.Node(i).Position.z<0){origin+=solver.Position(i);count++;}
                origin/=count;var shape=new Vector3[skin.Count];
                for(int i=0;i<shape.Length;i++)
                {var d=solver.Position(skin[i])-origin;shape[i]=new Vector3(Vector3.Dot(d,right),Vector3.Dot(d,a.Up),Vector3.Dot(d,a.Forward));}
                return shape;
            }
            double Change(Vector3[] a,Vector3[] b){double sum=0;for(int i=0;i<a.Length;i++)sum+=(a[i]-b[i]).magnitude;return 100*sum/a.Length;}
            Vector3[] first=Shape(),last=first,early=null;double way=0,late=0;
            for(int t=1;t<=180;t++)
            {
                s.Step(default);var now=Shape();
                if(t>18)way+=Change(now,last);if(t>60)late+=Change(now,last);if(t==36)early=now;
                last=now;
            }
            int folds=0;for(int i=0;i<model.BendCount;i++)if(solver.FoldAngle(i)>0)folds++;
            var result=new Result(Change(first,last),way,late,Change(early,last),folds);
            s.Reset();for(int i=0;i<model.BendCount;i++)Require(solver.FoldAngle(i)==0,"Reset straightens joint "+i);
            return result;
        }
        // One folded strip: a small bend springs back, a large one stays,
        // and the fold neither pushes nor turns the strip as a whole.
        private static string Strip()
        {
            NodeBeamSolver Make()=>new NodeBeamSolver(new[]{new NodeBeamSolver.NodeSpec(new Vector3(-.2f,0,0),1),
                new NodeBeamSolver.NodeSpec(Vector3.zero,1),new NodeBeamSolver.NodeSpec(new Vector3(.2f,0,0),1)},
                new[]{new NodeBeamSolver.BeamSpec(0,1,1e5f,100,1,2,0,0),new NodeBeamSolver.BeamSpec(1,2,1e5f,100,1,2,0,0)},
                bendSpecs:new[]{new NodeBeamSolver.BendSpec(0,1,1000,.06f,1000,2)},trackEnergy:true);
            float Kick(float speed)
            {
                var s=Make();var up=Vector3.up*speed;s.ApplyImpulse(0,up);s.ApplyImpulse(1,up*-2);s.ApplyImpulse(2,up);
                for(int i=0;i<120;i++)s.Step(1f/120,112,Vector3.zero);
                Require(s.Momentum().magnitude<1e-3f&&s.AngularMomentum(Vector3.zero).magnitude<1e-3f,"Fold keeps momentum");
                Require(Math.Abs(s.EnergyBalanceResidual())<.05*(3*speed*speed),"Fold energy ledger "+s.EnergyBalanceResidual());
                Vector3 u=(s.Position(0)-s.Position(1)).normalized,v=(s.Position(2)-s.Position(1)).normalized;
                float angle=(u+v).magnitude;
                Require(Math.Abs(angle-s.FoldAngle(0))<.01f,"Strip rests at its fold: "+angle+" and "+s.FoldAngle(0));return s.FoldAngle(0);
            }
            float small=Kick(.2f),large=Kick(6);
            Require(small==0&&large>.1f,"Folds "+small+" and "+large);return F($"strip fold {large:F2} rad stays");
        }
        // Rattling dies away while the whole keeps its speed and spin, and a
        // part that came off flies on untouched.
        private static string Rattle()
        {
            var nodes=new NodeBeamSolver.NodeSpec[7];var beams=new List<NodeBeamSolver.BeamSpec>();
            for(int i=0;i<7;i++)nodes[i]=new NodeBeamSolver.NodeSpec(i<6?new Vector3(i%2,i/2*.7f,(i*i)%3*.6f):new Vector3(3,0,0),1+i);
            for(int i=0;i<7;i++)for(int j=0;j<i;j++)if(i<6||j==0)beams.Add(new NodeBeamSolver.BeamSpec(i,j,1000,0,1,2,0,0));
            var s=new NodeBeamSolver(nodes,beams.ToArray(),trackEnergy:true);
            for(int i=0;i<7;i++)s.ApplyImpulse(i,new Vector3((i*7)%5-2,(i*3)%4-1,(i*5)%6-3)*nodes[i].Mass);
            var first=s.Velocity(3);s.SettleDamage(0,20,.1f);Require(s.Velocity(3)==first,"An undamaged car is left alone");
            int loose=0;for(int i=0;i<beams.Count;i++)if(beams[i].A==6){s.BreakBeam(i);loose++;}
            Vector3 p=s.Momentum(),l=s.AngularMomentum(Vector3.zero),away=s.Velocity(6);double energy=s.MechanicalEnergy();
            s.SettleDamage(0,20,1);
            Require(loose==1&&s.Velocity(6)==away,"Loose part flies on");
            Require((s.Momentum()-p).magnitude<1e-4f&&(s.AngularMomentum(Vector3.zero)-l).magnitude<1e-4f,"Settling keeps both momenta");
            Require(s.MechanicalEnergy()<energy&&Math.Abs(energy-s.MechanicalEnergy()-s.BendDampingLoss)<1e-3,"Settling energy ledger");
            // Everything left is one rigid motion: no distance changes any more.
            for(int i=0;i<6;i++)for(int j=0;j<i;j++)
                Require(Math.Abs(Vector3.Dot(s.Velocity(i)-s.Velocity(j),(s.Position(i)-s.Position(j)).normalized))<1e-4f,"Rigid motion remains");
            return "rattling settles without changing the whole";
        }
        public static void Run()
        {
            // Damping beyond this budget makes every tick of the game slower.
            int substeps=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true).Substeps;
            Require(substeps==112,"Crash materials need extra substeps "+substeps);
            var r=new Result[4];string strip=null;
            Parallel.Invoke(()=>r[0]=Crash(8,false,true),()=>r[1]=Crash(14,false,true),()=>r[2]=Crash(10,true,true),
                ()=>r[3]=Crash(14,false,false),()=>strip=Strip()+" | "+Rattle());
            string text="";string[] names={"wall 8 m/s","wall 14 m/s","pole 10 m/s","old elastic skin, wall 14 m/s"};
            for(int i=0;i<4;i++)text+=F($" | {names[i]}: dent {r[i].Dent:F0} cm, then moved {r[i].Way:F0} cm, {r[i].LateWay:F0} after .5 s, shape drift {r[i].Drift:F1} cm, {r[i].Folds} folds");
            for(int i=0;i<3;i++)Require(r[i].Dent>1&&r[i].Way<55&&r[i].LateWay<16&&r[i].Drift<8&&r[i].Folds>10,text);
            // Crumples like a real nose, not like one of paper: about 10 cm at 50 km/h, as RailHardening is meant.
            Require(r[0].Dent<5&&r[1].Dent>6&&r[1].Dent<12&&r[2].Dent<8,"The body is too soft"+text);
            Require(r[3].LateWay>4*r[1].LateWay&&r[3].Folds==0,"Elastic skin still tells the difference"+text);
            Debug.Log("VECTOR LAB CRASH SETTLE PASS | "+strip+text);
        }
    }
}
