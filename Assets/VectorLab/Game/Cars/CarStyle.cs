using System;
using UnityEngine;

namespace VectorLab.Research
{
    // What one sits in, hears and sees on the screen in one kind of car, apart from its shape. Stands beside the car in CarCatalog;
    // without an entry here a new car looks and sounds like the first one.
    public sealed class CarStyle
    {
        public enum Vent { Slot,Round,Square,Tall }
        public enum Air { Glass,Knobs,Buttons,Toggles }
        public enum Spokes { Two,Three,Four,Struts }
        public enum Grip { Leather,Ball,Tee,Stub }
        public enum Chair { Made,Bucket,Flat,Wide }
        public enum Extra { None,Meter,Handle,Tray,Clocks }
        // How the engine sounds. Pipes: length against those of a common car; Open: how bright the exhaust is; Growl: how loud; Uneven: how much the strokes differ, as in a big V8;
        // Clatter: the hard knock of a diesel; Breath: the air drawn in; Whine: the gears.
        // Drone and Drum: the note at which its silencer rings, hertz, and how much.
        public struct Voice{public double Pipes,Open,Growl,Uneven,Clatter,Breath,Whine,HornLow,HornHigh,Drone,Drum;}
        // How it speaks up: pitch against the first car, what the tones are made of, and which tune it greets with.
        public enum Timbre { Bell,Beep,Wood,Glass,Buzzer }
        public struct Bells{public double Pitch;public Timbre Timbre;public int Tune;}

        public bool Original;
        // As one sees them, linear; the middle of the seats has a colour of its own.
        public Vector3 Seat,Middle,Dash,Lining,Trim,Thread,Glow;
        public float TrimMetal,TrimShine=.5f;
        // Whether there is trim along the doors, leather on the dashboard, and what lies about.
        public bool Rich=true,Wood,Cups=true,Rest=true;
        public Vent Vents;public Air Climate;public Spokes Wheel=Spokes.Struts;public Grip Lever;public Chair Seats;public Extra More;
        // A mark at the top of the steering wheel; the sign in its middle.
        public bool Top;public int Sign;
        // Passenger's side of the dashboard against the made one.
        public float DashHigh=1;
        // The middle screen: its centre, half its sides, how far it leans back, and whether it stands free. In the picture: how many points wide.
        public Vector3 Screen=new Vector3(.02f,.862f,.640f);public float ScreenWide=.150f,ScreenHigh=.070f,ScreenLean=14;public bool Free;
        public ScreenDesign Page=ScreenDesign.First;
        public Voice Engine=new Voice{Pipes=1,Open=1,Growl=1,Uneven=1,Breath=1,HornLow=415,HornHigh=518};
        public Bells Chimes=new Bells{Pitch=1};

