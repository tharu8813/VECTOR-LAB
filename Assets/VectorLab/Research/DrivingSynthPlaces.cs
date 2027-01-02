using System;

namespace VectorLab.Research
{
    // Where the sounds of DrivingSynth come from and how they get to the ears: the engine in
    // front, the pipe at the back, every tyre at its wheel, other cars, single blows,
    // houses beside the road and tunnels that send it all back, and open windows.
    public sealed partial class DrivingSynth
    {
        // Metres from the middle of the car: to the right and ahead.
        public readonly struct Place
        {
            public readonly double Right,Ahead;
            public Place(double right,double ahead){Right=right;Ahead=ahead;}
        }
        public const double Sound=343;
        public static readonly Place Engine=new Place(0,1.45),Pipe=new Place(.45,-2.2),Dash=new Place(0,.75),Lever=new Place(.05,.15);
        public static Place Wheel(int i)=>new Place((i&1)==0?-.78:.78,i<2?1.35:-1.35);
        // A struck wheel is placed farther out than it is: from the seat the near front wheel is almost straight ahead
        // and would tell nothing about its side. Chosen for the player, not measured.
        public static Place Blow(int i)=>new Place((i&1)==0?-1.7:1.5,i<2?.9:-1.1);
        // Seconds between the ears for a sound straight from the side.
        public const double EarDelay=.00066;

        // One sound on its way to two ears: the far one gets it later, softer and above all
        // duller, for the head is in the way. Behind the head everything is a little duller.
        private sealed class Ears
        {
            private readonly double[] kept=new double[256];private int at;
            private double lowL,lowR,gl,gr,hl,hr,dl,dr;
            private double toGl,toGr,toHl,toHr,toDl,toDr;private bool set;
            public void Aim(double side,double behind,double gain,double delay)
            {
                double dim=1-.32*behind;
                double panL=Math.Sqrt(Math.Max(.04,.5*(1-side*.86)))*1.41421356,panR=Math.Sqrt(Math.Max(.04,.5*(1+side*.86)))*1.41421356;
                toGl=gain*(.22+.78*panL);toGr=gain*(.22+.78*panR);
                toHl=gain*dim*(side>0?panL*.78:panL);toHr=gain*dim*(side<0?panR*.78:panR);
                toDl=side>0?delay*side:0;toDr=side<0?-delay*side:0;
                if(!set){set=true;gl=toGl;gr=toGr;hl=toHl;hr=toHr;dl=toDl;dr=toDr;}
            }
            public void Clear(){set=false;lowL=lowR=0;Array.Clear(kept,0,kept.Length);}
            private double Back(double d){int n=(int)d;double f=d-n,a=kept[(at-n)&255];return a+(kept[(at-n-1)&255]-a)*f;}
            // Moves over about four milliseconds.
            public double Ease=.005,Split=.13;
            public void Add(double x,ref double left,ref double right)
            {
                at=(at+1)&255;kept[at]=x;
                if((at&7)==0){gl+=(toGl-gl)*Ease;gr+=(toGr-gr)*Ease;hl+=(toHl-hl)*Ease;hr+=(toHr-hr)*Ease;dl+=(toDl-dl)*Ease;dr+=(toDr-dr)*Ease;}
                // Only the farther ear has to wait.
                double a=x,b=x;if(dl>.01)a=Back(dl);else if(dr>.01)b=Back(dr);
                double split=Split,l=lowL,r=lowR;l+=(a-l)*split;r+=(b-r)*split;lowL=l;lowR=r;left+=l*gl+(a-l)*hl;right+=r*gr+(b-r)*hr;
            }
        }
        private readonly Ears front=new Ears(),rear=new Ears(),echoFromLeft=new Ears(),echoFromRight=new Ears();
        private readonly Ears[] wheelEars={new Ears(),new Ears(),new Ears(),new Ears()};
        private double radioDoor;
        private double headX,headY,headZ,look;private bool headSet;
        private void Prepare()
        {
            roofDelay=Math.Min(8000,(int)(rate*10.5/Sound));
            tailFade=Math.Exp(-3.2/rate);
            double split=1-Math.Exp(-2*Math.PI*1100/rate),ease=1-Math.Exp(-8/(.004*rate));
            void Fit(Ears e){e.Split=split;e.Ease=ease;}
            Fit(front);Fit(rear);Fit(echoFromLeft);Fit(echoFromRight);foreach(var e in wheelEars)Fit(e);
            for(int i=0;i<passing.Length;i++){passing[i]=new Passing();Fit(passing[i].Ears);}
            for(int i=0;i<hits.Length;i++){hits[i]=new Hit();Fit(hits[i].Ears);}
            double[] seconds={.0229,.0311,.0407,.0531};
            for(int i=0;i<4;i++){hall[i]=new Line();hallLength[i]=Math.Min(8000,(int)(seconds[i]*rate));hallKeep[i]=Math.Pow(10,-3*(hallLength[i]/rate)/TunnelSeconds);}
            radioDoor=1-Math.Exp(-2*Math.PI*420/rate);
            wheelQuick=1-Math.Exp(-1/(.03*rate));skinTune=2*Math.PI/rate;swell=.0006*48000/rate;hallCut=1-Math.Exp(-2*Math.PI*2600/rate);wallCut=1-Math.Exp(-2*Math.PI*3200/rate);
        }
        private static double Far(double x,double most)=>double.IsNaN(x)?0:Math.Max(-most,Math.Min(most,x));
        private static void Bound(ref State s)
        {
            s.Radio=Unit(s.Radio);s.OpenLeft=Unit(s.OpenLeft);s.OpenRight=Unit(s.OpenRight);s.Tunnel=Unit(s.Tunnel);
            s.HeadRight=Far(s.HeadRight,500);s.HeadUp=Far(s.HeadUp,500);s.HeadAhead=Far(s.HeadAhead,500);s.Look=double.IsNaN(s.Look)||double.IsInfinity(s.Look)?0:Math.IEEERemainder(s.Look,2*Math.PI);
            s.WallLeft=s.WallLeft>0?Range(s.WallLeft,.5,60):0;s.WallRight=s.WallRight>0?Range(s.WallRight,.5,60):0;
            for(int i=0;i<4;i++){s.SlideAt[i]=Unit(s.SlideAt[i]);s.ContactAt[i]=Unit(s.ContactAt[i]);}
            Bound(ref s.NearA);Bound(ref s.NearB);Bound(ref s.NearC);
        }
        private static void Bound(ref Passer p){p.Right=Far(p.Right,500);p.Ahead=Far(p.Ahead,500);p.Speed=Range(Math.Abs(p.Speed),0,100);p.Closing=Far(p.Closing,120);}

