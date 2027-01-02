using System;

namespace VectorLab.Game.Traffic
{
    // How a driver treats marked crossings. In Korea drivers have to stop for people who are
    // on one or about to step onto it (Road Traffic Act, article 27, since 12 July 2022).
    // How many really do, and all times and speeds here, are guesses.
    public sealed partial class TrafficDriver
    {
        // Expected danger: braking and reaction a driver counts with when the kerb is hidden, and the slowest they go for it.
        public const double HiddenBrake=2.6,HiddenReaction=.9,HiddenSlowest=2.2;
        private Crosswalk minded;
        private bool polite,yielding,slowed,passed;
        private double standing,resumeUntil,lookAgain;
        private bool nearHidden,farHidden;
        // Stands or brakes for people at a crossing before its own stop line.
        private bool holdAtLine;
        public Crosswalk Minding=>minded;
        public bool Yielding=>yielding;
        public bool ExpectsHidden=>slowed;
        private double Patience=>3+4*Personality.Politeness+(Car.Id*37%20)*.1;

        // Speed from which one can still stop within d metres after the reaction time.
        public static double StoppingSpeed(double d,double brake,double reaction)
            =>-brake*reaction+Math.Sqrt(brake*brake*reaction*reaction+2*brake*Math.Max(0,d));

        private double MindCrosswalks()
        {
            holdAtLine=false;if(world.Network.Crosswalks.Count==0)return double.PositiveInfinity;
            double reach=Math.Min(Horizon,65),offset=-Car.LaneDistance,half=Car.Length*.5;
            for(int i=routeIndex;i<route.Count&&offset<reach;i++)
            {
                RoadLane l=world.Network.Lanes[route[i]];
                foreach(var span in l.Crosswalks)
                {
                    double nose=offset+span.From-half;if(nose<-.4)continue;
                    if(nose>reach)break;
                    bool entry=l.IsConnector&&span.From<3;
                    // Before the junction they wait at the stop line.
                    double stop=entry?Math.Min(nose-1,offset-half-StopBeforeLine):nose-1;
                    // Only the next one; a second behind it follows when this one is passed.
                    return Mind(span,l,stop,nose,entry);
                }
                offset+=l.Length;
                if(i+1<route.Count&&(route[i+1]==l.Left||route[i+1]==l.Right))break;
            }
            Forget();return double.PositiveInfinity;
        }
        private void Forget(){minded=null;yielding=slowed=passed=false;standing=0;resumeUntil=-1;}

