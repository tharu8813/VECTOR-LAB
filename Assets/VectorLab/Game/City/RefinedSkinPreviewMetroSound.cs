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
        private Vector3 trainAudioAt;
        private float trainTalkGain;
        private void PlaceTrainSource(AudioSource src,Vector3 worldAt,bool riding)
        {
            if(src==null)return;
            src.transform.position=worldAt;
            src.spatialBlend=riding?.20f:.72f;src.minDistance=14f;src.maxDistance=75f;src.rolloffMode=AudioRolloffMode.Logarithmic;src.spread=riding?90f:55f;
        }
        // Station PA loudspeakers line the whole platform ceiling, so announcements stay clear anywhere on the platform.
        private void PlaceAnnouncementSource(AudioSource src,Vector3 worldAt,bool riding)
        {
            if(src==null)return;
            src.transform.position=worldAt;
            src.spatialBlend=riding?.15f:.28f;src.minDistance=30f;src.maxDistance=95f;src.rolloffMode=AudioRolloffMode.Logarithmic;src.spread=120f;
        }
        private void Hear(MetroCall call,double time,float away)
        {
            var track=call.Track;double u=call.Since(time);if(call.Id!=hearNear){hearNear=call.Id;stopBefore=-1;}
            // Compute actual 3D world position of the nearest train car (or platform edge) for directional spatial audio.
            trainAudioAt=call.Middle;
            if(soundMuted||Application.isBatchMode||!running){QuietTrains(false);return;}
            if(!Riding)
            {
                double bestD=1e9;int nearTrain=0;
                for(int i=0;i<track.Trains;i++){double off=Math.Abs(Math.IEEERemainder(track.Train(i,time,out _,out _,out _)-track.Mark[call.Index],track.Length));if(off<bestD){bestD=off;nearTrain=i;}}
                double ts=track.Train(nearTrain,time,out _,out _,out _);
                if(bestD<140)trainAudioAt=track.Car(ts,1).At;
            }
            else if(drivingCamera!=null)trainAudioAt=drivingCamera.transform.position;
            PlaceTrainSource(trainOnce,call.Middle,Riding);
            PlaceAnnouncementSource(trainTalk,Riding?trainAudioAt:call.Middle+Vector3.up*2.8f,Riding);
            // On the platform one hears it come and go, up at the street only faintly, and in the car always all around.
            float gain=Riding?1:away>60*60||!Below&&!UnderRoof?0:Below?1:.22f;trainTalkGain=gain;double round=track.Round,before=stopBefore;bool here=true;
            // The time that is drawn may slip back by a part of a step; nothing is said twice for that.
            if(before>u&&before-u<round*.5)u=before;stopBefore=u;
            // In a train between the stops the platforms are out of hearing.
            if(Riding){track.Train(rideTrain-track.First,time,out int at,out double since,out _);here=track==rideTrack&&at==call.Index&&since<MetroLine.Stands+.5;}
            bool Now(double at)=>gain>0&&here&&before>=0&&(before<=u?before<at&&u>=at:at>before||at<=u);
            if(!Riding&&Now(MetroLine.Called(round))){TrainNoise(TrainSounds.Noise.Comes,.42f*gain);trainMelody=Time.unscaledTime+(float)MetroLine.Melody;if(Below)Announce(MetroSay.Comes,call.Next);}
            if(Now(.12))TrainNoise(TrainSounds.Noise.Air,(Riding?.30f:.40f)*gain);if(Now(.35))TrainNoise(TrainSounds.Noise.Bell,(Riding?.30f:.24f)*gain);if(Now(MetroLine.Opens-.05))TrainNoise(TrainSounds.Noise.Open,.62f*gain);if(Now(MetroLine.Opens-.12))TrainNoise(TrainSounds.Noise.ScreenOpen,(Riding?.12f:.50f)*gain);
            if(Now(MetroLine.Shuts-3.4)&&(Riding||Below))Announce(MetroSay.Shuts,call.Station);if(Now(MetroLine.Shuts-1.5))TrainNoise(TrainSounds.Noise.Warns,(Riding?.36f:.28f)*gain);if(Now(MetroLine.Shuts))TrainNoise(TrainSounds.Noise.Shut,.70f*gain);if(Now(MetroLine.Shuts-.85))TrainNoise(TrainSounds.Noise.ScreenShut,(Riding?.12f:.50f)*gain);if(Riding&&Now(MetroLine.Stands+.12))TrainNoise(TrainSounds.Noise.Jolt,.34f*gain);if(Now(MetroLine.Stands-.7))TrainNoise(TrainSounds.Noise.Air,.18f*gain);
            if(trainSynth==null)
            {
                if(gain<=0)return;var g=new GameObject("Trains");g.transform.SetParent(transform,false);var source=g.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.dopplerLevel=0;trainSynth=g.AddComponent<TrainSynthVoice>();source.Play();
            }
            var synth=trainSynth.Synth;if(synth==null)return;MetroLine.Hears(track,time,call.Index,Riding&&track==rideTrack?rideTrain-track.First:-1,synth);
            if(!Riding&&drivingCamera!=null)
            {
                var toTrain=trainAudioAt-drivingCamera.transform.position;toTrain.y*=.35f;float d=toTrain.magnitude;
                if(d>.1f){var dir=toTrain/d;synth.Side=Mathf.Clamp(Vector3.Dot(dir,drivingCamera.transform.right),-1f,1f);synth.Behind=Mathf.Clamp01(-Vector3.Dot(dir,drivingCamera.transform.forward));}
                else{synth.Side=0;synth.Behind=0;}
            }
            else{synth.Side=0;synth.Behind=0;}
            float talk=trainTalk!=null&&trainTalk.isPlaying?.72f:1;synth.Loud=gain*.85f*talk;synth.Hall=Riding?0:gain*.8f;
        }
        private void QuietTrains(bool talk=true){trainTalkGain=0;if(trainSynth!=null&&trainSynth.Synth!=null){trainSynth.Synth.Loud=0;trainSynth.Synth.Hall=0;}if(trainOnce!=null&&trainOnce.isPlaying)trainOnce.Stop();if(talk){trainWords.Clear();trainShaped=null;if(trainTalk!=null){trainTalk.Stop();trainTalk.volume=0;}}else if(trainTalk!=null)trainTalk.volume=0;}
        private void TrainNoise(TrainSounds.Noise what,float gain)
        {
            if(soundMuted||Application.isBatchMode||!running)return;if(trainOnce==null){var g=new GameObject("TrainOnce");g.transform.SetParent(transform,false);trainOnce=g.AddComponent<AudioSource>();trainOnce.playOnAwake=false;trainOnce.dopplerLevel=0;PlaceTrainSource(trainOnce,trainAudioAt,Riding);}
            if(!trainClips.TryGetValue(what,out var clip)||clip==null){var data=TrainSounds.Create(what);clip=AudioClip.Create("Train "+what,data.Length,1,TrainSounds.Rate,false);clip.SetData(data,0);trainClips[what]=clip;}
            trainOnce.PlayOneShot(clip,gain);
        }

        // ---- Announcements ----

        private enum MetroSay{Next,This,Shuts,Comes}
        // Recorded in Korean, English, Japanese and Chinese, and heard through the small loudspeakers of a car or of a station.
        private AudioSource trainTalk;
        private AudioClip trainWord;
        private readonly List<(string Key,bool Hall)> trainWords=new List<(string,bool)>();
        private readonly Dictionary<string,float> trainClipLengths=new Dictionary<string,float>(32);
        private System.Threading.Tasks.Task<float[]> trainShaped;
        private string trainSays;
        private int trainRate,trainSpoken;
        private float trainMelody,trainBreath;
        // "room" is the time in seconds that is left for it: languages that no longer fit are left out.
        private void Announce(MetroSay what,int stop,double room=99)
        {
            bool hall=what==MetroSay.Comes||what==MetroSay.Shuts&&!Riding;trainWords.Clear();trainShaped=null;if(trainTalk!=null)trainTalk.Stop();if(soundMuted||Application.isBatchMode)return;
            foreach(string tongue in MetroLine.Tongues)
            {
                string key=MetroLine.Said(what.ToString().ToLowerInvariant(),what==MetroSay.Shuts?0:stop,tongue);
                if(!trainClipLengths.TryGetValue(key,out float len))
                {
                    var clip=Resources.Load<AudioClip>(MetroLine.Voices+key);
                    len=clip!=null?clip.length:-1f;
                    if(clip!=null)Resources.UnloadAsset(clip);
                    trainClipLengths[key]=len;
                }
                if(len<0)continue;
                room-=len+TrainVoice.Tail(hall)+MetroLine.Breath;if(room<0)break;trainWords.Add((key,hall));
            }
        }
        // One language after the other. The recordings are made to sound like loudspeakers beside the game, which must not wait for it.
        private void WorkAnnouncer()
        {
            if(Application.isBatchMode)return;
            if(soundMuted||!running){if(trainTalk!=null)trainTalk.volume=0;return;}
            float now=Time.unscaledTime;float talkVolume=(Riding?.68f:.76f)*(Riding?1f:trainTalkGain);if(trainTalk!=null)trainTalk.volume=talkVolume;
            if(trainShaped!=null)
            {
                if(!trainShaped.IsCompleted)return;var made=trainShaped;trainShaped=null;if(made.IsFaulted){Debug.LogWarning("VECTOR LAB TRAIN VOICE | "+made.Exception?.GetBaseException().Message);return;}var data=made.Result;
                if(trainTalk==null){var g=new GameObject("TrainTalk");g.transform.SetParent(transform,false);trainTalk=g.AddComponent<AudioSource>();trainTalk.playOnAwake=false;trainTalk.dopplerLevel=0;trainTalk.volume=soundMuted?0:talkVolume;PlaceAnnouncementSource(trainTalk,Riding?trainAudioAt:trainAudioAt+Vector3.up*2.8f,Riding);}
                if(trainWord!=null)Destroy(trainWord);trainWord=AudioClip.Create("Announcement",data.Length,1,trainRate,false);trainWord.SetData(data,0);trainTalk.clip=trainWord;trainTalk.Play();
                if(trainSpoken++<40)Debug.Log("VECTOR LAB TRAIN VOICE | says "+trainSays+", "+trainWord.length.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" s");return;
            }
            if(trainTalk!=null&&trainTalk.isPlaying){trainBreath=now+(Riding?MetroLine.Breath:0);return;}
            // The melody before a train is heard out first.
            if(trainWords.Count==0||now<trainBreath||trainWords[0].Hall&&now<trainMelody)return;
            var (key,hall)=trainWords[0];trainWords.RemoveAt(0);var clip=Resources.Load<AudioClip>(MetroLine.Voices+key);if(clip==null)return;
            var said=new float[clip.samples*clip.channels];if(!clip.GetData(said,0)){Debug.LogWarning("VECTOR LAB TRAIN VOICE | cannot read "+key);Resources.UnloadAsset(clip);return;}
            if(clip.channels>1){var mono=new float[clip.samples];for(int i=0;i<mono.Length;i++)mono[i]=said[i*clip.channels];said=mono;}
            int rate=trainRate=clip.frequency;trainSays=key;Resources.UnloadAsset(clip);trainShaped=System.Threading.Tasks.Task.Run(()=>TrainVoice.Shape(said,rate,hall));
        }
        private void ReleaseTrainSounds(){trainWords.Clear();trainShaped=null;if(trainTalk!=null){Destroy(trainTalk.gameObject);trainTalk=null;}if(trainWord!=null)Destroy(trainWord);trainWord=null;if(trainOnce!=null){Destroy(trainOnce.gameObject);trainOnce=null;}if(trainSynth!=null){Destroy(trainSynth.gameObject);trainSynth=null;}foreach(var c in trainClips.Values)if(c!=null)Destroy(c);trainClips.Clear();trainClipLengths.Clear();}
    }
}
#endif