        // ---- Directions, about a thousand times a second ----

        private readonly double[] slides=new double[4],slideTo=new double[4],touches=new double[4],touchTo=new double[4];
        private double openL,openR,wallL,wallR,wallAtL=8,wallAtR=8,tunnel;
        // Distance and direction from the listener to a place at the car.
        private double Hear(double right,double ahead,out double side,out double behind)
        {
            double r=right-headX,a=ahead-headZ,c=Math.Cos(look),s=Math.Sin(look),x=r*c-a*s,z=r*s+a*c,flat=Math.Sqrt(x*x+z*z),d=Math.Sqrt(flat*flat+headY*headY);
            // Close above or below a source the direction means little.
            double sure=d/(d+.35);side=d<1e-6?0:x/d*sure;behind=d<1e-6?0:Math.Max(0,-z/d)*sure;return d;
        }
        // How much nearer or farther a part of the car is than for a listener in its middle.
        private double Closer(in Place p,double d)=>(Math.Sqrt(p.Right*p.Right+p.Ahead*p.Ahead)+.6)/(d+.6);
        private void Aim(in State to,bool mono,bool first)
        {
            double delay=mono?0:EarDelay*rate;rollPace=Math.Pow(Math.Min(1.3,speed/45),1.05);
            if(!headSet||level<1e-4){headSet=true;headX=to.HeadRight;headY=to.HeadUp;headZ=to.HeadAhead;look=to.Look;}
            else if(!first)
            {
                const double k=.12;headX+=(to.HeadRight-headX)*k;headY+=(to.HeadUp-headY)*k;headZ+=(to.HeadAhead-headZ)*k;look+=Math.IEEERemainder(to.Look-look,2*Math.PI)*k;
                openL+=(to.OpenLeft-openL)*.006;openR+=(to.OpenRight-openR)*.006;
                // A wall that begins or ends fades; its distance glides, so that nothing whistles.
                wallL+=((to.WallLeft>0?1:0)-wallL)*.006;wallR+=((to.WallRight>0?1:0)-wallR)*.006;
                if(to.WallLeft>0)wallAtL+=(to.WallLeft-wallAtL)*(wallL<.05?1:.003);if(to.WallRight>0)wallAtR+=(to.WallRight-wallAtR)*(wallR<.05?1:.003);
            }
            for(int i=0;i<4;i++){slideTo[i]=to.Wheels?to.SlideAt[i]:to.Slide;touchTo[i]=to.Wheels?to.ContactAt[i]:to.Contact;}
            // The balance between the parts changes with the place of the listener, the sum of them does not.
            double dF=Hear(Engine.Right,Engine.Ahead,out double sF,out double bF),dR=Hear(Pipe.Right,Pipe.Ahead,out double sR,out double bR);
            double gF=Closer(Engine,dF),gR=Closer(Pipe,dR),sum=gF+gR;
            for(int i=0;i<4;i++){var w=Wheel(i);double d=Hear(w.Right,w.Ahead,out wheelSide[i],out wheelBehind[i]);wheelGain[i]=Closer(w,d);sum+=wheelGain[i];}
            double even=6/sum;front.Aim(sF,bF,gF*even,delay);rear.Aim(sR,bR,gR*even,delay);
            for(int i=0;i<4;i++)wheelEars[i].Aim(wheelSide[i],wheelBehind[i],wheelGain[i]*even,delay);
            Hear(headX-2*wallAtL,headZ,out double sL,out double bL);Hear(headX+2*wallAtR,headZ,out double sW,out double bW);echoFromLeft.Aim(sL,bL,1,delay);echoFromRight.Aim(sW,bW,1,delay);
            Aim(passing[0],to.NearA,delay);Aim(passing[1],to.NearB,delay);Aim(passing[2],to.NearC,delay);
            foreach(var h in hits)
            {
                if(h.Pcm==null)continue;double t=h.At/h.Pcm.Length,x=h.From.Right+(h.To.Right-h.From.Right)*t,z=h.From.Ahead+(h.To.Ahead-h.From.Ahead)*t;
                var p=new Place(x,z);double d=Hear(x,z,out double side,out double behind);h.Ears.Aim(side,behind,Range(Closer(p,d)*even,.5,1.4),delay);
            }
        }
        private readonly double[] wheelSide=new double[4],wheelBehind=new double[4],wheelGain=new double[4];

