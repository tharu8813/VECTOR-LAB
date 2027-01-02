using System;

namespace VectorLab.Research
{
    // Steps, a car door and a fall, computed once from a fixed seed.
    public static class FootSound
    {
        public const int Rate=48000,Steps=4,StepVariants=8;
        public enum Kind { Hard, Soft, Door, Fall, Click, Bell, Paid, Tin, Hiss, Wrench }
        public enum Surface { Asphalt, Tile, Wood, Grass, Metal }
        public enum Gait { Walk, Run, Land, Scuff }

        // Physically layered footstep synthesis: heel strike -> sole roll -> toe-off, surface resonance,
        // left/right asymmetry, wet-ground splash droplets, cloth swish on runs, and optional hall reflection.
        public static float[] CreateStep(Surface surface,Gait gait,int variant,bool leftFoot,float wetness=0f,bool resonant=false)
        {
            bool run=gait==Gait.Run,land=gait==Gait.Land,scuff=gait==Gait.Scuff;
            double length=(land?.42:run?.26:scuff?.24:.28)+(resonant?.20:0);
            var data=new float[(int)(Rate*length)];
            uint seed=0x7a2c91u+(uint)surface*13007u+(uint)gait*4099u+(uint)variant*104729u+(leftFoot?17u:997u);
            double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
            void Thud(double at,double hertz,double fade,double gain,double drop=.75)
            {
                double phase=0;int start=Math.Max(0,(int)(at*Rate));
                for(int i=start;i<data.Length;i++)
                {
                    double t=i/(double)Rate-at;if(t>.28)break;
                    phase+=2*Math.PI*hertz*(1+drop*Math.Exp(-65*t))/Rate;
                    data[i]+=(float)(gain*Math.Sin(phase)*Math.Exp(-fade*t)*Math.Min(1,t*1400));
                }
            }
            void Rub(double at,double low,double high,double rise,double fade,double gain)
            {
                double a=0,b=0,ka=1-Math.Exp(-2*Math.PI*Math.Min(high,Rate*.42)/Rate),kb=1-Math.Exp(-2*Math.PI*Math.Min(low,Rate*.40)/Rate);
                int start=Math.Max(0,(int)(at*Rate));
                for(int i=start;i<data.Length;i++)
                {
                    double t=i/(double)Rate-at;if(t>.34)break;
                    a+=(Next()-a)*ka;b+=(a-b)*kb;
                    data[i]+=(float)(gain*(a-b)*Math.Min(1,t/Math.Max(1e-4,rise))*Math.Exp(-fade*t));
                }
            }
            void Grit(double at,double span,int grains,double low,double high,double gain)
            {
                for(int g=0;g<grains;g++)
                {
                    double gt=at+Math.Abs(Next())*span;
                    double gp=.75+.5*Math.Abs(Next());
                    Rub(gt,low*gp,high*gp,.0006,180+140*Math.Abs(Next()),gain*(.45+.55*Math.Abs(Next())));
                }
            }
            void Mode(double at,double hertz,double fade,double gain)
            {
                int start=Math.Max(0,(int)(at*Rate));
                for(int i=start;i<data.Length;i++)
                {
                    double t=i/(double)Rate-at;if(t>.24)break;
                    data[i]+=(float)(gain*Math.Sin(2*Math.PI*hertz*t)*Math.Exp(-fade*t)*Math.Min(1,t*2400));
                }
            }
            double asym=leftFoot?.965:1.035;
            double v=asym*(1+.065*Next());
            double energy=land?1.35:run?1.18:scuff?.72:1.0;
            double rollAt=run?.024+.005*Math.Abs(Next()):.046+.010*Math.Abs(Next());
            double toeAt=run?.062+.008*Math.Abs(Next()):.096+.014*Math.Abs(Next());

            if(scuff)
            {
                Rub(0,650*v,4200*v,.008,28,.55*energy);
                Grit(.004,.07,5,1400,5600,.22*energy);
                Thud(0,105*v,58,.14*energy);
            }
            else
            {
                // Heel / forefoot primary impact + surface body + sole roll + toe-off.
                switch(surface)
                {
                    case Surface.Asphalt:
                        Thud(0,118*v*(run?1.08:1),run?58:48,.34*energy);
                        Rub(0,480,3600*v,.0012,run?92:78,.68*energy);
                        Grit(.002,run?.032:.052,run?7:5,1600,6200,.24*energy);
                        Rub(rollAt,700,4400*v,.010,run?72:52,.28*energy);
                        Rub(toeAt,1200,5800*v,.006,run?95:75,.16*energy);
                        break;
                    case Surface.Tile:
                        Thud(0,152*v,64,.30*energy,.9);
                        Mode(0,920*v,85,.14*energy);
                        Mode(.001,2180*v,110,.09*energy);
                        Rub(0,950,5800*v,.0007,130,.62*energy);
                        Rub(rollAt*.85,1100,6200*v,.008,75,.22*energy);
                        Rub(toeAt*.9,1600,7200*v,.004,115,.14*energy);
                        break;
                    case Surface.Wood:
                        Thud(0,92*v,34,.42*energy,.6);
                        Mode(0,196*v,36,.20*energy);
                        Mode(.002,348*v,48,.11*energy);
                        Rub(0,320,2400*v,.0025,65,.48*energy);
                        Rub(rollAt,520,3100*v,.012,48,.22*energy);
                        Rub(toeAt,800,3800*v,.008,68,.12*energy);
                        break;
                    case Surface.Grass:
                        Thud(0,74*v,42,.30*energy,.5);
                        Rub(0,220,1450*v,.012,30,.58*energy);
                        Rub(.014,1900,6800*v,.022,28,.34*energy);
                        Grit(.010,.065,6,2200,7400,.18*energy);
                        Rub(rollAt,1400,5600*v,.018,34,.22*energy);
                        break;
                    case Surface.Metal:
                        Thud(0,148*v,54,.30*energy,.7);
                        Mode(0,385*v,38,.16*energy);
                        Mode(.001,940*v,52,.11*energy);
                        Mode(.002,1820*v,74,.07*energy);
                        Rub(0,700,4800*v,.001,105,.52*energy);
                        Rub(rollAt*.85,800,5200*v,.009,70,.20*energy);
                        break;
                }
                if(land)
                {
                    // Second foot settles slightly after the first on landing.
                    double second=.019+.007*Math.Abs(Next());
                    Thud(second,surface==Surface.Grass?66*v:96*v,38,.36);
                    Rub(second,320,2800*v,.004,45,.45);
                }
                if(run||land)
                {
                    // Subtle athletic jacket / trouser fabric swish.
                    Rub(run?.018:.010,550,2300,.028,24,run?.14:.18);
                }
            }

            // Wet surface splash & droplet scatter when outdoors in rain/wetness.
            if(wetness>.12f&&!scuff)
            {
                double w=Math.Min(1,(wetness-.12)/.88)*(run?1.15:land?1.3:.85);
                Rub(.003,1400,7800,.005,run?38:28,.48*w);
                Grit(.008,run?.055:.085,run?9:6,2400,9200,.26*w);
                Rub(toeAt*.85,1800,8400,.006,42,.24*w);
            }

            // Subtle early room/hall reflection for subway stations, tunnels, and large indoor halls.
            if(resonant)
            {
                int[] taps={(int)(.017*Rate),(int)(.029*Rate),(int)(.047*Rate),(int)(.071*Rate)};
                double[] gains={.24,.18,.12,.07};
                var wet=new float[data.Length];
                double lp=0;
                for(int i=0;i<data.Length;i++)
                {
                    double echo=0;
                    for(int k=0;k<taps.Length;k++)if(i>=taps[k])echo+=data[i-taps[k]]*gains[k];
                    lp+=(echo-lp)*.28;
                    wet[i]=data[i]+(float)lp;
                }
                Array.Copy(wet,data,data.Length);
            }

            float peak=0;for(int i=0;i<data.Length;i++){data[i]=(float)Math.Tanh(data[i]*1.15);peak=Math.Max(peak,Math.Abs(data[i]));}
            if(peak>.92f){float scale=.92f/peak;for(int i=0;i<data.Length;i++)data[i]*=scale;}
            int fadeOut=Math.Min(320,data.Length/4);
            for(int i=0;i<fadeOut;i++)data[data.Length-1-i]*=i/(float)fadeOut;
            return data;
        }

