using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Pudding.Slimes;
using static Pudding.Slimes.SlimeText;

// The real SlimeLanguage entry point runs against isolated platform boundary stubs.
static class Localization {
    internal static string Code;
    public static string GetCurrentLanguageCode()=>Code;
}
namespace KMod {
    static class Manager {
        internal static string Root;
        public static string GetDirectory()=>Root;
    }
}
namespace UnityEngine {
    static class Debug {
        public static void LogWarning(string s) {}
        public static void Log(string s) {}
    }
}

static class TranslationTests
{
    static int checks;
    static void Check(bool ok,string why){
        if(!ok)throw new Exception(why);
        ++checks;
    }
    static readonly UTF8Encoding utf=new UTF8Encoding(false,true);
    static string Q(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\t","\\t").Replace("\r","\\r")+"\"";
    static string Row(PoEntry p,string value)=>"msgctxt "+Q(p.Key)+"\nmsgid "+Q(p.Source)+"\nmsgstr "+Q(value)+"\n\n";
    static void Fail(string s)=>throw new Exception(s);
    static Stream Index()=>typeof(SlimeText).Assembly.GetManifestResourceStream("PuddingSlimes.sources.po");
    static void Main(string[] args){
        string temp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"PuddingSlimes-"+Guid.NewGuid().ToString("N"))).FullName;
        try{
            var source=SlimePo.Read(Index(),Fail);
            var pot=SlimePo.Read(File.OpenRead(args[0]),Fail);
            var example=SlimePo.Read(File.OpenRead(args[1]),Fail);
            Check(pot.Count==source.Count && pot.Count>1700,"incomplete template");
            foreach(var p in source.Values)
                Check(p.Key.StartsWith("PUDDING.") && pot[p.Key].Source==p.Source && pot[p.Key].Text=="","bad template "+p.Key);
            PoEntry Find(string zh,string en)=>source.Values.Single(p=>p.Text==zh&&p.Source==en);
            var blue=Find("蓝史莱姆","Blue Slime");
            var hero=Find("史莱姆","Slime");var mud=Find("菌泥","Slime");
            var chip=Find("生物芯片","Biochip");var bottle=Find("史莱姆凝胶","Slime Gel");
            var strength=Find("力量 +{0}","Strength +{0}");
            var link=source.Values.First(p=>p.Source.Contains("[Vale]")&&p.Source.Contains("starter Slime"));
            Check(hero.Key!=mud.Key,"homonym collision");
            var root=KMod.Manager.Root=Path.Combine(temp,"mods");
            string user=Directory.CreateDirectory(Path.Combine(root,"config","PuddingSlimes","translations")).FullName;
            string mod=Path.Combine(root,"Steam","PuddingSlimes");
            string ship=Directory.CreateDirectory(Path.Combine(mod,"translations")).FullName;
            string Custom(string code)=>Path.Combine(user,code+".po");
            void Load(string code){Localization.Code=code;Initialize(mod);}
            void Save(string lang,string text)=>File.WriteAllText(Custom(lang),text,utf);
            File.WriteAllText(Path.Combine(ship,"ko.po"),Row(blue,"base")+Row(hero,"base hero")+Row(bottle,"fallback"),utf);
            File.WriteAllText(Path.Combine(ship,"ko_klei.po"),Row(blue,"shipped variant")+Row(hero,"shipped hero"),utf);
            File.Copy(args[1],Custom("ko"));
            Load("KO-KLEI");
            Check(English && Movie("intro",".mp4")=="intro_en.mp4","movie fallback");
            Check(example.Count>=10,"empty sample");
            foreach(var sample in example.Values){
                var p=source[sample.Key];
                Check(Pick(p.Text,p.Source)==sample.Text,"not loaded "+p.Key);
            }
            Check(Pick("不存在","Other")=="Other","missing English");
            Check(SlimeTranslations.Codes("../ko").Length==0 && SlimeTranslations.Codes("ko/../a").Length==0,"path");
            Check(SlimeTranslations.Codes("zh-Hant-TW").SequenceEqual(new[]{"zh","zh_hant","zh_hant_tw"}),"variants");
            Check(SlimeTranslations.Codes("kor").First()=="ko","alias");
            Save("ko_klei",Row(blue,"variant"));
            Load("ko_klei");
            Check(Pick(blue.Text,blue.Source)=="variant","user variant");
            Save("ko_klei",Row(blue,"")+Row(blue,"ambiguous"));
            Save("ko",Row(blue,"파랑")+Row(hero,"슬라임")+Row(mud,"점액")+Row(strength,"힘 +{0}")+
                "#, fuzzy\n"+Row(bottle,"ignored")+Row(chip,"bad").Replace("Biochip","old source")+
                Row(link,"missing link")+Row(new PoEntry{Key="STRINGS.UI.OPTIONS",Source="Options"},"bad"));
            Load("ko_klei");
            Check(Pick(blue.Text,blue.Source)=="파랑" && Pick(hero.Text,hero.Source)=="슬라임" && Pick(mud.Text,mud.Source)=="점액","dual index");
            Check(Pick(bottle.Text,bottle.Source)=="fallback" && Pick(chip.Text,chip.Source)==chip.Source,"stale or fuzzy");
            Check(Pick(link.Text,link.Source)==link.Source && Pick("选项","Options")=="Options","link or stock");
            Check(Fmt(strength.Text,strength.Source,7)=="힘 +7","format");
            Save("ko",Row(strength,"{1}")+Row(hero,"bad").Replace("\"bad\"","\"unterminated")+
                Row(blue,"full").Replace("\"full\"","\"\"\n\"한\"\n\"글\"")+Row(bottle,""));
            Load("ko");
            Check(Fmt(strength.Text,strength.Source,7)=="Strength +7","bad slot");
            Check(Pick(blue.Text,blue.Source)=="한글" && Pick(hero.Text,hero.Source)=="base hero","partial");
            File.WriteAllText(Custom("ko"),Row(blue,"BOM"),new UTF8Encoding(true));
            Load("ko"); Check(Pick(blue.Text,blue.Source)=="BOM","UTF8 BOM");
            File.WriteAllBytes(Custom("ko"),new byte[]{239,187,191,192,175});
            Load("ko");Check(Pick(blue.Text,blue.Source)=="base","invalid UTF-8");
            using(var s=File.Create(Custom("ko")))s.SetLength(SlimePo.Limit+1);
            Load("ko");Check(Pick(blue.Text,blue.Source)=="base","size limit");
            Save("zh",Row(blue,"藍色"));Load("zh_klei");
            Check(!English && Pick(blue.Text,blue.Source)=="藍色" && Pick(chip.Text,chip.Source)==chip.Text,"Chinese fallback");
            Check(Movie("intro",".mp4")=="intro.mp4","Chinese movie");
            Save("ru",Row(blue,"Синий"));Load("ru_klei");
            Check(Pick(blue.Text,blue.Source)=="Синий" && Pick(chip.Text,chip.Source)==chip.Source,"second language");
            Load("de");Check(Pick(blue.Text,blue.Source)=="Blue Slime","no pack");
            Check(SlimePo.Compatible("{0:N0} {1} [Link]","[Link] {1} {0:N0}") &&
                !SlimePo.Compatible("{0:N0}","{0}") && !SlimePo.Compatible("{0}","{{0}}") &&
                !SlimePo.Compatible("x","<size=500>y") && !SlimePo.Compatible("x","y [Fake]") &&
                !SlimePo.Compatible("x","y [123]") && !SlimePo.Compatible("<b>x</b>","</b>y<b>") &&
                !SlimePo.Compatible("{0} {0}","{0}"),"slot and tag checks");
            Console.WriteLine("PASS "+checks+" translation checks, "+source.Count+" keys, player and bundled PO, ko_klei, zh, ru, fallback, bad files, links, movie isolation");
        }finally{
            if(Path.GetDirectoryName(temp)==Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar) &&
               Path.GetFileName(temp).StartsWith("PuddingSlimes-"))Directory.Delete(temp,true);
        }
    }
}
