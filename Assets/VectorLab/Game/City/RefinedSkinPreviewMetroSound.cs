#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // Feeds the synthesizer of the trains to the sound source on the same object.
    internal sealed class TrainSynthVoice : MonoBehaviour
    {
        public TrainSynth Synth { get; private set; }
        private void Awake()=>Synth=new TrainSynth(AudioSettings.outputSampleRate);
        private void OnAudioFilterRead(float[] data,int channels)=>Synth?.Fill(data,channels);
    }
    // What one hears of the underground: the trains themselves, their doors and signals, and the announcements.
    public sealed partial class RefinedSkinPreview
    {
        private readonly Dictionary<TrainSounds.Noise,AudioClip> trainClips=new Dictionary<TrainSounds.Noise,AudioClip>();
        private AudioSource trainOnce;
        private TrainSynthVoice trainSynth;
        private void Hear(int stop,double u,double time,float away)
        {
            if(stop!=stopNear){stopNear=stop;stopBefore=-1;}
            // On the platform one hears it come and go, up at the street only faintly, and in the car all around.
            float gain=away>60*60||!Below&&!UnderRoof?0:Riding||Below?1:.22f;double round=metro.Round,before=stopBefore;bool here=true;
            // The time that is drawn may slip back by a part of a step; nothing is said twice for that.
            if(before>u&&before-u<round*.5)u=before;stopBefore=u;
            // In a train between the stops the platforms are out of hearing.
            if(Riding){metro.Train(rideTrain,time,out int at,out double since,out _);here=at==stop&&since<MetroLine.Stands+.5;}
            bool Now(double at)=>gain>0&&here&&before>=0&&(before<=u?before<at&&u>=at:at>before||at<=u);
            if(!Riding&&Now(round-15)){TrainNoise(TrainSounds.Noise.Comes,.42f*gain);if(Below)Announce(MetroSay.Comes,(stop+1)%MetroLine.Count);}
            if(Now(.12))TrainNoise(TrainSounds.Noise.Air,(Riding?.30f:.40f)*gain);if(Now(.35))TrainNoise(TrainSounds.Noise.Bell,(Riding?.30f:.24f)*gain);if(Now(MetroLine.Opens-.05))TrainNoise(TrainSounds.Noise.Open,.62f*gain);if(Now(MetroLine.Opens-.12))TrainNoise(TrainSounds.Noise.ScreenOpen,(Riding?.12f:.50f)*gain);
            if(Now(MetroLine.Shuts-3.4)&&(Riding||Below))Announce(MetroSay.Shuts,stop);if(Now(MetroLine.Shuts-1.5))TrainNoise(TrainSounds.Noise.Warns,(Riding?.36f:.28f)*gain);if(Now(MetroLine.Shuts))TrainNoise(TrainSounds.Noise.Shut,.70f*gain);if(Now(MetroLine.Shuts-.85))TrainNoise(TrainSounds.Noise.ScreenShut,(Riding?.12f:.50f)*gain);if(Riding&&Now(MetroLine.Stands+.12))TrainNoise(TrainSounds.Noise.Jolt,.34f*gain);if(Now(MetroLine.Stands-.7))TrainNoise(TrainSounds.Noise.Air,.18f*gain);
            if(soundMuted||Application.isBatchMode||!running){QuietTrains(false);return;}
            if(trainSynth==null)
            {
                if(gain<=0)return;var g=new GameObject("Trains");g.transform.SetParent(transform,false);var source=g.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.dopplerLevel=0;trainSynth=g.AddComponent<TrainSynthVoice>();source.Play();
            }
            var synth=trainSynth.Synth;if(synth==null)return;MetroLine.Hears(metro,time,stop,Riding?rideTrain:-1,synth);float talk=trainTalk!=null&&trainTalk.isPlaying?.72f:1;synth.Loud=gain*.85f*talk;synth.Hall=Riding?0:gain*.8f;
        }
        private void QuietTrains(bool talk=true){if(trainSynth!=null&&trainSynth.Synth!=null){trainSynth.Synth.Loud=0;trainSynth.Synth.Hall=0;}if(talk){trainWords.Clear();trainAsked=null;if(trainTalk!=null)trainTalk.Stop();}}
        private void TrainNoise(TrainSounds.Noise what,float gain)
        {
            if(soundMuted||Application.isBatchMode)return;if(trainOnce==null){trainOnce=gameObject.AddComponent<AudioSource>();trainOnce.playOnAwake=false;trainOnce.spatialBlend=0;trainOnce.dopplerLevel=0;}
            if(!trainClips.TryGetValue(what,out var clip)||clip==null){var data=TrainSounds.Create(what);clip=AudioClip.Create("Train "+what,data.Length,1,TrainSounds.Rate,false);clip.SetData(data,0);trainClips[what]=clip;}
            trainOnce.PlayOneShot(clip,gain);
        }

        // ---- Announcements ----

        private enum MetroSay{Next,This,Shuts,Comes}
        // A speaker of their own, not the one of the navigation: one for the cars and one that echoes through the stations.
        private SpokenVoice carSpeech,hallSpeech;
        private AudioSource trainTalk;
        private AudioClip trainWord;
        private readonly List<(string Text,bool Korean,bool Hall,float Until)> trainWords=new List<(string,bool,bool,float)>();
        private (string Text,bool Hall,float Until)? trainAsked;
        private int trainSpoken;
        private string trainTrouble="";
        private void Announce(MetroSay what,int stop)
        {
            string ko=MetroLine.Name(stop,true),en=MetroLine.Name(stop,false),place=ko.Substring(0,ko.Length-1);bool hall=what==MetroSay.Comes||what==MetroSay.Shuts&&!Riding;
            void Add(string text,bool korean,float seconds)=>trainWords.Add((text,korean,hall,Time.unscaledTime+seconds));trainWords.Clear();
            switch(what)
            {
                case MetroSay.Next:if(PlayerKorean)Add("다음 역은, "+place+", "+ko+"입니다. 내리실 문은 오른쪽입니다.",true,8);Add("The next stop is "+en+". The doors are on your right.",false,14);break;
                case MetroSay.This:if(PlayerKorean)Add("이번 역은, "+place+", "+ko+"입니다. 내리실 문은 오른쪽입니다.",true,6);else Add("This stop is "+en+". The doors are on your right.",false,6);break;
                case MetroSay.Shuts:Add(PlayerKorean?"출입문을 닫겠습니다.":"The doors are closing.",PlayerKorean,1.6f);break;
                case MetroSay.Comes:Add(PlayerKorean?"지금, "+place+" 방면으로 가는 열차가 들어오고 있습니다. 안전문에서 한 걸음 물러서 주시기 바랍니다.":"The train for "+en+" is now arriving. Please stand behind the safety doors.",PlayerKorean,9);break;
            }
        }
        // One sentence after the other; what comes too late is not said any more.
        private void WorkAnnouncer()
        {
            if(Application.isBatchMode)return;float now=Time.unscaledTime;if(trainTalk!=null)trainTalk.volume=soundMuted||!running?0:Riding?.62f:.52f;
            if(trainAsked.HasValue)
            {
                var speech=trainAsked.Value.Hall?hallSpeech:carSpeech;var said=speech.Take();if(speech.Trouble!=null&&speech.Trouble!=trainTrouble){trainTrouble=speech.Trouble;Debug.LogWarning("VECTOR LAB TRAIN VOICE | "+trainTrouble);}
                if(said!=null&&said.Text==trainAsked.Value.Text)
                {
                    trainAsked=null;if(said.Data.Length>400&&now<=trainLate){if(trainTalk==null){trainTalk=gameObject.AddComponent<AudioSource>();trainTalk.playOnAwake=false;trainTalk.spatialBlend=0;trainTalk.dopplerLevel=0;trainTalk.volume=soundMuted?0:.55f;}trainTalk.Stop();if(trainWord!=null)Destroy(trainWord);trainWord=AudioClip.Create("Announcement",said.Data.Length,1,said.Rate,false);trainWord.SetData(said.Data,0);trainTalk.clip=trainWord;trainTalk.Play();if(trainSpoken++<8)Debug.Log("VECTOR LAB TRAIN VOICE | speaks, "+trainWord.length.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" s: "+said.Text);}
                }
                else if(now>trainLate)trainAsked=null;
            }
            if(trainAsked.HasValue||trainWords.Count==0)return;
            // The melody before a train is heard out first.
            if(trainTalk!=null&&trainTalk.isPlaying&&trainTalk.clip!=null&&trainTalk.clip.length-trainTalk.time>.5f)return;var next=trainWords[0];if(next.Hall&&trainOnce!=null&&trainOnce.isPlaying&&next.Until-now>6.2f)return;trainWords.RemoveAt(0);if(now>next.Until)return;
            try
            {
                SpokenVoice Speaker(bool hall)=>new SpokenVoice(Application.temporaryCachePath,TrainVoice.Lower,TrainVoice.Faster,(d,r)=>TrainVoice.Shape(d,r,hall));if(next.Hall)hallSpeech??=Speaker(true);else carSpeech??=Speaker(false);(next.Hall?hallSpeech:carSpeech).Say(next.Text,next.Korean);trainAsked=(next.Text,next.Hall,next.Until);trainLate=next.Until+2.5f;
            }
            catch(Exception e){if(trainTrouble!=e.Message){trainTrouble=e.Message;Debug.LogWarning("VECTOR LAB TRAIN VOICE | "+e.Message);}}
        }
        private float trainLate;
        private void ReleaseTrainSounds(){carSpeech?.Dispose();hallSpeech?.Dispose();carSpeech=hallSpeech=null;if(trainWord!=null)Destroy(trainWord);trainWord=null;foreach(var c in trainClips.Values)if(c!=null)Destroy(c);trainClips.Clear();}
    }
}
#endif