        public static readonly CarStyle First=new CarStyle{Original=true};
        private static Vector3 C(double r,double g,double b)=>new Vector3((float)r,(float)g,(float)b);
        private static Vector3 Grey(double v)=>C(v,v,v);
        private static Voice Note(double pipes,double open,double growl,double uneven,double clatter,double breath,double whine,double low,double high,double drone,double drum)=>new Voice{Drone=drone,Drum=drum,Pipes=pipes,Open=open,Growl=growl,Uneven=uneven,Clatter=clatter,Breath=breath,Whine=whine,HornLow=low,HornHigh=high};
        private static Bells Ring(double pitch,Timbre timbre,int tune)=>new Bells{Pitch=pitch,Timbre=timbre,Tune=tune};
        public static CarStyle Of(string name)
        {
            switch(name)
            {
                // Grey cloth and brushed metal: sober.
                case "Sedan":return new CarStyle{Seat=Grey(.10),Middle=C(.16,.165,.175),Dash=Grey(.035),Lining=C(.42,.41,.39),Trim=Grey(.42),TrimMetal=1,TrimShine=.55f,Thread=Grey(.35),Glow=C(.10,.13,.16),Vents=Vent.Square,Climate=Air.Buttons,Wheel=Spokes.Three,Lever=Grip.Leather,Sign=1,
                    Screen=new Vector3(.030f,.858f,.640f),ScreenWide=.135f,ScreenHigh=.076f,Page=ScreenDesign.Cards,Engine=Note(1.0,.66,.85,.4,0,.8,.2,420,510,104,.75),Chimes=Ring(1.12,Timbre.Glass,1)};
                // Two colours and round things, for the young.
                case "Hatchback":return new CarStyle{Seat=C(.05,.055,.065),Middle=C(.10,.20,.42),Dash=C(.05,.053,.06),Lining=C(.50,.50,.50),Trim=C(.05,.16,.42),TrimShine=.8f,Thread=C(.12,.35,.75),Glow=C(.05,.14,.30),Rich=false,Vents=Vent.Round,Climate=Air.Knobs,Wheel=Spokes.Three,Lever=Grip.Ball,Sign=2,Rest=false,
                    Screen=new Vector3(.030f,.892f,.628f),ScreenWide=.118f,ScreenHigh=.066f,ScreenLean=8,Free=true,Page=ScreenDesign.Bubbles,Engine=Note(.74,1.20,.95,.8,0,1.2,.5,440,550,235,.70),Chimes=Ring(1.33,Timbre.Beep,2)};
                // The cheapest: bright plastic in the colour of the car, one small screen.
                case "Compact":return new CarStyle{Seat=C(.13,.12,.11),Middle=C(.40,.27,.05),Dash=C(.12,.115,.105),Lining=C(.55,.54,.50),Trim=C(.62,.42,.05),TrimShine=.75f,Thread=C(.6,.4,.05),Glow=C(.12,.10,.03),Rich=false,Vents=Vent.Round,Climate=Air.Knobs,Wheel=Spokes.Two,Lever=Grip.Ball,Seats=Chair.Flat,Sign=3,Cups=false,Rest=false,DashHigh=.82f,
                    Screen=new Vector3(.020f,.858f,.645f),ScreenWide=.096f,ScreenHigh=.055f,Page=ScreenDesign.Tiny,Engine=Note(.58,1.35,.80,1.7,.10,1.3,1.0,480,600,340,.85),Chimes=Ring(1.68,Timbre.Beep,3)};
                // Red leather, dark metal, everything turned to the driver.
                case "Coupe":return new CarStyle{Seat=C(.30,.022,.018),Middle=C(.24,.018,.015),Dash=Grey(.022),Lining=Grey(.045),Trim=C(.10,.105,.115),TrimMetal=1,TrimShine=.7f,Thread=C(.55,.03,.02),Glow=C(.30,.02,.015),Vents=Vent.Round,Climate=Air.Glass,Wheel=Spokes.Three,Lever=Grip.Stub,Seats=Chair.Bucket,Sign=4,Top=true,DashHigh=.86f,
                    Screen=new Vector3(.060f,.868f,.636f),ScreenWide=.190f,ScreenHigh=.058f,Page=ScreenDesign.Wide,Engine=Note(1.28,1.45,1.15,1.1,0,1.4,.5,390,490,118,.80),Chimes=Ring(.89,Timbre.Glass,4)};
                // Pale and soft, a great screen for all.
                case "Minivan":return new CarStyle{Seat=C(.42,.37,.30),Middle=C(.48,.43,.35),Dash=C(.22,.19,.155),Lining=C(.58,.56,.52),Trim=C(.30,.21,.13),Wood=true,TrimShine=.45f,Thread=C(.65,.58,.45),Glow=C(.16,.13,.08),Vents=Vent.Slot,Climate=Air.Buttons,Wheel=Spokes.Four,Lever=Grip.Stub,Seats=Chair.Wide,Sign=5,
                    Screen=new Vector3(.072f,.880f,.630f),ScreenWide=.205f,ScreenHigh=.078f,ScreenLean=10,Free=true,Page=ScreenDesign.Family,Engine=Note(1.38,.55,.80,.2,0,.7,.2,405,505,96,.45),Chimes=Ring(1.26,Timbre.Wood,5)};
                // Black leather, pale wood, a tall sheet of glass down the middle.
                case "Suv":return new CarStyle{Seat=Grey(.03),Middle=Grey(.04),Dash=Grey(.022),Lining=C(.30,.27,.24),Trim=C(.34,.28,.21),Wood=true,TrimShine=.3f,Thread=C(.30,.26,.20),Glow=C(.26,.20,.12),Vents=Vent.Tall,Climate=Air.Toggles,Wheel=Spokes.Four,Lever=Grip.Stub,Seats=Chair.Wide,Sign=6,DashHigh=1.06f,
                    Screen=new Vector3(.030f,.800f,.628f),ScreenWide=.100f,ScreenHigh=.150f,ScreenLean=16,Page=ScreenDesign.Tower,Engine=Note(1.45,1.05,1.15,1.8,0,.9,.3,350,440,78,.90),Chimes=Ring(.75,Timbre.Bell,6)};
                // Rubber, bolts and a bar to hold on to.
                case "Offroad":return new CarStyle{Seat=C(.11,.09,.055),Middle=C(.15,.13,.08),Dash=C(.055,.06,.048),Lining=C(.22,.21,.17),Trim=C(.10,.14,.06),TrimShine=.25f,Thread=C(.45,.25,.05),Glow=C(.30,.14,.02),Rich=false,Vents=Vent.Round,Climate=Air.Toggles,Wheel=Spokes.Four,Lever=Grip.Tee,Seats=Chair.Flat,Sign=7,Rest=false,More=Extra.Handle,DashHigh=1.05f,
                    Screen=new Vector3(.030f,.862f,.640f),ScreenWide=.120f,ScreenHigh=.080f,ScreenLean=6,Page=ScreenDesign.Trail,Engine=Note(1.20,.95,1.10,1.4,.45,.9,1.3,370,460,185,.75),Chimes=Ring(.84,Timbre.Buzzer,7)};
                // Saddle leather and room for everything.
                case "Pickup":return new CarStyle{Seat=C(.20,.105,.05),Middle=C(.17,.09,.042),Dash=C(.045,.04,.036),Lining=C(.36,.33,.29),Trim=C(.22,.23,.24),TrimMetal=1,TrimShine=.4f,Thread=C(.75,.65,.5),Glow=C(.22,.12,.04),Vents=Vent.Square,Climate=Air.Knobs,Wheel=Spokes.Four,Lever=Grip.Tee,Seats=Chair.Wide,Sign=8,More=Extra.Handle,DashHigh=1.05f,
                    Screen=new Vector3(.040f,.846f,.634f),ScreenWide=.122f,ScreenHigh=.098f,ScreenLean=10,Page=ScreenDesign.Work,Engine=Note(1.60,.70,1.10,1.0,.90,.7,.6,330,415,90,.70),Chimes=Ring(.67,Timbre.Bell,8)};
                // Carbon and suede, no more than is needed.
                case "Sport":return new CarStyle{Seat=Grey(.018),Middle=C(.36,.05,.012),Dash=Grey(.014),Lining=Grey(.022),Trim=Grey(.03),TrimShine=.9f,Thread=C(.8,.10,.02),Glow=C(.45,.03,.01),Vents=Vent.Tall,Climate=Air.Toggles,Wheel=Spokes.Three,Lever=Grip.Stub,Seats=Chair.Bucket,Sign=9,Top=true,Cups=false,Rest=false,More=Extra.Clocks,DashHigh=.72f,
                    Screen=new Vector3(.010f,.815f,.634f),ScreenWide=.078f,ScreenHigh=.118f,ScreenLean=20,Page=ScreenDesign.Race,Engine=Note(.66,1.90,1.35,.9,0,2.0,1.4,430,540,410,.80),Chimes=Ring(1.5,Timbre.Beep,9)};
                // Cream and light oak, quiet colours of the north.
                case "Wagon":return new CarStyle{Seat=C(.36,.33,.28),Middle=C(.20,.22,.20),Dash=C(.07,.085,.08),Lining=C(.52,.52,.50),Trim=C(.42,.30,.18),Wood=true,TrimShine=.3f,Thread=C(.20,.35,.30),Glow=C(.06,.16,.13),Vents=Vent.Tall,Climate=Air.Knobs,Wheel=Spokes.Three,Lever=Grip.Leather,Sign=10,DashHigh=.94f,
                    Screen=new Vector3(.030f,.812f,.632f),ScreenWide=.088f,ScreenHigh=.112f,ScreenLean=14,Page=ScreenDesign.North,Engine=Note(1.08,.70,.95,.5,.60,.8,.2,400,500,128,.50),Chimes=Ring(.94,Timbre.Wood,10)};
                // Hard wearing, with the meter on the dashboard.
                case "Taxi":return new CarStyle{Seat=C(.055,.055,.06),Middle=C(.075,.075,.085),Dash=C(.06,.058,.055),Lining=C(.45,.43,.38),Trim=C(.12,.11,.10),TrimShine=.35f,Thread=Grey(.2),Glow=C(.05,.16,.08),Rich=false,Vents=Vent.Square,Climate=Air.Buttons,Wheel=Spokes.Two,Lever=Grip.Leather,Seats=Chair.Flat,Sign=11,More=Extra.Meter,
                    Screen=new Vector3(.030f,.862f,.640f),ScreenWide=.112f,ScreenHigh=.070f,Page=ScreenDesign.Cab,Engine=Note(.86,.90,.85,1.2,.15,.8,.9,415,493,208,.45),Chimes=Ring(1.19,Timbre.Bell,11)};
                // A place to work: trays, big knobs, washable seats.
                case "Van":return new CarStyle{Seat=C(.045,.05,.06),Middle=C(.10,.105,.11),Dash=C(.085,.088,.095),Lining=C(.38,.38,.38),Trim=C(.13,.135,.145),TrimShine=.25f,Thread=C(.1,.25,.5),Glow=C(.04,.09,.16),Rich=false,Vents=Vent.Square,Climate=Air.Knobs,Wheel=Spokes.Two,Lever=Grip.Ball,Seats=Chair.Flat,Sign=12,Rest=false,More=Extra.Tray,DashHigh=.9f,
                    Screen=new Vector3(.030f,.858f,.642f),ScreenWide=.108f,ScreenHigh=.062f,Page=ScreenDesign.Round,Engine=Note(1.02,.60,1.00,1.0,1.0,.6,1.5,360,450,162,.80),Chimes=Ring(.79,Timbre.Buzzer,12)};
                default:return First;
            }
        }
        // Colours of the inside, for a group of the cabin. The pictures of leather reflect a third of the light.
        public void Dress(CarModel.Part part)
        {
            if(Original||part==null)return;
            foreach(var g in part.Groups)
            {
                void Set(Vector3 c,float share=1/3f){g.R=c.x*share;g.G=c.y*share;g.B=c.z*share;}
                switch(g.Name)
                {
                    case CarCabin.Leather:Set(Seat);break;case CarCabin.Pleats:Set(Middle);break;case CarCabin.Soft:Set(Dash);break;case CarCabin.Lining:Set(Lining);break;
                    case CarCabin.Thread:Set(Thread,1);break;case CarCabin.Glow:Set(Glow,1);break;
                    case CarCabin.Wood:Set(Trim,Wood?1/3f:1);g.Metallic=TrimMetal;g.Smoothness=TrimShine;break;
                }
            }
        }
    }
    // The pages of the middle screens, each drawn in its own way by RefinedSkinPreviewScreens.
    public enum ScreenDesign { First,Cards,Bubbles,Tiny,Wide,Family,Tower,Trail,Work,Race,North,Cab,Round }
}
