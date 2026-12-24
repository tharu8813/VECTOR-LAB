using System;

namespace VectorLab.Research
{
    // Plain 16 bit sound files.
    public static class WaveFile
    {
        public static byte[] Encode(float[] samples,int count,int channels,int rate)
        {
            var file=new byte[44+count*2];
            void Text(int at,string text){for(int i=0;i<text.Length;i++)file[at+i]=(byte)text[i];}
            void Number(int at,int value,int bytes){for(int i=0;i<bytes;i++)file[at+i]=(byte)(value>>(8*i));}
            Text(0,"RIFF");Number(4,36+count*2,4);Text(8,"WAVEfmt ");Number(16,16,4);Number(20,1,2);Number(22,channels,2);
            Number(24,rate,4);Number(28,rate*channels*2,4);Number(32,channels*2,2);Number(34,16,2);Text(36,"data");Number(40,count*2,4);
            for(int i=0;i<count;i++)Number(44+2*i,(short)(Math.Max(-1,Math.Min(1,samples[i]))*32767),2);
            return file;
        }
    }
}
