using Pudding.Slimes;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

internal static class Program
{
    const string Index="tools/Localization/sources.po";
    const string Dir="mod/translations";
    const string Pot=Dir+"/template.pot";
    static readonly Encoding Utf8=new UTF8Encoding(false,true);
    static string Quote(string v)=>"\""+v.Replace("\\","\\\\").Replace("\"","\\\"")
        .Replace("\r","\\r").Replace("\n","\\n").Replace("\t","\\t")+"\"";
    static void Write(string path,string value){
        if(!File.Exists(path)||File.ReadAllText(path,Utf8)!=value)
            File.WriteAllText(path,value,Utf8);
    }
    static StringBuilder Header(string lang){
        var b=new StringBuilder("# Pudding Slimes | UTF-8 | translate msgstr only\n");
        b.Append("msgid \"\"\nmsgstr \"\"\n");
        foreach(var line in new[]{"Project-Id-Version: PuddingSlimes","MIME-Version: 1.0",
                "Content-Type: text/plain; charset=UTF-8","Content-Transfer-Encoding: 8bit","Language: "+lang})
            b.Append(Quote(line+"\n")).Append('\n');
        return b;
    }
    static void Entry(StringBuilder b,string key,string id,string translation,string refs=null,
                      bool fuzzy=false,string previous=null,string prefix=""){
        b.Append('\n');
        if(refs!=null)b.Append("#: ").Append(refs).Append('\n');
        if(fuzzy)b.Append("#, fuzzy\n");
        if(previous!=null)b.Append("#| msgid ").Append(Quote(previous)).Append('\n');
        b.Append(prefix).Append("msgctxt ").Append(Quote(key)).Append('\n')
         .Append(prefix).Append("msgid ").Append(Quote(id)).Append('\n')
         .Append(prefix).Append("msgstr ").Append(Quote(translation)).Append('\n');
    }
    static Dictionary<string,PoEntry> Read(string path)=>SlimePo.Read(File.OpenRead(path),
        message=>throw new InvalidDataException(path+" "+message));
    static string NewKey(string zh,string en){
        var hash=SHA256.HashData(Utf8.GetBytes(zh+"\0"+en));
        return "PUDDING."+Convert.ToHexString(hash.AsSpan(0,10));
    }
    static void ExtractAll(){
        var scan=new Extract();scan.Run();
        var old=File.Exists(Index)?Read(Index):new();
        var pairs=old.Values.ToDictionary(o=>(o.Text,o.Source),o=>o.Key);
        var used=new HashSet<string>();
        var keys=new Dictionary<(string zh,string en),string>();
        foreach(var p in scan.Entries.Keys)
            if(pairs.TryGetValue(p,out var key)){keys[p]=key;used.Add(key);}
        // A wording change in just one language retains the context only when
        // unambiguous in both directions. Never assign keys by source line.
        var fresh=scan.Entries.Keys.Where(p=>!keys.ContainsKey(p)).ToArray();
        var unmatched=old.Values.Where(o=>!used.Contains(o.Key)).ToArray();
        foreach(var p in fresh){
            var matches=unmatched.Where(o=>p.zh==o.Text||p.en==o.Source).ToArray();
            var prev=matches.Length==1?matches[0]:null;
            string key=prev!=null && fresh.Count(f=>f.zh==prev.Text||f.en==prev.Source)==1
                ?prev.Key:NewKey(p.zh,p.en);
            if(!used.Add(key))throw new Exception("Ambiguous context "+key);
            keys[p]=key;
        }
        var sources=Header("zh");var pot=Header("");
        foreach(var (p,refs) in scan.Entries){
            Entry(sources,keys[p],p.en,p.zh);
            Entry(pot,keys[p],p.en,"",string.Join(" ",refs));
        }
        Directory.CreateDirectory(Dir);
        Write(Index,sources.ToString());Write(Pot,pot.ToString());
        var back=Read(Index);var blank=Read(Pot);
        if(back.Count!=keys.Count||blank.Count!=keys.Count||keys.Any(k=>
            back[k.Value].Source!=k.Key.en||back[k.Value].Text!=k.Key.zh||blank[k.Value].Source!=k.Key.en))
            throw new Exception("PO round trip failed");
        Console.WriteLine($"Extracted {keys.Count} entries, {back.Values.GroupBy(x=>x.Source).Count(g=>g.Count()>1)} disambiguated English strings.");
        foreach(var file in Directory.GetFiles(Dir,"*.po").OrderBy(s=>s,StringComparer.Ordinal)){
            if(!Regex.IsMatch(Path.GetFileNameWithoutExtension(file),@"^[a-z]{2,3}(_[a-z0-9]{2,12}){0,2}$"))
                throw new Exception("Bad locale file name "+file);
            if(Report(file)!=0)throw new Exception("Correct translation errors before packaging");
        }
    }
    static int Report(string file){
        var baseline=Read(Pot);
        int good=0,fuzzy=0,bad=0;
        void Bad(string s){bad++;Console.Error.WriteLine(s);}
        var data=SlimePo.Read(File.OpenRead(file),Bad);
        foreach(var o in data.Values){
            if(!baseline.TryGetValue(o.Key,out var b)||o.Source!=b.Source){Bad("Unknown or outdated "+o.Key);continue;}
            if(o.Fuzzy){fuzzy++;continue;}
            if(string.IsNullOrWhiteSpace(o.Text))continue;
            if(!SlimePo.Compatible(b.Source,o.Text)){Bad("Invalid slots, markup or links "+o.Key);continue;}
            ++good;
        }
        Console.WriteLine($"{Path.GetFileName(file)} {good}/{baseline.Count} ({100d*good/baseline.Count:0.00}%) valid, {fuzzy} fuzzy, {bad} errors.");
        return bad>0?1:0;
    }
    static void Merge(string input,string output,string language){
        if(!Regex.IsMatch(language,@"^[a-z]{2,3}(_[a-z0-9]{2,12}){0,2}$"))throw new Exception("Use ko, ko_klei or another locale code");
        if(File.Exists(output))throw new IOException("Choose a fresh output path. Original files are never overwritten.");
        var previous=input=="-"?new Dictionary<string,PoEntry>():Read(input);
        var baseline=Read(Pot);var b=Header(language);
        var refs=new Dictionary<string,string>();string location=null;
        foreach(string line in File.ReadLines(Pot)){
            if(line.StartsWith("#: "))location=line.Substring(3);
            if(line.StartsWith("msgctxt ")&&location!=null)refs[line.Substring(9).Trim('"')]=location;
        }
        foreach(var p in baseline.Values){
            previous.TryGetValue(p.Key,out var old);
            var text=old?.Text??"";
            bool changed=old!=null && old.Source!=p.Source;
            bool fuzzy=old!=null && (old.Fuzzy||text.Length>0&&(changed||!SlimePo.Compatible(p.Source,text)));
            Entry(b,p.Key,p.Source,text,refs.GetValueOrDefault(p.Key),fuzzy,changed?old.Source:null);
        }
        foreach(var o in previous.Values.Where(o=>!baseline.ContainsKey(o.Key)&&o.Text.Length>0))
            Entry(b,o.Key,o.Source,o.Text,prefix:"#~ ");
        File.WriteAllText(output,b.ToString(),Utf8);
        if(Report(output)!=0)throw new Exception("Merged PO failed validation");
    }
    static int Main(string[] args){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        try{
            if(args is ["export"]){ExtractAll();return 0;}
            if(args is ["check",var input])return Report(input);
            if(args is ["merge",var old,var output,var lang]){Merge(old,output,lang);return 0;}
            Console.Error.WriteLine("export | check FILE.po | merge OLD.po|- NEW.po LOCALE");
        }catch(Exception e){Console.Error.WriteLine(e.Message);}
        return 1;
    }
}
