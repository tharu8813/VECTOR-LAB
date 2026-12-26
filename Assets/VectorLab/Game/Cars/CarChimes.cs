using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // When the car speaks up: parking sensors, reverse gear, seat belt, open door, lamps, brake, petrol, faults and its alarm.
    // Decides only what sounds and when; the tones themselves are in RefinedDrivingSound.
    public sealed class CarChimes
    {
        public struct Seen
        {
            public bool Ignition,EngineOn,Reverse,Drive,ParkingBrake,DoorOpen,LampsOn,LowFuel,Boarded;
            // Metres per second, forwards positive; metres to the nearest thing; seconds until the car ahead would be hit.
            public double Speed,Rear,Front,RearSide,FrontSide,HitIn;
            // One bit for every fault that is shown; the grave ones apart.
            public long Grave,Slight;
            // A blow the car took in this frame, 0 to 1.
            public double Blow;
        }
        public readonly struct Tone
        {
            public readonly RefinedDrivingSound.Kind Kind;public readonly double Gain,Right,Ahead;
            public Tone(RefinedDrivingSound.Kind kind,double gain,double right,double ahead){Kind=kind;Gain=gain;Right=right;Ahead=ahead;}
        }
        public const double Solid=.3,StillSeconds=6,DoorTimes=12,BeltTimes=4,BeltEvery=1.1,AlarmSeconds=9;
        public readonly List<Tone> Now=new List<Tone>();
        // The horn and the lamps of the alarm.
        public bool AlarmHorn=>alarm>0&&alarm%.9>.45;
        public bool Alarm=>alarm>0;
        public bool Locked { get; private set; }
        private Seen last;
        private bool known;
        private double rearWait,frontWait,still,door,brake,belt,quiet,alarm,left,crash;
        private int doorTold,beltLeft;
        // Waiting to be told one after another.
        private readonly Queue<RefinedDrivingSound.Kind> next=new Queue<RefinedDrivingSound.Kind>();
        public void Reset(){known=false;next.Clear();Now.Clear();rearWait=frontWait=still=door=brake=belt=quiet=alarm=left=crash=0;doorTold=beltLeft=0;Locked=false;}
        // Seconds between two beeps: the closer the faster, and one long tone right before touching.
        public static double Every(double gap,double reach)=>gap<=Solid?.1:.16+.5*Math.Min(1,(gap-Solid)/(reach-Solid));
        private void Say(RefinedDrivingSound.Kind kind,double gain,double right=-.1,double ahead=.6)=>Now.Add(new Tone(kind,gain,right,ahead));
        private void Later(RefinedDrivingSound.Kind kind){if(next.Count<4)next.Enqueue(kind);}
        public void Step(double dt,in Seen s)
        {
            Now.Clear();if(!known){last=s;known=true;return;}
            if(s.Boarded)Driver(dt,s);else Empty(dt,s);
            quiet-=dt;
            if(quiet<=0&&next.Count>0){var kind=next.Dequeue();Say(kind,.34);quiet=RefinedDrivingSound.Seconds(kind)+.12;}
            last=s;
        }
        private void Driver(double dt,in Seen s)
        {
            if(!last.Boarded)
            {
                // The key is there: the alarm ends and the doors open.
                if(Locked)Say(RefinedDrivingSound.Kind.Unlock,.3);Locked=false;alarm=0;
                beltLeft=s.Ignition?(int)BeltTimes:0;belt=.5;
            }
            if(s.Ignition&&!last.Ignition){Later(RefinedDrivingSound.Kind.Welcome);beltLeft=(int)BeltTimes;belt=1.4;}
            else if(!s.Ignition&&last.Ignition){next.Clear();Later(RefinedDrivingSound.Kind.Goodbye);beltLeft=0;}
            // The belt: reminds a few times, then the driver has buckled up.
            if(beltLeft>0&&(belt-=dt)<=0)
            {
                beltLeft--;belt=beltLeft==1?.75:BeltEvery;
                Say(beltLeft==0?RefinedDrivingSound.Kind.Buckle:RefinedDrivingSound.Kind.Chime,beltLeft==0?.3:.26,beltLeft==0?-.1:-.1,beltLeft==0?-.3:.6);
            }
            // An open door, or lamps left on without the engine.
            bool open=s.DoorOpen&&(s.Ignition||s.LampsOn);if(!open){door=0;doorTold=0;}
            else if((door-=dt)<=0&&doorTold<DoorTimes){door=s.Ignition?1:.55;doorTold++;Say(RefinedDrivingSound.Kind.Chime,.24);}
            if(!s.Ignition){rearWait=frontWait=0;return;}
            if(s.Reverse&&!last.Reverse){Say(RefinedDrivingSound.Kind.Reverse,.34);rearWait=.55;}
            Sensors(dt,s);
            if(!(s.ParkingBrake&&Math.Abs(s.Speed)>1.5))brake=.35;else if((brake-=dt)<=0){brake=.9;Say(RefinedDrivingSound.Kind.Notice,.34);}
            if(s.LowFuel&&!last.LowFuel)Later(RefinedDrivingSound.Kind.Notice);
            if((s.Grave&~last.Grave)!=0)Later(RefinedDrivingSound.Kind.Alert);else if((s.Slight&~last.Slight)!=0)Later(RefinedDrivingSound.Kind.Notice);
            // Too fast towards the one ahead: a short burst, then not again at once.
            crash-=dt;if(crash<=0&&s.Speed>5.5&&s.HitIn<1.1){crash=4;Say(RefinedDrivingSound.Kind.Collision,.5);}
        }
        private void Sensors(double dt,in Seen s)
        {
            still=Math.Abs(s.Speed)<.05?still+dt:0;rearWait-=dt;frontWait-=dt;
            if(still>StillSeconds||Math.Abs(s.Speed)>4){rearWait=Math.Max(rearWait,0);frontWait=Math.Max(frontWait,0);return;}
            if(s.Reverse&&s.Rear<ParkingSensors.RearReach){if(rearWait<=0){rearWait=Every(s.Rear,ParkingSensors.RearReach);Say(RefinedDrivingSound.Kind.SensorRear,.3,.55*s.RearSide,-1.2);}}
            // In front only while creeping up to something, not in a queue.
            bool front=(s.Reverse||s.Drive&&s.Speed<2.8&&still<1.5)&&s.Front<ParkingSensors.FrontReach;
            if(front&&frontWait<=0){frontWait=Every(s.Front,ParkingSensors.FrontReach);Say(RefinedDrivingSound.Kind.SensorFront,.26,.55*s.FrontSide,.8);}
        }
        // Nobody at the wheel: a car switched off locks itself, and a blow sets off the alarm.
        private void Empty(double dt,in Seen s)
        {
            if(last.Boarded)left=0;left+=dt;
            if(!s.Ignition&&!s.DoorOpen&&!Locked&&left>1.2){Locked=true;Say(RefinedDrivingSound.Kind.Lock,.5,0,0);}
            if(s.DoorOpen&&(s.Ignition||s.LampsOn)){if((door-=dt)<=0&&doorTold<DoorTimes){door=.8;doorTold++;Say(RefinedDrivingSound.Kind.Chime,.26);}}else{door=0;doorTold=0;}
            if(alarm>0)alarm-=dt;if(Locked&&s.Blow>.12)alarm=AlarmSeconds;
        }
    }
}
