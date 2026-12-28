#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;

namespace VectorLab.Research
{
    // Values of the picture that a test may try without a new build: -vector-look exposure=-1,haze=2000
    // The game itself always gets the value that is set in the code.
    public static class PictureTrials
    {
        private static Dictionary<string,float> tried;
        private static Dictionary<string,float> Tried
        {
            get
            {
                if(tried!=null)return tried;tried=new Dictionary<string,float>();var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-look");
                if(at>=0&&at+1<args.Length)foreach(string pair in args[at+1].Split(','))
                {var p=pair.Split('=');if(p.Length==2&&float.TryParse(p[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v))tried[p[0]]=v;}
                return tried;
            }
        }
        public static float Get(string name,float set)=>Tried.TryGetValue(name,out float value)?value:set;
        // For a test that tries one value after another in the same run; null takes it back.
        public static void Try(string name,float? value){if(value==null)Tried.Remove(name);else Tried[name]=value.Value;}
    }
}
#endif
