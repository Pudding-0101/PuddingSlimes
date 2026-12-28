using System;

namespace Pudding.Slimes
{
    internal static partial class SlimeText
    {
        // One immutable snapshot per language. The standalone simulators compile
        // this file without any Unity, PO or game dependencies.
        sealed class Language
        {
            internal readonly bool English;
            internal readonly Func<string,string,string> Translation;
            internal Language(string code,Func<string,string,string> translation)
            {
                var lang=(code??"").Trim().Split('-','_')[0];
                English=!lang.Equals("zh",StringComparison.OrdinalIgnoreCase)
                     && !lang.Equals("zho",StringComparison.OrdinalIgnoreCase)
                     && !lang.Equals("chinese",StringComparison.OrdinalIgnoreCase);
                Translation=translation;
            }
        }
        static volatile Language current;
        static readonly object languageLock=new object();
        static partial void ReadLanguage(ref string code);
        static partial void ReadPack(string code,string content,ref Func<string,string,string> lookup);

        static Language Active
        {
            get {
                var value=current;
                if(value!=null)return value;
                lock(languageLock) {
                    if(current==null)Initialize(null);
                    return current;
                }
            }
        }

        // Some CLRs populate static tables before OnLoad. Resolve the language on
        // first use, and bind the real mod directory before registering strings.
        internal static void Initialize(string content)
        {
            lock(languageLock){
                string code="zh_klei";
                ReadLanguage(ref code);
                Func<string,string,string> lookup=null;
                ReadPack(code,content,ref lookup);
                current=new Language(code,lookup);
            }
        }

        internal static bool English=>Active.English;
        internal static void Select(string code)=>current=new Language(code,null);

        internal static string Pick(string chinese,string english)
        {
            var language=Active;
            return language.Translation?.Invoke(chinese,english) ?? (language.English?english:chinese);
        }
        internal static string Fmt(string chinese,string english,params object[] args)
        {
            string value=Pick(chinese,english);
            try{return string.Format(value,args);}
            catch(FormatException){return string.Format(English?english:chinese,args);}
        }
        internal static string Movie(string stem,string extension) =>
            stem+(English ? "_en" : "")+extension;
    }
}
