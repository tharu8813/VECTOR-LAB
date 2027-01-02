using System;
using System.Net.Http;
using System.Threading;

namespace VectorLab.Research
{
    // A live broadcast from the internet as plain samples. A thread of its own fetches and decodes;
    // the sound card's thread only takes from the store and never waits.
    public sealed class RadioStream : IRadioSource
    {
        public enum Condition { Off, Tuning, Playing, Failed }
        private const int Seconds=30,Largest=6<<20;
        // Heard only once this much is in store, so a slow piece makes no gap.
        private const double Ahead=3.5;
        private static readonly HttpClient client=Make();
        private static HttpClient Make(){var c=new HttpClient{Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=Largest};c.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent","VectorLab-Radio/1");return c;}
        private readonly object gate=new object();
        private readonly CancellationTokenSource stop=new CancellationTokenSource();
        private readonly string address;
        private float[] store;private int rate;private long written;private double taken;private bool filling=true;
        private volatile Condition condition=Condition.Tuning;
        public Condition Now=>condition;
        public string Trouble { get; private set; }
        public int Rate{get{lock(gate)return rate;}}
        public double Stored{get{lock(gate)return rate==0?0:(written-taken)/rate;}}
        public RadioStream(string address)
        {
            this.address=address;var thread=new Thread(Run){IsBackground=true,Name="Radio"};thread.Start();
        }
        private byte[] Fetch(string at)=>RadioFetch.Get(client,at,stop.Token);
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
                        if(list==null)
                        {
                            list=address;next=-1;
                            for(int i=0;i<3;i++){var top=RadioPlaylist.Parse(System.Text.Encoding.UTF8.GetString(Fetch(list)),new Uri(list));if(top.Better==null)break;list=top.Better;}
                        }
                        var now=RadioPlaylist.Parse(System.Text.Encoding.UTF8.GetString(Fetch(list)),new Uri(list));
                        if(now.Boxed)throw new NotSupportedException("Kind of stream");
                        long end=now.First+now.Pieces.Count;if(next<0||next>end||next<now.First)next=Math.Max(now.First,end-Math.Max(2,(long)Math.Ceiling(6/now.Target)));
                        bool any=next<end;
                        for(;next<end&&!stop.IsCancellationRequested;next++)
                        {
                            var piece=Fetch(now.Pieces[(int)(next-now.First)]);int length=piece.Length;
                            if(TransportSound.Is(piece,length))piece=TransportSound.Extract(piece,length,out length);
                            var all=new byte[rest.Length+length];Buffer.BlockCopy(rest,0,all,0,rest.Length);Buffer.BlockCopy(piece,0,all,rest.Length,length);
                            int at=0;
                            while(AdtsFrames.Next(all,all.Length,ref at,out int start,out int count,out int hz,out int channels,out int kind))
                            {
                                if(channels<1||channels>2)continue;
                                if(decoder==null||decoder.Rate!=hz||decoder.Channels!=channels){decoder?.Dispose();decoder=null;decoder=new AacDecoder(hz,channels,kind);}
                                int got=decoder.Decode(all,start,count,out var samples);if(got>0)Keep(samples,got,decoder.OutRate,decoder.OutChannels);
                            }
                            int left=Math.Min(all.Length-at,8192);rest=new byte[Math.Max(0,left)];if(left>0)Buffer.BlockCopy(all,all.Length-left,rest,0,left);
                        }
                        failures=0;pause=any?Math.Max(1,now.Target*.5):Math.Max(.7,now.Target*.25);
                        if(now.Closed&&!any)throw new InvalidOperationException("The broadcast ended");
                    }
                    catch(Exception e) when(!(e is ThreadAbortException))
                    {
                        if(stop.IsCancellationRequested)break;
                        Trouble=e.GetBaseException().Message;bool hopeless=e is NotSupportedException||e is DllNotFoundException||e is EntryPointNotFoundException;
                        if(hopeless||++failures>=6){condition=Condition.Failed;break;}
                        list=null;pause=Math.Min(8,failures*1.5);
                    }
                    stop.Token.WaitHandle.WaitOne(TimeSpan.FromSeconds(pause));
                }
            }
            catch(ObjectDisposedException){}
            finally{decoder?.Dispose();stop.Dispose();}
        }
        private void Keep(float[] samples,int count,int hz,int channels)
        {
            lock(gate)
            {
                if(rate!=hz){rate=hz;store=new float[Seconds*hz*2];written=0;taken=0;filling=true;}
                int size=store.Length/2;
                for(int i=0;i+channels<=count;i+=channels)
                {
                    int at=(int)(written%size)*2;float left=samples[i],right=channels>1?samples[i+1]:left;
                    // A broken frame must not reach the ears.
                    store[at]=left>=-1.5f&&left<=1.5f?left:0;store[at+1]=right>=-1.5f&&right<=1.5f?right:0;written++;
                }
                // Known to be there even while nobody listens, as with the sound switched off.
                if(filling&&written-taken>Ahead*rate&&condition==Condition.Tuning)condition=Condition.Playing;
                // Too far behind after a break: catch up with the present.
                if(written-taken>size-hz)taken=written-(long)(Ahead*2*hz);
            }
        }
        // Fills left and right with count samples at the rate asked for. False while there is nothing to hear.
        public bool Read(float[] left,float[] right,int count,double wanted)
        {
            if(!Monitor.TryEnter(gate)){Array.Clear(left,0,count);Array.Clear(right,0,count);return false;}
            try
            {
                double step=rate/wanted,store_=written-taken;
                if(rate>0&&filling&&store_>Ahead*rate){filling=false;condition=Condition.Playing;}
                if(rate==0||filling||store_<count*step+2)
                {
                    if(!filling&&rate>0){filling=true;condition=Condition.Tuning;}
                    Array.Clear(left,0,count);Array.Clear(right,0,count);return false;
                }
                int size=store.Length/2;
                for(int i=0;i<count;i++)
                {
                    long whole=(long)taken;float part=(float)(taken-whole);int a=(int)(whole%size)*2,b=(int)((whole+1)%size)*2;
                    left[i]=store[a]+(store[b]-store[a])*part;right[i]=store[a+1]+(store[b+1]-store[a+1])*part;taken+=step;
                }
                return true;
            }
            finally{Monitor.Exit(gate);}
        }
        public void Dispose(){condition=Condition.Off;try{stop.Cancel();}catch(ObjectDisposedException){}}
    }
    internal static class RadioFetch
    {
        // Whole answer or an exception, on the calling thread.
        public static byte[] Get(HttpClient client,string at,CancellationToken stop)
        {
            using(var answer=client.GetAsync(at,HttpCompletionOption.ResponseContentRead,stop).GetAwaiter().GetResult())
            {answer.EnsureSuccessStatusCode();return answer.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();}
        }
    }
}
