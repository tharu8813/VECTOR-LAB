#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Main-thread clip playback, independent of the physics solver.
    internal sealed class RefinedDrivingAudio : IDisposable
    {
        private GameObject root;
        private AudioSource engine,tire,events;
        private readonly AudioClip[] clips=new AudioClip[4];
        private float impactCooldown;
        public RefinedDrivingAudio(Transform parent)
        {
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
                engine=Source(true,clips[0]);tire=Source(true,clips[1]);events=Source(false,null);
            }
            catch{Dispose();throw;}
        }
        private AudioSource Source(bool loop,AudioClip clip)
        {
            var source=root.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=loop;source.clip=clip;
            source.spatialBlend=0;source.dopplerLevel=0;source.volume=0;
            return source;
        }
        public void Update(bool active,double rpm,double torque,bool shifting,float tireGain,float impactGain,bool shifted,float dt)
        {
            if(!active){Stop();return;}
            impactCooldown=Mathf.Max(0,impactCooldown-dt);
            engine.pitch=RefinedDrivingSound.EnginePitch(rpm);
            engine.volume=Mathf.Lerp(engine.volume,RefinedDrivingSound.EngineGain(torque,shifting),RefinedDrivingHandling.Blend(12,dt));
            tire.volume=Mathf.Lerp(tire.volume,tireGain,RefinedDrivingHandling.Blend(10,dt));
            if(!engine.isPlaying)engine.Play();
            if(!tire.isPlaying)tire.Play();
            events.volume=1;
            if(impactGain>0&&impactCooldown<=0)
            {events.PlayOneShot(clips[2],impactGain);impactCooldown=.22f;}
            if(shifted)events.PlayOneShot(clips[3],.20f);
        }
        public void Stop()
        {
            if(engine!=null){engine.Stop();engine.volume=0;}
            if(tire!=null){tire.Stop();tire.volume=0;}
            if(events!=null)events.Stop();
            impactCooldown=0;
        }
        public void Dispose()
        {
            Stop();
            if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);root=null;}
            for(int i=0;i<clips.Length;i++)
            {if(clips[i]!=null)UnityEngine.Object.Destroy(clips[i]);clips[i]=null;}
            engine=tire=events=null;
        }
    }
}
#endif
