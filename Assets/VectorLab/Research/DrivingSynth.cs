using System;

namespace VectorLab.Research
{
    // Continuous sound of a driven car, computed sample by sample: the firing
    // of each cylinder through a resonating exhaust, tyres on the ground,
    // sliding rubber, wind and scraping metal. Same input, same sound.
    public sealed class DrivingSynth
    {
        public struct State
        {
            // Load is the pedal, 0 to 1. Surface: 0 asphalt, 1 dirt, 2 grass.
            public double Rpm,Load,Speed,Slide,Contact,Scrape,Rain,Horn;
            // Water on the road; never less than what is falling.
            public double Wet;
            // 0 in the car, towards 1 for a listener who walks away from it. Rain stays.
            public double Away;
            public int Surface,Cylinders;
            public bool Active;
        }
        // Resonant filter; Band and Low are read after Step.
        private struct Filter
        {
            public double Low,Band;
            public void Step(double x,double f,double damp){Low+=f*Band;double high=x-Low-damp*Band;Band+=f*high;}
        }
        private readonly double rate;
        private readonly object gate=new object();
        private State target;
        private uint seed=0x2f6e2b1;
        private double level,rpm=850,load,speed,slide,contact,scrape,dirt,grass,rain,water,horn,away,hornA,hornB,wetL,wetR,fineL,fineR;
        private Filter dropL,dropR;
        private double cycle,fire=1,grip,skidA,skidB,wander,wanderTo,chatter,chatterTo,gust,gustTo;
        private int cylinder=-1,slow;
        private Filter pipeA,pipeB,pipeC,pipeD,body,intake,valve,squealL,squealR,stoneA,stoneB,stoneC;
        private Filter metalA,metalB,metalC,metalD,windL,windR,cavity;
        private double rollL,rollL2,rollR,rollR2,hissL,hissR,rough,blockL,blockR,lastL,lastR;
        // Small differences between cylinders make the note alive.
        private static readonly double[] Strength={1,.90,1.05,.95,.88,1.07,.97,1.02};
        public DrivingSynth(int sampleRate){if(sampleRate<8000)throw new ArgumentOutOfRangeException(nameof(sampleRate));rate=sampleRate;}
        private static double Unit(double x)=>double.IsNaN(x)?0:x<0?0:x>1?1:x;
        private static double Range(double x,double a,double b)=>double.IsNaN(x)?a:x<a?a:x>b?b:x;
        public void Set(State state)
        {
            state.Rpm=Range(state.Rpm,0,9000);state.Load=Unit(state.Load);state.Speed=Range(Math.Abs(state.Speed),0,120);
            state.Slide=Unit(state.Slide);state.Contact=Unit(state.Contact);state.Scrape=Unit(state.Scrape);state.Rain=Unit(state.Rain);state.Wet=Math.Max(Unit(state.Wet),state.Rain);state.Horn=Unit(state.Horn);state.Away=Unit(state.Away);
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
            double a=Tune(n>4?68:88),b=Tune(n>4?152:196),c=Tune(n>4?330:410),d=Tune(880),valves=Tune(3400),box=Tune(210);
            double stone1=Tune(1500),stone2=Tune(2600),stone3=Tune(4100),m1=Tune(740),m2=Tune(1370),m3=Tune(2250),m4=Tune(3600);
            double open=0,breath=0,skidF=0,squeal=0,rollCut=0,windCut=0,turn=0;
            for(int i=0;i<frames;i++)
            {
                level+=((to.Active?1:0)-level)*fast;rpm+=(to.Rpm-rpm)*fast;load+=(to.Load-load)*fast;speed+=(to.Speed-speed)*easy;
                slide+=(to.Slide-slide)*fast;contact+=(to.Contact-contact)*fast;scrape+=(to.Scrape-scrape)*fast;
                dirt+=((to.Surface==1?1:0)-dirt)*easy;grass+=((to.Surface==2?1:0)-grass)*easy;
                // Slow things need no update on every sample.
                if(slow--<=0)
                {
                    slow=31;
                    if(Noise()>.985)wanderTo=Noise();wander+=(wanderTo-wander)*.02;
                    chatterTo=Noise();chatter+=(chatterTo-chatter)*.12;
                    if(Noise()>.996)gustTo=Noise();gust+=(gustTo-gust)*.004;
                    open=Tune(320+.16*rpm+load*(500+.35*rpm));breath=Tune(420+.11*rpm);
                    skidF=560+190*slide+70*wander+Math.Min(speed,30)*4;squeal=Tune(skidF*1.9);
                    rollCut=1-Math.Exp(-2*Math.PI*(170+17*speed)/rate);windCut=Tune(260+7*speed);turn=Math.Min(1,rpm/6500);
                }
                double white=Noise(),other=Noise();
                // Engine: one pressure pulse per firing, two turns per cycle.
                cycle+=rpm/120/rate;if(cycle>=1)cycle-=1;
                double at=cycle*n;int now=(int)at;double x=at-now;if(now>=n)now=n-1;
                if(now!=cylinder){cylinder=now;fire=Strength[now]*(1+(.03+.05*(1-turn))*white);}
                double pulse=(1-Math.Exp(-60*x))*Math.Exp(-8*x),push=fire*(.30+.70*load);
                double raw=push*(pulse-.109)*2.3+white*pulse*(.10+.42*load+.12*turn);
                pipeA.Step(raw,a,.55);pipeB.Step(raw,b,.40);pipeC.Step(raw,c,.42);pipeD.Step(raw,d,.6);body.Step(raw,open,.9);
                double sound=pipeA.Band*.80+pipeB.Band*.72+pipeC.Band*(.55+.45*load)+pipeD.Band*(.28+.75*load*turn)+body.Low*(.42+.30*load);
                intake.Step(other*(1+.8*Math.Cos(2*Math.PI*x)),breath,.7);valve.Step(white*(.3+pulse),valves,.8);
                double engine=Math.Tanh(sound*(1.3+1.5*load))*(.18+.13*load+.09*turn)+intake.Band*load*turn*.13+valve.Band*.02*(1.2-.5*turn);
                engine*=Unit((rpm-150)/450);
                // Tyres: a dull roar on asphalt, stones on dirt, brushing in grass.
                double pace=Math.Min(1.3,speed/45),onRoad=Math.Max(0,1-dirt-grass),roll=contact*Math.Pow(pace,1.25);
                rollL+=(white-rollL)*rollCut;rollL2+=(rollL-rollL2)*rollCut;rollR+=(other-rollR)*rollCut;rollR2+=(rollR-rollR2)*rollCut;
                cavity.Step(white,box,.25);
                double hum=roll*(.70*onRoad+1.9*dirt+1.2*grass);
                double left=(rollL2*1.5+cavity.Band*.10)*hum,right=(rollR2*1.5+cavity.Band*.10)*hum;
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
                rough+=(white-rough)*.02;double f=skidF*(1+1.4*rough);
                skidA+=f/rate;if(skidA>=1)skidA-=1;skidB+=f*1.127/rate;if(skidB>=1)skidB-=1;
                double sA=Math.Sin(2*Math.PI*skidA),sB=Math.Sin(2*Math.PI*skidB);
                grip=slide*Math.Min(1,speed/3.5)*onRoad*(1-.65*water)*(.85+.3*wander);
                squealL.Step(white,squeal,.5);squealR.Step(other,squeal,.5);
                double howlA=sA*(.6+.55*sA*sA)+.25*Math.Sin(4*Math.PI*skidA),howlB=sB*(.6+.55*sB*sB)+.25*Math.Sin(4*Math.PI*skidB);
                left+=grip*(howlA*.20+howlB*.08+squealL.Band*.16);right+=grip*(howlB*.20+howlA*.08+squealR.Band*.16);
                double drag=slide*Math.Min(1,speed/4)*(dirt+grass)*.40;left+=rollL*drag;right+=rollR*drag;
                // Wind grows with the square of the speed.
                double air=Math.Min(2.2,speed*speed/2600)*(1+.35*gust);
                windL.Step(white,windCut,.9);windR.Step(other,windCut,.9);left+=windL.Low*air*.13;right+=windR.Low*air*.13;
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
                if(scrape>.002)
                {
                    double grind=white*scrape*(.25+1.5*chatter*chatter);
                    metalA.Step(grind,m1,.13);metalB.Step(grind,m2,.11);metalC.Step(grind,m3,.10);metalD.Step(grind,m4,.12);
                    double metal=metalA.Band*.30+metalB.Band*.26+metalC.Band*.20+metalD.Band*.14+grind*.10;left+=metal*near;right+=metal*.9*near;
                }
                left+=engine*near;right+=engine*near;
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
                float l=(float)(Math.Tanh(blockL*1.25)*level*.95),r=(float)(Math.Tanh(blockR*1.25)*level*.95);
                int o=i*channels;
                if(channels==1)data[o]=(l+r)*.5f;
                else{data[o]=l;data[o+1]=r;for(int k=2;k<channels;k++)data[o+k]=0;}
            }
        }
    }
}
