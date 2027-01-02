using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace VectorLab.Research
{
    // Sentences spoken by the voice Windows has for a language, as samples to be played in the car.
    // The speech of Windows is asked by hand, on a thread of its own; nothing leaves this computer.
    public sealed class SpokenVoice : IDisposable
    {
        public sealed class Sentence{public string Text="";public float[] Data;public int Rate;}
        private readonly AutoResetEvent wake=new AutoResetEvent(false);
        private readonly Queue<(string Text,bool Korean)> wanted=new Queue<(string,bool)>();
        private readonly Queue<Sentence> made=new Queue<Sentence>();
        private readonly Dictionary<(string Text,bool Korean),Sentence> known=new Dictionary<(string Text,bool Korean),Sentence>();
        private readonly string folder;
        private volatile bool over;
        private volatile string trouble;
        public string Trouble=>trouble;
        private readonly Func<float[],int,float[]> shape;private readonly string before="";
        // With a pitch, a pace and a shape of its own it is another speaker: 0 and 0 is the voice as it is.
        public SpokenVoice(string folder,int pitch=0,int pace=0,Func<float[],int,float[]> shape=null)
        {
            this.folder=folder;this.shape=shape;if(pitch!=0||pace!=0){before="<pitch absmiddle=\""+pitch+"\"/><rate absspeed=\""+pace+"\"/>";}new Thread(Run){IsBackground=true,Name="Spoken voice"}.Start();
        }
        // Only what is said last matters when the driver is quicker than the voice.
        public void Say(string text,bool korean){lock(wanted){wanted.Clear();wanted.Enqueue((text,korean));}try{wake.Set();}catch(ObjectDisposedException){}}
        public Sentence Take(){lock(made)return made.Count>0?made.Dequeue():null;}
        public void Dispose(){over=true;try{wake.Set();}catch(ObjectDisposedException){}}

        private const CallingConvention Std=CallingConvention.StdCall;
        [DllImport("ole32.dll",ExactSpelling=true)]private static extern int CoInitializeEx(IntPtr none,int kind);
        [DllImport("ole32.dll",ExactSpelling=true)]private static extern void CoUninitialize();
        [DllImport("ole32.dll",ExactSpelling=true)]private static extern int CoCreateInstance(ref Guid what,IntPtr outer,int where,ref Guid id,out IntPtr made);
        [UnmanagedFunctionPointer(Std)]private delegate int LetGo(IntPtr me);
        [UnmanagedFunctionPointer(Std)]private delegate int SetInt(IntPtr me,int value);
        [UnmanagedFunctionPointer(Std)]private delegate int SetOutput(IntPtr me,IntPtr output,int change);
        [UnmanagedFunctionPointer(Std)]private delegate int SpeakText(IntPtr me,[MarshalAs(UnmanagedType.LPWStr)]string text,int flags,IntPtr number);
        [UnmanagedFunctionPointer(Std)]private delegate int BindFile(IntPtr me,[MarshalAs(UnmanagedType.LPWStr)]string file,int mode,ref Guid format,IntPtr wave,ulong events);
        private static T Slot<T>(IntPtr me,int slot) where T:Delegate=>Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(me),slot*IntPtr.Size));
        private static void Check(int result,string what){if(result<0)throw new InvalidOperationException(what+" 0x"+result.ToString("X8"));}
        private static void Free(IntPtr p){if(p!=IntPtr.Zero)Slot<LetGo>(p,2)(p);}
        private static Guid voiceClass=new Guid("96749377-3391-11d2-9ee3-00c04f797396"),voiceId=new Guid("6c44df74-72b9-4992-a1ec-ef996e0422d4"),
            streamClass=new Guid("715d9c59-4442-11d2-9605-00c04f8ee628"),streamId=new Guid("12e3cca9-7518-44c5-a5e7-ba5a79cb929e"),waveFormat=new Guid("c31adbae-527f-4ff5-a230-f62bb61ff70c");
        private const int Rate=22050;

        private void Run()
        {
            IntPtr voice=IntPtr.Zero;bool com=CoInitializeEx(IntPtr.Zero,0)>=0;
            try
            {
                Check(CoCreateInstance(ref voiceClass,IntPtr.Zero,23,ref voiceId,out voice),"Voice");Slot<SetInt>(voice,28)(voice,1);
                while(!over)
                {
                    (string Text,bool Korean) next;lock(wanted){if(wanted.Count==0)next=(null,false);else next=wanted.Dequeue();}
                    if(next.Text==null){wake.WaitOne(1000);continue;}
                    if(!known.TryGetValue((next.Text,next.Korean),out var said))
                    {
                        try{said=Speak(voice,next.Text,next.Korean);}catch(Exception e) when(!(e is DllNotFoundException)){trouble=e.Message;continue;}
                        if(known.Count>150)known.Clear();known[(next.Text,next.Korean)]=said;
                    }
                    lock(made){made.Clear();made.Enqueue(said);}
                }
            }
            catch(Exception e){trouble=e.Message;}
            finally{Free(voice);if(com)CoUninitialize();wake.Dispose();}
        }
        private Sentence Speak(IntPtr voice,string text,bool korean)
        {
            string file=Path.Combine(folder,"voice-"+Guid.NewGuid().ToString("N")+".wav");IntPtr stream=IntPtr.Zero,wave=Marshal.AllocHGlobal(18);
            try
            {
                Marshal.WriteInt16(wave,0,1);Marshal.WriteInt16(wave,2,1);Marshal.WriteInt32(wave,4,Rate);Marshal.WriteInt32(wave,8,Rate*2);Marshal.WriteInt16(wave,12,2);Marshal.WriteInt16(wave,14,16);Marshal.WriteInt16(wave,16,0);
                Check(CoCreateInstance(ref streamClass,IntPtr.Zero,23,ref streamId,out stream),"Stream");Check(Slot<BindFile>(stream,17)(stream,file,3,ref waveFormat,wave,0),"File");
                Check(Slot<SetOutput>(voice,13)(voice,stream,0),"Output");
                string plain=text.Replace("&","&amp;").Replace("<","&lt;");
                // 8: the text has marks in it. A computer without a voice for the language says nothing.
                int spoke=Slot<SpeakText>(voice,20)(voice,"<voice required=\"Language="+(korean?"412":"409")+"\">"+before+plain+"</voice>",8,IntPtr.Zero);
                Slot<SetOutput>(voice,13)(voice,IntPtr.Zero,0);Slot<LetGo>(stream,18)(stream);Check(spoke,"Speech");
                var data=Trimmed(File.ReadAllBytes(file));return new Sentence{Text=text,Rate=Rate,Data=shape!=null&&data.Length>0?shape(data,Rate):data};
            }
            finally{Free(stream);Marshal.FreeHGlobal(wave);try{File.Delete(file);}catch(IOException){}}
        }
        // Without the silence before and after.
        private static float[] Trimmed(byte[] wav)
        {
            if(wav==null||wav.Length<44)return Array.Empty<float>();
            int at=12;
            while(at+8<=wav.Length)
            {
                if(wav[at]=='d'&&wav[at+1]=='a'&&wav[at+2]=='t'&&wav[at+3]=='a')break;
                int size=BitConverter.ToInt32(wav,at+4);
                if(size<0||(long)at+8+size>wav.Length)return Array.Empty<float>();
                at+=8+size+(size&1);
            }
            if(at+8>wav.Length||!(wav[at]=='d'&&wav[at+1]=='a'&&wav[at+2]=='t'&&wav[at+3]=='a'))return Array.Empty<float>();
            int dataSize=BitConverter.ToInt32(wav,at+4);
            if(dataSize<0||(long)at+8+dataSize>wav.Length)dataSize=Math.Max(0,wav.Length-at-8);
            at+=8;int count=dataSize/2,from=0,to=count;short V(int i)=>BitConverter.ToInt16(wav,at+i*2);
            while(from<to&&Math.Abs((int)V(from))<120)from++;while(to>from&&Math.Abs((int)V(to-1))<120)to--;from=Math.Max(0,from-200);to=Math.Min(count,to+1500);
            var data=new float[to-from];for(int i=0;i<data.Length;i++)data[i]=V(from+i)/32768f;return data;
        }
    }
}
