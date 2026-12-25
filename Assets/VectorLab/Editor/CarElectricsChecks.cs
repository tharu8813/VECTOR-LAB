using System;
using UnityEngine;
using VectorLab.Research;
using Part=VectorLab.Research.CarElectrics.Part;

namespace VectorLab
{
    // Lamps, wipers and horn fail where the car was hit, and only there.
    internal static class CarElectricsChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Car electrics: "+message);}
        private static StaticBoxContact Box(float x0,float x1,float z0,float z1)=>new StaticBoxContact(new Vector3(x0,-.5f,z0),new Vector3(x1,2.5f,z1));
        private static (CarElectrics Wires,string Text,int Flickers) Hit(Vector3 speed,StaticBoxContact box,int ticks=500,Func<int,RefinedSpatialDrivingSession.Input> drive=null)
        {
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,breakable:true,obstacles:box==null?null:new[]{box},yieldingStructure:true,car:CarSpec.Gourami);
            s.RoadHandling=true;s.Rig.HubsBend=s.Rig.SteadyBody=true;var wires=new CarElectrics(s.Rig.Model);
            for(int t=0;t<30;t++)s.Step(default);
            for(int i=0;i<s.Rig.Model.NodeCount;i++)s.Rig.Solver.ApplyImpulse(i,speed*s.Rig.Model.Node(i).Mass);
            for(int i=0;i<4;i++)s.Rig.ApplyHubImpulse((RefinedSuspensionSupport.Corner)i,speed*RefinedSpatialSuspension.WheelMass);
            var before=s.Rig.Solver.Velocity(14);int flickers=0;var was=new float[8];
            for(int t=0;t<ticks;t++)
            {
                s.Step(drive==null?default:drive(t));if(t%2!=0)continue;
                var now=s.Rig.Solver.Velocity(14);wires.Step(1/60.0,s.Rig.Solver.Position,(now-before).magnitude*60,false);before=now;
                for(int i=0;i<8;i++){float k=wires.Lamp((Part)i);if(k!=was[i])flickers++;was[i]=k;}
            }
            string text="";for(int i=0;i<CarElectrics.Parts;i++)text+=(i>0?" ":"")+(100*wires.Dent((Part)i)).ToString("F0")+"/"+(100*wires.Peak((Part)i)).ToString("F0")+"/"+(100*wires.Stays((Part)i)).ToString("F1")+(wires.Broken((Part)i)?"X":wires.Shaky((Part)i)?"~":"");
            return (wires,text,flickers);
        }
        public static void Run()
        {
            var r=new (CarElectrics Wires,string Text,int Flickers)[7];
            System.Threading.Tasks.Parallel.Invoke(new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},
                ()=>r[0]=Hit(Vector3.zero,null,1800,t=>new RefinedSpatialDrivingSession.Input(t<700?1:0,0,t>1300?1:0,t>500&&t<1300?((t/90)%2==0?1:-1):0)),
                ()=>r[1]=Hit(new Vector3(0,0,3),Box(-5,5,3.2f,4.2f)),
                ()=>r[2]=Hit(new Vector3(0,0,11),Box(-5,5,3.2f,4.2f)),
                ()=>r[3]=Hit(new Vector3(0,0,22),Box(-5,5,3.2f,4.2f)),
                ()=>r[4]=Hit(new Vector3(0,0,11),Box(.45f,.95f,3.2f,4f)),
                ()=>r[5]=Hit(new Vector3(0,0,-13),Box(-5,5,-4.2f,-3.2f)),
                ()=>r[6]=Hit(new Vector3(0,0,-11),Box(-.95f,-.45f,-4f,-3.2f)));
            string all="";for(int i=0;i<7;i++)all+=(i>0?" | ":"")+new[]{"driving","wall 11 km/h","wall 40","wall 80","post right 40","back 47","post back left 40"}[i]+": "+r[i].Text;
            Debug.Log("ELECTRICS "+all);
            bool Off(int i,Part p)=>r[i].Wires.Broken(p);
            for(int i=0;i<2;i++){Require(r[i].Wires.Failures==0,"Nothing fails in "+i);for(int p=0;p<CarElectrics.Parts;p++)Require(!r[i].Wires.Shaky((Part)p),"Nothing is loose in "+i+": "+(Part)p);}
            Require(r[3].Wires.Failures>=4&&Off(3,Part.HeadLeft)&&Off(3,Part.HeadRight)&&!Off(3,Part.TailLeft)&&!Off(3,Part.TailRight),"A hard crash puts the front out, not the back");
            Require((Off(4,Part.HeadRight)||Off(4,Part.FrontRight))&&!Off(4,Part.HeadLeft)&&!Off(4,Part.FrontLeft)&&!Off(4,Part.TailRight),"A post breaks the side it hits");
            Require((Off(5,Part.TailLeft)||r[5].Wires.Shaky(Part.TailLeft))&&!Off(5,Part.HeadLeft)&&!Off(5,Part.Wipers),"From behind the back suffers");
            Require((Off(6,Part.TailLeft)||Off(6,Part.RearLeft))&&!Off(6,Part.TailRight)&&!Off(6,Part.RearRight),"A post at the back left");
            Require(r[2].Flickers+r[3].Flickers+r[4].Flickers+r[5].Flickers>30,"Loose lamps flicker");
            // The switches feel it: a missing bulb hurries the relay, a dead motor leaves the blades where they are.
            var c=new CarControls();int Clicks(double seconds){int from=c.Clicks;for(double t=0;t<seconds;t+=1/60.0)c.Step(1/60.0,0,0.0);return c.Clicks-from;}
            c.Indicate(CarControls.Signal.Left);int calm=Clicks(6.8);c.HurryRight=true;int other=Clicks(6.8);c.HurryLeft=true;int fast=Clicks(6.8);
            Require(calm>=18&&Math.Abs(other-calm)<=1&&fast>calm*1.8,"Relay "+calm+" "+other+" "+fast);
            c.Wiping=CarControls.Wipers.Slow;Clicks(.4);float at=c.Sweep;c.WiperMotor=0;Clicks(2);Require(at>.2f&&c.Sweep==at,"The blades stay where the motor died: "+at);
            c.WiperMotor=.4f;Clicks(.2);Require(c.Sweep!=at,"A weak motor still moves them");
            c.Flat=true;at=c.Sweep;c.ToggleHazards();Require(Clicks(3)<=1&&c.Sweep==at&&!c.LeftLit&&!c.Ignition,"Nothing works without current");
            c.SwitchOff();c.Crank();Require(!c.Cranking,"No start without current");c.Reset();Require(c.Ignition&&c.WiperMotor==1,"A new car works again");
            // A burning car goes dark.
            var fire=new CarElectrics(new RefinedFrontChassis(refineCabinSkin:true,bodyMassScale:RefinedUnsprungSuspension.MassNeutralBodyScale,drivingSupports:true));
            for(int t=0;t<60*30;t++)fire.Step(1/60.0,i=>fire.Model.Node(i).Position,0,true);
            Require(fire.Failures==CarElectrics.Parts&&fire.Lamp(Part.TailLeft)==0,"The wires burn");
            Debug.Log("VECTOR LAB CAR ELECTRICS PASS | "+all);
        }
    }
}
