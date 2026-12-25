#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Plays the running sounds of DrivingSynth and the single hits on top.
    internal sealed class RefinedDrivingAudio : IDisposable
    {
        private GameObject root;
        private DrivingSynthVoice voice;
        private AudioSource running,events;
        private readonly AudioClip[] clips=new AudioClip[Enum.GetValues(typeof(RefinedDrivingSound.Kind)).Length];
        private readonly int cylinders;
        private float impactCooldown,scrape;
        private long sparks=-1;
        private int cracked,broken,clicks=-1,strokes=-1;
        private bool braked,cranking;
        private RefinedDrivingPowertrain.GearLever? lever;
        private uint turn=1;
        public RefinedDrivingAudio(Transform parent,int cylinders)
        {
            this.cylinders=cylinders;
            try
            {
                root=new GameObject("Driving procedural audio");
                root.transform.SetParent(parent,false);
                for(int i=0;i<clips.Length;i++)
                {
                    var kind=(RefinedDrivingSound.Kind)i;
                    var pcm=RefinedDrivingSound.Generate(kind);
                    clips[i]=AudioClip.Create(kind.ToString(),pcm.Length,1,RefinedDrivingSound.SampleRate,false);
                    if(clips[i]==null||!clips[i].SetData(pcm,0))throw new InvalidOperationException("Could not create "+kind+" clip");
                }
                events=Source(root);
                var item=new GameObject("Running sounds");item.transform.SetParent(root.transform,false);
                running=Source(item);voice=item.AddComponent<DrivingSynthVoice>();
            }
            catch{Dispose();throw;}
        }
        private static AudioSource Source(GameObject item)
        {
            var source=item.AddComponent<AudioSource>();
            source.playOnAwake=false;source.spatialBlend=0;source.dopplerLevel=0;source.volume=1;
            return source;
        }
        private void Play(RefinedDrivingSound.Kind kind,float gain,float vary=.08f)
        {
            // Never quite the same twice; the pitch belongs to the whole source.
            turn=unchecked(turn*1664525u+1013904223u);events.pitch=1+vary*((turn>>8)/8388607.5f-1);
            events.PlayOneShot(clips[(int)kind],gain);
        }
        // Metres between the car and somebody listening outside.
        public float Distance;
        // Ears in the driver's seat.
        public bool Inside;
        private float Loudness=>1/(1+Mathf.Max(0,Distance-1)/4.5f);
        public void Update(bool active,double rpm,double load,double speed,float impactGain,bool shifted,float dt,float rain=0,float wet=0,CarControls controls=null,RefinedDrivingPowertrain.GearLever? gearLever=null,bool parkingBrake=false)
        {
            if(!active){Stop();return;}
            impactCooldown=Mathf.Max(0,impactCooldown-dt);events.volume=Loudness*.7f;
            var heard=default(DrivingSoundScene);heard.Contact=1;DrivingEffectsSlot.Current?.Listen(ref heard);
            // Sparks per second tell how hard metal rubs along a wall or the road.
            float rubbing=sparks<0||heard.Sparks<sparks||dt<=0?0:Mathf.Clamp01((heard.Sparks-sparks)/dt/1400);sparks=heard.Sparks;
            scrape=Mathf.Lerp(scrape,rubbing,RefinedDrivingHandling.Blend(rubbing>scrape?22:7,dt));
            voice.Synth?.Set(new DrivingSynth.State{Active=true,Rpm=rpm,Load=load,Speed=speed,Slide=heard.Slide,Contact=heard.Contact,
                Surface=heard.Surface,Scrape=scrape,Fire=heard.Fire,Cylinders=cylinders,Rain=rain,Wet=wet,Horn=controls!=null&&controls.Horn?1:0,Away=1-Loudness,Inside=Inside?1:0});
            if(!running.isPlaying)running.Play();
            if(impactGain>0&&impactCooldown<=0)
            {
                bool wreck=impactGain>=RefinedDrivingSound.CrashGain;
                Play(!wreck?RefinedDrivingSound.Kind.Knock:(turn&256)==0?RefinedDrivingSound.Kind.Crash:RefinedDrivingSound.Kind.Crush,Mathf.Clamp01(impactGain*1.2f));
                impactCooldown=wreck?.3f:.16f;
            }
            if(heard.BrokenWindows>broken)Play(RefinedDrivingSound.Kind.GlassBreak,Mathf.Min(1,.45f+.15f*(heard.BrokenWindows-broken)),.12f);
            else if(heard.CrackedWindows+heard.BrokenWindows>cracked+broken)Play(RefinedDrivingSound.Kind.GlassCrack,.45f,.12f);
            cracked=heard.CrackedWindows;broken=heard.BrokenWindows;
            if(shifted)Play(RefinedDrivingSound.Kind.Shift,Inside?.07f:.035f);
            if(controls==null)return;
            if(clicks>=0&&controls.Clicks!=clicks)Play(controls.Clicks%2==1?RefinedDrivingSound.Kind.RelayOn:RefinedDrivingSound.Kind.RelayOff,.14f,.01f);
            if(strokes>=0&&controls.Strokes!=strokes)Play(RefinedDrivingSound.Kind.Wiper,Mathf.Lerp(.15f,.10f,rain),.05f);
            if(controls.Cranking&&!cranking)Play(RefinedDrivingSound.Kind.Starter,.55f,.02f);
            if(clicks>=0&&gearLever!=lever)Play(RefinedDrivingSound.Kind.Lever,.3f,.04f);
            if(clicks>=0&&parkingBrake!=braked)Play(parkingBrake?RefinedDrivingSound.Kind.Ratchet:RefinedDrivingSound.Kind.Lever,.3f,.03f);
            clicks=controls.Clicks;strokes=controls.Strokes;cranking=controls.Cranking;lever=gearLever;braked=parkingBrake;
        }
        public void Stop()
        {
            voice?.Synth?.Set(default);
            if(events!=null)events.Stop();
            impactCooldown=0;scrape=0;sparks=-1;clicks=strokes=-1;
        }
        public void Dispose()
        {
            Stop();
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);root=null;}
            for(int i=0;i<clips.Length;i++)
            {if(clips[i]!=null)UnityEngine.Object.Destroy(clips[i]);clips[i]=null;}
            running=events=null;voice=null;
        }
    }
}
#endif
