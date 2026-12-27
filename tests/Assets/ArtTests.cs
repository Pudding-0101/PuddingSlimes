using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using Pudding.Slimes;

static class ArtTests
{
    static int count,frames,actions,blueprints,placeFrames;
    static string asset;
    static void Check(bool ok,string name)
    { if(!ok) {Console.Error.WriteLine(asset+" "+name);throw new InvalidDataException(asset+" "+name);} }
    static string ReadName(BinaryReader b)
    {
        int n=b.ReadInt32();
        Check(n>=0 && n<512,"name length");
        return Encoding.UTF8.GetString(b.ReadBytes(n));
    }
    static Dictionary<uint,string> Names(BinaryReader b)
    {
        var lookup=new Dictionary<uint,string>();
        int n=b.ReadInt32();
        while(n-->0) lookup.Add(b.ReadUInt32(),ReadName(b));
        Check(b.BaseStream.Position==b.BaseStream.Length,"trailing data");
        return lookup;
    }
    static void Validate(string path,string id,string kind)
    {
        asset=id;
        if(kind=="adult" || kind=="baby" || kind=="queen" || kind=="princess")
        {
            using(var portrait=new BinaryReader(File.OpenRead(Path.Combine(path,"..","..","portraits",id+".png"))))
            {
                Check(portrait.ReadUInt32()==0x474e5089u,"portrait PNG");
                portrait.BaseStream.Position=16;
                Check(portrait.ReadUInt32()==0xd6000000u && portrait.ReadUInt32()==0xd6000000u,"214px portrait");
            }
        }
        string dir=Path.Combine(path,id);
        string prefix=Path.Combine(dir,id);
        var png=Directory.GetFiles(dir,"*.png");
        Check(png.Length==1 && Directory.GetFiles(dir).Length==3,"file count");
        using(var image=new BinaryReader(File.OpenRead(png[0])))
            Check(image.ReadUInt32()==0x474e5089u,"PNG");
        var namesForTest=new HashSet<string>();
        var symbols=new HashSet<uint>();
        Dictionary<uint,string> names;
        bool liquidEater=(kind=="adult" || kind=="baby") && (id.Contains("resin") || id.Contains("mossy"));
        using(var b=new BinaryReader(File.OpenRead(prefix+"_build.bytes")))
        {
            Check(b.ReadUInt32()==0x444c4942u && b.ReadInt32()==10,"BILD");
            int layers=b.ReadInt32(),keys=b.ReadInt32();
            Check(ReadName(b)==id,"build name");
            for(int i=0;i<layers;i++)
            {
                symbols.Add(b.ReadUInt32()); b.BaseStream.Position+=12;
                int n=b.ReadInt32();keys-=n;
                for(int j=0;j<n;j++){
                    b.BaseStream.Position+=8;
                    Check(b.ReadInt32()==0,"atlas index");
                    b.BaseStream.Position+=32;
                }
            }
            names=Names(b);
            namesForTest.UnionWith(names.Values);
            Check(keys==0 && symbols.Count==layers && symbols.All(names.ContainsKey),"symbol table");
            if(id=="pudding_cat_slime")
                foreach(string layer in new[]{"cat_sleep_bubble","cat_cheek","cat_hat"})
                    Check(names.Values.Contains(layer),"missing "+layer);
            if(id=="pudding_mossy_slime")
                foreach(string layer in new[]{"tuft","scale_0","scale_1","scale_2","scale_3","scale_4"})
                    Check(symbols.Any(hash=>names[hash]==layer),"missing "+layer);
            if(kind=="adult") Check(names.Values.Contains("snapto_egg"),"egg attachment");
            if(id.StartsWith("pudding_starlight_slime") && kind!="crystal")
                foreach(string part in new[]{"shades","star_ray","stellar_light","stellar_orbit"})
                    Check(names.Values.Contains(part),"starlight layer "+part);
            if(kind=="crystal") Check(names.Values.Contains("egg01"),"egg symbol");
        }
        // BuildingLoader requests place for both the build cursor and the
        // construction site. Never silently fall back to the finished art.
        bool building=kind=="valeBuilding" || kind=="station" || kind=="pod" || kind=="phone" || kind=="rocket" ||
            kind=="habitat" || kind=="nosecone" || id=="pudding_big_button";
        if(building){
            Check(symbols.Count(h=>names[h]=="place")==1,"missing construction line art");
            blueprints++;
        }
        var clips=new Dictionary<string,float>(StringComparer.OrdinalIgnoreCase);
        using(var b=new BinaryReader(File.OpenRead(prefix+"_anim.bytes")))
        {
            Check(b.ReadUInt32()==0x4d494e41u && b.ReadInt32()==5,"ANIM");
            int elements=b.ReadInt32(),total=b.ReadInt32(),n=b.ReadInt32(),peak=0;
            actions+=n;frames+=total;
            for(int i=0;i<n;i++)
            {
                string label=ReadName(b);
                b.ReadUInt32();float fps=b.ReadSingle();int len=b.ReadInt32();
                Check(fps>0 && len>0,"length "+label);
                if(kind=="pod"){
                    Check(fps==30,"printing pod rate "+label);
                    if(label=="meter") Check(len==28,"charge levels");
                    if(label=="upgrade") Check(len==(id.EndsWith("minipod")?225:226),"skill interaction");
                    if(label=="activate_pre" || label=="activate_loop" || label=="activate_pst")
                        Check(len==(label=="activate_pre"?74:label=="activate_loop"?149:88),"mini pod activation "+label);
                    if(label.StartsWith("working_") || label.StartsWith("bionic_working_"))
                        Check(len==(label.EndsWith("_pre")?30:label.EndsWith("_loop")?60:15),"printing timing "+label);
                }
                bool paired=(kind=="queen" || (kind=="adult" && !id.Contains("starlight"))) &&
                    (label=="hug_pre" || label=="hug_loop" || label=="hug_pst" ||
                     label=="hug_dupe_pre" || label=="hug_dupe_loop" || label=="hug_dupe_pst");
                if(paired) Check(fps==30 && len==(label.EndsWith("_loop")?58:37),"hug timing "+label);
                if(kind=="rocket" && label=="meter") Check(len==(id.EndsWith("solid_oxidizer")?29:61),"rocket fill levels");
                if((kind=="adult" || kind=="queen" || kind=="princess") &&
                    (label=="walk_loop" || label=="floor_floor_1_0_loop"))
                    Check(fps==30 && len==HopTiming.Frames,"adult hop timing "+label);
                if(kind=="station" && (label=="idle" || label=="working_loop"))
                    Check(fps==24 && len==(id=="pudding_royal_lab" && label=="working_loop"?72:48),"station timing "+label);
                if(kind=="archive" && label.StartsWith("working_"))
                    Check(fps==30 && len==(label=="working_pre"?146:label=="working_loop"?15:266),"archive interaction "+label);
                if(kind=="archiveReveal" && label=="event")
                    Check(fps==30 && len==60,"archive unlock illustration loop");
                clips.Add(label,len/fps);
                total-=len;
                bool directIntake=liquidEater && (label=="inhale_pre" || label=="inhale_loop" || label=="inhale_pst");
                for(int j=0;j<len;j++)
                {
                    if(id=="pudding_prep_table"){
                        float x=b.ReadSingle(),y=b.ReadSingle(),w=b.ReadSingle(),h=b.ReadSingle();
                        Check(x==0 && (label=="ui"? y==0 && w==200 && Math.Abs(h*3-400)<.01f :
                              y==-200 && w==600 && h==400),"3x2 kitchen frame "+label);
                    }else b.BaseStream.Position+=16;
                    int size=b.ReadInt32();peak=Math.Max(size,peak);elements-=size;
                    if(kind=="archive" || kind=="archiveReveal") Check(size>0,"empty archive frame "+label);
                    if(building && label=="place"){
                        Check(size==1,"one blueprint layer per placement frame");
                        placeFrames++;
                    }
                    int eyes=0,mouths=0,air=0;
                    for(int k=0;k<size;k++)
                    {
                        uint symbol=b.ReadUInt32();
                        Check(symbols.Contains(symbol),"unknown symbol");
                        if(building){
                            Check((names[symbol]=="place")== (label=="place"),"blueprint isolation "+label);
                            if(label=="place"){
                                Check(b.ReadInt32()==0,"blueprint symbol index");
                                b.BaseStream.Position+=8;
                                for(int c=0;c<4;c++)Check(b.ReadSingle()==1f,"preserve native placement tint");
                                b.BaseStream.Position+=28;
                                continue;
                            }
                        }
                        if(directIntake)
                        {
                            string layer=names[symbol];
                            Check(layer!="sweat" && layer!="bubble","unexpected intake particles "+label);
                            if(layer=="eye") eyes++;
                            if(layer=="mouth") mouths++;
                            if(layer=="voice_fx") air++;
                        }
                        b.BaseStream.Position+=56;
                    }
                    if(directIntake)
                    {
                        Check(eyes==2 && mouths==1,"intake face "+label);
                        Check(air<=2 && (label!="inhale_loop" || air>0),"intake airflow "+label);
                    }
                }
            }
            Check(total==0 && elements==0 && b.ReadInt32()>=peak,"frame totals");
            Names(b);
        }
        var required=building?"ui place ":"ui ";
        if(kind=="archive") required+="on off notify working_pre working_loop working_pst place ";
        if(kind=="archiveReveal") required+="event ";
        if(id=="pudding_coconut_tree")
            required+="place idle_empty grow grow_pst idle_full harvest wilt1 wilt2 wilt3 recover1 recover2 recover3 waning ";
        if(id=="pudding_prep_table")required+="idle off peel_loop crack_loop peel_pst crack_pst juice_lemon_loop juice_lemon_pst juice_berry_loop juice_berry_pst juice_wheat_loop juice_wheat_pst juice_coconut_loop juice_coconut_pst ";
        if(id=="pudding_tavern")required+="idle off working_pre working_loop working_pst toast_1 toast_2 toast_3 toast_4 toast_5 toast_6 toast_7 ";
        if(id=="pudding_trade_station")required+="idle off working_pre working_loop working_pst ";
        if(kind=="pod"){
            required+="idle meter upgrade working_pre working_loop working_pst bionic_working_pre bionic_working_loop bionic_working_pst";
            if(id.EndsWith("minipod")) required+=" activate_pre activate_loop activate_pst";
            foreach(var layer in new[]{"meter_target","meter_frame","meter_fill","meter_OL"})
                Check(symbols.Any(h=>names[h]==layer),"printing pod meter "+layer);
        }
        if(kind=="tin"){
            required+="inactive shake erupt";
            Check(namesForTest.Contains("geotracker_target"),"volcano study marker");
        }
        if(kind=="dewdrop"){
            required+="idle_loop";
            Check(namesForTest.Contains("ui") && namesForTest.Contains("planet"),"Dewdrop UI and world");
        }
        if(kind=="titaniumMoon"){
            required+="idle_loop";
            foreach(var layer in new[]{"ui","titanium_crust","nitrogen","glow"})
                Check(namesForTest.Contains(layer),"titanium asteroid "+layer);
        }
        if(kind=="field"){ Check(namesForTest.Contains("ui") && namesForTest.Contains(id),"field menu and starmap symbols"); required+=id+" idle object "; }
        if(id=="pudding_big_button")Check(clips["working_loop"]==2,"button timing");
        if(id=="pudding_lightning_slime")Check(clips["button_loop"]==2,"button contact timing");
        if(id=="pudding_lightning_slime" || id=="pudding_lightning_slime_baby")required+="power_sleep_loop ";
        if(id=="pudding_cat_slime") required+="sleep_pre sleep_loop sleep_pst sleep dormant idle_sleep dormant_pre dormant_pst wake ";
        if(kind=="queen" || (kind=="adult" && !id.Contains("starlight")))
            required+="hug_pre hug_loop hug_pst hug_dupe_pre hug_dupe_loop hug_dupe_pst ";
        if(kind=="adult" || kind=="baby" || kind=="princess" || kind=="queen")
        {
            required+="drink_pre drink_loop drink_pst drink_cramped_pre drink_cramped_loop drink_cramped_pst ";
            required+="yum_pre yum_loop yum_pst ";
            if(kind!="baby") required+="cc_working_pre cc_working cc_working_pst ";
            if(kind=="princess") required+="emote_happy call_pre call_loop excited_pre hug_pre hug_pst ";
        }
        if(kind=="adult" || kind=="queen" || kind=="princess") required+="floor_floor_1_0_loop ";
        if(kind=="phone"){
            required+="off place on_pre on on_loop_pre on_loop on_pst on_pre_loop_receiving on_receiving on_loop_nobody";
            Check(namesForTest.Contains("receiver") && namesForTest.Contains("ui"),"ranch phone symbols");
        }
        if(kind=="station"){
            if(id=="pudding_slime_assembler") required+="working_cancel ";
            required+="idle working_pre working_loop working_pst off place";
            Check(namesForTest.Contains("ui"),"menu symbol");
            if(id=="pudding_dish") Check(namesForTest.Contains("snapto_egg"),"egg attachment");
        }
        if(kind=="family"){
            required+="embrace embrace_near";
            foreach(string clip in new[]{"embrace","embrace_near"}) Check(Math.Abs(clips[clip]-4.8)<.001,"duet time");
            foreach(string symbol in new[]{"mum_body","kid_body","mum_mantle","family_heart","family_spark"})
                Check(namesForTest.Contains(symbol),"missing "+symbol);
            Check(!namesForTest.Contains("velvet"),"no extra cape");
        }
        if(kind=="adult" || kind=="princess" || kind=="queen"){
            required+="queue_pre queue_loop queue_pst excited_loop grooming_pre grooming_loop grooming_pst ";
            required+="react_happy cc_working_pre cc_working cc_working_pst drink_pre drink_loop drink_pst drink_cramped_pre drink_cramped_loop drink_cramped_pst ";
        }
        if(kind=="princess" || kind=="queen") required+="reunion phone_loop idle_loop walk_loop eat_pre eat_loop eat_pst poop fall trussed hit death sleep_loop look_around";
        if(kind=="adult" && id.Contains("blazingsteel"))
        {
            Check(Math.Abs(clips["smelt_inhale"]-1)<.001,"adult inhale duration");
            Check(Math.Abs(clips["smelt_full"]-10)<.001,"smelt duration");
        }
        if(kind=="baby" && id.Contains("blazingsteel"))
            Check(!clips.ContainsKey("smelt_inhale"),"juvenile should not get adult intake");
        if(liquidEater)
            Check(Math.Abs(clips["inhale_pre"]-24f/30)<.001 && Math.Abs(clips["inhale_loop"]-23f/30)<.001 &&
                Math.Abs(clips["inhale_pst"]-64f/30)<.001,"liquid meal timing");
        if((kind=="adult" || kind=="baby") && (id.Contains("firefly") || id.Contains("gamma")))
            required+="sleep_pre sleep_loop sleep_pst ";
        if(kind=="vapor") Check(Math.Abs(clips["release"]-.7)<.001 && namesForTest.Contains("vapor_4"),"one shot escape vapor");
        if(kind=="face") Check(namesForTest.Contains("hungry_eye") && namesForTest.Contains("hungry_mouth"),"hungry expression");
        if(id=="pudding_item_bottledcluster") required+="display_pre display_loop ";
        if(kind=="item") required+="object";
        if(id=="pudding_item_slime_figurine" || id=="pudding_item_crystal_goblet" ||
            id=="pudding_item_royal_jewel" || id=="pudding_item_reserve_case") required+=" idle_curio entombed_curio";
        if(kind=="mineral"){
            Check(namesForTest.Contains("ui") && namesForTest.Contains(id),"mineral symbols");
            required+="idle1 idle2 idle3 object idle";
        }
        if(kind=="bionic"){
            required+="object idle idle_loop idle_peek idle_bounce queue_loop off on blink charging_loop charge_pre charge_pst sleep_pre sleep_loop wake_up sleep_from_charge charge_from_sleep";
            Check(clips["blink"]==.25f && clips["sleep_pre"]==1.5f,"bionic blink and fade durations");
            int tier=id[id.Length-1]-'0';
            var ticks=new Dictionary<string,int>{{"capture_wait",30},{"capture",25},{"trussed",36},{"escape",12},{"fertilize_loop",30},{"idle_loop",50+5*tier},{"idle_peek",60},{"idle_bounce",45},{"queue_loop",125},{"walk_loop",10},{"jump_gap",16},{"fall_loop",12},{"land",6},{"harvest_loop",30},{"jump_up",10},{"jump_down",10},{"pickup",20},
                {"carry_loop",10},{"putdown",20},{"dig_loop",15},{"build_loop",25},{"climb_up",10},
                {"climb_down",10},{"plant_loop",40},{"operate_loop",30}};
            foreach(var pair in ticks){
                int min=pair.Key=="build_loop"?2:pair.Key=="climb_up" || pair.Key=="climb_down" || pair.Key=="fertilize_loop" || pair.Key=="harvest_loop" || pair.Key=="plant_loop" || pair.Key=="operate_loop"?3:1;
                Check(clips.ContainsKey(pair.Key)==(tier>=min),"tier mismatch "+pair.Key);
                if(tier>=min) Check(Math.Abs(clips[pair.Key]-pair.Value/25f)<.001f,"duration "+pair.Key);
            }
            Check(namesForTest.Contains("unit") && namesForTest.Contains("ui"),"bionic symbols");
        }
        if(kind=="habitat")
        {
            required+="grounded idle place damaged unlock opening open closing close lock enter_pre enter_loop enter_pst exit_pre exit_loop exit_pst pre_ready_to_launch ready_to_launch pst_ready_to_launch launch_pre launch";
            foreach(string direction in new[]{"enter","exit"})
                Check(Math.Abs(clips[direction+"_pre"]-.8)<.001 && Math.Abs(clips[direction+"_loop"]-1.7)<.001 &&
                    Math.Abs(clips[direction+"_pst"]-.5)<.001,"native door timing");
        }
        if(kind=="nosecone")
        {
            required+="grounded idle place damaged pre_ready_to_launch ready_to_launch pst_ready_to_launch launch_pre launch launch_loop launch_pst";
            Check(namesForTest.Contains("hull") && namesForTest.Contains("ui"),"nosecone shell and menu art");
        }
        if(kind=="rocket")
        {
            foreach(var symbol in new[]{"meter_target","meter_frame","meter_fill","meter_OL"})
                Check(namesForTest.Contains(symbol),"rocket gauge "+symbol);
            required+="grounded idle place meter pre_ready_to_launch ready_to_launch pst_ready_to_launch launch_pre launch";
            if(id.EndsWith("orbital")) required+=" loading1 loading2 loading3_repeat loading4 loading5 loading6_full deployed deploying loaded";
            if(id.EndsWith("drill")) required+=" loaded deploying drilling";
            if(id.EndsWith("stardust")) required+=" launch_loop launch_pst";
        }
        if(kind=="crystal") required+="idle hatching_pre";
        if(kind=="adult" || kind=="baby"){
            required+="idle_loop walk_loop eat_pre eat_loop eat_pst poop fall trussed hit death";
            Check(Math.Abs(clips["death"]-2)<.001,"collapse duration");
        }
        if(kind=="adult"){
            required+=" jump lay_egg_pre lay_egg_pst growup_pst hug_pre hug_loop hug_pst gift split_loop split_pst";
            Check(Math.Abs(clips["split_pst"]-3)<.001,"split duration");
        }
        if(kind=="baby") required+=" hatching_pst growup_pre";
        if(id.StartsWith("pudding_lightning_slime") && kind!="crystal")Check(clips["grumpy_loop"]==3,"grumpy loop");
        if(id.StartsWith("pudding_starlight_slime") && kind!="crystal"){
            required+=" solar_pre solar_loop solar_pst astral_pre astral_loop astral_pst";
            if(kind=="adult"){
                required+=" astral_call astral_release starlight_full";
                Check(Math.Abs(clips["starlight_full"]-11.2)<.001,"starlight duration");
            }
        }
        if(id.StartsWith("pudding_experiment_slime") && kind!="crystal")
            required+=" eat_pre suction_loop eat_pst sleep_pre sleep_loop sleep_pst poop";
        foreach(string clip in required.Trim().Split(' ')) Check(clips.ContainsKey(clip),"missing "+clip);
        count++;
    }
    static void Main(string[] args)
    {
        string dir=args[0];
        Validate(dir,"pudding_lightning_grumpy","item");
        Validate(dir,"pudding_titanium_nitrogen_vent","vent");
        Validate(dir,"pudding_tin_volcano","tin");
        foreach(string key in new[]{"biochip","bio_battery","fossil_egg","lightning_core","fluoritepowder","santahat","bottledcluster","slime_figurine","crystal_goblet","royal_jewel","reserve_case"})
            Validate(dir,"pudding_item_"+key,"item");
        foreach(string key in new[]{"gel","glow","molten","titanium","mixed"})
            Validate(dir,"pudding_"+key+"_ore_field","field");
        foreach(string key in new[]{"glowcap","glowcap_seed","big_button","fossil_locker"})
            Validate(dir,"pudding_"+key,"extra");
        foreach(var id in Species.All.Select(s=>s.Anim))
        {
            Validate(dir,id,"adult"); Validate(dir,id+"_baby","baby"); Validate(dir,id+"_crystal","crystal");
        }
        Validate(dir,"pudding_princess_slime","princess");
        Validate(dir,"pudding_queen_slime","queen");
        Validate(dir,"pudding_family_hug","family");
        for(int tier=1;tier<=3;tier++) Validate(dir,"pudding_bionic_slime_"+tier,"bionic");
        Validate(dir,"pudding_hungry_face","face");
        Validate(dir,"pudding_pod_vapor","vapor");
        Validate(dir,"pudding_nitrogen","item");
        Validate(dir,"pudding_titanium_moon","titaniumMoon");
        Validate(dir,"pudding_dewdrop_moonlet","dewdrop");
        Validate(dir,"pudding_dewdrop_classic","dewdrop");
        Validate(dir,"pudding_dewdrop_shard","dewdrop");
        Validate(dir,"pudding_frost_ridge","dewdrop");
        Validate(dir,"pudding_remnant_archive","archive");
        Validate(dir,"pudding_archive_reveal","archiveReveal");
        foreach(var metal in new[]{"TinOre","TitaniumOre","Tin","Titanium"}){
            Validate(dir,"pudding_"+metal.ToLowerInvariant(),"mineral");
            using(var f=new BinaryReader(File.OpenRead(Path.Combine(dir,"..","..","Pudding"+metal+".png")))){
                Check(f.ReadUInt32()==0x474e5089u,"mineral PNG");
                f.BaseStream.Position=16;
                Check(f.ReadUInt32()==0x40000u && f.ReadUInt32()==0x40000u,"1024px mineral terrain");
            }
        }
        foreach(string key in new[]{"core","jelly","berry","gummy","rainbow","custard","caramel","amberberries","caramelcoconutcup","lemoncoconutdew","fruitpunch","caramelgel","stardust","royalalloy","memorysteel","tungstensteel","metaladhesive","slimegel","royalgel","gelceramic","refinedgel","poorgel"})
            Validate(dir,"pudding_item_"+key,"item");
        Check(RoyalGift.All.Select(g=>g.art).Distinct().Count()==13,"13 independent core animations");
        Validate(dir,"pudding_item_tendergel","item");
        foreach(var rock in new[]{"frostrock","fluorite","gelstone"})
            Validate(dir,"pudding_"+rock,"mineral");
        Validate(dir,"pudding_item_tendercan","item");
        Validate(dir,"pudding_item_glowcapcrown","item");
        foreach(var gift in RoyalGift.All) Validate(dir,gift.art,"item");
        foreach(string key in new[]{"bionic_charger","bionic_station","slime_workbench","slime_assembler","royal_lab","dish","advanced_dish","nursery"})
            Validate(dir,"pudding_"+key,"station");
        foreach(string key in new[]{"solid","liquid","gas","orbital","drill","stardust","solid_oxidizer","battery"})
            Validate(dir,"pudding_rocket_"+key,"rocket");
        Validate(dir,"pudding_rocket_habitat","habitat");
        Validate(dir,"pudding_rocket_nosecone","nosecone");
        Validate(dir,"pudding_interstellar_phone","phone");
        Validate(dir,"pudding_dewdrop_telepad","pod");
        Validate(dir,"pudding_dewdrop_minipod","pod");
        var icons=Path.Combine(dir,"..","..","icons");
        foreach(string name in new[]{"PuddingSlimeFacilitiesIcon","PuddingChemistryIcon"})
        using(var file=new BinaryReader(File.OpenRead(Path.Combine(icons,name+".png"))))
        {
            Check(file.ReadUInt32()==0x474e5089u,"category PNG "+name);
            file.BaseStream.Position=16;
            Check(file.ReadUInt32()==0x00010000u && file.ReadUInt32()==0x00010000u,"256px category icon "+name);
        }
        foreach(string name in new[]{"GoalBottledCluster","RoyalKnowledge","RoyalMetallurgy","RoyalBiology","RoyalSpace","RoyalResearch","RoyalLab","Dish","AdvancedDish","Nursery","InterstellarPhone"})
        using(var file=new BinaryReader(File.OpenRead(Path.Combine(icons,"Pudding"+name+".png"))))
        {
            Check(file.ReadUInt32()==0x474e5089u,"PNG "+name);
            file.BaseStream.Position=16;
            Check(file.ReadUInt32()==0x90010000u && file.ReadUInt32()==0x90010000u,"icon size "+name);
        }
        var valeBuildings=new HashSet<string>{"pudding_prep_table","pudding_advanced_chemical_station","pudding_basic_chemical_station","pudding_settling_tank","pudding_distiller","pudding_crystal_bed","pudding_royal_crystal_bed","pudding_extractor","pudding_fractionator_base","pudding_fractionator_tier","pudding_fractionator_cap","pudding_gelstone_statue"};
        var banks=File.ReadAllLines(args[1]);
        valeBuildings.Add("pudding_trade_station");valeBuildings.UnionWith(new[]{"pudding_wine_cask","pudding_wine_keg","pudding_tavern"});
        Check(banks.Distinct().Count()==117 && banks.Length==117 && valeBuildings.All(banks.Contains) && banks.Contains("pudding_trade_station") &&
            new[]{"pudding_prep_table","pudding_item_coconutjuice","pudding_item_wort","pudding_coconut","pudding_coconut_tree","pudding_peeled_lemon","pudding_lemon_peel","pudding_coconut_meat","pudding_coconut_shell"}.All(banks.Contains),"Vale bank manifest");
        foreach (var bank in banks)
            Validate(dir,bank,valeBuildings.Contains(bank)?"valeBuilding":"valeArt");
        Check(Directory.GetDirectories(dir).Length==count,"unexpected folders");
        Check(blueprints==22+valeBuildings.Count,"building and rocket blueprint coverage");
        Console.WriteLine("PASS: "+blueprints+" building blueprints, "+placeFrames+" isolated placement frames");
        Console.WriteLine("PASS: "+count+" KAnim sets, "+actions+" clips, "+frames+" frames");
    }
}
