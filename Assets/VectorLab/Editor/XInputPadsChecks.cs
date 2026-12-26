using System;
using VectorLab.Research;

namespace VectorLab
{
    public static class XInputPadsChecks
    {
        private static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException("XInput pads: "+message);}
        public static void Run()
        {
            var there=new bool[4];var state=new XInputPads.State[4];int asked=0;double t=0;
            var pads=new XInputPads((int i,out XInputPads.State s)=>{asked++;s=there[i]?state[i]:default;return there[i];});
            void Frame(bool focus=true){t+=1/60.0;pads.Poll(t,focus);}
            Frame();Require(!pads.Connected&&pads.Axis(9)==0&&!pads.Held(0),"No pad reads as rest");
            asked=0;for(int i=0;i<60;i++)Frame();Require(asked<=12,"Empty places are asked rarely: "+asked);
            // Switched on while the game runs.
            there[1]=true;for(int i=0;i<31;i++)Frame();
            Require(pads.Connected&&pads.User==1&&pads.Count==1,"Pad switched on later is found");
            state[1]=new XInputPads.State{RightTrigger=255,LeftTrigger=51,Lx=32767,Ly=32767,Rx=-32768,Ry=-32768,Buttons=0x1000|0x0001|0x0008};Frame();
            Require(pads.Axis(9)==1&&pads.Axis(8)==.2f&&pads.Axis(0)==1&&pads.Axis(1)==-1&&pads.Axis(3)==-1&&pads.Axis(4)==1&&
                pads.Axis(5)==1&&pads.Axis(6)==1&&pads.Axis(15)==0,"Axes as Unity numbers them");
            for(int i=0;i<SpatialGamepadProfile.AxisCount;i++)Require(SpatialGamepadProfile.ValidRaw(pads.Axis(i)),"Axis range "+i);
            Require(pads.Pressed(0)&&pads.Held(0)&&!pads.Held(1)&&!pads.Held(19)&&!pads.Held(-1),"Press");
            Frame();Require(pads.Held(0)&&!pads.Pressed(0),"One press");
            ushort[] order={0x1000,0x2000,0x4000,0x8000,0x0100,0x0200,0x0020,0x0010,0x0040,0x0080};
            for(int i=0;i<order.Length;i++)
            {
                state[1]=default;Frame();state[1].Buttons=order[i];Frame();
                for(int k=0;k<20;k++)Require(pads.Pressed(k)==(k==i),"Button order "+i+" "+k);
            }
            // Out of the window nothing arrives, and a held button is no press on return.
            Frame(false);Require(pads.Connected&&!pads.Held(9),"No input without focus");
            Frame();Require(pads.Held(9)&&!pads.Pressed(9),"Return with a held button");
            // A second pad: resting it changes nothing, touching it takes over, but not from a pad in use.
            there[0]=true;for(int i=0;i<31;i++)Frame();Require(pads.User==1&&pads.Count==2,"Second pad waits");
            state[0].Buttons=0x2000;Frame();Require(pads.User==1,"Pad in use stays");
            state[1]=default;Frame();Require(pads.User==0&&!pads.Pressed(1),"Touched pad takes over");
            there[0]=false;state[0]=default;Frame();Require(pads.User==1,"Back to the pad that is left");
            // While the game checks itself, only the pretended pad counts.
            state[1].Buttons=0x1000;pads.Deaf=true;Frame();Require(!pads.Connected&&!pads.Held(0),"A pad in somebody's hands takes no part in a check");
            pads.Pretend=new XInputPads.State{Buttons=0x2000};Frame();Require(pads.Held(1),"The pretended pad works");
            pads.Pretend=null;pads.Deaf=false;state[1]=default;for(int i=0;i<31;i++)Frame();Require(pads.User==1&&!pads.Held(1),"Afterwards the real one is back");
            // The rule that lost the gamepad: two names in Unity's list.
            var auto=new SpatialGamepadProfile();var two=new[]{"Pad","Other"};
            Require(auto.DeviceIdentity(two)==null&&pads.Choose(auto,two)==XInputPads.Identity&&
                pads.Choose(auto,new string[0])==XInputPads.Identity&&pads.Choose(auto,new[]{"Pad"})==XInputPads.Identity,"Automatic takes the gamepad");
            var several=new SpatialGamepadProfile();several.SetExplicitDevices(true);
            Require(pads.Choose(several,two)==several.DeviceIdentity(two),"Chosen devices stay with Unity");
            var wheel=new SpatialGamepadProfile();string name=wheel.DeviceIdentity(new[]{"Wheel"});wheel.SetCalibration(0,new SpatialAxisCalibration(-1,0,1),name);
            Require(pads.Choose(wheel,new[]{"Wheel"})==name,"Calibrated wheel stays with Unity");
            there[1]=false;Frame();
            Require(!pads.Connected&&pads.Choose(auto,new[]{"Wheel"})==auto.DeviceIdentity(new[]{"Wheel"})&&pads.Choose(auto,new string[0])==null,"Unplugged");
            UnityEngine.Debug.Log("VECTOR LAB XINPUT PADS PASS | late, several, focus, axes, buttons");
        }
    }
}
