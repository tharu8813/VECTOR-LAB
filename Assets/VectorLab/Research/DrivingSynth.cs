using System;

namespace VectorLab.Research
{
    // Continuous sound of a driven car, computed sample by sample. Every firing lets a
    // burst of gas into one of two exhaust pipes, where it runs to and fro between the
    // valves and the open end; rushing gas, air drawn in and valve gear add the rough part.
    // With it tyres on the ground, sliding rubber, wind and scraping metal. Same input, same sound.
    public sealed class DrivingSynth
    {
        public struct State
        {
            // Load is the pedal, 0 to 1. Surface: 0 asphalt, 1 dirt, 2 grass.
            public double Rpm,Load,Speed,Slide,Contact,Scrape,Rain,Horn;
            // Burning engine, 0 to 1.
            public double Fire;
            // Water on the road; never less than what is falling.
            public double Wet;
            // 0 in the car, towards 1 for a listener who walks away from it. Rain stays.
            public double Away;
            // 1 for ears in the cabin: panels and glass keep the high part out.
            public double Inside;
            public int Surface,Cylinders;
            public bool Active;
        }
        // Resonant filter; Band and Low are read after Step.
        private struct Filter
        {
            public double Low,Band;
            public void Step(double x,double f,double damp){Low+=f*Band;double high=x-Low-damp*Band;Band+=f*high;}
        }
        // Sound under way in a pipe or through the air.
        private sealed class Line
        {
            private readonly double[] kept=new double[8192];private int at;
            public void Push(double v){at=(at+1)&8191;kept[at]=v;}
            public double Back(int samples)=>kept[(at-samples)&8191];
            // Spreads a sound over time without colouring it.
            public double Smear(double x,int samples,double g){double old=Back(samples),v=x+g*old;Push(v);return old-g*v;}
        }
        private readonly Line[] pipe={new Line(),new Line()},soft={new Line(),new Line(),new Line()};
        private readonly Line street=new Line();
        private readonly double[] blow=new double[2],flow=new double[2],shove=new double[2],back=new double[2];
        private double tail,dull,tick,suck,suckLow,inside,cabL,cabR,cabL2,cabR2,rpmTo=850,jitter,skidC,wanderB,wanderBTo,bite,biteTo,tread,echoL,echoR;
        private Filter tickA,tickB,tickC,boom,treadL,treadR,skinA,skinB;
        private readonly double rate;
        private readonly object gate=new object();
        private State target;
        private uint seed=0x2f6e2b1;
        private double level,rpm=850,load,speed,slide,contact,scrape,dirt,grass,rain,water,horn,away,hornA,hornB,wetL,wetR,fineL,fineR;
        private Filter dropL,dropR,crackA,crackB;private double fire01,roar,roar2,snap;
        private double cycle,fire=1,grip,skidA,skidB,wander,wanderTo,chatter,chatterTo,gust,gustTo;
        private int cylinder=-1,slow;
        private Filter intake,squealL,squealR,stoneA,stoneB,stoneC;
        private Filter metalA,metalB,metalC,metalD,windL,windR,cavity;
        private double rollL,rollL2,rollR,rollR2,hissL,hissR,rough,blockL,blockR,lastL,lastR;
        // Small differences between cylinders make the note alive.
        private static readonly double[] Strength={1,.84,1.08,.93,.80,1.10,.95,1.04};
        public DrivingSynth(int sampleRate){if(sampleRate<8000)throw new ArgumentOutOfRangeException(nameof(sampleRate));rate=sampleRate;}
        private static double Unit(double x)=>double.IsNaN(x)?0:x<0?0:x>1?1:x;
        private static double Range(double x,double a,double b)=>double.IsNaN(x)?a:x<a?a:x>b?b:x;
        public void Set(State state)
        {
            state.Rpm=Range(state.Rpm,0,9000);state.Load=Unit(state.Load);state.Speed=Range(Math.Abs(state.Speed),0,120);
            state.Slide=Unit(state.Slide);state.Contact=Unit(state.Contact);state.Scrape=Unit(state.Scrape);state.Rain=Unit(state.Rain);state.Wet=Math.Max(Unit(state.Wet),state.Rain);state.Horn=Unit(state.Horn);state.Fire=Unit(state.Fire);state.Away=Unit(state.Away);state.Inside=Unit(state.Inside);
            state.Cylinders=state.Cylinders<3?4:Math.Min(8,state.Cylinders);
            lock(gate)target=state;
        }
        private double Noise(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
        private double Tune(double hertz)=>2*Math.Sin(Math.PI*Math.Min(hertz,rate/6.5)/rate);
        // Called from the audio thread.
        public void Fill(float[] data,int channels)
        {
            State to;lock(gate)to=target;
            if(channels<1)return;
            if(!to.Active&&level<1e-4){level=0;Array.Clear(data,0,data.Length);return;}
            double fast=1-Math.Exp(-1/(.03*rate)),easy=1-Math.Exp(-1/(.12*rate));
            int frames=data.Length/channels,n=to.Cylinders;
            // Six cylinders have the longer pipes. There and back, in samples.
            int longA=(int)(rate*(n>4?.0079:.0066)),longB=(int)(rate*(n>4?.0093:.0077)),s1=(int)(rate*.0021),s2=(int)(rate*.0037),s3=(int)(rate*.0053);
            int e1=(int)(rate*.0113),e2=(int)(rate*.0171),e3=(int)(rate*.0237),e4=(int)(rate*.0311);
            double t1=Tune(1250),t2=Tune(2350),t3=Tune(4300),box=Tune(210),hollow=Tune(74),hum1=Tune(850),hum2=Tune(1020);
            double rise=1-Math.Exp(-1/(.00022*rate)),end=1-Math.Exp(-2*Math.PI*1900/rate),lowEnd=1-Math.Exp(-2*Math.PI*170/rate),panel=1-Math.Exp(-2*Math.PI*620/rate);
            double tickFade=Math.Exp(-1/(.0011*rate)),blowFade=0,shoveFade=0,openCut=0,suckCut=0;
            double stone1=Tune(1500),stone2=Tune(2600),stone3=Tune(4100),m1=Tune(740),m2=Tune(1370),m3=Tune(2250),m4=Tune(3600);
            double breath=0,skidF=0,squeal=0,rollCut=0,windCut=0,turn=0;
            for(int i=0;i<frames;i++)
            {
                level+=((to.Active?1:0)-level)*fast;rpmTo+=(to.Rpm-rpmTo)*fast;rpm+=(rpmTo-rpm)*fast;load+=(to.Load-load)*easy*2;inside+=(to.Inside-inside)*easy;speed+=(to.Speed-speed)*easy;
                slide+=(to.Slide-slide)*fast;contact+=(to.Contact-contact)*fast;scrape+=(to.Scrape-scrape)*fast;
                dirt+=((to.Surface==1?1:0)-dirt)*easy;grass+=((to.Surface==2?1:0)-grass)*easy;
                // Slow things need no update on every sample.
                if(slow--<=0)
                {
                    slow=31;
                    if(Noise()>.985)wanderTo=Noise();wander+=(wanderTo-wander)*.02;
                    chatterTo=Noise();chatter+=(chatterTo-chatter)*.12;
                    if(Noise()>.97)wanderBTo=Noise();wanderB+=(wanderBTo-wanderB)*.03;biteTo=Noise();bite+=(biteTo-bite)*.35;jitter+=(Noise()-jitter)*.02;
                    if(Noise()>.996)gustTo=Noise();gust+=(gustTo-gust)*.004;
                    breath=Tune(260+.07*rpm);double degree=1/(6*Math.Max(400,rpm));
                    blowFade=Math.Exp(-1/((.0007+9*degree)*rate));shoveFade=Math.Exp(-1/((.0010+38*degree)*rate));
                    openCut=1-Math.Exp(-2*Math.PI*(520+.10*rpm+load*(900+.32*rpm))/rate);suckCut=1-Math.Exp(-2*Math.PI*(700+.25*rpm)/rate);
                    skidF=560+190*slide+70*wander+Math.Min(speed,30)*4;squeal=Tune(skidF*1.9);
                    rollCut=1-Math.Exp(-2*Math.PI*(210+17*speed)/rate);windCut=Tune(330+15*speed);turn=Math.Min(1,rpm/6500);
                }
                double white=Noise(),other=Noise();
                // Engine: one pressure pulse per firing, two turns per cycle.
                cycle+=rpm*(1+.05*(1-turn)*(1-turn)*jitter)/120/rate;if(cycle>=1)cycle-=1;
                double at=cycle*n;int now=(int)at;double x=at-now;if(now>=n)now=n-1;
                if(now!=cylinder)
                {
                    cylinder=now;fire=Strength[now]*(1+(.05+.13*(1-turn)*(1-load))*white);int side=now&1;
                    blow[side]+=fire*(.44+.56*load);shove[side]+=fire*(.20+.12*load);tick+=.6+.4*other;
                }
                double sound=0,rush=0;
                for(int k=0;k<2;k++)
                {
                    blow[k]*=blowFade;shove[k]*=shoveFade;flow[k]+=(blow[k]+shove[k]-flow[k])*rise;
                    // The gas itself is torn and rough, most of all when the engine pulls.
                    double gas=flow[k]*(1+(k==0?white:other)*(.15+.24*load+.10*turn));
                    // The open end sends the wave back upside down and a little duller, the valves send it on again.
                    back[k]+=(pipe[k].Back(k==0?longA:longB)-back[k])*end;double wave=gas-.60*back[k];pipe[k].Push(wave);
                    sound+=wave+.55*back[k];rush+=flow[k];
                }
                // Out of the pipe comes the change of the flow; the silencer spreads it and takes the edge off.
                tail+=(sound-tail)*lowEnd;double bark=sound-.80*tail;
                bark=soft[0].Smear(bark,s1,.55);bark=soft[1].Smear(bark,s2,.50);bark=soft[2].Smear(bark,s3,.42);
                dull+=(bark-dull)*openCut;
                double exhaust=dull*.86+(bark-dull)*(.12+.14*load);
                // Air drawn in past the throttle, and the hard small noises of valves, injectors and chain.
                suckLow+=(other*(1+.7*Math.Cos(2*Math.PI*x))-suckLow)*suckCut;intake.Step(suckLow,breath,.55);suck=(intake.Band*.9+suckLow*.5)*load*(.25+.75*turn);
                tick*=tickFade;double click=white*tick;tickA.Step(click,t1,.35);tickB.Step(click,t2,.30);tickC.Step(click,t3,.35);
                double gear=(tickA.Band*.5+tickB.Band*.55+tickC.Band*.5)*(.030+.030*turn)+white*rush*.006;
                double engine=exhaust*(.46+.02*load+.06*turn)+suck*.34+gear*1.6;
                engine=Math.Tanh(engine*1.6)*.625*Unit((rpm-150)/450);
                // Tyres: a dull roar on asphalt, stones on dirt, brushing in grass.
                double pace=Math.Min(1.3,speed/45),onRoad=Math.Max(0,1-dirt-grass),roll=contact*Math.Pow(pace,1.25);
                rollL+=(white-rollL)*rollCut;rollL2+=(rollL-rollL2)*rollCut;rollR+=(other-rollR)*rollCut;rollR2+=(rollR-rollR2)*rollCut;
                cavity.Step(white,box,.25);
                double hum=roll*(.46*onRoad+1.9*dirt+1.2*grass);
                // Tread blocks beating on the road are loudest near a thousand hertz, whatever the speed.
                treadL.Step(white,hum1,.9);treadR.Step(other,hum2,.9);tread=onRoad*(1+.25*gust);
                double left=(rollL2*1.25+cavity.Band*.08+tread*(treadL.Band*.085+white*.012))*hum,right=(rollR2*1.25+cavity.Band*.08+tread*(treadR.Band*.085+other*.012))*hum;
                double loose=contact*Math.Min(1,speed/14)*(1+1.6*slide);
                if(dirt+grass>.01)
                {
                    double chance=(22*speed+500*slide)/rate*dirt;
                    // A stone now and then, most of them small.
                    double hit=.5+.5*other<chance?Math.Pow(.5+.5*white,4)*1.5:0;
                    stoneA.Step(hit,stone1,.22);stoneB.Step(chatterTo>0?hit:0,stone2,.2);stoneC.Step(chatterTo<0?hit:0,stone3,.2);
                    double stones=stoneA.Band*1.1;left+=(stones+stoneB.Band*1.5)*loose;right+=(stones+stoneC.Band*1.5)*loose;
                    hissL+=(white-hissL)*.30;hissR+=(other-hissR)*.30;double swish=(.10*grass+.045*dirt)*loose*(1+.5*wander);
                    left+=(white-hissL)*swish;right+=(other-hissR)*swish;
                }
                // Rubber on asphalt sticks and slips at its own pitch, front and rear apart.
                // Never one clean note: the pitch trembles, blocks let go in bursts, and much of it is torn noise.
                rough+=(white-rough)*.02;double f=skidF*(1+3.2*rough);
                skidA+=f/rate;if(skidA>=1)skidA-=1;skidB+=f*(1.137+.05*wanderB)/rate;if(skidB>=1)skidB-=1;skidC+=f*(.843-.04*wanderB)/rate;if(skidC>=1)skidC-=1;
                grip=slide*Math.Min(1,speed/3.5)*onRoad*(1-.65*water)*(.85+.3*wander);
                double torn=Math.Max(0,.75+.9*bite);skinA.Step(white,Tune(skidF),.14);skinB.Step(other,Tune(skidF*1.13),.14);squealL.Step(white,squeal,.45);squealR.Step(other,squeal,.45);
                // The rubber drags along and then jumps: a slanted wave, softened.
                double Drag(double p){double v=p<.78?p/.78:(1-p)/.22;v=2*v-1;return v*(1.3-.3*v*v);}
                double howlA=Drag(skidA)*torn,howlB=Drag(skidB)*(1.5-torn*.7),howlC=Drag(skidC)*torn;
                left+=grip*(howlA*.150+howlC*.085+skinA.Band*.22+squealL.Band*.065+(rollL-rollL2)*.35);right+=grip*(howlB*.150+howlC*.085+skinB.Band*.22+squealR.Band*.065+(rollR-rollR2)*.35);
                double drag=slide*Math.Min(1,speed/4)*(dirt+grass)*.40;left+=rollL*drag;right+=rollR*drag;
                // Wind grows with the square of the speed.
                double air=Math.Min(2.2,speed*speed/2600)*(1+.35*gust);
                windL.Step(white,windCut,.9);windR.Step(other,windCut,.9);left+=(windL.Low*.75+windL.Band*.30)*air*.075;right+=(windR.Low*.75+windR.Band*.30)*air*.075;
                away+=(to.Away-away)*easy;double near=1-away;left*=near;right*=near;
                if(to.Wet>0||water>1e-4)
                {
                    rain+=(to.Rain-rain)*easy*.3;water+=(to.Wet-water)*easy*.3;double a1=Noise(),a2=Noise();
                    // A soft wash all around, single drops on the roof and water under the tyres.
                    wetL+=(a1-wetL)*.22;wetR+=(a2-wetR)*.22;fineL+=(wetL-fineL)*.04;fineR+=(wetR-fineR)*.04;
                    double wash=rain*(.085+.02*gust),tyre=near*water*roll*(.42*onRoad+.12);
                    left+=(wetL-fineL)*(wash+tyre);right+=(wetR-fineR)*(wash+tyre);
                    double chance=240*rain/rate;
                    dropL.Step(.5+.5*a1<chance?.5+.5*a2:0,stone1*.62,.16);dropR.Step(.5+.5*a2<chance?.5+.5*a1:0,stone1*.8,.16);
                    left+=(dropL.Band*.55+dropR.Band*.2)*near;right+=(dropR.Band*.55+dropL.Band*.2)*near;
                }
                if(to.Fire>0||fire01>1e-4)
                {
                    // A soft flutter and single cracks.
                    fire01+=(to.Fire-fire01)*easy;roar+=(white-roar)*.035;roar2+=(roar-roar2)*.006;
                    if(.5+.5*Noise()<fire01*26/rate)snap=.5+.5*Math.Abs(Noise());snap*=.9965;
                    crackA.Step(other*snap,stone1,.25);crackB.Step(white*snap*snap,stone3,.2);
                    double burn=fire01*((roar-roar2)*(.55+.45*gust)*.9+crackA.Band*.30+crackB.Band*.22);left+=burn*near;right+=burn*.92*near;
                }
                if(scrape>.002)
                {
                    double grind=white*scrape*(.25+1.5*chatter*chatter);
                    metalA.Step(grind,m1,.13);metalB.Step(grind,m2,.11);metalC.Step(grind,m3,.10);metalD.Step(grind,m4,.12);
                    double metal=metalA.Band*.30+metalB.Band*.26+metalC.Band*.20+metalD.Band*.14+grind*.10;left+=metal*near;right+=metal*.9*near;
                }
                // Outside, the road and whatever stands about send the engine back a moment later, to each ear differently.
                street.Push(engine);echoL+=(street.Back(e1)*.30+street.Back(e3)*.20-echoL)*.35;echoR+=(street.Back(e2)*.28+street.Back(e4)*.18-echoR)*.35;
                double open=1-inside;left+=(engine+echoL*open)*near;right+=(engine+echoR*open)*near;
                if(inside>.001)
                {
                    cabL+=(left-cabL)*panel;cabL2+=(cabL-cabL2)*panel;cabR+=(right-cabR)*panel;cabR2+=(cabR-cabR2)*panel;boom.Step((cabL2+cabR2)*.5,hollow,.5);
                    left+=(cabL2*.80+boom.Band*.22+left*.16-left)*inside;right+=(cabR2*.80+boom.Band*.22+right*.16-right)*inside;
                }
                if(to.Horn>0||horn>1e-4)
                {
                    // Two steel discs a third apart, driven hard.
                    horn+=(to.Horn-horn)*(to.Horn>horn?fast:fast*.6);
                    hornA+=415/rate;if(hornA>=1)hornA-=1;hornB+=518/rate;if(hornB>=1)hornB-=1;
                    double p=2*Math.PI*hornA,q=2*Math.PI*hornB;
                    double blare=Math.Tanh(1.7*Math.Sin(p)+.9*Math.Sin(3*p+.6)+.35*Math.Sin(6*p))+Math.Tanh(1.7*Math.Sin(q)+.9*Math.Sin(3*q+.9)+.35*Math.Sin(6*q));
                    blare*=.17*horn;left+=blare*near;right+=blare*near;
                }
                // No standing offset, and never louder than full scale.
                blockL=left-lastL+.9975*blockL;lastL=left;blockR=right-lastR+.9975*blockR;lastR=right;
                float l=(float)(Math.Tanh(blockL)*level*.97),r=(float)(Math.Tanh(blockR)*level*.97);
                int o=i*channels;
                if(channels==1)data[o]=(l+r)*.5f;
                else{data[o]=l;data[o+1]=r;for(int k=2;k<channels;k++)data[o+k]=0;}
            }
        }
    }
}
