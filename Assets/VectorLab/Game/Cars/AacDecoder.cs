using System;
using System.Runtime.InteropServices;

namespace VectorLab.Research
{
    // The AAC decoder that is part of Windows, fed frame by frame. Nothing is shipped with the game for it.
    public sealed class AacDecoder : IDisposable
    {
        public readonly int Rate,Channels;
        // What comes out: the finer kind of AAC sends half the rate, or one channel, and makes the rest itself.
        public int OutRate { get; private set; }
        public int OutChannels { get; private set; }
        private IntPtr decoder;
        private IntPtr input,inputBuffer,output,outputBuffer;
        private readonly int outputBytes;
        private const int Changed=unchecked((int)0xC00D6D61);
        private static readonly Guid Major=new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"),Sub=new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5"),Audio=new Guid("73647561-0000-0010-8000-00AA00389B71"),
            Aac=new Guid("00001610-0000-0010-8000-00aa00389b71"),Float=new Guid("00000003-0000-0010-8000-00aa00389b71"),RateKey=new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba"),
            ChannelKey=new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"),BitsKey=new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669"),PayloadKey=new Guid("bfbabe79-7434-4d1c-94f0-72a3b9e17188"),UserData=new Guid("b6bc765f-4c3b-40a4-bd51-2535b66fe09d");

        [DllImport("ole32.dll")] private static extern int CoInitializeEx(IntPtr reserved,int kind);
        [DllImport("ole32.dll")] private static extern void CoUninitialize();
        [DllImport("ole32.dll")] private static extern int CoCreateInstance(ref Guid kind,IntPtr outer,int context,ref Guid wanted,out IntPtr made);
        [DllImport("mfplat.dll")] private static extern int MFStartup(uint version,uint flags);
        [DllImport("mfplat.dll")] private static extern int MFShutdown();
        private bool com,mf;
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mfplat.dll")] private static extern int MFCreateSample(out IntPtr sample);
        [DllImport("mfplat.dll")] private static extern int MFCreateMemoryBuffer(int bytes,out IntPtr buffer);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetNumber(IntPtr self,ref Guid key,uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetNumber(IntPtr self,ref Guid key,out uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetName(IntPtr self,ref Guid key,ref Guid value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetName(IntPtr self,ref Guid key,out Guid value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetBytes(IntPtr self,ref Guid key,byte[] value,int count);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetType(IntPtr self,int stream,IntPtr type,int flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int GetType(IntPtr self,int stream,int index,out IntPtr type);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Message(IntPtr self,int what,IntPtr with);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int PutIn(IntPtr self,int stream,IntPtr sample,int flags);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int TakeOut(IntPtr self,int flags,int count,ref Out samples,out int status);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Add(IntPtr self,IntPtr other);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int LockIt(IntPtr self,out IntPtr bytes,out int most,out int length);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int Bare(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int SetLength(IntPtr self,int length);
        [StructLayout(LayoutKind.Sequential)] private struct Out { public int Stream;public IntPtr Sample;public int Status;public IntPtr Events; }
        private static T Slot<T>(IntPtr self,int index) where T:Delegate=>
            Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(self),index*IntPtr.Size));
        private static void Need(int result,string what){if(result<0)throw new InvalidOperationException(FormattableString.Invariant($"{what} {result:X8}"));}

        private readonly PutIn putIn;private readonly TakeOut takeOut;
        private readonly LockIt lockIn,lockOut;private readonly Bare unlockIn,unlockOut;private readonly SetLength lengthIn,lengthOut;
        private float[] fresh=new float[4096];
        // On the thread that will also decode.
        public AacDecoder(int rate,int channels,int objectType=2)
        {
            Rate=rate;Channels=channels;com=CoInitializeEx(IntPtr.Zero,0)>=0;
            try
            {
                Need(MFStartup(0x20070,1),"Media Foundation");mf=true;
                var kind=new Guid("32d186a7-218f-4c75-8876-dd77273a8999");var wanted=new Guid("bf94c121-5b05-4e6f-8000-ba598961414d");
                Need(CoCreateInstance(ref kind,IntPtr.Zero,1,ref wanted,out decoder),"AAC decoder");
                Need(MFCreateMediaType(out var type),"Type");
                try
                {
                    var number=Slot<SetNumber>(type,21);var name=Slot<SetName>(type,24);Guid k=Major,v=Audio;Need(name(type,ref k,ref v),"Kind");
                    k=Sub;v=Aac;Need(name(type,ref k,ref v),"Kind");k=RateKey;Need(number(type,ref k,(uint)rate),"Rate");k=ChannelKey;Need(number(type,ref k,(uint)channels),"Channels");
                    k=BitsKey;Need(number(type,ref k,16),"Bits");k=PayloadKey;Need(number(type,ref k,0),"Payload");
                    int index=Array.IndexOf(AdtsFrames.Rates,rate),config=objectType<<11|index<<7|channels<<3;
                    var data=new byte[14];data[2]=0xFE;data[12]=(byte)(config>>8);data[13]=(byte)config;k=UserData;Need(Slot<SetBytes>(type,26)(type,ref k,data,data.Length),"Setup");
                    Need(Slot<SetType>(decoder,15)(decoder,0,type,0),"Input");
                }
                finally{Marshal.Release(type);}
                Agree();
                outputBytes=8192*4*Math.Max(2,channels);
                Need(MFCreateSample(out input),"Sample");Need(MFCreateMemoryBuffer(8192,out inputBuffer),"Buffer");Need(Slot<Add>(input,42)(input,inputBuffer),"Buffer");
                Need(MFCreateSample(out output),"Sample");Need(MFCreateMemoryBuffer(outputBytes,out outputBuffer),"Buffer");Need(Slot<Add>(output,42)(output,outputBuffer),"Buffer");
                putIn=Slot<PutIn>(decoder,24);takeOut=Slot<TakeOut>(decoder,25);
                lockIn=Slot<LockIt>(inputBuffer,3);unlockIn=Slot<Bare>(inputBuffer,4);lengthIn=Slot<SetLength>(inputBuffer,6);
                lockOut=Slot<LockIt>(outputBuffer,3);unlockOut=Slot<Bare>(outputBuffer,4);lengthOut=Slot<SetLength>(outputBuffer,6);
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
                    var k=Sub;found=Slot<GetName>(offer,10)(offer,ref k,out var form)>=0&&form==Float&&Slot<SetType>(decoder,16)(decoder,0,offer,0)>=0;
                    if(found)
                    {
                        var number=Slot<GetNumber>(offer,7);k=RateKey;Need(number(offer,ref k,out uint hz),"Rate");k=ChannelKey;Need(number(offer,ref k,out uint n),"Channels");
                        OutRate=(int)hz;OutChannels=(int)n;
                    }
                }
                finally{Marshal.Release(offer);}
            }
            if(!found)throw new InvalidOperationException("No plain output");
        }
        // One frame without its header in, whatever is ready out: interleaved samples, valid until the next call.
        public int Decode(byte[] data,int at,int count,out float[] samples)
        {
            samples=fresh;if(count<=0||count>8192||decoder==IntPtr.Zero)return 0;
            Need(lockIn(inputBuffer,out var bytes,out _,out _),"Lock");Marshal.Copy(data,at,bytes,count);unlockIn(inputBuffer);lengthIn(inputBuffer,count);
            if(putIn(decoder,0,input,0)<0)return 0;
            int total=0;
            for(int turn=0;turn<8;turn++)
            {
                lengthOut(outputBuffer,0);var ready=new Out{Sample=output};int result=takeOut(decoder,0,1,ref ready,out _);
                if(ready.Events!=IntPtr.Zero)Marshal.Release(ready.Events);
                if(result==Changed){Agree();total=0;continue;}if(result<0)break;
                Need(lockOut(outputBuffer,out bytes,out _,out int length),"Lock");int got=length/4;
                if(total+got>fresh.Length)Array.Resize(ref fresh,total+got);
                if(got>0)Marshal.Copy(bytes,fresh,total,got);unlockOut(outputBuffer);total+=got;
            }
            samples=fresh;return total;
        }
        private static void Drop(ref IntPtr x){if(x!=IntPtr.Zero)Marshal.Release(x);x=IntPtr.Zero;}
        public void Dispose()
        {
            Drop(ref inputBuffer);Drop(ref input);Drop(ref outputBuffer);Drop(ref output);Drop(ref decoder);
            if(mf){MFShutdown();mf=false;}if(com){CoUninitialize();com=false;}
        }
    }
}
