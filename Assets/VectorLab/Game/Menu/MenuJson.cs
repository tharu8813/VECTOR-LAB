using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VectorLab.Game.Menu
{
    // Small JSON reader for the settings file. Objects become dictionaries,
    // numbers double. Unity's own reader cannot tell a missing field from a
    // default one and is not available to the headless checks.
    public static class MenuJson
    {
        private const int MaxDepth=16;
        public static bool TryParse(string text,out Dictionary<string,object> root)
        {
            root=null;
            if(text==null)return false;
            try
            {
                int at=0;
                if(text.Length>0&&text[0]=='\uFEFF')at=1;
                var value=Value(text,ref at,0);
                Space(text,ref at);
                if(at!=text.Length)return false;
                root=value as Dictionary<string,object>;return root!=null;
            }
            catch(FormatException){return false;}
        }
        public static string Quote(string text)
        {
            var quoted=new StringBuilder("\"");
            foreach(char c in text??"")
            {
                if(c=='"'||c=='\\')quoted.Append('\\').Append(c);
                else if(c<' ')quoted.Append("\\u").Append(((int)c).ToString("x4"));
                else quoted.Append(c);
            }
            return quoted.Append('"').ToString();
        }
        private static void Space(string s,ref int at){while(at<s.Length&&(s[at]==' '||s[at]=='\t'||s[at]=='\n'||s[at]=='\r'))at++;}
        private static char Next(string s,ref int at){Space(s,ref at);return at<s.Length?s[at]:throw new FormatException("End of text");}
        private static void Expect(string s,ref int at,char c){if(Next(s,ref at)!=c)throw new FormatException("Expected "+c);at++;}
        private static object Value(string s,ref int at,int depth)
        {
            if(depth>MaxDepth)throw new FormatException("Too deep");
            char c=Next(s,ref at);
            if(c=='{')
            {
                var map=new Dictionary<string,object>(StringComparer.Ordinal);at++;
                if(Next(s,ref at)=='}'){at++;return map;}
                while(true)
                {
                    if(Next(s,ref at)!='"')throw new FormatException("Expected a name");
                    string name=Text(s,ref at);Expect(s,ref at,':');
                    map[name]=Value(s,ref at,depth+1);
                    char after=Next(s,ref at);at++;
                    if(after=='}')return map;
                    if(after!=',')throw new FormatException("Expected , or }");
                }
            }
            if(c=='[')
            {
                var list=new List<object>();at++;
                if(Next(s,ref at)==']'){at++;return list;}
                while(true)
                {
                    list.Add(Value(s,ref at,depth+1));
                    char after=Next(s,ref at);at++;
                    if(after==']')return list;
                    if(after!=',')throw new FormatException("Expected , or ]");
                }
            }
            if(c=='"')return Text(s,ref at);
            int start=at;
            while(at<s.Length&&(char.IsLetterOrDigit(s[at])||s[at]=='-'||s[at]=='+'||s[at]=='.'))at++;
            string word=s.Substring(start,at-start);
            if(word=="true")return true;
            if(word=="false")return false;
            if(word=="null")return null;
            if(double.TryParse(word,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint|NumberStyles.AllowExponent,CultureInfo.InvariantCulture,out double number)&&
                !double.IsNaN(number)&&!double.IsInfinity(number))return number;
            throw new FormatException("Unknown value");
        }
        private static string Text(string s,ref int at)
        {
            var text=new StringBuilder();at++;
            while(at<s.Length)
            {
                char c=s[at++];
                if(c=='"')return text.ToString();
                if(c<' ')throw new FormatException("Control character");
                if(c!='\\'){text.Append(c);continue;}
                if(at>=s.Length)break;
                c=s[at++];
                switch(c)
                {
                    case '"':case '\\':case '/':text.Append(c);break;
                    case 'b':text.Append('\b');break;
                    case 'f':text.Append('\f');break;
                    case 'n':text.Append('\n');break;
                    case 'r':text.Append('\r');break;
                    case 't':text.Append('\t');break;
                    case 'u':
                        if(at+4>s.Length||!int.TryParse(s.Substring(at,4),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out int code))
                            throw new FormatException("Bad escape");
                        text.Append((char)code);at+=4;break;
                    default:throw new FormatException("Bad escape");
                }
            }
            throw new FormatException("Unfinished text");
        }
    }
}
