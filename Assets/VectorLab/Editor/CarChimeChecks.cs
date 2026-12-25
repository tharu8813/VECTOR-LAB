using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using VectorLab.Game;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // The car's own beeps: the right one, at the right time, and no more often than needed.
    public static class CarChimeChecks
    {
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Car chimes: "+message);}
        private static int Count(CarChimes c,double seconds,Func<double,CarChimes.Seen> at,RefinedDrivingSound.Kind kind)
        {int n=0;for(double t=0;t<seconds;t+=1/60.0){c.Step(1/60.0,at(t));n+=c.Now.Count(x=>x.Kind==kind);}return n;}
        private static CarChimes Fresh(CarChimes.Seen s){var c=new CarChimes();c.Step(.016,s);return c;}
        // Share of the loudness of a clip above a frequency.
        private static double Above(float[] pcm,double hertz)
        {double low=0,all=0,high=0,k=1-Math.Exp(-2*Math.PI*hertz/RefinedDrivingSound.SampleRate),b=0;foreach(float v in pcm){low+=(v-low)*k;double once=v-low;b+=(once-b)*k;double r=once-b;high+=r*r;all+=v*(double)v;}return Math.Sqrt(high/all);}
        public static void Run()
        {
            // ---- What the sensors see ----
            var s=new ParkingSensors();Vector3 middle=new Vector3(10,.5f,20),ahead=new Vector3(1,0,0);
            void Begin()=>s.Begin(middle,ahead,2.4f,2.4f,0);
            Begin();s.Box(new Vector3(6,0,10),new Vector3(6.6f,2,30));Require(Math.Abs(s.Rear-1)<.02f&&s.Front==ParkingSensors.Far,"A wall one metre behind: "+s.Rear);
            Begin();s.Box(new Vector3(6,0,10),new Vector3(6.6f,.15f,30));Require(s.Rear==ParkingSensors.Far,"A kerb is no obstacle");
            Begin();s.Box(new Vector3(6,2.2f,10),new Vector3(6.6f,3,30));Require(s.Rear==ParkingSensors.Far,"Nor is a sign overhead");
            Begin();s.Box(new Vector3(8,0,21.2f),new Vector3(12,2,22));Require(s.Rear==ParkingSensors.Far&&s.Front==ParkingSensors.Far,"Nor a car beside");
            // Heading along +X, the right side is towards -Z.
            Begin();s.Box(new Vector3(7,0,19.2f),new Vector3(7.1f,2,19.3f));Require(s.Rear<1&&s.RearSide>.9f,"A post at the right corner: "+s.RearSide);
            Begin();s.Turned(new Vector3(13.1f,0,20),new Vector3(0,0,1),.22f,.22f);Require(Math.Abs(s.Front-.55f)<.1f,"Somebody in front: "+s.Front);
            // ---- Reversing up to a wall ----
            var seat=new CarChimes.Seen{Ignition=true,EngineOn=true,Boarded=true,Rear=99,Front=99,HitIn=99};
            CarChimes.Seen Back(double gap,double speed=-.5){var x=seat;x.Reverse=true;x.Speed=speed;x.Rear=gap;return x;}
            int far=Count(Fresh(seat),3,t=>Back(1.4),RefinedDrivingSound.Kind.SensorRear),near=Count(Fresh(seat),3,t=>Back(.6),RefinedDrivingSound.Kind.SensorRear),touch=Count(Fresh(seat),3,t=>Back(.2),RefinedDrivingSound.Kind.SensorRear);
            Require(far>=3&&near>far*1.6&&touch>near*1.6,F($"Faster the closer: {far} {near} {touch}"));
            Require(Count(Fresh(seat),3,t=>Back(5),RefinedDrivingSound.Kind.SensorRear)==0&&Count(Fresh(seat),5,t=>Back(5),RefinedDrivingSound.Kind.Reverse)==1,"Into reverse sounds once, nothing behind stays silent");
            Require(Count(Fresh(seat),30,t=>Back(.6,0),RefinedDrivingSound.Kind.SensorRear)<35,"Silent after standing a while");
            var drive=seat;drive.Drive=true;drive.Speed=12;drive.Front=.4;Require(Count(Fresh(seat),3,t=>drive,RefinedDrivingSound.Kind.SensorFront)==0,"No beeping while driving");
            // ---- Warnings ----
            int Of(RefinedDrivingSound.Kind kind,double seconds,CarChimes.Seen x)=>Count(Fresh(seat),seconds,t=>x,kind);
            var y=seat;y.DoorOpen=true;int doors=Of(RefinedDrivingSound.Kind.Chime,60,y);Require(doors==(int)CarChimes.DoorTimes,"An open door chimes, but not for ever: "+doors);
            y=seat;y.ParkingBrake=true;y.Speed=5;Require(Of(RefinedDrivingSound.Kind.Notice,5,y)>=4,"Driving on the parking brake");
            y=seat;y.LowFuel=true;Require(Of(RefinedDrivingSound.Kind.Notice,30,y)==1,"Petrol once");
            y=seat;y.Grave=4;y.Slight=256;Require(Of(RefinedDrivingSound.Kind.Alert,30,y)==1&&Of(RefinedDrivingSound.Kind.Notice,30,y)==0,"A grave fault once, the slight one with it not again");
            y=seat;y.Speed=14;y.HitIn=.8;Require(Of(RefinedDrivingSound.Kind.Collision,3,y)==1,"One burst before a collision");
            // ---- Getting in and out ----
            var off=seat;off.Ignition=off.EngineOn=false;var c=Fresh(off);var heard=new List<RefinedDrivingSound.Kind>();for(double t=0;t<9;t+=1/60.0){c.Step(1/60.0,seat);heard.AddRange(c.Now.Select(n=>n.Kind));}
            Require(heard.Count(k=>k==RefinedDrivingSound.Kind.Welcome)==1&&heard.Count(k=>k==RefinedDrivingSound.Kind.Chime)==(int)CarChimes.BeltTimes-1&&heard.Last()==RefinedDrivingSound.Kind.Buckle,"Ignition: welcome, the belt reminder, the buckle: "+string.Join(" ",heard));
            var away=off;away.Boarded=false;Require(Count(c,.5,t=>off,RefinedDrivingSound.Kind.Goodbye)==1,"Ignition off");
            Require(Count(c,5,t=>away,RefinedDrivingSound.Kind.Lock)==1&&c.Locked&&!c.Alarm,"It locks behind the driver");
            var hit=away;hit.Blow=.5;c.Step(.016,hit);int horn=0;for(int i=0;i<60*20;i++){c.Step(1/60.0,away);if(c.AlarmHorn)horn++;}
            Require(horn>120&&horn<420&&!c.Alarm,"A blow sets off the alarm, and it ends: "+horn);
            c.Step(.016,hit);Require(Count(c,1,t=>off,RefinedDrivingSound.Kind.Unlock)==1&&!c.Alarm,"The driver ends it");
            var left=seat;left.Boarded=false;c=Fresh(seat);Count(c,5,t=>left,RefinedDrivingSound.Kind.Lock);Require(!c.Locked,"A running car is not locked");
            // ---- The tones ----
            var wiper=RefinedDrivingSound.Generate(RefinedDrivingSound.Kind.Wiper);double brush=Above(wiper,1200);Require(brush<.12,F($"The wiper does not hiss: {brush:F3} above 1200 Hz"));
            foreach(RefinedDrivingSound.Kind kind in Enum.GetValues(typeof(RefinedDrivingSound.Kind)))if(RefinedDrivingSound.Spoken(kind)){var pcm=RefinedDrivingSound.Generate(kind);Require(Math.Abs(pcm[0])<.02f&&Math.Abs(pcm[pcm.Length-1])<.02f,"No click in "+kind);}
            string file=Environment.GetEnvironmentVariable("VECTOR_LAB_CHIME_DEMO");if(!string.IsNullOrEmpty(file))File.WriteAllBytes(file,Demo());
            Debug.Log("VECTOR LAB CAR CHIMES PASS | "+F($"beeps in 3 s at 1.4/.6/.2 m: {far}/{near}/{touch} | wiper above 1200 Hz {brush:P1} | alarm horn {horn/60.0:F1} s"));
        }
        // All of them one after another, to listen to.
        private static byte[] Demo()
        {
            var mix=new List<float>();void Add(RefinedDrivingSound.Kind k,double gain,double gap){foreach(float v in RefinedDrivingSound.Generate(k))mix.Add((float)(v*gain));mix.AddRange(new float[(int)(gap*RefinedDrivingSound.SampleRate)]);}
            for(int i=0;i<6;i++)Add(RefinedDrivingSound.Kind.Wiper,.12,.05);mix.AddRange(new float[24000]);
            Add(RefinedDrivingSound.Kind.Reverse,.5,.5);for(double g=1.5;g>.1;g-=.06)Add(RefinedDrivingSound.Kind.SensorRear,.45,Math.Max(.01,CarChimes.Every(g,ParkingSensors.RearReach)-.085));mix.AddRange(new float[24000]);
            for(int i=0;i<3;i++)Add(RefinedDrivingSound.Kind.SensorFront,.4,.25);mix.AddRange(new float[24000]);
            foreach(var k in new[]{RefinedDrivingSound.Kind.Welcome,RefinedDrivingSound.Kind.Chime,RefinedDrivingSound.Kind.Chime,RefinedDrivingSound.Kind.Buckle,RefinedDrivingSound.Kind.Notice,RefinedDrivingSound.Kind.Alert,RefinedDrivingSound.Kind.Collision,RefinedDrivingSound.Kind.Goodbye,RefinedDrivingSound.Kind.Lock,RefinedDrivingSound.Kind.Unlock})Add(k,.45,.45);
            var pcm=mix.ToArray();return WaveFile.Encode(pcm,pcm.Length,1,RefinedDrivingSound.SampleRate);
        }
    }
}
