using System;
using System.Collections.Generic;
using VectorLab.Research;

namespace VectorLab.Game.Menu
{
    // Times of slides on a drift course: the one going on, the last one and the best of this
    // sitting for each course and mode. What counts as a slide is SpatialDriftMetrics' word.
    public sealed class DriftPractice
    {
        // Shorter ones are not worth a word; a result stays up for so long.
        public const double Shortest=.5,ShownSeconds=2;
        private readonly Dictionary<int,double> best=new Dictionary<int,double>();
        private RefinedDrivingTrack.DriftCourse course;
        private bool drift,any;
        private double shown;
        public double Current { get; private set; }
        public double Total { get; private set; }
        public double Last { get; private set; }
        public bool Record { get; private set; }
        public bool ShowsResult=>shown>0;
        private static int Key(RefinedDrivingTrack.DriftCourse course,bool drift)=>(int)course*2+(drift?1:0);
        public double Best(RefinedDrivingTrack.DriftCourse course,bool drift)=>best.TryGetValue(Key(course,drift),out double s)?s:0;
        // Once a tick, so a pause does not count.
        public void Sample(double dt,RefinedDrivingTrack.DriftCourse on,bool drifting,bool qualified)
        {
            if(!(dt>0))return;
            if(any&&(on!=course||drifting!=drift)){Finish();Total=0;}
            any=true;course=on;drift=drifting;shown=Math.Max(0,shown-dt);
            if(on==RefinedDrivingTrack.DriftCourse.None){Current=0;return;}
            if(qualified){Current+=dt;Total+=dt;if(Current>=Shortest)shown=0;}else Finish();
        }
        private void Finish()
        {
            double time=Current;Current=0;if(time<Shortest)return;
            Last=time;Record=time>Best(course,drift);if(Record)best[Key(course,drift)]=time;shown=ShownSeconds;
        }
        // A new car: the attempt is dropped, the best times stay.
        public void Restart(){Current=Total=Last=shown=0;any=Record=false;}
        [Flags] public enum Missing { None=0, Lab=1, Road=2, Differential=4, Tcs=8, Esc=16, Pad=32 }
        // What still has to be switched on for the courses. Nothing is switched on here.
        public static Missing Lacks(bool lab,bool flat,bool advanced,RefinedAxleDifferential.Mode differential,bool tcs,bool esc,bool pad)=>
            (lab?0:Missing.Lab)|(flat&&advanced?0:Missing.Road)|(differential==RefinedAxleDifferential.Mode.LimitedSlip?0:Missing.Differential)|
            (tcs?0:Missing.Tcs)|(esc?0:Missing.Esc)|(pad?0:Missing.Pad);
    }
}
