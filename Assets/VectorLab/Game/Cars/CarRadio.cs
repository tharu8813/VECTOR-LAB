using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // One station with the frequency it has on the air.
    public sealed class RadioStation
    {
        public readonly string Korean,English,Frequency,Address;
        public RadioStation(string korean,string english,string frequency,string address){Korean=korean;English=english;Frequency=frequency;Address=address;}
        public string Name(bool korean)=>korean?Korean:English;
    }
    // The radio of the car: real Korean broadcasts, taken straight from the servers of the stations and only while it is on.
    public sealed class CarRadio : IDisposable
    {
        // Only broadcasts that their stations send openly, without a key that expires. The big three networks do not.
        public static readonly RadioStation[] Known=
        {
            new RadioStation("CBS 음악FM","CBS Music FM","93.9","https://m-aac.cbs.co.kr/cbs939/_definst_/cbs939.stream/playlist.m3u8"),
            new RadioStation("YTN 라디오","YTN Radio","94.5","https://radiolive.ytn.co.kr/radio/_definst_/20211118_fmlive/playlist.m3u8"),
            new RadioStation("TBS FM","TBS FM","95.1","https://cdnfm.tbs.seoul.kr/tbs/_definst_/tbs_fm_web_360.smil/playlist.m3u8"),
            new RadioStation("국방FM","KFN Radio","96.7","https://mediaworks.dema.mil.kr/live_edge/audio.sdp/playlist.m3u8"),
            new RadioStation("CBS 표준FM","CBS Standard FM","98.1","https://m-aac.cbs.co.kr/mweb_cbs981/_definst_/cbs981.stream/playlist.m3u8"),
            new RadioStation("국악방송","Gugak FM","99.1","https://mgugaklive.nowcdn.co.kr/gugakradio/gugakradio.stream/playlist.m3u8"),
            new RadioStation("OBS 라디오","OBS Radio","99.9","https://vod3.obs.co.kr:444/live/obsstream1/radio.stream/playlist.m3u8"),
            new RadioStation("TBN 경인교통방송","TBN Gyeongin Traffic","100.5","http://radio2.tbn.or.kr:1935/gyeongin/myStream/playlist.m3u8"),
            new RadioStation("TBS eFM","TBS eFM","101.3","https://cdnefm.tbs.seoul.kr/tbs/_definst_/tbs_efm_web_360.smil/playlist.m3u8"),
            new RadioStation("EBS FM","EBS FM","104.5","http://ebsonairiosaod.ebs.co.kr/fmradiobandiaod/bandiappaac/playlist.m3u8"),
        };
        public const int MostOwn=30;
        // Turning past stations must not call every one of them.
        public const double Settle=.45;
        public readonly List<RadioStation> Stations=new List<RadioStation>(Known);
        private readonly Func<string,IRadioSource> open;
        private IRadioSource source;private int index;private double waiting;private bool powered;
        // Whether the button is in. Without power it stays silent and comes back with it.
        public bool On { get; private set; }
        public int Index=>index;
        public IRadioSource Source=>source;
        public RadioStation Station=>Stations[index];
        public bool Speaking=>On&&powered;
        public string Trouble=>(source as RadioStream)?.Trouble;
        public RadioStream.Condition Now=>!Speaking?RadioStream.Condition.Off:source==null?RadioStream.Condition.Tuning:source.Now;
        public CarRadio(Func<string,IRadioSource> open=null){this.open=open??(address=>new RadioStream(address));}
        // Lines of "name | address" that the player wrote. A line that is no web address is left out.
        public static List<RadioStation> Parse(string text)
        {
            var found=new List<RadioStation>();
            foreach(var raw in (text??"").Split('\n'))
            {
                var line=raw.Trim().TrimStart('\uFEFF');int cut=line.LastIndexOf('|');if(line.Length==0||line[0]=='#'||cut<=0||line.Length>2000)continue;
                string name=line.Substring(0,cut).Trim(),address=line.Substring(cut+1).Trim();
                if(name.Length==0||!Uri.TryCreate(address,UriKind.Absolute,out var at)||at.Scheme!="http"&&at.Scheme!="https")continue;
                if(name.Length>24)name=name.Substring(0,24);found.Add(new RadioStation(name,name,"",at.AbsoluteUri));if(found.Count>=MostOwn)break;
            }
            return found;
        }
        public void Pick(string address){int at=Stations.FindIndex(x=>x.Address==address);if(at>=0)index=at;}
        public void Press(){On=!On;waiting=0;if(!On)Close();}
        public void Turn(int way){int n=Stations.Count;index=((index+way)%n+n)%n;Close();waiting=Settle;}
        // Once a frame.
        public void Step(double dt,bool power)
        {
            powered=power;if(!Speaking){Close();return;}
            if(waiting>0)waiting-=dt;if(source==null&&waiting<=0)source=open(Station.Address);
        }
        // From the thread of the sound card. False while only the noise between stations is to be heard.
        public bool Read(float[] left,float[] right,int count,double rate){var from=System.Threading.Volatile.Read(ref source);return from!=null&&from.Read(left,right,count,rate);}
        private void Close(){var old=source;source=null;old?.Dispose();}
        public void Dispose(){On=false;Close();}
    }
    public interface IRadioSource : IDisposable
    {
        RadioStream.Condition Now { get; }
        bool Read(float[] left,float[] right,int count,double rate);
    }
}
