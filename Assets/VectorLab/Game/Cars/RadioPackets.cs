using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // Frames of AAC with a header each, as radio stations send them.
    public static class AdtsFrames
    {
        public static readonly int[] Rates={96000,88200,64000,48000,44100,32000,24000,22050,16000,12000,11025,8000,7350};
        // Finds the next whole frame. False when there is none left; at is then where to go on with more data.
        public static bool Next(byte[] data,int end,ref int at,out int start,out int count,out int rate,out int channels,out int kind)
        {
            start=count=rate=channels=kind=0;
            for(;at+7<=end;at++)
            {
                if(data[at]!=0xFF||(data[at+1]&0xF6)!=0xF0)continue;
                int index=data[at+2]>>2&15,length=(data[at+3]&3)<<11|data[at+4]<<3|data[at+5]>>5,head=(data[at+1]&1)==1?7:9;
                if(index>=Rates.Length||length<=head||(data[at+6]&3)!=0)continue;
                if(at+length>end)return false;
                // A second header right behind it, unless this is the last.
                if(at+length+1<end&&(data[at+length]!=0xFF||(data[at+length+1]&0xF6)!=0xF0))continue;
                start=at+head;count=length-head;rate=Rates[index];channels=(data[at+2]&1)<<2|data[at+3]>>6;kind=(data[at+2]>>6)+1;at+=length;return true;
            }
            return false;
        }
    }
    // Takes the sound out of a transport stream and leaves pictures behind.
    public static class TransportSound
    {
        public const int Packet=188;
        public static bool Is(byte[] data,int count)=>count>=2*Packet&&data[0]==0x47&&data[Packet]==0x47;
        public static byte[] Extract(byte[] data,int count,out int length)
        {
            var sound=new byte[count];length=0;int tables=-1,pid=-1;
            for(int at=0;at+Packet<=count;at+=Packet)
            {
                if(data[at]!=0x47)continue;
                int id=(data[at+1]&31)<<8|data[at+2];bool first=(data[at+1]&64)!=0;int fields=data[at+3]>>4&3,p=at+4,end=at+Packet;
                if((fields&2)!=0)p+=1+data[p];if((fields&1)==0||p>=end)continue;
                if(first&&(id==0||id==tables))
                {
                    p+=1+data[p];if(p+12>end)continue;int stop=Math.Min(end,p+3+((data[p+1]&15)<<8|data[p+2])-4);
                    if(id==0){for(int i=p+8;i+4<=stop;i+=4)if((data[i]<<8|data[i+1])!=0){tables=(data[i+2]&31)<<8|data[i+3];break;}}
                    else for(int i=p+12+((data[p+10]&15)<<8|data[p+11]);i+5<=stop;i+=5+((data[i+3]&15)<<8|data[i+4]))if(data[i]==0x0F){pid=(data[i+1]&31)<<8|data[i+2];break;}
                    continue;
                }
                if(id!=pid)continue;
                if(first){if(p+9>end||data[p]!=0||data[p+1]!=0||data[p+2]!=1)continue;p+=9+data[p+8];}
                if(p<end){Buffer.BlockCopy(data,p,sound,length,end-p);length+=end-p;}
            }
            return sound;
        }
    }
    // The list of pieces of a broadcast, which grows at its end.
    public sealed class RadioPlaylist
    {
        public readonly List<string> Pieces=new List<string>();
        public long First;public double Target=6;public string Better;public bool Boxed,Closed;
        // Plenty is how many bits a second are worth having: the best choice up to there, or the leanest.
        public static RadioPlaylist Parse(string text,Uri from,long plenty=0)
        {
            if(text==null||!text.TrimStart('\uFEFF',' ','\r','\n').StartsWith("#EXTM3U",StringComparison.Ordinal))throw new FormatException("No playlist");
            var list=new RadioPlaylist();bool variant=false;long least=long.MaxValue,best=0,rate=0;
            foreach(var raw in text.Split('\n'))
            {
                var line=raw.Trim();if(line.Length==0)continue;
                if(line.StartsWith("#EXT-X-STREAM-INF:",StringComparison.Ordinal))
                {
                    variant=true;rate=0;int at=line.IndexOf(":BANDWIDTH=",StringComparison.Ordinal);if(at<0)at=line.IndexOf(",BANDWIDTH=",StringComparison.Ordinal);
                    if(at>=0)for(at+=11;at<line.Length&&line[at]>='0'&&line[at]<='9'&&rate<1000000000;at++)rate=rate*10+line[at]-'0';
                }
                else if(line.StartsWith("#EXT-X-MEDIA-SEQUENCE:",StringComparison.Ordinal))long.TryParse(line.Substring(22),out list.First);
                else if(line.StartsWith("#EXT-X-TARGETDURATION:",StringComparison.Ordinal)){if(double.TryParse(line.Substring(22),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out double t)&&t>0)list.Target=Math.Min(30,t);}
                else if(line.StartsWith("#EXT-X-MAP",StringComparison.Ordinal)||line.StartsWith("#EXT-X-KEY",StringComparison.Ordinal)&&!line.Contains("METHOD=NONE"))list.Boxed=true;
                else if(line.StartsWith("#EXT-X-ENDLIST",StringComparison.Ordinal))list.Closed=true;
                else if(line[0]!='#'&&Uri.TryCreate(from,line,out var address)&&(address.Scheme=="http"||address.Scheme=="https"))
                {
                    // The leanest choice is enough for a loudspeaker in a car.
                    if(variant){if(rate<=plenty?rate>best:best==0&&rate<least){if(rate<=plenty)best=rate;least=rate;list.Better=address.AbsoluteUri;}variant=false;}else list.Pieces.Add(address.AbsoluteUri);
                }
            }
            return list;
        }
    }
}
