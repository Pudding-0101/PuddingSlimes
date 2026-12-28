using System;
using System.IO;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static partial class SlimeText
    {
        // DLLs are loaded before Localization.Initialize, when GetLocale may still be null.
        static partial void ReadLanguage(ref string code)
        {
            try { code=Localization.GetCurrentLanguageCode(); }
            catch(Exception e)
            {
                code="en";
                Debug.LogWarning("[PuddingSlimes] Language selection failed, using English. "+e.Message);
            }
        }

        static partial void ReadPack(string code,string content,ref Func<string,string,string> lookup)
        {
            void Warn(string message)=>Debug.LogWarning("[PuddingSlimes] "+message);
            try {
                var assembly=typeof(SlimeText).Assembly;
                if(string.IsNullOrEmpty(content) && !string.IsNullOrEmpty(assembly.Location))
                    content=Path.GetDirectoryName(assembly.Location);
                string shipped=string.IsNullOrEmpty(content)?null:Path.Combine(content,"translations");
                string custom=null;
                try { custom=Path.Combine(KMod.Manager.GetDirectory(),"config","PuddingSlimes","translations"); }
                catch(Exception e){Warn("User translation directory unavailable: "+e.Message);}
                var pack=SlimeTranslations.Load(
                    ()=>assembly.GetManifestResourceStream("PuddingSlimes.sources.po"),
                    code,new[]{shipped,custom},Warn,s=>Debug.Log("[PuddingSlimes] "+s));
                lookup=pack.Lookup;
            }catch(Exception e){Warn("Falling back to built-in text: "+e.Message);}
        }
    }
}
