#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Lets the menus, the title and the loading screen be heard.
    public sealed partial class RefinedSkinPreview
    {
        private AudioSource menuVoice,loadVoice;
        private AudioListener menuEars;
        private readonly Dictionary<MenuSound.Kind,AudioClip> menuClips=new Dictionary<MenuSound.Kind,AudioClip>();
        private readonly Dictionary<MenuSound.Kind,float> menuHeardAt=new Dictionary<MenuSound.Kind,float>();
        private int menuEarsSince;
        private float loadLoud;
        private bool titleHeard;
        // How often each was played; the menu check looks at it.
        private readonly Dictionary<MenuSound.Kind,int> menuPlayed=new Dictionary<MenuSound.Kind,int>();
        // The camera has no ears until the first car is built, and the title comes before it.
        private bool MenuEars()
        {
            if(Application.isBatchMode||drivingCamera==null)return false;
            if(menuEars==null||!menuEars.isActiveAndEnabled)
            {
                menuEars=FindFirstObjectByType<AudioListener>();
                if(menuEars==null)menuEars=drivingCamera.gameObject.AddComponent<AudioListener>();
                menuEarsSince=Time.frameCount;AudioListener.volume=gameSettings.Volume;
            }
            // A silent run needs a frame to find them.
            return Time.frameCount>menuEarsSince+2;
        }
        private AudioClip MenuClip(MenuSound.Kind kind)
        {
            if(menuClips.TryGetValue(kind,out var clip)&&clip!=null)return clip;
            var data=MenuSound.Create(kind);clip=AudioClip.Create("Menu "+kind,data.Length,1,MenuSound.Rate,false);clip.SetData(data,0);return menuClips[kind]=clip;
        }
        private AudioSource MenuSource(bool loop)
        {var s=gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.loop=loop;s.spatialBlend=0;s.dopplerLevel=0;s.priority=0;return s;}
        private void MenuHear(MenuCue cue)=>MenuPlay(MenuSound.Of(cue));
        private void MenuPlay(MenuSound.Kind kind)
        {
            if(menu==null||soundMuted||gameSettings.MenuSounds<=0||!MenuEars())return;
            // A slider that is dragged ticks; it does not buzz.
            float now=Time.unscaledTime;if(menuHeardAt.TryGetValue(kind,out float last)&&now-last<.045f)return;menuHeardAt[kind]=now;
            if(menuVoice==null)menuVoice=MenuSource(false);
            menuVoice.PlayOneShot(MenuClip(kind),gameSettings.MenuSounds);menuPlayed.TryGetValue(kind,out int times);menuPlayed[kind]=times+1;
        }
        // Once a frame: the title, and the chord under the loading screen.
        private void StepMenuSound()
        {
            if(!MenuEars())return;
            var j=journey;bool boot=j!=null&&j.Kind==SceneCurtain.Kind.Boot;
            if(boot&&!titleHeard){titleHeard=true;MenuPlay(MenuSound.Kind.Title);}
            // Not for the short way back to the start, nor while a finished scene waits for the warning to be read.
            bool loads=j!=null&&j.Builds&&!j.Done&&(boot||j.Kind==SceneCurtain.Kind.Travel)&&(!j.Started||building!=null);
            loadLoud=Mathf.MoveTowards(loadLoud,loads?1:0,Mathf.Min(Time.unscaledDeltaTime,.05f)*(loads?1.1f:1.8f));
            float volume=soundMuted?0:loadLoud*loadLoud*gameSettings.MenuSounds;
            if(volume<=0){if(loadVoice!=null&&loadVoice.isPlaying)loadVoice.Stop();return;}
            if(loadVoice==null){loadVoice=MenuSource(true);loadVoice.clip=MenuClip(MenuSound.Kind.Loading);}
            loadVoice.volume=volume;
            if(!loadVoice.isPlaying){loadVoice.Play();menuPlayed.TryGetValue(MenuSound.Kind.Loading,out int times);menuPlayed[MenuSound.Kind.Loading]=times+1;}
        }
        private void ReleaseMenuSound()
        {
            foreach(var source in new[]{menuVoice,loadVoice})if(source!=null){source.Stop();Destroy(source);}
            foreach(var clip in menuClips.Values)if(clip!=null)Destroy(clip);
            menuVoice=loadVoice=null;menuClips.Clear();
        }
    }
}
#endif
