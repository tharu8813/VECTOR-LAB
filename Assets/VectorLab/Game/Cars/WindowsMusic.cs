using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace VectorLab.Research
{
    // What plays in Windows right now, whichever program it is. Titles stay on this computer.
    public sealed class MusicState
    {
        public string Title="",Artist="",Album="",Program="";
        public bool Playing,CanNext,CanBack,CanToggle;
        // Seconds; Length 0 when the program does not tell. Position was true at the time Seen.
        public double Position,Length;
        public long Seen;
        // Picture of the album as the program gave it, JPEG or PNG, and a number that changes with it.
        public byte[] Art;
        public int ArtNumber;
        public double Now=>Math.Max(0,Length>0?Math.Min(Length,Position+(Playing?(Ticks.Now-Seen)/1000.0:0)):Position);
    }
    internal static class Ticks{private static readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();public static long Now=>clock.ElapsedMilliseconds;}
    public enum MusicCommand { Toggle, Next, Back }
    public interface IMusicSource : IDisposable
    {
        // Null while nothing is open that plays music.
        MusicState Now { get; }
        void Do(MusicCommand command);
        bool Awake { get; set; }
    }
    // The media controls of Windows 10 and later, spoken to by hand: the game's runtime has no projection of them.
    // Everything happens on a thread of its own, because other programs answer when they like.
    public sealed class WindowsMusic : IMusicSource
    {
        private readonly Thread thread;
        private readonly AutoResetEvent wake=new AutoResetEvent(false);
        private readonly Queue<MusicCommand> commands=new Queue<MusicCommand>();
        private volatile MusicState now;private volatile bool over,awake;
        public MusicState Now=>now;
        public string Trouble{get;private set;}
        public bool Awake{get=>awake;set{if(awake==value)return;awake=value;Wake();}}
        public WindowsMusic(){thread=new Thread(Run){IsBackground=true,Name="Windows music"};thread.Start();}
        public void Do(MusicCommand command){lock(commands)if(commands.Count<8)commands.Enqueue(command);Wake();}
        public void Dispose(){over=true;Wake();}
        private void Wake(){try{wake.Set();}catch(ObjectDisposedException){}}

        // ---- Calls by their place in the table of an object ----

        private const CallingConvention Std=CallingConvention.StdCall;
        [DllImport("combase.dll",ExactSpelling=true)]private static extern int RoInitialize(int kind);
        [DllImport("combase.dll",ExactSpelling=true)]private static extern void RoUninitialize();
        [DllImport("combase.dll",ExactSpelling=true)]private static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)]string text,int length,out IntPtr made);
        [DllImport("combase.dll",ExactSpelling=true)]private static extern int WindowsDeleteString(IntPtr text);
        [DllImport("combase.dll",ExactSpelling=true)]private static extern IntPtr WindowsGetStringRawBuffer(IntPtr text,out int length);
        [DllImport("combase.dll",ExactSpelling=true)]private static extern int RoGetActivationFactory(IntPtr name,ref Guid id,out IntPtr factory);
        [DllImport("shcore.dll",ExactSpelling=true)]private static extern int CreateStreamOverRandomAccessStream(IntPtr stream,ref Guid id,out IntPtr made);
        [UnmanagedFunctionPointer(Std)]private delegate int AskFor(IntPtr me,ref Guid id,out IntPtr other);
        [UnmanagedFunctionPointer(Std)]private delegate int LetGo(IntPtr me);
        [UnmanagedFunctionPointer(Std)]private delegate int GetPointer(IntPtr me,out IntPtr value);
        [UnmanagedFunctionPointer(Std)]private delegate int GetInt(IntPtr me,out int value);
        [UnmanagedFunctionPointer(Std)]private delegate int GetByte(IntPtr me,out byte value);
        [UnmanagedFunctionPointer(Std)]private delegate int GetLong(IntPtr me,out long value);
        [UnmanagedFunctionPointer(Std)]private delegate int ReadStream(IntPtr me,IntPtr into,int most,out int read);
        private static T Slot<T>(IntPtr me,int slot) where T:Delegate=>Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(me),slot*IntPtr.Size));
        private static void Check(int result,string what){if(result<0)throw new InvalidOperationException(what+" 0x"+result.ToString("X8"));}
        private static void Free(IntPtr p){if(p!=IntPtr.Zero)Slot<LetGo>(p,2)(p);}
        private static IntPtr Pointer(IntPtr me,int slot,string what)
        {
            if(me==IntPtr.Zero)throw new InvalidOperationException(what+" unavailable");
            Check(Slot<GetPointer>(me,slot)(me,out var p),what);
            if(p==IntPtr.Zero)throw new InvalidOperationException(what+" unavailable");
            return p;
        }
        private static bool Flag(IntPtr me,int slot)=>Slot<GetByte>(me,slot)(me,out byte b)>=0&&b!=0;
        private static double Seconds(IntPtr me,int slot)=>Slot<GetLong>(me,slot)(me,out long t)>=0?t/1e7:0;
        private static string Text(IntPtr me,int slot)
        {
            if(Slot<GetPointer>(me,slot)(me,out var h)<0||h==IntPtr.Zero)return "";
            try{var raw=WindowsGetStringRawBuffer(h,out int n);return raw==IntPtr.Zero?"":Marshal.PtrToStringUni(raw,Math.Min(n,400));}finally{WindowsDeleteString(h);}
        }
        private static Guid AsyncInfo=new Guid("00000036-0000-0000-c000-000000000046"),ManagerStatics=new Guid("2050c4ee-11a0-57de-aed7-c97c70338245"),
            RandomStream=new Guid("905a0fe1-bc53-11df-8c49-001e4fc686da"),PlainStream=new Guid("0000000c-0000-0000-c000-000000000046");
        // Waits for an answer, at most two seconds, and gives back what came; the operation is let go.
        private IntPtr Await(IntPtr operation,string what,bool result=true)
        {
            IntPtr info=IntPtr.Zero;
            try
            {
                Check(Slot<AskFor>(operation,0)(operation,ref AsyncInfo,out info),what);var status=Slot<GetInt>(info,7);
                for(int i=0;i<400&&!over;i++)
                {
                    Check(status(info,out int at),what);if(at==1)return result?Pointer(operation,8,what):IntPtr.Zero;if(at!=0)throw new InvalidOperationException(what+" ended "+at);Thread.Sleep(5);
                }
                Slot<LetGo>(info,9)(info);throw new TimeoutException(what);
            }
            finally{Free(info);Free(operation);}
        }

        // ---- The thread ----

        private void Run()
        {
            IntPtr manager=IntPtr.Zero;int failures=0;bool ro=RoInitialize(1)>=0;
            try
            {
                while(!over)
                {
                    if(!awake){lock(commands)if(commands.Count==0)now=null;wake.WaitOne(1000);continue;}
                    try
                    {
                        if(manager==IntPtr.Zero)manager=Open();
                        Work(manager);failures=0;
                    }
                    catch(Exception e) when(!(e is DllNotFoundException||e is EntryPointNotFoundException))
                    {
                        // A program that closes in the middle of an answer is nothing special.
                        Trouble=e.Message;Free(manager);manager=IntPtr.Zero;if(++failures>4){now=null;wake.WaitOne(5000);}
                    }
                    wake.WaitOne(400);
                }
            }
            catch(Exception e){Trouble=e.Message;now=null;}
            finally{Free(manager);if(ro)RoUninitialize();wake.Dispose();}
        }
        private IntPtr Open()
        {
            const string name="Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager";IntPtr factory=IntPtr.Zero;Check(WindowsCreateString(name,name.Length,out var text),"Name");
            try{Check(RoGetActivationFactory(text,ref ManagerStatics,out factory),"Media controls");return Await(Pointer(factory,6,"Request"),"Request");}finally{WindowsDeleteString(text);Free(factory);}
        }
        private string kept;private byte[] art;private int artNumber,artTries;
        private void Work(IntPtr manager)
        {
            var session=Pointer(manager,6,"Session");if(session==IntPtr.Zero){lock(commands)commands.Clear();now=null;kept=null;return;}
            IntPtr media=IntPtr.Zero,info=IntPtr.Zero,line=IntPtr.Zero,controls=IntPtr.Zero;
            try
            {
                for(;;)
                {
                    MusicCommand command;lock(commands){if(commands.Count==0)break;command=commands.Dequeue();}
                    Await(Pointer(session,command==MusicCommand.Toggle?20:command==MusicCommand.Next?16:17,"Command"),"Command",false);
                }
                var state=new MusicState{Program=Text(session,6)};info=Pointer(session,9,"Playback");controls=Pointer(info,6,"Controls");
                Check(Slot<GetInt>(info,7)(info,out int status),"Status");state.Playing=status==4;state.CanNext=Flag(controls,12);state.CanBack=Flag(controls,13);state.CanToggle=Flag(controls,16)||Flag(controls,6)||Flag(controls,7);
                line=Pointer(session,8,"Times");double start=Seconds(line,6);state.Length=Math.Max(0,Seconds(line,7)-start);state.Position=Math.Max(0,Seconds(line,10)-start);state.Seen=Ticks.Now;
                // The place is as old as its last report.
                if(state.Playing&&Slot<GetLong>(line,11)(line,out long told)>=0&&told>0){double old=(DateTime.UtcNow.ToFileTimeUtc()-told)/1e7;if(old>0&&old<36000)state.Position+=old;}
                media=Await(Pointer(session,7,"Media"),"Media");state.Title=Text(media,6);state.Artist=Text(media,9);if(state.Artist=="")state.Artist=Text(media,8);state.Album=Text(media,10);
                string key=state.Title+"\n"+state.Artist+"\n"+state.Program;if(key!=kept){kept=key;art=null;artNumber++;artTries=0;}
                // Some programs hand the picture over a little later than the title.
                if(art==null&&artTries<6){artTries++;try{art=Picture(media);}catch(Exception){art=null;}if(art!=null)artNumber++;}
                state.Art=art;state.ArtNumber=artNumber;now=state.Title==""&&state.Artist==""&&!state.Playing?null:state;
            }
            finally{Free(media);Free(info);Free(line);Free(controls);Free(session);}
        }
        private byte[] Picture(IntPtr media)
        {
            var reference=Pointer(media,15,"Picture");if(reference==IntPtr.Zero)return null;IntPtr typed=IntPtr.Zero,random=IntPtr.Zero,plain=IntPtr.Zero,room=IntPtr.Zero;
            try
            {
                typed=Await(Pointer(reference,6,"Open"),"Open");Check(Slot<AskFor>(typed,0)(typed,ref RandomStream,out random),"Stream");Check(CreateStreamOverRandomAccessStream(random,ref PlainStream,out plain),"Stream");
                const int part=65536;room=Marshal.AllocHGlobal(part);var read=Slot<ReadStream>(plain,3);var all=new List<byte>();var bytes=new byte[part];
                while(all.Count<4000000){Check(read(plain,room,part,out int n),"Read");if(n<=0)break;Marshal.Copy(room,bytes,0,n);for(int i=0;i<n;i++)all.Add(bytes[i]);}
                return all.Count>100&&all.Count<4000000?all.ToArray():null;
            }
            finally{if(room!=IntPtr.Zero)Marshal.FreeHGlobal(room);Free(plain);Free(random);Free(typed);Free(reference);}
        }
    }
    // For checks and pictures: a few songs nobody wrote, so that no test touches what the player listens to.
    public sealed class PretendMusic : IMusicSource
    {
        private static readonly (string Title,string Artist,double Length)[] songs={("해 질 녘 드라이브","시험 음악대",214),("비 오는 대로","시험 음악대",187),("Night Avenue","Test Tones",243)};
        private int at;private double held;private long since=Ticks.Now;private bool playing=true;
        public bool Awake{get;set;}
        public MusicState Now=>!Awake?null:new MusicState{Title=songs[at].Title,Artist=songs[at].Artist,Program="Pretend",Playing=playing,CanBack=true,CanNext=true,CanToggle=true,Length=songs[at].Length,Position=held,Seen=playing?since:Ticks.Now,ArtNumber=at};
        public void Do(MusicCommand command)
        {
            if(command==MusicCommand.Toggle){if(playing)held+=(Ticks.Now-since)/1000.0;playing=!playing;since=Ticks.Now;return;}
            at=((at+(command==MusicCommand.Next?1:-1))%songs.Length+songs.Length)%songs.Length;held=0;since=Ticks.Now;
        }
        public void Dispose(){}
    }
}
