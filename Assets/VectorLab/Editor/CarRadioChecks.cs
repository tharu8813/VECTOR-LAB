using System;
using System.Collections.Generic;
using VectorLab.Research;

namespace VectorLab
{
    // The radio without the internet: lists, packets, stations and how it sounds in and outside the car.
    public static class CarRadioChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("Car radio: "+message);}
        private sealed class Note : IRadioSource
        {
            public readonly string Address;public bool Gone;private double at;
            public Note(string address){Address=address;}
            public RadioStream.Condition Now=>RadioStream.Condition.Playing;
            public bool Read(float[] left,float[] right,int count,double rate)
            {for(int i=0;i<count;i++){at+=1/rate;left[i]=(float)(.12*Math.Sin(at*2*Math.PI*300)+.12*Math.Sin(at*2*Math.PI*3000));right[i]=left[i];}return true;}
            public void Dispose()=>Gone=true;
        }
        private static byte[] Frame(int body,byte fill)
        {
            int length=body+7;var f=new byte[length];f[0]=0xFF;f[1]=0xF1;f[2]=1<<6|4<<2;f[3]=(byte)(2<<6|length>>11);f[4]=(byte)(length>>3);f[5]=(byte)((length&7)<<5|31);f[6]=0xFC;
            for(int i=7;i<length;i++)f[i]=fill;return f;
        }
        public static void Run()
        {
            // Lists of pieces.
            var from=new Uri("https://radio.test/live/list.m3u8");
            var top=RadioPlaylist.Parse("#EXTM3U\n#EXT-X-STREAM-INF:BANDWIDTH=414000\nbig.m3u8\n#EXT-X-STREAM-INF:AVERAGE-BANDWIDTH=9,BANDWIDTH=96000\nsmall.m3u8\n",from);
            Require(top.Better=="https://radio.test/live/small.m3u8"&&top.Pieces.Count==0,"The leanest choice: "+top.Better);
            var list=RadioPlaylist.Parse("#EXTM3U\r\n#EXT-X-TARGETDURATION:4\r\n#EXT-X-MEDIA-SEQUENCE:159821\r\n#EXTINF:4,\r\na.ts\r\n#EXTINF:4,\r\n/b.ts\r\nfile:///C:/secret\r\n",from);
            Require(list.First==159821&&list.Target==4&&list.Pieces.Count==2&&list.Pieces[1]=="https://radio.test/b.ts"&&!list.Boxed,"Pieces in order, and only from the web");
            Require(RadioPlaylist.Parse("#EXTM3U\n#EXT-X-MAP:URI=\"i.mp4\"\na.m4s",from).Boxed,"A kind that cannot be played is noticed");
            bool refused=false;try{RadioPlaylist.Parse("<html>",from);}catch(FormatException){refused=true;}Require(refused,"A page is no playlist");
            // Frames, cut in two and with rubbish between.
            var bytes=new List<byte>{1,2,0xFF,3};bytes.AddRange(Frame(200,5));bytes.AddRange(Frame(90,6));bytes.AddRange(Frame(300,7));var all=bytes.ToArray();int at=0,seen=0;
            while(AdtsFrames.Next(all,all.Length-20,ref at,out int start,out int count,out int hz,out int channels,out int kind)){seen++;Require(hz==44100&&channels==2&&kind==2&&all[start]==(seen==1?5:6)&&count==(seen==1?200:90),"Frame "+seen);}
            Require(seen==2&&all.Length-at==307,"The unfinished frame waits: "+seen+" "+(all.Length-at));
            // A transport stream with a table, sound and pictures.
            byte[] Packet(int id,bool first,byte[] body)
            {
                var p=new byte[188];p[0]=0x47;p[1]=(byte)((first?64:0)|id>>8);p[2]=(byte)id;int gap=184-body.Length;p[3]=(byte)(gap>0?0x30:0x10);
                if(gap>0){p[4]=(byte)(gap-1);for(int i=1;i<gap;i++)p[4+i]=i==1?(byte)0:(byte)0xFF;}Buffer.BlockCopy(body,0,p,188-body.Length,body.Length);return p;
            }
            byte[] Table(params byte[] entries){var t=new byte[entries.Length+13];t[2]=0xB0;t[3]=(byte)(entries.Length+9);Buffer.BlockCopy(entries,0,t,9,entries.Length);return t;}
            var stream=new List<byte>();stream.AddRange(Packet(0,true,Table(0,1,0xE1,0)));stream.AddRange(Packet(256,true,Table(0xE1,1,0xF0,0,0x1B,0xE1,1,0xF0,0,0x0F,0xE1,2,0xF0,0)));
            var head=new byte[]{0,0,1,0xC0,0,0,0x80,0x80,5,0,0,0,0,0};var sound=Frame(150,9);var pes=new byte[head.Length+sound.Length];head.CopyTo(pes,0);sound.CopyTo(pes,head.Length);
            stream.AddRange(Packet(257,true,new byte[184]));stream.AddRange(Packet(258,true,pes));stream.AddRange(Packet(258,false,Frame(100,8)));var ts=stream.ToArray();
            Require(TransportSound.Is(ts,ts.Length),"Known as a transport stream");var got=TransportSound.Extract(ts,ts.Length,out int length);at=0;seen=0;
            while(AdtsFrames.Next(got,length,ref at,out int s0,out int c0,out _,out _,out _)){seen++;Require(got[s0]==(seen==1?9:8)&&c0==(seen==1?150:100),"Sound out of the stream "+seen);}
            Require(seen==2&&length==157+107,"Only the sound comes out: "+seen+", "+length);
            // Broken data must never throw.
            var luck=new Random(7);for(int turn=0;turn<300;turn++)
            {var junk=(byte[])ts.Clone();for(int i=0;i<40;i++)junk[luck.Next(junk.Length)]=(byte)luck.Next(256);for(int i=0;i<junk.Length;i+=188)junk[i]=0x47;var o=TransportSound.Extract(junk,junk.Length,out int n);at=0;while(AdtsFrames.Next(o,n,ref at,out _,out _,out _,out _,out _)){}}
            // Stations.
            var addresses=new HashSet<string>();foreach(var x in CarRadio.Known)Require(addresses.Add(x.Address)&&Uri.TryCreate(x.Address,UriKind.Absolute,out _)&&x.Korean!=""&&x.English!=""&&!x.Address.Contains("token")&&!x.Address.Contains("Policy="),"Station "+x.English);
            var own=CarRadio.Parse("# mine\nMy station | https://a.test/live.m3u8\nbad line\nfile | file:///C:/x\n | https://b.test/\n");Require(own.Count==1&&own[0].Korean=="My station","Own stations: "+own.Count);
            var opened=new List<Note>();var radio=new CarRadio(a=>{var n=new Note(a);opened.Add(n);return n;});
            for(int i=0;i<60;i++)radio.Step(.1,true);Require(opened.Count==0,"Off means no connection at all");
            radio.Press();radio.Step(.1,true);Require(opened.Count==1&&radio.Speaking,"On");
            for(int i=0;i<4;i++){radio.Turn(1);radio.Step(.1,true);}Require(opened.Count==1&&opened[0].Gone,"Turning past stations calls none of them");
            for(int i=0;i<8;i++)radio.Step(.1,true);Require(opened.Count==2&&opened[1].Address==CarRadio.Known[4].Address,"The one that is left on comes");
            radio.Step(.1,false);Require(opened[1].Gone&&!radio.Speaking&&radio.On,"Silent without power");radio.Step(.1,true);Require(opened.Count==3,"Back with the power");
            radio.Turn(-5);Require(radio.Index==CarRadio.Known.Length-1,"Around the end");radio.Pick(CarRadio.Known[2].Address);Require(radio.Index==2,"The last station is kept");
            // In the car clear, beside it with shut windows dull, with an open one more of it, far away less.
            double[] Hear(double inside,double open,double away,double volume)
            {
                var synth=new DrivingSynth(48000){Station=new Note("").Read};synth.Set(new DrivingSynth.State{Active=true,Rpm=0,Inside=inside,OpenLeft=open,Away=away,Radio=volume,HeadRight=inside>0?-.36:-2.5});
                var plain=new DrivingSynth(48000);plain.Set(new DrivingSynth.State{Active=true,Rpm=0,Inside=inside,OpenLeft=open,Away=away,HeadRight=inside>0?-.36:-2.5});
                var a=new float[2048];var b=new float[2048];double c1=0,s1=0,c2=0,s2=0;long n=0;
                for(int k=0;k<140;k++)
                {
                    synth.Fill(a,2);plain.Fill(b,2);if(k<70)continue;
                    for(int i=0;i<1024;i++,n++){double d=a[2*i]-b[2*i],p=n*2*Math.PI*300/48000,q=n*2*Math.PI*3000/48000;c1+=d*Math.Cos(p);s1+=d*Math.Sin(p);c2+=d*Math.Cos(q);s2+=d*Math.Sin(q);}
                }
                return new[]{2*Math.Sqrt(c1*c1+s1*s1)/n,2*Math.Sqrt(c2*c2+s2*s2)/n};
            }
            var none=Hear(1,0,0,0);Require(none[0]==0&&none[1]==0,"Off changes nothing");
            var seat=Hear(1,0,0,.6);var quiet=Hear(1,0,0,.2);var shut=Hear(0,0,0,.6);var ajar=Hear(0,1,0,.6);var far=Hear(0,1,.8,.6);
            string all_=FormattableString.Invariant($"seat {seat[0]:F3}/{seat[1]:F3}, low volume {quiet[0]:F3}, outside shut {shut[0]:F4}/{shut[1]:F4}, open {ajar[0]:F4}/{ajar[1]:F4}, far {far[0]:F4}");
            Require(seat[0]>.03&&seat[1]>seat[0]*.6,"Clear in the car: "+all_);Require(quiet[0]<seat[0]*.5,"The knob works: "+all_);
            Require(shut[0]<seat[0]*.5&&shut[1]<shut[0]*.35,"Dull through shut windows: "+all_);Require(ajar[1]>shut[1]*2,"An open window lets it out: "+all_);Require(far[0]<ajar[0]*.5,"Less from far away: "+all_);
            UnityEngine.Debug.Log("VECTOR LAB CAR RADIO PASS | "+all_);
        }
    }
}
