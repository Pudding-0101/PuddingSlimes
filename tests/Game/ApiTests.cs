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
        Check(custom.Length==25 && fluids.Count==custom.Length,"all physical chemistry liquids registered once");
        Check(Math.Abs(Cp("PuddingSulfurSeawater")-3.65)<.001 &&
            Value("PuddingSulfurSeawater","defaultMass")==1150 &&
            (string)entry.GetProperty("lowTempTransitionTarget").GetValue(fluids["PuddingSulfurSeawater"])=="PuddingSulfurSeaIce" &&
            entry.GetProperty("highTempTransitionTarget").GetValue(fluids["PuddingSulfurSeawater"])==null,"seawater, no second vanilla boiling route");
        var settings=mod.GetType("Pudding.Slimes.Chemistry.WetChemSettings",true);
        Check((float)settings.GetProperty("SettleSeconds",fields).GetValue(null)==300f &&
            (float)settings.GetProperty("AcceleratedSeconds",fields).GetValue(null)==20f,"natural and flocculated settling times");
        var tank=mod.GetType("Pudding.Slimes.Chemistry.WetSeparation",true);
        Check(!tank.GetFields(fields).Any(f=>f.Name.StartsWith("mesh",StringComparison.OrdinalIgnoreCase)) &&
            (string)mod.GetType("Pudding.Slimes.Chemistry.FiberFilter",true).GetField("Id",fields).GetRawConstantValue()=="PuddingFiberFilter",
            "mesh kept as a product without a tank slot or delivery");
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
        Console.WriteLine("PASS 24 liquid profiles, 81 recovery heat balances, water and ethanol evaporation");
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
        Check(ids.Count==4 && tags.Length==3 && (int)models.GetProperty("RobotId",f).GetValue(null)==-3,
            "three distinct door rows and stock default after repeated registration");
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
        var expected=new[]{"GoLeft","GoRight","Neither"};
        for(int i=0;i<3;i++){
            int key=(int)reg.GetMethod("GetTagId",f).Invoke(registry,new[]{tags.GetValue(i)});
            Check(key==-0x50554401-i && key==(int)models.GetMethod("Id",f).Invoke(null,new object[]{i+1}),"stable door ID "+i);
            if(i<2)permissions.Add(Activator.CreateInstance(saved.FieldType.GetGenericArguments()[0],key,Enum.Parse(permission,expected[i])));
        }
        for(int i=0;i<3;i++)
            Check(lookup.Invoke(target,new object[]{-0x50554401-i,robot}).ToString()==expected[i],"per-tier saved permission "+i);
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
              "These adorable aliens bounce everywhere they go. They may look a little goofy, but they’ve built an advanced civilization.\nThey float effortlessly on water, yet they can’t swim at all.\nAnd they always leave the place sticky!\nFavorite foods and comfortable surroundings can make them even happier.\nA happy, tame adult may become Overjoyed, hug a passing Duplicant and leave a mystery gift.":
              "来自外星的可爱生物，蹦蹦跳跳的，虽然看起来很憨厚，却发展出了先进的文明。\n它们能轻易浮在水面上，却完全不会游泳。\n它们总是把家里弄得黏糊糊的！\n喂食它们偏爱的食物，或为它们营造舒适的环境，都能进一步提升幸福度。\n幸福度足够高时，驯服的成年史莱姆有机会变得雀跃，主动拥抱路过的复制人，留下一份神秘礼物。"),"five-line family introduction with happiness, joy and gift");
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
            const string hover="Chemistry.LiquidOutletHover";
            string Caption(string machine,string port,int slot=0)=>
                (string)Call("Chemistry.LiquidControlLabels","Caption",Enum.Parse(T("Chemistry.LiquidDevice"),machine),
                    Enum.Parse(T("Chemistry.LiquidOutlet"),port),slot);
            Check(T("Chemistry.LiquidControlScreen").BaseType.Name=="SideScreenContent","native Config side screen");
            Check(Caption("Mixer","Mixture")== (english?"Mixed liquid":"调配液") &&
                Caption("Settler","None")== (english?"Diluted gel":"稀释凝胶液"),"new mixer output and settler inlet");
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
                Product("Nutrient")== (english?"Basic Nutrient Solution":"初级营养液"),"extractor and settling outlets");
            Check(Product("Condensate","Water",true)==(english?"Water":"清水") &&
                Product("Condensate","X")== (english?"Recovered solvent · X":"回收溶剂 · X") &&
                Product("Concentrate","Y")=="Y","distiller switches products");
            Check(Product("CoolantReturn")== (english?"Coolant return":"冷却液回流") &&
                Product("CoolantReturn","Z").EndsWith(" · Z"),"no wildcard coolant name");
            foreach(bool present in new[]{false,true})foreach(bool use in new[]{false,true}){
                string note=(string)Call(hover,"Routing",use,present,0f);
                Check(note.Contains(use?(english?"Pipe output":"管道输出"):(english?"Bottling":"瓶装")) &&
                    note.Contains(present?(english?"onnected":"已接管"):(english?"No pipe":"未接管")) &&
                    !note.Contains(" kg") && ((string)Call(hover,"Routing",use,present,7f)).Contains("7 kg"),"outlet switch and pending mass");
            }
        }
        Check((string)Get("MossWater","Label")==(english?"Water Content":"含水量"),"Mossy hydration label");
        foreach(float kg in new[]{0f,160f,179.5f,200f})
            Check((string)Call("MossWater","Value",kg)==kg.ToString("0.0")+" / 200 kg","Mossy hydration "+kg);
        foreach(bool baby in new[]{false,true}){
            string tip=(string)Call("MossWater","Hint",baby);
            Check(tip.Contains(english?"need clean Water":"需要喝清水") && tip.Contains("180 kg") &&
                tip.Contains("4 kg") && tip.Contains(baby?"2 kg":"20 kg"),"Mossy drinking hint "+baby);
            Check(tip.Contains("170 kg")==!baby && tip.Contains("4,250")==!baby,"adult fleece conditions "+baby);
        }
        for(int tier=1;tier<=3;tier++)for(int stat=0;stat<5;stat++){
            int initial=(int)Call("BionicRules","Initial",tier,stat);
            float factor=new[]{0f,.25f,.25f,.05f,.1f}[stat];
            string Hint(int free)=>(string)Call("BionicSkillHints","Format",tier,stat,
                initial<0?-1:initial+2,3,free,factor,.025f);
            string hint=Hint(4);
            Check(hint.Contains(english?"0–7":"0～7") && hint.Contains("Esc") && !Hint(-1).Contains("Esc"),"point range on chip rows only");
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
        Check(species.Length==17,"17 non-royal Slimes");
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
                }else Check(!hint.Any(char.IsDigit),"food hints omit numbers "+egg);
            }
        }
        Check(mutationPairs==21 && Call("SlimeMutationHints","Hint","Hatch","HatchHardEgg")==null,"slime-only mutation hints");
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
            Check(eggName.EndsWith(key=="Lightning"?(english?" Egg":"蛋"):(english?" Crystal":"晶体")),"egg label "+key);
            string hatch=(string)Call("SlimeEggGuide","Hatch",kind);
            int life=(int)kind.GetType().GetProperty("Life").GetValue(kind);
            Check(hatch.Contains("["+key+"Slime]") && hatch.Contains((life/5).ToString()+(english?" cycles":" 周期")),"incubation "+key);
            Check(((string)Call("SlimeEggGuide","Handling",kind)).Contains(key=="Pudding"?"[CaramelGel]":"[SlimeGel]"),"egg output "+key);
            if(key=="Firefly" || key=="Gamma"){
                string help=(string)kind.GetType().GetMethod("NightInfo",flags).Invoke(kind,null);
                Text(help,"night conditions "+key);
                Check(help.Contains("4,250") && help.Contains("−10"),"adult health gates "+key);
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
        var fixtures=(string[])Get("SlimeFacilityPages","Fixtures");
        var notes=(Dictionary<string,string>)Get("DewBook","Notes");
        Check(fixtures.Distinct().Count()==12 && fixtures.Contains("PuddingTradeStation"),"12 ground facilities and ruins");
        foreach(var id in fixtures) Text(notes[id],id);
        var targets=new HashSet<string>(fixtures);
        foreach(var s in species) {
            targets.Add((string)s.GetType().GetProperty("Id").GetValue(s));
            targets.Add((string)s.GetType().GetProperty("Egg").GetValue(s));
        }
        foreach(var m in (Array)Get("SlimeGuide","Materials")) targets.Add(Field(m,"Id"));
        foreach(var id in ((Dictionary<string,string>)Get("SlimeGuide","Foods")).Keys) targets.Add(id);
        foreach(var id in (string[])Get("SlimeElementGuide","Ids")) targets.Add(id);
        foreach(var alias in ((Dictionary<string,string[]>)Get("DewBook","Aliases")).Keys) targets.Add("Pudding"+alias);
        void ValidateLinks(string raw){
            foreach(System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(raw,@"\[([A-Za-z0-9_]+)\]"))
                Check(targets.Contains("Pudding"+match.Groups[1].Value),"unknown guide target "+match.Value);
        }
        foreach(var s in species) foreach(var method in new[]{"Hatch","Source","Handling"})
            ValidateLinks((string)Call("SlimeEggGuide",method,s));
        {
            string tuber=(string)Get("ValeRules","Tuber");
            Check((bool)Get("ValeRules","TuberReady") && (float)Get("ValeRules","TuberShelfCycles")==0 &&
                (int)Get("ValeRules","TuberKcal")==800,"nonperishable starter tuber");
            var starts=new[]{"Blue","Verdant","Mud","Frost","Amber","Tidal"};
            var places=english?new[]{"Sandstone","Forest","Swamp","Ice Caves","Garden","Beach"}:
                               new[]{"砂岩","森林","沼泽","冰洞","花园","海滩"};
            string starterLine=english?"A starter Slime":"开局的初始史莱姆";
            string splitText=english?"successful split":"分裂条件";
            foreach(var kind in species){
                string key=Field(kind,"Key");
                int b=Array.IndexOf(starts,key);
                string detail=(string)Call("SlimeBook","Introduction","Pudding"+key+"Slime");
                Text(detail,"creature introduction "+key);
                ValidateLinks(detail);
                string[] lines=detail.Split('\n');
                Check(lines.Count(x=>x.Contains(starterLine))==(b>=0?1:0),"starter line count "+key);
                if(b>=0)Check(lines[lines.Length-2].Contains(places[b]) &&
                    lines[lines.Length-2].Contains("[Vale]")==(b<2),"starting biome "+key);
                Check((bool)kind.GetType().GetMethod("Edible").Invoke(kind,new object[]{tuber})==(b>=0),"tuber diet "+key);
                string last=lines.Last();
                string gel=key=="Cat"?"TenderGel":key=="Pudding"?"CaramelGel":key=="BlazingSteel"?"RefinedGel":"SlimeGel";
                string core=(string)kind.GetType().GetProperty("Core").GetValue(kind);
                Check(last.Contains("["+gel+"]") && (core==null ? key=="Pudding" && !last.Contains("Core]") :
                    last.Contains("["+core.Substring("Pudding".Length)+"]")),"death product links "+key);
                Check(last.Contains(splitText)==(key!="Lightning"),"only splitting species mention crystals "+key);
                if(key=="Lightning")
                    Check(!((string)Call("SlimeEggGuide","Source",kind)).Contains(english?"split":"分裂"),"lightning egg source");
                else if(key=="Starlight" || key=="Experiment")
                    Check(last.Contains(english?"1 Crystal":"1 枚同种晶体"),"ultimate crystal count "+key);
                else Check(last.Contains(english?"1–4 Crystals":"1～4 枚同种晶体"),"regular crystal count "+key);
            }
            foreach(string royal in new[]{"Princess","Queen"}){
                string detail=(string)Call("SlimeBook","Introduction","Pudding"+royal+"Slime");
                Text(detail,"royal introduction "+royal);
                ValidateLinks(detail);
                string last=detail.Split('\n').Last();
                Check(last.Contains((royal=="Queen"?"390":"90")+(english?" kg of ":" kg ")+"[RoyalGel]") && last.Contains("[RainbowCore]") &&
                    !detail.Contains(starterLine) && !last.Contains(splitText),"royal loot without fission "+royal);
            }
            foreach(string other in new[]{"Hatch","PuddingBlueSlimeBaby","PuddingBlueSlimeCrystal"})
                Check((string)Call("SlimeBook","Introduction",other)=="","no duplicate introduction "+other);
        }
        foreach(string id in fixtures) ValidateLinks(notes[id]);
        foreach(var part in (Array)Get("RocketSpecs","Parts")) Text(notes[Field(part,"Id")],"rocket note");
        foreach(var part in (Array)Get("RocketSpecs","Parts"))
            foreach(var field in new[]{"Name","Effect"})Text(Field(part,field),"rocket "+field);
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
    static void CheckPrintingPods(Assembly mod)
    {
        var select=mod.GetType("Pudding.Slimes.DewdropPods",true).GetMethod("SelectBank",
            BindingFlags.Static|BindingFlags.NonPublic);
        var choose=(Func<string,string,string,string>)select.CreateDelegate(typeof(Func<string,string,string,string>));
        const string home="expansion1::worlds/PuddingDewdrop", moon="expansion1::worlds/PuddingTitaniumMoonlet";
        foreach(var world in new[]{home,home+"Classic",moon,"expansion1::worlds/SwampMoonlet",null})
        foreach(var id in new[]{"Headquarters","ExobaseHeadquarters","HijackedHeadquarters",null})
        foreach(var skin in new string[]{null,"","DEFAULT_FACADE","custom_skin"}){
            bool origin=world==home || world==home+"Classic";
            string expected=null;
            if(string.IsNullOrEmpty(skin)){
                if(origin && id=="Headquarters") expected="pudding_dewdrop_telepad_kanim";
                if((origin || world==moon) && id=="ExobaseHeadquarters") expected="pudding_dewdrop_minipod_kanim";
            }
            Check(choose(world,id,skin)==expected,"printing pod scope "+world+" "+id+" "+skin);
        }
        Console.WriteLine("PASS 80 printing pod world, type and saved facade combinations");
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
            mod.GetType("Pudding.Slimes.Chemistry.BasicChemicalStationConfig",true).GetMethod("RegisterPlantOils",flags).Invoke(null,null);
            Check(Count()==initial+5,"exactly five fruit and oil recipes, repeat-safe");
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
        var lemon=Recipe(table,"PuddingLemon","PuddingPeeledLemon_PuddingLemonPeel",10);
        var coconut=Recipe(table,"PuddingCoconut","PuddingCoconutMeat_PuddingCoconutShell",10);
        foreach(var r in new[]{lemon,coconut}){
            var old=((string)Member(r,"id")).Replace(table,"CraftingTable");
            Check(manager.GetMethod("GetRecipe").Invoke(db,new object[]{old})==null,"no duplicate workbench order "+old);
            Check(Member(r,"nameDisplay").ToString()=="IngredientToResult","prep recipe display");
        }
        foreach(var recipe in new[]{lemon,coconut})
            Check(Qty(recipe,"ingredients",0)==1 && Qty(recipe,"results",0)==1,"one fruit, one serving");
        Check(Qty(coconut,"results",1)==1 && Math.Abs(Qty(lemon,"results",1)-.2f)<1e-6,"shell and peel quantities");
        const string mix="PuddingBasicChemicalStation";
        var oil=Recipe(mix,"PuddingLemonPeel_Ethanol","PuddingPlantOil",20);
        var fiber=Recipe(mix,"PuddingPlantFiber_Ethanol","PuddingPlantOil",20);
        foreach(var recipe in new[]{oil,fiber})
            Check(Qty(recipe,"ingredients",0)==1 && Qty(recipe,"ingredients",1)==1 &&
                  Qty(recipe,"results",0)==2 && Member(recipe,"nameDisplay").ToString()=="IngredientToResult","oil routes");
        Check(Math.Abs(5*Qty(lemon,"results",1)-Qty(oil,"ingredients",0))<1e-6,"five peels per oil batch");
        const string gas="GourmetCookingStation",start="PuddingBerryJelly_ColdWheatSeed_SpiceNut_",end="_WormSuperFruit_Sucrose";
        var jelly=Recipe(gas,start+"PuddingBubbleberry_PuddingPeeledLemon"+end,"PuddingRainbowJelly",50);
        Check(Enumerable.Range(0,7).Select(i=>Qty(jelly,"ingredients",i)).SequenceEqual(new float[]{1,3,1,1,2,1,2}) &&
              Qty(jelly,"results",0)==1,"rainbow jelly quantities");
        foreach(string berry in new[]{"PuddingBubbleberry","PrickleFruit"}){
            string old=gas+"_I_"+start+berry+"_BeanPlantSeed"+end+"_O_PuddingRainbowJelly";
            Check(manager.GetMethod("GetRecipe").Invoke(db,new object[]{old})==null &&
                  manager.GetMethod("GetObsoleteRecipe").Invoke(db,new object[]{old})==jelly,"legacy queue "+berry);
        }
        Console.WriteLine("PASS fruit prep, peel + fiber oil, Rainbow Jelly, 2 legacy IDs and duplicate registration");
    }
    static void CheckChemistryTree(Assembly game, Assembly mod, bool english)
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
        for(int pass=0;pass<2;pass++)install.Invoke(null,new[]{tree,labels,tiers});
        const string cat="_PuddingChemistry";
        Check(nodes.Count==9 && names.Count==2 && (string)Field(names[1],"Id")==cat &&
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
            Check(i==4?children.Count==0:children.Count==1 && children[0]==nodes[i+5],"chemical successor "+i);
            var costs=(Dictionary<string,float>)Field(n,"costsByResearchTypeID");
            Check(costs["basic"]==basic[i+1] && (i<2 || costs["advanced"]==advanced[i+1]) &&
                (i!=4 || costs["nuclear"]==20) && costs.Count==(i<2?1:i<4?2:3),"native tier cost "+i);
            Check(((List<string>)Field(n,"unlockedItemIDs")).SequenceEqual(expected[i]),"unlock order "+i);
            foreach(string id in expected[i])
                Check(techs.GetMethod("TryGetTechForTechItem").Invoke(tree,new object[]{id})==n,"chemical building owner "+id);
        }
        Check(mod.GetType("Pudding.Slimes.Chemistry.AdvancedChemicalResearch")==null &&
            mod.GetType("Pudding.Slimes.Chemistry.WetUnlocks")==null,"no second chemical tech registration");
        Console.WriteLine("PASS chemistry: one title, five linked native tiers, seven building unlocks");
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
        CheckChemistryTree(game,mod,language=="en");
        CheckMetalElectrobank(game,mod);
        CheckDoorModels(game,mod);
        CheckPrintingPods(mod);
        CheckHabitat(game,mod,Path.GetDirectoryName(Path.GetFullPath(args[1])));
        CheckCoreStacks(mod);
        CheckSlimeFamilyPage(game,mod,language=="en");
        var all=mod.GetTypes();
        const BindingFlags find=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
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

        foreach(var t in all)
        foreach(var a in t.GetCustomAttributesData().Where(v=>v.AttributeType.Name=="HarmonyPatch"))
        {
            Type declaring=(Type)a.ConstructorArguments[0].Value;
            string name=(string)a.ConstructorArguments[1].Value;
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
        Check(materialIds.Count==34 && materialIds.Distinct().Count()==34 && materialIds.Contains("PuddingTenderGel") && materialIds.Contains("PuddingBiochip") && materialIds.Contains("PuddingTungstenSteel") && materialIds.Contains("PuddingLightningCore") && materialIds.Contains("PuddingMemorySteel") && materialIds.Contains("PuddingGelCeramic"),"34 distinct codex material pages");
        string BookField(object m,string field)=>(string)m.GetType().GetField(field,find).GetValue(m);
        var elementBook=mod.GetType("Pudding.Slimes.SlimeElementGuide",true);
        var nativeIds=(string[])elementBook.GetField("Ids",find).GetValue(null);
        var nativeNotes=(string[])elementBook.GetField("Notes",find).GetValue(null);
        Check(nativeIds.Distinct().Count()==14 && nativeNotes.Length==14 && !nativeIds.Intersect(materialIds).Any(),"fourteen distinct native element pages");
        foreach(var key in new[]{"FossilEgg","BioBattery","SantaHat","FluoritePowder"})
            Check(materialIds.Contains("Pudding"+key),"registered "+key);
        var facilities=((IEnumerable<string>)mod.GetType("Pudding.Slimes.SlimeFacilityPages",true).GetMethod("AllIds",find).Invoke(null,null)).ToList();
        Check(facilities.Count==22 && facilities.Distinct().Count()==22 && facilities.Contains("PuddingRocketSolidOxidizer") && !facilities.Contains("PuddingRocketSolidOxidizerCeramic"),"all buildings, locker and rockets");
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
                Check((int)reveal.Invoke(null,new object[]{cache,"PuddingSlimeMaterials"})==48,"all material links reachable");
            foreach(string entryId in materialIds.Concat(nativeIds))
                Check(!(bool)only.GetValue(cache[entryId]),"listed without search "+entryId);
            Check((bool)only.GetValue(cache["VanillaControl"]),"unrelated entries unchanged");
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
        // These source and byproduct pages are generated outside SlimeGuide.Foods.
        targets.Add((string)mod.GetType("Pudding.Slimes.LemonRules",true).GetField("Fruit",find).GetRawConstantValue());
        var prep=mod.GetType("Pudding.Slimes.FruitPrep",true);
        foreach(var field in new[]{"Peel","Shell"})targets.Add((string)prep.GetField(field,find).GetRawConstantValue());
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
        Check(foods.Count==12 && foods.ContainsKey("PuddingBubbleberry") && foods.ContainsKey("PuddingGlowcapCrown") && foods.ContainsKey("PuddingTenderCan") && !foods.Keys.Intersect(materialIds).Any(),"twelve separate food pages");
        Check(foods["PuddingRainbowJelly"].Contains("[PeeledLemon]") && !foods["PuddingRainbowJelly"].Contains("Nosh Bean") &&
            !foods["PuddingRainbowJelly"].Contains("小吃豆") && foods["PuddingPeeledLemon"].Contains("[LemonPeel]") &&
            foods["PuddingCoconutMeat"].Contains("[CoconutShell]"),"separate fruit and peel in recipes");
        Check(foods["PuddingCoconut"].Contains("1600") && foods["PuddingCoconut"].Contains("20") && foods["PuddingCoconut"].Contains("4 kg"),"whole coconut serving and storage");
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
        // Exercise both inputs in the native manager without enabling the unconfigured building.
        var dilutions=mod.GetType("Pudding.Slimes.Chemistry.BasicChemicalStationConfig",true).GetMethod("RegisterDilutions",find);
        dilutions.Invoke(null,new object[]{12f});
        dilutions.Invoke(null,new object[]{12f});
        var batches=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>()
            .Where(x=>Tags(x,"fabricators").Contains("PuddingBasicChemicalStation") &&
                Materials(x,"results").ContainsKey("PuddingDilutedGel")).ToArray();
        Check(batches.Length==2 && batches.Select(x=>Read(x,"id")).Distinct().Count()==2,
            "liquid and powder dilution orders have distinct stable IDs");
        var alcoholBatches=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>()
            .Where(x=>Tags(x,"fabricators").Contains("PuddingBasicChemicalStation") &&
                Materials(x,"results").ContainsKey("PuddingEthanolDilutedGel")).ToArray();
        Check(alcoholBatches.Length==2,"two distinct basic ethanol orders");
        foreach(var batch in alcoholBatches){
            var ins=Materials(batch,"ingredients");
            Check(ins.Count==2 && ins["Ethanol"]==(ins.ContainsKey("PuddingDirtyGel")?60:80) &&
                ins.Values.Sum()==100 && Materials(batch,"results").Single().Value==100,"basic ethanol dilution");
        }
        foreach(var batch in batches){
            var firstReagent=((Array)Read(batch,"ingredients")).GetValue(0);
            string source=Read(firstReagent,"material").ToString();
            var reagents=Materials(batch,"ingredients");
            var product=((Array)Read(batch,"results")).Cast<object>().Single();
            Check(reagents.Count==2 && (source=="PuddingDirtyGel" && reagents[source]==40 && reagents["Water"]==60 ||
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
            var station=mod.GetType("Pudding.Slimes.Chemistry.AdvancedMix",true);
            var install=station.GetMethod("Register",find);
            for(int pass=0;pass<2;pass++)install.Invoke(null,new object[]{12f,10f,30f});
            var chem=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>()
                .Where(x=>Tags(x,"fabricators").Contains(bench)).ToArray();
            Check(chem.Length==8 && chem.Select(r=>Read(r,"id")).Distinct().Count()==8,"eight distinct advanced mixes");
            var expectedTime=new[]{6f,6f,6f,6f,5f,15f,15f,15f};
            Check(chem.Select(r=>(int)Read(r,"sortOrder")).OrderBy(x=>x).SequenceEqual(Enumerable.Range(1,8)),"advanced recipe ranks");
            foreach(var r in chem){
                int rank=(int)Read(r,"sortOrder");
                var ins=Materials(r,"ingredients");
                var outs=Materials(r,"results");
                Check(Tags(r,"fabricators").Length==1 && (float)Read(r,"time")==expectedTime[rank-1],"dedicated faster recipe "+rank);
                Check(outs.Count==1 && ins.Count==2 && Math.Abs(ins.Values.Sum()-outs.Values.Sum())<.0001f,"single output and mix conservation "+rank);
                var result=((Array)Read(r,"results")).GetValue(0);
                Check((bool)Read(result,"storeElement")==(rank!=5) && Read(result,"temperatureOperation").ToString()=="AverageTemperature",
                    "native liquid storage or solid drop "+rank);
                if(rank<=4){
                    bool alcohol=rank>2,dry=rank%2==1;
                    Check(outs[alcohol?"PuddingEthanolDilutedGel":"PuddingDilutedGel"]==100 &&
                        ins[alcohol?"Ethanol":"Water"]==(dry?80:60) && ins[dry?"PuddingDirtyGelDust":"PuddingDirtyGel"]==(dry?20:40),
                        "solvent then dry or wet feed "+rank);
                    Check(batches.Concat(alcoholBatches).Any(x=>(int)Read(x,"sortOrder")==rank &&
                        Materials(x,"ingredients").All(kv=>ins.TryGetValue(kv.Key,out float qty) && qty==kv.Value)),
                        "basic and advanced order match "+rank);
                }else if(rank==5)Check(ins["PuddingSlimeGel"]==1 && ins["Sand"]==4 && outs["PuddingFlocculant"]==5,"normal flocculant");
                else Check(ins["PuddingCorePowder"+(rank-5)]==1 && ins["Water"]==9 &&
                    outs["PuddingCoreSolution"+(rank-5)]==10,"solution grade "+rank);
            }
            Check(batches.All(r=>(float)Read(r,"time")==12 && Tags(r,"fabricators").Length==1),"basic orders unchanged");
            var inlets=mod.GetType("Pudding.Slimes.Chemistry.AdvancedInlets",true);
            var ports=(Array)inlets.GetField("Ports",find).GetValue(null);
            Check(ports.Length==3 && ports.Cast<object>().Select(p=>Read(p,"x")+","+Read(p,"y"))
                .SequenceEqual(new[]{"-1,2","-1,1","2,2"}),"advanced inlets");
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
        var br=mod.GetType("Pudding.Slimes.BionicParts",true).GetMethod("Recipes",find);
        br.Invoke(null,null);br.Invoke(null,null);
        var machines=((System.Collections.IEnumerable)Read(registry,"preProcessRecipes")).Cast<object>().ToArray();
        var welding=machines.Where(x=>Tags(x,"fabricators").Contains("PuddingSlimeWorkbench")).ToArray();
        Check(welding.Length==2 && welding.Any(x=>Materials(x,"results").ContainsKey("PuddingBioBattery")),"welding menu: battery and biochip only");
        var weld=welding.Single(x=>Materials(x,"results").ContainsKey("PuddingBiochip"));
        var weldStock=Materials(weld,"ingredients");
        Check(weldStock.Count==4 && weldStock["PuddingNitrogen"]==1 && weldStock["PuddingTitanium"]==.75f &&
            weldStock["PuddingTungstenSteel"]==.25f && weldStock["PuddingSlimeGel"]==.5f &&
            Materials(weld,"results").Single().Value==1 && (float)Read(weld,"time")==15,"one biochip per weld");
        var frames=machines.Where(x=>Tags(x,"fabricators").Contains("PuddingSlimeAssembler")).ToArray();
        Check(frames.Length==3,"three chassis");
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
        Check(charge.Count==3 && charge["IronOre"]==50 && charge["Wolframite"]==50 && charge["PuddingMetalAdhesive"]==10,"tungsten steel charge");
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
        Console.WriteLine("PASS Slime Gel: "+slimeGelHash+", IOreConfig, thermal fields, storage, art and legacy selection");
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
                phase.SetValue(solid,Enum.Parse(phase.PropertyType,"Solid"));
                liquids.Add(solid);
            }
            addValeLiquids.Invoke(null,new object[]{liquids});
            addValeLiquids.Invoke(null,new object[]{liquids});
            object OnlySeaEntry(string id)=>liquids.Cast<object>().Single(row=>(string)entryClass.GetProperty("elementId").GetValue(row)==id);
            var frozenSea=OnlySeaEntry("PuddingSulfurSeaIce");
            var sludge=OnlySeaEntry("PuddingIndustrialSludge");
            Check(phase.GetValue(frozenSea).ToString()=="Solid" && phase.GetValue(sludge).ToString()=="Solid" &&
                (string)entryClass.GetProperty("highTempTransitionTarget").GetValue(frozenSea)=="PuddingSulfurSeawater" &&
                Math.Abs(Convert.ToDouble(entryClass.GetProperty("highTemp").GetValue(frozenSea))-258.15)<.001 &&
                entryClass.GetProperty("highTempTransitionTarget").GetValue(sludge)==null,"sea solids and thawing after repeated registration");
            var identity=mod.GetType("Pudding.Slimes.Chemistry.EssenceRecipe",true);
            var unique=new HashSet<int>();
            for(int tier=1;tier<=3;tier++)
            {
                var id="PuddingSlimeEssence"+tier;
                var entry=liquids.Cast<object>().Single(r=>(string)entryClass.GetProperty("elementId").GetValue(r)==id);
                Check(phase.GetValue(entry).ToString()=="Liquid" && entryClass.GetProperty("composition").GetValue(entry)==null,
                    id+" liquid, no fixed composition");
                Check(((string[])entryClass.GetProperty("tags").GetValue(entry)).Length==0 &&
                    entryClass.GetProperty("highTempTransitionTarget").GetValue(entry)==null,id+" isolated from water");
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
        Check(entrySet.Count==12,"six vent phases, idempotent");
        var phaseData=new[]{
            (id:"PuddingSolidNitrogen",  heat:1.04f, conductivity:.2f,   initial:5f),
            (id:"PuddingLiquidNitrogen", heat:1.04f, conductivity:.14f,  initial:18f),
            (id:"PuddingNitrogen",       heat:1.04f, conductivity:.253f, initial:295.15f),
            (id:"PuddingTitanium",       heat:.52f,  conductivity:160f,  initial:295.15f),
            (id:"PuddingMoltenTitanium", heat:.52f,  conductivity:22f,   initial:2400f),
            (id:"PuddingTitaniumGas",    heat:.52f,  conductivity:1f,    initial:4300f)
        };
        for(int i=6;i<12;i++){
            var expectedPhase=phaseData[i-6];
            float PhaseValue(string key)=>(float)entryClass.GetProperty(key).GetValue(entrySet[i]);
            Check((string)entryClass.GetProperty("elementId").GetValue(entrySet[i])==expectedPhase.id,"phase "+expectedPhase.id);
            Check(PhaseValue("specificHeatCapacity")==expectedPhase.heat,"heat "+expectedPhase.id);
            Check(PhaseValue("thermalConductivity")==expectedPhase.conductivity,"conductivity "+expectedPhase.id);
            Check(PhaseValue("defaultTemperature")==expectedPhase.initial,"spawn temperature "+expectedPhase.id);
            if(i%3==1){
                float freezeAt=i==7?9f:1941.15f,boilAt=i==7?31f:3560.15f;
                Check(PhaseValue("lowTemp")==freezeAt && PhaseValue("highTemp")==boilAt,"liquid range "+expectedPhase.id);
                Check((float)entryClass.GetProperty("highTemp").GetValue(entrySet[i-1])==freezeAt,"melting "+expectedPhase.id);
                Check((float)entryClass.GetProperty("lowTemp").GetValue(entrySet[i+1])==boilAt,"condensation "+expectedPhase.id);
            }
            if(i%3>0) Check((string)entryClass.GetProperty("lowTempTransitionTarget").GetValue(entrySet[i])==(string)entryClass.GetProperty("elementId").GetValue(entrySet[i-1]),"condensation");
            if(i%3<2) Check((string)entryClass.GetProperty("highTempTransitionTarget").GetValue(entrySet[i])==(string)entryClass.GetProperty("elementId").GetValue(entrySet[i+1]),"vaporization");
        }
        var freightFits=mod.GetType("Pudding.Slimes.BionicCargo",true).GetMethod("Fits",find);
        foreach(float mass in new[]{0f,1f,99.99f,100f,100.01f,500f})
            Check((bool)freightFits.Invoke(null,new object[]{mass,100f})==(mass>0 && mass<=100),"batch capacity");
        var actionRules=mod.GetType("Pudding.Slimes.BionicActions",true);
        var allowedClip=actionRules.GetMethod("Allowed",find);
        var stepAction=actionRules.GetMethod("Step",find);
        for(int t=1;t<=3;t++){
            foreach(var clipName in new[]{"fall_loop","land","jump_gap","fertilize_loop","harvest_loop","walk_loop","jump_up","jump_down","pickup","carry_loop","putdown","dig_loop","build_loop","climb_up","climb_down","plant_loop","operate_loop"}){
                int min=clipName=="build_loop"?2:clipName.StartsWith("climb_") || clipName=="fertilize_loop" || clipName=="harvest_loop" || clipName=="plant_loop" || clipName=="operate_loop"?3:1;
                Check((bool)allowedClip.Invoke(null,new object[]{t,clipName})==(t>=min),"work clip tier");
            }
            // BionicCharge.TransportTick plays these directly. ArtTests checks the clips per tier.
            foreach(var restraintClip in new[]{"capture_wait","capture","trussed","escape"})
                Check(!(bool)allowedClip.Invoke(null,new object[]{t,restraintClip}),"capture is not a work action "+restraintClip);
            for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++) foreach(bool cargo in new[]{true,false}){
                string key=(string)stepAction.Invoke(null,new object[]{t,x,y,cargo});
                bool legal=(t==3 && x==0 && Math.Abs(y)==2) || (Math.Abs(x)==2 && y==0) || Math.Abs(x)<=1 && Math.Abs(y)<=1 && (x!=0 || (t==3 && y!=0));
                Check(legal==(key!=null),"step eligibility");
                if(legal) Check((bool)allowedClip.Invoke(null,new object[]{t,key}),"step clip");
            }
        }
        var brules=mod.GetType("Pudding.Slimes.BionicRules",true);
        var initialStats=brules.GetMethod("Initial",find);
        int[,] expectedStats={{2,2,-1,-1,-1},{3,3,2,-1,-1},{4,4,3,2,2}};
        for(int r=0;r<3;r++) for(int c=0;c<5;c++)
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
        for(int tierIndex=1;tierIndex<=3;tierIndex++){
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
            Check((bool)fit.Invoke(null,new object[]{used,grade})==(grade>=1 && grade<=3 && used+grade<=20),"Bionic capacity");
        var limitOrder=brules.GetMethod("LimitOrder",find);
        for(int used=0;used<=21;used++)for(int tier=1;tier<=3;tier++)
            foreach(int n in new[]{-1,0,1,2,3,10,20,99}){
                int expected=Math.Max(0,Math.Min(n,(20-used)/tier));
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
            var printer=mod.GetType("Pudding.Slimes.SlimeEggPackages",true);
            var package=game.GetType("CarePackageInfo",true);
            var pool=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(package));
            for(int pass=0;pass<2;pass++)printer.GetMethod("Postfix",find).Invoke(null,new object[]{pool});
            var starters=new[]{"Blue","Verdant","Mud","Frost","Amber","Tidal"};
            var regions=new[]{"subworlds/sandstone/SandstoneStart","subworlds/forest/ForestStart","expansion1::subworlds/swamp/SwampStart","dlc2::subworlds/icecaves/IceCavesStart","dlc4::subworlds/garden/GardenStart","dlc5::subworlds/beach/BeachStart"};
            Check(pool.Count==6,"six distinct basic egg offers after reconfiguration");
            foreach(var key in starters){
                var pkg=pool.Cast<object>().Single(x=>(string)package.GetField("id").GetValue(x)=="Pudding"+key+"SlimeCrystal");
                Check((float)package.GetField("quantity").GetValue(pkg)==3f && package.GetField("requirement").GetValue(pkg)!=null,"three eggs with live requirement "+key);
            }
            foreach(var slime in (Array)speciesType.GetField("All").GetValue(null)){
                string key=(string)speciesType.GetField("Key").GetValue(slime);
                foreach(int day in new[]{9,10,24,25,80})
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
            Check(Math.Abs(calories-(oil?100000f:500000f))<.1f,"calories per 60kg "+liquid);
            Check(Math.Abs(mass-(oil?300f:60f))<.001f,"kg per 500kcal "+liquid);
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
        foreach(string f in new[]{"ultimateStarted","starEnergy","daylight","summon","eaten","resin","budgetDay","ventElapsed","restTimer","resting","solarPause"})
            Check(life.GetField(f,find).GetCustomAttributesData().Any(a=>a.AttributeType.Name=="Serialize"),"save ultimate: "+f);
        foreach(string pair in new[]{"Starfall.material","Starfall.kg","Starfall.delivered","RainbowExposure.seconds",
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
        Console.WriteLine("PASS: "+checks+" API checks, "+hooks+" patch targets, "+samples+" real Diet.Info conversions");
    }
}
