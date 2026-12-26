using System;

namespace VectorLab.Research
{
    // The left trigger of a pad with the simple automatic: it brakes, and pressed anew while the car
    // stands it drives backwards. Quick fingers count: a trigger let go only half way and pressed again
    // is a new press, and one pressed again while the car still rolls backwards goes on backwards.
    public sealed class BrakeTrigger
    {
        // A car this slow is about to stand; pressed then, the pedal brakes first and goes on backwards.
        public const float Slow=1.2f,Travel=.2f;
        private float high,low;
        private bool down;
        public bool Backs { get; private set; }
        public void Reset(){high=low=0;down=Backs=false;}
        // Speed along the car, m/s. True while the trigger is the pedal for going backwards.
        public bool Step(float trigger,float gas,float speed,bool automatic)
        {
            bool press=false;
            if(trigger<=0){down=false;high=low=0;}
            else if(down)
            {
                high=Math.Max(high,trigger);
                if(high-trigger>=Travel){down=false;low=trigger;high=0;}
            }
            if(!down&&trigger>0)
            {
                low=Math.Min(low,trigger);
                if(low<=0||trigger-low>=Travel){press=true;down=true;high=trigger;}
            }
            if(trigger<=0||gas>.05f||!automatic)Backs=false;
            else if(press)Backs=speed<=Slow;
            return Backs;
        }
    }
}
