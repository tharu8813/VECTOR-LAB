using System;
using System.Text;

namespace VectorLab.Game.Menu
{
    // Korean letter by letter: what the keys give, put together for the eye, and names found by any part of them or by
    // the first letters of their syllables, as on a real navigation screen.
    public static class HangulKeys
    {
        private const string Leads="ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        private static readonly string[] Vowels={"ㅏ","ㅐ","ㅑ","ㅒ","ㅓ","ㅔ","ㅕ","ㅖ","ㅗ","ㅗㅏ","ㅗㅐ","ㅗㅣ","ㅛ","ㅜ","ㅜㅓ","ㅜㅔ","ㅜㅣ","ㅠ","ㅡ","ㅡㅣ","ㅣ"};
        private static readonly string[] Tails={"","ㄱ","ㄲ","ㄱㅅ","ㄴ","ㄴㅈ","ㄴㅎ","ㄷ","ㄹ","ㄹㄱ","ㄹㅁ","ㄹㅂ","ㄹㅅ","ㄹㅌ","ㄹㅍ","ㄹㅎ","ㅁ","ㅂ","ㅂㅅ","ㅅ","ㅆ","ㅇ","ㅈ","ㅊ","ㅋ","ㅌ","ㅍ","ㅎ"};
        // The keys of a Korean keyboard by the letters of a Latin one.
        private const string Latin="qwertyuiopasdfghjklzxcvbnm",Korean="ㅂㅈㄷㄱㅅㅛㅕㅑㅐㅔㅁㄴㅇㄹㅎㅗㅓㅏㅣㅋㅌㅊㅍㅠㅜㅡ";
        public static readonly string[] Rows={"ㅂㅈㄷㄱㅅㅛㅕㅑㅐㅔ","ㅁㄴㅇㄹㅎㅗㅓㅏㅣ","ㅋㅌㅊㅍㅠㅜㅡ"},LatinRows={"qwertyuiop","asdfghjkl","zxcvbnm"};
        private const string Plain="ㅂㅈㄷㄱㅅㅐㅔ",Strong="ㅃㅉㄸㄲㅆㅒㅖ";
        public static char Shifted(char key){int at=Plain.IndexOf(key);return at<0?key:Strong[at];}
        public static char FromLatin(char key){int at=Latin.IndexOf(char.ToLowerInvariant(key));if(at<0)return key;return char.IsUpper(key)?Shifted(Korean[at]):Korean[at];}
        private static bool IsVowel(char c)=>c>='ㅏ'&&c<='ㅣ';
        // Whole syllables taken apart into the keys they are typed with.
        public static string Split(string text)
        {
            var all=new StringBuilder();
            foreach(char c in text??"")
            {
                if(c<'가'||c>'힣'){all.Append(char.ToLowerInvariant(c));continue;}
                int n=c-'가';all.Append(Leads[n/588]).Append(Vowels[n%588/28]).Append(Tails[n%28]);
            }
            return all.ToString();
        }
        public static string Join(string keys)
        {
            var all=new StringBuilder();int i=0,n=keys?.Length??0;
            bool Voiced(int at)=>at<n&&IsVowel(keys[at]);
            while(i<n)
            {
                int lead=Leads.IndexOf(keys[i]);if(lead<0||!Voiced(i+1)){all.Append(keys[i++]);continue;}
                int at=i+2,vowel=Array.IndexOf(Vowels,keys[i+1].ToString());
                if(Voiced(at)){int two=Array.IndexOf(Vowels,keys.Substring(i+1,2));if(two>=0){vowel=two;at++;}}
                int tail=0;
                if(at<n&&!Voiced(at+1))
                {
                    // A last consonant that a vowel follows begins the next syllable instead.
                    tail=Math.Max(0,Array.IndexOf(Tails,keys[at].ToString()));
                    if(tail>0){at++;if(at<n&&!Voiced(at+1)){int two=Array.IndexOf(Tails,keys.Substring(at-1,2));if(two>0){tail=two;at++;}}}
                }
                if(vowel<0){all.Append(keys[i++]);continue;}
                all.Append((char)('가'+lead*588+vowel*28+tail));i=at;
            }
            return all.ToString();
        }
        public static string Initials(string text)
        {
            var all=new StringBuilder();foreach(char c in text??"")if(c>='가'&&c<='힣')all.Append(Leads[(c-'가')/588]);else if(c!=' ')all.Append(char.ToLowerInvariant(c));return all.ToString();
        }
        public static bool Found(string name,string keys)
        {
            keys=Split(keys).Replace(" ","");if(keys.Length==0)return true;if(Split(name).Replace(" ","").Contains(keys))return true;
            foreach(char c in keys)if(Leads.IndexOf(c)<0)return false;return Initials(name).Contains(keys);
        }
    }
}
