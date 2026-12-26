using System;
using System.Collections.Generic;

namespace VectorLab.Game.Menu
{
    // Values that glide to where they should be, by name, and the curves everything
    // on the screen moves with. Knows nothing about drawing.
    public sealed class UiMotion
    {
        private readonly Dictionary<(string,int),float> values=new Dictionary<(string,int),float>();
        // Everything arrives at once: for checks that take pictures.
        public bool Still;
        public float Dt { get; private set; }
        public float Now { get; private set; }
        // A long frame is a hitch, not time in which something was seen to move.
        public void Step(float dt){Dt=float.IsNaN(dt)?0:Math.Max(0,Math.Min(.05f,dt));Now+=Dt;}
        // Rate is how much of the way is left behind in a second, as a power of e. A new value begins at from.
        public float To(string name,int index,float target,float rate,float from)
        {
            var key=(name,index);if(!values.TryGetValue(key,out float at))at=from;
            if(Still||float.IsNaN(at))at=target;else{at+=(target-at)*(1-(float)Math.Exp(-rate*Dt));if(Math.Abs(target-at)<1e-3f)at=target;}
            values[key]=at;return at;
        }
        public float To(string name,int index,float target,float rate)=>To(name,index,target,rate,target);
        public void Set(string name,int index,float value)=>values[(name,index)]=value;
        public void Forget(string name,int index=0)=>values.Remove((name,index));
        public static float Unit(float t)=>float.IsNaN(t)?0:t<0?0:t>1?1:t;
        // Sets off at once and settles gently: things that come in.
        public static float Out(float t){t=1-Unit(t);return 1-t*t*t;}
        // Gently at both ends: cameras and fades.
        public static float Smooth(float t){t=Unit(t);return t*t*t*(t*(t*6-15)+10);}
    }
}
