using System;
using System.Threading;

namespace VectorLab.Research
{
    // The parts of a town are laid out when they are first asked for, and they ask each other. The game
    // and the work beside it ask at the same time, so one lock holds for all of them.
    internal static class TownLock
    {
        private static readonly object key=new object();
        // The stations ask for the shops as soon as they are used at all. They are there before anybody
        // takes the lock, or one thread holds it and waits for them while another has begun them and waits for it.
        public static object Key(){_=SpatialCityStation.Sites;return key;}
        public static T Once<T>(ref T kept,Func<T> make) where T:class
        {
            lock(Key()){if(kept==null)Volatile.Write(ref kept,make());return kept;}
        }
    }
}