        // ---- Tyres ----

        private readonly double[] roll1=new double[4],roll2=new double[4],hiss=new double[4],wetA=new double[4],wetB=new double[4],skid=new double[4];
        private readonly Filter[] treads=new Filter[4],skins=new Filter[4],squeals=new Filter[4];
        private static readonly double[] Pitch={1,1.137,.843,1.046},Tread={850,1020,790,940};
        private double Tyres(double near,double rollCut,double skidF,double box,double stone1,double stone2,double stone3,double white,double other,ref double left,ref double right)
        {
            double pace=rollPace,onRoad=Math.Max(0,1-dirt-grass),any=0,all=0,quick=wheelQuick;
            for(int i=0;i<4;i++){slides[i]+=(slideTo[i]-slides[i])*quick;touches[i]+=(touchTo[i]-touches[i])*quick;if(slides[i]<1e-6)slides[i]=0;any=Math.Max(any,slides[i]*touches[i]);}
            cavity.Step(white,box,.25);
            double a=0,b=0,c=0;bool soft=dirt+grass>.01;double kind=1.45*onRoad+2.2*dirt+1.6*grass;
            if(soft)
            {
                double chance=(22*speed+500*any)/rate*dirt;
                // A stone now and then, most of them small.
                double hit=.5+.5*other<chance?Math.Pow(.5+.5*white,4)*1.5:0;
                stoneA.Step(hit,stone1,.22);stoneB.Step(chatterTo>0?hit:0,stone2,.2);stoneC.Step(chatterTo<0?hit:0,stone3,.2);a=stoneA.Band*.55;b=stoneB.Band*1.5;c=stoneC.Band*1.5;
            }
            double f=skidF*(1+3.2*rough);
            for(int i=0;i<4;i++)
            {
                double n=Noise(),slide=slides[i],hum=touches[i]*pace*kind;
                roll1[i]+=(n-roll1[i])*rollCut;roll2[i]+=(roll1[i]-roll2[i])*rollCut;
                // Tread blocks beating on the road are loudest near a thousand hertz, whatever the speed.
                treads[i].Step(n,treadTune[i]>0?treadTune[i]:treadTune[i]=Tune(Tread[i]),.9);
                // Each is one of four that together are as loud as one was in either ear.
                double x=(roll2[i]*.625+cavity.Band*.03+onRoad*(1+.25*gust)*(treads[i].Band*.0425+n*.006))*hum;
                if(water>1e-4){wetA[i]+=(n-wetA[i])*.22;wetB[i]+=(wetA[i]-wetB[i])*.04;x+=(wetA[i]-wetB[i])*water*touches[i]*pace*(.21*onRoad+.06);}
                if(soft)
                {
                    double loose=touches[i]*Math.Min(1,speed/14)*(1+1.6*slide);
                    hiss[i]+=(n-hiss[i])*.30;x+=(a+((i&1)==0?b:c))*.5*loose+(n-hiss[i])*(.05*grass+.0225*dirt)*loose*(1+.5*wander)+roll1[i]*slide*Math.Min(1,speed/4)*(dirt+grass)*.20;
                }
                if(slide>1e-3&&onRoad>.02)
                {
                    // Rubber on asphalt sticks and slips at its own pitch, every wheel apart. Never one clean note:
                    // the pitch trembles, blocks let go in bursts, and much of it is torn noise.
                    double tone=f*Pitch[i]*(1+.05*((i&1)==0?wanderB:-wanderB))+190*slide;skid[i]+=tone/rate;if(skid[i]>=1)skid[i]-=1;
                    double grip=slide*touches[i]*Math.Min(1,speed/3.5)*onRoad*(1-.65*water)*(.85+.3*wander),torn=Math.Max(0,.75+((i&1)==0?.9:-.7)*bite);
                    double tune=skinTune*tone;skins[i].Step(n,tune,.14);squeals[i].Step(n,Math.Min(1.1,tune*1.85),.45);
                    // The rubber drags along and then jumps: a slanted wave, softened.
                    double p=skid[i],v=p<.78?p/.78:(1-p)/.22;v=2*v-1;v*=1.3-.3*v*v;
                    x+=1.4*grip*(v*torn*.100+skins[i].Band*.125+squeals[i].Band*.04+(roll1[i]-roll2[i])*.2);
                }
                x*=near;wheelEars[i].Add(x,ref left,ref right);all+=x;
            }
            return all;
        }
        private readonly double[] treadTune=new double[4];
        // Below two kilohertz a filter's setting is close to proportional to its pitch.
        private double rollPace,wheelQuick,skinTune;

