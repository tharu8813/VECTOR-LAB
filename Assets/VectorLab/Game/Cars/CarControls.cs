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

        // ---- Current ----

        // Nothing but horn, hazard lights and brake lights, then the displays, then everything.
        public enum Power { Off, Accessory, On }
        public Power Supply { get; private set; }=Power.On;
        // Lamps, signals, wipers, washer, windows and defrosters need the ignition. Their switches move without it.
        public bool Ignition=>Supply==Power.On&&!Flat;
        // Set by whoever knows what a crash has broken: no current at all, a bulb missing on a side, and how well the motor of the wipers turns.
        public bool Flat,HurryLeft,HurryRight;
        public float WiperMotor=1;
        // The button without the brake: one step further each time; it also stops the engine.
        public void PressPower()
        {
            if(EngineOn||Cranking){EngineOn=false;crank=0;Supply=Power.Accessory;return;}
            Supply=(Power)(((int)Supply+1)%3);
        }

        public Beam Lamps;
        // High beam while the lever is pulled, also with the lamps off.
        public bool Flash;
        public Beam Shining=>!Ignition?Beam.Off:Flash?Beam.High:Lamps;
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
        private bool Blinks=>!Flat&&Hazards||Ignition&&Turning!=Signal.Off;
        private bool Hurried=>HurryLeft&&(Hazards||Turning==Signal.Left)||HurryRight&&(Hazards||Turning==Signal.Right);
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

        // ---- Washer ----

        // Held: water on the windscreen, and the wipers go along and twice more. Seconds that a full tank lasts.
        public const double TankSeconds=60;
        // The blades wait until the glass is wet.
        public const double WetFirst=.45;
        public const int StrokesAfter=2;
        public bool Washing;
        public float Fluid { get; private set; }=1;
        public bool Spraying=>Washing&&Ignition&&Fluid>0;
        private int after;
        private double sprayed;

        // ---- Windows ----

        // Front left, front right, rear left, rear right: 0 shut, 1 open.
        public const int Windows=4;
        // Seconds from shut to open; a press shorter than a tap goes all the way by itself.
        public const double WindowSeconds=3.5,Tap=.3;
        private readonly double[] open=new double[Windows],pressed=new double[Windows];
        private readonly int[] held=new int[Windows],alone=new int[Windows];
        public float Window(int which)=>(float)open[which];
        // For pictures.
        public void PutWindow(int which,float to)=>open[which]=Math.Max(0,Math.Min(1,to));
        // The state of its switch now: 1 down, -1 up, 0 let go. To be told every frame.
        public void HoldWindow(int which,int way)
        {
            way=Math.Sign(way);
            if(way==held[which])return;
            // Any press ends a run by itself.
            if(way!=0){pressed[which]=alone[which]!=0?Tap:0;alone[which]=0;}
            else if(pressed[which]<Tap&&Ignition)alone[which]=held[which];
            held[which]=way;
        }

        // The widest open window, 0 to 1.
        public float Opening{get{float most=0;for(int i=0;i<Windows;i++)most=Math.Max(most,Window(i));return most;}}

        // ---- Defrosters ----

        public bool FrontDefroster,RearDefroster;
        // How well each works, 0 to 1, for whoever draws the mist on the glass. In front the air
        // of the blower, warm only with the engine; behind the wires, which need the engine.
        public const double FrontWarm=25,RearWarm=40,RearOff=900,ColdAir=.3;
        public float FrontDefrost { get; private set; }
        public float RearDefrost { get; private set; }
        private double rearOn;
        private static float Warm(float now,double to,double dt,double seconds)
        {double next=now+(to-now)*(1-Math.Exp(-dt/seconds));return Math.Abs(next-to)<.002?(float)to:(float)next;}

        // What is held by hand, when the driver leaves the seat, the game pauses or loses the keyboard.
        public void LetGo()
        {
            Horn=Flash=Washing=false;
            for(int i=0;i<Windows;i++){pressed[i]=Tap;HoldWindow(i,0);}
        }

        // ---- Ignition ----

        public const double CrankSeconds=.75;
        public bool EngineOn { get; private set; }=true;
        public bool Cranking=>crank>0;
        private double crank;
        public void SwitchOff(){EngineOn=false;crank=0;Supply=Power.Off;}
        public void Crank(){Supply=Power.On;if(!EngineOn&&!Flat&&crank<=0)crank=CrankSeconds;}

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
            if(Blinks)blink=(blink+dt/(Hurried?BlinkSeconds*.5:BlinkSeconds))%1;
            if(Lit!=wasLit){wasLit=Lit;Clicks+=(Clicks%2==1)==Lit?2:1;}
            double fill=rain>0?dt*Math.Max(.12,Math.Min(1,rain))/WetSeconds:-dt/DrySeconds;
            Wet=(float)Math.Max(0,Math.Min(1,Wet+fill));
            for(int i=0;i<Strips;i++)Fan[i]=(float)Math.Max(0,Math.Min(1,Fan[i]+fill));
            sprayed=Spraying?sprayed+dt:0;
            if(Spraying)
            {
                Fluid=(float)Math.Max(0,Fluid-dt/TankSeconds);after=StrokesAfter;
                for(int i=0;i<Strips;i++)Fan[i]=(float)Math.Min(1,Fan[i]+dt*1.5);
            }
            Wipe(dt);
            for(int i=0;i<Windows;i++)
            {
                if(held[i]!=0)pressed[i]+=dt;
                if(!Ignition){alone[i]=0;continue;}
                int way=held[i]!=0?held[i]:alone[i];if(way==0)continue;
                open[i]=Math.Max(0,Math.Min(1,open[i]+way*dt/WindowSeconds));if(open[i]==(way>0?1:0))alone[i]=0;
            }
            // The wires behind switch themselves off after a while.
            rearOn=RearDefroster&&EngineOn?rearOn+dt:0;if(rearOn>=RearOff){RearDefroster=false;rearOn=0;}
            // One plain answer for the mist on the glass: the front switch is on and has current.
            Defrost=FrontDefroster&&Ignition;
            FrontDefrost=Warm(FrontDefrost,!FrontDefroster||!Ignition?0:EngineOn?1:ColdAir,dt,FrontWarm);
            RearDefrost=Warm(RearDefrost,RearDefroster&&EngineOn?1:0,dt,RearWarm);
        }
        private void Wipe(double dt)
        {
            // Without current they stand where they are.
            if(!Ignition||!(WiperMotor>0))return;
            if(stroke<=0)
            {
                wait-=dt;
                if(Spraying&&Wiping==Wipers.Off&&sprayed<WetFirst)return;
                if(Spraying||after>0){if(!Spraying)after--;}
                else if(Wiping==Wipers.Off||Wiping==Wipers.Interval&&wait>0)return;
                Strokes++;
            }
            double before=stroke;stroke+=dt*WiperMotor/(Wiping==Wipers.Fast?FastSeconds:SlowSeconds);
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
            Supply=Power.On;Flat=HurryLeft=HurryRight=false;WiperMotor=1;Defrost=Washing=FrontDefroster=RearDefroster=false;Fluid=1;after=0;FrontDefrost=RearDefrost=0;rearOn=0;
            for(int i=0;i<Windows;i++){open[i]=pressed[i]=0;held[i]=alone[i]=0;}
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
            new Blade(.52f,-.32f,.74f,-.08f,1.75f),
            new Blade(-.12f,-.36f,.60f,.14f,1.75f)
        };
    }
}
