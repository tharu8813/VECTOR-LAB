using System;
using System.Globalization;
using UnityEngine;
using VectorLab.Research;
using Debug=UnityEngine.Debug;

namespace VectorLab
{
    // Direction, distance, passing cars, windows, houses and tunnels, against what physics says.
    public static class DrivingPlaceChecks
    {
        private const int Rate=48000;
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Sound places: "+message);}
        private static string F(FormattableString s)=>s.ToString(CultureInfo.InvariantCulture);
        private static DrivingSynth.State Still=>new DrivingSynth.State{Active=true,Cylinders=6,HeadUp=1.1};
        // Left and right after the given time to settle.
        private static (float[] L,float[] R) Play(DrivingSynth.State state,double seconds=1,double settle=1,Action<DrivingSynth> start=null)
        {
            var synth=new DrivingSynth(Rate);synth.Set(state);var block=new float[480*2];for(int i=0;i<settle*100;i++)synth.Fill(block,2);
            start?.Invoke(synth);int n=(int)(seconds*Rate);var l=new float[n];var r=new float[n];
            for(int at=0;at<n;at+=480){synth.Fill(block,2);for(int i=0;i<480&&at+i<n;i++){l[at+i]=block[2*i];r[at+i]=block[2*i+1];}}
            return(l,r);
        }
        private static double Loud(float[] x,int from=0,int to=-1){double e=0;if(to<0)to=x.Length;for(int i=from;i<to;i++)e+=x[i]*x[i];return Math.Sqrt(e/(to-from));}
        private static double Db(double ratio)=>20*Math.Log10(ratio);
        private static double Tone(float[] x,double hertz)
        {double s=0,c=0;for(int i=0;i<x.Length;i++){double a=2*Math.PI*hertz*i/Rate,w=.5-.5*Math.Cos(2*Math.PI*i/x.Length);s+=w*x[i]*Math.Sin(a);c+=w*x[i]*Math.Cos(a);}return Math.Sqrt(s*s+c*c);}
        // Samples by which the right ear is later, by the best match of the two.
        private static int Later(float[] l,float[] r,int from,int n)
        {double best=double.MinValue;int at=0;for(int d=-48;d<=48;d++){double e=0;for(int i=from;i<from+n;i++)e+=l[i]*r[i+d];if(e>best){best=e;at=d;}}return at;}
        // A sharp crack with everything in it.
        private static float[] Crack(int quiet=0){var x=new float[quiet+96];uint seed=7;for(int i=0;i<96;i++){unchecked{seed=1664525u*seed+1013904223u;}x[quiet+i]=(float)(((seed>>8)/8388607.5-1)*Math.Exp(-i/18.0));}return x;}
        public static void Run()
        {
            var log=new string[6];
            System.Threading.Tasks.Parallel.Invoke(new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=3},()=>log[0]=Directions(),()=>log[1]=Passing(),()=>log[2]=Windows(),()=>log[3]=Walls(),()=>log[4]=Tunnel(),()=>log[5]=Around());
            Debug.Log("VECTOR LAB SOUND PLACES PASS | "+string.Join(" | ",log));
        }
        // The click of the indicators against everything else, above 1.5 kHz, where it is heard.
        public static void Relay()
        {
            string text="";
            foreach(var (name,speed,rpm,inside,least) in new[]{("standing, driver's seat",0.0,800.0,1.0,12.0),("50 km/h, driver's seat",13.9,2000,1,6),("standing, from outside",0,800,0,8),("50 km/h, from outside",13.9,2000,0,3)})
            {
                var state=Still;state.Speed=speed;state.Rpm=rpm;state.Load=speed>0?.25:0;state.Wheels=true;for(int i=0;i<4;i++)state.ContactAt[i]=1;state.Contact=1;state.Inside=inside;if(inside<.5){state.HeadAhead=-5.5;state.HeadUp=1.8;}
                double Click(double gain,RefinedDrivingSound.Kind kind){var clip=RefinedDrivingSound.Generate(kind);var (l,r)=Play(state,.05,2,s=>{if(gain>0)s.Strike(clip,gain,1,new DrivingSynth.Place(-.36,.6),within:true);});return Math.Sqrt(High(l)*High(l)+High(r)*High(r));}
                double rest=Click(0,RefinedDrivingSound.Kind.RelayOn),gain=RefinedDrivingSound.RelayGain(inside);double on=Db(Click(gain,RefinedDrivingSound.Kind.RelayOn)/rest),off=Db(Click(gain,RefinedDrivingSound.Kind.RelayOff)/rest),was=Db(Click(.14,RefinedDrivingSound.Kind.RelayOn)/rest);
                text+=F($" | {name}: on {on:F1}, off {off:F1} dB over the rest, before {was:F1}");Require(on>least&&off>least,F($"Heard {name}: {on:F1} {off:F1}"));
            }
            Debug.Log("VECTOR LAB RELAY PASS"+text);
        }
        // What is above 1.5 kHz: four steps, so that the deep part does not leak in.
        private static double High(float[] x){double e=0;var low=new double[4];for(int i=0;i<x.Length;i++){double h=x[i];for(int k=0;k<4;k++){low[k]+=(h-low[k])*.2;h-=low[k];}e+=h*h;}return Math.Sqrt(e/x.Length);}
        private static string Directions()
        {
            var crack=Crack(100);double[] side=new double[4];int[] late=new int[4];
            for(int w=0;w<4;w++){var at=DrivingSynth.Wheel(w);var (l,r)=Play(Still,.1,.5,s=>s.Strike(crack,1,1,at));side[w]=Db(Loud(r)/Loud(l));late[w]=Later(l,r,60,1500);}
            for(int w=0;w<4;w++)Require(((w&1)==0?-1:1)*side[w]>2&&((w&1)==0?1:-1)*late[w]>4&&Math.Abs(late[w])<=(int)Math.Ceiling(DrivingSynth.EarDelay*Rate),F($"Wheel {w}: right ear {side[w]:+0.0;-0.0} dB, {late[w]*1000.0/Rate:+0.00;-0.00} ms later"));
            Require(Math.Abs(side[0]+side[1])<.3&&Math.Abs(side[2]+side[3])<.3,"Both sides are alike");
            // Turning the head to the right brings the engine to the left ear.
            var idle=Still;idle.Rpm=850;idle.Look=Math.PI/2;var (tl,tr)=Play(idle);idle.Look=0;var (sl,sr)=Play(idle);// The valve gear is the high part, and it sits in front; the pipe at the back now comes from the right.
            double turned=Db(High(tl)/High(tr)),straight=Db(High(sl)/High(sr));Require(turned>1.5&&Math.Abs(straight)<1,F($"The engine stays in front of the car when the head turns: {turned:F1} dB, before {straight:F1}"));
            // Behind the car the exhaust, before it the intake and the valve gear.
            var pull=Still;pull.Rpm=3000;pull.Load=1;pull.HeadAhead=-7;var (back,_)=Play(pull);pull.HeadAhead=7;var (ahead,_)=Play(pull);double low=Tone(back,150)/Tone(ahead,150),level=Db(Loud(back)/Loud(ahead));Require(low>1.05,F($"More exhaust note behind the car: {low:F2}"));Require(Math.Abs(level)<4,"Walking round changes the colour more than the loudness");
            // One wheel sliding is heard there.
            var skid=Still;skid.Speed=12;skid.Wheels=true;for(int i=0;i<4;i++)skid.ContactAt[i]=1;skid.SlideAt[1]=1;var (kl,kr)=Play(skid);Require(Loud(kr)>1.2*Loud(kl),"The front right tyre squeals on the right");
            // What was struck before a pause is not heard after it.
            var paused=new DrivingSynth(Rate);paused.Set(Still);var block=new float[960];for(int i=0;i<50;i++)paused.Fill(block,2);paused.Set(default);paused.Strike(crack,1,1,DrivingSynth.Dash);paused.Hush();for(int i=0;i<60;i++)paused.Fill(block,2);paused.Set(Still);double left=0;for(int i=0;i<20;i++){paused.Fill(block,2);left=Math.Max(left,Loud(block));}Require(left<1e-4,"Nothing left over after a pause: "+left);
            return F($"wheels {side[0]:F1}/{side[1]:F1}/{side[2]:F1}/{side[3]:F1} dB to the right, {late[0]*1000.0/Rate:F2}/{late[1]*1000.0/Rate:F2} ms, exhaust behind x{low:F2}");
        }
        private static string Passing()
        {
            foreach(double angle in new[]{0.0,Math.PI})
            {
                var src=Still;src.Look=angle;src.NearA=new DrivingSynth.Passer{Id=1,Right=5,Speed=14};
                var (leftEar,rightEar)=Play(src,2,2);
                Require(Db(Loud(rightEar)/Loud(leftEar))*(angle==0?1:-1)>2,"Traffic follows camera rotation");
            }
            // Twice as far is 6 dB less, for a small source in the open.
            double At(double metres){var s=Still;s.NearA=new DrivingSynth.Passer{Id=1,Right=0,Ahead=metres,Speed=14};var (l,_)=Play(s,2,2);return Loud(l);}
            double a=At(10),b=At(20),c=At(40),first=Db(a/b),second=Db(b/c);Require(Math.Abs(first-6.02)<1&&Math.Abs(second-6.02)<1.6,F($"Twice the distance: {first:F1} and {second:F1} dB"));
            // The note under its bonnet comes higher on the way here and lower on the way off.
            double Pitch(double closing)
            {
                var s=Still;s.NearA=new DrivingSynth.Passer{Id=1,Ahead=8,Speed=14,Closing=closing};var (l,_)=Play(s,2,3);double best=0,at=0;for(double f=30;f<70;f+=.1){double t=Tone(l,f);if(t>best){best=t;at=f;}}return at;
            }
            double here=Pitch(28),off=Pitch(-28),measured=here/off,right=(343+28.0)/(343-28);Require(Math.Abs(measured/right-1)<.01,F($"Doppler {measured:F3}, {right:F3}"));
            // Oncoming on the left: from the front to the left ear and away behind, loudest beside us.
            var synth=new DrivingSynth(Rate);var block=new float[960];double most=0,when=0,balance=0,jump=0,last=0;synth.Set(Still);for(int i=0;i<150;i++)synth.Fill(block,2);
            for(int i=0;i<600;i++)
            {
                double t=i*.01-3,z=-28*t;double d=Math.Sqrt(12.25+z*z);var s=Still;s.NearA=new DrivingSynth.Passer{Id=5,Right=-3.5,Ahead=z,Speed=14,Closing=28*z/d};synth.Set(s);synth.Fill(block,2);
                double e=0,l=0,r=0;for(int k=0;k<480;k++){l+=block[2*k]*block[2*k];r+=block[2*k+1]*block[2*k+1];if(i>0)jump=Math.Max(jump,Math.Abs(block[2*k]-last));last=block[2*k];}e=l+r;if(e>most){most=e;when=t;balance=Db(Math.Sqrt(l/r));}
            }
            Require(Math.Abs(when)<.25&&balance>2,F($"Loudest at {when:F2} s, {balance:F1} dB to the left"));Require(jump<.2,"Passes without a click: "+jump);
            return F($"doubling the distance {first:F1}/{second:F1} dB (6.0), Doppler {measured:F3} ({right:F3}), beside us {balance:F1} dB to the left");
        }
        private static string Windows()
        {
            var s=Still;s.Rpm=2400;s.Load=.3;s.Speed=16;s.Contact=1;s.HeadRight=-.36;s.HeadAhead=-.12;var (_,_)=(0,0);var (outL,_)=Play(s);s.Inside=1;var (shutL,shutR)=Play(s);s.OpenLeft=1;var (openL,openR)=Play(s);s.OpenLeft=0;s.OpenRight=1;var (farL,farR)=Play(s);
            double shut=Db(High(shutL)/High(outL)),open=Db(High(openL)/High(shutL)),own=Db(High(openL)/High(openR))-Db(High(shutL)/High(shutR)),other=Db(High(farR)/High(farL))-Db(High(shutR)/High(shutL));
            Require(shut<-6&&open>4&&own>1&&other>1&&High(openL)<High(outL)*1.6,F($"Shut {shut:F1} dB, opened {open:F1} dB, own side {own:F1}, other side {other:F1}"));
            return F($"shut windows {shut:F1} dB above 1.5 kHz, one open {open:+0.0} dB (assumed values)");
        }
        private static string Walls()
        {
            var crack=Crack();string all="";double[] loud=new double[3];int n=0;
            foreach(double metres in new[]{5.0,10,20})
            {
                var s=Still;s.WallLeft=metres;var (wl,_)=Play(s,.4,2.5,x=>x.Strike(crack,1,1,new DrivingSynth.Place(0,0)));s.WallLeft=0;var (pl,_)=Play(s,.4,2.5,x=>x.Strike(crack,1,1,new DrivingSynth.Place(0,0)));
                // The echo is the only difference.
                int from=-1;double most=0;for(int i=0;i<wl.Length;i++)most=Math.Max(most,Math.Abs(wl[i]-pl[i]));for(int i=0;i<wl.Length&&from<0;i++)if(Math.Abs(wl[i]-pl[i])>.15*most)from=i;loud[n++]=most;
                double ms=from*1000.0/Rate,right=2*metres/343*1000;Require(Math.Abs(ms-right)<1.2,F($"House at {metres} m answers after {ms:F1} ms, {right:F1}"));all+=F($" {metres:F0} m {ms:F1} ms ({right:F1})");
            }
            Require(loud[0]>1.4*loud[1]&&loud[1]>1.4*loud[2],"Farther houses answer softer");
            return "houses answer after"+all;
        }
        private static string Tunnel()
        {
            var s=Still;s.Tunnel=1;var (l,_)=Play(s,2.5,4,x=>x.Strike(Crack(),2,1,new DrivingSynth.Place(0,0)));
            // Energy still to come, and how fast it goes from -5 to -25 dB.
            double sum=0;var rest=new double[l.Length];for(int i=l.Length-1;i>=0;i--){sum+=l[i]*l[i];rest[i]=sum;}int first=(int)(.03*Rate),a=0,b=0;for(int i=first;i<l.Length;i++){double d=10*Math.Log10(rest[i]/rest[first]);if(a==0&&d<-5)a=i;if(b==0&&d<-25){b=i;break;}}
            double seconds=3.0*(b-a)/Rate;Require(b>0&&Math.Abs(seconds/DrivingSynth.TunnelSeconds-1)<.3,F($"Falls by 60 dB in {seconds:F2} s"));
            s.Tunnel=0;var (dry,_)=Play(s,1,1,x=>x.Strike(Crack(),2,1,new DrivingSynth.Place(0,0)));Require(Loud(dry,24000)<1e-5&&Loud(l,24000,48000)>1e-4,"Only a tunnel rings on");
            return F($"tunnel {seconds:F2} s ({DrivingSynth.TunnelSeconds:F1} assumed)");
        }
        // What the listener finds around him.
        private static string Around()
        {
            var boxes=new[]{new StaticBoxContact(new Vector3(-12,0,-5),new Vector3(-9,4,5)),new StaticBoxContact(new Vector3(4,0,-5),new Vector3(5,.9f,5))};var ear=new Vector3(0,1.2f,0);
            Require(Math.Abs(DrivingListener.Wall(boxes,ear,new Vector3(-1,0,0))-9)<1e-4&&DrivingListener.Wall(boxes,ear,new Vector3(1,0,0))==0&&DrivingListener.Wall(boxes,ear+new Vector3(0,0,9),new Vector3(-1,0,0))==0,"Walls of a map, not its barriers");
            var city=new CityLife();var listen=new DrivingListener();var center=new Vector3(0,.6f,-40);int swaps=0,seen=0,walls=0;int[] ids=new int[3];double worst=0;
            for(int i=0;i<1200;i++)
            {
                city.Step();var s=Still;listen.Surround(ref s,city,null,center+Vector3.up,Vector3.zero,center,Vector3.forward);if(s.WallLeft>0&&s.WallRight>0)walls++;
                var near=new[]{s.NearA,s.NearB,s.NearC};for(int k=0;k<3;k++){if(near[k].Id!=ids[k]){swaps++;ids[k]=near[k].Id;}if(near[k].Id==0)continue;seen++;for(int m=0;m<k;m++)Require(near[m].Id!=near[k].Id,"Nobody is heard twice");Require(Math.Abs(near[k].Closing)<=near[k].Speed+1e-6,"Nobody comes nearer faster than he drives");}
                // The nearest car that drives is always among them.
                double best=1e9;foreach(var c in city.Cars)if(!c.Parked){double dx=c.Body.Position.X-center.x,dz=c.Body.Position.Z-center.z;best=Math.Min(best,Math.Sqrt(dx*dx+dz*dz));}double mine=1e9;foreach(var p in near)if(p.Id!=0)mine=Math.Min(mine,Math.Sqrt(p.Right*p.Right+p.Ahead*p.Ahead));if(best<60)worst=Math.Max(worst,mine-best);
            }
            Require(seen>0&&swaps<seen/8&&worst<3,F($"Cars around: {seen} heard, {swaps} changes, nearest missed by {worst:F1} m"));
            return F($"town: {swaps} changes among {seen/1200.0:F1} cars in 30 s, walls on both sides {walls/12.0:F0} % of the time");
        }
    }
}