        // ---- Other cars ----

        private sealed class Passing
        {
            public readonly Ears Ears=new Ears();public int Id;
            public double Gain,To,Speed,Pace,Rpm=900,Shift=1,Pitch=1,Cut=.5,Air,Phase,Low,Low2,Roll;public Filter Hum;
        }
        private readonly Passing[] passing=new Passing[3];
        private void Aim(Passing p,in Passer car,double delay)
        {
            // Somebody else takes this place only when the one before has died away.
            if(p.Id!=car.Id){p.To=0;if(p.Gain>.0004)return;p.Id=car.Id;p.Ears.Clear();p.Speed=car.Speed;p.Shift=1;p.Pitch=car.Pitch>0?car.Pitch:1;p.Gain=0;}
            if(car.Id==0){p.To=0;return;}
            double d=Hear(car.Right,car.Ahead,out double side,out double behind);
            // Clearly audible urban traffic presence, falling off naturally with distance.
            p.To=Math.Min(2.4,9.2/(d+1.1));p.Ears.Aim(side,behind,1,delay);
            p.Speed+=(car.Speed-p.Speed)*.02;p.Shift+=(1/(1-car.Closing/Sound)-p.Shift)*.05;
            p.Pitch=car.Pitch>0?car.Pitch:1;
            // The air takes the high part first.
            p.Cut=1-Math.Exp(-2*Math.PI*Math.Min(rate*.3,9500/(1+d/22))/rate);
            p.Pace=Math.Pow(Math.Min(1.3,p.Speed/45),1.05);double turns=p.Speed*118;for(int g=0;g<4&&turns>2500;g++)turns*=.68;p.Rpm+=(Math.Max(820,turns)-p.Rpm)*.004;
        }
        private double Traffic(ref double left,ref double right)
        {
            double all=0;
            for(int k=0;k<passing.Length;k++)
            {
                var p=passing[k];if(p.Id==0||p.To<=0&&p.Gain<1e-6){p.Gain=0;continue;}
                p.Gain+=(p.To-p.Gain)*(p.To==0?5:1)*swell;double n=Noise(),pace=p.Pace;
                p.Roll+=(n-p.Roll)*.045;p.Hum.Step(n,.118,.9);
                // Multi-harmonic engine firing note + exhaust warmth + tire pass-by swoosh.
                p.Phase+=p.Rpm*p.Pitch*p.Shift/30/rate;if(p.Phase>=1)p.Phase-=1;
                double w=p.Phase,pulse=(w<.22?w/.22:(1-w)/.78)-.5;
                double harm=Math.Sin(2*Math.PI*w)*.45+Math.Sin(4*Math.PI*w)*.30+pulse*.55;
                p.Low+=(harm*(1+.35*n)-p.Low)*.085;p.Low2+=(p.Low-p.Low2)*.04;
                double engine=(p.Low*.65+p.Low2*.55)*(.052+.068*Math.Min(1,p.Speed/11));
                double tyres=(p.Roll*.88+p.Hum.Band*.14+n*.022)*pace*(1.15+.65*water);
                double x=tyres+engine;
                p.Air+=(x*p.Gain-p.Air)*p.Cut;p.Ears.Add(p.Air,ref left,ref right);all+=p.Air;
            }
            return all;
        }
        private double swell;

