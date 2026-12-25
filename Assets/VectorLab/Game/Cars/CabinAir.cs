using System;

namespace VectorLab.Research
{
    // The air in the car and the mist that it leaves on the inside of the windows.
    // Breath and wet clothes give off water, fresh air carries it away, and it settles
    // on glass that is colder than the dew point. The defroster blows warm, dried air
    // up the windscreen and heats the rear window. Water, heat and air are counted in
    // real units, but the sizes are estimates and no car was measured.
    public sealed class CabinAir
    {
        public const int Across=12,Up=6,Panes=8;
        // Mist on glass that can be seen as fully white, g/m2, and the most that stays without running down.
        public const double White=2.2,Most=6;
        private const double Volume=2.7,Transfer=.0035,Breath=.020,Clothes=.022,LeakStanding=9/3600.0,LeakMoving=1.4/3600.0,Fan=260/3600.0;
        // Water in the air of the cabin, g/m3, and its temperature.
        public double Vapour { get; private set; }
        public double Warmth { get; private set; }
        // g/m2 on the windscreen, row after row from the bottom, and on every other window.
        private readonly double[] front=new double[Across*Up],pane=new double[Panes];
        private double heat,rear;
        public CabinAir(){Reset(12,.6);}

        // Water that air of this temperature can hold, g/m3 (Magnus).
        public static double Holds(double celsius)=>216.7*6.112*Math.Exp(17.62*celsius/(243.12+celsius))/(celsius+273.15);
        // Outside: cooler at night and in the rain.
        public static double Outside(double sunHeight,double rain)=>9+9*Unit((sunHeight+8)/50)-3*Unit(rain);
        public static double Damp(double rain,double cover)=>.55+.15*Unit(cover)+.25*Unit(rain);

        public void Reset(double outside,double damp){Array.Clear(front,0,front.Length);Array.Clear(pane,0,pane.Length);Vapour=Holds(outside)*damp;Warmth=Math.Max(outside,16);heat=rear=0;}
        // As it is after a while with the defroster off.
        public void Settle(double seconds,double outside,double damp,double rain,double speed,bool defrost){for(double t=0;t<seconds;t+=.25)Step(.25,outside,damp,rain,speed,defrost);}
        public void Step(double dt,double outside,double damp,double rain,double speed,bool defrost,double open=0)
        {
            while(dt>.25){Step(.25,outside,damp,rain,speed,defrost,open);dt-=.25;}if(!(dt>0))return;
            Step(dt,outside,damp,rain,speed,heat+((defrost?1:0)-heat)*(1-Math.Exp(-dt/7)),rear+((defrost?1:0)-rear)*(1-Math.Exp(-dt/25)),open);
        }
        // With the blower at the windscreen and the wires behind working so well, 0 to 1, and the windows so far open.
        public void Step(double dt,double outside,double damp,double rain,double speed,double blows,double wires,double open)
        {
            while(dt>.25){Step(.25,outside,damp,rain,speed,blows,wires,open);dt-=.25;}if(!(dt>0))return;
            heat=Unit(blows);rear=Unit(wires);
            speed=Math.Abs(speed);double fresh=LeakStanding+LeakMoving*speed+Fan*heat+Unit(open)*(.05+.02*speed),gives=Breath+Clothes*Unit(rain*2);
            Warmth+=((outside+(21-outside)*(.7+.3*heat))-Warmth)*(1-Math.Exp(-dt/90));
            // Wind and rain cool the glass towards the air outside.
            double cools=.72+.12*Unit(speed/25)+.08*Unit(rain),glass=Warmth+(outside-Warmth)*cools,taken=0;
            const double cell=1.0/(Across*Up);
            for(int y=0;y<Up;y++)for(int x=0;x<Across;x++)
            {
                // Two jets from the dashboard fan out as they climb.
                double high=(y+.5)/Up,at=(x+.5)/Across,wide=.13+.16*high,l=(at-.27)/wide,r=(at-.73)/wide,jet=heat*(1-.62*high)*(.35+.65*Math.Max(Math.Exp(-l*l),Math.Exp(-r*r)));
                double warm=glass+(38-glass)*jet*.6,air=Vapour*(1-.65*jet)+Holds(outside)*damp*.65*jet;
                taken+=Settle(ref front[y*Across+x],air-Holds(warm),Transfer*(1+5*jet),dt)*cell*.95;
            }
            for(int i=0;i<Panes;i++)
            {
                double jet=Blown[i]?.45*heat:0,air=Vapour*(1-.65*jet)+Holds(outside)*damp*.65*jet;
                taken+=Settle(ref pane[i],air-Holds(glass+(38-glass)*jet*.6+(i==Heated?14*rear:0)),Transfer*(i==Heated?1:.8)*(1+5*jet),dt)*(i==Heated?.6:.35);
            }
            Vapour=Math.Max(0,Vapour+(gives*dt-taken)/Volume);Vapour+=(Holds(outside)*damp-Vapour)*(1-Math.Exp(-fresh/Volume*dt));
        }
        // Number of the rear window, -1 for none.
        public int Heated=-1;
        // The front side windows, which get some of the blower's air so that the mirrors can be seen.
        public readonly bool[] Blown=new bool[Panes];
        private static double Settle(ref double film,double excess,double transfer,double dt)
        {double was=film;film=Math.Max(0,Math.Min(Most,film+excess*transfer*dt));return film-was;}
        private static double Unit(double x)=>x>0?Math.Min(1,x):0;

        // ---- for the picture ----

        public static float Seen(double film)=>(float)(1-Math.Exp(-film/White*1.6));
        public float Rear=>(float)rear;
        public float Pane(int i)=>Seen(pane[i]);
        public float Front(int x,int y)=>Seen(front[y*Across+x]);
        // In sixes of four, as shaders take them.
        public void Copy(float[] to){for(int i=0;i<front.Length;i++)to[i]=Seen(front[i]);}
        // Share of the windscreen that can be looked through.
        public float Clear{get{int n=0;foreach(double m in front)if(Seen(m)<.25f)n++;return n/(float)front.Length;}}
        public float Mean{get{float sum=0;foreach(double m in front)sum+=Seen(m);return sum/front.Length;}}
    }
}