        private double Mind(CrosswalkSpan span,RoadLane l,double stop,double nose,bool entry)
        {
            var at=span.At;double v=Car.Speed,result=double.PositiveInfinity;
            if(minded!=at)
            {
                Forget();minded=at;lookAgain=0;nearHidden=farHidden=false;
                polite=random.Next()<.4+1.1*Personality.Politeness;
            }
            // People have red while this road has green, except where cars turn into theirs.
            bool turned=l.IsConnector&&l.Turn!=TurnKind.Straight&&!entry;
            if(at.Signalled&&!(at.Open&&turned)&&at.People.Count==0){yielding=slowed=false;return result;}
            TrafficVehicle first=null,left=null;bool moving=false,inPath=false;double meeting=double.PositiveInfinity;
            var way=at.Way;double pass=(nose+2*at.HalfWidth+Car.Length)/Math.Max(v,3);
            foreach(var walker in at.People)
            {
                var p=sight.Know(walker);if(p==null)continue;
                double u=TrafficVector.Dot(p.Position-at.A,way),pace=TrafficVector.Dot(p.Velocity,way),gap=span.Across-u,side=Math.Abs(gap)-Car.Width*.5-.45;
                if(p.Waiting)
                {
                    if(at.Signalled&&!at.Open||world.Time<resumeUntil)continue;
                    if(!polite){left=p;continue;}
                    // Too late to stop without scaring those behind.
                    if(!yielding&&v*v/(2*Math.Max(stop,.1))>Personality.Braking*1.6){left=p;continue;}
                    if(first==null)first=p;continue;
                }
                if(side<=0){first=p;moving=true;inPath=true;meeting=Math.Max(0,nose)/Math.Max(v,.1);continue;}
                if(gap*pace>.05)
                {
                    double arrive=side/Math.Abs(pace);if(arrive>pass+Personality.CrossingMargin)continue;
                    first=p;moving=true;meeting=Math.Min(meeting,arrive);
                }
                // Somebody stands on the road and waits what this car does.
                else if(Math.Abs(pace)<.2&&side<3&&world.Time>=resumeUntil&&(yielding||v*v/(2*Math.Max(stop,.1))<=Personality.Braking*1.6)&&first==null)first=p;
            }
            if(first!=null)
            {
                if(!yielding){yielding=true;world.Record.Add(new StreetDecision{Time=world.Time,Driver=true,Who=Car.Id,Seen=first.Id,Crosswalk=at.Id,Hidden=nearHidden,Meeting=meeting,Distance=stop,Choice=StreetChoice.Yield,At=Car.Position});}
                holdAtLine=entry;result=Approach(stop,0);if(stop<.4)result=Math.Min(result,-1);
                // Both wait for each other: after a while the car goes on slowly ONLY if nobody is directly in the lane path.
                standing=v<.3&&!moving&&!inPath?standing+world.Dt:0;
                if(standing>Patience)
                {
                    standing=0;resumeUntil=world.Time+6;yielding=false;holdAtLine=false;
                    world.Record.Add(new StreetDecision{Time=world.Time,Driver=true,Who=Car.Id,Seen=first.Id,Crosswalk=at.Id,Meeting=double.PositiveInfinity,Distance=stop,Choice=StreetChoice.GoOn,At=Car.Position});
                    return v<2?double.PositiveInfinity:-.5;
                }
                return result;
            }
            standing=0;yielding=false;
            if(left!=null&&!passed)
            {passed=true;world.Record.Add(new StreetDecision{Time=world.Time,Driver=true,Who=Car.Id,Seen=left.Id,Crosswalk=at.Id,Meeting=double.PositiveInfinity,Distance=stop,Choice=StreetChoice.PassFirst,At=Car.Position});}
            if(at.Signalled&&!(at.Open&&turned)||world.Sight==null){slowed=false;return result;}
            // Nobody in view. Is all of it in view?
            double nearEnd=span.Across<at.Length*.5?0:at.Length;
            if(world.Time>=lookAgain)
            {
                lookAgain=world.Time+DriverSight.LookEvery;var a=nearEnd==0?at.A:at.B;var b=nearEnd==0?at.B:at.A;
                nearHidden=!world.Sight.Clear(sight.Eye,Car.Eye,a,DriverSight.PersonHeight,Car,null);farHidden=!world.Sight.Clear(sight.Eye,Car.Eye,b,DriverSight.PersonHeight,Car,null);
            }
            if(!nearHidden&&!farHidden){slowed=false;return result;}
            double brake=HiddenBrake*(1-2*(1-world.Caution)),cap=StoppingSpeed(stop,brake,HiddenReaction);
            if(!nearHidden)
            {
                // Somebody from the far side needs time to get here.
                double time=Math.Max(.1,(Math.Abs(at.Length-nearEnd-span.Across)-1.4)/1.6);cap=Math.Max(cap,(nose+2*at.HalfWidth+Car.Length)/time);
            }
            cap=Math.Max(cap,HiddenSlowest);
            if(v<cap-.6)return result;
            if(!slowed){slowed=true;world.Record.Add(new StreetDecision{Time=world.Time,Driver=true,Who=Car.Id,Seen=-1,Crosswalk=at.Id,Hidden=true,Meeting=stop/Math.Max(v,.1),Distance=stop,Choice=StreetChoice.SlowForHidden,At=Car.Position});}
            return TrafficMath.Clamp((cap-v)*2-(cap>HiddenSlowest?v*brake/(v+brake*HiddenReaction):0),-4,Personality.Acceleration);
        }
    }
}
