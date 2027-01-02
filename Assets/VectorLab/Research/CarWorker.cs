using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace VectorLab.Research
{
    // One thread that works out the next tick of the car while the picture is being drawn. One piece of work at a time;
    // whoever wants to look at the car waits for it first.
    public sealed class CarWorker:IDisposable
    {
        private readonly ManualResetEventSlim wanted=new ManualResetEventSlim(false,0),done=new ManualResetEventSlim(true,200);
        private readonly Thread thread;
        private Action work;
        private Exception trouble;
        private volatile bool ends;
        public bool Busy=>!done.IsSet;
        public CarWorker():this("Car ahead"){}
        internal CarWorker(string name)
        {
            thread=new Thread(Run){IsBackground=true,Name=name,Priority=ThreadPriority.AboveNormal};
            thread.Start();
        }
        public void Begin(Action what)
        {
            if(ends)throw new ObjectDisposedException(nameof(CarWorker));
            Finish();work=what;done.Reset();wanted.Set();
        }
        // Waits for the work and hands on what went wrong in it.
        public void Finish()
        {
            done.Wait();var e=trouble;trouble=null;if(e!=null)ExceptionDispatchInfo.Capture(e).Throw();
        }
        // Waits without caring how it went: the car is thrown away.
        public void Drop(){done.Wait();trouble=null;}
        private void Run()
        {
            while(true)
            {
                wanted.Wait();wanted.Reset();if(ends)return;
                try{work();}catch(Exception e){trouble=e;}
                finally{work=null;done.Set();}
            }
        }
        public void Dispose()
        {
            if(ends)return;
            done.Wait();
            ends=true;
            wanted.Set();
            if(thread!=null&&thread.IsAlive)thread.Join(2000);
            wanted.Dispose();
            done.Dispose();
        }
    }
}
