#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // The navigation speaks: with the voice Windows has, from the car's speakers or the phone of somebody on foot.
    public sealed partial class RefinedSkinPreview
    {
        private readonly GuideWords guideWords=new GuideWords();
        private SpokenVoice guideSpeech;
        private AudioSource guideVoice;
        private AudioClip guideClip;
        private string guideSaid="";
        private int guideSentences;
        private bool guideVoiceTold,guideHeard;
        // The radio steps back while the navigation speaks.
        private float voiceDuck=1;
        private void WorkGuideVoice()
        {
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);bool speaking=guideVoice!=null&&guideVoice.isPlaying;voiceDuck=Mathf.MoveTowards(voiceDuck,speaking?.25f:1,dt*(speaking?5:1.6f));
            if(guideVoice!=null)guideVoice.volume=soundMuted?0:OnFoot?.55f:InDriverSeat?.85f:.6f;
            string text=guide!=null&&CityMap?guideWords.Step(guide,Math.Abs(DrivingForwardSpeed),OnFoot,PlayerKorean,dt):null;
            bool on=(gameSettings==null||gameSettings.GuideVoice)&&(OnFoot||ScreenPower);
            if(text!=null&&on)
            {
                guideSaid=text;guideSentences++;
                if(!Application.isBatchMode)
                {
                    try{guideSpeech??=new SpokenVoice(Application.temporaryCachePath);guideSpeech.Say(text,PlayerKorean);}
                    catch(Exception e){Debug.LogWarning("VECTOR LAB VOICE | "+e.Message);}
                }
            }
            if(guideSpeech==null)return;
            if(guideSpeech.Trouble!=null&&!guideVoiceTold){guideVoiceTold=true;Debug.LogWarning("VECTOR LAB VOICE | "+guideSpeech.Trouble);}
            var said=guideSpeech.Take();if(said==null||!on||said.Data.Length<400)return;
            if(guideVoice==null){guideVoice=gameObject.AddComponent<AudioSource>();guideVoice.playOnAwake=false;guideVoice.spatialBlend=0;guideVoice.dopplerLevel=0;guideVoice.ignoreListenerPause=false;}
            guideVoice.Stop();if(guideClip!=null)Destroy(guideClip);guideClip=AudioClip.Create("Navigation",said.Data.Length,1,said.Rate,false);guideClip.SetData(said.Data,0);guideVoice.clip=guideClip;guideVoice.Play();
            if(!guideHeard){guideHeard=true;Debug.Log("VECTOR LAB VOICE | speaks, "+guideClip.length.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" s: "+said.Text);}
        }
        private void ReleaseGuideVoice(){guideSpeech?.Dispose();guideSpeech=null;if(guideClip!=null)Destroy(guideClip);guideClip=null;}
    }
}
#endif
