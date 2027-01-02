using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;

namespace VectorLab.Research
{
    // Sound and pictures out of the pieces of a television broadcast, each with the time it belongs to.
    public sealed class TransportPicture
    {
        public struct Coded { public byte[] Data;public double Time;public bool Key; }
        public readonly List<Coded> Pictures=new List<Coded>();
        public byte[] Sound=new byte[0];public int SoundLength;
        // Seconds of the first sound; less than zero when there is none.
        public double SoundTime=-1;
        private const int Packet=TransportSound.Packet;
        public static TransportPicture Read(byte[] data,int count)
        {
            var all=new TransportPicture{Sound=new byte[count]};int tables=-1,sound=-1,sight=-1;var picture=new byte[256*1024];int filled=0;double time=-1;bool open=false;
            void Finish()
            {
                if(open&&filled>0&&time>=0){var own=new byte[filled];Buffer.BlockCopy(picture,0,own,0,filled);all.Pictures.Add(new Coded{Data=own,Time=time,Key=IsKey(own)});}
                filled=0;
            }
            for(int at=0;at+Packet<=count;at+=Packet)
            {
                if(data[at]!=0x47)continue;
                int id=(data[at+1]&31)<<8|data[at+2];bool first=(data[at+1]&64)!=0;int fields=data[at+3]>>4&3,p=at+4,end=at+Packet;
                if((fields&2)!=0)p+=1+data[p];if((fields&1)==0||p>=end)continue;
                if(first&&(id==0||id==tables))
                {
                    p+=1+data[p];if(p+12>end)continue;int stop=Math.Min(end,p+3+((data[p+1]&15)<<8|data[p+2])-4);
                    if(id==0){for(int i=p+8;i+4<=stop;i+=4)if((data[i]<<8|data[i+1])!=0){tables=(data[i+2]&31)<<8|data[i+3];break;}}
                    else for(int i=p+12+((data[p+10]&15)<<8|data[p+11]);i+5<=stop;i+=5+((data[i+3]&15)<<8|data[i+4]))
                    {int pid=(data[i+1]&31)<<8|data[i+2];if(data[i]==0x0F&&sound<0)sound=pid;else if(data[i]==0x1B&&sight<0)sight=pid;}
                    continue;
                }
                bool seen=id==sight;if(!seen&&id!=sound)continue;
                if(first)
                {
                    if(seen){Finish();open=false;}
                    if(p+9>end||data[p]!=0||data[p+1]!=0||data[p+2]!=1)continue;double stamp=-1;
                    if((data[p+7]&128)!=0&&p+14<=end)stamp=((long)(data[p+9]>>1&7)<<30|(long)data[p+10]<<22|(long)(data[p+11]>>1)<<15|(long)data[p+12]<<7|(long)(data[p+13]>>1))/90000.0;
                    p+=9+data[p+8];if(seen){open=true;time=stamp;}else if(all.SoundTime<0)all.SoundTime=stamp;
                }
                if(p>=end)continue;int n=end-p;
                if(!seen){Buffer.BlockCopy(data,p,all.Sound,all.SoundLength,n);all.SoundLength+=n;}
                else if(open){if(filled+n>picture.Length)Array.Resize(ref picture,picture.Length*2);Buffer.BlockCopy(data,p,picture,filled,n);filled+=n;}
            }
            Finish();return all;
        }
        // Whether pictures can begin here: a whole one, or the numbers that come before it.
        private static bool IsKey(byte[] d)
        {
            int until=Math.Min(d.Length-3,4096);
            for(int i=0;i<until;i++)if(d[i]==0&&d[i+1]==0&&d[i+2]==1){int kind=d[i+3]&31;if(kind==5||kind==7)return true;if(kind==1)return false;}
            return false;
        }
    }
    // A live television broadcast: its sound like the radio's, and the picture that belongs to the sound just heard.
    // One thread fetches and takes apart, another turns coded pictures into plain ones, only a few ahead.
    public sealed class TvStream : IRadioSource
    {
        private const int Seconds=45,Largest=24<<20,AheadPictures=10,Waiting=2400;
        private const double Ahead=2.5;
        private static readonly HttpClient client=Make();
        private static HttpClient Make(){var c=new HttpClient{Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=Largest};c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent","VectorLab-Radio/1");return c;}
        private readonly object gate=new object(),frames=new object();
        private readonly CancellationTokenSource stop=new CancellationTokenSource();
        private int threads=2;
        private readonly string address;
        private float[] store;private int rate;private long written;private double taken;private bool filling=true;
        // Which second of the broadcast a sample belongs to.
        private double anchorTime;private long anchorAt;
        private readonly Queue<TransportPicture.Coded> coded=new Queue<TransportPicture.Coded>();
        private readonly Queue<VideoFrame> done=new Queue<VideoFrame>();
        private readonly Stack<VideoFrame> spare=new Stack<VideoFrame>();
        private VideoFrame shown;private int number;
        private volatile RadioStream.Condition condition=RadioStream.Condition.Tuning;
        private volatile bool watched=true;
        public RadioStream.Condition Now=>condition;
        public string Trouble { get; private set; }
        // Nobody looks: the sound goes on, the pictures are left alone until somebody does.
        public bool Watched { get=>watched;set=>watched=value; }
        public int Decoded { get; private set; }
        public TvStream(string address)
        {
            this.address=address;new Thread(Run){IsBackground=true,Name="Television"}.Start();new Thread(Look){IsBackground=true,Name="Television pictures",Priority=ThreadPriority.BelowNormal}.Start();
        }
        // Seconds of the broadcast that are being heard.
        public double Clock{get{lock(gate)return rate==0||filling?-1:anchorTime+(taken-anchorAt)/rate;}}
        private void Run()
        {
            AacDecoder decoder=null;int failures=0;string list=null;long next=-1;var rest=new byte[0];
            try
            {
                while(!stop.IsCancellationRequested)
                {
                    double pause=1;
                    try
                    {
                        RadioPlaylist Get(string at)=>RadioPlaylist.Parse(System.Text.Encoding.UTF8.GetString(RadioFetch.Get(client,at,stop.Token)),new Uri(at),PictureRate);
                        if(list==null){list=address;next=-1;for(int i=0;i<3;i++){var top=Get(list);if(top.Better==null)break;list=top.Better;}}
                        var now=Get(list);if(now.Boxed)throw new NotSupportedException("Locked broadcast");
                        long end=now.First+now.Pieces.Count;if(next<0||next>end||next<now.First){next=Math.Max(now.First,end-Math.Max(2,(long)Math.Ceiling(8/now.Target)));rest=new byte[0];}
                        bool any=next<end;
                        for(;next<end&&!stop.IsCancellationRequested;next++)
                        {
                            var raw=RadioFetch.Get(client,now.Pieces[(int)(next-now.First)],stop.Token);if(!TransportSound.Is(raw,raw.Length))throw new NotSupportedException("Kind of stream");
                            var piece=TransportPicture.Read(raw,raw.Length);
                            lock(frames){foreach(var p in piece.Pictures)coded.Enqueue(p);while(coded.Count>Waiting)coded.Dequeue();Monitor.PulseAll(frames);}
                            var all=new byte[rest.Length+piece.SoundLength];Buffer.BlockCopy(rest,0,all,0,rest.Length);Buffer.BlockCopy(piece.Sound,0,all,rest.Length,piece.SoundLength);
                            int at=0;bool first=true;
                            while(AdtsFrames.Next(all,all.Length,ref at,out int start,out int count,out int hz,out int channels,out int kind))
                            {
                                if(channels<1||channels>2)continue;
                                if(decoder==null||decoder.Rate!=hz||decoder.Channels!=channels){decoder?.Dispose();decoder=null;decoder=new AacDecoder(hz,channels,kind);}
                                int got=decoder.Decode(all,start,count,out var samples);if(got>0){Keep(samples,got,decoder.OutRate,decoder.OutChannels,first?piece.SoundTime:-1);first=false;}
                            }
                            int left=Math.Min(all.Length-at,8192);rest=new byte[Math.Max(0,left)];if(left>0)Buffer.BlockCopy(all,all.Length-left,rest,0,left);
                        }
                        failures=0;pause=any?Math.Max(1,now.Target*.4):Math.Max(.7,now.Target*.2);if(now.Closed&&!any)throw new InvalidOperationException("The broadcast ended");
                    }
                    catch(Exception e) when(!(e is ThreadAbortException))
                    {
                        if(stop.IsCancellationRequested)break;
                        Trouble=e.GetBaseException().Message;bool hopeless=e is NotSupportedException||e is DllNotFoundException||e is EntryPointNotFoundException;
                        if(hopeless||++failures>=6){condition=RadioStream.Condition.Failed;break;}
                        list=null;pause=Math.Min(8,failures*1.5);
                    }
                    stop.Token.WaitHandle.WaitOne(TimeSpan.FromSeconds(pause));
                }
            }
            catch(ObjectDisposedException){}
            finally{decoder?.Dispose();Done();}
        }
        private void Done(){if(System.Threading.Interlocked.Decrement(ref threads)==0)stop.Dispose();}
        // Bits a second that are plenty for a screen of this size.
        private const long PictureRate=3000000;
        private void Keep(float[] samples,int count,int hz,int channels,double time)
        {
            lock(gate)
            {
                if(rate!=hz){rate=hz;store=new float[Seconds*hz*2];written=0;taken=0;filling=true;anchorTime=time;anchorAt=0;}
                // The broadcast's own clock, taken anew where the two have come apart.
                if(time>=0&&Math.Abs(anchorTime+(written-anchorAt)/(double)rate-time)>.04){anchorTime=time;anchorAt=written;}
                int size=store.Length/2;
                for(int i=0;i+channels<=count;i+=channels)
                {int at=(int)(written%size)*2;float left=samples[i],right=channels>1?samples[i+1]:left;store[at]=left>=-1.5f&&left<=1.5f?left:0;store[at+1]=right>=-1.5f&&right<=1.5f?right:0;written++;}
                if(filling&&written-taken>Ahead*rate&&condition==RadioStream.Condition.Tuning)condition=RadioStream.Condition.Playing;
                if(written-taken>size-hz)taken=written-(long)(Ahead*2*hz);
            }
        }
        public bool Read(float[] left,float[] right,int count,double wanted)
        {
            if(!Monitor.TryEnter(gate)){Array.Clear(left,0,count);Array.Clear(right,0,count);return false;}
            try
            {
                double step=rate/wanted,there=written-taken;
                if(rate>0&&filling&&there>Ahead*rate){filling=false;condition=RadioStream.Condition.Playing;}
                if(rate==0||filling||there<count*step+2)
                {if(!filling&&rate>0){filling=true;condition=RadioStream.Condition.Tuning;}Array.Clear(left,0,count);Array.Clear(right,0,count);return false;}
                int size=store.Length/2;
                for(int i=0;i<count;i++){long whole=(long)taken;float part=(float)(taken-whole);int a=(int)(whole%size)*2,b=(int)((whole+1)%size)*2;left[i]=store[a]+(store[b]-store[a])*part;right[i]=store[a+1]+(store[b+1]-store[a+1])*part;taken+=step;}
                return true;
            }
            finally{Monitor.Exit(gate);}
        }
        private void Look()
        {
            VideoDecoder decoder=null;bool begun=false;
            try
            {
                while(!stop.IsCancellationRequested)
                {
                    double clock=Clock;TransportPicture.Coded one=default;bool have=false;
                    lock(frames)
                    {
                        // What is long past is only gone through as far as the pictures after it need it.
                        if(coded.Count>0&&done.Count<AheadPictures&&(clock>=0||done.Count<4))
                        {
                            if(!watched){if(clock>=0&&coded.Peek().Time<clock){coded.Dequeue();begun=false;have=false;continue;}}
                            else{one=coded.Dequeue();have=true;}
                        }
                        if(!have){Monitor.Wait(frames,watched?8:60);continue;}
                    }
                    if(!begun){if(!one.Key||clock>=0&&one.Time<clock-12)continue;begun=true;decoder?.Flush();}
                    try{if(decoder==null)decoder=new VideoDecoder();decoder.Decode(one.Data,0,one.Data.Length,one.Time,Spare,Ready);}
                    catch(Exception e){Trouble=e.Message;begun=false;decoder?.Dispose();decoder=null;if(e is DllNotFoundException||e is EntryPointNotFoundException||++broken>5)return;}
                }
            }
            catch(ObjectDisposedException){}
            finally{decoder?.Dispose();Done();}
        }
        private int broken;
        private VideoFrame Spare(int bytes){lock(frames)return spare.Count>0?spare.Pop():new VideoFrame();}
        private void Ready(VideoFrame frame)
        {
            double clock=Clock;Decoded++;lock(frames){if(clock>=0&&frame.Time<clock-.25)spare.Push(frame);else done.Enqueue(frame);}
        }
        // The picture for now; the same number means the same picture. It stays valid until the next call.
        public VideoFrame Picture(out int which)
        {
            double clock=Clock;
            lock(frames)
            {
                // While the sound is still coming in, the first picture stands.
                while(done.Count>0&&(shown==null||clock>=0&&done.Peek().Time<=clock))
                {if(shown!=null)spare.Push(shown);shown=done.Dequeue();number++;}
                // Left behind after a gap or another clock: go on with what there is.
                if(clock>=0&&done.Count>0&&done.Peek().Time>clock+20)done.Clear();
                Monitor.PulseAll(frames);which=number;return shown;
            }
        }
        public void Dispose(){condition=RadioStream.Condition.Off;try{stop.Cancel();}catch(ObjectDisposedException){}lock(frames)Monitor.PulseAll(frames);}
    }
    // The television of the car: broadcasts that their stations send openly, without a key that expires or a lock.
    public static class CarTv
    {
        public static readonly RadioStation[] Known=
        {
            new RadioStation("KTV 국민방송","KTV","KTV","https://hlive.ktv.go.kr/live/klive_h.stream/playlist.m3u8"),
            new RadioStation("TBS TV","TBS TV","TBS","https://cdntv.tbs.seoul.kr/tbs/tbs_tv_web.smil/playlist.m3u8"),
            new RadioStation("국악방송 TV","Gugak TV","GUGAK","https://mgugaklive.nowcdn.co.kr/gugakvideo/gugakvideo.stream/playlist.m3u8"),
            new RadioStation("국방TV","KFN TV","KFN","https://mediaworks.dema.mil.kr/live_edge/cudo.sdp/playlist.m3u8"),
            new RadioStation("DW (영어)","DW English","DW","https://dwamdstream102.akamaized.net/hls/live/2015525/dwstream102/index.m3u8"),
        };
    }
}
