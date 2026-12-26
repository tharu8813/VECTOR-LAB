using System;
using System.Runtime.InteropServices;

namespace VectorLab.Research
{
    // Xbox style gamepads, asked from Windows directly. Unity's old input can miss a
    // pad that is switched on while the game runs, and cannot tell several apart.
    // Axes and buttons keep the numbers Unity gives such a pad, so saved settings fit.
    public sealed class XInputPads
    {
        public const int Users=4;
        public const string Identity="XInput";
        // Asking for a pad that is not there is slow, so that is not done every frame.
        public const double SearchInterval=.5;
        [StructLayout(LayoutKind.Sequential)]
        public struct State{public uint Packet;public ushort Buttons;public byte LeftTrigger,RightTrigger;public short Lx,Ly,Rx,Ry;}
        public delegate bool Reader(int user,out State state);
        [DllImport("xinput1_4.dll",ExactSpelling=true)]
        private static extern uint XInputGetState(uint user,out State state);
        // Unity's order: A B X Y LB RB Back Start, left stick, right stick.
        private static readonly ushort[] Masks={0x1000,0x2000,0x4000,0x8000,0x0100,0x0200,0x0020,0x0010,0x0040,0x0080};
        private const int Up=1,Down=2,Left=4,Right=8;
        private readonly Reader read;
        private readonly bool[] present=new bool[Users];
        private readonly State[] states=new State[Users];
        private State now;
        private int held,before;
        private double searchAt=double.NegativeInfinity;
        private bool missing,wasFocused;
        public XInputPads(Reader read=null){this.read=read??Ask;}
        // The pad in use: the one touched last. -1 without any.
        public int User { get; private set; }=-1;
        public bool Connected=>User>=0;
        public int Count { get; private set; }
        private bool Ask(int user,out State state)
        {
            state=default;
            if(missing)return false;
            try{return XInputGetState((uint)user,out state)==0;}
            catch(DllNotFoundException){missing=true;return false;}
            catch(EntryPointNotFoundException){missing=true;return false;}
        }
        // For checks of the game: a pad that is not there, instead of all others.
        public State? Pretend;
        // While the game checks itself, a pad in somebody's hands must not take part.
        public bool Deaf;
        // Once a frame.
        public void Poll(double time,bool focused)
        {
            bool search=time>=searchAt;if(search)searchAt=time+SearchInterval;
            Count=0;
            for(int i=0;i<Users;i++)
            {
                if(Pretend.HasValue){present[i]=i==0;states[i]=Pretend.Value;}
                else if(Deaf)present[i]=false;else if(present[i]||search)present[i]=read(i,out states[i]);
                if(!present[i])states[i]=default;else Count++;
            }
            int user=User;
            if(user<0||!present[user])user=Array.IndexOf(present,true);
            // Another pad takes over only while this one rests.
            if(user>=0&&!Used(states[user]))for(int i=0;i<Users;i++)if(present[i]&&Used(states[i])){user=i;break;}
            bool fresh=user!=User||!focused||!wasFocused;
            User=user;wasFocused=focused;
            now=user>=0&&focused?states[user]:default;
            before=held;held=0;
            for(int i=0;i<Masks.Length;i++)if((now.Buttons&Masks[i])!=0)held|=1<<i;
            // A button already down in a new pad, or on return to the window, is not a press;
            // the press that brings a second pad in only chooses that pad.
            if(fresh)before=held;
        }
        private static bool Used(in State s)=>s.Buttons!=0||s.LeftTrigger>100||s.RightTrigger>100||
            Math.Abs((int)s.Lx)>16000||Math.Abs((int)s.Ly)>16000||Math.Abs((int)s.Rx)>16000||Math.Abs((int)s.Ry)>16000;
        private static float Stick(short value)=>Math.Max(-1,value/32767f);
        private int Pad(int mask)=>(now.Buttons&mask)!=0?1:0;
        // Sticks: right and down are positive. D-pad: right and up.
        public float Axis(int index)
        {
            switch(index)
            {
                case 0:return Stick(now.Lx);
                case 1:return -Stick(now.Ly);
                case 2:return (now.LeftTrigger-now.RightTrigger)/255f;
                case 3:return Stick(now.Rx);
                case 4:return -Stick(now.Ry);
                case 5:return Pad(Right)-Pad(Left);
                case 6:return Pad(Up)-Pad(Down);
                case 8:return now.LeftTrigger/255f;
                case 9:return now.RightTrigger/255f;
                default:return 0;
            }
        }
        public bool Held(int button)=>button>=0&&button<Masks.Length&&(held&1<<button)!=0;
        public bool Pressed(int button)=>Held(button)&&(before&1<<button)==0;
        // Which reading a profile gets. A calibrated or explicitly chosen device, such as
        // a wheel, keeps Unity's; an automatic one takes the gamepad when there is one.
        public string Choose(SpatialGamepadProfile profile,string[] names)
        {
            string unity=profile.DeviceIdentity(names);
            if(!Connected||!profile.Valid||profile.ExplicitDevices||
                profile.HasCalibration&&unity!=null&&profile.CalibrationMatches(unity))return unity;
            return Identity;
        }
    }
}
