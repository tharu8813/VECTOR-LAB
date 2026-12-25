using System;

namespace VectorLab.Research
{
    // What a crushed nose does to the engine: the radiator leaks steam, then hot oil
    // smokes, and in the worst case it catches fire a few seconds later. Driven on
    // without water the engine cooks itself. Tuned for the game, not measured.
    public sealed class EngineHarm
    {
        // Crush of the front rails in metres where the radiator goes, and where all is lost.
        public const float First=.035f,Last=.17f;
        public const float SteamFrom=.12f,SmokeFrom=.42f,FireFrom=.85f;
        // Seconds from the damage to the first flame, to a full fire, and how long it burns.
        public const float Fuse=3.5f,Spread=11,Burns=100;
        // Seconds at full power that cook an engine with no water left.
        public const float CooksIn=75;
        public float Crushed { get; private set; }
        public float Heat { get; private set; }
        public float Fire { get; private set; }
        private float fuse,burnt;
        // 0 whole to 1 wrecked.
        public float Level=>Math.Min(1,Math.Max(Crushed,Heat));
        public bool Burning=>Fire>0;
        public bool Stopped { get; private set; }
        public float Steam=>Level<SteamFrom?0:Math.Min(1,(Level-SteamFrom)/.2f)*(1-.7f*Smoke);
        public float Smoke=>Level<SmokeFrom?0:Math.Min(1,(Level-SmokeFrom)/(FireFrom-SmokeFrom));
        // Share of its power the engine still gives.
        public float Power=>Stopped?0:1-.55f*Smoke;
        public void Reset(){Crushed=Heat=Fire=fuse=burnt=0;Stopped=false;}
        // front: lasting crush of the front rails. running: pedal and engine speed, 0 to 1.
        public void Step(double mean,double most,bool on,double working,float dt)
        {
            float x=(float)(.6*mean+.4*most);Crushed=Math.Max(Crushed,Math.Min(1,Math.Max(0,(x-First)/(Last-First))));
            if(on&&!Stopped&&Level>=SteamFrom)Heat=Math.Min(1,Math.Max(Heat,Math.Min(Crushed,.3f))+(float)(.15+.85*working)*Math.Min(1,Level*2)/CooksIn*dt);
            if(Level>=FireFrom&&Fire==0&&burnt==0&&(fuse+=dt)>=Fuse)Fire=.02f;
            if(Fire>0)
            {
                burnt+=dt;Fire=burnt<Burns?Math.Min(1,Fire+dt/Spread):Math.Max(0,Fire-dt/25);
            }
            Stopped|=Fire>.35f||Heat>=1||Crushed>=1;
        }
    }
}
