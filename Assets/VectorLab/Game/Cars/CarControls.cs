using System;

namespace VectorLab.Research
{
    // What the driver works besides wheel, pedals and gears: lamps, turn signals,
    // wipers, horn and the ignition. Independent of Unity; the game asks it what
    // to light, move and play. The physics learns only whether the engine runs.
    public sealed class CarControls
    {
        public enum Beam { Off, Low, High }
        public enum Signal { Off, Left, Right }
        public enum Wipers { Off, Interval, Slow, Fast }

        public Beam Lamps;
        // High beam while the lever is pulled, also with the lamps off.
        public bool Flash;
        public Beam Shining=>Flash?Beam.High:Lamps;
        public bool Horn;
        public bool Defrost;

        // ---- Turn signals ----

        public const double BlinkSeconds=.68;
        // Of the front wheels, degrees: turned in far enough, and straight again.
        public const double TurnedIn=5,Straight=1.5;
        public Signal Turning { get; private set; }
        public bool Hazards { get; private set; }
        private double blink;
        private bool turned,wasLit;
        // Every change of the lamps, for the click of the relay; odd ones switch on.
        public int Clicks { get; private set; }
        private bool Blinks=>Hazards||Turning!=Signal.Off;
        private bool Lit=>Blinks&&blink<.5;
        public bool LeftLit=>Lit&&(Hazards||Turning==Signal.Left);
        public bool RightLit=>Lit&&(Hazards||Turning==Signal.Right);
        // The same side again switches it off.
        public void Indicate(Signal side){if(!Blinks)blink=0;Turning=Turning==side?Signal.Off:side;turned=false;}
        public void ToggleHazards(){if(!Blinks)blink=0;Hazards=!Hazards;}

        // ---- Wipers ----

        // Both blades move together: 0 is parked, 1 the far end.
        public const int Strips=48;
        public const double SlowSeconds=1.3,FastSeconds=.82,Pause=3.2;
        // Rain covers clean glass in this time; without rain it dries slowly.
        public const double WetSeconds=4.5,DrySeconds=25;
        public Wipers Wiping;
        // Whole strokes there and back: 0 to 1, resting at 0.
        private double stroke,wait;
        public float Sweep=>(float)((1-Math.Cos(2*Math.PI*stroke))*.5);
        public bool Moving=>stroke>0;
        // One for every stroke up and every stroke down.
        public int Strokes { get; private set; }
        // Water on the glass, 0 to 1: everywhere, and in strips across the wiped fan.
        public float Wet { get; private set; }
        public readonly float[] Fan=new float[Strips];

        // ---- Ignition ----

        public const double CrankSeconds=.75;
        public bool EngineOn { get; private set; }=true;
        public bool Cranking=>crank>0;
        private double crank;
        public void SwitchOff(){EngineOn=false;crank=0;}
        public void Crank(){if(!EngineOn&&crank<=0)crank=CrankSeconds;}

        // Steering of the front wheels, degrees to the right.
        public void Step(double dt,double steering,bool rain)=>Step(dt,steering,rain?1:0);
        // Rain from 0 to 1: a drizzle covers the glass slowly.
        public void Step(double dt,double steering,double rain)
        {
            if(!(dt>0)||dt>1)return;
            if(crank>0&&(crank-=dt)<=0){crank=0;EngineOn=true;}
            if(Turning!=Signal.Off)
            {
                double into=Turning==Signal.Right?steering:-steering;
                if(into>TurnedIn)turned=true;else if(turned&&into<Straight){Turning=Signal.Off;turned=false;}
            }
            if(Blinks)blink=(blink+dt/BlinkSeconds)%1;
            if(Lit!=wasLit){wasLit=Lit;Clicks+=(Clicks%2==1)==Lit?2:1;}
            double fill=rain>0?dt*Math.Max(.12,Math.Min(1,rain))/WetSeconds:-dt/DrySeconds;
            Wet=(float)Math.Max(0,Math.Min(1,Wet+fill));
            for(int i=0;i<Strips;i++)Fan[i]=(float)Math.Max(0,Math.Min(1,Fan[i]+fill));
            Wipe(dt);
        }
        private void Wipe(double dt)
        {
            if(stroke<=0)
            {
                wait-=dt;
                if(Wiping==Wipers.Off||Wiping==Wipers.Interval&&wait>0)return;
                Strokes++;
            }
            double before=stroke;stroke+=dt/(Wiping==Wipers.Fast?FastSeconds:SlowSeconds);
            if(before<.5&&stroke>=.5)Strokes++;
            // Switched off, they still finish the stroke and lie down.
            if(stroke>=1){Clean(before,1);stroke=0;wait=Pause;return;}
            Clean(before,stroke);
        }
        private void Clean(double from,double to)
        {
            double a=(1-Math.Cos(2*Math.PI*from))*.5,b=(1-Math.Cos(2*Math.PI*to))*.5;
            if(from<.5&&to>.5){Clean(from,.5);a=1;}
            int low=Math.Max(0,(int)Math.Floor(Math.Min(a,b)*Strips-.5)),high=Math.Min(Strips-1,(int)Math.Ceiling(Math.Max(a,b)*Strips-.5));
            for(int i=low;i<=high;i++)Fan[i]=0;
        }
        public void Reset()
        {
            Turning=Signal.Off;Hazards=Horn=Flash=turned=wasLit=false;Wiping=Wipers.Off;stroke=wait=blink=crank=0;EngineOn=true;Lamps=Beam.Off;Wet=0;Array.Clear(Fan,0,Strips);
        }

        // ---- Where the blades lie ----

        // In metres on the windscreen, along and up the pane as its marks count.
        // Seen from the driver's seat on the left, +along points to the left.
        public readonly struct Blade
        {
            public readonly float Along,Up,Length,Rest,Turn;
            public Blade(float along,float up,float length,float rest,float turn){Along=along;Up=up;Length=length;Rest=rest;Turn=turn;}
            // Of the pivot at a stroke, radians from pointing to the right.
            public float Angle(float sweep)=>Rest+Turn*sweep;
            public void At(float sweep,float share,out float along,out float up)
            {float a=Angle(sweep),r=Length*share;along=Along-(float)Math.Cos(a)*r;up=Up+(float)Math.Sin(a)*r;}
        }
        // The rubber reaches from this share of the length to the tip.
        public const float Rubber=.13f;
        public static readonly Blade[] Blades=
        {
            new Blade(.50f,-.285f,.63f,.09f,1.60f),
            new Blade(-.10f,-.285f,.54f,.05f,1.60f)
        };
    }
}
