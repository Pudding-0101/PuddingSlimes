using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Pudding.Slimes
{
    // The mod uses single-message gettext entries only. Never apply a player's file
    // to the game's global STRINGS table. The exporter uses this same reader.
    internal sealed class PoEntry
    {
        internal string Key, Source, Text;
        internal bool Fuzzy;
    }

    internal static class SlimePo
    {
        internal const int Limit=8*1024*1024;
        static readonly Regex tokens=new Regex(
            @"\{[^{}\r\n]*\}|[{}]|\[[A-Za-z0-9_][A-Za-z0-9_.:-]*\]|</?[a-zA-Z][^<>\r\n]*>");
        static readonly Regex tags=new Regex(@"</?[a-zA-Z][^<>\r\n]*>");
        static string Signature(string text)
        {
            var result=new List<string>();
            foreach(Match m in tokens.Matches(text))result.Add(m.Value);
            result.Sort(StringComparer.Ordinal);
            return string.Join("\n",result.ToArray());
        }

        internal static bool Compatible(string source,string text)
        {
            if(string.IsNullOrWhiteSpace(text) || text.Length>32768 || text.IndexOf('\0')>=0)return false;
            if(Signature(source)!=Signature(text))return false;
            if(text.Contains("<") || text.Contains(">")){
                string Strip(string s)=>Regex.Replace(tags.Replace(s,""),"[^<>]","");
                if(Strip(text)!=Strip(source))return false;
            }
            // A matching set of braces alone would allow '{0}' to be escaped by
            // moving another brace next to it. Forbid new brace pairs as well.
            if(text.Contains("{{")!=source.Contains("{{") || text.Contains("}}")!=source.Contains("}}"))return false;
            var a=tags.Matches(source);var b=tags.Matches(text);
            if(a.Count!=b.Count)return false;
            for(int i=0;i<a.Count;i++)if(a[i].Value!=b[i].Value)return false;
            return true;
        }

        static bool Append(string line,StringBuilder target)
        {
            int end=line.Length-1;
            if(end<1 || line[0]!='"' || line[end]!='"')return false;
            for(int i=1;i<end;i++){
                char c=line[i];
                if(c=='"')return false;
                if(c=='\\'){
                    if(++i>=end)return false;
                    switch(line[i]){
                        case 'n':c='\n';break;
                        case 'r':c='\r';break;
                        case 't':c='\t';break;
                        case '\\':case '"':c=line[i];break;
                        default:return false;
                    }
                }
                target.Append(c);
            }
            return target.Length<=32768;
        }

        // Strict UTF-8 even after a BOM. Do not allow automatic UTF-16 detection,
        // replacement characters, or unbounded streams if a file grows while read.
        static string ReadUtf8(Stream input){
            using(var bytes=new MemoryStream()){
                var buffer=new byte[8192];
                int n;
                while((n=input.Read(buffer,0,buffer.Length))>0){
                    if(bytes.Length+n>Limit)throw new InvalidDataException("PO exceeds 8 MiB");
                    bytes.Write(buffer,0,n);
                }
                var data=bytes.GetBuffer();
                int skip=bytes.Length>=3 && data[0]==239 && data[1]==187 && data[2]==191 ? 3 : 0;
                string value=new UTF8Encoding(false,true).GetString(data,skip,(int)bytes.Length-skip);
                if(value.IndexOf('\0')>=0)throw new InvalidDataException("NUL in PO file");
                return value;
            }
        }

        // Keep good entries when another translation is malformed. Duplicate
        // contexts are ambiguous, so discard both and keep the lower layer.
        internal static Dictionary<string,PoEntry> Read(Stream stream,Action<string> warning)
        {
            var entries=new Dictionary<string,PoEntry>(StringComparer.Ordinal);
            var seen=new HashSet<string>(StringComparer.Ordinal);
            using(stream)
            using(var reader=new StringReader(ReadUtf8(stream))){
                var key=new StringBuilder();var source=new StringBuilder();var text=new StringBuilder();
                StringBuilder field=null;
                bool broken=false,fuzzy=false;
                int lineNo=0;
                void Flush(){
                    string id=key.ToString();
                    if(broken || (id.Length==0 && source.Length>0) || (id.Length>0 && (field!=text || source.Length==0)))warning("malformed entry near line "+lineNo);
                    else if(id.Length>0){
                        if(!seen.Add(id)){
                            entries.Remove(id);warning("duplicate key "+id);
                        }else entries.Add(id,new PoEntry{Key=id,Source=source.ToString(),Text=text.ToString(),Fuzzy=fuzzy});
                    }
                    key.Clear();source.Clear();text.Clear();field=null;broken=false;fuzzy=false;
                }
                string line;
                while((line=reader.ReadLine())!=null){
                    ++lineNo;line=line.Trim();
                    if(line.Length==0){Flush();continue;}
                    if(line.StartsWith("#",StringComparison.Ordinal)){
                        if(field==text)Flush();
                        if(line.StartsWith("#,",StringComparison.Ordinal) && line.Contains("fuzzy"))fuzzy=true;
                        continue;
                    }
                    if(line.StartsWith("msgctxt ",StringComparison.Ordinal)){
                        if(field!=null || broken)Flush();
                        field=key;line=line.Substring(8).TrimStart();
                    }else if(line.StartsWith("msgid ",StringComparison.Ordinal)){
                        if(field!=null && field!=key)broken=true;
                        field=source;line=line.Substring(6).TrimStart();
                    }else if(line.StartsWith("msgstr ",StringComparison.Ordinal)){
                        if(field!=source)broken=true;
                        field=text;line=line.Substring(7).TrimStart();
                    }else if(line[0]!='"'){broken=true;continue;}
                    if(field==null || !Append(line,field))broken=true;
                }
                Flush();
            }
            return entries;
        }
    }

    internal sealed class SlimeTranslations
    {
        readonly Dictionary<string,Dictionary<string,string>> byEnglish=
            new Dictionary<string,Dictionary<string,string>>(StringComparer.Ordinal);
        internal string Lookup(string zh,string en)
        {
            return zh!=null && en!=null && byEnglish.TryGetValue(en,out var choices)
                && choices.TryGetValue(zh,out var text) ? text : null;
        }

        internal static string[] Codes(string raw)
        {
            string code=(raw??"").Trim().Replace('-','_').ToLowerInvariant();
            if(code=="chinese")return new[]{"zh"};
            if(code.Length>40 || !Regex.IsMatch(code,@"^[a-z]{2,3}(_[a-z0-9]{2,12}){0,2}$"))return new string[0];
            string lang=code.Split('_')[0];
            if(lang=="zho")lang="zh";
            if(lang=="kor")lang="ko";
            if(lang=="eng")lang="en";
            int split=code.LastIndexOf('_');
            if(split>0 && code.IndexOf('_')!=split)return new[]{lang,code.Substring(0,split),code};
            return code==lang ? new[]{lang}:new[]{lang,code};
        }

        internal static SlimeTranslations Load(Func<Stream> index,string code,string[] dirs,Action<string> warn,Action<string> log)
        {
            var result=new SlimeTranslations();
            Dictionary<string,PoEntry> reference=null;
            var codes=Codes(code);
            foreach(string dir in dirs){
                if(string.IsNullOrEmpty(dir))continue;
                foreach(string name in codes){
                    try{
                        string file=Path.Combine(dir,name+".po");
                        var info=new FileInfo(file);
                        if(!info.Exists)continue;
                        if(info.Length>SlimePo.Limit){warn("Translation file too large "+file);continue;}
                        if(reference==null){
                            var stream=index();
                            if(stream==null){warn("Missing translation index. Using built-in text.");return result;}
                            reference=SlimePo.Read(stream,warn);
                        }
                        int count=0,errors=0;
                        void Reject(string reason){if(++errors<=5)warn(name+".po "+reason);}
                        var pack=SlimePo.Read(File.OpenRead(file),Reject);
                        foreach(var p in pack.Values){
                            if(p.Fuzzy || string.IsNullOrWhiteSpace(p.Text))continue;
                            if(!reference.TryGetValue(p.Key,out var original) || original.Source!=p.Source){
                                Reject("obsolete or unknown key "+p.Key);continue;
                            }
                            if(!SlimePo.Compatible(original.Source,p.Text)){
                                Reject("placeholder or link mismatch "+p.Key);continue;
                            }
                            if(!result.byEnglish.TryGetValue(p.Source,out var choices)){
                                choices=new Dictionary<string,string>(StringComparer.Ordinal);
                                result.byEnglish.Add(p.Source,choices);
                            }
                            choices[original.Text]=p.Text;++count;
                        }
                        log("Loaded "+count+" entries, "+errors+" rejected from "+file);
                    }catch(Exception ex){warn("Cannot load "+name+".po: "+ex.Message);}
                }
            }
            return result;
        }
    }
}
