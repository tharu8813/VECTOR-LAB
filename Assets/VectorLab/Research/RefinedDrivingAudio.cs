#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Sends the state of the car to DrivingSynth and strikes the single sounds in it, each at
    // the place where it happens. Everything runs through the one synthesizer, so cabin, windows,
    // direction and echo are the same for all.
    internal sealed class RefinedDrivingAudio : IDisposable
    {
        private const double Single=.7;
        private GameObject root;
        private DrivingSynthVoice voice;
        private AudioSource running;
        private readonly float[][] clips=new float[Enum.GetValues(typeof(RefinedDrivingSound.Kind)).Length][];
        private readonly int cylinders;
        private readonly CarStyle style;
        public bool Fits(CarStyle other,int cylinders)=>style==other&&this.cylinders==cylinders;
        private float impactCooldown;
        private int cracked,broken,clicks=-1,strokes=-1;
        private bool braked,cranking;
        private RefinedDrivingPowertrain.GearLever? lever;
        private uint turn=1;
        private static readonly DrivingSynth.Place Gearbox=new DrivingSynth.Place(0,.55),WiperLeft=new DrivingSynth.Place(-.6,.95),WiperRight=new DrivingSynth.Place(.6,.95),HandBrake=new DrivingSynth.Place(.05,-.15);
        public RefinedDrivingAudio(Transform parent,int cylinders,CarStyle style=null)
        {
            this.style=style??CarStyle.First;
            this.cylinders=cylinders;
            try
            {
                root=new GameObject("Driving procedural audio");
                root.transform.SetParent(parent,false);
                for(int i=0;i<clips.Length;i++)clips[i]=RefinedDrivingSound.Generate((RefinedDrivingSound.Kind)i,this.style.Chimes);
                running=root.AddComponent<AudioSource>();running.playOnAwake=false;running.spatialBlend=0;running.dopplerLevel=0;running.volume=1;
                voice=root.AddComponent<DrivingSynthVoice>();
            }
            catch{Dispose();throw;}
        }
        // The sound card's own share of one core for the synthesizer since the last call, percent.
        public double Cost()=>voice!=null?voice.Cost():0;
        private void Play(RefinedDrivingSound.Kind kind,double gain,double vary,DrivingSynth.Place from,DrivingSynth.Place? to=null,double through=.35,bool within=false)
        {
            // Never quite the same twice.
            turn=unchecked(turn*1664525u+1013904223u);
            voice.Synth?.Strike(clips[(int)kind],gain*Single,1+vary*((turn>>8)/8388607.5-1),from,to,through,within);
        }
        // Metres between the car and somebody listening outside make everything of the car softer.
        public static double Away(float metres)=>1-1/(1+Math.Max(0,metres-1)/4.5);
        // A wheel against a kerb: felt through the body as much as heard.
        public void Kerb(int wheel,double gain)
        {if(impactCooldown<=0)Play(RefinedDrivingSound.Kind.Kerb,gain*1.15,.06,DrivingSynth.Blow(wheel),through:.6);}
        public void Impact(float gain,DrivingSynth.Place from)
        {
            if(gain<=0||impactCooldown>0)return;
            bool wreck=gain>=RefinedDrivingSound.CrashGain;
            Play(!wreck?RefinedDrivingSound.Kind.Knock:(turn&256)==0?RefinedDrivingSound.Kind.Crash:RefinedDrivingSound.Kind.Crush,Mathf.Clamp(gain*1.45f,.18f,1.45f),.08,from,through:.65);
            impactCooldown=wreck?.24f:.12f;
        }
        public DrivingSynth.Broadcast Station{set{if(voice!=null&&voice.Synth!=null)voice.Synth.Station=value;}}
        // The car's own loudspeaker. From behind the car the driver still has to hear it.
        public void Say(in CarChimes.Tone tone,double volume,bool inside,bool onFoot)
        {if(volume>0)Play(tone.Kind,tone.Gain*volume*(inside||onFoot?1:2.4),0,new DrivingSynth.Place(tone.Right,tone.Ahead),within:tone.Kind!=RefinedDrivingSound.Kind.Lock&&tone.Kind!=RefinedDrivingSound.Kind.Unlock);}
        public void Update(bool active,DrivingSynth.State state,in DrivingSoundScene heard,bool shifted,float dt,CarControls controls=null,RefinedDrivingPowertrain.GearLever? gearLever=null,bool parkingBrake=false)
        {
            if(!active){Stop();return;}
            impactCooldown=Mathf.Max(0,impactCooldown-dt);
            state.Active=true;state.Cylinders=cylinders;state.Voice=style.Engine;voice.Synth?.Set(state);
            if(!running.isPlaying)running.Play();
            var glass=new DrivingSynth.Place(state.OpenRight>state.OpenLeft?.6:-.6,.3);
            if(heard.BrokenWindows>broken)Play(RefinedDrivingSound.Kind.GlassBreak,Math.Min(1,.45+.15*(heard.BrokenWindows-broken)),.12,glass);
            else if(heard.CrackedWindows+heard.BrokenWindows>cracked+broken)Play(RefinedDrivingSound.Kind.GlassCrack,.45,.12,DrivingSynth.Dash);
            cracked=heard.CrackedWindows;broken=heard.BrokenWindows;
            if(shifted)Play(RefinedDrivingSound.Kind.Shift,.07,.08,Gearbox,through:.7);
            if(controls==null)return;
            if(clicks>=0&&controls.Clicks!=clicks)Play(controls.Clicks%2==1?RefinedDrivingSound.Kind.RelayOn:RefinedDrivingSound.Kind.RelayOff,state.Away>.01?.14:RefinedDrivingSound.RelayGain(state.Inside),.01,new DrivingSynth.Place(-.36,.6),within:true);
            if(strokes>=0&&controls.Strokes!=strokes)
            {
                // To one side and back again.
                bool back=controls.Strokes%2==0;
                Play(RefinedDrivingSound.Kind.Wiper,Mathf.Lerp(.055f,.04f,(float)state.Rain),.04,back?WiperLeft:WiperRight,back?WiperRight:WiperLeft,.6);
            }
            if(controls.Cranking&&!cranking)Play(RefinedDrivingSound.Kind.Starter,.55,.02,DrivingSynth.Engine,through:.5);
            if(clicks>=0&&gearLever!=lever)Play(RefinedDrivingSound.Kind.Lever,.3,.04,DrivingSynth.Lever,within:true);
            if(clicks>=0&&parkingBrake!=braked)Play(parkingBrake?RefinedDrivingSound.Kind.Ratchet:RefinedDrivingSound.Kind.Lever,.3,.03,HandBrake,within:true);
            clicks=controls.Clicks;strokes=controls.Strokes;cranking=controls.Cranking;lever=gearLever;braked=parkingBrake;
        }
        public void Stop()
        {
            if(voice!=null&&voice.Synth!=null){voice.Synth.Set(default);voice.Synth.Hush();}
            impactCooldown=0;clicks=strokes=-1;
        }
        public void Dispose()
        {
            Stop();
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);root=null;}
            running=null;voice=null;
        }
    }
}
#endif
