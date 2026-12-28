using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;

// Parse C# without evaluating the mod, loading Unity, or relying on line numbers for identity.
internal sealed class Extract
{
    internal readonly SortedDictionary<(string zh,string en),SortedSet<string>> Entries =
        new(Comparer<(string zh,string en)>.Create((a,b)=>a.en==b.en
            ?string.CompareOrdinal(a.zh,b.zh):string.CompareOrdinal(a.en,b.en)));
    readonly Dictionary<string,SyntaxNode> files=new();
    readonly HashSet<SyntaxNode> covered=new();
    string file;
    static string Where(SyntaxNode node) =>
        node.SyntaxTree.FilePath+":"+(node.GetLocation().GetLineSpan().StartLinePosition.Line+1);
    static string Str(ExpressionSyntax e) => e is LiteralExpressionSyntax l && l.Token.Value is string s
        ?s:throw new Exception("Expected string at "+Where(e));
    static string[] ArrayValues(ExpressionSyntax e)=>e switch {
        InitializerExpressionSyntax i=>i.Expressions.Select(Str).ToArray(),
        ImplicitArrayCreationExpressionSyntax a=>ArrayValues(a.Initializer),
        ArrayCreationExpressionSyntax a=>ArrayValues(a.Initializer),
        _=>throw new Exception("Expected array at "+Where(e))
    };
    ExpressionSyntax Var(string key,string name)=>files[key].DescendantNodes().OfType<VariableDeclaratorSyntax>()
        .Single(v=>v.Identifier.Text==name && v.Initializer!=null).Initializer.Value;
    string[] Values(string key,string name){
        var v=Var(key,name);covered.Add(v);return ArrayValues(v);
    }
    ExpressionSyntax Property(string key,string name)=>files[key].DescendantNodes().OfType<PropertyDeclarationSyntax>()
        .Single(p=>p.Identifier.Text==name).ExpressionBody.Expression;
    static ExpressionSyntax Arg(ArgumentListSyntax a,int i)=>a.Arguments[i].Expression;
    IEnumerable<ArgumentListSyntax> Calls(string key,string method)=>files[key].DescendantNodes()
        .OfType<InvocationExpressionSyntax>().Where(i=>i.Expression.ToString()==method).Select(i=>i.ArgumentList);
    IEnumerable<ArgumentListSyntax> News(string key,string type)=>files[key].DescendantNodes()
        .OfType<ObjectCreationExpressionSyntax>().Where(i=>i.Type.ToString()==type).Select(i=>i.ArgumentList);
    void Add(string zh,string en,SyntaxNode site){
        if(string.IsNullOrWhiteSpace(zh)&&string.IsNullOrWhiteSpace(en))return;
        if(zh==null || en==null || en.Length==0 || zh.Length==0)throw new Exception("Empty bilingual entry "+Where(site));
        if(!Entries.TryGetValue((zh,en),out var refs))Entries.Add((zh,en),refs=new(StringComparer.Ordinal));
        refs.Add(Where(site));
    }
    void Table(string key,string zh,string en){
        var z=Values(key,zh);var e=Values(key,en);
        if(z.Length!=e.Length)throw new Exception("Unpaired arrays in "+key);
        for(int i=0;i<z.Length;i++)Add(z[i],e[i],Var(key,zh));
    }
    // Evaluate only finite name builders. An unknown expression stops extraction.
    string Eval(ExpressionSyntax e,Dictionary<string,string> env){
        if(env.TryGetValue(e.ToString(),out var v))return v;
        switch(e){
        case LiteralExpressionSyntax l:return Str(l);
        case ParenthesizedExpressionSyntax p:return Eval(p.Expression,env);
        case ConditionalExpressionSyntax q:return Eval(env[q.Condition.ToString()]=="1"?q.WhenTrue:q.WhenFalse,env);
        case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.AddExpression):
            return Eval(b.Left,env)+Eval(b.Right,env);
        default:throw new Exception($"Unknown name expression at {Where(e)}: {e}");
        }
    }
    void Pair(ArgumentListSyntax a,int i,Dictionary<string,string> env=null){
        var z=Arg(a,i);var e=Arg(a,i+1);covered.Add(z);covered.Add(e);
        env??=new();Add(Eval(z,env),Eval(e,env),a);
    }
    void Tables(){
        Table("BionicSkillScreen","cn","en");Table("BionicStations","Labels","Stats");
        Table("TitaniumVent","names","en");Table("TitaniumVent","desc","english");
        Table("FieldMinerals","zh","en");Table("FieldMinerals","desc","eng");
        Table("ValeGoods","GradesZh","GradesEn");
        foreach(var a in News("FieldCurios","FieldCurio")){Pair(a,3);Pair(a,8);}
        foreach(var a in News("SlimeFields","SlimeField")){Pair(a,1);Pair(a,6);}
        foreach(var a in Calls("BrewingGoods","Loose")){Pair(a,1);Pair(a,3);}
        foreach(var a in Calls("BrewingGoods","Juice"))Pair(a,3);
        foreach(var a in News("ExtractPhases","ExtractPhases"))Pair(a,1);
        var tiers=Values("ValeGoods","Tiers");
        var grades=Values("ValeGoods","GradesZh");var en=Values("ValeGoods","GradesEn");
        foreach(var a in Calls("ValeGoods","Add").Where(a=>a.Arguments.Count>=5)){
            var id=Arg(a,0).ToString();
            if(id.StartsWith("CoreProcessing.Powder"))foreach(var t in tiers)Pair(a,1,new(){["Tiers[i-1]"]=t});
            else if(id.StartsWith("Extraction.Prefab")){
                for(int i=0;i<grades.Length;i++)foreach(string royal in new[]{"0","1"})
                    Pair(a,1,new(){["royal"]=royal,["GradesZh[grade-1]"]=grades[i],["GradesEn[grade-1]"]=en[i]});
            }else Pair(a,1);
        }
        foreach(var a in News("ValeMatter","Material")){
            string id=Arg(a,0).ToString();
            if(id.StartsWith("CoreProcessing.Solution"))
                foreach(var t in tiers){Pair(a,1,new(){["tier"]=t});Pair(a,3);}
            else if(id.StartsWith("CoreProcessing.Slurry")){
                foreach(var s in Calls("ValeMatter","Slurry")){
                    var t=tiers[int.Parse(Arg(s,0).ToString())-1];
                    covered.Add(s);Pair(a,1,new(){["grade"]=t});Pair(a,3,new(){["zh"]=Str(Arg(s,1)),["en"]=Str(Arg(s,2))});
                }
            }else {Pair(a,1);Pair(a,3);}
        }
        var az=Property("LocalExtractor","AgentZh");var ae=Property("LocalExtractor","AgentEn");
        covered.Add(az);
        foreach(var a in News("LocalExtractor","Material")){
            Pair(a,3);
            if(Arg(a,0).ToString()!="v.Id"){Pair(a,1);continue;}
            for(int i=0;i<3;i++){
                var e=new Dictionary<string,string>{{"Solvent==0",i==0?"1":"0"},{"Solvent==1",i==1?"1":"0"}};
                var z=Eval(az,e);var name=Eval(ae,e);Add(z,name,az);
                foreach(var t in tiers)Pair(a,1,new(){["mark"]=" "+t,["v.AgentZh"]=z,["v.AgentEn"]=name});
            }
        }
        foreach(var a in News("ValePhysics","Fluid").Where(a=>Arg(a,1) is LiteralExpressionSyntax))Pair(a,1);
        foreach(var a in Calls("ValePhysics","ReversibleFluid"))
            foreach(var t in tiers)Pair(a,1,new(){["grade"]=t});
        var title=files["WineSet"].DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(m=>m.Identifier.Text=="Title"||m.Identifier.Text=="ZhTitle")
            .ToDictionary(m=>m.Identifier.Text,m=>m.ExpressionBody.Expression);
        var wine=News("ValeWines","Material").Single();var ice=News("ValeWines","Fluid").Single();
        var zh=Var("ValeWines","zh");var english=Var("ValeWines","en");
        covered.Add(zh);covered.Add(title["ZhTitle"]);
        foreach(var style in News("WineSet","Style")){
            Pair(style,1);Pair(style,3);
            foreach(var r in new[]{"0","1"}){
                var env=new Dictionary<string,string>{
                    ["Name"]=Str(Arg(style,1)),["En"]=Str(Arg(style,2)),["reserve"]=r,
                    ["style.Flavor"]=Str(Arg(style,3)),["style.FlavorEn"]=Str(Arg(style,4))};
                env["style.ZhTitle(reserve)"]=env["w.ZhTitle(reserve)"]=Eval(title["ZhTitle"],env);
                env["style.Title(reserve)"]=env["w.Title(reserve)"]=Eval(title["Title"],env);
                env["zh"]=Eval(zh,env);env["en"]=Eval(english,env);
                Pair(wine,1,env);Pair(wine,3,env);Pair(ice,1,env);
            }
        }
        // Liquid names used by thawing tips strip the frozen prefix.
        foreach(var pair in Entries.Keys.Where(k=>k.zh.StartsWith("冻结")&&k.en.StartsWith("Frozen ") &&
            Entries[k].Any(p=>p.Contains("ValePhysics.cs:")||p.Contains("ValeWines.cs:"))).ToArray())
            Add(pair.zh.Substring(2),pair.en.Substring(7),ice);
    }
    // Dynamic lookups backed by the data tables above. Scope is exact so new
    // nonliteral lookups require an explicit extraction rule.
    static readonly HashSet<string> FromTable=new(){
        "BionicSkillScreen:cn[i]","BionicStations:Labels[i]","BrewingGoods:zh","BrewingGoods:cn",
        "ExtractBottle:order.AgentZh","ExtractPhases:zh","KegBatch:w.Name","LiquidOutletHover:extract.AgentZh",
        "LiquidRecipePanel:o.AgentZh","LiquidRecipePanel:ValeGoods.GradesZh[i]",
        "LocalExtractor:ValeGoods.GradesZh[(Quality-1)%Extraction.Grades]","LocalExtractor:v.AgentZh",
        "ValeGoods:zh","ValeMatter:m.Zh","ValeMatter:m.Info","ValePhysics:f.Zh","ValePhysics:f.Zh.Substring(2)",
        "WetControls:Recipe.AgentZh","WineKeg:w.Name","WineSelectionScreen:style.ZhTitle(reserve)",
        "WineSelectionScreen:style.Flavor","WineSelectionScreen:style.Name","WineStore:W.ZhTitle(Reserve)",
        "SlimeHabitatGuide:f.cn","ValeChemBook:order.AgentZh","ValeChemBook:first.AgentZh",
        "FieldMinerals:zh[i]","FieldMinerals:desc[i]","FieldCurios:zh","FieldCurios:f.cn",
        "FieldCurios:item.storyZh","SlimeFields:f.cn","SlimeFields:f.zhList","TradeScreen:w.ZhTitle(Reserve(sku))",
        "TradeScreen:w.Name","TitaniumVent:names[i]","TitaniumVent:desc[i]"
    };
    void Direct(SyntaxNode root){
        bool imports=root.SyntaxTree.GetText().ToString().Contains("using static Pudding.Slimes.SlimeText;");
        foreach(var call in root.DescendantNodes().OfType<InvocationExpressionSyntax>()){
            var method=call.Expression.ToString();
            if(method!="SlimeText.Pick"&&method!="SlimeText.Fmt"&&!(imports&&(method=="Pick"||method=="Fmt")))continue;
            var a=call.ArgumentList;var z=Arg(a,0);var e=Arg(a,1);
            covered.Add(z);covered.Add(e);
            if(FromTable.Contains(file+":"+z))continue;
            if(z is LiteralExpressionSyntax && e is LiteralExpressionSyntax){
                if(method.EndsWith("Fmt")){
                    object[] args=Enumerable.Repeat<object>(1,a.Arguments.Count-2).ToArray();
                    foreach(string fmt in new[]{Str(z),Str(e)}){
                        try{string.Format(fmt,args);}catch(Exception ex){throw new Exception("Bad format "+Where(z),ex);}
                    }
                }
                Pair(a,0);continue;
            }
            if(z is ElementAccessExpressionSyntax za && e is ElementAccessExpressionSyntax ea &&
               za.Expression is ImplicitArrayCreationExpressionSyntax){
                var cn=ArrayValues(za.Expression);var en=ArrayValues(ea.Expression);
                if(cn.Length!=en.Length)throw new Exception(Where(a));
                for(int i=0;i<cn.Length;i++)Add(cn[i],en[i],a);
            }else if(file=="BionicStations" && z is BinaryExpressionSyntax b && b.Left is ElementAccessExpressionSyntax left){
                int i=1;
                foreach(string label in ArrayValues(left.Expression))
                    Pair(a,0,new(){[left.ToString()]=label,["(i+1)"]=(i++).ToString()});
            }else if(file=="TradeScreen" && z.ToString().StartsWith("ValeGoods.GradesZh")){
                var cn=Values("ValeGoods","GradesZh");var en=Values("ValeGoods","GradesEn");
                for(int i=0;i<cn.Length;i++)foreach(var k in new[]{"0","1"})
                    Pair(a,0,new(){["ValeGoods.GradesZh[i]"]=cn[i],["ValeGoods.GradesEn[i]"]=en[i],["sku>=8"]=k});
            }else if(file=="PhaseSolids" && z.ToString().StartsWith("grade+"))
                foreach(var t in Values("ValeGoods","Tiers"))Pair(a,0,new(){["grade"]=t});
            else if(file=="ValePlantCodex"||file=="DewdropBiomes")
                foreach(var k in new[]{"0","1"})Pair(a,0,new(){["spore"]=k,["HasCat"]=k});
            else Pair(a,0);
        }
    }
    internal void Run(){
        var paths=Directory.GetFiles("src","*.cs",SearchOption.AllDirectories).OrderBy(s=>s,StringComparer.Ordinal);
        string[] flags={"PUDDING_LEMON_CULTIVATION","PUDDING_VALE_STATUE","PUDDING_VALE_LOCAL"};
        foreach(bool standard in new[]{true,false}){
            var opts=new CSharpParseOptions(preprocessorSymbols:standard?flags:new[]{"PUDDING_PUFFPOD_PREVIEW"});
            foreach(string p in paths){
                string k=Path.GetFileNameWithoutExtension(p);var text=File.ReadAllText(p);
                if(!standard&&!text.Contains("#if"))continue;
                files[k]=CSharpSyntaxTree.ParseText(text,opts,p.Replace('\\','/')).GetRoot();
            }
            Tables();
            foreach(var pair in files){
                file=pair.Key;Direct(pair.Value);
                foreach(var lit in pair.Value.DescendantNodes().OfType<LiteralExpressionSyntax>()){
                    if(!Regex.IsMatch(lit.Token.Text,@"[\u4e00-\u9fff]")||lit.AncestorsAndSelf().Any(n=>covered.Contains(n)))continue;
                    if(file=="RoyalCodex" || (file=="SlimeGuide"&&lit.Token.ValueText=="复合熔剂"))continue; // search aliases
                    throw new Exception($"Bilingual source missing a rule at {Where(lit)}: {lit}");
                }
            }
        }
    }
}
