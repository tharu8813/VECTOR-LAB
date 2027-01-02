using System;
using System.Runtime.InteropServices;

namespace VectorLab.Research
{
    // One picture of a broadcast: brightness first, then the two colours in pairs at half the size.
    public sealed class VideoFrame
    {
        public byte[] Data;
        // Stride is the length of a row, Rows how many there are in memory; Width and Height are what is to be seen.
        public int Width,Height,Stride,Rows;
        public double Time;
        public int Bytes=>Stride*Rows*3/2;
    }
    // H.264 through the decoder that is part of Windows, like the sound of the radio.
    public sealed class VideoDecoder : IDisposable
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        private int stride,rows;
        private IntPtr decoder,output,outputBuffer;
        private int outputBytes;
        private bool com,mf;
        private const int Changed=unchecked((int)0xC00D6D61),Full=unchecked((int)0xC00D36B5);
        private static readonly Guid Major=new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"),Sub=new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"),Video=new Guid("73646976-0000-0010-8000-00aa00389b71"),
            H264=new Guid("34363248-0000-0010-8000-00aa00389b71"),Nv12=new Guid("3231564e-0000-0010-8000-00aa00389b71"),SizeKey=new Guid("1652c33d-d6b2-4012-b834-72030849a37d"),
            StrideKey=new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6"),ApertureKey=new Guid("d7388766-18fe-48c6-a177-ee894867c8c4");

        [DllImport("ole32.dll")] private static extern int CoInitializeEx(IntPtr reserved,int kind);
        [DllImport("ole32.dll")] private static extern void CoUninitialize();
        [DllImport("ole32.dll")] private static extern int CoCreateInstance(ref Guid kind,IntPtr outer,int context,ref Guid wanted,out IntPtr made);
        [DllImport("mfplat.dll")] private static extern int MFStartup(uint version,uint flags);
        [DllImport("mfplat.dll")] private static extern int MFShutdown();
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mfplat.dll")] private static extern int MFCreateSample(out IntPtr sample);
        [DllImport("mfplat.dll")] private static extern int MFCreateMemoryBuffer(int bytes,out IntPtr buffer);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetNumber(IntPtr self,ref Guid key,out uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetLong(IntPtr self,ref Guid key,out ulong value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetName(IntPtr self,ref Guid key,ref Guid value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetName(IntPtr self,ref Guid key,out Guid value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetBytes(IntPtr self,ref Guid key,byte[] value,int size,out int count);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetType(IntPtr self,int stream,IntPtr type,int flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetType(IntPtr self,int stream,int index,out IntPtr type);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Message(IntPtr self,int what,IntPtr with);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int PutIn(IntPtr self,int stream,IntPtr sample,int flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int TakeOut(IntPtr self,int flags,int count,ref Out samples,out int status);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Add(IntPtr self,IntPtr other);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int LockIt(IntPtr self,out IntPtr bytes,out int most,out int length);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Bare(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetLength(IntPtr self,int length);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetTime(IntPtr self,long time);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetTime(IntPtr self,out long time);
        [StructLayout(LayoutKind.Sequential)] private struct Out { public int Stream;public IntPtr Sample;public int Status;public IntPtr Events; }
        private static T Slot<T>(IntPtr self,int index) where T:Delegate=>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self),index*IntPtr.Size));
        private static void Need(int result,string what){if(result<0)throw new InvalidOperationException(FormattableString.Invariant($"{what} {result:X8}"));}

        private readonly PutIn putIn;private readonly TakeOut takeOut;
        // On the thread that will also decode.
        public VideoDecoder()
        {
            com=CoInitializeEx(IntPtr.Zero,0)>=0;
            try
            {
                Need(MFStartup(0x20070,1),"Media Foundation");mf=true;
                var kind=new Guid("62ce7e72-4c71-4d20-b15d-452831a87d9d");var wanted=new Guid("bf94c121-5b05-4e6f-8000-ba598961414d");
                Need(CoCreateInstance(ref kind,IntPtr.Zero,1,ref wanted,out decoder),"Picture decoder");
                Need(MFCreateMediaType(out var type),"Type");
                try{var name=Slot<SetName>(type,24);Guid k=Major,v=Video;Need(name(type,ref k,ref v),"Kind");k=Sub;v=H264;Need(name(type,ref k,ref v),"Kind");Need(Slot<SetType>(decoder,15)(decoder,0,type,0),"Input");}
                finally{Marshal.Release(type);}
                Agree();putIn=Slot<PutIn>(decoder,24);takeOut=Slot<TakeOut>(decoder,25);
                Slot<Message>(decoder,23)(decoder,0x10000000,IntPtr.Zero);
            }
            catch{Dispose();throw;}
        }
        private void Agree()
        {
            bool found=false;
            for(int i=0;!found&&Slot<GetType>(decoder,14)(decoder,0,i,out var offer)>=0;i++)
            {
                try
                {
                    var k=Sub;if(Slot<GetName>(offer,10)(offer,ref k,out var form)<0||form!=Nv12||Slot<SetType>(decoder,16)(decoder,0,offer,0)<0)continue;found=true;
                    k=SizeKey;ulong size=0;Slot<GetLong>(offer,8)(offer,ref k,out size);int w=(int)(size>>32),h=(int)(size&0xffffffff);
                    if(w<=0||h<=0||w>4096||h>2304)throw new NotSupportedException("Size of the picture");
                    k=StrideKey;stride=Slot<GetNumber>(offer,7)(offer,ref k,out uint row)>=0&&(int)row>=w?(int)row:w;rows=h;Width=w;Height=h;
                    // What is really to be seen: 1080 rows come in 1088.
                    var area=new byte[16];k=ApertureKey;if(Slot<GetBytes>(offer,15)(offer,ref k,area,16,out int got)>=0&&got==16){int a=BitConverter.ToInt32(area,8),b=BitConverter.ToInt32(area,12);if(a>0&&a<=w&&b>0&&b<=h){Width=a;Height=b;}}
                    int need=stride*(rows+16)*3/2;if(need<=outputBytes)continue;
                    Drop(ref output);Drop(ref outputBuffer);outputBytes=need;Need(MFCreateSample(out output),"Sample");Need(MFCreateMemoryBuffer(need,out outputBuffer),"Buffer");Need(Slot<Add>(output,42)(output,outputBuffer),"Buffer");
                }
                finally{Marshal.Release(offer);}
            }
            if(!found)throw new InvalidOperationException("No plain picture");
        }
        // One coded picture in, with its time in seconds; every finished one goes to ready. Spare gives memory to fill.
        public void Decode(byte[] data,int at,int count,double time,Func<int,VideoFrame> spare,Action<VideoFrame> ready)
        {
            if(count<=0||decoder==IntPtr.Zero)return;IntPtr input=IntPtr.Zero,buffer=IntPtr.Zero;
            try
            {
                Need(MFCreateSample(out input),"Sample");Need(MFCreateMemoryBuffer(count,out buffer),"Buffer");Need(Slot<Add>(input,42)(input,buffer),"Buffer");
                Need(Slot<LockIt>(buffer,3)(buffer,out var bytes,out _,out _),"Lock");Marshal.Copy(data,at,bytes,count);Slot<Bare>(buffer,4)(buffer);Slot<SetLength>(buffer,6)(buffer,count);
                Slot<SetTime>(input,36)(input,(long)(time*1e7));
                int put=putIn(decoder,0,input,0);if(put==Full){Take(spare,ready);put=putIn(decoder,0,input,0);}
                if(put>=0)Take(spare,ready);
            }
            finally{Drop(ref buffer);Drop(ref input);}
        }
        private void Take(Func<int,VideoFrame> spare,Action<VideoFrame> ready)
        {
            for(int turn=0;turn<40;turn++)
            {
                Slot<SetLength>(outputBuffer,6)(outputBuffer,0);var got=new Out{Sample=output};int result=takeOut(decoder,0,1,ref got,out _);
                if(got.Events!=IntPtr.Zero)Marshal.Release(got.Events);
                if(result==Changed){Agree();continue;}if(result<0)return;
                Need(Slot<LockIt>(outputBuffer,3)(outputBuffer,out var bytes,out _,out int length),"Lock");
                try
                {
                    int need=stride*rows*3/2;if(length<need)continue;var frame=spare(need);if(frame==null)continue;
                    if(frame.Data==null||frame.Data.Length<need)frame.Data=new byte[need];Marshal.Copy(bytes,frame.Data,0,need);
                    frame.Width=Width;frame.Height=Height;frame.Stride=stride;frame.Rows=rows;frame.Time=Slot<GetTime>(output,35)(output,out long t)>=0?t/1e7:0;ready(frame);
                }
                finally{Slot<Bare>(outputBuffer,4)(outputBuffer);}
            }
        }
        // After a gap in what is sent.
        public void Flush(){if(decoder!=IntPtr.Zero)Slot<Message>(decoder,23)(decoder,0,IntPtr.Zero);}
        private static void Drop(ref IntPtr x){if(x!=IntPtr.Zero)Marshal.Release(x);x=IntPtr.Zero;}
        public void Dispose(){Drop(ref outputBuffer);Drop(ref output);Drop(ref decoder);if(mf){MFShutdown();mf=false;}if(com){CoUninitialize();com=false;}}
    }
}