        // ---- Single blows ----

        private sealed class Hit
        {
            public readonly Ears Ears=new Ears();public float[] Pcm;public double At,Step,Gain,Through;public Place From,To;public bool Within;
        }
        private struct Order{public float[] Pcm;public double Step,Gain,Through;public Place From,To;public bool Within;}
        private readonly Hit[] hits=new Hit[10];
        private readonly Order[] waiting=new Order[10];private int ordered;
        private double withinL,withinR;private bool striking;
        // Plays a finished sound at a place, or on the way from one to another. Through is the share that
        // reaches the cabin past the glass, through the body. Sounds of the cabin itself are Within.
        public void Strike(float[] pcm,double gain,double pitch,Place from,Place? to=null,double through=.35,bool within=false)
        {
            if(pcm==null||pcm.Length==0||!(gain>0)||!(pitch>0))return;
            lock(gate)if(ordered<waiting.Length)waiting[ordered++]=new Order{Pcm=pcm,Step=Math.Min(4,pitch)*RefinedDrivingSound.SampleRate/rate,Gain=Math.Min(2,gain),From=from,To=to??from,Through=Unit(through),Within=within};
        }
        public void Hush(){lock(gate)ordered=0;}
        private void TakeHits()
        {
            for(int i=0;i<ordered;i++)
            {
                // The one nearest its end makes room.
                var free=hits[0];double rest=double.MaxValue;foreach(var h in hits){double left=h.Pcm==null?-1:h.Pcm.Length-h.At;if(left<rest){rest=left;free=h;}}
                var o=waiting[i];free.Ears.Clear();free.Pcm=o.Pcm;free.At=0;free.Step=o.Step;free.Gain=o.Gain;free.Through=o.Through;free.From=o.From;free.To=o.To;free.Within=o.Within;waiting[i]=default;striking=true;
            }
            ordered=0;
        }
        private void Quiet()
        {
            foreach(var h in hits)h.Pcm=null;foreach(var p in passing){p.Id=0;p.Gain=p.To=0;}
            for(int i=0;i<4;i++){hall[i].Clear();hallLow[i]=0;}walls.Clear();wallLowL=wallLowR=0;hallLoud=0;headSet=false;
        }
        private double Struck(ref double left,ref double right)
        {
            withinL=withinR=0;if(!striking)return 0;
            double all=0;striking=false;
            foreach(var h in hits)
            {
                if(h.Pcm==null)continue;striking=true;int n=(int)h.At;if(n>=h.Pcm.Length-1){h.Pcm=null;continue;}
                double f=h.At-n,x=(h.Pcm[n]+(h.Pcm[n+1]-h.Pcm[n])*f)*h.Gain*(1-away);h.At+=h.Step;double l=0,r=0;
                if(h.Within){h.Ears.Add(x*(.3+.7*inside),ref l,ref r);withinL+=l;withinR+=r;continue;}
                h.Ears.Add(x,ref l,ref r);double past=h.Through*inside;withinL+=l*past;withinR+=r*past;left+=l*(1-past);right+=r*(1-past);all+=x;
            }
            return all;
        }

