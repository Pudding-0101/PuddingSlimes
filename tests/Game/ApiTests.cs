using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;

// Runs in a separate CLR, without initializing Unity, Steam, a database or a save.
static class ApiTests
{
    static int checks;
    static void Check(bool ok, string label)
    {
        checks++;
        if(!ok) throw new Exception(label);
    }
    static string BranchRange<T>(T tag,float value,bool continuous)=>"120–600";
    static void CheckSuperGrid(Assembly game,Assembly mod)
    {
        const BindingFlags f=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        Type Mod(string name)=>mod.GetType("Pudding.Slimes."+name,true);
        object Call(string type,string method,params object[] args)=>Mod(type).GetMethod(method,f).Invoke(null,args);
        object Const(string type,string field)=>Mod(type).GetField(field,f).GetRawConstantValue();
        var grid=Mod("SuperGrid");
        string[] ids={"PuddingSuperWire","PuddingSuperBridge","PuddingSuperTransformer"};
        float[] kg={10,20,200};
        for(int n=0;n<ids.Length;n++){
            var mass=(float[])Call("SuperGrid","Costs",ids[n]);
            Check(mass.SequenceEqual(new[]{kg[n],kg[n]/10f}),"super material quantity "+ids[n]);
        }
        var nitride=Call("NitrideMaterial","Entry");
        Check((string)Call("Goods","MaterialArt","PuddingTitaniumNitride")=="pudding_item_titaniumnitride_kanim","dedicated titanium nitride art");
        Check((string)nitride.GetType().GetProperty("elementId").GetValue(nitride)=="PuddingTitaniumNitride" &&
              ((string[])nitride.GetType().GetProperty("tags").GetValue(nitride)).Contains("PuddingNitrideConductor") &&
              ((string[])Call("SuperGrid","Materials")).SequenceEqual(new[]{"PuddingNitrideConductor","Rubber&Plastic"}),"nitride only, flexible jacket");
        var wire=game.GetType("Wire",true);
        var native=wire.GetMethod("GetMaxWattageAsFloat",f);
        var rating=native.GetParameters()[0].ParameterType;
        var custom=Convert.ToInt32(Const("GridRating","Rating"));
        var stock=Convert.ToInt32(Const("GridRating","Stock"));
        int size=(int)Const("GridRating","Size");
        Check(custom>stock && size==custom+1,"separate superconducting rating");
        float Load(int i){
            object key=Enum.ToObject(rating,i);
            var args=new[]{key,native.Invoke(null,new[]{key})};
            Call("SuperWireRating","Postfix",args);
            return (float)args[1];
        }
        var original=new[]{500f,1000f,2000f,20000f,50000f,4000f};
        Check(original.Length==stock && Load(custom)==100000f,"100 kW for super wires and bridges");
        for(int i=0;i<stock;i++)Check(Load(i)==original[i],"unchanged stock rating "+i);
        var h=Assembly.Load("0Harmony");
        var read=h.GetType("HarmonyLib.PatchProcessor",true).GetMethods(f).Single(m=>
            m.Name=="GetOriginalInstructions" && m.GetParameters().Length==2 && !m.GetParameters()[1].ParameterType.IsByRef);
        var network=game.GetType("ElectricalUtilityNetwork",true);
        void Verify(string patch,MethodBase method){
            object codes=read.Invoke(null,new object[]{method,null});
            var seq=(System.Collections.IList)Call(patch,"Transpiler",codes);
            int updates=0;
            foreach(var item in seq){
                var t=item.GetType();
                if(t.GetField("operand").GetValue(item) is int value && value==size &&
                    t.GetField("opcode").GetValue(item).ToString()=="ldc.i4")updates++;
            }
            Check(updates==1,"power array or loop bound "+patch);
        }
        Verify("PowerWireBuckets",network.GetConstructor(Type.EmptyTypes));
        Verify("PowerBridgeBuckets",game.GetType("CircuitManager",true).GetMethod("Refresh",f));
        Verify("PowerWireReset",network.GetMethod("Reset",f));
        Verify("PowerWireOverload",network.GetMethod("UpdateOverloadTime",f));
        int Watts(float kW)=>(int)Call("SuperPowerLimit","Normalize",kW);
        bool Delivered(float offered,float left)=>(bool)Call("SuperTransformerOutput","Delivered",offered,left);
        Check(!Delivered(0,0) && !Delivered(400,400) && !Delivered(20000,20000) &&
              !Delivered(0,400),"no transformer heat on spawn, standby or full unloaded output");
        Check(Delivered(400,399) && Delivered(400,0) && !Delivered(400,400),
              "transformer heat follows partial draw, full draw and return to idle");
        Check(Watts(-1)==100 && Watts(0)==100 && Watts(200)==100000 && Watts(float.NaN)==2000,"super transformer safe slider limits");
        for(int i=1;i<=1000;i++){
            int watts=Watts(i/10f);
            Check(watts==i*100,"slider watts "+i);
            Check((float)Call("SuperTransformerOutput","Cap",50000f,watts,.2f)==20f*i &&
                (float)Call("SuperTransformerOutput","Cap",7f,watts,.2f)==7f,"energy offered per tick "+i);
        }
        Check(Mod("SuperPowerLimit").GetField("watts",f).GetCustomAttributesData().Any(x=>x.AttributeType.Name=="Serialize"),"output cap persistence");
        Console.WriteLine("PASS 100 kW new rating, 6 stock ratings, 4 native electrical group bounds, 1000 output limits, feed and save field");
    }

    static void CheckValeLifecycle(Assembly game,Assembly mod)
    {
        const BindingFlags f=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        Type Mod(string name)=>mod.GetType("Pudding.Slimes."+name,true);
        var read=Assembly.Load("0Harmony").GetType("HarmonyLib.PatchProcessor",true).GetMethods(f).Single(m=>
            m.Name=="GetOriginalInstructions" && m.GetParameters().Length==2 && !m.GetParameters()[1].ParameterType.IsByRef);
        object[] Operands(Type type,string method){
            var code=(System.Collections.IEnumerable)read.Invoke(null,new object[]{type.GetMethod(method,f),null});
            return code.Cast<object>().Select(x=>x.GetType().GetField("operand").GetValue(x)).ToArray();
        }
        var berry=Mod("BerryLight");
        var detach=berry.GetMethod("Disconnect",f);
        var spawn=Operands(berry,"OnSpawn");
        var uproot=Convert.ToInt32(Enum.Parse(game.GetType("GameHashes",true),"Uprooted"));
        Check(detach!=null && spawn.Contains(uproot) && spawn.Contains(detach) && Operands(berry,"OnCleanUp").Contains(detach),
            "disconnect on uproot and destruction");
        var delivery=game.GetType("ManualDeliveryKG",true);
        Check(Operands(berry,"Disconnect").Contains(delivery.GetMethod("SetStorage",f)) &&
            Operands(delivery,"SetStorage").Contains(delivery.GetMethod("AbortDelivery",f)) &&
            Operands(delivery,"SetStorage").OfType<MethodInfo>().Any(m=>m.Name=="Unsubscribe"),
            "remove storage callback and cancel the pending nutrient fetch");
        var light=Operands(berry,"Sim200ms");
        Check(light.Contains(berry.GetMethod("FoldLeaves",f)) && light.Count(x=>Equals(x,"shade"))<=2 &&
            light.Contains(game.GetType("StandardCropPlant",true).GetMethod("RefreshPositionPercent",f)),
            "shade returns to growth progress without starting the full-size loop");
        var intact=Mod("ValleyArt").GetMethod("Intact",f);
        Check(Operands(Mod("ValleyWatch"),"Prefix").Contains(intact) && Operands(Mod("ValleyArt"),"Layer").Contains(intact),
            "validate retained background on screen and on world change");
        byte[] map={3,5,3, 2,9,2, 255,255,255, 3,1,3};
        byte[] color=new byte[map.Length];
        bool Tint(int slot)=>(bool)Mod("Dewdrop").GetMethod("Tint",f).Invoke(null,new object[]{map,color,4,0,0,3,1,slot});
        Check(Tint(19) && map.SequenceEqual(new byte[]{19,5,3, 2,9,2, 255,255,255, 3,1,3}) &&
            color.SequenceEqual(new byte[]{112,190,174, 0,0,0, 0,0,0, 0,0,0}),"only active Vale cells");
        map[0]=3;
        Check(Tint(-1) && map[0]==3 && Tint(20) && map[0]==20,"fallback and rebind after atlas loss");
        Console.WriteLine("PASS Vale: nutrient detach, crop growth, layer validation, tint and fallback");
    }

    static void CheckSelectionLinks(Assembly game,Assembly mod)
    {
        const BindingFlags f=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        Type Mod(string name)=>mod.GetType("Pudding.Slimes."+name,true);
        var links=Mod("SlimeElementLinks");
        var index=links.GetMethod("Index",f);
        var resolve=links.GetMethod("Resolve",f);
        var cache=game.GetType("CodexCache",true).GetField("entries",f);
        var original=cache.GetValue(null);
        var pages=(System.Collections.IDictionary)Activator.CreateInstance(cache.FieldType);
        var entry=game.GetType("CodexEntry",true);
        var element=game.GetType("Element",true);
        var elements=Array.CreateInstance(element,3);
        var tag=element.GetField("tag",f);
        var hash=element.GetField("id",f);
        object Blank(Type t)=>System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
        string Resolve(string id){
            object[] args={id,null};
            return (bool)resolve.Invoke(null,args)?(string)args[1]:null;
        }
        void Add(int slot,string id,object elementId,string pageId){
            var e=Blank(element);
            tag.SetValue(e,Activator.CreateInstance(tag.FieldType,new object[]{id}));
            hash.SetValue(e,elementId);
            elements.SetValue(e,slot);
            var page=Blank(entry);
            entry.GetProperty("id",f).SetValue(page,pageId);
            pages.Add(pageId,page);
        }
        try{
            cache.SetValue(null,pages);
            const string nitride="PuddingTitaniumNitride";
            var id=Mod("NitrideMaterial").GetField("HashId",f).GetValue(null);
            string key=id.ToString();
            Add(0,nitride,id,key);
            Add(1,"PuddingMemorySteel",Mod("MemorySteel").GetField("HashId",f).GetValue(null),"PUDDINGMEMORYSTEEL");
            Add(2,"Iron",Enum.Parse(hash.FieldType,"Iron"),"IRON");
            index.Invoke(null,new object[]{elements});
            Check(!pages.Contains(nitride.ToUpperInvariant()) && Resolve(nitride)==key &&
                Resolve(nitride.ToUpperInvariant())==key && Resolve(key)==key,"loose nitride uses existing numeric page");
            Check(Resolve("PuddingMemorySteel")=="PUDDINGMEMORYSTEEL","named material page preserved");
            Check(Resolve("Iron")==null && Resolve("PuddingSuperWire")==null && Resolve(null)==null,
                "leave vanilla elements, buildings and empty targets alone");
            var guide=Mod("ValeChemBook");
            string Target(string name)=>(string)guide.GetMethod("ArticleKey",f).Invoke(null,new object[]{name});
            Check(Target(nitride)==key && Target("Iron")=="IRON" && Target("PuddingMemorySteel")=="PUDDINGMEMORYSTEEL",
                  "process pages resolve custom hashes, vanilla elements and named alloy links");
            pages.Add("PUDDINGPULSEREACTOR",Blank(entry));
            var actual=(Dictionary<string,List<string>[]>)guide.GetMethod("ProcessIndex",f).Invoke(null,
                new object[]{(Func<string,string>)Target,null});
            Check(actual[key][2].Contains("PUDDINGPULSEREACTOR") && actual["PUDDINGPULSEREACTOR"][1].Contains(key),
                  "real numeric material and named building return links");
            pages.Remove(key);
            Check(Target(nitride)==null,"process link disappears with its page");
            Check(Resolve(nitride)==null,"removed page is not clickable");
            index.Invoke(null,new object[]{Array.CreateInstance(element,0)});
            Check(Resolve("PuddingMemorySteel")==null,"no stale selection links after rebuilding cache");
        }finally{
            cache.SetValue(null,original);
            index.Invoke(null,new object[]{null});
        }
        Console.WriteLine("PASS codex selection: loose nitride, named alloy, vanilla, building, missing and rebuilt pages");
    }
    static void CheckAlloyFilter(Assembly game,Assembly mod)
    {
        const BindingFlags f=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        var construction=mod.GetType("Pudding.Slimes.Construction",true);
        var key=(string)construction.GetField("HighStrengthAlloy",f).GetRawConstantValue();
        Check(key=="PuddingHighStrengthAlloy","high-strength alloy construction category");
        // The native element and construction generators write to the same cache, in that order.
        var codex=game.GetType("CodexEntry",true);
        var category=game.GetType("CategoryEntry",true);
        var cache=(System.Collections.IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string),codex));
        var group=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(category);
        var members=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(codex));
        var rows=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(game.GetType("ContentContainer",true)));
        category.GetField("entriesInCategory",f).SetValue(group,members);
        codex.GetField("_contentContainers",f).SetValue(group,rows);
        cache.Add("ELEMENTTYPES",group);
        var link=mod.GetType("Pudding.Slimes.SlimeElementGuide",true).GetMethod("LinkAlloys",f);
        bool Link()=> (bool)link.Invoke(null,new object[]{cache,null});
        Check(!Link() && cache.Count==1 && members.Count==0,"element phase leaves the alloy key free");
        var native=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(codex);
        var alloyId=key.ToUpperInvariant();
        codex.GetProperty("id").SetValue(native,alloyId);
        codex.GetProperty("parentId").SetValue(native,"BUILDINGMATERIALCLASSES");
        cache.Add(alloyId,native);
        Check(Link() && !Link(),"link native alloy page only once");
        Check(cache.Count==2 && members.Count==1 && rows.Count==1 && ReferenceEquals(members[0],cache[alloyId]) &&
            (string)codex.GetProperty("parentId").GetValue(native)=="BUILDINGMATERIALCLASSES","shared alloy page preserves parent and navigation");
        var tiles=(System.Collections.IList)rows[0].GetType().GetProperty("content",f).GetValue(rows[0]);
        Check(tiles.Count==1 && tiles[0].GetType().Name=="CodexLabelWithLargeIcon" &&
            (string)tiles[0].GetType().GetProperty("linkID").GetValue(tiles[0])==alloyId,"single clickable alloy tile");
        Console.WriteLine("PASS alloy codex: native key reserved, one shared page, repeat link and missing page safe");
        var generator=mod.GetType("Pudding.Slimes.BlastConfigBase",true);
        foreach(bool royal in new[]{false,true}){
            var slots=(string[])generator.GetMethod("Materials",f).Invoke(null,new object[]{royal});
            var kg=(float[])generator.GetMethod("Costs",f).Invoke(null,new object[]{royal});
            Check(slots.SequenceEqual(new[]{royal?"PuddingAlloyMaterial":key,"Obsidian"}),"generator primary and obsidian "+royal);
            Check(kg.SequenceEqual(royal?new[]{200f,200f}:new[]{100f,100f}),"two exact generator costs "+royal);
        }
        Console.WriteLine("PASS blast generators: 100/100 high-strength alloy, 200/200 Royal Alloy only, both with Obsidian");
        var entry=game.GetType("ElementData.ElementEntry",true);
        var elements=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(entry));
        var sourceTags=new[]{"Metal","RefinedMetal","BuildableAny","OtherModTag"};
        foreach(string id in new[]{"Steel","TempConductorSolid","Niobium","Iridium","PuddingTitanium","Tungsten","Iron","MoltenSteel"}){
            var e=Activator.CreateInstance(entry);
            entry.GetProperty("elementId").SetValue(e,id);
            var state=entry.GetProperty("state");
            state.SetValue(e,Enum.Parse(state.PropertyType,id=="MoltenSteel"?"Liquid":"Solid"));
            entry.GetProperty("tags").SetValue(e,sourceTags);
            elements.Add(e);
        }
        foreach(var name in new[]{"RoyalMaterial","MemorySteel","TungstenSteel","NeutronAlloy","NitrideMaterial"})
            elements.Add(mod.GetType("Pudding.Slimes."+name,true).GetMethod("Entry",f).Invoke(null,null));
        for(int pass=0;pass<2;pass++)
            construction.GetMethod("TagNativeAlloys",f).Invoke(null,new object[]{elements});
        var eligible=new HashSet<string>{"TempConductorSolid","PuddingMemorySteel","PuddingTungstenSteel","PuddingRoyalAlloy","PuddingNeutronAlloy"};
        var element=game.GetType("Element",true);
        var tag=element.GetField("tag",f).FieldType;
        object MakeTag(string id)=>Activator.CreateInstance(tag,new object[]{id});
        foreach(var e in elements){
            object Value(string field)=>entry.GetProperty(field).GetValue(e);
            string id=(string)Value("elementId");
            var tags=(string[])Value("tags");
            bool allowed=eligible.Remove(id);
            Check(tags.Count(t=>t==key)==(allowed?1:0),id+" alloy membership");
            var sample=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(element);
            element.GetField("tag",f).SetValue(sample,MakeTag(id));
            element.GetField("state",f).SetValue(sample,Value("state"));
            var oreTags=Array.CreateInstance(tag,tags.Length);
            for(int i=0;i<tags.Length;i++)oreTags.SetValue(MakeTag(tags[i]),i);
            element.GetField("oreTags",f).SetValue(sample,oreTags);
            bool Has(string t)=>(bool)element.GetMethod("HasTag",f).Invoke(sample,new[]{MakeTag(t)});
            Check(Has(key)==allowed,id+" native filter");
            var shield=mod.GetType("Pudding.Slimes.BlastWorld",true).GetMethod("ResistsBlast",f);
            var hardness=element.GetField("hardness",f);
            hardness.SetValue(sample,Convert.ChangeType(1,hardness.FieldType));
            bool protectedMaterial=allowed || id=="PuddingTitaniumNitride";
            Check((bool)shield.Invoke(null,new object[]{sample,100})==protectedMaterial,id+" resistance independent of hardness");
            Check((bool)shield.Invoke(null,new object[]{sample,1}),id+" native hardness rule retained");
            var append=mod.GetType("Pudding.Slimes.BlastMaterialProperty",true).GetMethod("Append",f);
            var blastRows=(System.Collections.IList)Activator.CreateInstance(append.GetParameters()[1].ParameterType);
            append.Invoke(null,new object[]{sample,blastRows,100});
            Check(blastRows.Count==(protectedMaterial?1:0),id+" blast property matches actual protection");
            blastRows.Clear();
            append.Invoke(null,new object[]{sample,blastRows,1});
            Check(blastRows.Count==1,id+" single blast property at hardness threshold");
            var row=blastRows[0];
            var label=(string)(row.GetType().GetField("text",f)?.GetValue(row)??row.GetType().GetProperty("text",f).GetValue(row));
            Check(label=="防爆性" || label=="Blast Resistance",id+" blast property label");
            if(id=="PuddingNeutronAlloy"){
                Check(Has("Metal") && Has("RefinedMetal") && Has("BuildableAny") && Has("Noncrushable") &&
                    Has("HideFromCodex"),"neutron alloy construction tags and single custom page");
                var keyMethod=mod.GetType("Pudding.Slimes.SlimeElementGuide",true).GetMethod("TargetKey",f);
                element.GetField("id",f).SetValue(sample,mod.GetType("Pudding.Slimes.NeutronAlloy",true).GetField("HashId",f).GetValue(null));
                Check((string)keyMethod.Invoke(null,new[]{sample})=="PUDDINGNEUTRONALLOY","neutron alloy type page targets material");
            }
            if(id=="PuddingRoyalAlloy"){
                Check(Has("PuddingAlloyMaterial") && Has("Metal") && Has("RefinedMetal") && Has("Noncrushable"),"royal metal slots and refinery protection");
                Check(Convert.ToInt32(Value("hardness"))==240,"royal alloy hardness");
                Check((float)Value("specificHeatCapacity")==.8f && (float)Value("thermalConductivity")==250f,"royal thermal properties");
            }
            else Check(!Has("PuddingAlloyMaterial"),id+" cannot replace Royal Alloy");
            if(!id.StartsWith("Pudding") || id=="PuddingTitanium")
                Check(sourceTags.SequenceEqual(tags.Take(sourceTags.Length)) && (allowed || ReferenceEquals(tags,sourceTags)),id+" preserves other tags");
        }
        Check(eligible.Count==0 && sourceTags.Length==4,"five alloys, shared source tags unchanged");
        Console.WriteLine("PASS five high-strength alloys and blast resistance, royal-only slots, Steel, Niobium, Iridium and Titanium excluded");
    }

    static void CheckReactorAutomation(Assembly game,Assembly mod)
    {
        const BindingFlags f=BindingFlags.Static|BindingFlags.NonPublic;
        var controls=mod.GetType("Pudding.Slimes.Chemistry.ReactorAutomation",true);
        var controller=game.GetType("LogicOperationalController",true);
        var defType=game.GetType("BuildingDef",true);
        var def=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(defType);
        var layout=mod.GetType("Pudding.Slimes.Chemistry.ReactorLayout",true);
        for(int i=0;i<2;i++)layout.GetMethod("Configure",f).Invoke(null,new[]{def});
        var inputs=(System.Collections.IList)defType.GetField("LogicInputPorts").GetValue(def);
        var outputs=(System.Collections.IList)defType.GetField("LogicOutputPorts").GetValue(def);
        Check(inputs.Count==1 && (outputs==null || outputs.Count==0),"one reactor input, no outputs");
        object PortField(string name)=>inputs[0].GetType().GetField(name).GetValue(inputs[0]);
        Check(PortField("id").Equals(controller.GetField("PORT_ID").GetValue(null)) &&
            PortField("spriteType").ToString()=="Input" && !(bool)PortField("requiresConnection"),"optional native automation port");
        CheckReactorLayout(game,layout,def,PortField("cellOffset"));
        var opType=game.GetType("Operational",true);
        var op=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(opType);
        var field=opType.GetField("Flags");
        var flags=(System.Collections.IDictionary)Activator.CreateInstance(field.FieldType);
        field.SetValue(op,flags);
        var signal=controller.GetField("LogicOperationalFlag").GetValue(null);
        var flagType=signal.GetType();
        object Flag(string label,string kind)=>Activator.CreateInstance(flagType,label,Enum.Parse(flagType.GetNestedType("Type"),kind));
        var power=Flag("Power","Requirement");
        var functional=Flag("Functional","Functional");
        var read=controls.GetMethod("Read",f);
        foreach(bool red in new[]{true,false})
        foreach(bool powered in new[]{true,false})
        foreach(bool intact in new[]{true,false}){
            flags[signal]=!red;
            flags[power]=powered;
            flags[functional]=intact;
            opType.GetProperty("IsOperational").SetValue(op,!red && powered && intact);
            string expected=!powered || !intact?"Stopped":red?"CoolantOnly":"Enabled";
            Check(read.Invoke(null,new[]{op}).ToString()==expected && (bool)flags[signal]==!red,
                "reactor signal, power and functionality "+expected);
        }
        Console.WriteLine("PASS gas reactor: optional native input, no outputs, red permits coolant only");
    }
    static void CheckReactorLayout(Assembly game,Type layout,object def,object logic)
    {
        const BindingFlags f=BindingFlags.Static|BindingFlags.NonPublic;
        object Value(object obj,string key)=>obj.GetType().GetField(key,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(obj);
        int X(object p)=>(int)Value(p,"x");
        int Y(object p)=>(int)Value(p,"y");
        int size=(int)layout.GetField("Size",f).GetRawConstantValue();
        Check(size==4 && Value(def,"PermittedRotations").ToString()=="FlipH" && (bool)Value(def,"RequiresPowerInput"),
            "reactor footprint, horizontal flip and power");
        def.GetType().GetMethod("GenerateOffsets",new[]{typeof(int),typeof(int)}).Invoke(def,new object[]{size,size});
        var footprint=((Array)Value(def,"PlacementOffsets")).Cast<object>().ToArray();
        var pipes=(Array)layout.GetField("Pipes",f).GetValue(null);
        var outlets=layout.GetMethod("LiquidOutletNumber",f);
        var ports=new List<object>();
        Check(pipes.Length==7,"seven reactor pipe ports");
        foreach(var pipe in pipes){
            var offset=Value(pipe,"Offset");
            int n=ports.Count;
            Check(Value(pipe,"Kind").ToString()==(n<3?"Gas":"Liquid") && (bool)Value(pipe,"Input")==(n==0 || n==1 || n==4 || n==6),
                "reactor flow direction and network "+n);
            Check((int)outlets.Invoke(null,new[]{offset})==(n==3?1:n==5?2:0),"product green and coolant return blue "+n);
            ports.Add(offset);
        }
        ports.Add(logic);
        ports.Add(Value(def,"PowerInputOffset"));
        var orientation=game.GetType("Orientation",true);
        var rotate=game.GetType("Rotatable",true).GetMethod("GetRotatedCellOffset",new[]{logic.GetType(),orientation});
        // Validate coordinates relative to the left edge of the actual rotated footprint.
        int[] cols={0,0,3,3,0,3,0,1,2}, rows={3,2,3,1,0,0,1,0,0};
        foreach(bool mirror in new[]{false,true}){
            var facing=Enum.Parse(orientation,mirror?"FlipH":"Neutral");
            object Rotate(object p)=>rotate.Invoke(null,new[]{p,facing});
            var cells=footprint.Select(Rotate).ToArray();
            int left=cells.Min(X);
            var used=new HashSet<int>();
            for(int i=0;i<ports.Count;i++){
                var port=Rotate(ports[i]);
                int x=X(port)-left,y=Y(port);
                Check(x==(mirror?size-1-cols[i]:cols[i]) && y==rows[i] && used.Add(y*size+x) &&
                    cells.Any(c=>X(c)==X(port) && Y(c)==y),"reactor port "+i+" in "+facing);
                var back=Rotate(port);
                Check(X(back)==X(ports[i]) && Y(back)==Y(ports[i]),"reactor double flip "+i);
            }
        }
        Console.WriteLine("PASS gas reactor: native 4x4 footprint, nine distinct ports, neutral and horizontal flip");
    }
    static void CheckReactorPanel(Assembly mod,bool english)
    {
        const string ns="Pudding.Slimes.Chemistry.";
        const BindingFlags f=BindingFlags.Instance|BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        var rules=mod.GetType(ns+"FarmRules",true);
        var configure=rules.GetMethod("ConfigureStock",f);
        Check(configure!=null,"advanced farm needs half-stock deliveries");
        var delivery=configure.GetParameters()[0].ParameterType;
        var requests=new[]{5f,3f}.Select(perDose=>{
            var request=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(delivery);
            delivery.GetField("refillMass",f).SetValue(request,perDose);
            delivery.GetField("FillToCapacity",f).SetValue(request,true);
            return request;
        }).ToArray();
        configure.Invoke(null,requests);
        for(int i=0;i<2;i++){
            float dose=i==0?5f:3f;
            float capacity=(float)delivery.GetField("capacity",f).GetValue(requests[i]);
            float threshold=(float)delivery.GetField("refillMass",f).GetValue(requests[i]);
            Check(capacity==10*dose && threshold==5*dose &&
                !(bool)delivery.GetField("FillToCapacity",f).GetValue(requests[i]),"farm refill configuration "+i);
            float Request(float stock)=>stock<threshold?capacity-stock:0;
            Check(Request(0)==capacity && Request(threshold)==0 && Request(threshold-.25f)==threshold+.25f,
                "farm empty and exact half-stock boundary "+i);
            for(int n=0;n<=10;n++)Check(Request(capacity-n*dose)==(n>5?n*dose:0f),"farm deficit by dose "+i+"/"+n);
        }
        Check((float)rules.GetField("SolutionCapacity",f).GetRawConstantValue()==20f,"farm piped solution capacity");
        bool Batch(params object[] args)=>(bool)rules.GetMethod("Run",f).Invoke(null,args);
        bool Dose(params object[] args)=>(bool)rules.GetMethod("Ready",f).Invoke(null,args);
        float Bonus(string attribute)=>(float)rules.GetMethod("Bonus",f).Invoke(null,new object[]{1.5f,attribute});
        Check(Bonus("MaturityDelta")==3f && Bonus("Maturity2Delta")==3f && Bonus("Other")==1.5f,"double both growth modifiers only");
        bool Advanced(bool basic,bool found,bool ready)=>(bool)rules.GetMethod("PreferAdvanced",f).Invoke(null,new object[]{basic,found,ready});
        Check(!Advanced(true,false,false) && Advanced(false,true,false) && !Advanced(true,true,false) && Advanced(true,true,true),
            "station choice and fallback in mixed greenhouse");
        Check(Batch(true,true,0f,8.5f,11f) && !Batch(false,true,0f,8.5f,11f) &&
            !Batch(true,false,0f,8.5f,11f) && !Batch(true,true,.01f,8.5f,11f) &&
            !Batch(true,true,0f,8.49f,11f) && !Batch(true,true,0f,8.5f,10.99f),"urea batch requirements");
        Check(!Dose(false,3f,2f) && !Dose(true,2.99f,2f) && !Dose(true,3f,1.99f),"reject incomplete farm doses");
        for(int i=0;i<=5;i++)Check(Dose(true,15f-3*i,10f-2*i)==(i<5),"five doses per batch");
        var type=mod.GetType(ns+"GasReactor",true);
        var machine=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
        bool Read(string prop)=>(bool)type.GetProperty(prop,f).GetValue(machine);
        void Set(string name,bool value)=>type.GetMethod(name,f).Invoke(machine,new object[]{value});
        Check(!Read("Paused") && !Read("LiquidMode"),"reactor defaults to gas");
        foreach(bool on in new[]{false,true})foreach(bool liquid in new[]{true,false}){
            Set("SelectRecipe",on);Set("ChooseOutput",liquid);
            Check(Read("Paused")==!on && Read("LiquidMode")==liquid,"independent reactor controls");
        }
        object Element(string prop)=>type.GetProperty(prop,f).GetValue(machine);
        object Id(string id)=>mod.GetType(ns+"WetIds",true).GetMethod("HashOf",f).Invoke(null,new object[]{id});
        foreach(bool cold in new[]{false,true}){
            Set("ChooseOutput",cold);
            Check(Element("FirstGas").Equals(Id("PuddingNitrogen")) && Element("SecondGas").ToString()=="Hydrogen" &&
                Element("Product").Equals(Id(cold?"PuddingAmmoniaSolution":"PuddingAmmoniaGas")),"ammonia feeds and output phase");
        }
        Set("ChooseUrea",true);
        Check(Read("UreaMode") && !Read("LiquidMode") && Element("FirstGas").Equals(Id("PuddingAmmoniaGas")) &&
            Element("SecondGas").ToString()=="CarbonDioxide" && Element("Product").Equals(Id("PuddingUrea")),"reactor urea routing");
        Set("ChooseUrea",false);
        Check(!Read("UreaMode") && Read("LiquidMode"),"remember ammonia phase");
        var batchType=mod.GetType(ns+"ReactorCycle",true);
        var batch=Activator.CreateInstance(batchType);
        void Put(string key,object value)=>batchType.GetField(key,f).SetValue(batch,value);
        double Value(string key)=>(double)batchType.GetField(key,f).GetValue(batch);
        var stateType=mod.GetType(ns+"ReactionState",true);
        string Tick(string state){
            Put("State",Enum.Parse(stateType,state));
            batchType.GetMethod("PlanUrea",f).Invoke(batch,null);
            return batchType.GetField("State",f).GetValue(batch).ToString();
        }
        Put("Dt",.2d);Put("FeedA",8.5d);Put("FeedB",11d);Put("FeedK",293.15d);Put("FeedCapacity",27d);
        Check(Tick("Ready")=="Heating","cold charge must heat first");
        double holdK=Value("ChamberK");
        foreach(string stop in new[]{"Paused","Offline","Automation","Product"})
            Check(Tick(stop)==stop && Value("ChamberK")==holdK && Value("Watts")==0,"hold batch "+stop);
        bool compressed=false,reacted=false;
        for(int n=0;n<300;n++){
            string phase=Tick("Ready");
            Check(Value("Watts")<=2000.001,"urea power cap");
            if(phase=="Compressing"){
                compressed=true;
                double volume=Value("Litres");
                Check(Tick("Product")=="Product" && Value("Litres")==volume,"retain piston");
            }
            if(phase=="Running"){
                double pressure=(double)batchType.GetProperty("Pressure",f).GetValue(batch);
                Check(compressed && Value("ChamberK")>=453.15 && Math.Abs(pressure-15)<1e-6 &&
                    Value("Watts")==240,"urea reaches both targets without catalyst");
                reacted=true;break;
            }
        }
        Check(reacted,"urea reaches reaction");
        var step=type.GetMethod("AdvanceUrea",f);
        object[] args={0d,.2d,true};
        for(int i=0;i<299;i++)Check(!(bool)step.Invoke(null,args),"urea early batch");
        args[2]=false;
        for(int i=0;i<10;i++)Check(!(bool)step.Invoke(null,args),"urea paused");
        args[2]=true;
        Check((bool)step.Invoke(null,args) && (double)args[0]==0,"urea once after 60 s");
        foreach(string key in new[]{"paused","liquid","litres","urea","ureaSeconds","ureaChamberK","ureaLitres"}){
            Check(type.GetField(key,f).GetCustomAttributesData().Any(a=>a.AttributeType.FullName=="KSerialization.Serialize"),
                "reactor persists "+key);
        }
        var panel=mod.GetType(ns+"ReactorScreen",true);
        Check(panel.BaseType.Name=="SideScreenContent","native reactor panel");
        var labels=mod.GetType(ns+"ReactorLabels",true);
        string Label(string name,params object[] args)=>(string)labels.GetMethod(name,f).Invoke(null,args);
        foreach(bool flip in new[]{false,true})foreach(bool liquid in new[]{false,true}){
            string tip=Label("OutputTip",liquid,flip);
            Check(tip.Contains(english?(flip?"left":"right"):(flip?"左侧":"右侧")) && !tip.Contains("{"),"reactor mirrored outlet");
        }
        foreach(string key in new[]{"ReactionState","CoolerState"}){
            var group=mod.GetType(ns+key,true);
            var messages=new HashSet<string>();
            foreach(object state in Enum.GetValues(group)){
                var message=key=="ReactionState"?Label("Production",state,false):Label("Cooling",state);
                Check(message.Length>0 && messages.Add(message) && english==!message.Any(c=>c>=0x4e00 && c<=0x9fff),
                    "localized reactor label "+state);
            }
        }
        Check(Label("Temperature",0d)=="—" && Label("Temperature",723.15)=="450 °C","reactor temperature display");
        Check(Label("Efficiency",.25)=="100%" && Label("Efficiency",.125)=="50%","reactor output rate");
        Console.WriteLine("PASS reactor controls: native screen, defaults, selection, persistence, status and mirrored outlets");
    }
    static void CheckReactorMotion(Assembly mod)
    {
        const BindingFlags f=BindingFlags.Instance|BindingFlags.NonPublic;
        var type=mod.GetType("Pudding.Slimes.Chemistry.ReactorGauges",true);
        var gauges=Activator.CreateInstance(type,true);
        var set=type.GetMethod("Set",f);
        var advance=type.GetMethod("Advance",f);
        void Apply(float load,float p,float t,float flow)=>set.Invoke(gauges,new object[]{load,p,t,flow});
        void Tick(float dt)=>advance.Invoke(gauges,new object[]{dt});
        int Ram()=>(int)type.GetProperty("RamFrame",f).GetValue(gauges);
        int Water()=>(int)type.GetProperty("FlowFrame",f).GetValue(gauges);
        int Read(string field)=>(int)type.GetField(field,f).GetValue(gauges);
        Apply(1,20,723.15f,5);Tick(.5f);
        Check(Ram()==15 && Water()==7 && Read("Pressure")==80 && Read("Heat")==255,"independent reactor drives");
        Apply(0,20,723.15f,10);Tick(.5f);
        Check(Ram()==15 && Water()==22 && Read("Pressure")==80 && Read("Heat")==255,"red signal retains hot pressure and passes coolant");
        Apply(0,15,508.15f,0);Tick(2f);
        Check(Ram()==15 && Water()==22 && Read("Pressure")==60 && Math.Abs(Read("Heat")-128)<=1,"residual heat and pressure");
        Apply(.5f,0,293.15f,0);Tick(1f);
        Check(Ram()==30 && Water()==22 && Read("Pressure")==0 && Read("Heat")==0,"resume half load with zero flow");
        Apply(1,50,900,10);Tick(.25f);
        Check(Ram()==1 && Water()==30 && Read("Pressure")==120 && Read("Heat")==255,"gauge limits and phase wrap");
        Apply(float.NaN,float.PositiveInfinity,float.NaN,-4);Tick(.5f);Tick(float.NaN);
        Check(Ram()==1 && Water()==30 && Read("Pressure")==0 && Read("Heat")==0,"invalid reactor readings");
        Console.WriteLine("PASS reactor motion: independent load, pressure, heat and coolant with stop and resume");
    }
    static void CheckPopAppearance(Assembly mod)
    {
        var lifeType=mod.GetType("Pudding.Slimes.SlimeLife",true);
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var transfer=lifeType.GetMethod("InheritCharge",hidden);
        var waitingLife=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(lifeType);
        var oldMeal=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(transfer.GetParameters()[1].ParameterType);
        transfer.Invoke(waitingLife,new object[]{37.5f,oldMeal});
        Check(Convert.ToDouble(lifeType.GetField("lastAge",hidden).GetValue(waitingLife))==37.5 &&
            lifeType.GetField("age",hidden).GetValue(waitingLife)==null,"charged replacement before OnSpawn uses source age");
        Check(ReferenceEquals(lifeType.GetField("incomingChargeMeal",hidden).GetValue(waitingLife),oldMeal),"defer pending sand until target monitor spawns");
        var resize=mod.GetType("Pudding.Slimes.PopTurn",true).GetMethod("SetWorldSize",BindingFlags.Static|BindingFlags.NonPublic);
        var controller=resize.GetParameters()[0].ParameterType;
        var body=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(controller);
        var scale=controller.GetField("animScale");
        scale.SetValue(body,.005f);
        for(int pass=0;pass<2;pass++){
            resize.Invoke(null,new[]{body});
            Check(Math.Abs((float)scale.GetValue(body)-.00475f)<1e-8f,"Creeper world scale stays at 95% on reload");
        }
        Check(mod.GetType("Pudding.Slimes.DispenserDelivery")==null,"native sweeper-eligible dispenser fetch orders");
        var kind=mod.GetType("Pudding.Slimes.Species",true);
        var lookup=kind.GetMethod("Lookup");
        object Find(string id)=>lookup.Invoke(null,new object[]{id});
        var charged=Find("PuddingChargedPopSlime");
        var burstField=mod.GetType("Pudding.Slimes.SlimeLife",true).GetField("burstProgress",BindingFlags.Instance|BindingFlags.NonPublic);
        var period=mod.GetType("Pudding.Slimes.BlastMath",true).GetMethod("Period",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(float h in new[]{5f,10f,12f,20f})
            Check((double)period.Invoke(null,new object[]{h})==(h==5?204:h==10?132:120),"Creeper burst interval "+h);
        var pulseType=mod.GetType("Pudding.Slimes.BlastPulse",true);
        var originType=mod.GetType("Pudding.Slimes.BlastOrigin",true);
        foreach(string origin in new[]{"Pop","ChargedPop","Tnt"}){
            var p=Activator.CreateInstance(pulseType,BindingFlags.Instance|BindingFlags.NonPublic,null,
                new object[]{1L,0,0,0,Enum.Parse(originType,origin),10d},null);
            Check((double)pulseType.GetProperty("BaseKJ",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(p)==
                (origin=="Pop"?100:origin=="ChargedPop"?300:60),"burst kJ "+origin);
        }
        Check(burstField.FieldType==typeof(double) && burstField.GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),
            "burst progress persisted across save and reload");
        var configure=mod.GetType("Pudding.Slimes.Variants",true).GetMethod("Configure");
        foreach(var form in new[]{Find("PuddingPopSlime"),charged})
        foreach(bool baby in new[]{false,true}){
            var rows=(System.Collections.IList)Activator.CreateInstance(configure.GetParameters()[3].ParameterType);
            configure.Invoke(null,new object[]{null,form,baby,rows});
            var feeds=new HashSet<string>{"PuddingTNT"};
            if(form!=charged)feeds.Add("PuddingGunpowder");
            Check(rows.Count==feeds.Count,"Creeper diet size");
            foreach(string food in new[]{"PrickleFruit","PuddingBubbleberry","Sulfur","RefinedCarbon","PuddingPotash","PuddingGunpowder","PuddingTNT"}){
                Check((bool)kind.GetMethod("Eats").Invoke(form,new object[]{food})==feeds.Contains(food),"Creeper food "+food);
                Check((bool)kind.GetMethod("Prefers").Invoke(form,new object[]{food})==(food=="PuddingTNT"),"Creeper preference "+food);
            }
            foreach(var row in rows){
                var info=row.GetType();
                var tag=((System.Collections.IEnumerable)info.GetProperty("consumedTags").GetValue(row)).Cast<object>().Single().ToString();
                Check(feeds.Remove(tag) && (float)info.GetProperty("caloriesPerKg").GetValue(row)==50000f,"Creeper energy "+tag);
                var kcal=(float)kind.GetMethod("DailyKcal").Invoke(form,new object[]{baby});
                var mass=(float)info.GetMethod("ConvertCaloriesToConsumptionMass").Invoke(row,new object[]{kcal*1000f});
                Check(mass==(baby?1f:10f) && info.GetProperty("producedElement").GetValue(row).ToString()=="Sand" &&
                    (float)info.GetMethod("ConvertConsumptionMassToProducedMass").Invoke(row,new object[]{mass})==mass,"Creeper sand yield");
            }
        }
        Check(charged!=null && charged==Find("PuddingChargedPopSlimeBaby") && charged!=Find("PuddingPopSlime"),"distinct charged creature");
        Check((string)kind.GetProperty("Anim").GetValue(charged)=="pudding_pop_charged_slime","charged creature bank");
        Check((string)kind.GetProperty("Egg").GetValue(charged)=="PuddingPopSlimeCrystal" && Find("PuddingPopSlimeCrystal")==Find("PuddingPopSlime"),"offspring uncharged");
    }
    static void CheckSeaHeat(Assembly mod)
    {
        const BindingFlags f=BindingFlags.Static|BindingFlags.NonPublic;
        var heat=mod.GetType("Pudding.Slimes.Chemistry.SeaHeat",true);
        var split=heat.GetMethod("Split",f);
        var sulfur=heat.GetMethod("SulfurMass",f);
        foreach(float kg in new[]{0f,-1f,float.NaN,float.PositiveInfinity,.001f,.12f,1f,3.5f,9.99f,10f,100f,1150f})
        foreach(float t in new[]{float.NaN,float.PositiveInfinity,368.15f,385.14f,385.15f,385.16f,388f})
        foreach(int count in new[]{0,1,101,int.MaxValue}){
            var args=new object[]{kg,t,count,null,null};
            bool ok=(bool)split.Invoke(null,args);
            Check(ok==(kg>0 && kg<float.PositiveInfinity && t>=385.15f && t<float.PositiveInfinity),
                "sea threshold at 112 C, finite positive packets only");
            float solids=(float)args[3];int germs=(int)args[4];
            if(!ok){Check(solids==0 && germs==0,"no byproduct on rejection");continue;}
            float s=(float)sulfur.Invoke(null,new object[]{solids}),m=solids-s,water=kg-solids;
            double err=kg*1e-6;
            Check(Math.Abs(water-.85*kg)<err && Math.Abs(s-.10*kg)<err &&
                Math.Abs(m-.05*kg)<err && Math.Abs(water+s+m-kg)<err,"sea thermal split 85/10/5");
            Check(germs==(int)((long)count*15/100) && count-germs>=0,"preserve germs without overflow");
        }
        var fmt=mod.GetType("Pudding.Slimes.SludgeDescription",true).GetMethod("Format",f);
        foreach(var key in new[]{"Type","资源种类"}){
            string form=key+" {0}\nT {1}\nH {2}";
            string body=key+" Organic\nT 9726.9\nH 2\nOrganic";
            Check((string)fmt.Invoke(null,new object[]{body,form,"Organic","Compostable","9726.9"})==
                key+" Compostable\nH 2\nOrganic","compostable resource line, no placeholder melting point");
        }
        Console.WriteLine("PASS seawater 112 C, split 85/10/5, compostable sludge without dehydration");
    }
    static void CheckReversiblePhases(Assembly mod,Type entry,Func<string,object> get)
    {
        object Field(object row,string name)=>entry.GetProperty(name).GetValue(row);
        double Number(object row,string name)=>Convert.ToDouble(Field(row,name));
        void Verify(string id,int cold,int hot,double cp,double conductivity,string tileId,string solidId,double solids)
        {
            string frozen="PuddingFrozen"+id.Substring(7);
            object fluid=get(id),solid=get(frozen);
            Check(Field(fluid,"state").ToString()=="Liquid" && Field(solid,"state").ToString()=="Solid" &&
                ((string[])Field(solid,"tags")).SequenceEqual(new[]{"Slippery"}),id+" unique frozen form, no liquid tags");
            Check(Math.Abs(Number(fluid,"lowTemp")-(cold+273.15))<.001 &&
                Number(solid,"highTemp")==Number(fluid,"lowTemp") && Number(solid,"defaultTemperature")<Number(solid,"highTemp") &&
                (string)Field(fluid,"lowTempTransitionTarget")==frozen &&
                (string)Field(solid,"highTempTransitionTarget")==id && Field(solid,"lowTempTransitionTarget")==null,
                id+" reversible freeze and thaw");
            Check(Field(fluid,"lowTempTransitionOreId")==null && Number(fluid,"lowTempTransitionOreMassConversion")==0 &&
                Field(solid,"highTempTransitionOreId")==null && Number(solid,"highTempTransitionOreMassConversion")==0,
                id+" no byproduct on cold branch");
            Check(Math.Abs(Number(fluid,"specificHeatCapacity")-cp)<.0001 &&
                Math.Abs(Number(fluid,"thermalConductivity")-conductivity)<.0001 &&
                Number(fluid,"specificHeatCapacity")==Number(solid,"specificHeatCapacity") &&
                Number(fluid,"lowTemp")<303.15 && Number(fluid,"highTemp")>303.15,
                id+" unchanged thermal data and liquid recovery at 30 C");
            Check(Math.Abs(Number(fluid,"highTemp")-(hot+273.15))<.001 &&
                (string)Field(fluid,"highTempTransitionTarget")=="CarbonDioxide" &&
                (string)Field(fluid,"highTempTransitionOreId")==solidId,id+" thermal decomposition targets");
            double fraction=Number(fluid,"highTempTransitionOreMassConversion");
            foreach(double kg in new[]{.1,1,2,10,25,45,100,1120}){
                double residue=kg*fraction,gas=kg-residue;
                Check(Math.Abs(residue-solids*kg)<1e-6*kg && Math.Abs(gas-(1-solids)*kg)<1e-6*kg &&
                    Math.Abs(gas+residue-kg)<1e-9,id+" heat mass split "+kg);
            }
            const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
            var hash=mod.GetType("Pudding.Slimes.Chemistry.WetIds",true).GetMethod("HashOf",flags).Invoke(null,new object[]{frozen});
            var tile=mod.GetType("Pudding.Slimes.Chemistry.ValeMatter",true).GetMethod("FrozenTile",flags);
            Check((string)tile.Invoke(null,new[]{hash})==tileId+".png",id+" frozen tile art");
        }
        Verify("PuddingPlantOil",-20,170,2.05,.16,"PuddingFrozenDirtyGel","Carbon",.20);
        Verify("PuddingRoyalSolvent",-40,230,2.72,.27,"PuddingFrozenWineLemon","Carbon",.20);
        Console.WriteLine("PASS solvent freeze/thaw, 30 C recovery, 80% carbon dioxide and 20% coal");
        const string sludge="PuddingIndustrialSludge";
        Verify("PuddingSlimeEssence1",-12,350,3.15,.34,"PuddingFrozenConcentratedNutrient",sludge,.10);
        Verify("PuddingSlimeEssence2",-18,450,2.92,.31,"PuddingFrozenWineBlend",sludge,.10);
        Verify("PuddingSlimeEssence3",-24,550,2.68,.28,"PuddingFrozenWineLemonReserve",sludge,.10);
        Console.WriteLine("PASS reversible slurry tiers and irreversible 90/10 overheating at 350/450/550 C");
        var blend=get("PuddingPlantBlend");
        foreach(var way in new[]{"lowTemp","highTemp"}){
            bool cold=way=="lowTemp";
            Check((string)Field(blend,way+"TransitionTarget")== (cold?"Ice":"Steam") &&
                Math.Abs(Number(blend,way)-(cold?268.15:378.15))<.001 &&
                (string)Field(blend,way+"TransitionOreId")==sludge,"plant blend split "+way);
            double part=Number(blend,way+"TransitionOreMassConversion");
            foreach(double kg in new[]{.1,1,2,10,25,45,100,1040})
                Check(Math.Abs(kg*part-.40*kg)<1e-6*kg && Math.Abs(kg*(1-part)-.60*kg)<1e-6*kg,
                    "plant blend retains water fraction, no oil "+way+" "+kg);
        }
        Console.WriteLine("PASS plant blend 60% ice/steam and 40% industrial sludge, -5/105 C");
    }
    static void CheckExtractPhases(Type entry,Func<string,object> get)
    {
        object Read(object row,string key)=>entry.GetProperty(key).GetValue(row);
        double Number(object row,string key)=>Convert.ToDouble(Read(row,key));
        string[] wasteIds={"PuddingEthanolExtractWaste","PuddingPlantOilExtractWaste","PuddingRoyalExtractWaste"};
        int[] cold={-90,-18,-36},hot={84,160,215};
        var seen=new HashSet<string>();
        for(int solvent=0;solvent<3;solvent++){
            string wasteId=wasteIds[solvent];
            var waste=get(wasteId);
            var tags=(string[])Read(waste,"tags");
            Check(Read(waste,"state").ToString()=="Solid" && !tags.Contains("PuddingExtractionSolvent") &&
                !tags.Contains("HideFromCodex") && !tags.Contains("PuddingCellarWine"),wasteId+" solid with no usable solvent tag");
            Check(Read(waste,"lowTempTransitionTarget")==null && Read(waste,"highTempTransitionOreId")==null &&
                Number(waste,"highTempTransitionOreMassConversion")==0,wasteId+" does not restore its tier or solvent");
            Check((string)Read(waste,"highTempTransitionTarget")=="PuddingRaffinate" &&
                Math.Abs(Number(waste,"highTemp")-261.15)<.001 && Number(waste,"defaultTemperature")<Number(waste,"highTemp"),
                wasteId+" thaws to pure waste at -12 C");
            for(int t=1;t<=3;t++){
                string id="PuddingRichExtract"+t+"S"+solvent;
                var row=get(id);
                string frozen=(string)Read(row,"lowTempTransitionTarget");
                seen.Add(frozen);
                Check(frozen==wasteId && Read(row,"lowTempTransitionOreId")==null &&
                    Number(row,"lowTempTransitionOreMassConversion")==0,id+" all frozen mass goes to one waste");
                Check(Math.Abs(Number(row,"lowTemp")-273.15-cold[solvent])<.001 &&
                    Math.Abs(Number(row,"highTemp")-273.15-hot[solvent])<.001 &&
                    Number(row,"lowTemp")<303.15 && Number(row,"highTemp")>303.15,id+" thresholds, liquid at extractor outlet");
                Check((string)Read(row,"highTempTransitionTarget")=="CarbonDioxide" &&
                    (string)Read(row,"highTempTransitionOreId")=="PuddingIndustrialSludge",id+" no usable hot product");
                double share=Number(row,"highTempTransitionOreMassConversion");
                foreach(var kg in new[]{.05,1,10,45,100,250}){
                    double sludge=kg*share,gas=kg-sludge;
                    Check(Math.Abs(sludge-.10*kg)<kg*1e-6 && Math.Abs(gas-.90*kg)<kg*1e-6 &&
                        Math.Abs(gas+sludge-kg)<1e-8,id+" thermal loss and total mass "+kg);
                }
            }
        }
        Check(seen.SetEquals(wasteIds),"nine extracts share exactly three spent solids");
        var spent=get("PuddingRaffinate");
        foreach(var temp in new[]{"lowTemp","highTemp"}){
            bool coldRoute=temp=="lowTemp";
            Check(Math.Abs(Number(spent,temp)-(coldRoute?261.15:383.15))<.001 &&
                (string)Read(spent,temp+"TransitionTarget")== (coldRoute?"Ice":"Steam") &&
                (string)Read(spent,temp+"TransitionOreId")=="PuddingIndustrialSludge","raffinate temperature and products "+temp);
            double sludge=Number(spent,temp+"TransitionOreMassConversion");
            foreach(var kg in new[]{.05,1,10,45,100,250})
                Check(Math.Abs(kg*sludge-kg*.10)<kg*1e-6 && Math.Abs(kg*(1-sludge)-kg*.90)<kg*1e-6,"raffinate 90/10 "+temp);
        }
        Check(wasteIds.All(k=>Number(get(k),"highTemp")==Number(spent,"lowTemp")),"one shared melt point");
        foreach(var key in new[]{"specificHeatCapacity","thermalConductivity","defaultMass","molarMass"})
            Check(wasteIds.All(k=>Number(get(k),key)==Number(spent,key)),"raffinate properties on thaw "+key);
        Console.WriteLine("PASS all spent solids melt to raffinate, 90% ice/steam and 10% sludge at -12/110 C");
        Console.WriteLine("PASS nine extracts, three distinct tierless wastes, 90% carbon dioxide and 10% industrial sludge");
    }
    static void CheckSolventArt(Assembly mod, Type entry, System.Collections.IList liquids)
    {
        const string solvent="PuddingExtractionSolvent";
        var id=entry.GetProperty("elementId");
        var tags=entry.GetProperty("tags");
        var tagged=new List<string>();
        foreach(object row in liquids)
        {
            string key=(string)id.GetValue(row);
            var labels=(string[])tags.GetValue(row)??Array.Empty<string>();
            if(labels.Contains(solvent))tagged.AddRange(labels.Where(x=>x==solvent).Select(x=>key));
            if(key=="Water")Check(labels.Contains("Water"),"water keeps native tag");
            if(key=="Ethanol")Check(labels.Contains("CombustibleLiquid"),"ethanol remains combustible");
            if(key=="Petroleum")Check(labels.SequenceEqual(new[]{"CombustibleLiquid","PlastifiableLiquid"}),"petroleum unaffected");
        }
        Check(tagged.Count==4 && new HashSet<string>(tagged).SetEquals(new[]{"Water","Ethanol","PuddingPlantOil","PuddingRoyalSolvent"}),
            "four chemical solvents exactly once after repeated registration");
        const BindingFlags fields=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
        var all=(Array)mod.GetType("Pudding.Slimes.Chemistry.ValeMatter",true).GetField("All",fields).GetValue(null);
        string Read(object m,string name)=>(string)m.GetType().GetField(name,fields).GetValue(m);
        var fluids=liquids.Cast<object>().Where(row=>((string)id.GetValue(row)).StartsWith("Pudding",StringComparison.Ordinal))
            .ToDictionary(row=>(string)id.GetValue(row));
        double Value(string key,string prop)=>Convert.ToDouble(entry.GetProperty(prop).GetValue(fluids[key]));
        double Cp(string key)=>Value(key,"specificHeatCapacity");
        var custom=all.Cast<object>().Select(m=>Read(m,"Id")).Where(key=>key!="PuddingGelSoil" && key!="PuddingIndustrialSludge").ToArray();
        Check(custom.Length==40 && custom.Count(x=>!x.StartsWith("PuddingWine",StringComparison.Ordinal))==30 && fluids.Count==custom.Length,"all physical chemistry liquids registered once");
        void CheckJuice(string key,int freezeC,int boilC,int sugarKg){
            var row=fluids[key];
            Check(entry.GetProperty("state").GetValue(row).ToString()=="Liquid" &&
                  ((string[])entry.GetProperty("tags").GetValue(row)).Length==0,"juice liquid without solvent/sugar/wine tags "+key);
            foreach(string side in new[]{"low","high"}){
                string field=side+"Temp";
                string label=key+" "+side;
                Check(Math.Abs(Value(key,field)-(273.15+(side=="low"?freezeC:boilC)))<.001,"juice threshold "+label);
                Check((string)entry.GetProperty(field+"TransitionTarget").GetValue(row)==(side=="low"?"Ice":"Steam") &&
                    (string)entry.GetProperty(field+"TransitionOreId").GetValue(row)=="Sucrose","native products "+label);
                double fraction=Value(key,field+"TransitionOreMassConversion");
                Check(Math.Abs(fraction*100-sugarKg)<1e-5,"sucrose per 100 kg "+label);
                foreach(double kg in new[]{.25,1.6,2,4,10,100,1150}){
                    double sweet=kg*fraction,water=kg-sweet;
                    Check(Math.Abs(water-kg*(100-sugarKg)/100)<kg*1e-6 && Math.Abs(sweet+water-kg)<1e-9,
                        "juice mass balance "+label+" "+kg);
                }
            }
        }
        CheckJuice("PuddingBubbleberryPulp",-4,102,8);
        CheckJuice("PuddingLemonPulp",-3,101,2);
        CheckJuice("PuddingCoconutJuice",-2,101,3);
        CheckJuice("PuddingWort",-5,103,6);
        Console.WriteLine("PASS four juices: ice or steam plus 8/2/3/6% sucrose, no juice recovery");
        Check(Math.Abs(Cp("PuddingSulfurSeawater")-3.65)<.001 &&
            Value("PuddingSulfurSeawater","defaultMass")==1150 &&
            (string)entry.GetProperty("lowTempTransitionTarget").GetValue(fluids["PuddingSulfurSeawater"])=="PuddingSulfurSeaIce" &&
            Math.Abs(Value("PuddingSulfurSeawater","lowTemp")-258.15)<.001 &&
            Math.Abs(Value("PuddingSulfurSeawater","highTemp")-385.15)<.001 &&
            (string)entry.GetProperty("highTempTransitionTarget").GetValue(fluids["PuddingSulfurSeawater"])=="DirtyWater" &&
            (string)entry.GetProperty("highTempTransitionOreId").GetValue(fluids["PuddingSulfurSeawater"])=="PuddingSeaHeatSolids" &&
            Math.Abs(Value("PuddingSulfurSeawater","highTempTransitionOreMassConversion")-.15)<1e-6,
            "sulfurous seawater freezes at -15 C and separates at 112 C");
        var settings=mod.GetType("Pudding.Slimes.Chemistry.WetChemSettings",true);
        Check((float)settings.GetProperty("SettleSeconds",fields).GetValue(null)==300f &&
            (float)settings.GetProperty("AcceleratedSeconds",fields).GetValue(null)==20f,"natural and flocculated settling times");
        var tank=mod.GetType("Pudding.Slimes.Chemistry.WetSeparation",true);
        var wear=mod.GetType("Pudding.Slimes.Chemistry.FilterWear",true);
        Check(tank.GetField("meshSlot",fields)!=null && tank.GetField("meshFetch",fields)!=null &&
            wear.GetField("spent",fields).CustomAttributes.Any(a=>a.AttributeType.Name=="Serialize" || a.AttributeType.Name=="SerializeAttribute") &&
            (int)wear.GetField("Batches",fields).GetRawConstantValue()==50 &&
            (int)wear.GetField("CapacityKg",fields).GetRawConstantValue()==5000 &&
            (string)mod.GetType("Pudding.Slimes.Chemistry.FiberFilter",true).GetField("Id",fields).GetRawConstantValue()=="PuddingFiberFilter",
            "one saved 5000 kg mesh per settling tank");
        foreach(var key in custom){
            Check(Cp(key)>0 && Cp(key)<4.17 && Value(key,"thermalConductivity")>0 &&
                Value(key,"molarMass")>0 && Value(key,"defaultMass")==Value(key,"maxMass") &&
                Value(key,"defaultMass")>0 && Value(key,"speed")>0 && Value(key,"minHorizontalFlow")>0 &&
                Value(key,"minVerticalFlow")>0 && Value(key,"lightAbsorptionFactor")>0 &&
                Math.Abs(Value(key,"defaultTemperature")-293.15)<.001,"custom fluid properties "+key);
        }
        foreach(bool alcohol in new[]{false,true}){
            string key=alcohol?"PuddingEthanolNutrient":"PuddingBasicNutrient";
            Check(Math.Abs(Value(key,"highTemp")-(alcohol?357.15:378.15))<.001 &&
                (string)entry.GetProperty("highTempTransitionTarget").GetValue(fluids[key])==(alcohol?"EthanolGas":"Steam") &&
                (string)entry.GetProperty("highTempTransitionOreId").GetValue(fluids[key])=="PuddingConcentratedNutrient" &&
                Math.Abs(Value(key,"highTempTransitionOreMassConversion")-.05)<.00001,"nutrient direct evaporation "+key);
        }
        var icons=all.Cast<object>().Where(m=>Read(m,"Id").StartsWith("PuddingRichExtract",StringComparison.Ordinal))
            .ToDictionary(m=>Read(m,"Id"),m=>Read(m,"Bank")+"/"+Read(m,"IconSymbol"));
        var visible=new HashSet<string>();
        foreach(var row in liquids){
            string key=(string)id.GetValue(row);
            if(!icons.ContainsKey(key))continue;
            var labels=(string[])tags.GetValue(row)??Array.Empty<string>();
            Check(labels.Contains("HideFromSpawnTool")==labels.Contains("HideFromCodex"),"matching visibility "+key);
            if(!labels.Contains("HideFromCodex"))visible.Add(key);
        }
        Check(visible.SetEquals(Enumerable.Range(1,3).Select(t=>"PuddingRichExtract"+t+"S0")),
            "one visible extract for each of three core tiers");
        var recipe=mod.GetType("Pudding.Slimes.Chemistry.ExtractOrder",true);
        var guard=mod.GetType("Pudding.Slimes.Chemistry.ExtractBottle",true).GetMethod("CanCombine",fields);
        var variants=((System.Collections.IEnumerable)recipe.GetMethod("AllOrders",fields).Invoke(null,null)).Cast<object>()
            .Select(o=>new{
                Id=(string)recipe.GetProperty("Id",fields).GetValue(o),
                Hash=recipe.GetProperty("RichId",fields).GetValue(o),
                Tier=(int)recipe.GetField("Tier",fields).GetValue(o),
                Solvent=(int)recipe.GetField("Solvent",fields).GetValue(o),
                Active=(double)recipe.GetProperty("EssenceKg",fields).GetValue(o),
                Mass=(float)recipe.GetProperty("Charge",fields).GetValue(o)
            }).ToArray();
        Check(variants.Length==81 && variants.All(v=>icons.ContainsKey(v.Id)),"all recipes registered");
        foreach(var v in variants){
            Check(Math.Abs(v.Mass*.10-v.Active)<.00001,"10% concentration "+v.Id);
            double kg=v.Mass-v.Active;
            double agent=v.Solvent==0?2.46:Cp(v.Solvent==1?"PuddingPlantOil":"PuddingRoyalSolvent");
            double outCapacity=v.Active*Cp("PuddingSlimeEssence"+v.Tier)+kg*.5*(agent+Cp("PuddingRaffinate"));
            Check(Math.Abs(Cp(v.Id)*(kg+v.Active)-outCapacity)<.0001,"heat capacity at solvent recovery "+v.Id);
        }
        Console.WriteLine("PASS 25 liquid profiles, 81 recovery heat balances, water and ethanol evaporation");
        int pairs=0;
        foreach(var first in variants)foreach(var second in variants){
            bool compatible=first.Tier==second.Tier && first.Solvent==second.Solvent;
            if((first.Id==second.Id)!=compatible ||
                (bool)guard.Invoke(null,new[]{first.Hash,second.Hash})!=compatible)
                throw new Exception("mismatching inventory identities "+first.Id+" "+second.Id);
            pairs++;
        }
        var vanilla=Enum.Parse(variants[0].Hash.GetType(),"Water");
        var oil=Enum.Parse(variants[0].Hash.GetType(),"Petroleum");
        Check((bool)guard.Invoke(null,new[]{vanilla,oil}) &&
            !(bool)guard.Invoke(null,new[]{vanilla,variants[0].Hash}),"defer vanilla stacking to game");
        Console.WriteLine("PASS 3 public tiers, "+pairs+" extract stack decisions across catalysts");
        Check(icons.Count==9 && icons.Values.Distinct().Count()==9,"nine physical extracts");
        for(int t=1;t<=3;t++)for(int s=0;s<3;s++)
            Check(icons["PuddingRichExtract"+t+"S"+s]=="pudding_extract_"+t+"_s"+s+"_kanim/ui","tier and solvent");
        Console.WriteLine("PASS 4 chemical solvent tags and 9 extract identities");
    }
    static void CheckLemonCard(Assembly game,Assembly mod)
    {
        var c=game.GetType("CodexEntryGenerator_Elements",true);
        var map=c.GetNestedType("CodexElementMap");
        var entry=c.GetNestedType("ConversionEntry");
        var usage=game.GetType("ElementUsage",true);
        var tag=usage.GetField("tag").FieldType;
        object TagOf(string s)=>Activator.CreateInstance(tag,new object[]{s});
        var output=TagOf("PuddingLemon");
        var trunk=TagOf("PuddingLemonTree");
        var water=TagOf("Water");
        var dirt=TagOf("Dirt");
        var used=Activator.CreateInstance(map);
        var made=Activator.CreateInstance(map);
        var one=Activator.CreateInstance(entry);
        var whole=Activator.CreateInstance(entry);
        var other=Activator.CreateInstance(entry);
        var fn=Delegate.CreateDelegate(usage.GetField("customFormating").FieldType,
            typeof(ApiTests).GetMethod("BranchRange",BindingFlags.Static|BindingFlags.NonPublic).MakeGenericMethod(tag));
        object Set(object e)=>entry.GetField("outSet").GetValue(e);
        foreach(var e in new[]{one,whole}){
            var u=Activator.CreateInstance(usage,new object[]{output,1f/3000,true,e==whole?fn:null});
            Set(e).GetType().GetMethod("Add").Invoke(Set(e),new[]{u});
            map.GetMethod("Add").Invoke(used,new[]{trunk,e});
            map.GetMethod("Add").Invoke(made,new[]{output,e});
        }
        foreach(var input in new[]{water,dirt})map.GetMethod("Add").Invoke(used,new[]{input,one});
        map.GetMethod("Add").Invoke(made,new[]{output,other});
        var merge=mod.GetType("Pudding.Slimes.LemonCodex",true).GetMethod("Merge",BindingFlags.NonPublic|BindingFlags.Static);
        for(int i=0;i<2;i++)merge.Invoke(null,new[]{used,made,null});
        System.Collections.IList Rows(object ctx,object key)=>(System.Collections.IList)((System.Collections.IDictionary)map.GetField("map").GetValue(ctx))[key];
        Check(Rows(used,trunk).Count==1 && Rows(made,output).Count==2 && Rows(made,output).Contains(other),"one lemon card, other sources intact");
        Check(new[]{trunk,water,dirt}.All(k=>Rows(used,k)[0]==one) && Rows(made,output).Contains(one) &&
              Set(one)==Set(whole),"lemon, water, soil and trunk share canopy range");
    }
    static void CheckLiquidOutletColours(Assembly game,Assembly mod)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static;
        var icons=mod.GetType("Pudding.Slimes.Chemistry.LiquidOutletIcons",true);
        var tint=icons.GetMethod("Tint",flags);
        var colour=tint.ReturnType;
        var visualizer=game.GetType("EntityCellVisualizer",true);
        var prefix=icons.GetMethod("Prefix",flags).GetParameters();
        var offset=prefix[2].ParameterType;
        Check(offset.Name=="CellOffset" && colour.FullName=="UnityEngine.Color","native offset and colour");
        var args=new[]{visualizer.GetNestedType("Ports"),offset,
            colour,colour,typeof(float),typeof(bool)};
        Check(visualizer.GetMethod("AddPort",args)!=null,"native connected/disconnected port registration");
        Check(prefix.Select(p=>p.ParameterType).SequenceEqual(new[]{visualizer,args[0],args[1],
            colour.MakeByRefType(),colour.MakeByRefType()}),"outlet prefix signature");
        int[] palette={0,0x58DC80,0x54C5FF,0xC995FF};
        for(int number=1;number<=3;number++)
        {
            var bright=tint.Invoke(null,new object[]{number,true});
            var dim=tint.Invoke(null,new object[]{number,false});
            int actual=0;
            foreach(string channel in new[]{"r","g","b"})
            {
                var field=colour.GetField(channel);
                float v=(float)field.GetValue(bright);
                Check(v>0 && v<=1 && Math.Abs((float)field.GetValue(dim)-0.82f*v)<0.0001f,"unconnected tint "+number);
                actual=(actual<<8)+(int)Math.Round(v*255);
            }
            Check(palette[number]==actual && (float)colour.GetField("a").GetValue(bright)==1f &&
                (float)colour.GetField("a").GetValue(dim)==1f,"visible outlet "+number);
        }
        Check((int)icons.GetMethod("Palette",flags).Invoke(null,new object[]{0})==0 &&
            (int)icons.GetMethod("Palette",flags).Invoke(null,new object[]{4})==0,"unknown outlet keeps native tint");
        Console.WriteLine("PASS liquid outlets: 1 green, 2 blue, 3 purple, both connection states");
    }
    static void CheckMetalElectrobank(Assembly game,Assembly mod)
    {
        const BindingFlags f=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
        var tag=game.GetType("GameTags",true).GetField("IndustrialIngredient",f).FieldType;
        var prefix=mod.GetType("Pudding.Slimes.MetalElectrobankOres",true).GetMethod("Prefix",f);
        Array Options(params string[] ids) {
            var values=Array.CreateInstance(tag,ids.Length);
            for(int i=0;i<ids.Length;i++)values.SetValue(Activator.CreateInstance(tag,new object[]{ids[i]}),i);
            return values;
        }
        Array Apply(Array input) {
            var args=new object[]{input};
            prefix.Invoke(null,args);
            return (Array)args[0];
        }
        const string tin="PuddingTinOre",titanium="PuddingTitaniumOre";
        var original=Options("Cuprite","IronOre","ThirdPartyOre");
        var expanded=Apply(original);
        Check(expanded.Cast<object>().SequenceEqual(Options("Cuprite","IronOre","ThirdPartyOre",tin,titanium).Cast<object>()),
            "only raw tin and titanium appended to native metal power bank choices");
        Check(original.Length==3 && ReferenceEquals(expanded,Apply(expanded)),"stable metal power bank order and no duplicate choices");
        foreach(string existing in new[]{tin,titanium}){
            var ores=Apply(Options("Cuprite",existing)).Cast<object>().Select(t=>t.ToString()).ToArray();
            Check(ores.Length==3 && ores[1]==existing && ores.Contains(tin) && ores.Contains(titanium),"preserve existing ore "+existing);
        }
        Check(Apply(null)==null && Apply(Options()).Length==0,"preserve disabled ingredient lists");
    }
    static void CheckDishPriority(Assembly game,Assembly mod)
    {
        // Inspect the spawn callback, since ComplexFabricator.OnPrefabInit resets the job to Fabricate.
        var ranch=game.GetType("Database.ChoreTypes",true).GetField("Ranch");
        var job=game.GetType("ComplexFabricator",true).GetField("choreType");
        foreach(string name in new[]{"DishBasicConfig","DishAdvancedConfig"}){
            var configure=mod.GetType("Pudding.Slimes."+name,true).GetMethod("DoPostConfigureComplete");
            var body=configure.GetMethodBody().GetILAsByteArray();
            bool assigned=false;
            for(int i=0;i+5<body.Length;i++){
                if(body[i]!=0xfe || body[i+1]!=0x06)continue; // ldftn
                var callback=configure.Module.ResolveMethod(BitConverter.ToInt32(body,i+2));
                var il=callback.GetMethodBody().GetILAsByteArray();
                for(int j=0;j+9<il.Length;j++)
                    if(il[j]==0x7b && il[j+5]==0x7d && // ldfld Ranch, stfld choreType
                       callback.Module.ResolveField(BitConverter.ToInt32(il,j+1))==ranch &&
                       callback.Module.ResolveField(BitConverter.ToInt32(il,j+6))==job)assigned=true;
            }
            Check(assigned,name+" must assign Ranch to the fabrication chore at spawn");
        }
    }
    static void CheckCellarWood(Assembly game,Assembly mod)
    {
        const string ns="Pudding.Slimes.Chemistry.";
        string wood=game.GetType("GameTags",true).GetField("BuildingWood").GetValue(null).ToString();
        Check(wood=="BuildingWood" && wood==(string)game.GetType("TUNING.MATERIALS",true).GetField("WOOD").GetRawConstantValue(),"native building wood category");
        // Inspect the arguments at the real call sites without starting Unity.
        var def=mod.GetType(ns+"CellarBuildings",true).GetMethod("Def",BindingFlags.NonPublic|BindingFlags.Static);
        byte[] il=def.GetMethodBody().GetILAsByteArray();
        var slots=new List<string>();
        for(int i=0;i+4<il.Length;i++)
            if(il[i]==0x72 && il[i+4]==0x70)slots.Add(def.Module.ResolveString(BitConverter.ToInt32(il,i+1)));
        Check(slots.Contains(wood) && !slots.Contains("WoodLog") && slots.IndexOf("RefinedMetal")==slots.IndexOf(wood)+1,
            "cellar slots must use native BuildingWood then RefinedMetal, found "+string.Join(",",slots));
        void Verify(string config,float woodKg,float metalKg)
        {
            byte[] body=mod.GetType(ns+config,true).GetMethod("CreateBuildingDef").GetMethodBody().GetILAsByteArray();
            var args=new byte[]{0x22}.Concat(BitConverter.GetBytes(woodKg)).Concat(new byte[]{0x22})
                .Concat(BitConverter.GetBytes(metalKg)).Concat(new byte[]{0x28}).Concat(BitConverter.GetBytes(def.MetadataToken)).ToArray();
            Check(Enumerable.Range(0,body.Length).Any(i=>body.Skip(i).Take(args.Length).SequenceEqual(args)),
                config+" passes unchanged wood and metal masses to CellarBuildings.Def");
        }
        Verify("KegConfig",150,50);
        Verify("CaskConfig",100,25);
        Verify("TavernConfig",50,25);
    }
    static void CheckDoorModels(Assembly game,Assembly mod)
    {
        const BindingFlags f=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
        var screen=game.GetType("AccessControlSideScreen",true);
        Check(screen.GetMethod("ConfigureRow",f,null,new[]{typeof(object)},null)!=null &&
            screen.GetField("doorTarget",f)?.FieldType==game.GetType("Door",true) &&
            screen.GetField("robotRows",f)!=null,"native robot row binding");
        var reg=game.GetType("GridRestrictionSerializer",true);
        var models=mod.GetType("Pudding.Slimes.BionicDoorModels",true);
        var tag=reg.GetField("robotTypeTags",f).FieldType.GetElementType();
        var map=reg.GetField("tagToId",f);
        var ids=(System.Collections.IList)Activator.CreateInstance(map.FieldType);
        var registry=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(reg);
        map.SetValue(registry,ids);
        var robot=game.GetType("GameTags",true).GetField("Robot",f).GetValue(null);
        ids.Add(Activator.CreateInstance(map.FieldType.GetGenericArguments()[0],robot,-3));
        var args=new object[]{registry,ids,Array.CreateInstance(tag,0)};
        for(int pass=0;pass<2;pass++)models.GetMethod("Postfix",f).Invoke(null,args);
        var tags=(Array)args[2];
        Check(ids.Count==5 && tags.Length==4 && (int)models.GetProperty("RobotId",f).GetValue(null)==-3,
            "four distinct door rows and stock default after repeated registration");
        var access=game.GetType("AccessControl",true);
        var target=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(access);
        var saved=access.GetField("savedPermissionsById",f);
        var defaults=access.GetField("defaultPermissionByTag",f);
        var permissions=(System.Collections.IList)Activator.CreateInstance(saved.FieldType);
        saved.SetValue(target,permissions);
        var fallback=(System.Collections.IList)Activator.CreateInstance(defaults.FieldType);
        defaults.SetValue(target,fallback);
        var permission=access.GetNestedType("Permission");
        fallback.Add(Activator.CreateInstance(defaults.FieldType.GetGenericArguments()[0],robot,Enum.Parse(permission,"Neither")));
        var lookup=access.GetMethod("GetSetPermission",f,null,new[]{typeof(int),tag},null);
        var expected=new[]{"GoLeft","GoRight","Neither","GoRight"};
        for(int i=0;i<4;i++){
            int key=(int)reg.GetMethod("GetTagId",f).Invoke(registry,new[]{tags.GetValue(i)});
            Check(key==-0x50554401-i && key==(int)models.GetMethod("Id",f).Invoke(null,new object[]{i+1}),"stable door ID "+i);
            if(i!=2)permissions.Add(Activator.CreateInstance(saved.FieldType.GetGenericArguments()[0],key,Enum.Parse(permission,expected[i])));
        }
        for(int i=0;i<4;i++)
            Check(lookup.Invoke(target,new object[]{-0x50554401-i,robot}).ToString()==expected[i],"per-tier saved permission "+i);
    }
    // Bind T to the real TemplateContainer without loading the Unity player.
    static void CheckDebugTemplates<T>(Assembly game,Assembly mod,string directory,bool english) where T:class
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
        var menu=mod.GetType("Pudding.Slimes.SlimeDebugMenu",true);
        var catalog=mod.GetType("Pudding.Slimes.SlimeDebugTemplates",true);
        var root=(string)catalog.GetField("Root",flags).GetRawConstantValue();
        bool Owns(string path)=>(bool)menu.GetMethod("Owns",flags).Invoke(null,new object[]{path});
        foreach(string path in new[]{"NONE","","poi","expansion1::","dlc4::/geysers",root+"_extra"})
            Check(!Owns(path),"debug browser preserves "+path);
        var screen=game.GetType("PasteBaseTemplateScreen",true);
        Check(screen.GetField("NO_DIRECTORY",flags).IsStatic && Owns(root),"native debug root");
        var reader=game.GetType("TemplateCache",true).GetMethod("LoadTemplateYaml",flags);
        var cache=new Dictionary<string,T>();
        T Load(string key)
        {
            if(!cache.TryGetValue(key,out var data)){
                string path=Path.Combine(directory,"templates",key+".yaml");
                Check(File.Exists(path),"packaged "+key);
                cache[key]=data=(T)reader.Invoke(null,new object[]{path});
                Check(data!=null,"debug YAML "+key);
            }
            return data;
        }
        object Value(object o,string key){
            var p=o.GetType().GetProperty(key,flags);
            return p!=null?p.GetValue(o):o.GetType().GetField(key,flags).GetValue(o);
        }
        object[] Rows(object o,string key)=>((System.Collections.IEnumerable)Value(o,key))?.Cast<object>().ToArray()??new object[0];
        (int,int) Pos(object o)=>((int)Value(o,"location_x"),(int)Value(o,"location_y"));
        string Id(object o)=>(string)Value(o,"id");
        var stamps=new Dictionary<string,T>();
        var counts=new Dictionary<string,int>{{"bases",3},{"poi",10},{"geysers",10},{"interiors",1}};
        var folders=(string[])catalog.GetProperty("Folders",flags).GetValue(null);
        Check(folders.SequenceEqual(counts.Keys),"four Slime debug folders");
        foreach(var folder in folders){
            Check(Owns(root+"/"+folder),"Slime branch "+folder);
            var items=(System.Collections.IEnumerable)catalog.GetMethod("List",flags).Invoke(null,new object[]{folder,(Func<string,T>)Load});
            var labels=new HashSet<string>();
            foreach(object entry in items){
                string key=(string)Value(entry,"Key"),label=(string)Value(entry,"Label");
                Check(labels.Add(label) && label.Length>0 && label.Any(c=>c>127)!=english,"debug translation "+key);
                var stamp=((Func<T>)Value(entry,"Create"))();
                stamps.Add(key,stamp);
                var cells=Rows(stamp,"cells").ToDictionary(Pos);
                var info=Value(stamp,"info");var size=Value(info,"size");
                Check(cells.Count>0 && (int)Value(info,"area")==cells.Count,"unique stamp cells "+key);
                Check(Convert.ToInt32(Value(size,"X"))==cells.Keys.Max(p=>p.Item1)-cells.Keys.Min(p=>p.Item1)+1 &&
                    Convert.ToInt32(Value(size,"Y"))==cells.Keys.Max(p=>p.Item2)-cells.Keys.Min(p=>p.Item2)+1,"bounds "+key);
                var objects=Rows(stamp,"otherEntities").Concat(Rows(stamp,"buildings")).ToArray();
                Check(objects.Length>0 && objects.All(p=>cells.ContainsKey(Pos(p)) && !string.IsNullOrEmpty(Id(p))),"anchors "+key);
                int vents=objects.Count(p=>Id(p).StartsWith("GeyserGeneric_"));
                Check(vents==(folder=="geysers" || key=="poi/pudding/sulfur_spring"?1:0),"isolated geysers "+key);
                if(key=="tin" || key=="titanium" || key=="seawater"){
                    var vent=objects.Single();
                    Check(Pos(vent)==(0,-1) && cells.Values.Count(c=>Value(c,"element").ToString()=="Unobtanium")==4 &&
                        cells.Values.Count(c=>Value(c,"element").ToString()=="Vacuum")==16,"open vent "+key);
                }
            }
            Check(labels.Count==counts[folder],"debug template count "+folder);
        }
        Check(Directory.GetFiles(Path.Combine(directory,"templates"),"*.yaml",SearchOption.AllDirectories).Length==cache.Count,
            "every packaged template is reachable");
        bool Has(string key,string id)=>Rows(stamps[key],"otherEntities").Concat(Rows(stamps[key],"buildings")).Count(p=>Id(p)==id)==1;
        foreach(var k in new[]{"lab","remnant_lab","assembler"})
            Check(Has(k,"PuddingDerelictAssembler") && Has(k,"PuddingFossilLocker"),"assembler and locker "+k);
        Check(Has("remnant_lab","PuddingBionicI") && !Has("lab","PuddingBionicI"),"survivor only in remnant");
        bool Marked(object p)=>(bool)catalog.GetMethod("IsRemnantEquipment",flags).Invoke(null,new[]{p});
        var marked=stamps.Values.SelectMany(t=>Rows(t,"buildings").Concat(Rows(t,"otherEntities"))).Where(Marked).ToArray();
        Check(marked.Select(Id).OrderBy(x=>x).SequenceEqual(new[]{"PuddingBionicI","SolidTransferArm"}),"wreck states only on two debug prefabs");
        foreach(var p in marked){
            var clone=p.GetType().GetMethod("Clone");
            var zero=Activator.CreateInstance(clone.GetParameters()[0].ParameterType);
            Check(!Marked(clone.Invoke(p,new[]{zero})),"unrelated identical prefab keeps default state");
        }
        Check(Has("remnant_base","PuddingRemnantArchive") && !Has("bases/pudding_vale","PuddingRemnantArchive"),"no base cache mutation");
        Check(Has("mine","SolidTransferArm") && Rows(stamps["mine"],"buildings").Any(b=>Rows(b,"storage").Any(i=>Id(i)=="PuddingTitaniumOre")),"ore and arm");
        Check(Rows(stamps["freezer"],"buildings").Count(b=>Id(b)=="Refrigerator" && Rows(b,"storage").Length==1)==2,"cold storage rations");
        Check(Has("launch","LaunchPad") && Has("launch","ClusterTelescope") && Has("launch","GasReservoir") && Has("landing","LaunchPad"),"pad sites");
        Check(Has("tin","GeyserGeneric_pudding_molten_tin") && Has("titanium","GeyserGeneric_pudding_titanium_nitrogen") &&
              Has("seawater","GeyserGeneric_pudding_sulfur_spring") && Has("poi/pudding/sulfur_spring","PuddingCoconutTree"),"custom geysers");
        Console.WriteLine("PASS: Slime debug browser, "+folders.Length+" folders, "+stamps.Count+" stamps, "+cache.Count+" native YAML files");
    }
    static void CheckHabitat(Assembly game,Assembly mod,string directory)
    {
        const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
        object Value(object obj,string key)
        {
            Type type=obj.GetType();
            var p=type.GetProperty(key,fields);
            return p!=null ? p.GetValue(obj) : type.GetField(key,fields).GetValue(obj);
        }
        var cfg=mod.GetType("Pudding.Slimes.RoyalHabitatConfig",true);
        object config=Activator.CreateInstance(cfg);
        object original=cfg.BaseType.GetField("template",fields).GetValue(config);
        Check(original.GetType()==game.GetType("HabitatModuleMediumConfig",true),"native command module interface");
        foreach(string medium in new[]{"gas","liquid"})
        foreach(string side in new[]{"Input","Output"})
        {
            var info=Value(original,medium+side+"Port");
            var offset=Value(info,"offset");
            Check((int)Value(offset,"x")==(side=="Input"?-2:2) && (int)Value(offset,"y")==(medium=="gas"?0:3),
                "exterior "+medium+" "+side);
        }
        var id=(string)cfg.GetField("Interior",fields).GetRawConstantValue();
        Check(id=="interiors/pudding_rocket_habitat","separate room template");
        var path=Path.Combine(directory,"templates",id+".yaml");
        var room=game.GetType("TemplateCache",true).GetMethod("LoadTemplateYaml",fields).Invoke(null,new object[]{path});
        Check(room!=null,"native YAML reader");
        var meta=Value(room,"info");var size=Value(meta,"size");
        Check(Convert.ToInt32(Value(size,"X"))==16 && Convert.ToInt32(Value(size,"Y"))==15 &&
            Convert.ToInt32(Value(meta,"area"))==228,"template bounds");
        object[] Rows(string k)=>((System.Collections.IEnumerable)Value(room,k)).Cast<object>().ToArray();
        (int,int) Pos(object o)=>((int)Value(o,"location_x"),(int)Value(o,"location_y"));
        var cells=Rows("cells").ToDictionary(Pos,o=>Value(o,"element").ToString());
        var buildings=Rows("buildings").ToDictionary(Pos,o=>(string)Value(o,"id"));
        Check(cells.Count==228 && buildings.Count==61 && cells.Values.Count(e=>e=="Vacuum")==168,"room area");
        Check(buildings[(0,-5)]=="RocketControlStation" && !buildings.ContainsKey((1,-5)),"centered console");
        Check(buildings[(-5,7)]=="RocketInteriorLiquidOutputPort" && buildings[(6,7)]=="RocketInteriorLiquidInputPort"
            && buildings[(-5,-6)]=="RocketInteriorGasOutputPort" && buildings[(6,-6)]=="RocketInteriorGasInputPort","four internal ports");
        var door=Rows("otherEntities").Single();
        Check((string)Value(door,"id")=="ClustercraftInteriorDoor" && Pos(door)==(-7,-5) &&
              Value(door,"type").ToString()=="Other","single interior door at floor level");
        for(int y=-6;y<=7;y++)
        for(int x=-7;x<=8;x++)
        {
            bool rim=x==-7 || x==8 || y==-6 || y==7;
            bool glass=(x==-7 || x==8) && y>=3 && y<=5;
            Check(cells[(x,y)]==(glass ? "Diamond" : rim ? "Steel" : "Vacuum"),"room seal or open cell "+x+","+y);
            if(rim) Check(buildings.ContainsKey((x,y)) && (buildings[(x,y)]=="RocketEnvelopeWindowTile")==glass,"wall at "+x+","+y);
        }
        for(int x=-1;x<=2;x++) Check(buildings[(x,8)]=="RocketWallTile" && cells[(x,8)]=="Steel","roof reinforcement");
        Console.WriteLine("PASS: native 14x12 habitat, 168 interior cells, door, helm, 8 conduit endpoints");
    }
    static void CheckCoreStacks(Assembly mod)
    {
        const BindingFlags f=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        var t=mod.GetType("Pudding.Slimes.CoreLife",true);
        var item=mod.GetType("Pudding.Slimes.FadingCore",true);
        var source=mod.GetType("Pudding.Slimes.Variants",true).GetMethod("NuclearSource",BindingFlags.Static|BindingFlags.NonPublic);
        var emitter=source.GetParameters()[0].ParameterType;
        var bare=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(emitter);
        source.Invoke(null,new[]{bare});
        float ReadEmitter(string name)=>Convert.ToSingle(emitter.GetField(name,f).GetValue(bare));
        Check(emitter.GetField("emitType",f).GetValue(bare).ToString()=="Constant" &&
            !(bool)emitter.GetField("radiusProportionalToRads",f).GetValue(bare),"fixed core field");
        Check(ReadEmitter("emitRadiusX")==4 && ReadEmitter("emitRadiusY")==4 && ReadEmitter("emitRads")==250,"nuclear core base");
        Check(ReadEmitter("emitRate")==1 && ReadEmitter("emitSpeed")==.8f,"no fifth-tick radiation dropout");
        foreach(string key in new[]{"elapsed","lifetimeKg"})
            Check(item.GetField(key,f).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"core save "+key);
        object Make(bool nuclear,List<float> data) =>
            Activator.CreateInstance(t,f,null,new object[]{nuclear,data},null);
        object Call(object v,string method,params object[] args)=>t.GetMethod(method,f).Invoke(v,args);
        float Value(object v,string property)=>Convert.ToSingle(t.GetProperty(property,f).GetValue(v));
        foreach(bool nuclear in new[]{false,true})
        {
            float seconds=nuclear?12000f:6000f, rate=nuclear?250f:1800f;
            string strength=nuclear?"Rads":"Lux";
            var data=new List<float>();
            var first=Make(nuclear,data);
            Call(first,"Restore",4f,seconds-2f);
            Call(first,"Add",10f,seconds);
            Check(Value(first,strength)==14*rate,"14 kg output "+strength);
            Check(Value(first,"First")==2 && Value(first,"Last")==seconds,"separate timers "+strength);
            Check((float)Call(first,"RemainingAt",3)==2 && (float)Call(first,"RemainingAt",4)==seconds,"portion boundary "+strength);
            var restored=Make(nuclear,new List<float>(data));
            Call(restored,"Restore",14f,0f);
            var piece=Make(nuclear,new List<float>());
            Call(restored,"Take",1f,piece);
            Check(Value(restored,strength)==13*rate && Value(piece,strength)==rate,"split "+strength);
            Check(Value(piece,"First")==2 && Value(restored,"First")==2,"same expiry after split");
            Call(restored,"Advance",2f);
            Check(Value(restored,"Expired")==3 && Value(restored,strength)==10*rate,"mixed expiry "+strength);
            Call(restored,"Advance",seconds);
            Check(Value(restored,strength)==0 && Value(restored,"Expired")==13,"no output after expiry");
            for(int n=1;n<=20;n++)
            {
                var pile=Make(nuclear,new List<float>());
                Call(pile,"Restore",(float)n,seconds/2);
                Check(Value(pile,strength)==n*rate && Value(pile,"First")==seconds/2,"old save "+strength+" "+n);
            }
        }
    }
    static void CheckGelPanels(Assembly game,Assembly mod,object gelHash,bool english)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
        var element=game.GetType("Element",true);
        var row=game.GetType("ContentContainer",true);
        var panel=game.GetType("CodexTemperatureTransitionPanel",true);
        var cards=mod.GetType("Pudding.Slimes.GelTransition",true);
        object Field(object o,string key)=>o.GetType().GetField(key,flags).GetValue(o);
        object Make(object id,string state){
            var e=Activator.CreateInstance(element);
            element.GetField("id").SetValue(e,id);
            var s=element.GetField("state");
            s.SetValue(e,Enum.Parse(s.FieldType,state));
            return e;
        }
        var gel=Make(gelHash,"Solid");
        var mucusId=Enum.Parse(gelHash.GetType(),"Mucus");
        var mucus=Make(mucusId,"Liquid");
        var preview=cards.GetMethod("Preview",flags).Invoke(null,new[]{gel,mucus});
        Check(!ReferenceEquals(preview,gel) && Field(gel,"highTempTransition")==null &&
              Field(preview,"id").Equals(gelHash) && Field(preview,"state").ToString()=="Solid","gel diagram never changes the simulated element");
        Check((float)Field(preview,"highTemp")==343.15f && ReferenceEquals(Field(preview,"highTempTransition"),mucus) &&
              Field(preview,"highTempTransitionTarget").Equals(mucusId) && Convert.ToInt32(Field(preview,"highTempTransitionOreID"))==0 &&
              (float)Field(preview,"highTempTransitionOreMassConversion")==0,
              "loose gel to mucin at 70 C, full mass");
        var named=mod.GetType("Pudding.Slimes.SlimeArticleTarget",true).GetMethod("NamedId",flags);
        Check((string)named.Invoke(null,new object[]{gelHash.ToString()})=="PuddingSlimeGel","gel card link targets single custom page");
        var list=typeof(List<>).MakeGenericType(row);
        System.Collections.IList Widgets(object r)=>(System.Collections.IList)row.GetProperty("content").GetValue(r);
        foreach(bool reverse in new[]{false,true}){
            var rows=(System.Collections.IList)Activator.CreateInstance(list);
            string label=reverse?"from":"to";
            var other=Activator.CreateInstance(row);
            var prior=Activator.CreateInstance(panel,new[]{Make(Enum.Parse(gelHash.GetType(),"SolidMucus"),"Solid"),
                Enum.Parse(panel.GetNestedType("TransitionType"),"HEAT")});
            if(reverse){
                var header=Activator.CreateInstance(row);
                Widgets(header).Add(Activator.CreateInstance(game.GetType("CodexCollapsibleHeader",true),new object[]{label,other}));
                Widgets(other).Add(prior);
                rows.Add(header);rows.Add(other);
            }
            for(int i=0;i<2;i++)cards.GetMethod("Add",flags).Invoke(null,new object[]{rows,label,preview});
            var toggle=Widgets(rows[0]).Cast<object>().Single(w=>w.GetType().Name=="CodexCollapsibleHeader");
            Check(rows.Count==2 && (string)Field(toggle,"label")==label && ReferenceEquals(Field(toggle,"contents"),rows[1]),
                  "one native collapsible gel group "+label);
            var items=Widgets(rows[1]);
            Check(items.Count==(reverse?3:2) && (!reverse || ReferenceEquals(prior,items[0])),"retain original mucin sources, no duplicates");
            var card=items[items.Count-2];
            Check(card.GetType()==panel && ReferenceEquals(Field(card,"sourceElement"),preview) &&
                  Field(card,"transitionType").ToString()=="HEAT","native gel heating icon "+label);
            var note=items[items.Count-1];
            Check(((string)note.GetType().GetProperty("text").GetValue(note)).Contains(english?"ground":"地面"),"localized loose gel requirement");
        }
        Console.WriteLine("PASS native gel and mucin codex panels: heating, original sources, collapse target, idempotence");
    }
    static void CheckSlimeFamilyPage(Assembly game,Assembly mod,bool english)
    {
        var container=game.GetType("ContentContainer",true);
        var rows=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(container));
        var original=Activator.CreateInstance(container);
        rows.Add(original);
        mod.GetType("Pudding.Slimes.SlimeBook",true)
            .GetMethod("AddFamilyIntroduction",BindingFlags.NonPublic|BindingFlags.Static)
            .Invoke(null,new object[]{english?"Slime":"史莱姆",rows});
        Check(rows.Count==3 && ReferenceEquals(rows[2],original),"species introduction precedes native content");
        object[] Widgets(int i) => ((System.Collections.IEnumerable)container.GetProperty("content").GetValue(rows[i])).Cast<object>().ToArray();
        string Text(object widget) => (string)widget.GetType().GetProperty("text").GetValue(widget);
        string Style(object widget) => widget.GetType().GetProperty("style").GetValue(widget).ToString();
        var header=Widgets(0);
        Check(header.Length==3 && Style(header[0])=="Title" && Text(header[0])==(english?"Slime":"史莱姆") &&
              Style(header[1])=="Subtitle" && Text(header[1])==(english?"Critter Species":"小动物物种") &&
              header[2].GetType()==game.GetType("CodexDividerLine",true),"native species heading and divider");
        var body=Widgets(1);
        string intro=string.Concat(body.Select(Text));
        Check(body.All(w=>Style(w)=="Body") && intro==(english?
              "These adorable aliens bounce everywhere they go. They may look a little goofy, but they’ve built an advanced civilization.\nThey float effortlessly on water, yet they can’t swim at all.\nAnd they always leave the place sticky!\nFavorite foods and comfortable surroundings can make them even happier.\nSome happy, tame adults become Overjoyed, hug a passing Duplicant and leave a mystery gift.":
              "来自外星的可爱生物，蹦蹦跳跳的，虽然看起来很憨厚，却发展出了先进的文明。\n它们能轻易浮在水面上，却完全不会游泳。\n它们总是把家里弄得黏糊糊的！\n喂食它们偏爱的食物，或为它们营造舒适的环境，都能进一步提升幸福度。\n幸福度足够高时，部分驯服的成年史莱姆会变得雀跃，主动拥抱路过的复制人，留下一份神秘礼物。"),"five-line family introduction with happiness, joy and gift");
        var book=mod.GetType("Pudding.Slimes.SlimeBook",true);
        var heading=book.GetMethod("AddCreatureHeading",BindingFlags.NonPublic|BindingFlags.Static);
        var all=(Array)mod.GetType("Pudding.Slimes.Species",true).GetField("All").GetValue(null);
        var names=all.Cast<object>().Select(s=>(string)s.GetType().GetField("Name").GetValue(s))
            .Concat(english?new[]{"Slime Princess","Slime Queen"}:new[]{"公主史莱姆","史莱姆皇后"});
        foreach(string name in names)
        {
            bool first=name==(english?"Blue Slime":"蓝史莱姆");
            string subtitle=first?(english?"Tameable Critter":"可驯化的小动物"):(english?"Critter Morph":"小动物变种");
            rows.Clear();
            rows.Add(original);
            for(int attempt=0;attempt<2;attempt++) heading.Invoke(null,new object[]{name,first,rows});
            var title=Widgets(0);
            Check(rows.Count==2 && ReferenceEquals(rows[1],original) && title.Length==3 &&
                Style(title[0])=="Title" && Text(title[0])==name && Style(title[1])=="Subtitle" &&
                Text(title[1])==subtitle && title[2].GetType()==game.GetType("CodexDividerLine",true),"heading before portrait "+name);
        }
    }
    static string[] BlastFacilities(Assembly mod)
    {
        var result=new List<string>();
        foreach(var name in new[]{"BlastGenerator","RoyalBlastGenerator","TntDispenser"}){
            var type=mod.GetType("Pudding.Slimes."+name+"Config");
            if(type==null)continue;
            var id="Pudding"+name;
            Check((string)type.GetField("ID").GetRawConstantValue()==id,"blast facility identity "+name);
            result.Add(id);
        }
        return result.ToArray();
    }
    static void CheckLanguage(Assembly mod,string directory,string language)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance;
        Type T(string name) => mod.GetType("Pudding.Slimes."+name,true);
        object Get(string type,string key) => T(type).GetField(key,flags)?.GetValue(null) ?? T(type).GetProperty(key,flags).GetValue(null);
        string Field(object obj,string key) => (string)obj.GetType().GetField(key,flags).GetValue(obj);
        object Call(string name,string method,params object[] args) => T(name).GetMethod(method,flags).Invoke(null,args);
        bool english=language=="en";
        foreach(var code in new[]{"zh_klei","zh","ZH-cn","zh_TW","en","de","ru_klei",""})
        {
            Call("SlimeText","Select",code);
            Check((bool)T("SlimeText").GetProperty("English",flags).GetValue(null)
                !=code.StartsWith("zh",StringComparison.OrdinalIgnoreCase),"locale "+code);
        }
        Call("SlimeText","Select",language);
        {
            const string fiber="PuddingPlantFiber",mesh="PuddingFiberFilter",tank="PuddingSettlingTank";
            var gameUI=Assembly.Load("Assembly-CSharp").GetType("STRINGS.UI",true);
            var format=gameUI.GetMethod("FormatAsLink",new Type[]{typeof(string),typeof(string)});
            var extract=gameUI.GetMethod("ExtractLinkID",flags);
            Func<string,string> link=id=>(string)format.Invoke(null,new object[]{id,id});
            Dictionary<string,List<string>[]> Routes(Func<string,string> resolve)=>
                (Dictionary<string,List<string>[]>)Call("ValeChemBook","ProcessIndex",resolve,null);
            var graph=Routes(id=>id);
            const string still="PuddingDistiller",extractor="PuddingEssenceExtractor",gas="PuddingGasReactor",
                pulse="PuddingPulseReactor",bed="PuddingCrystalBed",royal="PuddingRoyalCrystalBed";
            int pairs=0;
            foreach(var node in graph)for(int k=0;k<4;k++){
                var edges=node.Value[k];
                Check(edges.Count==edges.Distinct().Count(),"no repeated material link "+node.Key);
                foreach(var edge in edges){
                    string target=(string)extract.Invoke(null,new object[]{link(edge)});
                    Check(target==edge.ToUpperInvariant() && graph[edge][3-k].Contains(node.Key),
                        "process return link "+node.Key+" -> "+edge);
                    if(k<2)pairs++;
                }
            }
            void Edge(string machine,int direction,params string[] ids){
                foreach(string id in ids)Check(graph[machine][direction].Contains(id),machine+" expected "+id);
            }
            Edge(tank,0,"PuddingDilutedGel","PuddingEthanolDilutedGel","PuddingSulfurSeawater","PuddingPlantBlend","PuddingFlocculant");
            Edge(tank,1,"PuddingPlantOil","PuddingBasicNutrient","PuddingEthanolNutrient","PuddingGelSediment","PuddingIndustrialSludge");
            Edge(tank,0,"PuddingMixedEffluent");
            Edge(still,0,"PuddingAmmoniaSolution");
            Edge(still,1,"PuddingAmmoniaGas","Water");
            Edge(gas,0,"PuddingNitrogen","Hydrogen","Iron","Water");
            Edge(gas,0,"PuddingAmmoniaGas","CarbonDioxide");
            Edge(gas,1,"PuddingUrea","Water");
            {
                var rateType=mod.GetType("Pudding.Slimes.Chemistry.AlgaeRate",true);
                const BindingFlags fields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
                foreach(bool n in new[]{true,false})foreach(float lux in new[]{0f,4000f,8000f,50000f}){
                    object rates=Activator.CreateInstance(rateType,fields,null,new object[]{n,lux},null);
                    float ReadRate(string name)=>(float)rateType.GetField(name,fields).GetValue(rates);
                    float speed=1+.25f*Math.Min(1,lux/8000);
                    Check(Math.Abs(ReadRate("Speed")-speed)<1e-5 && Math.Abs(ReadRate("Gas")-speed*(n?.4f:.8f))<1e-5 &&
                        Math.Abs(ReadRate("Algae")-speed*(n?8f/3:.5f))<1e-5 &&
                        Math.Abs(ReadRate("Foam")-.04f*ReadRate("Algae"))<1e-5 &&
                        Math.Abs(ReadRate("Carbon")-(n?0:.5f*speed))<1e-5 &&
                        Math.Abs(ReadRate("Algae")+ReadRate("Carbon")+ReadRate("Foam")-ReadRate("Gas")-ReadRate("Mud"))<1e-5,"algae rates "+lux);
                }
                Check((float)rateType.GetField("Watts",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue()==600f,"fixed algae power");
            }
            Edge("PuddingAlgaeReactor",0,"Algae","PuddingFoamGel","CarbonDioxide");
            Edge("PuddingAlgaeReactor",1,"Oxygen","PuddingNitrogen","PuddingGelSediment");
            Edge("PuddingAdvancedFarmStation",0,"Fertilizer","PuddingUrea","PuddingAmmoniaSolution");
            Edge("PuddingAdvancedFarmStation",1,"PuddingAdvancedFarmTools");
            Edge(gas,1,"PuddingAmmoniaSolution","PuddingAmmoniaGas","Rust");
            Edge(pulse,1,"PuddingRoyalSolvent","PuddingTitaniumNitride");
            Edge(bed,0,"PuddingHighCore","PuddingSlimeGel","PuddingConcentratedNutrient");
            Edge(royal,0,"PuddingRainbowCore","PuddingRoyalGel","PuddingConcentratedNutrient");
            foreach(string liquid in new[]{"Ethanol","PuddingPlantOil","PuddingRoyalSolvent"}){
                Edge(extractor,0,liquid);Edge(still,1,liquid);
            }
            foreach(var n in new[]{1,2,4,6}){
                Edge(bed,1,"PuddingSlimeCrystal"+n);Edge(royal,1,"PuddingRoyalCrystal"+n);
                Edge(extractor,0,"PuddingSlimeCrystal"+n,"PuddingRoyalCrystal"+n);
            }
            for(int n=1;n<=3;n++){
                Edge(extractor,0,"PuddingCoreSolution"+n);Edge(extractor,1,"PuddingRichExtract"+n+"S0");
                Edge(still,0,"PuddingRichExtract"+n+"S0");Edge(still,1,"PuddingSlimeEssence"+n);
            }
            Check(graph["PuddingTavern"][0].Count==10 && graph["PuddingTradeStation"][0].Count==10,"all wines");
            var partial=Routes(id=>id==bed || id=="PuddingPlantOil"?null:id);
            Check(!partial.ContainsKey(bed) && !partial.ContainsKey("PuddingPlantOil") &&
                !partial[extractor][0].Contains("PuddingPlantOil") && !partial.Values.Any(rows=>rows.Any(x=>x.Contains(bed))),
                "no unavailable target in either direction");
            foreach(string id in new[]{gas,"PuddingAmmoniaGas","PuddingAmmoniaSolution","PuddingUrea","PuddingAdvancedFarmStation","PuddingNitrogen","PuddingTitanium",
                    "PuddingSlimeGel",bed,royal,"PuddingRoyalGel",pulse,still}){
                string note=(string)Call("ValeChemBook","ProcessNote",id);
                Check(!string.IsNullOrEmpty(note) && !note.Contains("{") && english==!note.Any(c=>c>=0x4e00 && c<=0x9fff),
                    "localized process note "+id);
            }
            Console.WriteLine("PASS process guide: "+pairs+" bidirectional pairs, native links, no unavailable pages");
            string Note(string id)=>(string)Call("ValeChemBook","FiberNote",id,link);
            void Links(string id,params string[] targets){
                string text=Note(id);
                Check(!string.IsNullOrEmpty(text) && !text.Contains("{") &&
                    english==!text.Any(c=>c>=0x4e00 && c<=0x9fff),"fiber guide language "+id);
                foreach(string target in targets){
                    int start=text.IndexOf(link(target),StringComparison.Ordinal);
                    Check(start>=0 && (string)extract.Invoke(null,new object[]{text.Substring(start)})==target.ToUpperInvariant(),
                          id+" links to "+target);
                }
            }
            Links(mesh,"CraftingTable",fiber,tank);
            Links(fiber,"PuddingPuffpod","CraftingTable",mesh,"MilkPress","PuddingLemonPeel","PuddingPlantBlend",
                  tank,"PuddingPlantOil","PuddingAdvancedChemicalStation","PuddingGunpowder");
            Links("CraftingTable",fiber,mesh,tank);
            Links("MilkPress",fiber,"PuddingLemonPeel","PuddingPlantBlend",tank);
            Links("PuddingAdvancedChemicalStation",fiber,"PuddingGunpowder");
            Links(tank,mesh,fiber,"CraftingTable");
            Check(Note(mesh).Contains("5,000 kg") && Note(mesh).Contains("2%") && Note(fiber).Contains("38 kg") &&
                  Note(fiber).Contains("40 kg") && Note(fiber).Contains("1 kg"),"filter wear and plant fiber quantities");
            Console.WriteLine("PASS fiber guide: two items and four buildings, 25 links in both directions");
        }
        {
            const string hover="Chemistry.LiquidOutletHover";
            string Caption(string machine,string port,int slot=0)=>
                (string)Call("Chemistry.LiquidControlLabels","Caption",Enum.Parse(T("Chemistry.LiquidDevice"),machine),
                    Enum.Parse(T("Chemistry.LiquidOutlet"),port),slot);
            Check(T("Chemistry.LiquidControlScreen").BaseType.Name=="SideScreenContent","native Config side screen");
            Check(Caption("Mixer","Mixture")== (english?"Mixed liquid":"调配液") &&
                Caption("Settler","None")== (english?"Diluted gel":"稀释凝胶液"),"new mixer output and settler inlet");
            Check(Caption("Settler","SettledWaste")== (english?"Polluted Water":"污染水"),"plant wastewater label");
            Check(Caption("Extractor","None")== (english?"Core solution":"核心溶液") &&
                Caption("Extractor","None",1)== (english?"Solvent":"萃取剂"),"extractor inlet switches");
            Check(Caption("Extractor","Extract")== (english?"Essence Extract":"精华萃取液") &&
                Caption("Extractor","Raffinate")== (english?"Raffinate":"萃余液"),"extractor outlet switches");
            Check(Caption("NutrientStill","None")==Caption("Settler","Nutrient") &&
                Caption("NutrientStill","Concentrate")==Caption("Bed","None") &&
                Caption("NutrientStill","Condensate")== (english?"Water":"清水"),"nutrient route labels");
            Check(Caption("EssenceStill","None")== (english?"Essence extract":"精华萃取液") &&
                Caption("EssenceStill","Concentrate")== (english?"Essence slurry":"精华原浆") &&
                Caption("EssenceStill","Condensate")== (english?"Recovered solvent":"回收溶剂"),"essence route labels");
            Check(Caption("EssenceStill","CoolantReturn")== (english?"Coolant return":"冷却液回流"),"fixed coolant route");
            var recipe=T("Chemistry.ExtractOrder");
            object Read(object o,string member)=>recipe.GetProperty(member,flags).GetValue(o);
            var extractIds=new HashSet<string>();
            for(int tier=1;tier<=3;tier++)for(int solvent=0;solvent<3;solvent++){
                var seed=Activator.CreateInstance(recipe,flags,null,new object[]{tier,solvent,0},null);
                foreach(int q in new[]{1,7,4,5,3,8,2,6,0}){
                    var selected=recipe.GetMethod("With",flags).Invoke(seed,new object[]{Enum.Parse(T("Chemistry.RecipeField"),"Catalyst"),q});
                    Check((int)recipe.GetField("Quality",flags).GetValue(selected)==q && (string)Read(selected,"Id")=="PuddingRichExtract"+tier+"S"+solvent,"catalyst selection preserves material");
                    extractIds.Add((string)Read(selected,"Id"));
                    double rate=(double)Read(selected,"Rate");
                    Check((int)Read(selected,"YieldHundredths")==3000+2500*solvent+250*q,"fixed-point grade bonus");
                    Check((rate==1)==(solvent==2 && q==8) && Math.Abs((float)Read(selected,"Charge")-100*rate)<.00001,"standardized extract");
                    seed=selected;
                }
            }
            Check(extractIds.Count==9,"three tiers times three solvents");
            string Product(string name,string material=null,bool water=false)=>
                (string)Call(hover,"Product",Enum.Parse(T("Chemistry.LiquidOutlet"),name),material,water);
            Check((string)Call(hover,"Heading",1,"X")== (english?"Liquid outlet 1 · X":"出液口 1 · X"),"outlet number");
            Check(Product("Extract","III · 85%")=="III · 85%" &&
                Product("Raffinate")== (english?"Raffinate":"萃余液") &&
                Product("Nutrient")== (english?"Nutrients, Polluted Water or Plant Oil":"营养液、污染水或植物精油") &&
                Product("Nutrient","Plant Oil")=="Plant Oil" &&
                Product("SettledWaste")== (english?"Polluted Water":"污染水"),"extractor and settling outlets");
            Check(Product("Condensate","Water",true)==(english?"Water":"清水") &&
                Product("Condensate","X")== (english?"Recovered solvent · X":"回收溶剂 · X") &&
                Product("Concentrate","Y")=="Y","distiller switches products");
            Check(Product("CoolantReturn")== (english?"Coolant return":"冷却液回流") &&
                Product("CoolantReturn","Z").EndsWith(" · Z"),"no wildcard coolant name");
            foreach(bool connected in new[]{false,true}){
                string ReactorPort(int number,bool liquid)=>(string)Call(hover,"ReactorRoute",number,connected,liquid,3f);
                string input=ReactorPort(0,false),product=ReactorPort(1,false),back=ReactorPort(2,false);
                string pipe=(string)Call(hover,"Routing",true,connected,3f);
                Check(input==(connected?(english?"Pipe input · Connected":"管道输入 · 已接管"):
                    (english?"Pipe input · No pipe":"管道输入 · 未接管")) &&
                    back==pipe && ReactorPort(1,true)==pipe && product.StartsWith(pipe) &&
                    product.Contains(english?"Gas output selected":"已选择氨气输出"),"reactor coolant and product ports");
            }
            foreach(bool present in new[]{false,true})foreach(bool use in new[]{false,true}){
                string note=(string)Call(hover,"Routing",use,present,0f);
                Check(note.Contains(use?(english?"Pipe output":"管道输出"):(english?"Bottling":"瓶装")) &&
                    note.Contains(present?(english?"onnected":"已接管"):(english?"No pipe":"未接管")) &&
                    !note.Contains(" kg") && ((string)Call(hover,"Routing",use,present,7f)).Contains("7 kg"),"outlet switch and pending mass");
            }
        }
        {
            const string caskStore="Chemistry.WineStore";
            Check(T(caskStore).GetField("outputMode",flags).CustomAttributes.Any(a=>a.AttributeType.FullName=="KSerialization.Serialize"),"saved cask output");
            foreach(bool isCask in new[]{true,false})foreach(bool locked in new[]{true,false})
            foreach(bool mature in new[]{true,false})foreach(float step in new[]{0f,.2f})
            for(int mode=-1;mode<=3;mode++)
                Check((bool)Call(caskStore,"MatureOutput",isCask,locked,mature,mode,step)==
                    (isCask && locked && mature && step>0 && (mode==1 || mode==2)),"mature only, no bar or zero-time dispatch");
            foreach(bool barrel in new[]{true,false})foreach(bool aged in new[]{true,false})
            foreach(float prior in new[]{0f,.5f})foreach(float sentKg in new[]{0f,.5f})
            for(int route=-1;route<=3;route++)
                Check((bool)Call(caskStore,"ResumeBatch",barrel,aged,prior,sentKg,route)==
                    (barrel && aged && prior>0 && sentKg>0 && (route==1 || route==2)),"refill only after automatic reserve transfer");
            float Offer(float kg,float temp,float dt)=>(float)Call(caskStore,"PipeOffer",kg,temp,dt);
            Check(Offer(15,323.15f,.2f)==2 && Offer(.45f,300,.2f)==.45f && Offer(1,324,1)==0 && Offer(2,300,0)==0,"cask pipe rate, last drop and heat");
            const string panel="Chemistry.WineSelectionScreen";
            Check(T(panel).BaseType.Name=="SideScreenContent","wine picker uses Config");
            Check(((Array)Get("Chemistry.WineSet","All")).Length==5,"five wine rows");
            var change=T("Chemistry.WineChange");
            foreach(string state in new[]{"Ready","Stored","Sealed","Serving"}){
                var status=Enum.Parse(change,state);
                foreach(bool cask in new[]{false,true})
                for(int current=0;current<10;current++)
                for(int next=-1;next<=10;next++){
                    bool enabled=(bool)Call("Chemistry.WineStore","CanChoose",cask,status,current,next);
                    Check(enabled==(state=="Ready" && current!=next && next>=0 && next<(cask?5:10)),
                        "empty only, no reselect, standard cask input, both bar grades");
                }
                foreach(bool reserve in new[]{false,true})foreach(bool delivering in new[]{false,true}){
                    var message=(string)Call(panel,"Hint",status,reserve,delivering);
                    Check(message.Length>0 && message.Any(c=>c>'\u3000')!=english,"localized wine choice hint");
                }
            }
            const string info="Chemistry.KegPressure";
            Check(T("Chemistry.WineKeg").GetMethod("FermentationStage",flags)!=null,"keg needs actionable must temperature guidance");
            string MustText(float c)=>(string)Call("Chemistry.WineKeg","MustTemperature",c+273.15f);
            Check(MustText(30.01f)=="> 30" && MustText(9.99f)=="< 10" &&
                  MustText(14.99f)=="< 15" && MustText(25.01f)=="> 25","must rounding must preserve fermentation limits");
            Check(MustText(10)=="10" && MustText(15)=="15" && MustText(25)=="25" && MustText(30)=="30" &&
                  MustText(38.895f)==38.9.ToString("0.#"),"exact fermentation limits and coconut must");
            string KegStage(float c,double gas=0)=>(string)Call("Chemistry.WineKeg","FermentationStage",c+273.15f,gas);
            Check(KegStage(38.895f).Contains("30") && KegStage(39.6f).Contains(english?"Cool":"降温") &&
                  KegStage(9f).Contains("10") && KegStage(50f).Contains("30"),"keg temperature pause on must, including reported coconut batch");
            Check(KegStage(10f)==KegStage(30f) && KegStage(28.6f).Contains(english?"half speed":"半速") &&
                  KegStage(15f)==KegStage(25f) && KegStage(15f)!=KegStage(28.6f) &&
                  KegStage(20f,.064).Contains(english?"Overpressure":"超压"),"keg normal, slow and pressure labels");
            var details=(string)Get(info,"Guidance");
            Check(T("Chemistry.KegControlScreen").BaseType.Name=="SideScreenContent" &&
                  T("Chemistry.WineKeg").GetMethod("Menu",flags)==null &&
                  T("Chemistry.WineKeg").GetMethod("OutputButton",flags)==null,"keg controls only on Config tab");
            Check(details.Contains(english?"A cook":"厨师") && details.Contains("80%") && details.Contains("100%") &&
                  details.Contains("64 g") && details.Contains("80 g") && details.Contains("20%") &&
                  details.Contains("2 kg") && details.Contains("3 kg"),"CO2, cork and external vent thresholds in both languages");
            const string seal="Chemistry.CaskSealScreen";
            Check(T(seal).BaseType.Name=="SideScreenContent" && (int)Get(seal,"Order")==-1,"seal row below native slider");
            Check((string)Call(seal,"Caption")== (english?"Seal and Age":"封桶陈化"),"localized seal caption");
            Check((string)Call(seal,"Notice")== (english?"Draw only until the cask is empty.":"封桶后只能取酒，清空前不能补酒。"),"one-line cask warning");
            Console.WriteLine("PASS localized seal button and notice below the native slider");
            Console.WriteLine("PASS direct wine selection: 5 cask inputs, 10 bar inputs, serving and storage locks");
        }
        Check((string)Get("MossWater","Label")==(english?"Water Content":"含水量"),"Mossy hydration label");
        foreach(float kg in new[]{0f,160f,179.5f,200f})
            Check((string)Call("MossWater","Value",kg)==kg.ToString("0.0")+" / 200 kg","Mossy hydration "+kg);
        foreach(bool baby in new[]{false,true}){
            string tip=(string)Call("MossWater","Hint",baby);
            Check(tip.Contains(english?"need clean Water":"需要喝清水") && tip.Contains("180 kg") &&
                tip.Contains("4 kg") && tip.Contains(baby?"2 kg":"20 kg"),"Mossy drinking hint "+baby);
            Check(tip.Contains("170 kg")==!baby && tip.Contains("2,125")==!baby,"adult fleece conditions "+baby);
        }
        for(int tier=1;tier<=3;tier++)for(int stat=0;stat<6;stat++){
            int initial=(int)Call("BionicRules","Initial",tier,stat);
            float factor=new[]{0f,.25f,.25f,.05f,.1f,.05f}[stat];
            string Hint(int free)=>(string)Call("BionicSkillHints","Format",tier,stat,
                initial<0?-1:initial+2,3,free,factor,.025f);
            string hint=Hint(4);
            Check(hint.Contains((english?"0–":"0～")+(initial<0?3:9)) && hint.Contains("Esc") && !Hint(-1).Contains("Esc"),"point range on chip rows only");
            Check(hint.Contains(english?"Locked":"锁定")==(initial<0),"locked skill warning");
            if(stat==0)Check(hint.Contains(new[]{"350 kg","650 kg","1050 kg"}[tier-1]),"extra strength capacity");
            if(stat==1 || stat==2)Check(hint.Contains("25%"),"dig or build tooltip");
            if(stat==3)Check(hint.Contains("5%") && hint.Contains("2.5%") && hint.Contains("10%"),"agriculture tooltip");
            if(stat==4)Check(hint.Contains("11") && hint.Contains("21") && hint.Contains("30") && hint.Contains("10%"),"machinery thresholds");
        }
        void Text(string s,string key)
        {
            Check(!string.IsNullOrWhiteSpace(s)&&s.Any(c=>c>='一'&&c<='鿿')!=english,key+" "+s);
        }
        var species=(Array)Get("Species","All");
        Check(species.Length==19,"19 non-royal Slimes");
        string FertilityTip(string id)=>(string)Call("SlimeFertilityHint","Append","Native\n\n+0% / cycle",id);
        const string baseTip="Native\n\n+0% / cycle";
        foreach(var parent in species)
        {
            string id=(string)parent.GetType().GetProperty("Id").GetValue(parent);
            string key=(string)Field(parent,"Key");
            string tip=FertilityTip(id);
            Check(FertilityTip(id+"Baby")==baseTip && FertilityTip(id+"Crystal")==baseTip,"no baby or crystal breeding cost "+key);
            if(key=="Starlight" || key=="Experiment")
            {
                Check(tip==baseTip,"no hidden fertility hint "+key);
                continue;
            }
            string kcal="2,000";
            string store=key=="Lightning"?(english?"stored energy":"储能上限"):(english?"stomach capacity":"胃容量");
            Check(tip.StartsWith(baseTip+"\n\n") && tip.Split('\n').Length==5,"one extra breeding paragraph "+key);
            Check(tip.Contains(kcal+(english?" kcal":" 千卡")) && tip.Contains(key=="Pudding"?"40%":"80%") &&
                tip.Contains(store),"actual localized breeding cost "+key);
        }
        foreach(string id in new[]{"Hatch","Pacu","PuddingQueenSlime","PuddingPrincessSlime","PuddingBionicSlime",""})
            Check(FertilityTip(id)==baseTip,"keep other fertility text "+id);
        float resinWeight=1f,bubbleWeight=0f;
        for(int minute=1;minute<=110;minute++){
            float moved=(float)Call("SlimeLife","BubbleTransfer",resinWeight,.01f);
            resinWeight-=moved;
            bubbleWeight+=Math.Min(1f-bubbleWeight,moved);
            float total=resinWeight+bubbleWeight;
            resinWeight/=total;bubbleWeight/=total;
            Check(Math.Abs(bubbleWeight-Math.Min(1f,minute*.01f))<.00001f && resinWeight>=0f,"Resin mutation minute "+minute);
        }
        Check(resinWeight==0f && bubbleWeight==1f,"Resin mutation capped");
        int mutationPairs=0;
        foreach(var parent in species){
            string parentId=(string)parent.GetType().GetProperty("Id").GetValue(parent);
            var mutationTargets=(string[])parent.GetType().GetProperty("Targets").GetValue(parent);
            foreach(var child in species){
                string egg=(string)child.GetType().GetProperty("Egg").GetValue(child);
                string hint=(string)Call("SlimeMutationHints","Hint",parentId,egg);
                Check((hint!=null)==mutationTargets.Contains(Field(child,"Key")),"mutation hint scope "+parentId+" -> "+egg);
                if(hint==null)continue;
                mutationPairs++;
                Text(hint,"mutation hint "+egg);
                Check(!hint.Contains("%") && !hint.Contains("％"),"no hidden mutation rates "+egg);
                string mutationKey=Field(child,"Key");
                if(mutationKey=="Firefly" || mutationKey=="Gamma"){
                    bool light=mutationKey=="Firefly";
                    string unit=light?(english?"lux":"勒克斯"):(english?"rads/cycle":"拉德/周期");
                    string start=english?"above 0 ":"高于 0 ";
                    Check(hint.Contains(start+unit) && hint.Contains((light?"10,000 ":"100 ")+unit),"positive exposure and cycle reference "+egg);
                    Check(((string)Call("SlimeEggGuide","Source",child)).Contains(hint),"same exposure rule in codex "+egg);
                }else if(mutationKey=="Bubble"){
                    Check(hint.Contains("60") && hint.Contains(english?"Advanced Hydration":"高级水润") && ((string)Call("SlimeEggGuide","Source",child)).Contains(hint),"Resin bath mutation hint and source");
                }else Check(!hint.Any(char.IsDigit),"food hints omit numbers "+egg);
            }
        }
        Check(mutationPairs==22 && Call("SlimeMutationHints","Hint","Hatch","HatchHardEgg")==null,"slime-only mutation hints");
        Check((string)Call("SlimeMutationHints","Hint","PuddingMossySlime","PuddingResinSlimeCrystal")==
            (english?"Eats: Plastic Core":"食用：塑料核心"),"Mossy to Resin food hint");
        foreach(var actor in species)
            Check((string)Call("SlimeArticleTarget","NamedId",Field(actor,"Name"))=="Pudding"+Field(actor,"Key")+"Slime","localized critter "+Field(actor,"Name"));
        Check((string)Call("SlimeArticleTarget","NamedId",english?"SMOOTH SLIME":"光滑史莱姆")=="PuddingSmoothSlime","smooth target");
        Check(Call("SlimeArticleTarget","NamedId","???")==null && Call("SlimeArticleTarget","NamedId","Water")==null,"leave unknown and native alone");
        foreach(var m in (Array)Get("SlimeGuide","Materials"))
            Check((string)Call("SlimeArticleTarget","NamedId",Field(m,"Name"))==Field(m,"Id"),"localized material "+Field(m,"Name"));
        foreach(var kind in species)
        {
            Text(Field(kind,"Name"),"name");
            string key=Field(kind,"Key");
            Check((string)kind.GetType().GetProperty("Id").GetValue(kind)=="Pudding"+key+"Slime","prefab "+key);
            Text((string)Call("SlimeBook","Special",kind),"care "+key);
            string eggId=(string)kind.GetType().GetProperty("Egg").GetValue(kind);
            Check(eggId=="Pudding"+key+"SlimeCrystal","egg link "+key);
            foreach(var section in new[]{"Name","Hatch","Source","Handling"})
                Text((string)Call("SlimeEggGuide",section,kind),section+" "+eggId);
            string eggName=(string)Call("SlimeEggGuide","Name",kind);
            Check(eggName.EndsWith(key=="Lightning"||key=="Bubble"?(english?" Egg":"蛋"):(english?" Crystal":"晶体")),"egg label "+key);
            string hatch=(string)Call("SlimeEggGuide","Hatch",kind);
            int life=(int)kind.GetType().GetProperty("Life").GetValue(kind);
            Check(hatch.Contains("["+key+"Slime]") && hatch.Contains((life/5).ToString()+(english?" cycles":" 周期")),"incubation "+key);
            Check(((string)Call("SlimeEggGuide","Handling",kind)).Contains(key=="Pudding"?"[CaramelGel]":"[SlimeGel]"),"egg output "+key);
            if(key=="Firefly" || key=="Gamma"){
                string help=(string)kind.GetType().GetMethod("NightInfo",flags).Invoke(kind,null);
                Text(help,"night conditions "+key);
                Check(help.Contains("2,125") && help.Contains("−10"),"adult health gates "+key);
                if(key=="Firefly")Check(help.Contains("90%") && help.Contains("1,000") && help.Contains("10,000") &&
                    help.Contains("12,000") && help.Contains(english?"Berry Sludge":"浆果糕") &&
                    help.Contains(english?"Grubfruit Preserve":"虫果果酱"),"firefly light and food bonus");
                else Check(help.Contains(english?"Enriched Uranium":"浓缩铀") &&
                    help.Contains(english?"three nights":"3 晚") && help.Contains(english?"one night off":"1 晚"),"gamma fuel and recovery");
            }
            if(key=="Experiment"||key=="Starlight")foreach(bool baby in new[]{false,true})
                Text((string)kind.GetType().GetMethod("UltimateSummary").Invoke(kind,new object[]{true,baby}),"growth");
        }
        Check(Field(species.GetValue(0),"Name")== (english?"Blue Slime":"蓝史莱姆"),"first Slime name");
        Text((string)Call("UltimateRules","StarDescription",true),"hatchling energy");
        Text((string)Call("UltimateRules","RateText",2d),"day rate");
        foreach(object state in Enum.GetValues(T("QueenProduction+Pause")))
            Text((string)Call("QueenProduction","Label",0f,state),"Queen status");
        foreach(var m in (Array)Get("SlimeGuide","Materials"))
        {
            var intro=Field(m,"Intro");
            if(new[]{"PuddingBionicI","PuddingBionicII","PuddingBionicIII"}.Contains(Field(m,"Id")))
                Check(intro==(english?"Whirr whirr — Love — my human,\nRemember — to recharge — Beep beep —":"咕噜咕噜——喜欢——主人，\n记得——充电——哔哔——"),"two-line bionic dialogue "+Field(m,"Id"));
            else Check(intro.Count(c=>c==(english?'.':'。')) is 1 or 2,"short introduction "+Field(m,"Id"));
            Check(!new[]{"Princess","Queen","公主","皇后"}.Any(intro.Contains),"spoiler-free introduction "+Field(m,"Id"));
            foreach(var field in new[]{"Name","Intro","Source","Use"})Text(Field(m,field),"material "+field);
            string gift=(string)Call("SlimeGuide","GiftText",m);
            if(gift!=null)Text(gift,"gift");
        }
        foreach(var f in ((Dictionary<string,string>)Get("SlimeGuide","Foods")).Values)Text(f,"food");
        foreach(int d in new[]{1,2,4,8,12,16,24}){
            int gate=(int)Call("StarLink","Watts",false,d),freight=(int)Call("StarLink","Watts",true,d);
            Check(gate==4000+1000*d && freight*2==gate,"starmap distance controls active wattage");
        }
        Check((float)Call("StarLink","Reprice",5f,5000f,20000f)==1.25f &&
            (float)Call("StarLink","Reprice",5f,20000f,5000f)==5f,"changing channel cannot multiply stored energy");
        Check((string)Call("StarPassenger","AnimalButton")==(english?"Enable Animal Transport":"是否启用动物输送"),
            "fixed animal transport toggle label");
        foreach(var key in new[]{"animalTransport","arrivals"})
            Check(T("StarPassenger").GetField(key,flags).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),
                "portal toggle and arrival protection saved");
        Check(!T("StarLink").GetField("links",flags).IsStatic &&
            T("StarLink").GetField("sessions",flags).FieldType.GetGenericArguments()[0].Name=="Game",
            "interstellar endpoints must not share a global list across save reloads");
        Check(T("StarLink").GetField("readyAt",flags).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),
            "shared portal delay saved at both ends");
        double cooldown=(double)T("StarLink").GetField("CooldownSeconds",flags).GetRawConstantValue();
        Check(cooldown==60 && (double)Call("StarLink","WaitSeconds",590d,590d+cooldown,0d)==60 &&
            (double)Call("StarLink","WaitSeconds",640d,0d,650d)==10 &&
            (double)Call("StarLink","WaitSeconds",650d,650d,650d)==0 &&
            (double)Call("StarLink","WaitSeconds",660d,650d,650d)==0,"both directions share 60 simulation seconds across cycle boundaries");
        Check(T("StarAnimalTarget").GetMethod("IsPortal",flags)!=null &&
            T("StarPassenger").GetField("allowed",flags).FieldType.Name=="TreeFilterable","dedicated creature filter");
        float gateCharge=0;
        for(int tick=1;tick<=25;tick++){
            gateCharge=(float)Call("StarLink","ChargeStep",gateCharge,.2f);
            Check(tick==25?gateCharge==5f:gateCharge<5f,"portal charges in exactly 25 ticks");
        }
        int Match(int a,int b,bool same,bool paired,int from,int to,bool interior)=>
            (int)Call("StarLink","Match",a,b,same,paired,from,to,interior);
        Check(Match(0,0,true,false,1,2,false)==0 && Match(1,2,true,false,1,2,false)==0,"disabled and unrelated channels");
        Check(Match(1,1,false,false,1,2,false)==0 && Match(1,1,false,true,1,2,false)==0,"independent freight and living channels");
        Check(Match(99,99,true,false,1,2,false)==1 && Match(99,99,true,false,2,1,false)==1,"two-way asteroid pair");
        Check(Match(1,1,true,true,1,3,false)<0 && Match(1,1,true,false,1,1,false)<0 && Match(1,1,true,false,1,2,true)<0,"reject channel collision, same world and module");
        for(int i=0;i<6;i++){
            var port=Call("StarFreight","Offset",i);
            Check((int)port.GetType().GetField("x").GetValue(port)==(i%2==0?-2:2) &&
                (int)port.GetType().GetField("y").GetValue(port)==i/2,"separate freight inlets and outlets");
        }
        Check((string)T("Chemistry.FarmSupply").GetField("PlanCategory",flags).GetRawConstantValue()=="Farm" &&
            (string)T("Chemistry.FarmSupply").GetField("PlanSection",flags).GetRawConstantValue()=="farming",
            "advanced farm belongs beside FarmStation");
        Check((string)Call("StarGatePlan","Category","PuddingStarFreight")=="Conveyance" &&
            (string)Call("StarGatePlan","Section","PuddingStarFreight")=="conveyancestructures" &&
            (string)Call("StarGatePlan","Category","PuddingStarGate")=="Equipment","only freight moves to shipping");
        foreach(string shortcut in new[]{"PuddingAlgaeReactor","PuddingAdvancedFarmStation","PuddingStarFreight","PuddingStarGate"})
            Check((bool)Call("SlimeBuildMenu","IsFacility",shortcut),"Slime menu shortcut "+shortcut);
        var fixtures=(string[])Get("SlimeFacilityPages","Fixtures");
        var notes=(Dictionary<string,string>)Get("DewBook","Notes");
        var inletNote=notes["MicrobeMusher"];
        Check(inletNote.StartsWith(english?"• The white inlet":"• 右下白口") &&
            inletNote.Contains(english?"Water or Mucin":"清水或粘蛋白") && inletNote.Contains("[TenderCan]") && inletNote.Contains("[SlimeJelly]"),
            "musher inlet before both recipes");
        Check((string)Call("SlimeFacilityPages","Heading","Kiln")== (english?"Slime Recipes":"史莱姆配方") && ((string)Call("SlimeFacilityPages","Heading","MicrobeMusher")).Contains(english?"White Liquid Inlet":"液体白口") &&
            (string)Call("SlimeFacilityPages","Heading","CookingStation")==(english?"Slime Recipes":"史莱姆配方"),"musher inlet heading only");
        var inletHint=(string)Call("MusherPlumbing","WithInletHint","original");
        Check(inletHint.StartsWith("original") && inletHint.Contains(english?"white inlet":"右下白口") &&
            inletHint.Contains(english?"stop delivering":"不再搬运") && inletHint==(string)Call("MusherPlumbing","WithInletHint",inletHint),
            "musher optional pipe hint preserves original and appears once");
        var portalNote=notes["PuddingStarGate"];
        Check(portalNote.Contains("5×4") && portalNote.Contains(english?"60 s cooldown":"60 秒冷却") &&
            portalNote.Contains(english?"leaves and re-enters":"离开门区再进入") &&
            portalNote.Contains(english?"one-way travel":"单向输送"),"portal return protection and one-way setup");
        var powerIds=BlastFacilities(mod);
        Check(fixtures.Length==18+powerIds.Length && fixtures.Contains("PuddingStarGate") && fixtures.Contains("PuddingStarFreight") && fixtures.Distinct().Count()==fixtures.Length &&
            !fixtures.Contains("PuddingPopDish") && fixtures.Contains("PuddingTradeStation") && powerIds.All(fixtures.Contains),
            "ground facilities, ruins and installed power buildings");
        var popEntry=species.Cast<object>().Single(s=>Field(s,"Key")=="Pop");
        Check(Field(popEntry,"Name")==(english?"Creeper Slime":"苦力怕史莱姆"),"Creeper Slime localized name with legacy species key");
        Check(fixtures.Contains("PuddingLightningRod") && notes["PuddingLightningRod"].Contains("[PopSlime]") &&
            notes["PuddingLightningRod"].Contains("100") && notes["PuddingBigButton"].Contains("[LightningRod]"),"rod and button links");
        Check((int)Get("StaticCharge","Capacity")==100 && (int)Get("StaticCharge","Radius")==4 &&
            (float)Get("StaticCharge","Windup")==2f,"static charge settings");
        Check((int)Get("LightningRod","Capacity")==10 && notes["PuddingLightningRod"].Contains("10") &&
            (notes["PuddingLightningRod"].Contains("红转绿") || notes["PuddingLightningRod"].Contains("red to green")),
            "rod storage and trigger instructions");
        string popSource=(string)Call("SlimeEggGuide","Source",popEntry);
        Check(!popSource.Contains("PopDish") && !popSource.Contains("防爆培养") && !popSource.Contains("Blastproof") &&
            popSource.Contains("[BlazingSteelSlimeCrystal]") && popSource.Contains("[PulseReactor]") &&
            popSource.Contains("[TNT]") && popSource.Contains("10 kg") && popSource.Contains("50") &&
            !popSource.Contains("BlastGenerator"),"pulse crystal source and pity rule");
        var cultureNote=notes["PuddingPulseReactor"];
        Check(cultureNote.Contains("[PopSlimeCrystal]") && cultureNote.Contains("[BlazingSteelSlimeCrystal]") &&
            cultureNote.Contains("2%") && cultureNote.Contains("10 kg") && cultureNote.Contains("480 W"),"pulse culture notes");
        foreach(var id in powerIds.Where(id=>id.EndsWith("Generator")))
            Check(!notes[id].Contains("SlimeCrystal]") && !notes[id].Contains("2%") && notes[id].Contains(id.Contains("Royal")?"5×5":"3×3") &&
                notes[id].Contains(id.Contains("Royal")?"13×13":"11×11") && notes[id].Contains("160 kg") &&
                notes[id].Contains("2×1") && notes[id].Contains(english?"right tile":"右格") &&
                notes[id].Contains(english?"left flywheel":"左侧飞轮"),"generator footprint, wiring and no crystal slot "+id);
        if(powerIds.Contains("PuddingTntDispenser")){
            var description=notes["PuddingTntDispenser"];
            Check(description.Contains(english?"1–20":"1～20"),"TNT per launch guide");
            Check(description.Contains(english?"midair":"仍在空中") && description.Contains(english?"lands on a solid tile":"落在实心格上"),"launcher fuse and chain protection guide");
            var launcherType=T("TntDispenser");
            Check(launcherType.GetInterfaces().Any(t=>t.Name=="IMultiSliderControl") &&
                !launcherType.GetInterfaces().Any(t=>t.Name=="ISingleSliderControl"),"one two-row launcher panel");
            var launcher=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(launcherType);
            var rows=(Array)launcherType.GetProperty("sliderControls").GetValue(launcher);
            Check(rows.Length==2 && ReferenceEquals(rows.GetValue(0),launcher),"range above count");
            var batchControl=rows.GetValue(1);
            var batchType=batchControl.GetType();
            float BatchValue(string method)=>(float)batchType.GetMethod(method).Invoke(batchControl,new object[]{1});
            Check(BatchValue("GetSliderMin")==1 && BatchValue("GetSliderMax")==20 && BatchValue("GetSliderValue")==1,"TNT count bounds");
            launcherType.GetField("target",flags).SetValue(launcher,3);
            batchType.GetMethod("SetSliderValue").Invoke(batchControl,new object[]{6.8f,1});
            Check(BatchValue("GetSliderValue")==7 && (int)launcherType.GetField("target",flags).GetValue(launcher)==3,"independent integer count");
            for(int count=1;count<=20;count++){
                batchType.GetMethod("SetSliderValue").Invoke(batchControl,new object[]{(float)count,1});
                string tip=(string)batchType.GetMethod("GetSliderTooltip").Invoke(batchControl,new object[]{1});
                int width=count<2?3:count<4?5:count<8?7:count<16?9:11;
                Check(tip.Contains((english?"Below ":"低于 ")+Math.Max(100,count*10)+" kg"),"dispenser refill threshold "+count);
                Check(tip.Contains((count*10)+" kg") && tip.Contains(width+"×"+width) &&
                    tip.Contains((width+2)+"×"+(width+2)),"dynamic blast collection area "+count);
            }
            Check(description.Contains("160 kg") && description.Contains(english?"independently":"独立收集"),"TNT multi-generator guide");
            Check(description.Contains(english?"Auto-Sweepers":"自动清扫器") && description.Contains(english?"Duplicants":"复制人"),"TNT loading instructions");
            Check(description.Contains("120 W") && description.Contains("10 kg") &&
                description.Contains("200 kg") && description.Contains(english?"red-to-green":"由红转绿"),
                "TNT dispenser inventory, signal and power");
        }
        foreach(var id in fixtures) Text(notes[id],id);
        var targets=new HashSet<string>(fixtures){"PuddingPulseReactor","PuddingTNT"};
        foreach(var s in species) {
            targets.Add((string)s.GetType().GetProperty("Id").GetValue(s));
            targets.Add((string)s.GetType().GetProperty("Egg").GetValue(s));
        }
        foreach(var m in (Array)Get("SlimeGuide","Materials")) targets.Add(Field(m,"Id"));
        foreach(var id in ((Dictionary<string,string>)Get("SlimeGuide","Foods")).Keys) targets.Add(id);
        foreach(var id in (string[])Get("SlimeElementGuide","Ids")) targets.Add(id);
        foreach(var alias in ((Dictionary<string,string[]>)Get("DewBook","Aliases")).Keys) targets.Add("Pudding"+alias);
        // This loose chemical has its own page generated by ValeChemBook.
        string solderFlux=(string)Get("BionicParts","Flux");
        Check(solderFlux=="PuddingFlux","welding and chemical page share the same soldering flux ID");
        targets.Add(solderFlux); targets.Add((string)Get("FoamMatter","Foam"));
        targets.Add((string)Get("FruitPrep","Shell"));
        void ValidateLinks(string raw){
            foreach(System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(raw,@"\[([A-Za-z0-9_]+)\]"))
                Check(targets.Contains("Pudding"+match.Groups[1].Value),"unknown guide target "+match.Value);
        }
        ValidateLinks(cultureNote);
        foreach(var s in species) foreach(var method in new[]{"Hatch","Source","Handling"})
            ValidateLinks((string)Call("SlimeEggGuide",method,s));
        {
            Check((float)Get("ValeRules","BerryCycles")==3f && (int)Get("ValeRules","BerryYield")==1,
                "one Bubbleberry cluster per three cycles in darkness");
            Check((float)Get("CoconutTree","WaterKg")==40f && (float)Get("CoconutTree","SandKg")==10f &&
                (int)Get("CoconutTree","Cluster")==3 && (float)Get("CoconutTree","First")==16f &&
                (float)Get("CoconutTree","Fruit")==6f,"palm irrigation, fertilizer, cluster and regrowth");
            Check((float)Get("LemonRules","NutrientKg")==20f && (float)Get("LemonRules","SulfurKg")==5f &&
                ((Array)Get("LemonRules","Sites")).Length==5 && (float)Get("LemonRules","FruitTime")==3000f,
                "lemon inputs per trunk and five independent fruit sites");
            var pod=T("PuddingPuffpodConfig");
            var cultivation=new object[]{null};
            pod.GetMethod("ResolveCultivation",flags).Invoke(null,cultivation);
            object Pod(string field)=>cultivation[0].GetType().GetField(field,flags).GetValue(cultivation[0]);
            Check((float)Get("PuddingPuffpodConfig","SeaKg")==40f && (float)Pod("Seconds")==2400f &&
                (int)Pod("Kilograms")==40 && (int)Pod("SeedCount")==1 && Pod("SeedMode").ToString()=="Harvest",
                "Puffpod irrigation, fiber yield, and single native seed roll");
            string tuber=(string)Get("ValeRules","Tuber");
            Check((bool)Get("ValeRules","TuberReady") && (float)Get("ValeRules","TuberShelfCycles")==0 &&
                (int)Get("ValeRules","TuberKcal")==800,"nonperishable starter tuber");
            var starts=new[]{"Blue","Verdant","Mud","Frost","Amber","Tidal"};
            var places=english?new[]{"Sandstone","Forest","Swamp","Ice Caves","Garden","Beach"}:
                               new[]{"砂岩","森林","沼泽","冰洞","花园","海滩"};
            string starterLine=english?"A starter Slime":"开局的初始史莱姆";
            Check(T("ResearchHints").GetMethod("WithSource",flags)!=null,"research tooltip source label");
            var icons=(HashSet<string>)Get("SlimeUnlockRibbon","Items");
            Check(icons.Count==47 && icons.Contains("PuddingAlgaeReactor") && icons.Contains("PuddingStarGate") && icons.Contains("PuddingStarFreight") && icons.Contains("PuddingSuperWire") && icons.Contains("PuddingSuperBridge") && icons.Contains("PuddingSuperTransformer") && icons.Contains("PuddingPulseReactor") && BlastFacilities(mod).All(icons.Contains) && icons.Contains("PuddingLightningRod") && !icons.Contains("PuddingPopDish") && icons.Contains("PuddingGasReactor"),"all research unlocks covered");
            foreach(string item in icons){
                var shortText=(string)Call("ResearchHints","Summary",item);
                Text(shortText,"brief tooltip "+item);
                string sourceTag=english?"<color=#FA5296>Slime</color> mod content":"<color=#FA5296>《史莱姆》</color> 模组内容";
                foreach(string suffix in new[]{"","\n\nDLC"}){
                    var brief=(string)Call("ResearchHints","ReplaceEffect","Name\nLong"+suffix,"Long",shortText);
                    var labelled=(string)Call("ResearchHints","WithSource",brief);
                    Check(labelled=="Name\n"+shortText+suffix+"\n\n"+sourceTag &&
                        (string)Call("ResearchHints","WithSource",labelled)==labelled,"unique source "+item);
                }
                Check(shortText.Split('\n').All(line=>line.Length<=(english?105:28)),"short research paragraphs "+item);
                string full="Localized name\nLong effect\nSecond line\nDLC";
                Check((string)Call("ResearchHints","ReplaceEffect",full,"Long effect\nSecond line",shortText)==
                    "Localized name\n"+shortText+"\nDLC","preserve research name and DLC "+item);
            }
            Check(!(bool)Call("SlimeUnlockRibbon","Owns","PetroleumGenerator") &&
                !(bool)Call("SlimeUnlockRibbon","Owns","PuddingUnknownItem"),"exclude vanilla and unrelated research icons");
            Check(Call("ResearchHints","Summary","PetroleumGenerator")==null &&
                (string)Call("ResearchHints","ReplaceEffect","original","missing","short")=="original","preserve unrelated tooltips");
            var royalPoint=(string)Call("ResearchHints","Summary","PuddingRoyalResearch");
            Check(royalPoint==(english
                ? "Earned at the Slime Research Station to unlock royal technologies.\nHelp the Princess reunite with her mother to receive a gift from the royal family."
                : "在史莱姆研究台获得，用于解锁皇族科技。\n帮助公主殿下和母亲团聚，便可得到皇室的赠礼"),"royal point shows the reunion condition on its own line");
            var still=(string)Call("ResearchHints","Summary","PuddingDistiller");
            Check(still.Contains("\n\n") && still.Contains(english?"solvent":"溶剂") && !still.Contains("kg") &&
                !still.Contains("°C"),"distiller states its function, separate recovery paragraph");
            Check(((string)Call("ResearchHints","Summary","PuddingWineCask")).Contains(english?"Cellar Reserve":"珍品窖藏"),"cask purpose");
            string caskInfo=(string)T("Chemistry.CellarBuildings").GetProperty("CaskInfo",flags).GetValue(null);
            Check(caskInfo.Contains(english?"50 cycles":"50 周期") && caskInfo.Contains(english?"Cellar Reserve":"珍品窖藏"),"cask inspection retains aging period");
            foreach(var kind in (Array)Get("Species","Creatures")){
                string key=Field(kind,"Key");
                int b=Array.IndexOf(starts,key);
                string detail=(string)Call("SlimeBook","Introduction","Pudding"+key+"Slime");
                Text(detail,"creature introduction "+key);
                ValidateLinks(detail);
                string[] lines=detail.Split('\n');
                Check(lines.Count(x=>x.Contains(starterLine))==(b>=0?1:0),"starter line count "+key);
                if(b>=0)Check(lines.Last().Contains(places[b]) &&
                    lines.Last().Contains("[Vale]")==(b<2),"starting biome "+key);
                Check((bool)kind.GetType().GetMethod("Edible").Invoke(kind,new object[]{tuber})==(b>=0),"tuber diet "+key);
                string last=(string)Call("SlimeBook","DeathProducts","Pudding"+key+"Slime");
                Text(last,"drops "+key);
                ValidateLinks(last);
                var linesOfLoot=last.Split('\n');
                int total=key=="Bubble"?50:100;
                string gel=key=="Bubble"?"FoamGel":key=="Cat"?"TenderGel":key=="Pudding"?"CaramelGel":key=="BlazingSteel"?"RefinedGel":"SlimeGel";
                string core=(string)kind.GetType().GetProperty("Core").GetValue(kind);
                string eggKey=key=="ChargedPop"?"Pop":key;
                Check(!detail.Contains(" kg ") && linesOfLoot.Length==3 && linesOfLoot[0].StartsWith(english?"Hatchling":"幼崽") &&
                    linesOfLoot[0].Contains("10 kg") && linesOfLoot[0].Contains("["+gel+"]") && !linesOfLoot[0].Contains("Core]"),
                    "compact hatchling drops "+key);
                Check(linesOfLoot[1].StartsWith(english?"Adult":"成体") && linesOfLoot[1].Contains(total+" kg") &&
                    (core==null ? key=="Pudding" && linesOfLoot[1].Contains(english?"no core":"无核心") && !last.Contains("Core]") :
                    linesOfLoot[1].Contains("["+core.Substring("Pudding".Length)+"]") && linesOfLoot[1].Contains("10 kg")),"adult total and core "+key);
                string split=(string)Call("SlimeBook","SplitProducts",kind);
                Check(linesOfLoot[2]==split && split.Contains("["+eggKey+"SlimeCrystal]") && split.Contains("10 kg") &&
                    split.Contains("["+gel+"]") && split.Contains(english?"split":"分裂"),"one conditional split and remaining gel "+key);
                int cases=(key=="Experiment" || key=="Starlight")?1:4;
                var remains=kind.GetType().GetMethod("Remains");
                var phaseType=remains.GetParameters()[2].ParameterType;
                for(int i=-1;i<=cases;i++){
                    var loot=remains.Invoke(kind,new object[]{i<0,i>0,Enum.Parse(phaseType,i>0?"Splitting":"Growing"),Math.Max(i,0)});
                    int Kg(string field)=>(int)loot.GetType().GetField(field).GetValue(loot);
                    Check(Kg("Eggs")==Math.Max(i,0) && Kg("Core")==(i<0 || core==null?0:10) &&
                        Kg("Eggs")*10+Kg("Core")+Kg("Gel")==(i<0?10:total),"drop accounting "+key+" "+i);
                }
                if(key=="Lightning"){
                    Check(((string)Call("SlimeEggGuide","Name",kind)).Contains(english?"Lightning Slime Egg":"闪电史莱姆蛋") &&
                        ((string)Call("SlimeEggGuide","Source",kind)).Contains(english?"split":"分裂"),"lightning egg source");
                    var charging=(string)Call("SlimeBook","Special",kind);
                    Check(charging.Contains(english?"480 W":"480 瓦") && charging.Contains(english?"48 kcal/s":"48 千卡")
                        && charging.Contains("85%"),"nighttime charge and morning threshold");
                    Check((float)Get("VoltRules","Watts")==480 && (float)Get("VoltRules","JPerKcal")==10 &&
                        (float)Get("VoltRules","Output")==400 && (float)Get("VoltRules","Period")==2,"charging and button ratings");
                    float Request(float cal)=>(float)Call("VoltRules","Demand",cal,2500000f);
                    float Credit(float watts)=>(float)Call("VoltRules","Calories",watts);
                    Check(Request(0)==480 && Credit(480)==9600 && Credit(0)==0,"200 ms powered and unpowered charge");
                    Check(Request(2500000)==0 && Request(2500001)==0 && Request(2499000)==50 &&
                        Credit(Request(2499000))==1000,"limit final charge to remaining capacity");
                    float energyCal=104800f,joules=0;
                    for(int tick=0;tick<249;tick++){
                        float draw=Request(energyCal);
                        joules+=draw*.2f;
                        energyCal+=Credit(draw);
                    }
                    Check(energyCal==2495200 && Request(energyCal)==240,"half tick remaining after 49.8 seconds");
                    float tail=Request(energyCal);
                    Check(energyCal+Credit(tail)==2500000 && joules+tail*.2f==23952,"recover 2395.2 kcal for 23.952 kJ");
                }
            }
            foreach(string royal in new[]{"Princess","Queen"}){
                string detail=(string)Call("SlimeBook","Introduction","Pudding"+royal+"Slime");
                Text(detail,"royal introduction "+royal);
                ValidateLinks(detail);
                string last=(string)Call("SlimeBook","DeathProducts","Pudding"+royal+"Slime");
                ValidateLinks(last);
                Check(last.Contains(royal=="Queen"?"400 kg":"100 kg") && last.Contains((royal=="Queen"?"390":"90")+(english?" kg of ":" kg ")+"[RoyalGel]") && last.Contains("[RainbowCore]") &&
                    !detail.Contains(starterLine) && last.Contains("10 kg") && !last.Contains(english?"split":"分裂"),"royal loot without fission "+royal);
            }
            foreach(string other in new[]{"Hatch","PuddingBlueSlimeBaby","PuddingBlueSlimeCrystal"})
                Check((string)Call("SlimeBook","Introduction",other)=="","no duplicate introduction "+other);
        }
        foreach(string id in fixtures) ValidateLinks(notes[id]);
        var benchNote=notes["PuddingSlimeWorkbench"];
        Check(benchNote.Contains("[Flux]") && !benchNote.Contains("[SlimeGel]") && benchNote.Contains("[Nitrogen]"),
            "titanium station links to flux and nitrogen");
        foreach(var part in (Array)Get("RocketSpecs","Parts")) Text(notes[Field(part,"Id")],"rocket note");
        foreach(var part in (Array)Get("RocketSpecs","Parts"))
            foreach(var field in new[]{"Name","Effect"})Text(Field(part,field),"rocket "+field);
        Check((string)Get("BottledCluster","Title")==(english?"A Cluster in a Bottle":"瓶中星群"),"collectible name");
        Check((string)Get("ClusterReceipt","Title")==(english?"Buy the Whole Universe!":"买下整个宇宙！"),"achievement title");
        Check(((string)Get("ClusterReceipt","Task")).Contains(" 888,888 ") &&
            ((string)Get("BottledCluster","Offer")).Contains(" 888,888 "),"same shop and goal price");
        Check(((string)Get("BottledCluster","Display")).Contains("+240") &&
            ((string)Get("BottledCluster","Display")).Contains("10"),"pedestal decor");
        Check((string)Get("SlimeAchievements","Unknown")== (english?"?":"？"),"secret placeholder");
        Check((string)Get("FamilyAchievement","Title")== (english?"A Family Reunited":"母女团圆"),"unlocked title");
        Text((string)Get("FamilyAchievement","Description"),"unlocked description");
        foreach(bool mother in new[]{false,true})
        {
            string wreck=mother?"PuddingPrincessSatelliteLarge":"PuddingPrincessWreck";
            Check((int)Call("PodLayout","Size",mother)==(mother?6:3),"royal landing footprint");
            Check((string)Call("PodLayout","Meteor",mother)==(mother?"PuddingPrincessSatelliteComet":"PuddingPrincessMeteor"),"royal approach");
            Check((string)Call("PodLayout","Wreck",mother)==wreck,"royal satellite");
            Check((int)Call("PodLayout","ExitHeight",wreck)==(mother?1:0),"exit follows saved prefab");
        }
        var goals=(Array)Call("SlimeGoal","Definitions");
        var ids=new HashSet<string>();
        foreach(var goal in goals)
        {
            Check(ids.Add(Field(goal,"Id")),"unique minor goal");
            Text(Field(goal,"Title"),"goal title");
            Text(Field(goal,"Detail"),"goal description");
        }
        Check(ids.Count==5 && !ids.Contains("PuddingRoyalReunion"),"five new small cards");
        foreach(string id in new[]{"PuddingMidCore","PuddingLightCore","PuddingHighCore","PuddingBasicCore","PuddingSteelCore","PuddingMetalFeed","PuddingFiberFeed","PuddingRainbowCore"})
            Check((bool)Call("SlimeGoal","IsIntermediate",id)==(id=="PuddingMidCore"||id=="PuddingLightCore"),"tier "+id);
        foreach(bool dupe in new[]{true,false}) foreach(float kcal in new[]{float.NaN,0f,1f})
            Check((bool)Call("SlimeGoal","AteDessert",dupe,kcal)==(dupe && kcal>0),"actual dessert consumption");
        Text((string)Get("PrincessTrigger","Scan"),"anomaly");
        foreach(var file in new[]{"Anomaly.webm","Anomaly_loop.webm","Anomaly.frames"})
        {
            var movie=(string)Call("SlimeText","Movie",Path.GetFileNameWithoutExtension(file),Path.GetExtension(file));
            Check(movie.Contains("_en.")==english&&File.Exists(Path.Combine(directory,"movies",movie)),"movie "+movie);
        }
        Console.WriteLine("PASS selected language "+language+" in loaded assembly");
    }
    static void CheckSeedPackages(Assembly mod)
    {
        const BindingFlags f=BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        var supply=mod.GetType("Pudding.Slimes.SlimeSupplyPackages",true);
        object Field(object x,string name)=>x.GetType().GetField(name,f).GetValue(x);
        string Id(object x)=>(string)Field(Field(x,"Package"),"id");
        var offers=((Array)supply.GetField("All",f).GetValue(null)).Cast<object>().ToDictionary(Id);
        Check(offers.Count==15,"supplemental care package count and IDs");
        object For(string plant)=>supply.GetMethod("SeedFor",f).Invoke(null,new object[]{plant});
        void Seed(string plant,string id,int cycle){
            var offer=For(plant);
            Check(offer!=null && offer==offers[id],"planting stock "+id);
            Check((int)Field(offer,"Cycle")==cycle && (float)Field(Field(offer,"Package"),"quantity")==1f,
                "one planting item at cycle "+cycle+" "+id);
            Check(Field(offer,"Discovery")==null && Field(offer,"ResearchId")==null,"cycle only on all worlds "+id);
        }
        Seed("PuddingDewbell","PuddingDewbellSeed",15);
        Seed("PuddingGlowcap","PuddingGlowcapSeed",25);
        Seed("PuddingCoconutTree","PuddingCoconut",25);
        Seed("PuddingBubbleberryPlant","PuddingBubbleberryPlantSeed",30);
        Seed("PuddingLemonTree","PuddingLemonTreeSeed",35);
        Seed("PuddingPuffpod","PuddingPuffpodSeed",40);
        Check(For("PuddingStickyTuberPlant")==null && (float)Field(Field(offers["PuddingStickyTuber"],"Package"),"quantity")==3f,
            "wild tuber stays a food package");
        Check((string)Field(offers["PuddingGelstone"],"Discovery")=="PuddingGelstone","Gelstone still requires discovery");
        foreach(string id in new[]{"PuddingFlocculant","PuddingPlantFiber","PuddingBrewersYeast"})
            Check((string)Field(offers[id],"ResearchId")==(id=="PuddingBrewersYeast"?"PuddingBrewing":"PuddingBasicChemistry"),
                "non-seed tech still required "+id);
    }
    static void CheckPrintingPods(Assembly mod)
    {
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
        var type=mod.GetType("Pudding.Slimes.DewdropPods",true);
        var pink=(Func<string,bool>)type.GetMethod("PinkBanner",flags).CreateDelegate(typeof(Func<string,bool>));
        Check(pink("permit_pudding_dewdrop_telepad") && pink("permit_pudding_dewdrop_minipod") &&
            !pink(null) && !pink("DEFAULT_FACADE") && !pink("other_skin"),"pink banner only on Dewdrop pods");
        var panel=Assembly.Load("Assembly-CSharp").GetType("FacadeSelectionPanel",true);
        var toggles=panel.GetField("activeFacadeToggles",BindingFlags.Instance|BindingFlags.NonPublic).FieldType;
        Check(typeof(System.Collections.IDictionary).IsAssignableFrom(toggles) &&
            toggles.GetGenericArguments()[1].GetProperty("gameObject").PropertyType.FullName=="UnityEngine.GameObject",
            "facade toggle ribbon lookup");
        var start=(Func<string,bool,bool,string,string,bool>)type.GetMethod("StartWithPod",flags)
            .CreateDelegate(typeof(Func<string,bool,bool,string,string,bool>));
        foreach(var name in new[]{"PuddingDewdrop","PuddingDewdropClassic","PuddingTitanRemnant","PuddingDewdropRefuge",
            "PuddingTitaniumMoonlet","SwampMoonlet",null})
        foreach(var starting in new[]{false,true})
        foreach(var loaded in new[]{false,true})
        foreach(var id in new[]{"Headquarters","ExobaseHeadquarters",null})
        foreach(var saved in new[]{null,"","DEFAULT_FACADE","permit_pudding_dewdrop_telepad","other_skin"}){
            bool home=name=="PuddingDewdrop" || name=="PuddingDewdropClassic" || name=="PuddingTitanRemnant" || name=="PuddingDewdropRefuge";
            bool expected=home && starting && !loaded && id=="Headquarters" && string.IsNullOrEmpty(saved);
            Check(start(name==null?null:"expansion1::worlds/"+name,starting,loaded,id,saved)==expected,
                "starting pod only on new mod worlds, preserve saved skins and default reset");
        }

        var register=type.GetMethod("Register",flags);
        var catalogue=Activator.CreateInstance(register.GetParameters()[0].ParameterType);
        var ids=new List<string>{"permit_headquarters_ceres"};
        for(int i=0;i<2;i++){
            register.Invoke(null,new[]{catalogue});
            type.GetMethod("AddToCategory",flags).Invoke(null,new object[]{ids});
        }
        var items=(System.Collections.IList)catalogue.GetType().GetField("buildingFacades").GetValue(catalogue);
        Check(items.Count==2 && ids.Count==3 && ids[0]=="permit_headquarters_ceres","pod blueprints are additive and unique");
        foreach(object item in items){
            string Read(string name)=>(item.GetType().GetProperty(name)?.GetValue(item) ??
                item.GetType().GetField(name)?.GetValue(item))?.ToString();
            string prefab=Read("prefabId");
            Check(prefab=="Headquarters" || prefab=="ExobaseHeadquarters","only printing pods");
            string bank=prefab=="Headquarters"?"pudding_dewdrop_telepad":"pudding_dewdrop_minipod";
            Check(Read("id")=="permit_"+bank && ids.Contains(Read("id")) && Read("animFile")==bank+"_kanim","matching pod art and inventory");
            Check(Read("rarity")=="Universal" && !string.IsNullOrWhiteSpace(Read("name")) &&
                !string.IsNullOrWhiteSpace(Read("desc")),"free named pod blueprint");
        }
        Check(ids.Distinct().Count()==3 && ids.Contains("permit_pudding_dewdrop_telepad") &&
            ids.Contains("permit_pudding_dewdrop_minipod"),"both pod sizes in printing pod category");
        Console.WriteLine("PASS printing pod blueprints, manual selection and duplicate registration");
    }
    static void CheckKegControls(Assembly game,Assembly mod)
    {
        const BindingFlags instance=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
        const BindingFlags stat=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
        Type T(string name)=>mod.GetType("Pudding.Slimes.Chemistry."+name,true);
        object Empty(Type type)=>System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
        var keg=T("WineKeg");
        var k=Empty(keg);
        void Put(string field,object v)=>keg.GetField(field,instance).SetValue(k,v);
        bool Get(string key)=>(bool)keg.GetProperty(key,instance).GetValue(k);
        void Vent()=>keg.GetMethod("RequestVent",instance).Invoke(k,null);
        Put("batch",-1);Put("gas",.012d);Vent();
        Check(!Get("CanVent") && !Get("VentRequested"),"idle keg refuses vent");
        Put("batch",1);Put("gas",0d);Vent();
        Check(!Get("CanVent") && !Get("VentRequested"),"no empty vent");
        Put("gas",.0144d);Put("popped",true);Vent();
        Check(!Get("CanVent") && !Get("VentRequested"),"resealing cannot vent");
        Put("popped",false);
        Check(Get("CanVent"),"18% pressure accepts a cook request");
        Vent();Vent();
        Check(Get("VentRequested") && !Get("CanVent") && (int)keg.GetProperty("Job",instance).GetValue(k)==2,
              "one pending manual vent job");
        var route=keg.GetMethod("SetPipeMode",instance);
        Put("sending",true);route.Invoke(k,new object[]{true});
        Check(!Get("PipeMode"),"route locked while sending");
        Put("sending",false);Put("pipe",true);route.Invoke(k,new object[]{true});
        Check(Get("PipeMode"),"reselecting pipe preserves it");
        var other=Empty(keg);
        Check(!(bool)keg.GetProperty("PipeMode",instance).GetValue(other) &&
              !(bool)keg.GetProperty("VentRequested",instance).GetValue(other),"separate selection and vent requests");
        var pressure=T("KegPressure");
        int Percent(double gas)=>(int)pressure.GetMethod("Percent",stat).Invoke(null,new object[]{gas});
        Check(Percent(0)==0 && Percent(.0144)==18 && Percent(.063999)==79 &&
              Percent(.064)==80 && Percent(.079999)==99 && Percent(.08)==100,"meter does not round up across thresholds");
        var status=game.GetType("StatusItem",true);
        var item=Empty(status);
        status.GetField("tooltipText").SetValue(item,"hint");
        status.GetField("resolveStringCallback").SetValue(item,new Func<string,object,string>((s,o)=>"fermenting"));
        status.GetField("resolveTooltipCallback").SetValue(item,Delegate.CreateDelegate(typeof(Func<string,object,string>),
            pressure.GetMethod("ResolveTooltip",stat)));
        Check((string)status.GetMethod("GetTooltip").Invoke(item,new[]{k})=="hint","pressure guidance survives native title resolver");
        var finish=T("KegFinish");
        var target=Empty(finish);
        var bank=finish.GetField("overrideAnims",instance).FieldType.GetElementType();
        var cook=Array.CreateInstance(bank,1);
        var well=Array.CreateInstance(bank,1);
        finish.GetField("cooking",instance).SetValue(target,cook);
        finish.GetField("venting",instance).SetValue(target,well);
        foreach(int job in new[]{2,1,2,3}){
            finish.GetField("job",instance).SetValue(target,job);
            finish.GetMethod("SelectMotion",instance).Invoke(target,null);
            Check(ReferenceEquals(finish.GetField("overrideAnims",instance).GetValue(target),job==2?well:cook),"restore work anim for job "+job);
            if(job!=2)continue;
            var work=(Array)finish.GetMethod("GetWorkAnims",instance).Invoke(target,new object[]{null});
            var post=(Array)finish.GetMethod("GetWorkPstAnims",instance).Invoke(target,new object[]{null,true});
            object Hash(string s)=>Activator.CreateInstance(work.GetType().GetElementType(),new object[]{s});
            Check(work.Length==2 && post.Length==1 && work.GetValue(0).Equals(Hash("steam_out_pre")) &&
                  work.GetValue(1).Equals(Hash("steam_out_loop")) && post.GetValue(0).Equals(Hash("steam_out_pst")),"oil well pre/loop/post");
        }
        var gasOnly=T("KegVenting").GetMethod("GasOnly",stat);
        bool Shows(string s)=>(bool)gasOnly.Invoke(null,new[]{Activator.CreateInstance(gasOnly.GetParameters()[0].ParameterType,new object[]{s})});
        Check(Shows("gasframes copy") && Shows("co2_fx") && !Shows("tank") && !Shows("base") && !Shows("hammer"),"only native gas symbols");
        Console.WriteLine("PASS keg panel, pressure guidance, task switching and oil well animation");
    }
    delegate double FermentStep(double days,double budget,float temperature,double seconds,double vent,ref double done,ref double stored,out bool pop);
    static void CheckRecipeLayout(Assembly mod,object[] recipes,object[] frames,object royal)
    {
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Public;
        var grid=mod.GetType("Pudding.Slimes.CodexRecipeGrid");
        // The stock 248-wide ingredients row squeezes seven 48-wide icons into 35.4 each.
        int Columns(int count,int other)=>(int)grid.GetMethod("Columns",flags).Invoke(null,new object[]{count,other});
        int Count(object r,string side)=>((Array)r.GetType().GetField(side,flags).GetValue(r)).Length;
        int n=Count(royal,"ingredients");
        Check(n==7 && grid!=null && Columns(n,1)==4,"Royal chassis: seven icons must fit in two rows of four and three, not 248/7 per icon");
        var applies=grid.GetMethod("Applies",flags);
        bool Uses(object r)=>(bool)applies.Invoke(null,new[]{r});
        Check(!Uses(null) && frames.All(Uses) && frames.Where(x=>x!=royal).All(x=>Columns(Count(x,"ingredients"),1)==3),
            "codex 6/7 component chassis, both assembler pages");
        var tile=grid.GetMethod("Tile",flags);
        float rowHeight=(float)grid.GetField("RowHeight",flags).GetRawConstantValue();
        float cellWidth=(float)grid.GetField("CellWidth",flags).GetRawConstantValue();
        Check(rowHeight>=48+22+4 && cellWidth>=78 && 5*cellWidth+(float)grid.GetField("StationWidth",flags).GetRawConstantValue()+40<=548,"codex icon, label and station space");
        for(int count=1;count<=12;count++)
        for(int other=1;other<=12;other++){
            int cols=Columns(count,other),rows=(count+cols-1)/cols;
            Check(cols>=1 && cols<=4 && cols+Columns(other,count)<=5,"codex side width budget");
            float end=0;
            for(int i=0;i<count;i++){
                var args=new object[]{i,count,cols,null,null,null};
                tile.Invoke(null,args);
                float left=(float)args[3],right=(float)args[4],y=(float)args[5];
                Check(left>=-.0001f && right<=1.0001f && (right-left)*cols>.999f &&
                    (i%cols==0 || left>=end-.0001f) && Math.Abs(y-((rows-1)*.5f-i/cols)*rowHeight)<.001f,
                    "codex tiles keep order, row spacing and bounds");
                end=right;
            }
        }
        var cards=recipes.Where(Uses).ToArray();
        Check(cards.All(r=>Count(r,"ingredients")>=3 || Count(r,"results")>=3) && cards.Length>=5 && cards.Length<recipes.Length,
            "compact recipes retain the default layout");
        Console.WriteLine("PASS codex recipe layout: "+cards.Length+" long recipes, 144 input/output combinations, royal 4+3, Mk I-III 3+3");
    }
    static void CheckAssemblyPrefetch(Assembly mod,object[] recipes,object royal)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
        var machine=mod.GetType("Pudding.Slimes.SlimeAssemblyMachine",true);
        var native=machine.BaseType;
        var assembler=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(machine);
        var queue=new Dictionary<string,int>();
        native.GetField("recipeQueueCounts",flags).SetValue(assembler,queue);
        var list=Array.CreateInstance(royal.GetType(),1);
        list.SetValue(royal,0);
        native.GetField("recipe_list",flags).SetValue(assembler,list);
        var working=native.GetField("workingOrderIdx",flags);
        var prefetch=native.GetMethod("GetRecipePrefetchCount",flags);
        var limit=mod.GetType("Pudding.Slimes.AssemblySupply",true).GetMethod("Postfix",flags);
        int Supply(object recipe,int count,bool active=false){
            working.SetValue(assembler,active?0:-1);
            queue[(string)recipe.GetType().GetField("id",flags).GetValue(recipe)]=count;
            var args=new[]{assembler,recipe,prefetch.Invoke(assembler,new[]{recipe})};
            limit.Invoke(null,args);
            return (int)args[2];
        }
        Check(Supply(royal,1)==1,"one queued Royal chassis must request its ingredients");
        Check(Supply(royal,1,true)==0 && Supply(royal,2,true)==1,"already working chassis is not requested twice");
        foreach(var recipe in recipes)
            Check(Supply(recipe,0)==0 && Supply(recipe,1)==1 && Supply(recipe,3)==2,"assembler prefetch for each tier");
        Console.WriteLine("PASS assembly deliveries: 4 tiers, Royal queue, active order, cancellation and prefetch cap");
    }
    static void CheckPulseOrders(Assembly game,Assembly mod)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
        const string ns="Pudding.Slimes.Chemistry.",id="PuddingPulseReactor";
        var config=mod.GetType(ns+"PulseReactorConfig",true);
        var spec=mod.GetType(ns+"PulseOrder",true);
        var drive=mod.GetType(ns+"PulseDrive",true);
        var catalog=(Array)spec.GetField("Catalog",flags).GetValue(null);
        Check(config.BaseType.Name=="IBuildingConfig" && (string)config.GetField("ID").GetRawConstantValue()==id &&
              (int)config.GetField("Width",flags).GetRawConstantValue()==4 && (int)config.GetField("Height",flags).GetRawConstantValue()==3,
              "pulse reactor footprint");
        Check(catalog.Length==3 && mod.GetType(ns+"PulseFabricator",true).BaseType.Name=="ComplexFabricator","three electric pulse orders");
        var culture=mod.GetType(ns+"PulseCulture",true);
        var generator=mod.GetType("Pudding.Slimes.BlastGenerator",true);
        Check(mod.GetType(ns+"PulseFabricator",true).GetInterfaces().Any(t=>t.Name=="ISim200ms") && culture.GetInterfaces().Any(t=>t.Name=="ISaveLoadable"),
            "crystal culture simulation and save component");
        foreach(string field in new[]{"ordered","ticks"})
            Check(culture.GetField(field,flags).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"save culture "+field);
        Check(mod.GetType(ns+"PulseCultureScreen")==null && culture.GetFields(flags).All(f=>f.FieldType.Name!="ManualDeliveryKG") &&
              culture.GetFields(flags).Count(f=>f.FieldType.Name=="Storage")==2,"legacy slots only, no duplicate panel or delivery");
        Check(generator.GetField("order",flags)==null && generator.GetMethod("RefreshSlot",flags)==null &&
              generator.GetFields(flags).All(f=>f.FieldType.Name!="ManualDeliveryKG"),"generator no longer orders or converts eggs");
        var manager=game.GetType("ComplexRecipeManager",true);
        var db=manager.GetMethod("Get",flags).Invoke(null,null);
        object Get(object obj,string key)=>obj.GetType().GetField(key,flags)?.GetValue(obj) ?? obj.GetType().GetProperty(key,flags).GetValue(obj);
        object Recipe(string key)=>manager.GetMethod("GetRecipe").Invoke(db,new object[]{key});
        var set=Get(db,"preProcessRecipes");
        int Count()=>((System.Collections.IEnumerable)set).Cast<object>().Count(r=>
            ((System.Collections.IEnumerable)Get(r,"fabricators")).Cast<object>().Any(x=>x.ToString()==id));
        var alloy=mod.GetType("Pudding.Slimes.NeutronAlloy",true);
        var alloyEntry=alloy.GetMethod("Entry",flags).Invoke(null,null);
        Check((float)alloy.GetField("Overheat",flags).GetRawConstantValue()==2000f &&
            (float)Get(alloyEntry,"thermalConductivity")==2f,"neutron alloy thermal bonus and low conductivity");
        Check((float)Get(alloyEntry,"highTemp")==3573.15f &&
            (float)Get(alloyEntry,"radiationAbsorptionFactor")==.545f,"neutron alloy melting point and tungsten steel radiation factor");
        var names=new HashSet<string>();
        foreach(var order in catalog){
            spec.GetMethod("Register",flags).Invoke(order,null);
            var rec=Recipe(Get(order,"Id").ToString());
            var feed=(Array)Get(rec,"ingredients");
            var result=(Array)Get(rec,"results");
            string product=Get(result.GetValue(0),"material").ToString();
            Check(names.Add(product) && result.Length==2,"one distinct pulse product plus empty cells");
            float charge=product=="PuddingNeutronAlloy"?3f:1f;
            if(product=="PuddingNeutronAlloy"){
                var inputMass=feed.Cast<object>().ToDictionary(x=>Get(x,"material").ToString(),x=>(float)Get(x,"amount"));
                Check(inputMass.Count==4 && inputMass["PuddingTungstenSteel"]==700f &&
                    inputMass["Katairite"]==200f && inputMass["Diamond"]==100f,"neutron alloy feed");
                Check((float)Get(result.GetValue(0),"amount")==1000f && (float)Get(rec,"time")==300f &&
                    Get(rec,"description").ToString().Contains("2000"),"heat-resistant neutron alloy batch and tooltip");
            }
            Check(Get(feed.GetValue(feed.Length-1),"material").ToString()=="PuddingChargedBioBattery" &&
                (float)Get(feed.GetValue(feed.Length-1),"amount")==charge &&
                Get(result.GetValue(1),"material").ToString()=="PuddingBioBattery" &&
                (float)Get(result.GetValue(1),"amount")==charge,"pulse battery balance");
            Check(feed.Cast<object>().Take(feed.Length-1).Sum(x=>(float)Get(x,"amount"))==
                (float)Get(result.GetValue(0),"amount"),"pulse mass balance");
        }
        Check(Count()==3 && names.SetEquals(new[]{"PuddingTitaniumNitride","PuddingRoyalSolvent","PuddingNeutronAlloy"}),
            "three electric recipes");
        var crystal=spec.GetField("Culture",flags).GetValue(null);
        for(int n=0;n<2;n++)spec.GetMethod("Register",flags).Invoke(crystal,null);
        var job=Recipe(Get(crystal,"Id").ToString());
        var inputs=((Array)Get(job,"ingredients")).Cast<object>().ToDictionary(x=>Get(x,"material").ToString(),x=>(float)Get(x,"amount"));
        var resultItem=((Array)Get(job,"results")).Cast<object>().Single();
        Check(Count()==4 && inputs.Count==2 && inputs["PuddingBlazingSteelSlimeCrystal"]==1 && inputs["PuddingTNT"]==10 &&
            Get(resultItem,"material").ToString()=="PuddingPopSlimeCrystal" && (float)Get(resultItem,"amount")==1 &&
            !(bool)Get(resultItem,"storeElement") && (float)Get(job,"time")==4,"one live input and one charge per attempt");
        Check((int)Get(job,"sortOrder")>0 && Get(job,"nameDisplay").ToString()=="Custom" &&
            (string)Get(job,"customSpritePrefabID")=="PuddingPopSlimeCrystal" &&
            new[]{"培养苦力怕晶体","Culture Creeper Crystal"}.Contains((string)Get(job,"customName")),"culture recipe title and icon");
        var machine=mod.GetType(ns+"PulseFabricator",true);
        Check(!machine.GetInterfaces().Any(t=>t.Name=="ISim33ms"),"native pulse playback without frame stepping");
        var cyclesMethod=machine.GetMethod("ArcCycles",flags);
        var phaseMethod=machine.GetMethod("ArcPhase",flags);
        foreach(var pair in new[]{(30f,10),(40f,13),(300f,100)}){
            int loops=(int)cyclesMethod.Invoke(null,new object[]{pair.Item1});
            float PhaseAt(float progress)=>(float)phaseMethod.Invoke(null,new object[]{progress,loops});
            Check(loops==pair.Item2 && 72f*loops/pair.Item1>=23f && 72f*loops/pair.Item1<=24f,"electric cadence "+pair.Item1);
            Check(PhaseAt(0)==0 && PhaseAt(1)==0 && Math.Abs(PhaseAt(.5f/loops)-.5f)<.00001f,
                  "whole cycles and restored phase "+pair.Item1);
        }
        var queue=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(machine);
        var counts=new Dictionary<string,int>();
        var fab=game.GetType("ComplexFabricator",true);
        fab.GetField("recipeQueueCounts",flags).SetValue(queue,counts);
        var prefetch=mod.GetType(ns+"PulseCultureSupply",true).GetMethod("Postfix",flags);
        var stockTarget=mod.GetType(ns+"PulseStock",true).GetMethod("Target",flags);
        foreach(float held in new[]{0f,10f,90f,99.99f,100f,110f,186f,200f,201f})
            Check((float)stockTarget.Invoke(null,new object[]{held})==(held<100f?200f:held),"pulse TNT refill threshold "+held);
        string cultureId=(string)Get(job,"id");
        var decrement=fab.GetMethod("DecrementRecipeQueueCountInternal",flags);
        foreach(int n in new[]{0,1,2,99,-1}){
            counts[cultureId]=n;
            object[] args={queue,job,2};
            prefetch.Invoke(null,args);
            Check((int)args[2]==(n==0?0:1),"one culture fetch at a time "+n);
            if(n!=0){
                decrement.Invoke(queue,new object[]{job,true});
                Check(counts[cultureId]==(n<0?-1:n-1),"native success count "+n);
            }
        }
        object[] normal={queue,Recipe(Get(catalog.GetValue(0),"Id").ToString()),2};
        prefetch.Invoke(null,normal);
        Check((int)normal[2]==2,"electric prefetch unchanged");
        Console.WriteLine("PASS pulse culture: native fourth recipe, single charge, finite and infinite counts");
        var chain=mod.GetType("Pudding.Slimes.BlastWorld",true).GetMethod("CanChainFromStorage",flags);
        bool Exposed(string name)=>(bool)chain.Invoke(null,new[]{Activator.CreateInstance(
            chain.GetParameters()[0].ParameterType,new object[]{name})});
        Check(!Exposed(id) && Exposed("StorageLocker") && Exposed("PuddingTntDispenser"),"sealed pulse orders only");

        // Anonymous material arrays from another registry test, never shipped as a recipe.
        var fixture=Recipe("PuddingPrepTable_I_PuddingCoconut_O_PuddingCoconutMeat_PuddingCoconutShell");
        var input=(Array)Get(fixture,"ingredients");
        var output=(Array)Get(fixture,"results");
        object Make(int mode,float cost,Array feed,Array products,float time=3f)=>
            Activator.CreateInstance(spec,flags,null,new object[]{Enum.ToObject(drive,mode),cost,feed,products,time,"test"},null);
        bool Reject(int mode,float cost,Array feed,Array products,float time=3f)
        {
            try{Make(mode,cost,feed,products,time);return false;}
            catch(TargetInvocationException ex) when(ex.InnerException is ArgumentException){return true;}
        }
        Check(Reject(2,1,input,output) && Reject(1,.5f,input,output) && Reject(1,1,null,output) &&
            Reject(0,1,input,null) && Reject(0,1,input,output,0),"drive, cell count, feed, result and duration guarded");
        for(int mode=0;mode<2;mode++){
            foreach(float cost in new[]{-1f,0,float.PositiveInfinity,float.NaN})
                Check(Reject(mode,cost,input,output),"reject invalid pulse consumption");
            bool electric=mode==1;
            float amount=electric?3f:2.5f;
            var order=Make(mode,amount,input,output);
            Check(Get(order,"Clip").ToString()==(electric?"pulse_arc":"pulse_blast"),"pulse animation follows order");
            var register=spec.GetMethod("Register",flags);
            register.Invoke(order,null);
            register.Invoke(order,null);
            var rec=Recipe(Get(order,"Id").ToString());
            Check(Count()==mode+2+catalog.Length && rec!=null && (float)Get(rec,"time")==3f,"pulse order native registration once");
            var ins=(Array)Get(rec,"ingredients");
            var outs=(Array)Get(rec,"results");
            bool Last(Array items,string material)=>Get(items.GetValue(items.Length-1),"material").ToString()==material &&
                (float)Get(items.GetValue(items.Length-1),"amount")==amount;
            Check(ins.Length==input.Length+1 && Last(ins,electric?"PuddingChargedBioBattery":"PuddingTNT"),"one matching energy source");
            Check(outs.Length==output.Length+(electric?1:0) && (!electric || Last(outs,"PuddingBioBattery")),"return only discharged cells");
            Check(Reject(1-mode,1,ins,output) && Reject(0,1,input,ins) && (!electric || Reject(1,1,outs,output)),"no double billing or extra returns");
            Check(spec.GetMethod("Find",flags).Invoke(null,new[]{rec})==null,"unlisted orders stay blocked");
        }
        Check(input.Length==1 && output.Length==2 && catalog.Length==3,"source orders and live catalog untouched");
    }

    static void CheckFruitPrep(Assembly game,Assembly mod)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Public;
        var manager=game.GetType("ComplexRecipeManager",true);
        var db=manager.GetMethod("Get",flags).Invoke(null,null);
        object Member(object obj,string field)=>obj.GetType().GetField(field)?.GetValue(obj) ?? obj.GetType().GetProperty(field).GetValue(obj);
        var set=Member(db,"preProcessRecipes");
        int Count()=>(int)set.GetType().GetProperty("Count").GetValue(set);
        int initial=Count();
        for(int pass=0;pass<2;pass++){
            mod.GetType("Pudding.Slimes.FruitPrep",true).GetMethod("Register",flags).Invoke(null,null);
            Check(Count()==initial+8,"fruit recipes, dishes and plant blend, repeat-safe");
        }
        object Recipe(string station,string input,string output,float seconds)
        {
            string id=station+"_I_"+input+"_O_"+output;
            var record=manager.GetMethod("GetRecipe").Invoke(db,new object[]{id});
            Check(record!=null && (float)Member(record,"time")==seconds,"recipe "+id);
            Check(((System.Collections.IList)Member(record,"fabricators"))[0].ToString()==station,"station "+id);
            return record;
        }
        float Qty(object r,string list,int i)=>(float)Member(((Array)Member(r,list)).GetValue(i),"amount");
        const string table="PuddingPrepTable";
        var config=mod.GetType("Pudding.Slimes.PrepTableConfig",true);
        Check(config.BaseType.Name=="IBuildingConfig" && (string)config.GetField("ID").GetRawConstantValue()==table,"prep building registration");
        Check((int)config.GetField("Width",flags).GetRawConstantValue()==3 &&
              (int)config.GetField("Height",flags).GetRawConstantValue()==2,"three by two kitchen footprint");
        Check(mod.GetType("Pudding.Slimes.PrepTable",true).BaseType.Name=="ComplexFabricator","prep order queue");
        var lemon=Recipe(table,"PuddingLemon","PuddingPeeledLemon_PuddingLemonPeel",4);
        var coconut=Recipe(table,"PuddingCoconut","PuddingCoconutMeat_PuddingCoconutShell",4);
        foreach(var r in new[]{lemon,coconut}){
            var old=((string)Member(r,"id")).Replace(table,"CraftingTable");
            Check(manager.GetMethod("GetRecipe").Invoke(db,new object[]{old})==null,"no duplicate workbench order "+old);
            Check(Member(r,"nameDisplay").ToString()=="IngredientToResult","prep recipe display");
        }
        foreach(var recipe in new[]{lemon,coconut})
            Check(Qty(recipe,"ingredients",0)==1 && Qty(recipe,"results",0)==1,"one fruit, one serving");
        Check(Qty(coconut,"results",1)==1 && Math.Abs(Qty(lemon,"results",1)-.2f)<1e-6,"shell and peel quantities");
        const string mix="PuddingBasicChemicalStation";
        var plant=Recipe("MilkPress","PuddingLemonPeel_PuddingPlantFiber_Water","PuddingPlantBlend",40);
        Check(Enumerable.Range(0,3).Select(i=>Qty(plant,"ingredients",i)).SequenceEqual(new float[]{2,38,60}) &&
            Qty(plant,"results",0)==100 && (bool)Member(((Array)Member(plant,"results")).GetValue(0),"storeElement"),
            "one 100 kg pipe-ready plant blend");
        Check(Math.Abs(10*Qty(lemon,"results",1)-Qty(plant,"ingredients",0))<1e-6,"ten peels per settling batch");
        foreach(var raw in new[]{"PuddingLemonPeel","PuddingPlantFiber"}){
            var removed=mix+"_I_"+raw+"_Ethanol_O_PuddingPlantOil";
            Check(manager.GetMethod("GetRecipe").Invoke(db,new object[]{removed})==null &&
                  manager.GetMethod("GetObsoleteRecipe").Invoke(db,new object[]{removed})==null,"retire direct oil "+raw);
        }
        const string gas="GourmetCookingStation",start="PuddingBerryJelly_ColdWheatSeed_SpiceNut_",end="_WormSuperFruit_Sucrose";
        var jelly=Recipe(gas,start+"PuddingBubbleberry_PuddingPeeledLemon"+end,"PuddingRainbowJelly",50);
        Check(Enumerable.Range(0,7).Select(i=>Qty(jelly,"ingredients",i)).SequenceEqual(new float[]{1,3,1,1,2,1,2}) &&
              Qty(jelly,"results",0)==1,"rainbow jelly quantities");
        foreach(string berry in new[]{"PuddingBubbleberry","PrickleFruit"}){
            string old=gas+"_I_"+start+berry+"_BeanPlantSeed"+end+"_O_PuddingRainbowJelly";
            Check(manager.GetMethod("GetRecipe").Invoke(db,new object[]{old})==null &&
                  manager.GetMethod("GetObsoleteRecipe").Invoke(db,new object[]{old})==jelly,"legacy queue "+berry);
        }
        var brewing=mod.GetType("Pudding.Slimes.Chemistry.BrewingGoods",true).GetMethod("Orders",flags);
        int beforeBrewing=Count();
        for(int pass=0;pass<2;pass++){
            brewing.Invoke(null,null);
            Check(Count()==beforeBrewing+13,"thirteen brewing recipes, repeat-safe");
        }
        var prepType=mod.GetType("Pudding.Slimes.PrepTable",true);
        var prep=prepType.GetMethod("Motion",flags);
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var machine=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(prepType);
        var native=prepType.BaseType;
        var startOrder=prepType.GetMethod("TransferCurrentRecipeIngredientsForBuild",hidden);
        Check(startOrder.DeclaringType==prepType && startOrder.GetBaseDefinition().DeclaringType==native,"native prep start hook");
        // Use the real order transition on one table, with an empty transfer list so this
        // offline check needs neither grid storage nor Unity objects. Leave recipes intact.
        void OperatorMode(object recipe,bool manual){
            var copy=typeof(object).GetMethod("MemberwiseClone",hidden).Invoke(recipe,null);
            var input=copy.GetType().GetField("ingredients");
            input.SetValue(copy,Array.CreateInstance(input.FieldType.GetElementType(),0));
            var recipes=Array.CreateInstance(copy.GetType(),1);
            recipes.SetValue(copy,0);
            native.GetField("recipe_list",hidden).SetValue(machine,recipes);
            native.GetField("workingOrderIdx",hidden).SetValue(machine,0);
            startOrder.Invoke(machine,null);
            Check((bool)Member(machine,"duplicantOperated")==manual,"operator mode "+Member(copy,"id"));
            if(!manual){
                native.GetMethod("UpdateChore",hidden).Invoke(machine,null);
                Check((bool)Member(machine,"HasWorker") && !(bool)Member(machine,"WaitingForWorker") &&
                    native.GetField("chore",hidden).GetValue(machine)==null,"no cook chore for juice");
            }
        }
        OperatorMode(lemon,true);
        void Press(string food,string output,float mass,string action){
            var order=Recipe(table,food+"_Water",output,10);
            Check(Qty(order,"ingredients",0)==1 && Qty(order,"ingredients",1)==mass &&
                  Qty(order,"results",0)==mass*2 && ((Array)Member(order,"results")).Length==1,"juice mass "+output);
            Check((bool)Member(((Array)Member(order,"results")).GetValue(0),"storeElement"),"buffered liquid "+output);
            Check((string)prep.Invoke(null,new[]{order})=="juice_"+action,"juice animation "+action);
            OperatorMode(order,false);
            OperatorMode(order,false);
            OperatorMode(coconut,true);
            OperatorMode(lemon,true);
        }
        Press("PuddingPeeledLemon","PuddingLemonPulp",.8f,"lemon");
        Press("PuddingBubbleberry","PuddingBubbleberryPulp",1,"berry");
        Press("PuddingCoconutMeat","PuddingCoconutJuice",2,"coconut");
        Press("ColdWheatSeed","PuddingWort",1,"wheat");
        foreach(string old in new[]{"MilkPress_I_PuddingLemon_O_PuddingLemonPulp","MilkPress_I_PuddingPeeledLemon_O_PuddingLemonPulp",
            "MilkPress_I_PuddingBubbleberry_O_PuddingBubbleberryPulp","PuddingFermentationKeg_I_ColdWheatSeed_Water_PuddingBrewersYeast_O_PuddingWineWheat"})
            Check(manager.GetMethod("GetRecipe").Invoke(db,new object[]{old})==null &&
                  manager.GetMethod("GetObsoleteRecipe").Invoke(db,new object[]{old})==null,"retired "+old);
        foreach(string dish in new[]{"PuddingDish","PuddingAdvancedDish"}){
            var isolated=Recipe(dish,"PuddingGlowcapCrown_PuddingBasicNutrient","PuddingBrewersYeast",dish=="PuddingDish"?600:300);
            Check(Qty(isolated,"ingredients",0)==1 && Qty(isolated,"ingredients",1)==1 && Qty(isolated,"results",0)==2 &&
                  ((Array)Member(isolated,"results")).Length==1,"2 kg yeast, no byproduct");
        }
        var ale=Recipe("PuddingFermentationKeg","PuddingWort_PuddingBrewersYeast","PuddingWineWheat",12);
        Check(Qty(ale,"ingredients",0)==10 && Qty(ale,"ingredients",1)==.1f && Qty(ale,"results",0)==10,"wort only, no extra water");
        var port=mod.GetType("Pudding.Slimes.PrepLiquidPorts",true);
        object inlet=port.GetField("Port",flags).GetValue(null),outlet=port.GetField("Outlet",flags).GetValue(null);
        Check(Convert.ToInt32(Member(inlet,"x"))==1 && Convert.ToInt32(Member(inlet,"y"))==0 &&
              Convert.ToInt32(Member(outlet,"x"))==-1 && Convert.ToInt32(Member(outlet,"y"))==0,"opposite water and juice ports");
        var take=port.GetMethod("Take",flags);
        float Flow(string element,float packet,float need,float stored,float room)=>(float)take.Invoke(null,new object[]{
            Enum.Parse(game.GetType("SimHashes",true),element),packet,need,stored,room});
        Check(Flow("Water",10,.8f,0,10)==.8f && Flow("Water",10,2,.25f,4)==1.75f &&
              Flow("Water",.2f,2,0,5)==.2f && Flow("Water",10,2,0,.1f)==.1f &&
              Flow("Water",10,0,0,4)==0 && Flow("Water",1,1,1,4)==0 &&
              Flow("DirtyWater",1,1,0,4)==0,"water inlet order / space / packet / wrong element");
        var rem=port.GetMethod("Remainder",flags);
        float Left(float kg,float sent)=>(float)rem.Invoke(null,new object[]{kg,sent});
        Check(Left(4,0)==4 && Left(4,1)==3 && Left(3,3)==0 && Left(Left(4,1),3)==0 && Left(2,2)==0,"green outlet blocked, partial, resume, empty");
        var setWine=mod.GetType("Pudding.Slimes.Chemistry.WineSet",true);
        Check((float)setWine.GetField("CaskKg",flags).GetRawConstantValue()==100f,"100 kg wine cask");
        foreach(float amount in new[]{.5f,1.6f,2,4,4.5f,99.5f,100f,999.5f,1000f}){
            int germs=1573,totalGerms=0,bottles=0;
            float left=amount;
            while(left>0){
                float kg=(float)setWine.GetMethod("Portion",flags).Invoke(null,new object[]{left});
                int ticks=(int)setWine.GetMethod("PortionGerms",flags).Invoke(null,new object[]{germs,kg,left});
                Check(kg>0 && kg==Math.Min(2f,left) && ticks>=0 && ticks<=germs,"bottle portion");
                left-=kg;germs-=ticks;totalGerms+=ticks;bottles++;
            }
            Check(totalGerms==1573 && left==0 && bottles==Math.Ceiling(amount/2),"bottle count and balance");
        }
        Console.WriteLine("PASS 4 juices, water intake, 2 yeast recipes, wort beer, 100 kg cask / 50 bottles, remainders and old 1000 kg batches");
        var wine=Recipe("PuddingFermentationKeg","PuddingLemonPulp_Sucrose_PuddingBrewersYeast","PuddingWineLemon",12);
        var blend=Recipe("PuddingFermentationKeg","PuddingBubbleberryPulp_PuddingLemonPulp_PuddingBrewersYeast","PuddingWineBlend",12);
        const string keg="PuddingFermentationKeg";
        var sparkling=Recipe(keg,"PuddingBubbleberryPulp_PuddingBrewersYeast","PuddingWineBerry",12);
        var young=Recipe(keg,"PuddingCoconutJuice_Sucrose_PuddingBrewersYeast","PuddingWineCoconut",12);
        Check(manager.GetMethod("GetRecipe").Invoke(db,new object[]{keg+"_I_PuddingCoconut_Sucrose_PuddingBrewersYeast_O_PuddingWineCoconut"})==null,"no whole fruit in wine");
        var recipes=new[]{sparkling,wine,young,ale,blend};
        var batchType=mod.GetType("Pudding.Slimes.Chemistry.KegBatch",true);
        var kegType=mod.GetType("Pudding.Slimes.Chemistry.WineKeg",true);
        var rules=mod.GetType("Pudding.Slimes.Chemistry.FermentRule",true);
        {
            var props=game.GetType("Sim+Cell+Properties",true);
            byte Barrier(string name)=>Convert.ToByte(Enum.Parse(props,name));
            bool OpenVent(bool space,byte mask)=>(bool)kegType.GetMethod("VentOpen",flags).Invoke(null,new object[]{space,mask});
            double KegFlow(bool space,byte mask,float pressure)=>(double)rules.GetMethod("VentFactor",flags).Invoke(null,new object[]{!OpenVent(space,mask),pressure});
            byte mesh=Barrier("SolidImpermeable"),airflow=(byte)(mesh|Barrier("LiquidImpermeable")|Barrier("Transparent"));
            foreach(byte mask in new byte[]{0,mesh,airflow}){
                Check(KegFlow(true,mask,1.99f)==1 && KegFlow(true,mask,2f)==.5 && KegFlow(true,mask,3f)==0,"keg vent pressure through open gas cells");
                Check(KegFlow(false,mask,0)==0 && KegFlow(true,(byte)(mask|Barrier("GasImpermeable")),0)==0,"keg liquid, solid or gas-tight barrier blocks vent");
            }
        }
        int Target(float v)=>(int)batchType.GetMethod("ClampKg",flags).Invoke(null,new object[]{v});
        double Days(double kg)=>(double)batchType.GetMethod("Days",flags).Invoke(null,new object[]{kg});
        object Resize(object r,int kg)=>batchType.GetMethod("Copy",flags).Invoke(null,new object[]{r,kg});
        double Remaining(double net,double d,double g,double budget)=>(double)rules.GetMethod("Remaining",flags).Invoke(null,new object[]{net,d,g,budget});
        float Balance(float a,float b)=>(float)kegType.GetMethod("Balance",flags).Invoke(null,new object[]{a,b});
        Check(kegType.GetInterfaces().Any(t=>t.Name=="ISingleSliderControl") &&
              Target(0)==10 && Target(10)==10 && Target(23.6f)==24 && Target(50)==50 && Target(100)==50,"10 to 50 kg slider and old saved value");
        Check(Days(10)==.8 && Days(25)==2 && Days(50)==4 && Days(75)==6 && Days(100)==8,"linear fermentation including legacy batches");
        float Bin(float stored)=>(float)batchType.GetMethod("Capacity",flags).Invoke(null,new object[]{stored});
        Check(Bin(0)==50.5f && Bin(50)==50.5f && Bin(75)==75 && Bin(101)==101,"yeast headroom and saved cargo");
        var wineInlet=kegType.GetField("Inlet",flags).GetValue(null);
        Check(Convert.ToInt32(Member(wineInlet,"x"))==-1 && Convert.ToInt32(Member(wineInlet,"y"))==0,"keg liquid input on lower left");
        var feeds=mod.GetType("Pudding.Slimes.Chemistry.KegFeed",true);
        var toHash=mod.GetType("Pudding.Slimes.Chemistry.WetIds",true).GetMethod("HashOf",flags);
        var getPart=feeds.GetMethod("Match",flags);
        var takeJuice=feeds.GetMethod("Intake",flags);
        string[] juiceIds={"PuddingBubbleberryPulp","PuddingLemonPulp","PuddingCoconutJuice","PuddingWort"};
        object FeedPart(object rec,string liquid)=>getPart.Invoke(null,new[]{rec,toHash.Invoke(null,new object[]{liquid})});
        float Feed(object rec,string id,float present=0,float room=50.5f,float packet=10,float dt=.2f)
            =>(float)takeJuice.Invoke(null,new object[]{FeedPart(rec,id),present,room,packet,dt});
        Check(Feed(null,juiceIds[0])==0 && Feed(wine,"Water")==0 && Feed(wine,"PuddingWineLemon")==0 &&
              Feed(wine,"PuddingBrewersYeast")==0 && Feed(wine,"Sucrose")==0 &&
              Feed(wine,juiceIds[1],0,50.5f,10,0)==0,"inactive and non-ingredient packets stay in the pipe");
        Check(Feed(wine,juiceIds[1])==2 && Feed(wine,juiceIds[1],8.5f)==.5f &&
              Feed(wine,juiceIds[1],9)==0 && Feed(wine,juiceIds[1],60)==0 &&
              Feed(wine,juiceIds[1],0,0)==0 && Feed(wine,juiceIds[1],0,.25f)==.25f &&
              Feed(wine,juiceIds[1],0,50.5f,.75f)==.75f,"flow rate, inventory, lowered target, free space and packet limit");
        float berryHeld=3f,lemonHeld=1f;
        berryHeld+=Feed(blend,juiceIds[0],berryHeld);
        lemonHeld+=Feed(blend,juiceIds[1],lemonHeld);
        var loadedBlend=Resize(blend,10);
        Check(Feed(loadedBlend,juiceIds[0],berryHeld)==0 && Feed(loadedBlend,juiceIds[1],lemonHeld)==2 &&
              Feed(loadedBlend,juiceIds[2])==0 && Feed(Resize(blend,50),juiceIds[0],berryHeld)==2,
              "one inlet, two saved quotas, reselect and resize");
        var needsType=feeds.GetMethod("Filter",flags).GetParameters()[0].ParameterType;
        var feedNeeds=(System.Collections.IDictionary)Activator.CreateInstance(needsType);
        object FeedTag(string value)=>Activator.CreateInstance(needsType.GetGenericArguments()[0],new object[]{value});
        foreach(string id in juiceIds.Concat(new[]{"Sucrose","PuddingBrewersYeast","Water"}))feedNeeds[FeedTag(id)]=1f;
        feeds.GetMethod("Filter",flags).Invoke(null,new object[]{feedNeeds,false});
        Check(feedNeeds.Count==7,"unconnected keg keeps bottle requests");
        feeds.GetMethod("Filter",flags).Invoke(null,new object[]{feedNeeds,true});
        Check(feedNeeds.Count==3 && feedNeeds.Contains(FeedTag("PuddingBrewersYeast")) && feedNeeds.Contains(FeedTag("Sucrose")) &&
              feedNeeds.Contains(FeedTag("Water")),"connected keg suppresses only four juice needs");
        // Verify the recipe objects actually registered with the native manager and alternate
        // between automatic juice and attended drinks on the same table.
        var menuType=mod.GetType("Pudding.Slimes.FruitKitchen",true);
        var ownsRecipe=mod.GetType("Pudding.Slimes.SlimeRecipeRibbon",true).GetMethod("Owns",flags);
        var drinkOrder=Recipe(table,"PuddingBubbleberry_Water","PuddingBubbleberryPulp",10);
        void DishOrder(string field,string id,string station,string inputs,float[] amounts,int portions,
            int seconds,int kcal,int quality,int days,string bank,string clip)
        {
            var r=Recipe(station,inputs,id,seconds);
            var meta=menuType.GetField(field,flags).GetValue(null);
            object ReadDish(string name)=>meta.GetType().GetField(name,hidden|BindingFlags.Public).GetValue(meta);
            Check((string)ReadDish("Id")==id && (string)ReadDish("Bank")=="pudding_item_"+bank+"_kanim" &&
                  (int)ReadDish("Kcal")==kcal && (int)ReadDish("Quality")==quality &&
                  (int)ReadDish("Days")==days && (int)ReadDish("Servings")==portions,"dish prefab "+id);
            var inputParts=(Array)Member(r,"ingredients");
            var outputParts=(Array)Member(r,"results");
            Check(inputParts.Length==amounts.Length && amounts.SequenceEqual(
                Enumerable.Range(0,inputParts.Length).Select(i=>Qty(r,"ingredients",i))),"dish portions and ingredient masses "+id);
            Check(outputParts.Length==1 && Qty(r,"results",0)==portions &&
                !(bool)Member(outputParts.GetValue(0),"storeElement"),"counted food drops, no outlet "+id);
            Check((bool)ownsRecipe.Invoke(null,new[]{r}) && !string.IsNullOrEmpty((string)Member(r,"description")) &&
                Member(r,"nameDisplay").ToString()==(clip==null?"Result":"IngredientToResult"),"recipe ribbon and display "+id);
            if(clip==null)return;
            Check((string)prep.Invoke(null,new[]{r})==clip,"drink motion "+id);
            OperatorMode(drinkOrder,false);
            OperatorMode(r,true);
            OperatorMode(coconut,true);
            OperatorMode(r,true);
            OperatorMode(drinkOrder,false);

            var supply=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(port);
            port.GetField("water",hidden).SetValue(supply,FeedTag("Water"));
            var delivery=(System.Collections.IDictionary)Activator.CreateInstance(needsType);
            foreach(var p in inputParts)delivery[Member(p,"material")]=Member(p,"amount");
            var filter=port.GetMethod("Filter",hidden|BindingFlags.Public);
            filter.Invoke(supply,new object[]{delivery});
            Check(delivery.Count==amounts.Length,"unconnected receives bottles "+id);
            port.GetField("connected",hidden).SetValue(supply,true);
            filter.Invoke(supply,new object[]{delivery});
            Check(!delivery.Contains(FeedTag("Water")) && delivery.Count==3 &&
                delivery.Contains(FeedTag("PuddingCoconutShell")) &&
                (float)delivery[FeedTag("PuddingLemonPulp")]==1.6f &&
                (float)delivery[FeedTag(clip=="juice_coconut"?"PuddingCoconutJuice":"PuddingBubbleberryPulp")]==amounts[0],
                "connected inlet retains juice bottles and one shell "+id);
        }
        DishOrder("Berries","PuddingAmberBerries","CookingStation","PuddingBubbleberry_PuddingCaramelGel",
            new float[]{1,5},1,20,2600,3,8,"amberberries",null);
        DishOrder("Coconut","PuddingCaramelCoconutCup",gas,"PuddingCoconutMeat_PuddingCoconutShell_PuddingCaramelGel",
            new float[]{1,1,5},1,30,3200,4,6,"caramelcoconutcup",null);
        DishOrder("Lemon","PuddingLemonCoconutDew",table,"PuddingCoconutJuice_PuddingLemonPulp_PuddingCoconutShell",
            new float[]{2.4f,1.6f,1},4,15,390,3,4,"lemoncoconutdew","juice_coconut");
        DishOrder("Fruit","PuddingFruitPunch",table,"PuddingBubbleberryPulp_PuddingLemonPulp_Water_PuddingCoconutShell",
            new float[]{2,1.6f,.4f,1},4,15,550,4,4,"fruitpunch","juice_berry");
        Check(Flow("Water",10,.4f,0,4)==.4f && Flow("Water",10,.4f,.4f,4)==0,"punch water stops at 400 g");
        Console.WriteLine("PASS FruitKitchen recipes, calories, shelf lives, portions, ribbon, operator switching, inlet and bottle filters");
        var wineOutlet=kegType.GetField("Outlet",flags).GetValue(null);
        Check(Convert.ToInt32(Member(wineOutlet,"x"))==1 && Convert.ToInt32(Member(wineOutlet,"y"))==0,"keg outlet");
        Check(Balance(100,0)==100 && Balance(100,3)==97 && Balance(97,97)==0 && Balance(75,2.5f)==72.5f,"keg pipe only removes accepted amount");
        foreach(int kg in Enumerable.Range(10,41)){
            Check(Math.Abs(Days(kg)-kg*.08)<1e-10,"duration "+kg);
            for(int kind=0;kind<5;kind++){
                object original=recipes[kind],r=Resize(original,kg);
                for(int j=0;j<4;j++){
                    float wanted=kind==4?(j<=1?kg/2f:0):kind!=j?0:kind==1||kind==2?kg*9/10f:kg;
                    float accepted=Feed(r,juiceIds[j],0,50.5f,50.5f,6);
                    Check(accepted==wanted && Feed(r,juiceIds[j],wanted)==0,"juice intake "+kg+"/"+kind+"/"+j);
                }
                float[] expected=kind==1||kind==2?new[]{kg*9/10f,kg/10f,kg/100f}:kind==4?new[]{kg/2f,kg/2f,kg/100f}:new[]{(float)kg,kg/100f};
                Check(!ReferenceEquals(r,original) && Member(original,"id").Equals(Member(r,"id")) &&
                    !ReferenceEquals(Member(original,"ingredients"),Member(r,"ingredients")) &&
                    ((Array)Member(r,"ingredients")).Length==expected.Length &&
                    expected.SequenceEqual(Enumerable.Range(0,expected.Length).Select(i=>Qty(r,"ingredients",i))) &&
                    Qty(original,"results",0)==10 && Qty(r,"results",0)==kg &&
                    Math.Abs(expected.Sum()-kg*1.01)<1e-5,"isolated ingredients and yield "+kind+"/"+kg);
            }
        }
        Console.WriteLine("PASS keg inlet, 5 wines x 41 fill targets x 4 liquids, quotas, partial packets, mismatches and delivery filters");
        var tick=(FermentStep)Delegate.CreateDelegate(typeof(FermentStep),rules.GetMethod("Tick",flags));
        var heatStep=(Func<double,double,double,double>)Delegate.CreateDelegate(typeof(Func<double,double,double,double>),
            rules.GetMethod("HeatKiloDtu",flags));
        foreach(int kg in Enumerable.Range(10,41).Concat(new[]{51,75,99,100})){
            double accumulatedHeat=0;
            double done=0,gasNow=0,vented=0,budget=kg/100d;
            int frames=kg*240;
            for(int j=1;j<=frames;j++){
                double previous=done;
                vented+=tick(Days(kg),budget,293.15f,.2d,1,ref done,ref gasNow,out bool pop);
                accumulatedHeat+=heatStep(Days(kg),previous,done);
                if(pop || (j<frames && done>=1))throw new Exception("early completion or blowout at "+kg);
                if(j==frames/2)Check(Math.Abs(done-.5)<1e-8 && Math.Abs(Remaining(kg,done,gasNow,budget)+vented-kg-budget)<1e-8,"halfway mass "+kg);
            }
            Check(Math.Abs(accumulatedHeat-24*kg)<1e-6,"heat proportional to charge "+kg);
            Check(done==1 && gasNow==0 && Math.Abs(vented-budget)<1e-8 && Remaining(kg,done,gasNow,budget)==kg,"full batch and CO2 "+kg);
        }
        double HeatAt(float temperature,double initial,double held)
        {
            double current=initial;
            tick(4,.5,temperature,.2,1,ref current,ref held,out _);
            return heatStep(4,initial,current)*1000/.2;
        }
        Check(Math.Abs(HeatAt(293.15f,0,0)-500)<1e-6 && Math.Abs(HeatAt(285.15f,0,0)-250)<1e-6,"full and half reaction heat");
        Check(Math.Abs(HeatAt(293.15f,0,.07)-250)<1e-6 && Math.Abs(HeatAt(285.15f,0,.07)-125)<1e-6,"pressure and combined slowdown");
        Check(HeatAt(280,0,0)==0 && HeatAt(305,0,0)==0 && HeatAt(325,0,0)==0 && HeatAt(293.15f,1,.06)==0,"pause, spoilage, residual vent and no work");
        Check(Math.Abs(HeatAt(293.15f,1-.1/2400,0)-250)<1e-6 && heatStep(4,1,0)==0,"partial last tick and reset");
        Check(Math.Abs(heatStep(4,0,.3)+heatStep(4,.3,1)-1200)<1e-6,"resume with no repeated heat");
        // Production uses float-sized time steps and heat packets. Half-speed must
        // double the elapsed time, not the energy of a finished batch.
        foreach(int charge in new[]{10,25,50}){
            double fraction=0,heldGas=0,heatSum=0;
            int updates=0;
            while(fraction<1 && updates<charge*480+1){
                double prior=fraction;
                tick(Days(charge),charge/100d,285.15f,.2f,1,ref fraction,ref heldGas,out bool pop);
                if(pop)throw new Exception("unexpected cork loss at half speed");
                heatSum+=(float)heatStep(Days(charge),prior,fraction);
                updates++;
            }
            Check(fraction==1 && updates==charge*480 && Math.Abs(heatSum-charge*24)<.001,"half-speed energy "+charge);
        }
        Console.WriteLine("PASS fermentation heat: 500/250/125/0 DTU/s, partial last tick, resume and 24 kDTU/kg");
        double progress=0,pressure=0;
        tick(4,.5,281,100,1,ref progress,ref pressure,out bool burst);
        Check(progress==0 && pressure==0 && !burst,"cold pause");
        tick(4,.5,285,240,1,ref progress,ref pressure,out burst);
        Check(Math.Abs(progress-.05)<1e-9 && !burst,"cold half speed");
        progress=pressure=0;
        double released=0;
        for(int j=0;j<10000&&!burst;j++)released+=tick(8,1,293.15f,.2,0,ref progress,ref pressure,out burst);
        Check(burst && pressure==0 && Math.Abs(Remaining(80,progress,pressure,1)+20+released-101)<1e-8,"blocked vent cork loss and conserved mass");
        Check(Math.Abs(Remaining(2,.5,0,.2)-2.1)<1e-9,"legacy two kilogram batch");
        Console.WriteLine("PASS five wines x 41 fill targets, one percent yeast, 0.8/2/4 cycles and legacy loads, real 200 ms ticks, partial output, overpressure and conservation");
        Console.WriteLine("PASS fruit prep, plant blend instead of direct oil, Rainbow Jelly, 2 legacy IDs and duplicate registration");
        Console.WriteLine("PASS four equal-mass juice orders, retired pulverizer recipes, lemon and mixed wines");
    }
    static void CheckChemistryTree(Assembly game, Assembly mod, bool english, bool includeReactor)
    {
        // Exercise the native Tech and TechTreeTitle types without creating a
        // live Db or calling a platform DLC service in the offline test runner.
        var patch=mod.GetType("Pudding.Slimes.Chemistry.ChemistryResearch",true);
        var install=patch.GetMethod("Install",BindingFlags.Static|BindingFlags.NonPublic);
        var techs=game.GetType("Database.Techs",true);
        var tech=game.GetType("Tech",true);
        var title=game.GetType("TechTreeTitle",true);
        var node=tech.GetMethod("SetNode").GetParameters()[0].ParameterType;
        object Field(object o,string key)=>o.GetType().GetField(key).GetValue(o);
        object Set(Type t){
            var set=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(t);
            var f=t.GetField("resources");
            f.SetValue(set,Activator.CreateInstance(f.FieldType));
            var guid=tech.BaseType.GetProperty("Guid");
            guid.SetValue(set,Activator.CreateInstance(guid.PropertyType,t.Name,null));
            return set;
        }
        object Node(float x,float y){
            var n=Activator.CreateInstance(node);
            node.GetField("width").SetValue(n,250f);node.GetField("height").SetValue(n,72f);
            node.GetField("nodeX").SetValue(n,x);node.GetField("nodeY").SetValue(n,y);
            return n;
        }
        var tree=Set(techs);
        var labels=Set(game.GetType("Database.TechTreeTitles",true));
        var nodes=(System.Collections.IList)Field(tree,"resources");
        var names=(System.Collections.IList)Field(labels,"resources");
        Activator.CreateInstance(title,"_Food",labels,"Food",Node(-150,-7));
        void Anchor(string key,float x,float y){
            var entry=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(tech);
            tech.GetField("Id").SetValue(entry,key);
            tech.GetField("unlockedItemIDs").SetValue(entry,new List<string>());
            tech.GetMethod("SetNode").Invoke(entry,new[]{Node(x,y),"_Food"});
            nodes.Add(entry);
        }
        Anchor("FarmingTech",200,-7);Anchor("AdvancedResearch",550,-2919);
        Anchor("Smelting",1250,-7119);Anchor("PuddingRoyalKnowledge",2650,-7539);
        var tiers=(System.Collections.IList)Activator.CreateInstance(install.GetParameters()[2].ParameterType);
        var rowType=tiers.GetType().GetGenericArguments()[0];
        var units=rowType.GetGenericArguments()[0];
        int[] basic={0,15,20,30,35,40},advanced={0,0,0,20,30,50};
        for(int i=0;i<=5;i++){
            var row=(System.Collections.IList)Activator.CreateInstance(rowType);
            if(i>0)row.Add(Activator.CreateInstance(units,"basic",(float)basic[i]));
            if(i>2)row.Add(Activator.CreateInstance(units,"advanced",(float)advanced[i]));
            if(i==5){
                row.Add(Activator.CreateInstance(units,"orbital",0f));
                row.Add(Activator.CreateInstance(units,"nuclear",20f));
            }
            tiers.Add(row);
        }
        for(int pass=0;pass<2;pass++)install.Invoke(null,new object[]{tree,labels,tiers,includeReactor});
        const string cat="_PuddingChemistry";
        Check(nodes.Count==(includeReactor?12:11) && names.Count==2 && (string)Field(names[1],"Id")==cat &&
            (string)Field(names[1],"Name")==(english?"Chemistry":"化学"),"one chemical research category");
        var expected=new[]{new[]{"PuddingBasicChemicalStation","PuddingSettlingTank"},new[]{"PuddingDistiller"},
            new[]{"PuddingEssenceExtractor"},new[]{"PuddingAdvancedChemicalStation","PuddingCrystalBed"},new[]{"PuddingRoyalCrystalBed"}};
        var captions=english?new[]{"Basic Chemistry","Distillation","Solvent Extraction","Advanced Chemistry","Royal Crystallization"}:
            new[]{"基础化学","蒸馏技术","溶剂萃取","高级化学","皇家结晶培育"};
        for(int i=0;i<5;i++){
            var n=nodes[i+4];
            var xy=tech.GetProperty("center").GetValue(n);
            var origin=title.GetProperty("center").GetValue(names[1]);
            Check((float)Field(xy,"x")==325+350*i && (float)Field(xy,"y")== (float)Field(origin,"y") &&
                (float)Field(xy,"y")< -7300 && (float)Field(xy,"y")> -7450,"aligned chemistry node "+i);
            Check((string)Field(n,"category")==cat && (string)Field(n,"Name")==captions[i] &&
                !string.IsNullOrWhiteSpace((string)Field(n,"desc")) && (int)Field(n,"tier")==i+1,"chemical title and tier "+i);
            var parents=(System.Collections.IList)Field(n,"requiredTech");
            var children=(System.Collections.IList)Field(n,"unlockedTech");
            Check(i==0?parents.Count==0:parents.Count==1 && parents[0]==nodes[i+3],"chemical prerequisite "+i);
            int childCount=i==4?0:i==3?(includeReactor?3:2):i==0?2:1;
            Check(children.Count==childCount && (childCount==0 || children[0]==nodes[i+5]),"chemical successor "+i);
            var costs=(Dictionary<string,float>)Field(n,"costsByResearchTypeID");
            Check(costs["basic"]==basic[i+1] && (i<2 || costs["advanced"]==advanced[i+1]) &&
                (i!=4 || costs["nuclear"]==20) && costs.Count==(i<2?1:i<4?2:3),"native tier cost "+i);
            Check(((List<string>)Field(n,"unlockedItemIDs")).SequenceEqual(expected[i]),"unlock order "+i);
            foreach(string id in expected[i])
                Check(techs.GetMethod("TryGetTechForTechItem").Invoke(tree,new object[]{id})==n,"chemical building owner "+id);
        }
        Check(mod.GetType("Pudding.Slimes.Chemistry.AdvancedChemicalResearch")==null &&
            mod.GetType("Pudding.Slimes.Chemistry.WetUnlocks")==null,"no second chemical tech registration");
        var brewing=nodes[9];
        var brewingPos=tech.GetProperty("center").GetValue(brewing);
        var distillPos=tech.GetProperty("center").GetValue(nodes[5]);
        Check((string)Field(brewing,"Id")=="PuddingBrewing" && (string)Field(brewing,"category")==cat &&
            (string)Field(brewing,"Name")==(english?"Brewing":"酿酒技术") && (int)Field(brewing,"tier")==2 &&
            ((string)Field(brewing,"desc")).Contains("\n") && !((string)Field(brewing,"desc")).Contains("50") &&
            ((string)Field(brewing,"desc")).Contains(english?"Bar Counter":"吧台"),
            "localized brewing in chemistry tier 2");
        Check((float)Field(brewingPos,"x")== (float)Field(distillPos,"x") &&
            (float)Field(distillPos,"y")-(float)Field(brewingPos,"y")>=420f,"brewing below distillation");
        var prereqs=(System.Collections.IList)Field(brewing,"requiredTech");
        Check(prereqs.Count==1 && prereqs[0]==nodes[4] && ((System.Collections.IList)Field(nodes[4],"unlockedTech"))[1]==brewing &&
            ((System.Collections.IList)Field(brewing,"unlockedTech")).Count==0,"independent brewing offshoot from basic chemistry");
        var brewCosts=(Dictionary<string,float>)Field(brewing,"costsByResearchTypeID");
        Check(brewCosts.Count==1 && brewCosts["basic"]==basic[2],"native tier 2 brewing price");
        var brewItems=new[]{"PuddingFermentationKeg","PuddingWineCask","PuddingTavern"};
        Check(((List<string>)Field(brewing,"unlockedItemIDs")).SequenceEqual(brewItems),"three brewing unlocks");
        foreach(string id in brewItems)
            Check(techs.GetMethod("TryGetTechForTechItem").Invoke(tree,new object[]{id})==brewing,"brewing owner "+id);
        var blast=nodes[nodes.Count-1];
        Check((string)Field(blast,"Id")=="PuddingBlastPower" && (string)Field(blast,"Name")==(english?"Blast Power":"爆震发电") &&
            ((List<string>)Field(blast,"unlockedItemIDs")).SequenceEqual(new[]{"PuddingTntDispenser","PuddingBlastGenerator","PuddingPulseReactor"}) &&
            ((System.Collections.IList)Field(blast,"requiredTech")).Cast<object>().SequenceEqual(new[]{nodes[7]}),"localized blast power branch");
        var gasOwner=techs.GetMethod("TryGetTechForTechItem").Invoke(tree,new object[]{"PuddingGasReactor"});
        if(!includeReactor){
            Check(gasOwner==null && !nodes.Cast<object>().Any(n=>(string)Field(n,"Id")=="PuddingGasSynthesis"),
                "no empty gas tech when the reactor is unavailable");
            Console.WriteLine("PASS chemistry: five main tiers, brewing, no empty gas node");
            return;
        }
        var gas=nodes[10];
        Check((string)Field(gas,"Id")=="PuddingGasSynthesis" && (string)Field(gas,"category")==cat &&
            (int)Field(gas,"tier")==5 && (string)Field(gas,"Name")==(english?"Gas Synthesis":"气体合成") &&
            ((string)Field(gas,"desc")).Contains(english?"ammonia":"氨"),"localized gas synthesis at tier 5");
        Check(((System.Collections.IList)Field(gas,"requiredTech")).Cast<object>().SequenceEqual(new[]{nodes[7]}) &&
            ((System.Collections.IList)Field(nodes[7],"unlockedTech")).Cast<object>().SequenceEqual(new[]{nodes[8],gas,blast}) &&
            ((System.Collections.IList)Field(gas,"unlockedTech")).Count==0,"independent sibling of royal crystallization");
        var gasPos=tech.GetProperty("center").GetValue(gas);
        var royalPos=tech.GetProperty("center").GetValue(nodes[8]);
        Check((float)Field(gasPos,"x")== (float)Field(royalPos,"x") &&
            (float)Field(royalPos,"y")-(float)Field(gasPos,"y")>=420f &&
            (float)Field(gasPos,"y")== (float)Field(brewingPos,"y"),"gas below royal at the brewing branch height");
        var gasCosts=(Dictionary<string,float>)Field(gas,"costsByResearchTypeID");
        var royalCosts=(Dictionary<string,float>)Field(nodes[8],"costsByResearchTypeID");
        Check(gasCosts.Count==royalCosts.Count && royalCosts.All(pair=>gasCosts[pair.Key]==pair.Value),"shared native tier 5 prices");
        Check(gasOwner==gas && ((List<string>)Field(gas,"unlockedItemIDs")).SequenceEqual(new[]{"PuddingGasReactor","PuddingAdvancedFarmStation","PuddingAlgaeReactor"}),
            "gas reactor unlocked only by gas synthesis");
        Console.WriteLine("PASS chemistry: gas synthesis and royal crystallization branch independently from advanced chemistry");
    }

    // Inspect the real builder populated by the same routine as the prefab, before the
    // state machine manager instantiates the chores (which needs a running Unity scene).
    static void CheckLightningActivities(Assembly game,Assembly mod)
    {
        const BindingFlags fields=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
        var type=game.GetType("ChoreTable+Builder",true);
        var slime=mod.GetType("Pudding.Slimes.Species",true).GetMethod("Lookup").Invoke(null,new object[]{"PuddingLightningSlime"});
        var add=mod.GetType("Pudding.Slimes.SlimeFactory",true).GetMethod("AddActivities",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(var id in new[]{"PuddingPopSlime","PuddingChargedPopSlime","PuddingBlueSlime"})
        foreach(bool young in new[]{false,true}){
            var creature=mod.GetType("Pudding.Slimes.Species",true).GetMethod("Lookup").Invoke(null,new object[]{id});
            var tasks=Activator.CreateInstance(type);
            add.Invoke(null,new object[]{tasks,creature,young,false,null,null});
            var jobs=((System.Collections.IEnumerable)type.GetField("infos",fields).GetValue(tasks)).Cast<object>()
                .Select(x=>x.GetType().GetField("def",fields).GetValue(x).GetType().DeclaringType.Name).ToArray();
            bool enabled=!young && id!="PuddingBlueSlime";
            Check(jobs.Count(n=>n=="BurstTrip")== (enabled?1:0) && (!enabled || jobs[0]=="BurstTrip"),"burst chore "+id+" "+young);
            if(enabled){
                var infos=((System.Collections.IEnumerable)type.GetField("infos",fields).GetValue(tasks)).Cast<object>().ToArray();
                int Group(int i)=>(int)infos[i].GetType().GetField("interruptGroupId",fields).GetValue(infos[i]);
                Check(Group(0)==0,"burst outside routine interrupt group");
                foreach(var routine in new[]{"RanchedStates","EatStates","LayEggStates","PoopStates","CritterCondoStates","FixedCaptureStates"}){
                    int i=Array.IndexOf(jobs,routine);
                    Check(i>0 && Group(i)==1,"burst preempts "+routine+" "+id);
                }
            }
        }
        var steel=mod.GetType("Pudding.Slimes.Species",true).GetMethod("Lookup").Invoke(null,new object[]{"PuddingBlazingSteelSlime"});
        foreach(bool young in new[]{false,true}){
            var tasks=Activator.CreateInstance(type);
            add.Invoke(null,new object[]{tasks,steel,young,false,null,null});
            var entries=((System.Collections.IEnumerable)type.GetField("infos",fields).GetValue(tasks)).Cast<object>().ToArray();
            var names=entries.Select(x=>x.GetType().GetField("def",fields).GetValue(x).GetType().DeclaringType.Name).ToArray();
            Check(young?!names.Contains("SlimeSmelt"):names[0]=="SlimeSmelt" &&
                (int)entries[0].GetType().GetField("interruptGroupId",fields).GetValue(entries[0])==0,
                "only adults prioritize steel above all routine activities");
        }
        foreach(bool baby in new[]{false,true})
        {
            var table=Activator.CreateInstance(type);
            add.Invoke(null,new object[]{table,slime,baby,false,null,null});
            var order=new List<string>();
            foreach(var info in (System.Collections.IEnumerable)type.GetField("infos",fields).GetValue(table))
            {
                var def=info.GetType().GetField("def",fields).GetValue(info);
                string name=def.GetType().DeclaringType.Name;
                if(name=="LightningTask")
                    name=(bool)def.GetType().GetField("charging",fields).GetValue(def)?"Charge":"Work";
                order.Add(name);
                int group=(int)info.GetType().GetField("interruptGroupId",fields).GetValue(info);
                Check(group==((name=="Work" || name=="IdleStates")?0:1),"interrupt group "+name);
                Check((int)info.GetType().GetField("forcePriority",fields).GetValue(info)==-1,"ordered priority "+name);
            }
            var expected=baby ? "FixedCaptureStates Charge DrinkMilkStates CallAdultStates Work IdleStates"
                : "FixedCaptureStates Charge RanchedStates LayEggStates DrinkMilkStates CritterCondoStates JoyWait Work IdleStates";
            Check(string.Join(" ",order)==expected,"lightning order "+string.Join(" ",order));
            Console.WriteLine("PASS native lightning "+(baby?"young":"adult")+" activity order: "+expected);
        }
    }

    static void Main(string[] args)
    {
        var managed=Path.GetFullPath(args[0]);
        AppDomain.CurrentDomain.AssemblyResolve += (o,e) => {
            var file=Path.Combine(managed,new AssemblyName(e.Name).Name+".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        var game=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
        var mod=Assembly.LoadFrom(Path.GetFullPath(args[1]));
        string language=args.Length>2 ? args[2] : "zh_klei";
        CheckLanguage(mod,Path.GetDirectoryName(Path.GetFullPath(args[1])),language);
        CheckChemistryTree(game,mod,language=="en",false);
        CheckChemistryTree(game,mod,language=="en",true);
        CheckMetalElectrobank(game,mod);
        CheckDoorModels(game,mod);
        CheckDishPriority(game,mod);
        CheckCellarWood(game,mod);
        CheckPrintingPods(mod);
        CheckSeedPackages(mod);
        CheckLightningActivities(game,mod);
        CheckHabitat(game,mod,Path.GetDirectoryName(Path.GetFullPath(args[1])));
        typeof(ApiTests).GetMethod("CheckDebugTemplates",BindingFlags.Static|BindingFlags.NonPublic)
            .MakeGenericMethod(game.GetType("TemplateContainer",true))
            .Invoke(null,new object[]{game,mod,Path.GetDirectoryName(Path.GetFullPath(args[1])),language=="en"});
        CheckCoreStacks(mod);
        CheckSlimeFamilyPage(game,mod,language=="en");
        // Unity Mono resolves FoodRehydratorConfig during generation of the
        // Edible wrapper. Installing it in OnLoad recursively starts the Db.
        var dessert=mod.GetType("Pudding.Slimes.DessertBonus",true);
        string category=(string)dessert.GetCustomAttributesData().SingleOrDefault(a=>
            a.AttributeType.Name=="HarmonyPatchCategory")?.ConstructorArguments[0].Value;
        Check(category=="PuddingSlimes.AfterDatabase","DessertBonus must wait for Db.Initialize");
        var dessertHook=mod.GetType("Pudding.Slimes.Entry+DatabasePatches",true);
        Check(dessertHook.GetCustomAttributesData().Any(a=>a.AttributeType.Name=="HarmonyPatch" &&
            (Type)a.ConstructorArguments[0].Value==game.GetType("Db",true) &&
            (string)a.ConstructorArguments[1].Value=="Initialize"),"database installation event");
        var post=dessertHook.GetMethod("Postfix",BindingFlags.NonPublic|BindingFlags.Static);
        var reader=Assembly.Load("0Harmony").GetType("HarmonyLib.PatchProcessor").GetMethods()
            .Single(m=>m.Name=="GetOriginalInstructions" && m.GetParameters().Length==2 &&
                !m.GetParameters()[1].ParameterType.IsByRef);
        var operations=((System.Collections.IEnumerable)reader.Invoke(null,new object[]{post,null}))
            .Cast<object>().Select(i=>i.GetType().GetField("operand").GetValue(i)).ToArray();
        Check(operations.Contains(category) && operations.OfType<MethodInfo>().Any(m=>
            m.DeclaringType.FullName=="HarmonyLib.Harmony" && m.Name=="PatchCategory"),
            "install the dessert hook after the database is ready");
        var all=mod.GetTypes();
        const BindingFlags find=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
        {
            var registration=mod.GetType("Pudding.Slimes.BuildingRegistration",true).GetMethod("Prefix",find);
            MethodInfo[] CallsIn(MethodInfo m)=>((System.Collections.IEnumerable)reader.Invoke(null,new object[]{m,null}))
                .Cast<object>().Select(i=>i.GetType().GetField("operand").GetValue(i)).OfType<MethodInfo>().ToArray();
            var groups=CallsIn(registration).Where(m=>m.Name=="RegisterBuildings").Select(m=>m.DeclaringType.Name);
            Check(string.Join(",",groups)=="BlastMenu,DishMenu,PhonePlan,RoyalPlan,StarGatePlan,SuperGrid,TitaniumBiomeLoad,ValeFurniture,AdvancedChemicalMenu,CellarBuildings,FarmSupply,TrialFacilities,PulseMenu,WetRegistration","all building registrations once, in order");
            // Both CodexEntryGenerator and PlanScreen.BuildButtonList key PLANORDER by prefab ID.
            var pageType=mod.GetType("Pudding.Slimes.SlimeMaterialPages",true);
            var clipMethod=pageType.GetMethod("ArticleClip",find);
            var imageMethod=pageType.GetMethod("ArticleImage",find);
            Check(CallsIn(pageType.GetMethod("Postfix",find)).Contains(imageMethod) && CallsIn(imageMethod).Contains(clipMethod) &&
                CallsIn(imageMethod).Any(m=>m.Name=="GetUISpriteFromMultiObjectAnim"),"material article resolves dedicated art");
            foreach(string article in new[]{"PuddingBioBattery","PuddingChargedBioBattery","PuddingBiochip"})
                Check((string)clipMethod.Invoke(null,new object[]{article})==(article=="PuddingBioBattery"?"object":"ui"),"article art "+article);
            var registerAlgae=mod.GetType("Pudding.Slimes.Chemistry.AlgaeReactorConfig",true).GetMethod("Register",find);
            Check(CallsIn(registration).Count(m=>m==registerAlgae)==1 &&
                CallsIn(registerAlgae).Count(m=>m.Name=="AddBuildingToPlanScreen")==1,
                "PuddingAlgaeReactor must have one native plan and codex owner");
            var buildMenu=mod.GetType("Pudding.Slimes.SlimeBuildMenu",true);
            var shortcutTab=buildMenu.GetMethod("IsShortcutTab",find);
            bool ShortcutTab(string tab,string id){
                var hashed=Activator.CreateInstance(shortcutTab.GetParameters()[0].ParameterType,new object[]{tab});
                return (bool)shortcutTab.Invoke(null,new object[]{hashed,id});
            }
            Check(ShortcutTab("Farm","PuddingAlgaeReactor") && ShortcutTab("PuddingSlimeFacilities","PuddingAlgaeReactor") &&
                !ShortcutTab("Farm","PuddingStarGate") && !ShortcutTab("Food","PuddingAlgaeReactor") &&
                ShortcutTab("PuddingSlimeFacilities","PuddingStarGate"),"farm shortcut limited to photobioreactor");
            Check(CallsIn(buildMenu.GetNestedType("IncludeFacilities",BindingFlags.NonPublic).GetMethod("Postfix",find)).Contains(shortcutTab),
                "farm and Slime shortcuts go through the standard display filter");
            var status=game.GetType("Workable",true).GetMethod("UpdateStatusItem",find);
            var skillCheck=CallsIn(status).Single(m=>m.Name=="AnyMinionHasPerk");
            Check(skillCheck.DeclaringType.Name=="MinionResume" && skillCheck.ReturnType==typeof(bool),"native skill warning lookup");
            var geo=game.GetType("GeoTunerWorkable",true);
            Check(geo.GetMethod("UpdateStatusItem",find)==null && geo.IsSubclassOf(status.DeclaringType) &&
                game.GetType("Workable",true).GetField("UpdateStatusItemDispatcher",find)?.FieldType==typeof(Action<object,object>),
                "Geotuner uses Workable skill status and dispatcher");
            var skillPatch=mod.GetType("Pudding.Slimes.BionicSkillStatus");
            Check(skillPatch!=null,"Geotuner warning still ignores bionic operators");
            var originalSkill=reader.Invoke(null,new object[]{status,null});
            var updatedSkill=((System.Collections.IEnumerable)skillPatch.GetMethod("Transpiler",find)
                .Invoke(null,new[]{originalSkill})).Cast<object>().ToArray();
            object OperandOf(object x)=>x.GetType().GetField("operand").GetValue(x);
            int checkIndex=Array.FindIndex(updatedSkill,i=>Equals(OperandOf(i),skillCheck));
            var include=mod.GetType("Pudding.Slimes.BionicSkillWatch",true).GetMethod("Include",find);
            Check(checkIndex>=0 && include!=null && updatedSkill.Count(i=>Equals(OperandOf(i),include))==1 &&
                updatedSkill[checkIndex+1].GetType().GetField("opcode").GetValue(updatedSkill[checkIndex+1]).ToString()=="ldarg.0" &&
                Equals(OperandOf(updatedSkill[checkIndex+2]),include),"include bionics only at the native worksite warning");
            Check((bool)include.Invoke(null,new object[]{true,null}) && !(bool)include.Invoke(null,new object[]{false,null}),
                "preserve existing native operator and unknown worksite");
            // Royal nodes stay visible before the reunion. Preserve native search scores and filters.
            Check(mod.GetType("Pudding.Slimes.RoyalVisibility")==null,"royal technologies are still hidden on opening research");
            var flightControls=mod.GetType("Pudding.Slimes.BubbleFlight",true);
            Check(CallsIn(flightControls.GetMethod("OnSpawn",find)).Contains(flightControls.GetMethod("InstallFlightControls",find)) &&
                CallsIn(flightControls.GetMethod("Begin",find)).Contains(flightControls.GetMethod("Route",find)),"adult flight controls and launch route");
            var royalKnowledge=mod.GetType("Pudding.Slimes.RoyalKnowledge",true);
            var royalKeys=(string[])royalKnowledge.GetField("Ids",find).GetValue(null);
            Check(royalKeys.Length==4 && royalKeys[0]=="PuddingRoyalKnowledge","four royal nodes and story root");
            var shade=mod.GetType("Pudding.Slimes.RoyalTechShade",true);
            var isDim=shade.GetMethod("Locked",find);
            foreach(var key in royalKeys.Concat(new[]{"FarmingTech","PuddingSlimeLab",null})){
                Check((bool)isDim.Invoke(null,new object[]{key,false})==royalKeys.Contains(key),"only royal cards dim before gift "+key);
                Check(!(bool)isDim.Invoke(null,new object[]{key,true}),"no shading after gift "+key);
            }
            Check(game.GetType("PlanScreen",true).GetField("desaturatedUIMaterial",find)!=null &&
                game.GetType("ResearchEntry",true).GetField("iconPanel",find)!=null &&
                game.GetType("ResearchEntry",true).GetField("borderHighlight",find)!=null,"native research card shading references");
            foreach(var pair in new[]{("RoyalCardShade","Apply"),("RoyalQueueShade","Apply"),("RoyalScreenShade","Refresh"),("RoyalGiftShade","Refresh")})
                Check(CallsIn(mod.GetType("Pudding.Slimes."+pair.Item1,true).GetMethod("Postfix",find)).Contains(shade.GetMethod(pair.Item2,find)),"royal shade updates "+pair.Item1);
            var sideType=game.GetType("ResearchScreenSideBar",true);
            var sideSample=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(sideType);
            var completion=sideType.GetField("completionFilter",find);
            var royalScore=mod.GetType("Pudding.Slimes.RoyalSidebar",true).GetMethod("Postfix",find);
            foreach(string state in new[]{"All","Completed","Available"})
            {
                completion.SetValue(sideSample,Enum.Parse(completion.FieldType,state));
                foreach(string key in royalKeys.Concat(new[]{"FarmingTech"}))
                foreach(int score in new[]{0,67,100})
                {
                    object[] match={sideSample,key,score};
                    royalScore.Invoke(null,match);
                    Check((int)match[2]==(state=="Available" && key==royalKeys[0]?0:score),"royal sidebar "+state+" "+key+" "+score);
                }
            }
            var entryType=game.GetType("ResearchEntry",true);
            var onClick=CallsIn(entryType.GetMethod("OnResearchClicked",find));
            int cancelAt=Array.FindIndex(onClick,m=>m.Name=="CancelResearch");
            Check(cancelAt>=0 && cancelAt<Array.FindIndex(onClick,m=>m.Name=="SetActiveResearch"),
                "research click cancels the previous queue before selecting a new project");
            var canSelect=royalKnowledge.GetMethod("CanSelect",find);
            var royalClick=mod.GetType("Pudding.Slimes.RoyalEntryGate",true).GetMethod("Prefix",find);
            var royalSelect=mod.GetType("Pudding.Slimes.RoyalGate",true).GetMethod("Prefix",find);
            Check(royalClick.ReturnType==typeof(bool) && royalClick.GetParameters().Any(p=>p.Name=="___targetTech" &&
                p.ParameterType==entryType.GetField("targetTech",find).FieldType) &&
                CallsIn(royalClick).Contains(canSelect) && CallsIn(royalSelect).Contains(canSelect) &&
                CallsIn(canSelect).Contains(royalKnowledge.GetMethod("get_Open",find)),"gate clicks before cancel and direct requests on reunion");
            var ordinaryTech=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(game.GetType("Tech",true));
            ordinaryTech.GetType().GetField("Id").SetValue(ordinaryTech,"FarmingTech");
            Check((bool)canSelect.Invoke(null,new object[]{null}) && (bool)canSelect.Invoke(null,new[]{ordinaryTech}),
                "still allow native cancellation and ordinary research");
            var kegSetup=mod.GetType("Pudding.Slimes.Chemistry.WineKeg",true).GetMethod("SetKegStatusItems",find);
            var kegOps=((System.Collections.IEnumerable)reader.Invoke(null,new object[]{kegSetup,null})).Cast<object>().ToArray();
            var fabMachine=game.GetType("ComplexFabricatorSM",true);
            int idleSlot=Array.FindIndex(kegOps,i=>Equals(OperandOf(i),fabMachine.GetField("idleQueue_StatusItem",find)));
            Check(idleSlot>0 && kegOps[idleSlot-1].GetType().GetField("opcode").GetValue(kegOps[idleSlot-1]).ToString()=="ldnull"
                && kegOps.Any(i=>Equals(OperandOf(i),fabMachine.GetField("waitingForMaterial_StatusItem",find))),
                "keg must suppress the native empty queue label and keep its material status");
            var phaseGasType=mod.GetType("Pudding.Slimes.Chemistry.PhaseGases",true);
            var step=game.GetType("Game",true).GetMethod("StepTheSim",find);
            var code=reader.Invoke(null,new object[]{step,null});
            var changed=(System.Collections.IEnumerable)phaseGasType.GetMethod("Transpiler",find).Invoke(null,new[]{code});
            Check(changed.Cast<object>().Count(i=>Equals(i.GetType().GetField("operand").GetValue(i),phaseGasType.GetMethod("SpawnProduct",find)))==1,
                "replace only the simulation ore callback");
            var emit=CallsIn(phaseGasType.GetMethod("SpawnProduct",find));
            Check(emit.Count(m=>m.Name=="AddRemoveSubstance")==1 && emit.Count(m=>m.Name=="SpawnResource")==1,"grid gas and normal drop paths");
            var sizes=mod.GetType("Pudding.Slimes.AnimationCapacity",true).GetMethod("Sizes",find);
            bool Accept(byte[] bytes)=> (bool)sizes.Invoke(null,new object[]{bytes,0,0,0,0});
            var header=new byte[116];
            Buffer.BlockCopy(new int[]{0x4d494e41,5,1,1,1},0,header,0,20);
            Check(Accept(header) && !Accept(new byte[12]),"safe ANIM header");
            BitConverter.GetBytes(int.MaxValue).CopyTo(header,8);
            Check(!Accept(header),"reject impossible ANIM reservation");
        }
        var silver=mod.GetType("Pudding.Slimes.TinVolcanoSkin",true).GetMethod("Silver",find);
        var colorType=silver.ReturnType;
        foreach(byte alpha in new byte[]{0,1,127,255}){
            object color=Activator.CreateInstance(colorType,new object[]{(byte)230,(byte)172,(byte)55,alpha});
            var result=silver.Invoke(null,new[]{color});
            byte Channel(string channel)=>(byte)colorType.GetField(channel).GetValue(result);
            Check(Channel("a")==alpha && (alpha==0 ? Channel("r")==230 : Channel("b")>Channel("r")),"silver metal and alpha");
        }
        var tinType=mod.GetType("Pudding.Slimes.TinVolcano",true);
        var tinSelect=(Func<string,string,int,int,int,string>)tinType.GetMethod("Select",find).CreateDelegate(typeof(Func<string,string,int,int,int,string>));
        var spawner=(MethodInfo)tinType.GetMethod("FindSpawner",find).Invoke(null,null);
        Check(spawner!=null && !spawner.IsStatic,"native random geyser callback");
        var idField=game.GetType("GeyserGenericConfig+GeyserPrefabParams").GetField("id");
        var bytes28=spawner.GetMethodBody().GetILAsByteArray();
        Check(Enumerable.Range(0,bytes28.Length-4).Count(i=>bytes28[i]==0x7b && BitConverter.ToInt32(bytes28,i+1)==idField.MetadataToken)==1,"one geyser ID read");
        foreach(var layout28 in new[]{"expansion1::clusters/PuddingDewdrop","expansion1::clusters/PuddingDewdropClassic"}){
            foreach(string metal in new[]{"iron","copper","gold","aluminum","cobalt"}){
                string original28="GeyserGeneric_molten_"+metal;
                int selected=0;
                for(int i=0;i<6000;i++){
                    string pick=tinSelect(original28,layout28,i,40,60);
                    if(pick=="GeyserGeneric_pudding_molten_tin")selected++;
                    else if(pick!=original28)throw new Exception("wrong geyser");
                    if(pick!=tinSelect(original28,layout28,i,40,60) || tinSelect(original28,"expansion1::clusters/SwampStartCluster",i,40,60)!=original28)
                        throw new Exception("unstable geyser or changed stock");
                }
                Check(selected>880 && selected<1120,"tin share "+metal);
            }
            foreach(string fixedId in new[]{"molten_tungsten","molten_niobium","steam","volcano","pudding_titanium_nitrogen"})
                Check(Enumerable.Range(0,500).All(seed28=>tinSelect("GeyserGeneric_"+fixedId,layout28,seed28,1,8)=="GeyserGeneric_"+fixedId),"excluded geyser "+fixedId);
        }
        Console.WriteLine("PASS tin volcano: native selector, 60000 metal cases, stock isolation and exclusions");
        int hooks=0;
        var settingsHooks=new HashSet<string>();

        foreach(var t in all)
        foreach(var a in t.GetCustomAttributesData().Where(v=>v.AttributeType.Name=="HarmonyPatch"))
        {
            Type declaring=(Type)a.ConstructorArguments[0].Value;
            if(a.ConstructorArguments[1].ArgumentType.Name=="MethodType"){
                if(declaring.FullName=="Database.BuildingFacades"){
                    var facadeArgs=((IEnumerable<CustomAttributeTypedArgument>)a.ConstructorArguments[2].Value)
                        .Select(arg=>(Type)arg.Value).ToArray();
                    Check(facadeArgs.Length==1 && facadeArgs[0].Name=="ResourceSet" &&
                        declaring.GetConstructor(facadeArgs)!=null && t.GetMethod("Prefix",find)!=null,
                        "printing pod facade catalogue constructor binding");
                    hooks++;
                    continue;
                }
                Check(declaring.Name=="ElectricalUtilityNetwork" && declaring.GetConstructor(Type.EmptyTypes)!=null &&
                    t.GetMethod("Transpiler",find)!=null,"electrical group constructor binding");
                hooks++;
                continue;
            }
            string name=(string)a.ConstructorArguments[1].Value;
            if(declaring.FullName=="CustomGameSettings"){
                Check(name!="OnPrefabInit","Avoid caching English difficulty strings during early Harmony patching");
                if(name=="VerifySettingCoordinates" && t.GetMethod("Postfix",find)!=null)
                    settingsHooks.Add(t.Name);
            }
            var matches=declaring.GetMethods(find).Where(m=>m.Name==name).ToArray();
            if(a.ConstructorArguments.Count==3 && a.ConstructorArguments[2].ArgumentType==typeof(Type[])){
                var signature=((IEnumerable<CustomAttributeTypedArgument>)a.ConstructorArguments[2].Value)
                    .Select(arg=>(Type)arg.Value).ToArray();
                matches=matches.Where(method=>method.GetParameters().Select(arg=>arg.ParameterType).SequenceEqual(signature)).ToArray();
            }
            Check(matches.Length==1,declaring+"."+name);
            var m=matches.Single();
            var map=t.GetMethods(find).SingleOrDefault(x=>x.Name=="Transpiler");
            if(map!=null){
                Check(map.GetParameters().Length==1 && map.ReturnType==map.GetParameters()[0].ParameterType,"IL signature "+name);
                hooks++;
                continue;
            }
            var patches=t.GetMethods(find).Where(x=>x.Name=="Prefix" || x.Name=="Postfix" || x.Name=="Finalizer").ToArray();
            Check(patches.Length>0 && patches.Select(p=>p.Name).Distinct().Count()==patches.Length,"patch signatures "+t.Name);
            foreach(var patch in patches)
            foreach(var p in patch.GetParameters())
            {
                Type expected=p.Name=="__instance" ? declaring :
                    p.Name=="__result" ? m.ReturnType.MakeByRefType() :
                    p.Name=="__state" ? (patch.Name=="Prefix"?p.ParameterType.GetElementType().MakeByRefType():
                        patches.Single(x=>x.Name=="Prefix").GetParameters().Single(x=>x.Name=="__state").ParameterType.GetElementType()) :
                    p.Name.StartsWith("___") ? declaring.GetField(p.Name.Substring(3),find).FieldType :
                    p.Name.StartsWith("__") ? m.GetParameters()[int.Parse(p.Name.Substring(2))].ParameterType :
                    m.GetParameters().Single(v=>v.Name==p.Name).ParameterType;
                if(p.ParameterType.IsByRef && !expected.IsByRef && (!p.Name.StartsWith("__") || p.Name.StartsWith("___"))) expected=expected.MakeByRefType();
                Check(expected==p.ParameterType,t.Name+"."+p.Name);
                if(p.Name=="__instance") Check(!m.IsStatic,t.Name+" requires instance");
            }
            hooks++;
        }
        Check(hooks>=55,"missing patches");
        Check(settingsHooks.Contains("AddFieldSetting") && settingsHooks.Contains("AddTitaniumSetting"),
            "Both mixing options register after native settings are initialized");
        var fieldPatch=mod.GetType("Pudding.Slimes.SlimeFieldPatch",true);
        var fieldPostfix=mod.GetType("Pudding.Slimes.SlimeFieldPrefabs",true).GetMethod("Postfix",find);
        var fieldConfig=game.GetType("HarvestablePOIConfig",true).GetMethod("GenerateConfigs",find);
        Check(fieldPatch.GetCustomAttributesData().Any(a=>a.AttributeType.Name=="HarmonyPatch" &&
            (Type)a.ConstructorArguments[0].Value==game.GetType("Assets",true) &&
            (string)a.ConstructorArguments[1].Value=="CreatePrefabs"),"POI hook installed at Assets.CreatePrefabs");
        Check(!mod.GetType("Pudding.Slimes.SlimeFieldPrefabs",true).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="HarmonyPatch") &&
            fieldPostfix.GetParameters().Length==1 && fieldPostfix.GetParameters()[0].ParameterType==fieldConfig.ReturnType.MakeByRefType(),
            "POI postfix deferred until async loaders are ready");
        var guide=mod.GetType("Pudding.Slimes.SlimeGuide",true);
        var items=(Array)guide.GetField("Materials",find).GetValue(null);
        var foods=(Dictionary<string,string>)guide.GetField("Foods",find).GetValue(null);
        var materialIds=items.Cast<object>().Select(x=>(string)x.GetType().GetField("Id",find).GetValue(x)).ToList();
        Check(materialIds.Count==38 && materialIds.Distinct().Count()==38 && materialIds.Contains("PuddingBionicIV") && materialIds.Contains("PuddingNeutronAlloy") && materialIds.Contains("PuddingBottledCluster") && materialIds.Contains("PuddingTenderGel") && materialIds.Contains("PuddingBiochip") && materialIds.Contains("PuddingTungstenSteel") && materialIds.Contains("PuddingLightningCore") && materialIds.Contains("PuddingMemorySteel") && materialIds.Contains("PuddingGelCeramic"),"38 distinct codex material pages");
        string BookField(object m,string field)=>(string)m.GetType().GetField(field,find).GetValue(m);
        var elementBook=mod.GetType("Pudding.Slimes.SlimeElementGuide",true);
        var nativeIds=(string[])elementBook.GetField("Ids",find).GetValue(null);
        var nativeNotes=(string[])elementBook.GetField("Notes",find).GetValue(null);
        Check(nativeIds.Distinct().Count()==15 && nativeNotes.Length==15 && nativeIds.Contains("PuddingTitaniumNitride") && !nativeIds.Intersect(materialIds).Any(),"fifteen distinct native element pages");
        foreach(var key in new[]{"FossilEgg","BioBattery","ChargedBioBattery","SantaHat","FluoritePowder"})
            Check(materialIds.Contains("Pudding"+key),"registered "+key);
        var facilities=((IEnumerable<string>)mod.GetType("Pudding.Slimes.SlimeFacilityPages",true).GetMethod("AllIds",find).Invoke(null,null)).ToList();
        Check(facilities.Count==28+BlastFacilities(mod).Length && facilities.Distinct().Count()==facilities.Count && !facilities.Contains("PuddingPopDish") && facilities.Contains("PuddingRocketSolidOxidizer") && !facilities.Contains("PuddingRocketSolidOxidizerCeramic"),"all buildings, locker and rockets");
        {
            var entryType=game.GetType("CodexEntry",true);
            var groupType=game.GetType("CategoryEntry",true);
            var cache=(System.Collections.IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string),entryType));
            var children=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(entryType));
            var rootEntry=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(groupType);
            groupType.GetField("entriesInCategory").SetValue(rootEntry,children);
            cache.Add("PUDDINGSLIMEMATERIALS",rootEntry);
            var only=entryType.GetProperty("searchOnly");
            foreach(string entryId in materialIds.Concat(nativeIds).Concat(new[]{"VanillaControl"})){
                var row=Activator.CreateInstance(entryType);
                entryType.GetProperty("id").SetValue(row,entryId);
                only.SetValue(row,true);
                cache.Add(entryId,row);
                if(entryId!="VanillaControl")children.Add(row);
            }
            var reveal=mod.GetType("Pudding.Slimes.SlimeNavigator",true).GetMethod("Reveal",find);
            for(int pass=0;pass<2;pass++)
                Check((int)reveal.Invoke(null,new object[]{cache,"PuddingSlimeMaterials"})==materialIds.Count+nativeIds.Length,"all material links reachable");
            foreach(string entryId in materialIds.Concat(nativeIds))
                Check(!(bool)only.GetValue(cache[entryId]),"listed without search "+entryId);
            Check((bool)only.GetValue(cache["VanillaControl"]),"unrelated entries unchanged");

            // The native PLANORDER group is already in GenerateBuildingEntries' result
            // by the time the facilities postfix runs. Never add the old, unprefixed card.
            var facilityType=mod.GetType("Pudding.Slimes.SlimeFacilityPages",true);
            var publish=facilityType.GetMethod("PublishChemistry",find);
            var nativeKey=(string)facilityType.GetProperty("ChemistryGroup",find).GetValue(null);
            Check(nativeKey=="BUILDCATEGORYPUDDINGCHEMISTRY","native chemistry category key");
            var groups=(System.Collections.IDictionary)Activator.CreateInstance(cache.GetType());
            var chemRoot=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(groupType);
            var links=(System.Collections.IList)Activator.CreateInstance(children.GetType());
            groupType.GetField("entriesInCategory").SetValue(chemRoot,links);
            groups.Add(nativeKey,chemRoot);
            foreach(var building in new[]{"BasicChemicalStation","SettlingTank","Distiller","AdvancedChemicalStation",
                "EssenceExtractor","CrystalBed","RoyalCrystalBed"}){
                string key=("Pudding"+building).ToUpperInvariant();
                var row=Activator.CreateInstance(entryType);
                entryType.GetProperty("id").SetValue(row,key);
                only.SetValue(row,true);
                links.Add(row);cache.Add(key,row);
            }
            var cacheField=game.GetType("CodexCache",true).GetField("entries",find);
            var previousCache=cacheField.GetValue(null);
            try{
                cacheField.SetValue(null,cache);
                for(int pass=0;pass<2;pass++){
                    publish.Invoke(null,new object[]{groups});
                    Check(groups.Count==1 && ReferenceEquals(groups[nativeKey],chemRoot),"one chemistry card, preserve original");
                }
                cache.Add(nativeKey,chemRoot);
                Check((int)reveal.Invoke(null,new object[]{cache,nativeKey})==7,"all seven chemical building pages reachable");
                var oldLink=new object[]{"PUDDINGCHEMISTRY"};
                mod.GetType("Pudding.Slimes.SlimeArticleTarget",true).GetMethod("Prefix",find).Invoke(null,oldLink);
                Check((string)oldLink[0]==nativeKey && !cache.Contains("PUDDINGCHEMISTRY"),"old chemistry link without duplicate");
                Check((bool)only.GetValue(cache["VanillaControl"]),"other building entries untouched");
            }finally{cacheField.SetValue(null,previousCache);}
        }
        var revival=mod.GetType("Pudding.Slimes.DishBase",true).GetMethod("RevivalSeconds",find);
        Check((int)revival.Invoke(null,new object[]{false})==600,"standard fossil revival");
        Check((int)revival.Invoke(null,new object[]{true})==300,"advanced fossil revival");
        var organic=mod.GetType("Pudding.Slimes.Goods",true).GetMethod("OrganicExtra",find);
        foreach(var key in new[]{"TenderGel","RoyalGel","RefinedGel","PoorGel","FiberFeed","MetalFeed","PlasticFeed","SteelFeed","StarDust","GelCeramic"})
            Check((bool)organic.Invoke(null,new object[]{key})==(key.EndsWith("Gel")||key.EndsWith("Feed")),"organic "+key);
        var bionic=mod.GetType("Pudding.Slimes.BionicParts",true);
        for(int i=0;i<3;i++){
            string id=((string[])bionic.GetField("Frames",find).GetValue(null))[i];
            Check(materialIds.Contains(id) && BookField(items.GetValue(materialIds.IndexOf(id)),"Name")==(string)bionic.GetMethod("FrameName",find).Invoke(null,new object[]{i}),"exact bionic page "+id);
        }
        var targets=new HashSet<string>(materialIds.Concat(foods.Keys).Concat(nativeIds));
        var reactorId=(string)mod.GetType("Pudding.Slimes.Chemistry.PulseReactorConfig",true).GetField("ID",find).GetRawConstantValue();
        var buildingNotes=(Dictionary<string,string>)mod.GetType("Pudding.Slimes.DewBook",true).GetField("Notes",find).GetValue(null);
        Check(buildingNotes[reactorId].Contains("[NeutronAlloy]") && buildingNotes[reactorId].Contains("[TungstenSteel]"),
            "pulse building links to alloy and feed");
        targets.Add(reactorId);
        var neutronPage=items.GetValue(materialIds.IndexOf("PuddingNeutronAlloy"));
        var neutronSource=BookField(neutronPage,"Source");
        var neutronUse=BookField(neutronPage,"Use");
        Check(BookField(neutronPage,"Name")==(language=="en"?"Neutron Alloy":"中子合金") &&
              new[]{"[PulseReactor]","[TungstenSteel]","[Katairite]","[Diamond]","[BioBattery]","3 BE","700 kg","200 kg","100 kg","1000 kg","300 "}.All(neutronSource.Contains),
              "localized neutron alloy source and inputs");
        Check(neutronUse.Contains("2000") && neutronUse.Contains("2075") && neutronUse.Contains(language=="en"?"High-Strength Alloy":"高强度合金"),
              "neutron alloy heat limit and material category");
        foreach(var sourceKey in new[]{"PuddingTungstenSteel","PuddingBioBattery"})
            Check(BookField(items.GetValue(materialIds.IndexOf(sourceKey)),"Use").Contains("[NeutronAlloy]"),"linked use "+sourceKey);
        var namedAlloy=mod.GetType("Pudding.Slimes.SlimeArticleTarget",true).GetMethod("NamedId",find);
        var neutronHash=mod.GetType("Pudding.Slimes.NeutronAlloy",true).GetField("HashId",find).GetValue(null);
        foreach(var destination in new[]{neutronHash.ToString(),"PuddingNeutronAlloy",BookField(neutronPage,"Name")})
            Check((string)namedAlloy.Invoke(null,new object[]{destination})=="PuddingNeutronAlloy","one custom page for "+destination);
        Check((string)mod.GetType("Pudding.Slimes.Goods",true).GetMethod("MaterialArt",find).Invoke(null,new object[]{"PuddingNeutronAlloy"})==
              "pudding_item_neutronalloy_kanim","independent neutron alloy art");
        // These source and byproduct pages are generated outside SlimeGuide.Foods.
        targets.Add((string)mod.GetType("Pudding.Slimes.LemonRules",true).GetField("Fruit",find).GetRawConstantValue());
        var prep=mod.GetType("Pudding.Slimes.FruitPrep",true);
        foreach(var field in new[]{"Peel","Shell"})targets.Add((string)prep.GetField(field,find).GetRawConstantValue());
        targets.Add((string)mod.GetType("Pudding.Slimes.PrepTableConfig",true).GetField("ID",BindingFlags.Public|BindingFlags.Static).GetRawConstantValue());
        var prepLiquids=mod.GetType("Pudding.Slimes.Chemistry.BrewingGoods",true);
        foreach(string field in new[]{"Berry","Lemon","CoconutJuice"})
            targets.Add((string)prepLiquids.GetField(field,find).GetRawConstantValue());
        var bookAliases=(Dictionary<string,string[]>)mod.GetType("Pudding.Slimes.DewBook",true).GetField("Aliases",find).GetValue(null);
        Check(bookAliases["Water"][0]=="Water","plain water codex alias");
        Check(bookAliases["Katairite"][0]=="Katairite" && bookAliases["Diamond"][0]=="Diamond","vanilla alloy ingredient links");
        foreach(string alias in bookAliases.Keys)targets.Add("Pudding"+alias);
        float Kg(string field)=>(float)prep.GetField(field,find).GetRawConstantValue();
        Check(Math.Abs(Kg("PeeledKg")+Kg("PeelKg")-1f)<1e-6 && Math.Abs(Kg("MeatKg")+Kg("ShellKg")-4f)<1e-6,
            "peeling mass balance");
        foreach(var k in (Array)mod.GetType("Pudding.Slimes.Species",true).GetField("All",find).GetValue(null))
            {
                targets.Add((string)k.GetType().GetProperty("Id").GetValue(k));
                Check(targets.Add((string)k.GetType().GetProperty("Egg").GetValue(k)),"unique egg page");
            }
        foreach(string fixture in (string[])mod.GetType("Pudding.Slimes.SlimeFacilityPages",true).GetField("Fixtures",find).GetValue(null))
            targets.Add(fixture);
        foreach(var key in new[]{"PrincessSlime","QueenSlime","Dish","AdvancedDish","Nursery","RoyalLab","SlimeWorkbench","SlimeAssembler","BionicStation"})targets.Add("Pudding"+key);
        targets.Add((string)bionic.GetField("Flux",find).GetRawConstantValue());
        foreach(string line in items.Cast<object>().SelectMany(m=>new[]{BookField(m,"Source"),BookField(m,"Use")}).Concat(foods.Values).Concat(nativeNotes))
            foreach(System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(line,@"\[([A-Za-z0-9_]+)\]"))
                Check(targets.Contains("Pudding"+match.Groups[1].Value),"codex link "+match.Value);
        foreach(var pair in new[]{("PuddingSlimeGel","史莱姆凝胶"),("PuddingCaramelGel","焦糖凝胶"),("PuddingBasicCore","初阶史莱姆核心")})
        {
            var entry=items.GetValue(materialIds.IndexOf(pair.Item1));
            Check((string)entry.GetType().GetField("Name",find).GetValue(entry)==(language=="en"?(pair.Item1=="PuddingSlimeGel"?"Slime Gel":pair.Item1=="PuddingCaramelGel"?"Caramel Gel":"Basic Slime Core"):pair.Item2),"sandbox material name "+pair.Item1);
        }
        var looseMethod=mod.GetType("Pudding.Slimes.Goods",true).GetMethod("Loose",find);
        var looseCode=looseMethod.GetMethodBody().GetILAsByteArray();
        var tagField=game.GetType("GameTags",true).GetField("IndustrialIngredient",find);
        Check(Enumerable.Range(0,looseCode.Length-4).Any(i=>{
            if(looseCode[i]!=0x7e || looseCode[i+4]!=0x0a)return false;
            try{return looseMethod.Module.ResolveField(BitConverter.ToInt32(looseCode,i+1))==tagField;}
            catch(ArgumentException){return false;}
        }),"loose materials include sandbox industrial ingredient field");
        var fluxEntry=items.GetValue(materialIds.IndexOf("PuddingMetalAdhesive"));
        Check((string)fluxEntry.GetType().GetField("Name",find).GetValue(fluxEntry)==(language=="en"?"Composite Flux":"复合熔剂"),"flux display name");
        Check(foods.Count==16 && foods.ContainsKey("PuddingBubbleberry") && foods.ContainsKey("PuddingGlowcapCrown") && foods.ContainsKey("PuddingTenderCan") && !foods.Keys.Intersect(materialIds).Any(),"sixteen separate food pages");
        void KitchenGuide(string dish,string cn,string en,string values,params string[] markers)
        {
            var dishInfo=mod.GetType("Pudding.Slimes.FruitKitchen",true).GetField(dish,find).GetValue(null);
            string DishField(string key)=>(string)dishInfo.GetType().GetField(key,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(dishInfo);
            if(dish=="Lemon")Check(DishField("Description").Contains(language=="en"?"in a coconut shell":"椰壳里"),"Dew served in a coconut shell");
            string text=foods[DishField("Id")];
            Check(DishField("Title")==(language=="en"?en:cn) && text.Contains(language=="en"?"kcal per serving":"每份") &&
                text.Contains(values) && markers.All(text.Replace(" kg of "," kg ").Contains) && !text.Contains("\\n"),"localized food and codex links "+dish);
        }
        KitchenGuide("Berries","琥珀糖莓","Amber Berries","2600","[Bubbleberry]","[CaramelGel]","+3","5 kg");
        KitchenGuide("Coconut","焦糖烤椰盏","Caramel Coconut Cup","3200","[CoconutMeat]","[CoconutShell]","[CaramelGel]","+4");
        KitchenGuide("Lemon","柠檬椰露","Lemon Coconut Dew","390","[PrepTable]","[CoconutShell]","2.4 kg [CoconutJuice]","1.6 kg [LemonPulp]","+3");
        KitchenGuide("Fruit","缤纷果饮","Fruit Punch","550","[PrepTable]","[CoconutShell]","2 kg [BubbleberryPulp]","1.6 kg [LemonPulp]","0.4 kg [Water]","+4");
        Console.WriteLine("PASS FruitKitchen localized titles and food guide links "+language);
        Check(foods["PuddingTenderCan"].Contains(language=="en"?"Carnivore":"肉食主义者"),"tender can counts as meat");
        var carnivore=game.GetType("Database.EatXCaloriesFromY",true);
        var meatIds=new List<string>{"Meat","CookedMeat","ThirdPartyFood"};
        var caloriesRequirement=Activator.CreateInstance(carnivore,new object[]{400000,meatIds});
        var achievement=game.GetType("Database.ColonyAchievement",true);
        var specimen=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(achievement);
        var requirements=achievement.GetField("requirementChecklist");
        var conditions=(System.Collections.IList)Activator.CreateInstance(requirements.FieldType);
        conditions.Add(caloriesRequirement);
        requirements.SetValue(specimen,conditions);
        var addCan=mod.GetType("Pudding.Slimes.SlimeGoal",true).GetMethod("IncludeTenderCan",find);
        for(int i=0;i<2;i++)Check((bool)addCan.Invoke(null,new[]{specimen}) &&
            meatIds.SequenceEqual(new[]{"Meat","CookedMeat","ThirdPartyFood","PuddingTenderCan"}),
            "Carnivore food list preserves previous entries and adds canned gel once");
        Check(foods["PuddingRainbowJelly"].Contains("[PeeledLemon]") && !foods["PuddingRainbowJelly"].Contains("Nosh Bean") &&
            !foods["PuddingRainbowJelly"].Contains("小吃豆") && foods["PuddingPeeledLemon"].Contains("[LemonPeel]") &&
            foods["PuddingCoconutMeat"].Contains("[CoconutShell]"),"separate fruit and peel in recipes");
        Check(!foods["PuddingCoconut"].Contains("1600") && foods["PuddingCoconut"].Contains("20") &&
            foods["PuddingCoconut"].Contains("4 kg") && foods["PuddingCoconut"].Contains("[CoconutMeat]") &&
            foods["PuddingCoconut"].Contains(language=="en"?"cooking ingredient":"烹饪原料"),"whole coconut ingredient and storage");
        Check(foods["PuddingCoconutMeat"].Contains("1600") && foods["PuddingPeeledLemon"].Contains("600"),"only prepared flesh supplies calories");
        Check(foods["PuddingBubbleberry"].Contains("1,600") && !foods["PuddingBubbleberry"].Contains("\\n"),"bubbleberry nutrition and line breaks");
        foreach(string id in new[]{"PuddingSlimeJelly","PuddingBerryJelly","PuddingRainbowJelly"})
            Check(foods[id].Contains("[Bubbleberry]") && !foods[id].Contains("毛刺浆果") && !foods[id].Contains("Bristle Berry"),"Bubbleberry dessert link "+id);
        Check(materialIds.Concat(foods.Keys).All(id=>!id.EndsWith("Crystal") && (!id.EndsWith("Egg") || id=="PuddingFossilEgg")),"no incubatable eggs duplicated in food or materials");
        Check(items.Cast<object>().Count(m=>guide.GetMethod("GiftText",find).Invoke(null,new[]{m})!=null)==13,"13 gifts in codex");
        var sizing=mod.GetType("Pudding.Slimes.StationButtonSize",true).GetMethod("Fit",find);
        foreach(var sample in new[]{(400f,400f,.6f),(200f,400f,.6f),(300f,120f,.8f),(140f,180f,1f),(0f,0f,1f),(240f,220f,1f)})
            Check(Math.Abs((float)sizing.Invoke(null,new object[]{sample.Item1,sample.Item2})-sample.Item3)<.00001f,"station menu icon bounds");
        var queenRow=mod.GetType("Pudding.Slimes.QueenCoreLine",true);
        Check(queenRow.GetMethod("Show",find).GetParameters()[0].ParameterType==game.GetType("MinionVitalsPanel",true),"queen vitals row");
        var royalGift=mod.GetType("Pudding.Slimes.RoyalGift",true);
        var material=mod.GetType("Pudding.Slimes.Goods",true).GetMethod("MaterialArt",find);
        Check((string)material.Invoke(null,new object[]{"PuddingTenderGel"})=="pudding_item_tendergel_kanim","tender gel art");
        var seen=new HashSet<string>();
        foreach(object gift in (Array)royalGift.GetField("All",find).GetValue(null))
        {
            string id=(string)royalGift.GetField("id",find).GetValue(gift);
            string anim=(string)material.Invoke(null,new object[]{id});
            Check(seen.Add(anim) && anim=="pudding_item_"+id.Substring("Pudding".Length).ToLowerInvariant()+"_kanim","unique artwork "+id);
            int amount=1;
            Check((int)royalGift.GetField("kg",find).GetValue(gift)==amount,"portion "+id);
            bool Bite(float free,float total,bool canSplit) =>
                (bool)royalGift.GetMethod("HasPortion",find).Invoke(gift,new object[]{free,total,canSplit});
            Check(Bite(1,1,false) && Bite(1,1,true),"single 1000 g gift "+id);
            Check(Bite(1,10,true) && !Bite(.999f,10,true) && !Bite(0,1,true),"reserved "+id);
            Check(!Bite(10,10,false) && !Bite(.5f,.5f,true),"no whole stack or fragments "+id);
            int AddGift(int n) => (int)royalGift.GetMethod("AwardTenths",find).Invoke(gift,new object[]{n});
            string Display(int n) => (string)royalGift.GetMethod("Points",find).Invoke(null,new object[]{n});
            int rate=id=="PuddingBasicCore"?2:
                new[]{"PuddingMidCore","PuddingLightCore","PuddingFiberFeed","PuddingMetalFeed"}.Contains(id)?5:
                id=="PuddingExperimentCore" || id=="PuddingStarlightCore"?20:10;
            Check(AddGift(0)==rate && Display(AddGift(0))==(rate==2?"0.2":rate==5?"0.5":rate==10?"1":"2"),"per kg "+id);
            int sum=0;
            for(int j=1;j<=10;j++) { sum=AddGift(sum); Check(sum==rate*j,"fractional progress "+id+" #"+j); }
            Check(Display(sum)==rate.ToString(),"full 10 kg "+id);
            Check(AddGift(999)==1000 && Display(AddGift(999))=="100","affinity cap "+id);
        }
        Check(seen.Count==13,"gift variety");
        int Used(int cycle,int last,int kg) => (int)royalGift.GetMethod("Eaten",find).Invoke(null,new object[]{cycle,last,kg});
        bool Eligible(bool tame,bool free,int affinity,int kg) =>
            (bool)royalGift.GetMethod("Eligible",find).Invoke(null,new object[]{tame,free,affinity,kg});
        for(int n=0;n<=10;n++)
        {
            Check(Used(7,7,n)==n && Used(8,7,n)==0,"daily mass and rollover "+n);
            Check(Eligible(true,true,99,n)==(n<10),"ten kilogram limit "+n);
            Check(!Eligible(false,true,0,n) && !Eligible(true,false,0,n) &&
                !Eligible(true,true,100,n),"gift eligibility "+n);
        }
        Check(Used(0,-1,-1)==0 && Used(7,7,-1)==10 && Used(8,7,-1)==0,"legacy cycle migration");
        var caller=mod.GetType("Pudding.Slimes.RoyalCall",true);
        foreach(var field in new[]{"affinity","affinityRemainder","lastCycle","coreKgToday"})
            Check(caller.GetField(field,find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"save "+field);
        var trustLine=mod.GetType("Pudding.Slimes.PrincessAffinityLine",true);
        Check(trustLine.GetMethod("Show",find).GetParameters()[1].ParameterType==caller,"princess vitals row");
        // Exercise the real registration method against the game's isolated recipe manager.
        var manager=game.GetType("ComplexRecipeManager",true);
        var registry=manager.GetMethod("Get",find).Invoke(null,null);
        var register=mod.GetType("Pudding.Slimes.DishBase",true).GetMethod("RegisterMetallurgy",find);
        register.Invoke(null,null);
        register.Invoke(null,null);
        object Read(object o,string field)=>o.GetType().GetField(field,find).GetValue(o);
        string[] Tags(object o,string field)=>((System.Collections.IEnumerable)Read(o,field)).Cast<object>().Select(x=>x.ToString()).ToArray();
        Dictionary<string,float> Materials(object recipe,string field)=>((Array)Read(recipe,field)).Cast<object>()
            .ToDictionary(x=>Read(x,"material").ToString(),x=>(float)x.GetType().GetProperty("amount",find).GetValue(x));
        var orders=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>().ToArray();
        Check(orders.Length==6,"six distinct recipes even after repeat registration");
        // Exercise all dilution inputs in the native manager without enabling the unconfigured building.
        var dilutions=mod.GetType("Pudding.Slimes.Chemistry.BasicChemicalStationConfig",true).GetMethod("RegisterDilutions",find);
        dilutions.Invoke(null,new object[]{12f});
        dilutions.Invoke(null,new object[]{12f});
        var batches=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>()
            .Where(x=>Tags(x,"fabricators").Contains("PuddingBasicChemicalStation") &&
                Materials(x,"results").ContainsKey("PuddingDilutedGel")).ToArray();
        Check(batches.Length==3 && batches.Select(x=>Read(x,"id")).Distinct().Count()==3,
            "Slime Gel, Dirty Gel and dust dilution orders have distinct stable IDs");
        var alcoholBatches=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>()
            .Where(x=>Tags(x,"fabricators").Contains("PuddingBasicChemicalStation") &&
                Materials(x,"results").ContainsKey("PuddingEthanolDilutedGel")).ToArray();
        Check(alcoholBatches.Length==2,"two distinct basic ethanol orders");
        foreach(var batch in alcoholBatches){
            var ins=Materials(batch,"ingredients");
            Check(ins.Count==2 && !ins.ContainsKey("PuddingSlimeGel") && ins["Ethanol"]==(ins.ContainsKey("PuddingDirtyGel")?60:80) &&
                ins.Values.Sum()==100 && Materials(batch,"results").Single().Value==100,"basic ethanol dilution");
        }
        foreach(var batch in batches){
            var firstReagent=((Array)Read(batch,"ingredients")).GetValue(0);
            string source=Read(firstReagent,"material").ToString();
            var reagents=Materials(batch,"ingredients");
            var product=((Array)Read(batch,"results")).Cast<object>().Single();
            Check(reagents.Count==2 && ((source=="PuddingDirtyGel" || source=="PuddingSlimeGel") && reagents[source]==40 && reagents["Water"]==60 ||
                source=="PuddingDirtyGelDust" && reagents[source]==20 && reagents["Water"]==80),"dilution input "+source);
            Check(reagents.Values.Sum()==100 && Materials(batch,"results").Single().Value==100 &&
                !(bool)Read(product,"storeElement") && Read(product,"temperatureOperation").ToString()=="AverageTemperature",
                "one bottled settling batch "+source);
            Check((float)Read(batch,"time")==12 && Read(batch,"nameDisplay").ToString()=="IngredientToResult" &&
                Tags(batch,"fabricators").Length==1,"dilution source visible, station and duration "+source);
        }
        // Independent registration twice, native IDs, unchanged basic orders.
        {
            const string bench="PuddingAdvancedChemicalStation";
            Check(mod.GetType("Pudding.Slimes.PopDishConfig")==null && mod.GetType("Pudding.Slimes.PopDish")==null,
                "no blastproof dish or controller");
            var progressType=mod.GetType("Pudding.Slimes.PopProgress",true);
            foreach(string field in new[]{"failures","elapsed"}){
                var saved=progressType.GetField(field,BindingFlags.Instance|BindingFlags.NonPublic);
                Check(saved!=null && saved.FieldType==(field=="failures"?typeof(int):typeof(float)) &&
                    saved.GetCustomAttributesData().Any(a=>a.AttributeType.FullName=="KSerialization.Serialize"),
                    "retained crystal progress "+field);
            }
            var station=mod.GetType("Pudding.Slimes.Chemistry.AdvancedMix",true);
            var install=station.GetMethod("Register",find);
            for(int pass=0;pass<2;pass++)install.Invoke(null,new object[]{12f,10f,30f});
            var chem=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>()
                .Where(x=>Tags(x,"fabricators").Contains(bench)).ToArray();
            Check(chem.Length==14 && chem.Select(r=>Read(r,"id")).Distinct().Count()==14,"fourteen distinct advanced mixes");
            Check(!chem.Any(r=>Materials(r,"ingredients").ContainsKey("PuddingAmmoniaGas") ||
                ((int)Read(r,"sortOrder")!=12 && Materials(r,"ingredients").ContainsKey("Phosphorite"))),"no retired reagent requests on the advanced station");
            var expectedTime=new Dictionary<int,float>{{0,6},{1,6},{2,6},{3,6},{4,6},{5,5},{6,15},{7,15},{8,15},{11,20},{12,20},{13,20},{14,20},{15,20}};
            Check(chem.Select(r=>(int)Read(r,"sortOrder")).OrderBy(x=>x).SequenceEqual(expectedTime.Keys.OrderBy(x=>x)),"advanced recipe ranks");
            foreach(var r in chem){
                int rank=(int)Read(r,"sortOrder");
                var ins=Materials(r,"ingredients");
                var outs=Materials(r,"results");
                Check(Tags(r,"fabricators").Length==1 && (float)Read(r,"time")==expectedTime[rank],"advanced recipe time "+rank);
                Check(outs.Count==1 && ins.Count==(rank==14?4:rank==12?3:2) && Math.Abs(ins.Values.Sum()-outs.Values.Sum()-(rank==14?1:0))<.0001f,"single output, one packaging unit only on rank 14, mass conserved "+rank);
                var result=((Array)Read(r,"results")).GetValue(0);
                Check((bool)Read(result,"storeElement")==(rank==11 || rank<=8 && rank!=5) && Read(result,"temperatureOperation").ToString()=="AverageTemperature",
                    "native liquid storage or solid drop "+rank);
                if(rank<=4){
                    bool alcohol=rank>2,dry=rank%2==1;
                    Check(outs[alcohol?"PuddingEthanolDilutedGel":"PuddingDilutedGel"]==100 &&
                        ins[alcohol?"Ethanol":"Water"]==(dry?80:60) && ins[rank==0?"PuddingSlimeGel":dry?"PuddingDirtyGelDust":"PuddingDirtyGel"]==(dry?20:40),
                        "solvent then dry or wet feed "+rank);
                    Check(batches.Concat(alcoholBatches).Any(x=>(int)Read(x,"sortOrder")==rank &&
                        Materials(x,"ingredients").All(kv=>ins.TryGetValue(kv.Key,out float qty) && qty==kv.Value)),
                        "basic and advanced order match "+rank);
                }else if(rank==5)Check(ins["PuddingSlimeGel"]==1 && ins["Sand"]==4 && outs["PuddingFlocculant"]==5,"normal flocculant");
                else if(rank==11)Check(ins["PuddingRaffinate"]==100 && ins["PuddingAmmoniaSolution"]==50 && outs["PuddingMixedEffluent"]==150,"2:1 mixed effluent");
                else if(rank==12)Check(ins["PuddingGelSediment"]==30 && ins["Dirt"]==10 && ins["Phosphorite"]==10 && outs["Fertilizer"]==50,"solid fertilizer batch");
                else if(rank==13)Check(ins["PuddingTin"]==1 && ins["PuddingSlimeGel"]==1 && outs["PuddingFlux"]==2,"solid soldering flux batch");
                else if(rank==14)Check(ins["PuddingPotash"]==30 && ins["Sulfur"]==10 && ins["RefinedCarbon"]==10 &&
                    ins["PuddingPlantFiber"]==1 && outs["PuddingGunpowder"]==50,"one packaged batch supplies next order");
                else if(rank==15)Check(ins["PuddingGunpowder"]==50 && ins["Sand"]==40 && outs["PuddingTNT"]==90,"TNT mass batch");
                else Check(ins["PuddingCorePowder"+(rank-5)]==1 && ins["Water"]==9 &&
                    outs["PuddingCoreSolution"+(rank-5)]==10,"solution grade "+rank);
            }
            var registerBasic=dilutions.DeclaringType.GetMethod("RegisterOrders",find);
            for(int pass=0;pass<2;pass++)registerBasic.Invoke(null,null);
            var basicMixes=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>()
                .Where(r=>Tags(r,"fabricators").Contains("PuddingBasicChemicalStation")).ToArray();
            Check(basicMixes.Select(r=>(int)Read(r,"sortOrder")).OrderBy(x=>x)
                .SequenceEqual(new[]{0,1,2,3,4,5,6,7,8}),"basic retains dilutions, flocculant and core solutions");
            Check(!basicMixes.Concat(chem).Any(x=>Materials(x,"results").ContainsKey("PuddingRoyalSolvent")),
                "no Royal Solvent orders on either mixing bench");
            var processBook=mod.GetType("Pudding.Slimes.ValeChemBook",true);
            var mixPages=(Dictionary<string,List<string>[]>)processBook.GetMethod("ProcessIndex",find).Invoke(null,
                new object[]{(Func<string,string>)(s=>s),Read(registry,"preProcessRecipes")});
            foreach(var production in orders){
                var stationId=Tags(production,"fabricators").Single();
                var productId=Materials(production,"results").Keys.Single();
                Check(mixPages[stationId][1].Contains(productId) && mixPages[productId][2].Contains(stationId),
                      "real metallurgy route "+productId);
            }
            foreach(var machineId in new[]{"PuddingBasicChemicalStation","PuddingAdvancedChemicalStation"}){
                var links=mixPages[machineId];
                Check(!links[1].Contains("PuddingRoyalSolvent") && links[0].Contains("PuddingDirtyGelDust"),
                    machineId+" dust and no retired solvent");
                foreach(string productId in new[]{"PuddingFlocculant","PuddingEthanolDilutedGel","PuddingDilutedGel",
                        "PuddingCoreSolution1","PuddingCoreSolution2","PuddingCoreSolution3"})
                    Check(links[1].Contains(productId) && mixPages[productId][2].Contains(machineId),
                        machineId+" real recipe link "+productId);
            }
            foreach(var product in new[]{"Fertilizer","PuddingFlux","PuddingGunpowder","PuddingTNT"}){
                Check(!basicMixes.Any(r=>Materials(r,"results").ContainsKey(product)) &&
                    chem.Count(r=>Materials(r,"results").ContainsKey(product))==1,"advanced-only product "+product);
            }
            Console.WriteLine("PASS 9 basic / 14 advanced mixes, sediment fertilizer only, flux, 50 kg packaged batch and 90 kg TNT, solid drops");
            Check(batches.All(r=>(float)Read(r,"time")==12 && Tags(r,"fabricators").Length==1),"basic orders unchanged");
            var inlets=mod.GetType("Pudding.Slimes.Chemistry.AdvancedInlets",true);
            var inletSample=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(inlets);
            object IngredientTag(string key)=>chem.SelectMany(x=>((Array)Read(x,"ingredients")).Cast<object>())
                .Select(part=>Read(part,"material")).First(id=>id.ToString()==key);
            foreach(var tagKey in new[]{("water","Water"),("ethanol","Ethanol"),("gel","PuddingDirtyGel")})
                inlets.GetField(tagKey.Item1,find).SetValue(inletSample,IngredientTag(tagKey.Item2));
            var checkWired=inlets.GetMethod("Wired",find);
            var filterNeeds=inlets.GetMethod("Filter",find);
            // Include the old rail bit to ensure solids always remain eligible for hauling.
            for(int wiring=0;wiring<8;wiring++){
                inlets.GetField("mask",find).SetValue(inletSample,wiring);
                var needs=(System.Collections.IDictionary)Activator.CreateInstance(filterNeeds.GetParameters()[0].ParameterType);
                var feeds=new[]{("Water",1),("Ethanol",1),("PuddingAmmoniaSolution",1),("PuddingRaffinate",2),("Phosphorite",0),("PuddingDirtyGel",2),
                    ("PuddingGunpowder",0),("Sand",0),("PuddingSlimeGel",0),("PuddingPotash",0),
                    ("Sulfur",0),("RefinedCarbon",0),("PuddingPlantFiber",0)};
                foreach(var pair in feeds)needs[IngredientTag(pair.Item1)]=1f;
                filterNeeds.Invoke(inletSample,new object[]{needs});
                foreach(var pair in feeds){
                    var tag=IngredientTag(pair.Item1);
                    bool wired=(wiring&pair.Item2)!=0;
                    Check((bool)checkWired.Invoke(inletSample,new[]{tag})==wired && needs.Contains(tag)==!wired,
                        "station delivery selector "+pair.Item1+" wiring "+wiring);
                }
            }
            var ports=(Array)inlets.GetField("Ports",find).GetValue(null);
            Check(ports.Length==2 && ports.Cast<object>().Select(p=>Read(p,"x")+","+Read(p,"y"))
                .SequenceEqual(new[]{"-1,2","-1,1"}),"advanced mixer keeps only left liquid inlets");
            Check(inlets.GetField("InputKind",find).GetValue(null).ToString()=="Liquid" &&
                inlets.GetMethod("ReceiveSolid",find)==null,"advanced mixer has no rail receiver");
            float Take(float need,float have,float room,float kg,float amount)=>
                (float)inlets.GetMethod("Limit",find).Invoke(null,new object[]{need,have,room,kg,amount});
            Check(Take(97,94,20,1,10)==3 && Take(97,97,20,1,7)==0,"only 3 kg from 10 kg");
            Check(Take(.2f,0,1,1,20)==.2f && Take(0,0,100,1,20)==0,"solid fractions, no order");
            Check(Take(7,1,4,2,13)==2 && Take(5,0,0,1,4)==0,"mass capacity");
            var nativeFabricator=game.GetType("ComplexFabricator",true);
            foreach(var h in new[]{"UpdateFetches","UpdateMaterialNeeds"}){
                var arg=nativeFabricator.GetMethod(h,find).GetParameters()[0].ParameterType;
                var tagDict=typeof(Dictionary<,>).MakeGenericType(Read(chem[0],"fabricators").GetType().GetGenericArguments()[0],typeof(float));
                Check(tagDict.IsAssignableFrom(arg),"fetch hook ABI "+h);
            }
        }
        {
            var mineralOrders=mod.GetType("Pudding.Slimes.Chemistry.ValeGoods",true).GetMethod("RegisterMineralOrders",find);
            var recipes=(System.Collections.IEnumerable)Read(registry,"preProcessRecipes");
            int nBefore=recipes.Cast<object>().Count();
            for(int pass=0;pass<2;pass++)mineralOrders.Invoke(null,null);
            var added=recipes.Cast<object>().Skip(nBefore).ToArray();
            Check(added.Length==7 && added.Select(x=>Read(x,"id")).Distinct().Count()==7,
                "six existing mineral orders plus sludge separation after repeat registration");
            var crushed=added.Single(x=>Materials(x,"ingredients").ContainsKey("PuddingIndustrialSludge"));
            var ins=Materials(crushed,"ingredients");
            var outs=Materials(crushed,"results");
            Check(Tags(crushed,"fabricators").Single()=="RockCrusher" && (float)Read(crushed,"time")==40,
                "sludge uses the ordinary crusher cycle");
            Check(ins.Count==1 && ins["PuddingIndustrialSludge"]==10 && outs.Count==2 &&
                outs["PuddingPotash"]==5 && outs["Clay"]==5 && ins.Values.Sum()==outs.Values.Sum(),"sludge splits equally by mass");
            Check(((Array)Read(crushed,"results")).Cast<object>().All(p=>!(bool)Read(p,"storeElement")) &&
                Read(crushed,"nameDisplay").ToString()=="Composite","both solids shown and dropped");
            var titleMethod=mod.GetType("Pudding.Slimes.Chemistry.GelSoilRecipeTitle",true).GetMethod("Applies",find);
            foreach(var order in added){
                bool dualTitle=order==crushed || Tags(order,"fabricators").Single()=="SludgePress";
                Check((bool)titleMethod.Invoke(null,new object[]{order,false})==dualTitle &&
                    !(bool)titleMethod.Invoke(null,new object[]{order,true}),"codex product and station titles "+Read(order,"id"));
            }
            Console.WriteLine("PASS sludge recycling: 10 kg to 5 kg Potash + 5 kg Clay, Rock Crusher, 40 s");
        }
        var br=mod.GetType("Pudding.Slimes.BionicParts",true).GetMethod("Recipes",find);
        br.Invoke(null,null);br.Invoke(null,null);
        var machines=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>().ToArray();
        var welding=machines.Where(x=>Tags(x,"fabricators").Contains("PuddingSlimeWorkbench")).ToArray();
        Check(welding.Length==2 && welding.Any(x=>Materials(x,"results").ContainsKey("PuddingBioBattery")),"welding menu: battery and biochip only");
        var weld=welding.Single(x=>Materials(x,"results").ContainsKey("PuddingBiochip"));
        var weldStock=Materials(weld,"ingredients");
        Check(weldStock.Count==4 && weldStock["PuddingNitrogen"]==1 && weldStock["PuddingTitanium"]==.75f &&
            weldStock["PuddingTungstenSteel"]==.25f && weldStock["PuddingFlux"]==.5f &&
            Materials(weld,"results").Single().Value==1 && (float)Read(weld,"time")==15,"one biochip per weld");
        var batteryOrder=welding.Single(x=>Materials(x,"results").ContainsKey("PuddingBioBattery"));
        var batteryStock=Materials(batteryOrder,"ingredients");
        Check(batteryStock.Count==3 && batteryStock["PuddingTitanium"]==20 && batteryStock["PuddingLightningCore"]==10 &&
            batteryStock["PuddingFlux"]==10 && Materials(batteryOrder,"results").Single().Value==1 &&
            (float)Read(batteryOrder,"time")==20,"battery uses 10 kg of soldering flux and no nitrogen");
        foreach(var order in welding){
            var ingredientsUsed=Materials(order,"ingredients");
            Check(!ingredientsUsed.ContainsKey("PuddingSlimeGel") && ingredientsUsed.ContainsKey("PuddingFlux"),
                "welding station takes only soldering flux in place of gel");
            string oldId=order==weld?
                "PuddingSlimeWorkbench_I_PuddingTitanium_PuddingTungstenSteel_PuddingNitrogen_PuddingSlimeGel_O_PuddingBiochip":
                "PuddingSlimeWorkbench_I_PuddingTitanium_PuddingLightningCore_PuddingSlimeGel_O_PuddingBioBattery";
            Check(manager.GetMethod("GetObsoleteRecipe",find).Invoke(registry,new object[]{oldId})==order,
                "legacy gel order redirects to flux "+oldId);
        }
        Console.WriteLine("PASS titanium welding: 500 g and 10 kg flux, bottled nitrogen for chips only, both legacy order IDs");
        var frames=machines.Where(x=>Tags(x,"fabricators").Contains("PuddingSlimeAssembler")).ToArray();
        Check(frames.Length==4,"four chassis");
        var royalFrame=frames.Single(x=>Materials(x,"results").ContainsKey("PuddingBionicIV"));
        Check(Tags(royalFrame,"fabricators").Contains("PuddingDerelictAssembler"),"royal chassis on restored assembler");
        CheckAssemblyPrefetch(mod,frames,royalFrame);
        CheckRecipeLayout(mod,machines,frames,royalFrame);
        Check(Materials(royalFrame,"ingredients")["PuddingBioBattery"]==4 && (float)Read(royalFrame,"time")==240,"royal chassis");
        var grades=new[]{"PuddingBasicCore","PuddingMidCore","PuddingHighCore"};
        for(int grade=0;grade<3;grade++){
            var frameRecipe=frames.Single(x=>Materials(x,"results").ContainsKey("PuddingBionic"+new string('I',grade+1)));
            var frameInputs=Materials(frameRecipe,"ingredients");
            Check(Tags(frameRecipe,"fabricators").Contains("PuddingDerelictAssembler") && frameInputs.Count==6 &&
                frameInputs[grades[grade]]==10 && frameInputs["PuddingBioBattery"]==grade+1 &&
                frameInputs["PuddingTitanium"]==100*(1<<grade) && frameInputs["PuddingSlimeGel"]==50*(1<<grade) &&
                frameInputs["Polypropylene"]==50*(1<<grade) && frameInputs["Glass"]==5*(1<<grade) &&
                (float)Read(frameRecipe,"time")==60*(grade+1),"one matching core per chassis "+grade);
        }
        var firing=orders.Single(x=>Materials(x,"results").ContainsKey("PuddingGelCeramic"));
        Check(Tags(firing,"fabricators").Single()=="Kiln" && (float)Read(firing,"time")==40 && Materials(firing,"results").Single().Value==100,"kiln output");
        var ingredients=((Array)Read(firing,"ingredients")).Cast<object>().ToArray();
        var fuel=ingredients.Single(x=>Tags(x,"possibleMaterials").Length>1);
        Check(Tags(fuel,"possibleMaterials").SequenceEqual(new[]{"WoodLog","FabricatedWood","PalmWood","Carbon","Peat"}),"native ceramic fuels");
        Check(ingredients.Length==3 && Read(ingredients[0],"material").ToString()=="Ceramic" && Read(ingredients[1],"material").ToString()=="PuddingSlimeGel" &&
            ingredients.Select(x=>(float)x.GetType().GetProperty("amount",find).GetValue(x)).SequenceEqual(new[]{100f,50f,25f}),"gel ceramic ingredients");
        Check(game.GetType("OxidizerTank",true).GetField("oxidizerTypes",find).FieldType.Name=="Tag[]","tank filter binding");
        var tungstenBatch=orders.Single(x=>Materials(x,"results").ContainsKey("PuddingTungstenSteel"));
        var charge=Materials(tungstenBatch,"ingredients");
        Check(charge.Count==4 && charge["Steel"]==40 && charge["Tungsten"]==40 &&
            charge["PuddingMetalAdhesive"]==10 && charge["PuddingRefinedGel"]==20,"tungsten steel charge");
        Check(charge.Values.Sum()-Materials(tungstenBatch,"results").Single().Value==10,"tungsten steel processing loss");
        const string oldTungsten="MetalRefinery_I_IronOre_Wolframite_PuddingMetalAdhesive_O_PuddingTungstenSteel";
        Check(manager.GetMethod("GetObsoleteRecipe",find).Invoke(registry,new object[]{oldTungsten})==tungstenBatch,"legacy tungsten steel ID lookup");
        Check(Materials(tungstenBatch,"results").Single().Value==100 && (float)Read(tungstenBatch,"time")==40,"tungsten steel yield and duration");
        Check(Tags(tungstenBatch,"fabricators").Single()=="MetalRefinery","tungsten steel station");
        var tsType=mod.GetType("Pudding.Slimes.TungstenSteel",true);
        var tsEntry=tsType.GetMethod("Entry",find).Invoke(null,null);
        float TsValue(string n)=>Convert.ToSingle(tsEntry.GetType().GetProperty(n,find).GetValue(tsEntry));
        Check(TsValue("highTemp")==3197.5f && TsValue("thermalConductivity")==57f && TsValue("specificHeatCapacity")==.312f,"tungsten steel thermal means");
        Check(TsValue("hardness")==125 && TsValue("strength")==1.45f && TsValue("radiationAbsorptionFactor")==.545f,"tungsten steel mechanical means");
        Check((float)tsType.GetField("Overheat",find).GetRawConstantValue()==125f,"tungsten steel overheat mean");
        var memory=orders.Single(x=>Materials(x,"results").ContainsKey("PuddingMemorySteel"));
        var stock=Materials(memory,"ingredients");
        Check(stock.Count==3 && stock["Steel"]==50 && stock["PuddingRefinedGel"]==40 && stock["PuddingMetalAdhesive"]==10,"memory steel inputs");
        Check(Materials(memory,"results").Single().Value==60 && (float)Read(memory,"time")==40,"memory steel mass and time");
        Check(Tags(memory,"fabricators").Single()=="MetalRefinery" && string.IsNullOrEmpty((string)Read(memory,"requiredTech")),"memory steel unlock");
        var gelRock=mod.GetType("Pudding.Slimes.Gelstone",true).GetMethod("Entry",find).Invoke(null,null);
        object RockProp(string field)=>gelRock.GetType().GetProperty(field,find).GetValue(gelRock);
        Check((string)RockProp("elementId")=="PuddingGelstone" && RockProp("state").ToString()=="Solid","solid gelstone");
        Check((float)RockProp("lightAbsorptionFactor")==.35f && (float)RockProp("defaultMass")==600f,"gelstone optics and mass");
        Check((string)RockProp("materialCategory")=="BuildableRaw" && (string)RockProp("highTempTransitionTarget")=="Magma","gelstone category and melt");
        Check(!((string[])RockProp("tags")).Contains("Crushable"),"dedicated gelstone recipe only");
        var mineralEntries=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(gelRock.GetType()));
        mineralEntries.Add(gelRock);
        foreach(string baseId in new[]{"IronOre","Iron","MoltenIron","IronGas","Granite"}){
            var template=Activator.CreateInstance(gelRock.GetType());
            template.GetType().GetProperty("elementId",find).SetValue(template,baseId);
            mineralEntries.Add(template);
        }
        foreach(string provider in new[]{"DewMaterials","FieldMinerals"})
            mod.GetType("Pudding.Slimes."+provider,true).GetMethod("Entries",find).Invoke(null,new object[]{mineralEntries});
        object MineralProp(object e,string name)=>e.GetType().GetProperty(name,find).GetValue(e);
        foreach(var rock in new[]{("PuddingGelstone",1483f),("PuddingFrostRock",883f),("PuddingFluorite",1883f)}){
            var mineral=mineralEntries.Cast<object>().Single(e=>(string)MineralProp(e,"elementId")==rock.Item1);
            Check((float)MineralProp(mineral,"highTemp")==rock.Item2 && (string)MineralProp(mineral,"highTempTransitionTarget")=="Magma","melting point "+rock.Item1);
        }
        Console.WriteLine("PASS rock transitions: gelstone 1483 K, frosting stone 883 K, fluorite 1883 K -> magma");
        var gelType=mod.GetType("Pudding.Slimes.SlimeGelMaterial",true);
        var gelDef=gelType.GetMethod("Entry",find).Invoke(null,null);
        object GelValue(string name)=>gelDef.GetType().GetProperty(name,find).GetValue(gelDef);
        var slimeGelHash=gelType.GetField("HashId",find).GetValue(null);
        var gelConfig=Activator.CreateInstance(mod.GetType("Pudding.Slimes.SlimeGelOre",true));
        Check((string)GelValue("elementId")=="PuddingSlimeGel" && GelValue("state").ToString()=="Solid" &&
            (string)GelValue("materialCategory")=="Organics","Slime Gel identity and category");
        Check(!Enum.IsDefined(slimeGelHash.GetType(),slimeGelHash) && game.GetType("IOreConfig").IsInstanceOfType(gelConfig) &&
            gelConfig.GetType().GetProperty("ElementID").GetValue(gelConfig).Equals(slimeGelHash),"Slime Gel distinct ore");
        Check((string)gelType.GetProperty("Title",find).GetValue(null)==(language=="en"?"Slime Gel":"史莱姆凝胶"),"Slime Gel localized name");
        Check((float)GelValue("specificHeatCapacity")==3.25f && (float)GelValue("thermalConductivity")==.6f &&
            GelValue("highTemp")==null && GelValue("lowTemp")==null,"no competing bulk phase change");
        Check(((string[])GelValue("tags")).Contains("IndustrialIngredient") && ((string[])GelValue("tags")).Contains("HideFromCodex"),"storage and single custom page");
        var legacyMethod=gelType.GetMethod("IsLegacy",find);
        bool OldGel(object hash,string id)=>(bool)legacyMethod.Invoke(null,new[]{hash,
            Activator.CreateInstance(legacyMethod.GetParameters()[1].ParameterType,new object[]{id})});
        var oldBody=Enum.Parse(slimeGelHash.GetType(),"Creature");
        Check(OldGel(oldBody,"PuddingSlimeGel"),"legacy gel accepted");
        foreach(string other in new[]{"PuddingCaramelGel","PuddingRoyalGel","PuddingDirtyGel","PuddingBasicCore","PuddingRoyalAlloy","SlimeMold"})
            Check(!OldGel(oldBody,other),"preserve "+other);
        Check(!OldGel(Enum.Parse(slimeGelHash.GetType(),"SlimeMold"),"PuddingSlimeGel") &&
            !OldGel(slimeGelHash,"PuddingSlimeGel"),"only legacy backing, idempotent");
        var gelBank=mod.GetType("Pudding.Slimes.Goods",true).GetMethod("MaterialArt",find).Invoke(null,new object[]{"PuddingSlimeGel"});
        Check((string)gelBank=="pudding_item_slimegel_kanim","original gel bank");
        CheckGelPanels(game,mod,slimeGelHash,language=="en");
        Console.WriteLine("PASS Slime Gel: "+slimeGelHash+", IOreConfig, thermal fields, storage, art and legacy selection");
        var foamType=mod.GetType("Pudding.Slimes.FoamMatter",true);
        var foamEntry=foamType.GetMethod("Entry",find).Invoke(null,null);
        object FoamField(string key)=>foamEntry.GetType().GetProperty(key,find).GetValue(foamEntry);
        var foamOre=Activator.CreateInstance(mod.GetType("Pudding.Slimes.FoamGelOre",true));
        Check((string)FoamField("elementId")=="PuddingFoamGel" && FoamField("state").ToString()=="Solid" &&
            game.GetType("IOreConfig").IsInstanceOfType(foamOre) &&
            foamOre.GetType().GetProperty("ElementID").GetValue(foamOre).Equals(foamType.GetField("FoamId",find).GetValue(null)) &&
            (string)foamType.GetField("Art",find).GetRawConstantValue()=="pudding_item_foamgel_kanim","foam gel ore identity and art");
        Check((float)FoamField("specificHeatCapacity")==1.8f && (float)FoamField("thermalConductivity")==.035f &&
            (float)FoamField("highTemp")==433.15f && (string)FoamField("highTempTransitionTarget")=="Naphtha","foam gel thermal properties");
        var glazeType=mod.GetType("Pudding.Slimes.GelCeramicMaterial",true);
        var glazeDef=glazeType.GetMethod("Entry",find).Invoke(null,null);
        object GlazeProp(string field)=>glazeDef.GetType().GetProperty(field,find).GetValue(glazeDef);
        Check((string)GlazeProp("elementId")=="PuddingGelCeramic" && (string)GlazeProp("materialCategory")=="BuildableRaw" && GlazeProp("state").ToString()=="Solid","glaze raw mineral");
        var glazeTags=(string[])GlazeProp("tags");
        Check(new[]{"BuildableAny","Plumbable","Insulator","Crushable","PuddingCeramicMaterial","HideFromCodex"}.All(glazeTags.Contains) && !glazeTags.Contains("Ceramic"),"glaze building and rocket filters without vanilla identity");
        Check((float)GlazeProp("specificHeatCapacity")==.84f && (float)GlazeProp("thermalConductivity")==.62f && (float)GlazeProp("highTemp")==2123f && (string)GlazeProp("highTempTransitionTarget")=="Magma","glaze ceramic heat");
        var glazeHash=glazeType.GetField("HashId",find).GetValue(null);
        var glazeOre=Activator.CreateInstance(mod.GetType("Pudding.Slimes.GelCeramicOre",true));
        Check(!Enum.IsDefined(glazeHash.GetType(),glazeHash) && game.GetType("IOreConfig").IsInstanceOfType(glazeOre) && glazeOre.GetType().GetProperty("ElementID").GetValue(glazeOre).Equals(glazeHash),"distinct glaze ore binding");
        // Mirror ElementLoader.CreateOreTags (Unity-only initializer), then use the real solid/tag predicates.
        object MakeGlazeTag(string id)=>Activator.CreateInstance(tagField.FieldType,new object[]{id});
        var glazeSampleType=game.GetType("Element",true);
        var glazeSample=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(glazeSampleType);
        glazeSampleType.GetField("tag",find).SetValue(glazeSample,MakeGlazeTag((string)GlazeProp("elementId")));
        glazeSampleType.GetField("state",find).SetValue(glazeSample,GlazeProp("state"));
        var glazeOreTags=glazeTags.Concat(new[]{"Solid",(string)GlazeProp("materialCategory")}).ToArray();
        var oreArray=Array.CreateInstance(tagField.FieldType,glazeOreTags.Length);
        for(int i=0;i<glazeOreTags.Length;i++)oreArray.SetValue(MakeGlazeTag(glazeOreTags[i]),i);
        glazeSampleType.GetField("oreTags",find).SetValue(glazeSample,oreArray);
        Check((bool)glazeSampleType.GetProperty("IsSolid",find).GetValue(glazeSample),"glaze solid predicate");
        foreach(string slot in new[]{"BuildableRaw","Plumbable","BuildableAny","Insulator","PuddingCeramicMaterial","Ceramic","Metal"}){
            bool allowed=(bool)glazeSampleType.GetMethod("HasTag",find).Invoke(glazeSample,new[]{MakeGlazeTag(slot)});
            Check(allowed==(slot!="Ceramic" && slot!="Metal"),"native glaze tag "+slot);
        }
        var insulation=mod.GetType("Pudding.Slimes.RocketSpecs",true).GetField("TankInsulation",find).GetRawConstantValue();
        var split=game.GetType("MaterialSelectionPanel",true).GetMethod("GetSplitMaterialCategoryTags",find);
        var alternatives=(Array)split.Invoke(null,new[]{MakeGlazeTag((string)insulation)});
        Check(alternatives.Length==2 && alternatives.GetValue(0).Equals(MakeGlazeTag("SuperInsulator")) &&
            alternatives.GetValue(1).Equals(MakeGlazeTag("PuddingCeramicMaterial")),"native oxidizer insulation choices");
        {
            var deviceSettings=mod.GetType("Pudding.Slimes.Chemistry.WetChemSettings",true);
            var reactorSpec=deviceSettings.GetField("Reactor",find).GetValue(null);
            Check((int)reactorSpec.GetType().GetProperty("HP",find).GetValue(reactorSpec)==100 &&
                (float)reactorSpec.GetType().GetProperty("Seconds",find).GetValue(reactorSpec)==60f,
                "gas reactor: 100 hit points, 60 seconds base construction time");
            var baseOverheat=reactorSpec.GetType().GetProperty("BaseOverheatK",find);
            Check((float)baseOverheat.GetValue(reactorSpec)==348.15f,"reactor shell 75 C before native material bonuses");
            foreach(var other in new[]{"Bench","Tank","Still"})
                Check(baseOverheat.GetValue(deviceSettings.GetField(other,find).GetValue(null))==null,other+" uses native overheat settings");
            var slots=(string[])reactorSpec.GetType().GetProperty("Materials",find).GetValue(reactorSpec);
            var costs=(float[])reactorSpec.GetType().GetProperty("Mass",find).GetValue(reactorSpec);
            Check(slots.Length==2 && slots[0]=="PuddingHighStrengthAlloy" && costs.SequenceEqual(new[]{800f,200f}),
                "gas reactor primary alloy and lining masses");
            var liners=(Array)split.Invoke(null,new[]{MakeGlazeTag(slots[1])});
            Check(liners.Length==3 && new[]{"Ceramic","PuddingCeramicMaterial","SuperInsulator"}
                .All(id=>liners.Cast<object>().Contains(MakeGlazeTag(id))),"gas reactor three native lining choices");
            Check(liners.Cast<object>().Count(t=>(bool)glazeSampleType.GetMethod("HasTag",find)
                .Invoke(glazeSample,new[]{t}))==1,"gel-glazed ceramic qualifies once without the broad Insulator tag");
        }
        CheckSuperGrid(game,mod);
        CheckValeLifecycle(game,mod);
        CheckSelectionLinks(game,mod);
        CheckAlloyFilter(game,mod);
        CheckReactorAutomation(game,mod);
        CheckReactorMotion(mod);
        CheckReactorPanel(mod,language=="en");
        CheckPopAppearance(mod);
        var memoryType=mod.GetType("Pudding.Slimes.MemorySteel",true);
        var definition=memoryType.GetMethod("Entry",find).Invoke(null,null);
        object Prop(string field)=>definition.GetType().GetProperty(field,find).GetValue(definition);
        Check((string)Prop("elementId")=="PuddingMemorySteel" && (string)Prop("materialCategory")=="ManufacturedMaterial" && Prop("state").ToString()=="Solid","memory steel element");
        Check((float)Prop("specificHeatCapacity")==.52f && (float)Prop("thermalConductivity")==40f,"memory steel heat");
        Check(Math.Abs((float)Prop("highTemp")-2073.15f)<.001f && (string)Prop("highTempTransitionTarget")=="MoltenSteel","memory steel melt");
        Check(new[]{"Metal","RefinedMetal","BuildableAny","Noncrushable","HideFromCodex"}.All(((string[])Prop("tags")).Contains),"memory steel construction and filters");
        Check((float)memoryType.GetField("Overheat",find).GetRawConstantValue()==225f && (float)memoryType.GetField("Decor",find).GetRawConstantValue()==.1f,"memory steel bonuses");
        var memoryHash=memoryType.GetField("HashId",find).GetValue(null);
        Check(!Enum.IsDefined(memoryHash.GetType(),memoryHash) && !memoryHash.Equals(mod.GetType("Pudding.Slimes.RoyalMaterial").GetField("HashId",find).GetValue(null)),"distinct memory steel ID");
        var memoryOre=Activator.CreateInstance(mod.GetType("Pudding.Slimes.MemorySteelOre",true));
        Check(game.GetType("IOreConfig").IsInstanceOfType(memoryOre) && memoryOre.GetType().GetProperty("ElementID").GetValue(memoryOre).Equals(memoryHash),"memory steel ore binding");
        var entries=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(definition.GetType()));
        var registerSteel=mod.GetType("Pudding.Slimes.MemorySteelEntry").GetMethod("Postfix",find);
        for(int pass=0;pass<2;++pass) registerSteel.Invoke(null,new object[]{entries});
        Check(entries.Count==1,"memory steel registered once");
        var alloy=orders.Single(x=>Materials(x,"results").ContainsKey("PuddingRoyalAlloy"));
        var required=new Dictionary<string,float>{{"TempConductorSolid",2000},{"Isoresin",100},{"Diamond",500},
            {"PuddingRainbowCore",10},{"PuddingMetalAdhesive",300},{"PuddingSteelCore",100}};
        var inputs=Materials(alloy,"ingredients");
        Check(inputs.Count==6 && required.All(pair=>inputs[pair.Key]==pair.Value),"six alloy inputs, no direct gel");
        Check(Materials(alloy,"results").Single().Value==3000 && (float)Read(alloy,"time")==120,"alloy yield and time");
        Check(Tags(alloy,"fabricators").Single()=="SupermaterialRefinery" && (string)Read(alloy,"requiredTech")=="PuddingRoyalMetallurgy","alloy station and unlock");
        const string oldAlloy="SupermaterialRefinery_I_TempConductorSolid_Isoresin_Diamond_PuddingRainbowCore_PuddingRefinedGel_O_PuddingRoyalAlloy";
        Check(manager.GetMethod("GetObsoleteRecipe",find).Invoke(registry,new object[]{oldAlloy})==alloy,"legacy alloy ID lookup");
        foreach(var gelId in new[]{"PuddingRefinedGel","PuddingPoorGel"}){
            var recipe=orders.Single(x=>Materials(x,"results").ContainsKey("PuddingMetalAdhesive") && Materials(x,"ingredients").ContainsKey(gelId));
            var raw=Materials(recipe,"ingredients");
            Check(raw.Count==2 && raw["Lime"]==10 && raw[gelId]==(gelId=="PuddingRefinedGel"?10:30),"gel and lime "+gelId);
            Check(Materials(recipe,"results").Single().Key=="PuddingMetalAdhesive" && Materials(recipe,"results").Single().Value==10,"binder yield "+gelId);
            Check(Tags(recipe,"fabricators").Single()=="MetalRefinery" && (float)Read(recipe,"time")==40,"binder station "+gelId);
        }
        manager.GetMethod("DestroyInstance",find).Invoke(null,null);
        foreach(string other in new[]{"PuddingRoyalAlloy","PuddingMemorySteel","PuddingStarDust","PuddingMetalAdhesive","PuddingSlimeGel","PuddingRoyalGel","PuddingGelCeramic","PuddingRefinedGel","PuddingPoorGel","PuddingCaramelGel"})
        {
            string art=(string)material.Invoke(null,new object[]{other});
            Check(seen.Add(art) && art=="pudding_item_"+other.Substring(7).ToLowerInvariant()+"_kanim","material art "+other);
        }
        var frame=mod.GetType("Pudding.Slimes.FramePlayback",true).GetMethod("Frame",find);
        foreach(var pair in new[]{(0,0),(431,431),(432,432),(623,623),(624,623),(815,623),(816,623)})
            Check((int)frame.Invoke(null,new object[]{pair.Item1,624})==pair.Item2,"compatibility playback holds last frame");
        var vent=mod.GetType("Pudding.Slimes.TitaniumVent",true);
        {
            var prefab=game.GetType("GeyserGenericConfig+GeyserPrefabParams",true);
            var ventEntries=(System.Collections.IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(prefab));
            var registerVent=vent.GetMethod("Postfix",find);
            registerVent.Invoke(null,new object[]{ventEntries});
            registerVent.Invoke(null,new object[]{ventEntries});
            Check(ventEntries.Count==1 && (string)prefab.GetField("id").GetValue(ventEntries[0])=="GeyserGeneric_pudding_titanium_nitrogen",
                "one titanium-nitrogen vent registration");
            var type=prefab.GetField("geyserType").GetValue(ventEntries[0]);
            float Setting(string key)=>(float)type.GetType().GetField(key).GetValue(type);
            Check(Setting("minRatePerCycle")==300f && Setting("maxRatePerCycle")==600f,
                "fivefold active-cycle titanium-nitrogen vent output");
            Check(Setting("maxPressure")==5f && Setting("minIterationLength")==600f && Setting("maxIterationLength")==900f &&
                Setting("minYearLength")==15000f && Setting("maxYearLength")==135000f,
                "unchanged titanium-nitrogen vent pressure and timing");
        }
        var selectMetal=vent.GetMethod("PickMetal",find);
        int hits=0;
        for(int roll=0;roll<100;roll++)
            if((bool)selectMetal.Invoke(null,new object[]{roll})) hits++;
        Check(hits==30,"30 out of 100 titanium outcomes");
        Check((float)vent.GetField("HotMetal",find).GetRawConstantValue()==4300f,"4300 K titanium");
        Check((float)vent.GetField("HotGas",find).GetRawConstantValue()==2700f,"2700 K nitrogen");
        // Drive the same final write used by the OnSimActivate prefix, with the game's
        // actual emitter/output types. No Unity objects are spawned by this offline test.
        {
            var cycleType=mod.GetType("Pudding.Slimes.TitaniumEruption",true);
            var emType=game.GetType("ElementEmitter",true);
            var em=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(emType);
            var cycle=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(cycleType);
            var field=emType.GetField("outputElement",find);
            var outputType=field.FieldType;
            var matter=mod.GetType("Pudding.Slimes.VentMatter",true);
            var nitrogen=matter.GetField("Nitrogen",find).GetValue(null);
            var titanium=matter.GetField("Steam",find).GetValue(null);
            Check(!nitrogen.Equals(titanium),"distinct element IDs");
        var matchGas=mod.GetType("Pudding.Slimes.NitrogenIcon",true).GetMethod("Matches",find);
        Check((bool)matchGas.Invoke(null,new object[]{nitrogen,"ui"}),"nitrogen UI override");
        Check(!(bool)matchGas.Invoke(null,new object[]{nitrogen,"idle1"}),"nitrogen idle unchanged");
        Check(!(bool)matchGas.Invoke(null,new object[]{titanium,"ui"}),"titanium gas unchanged");
        Check(!(bool)matchGas.Invoke(null,new object[]{Enum.Parse(nitrogen.GetType(),"Oxygen"),"ui"}),"oxygen unchanged");
            var rollVent=cycleType.GetMethod("Select",find);
            var commit=cycleType.GetMethod("Commit",find);
            var reset=cycleType.GetMethod("ResetRound",find);
            foreach(var name in new[]{"selected","metal","hasLast","lastMetal"})
                Check(cycleType.GetField(name,find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"vent save "+name);
            emType.GetField("emissionFrequency",find).SetValue(em,1f);
            emType.GetField("maxPressure",find).SetValue(em,5f);
            int metalWrites=0;
            for(int i=0;i<100;i++){
                int roll=i*37%100;
                reset.Invoke(cycle,null);
                rollVent.Invoke(cycle,new object[]{roll});
                for(int pass=0;pass<2;pass++){
                    if(pass==1)rollVent.Invoke(cycle,new object[]{roll<30?99:0});
                    var input=Activator.CreateInstance(outputType);
                    outputType.GetField("elementHash",find).SetValue(input,nitrogen);
                    outputType.GetField("massGenerationRate",find).SetValue(input,1.75f);
                    outputType.GetField("minOutputTemperature",find).SetValue(input,2700f);
                    outputType.GetField("useEntityTemperature",find).SetValue(input,true);
                    field.SetValue(em,input);
                    commit.Invoke(cycle,new[]{em});
                    object ReadVent(string key)=>outputType.GetField(key,find).GetValue(field.GetValue(em));
                    var isMetal=ReadVent("elementHash").Equals(titanium);
                    Check(ReadVent("elementHash").Equals(roll<30?titanium:nitrogen),"vent final hash");
                    Check((float)ReadVent("minOutputTemperature")==((roll<30)?4300f:2700f) && !(bool)ReadVent("useEntityTemperature"),"vent final temperature");
                    Check((float)ReadVent("massGenerationRate")==1.75f && (float)emType.GetField("maxPressure",find).GetValue(em)==5f,"vent rate and pressure");
                    Check((bool)cycleType.GetProperty("HasLast",find).GetValue(cycle) && (bool)cycleType.GetProperty("LastMetal",find).GetValue(cycle)==isMetal,"vent display");
                    if(isMetal && pass==0)metalWrites++;
                }
            }
            Check(metalWrites==30,"30 titanium writes in an exhaustive sweep");
            var tune=cycleType.GetField("Layers",find);
            foreach(int n in new[]{0,1,2,3,4,5}){
                int total=0;
                tune.SetValue(cycle,n);
                for(int roll=0;roll<100;roll++){
                    reset.Invoke(cycle,null);
                    rollVent.Invoke(cycle,new object[]{roll});
                    commit.Invoke(cycle,new[]{em});
                    object Output(string key)=>outputType.GetField(key,find).GetValue(field.GetValue(em));
                    bool isTi=Output("elementHash").Equals(titanium);
                    if(isTi)total++;
                    Check((float)Output("minOutputTemperature")==((isTi?4300f:2700f)+n*100f),"tuned temperature");
                    Check((float)Output("massGenerationRate")==1.75f,"retain native geotuned mass rate");
                    tune.SetValue(cycle,5-n);
                    rollVent.Invoke(cycle,new object[]{isTi?99:0});
                    commit.Invoke(cycle,new[]{em});
                    Check(Output("elementHash").Equals(isTi?titanium:nitrogen),"no mid-eruption reroll");
                    tune.SetValue(cycle,n);
                }
                Check(total==30+12*n,"titanium draws at layer "+n);
            }
            Console.WriteLine("PASS vent: 600 tuned outcomes, temperature, mass preservation, round stability");
        }
        var entryClass=game.GetType("ElementData.ElementEntry",true);
        {
            var liquids=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(entryClass));
            object waterEntry=Activator.CreateInstance(entryClass);
            entryClass.GetProperty("elementId").SetValue(waterEntry,"Water");
            var phase=entryClass.GetProperty("state");
            phase.SetValue(waterEntry,Enum.Parse(phase.PropertyType,"Liquid"));
            entryClass.GetProperty("tags").SetValue(waterEntry,new[]{"Water"});
            entryClass.GetProperty("highTempTransitionTarget").SetValue(waterEntry,"Steam");
            liquids.Add(waterEntry);
            foreach(string name in new[]{"Ethanol","Petroleum"})
            {
                object sample=Activator.CreateInstance(entryClass);
                entryClass.GetProperty("elementId").SetValue(sample,name);
                phase.SetValue(sample,Enum.Parse(phase.PropertyType,"Liquid"));
                entryClass.GetProperty("tags").SetValue(sample,name=="Ethanol"
                    ?new[]{"CombustibleLiquid"}:new[]{"CombustibleLiquid","PlastifiableLiquid"});
                liquids.Add(sample);
            }
            var addValeLiquids=mod.GetType("Pudding.Slimes.Chemistry.ValeMatter",true).GetMethod("Entries",find);
            addValeLiquids.Invoke(null,new object[]{liquids});
            addValeLiquids.Invoke(null,new object[]{liquids});
            CheckLiquidOutletColours(game,mod);
            CheckLemonCard(game,mod);
            CheckSolventArt(mod,entryClass,liquids);
            foreach(string name in new[]{"Dirt","Ice"}){
                object solid=Activator.CreateInstance(entryClass);
                entryClass.GetProperty("elementId").SetValue(solid,name);
                if(name=="Dirt"){
                    entryClass.GetProperty("materialCategory").SetValue(solid,"Farmable");
                    entryClass.GetProperty("tags").SetValue(solid,new[]{"BuildableAny"});
                    entryClass.GetProperty("highTemp").SetValue(solid,600f);
                    entryClass.GetProperty("highTempTransitionTarget").SetValue(solid,"Sand");
                }
                phase.SetValue(solid,Enum.Parse(phase.PropertyType,"Solid"));
                liquids.Add(solid);
            }
            addValeLiquids.Invoke(null,new object[]{liquids});
            addValeLiquids.Invoke(null,new object[]{liquids});
            object OnlySeaEntry(string id)=>liquids.Cast<object>().Single(row=>(string)entryClass.GetProperty("elementId").GetValue(row)==id);
            CheckReversiblePhases(mod,entryClass,OnlySeaEntry);
            CheckExtractPhases(entryClass,OnlySeaEntry);
            foreach(var row in liquids.Cast<object>()){
                string id=(string)entryClass.GetProperty("elementId").GetValue(row);
                if(!id.StartsWith("Pudding",StringComparison.Ordinal) || phase.GetValue(row).ToString()!="Liquid")continue;
                object Value(string field)=>entryClass.GetProperty(field).GetValue(row);
                Check(Value("lowTemp")!=null && Value("highTemp")!=null &&
                    Convert.ToDouble(Value("lowTemp"))<Convert.ToDouble(Value("highTemp")),id+" usable liquid temperature range");
                foreach(string prefix in new[]{"lowTemp","highTemp"}){
                    var target=(string)Value(prefix+"TransitionTarget");
                    var byproduct=(string)Value(prefix+"TransitionOreId");
                    double fraction=Convert.ToDouble(Value(prefix+"TransitionOreMassConversion"));
                    Check(!string.IsNullOrEmpty(target) && target!=id && fraction>=0 && fraction<1 &&
                        (fraction>0)==!string.IsNullOrEmpty(byproduct),id+" full transition "+prefix);
                    foreach(string dest in new[]{target,byproduct})
                        if(dest!=null && dest.StartsWith("Pudding",StringComparison.Ordinal))
                            Check(OnlySeaEntry(dest)!=null,id+" registered transition target "+dest);
                }
            }
            foreach(var variety in new[]{"Berry","Lemon","Coconut","Wheat","Blend"})
            foreach(var grade in new[]{"","Reserve"}){
                string wine="PuddingWine"+variety+grade,iceId="PuddingFrozen"+wine.Substring(7);
                var liquidRow=OnlySeaEntry(wine);var iceRow=OnlySeaEntry(iceId);
                object ReadWine(object obj,string prop)=>entryClass.GetProperty(prop).GetValue(obj);
                var style=mod.GetType("Pudding.Slimes.Chemistry.WineSet",true).GetMethod("Find",find).Invoke(null,new object[]{wine});
                float freeze=(float)style.GetType().GetField("Freeze",find).GetValue(style);
                Check(freeze<0 && Math.Abs(Convert.ToDouble(ReadWine(liquidRow,"lowTemp"))-(273.15+freeze))<.001 &&
                    ReadWine(iceRow,"lowTempTransitionTarget")==null &&
                    !((string[])ReadWine(iceRow,"tags")).Contains("HideFromCodex"),"frozen page visible, codex freezing point matches element "+wine);
                Check(phase.GetValue(liquidRow).ToString()=="Liquid" && phase.GetValue(iceRow).ToString()=="Solid" &&
                    (string)ReadWine(liquidRow,"lowTempTransitionTarget")==iceId &&
                    (string)ReadWine(iceRow,"highTempTransitionTarget")==wine &&
                    Math.Abs(Convert.ToDouble(ReadWine(liquidRow,"lowTemp"))-Convert.ToDouble(ReadWine(iceRow,"highTemp")))<.001 &&
                    (string)ReadWine(liquidRow,"highTempTransitionTarget")=="DirtyWater" &&
                    ReadWine(liquidRow,"highTempTransitionOreId")==null &&
                    Convert.ToDouble(ReadWine(liquidRow,"highTempTransitionOreMassConversion"))==0 &&
                    Math.Abs(Convert.ToDouble(ReadWine(liquidRow,"highTemp"))-323.15)<.001 &&
                    ((string[])ReadWine(liquidRow,"tags")).SequenceEqual(new[]{"PuddingCellarWine"}),"wine phases "+wine);
            }
            Console.WriteLine("PASS 10 wines + 10 ice variants: single registration, reversible freeze and full-mass conversion to DirtyWater");
            foreach(string kind in new[]{"BubbleberryPulp","LemonPulp","CoconutJuice","Wort"})
                Check(!liquids.Cast<object>().Any(row=>(string)entryClass.GetProperty("elementId").GetValue(row)=="PuddingFrozen"+kind),
                    "no separate juice ice "+kind);
            var frozenSea=OnlySeaEntry("PuddingSulfurSeaIce");
            var sludge=OnlySeaEntry("PuddingIndustrialSludge");
            Check(phase.GetValue(frozenSea).ToString()=="Solid" && phase.GetValue(sludge).ToString()=="Solid" &&
                (string)entryClass.GetProperty("highTempTransitionTarget").GetValue(frozenSea)=="PuddingSulfurSeawater" &&
                Math.Abs(Convert.ToDouble(entryClass.GetProperty("highTemp").GetValue(frozenSea))-258.15)<.001 &&
                entryClass.GetProperty("highTempTransitionTarget").GetValue(sludge)==null,"sea solids and thawing after repeated registration");
            object SeaField(object row,string property)=>entryClass.GetProperty(property).GetValue(row);
            var marker=OnlySeaEntry("PuddingSeaHeatSolids");
            Check((string)SeaField(sludge,"materialCategory")=="Organics" &&
                ((string[])SeaField(sludge,"tags")).SequenceEqual(new[]{"Compostable"}) &&
                SeaField(sludge,"highTemp")==null && SeaField(sludge,"highTempTransitionOreId")==null &&
                SeaField(sludge,"sublimateId")==null && (string)SeaField(OnlySeaEntry("Dirt"),"materialCategory")=="Farmable" &&
                (string)SeaField(OnlySeaEntry("Dirt"),"highTempTransitionTarget")=="Sand",
                "compostable industrial sludge, no cultivable soil, dehydration, off-gassing or dirt changes");
            Check(phase.GetValue(marker).ToString()=="Solid" &&
                ((string[])SeaField(marker,"tags")).SequenceEqual(new[]{"HideFromCodex","HideFromSpawnTool"}) &&
                (string)SeaField(marker,"materialCategory")=="IgnoreMaterialCategory",
                "sea byproduct is internal only and never tags ordinary sludge");
            CheckSeaHeat(mod);
            var bridge=mod.GetType("Pudding.Slimes.Chemistry.PhaseSolids",true);
            var processing=mod.GetType("Pudding.Slimes.Chemistry.CoreProcessing",true);
            var hashOf=mod.GetType("Pudding.Slimes.Chemistry.WetIds",true).GetMethod("HashOf",find);
            int PowderTier(string s)=>(int)bridge.GetMethod("PowderTier",find).Invoke(null,new[]{hashOf.Invoke(null,new object[]{s})});
            Check(PowderTier("PuddingSeaHeatSolids")==0 && PowderTier("PuddingIndustrialSludge")==0 &&
                PowderTier("Sucrose")==0 && PowderTier("Creature")==0,"phase markers are isolated");
            for(int i=1;i<=3;i++){
                var sol=OnlySeaEntry("PuddingCoreSolution"+i);
                var ore="PuddingCoreDeposit"+i;
                var markerRow=OnlySeaEntry(ore);
                Check((string)SeaField(markerRow,"materialCategory")=="IgnoreMaterialCategory" &&
                    ((string[])SeaField(markerRow,"tags")).SequenceEqual(new[]{"HideFromCodex","HideFromSpawnTool"}) &&
                    phase.GetValue(markerRow).ToString()=="Solid","internal powder drop "+i);
                Check(PowderTier(ore)==i && PowderTier("PuddingCorePowder"+i)==0 &&
                    (string)processing.GetMethod("Powder",find).Invoke(null,new object[]{PowderTier(ore)})=="PuddingCorePowder"+i,
                    "recover existing loose powder of the same tier "+i);
                foreach(var side in new[]{"lowTemp","highTemp"}){
                    bool cold=side=="lowTemp";
                    double c=cold?new[]{-4,-6,-8}[i-1]:new[]{104,106,108}[i-1];
                    double fraction=Convert.ToDouble(SeaField(sol,side+"TransitionOreMassConversion"));
                    Check(Math.Abs(Convert.ToDouble(SeaField(sol,side))-(273.15+c))<.001 &&
                        (string)SeaField(sol,side+"TransitionTarget")==(cold?"Ice":"Steam") &&
                        (string)SeaField(sol,side+"TransitionOreId")==ore && Math.Abs(fraction-.10)<1e-7,
                        "core solution "+i+" "+side);
                    foreach(double kg in new[]{.1,1,3.7,10,100,1150}){
                        double powder=kg*fraction,water=kg-powder;
                        Check(Math.Abs(water-9*powder)<kg*1e-6 && Math.Abs(kg-10*powder)<kg*1e-6,
                            "solution can be remade without tier or mass gain "+i+" "+side);
                    }
                }
                Check(!liquids.Cast<object>().Any(row=>(string)SeaField(row,"elementId")=="PuddingCorePowder"+i ||
                    (string)SeaField(row,"elementId")=="PuddingFrozenCoreSolution"+i),"no duplicate powder or frozen solution");
            }
            Console.WriteLine("PASS core solution separation: 3 tiers x 2 routes, 90% ice/steam + 10% original powder");
            var identity=mod.GetType("Pudding.Slimes.Chemistry.EssenceRecipe",true);
            var unique=new HashSet<int>();
            for(int tier=1;tier<=3;tier++)
            {
                var id="PuddingSlimeEssence"+tier;
                var entry=liquids.Cast<object>().Single(r=>(string)entryClass.GetProperty("elementId").GetValue(r)==id);
                Check(phase.GetValue(entry).ToString()=="Liquid" && entryClass.GetProperty("composition").GetValue(entry)==null,
                    id+" liquid, no fixed composition");
                Check(((string[])entryClass.GetProperty("tags").GetValue(entry)).Length==0 &&
                    (string)entryClass.GetProperty("highTempTransitionTarget").GetValue(entry)=="CarbonDioxide" &&
                    (string)entryClass.GetProperty("lowTempTransitionTarget").GetValue(entry)=="PuddingFrozenSlimeEssence"+tier,id+" isolated from water");
                object hash=identity.GetMethod("SlurryHash",find).Invoke(null,new object[]{tier});
                Check(unique.Add(Convert.ToInt32(hash)) &&
                    (int)identity.GetMethod("SlurryTier",find).Invoke(null,new[]{hash})==tier,id+" distinct liquid");
            }
            Console.WriteLine("PASS three distinct essence liquids, tier IDs, no preset product ratios");
        }
        var entrySet=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(entryClass));
        foreach(var basis in new[]{"SolidOxygen","LiquidOxygen","Oxygen","Iron","MoltenIron","IronGas"}){
            object sample=Activator.CreateInstance(entryClass);
            entryClass.GetProperty("elementId").SetValue(sample,basis);
            entrySet.Add(sample);
        }
        var addPhases=mod.GetType("Pudding.Slimes.VentMatter",true).GetMethod("Entries",find);
        addPhases.Invoke(null,new object[]{entrySet});
        addPhases.Invoke(null,new object[]{entrySet});
        var phasesById=entrySet.Cast<object>().ToDictionary(e=>(string)entryClass.GetProperty("elementId").GetValue(e));
        var phaseData=new[]{
            (id:"PuddingSolidNitrogen",  heat:1.04f, conductivity:.2f,   initial:5f),
            (id:"PuddingLiquidNitrogen", heat:1.04f, conductivity:.14f,  initial:18f),
            (id:"PuddingNitrogen",       heat:1.04f, conductivity:.253f, initial:295.15f),
            (id:"PuddingTitanium",       heat:.52f,  conductivity:160f,  initial:295.15f),
            (id:"PuddingMoltenTitanium", heat:.52f,  conductivity:22f,   initial:2400f),
            (id:"PuddingTitaniumGas",    heat:.52f,  conductivity:1f,    initial:4300f),
            (id:"PuddingSolidAmmonia",   heat:2.57f, conductivity:1.76f, initial:173.15f),
            (id:"PuddingLiquidAmmonia",  heat:4.414f,conductivity:.6881f,initial:218.15f),
            (id:"PuddingAmmoniaGas",     heat:2.244f,conductivity:.02064f,initial:293.15f)
        };
        Check(phasesById.Count==10+phaseData.Length && phasesById.ContainsKey("PuddingAmmoniaSolution") && phasesById.ContainsKey("PuddingUrea"),"vent and ammonia phases, idempotent");
        foreach(string id in new[]{"PuddingAmmoniaSolution","PuddingMixedEffluent"}){
            bool solution=id=="PuddingAmmoniaSolution";
            var fluid=phasesById[id];
            float ValueOf(string name)=>Convert.ToSingle(entryClass.GetProperty(name).GetValue(fluid));
            Check(ValueOf("maxMass")==(solution?950:1020) && ValueOf("specificHeatCapacity")==(solution?3.792f:3.63f) &&
                ValueOf("thermalConductivity")==(solution?.58f:.47f),"aqueous profile "+id);
            Check(ValueOf("lowTemp")==(solution?243.15f:265.15f) && ValueOf("highTemp")==(solution?378.15f:379.15f) &&
                ValueOf("highTempTransitionOreMassConversion")==(solution?.2f:.1f) &&
                (string)entryClass.GetProperty("highTempTransitionOreId").GetValue(fluid)==(solution?"PuddingAmmoniaGas":"PuddingIndustrialSludge"),"phase products "+id);
        }
        for(int i=0;i<phaseData.Length;i++){
            var expectedPhase=phaseData[i];
            Check(phasesById.TryGetValue(expectedPhase.id,out var phaseEntry),"phase "+expectedPhase.id);
            float PhaseValue(string key)=>(float)entryClass.GetProperty(key).GetValue(phaseEntry);
            Check(PhaseValue("specificHeatCapacity")==expectedPhase.heat,"heat "+expectedPhase.id);
            Check(PhaseValue("thermalConductivity")==expectedPhase.conductivity,"conductivity "+expectedPhase.id);
            Check(PhaseValue("defaultTemperature")==expectedPhase.initial,"spawn temperature "+expectedPhase.id);
            if(i%3==1){
                var (freezeAt,boilAt)=expectedPhase.id switch {
                    "PuddingLiquidNitrogen"=>(9f,31f),
                    "PuddingMoltenTitanium"=>(1941.15f,3560.15f),
                    "PuddingLiquidAmmonia"=>(195.42f,239.81f),
                    _=>throw new Exception("Missing phase boundaries for "+expectedPhase.id)
                };
                Check(PhaseValue("lowTemp")==freezeAt && PhaseValue("highTemp")==boilAt,"liquid range "+expectedPhase.id);
                Check((float)entryClass.GetProperty("highTemp").GetValue(phasesById[phaseData[i-1].id])==freezeAt,"melting "+expectedPhase.id);
                Check((float)entryClass.GetProperty("lowTemp").GetValue(phasesById[phaseData[i+1].id])==boilAt,"condensation "+expectedPhase.id);
            }
            if(i%3>0) Check((string)entryClass.GetProperty("lowTempTransitionTarget").GetValue(phaseEntry)==phaseData[i-1].id,"cold transition "+expectedPhase.id);
            if(i%3<2) Check((string)entryClass.GetProperty("highTempTransitionTarget").GetValue(phaseEntry)==phaseData[i+1].id,"hot transition "+expectedPhase.id);
        }
        {
            var ammonia=mod.GetType("Pudding.Slimes.AmmoniaMatter",true);
            var vapor=ammonia.GetField("Vapor",find).GetValue(null);
            var nitrogen=mod.GetType("Pudding.Slimes.VentMatter",true).GetField("Nitrogen",find).GetValue(null);
            var applyRates=mod.GetType("Pudding.Slimes.SlimeAtmosphereRates",true).GetMethod("Apply",find);
            var rates=(System.Collections.IDictionary)Activator.CreateInstance(applyRates.GetParameters()[0].ParameterType);
            var foreignGas=Enum.Parse(vapor.GetType(),"Oxygen");
            var release=mod.GetType("Pudding.Slimes.Chemistry.PhaseGases",true).GetMethod("IsVapor",find);
            bool Emits(object id)=>(bool)release.Invoke(null,new[]{id});
            Check(Emits(vapor) && Emits(nitrogen) && !Emits(foreignGas) && !Emits(Enum.Parse(vapor.GetType(),"Steam")) &&
                !Emits(ammonia.GetField("Effluent",find).GetValue(null)),"only ammonia and nitrogen secondary gases");
            rates[foreignGas]=.125f;
            var preserve=ammonia.GetMethod("ApplyPreservation",find);
            var storage=(System.Collections.IDictionary)Activator.CreateInstance(preserve.GetParameters()[0].ParameterType);
            for(int pass=0;pass<2;pass++){
                applyRates.Invoke(null,new object[]{rates});
                preserve.Invoke(null,new object[]{storage});
            }
            Check(rates.Count==3 && (float)rates[foreignGas]==.125f && (float)rates[nitrogen]==-.25f &&
                (float)rates[vapor]==1f,"nitrogen restores eyes, ammonia irritates, other gases unchanged");
            Check(storage.Count==1 && storage[Convert.ToInt32(vapor)]?.ToString()=="Sterilizing","only gaseous ammonia preserves food");
            foreach(var id in new[]{"PuddingNitrogen","PuddingAmmoniaGas"})
                Check((string)entryClass.GetProperty("materialCategory").GetValue(phasesById[id])=="Unbreathable",id+" remains unbreathable");
        }
        var freightFits=mod.GetType("Pudding.Slimes.BionicCargo",true).GetMethod("Fits",find);
        foreach(float mass in new[]{0f,1f,99.99f,100f,100.01f,500f})
            Check((bool)freightFits.Invoke(null,new object[]{mass,100f})==(mass>0 && mass<=100),"batch capacity");
        var actionRules=mod.GetType("Pudding.Slimes.BionicActions",true);
        var allowedClip=actionRules.GetMethod("Allowed",find);
        var stepAction=actionRules.GetMethod("Step",find);
        for(int t=1;t<=4;t++){
            foreach(var clipName in new[]{"fall_loop","land","jump_gap","fertilize_loop","harvest_loop","walk_loop","jump_up","jump_down","pickup","carry_loop","putdown","dig_loop","build_loop","climb_up","climb_down","plant_loop","operate_loop"}){
                int min=clipName=="build_loop"?2:clipName.StartsWith("climb_") || clipName=="fertilize_loop" || clipName=="harvest_loop" || clipName=="plant_loop" || clipName=="operate_loop"?3:1;
                Check((bool)allowedClip.Invoke(null,new object[]{t,clipName})==(t>=min),"work clip tier");
            }
            // BionicCharge.TransportTick plays these directly. ArtTests checks the clips per tier.
            foreach(var restraintClip in new[]{"capture_wait","capture","trussed","escape"})
                Check(!(bool)allowedClip.Invoke(null,new object[]{t,restraintClip}),"capture is not a work action "+restraintClip);
            for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++) foreach(bool cargo in new[]{true,false}){
                string key=(string)stepAction.Invoke(null,new object[]{t,x,y,cargo});
                bool legal=(t>=3 && x==0 && Math.Abs(y)==2) || (Math.Abs(x)==2 && y==0) || Math.Abs(x)<=1 && Math.Abs(y)<=1 && (x!=0 || (t>=3 && y!=0));
                Check(legal==(key!=null),"step eligibility");
                if(legal) Check((bool)allowedClip.Invoke(null,new object[]{t,key}),"step clip");
            }
        }
        var brules=mod.GetType("Pudding.Slimes.BionicRules",true);
        Check(Enumerable.Range(0,11).All(level=>(int)brules.GetMethod("Growth",find).Invoke(null,new object[]{4,level})==level) &&
            (int)brules.GetMethod("Slots",find).Invoke(null,new object[]{4})==5 &&
            (int)brules.GetMethod("LimitOrder",find).Invoke(null,new object[]{8,4,10})==2,"royal growth, slots and load");
        var pilotGate=mod.GetType("Pudding.Slimes.RoyalPilot",true).GetMethod("CanPilot",find);
        foreach(int level in new[]{0,4,5,10})foreach(int skill in new[]{5,19,20,50})
            Check((bool)pilotGate.Invoke(null,new object[]{level,skill})==(level>=5 && skill>=20),"royal pilot threshold");
        var scienceUnit=mod.GetType("Pudding.Slimes.BionicLeash",true);
        var scienceSample=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(scienceUnit);
        scienceUnit.GetField("researchRank",find).SetValue(scienceSample,3);
        int ChangeResearch(int tier,int direction){
            scienceUnit.GetField("tier",find).SetValue(scienceSample,tier);
            scienceUnit.GetMethod("ShiftResearch",find).Invoke(scienceSample,new object[]{direction});
            return (int)scienceUnit.GetProperty("ResearchRank",find).GetValue(scienceSample);
        }
        Check(ChangeResearch(3,1)==3 && ChangeResearch(4,1)==4 && ChangeResearch(4,1)==5 &&
            ChangeResearch(4,1)==5,"research royal-only, capped at 5");
        for(int expected=4;expected>=0;expected--)Check(ChangeResearch(4,-1)==expected,"decrease research rank");
        Check(ChangeResearch(4,-1)==0 && ChangeResearch(4,1)==1 && (bool)scienceUnit.GetField("replan",find).GetValue(scienceSample),
            "disable research and resume with a new plan");
        var panelType=mod.GetType("Pudding.Slimes.BionicSkillScreen",true);
        var positionOf=panelType.GetMethod("PriorityRow",find);
        int[][] visibleJobs={new[]{0,1},new[]{0,1,2,5},new[]{0,1,2,3,4,5},new[]{0,1,2,3,4,5}};
        for(int tierIndex=0;tierIndex<4;tierIndex++)for(int stat=0;stat<6;stat++)
            Check((int)positionOf.Invoke(null,new object[]{tierIndex+1,stat})==Array.IndexOf(visibleJobs[tierIndex],stat),
                "compact unlocked jobs without changing job IDs");
        var extraActions=new[]{"Science","SelectShip","Command","ChipDelivery"}.Select(k=>(int)panelType.GetField(k,find).GetRawConstantValue()).ToArray();
        Check(extraActions.SequenceEqual(new[]{29,30,31,32}),"royal and delivery controls distinct from eight skills and five chip slots");
        // A call to Prioritizable.AddRef(GameObject) by itself is a no-op on a loose entity.
        var chassisFactory=mod.GetType("Pudding.Slimes.BionicParts",true).GetMethod("AddItems",find);
        var factoryCode=chassisFactory.GetMethodBody().GetILAsByteArray();
        bool addsPriority=false;
        for(int pc=0;pc+4<factoryCode.Length;pc++){
            if(factoryCode[pc]!=0x28 || factoryCode[pc+4]!=0x2b)continue;
            int token=BitConverter.ToInt32(factoryCode,pc+1);
            var called=chassisFactory.Module.ResolveMethod(token);
            if(called.Name=="AddOrGet" && called.GetGenericArguments().Any(arg=>arg.Name=="Prioritizable")){
                addsPriority=true;
                break;
            }
        }
        Check(addsPriority,"chip fetch priority requires a component on the bionic prefab");
        var chipRank=panelType.GetMethod("ChipRank",find);
        for(int priority=1;priority<=9;priority++)for(int click=-1;click<=1;click++)
            Check((int)chipRank.Invoke(null,new object[]{priority,click})==Math.Min(9,Math.Max(1,priority+click)),
                "chip fetch priority bound "+priority+" / "+click);
        var royalRange=mod.GetType("Pudding.Slimes.BionicRange",true).GetMethod("Inside",find);
        foreach(int x in new[]{-41,-40,0,40,41})foreach(int y in new[]{-21,-20,0,20,21})
            Check((bool)royalRange.Invoke(null,new object[]{4,x,y})==(Math.Abs(x)<=40 && Math.Abs(y)<=20),"royal range boundaries");
        var stationAccess=mod.GetType("Pudding.Slimes.BionicLeash",true).GetMethod("RoyalMachineId",find);
        foreach(string id in new[]{"PuddingBasicChemicalStation","PuddingAdvancedChemicalStation","OrbitalResearchCenter","ChemicalRefinery"})
            Check((bool)stationAccess.Invoke(null,new object[]{id}),"royal operation "+id);
        var initialStats=brules.GetMethod("Initial",find);
        int[,] expectedStats={{2,2,-1,-1,-1,-1},{3,3,2,-1,-1,2},{4,4,3,2,2,3},{5,5,4,3,5,4}};
        for(int r=0;r<4;r++) for(int c=0;c<6;c++)
            Check((int)initialStats.Invoke(null,new object[]{r+1,c})==expectedStats[r,c],"tier attribute");
        Check((float)brules.GetField("MovementMultiplier",find).GetRawConstantValue()==1f,"fixed movement");
        Check((int)brules.GetMethod("Bonus",find).Invoke(null,new object[]{5})==0,"no athletics booster");
        var states=new[]{"idle_loop","charging_loop","sleep_loop"};
        string[,] actions={{null,"charge_pre","sleep_pre"},{"charge_pst",null,"sleep_from_charge"},{"wake_up","charge_from_sleep",null}};
        for(int r=0;r<3;r++) for(int c=0;c<3;c++)
            Check((string)brules.GetMethod("Transition",find).Invoke(null,new object[]{states[r],states[c]})==actions[r,c],"face transitions");
        for(int k=0;k<=100;k++)
            Check(System.Math.Abs((float)brules.GetMethod("BlinkDelay",find).Invoke(null,new object[]{k/100f})-(3f+.04f*k))<.0001f,"blink interval");
        var chargeMethod=mod.GetType("Pudding.Slimes.BionicRules",true).GetMethod("Charge",find);
        for(int tierIndex=1;tierIndex<=4;tierIndex++){
            float energy=7200f*tierIndex;
            for(int step=0;step<150*tierIndex;step++){
                Check((float)chargeMethod.Invoke(null,new object[]{energy,tierIndex,.2f,false})==energy,"charge paused");
                energy=(float)chargeMethod.Invoke(null,new object[]{energy,tierIndex,.2f,true});
                Check(energy==7200*tierIndex+192*(step+1),"charge rate");
            }
            Check(energy==36000*tierIndex,"charge duration");
            Check((float)chargeMethod.Invoke(null,new object[]{energy,tierIndex,10f,true})==energy,"no overcharge");
        }
        var fit=mod.GetType("Pudding.Slimes.BionicRules",true).GetMethod("Fits",find);
        for(int used=0;used<=21;used++) for(int grade=0;grade<=4;grade++)
            Check((bool)fit.Invoke(null,new object[]{used,grade})==(grade>=1 && grade<=4 && used+(grade==4?6:grade)<=20),"Bionic capacity");
        var limitOrder=brules.GetMethod("LimitOrder",find);
        for(int used=0;used<=21;used++)for(int tier=1;tier<=4;tier++)
            foreach(int n in new[]{-1,0,1,2,3,10,20,99}){
                int load=tier==4?6:tier;
                int expected=Math.Max(0,Math.Min(n,(20-used)/load));
                Check((int)limitOrder.Invoke(null,new object[]{used,tier,n})==expected,"finite assembler queue within load");
            }
        var clip=mod.GetType("Pudding.Slimes.StationMotion",true).GetMethod("Clip",find);
        foreach(bool operational in new[]{false,true})
        foreach(bool active in new[]{false,true})
            Check((string)clip.Invoke(null,new object[]{operational,active})==
                (!operational?"off":active?"working_loop":"idle"),"station motion");
        Check(game.GetType("SapTree",true).GetField("foodItem",find)!=null,"52B food target");
        Check(game.GetType("SapTree+StatesInstance",true).GetField("feedExtents",find)!=null,"52B feeding area");
        foreach(var field in new[]{"videoPlayer","closeButton","proceedButton","videoSkippable","fadeOverlay"})
            Check(game.GetType("VideoScreen",true).GetField(field,find)!=null,"VideoScreen."+field);
        var first=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp-firstpass.dll"));
        Check(first.GetType("KScreenManager",true).GetField("screenStack",find)!=null,"screen stack");
        foreach(string pair in new[]{"RoyalReunion:met,elapsed,near,mirror,milestones","QueenCare:tame,crownSeconds","RoyalCall:tame,requested,affinity,choice,lastCycle","PrincessTrigger:dueAt,started","PrincessFlight:phase,target,impactX,impactY","PrincessWreck:inspected,rescued","PrincessCare:paid"})
        {
            string[] fields=pair.Split(':');
            Type owner=mod.GetType("Pudding.Slimes."+fields[0],true);
            foreach(string name in fields[1].Split(','))
                Check(owner.GetField(name,find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"story save: "+name);
        }
        var care=mod.GetType("Pudding.Slimes.PrincessCare",true);
        var origin=care.GetField("origin",find);
        Check(origin.GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"royal origin survives saves");
        var restore=care.GetMethod("RestoreOrigin",find);
        Check(restore.GetCustomAttributesData().Any(a=>a.AttributeType.Name.StartsWith("OnDeserialized")),"legacy royal migration");
        var royal=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(care);
        var story=care.GetProperty("StoryActor",find);
        Check(!(bool)story.GetValue(royal),"fresh placement is not a story rescue");
        foreach(string source in new[]{"Sandbox","Unknown","Rescue"})
        {
            origin.SetValue(royal,Enum.Parse(origin.FieldType,source));
            restore.Invoke(royal,null);
            Check((bool)story.GetValue(royal)==(source!="Sandbox"),"royal load "+source);
        }
        var diet=game.GetType("Diet+Info",true);
        var ctor=diet.GetConstructors().Single(c=>c.GetParameters().Length==10);
        var parameters=ctor.GetParameters();
        var rules=mod.GetType("Pudding.Slimes.Rules",true);
        var gel=rules.GetMethod("GelKg");
        int samples=0;
        foreach(float kcal in new float[]{600,800,1450,1600,1800,1840,2240,2400,2800,2862.5f,6400})
        {
            float rate=(float)gel.Invoke(null,new object[]{kcal});
            var values=parameters.Select(p=>p.IsOptional?p.DefaultValue:null).ToArray();
            values[0]=Activator.CreateInstance(parameters[0].ParameterType);
            values[1]=Activator.CreateInstance(parameters[1].ParameterType);
            values[2]=kcal*1000f;
            values[3]=rate;
            var row=ctor.Invoke(values);
            foreach(float meal in new float[]{0,50,300,400,500,700,2500,5000})
            {
                Func<string,float,float> call=(name,x)=>(float)diet.GetMethod(name).Invoke(row,new object[]{x});
                float mass=call("ConvertCaloriesToConsumptionMass",meal*1000f);
                float output=call("ConvertConsumptionMassToProducedMass",mass);
                Check(Math.Abs(output-meal*.02f)<.0001f,"gel mass");
                Check(Math.Abs(call("ConvertConsumptionMassToCalories",call("ConvertProducedMassToConsumptionMass",output))-meal*1000f)<1f,"roundtrip");
                samples++;
            }
        }
        var dessertType=mod.GetType("Pudding.Slimes.Species",true);
        var pudding=dessertType.GetMethod("Lookup").Invoke(null,new object[]{"PuddingPuddingSlime"});
        foreach(float kcal in new float[]{1200,1600,3000,4000,6000,8000})
        {
            var values=parameters.Select(p=>p.IsOptional?p.DefaultValue:null).ToArray();
            values[0]=Activator.CreateInstance(parameters[0].ParameterType);
            values[1]=Activator.CreateInstance(parameters[1].ParameterType);
            values[2]=kcal*1000f;
            values[3]=dessertType.GetMethod("GelForFood").Invoke(pudding,new object[]{kcal});
            var row=ctor.Invoke(values);
            foreach(float portion in new float[]{0,.05f,.25f,.5f,1})
            {
                var mass=diet.GetMethod("ConvertCaloriesToConsumptionMass").Invoke(row,new object[]{kcal*1000f*portion});
                var output=(float)diet.GetMethod("ConvertConsumptionMassToProducedMass").Invoke(row,new[]{mass});
                Check(Math.Abs(output-kcal*portion/200f)<.0001f,"caramel gel mass");
                samples++;
            }
        }
        var life=mod.GetType("Pudding.Slimes.SlimeLife",true);
        var giftType=mod.GetType("Pudding.Slimes.Gift",true);
        var speciesType=mod.GetType("Pudding.Slimes.Species",true);
        {
            var callType=mod.GetType("Pudding.Slimes.RanchCallProgress",true);
            object callState=Activator.CreateInstance(callType);
            bool Stalled(int cost,float elapsed)=>(bool)callType.GetMethod("Expired",find).Invoke(callState,new object[]{cost,elapsed});
            for(int distance=20;distance>=1;distance--)Check(!Stalled(distance,1),"allow long ranch approach");
            Check(!Stalled(2,8) && Stalled(1,1),"release blocked ranch call even if pacing");
            callState=Activator.CreateInstance(callType);
            Check(!Stalled(-1,8) && !Stalled(3,3),"route recovered before ranch timeout");
            var drinker=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(life);
            var lightningSpecies=((Array)speciesType.GetField("All").GetValue(null)).Cast<object>().First(x=>(string)speciesType.GetField("Key").GetValue(x)=="Lightning");
            life.GetField("species",find).SetValue(drinker,lightningSpecies);
            bool EndMilk(int cell,int feeder,float elapsed)=>(bool)life.GetMethod("EndStaleDrink",find).Invoke(drinker,new object[]{cell,feeder,elapsed});
            Check(!EndMilk(42,42,4) && EndMilk(42,142,.2f),"milk stops on displacement");
            life.GetMethod("BeginMilk",find).Invoke(drinker,null);
            Check(!EndMilk(42,42,14) && EndMilk(42,42,1),"stalled drinking times out");
            life.GetMethod("BeginMilk",find).Invoke(drinker,null);
            Check(EndMilk(42,-1,.2f),"missing feeder releases drink");
        }
        {
            var printer=mod.GetType("Pudding.Slimes.SlimeEggPackages",true);
            var package=game.GetType("CarePackageInfo",true);
            var pool=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(package));
            for(int pass=0;pass<2;pass++)printer.GetMethod("Postfix",find).Invoke(null,new object[]{pool});
            var starters=new[]{"Blue","Verdant","Mud","Frost","Amber","Tidal"};
            var regions=new[]{"subworlds/sandstone/SandstoneStart","subworlds/forest/ForestStart","expansion1::subworlds/swamp/SwampStart","dlc2::subworlds/icecaves/IceCavesStart","dlc4::subworlds/garden/GardenStart","dlc5::subworlds/beach/BeachStart"};
            Check(!pool.Cast<object>().Any(x=>(string)package.GetField("id").GetValue(x)=="PuddingBubbleSlimeCrystal"),"no Bubble egg in printing pod");
            var flight=mod.GetType("Pudding.Slimes.BubbleFlight",true);
            bool InRange(int x,int y)=>(bool)flight.GetMethod("Within",find).Invoke(null,new object[]{x,y});
            bool Fuel(float f,float t)=>(bool)flight.GetMethod("Enough",find).Invoke(null,new object[]{f,t});
            Check(InRange(-24,5)&&InRange(24,-5)&&!InRange(25,1)&&!InRange(0,6)&&!InRange(0,-6),"bubble flight bounds");
            bool FlyMedium(bool gas,bool vacuum)=>(bool)flight.GetMethod("Medium",find).Invoke(null,new object[]{gas,vacuum});
            Check(FlyMedium(false,true)&&FlyMedium(true,false)&&!FlyMedium(false,false),"bubble flight gas and vacuum only");
            Check(Fuel(40,15)&&!Fuel(39,15)&&!Fuel(100,0),"reserve 20 for landing");
            Check(pool.Count==6,"six basic egg offers after reconfiguration");
            foreach(var key in starters){
                var pkg=pool.Cast<object>().Single(x=>(string)package.GetField("id").GetValue(x)=="Pudding"+key+"SlimeCrystal");
                Check((float)package.GetField("quantity").GetValue(pkg)==3f && package.GetField("requirement").GetValue(pkg)!=null,"three eggs with live requirement "+key);
            }
            foreach(var slime in (Array)speciesType.GetField("All").GetValue(null)){
                string key=(string)speciesType.GetField("Key").GetValue(slime);
                foreach(int day in new[]{9,10,24,25,49,50,80})
                for(int i=0;i<9;i++){
                    string home=i==6?"expansion1::worlds/PuddingDewdrop":i==7?"expansion1::worlds/PuddingDewdropClassic":"vanilla";
                    string region=i<6?regions[i]:null;
                    bool local=i<6?key==starters[i]:i!=8 && (key=="Blue"||key=="Verdant");
                    bool expected=day>=25?starters.Contains(key):day>=10 && local;
                    bool actual=(bool)printer.GetMethod("Unlocked",find).Invoke(null,new object[]{slime,day,home,region});
                    Check(actual==expected,"egg offer "+key+" "+day+" "+i);
                }
            }
        }
        var hashes=new HashSet<string>(Enum.GetNames(game.GetType("SimHashes",true)));
        var resinDietText=(string)speciesType.GetMethod("ResinDietHint").Invoke(null,null);
        Check(resinDietText.Contains(language=="en"?"-85 to 40":"-85～40"),"resin codex comfort range");
        var coldRule=mod.GetType("Pudding.Slimes.Variants",true).GetMethod("ConfigureColdTolerance",
            BindingFlags.NonPublic|BindingFlags.Static);
        Check(coldRule!=null,"resin cold tolerance registered");
        var factoryBody=mod.GetType("Pudding.Slimes.SlimeFactory",true)
            .GetMethod("MakeOne",BindingFlags.NonPublic|BindingFlags.Static).GetMethodBody().GetILAsByteArray();
        Check(Enumerable.Range(0,factoryBody.Length-4).Any(i=>factoryBody[i]==0x28 &&
            BitConverter.ToInt32(factoryBody,i+1)==coldRule.MetadataToken),"shared adult and baby factory applies cold tolerance");
        var climateType=game.GetType("CritterTemperatureMonitor+Def",true);
        foreach(string form in new[]{"ResinSlime","ResinSlimeBaby","MossySlime","MossySlimeBaby"}){
            var kind=speciesType.GetMethod("Lookup").Invoke(null,new object[]{"Pudding"+form});
            var climate=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(climateType);
            float Limit(string key)=>(float)climateType.GetField("temperature"+key).GetValue(climate);
            climateType.GetField("temperatureColdUncomfortable").SetValue(climate,283.15f);
            climateType.GetField("temperatureColdDeadly").SetValue(climate,228.15f);
            climateType.GetField("temperatureHotUncomfortable").SetValue(climate,313.15f);
            climateType.GetField("temperatureHotDeadly").SetValue(climate,373.15f);
            coldRule.Invoke(null,new[]{kind,climate});
            bool resin=form.StartsWith("Resin");
            Check(Math.Abs(Limit("ColdUncomfortable")-(resin?188.15f:283.15f))<.001f &&
                  Math.Abs(Limit("ColdDeadly")-(resin?173.15f:228.15f))<.001f,"cold limits "+form);
            Check(Limit("HotUncomfortable")==313.15f && Limit("HotDeadly")==373.15f,"heat limits "+form);
            if(resin)foreach(float kelvin in new[]{190.65f,198.15f,200f,227f,233.15f,258.15f})
                Check(kelvin>=Limit("ColdUncomfortable") && kelvin>Limit("ColdDeadly"),"Ceres nectar "+form+" "+kelvin);
        }
        foreach(string amount in new[]{"120 kg","60 kg","12 kg","6 kg","480 kg","240 kg","2,000"})
            Check(resinDietText.Contains(amount),"resin codex "+amount);
        var resinSetup=mod.GetType("Pudding.Slimes.Variants",true).GetMethod("Configure");
        var resinRows=(System.Collections.IList)Activator.CreateInstance(resinSetup.GetParameters()[3].ParameterType);
        var resinKind=speciesType.GetMethod("Lookup").Invoke(null,new object[]{"PuddingResinSlime"});
        resinSetup.Invoke(null,new object[]{null,resinKind,true,resinRows});
        Check(resinRows.Count==3,"three liquid energy densities");
        foreach(string liquid in new[]{"PhytoOil","SugarWater","NaturalResin"})
        {
            Check(hashes.Contains(liquid),"plastic feed element "+liquid);
            bool oil=liquid=="PhytoOil";
            float kg=(float)speciesType.GetMethod("PlasticMealKg").Invoke(null,new object[]{oil});
            var values=parameters.Select(p=>p.IsOptional?p.DefaultValue:null).ToArray();
            values[0]=Activator.CreateInstance(parameters[0].ParameterType);
            values[1]=Activator.CreateInstance(parameters[1].ParameterType);
            values[2]=500000f/kg;
            values[3]=0f;
            var row=ctor.Invoke(values);
            float calories=(float)diet.GetMethod("ConvertConsumptionMassToCalories").Invoke(row,new object[]{60f});
            float mass=(float)diet.GetMethod("ConvertCaloriesToConsumptionMass").Invoke(row,new object[]{500000f});
            Check(Math.Abs(calories-(oil?250000f:500000f))<.1f,"calories per 60kg "+liquid);
            Check(Math.Abs(mass-(oil?120f:60f))<.001f,"kg per 500kcal "+liquid);
            var liveRow=resinRows.Cast<object>().Single(r=>((System.Collections.IEnumerable)diet.GetProperty("consumedTags").GetValue(r)).Cast<object>().Single().ToString()==liquid);
            foreach(float kcal in new[]{50f,500f,2000f}){
                float actual=(float)diet.GetMethod("ConvertCaloriesToConsumptionMass").Invoke(liveRow,new object[]{kcal*1000f});
                float book=(float)speciesType.GetMethod("ResinLiquidKg").Invoke(null,new object[]{kcal,oil});
                Check(Math.Abs(actual-book)<.001f && Math.Abs(book-kcal*(oil?.24f:.12f))<.001f,"resin registered kcal and kg "+liquid);
            }
            samples++;
        }
        foreach(object spec in (Array)speciesType.GetField("All").GetValue(null))
        {
            var key=(string)speciesType.GetField("Key").GetValue(spec);
            foreach(object item in (Array)giftType.GetMethod("Pool").Invoke(null,new[]{key}))
            {
                var code=(string)giftType.GetField("Material").GetValue(item);
                Check(code=="BasicFabric" || hashes.Contains(code), "unknown element: "+code);
            }
        }
        foreach(string f in new[]{"water","exposure","queued","batch","oxygen","initializedScales","oreFuel","richFuel","daySeconds","litSeconds","lastNight","nightOk","working","workedNights","phase","locked","happySeconds","preferredKcal","moistFor","pendingNatural","paid","deathStarted","deathElapsed","loopElapsed"})
            Check(life.GetField(f,find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"save: "+f);
        foreach(string f in new[]{"staticPresses","popCharged","lightningDay","grumpy"})
            Check(life.GetField(f,find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"save electric: "+f);
        foreach(string f in new[]{"ultimateStarted","starEnergy","daylight","summon","eaten","resin","budgetDay","ventElapsed","restTimer","resting","solarPause"})
            Check(life.GetField(f,find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"save ultimate: "+f);
        foreach(string pair in new[]{"LightningRod.stored","LightningRod.lastConverted","Starfall.material","Starfall.kg","Starfall.delivered","RainbowExposure.seconds",
            "RoyalReunion.mother","RoyalReunion.daughter","PrincessCare.preferredKcal",
            "PrincessImpact.Queen","PrincessWreck.Queen","PrincessWreck.inspected","PrincessWreck.rescued"}){
            var fields=pair.Split('.');
            Check(mod.GetType("Pudding.Slimes."+fields[0],true).GetField(fields[1],find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),pair);
        }
        foreach(string element in new[]{"Tungsten","Diamond","Graphite","Niobium","Fullerene","Iridium","Resin"})
            Check(hashes.Contains(element),"ultimate resource "+element);
        var feeder=mod.GetType("Pudding.Slimes.FeederSupport",true);
        var permitsFeeding=feeder.GetMethod("UsesFeeder",find);
        foreach(string form in new[]{"Slime","SlimeBaby"})
        foreach(string key in new[]{"Resin","Mossy","Firefly","Gamma","Princess","Queen","Experiment"})
            Check((bool)permitsFeeding.Invoke(null,new object[]{"Pudding"+key+form})==(key!="Resin"),"feeder source "+key+form);
        Check((bool)permitsFeeding.Invoke(null,new object[]{"ThirdPartyCreature"}),"keep other feeder categories");
        var merge=feeder.GetMethod("Merge",find).MakeGenericMethod(typeof(string));
        var filters=new List<string>{"Hatch","ModdedCritter"};
        string[] extra={"Blue","Queen","Princess","Experiment","Blue"};
        for(int pass=0;pass<2;pass++)merge.Invoke(null,new object[]{filters,extra});
        Check(string.Join(",",filters)=="Hatch,ModdedCritter,Blue,Queen,Princess,Experiment","feeder categories");
        var sourceRule=feeder.GetMethod("AllowedSource",find);
        bool CanEat(bool stored,string holder,bool contained)=>
            (bool)sourceRule.Invoke(null,new object[]{stored,holder,contained});
        Check(CanEat(false,null,false) && !CanEat(true,null,false),"loose and in transit");
        Check(CanEat(true,"CreatureFeeder",true) && !CanEat(true,"CreatureFeeder",false),"feeder and removed stack");
        foreach(string holder in new[]{"StorageLocker","Refrigerator","MilkFeeder","Minion","ConveyorInbox"})
            Check(!CanEat(true,holder,true),"protected inventory "+holder);
        var stationType=mod.GetType("Pudding.Slimes.SlimeFacility",true);
        var drinkOrigin=stationType.GetMethod("DrinkOrigin",find);
        foreach(bool rotated in new[]{true,false}) foreach(bool left in new[]{true,false}) foreach(float width in new[]{1f,1.085f}) {
            float x=(float)drinkOrigin.Invoke(null,new object[]{10.5f,rotated,left,width});
            Check(Math.Abs(x+(left?-.84f:.84f)*width-(10.5f+(rotated?.34f:-.34f)))<.00001f,"2x2 drink contact");
        }
        var factor=stationType.GetMethod("Weight",find);
        foreach(string stem in new[]{"drink","drink_cramped","cc_working"})
        {
            float F(string seq,float u)=>(float)factor.Invoke(null,new object[]{stem+seq,u});
            Check(F("_pre",0)==0 && F("_pre",1)==1 && F("_pst",0)==1 && F("_pst",1)==0,"restore position "+stem);
            for(int i=0;i<30;i++)
                Check(F("_pre",i/30f)<=F("_pre",(i+1)/30f) && F("_pst",i/30f)>=F("_pst",(i+1)/30f),"blend "+stem);
        }
        Check(all.Where(t=>t.GetInterfaces().Any(i=>i.Name=="IMultiEntityConfig")).Select(t=>t.Name).OrderBy(n=>n)
                .SequenceEqual(new[]{"Adults","Babies","Goods","PuddingPuffpodConfig","ValePlants"}),"entity loader identities");
        CheckFruitPrep(game,mod);
        CheckKegControls(game,mod);
        CheckPulseOrders(game,mod);
        Console.WriteLine("PASS: "+checks+" API checks, "+hooks+" patch targets, "+samples+" real Diet.Info conversions");
    }
}
