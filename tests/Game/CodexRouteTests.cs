using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using ElementData;
using HarmonyLib;
using System.Runtime.Serialization;

static class CodexRouteTests {
    static Assembly mod;
    const BindingFlags flags=BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    static Type T(string n)=>mod.GetType("Pudding.Slimes."+n,true);
    static object Get(string t,string n)=>T(t).GetField(n,flags).GetValue(null);
    static object Call(string t,string n,params object[] a)=>T(t).GetMethod(n,flags).Invoke(null,a);
    static void Check(bool ok,string error){if(!ok)throw new Exception(error);}
    static void Main(string[] args){
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            var path=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(path)?Assembly.LoadFrom(path):null;
        };
        try{
            mod=Assembly.LoadFrom(Path.GetFullPath(args[1]));
            Call("SlimeText","Select",args[2]);
            Run();
        }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
    }
    static void CheckLocalizationOrder(){
        var groups=(Dictionary<string,List<Type>>)typeof(Harmony).GetMethod("BuildCategoryCache",flags)
            .Invoke(null,new object[]{mod});
        var late=groups[(string)Get("Entry","AfterLocalization")];
        var targets=new HashSet<Type>{typeof(GameTags.Creatures.Species),typeof(CodexEntryGenerator),
            typeof(CodexEntryGenerator_Creatures),typeof(CodexEntryGenerator_Plants),typeof(GeoTunerConfig),
            typeof(CreatureFeederConfig),typeof(Def),typeof(AccessControlSideScreen),typeof(Telescope),
            typeof(IdleStates),typeof(SimpleInfoScreen)};
        var seen=new HashSet<Type>();
        foreach(var t in mod.GetTypes())
            foreach(var patch in t.GetCustomAttributes<HarmonyPatch>()){
                var target=patch.info.declaringType;
                if(!targets.Contains(target))continue;
                Check(late.Contains(t),"early localization-sensitive patch "+t.FullName);
                seen.Add(target);
            }
        Check(seen.SetEquals(targets),"missing localization-sensitive targets");
        var hook=T("Entry+LocalizedPatches");
        var load=PatchProcessor.GetOriginalInstructions(T("Entry").GetMethod("OnLoad",flags));
        Check(load.Any(i=>i.Calls(typeof(Harmony).GetMethod("PatchAllUncategorized",new[]{typeof(Assembly)}))) &&
            !load.Any(i=>i.Calls(typeof(KMod.UserMod2).GetMethod("OnLoad",flags))),"early PatchAll");
        Check(PatchProcessor.GetOriginalInstructions(hook.GetMethod("Postfix",flags)).Any(i=>
            i.Calls(typeof(Harmony).GetMethod("PatchCategory",new[]{typeof(Assembly),typeof(string)}))),"late PatchCategory");
        Check(!late.Contains(hook) && hook.GetCustomAttributes<HarmonyPatch>().Any(a=>
            a.info.declaringType==typeof(Localization) && a.info.methodName=="Initialize"),"localization hook");
        Console.WriteLine("PASS localization order: "+late.Count+" patches, "+seen.Count+" target types");
    }
    static void Run(){
        CheckLocalizationOrder();
        var button=AccessTools.Method(typeof(DetailsScreen),"CodexEntryButton_GetCodexId");
        foreach(var n in new[]{"CodexEntryButton_Refresh","CodexEntryButton_OnClick"})
            Check(PatchProcessor.GetOriginalInstructions(AccessTools.Method(typeof(DetailsScreen),n)).Any(i=>i.Calls(button)),n);
        var pages=CodexCache.entries=new Dictionary<string,CodexEntry>();
        // Mock the page keys, not a Unity scene. Exercise the real lookup and article patches.
        var live=(CodexEntry)FormatterServices.GetUninitializedObject(typeof(CodexEntry));
        var defs=Enum.GetNames(typeof(SimHashes)).Select(id=>new ElementEntry{elementId=id,
            state=id=="Water"||id.StartsWith("Liquid")||id.StartsWith("Molten")?Element.State.Liquid:
                id=="Oxygen"||id.EndsWith("Gas")?Element.State.Gas:Element.State.Solid}).ToList();
        foreach(var t in new[]{"VentMatter","FieldMinerals","DewMaterials","Chemistry.ValeMatter"})Call(t,"Entries",defs);
        foreach(var t in new[]{"Gelstone","NitrideMaterial","SlimeGelMaterial","FluxMaterial","GelCeramicMaterial","MemorySteel","RoyalMaterial","NeutronAlloy","TungstenSteel"})
            defs.Add((ElementEntry)Call(t,"Entry"));
        var rows=defs.Where(d=>d.elementId.StartsWith("Pudding")).ToList();
        var id0="PuddingTitaniumNitride";
        string hash=((SimHashes)Hash.SDBMLower(id0)).ToString();
        pages[hash]=live;
        Console.WriteLine("Nitride native key "+hash+" prefab hit="+pages.ContainsKey(CodexCache.FormatLinkID(id0))+" elements="+rows.Count);
        Check(rows.Count==100 && rows.Select(d=>d.elementId).Distinct().Count()==100,"element inventory changed");
        foreach(var id in new[]{"PuddingAmmoniaSolution","PuddingMixedEffluent","PuddingFrozenAmmoniaSolution"})
            Check(rows.Any(d=>d.elementId==id),"missing recovery element "+id);
        foreach(var d in rows) Console.WriteLine(string.Join("\t",d.elementId,d.state,string.Join(",",d.tags??new string[0]),d.lowTempTransitionTarget,d.highTempTransitionTarget,d.highTempTransitionOreId));
        Check(mod.GetType("Pudding.Slimes.SlimeSelectionLink")!=null,"Missing selection fallback");
        var els=new List<Element>();
        var expected=new Dictionary<string,string>();
        var aliases=(Dictionary<string,string>)Get("ValeChemBook","aliases");
        string Key(string id)=>CodexCache.FormatLinkID(id);
        string HashKey(string id)=>((SimHashes)Hash.SDBMLower(id)).ToString();
        string Resolve(string id){
            object[] a={id,null};
            return (bool)Call("SlimeElementLinks","Resolve",a)?(string)a[1]:null;
        }
        foreach(var d in rows){
            string id=d.elementId;
            var e=(Element)FormatterServices.GetUninitializedObject(typeof(Element));
            e.id=(SimHashes)Hash.SDBMLower(id);
            e.tag=new Tag(id);
            e.name=id==id0?(string)T("NitrideMaterial").GetProperty("Title",flags).GetValue(null):id;
            els.Add(e);
            if(id=="PuddingSeaHeatSolids")continue;
            string key=HashKey(id);
            if(d.tags?.Contains("HideFromCodex")==true){
                if(id.StartsWith("PuddingRichExtract"))key=aliases[key]=HashKey(id.Substring(0,id.Length-1)+"0");
                else if(id.StartsWith("PuddingCoreDeposit"))key=aliases[key]=Key(id.Replace("Deposit","Powder"));
                else key=Key(id);
            }
            expected.Add(id,key);
            pages[key]=live;
        }
        Call("SlimeElementLinks","Index",els);
        foreach(var e in els){
            string id=e.tag.Name;
            expected.TryGetValue(id,out string key);
            Check(Resolve(id)==key && Resolve(Key(id))==key && Resolve(e.id.ToString())==key,"route "+id+" -> "+key);
            if(key==null)continue;
            object[] request={Key(id)};
            Call("SlimeArticleTarget","Prefix",request);
            Check((string)request[0]==key,"diagram "+id);
            string text=(string)Call("PrimaryMaterialLink","LinkedName",e);
            Check(STRINGS.UI.ExtractLinkID(text)==key,"primary "+id);
            pages.Remove(key); Check(Resolve(id)==null,"missing "+id);
            pages[key]=live; live.disabled=true; Check(Resolve(id)==null,"disabled "+id); live.disabled=false;
            Console.WriteLine("ELEMENT\t"+id+"\t"+key+"\t"+e.name);
        }
        var batteryIds=new[]{"PuddingBioBattery","PuddingChargedBioBattery"};
        foreach(string id in batteryIds)pages[Key(id)]=live;
        Call("SlimeElementLinks","Index",els);
        foreach(string id in batteryIds){
            var entry=((Array)Get("SlimeGuide","Materials")).Cast<object>().Single(m=>(string)m.GetType().GetField("Id",flags).GetValue(m)==id);
            string batteryTitle=(string)entry.GetType().GetField("Name",flags).GetValue(entry);
            Check(Resolve(id)==Key(id),"independent battery selection "+id);
            foreach(string term in new[]{id,batteryTitle,batteryTitle.Replace("-","")}){
                object[] query={term};
                Call("SlimeArticleTarget","Prefix",query);
                Check((string)query[0]==Key(id),"battery article "+term);
            }
            foreach(var search in new[]{batteryTitle,batteryTitle.Replace("-","")}){
                var score=FuzzySearch.CanonicalizeAndScore(SearchUtil.Canonicalize(search).Trim(),batteryTitle).score;
                Check(SearchUtil.IsPassingScore(score),"native battery search "+search);
                Console.WriteLine("SEARCH "+search+" -> "+batteryTitle+" "+score);
            }
            Console.WriteLine("BATTERY "+batteryTitle+" -> "+Key(id));
        }
        var reuse=new Dictionary<string,string>{
            {"PuddingBionicCharger","PuddingBionicStation"},
            {"PuddingRocketSolidOxidizerCeramic","PuddingRocketSolidOxidizer"}
        };
        // Only the original five attributes had separate chip prefabs.
        int legacy=(int)Get("BionicParts","LegacyModules");
        for(int i=0;i<legacy;i++)reuse.Add((string)Call("BionicParts","Module",i),"PuddingBiochip");
        foreach(string family in new[]{"PuddingRoyalCrystal","PuddingSlimeCrystal"}){
            reuse.Add(family+3,family+2);
            reuse.Add(family+5,family+4);
        }
        foreach(string destination in reuse.Values)pages[Key(destination)]=live;
        Call("SlimeElementLinks","Index",els);
        Check(Resolve("PuddingBoostCooking")==null,"cooking is an attribute, not a legacy chip");
        foreach(var pair in reuse){
            string key=Key(pair.Value);
            Check(Resolve(pair.Key)==key,"shared "+pair.Key);
            object[] link={Key(pair.Key)};
            Call("SlimeArticleTarget","Prefix",link);
            Check((string)link[0]==key,"shared article "+pair.Key);
            Console.WriteLine("REUSE\t"+pair.Key+"\t"+key);
        }
        var localized=(string)T("NitrideMaterial").GetProperty("Title",flags).GetValue(null);
        var nitride=new CodexEntry("ELEMENTS",new List<ContentContainer>(),localized){name=localized};
        pages[hash]=nitride;
        object[] title={localized};
        Call("SlimeArticleTarget","Prefix",title);
        Check((string)title[0]==hash,"localized nitride diagram "+localized);
        var parent=new CodexEntry("PLANTS",new List<ContentContainer>(),"Palm"){name="Palm"};
        string seedLabel=localized=="氮化钛"?"椰子":"Coconut";
        parent.subEntries.Add(new SubEntry("PuddingCoconut","PuddingCoconutTree",new List<ContentContainer>(),seedLabel){name=seedLabel});
        pages.Clear();pages["PUDDINGCOCONUTTREE"]=parent;
        object[] seed={seedLabel};
        Call("SlimeArticleTarget","Prefix",seed);
        Check((string)seed[0]=="PuddingCoconut" && CodexCache.FindSubEntry("PUDDINGCOCONUT")!=null,"seed label "+seed[0]);
        // The royal chassis is a family subentry, not an element or a standalone material page.
        const string royalId="PuddingBionicIV";
        var materials=((Array)Get("SlimeGuide","Materials")).Cast<object>().ToDictionary(
            m=>(string)m.GetType().GetField("Id",flags).GetValue(m));
        string Field(string id,string field)=>(string)materials[id].GetType().GetField(field,flags).GetValue(materials[id]);
        var notes=(Dictionary<string,string>)Get("DewBook","Notes");
        string assembly=notes["PuddingSlimeAssembler"];
        string source=Field(royalId,"Source");
        foreach(var pair in new[]{("Titanium",600),("RoyalAlloy",200),("RoyalGel",100),("RainbowCore",10),("BioBattery",4)}){
            string token="["+pair.Item1+"]";
            string use=pair.Item1=="Titanium"
                ? ((string[])Get("SlimeElementGuide","Notes"))[Array.IndexOf((string[])Get("SlimeElementGuide","Ids"),"PuddingTitanium")]
                : Field("Pudding"+pair.Item1,"Use");
            Check(use.Contains("[BionicIV]") && use.Contains(pair.Item2.ToString()),"royal material backlink "+token);
            Check(source.Contains(token) && assembly.Contains(token),"royal assembly link "+token);
        }
        foreach(var id in new[]{"PuddingSlimeWorkbench","PuddingSlimeAssembler","PuddingDerelictAssembler","PuddingRoyalLab","PuddingBionicStation"})
            Check(notes[id].Contains("[BionicIV]"),"royal operator or range link "+id);
        Check(notes["PuddingBionicStation"].Contains("3.6") && notes["PuddingLightningRod"].Contains("[BioBattery]"),"idle power and rod battery");
        var chassisFamily=new CodexEntry("CREATURES",new List<ContentContainer>(),"Slimes");
        chassisFamily.subEntries.Add(new SubEntry(royalId,"PuddingSlimeSpecies",new List<ContentContainer>(),Field(royalId,"Name")){name=Field(royalId,"Name")});
        pages["PUDDINGSLIMESPECIES"]=chassisFamily;
        Check(STRINGS.UI.ExtractLinkID((string)Call("DewBook","Token","BionicIV"))==Key(royalId),"royal token to family subentry");
        string hint=(string)Call("BionicSkillHints","Format",4,4,5,0,0,.1f,.1f);
        Check(hint.Contains(localized=="氮化钛"?"皇家机体":"Royal units"),"royal operator tooltip");
        Console.WriteLine("PASS royal chassis material links, stations, battery, attributes and family subentry");

        foreach(string foreign in new[]{"Iron","Water","unknown","PuddingNothing"}){
            object[] arg={foreign};
            Call("SlimeArticleTarget","Prefix",arg);
            Check((string)arg[0]==foreign,"unexpected redirect "+foreign);
        }
        foreach(string id in new[]{null,"","Iron","Water","StorageLocker","LiquidConduit","PuddingGasReactor","PuddingOther","PuddingSeaHeatSolids"})
            Check(Resolve(id)==null,"foreign, storage or invalid "+id);
        Call("SlimeElementLinks","Index",new List<Element>());
        Check(Resolve(id0)==null,"stale cache");
        Check(expected.Count==99 && hash=="-1813723905","nitride and expected element routes");
        var grid=PatchProcessor.GetOriginalInstructions(AccessTools.Method(typeof(CodexEntryGenerator),"GenerateConstructionMaterialEntries"));
        var patched=(IEnumerable<CodeInstruction>)Call("SlimeConstructionPages","Transpiler",grid);
        Check(patched.Count(i=>i.Calls(AccessTools.Method(T("SlimeConstructionPages"),"MemberName")))==1,"material grid");
        foreach(var id in (IEnumerable<string>)Call("SlimeFacilityPages","AllIds"))Console.WriteLine("FACILITY\t"+id);
        foreach(var id in ((Dictionary<string,string>)Get("SlimeGuide","Foods")).Keys)Console.WriteLine("FOOD\t"+id);
        foreach(var m in (Array)Get("SlimeGuide","Materials")){
            string id=(string)m.GetType().GetField("Id",flags).GetValue(m);
            var name=(string)m.GetType().GetField("Name",flags).GetValue(m);
            Check((string)Call("SlimeArticleTarget","NamedId",name)==id,"material title "+name);
            Console.WriteLine("MATERIAL\t"+id+"\t"+name);
        }
        foreach(var s in (Array)Get("Species","All")){
            string Prop(string k)=>(string)s.GetType().GetProperty(k,flags).GetValue(s);
            Check(Key(Prop("Baby")).Replace("BABY","")==Key(Prop("Id")),"baby "+Prop("Id"));
            Console.WriteLine("SPECIES\t"+Prop("Id")+"\t"+Prop("Baby")+"\t"+Prop("Egg"));
        }
        Console.WriteLine("PASS "+expected.Count+" registered routes, "+rows.Count+" definitions");
    }
}