        // Subtle rhythmic running/jogging exhale breath for player sprinting and park runners.
        public static float[] CreateBreath(int variant,bool heavy=false)
        {
            double length=heavy?.34:.26;
            var data=new float[(int)(Rate*length)];
            uint seed=0x91e4b3u+(uint)variant*7393u+(heavy?551u:19u);
            double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
            double low1=0,band1=0,low2=0,band2=0;
            double f1=2*Math.Sin(Math.PI*(heavy?740:880)/Rate),f2=2*Math.Sin(Math.PI*(heavy?1680:1950)/Rate);
            for(int i=0;i<data.Length;i++)
            {
                double u=i/(double)data.Length;
                double env=Math.Pow(Math.Sin(Math.PI*u),1.35)*(1-.3*u);
                double n=Next();
                low1+=f1*band1;band1+=f1*(n-low1-.55*band1);
                low2+=f2*band2;band2+=f2*(n-low2-.65*band2);
                data[i]=(float)((band1*.62+band2*.38)*env*(heavy?.58:.42));
            }
            return data;
        }
        public static float[] Create(Kind kind,int variant)
        {
            double length=kind==Kind.Door?.38:kind==Kind.Fall?.5:kind==Kind.Click?.09:kind==Kind.Bell?1.6:kind==Kind.Paid?.42:kind==Kind.Tin?.45:kind==Kind.Hiss?.5:kind==Kind.Wrench?.62:.2;var data=new float[(int)(Rate*length)];uint seed=0x51f3a7u+(uint)kind*7919u+(uint)variant*104729u;
            double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
            void Thud(double at,double hertz,double fade,double gain)
            {
                double phase=0;for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;phase+=2*Math.PI*hertz*(1+.8*Math.Exp(-60*t))/Rate;data[i]+=(float)(gain*Math.Sin(phase)*Math.Exp(-fade*t)*Math.Min(1,t*900));}
            }
            // Noise between two pitches that swells and fades.
            void Rub(double at,double low,double high,double rise,double fade,double gain)
            {
                double a=0,b=0,ka=1-Math.Exp(-2*Math.PI*high/Rate),kb=1-Math.Exp(-2*Math.PI*low/Rate);
                for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;a+=(Next()-a)*ka;b+=(a-b)*kb;data[i]+=(float)(gain*(a-b)*Math.Min(1,t/rise)*Math.Exp(-fade*t));}
            }
            // A tone that rings on.
            void Ring(double at,double hertz,double fade,double gain)
            {for(int i=(int)(at*Rate);i<data.Length;i++){double t=i/(double)Rate-at;data[i]+=(float)(gain*Math.Sin(2*Math.PI*hertz*t)*Math.Exp(-fade*t)*Math.Min(1,t*2500));}}
            double v=1+.09*Next();
            switch(kind)
            {
                // Heel, then the sole rolling down.
                case Kind.Hard:Thud(0,118*v,52,.30);Rub(0,500,3400*v,.001,95,.75);Rub(.045+.008*Next(),900,5200,.012,55,.20);break;
                case Kind.Soft:Thud(0,82*v,48,.26);Rub(0,300,1500*v,.012,34,.55);Rub(.03,1800,6500,.03,32,.22);break;
                case Kind.Door:Thud(0,74,20,.52);Thud(.004,163,34,.24);Rub(0,250,2600,.001,45,.62);Rub(.055,1400,5200,.001,120,.5);break;
                // A lever that snaps over.
                case Kind.Click:Thud(0,420*v,130,.35);Rub(0,1800,7500,.0004,170,.8);Thud(.022,290*v,120,.3);Rub(.022,1500,6000,.0004,190,.6);break;
                // Small brass bell over a door, struck a few times as it swings.
                case Kind.Bell:foreach(var (at,g) in new[]{(0.0,.5),(.13,.34),(.29,.22),(.47,.12)}){Ring(at,2210*v,4.6,.30*g);Ring(at,5320*v,7,.22*g);Ring(at,8890*v,11,.12*g);Rub(at,4000,14000,.0004,160,.35*g);}break;
                // The reader of cards.
                case Kind.Paid:for(int i=0;i<(int)(.30*Rate);i++){double t=i/(double)Rate;if(t>.11&&t<.17)continue;double h=t<.14?1975:2637,e=t<.14?t:t-.17;data[i]+=(float)(.34*Math.Tanh(1.6*Math.Sin(2*Math.PI*h*t))*Math.Min(1,e*600)*Math.Min(1,Math.Max(0,(t<.14?.11:.30)-t)*300));}break;
                // A tin that falls and rolls.
                case Kind.Tin:Thud(0,132,30,.42);foreach(var (at,g) in new[]{(0.0,1.0),(.075,.5),(.13,.3),(.165,.18)}){Ring(at,1480*v,46,.20*g);Ring(at,3370*v,58,.17*g);Rub(at,900,7000,.0006,70,.7*g);}break;
                case Kind.Hiss:Rub(0,1500,9000,.0005,240,1.1);Rub(.012,3500,15000,.004,13,.55);Ring(.0,2900*v,90,.2);break;
                // An air wrench: blows at even distances under a rush of air.
                case Kind.Wrench:Rub(0,1200,9000,.03,2.2,.30);for(int k=0;k<17;k++){double at=.02+k*.031;Thud(at,190*v,95,.22);Rub(at,1500,8000,.0004,210,.62);Ring(at,2650*v,120,.10);}break;
                default:Thud(0,64,15,.7);Rub(0,150,1100,.004,16,.9);Thud(.16,88,24,.35);Rub(.16,300,2600,.01,14,.45);break;
            }
            for(int i=0;i<200;i++)data[data.Length-1-i]*=i/200f;
            return data;
        }
        // The horn of another car, one second that joins end to end.
        public static float[] Horn()
        {
            var data=new float[Rate];for(int i=0;i<data.Length;i++)
            {
                double t=i/(double)Rate,s=0;for(int k=1;k<=7;k++)s+=(Math.Sin(2*Math.PI*415*k*t)+.92*Math.Sin(2*Math.PI*518*k*t+.7*k))*(k==1?.55:k==2?.62:k==3?.5:.42/(k-2));
                data[i]=(float)(.52*Math.Tanh(1.25*s));
            }
            return data;
        }
        // The motor of a petrol pump with the rush in the hose; two seconds that join end to end.
        public static float[] Pump()
        {
            var data=new float[Rate*2];uint seed=77;double a=0,b=0;double Next(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
            var rush=new double[data.Length+4800];for(int i=0;i<rush.Length;i++){a+=(Next()-a)*.16;b+=(a-b)*.03;rush[i]=a-b;}
            for(int i=0;i<data.Length;i++)
            {
                double t=i/(double)Rate,mix=i<4800?i/4800.0:1,noise=rush[i]*Math.Sqrt(mix)+(i<4800?rush[data.Length+i]*Math.Sqrt(1-mix):0);
                data[i]=(float)(.10*Math.Sin(2*Math.PI*59.5*t)+.13*Math.Sin(2*Math.PI*119*t+.6)+.05*Math.Sin(2*Math.PI*238*t)*(1+.4*Math.Sin(2*Math.PI*5*t))+.03*Math.Sin(2*Math.PI*357*t)+.42*noise);
            }
            return data;
        }
    }
}
