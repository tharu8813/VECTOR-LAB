using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    // Damage is told once, for a few seconds, when it happens; what stays broken is on the
    // picture of the car and in the pause menu. Beside it one thing the player can do now.
    public sealed class DrivingAlerts
    {
        public enum Help { None, Overturned, Undriveable, HoldStarter, BrakeAndStart, NeutralAndStart, LeverFirst, StartEngine, ParkingBrake, LeverFree, OverRev, StopFirst }
        // These are shown even when the instruments are switched off.
        public static bool Vital(Help help)=>help>=Help.Overturned&&help<=Help.StartEngine;
        public readonly struct News
        {
            public readonly DrivingNotices.Notice Notice;
            // Wheels that came off: a bit for each corner.
            public readonly int Wheels;
            public readonly double Until;
            public News(DrivingNotices.Notice notice,int wheels,double until){Notice=notice;Wheels=wheels;Until=until;}
        }
        public const double ShownSeconds=5,StuckSeconds=3,OverturnedSeconds=2;
        public const int Most=2;
        private readonly List<News> news=new List<News>();
        private readonly List<DrivingNotices.Notice> all=new List<DrivingNotices.Notice>();
        private RefinedSpatialDrivingSession of;
        private int ticks,told,wheels;
        private double now,stuck,over;
        public IReadOnlyList<News> Shown=>news;
        public Help Now { get; private set; }
        public void Clear(){news.Clear();of=null;ticks=told=wheels=0;now=stuck=over=0;Now=Help.None;}
        // The text for lost wheels: which one if it is one, else only how many.
        public static string WheelText(int lost)
        {
            int count=0,one=0;for(int i=0;i<4;i++)if((lost&1<<i)!=0){count++;one=i;}
            return count==1?"Notice.WheelLost."+(RefinedSuspensionSupport.Corner)one:count>1?"Notice.WheelLost."+count:"Notice.WheelLost";
        }
        // Which way the four hubs say is up; one for a car on its wheels.
        public static float Upright(RefinedSpatialSuspension rig)
        {
            if(rig.DetachedWheelCount>0)return 1;
            Vector3 fl=rig.HubPosition(RefinedSuspensionSupport.Corner.FrontLeft),fr=rig.HubPosition(RefinedSuspensionSupport.Corner.FrontRight),
                rl=rig.HubPosition(RefinedSuspensionSupport.Corner.RearLeft),rr=rig.HubPosition(RefinedSuspensionSupport.Corner.RearRight);
            return Vector3.Cross(fl+fr-rl-rr,fr+rr-fl-rl).normalized.y;
        }
        public void Step(RefinedSpatialDrivingSession session,bool parkingBrake,float throttle,RefinedDrivingPowertrain.ShiftDecision shift)
        {
            if(session==null){Clear();return;}
            // Another car, or the same one from the start.
            if(session!=of||session.Ticks<ticks){Clear();of=session;ticks=session.Ticks;}
            double dt=(session.Ticks-ticks)/120.0;ticks=session.Ticks;now+=dt;
            news.RemoveAll(x=>x.Until<=now);
            DrivingNotices.Collect(session,parkingBrake,throttle,shift,all,int.MaxValue);
            var rig=session.Rig;int lost=0;for(int i=0;i<4;i++)if(rig.IsWheelDetached((RefinedSuspensionSupport.Corner)i))lost|=1<<i;
            bool damaged=lost!=0,dead=false;
            foreach(var notice in all)
            {
                if(!DrivingNotices.Damage(notice))continue;
                damaged=true;dead|=notice==DrivingNotices.Notice.EngineFailed||notice==DrivingNotices.Notice.EngineBurning||notice==DrivingNotices.Notice.TransferFailed;
                // Told once: a value that swings about its limit does not come up again and again.
                if(notice==DrivingNotices.Notice.WheelLost||(told&1<<(int)notice)!=0)continue;
                told|=1<<(int)notice;Tell(notice,0);
            }
            if((lost&~wheels)!=0){Tell(DrivingNotices.Notice.WheelLost,lost&~wheels);wheels=lost;}
            var gears=session.Powertrain;float speed=Math.Abs(session.ForwardSpeed);
            bool freed=gears.Lever==RefinedDrivingPowertrain.GearLever.Park||gears.Lever==RefinedDrivingPowertrain.GearLever.Neutral;
            // A wreck that shudders on the spot under full power is stuck all the same.
            bool tries=(damaged||told!=0)&&throttle>.5f&&!parkingBrake&&!freed&&gears.EngineOn;stuck=!tries||speed>1.2f?0:speed<.4f?stuck+dt:Math.Max(0,stuck-dt*.5);
            over=Upright(rig)<.2f&&speed<1?over+dt:0;
            Now=Choose(session,dead);
        }
        private void Tell(DrivingNotices.Notice notice,int which)
        {
            // Wheels lost in the same crash are one message.
            for(int i=0;i<news.Count;i++)if(notice==DrivingNotices.Notice.WheelLost&&news[i].Notice==notice){which|=news[i].Wheels;news.RemoveAt(i);break;}
            news.Add(new News(notice,which,now+ShownSeconds));
            news.Sort((a,b)=>a.Notice.CompareTo(b.Notice));while(news.Count>Most)news.RemoveAt(news.Count-1);
        }
        private Help Choose(RefinedSpatialDrivingSession session,bool dead)
        {
            if(over>=OverturnedSeconds)return Help.Overturned;
            if(dead||stuck>=StuckSeconds)return Help.Undriveable;
            bool Has(DrivingNotices.Notice n)=>all.Contains(n);
            var gears=session.Powertrain;
            if(Has(DrivingNotices.Notice.Stalled))
                return session.StarterAllowed?Help.HoldStarter:gears.ManualTransmission?Help.NeutralAndStart:Help.BrakeAndStart;
            if(Has(DrivingNotices.Notice.EngineOff))
                return gears.Lever==RefinedDrivingPowertrain.GearLever.Drive||gears.Lever==RefinedDrivingPowertrain.GearLever.Reverse?Help.LeverFirst:Help.StartEngine;
            if(Has(DrivingNotices.Notice.ParkingBrake))return Help.ParkingBrake;
            if(Has(DrivingNotices.Notice.LeverFree))return Help.LeverFree;
            if(Has(DrivingNotices.Notice.OverRev))return Help.OverRev;
            return Has(DrivingNotices.Notice.StopFirst)?Help.StopFirst:Help.None;
        }
    }
}
