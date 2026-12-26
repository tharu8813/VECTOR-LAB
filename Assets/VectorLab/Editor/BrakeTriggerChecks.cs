using System;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Quick work with the left trigger of a pad: no press may be lost.
    public static class BrakeTriggerChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Brake trigger: "+message);}
        public static void Run()
        {
            var t=new BrakeTrigger();
            Require(!t.Step(.8f,0,15,true)&&!t.Step(.8f,0,4,true)&&!t.Step(.8f,0,0,true),"Braking to a stand does not go backwards by itself");
            Require(!t.Step(0,0,0,true)&&t.Step(1,0,0,true),"Pressed anew while standing it goes backwards");
            Require(t.Step(1,0,-2.5f,true)&&!t.Step(0,0,-2.5f,true)&&t.Step(.9f,0,-2.4f,true),"Let go and pressed again on the way back");
            Require(!t.Step(.9f,.6f,-2,true)&&!t.Step(.9f,0,-1,true),"The other trigger ends it");
            t.Reset();Require(!t.Step(.9f,0,3,true)&&!t.Step(.4f,0,.5f,true)&&t.Step(.9f,0,.3f,true),"Let go only half way is a new press");
            t.Reset();Require(!t.Step(.6f,0,12,true)&&!t.Step(.45f,0,8,true)&&!t.Step(.6f,0,0,true),"A trembling finger is none");
            t.Reset();Require(!t.Step(1,0,0,false),"Not with a clutch");
            // The real car: backwards, then tapping five times a second. Every press pulls.
            var s=new RefinedSpatialDrivingSession(RefinedAxleDifferential.Mode.LimitedSlip,road:new RefinedDrivingTrack(RefinedDrivingTrack.Mode.Runway).CreateRoad(),breakable:true,experimentalAbs:true,experimentalTcs:true,car:CarSpec.Gourami);
            s.RoadHandling=true;s.Powertrain.RoadManners=true;s.Rig.SteadyBody=s.Rig.HubsBend=true;t.Reset();int presses=0,lost=0;
            for(int i=0;i<720;i++)
            {
                bool hold=i<240||i%24<14;float trigger=hold?1:0,speed=s.ForwardSpeed;bool back=t.Step(trigger,0,speed,true);
                if(i>=240&&i%24==0){presses++;if(!back)lost++;}
                s.Step(new RefinedSpatialDrivingSession.Input(0,back?trigger:0,back?0:trigger,0));
            }
            Require(presses==20&&lost==0,"Lost "+lost+" of "+presses);Require(s.ForwardSpeed<-1.5f,"Still rolls backwards: "+s.ForwardSpeed);
            Debug.Log("VECTOR LAB BRAKE TRIGGER PASS | "+presses+" quick presses, none lost, "+(-s.ForwardSpeed*3.6f).ToString("F1")+" km/h backwards");
        }
    }
}
