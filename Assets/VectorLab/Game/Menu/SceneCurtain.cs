using System;

namespace VectorLab.Game.Menu
{
    // Between two scenes: the picture goes, something is worked on behind it, the new
    // picture comes. Only the timing; what is worked on is told by whoever asks.
    public sealed class SceneCurtain
    {
        public enum Phase { Open, Closing, Held, Opening }
        // Starting the game, another place, the same place anew, and a blink between two views.
        public enum Kind { Boot, Travel, Again, Blink }
        public Phase Now { get; private set; }
        public Kind What { get; private set; }
        public bool Still;
        private float clock;
        // Seconds of closing, the least time held, and of opening.
        public static (float Close,float Hold,float Open) Times(Kind kind)=>kind==Kind.Boot?(0,1.5f,.9f):kind==Kind.Travel?(.35f,.7f,.8f):kind==Kind.Again?(.16f,0,.35f):(.09f,0,.17f);
        // 0 with the scene in full sight, 1 with none of it.
        public float Cover
        {
            get
            {
                var t=Times(What);
                return Now==Phase.Open?0:Now==Phase.Held?1:Now==Phase.Closing?UiMotion.Smooth(t.Close<=0?1:clock/t.Close):1-UiMotion.Smooth(clock/t.Open);
            }
        }
        public bool Covered=>Now==Phase.Held;
        // Shown long enough to be read rather than flash by.
        public bool Rested=>Now==Phase.Held&&(Still||clock>=Times(What).Hold);
        public float HeldFor=>Now==Phase.Held?clock:0;
        public void Close(Kind kind)
        {
            float from=Now==Phase.Opening?Cover:0;What=kind;float close=Times(kind).Close;
            if(Still||close<=0||Now==Phase.Held){Now=Phase.Held;clock=0;return;}
            Now=Phase.Closing;clock=0;
            // Turned round half way it goes on from there.
            if(from>0)for(int i=0;i<64&&Cover<from;i++)clock+=close/64;
        }
        public void Open(){if(Now==Phase.Open)return;Now=Still?Phase.Open:Phase.Opening;clock=0;}
        public void Step(float dt)
        {
            if(Now==Phase.Open||!(dt>0))return;
            // Building something takes long frames; none of them may swallow the fade.
            clock+=Math.Min(dt,Now==Phase.Held?1:.05f);var t=Times(What);
            if(Now==Phase.Closing&&clock>=t.Close){Now=Phase.Held;clock=0;}
            else if(Now==Phase.Opening&&clock>=t.Open)Now=Phase.Open;
        }
    }
}