        // ---- Houses, tunnels, windows ----

        // Until the sound in a tunnel has fallen by 60 dB. An assumed value for a plain concrete tube.
        public const double TunnelSeconds=1.8;
        private readonly Line walls=new Line();
        private readonly Line[] hall=new Line[4];private readonly int[] hallLength=new int[4];private readonly double[] hallKeep=new double[4],hallLow=new double[4];
        private double wallLowL,wallLowR,hallCut,wallCut,hallLoud,gustL,gustR,gustL2,gustR2;
        private double Late(double metres){double d=Math.Min(8000,2*metres/Sound*rate);int n=(int)d;double a=walls.Back(n);return a+(walls.Back(n+1)-a)*(d-n);}
        // Closer houses answer louder and sooner; between two of them the sound goes to and fro.
        private static double Answer(double metres)=>Math.Min(.5,1.9/(2*metres+1));
        private void Echoes(double around,ref double left,ref double right)
        {
            if(wallL>1e-4||wallR>1e-4)
            {
                wallLowL+=(Late(wallAtL)-wallLowL)*wallCut;wallLowR+=(Late(wallAtR)-wallLowR)*wallCut;
                double a=wallLowL*Answer(wallAtL)*wallL,b=wallLowR*Answer(wallAtR)*wallR;walls.Push(around+.55*(a+b));
                echoFromLeft.Add(a,ref left,ref right);echoFromRight.Add(b,ref left,ref right);
            }
            else walls.Push(around);
            hallLoud=Math.Max(hallLoud*tailFade,tunnel);
            if(hallLoud<1e-3)return;
            // Four paths through the tube, mixed into each other at every turn.
            // A short overhead return precedes the diffuse tail. Leave the delay
            // lines running after the exit, with no new energy from the open road.
            roofLow+=(walls.Back(roofDelay)-roofLow)*hallCut;
            double ceiling=roofLow*tunnel;
            left+=ceiling*.16;right+=ceiling*.16;
            double w=hall[0].Back(hallLength[0]),x=hall[1].Back(hallLength[1]),y=hall[2].Back(hallLength[2]),z=hall[3].Back(hallLength[3]),into=around*tunnel*.57+ceiling*.12;
            hallLow[0]+=(w-hallLow[0])*hallCut;hallLow[1]+=(x-hallLow[1])*hallCut;hallLow[2]+=(y-hallLow[2])*hallCut;hallLow[3]+=(z-hallLow[3])*hallCut;
            w=w*.35+hallLow[0]*.65;x=x*.35+hallLow[1]*.65;y=y*.35+hallLow[2]*.65;z=z*.35+hallLow[3]*.65;
            w*=hallKeep[0];x*=hallKeep[1];y*=hallKeep[2];z*=hallKeep[3];
            hall[0].Push(into+.5*(w+x+y+z));hall[1].Push(into+.5*(w-x+y-z));hall[2].Push(into+.5*(w+x-y-z));hall[3].Push(into+.5*(w-x-y+z));
            double returnGain=.29+.27*tunnel;
            left+=(w+y)*returnGain;right+=(x+z)*returnGain;
        }
        // Air tumbling in through the opening: deep, uneven, and with the square of the speed.
        private void Buffet(double white,double other,ref double left,ref double right)
        {
            if(openL+openR<1e-3)return;
            double push=inside*Math.Min(1.6,speed*speed/900)*(1-away);
            gustL+=(white-gustL)*.030;gustL2+=(gustL-gustL2)*.030;gustR+=(other-gustR)*.030;gustR2+=(gustR-gustR2)*.030;
            double beat=1+.7*gust,l=(gustL2*1.9+(white-gustL)*.012)*beat*push,r=(gustR2*1.9+(other-gustR)*.012)*beat*push;
            left+=l*(openL+.35*openR)*.5;right+=r*(openR+.35*openL)*.5;
        }
    }
}
