using System;

namespace VectorLab.Research
{
    // A train as one hears it, worked out from what it does: the motors sing in the steps of their inverter, gears whine, wheels roll
    // over the joints of the rails axle by axle, brakes rub, wheels squeal in tight bends, and the fans of the car hum all the time.
    // Set from the game, asked by the sound card.
    public sealed class TrainSynth
    {
        // m/s; m/s2, above zero when the motors pull; 1 in the car and 0 beside the track; metres to the nearest car of it; 1/m; -1 left to 1 right; 0 front to 1 behind.
        public volatile float Speed,Pull,Inside,Away=200,Bend,Side,Behind,Loud;
        // The air of the station itself.
        public volatile float Hall;
        private readonly double rate;private uint state=4177;
        private double speed,pull,inside,away=200,bend,side,behind,loud,hall,place,wave,carrier,gear,gearTwo,hum,squeal,squealTwo,press;
        private double red,roar1l,roar1b,roar2l,roar2b,air,hissL,hissB,motorL,motorB,motorTwoL,motorTwoB,motorLow,singer,cry,wind,fanL,farL,farTwo,squealL,squealB;
        private readonly double[] axles;private readonly float[] near;private readonly double[] before;
        // The compressor under the car, the wind a train pushes ahead of it, worn rails that howl, air at the windows, and people who talk.
        private double pump,pumpWave,pumpSoft,gust,gustL,gustB,wornL,wornB,leak,talkSoft,talkL,talkB,talkTwoL,talkTwoB;
        private readonly double[] talkWave=new double[5],talkPitch={118,205,142,231,176},talkGoal=new double[5],talkLoud=new double[5],talkNext=new double[5];
        private double clickLow;private int thumps;
        private readonly double[] ages=new double[8],strengths=new double[8],tones=new double[8];
        private readonly float[][] left,right;private readonly int[] at=new int[8];private readonly double[] softL=new double[4],softR=new double[4];
        public const double Joint=20,Wheel=.43,Gears=6.8;
        public TrainSynth(int rate)
        {
            this.rate=rate;int n=MetroLine.Cars*4;axles=new double[n];near=new float[n];before=new double[n];int k=0;
            for(int c=0;c<MetroLine.Cars;c++)foreach(double b in new[]{-MetroLine.Bogie,(double)MetroLine.Bogie})foreach(double w in new[]{-1.05,1.05}){axles[k]=(c-(MetroLine.Cars-1)*.5)*MetroLine.Car+b+w;near[k]=(float)(1/(1+Math.Pow(Math.Abs(axles[k]-2)/7,2)));k++;}
            for(int i=0;i<ages.Length;i++)ages[i]=9;
            left=new float[4][];right=new float[4][];double[] late={.0317,.0389,.0473,.0591};for(int i=0;i<4;i++){left[i]=new float[(int)(late[i]*rate)];right[i]=new float[(int)((late[i]+.0023)*rate)];}
        }
        private double R(){state=unchecked(state*1664525u+1013904223u);return (state>>8)/8388608.0-1;}
        // A resonance: a filter with two stores.
        private double Band(ref double low,ref double band,double input,double pitch,double damp){double f=2*Math.Sin(Math.PI*Math.Min(.2,pitch/rate));low+=f*band;band+=f*(input-low-damp*band);return band;}
        // How often the inverter switches at a pitch of the field: free at first, then so many times in each turn, fewer as it goes faster.
        public static double Switches(double field)=>field<7?420:field<14?520:field<22?640:field<31?field*27:field<43?field*15:field<58?field*9:field<74?field*5:field*3;
        private double Phase(double turn,double depth,double teeth){double v=depth*Math.Sin(2*Math.PI*turn);double saw=teeth-Math.Floor(teeth),tri=saw<.5?4*saw-1:3-4*saw;return v>tri?1:-1;}
        public void Fill(float[] data,int channels)
        {
            int frames=data.Length/Math.Max(1,channels);double follow=1-Math.Exp(-1/(rate*.05)),slow=1-Math.Exp(-1/(rate*.18));
            for(int i=0;i<frames;i++)
            {
                speed+=(Speed-speed)*follow;pull+=(Pull-pull)*slow;inside+=(Inside-inside)*slow;away+=(Away-away)*follow;bend+=(Bend-bend)*slow;side+=(Side-side)*follow;behind+=(Behind-behind)*follow;loud+=(Loud-loud)*slow;hall+=(Hall-hall)*slow;
                double v=Math.Max(0,speed),share=Math.Min(1,v/19),fastShare=Math.Min(1.55,v/19);if(loud<1e-4&&hall<1e-4&&Loud<=0&&Hall<=0){for(int c=0;c<channels;c++)data[i*channels+c]=0;continue;}
                double n=R();red+=(n-red)*.020;air+=(n-air)*.30;
                // ---- Motors ----
                double field=v/(2*Math.PI*Wheel)*Gears*2,work=Math.Min(1,Math.Abs(pull)/.85)*Math.Min(1,v*2.5);wave+=field/rate;wave-=Math.Floor(wave);double motor=0;
                if(work>.002)
                {
                    double sw=Switches(field),depth=Math.Min(1.15,.12+field/88);carrier+=sw/rate;carrier-=Math.Floor(carrier);double sum=0;
                    // Four times finer than the sound itself, or the edges would ring falsely.
                    for(int k=0;k<4;k++){double w=wave+field*k*.25/rate,t=carrier+sw*k*.25/rate;sum+=Phase(w,depth,t)-Phase(w-1/3.0,depth,t);}sum*=.125;
                    motor=Band(ref motorL,ref motorB,sum,sw*1.02,.52)*.62+Band(ref motorTwoL,ref motorTwoB,sum,Math.Min(3200,sw*2),.68)*.38;motorLow+=(motor-motorLow)*.34;motor=motorLow*work*(pull<0?.72:1)*(1-.38*share);
                }
                // ---- Gears and rolling ----
                double mesh=v/(2*Math.PI*Wheel)*97;gear+=mesh/rate;gear-=Math.Floor(gear);gearTwo+=mesh*.5/rate;gearTwo-=Math.Floor(gearTwo);double whine=(Math.Sin(2*Math.PI*gear)+.35*Math.Sin(4*Math.PI*gear)+.4*Math.Sin(2*Math.PI*gearTwo))*(.38+.62*work)*Math.Pow(share,1.15);
                wind+=(R()-wind)*.00025;double roll=red*2.9+Band(ref roar1l,ref roar1b,n,88+75*fastShare,.85)*.26+Band(ref roar2l,ref roar2b,n,310+460*fastShare,1.05)*.22;roll*=Math.Pow(fastShare,1.25)*(1+wind*9);
                // ---- Joints: every axle in its turn ----
                place+=v/rate;if(place>1e6)place-=1e6;double knock=0;for(int k=0;k<axles.Length;k++){double q=(place+axles[k]+400)/Joint,f=q-Math.Floor(q);if(f<before[k]&&v>.3){int s=thumps++%ages.Length;ages[s]=0;strengths[s]=near[k]*(.25+.75*share);tones[s]=1+.06*R();}before[k]=f;}
                clickLow+=(n-clickLow)*.12;for(int k=0;k<ages.Length;k++){double t=ages[k];if(t>.4)continue;ages[k]+=1/rate;double q=tones[k];knock+=strengths[k]*(Math.Sin(2*Math.PI*64*q*t)*Math.Exp(-t*19)*1.0+Math.Sin(2*Math.PI*171*q*t)*Math.Exp(-t*34)*.55+Math.Sin(2*Math.PI*640*q*t)*Math.Exp(-t*46)*.10*inside+clickLow*2.2*Math.Exp(-t*60)+(n-air)*.34*Math.Exp(-t*190));}
                // ---- Brakes and bends ----
                double rub=pull<0?Math.Exp(-Math.Pow((v-1.7)/1.5,2))*Math.Min(1,-pull/.6)*Math.Min(1,v*2):0;singer+=(1720+130*v+40*Math.Sin(place*3))/rate;singer-=Math.Floor(singer);cry+=(R()-cry)*.0006;double brake=rub*(Math.Sin(2*Math.PI*singer)*(.10+cry*2.2)+Band(ref hissL,ref hissB,n,2700,.5)*.10);
                double turn=Math.Max(0,Math.Min(1,(bend-.012)/.010))*Math.Min(1,Math.Max(0,(v-5)/8));press+=(R()-press)*.00012;double howl=Math.Max(0,press*42+.10)*turn;squeal+=(2480+260*press*30)/rate;squeal-=Math.Floor(squeal);squealTwo+=(3710+300*press*30)/rate;squealTwo-=Math.Floor(squealTwo);
                double flange=howl*(Math.Sin(2*Math.PI*squeal)*.10+Math.Sin(2*Math.PI*squealTwo)*.05)+turn*Band(ref squealL,ref squealB,n,2100,.8)*.035;
                // ---- Rails worn into waves: they howl in stretches, higher as it goes faster ----
                double worn=Band(ref wornL,ref wornB,n,Math.Max(60,v/.046),.10)*Math.Pow(share,1.6)*Math.Max(0,Math.Sin(place/41)+.25)*.055;leak+=(n-air-leak)*.5;double windows=leak*Math.Pow(share,2.2)*.13;
                // ---- The compressor fills the brakes again, mostly while it stands ----
                pump+=1/rate;if(pump>31)pump-=31;double works=pump<13?Math.Min(1,pump*2)*Math.Min(1,(13-pump)*3):0;pumpSoft+=(works-pumpSoft)*slow;pumpWave+=(24.4+.5*pumpSoft)/rate;pumpWave-=Math.Floor(pumpWave);double beat=.5+.5*Math.Sin(2*Math.PI*pumpWave),air_=pumpSoft*(1-.75*share)*(Math.Sin(4*Math.PI*pumpWave)*.055+Math.Sin(6*Math.PI*pumpWave)*.030+Math.Sin(10*Math.PI*pumpWave)*.014+(air-red)*.10*beat*beat);
                // ---- The air it pushes through the tunnel, felt before it is there ----
                gust+=(R()-gust)*.0004;double push=share*Math.Exp(-Math.Pow(Math.Max(0,away-4)/75,2))*(1-inside),blow=Band(ref gustL,ref gustB,n,190+260*push+gust*900,.75)*push*(.20+gust*3);
                // ---- People on the platform: many voices, no words ----
                double chat=0;if(hall>.01){for(int k=0;k<talkWave.Length;k++){talkNext[k]-=1/rate;if(talkNext[k]<=0){talkNext[k]=.09+.17*Math.Abs(R());bool quiet=R()<-.35;if(quiet)talkNext[k]+=.7*Math.Abs(R());talkGoal[k]=quiet?0:.35+.65*Math.Abs(R());double middle=k%2==0?125:208;talkPitch[k]+=(middle*(1+.16*R())-talkPitch[k])*.5;}talkLoud[k]+=(talkGoal[k]-talkLoud[k])*20/rate;talkWave[k]+=talkPitch[k]/rate;talkWave[k]-=Math.Floor(talkWave[k]);chat+=(1-2*talkWave[k]+n*.35)*talkLoud[k];}
                    talkSoft+=(chat-talkSoft)*.16;chat=(Band(ref talkL,ref talkB,talkSoft,540,.45)*.6+Band(ref talkTwoL,ref talkTwoB,talkSoft,1450,.5)*.35)*.022;}
                // ---- What each place hears of it ----
                fanL+=(n-fanL)*.050;hum+=60/rate;hum-=Math.Floor(hum);double fans=fanL*.34+air*.030+Math.Sin(4*Math.PI*hum)*.016+Math.Sin(8*Math.PI*hum)*.007;
                double car=motor*.44+whine*.042+roll*.74+knock*.38+brake*.48+flange*.55+fans*.58+worn*.85+windows*1.35+air_*.45;
                double open=motor*.62+whine*.045+roll*.95+knock*.42+brake*.95+flange*.9+fans*.30+worn*1.5+air_;double gone=Math.Max(0,away);double cut=1-Math.Exp(-2*Math.PI*Math.Min(9000,7600/(1+gone/16)+90)/rate);farL+=(open-farL)*cut;farTwo+=(farL-farTwo)*cut;
                // Its rumble runs ahead of it through the tunnel.
                double ahead=red*2.2*share*.40/(1+Math.Pow(gone/120,2)),there=farTwo/(1+Math.Pow(gone/13,1.35))+ahead;
                double trainPart=loud*(car*inside+there*(1-inside)+blow),hallPart=hall*(fanL*.060+red*.055+Math.Sin(4*Math.PI*hum)*.002+chat),sound=trainPart+hallPart;
                // ---- Walls ----
                double echo=.12+.32*(1-inside),keep=.78+.09*(1-inside),l=0,r=0;for(int k=0;k<4;k++){var a=left[k];var b=right[k];int m=at[k]%a.Length,o=at[k+4]%b.Length;double x=a[m],y=b[o];softL[k]+=(x-softL[k])*.36;softR[k]+=(y-softR[k])*.36;a[m]=(float)(sound+softL[k]*keep+1e-20);b[o]=(float)(sound+softR[k]*keep+1e-20);at[k]=m+1;at[k+4]=o+1;l+=x;r+=y;}
                // Equal-power 3D stereo panning for exterior train sound so it clearly comes from the track's direction.
                double pan=Math.Max(-1,Math.Min(1,side))*(1-inside),rearDim=1-.28*Math.Max(0,Math.Min(1,behind))*(1-inside);
                double pL=Math.Sqrt(Math.Max(.03,.5*(1-pan*.90)))*1.41421356*rearDim,pR=Math.Sqrt(Math.Max(.03,.5*(1+pan*.90)))*1.41421356*rearDim;
                double dl=trainPart*pL+hallPart+l*.25*echo*(.65+.35*pL),dr=trainPart*pR+hallPart+r*.25*echo*(.65+.35*pR);dl=Math.Tanh(dl*1.5)*.72;dr=Math.Tanh(dr*1.5)*.72;
                if(channels==1)data[i]=(float)((dl+dr)*.5);else{data[i*channels]=(float)dl;data[i*channels+1]=(float)dr;for(int c=2;c<channels;c++)data[i*channels+c]=0;}
            }
        }
    }
    // The announcements of the trains and the stations, through the small loudspeakers of a ceiling and with the echo of the place.
    public static class TrainVoice
    {
        // How long the place goes on sounding after the last word.
        public static double Tail(bool station)=>station?.8:.25;
        public static float[] Shape(float[] said,int rate,bool station)
        {
            int n=said.Length,tail=(int)(rate*Tail(station));var data=new float[n+tail];Array.Copy(said,data,n);
            double low=0,lowTwo=0,high=0,highTwo=0,floor=1-Math.Exp(-2*Math.PI*210/rate),roof=1-Math.Exp(-2*Math.PI*5200/rate),body=0,band=0,g=2*Math.Sin(Math.PI*2300/rate);
            for(int i=0;i<data.Length;i++){double v=data[i];low+=(v-low)*floor;v-=low;lowTwo+=(v-lowTwo)*floor;v-=lowTwo;body+=g*band;band+=g*(v-body-.9*band);v+=band*.55;high+=(v-high)*roof;highTwo+=(high-highTwo)*roof;data[i]=(float)Math.Tanh(highTwo*2.1);}
            TrainSounds.Echo(data,rate,station?.30f:.07f);float peak=1e-5f;foreach(float v in data)peak=Math.Max(peak,Math.Abs(v));for(int i=0;i<data.Length;i++)data[i]*=.86f/peak*Math.Min(1,(data.Length-1-i)/(rate*.05f));return data;
        }
    }
}
