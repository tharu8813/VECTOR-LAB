using System;

namespace VectorLab.Research
{
    // Continuous sound of a driven car, computed sample by sample. Every firing lets a
    // burst of gas into one of two exhaust pipes, where it runs to and fro between the
    // valves and the open end; rushing gas, air drawn in and valve gear add the rough part.
    // With it tyres on the ground, sliding rubber, wind and scraping metal. Same input, same sound.
    // Every sound has a place at the car and reaches each ear from there: DrivingSynthPlaces.cs.
    public sealed partial class DrivingSynth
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
            // Side windows, 0 shut to 1 open or gone.
            public double OpenLeft,OpenRight;
            // The listener in the frame of the car: metres from its middle on the ground, and
            // the way the head is turned, radians to the right.
            public double HeadRight,HeadUp,HeadAhead,Look;
            // With Wheels set, every tyre on its own instead of Slide and Contact: front left, front right, rear left, rear right.
            public bool Wheels;
            public Four SlideAt,ContactAt;
            // Metres to a house or wall on either side, 0 for none; share of a roof and two walls all around.
            public double WallLeft,WallRight,Tunnel;
            // Exterior environment ambience: urban hum, nature/parks, coastal wind, and night-time quiet (0..1).
            public double City,Nature,Coast,Night;
            // Other cars close by.
            public Passer NearA,NearB,NearC;
            // The radio of the car, 0 to 1.
            public double Radio;
            public int Surface,Cylinders;
            public bool Active;
            // How this kind of car sounds; nothing said is the common one.
            public CarStyle.Voice Voice;
        }
        public struct Four
        {
            public double A,B,C,D;
            public double this[int i]{get=>i==0?A:i==1?B:i==2?C:D;set{if(i==0)A=value;else if(i==1)B=value;else if(i==2)C=value;else D=value;}}
        }
        // Another car, in the frame of the own one. Closing is how fast it comes nearer; Id 0 is nobody.
        public struct Passer{public int Id;public double Right,Ahead,Speed,Closing,Pitch;}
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
            public void Clear()=>Array.Clear(kept,0,kept.Length);
            // Spreads a sound over time without colouring it.
            public double Smear(double x,int samples,double g){double old=Back(samples),v=x+g*old;Push(v);return old-g*v;}
        }
        private readonly Line[] pipe={new Line(),new Line()},soft={new Line(),new Line(),new Line()};
        private readonly Line street=new Line();
        private readonly double[] blow=new double[2],flow=new double[2],shove=new double[2],back=new double[2];
        private double tail,dull,tick,suck,suckLow,inside,cabL,cabR,cabL2,cabR2,rpmTo=850,jitter,wanderB,wanderBTo,bite,biteTo,echoL,echoR;
        private Filter tickA,tickB,tickC,boom;
        private readonly double rate;
        private double roofLow,tailFade;
        private int roofDelay;
        private readonly object gate=new object();
        private State target;
        private uint seed=0x2f6e2b1;
        private double level,rpm=850,load,speed,scrape,dirt,grass,rain,water,horn,away,hornA,hornB,wetL,wetR,fineL,fineR;
        private Filter dropL,dropR,crackA,crackB;private double fire01,roar,roar2,snap;
        private double cycle,fire=1,wander,wanderTo,chatter,chatterTo,gust,gustTo;
        private int cylinder=-1,slow;
        private Filter intake,stoneA,stoneB,stoneC;
        private Filter metalA,metalB,metalC,metalD,windL,windR,cavity;
        private double rough,blockL,blockR,lastL,lastR;
        // Small differences between cylinders make the note alive.
        private static readonly double[] Strength={1,.84,1.08,.93,.80,1.10,.95,1.04};
        private static readonly CarStyle.Voice Plain=new CarStyle.Voice{Pipes=1,Open=1,Growl=1,Uneven=1,Breath=1,HornLow=415,HornHigh=518};
        // Which bank of a big V8 fires: not in turn, and that is its beat.
        private static readonly int[] Bank={0,1,1,0,1,0,0,1};
        private double whine;private Filter drum;
        public DrivingSynth(int sampleRate){if(sampleRate<8000)throw new ArgumentOutOfRangeException(nameof(sampleRate));rate=sampleRate;Prepare();}
        private static double Unit(double x)=>double.IsNaN(x)?0:x<0?0:x>1?1:x;
        private static double Range(double x,double a,double b)=>double.IsNaN(x)?a:x<a?a:x>b?b:x;
        public void Set(State state)
        {
            state.Rpm=Range(state.Rpm,0,9000);state.Load=Unit(state.Load);state.Speed=Range(Math.Abs(state.Speed),0,120);
            state.Slide=Unit(state.Slide);state.Contact=Unit(state.Contact);state.Scrape=Unit(state.Scrape);state.Rain=Unit(state.Rain);state.Wet=Math.Max(Unit(state.Wet),state.Rain);state.Horn=Unit(state.Horn);state.Fire=Unit(state.Fire);state.Away=Unit(state.Away);state.Inside=Unit(state.Inside);
            Bound(ref state);
            state.Cylinders=state.Cylinders<3?4:Math.Min(8,state.Cylinders);
            if(!(state.Voice.Pipes>0))state.Voice=Plain;var q=state.Voice;q.Pipes=Range(q.Pipes,.4,2);q.Open=Range(q.Open,.3,3);q.Growl=Range(q.Growl,.2,2);q.Uneven=Range(q.Uneven,0,2);q.Clatter=Unit(q.Clatter);q.Breath=Range(q.Breath,0,3);q.Whine=Range(q.Whine,0,2);q.Drone=Range(q.Drone,40,900);q.Drum=Unit(q.Drum);q.HornLow=Range(q.HornLow,150,900);q.HornHigh=Range(q.HornHigh,150,1200);state.Voice=q;
            lock(gate)target=state;
        }
        // Fills both sides and says whether there is a broadcast; called from the audio thread.
        public delegate bool Broadcast(float[] left,float[] right,int count,double rate);
        public volatile Broadcast Station;
        private float[] airL=new float[0],airR=new float[0];
        private double radio,signal,loud=.09,static1,static2,leak,leakLow;
        private double Noise(){unchecked{seed=1664525u*seed+1013904223u;}return (seed>>8)/8388607.5-1;}
        private double Tune(double hertz)=>2*Math.Sin(Math.PI*Math.Min(hertz,rate/6.5)/rate);
        // Called from the audio thread.
        private double ambCity,ambNature,ambCoast,ambNight,ambLowL,ambLowR,ambMidL,ambMidR,ambAirL,ambAirR,birdTime,birdPhase,birdPitch,birdPan;
        private void Ambience(in State to,double white,double other,double easy,ref double left,ref double right)
        {
            ambCity+=(Unit(to.City)-ambCity)*easy*.4;ambNature+=(Unit(to.Nature)-ambNature)*easy*.4;
            ambCoast+=(Unit(to.Coast)-ambCoast)*easy*.4;ambNight+=(Unit(to.Night)-ambNight)*easy*.4;
            double any=ambCity+ambNature+ambCoast;if(any<1e-4)return;
            // Distant urban traffic rumble (warm low-mid stereo bed, quieter at night).
            ambLowL+=(white-ambLowL)*.012;ambLowR+=(other-ambLowR)*.012;
            ambMidL+=(white-ambMidL)*.048;ambMidR+=(other-ambMidR)*.048;
            ambAirL+=(white-ambAirL)*.16;ambAirR+=(other-ambAirR)*.16;
            double day=1-.45*ambNight,swell=.85+.18*gust;
            if(ambCity>1e-4)
            {
                double u=ambCity*day*swell;
                left+=(ambLowL*.24+(ambMidL-ambLowL)*.11)*u;
                right+=(ambLowR*.24+(ambMidR-ambLowR)*.11)*u;
            }
            // Open-air wind / coastal breeze (gentle stereo wash).
            double breeze=(ambCity*.28+ambNature*.62+ambCoast*1.05)*(.72+.35*gust);
            if(breeze>1e-4)
            {
                double bL=(ambMidL-ambLowL)*.055+(ambAirL-ambMidL)*.018,bR=(ambMidR-ambLowR)*.055+(ambAirR-ambMidR)*.018;
                left+=bL*breeze;right+=bR*breeze;
            }
            // Subtle daytime birds in parks, hills, and countryside.
            double birds=ambNature*(1-ambNight)*Math.Max(0,1-rain*2.5);
            if(birds>.15)
            {
                birdTime-=1/rate;
                if(birdTime<=0){birdTime=2.2+Math.Abs(Noise())*4.8;birdPhase=0;birdPitch=2400+Math.Abs(Noise())*1500;birdPan=Noise()*.75;}
                if(birdPhase<.28)
                {
                    birdPhase+=1/rate;double t=birdPhase/.28,env=Math.Sin(Math.PI*t)*Math.Sin(Math.PI*(t*3%1));
                    double f=birdPitch*(1+.18*Math.Sin(2*Math.PI*t*3));
                    double chirp=Math.Sin(2*Math.PI*f*birdPhase)*env*.014*birds;
                    left+=chirp*(.5-.45*birdPan);right+=chirp*(.5+.45*birdPan);
                }
            }
        }
        public void Fill(float[] data,int channels)
        {
            State to;lock(gate){to=target;TakeHits();}
            if(channels<1)return;
            if(!to.Active&&level<1e-4){level=0;Quiet();Array.Clear(data,0,data.Length);return;}
            double fast=1-Math.Exp(-1/(.03*rate)),easy=1-Math.Exp(-1/(.12*rate));
            int frames=data.Length/channels,n=to.Cylinders;
            // Six cylinders have the longer pipes. There and back, in samples.
            var own=to.Voice;if(!(own.Pipes>0))own=Plain;bool vee=n==8&&own.Uneven>1.4;
            int longA=(int)(rate*(n>4?.0079:.0066)*own.Pipes),longB=(int)(rate*(n>4?.0093:.0077)*own.Pipes),s1=(int)(rate*.0021*own.Pipes),s2=(int)(rate*.0037*own.Pipes),s3=(int)(rate*.0053*own.Pipes);double drumAt=Tune(own.Drone);
            var station=Station;bool tuned=station!=null&&to.Radio>0||radio>1e-4,received=false;
            if(tuned)
            {
                if(airL.Length<frames){airL=new float[frames];airR=new float[frames];}
                if(station!=null&&to.Radio>0)received=station(airL,airR,frames,rate);else{Array.Clear(airL,0,frames);Array.Clear(airR,0,frames);}
            }
            Aim(to,channels==1,true);int e1=(int)(rate*.0113),e2=(int)(rate*.0171),e3=(int)(rate*.0237),e4=(int)(rate*.0311);
            double t1=Tune(1250),t2=Tune(2350),t3=Tune(4300),box=Tune(210),hollow=Tune(74);
            double rise=1-Math.Exp(-1/(.00022*rate)),end=1-Math.Exp(-2*Math.PI*1900/rate),lowEnd=1-Math.Exp(-2*Math.PI*170/rate),panel=1-Math.Exp(-2*Math.PI*620/rate);
            double tickFade=Math.Exp(-1/(.0011*rate)),blowFade=0,shoveFade=0,openCut=0,suckCut=0;
            double stone1=Tune(1500),stone2=Tune(2600),stone3=Tune(4100),m1=Tune(740),m2=Tune(1370),m3=Tune(2250),m4=Tune(3600);
            double breath=0,skidF=0,rollCut=0,windCut=0,turn=0;
            for(int i=0;i<frames;i++)
            {
                level+=((to.Active?1:0)-level)*fast;rpmTo+=(to.Rpm-rpmTo)*fast;rpm+=(rpmTo-rpm)*fast;load+=(to.Load-load)*easy*2;inside+=(to.Inside-inside)*easy;speed+=(to.Speed-speed)*easy;
                tunnel+=(to.Tunnel-tunnel)*(to.Tunnel>tunnel?fast:easy);
                scrape+=(to.Scrape-scrape)*fast;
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
                    openCut=1-Math.Exp(-2*Math.PI*(520+.10*rpm+load*(900+.32*rpm))*own.Open/rate);suckCut=1-Math.Exp(-2*Math.PI*(700+.25*rpm)/rate);
                    skidF=560+70*wander+Math.Min(speed,30)*4;Aim(to,channels==1,false);
                    rollCut=1-Math.Exp(-2*Math.PI*(210+17*speed)/rate);windCut=Tune(330+15*speed);turn=Math.Min(1,rpm/6500);
                }
                double white=Noise(),other=Noise();
                // Engine: one pressure pulse per firing, two turns per cycle.
                cycle+=rpm*(1+.05*(1-turn)*(1-turn)*jitter)/120/rate;if(cycle>=1)cycle-=1;
                double at=cycle*n;int now=(int)at;double x=at-now;if(now>=n)now=n-1;
                if(now!=cylinder)
                {
                    cylinder=now;fire=(1+(Strength[now]-1)*own.Uneven)*(1+(.05+.13*(1-turn)*(1-load))*white);int side=vee?Bank[now]:now&1;
                    blow[side]+=fire*(.36+.70*load);shove[side]+=fire*(.20+.12*load);tick+=(.6+.4*other)*(1+own.Clatter*(5.5-2.5*turn));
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
                double exhaust=dull*.86+(bark-dull)*(.12+.14*load)*own.Open;
                // The silencer of each car rings at a note of its own, and an open one rasps.
                if(own.Drum>0){drum.Step(exhaust,drumAt,.26);exhaust=exhaust*(1-.35*own.Drum)+drum.Band*own.Drum*.42;}
                if(own.Open>1.1){double rasp=Math.Min(.8,own.Open-1);exhaust+=rasp*(.25+.75*load)*(Math.Tanh(4.5*exhaust)*.30-exhaust*.55);}
                // Air drawn in past the throttle, and the hard small noises of valves, injectors and chain.
                double stroke=(2*x-1)*(2*x-1);suckLow+=(other*(.3+1.4*stroke*(2-stroke))-suckLow)*suckCut;intake.Step(suckLow,breath,.55);suck=(intake.Band*.9+suckLow*.5)*load*(.25+.75*turn)*own.Breath;
                tick*=tickFade;double click=white*tick;tickA.Step(click,t1,.35);tickB.Step(click,t2,.30);tickC.Step(click,t3,.35);
                double gear=(tickA.Band*.5+tickB.Band*.55+tickC.Band*.5)*(.030+.030*turn)+white*rush*.006;
                if(own.Whine>0){whine+=(speed*46+rpm*.02)/rate;if(whine>=1)whine-=1;gear+=own.Whine*Math.Min(1,speed/14)*(.0035+.0055*load)*(Math.Sin(2*Math.PI*whine)+.4*Math.Sin(6*Math.PI*whine));}
                // The engine sits in front and the pipe ends at the back; through the body the driver feels most of the note in front.
                double turning=Unit((rpm-150)/450),note=Math.Tanh(exhaust*(.46+.02*load+.06*turn)*1.6*own.Growl)*.625*turning,share=.26+.36*inside;
                double engine=(suck*.34+gear*1.6)*turning+note*share,pipeEnd=note*(1-share);
                rough+=(white-rough)*.02;double left=0,right=0;
                away+=(to.Away-away)*easy;double near=1-away;
                if(to.Wet>0||water>1e-4)water+=(to.Wet-water)*easy*.3;
                if(to.Fire>0||fire01>1e-4)
                {
                    // A soft flutter and single cracks, from under the bonnet.
                    fire01+=(to.Fire-fire01)*easy;roar+=(white-roar)*.035;roar2+=(roar-roar2)*.006;
                    if(.5+.5*Noise()<fire01*26/rate)snap=.5+.5*Math.Abs(Noise());snap*=.9965;
                    crackA.Step(other*snap,stone1,.25);crackB.Step(white*snap*snap,stone3,.2);
                    engine+=fire01*((roar-roar2)*(.55+.45*gust)*.9+crackA.Band*.30+crackB.Band*.22);
                }
                if(to.Horn>0||horn>1e-4)
                {
                    // Two steel discs a third apart, driven hard, behind the grille.
                    horn+=(to.Horn-horn)*(to.Horn>horn?fast:fast*.6);
                    hornA+=own.HornLow/rate;if(hornA>=1)hornA-=1;hornB+=own.HornHigh/rate;if(hornB>=1)hornB-=1;
                    double p=2*Math.PI*hornA,q=2*Math.PI*hornB;
                    double blare=Math.Tanh(1.7*Math.Sin(p)+.9*Math.Sin(3*p+.6)+.35*Math.Sin(6*p))+Math.Tanh(1.7*Math.Sin(q)+.9*Math.Sin(3*q+.9)+.35*Math.Sin(6*q));
                    engine+=blare*.17*horn;
                }
                front.Add(engine*near,ref left,ref right);rear.Add(pipeEnd*near,ref left,ref right);
                double around=(engine+pipeEnd)*near;
                around+=Tyres(near,rollCut,skidF,box,stone1,stone2,stone3,white,other,ref left,ref right);
                around+=Traffic(ref left,ref right);around+=Struck(ref left,ref right);
                // Wind grows with the square of the speed.
                double air=Math.Min(2.2,speed*speed/2600)*(1+.35*gust)*(1-.28*tunnel);
                windL.Step(white,windCut,.9);windR.Step(other,windCut,.9);left+=(windL.Low*.75+windL.Band*.45)*air*.95*near;right+=(windR.Low*.75+windR.Band*.45)*air*.95*near;
                Ambience(to,white,other,easy,ref left,ref right);
                if(to.Wet>0||water>1e-4)
                {
                    rain+=(to.Rain-rain)*easy*.3;double a1=Noise(),a2=Noise();
                    // A soft wash all around and single drops on the roof.
                    wetL+=(a1-wetL)*.22;wetR+=(a2-wetR)*.22;fineL+=(wetL-fineL)*.04;fineR+=(wetR-fineR)*.04;
                    double wash=rain*(.085+.02*gust);
                    left+=(wetL-fineL)*wash;right+=(wetR-fineR)*wash;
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
                // Outside, the road sends a little back a moment later, to each ear differently.
                street.Push(engine+pipeEnd);echoL+=(street.Back(e1)*.30+street.Back(e3)*.20-echoL)*.35;echoR+=(street.Back(e2)*.28+street.Back(e4)*.18-echoR)*.35;
                double open=(1-inside)*near*.45;left+=echoL*open;right+=echoR*open;
                Echoes(around,ref left,ref right);
                if(inside>.001)
                {
                    cabL+=(left-cabL)*panel;cabL2+=(cabL-cabL2)*panel;cabR+=(right-cabR)*panel;cabR2+=(cabR-cabR2)*panel;boom.Step((cabL2+cabR2)*.5,hollow,.5);
                    // An open window lets the sound in past the glass, most of all on its own side, and the wind with it.
                    double shutL=inside*(1-.66*openL-.24*openR),shutR=inside*(1-.66*openR-.24*openL);
                    left+=(cabL2*.80+boom.Band*.22+left*.30-left)*shutL;right+=(cabR2*.80+boom.Band*.22+right*.30-right)*shutR;
                    Buffet(white,other,ref left,ref right);
                }
                if(tuned)
                {
                    radio+=(to.Radio-radio)*easy;signal+=((received?1:0)-signal)*easy;
                    double a=airL[i],b=airR[i];
                    // Stations differ widely in how loud they send; the set evens that out slowly.
                    if(received)loud+=((a*a+b*b)*.5-loud*loud)*(.4/rate)/Math.Max(.02,loud);
                    double even=radio*Range(.10/Math.Max(.02,loud),.45,2.2)*signal;a*=even;b*=even;
                    // Between stations a soft hiss.
                    static1+=(white-static1)*.35;static2+=(static1-static2)*.05;double empty=(static1-static2)*.022*radio*(1-signal);a+=empty;b+=empty;
                    left+=a*inside;right+=b*inside;
                    if(inside<.999)
                    {
                        // Doors and glass let only the low part out, an open window more.
                        double both=(a+b)*.5;leak+=(both-leak)*radioDoor;leakLow+=(leak-leakLow)*radioDoor;double gap=Math.Min(1,openL+openR),outside=(leakLow*.38+both*.42*gap)*(1-inside)*near;
                        left+=outside*(1-.3*openR+.1*openL);right+=outside*(1-.3*openL+.1*openR);
                    }
                }
                left+=withinL;right+=withinR;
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
