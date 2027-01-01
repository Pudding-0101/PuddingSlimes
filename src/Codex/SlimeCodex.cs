using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HarmonyLib;
using UnityEngine;

namespace Pudding.Slimes
{
    // Some diagram buttons pass the localized label instead of the codex key.
    // Resolve only our own registered pages, never override an existing native target.
    [HarmonyPatch(typeof(CodexScreen),nameof(CodexScreen.ChangeArticle))]
    internal static class SlimeArticleTarget
    {
        internal static string NamedId(string label)
        {
            if(label==SlimeGelMaterial.HashId.ToString() || string.Equals(label,Goods.Gel,StringComparison.OrdinalIgnoreCase))
                return Goods.Gel;
            if(label==NeutronAlloy.HashId.ToString() || string.Equals(label,NeutronAlloy.Id,StringComparison.OrdinalIgnoreCase))
                return NeutronAlloy.Id;
            foreach(var s in Species.Creatures)
                if(string.Equals(label,s.Name,StringComparison.OrdinalIgnoreCase))return s.Id;
            foreach(var m in SlimeGuide.Materials)
                if(string.Equals(label,m.Name,StringComparison.OrdinalIgnoreCase) ||
                    ((m.Id==FossilLockerConfig.Battery || m.Id==Chemistry.PulseOrder.FullCell) &&
                     string.Equals(label,m.Name.Replace("-",""),StringComparison.OrdinalIgnoreCase)))return m.Id;
            return null;
        }
        static void Prefix(ref string id)
        {
            var cache=CodexCache.entries;
            if(cache==null || string.IsNullOrEmpty(id) || cache.ContainsKey(id))return;
            if(string.Equals(id,SlimeBuildMenu.Chemistry,StringComparison.OrdinalIgnoreCase) &&
               cache.ContainsKey(SlimeFacilityPages.ChemistryGroup)){
                id=SlimeFacilityPages.ChemistryGroup;
                return;
            }
            string label=STRINGS.UI.StripLinkFormatting(id).Trim();
            if(label.StartsWith("Pudding",StringComparison.OrdinalIgnoreCase)){
                string direct=CodexCache.FormatLinkID(label);
                if(cache.TryGetValue(direct,out var original) && original!=null && !original.disabled){id=direct;return;}
            }
            if(SlimeElementLinks.Resolve(label,out var resolved)){id=resolved;return;}
            if(ValeChemBook.Resolve(label,out var chemistry)){id=chemistry;return;}
            string target=NamedId(label);
            if(target!=null){
                string key=CodexCache.FormatLinkID(target);
                if(cache.TryGetValue(key,out var match) && match!=null && !match.disabled){id=key;return;}
                var sub=CodexCache.FindSubEntry(key);
                if(sub!=null && !sub.disabled){id=sub.id;return;}
            }
            // Production diagrams sometimes send a station's translated name.
            foreach(string facility in SlimeFacilityPages.AllIds()){
                string key=CodexCache.FormatLinkID(facility);
                if(!cache.TryGetValue(key,out var article) || article==null || article.disabled || string.IsNullOrEmpty(article.name))continue;
                if(string.Equals(STRINGS.UI.StripLinkFormatting(article.name).Trim(),label,StringComparison.OrdinalIgnoreCase)){
                    id=key;
                    return;
                }
            }
            // Element pages use the runtime SimHash, not the prefab name.
            foreach(string element in SlimeElementGuide.Ids){
                string key=SlimeElementGuide.Page(element);
                if(!cache.TryGetValue(key,out var page) || page==null || page.disabled || string.IsNullOrEmpty(page.name))continue;
                if(!string.Equals(STRINGS.UI.StripLinkFormatting(page.name),label,StringComparison.OrdinalIgnoreCase))continue;
                id=key;
                return;
            }
            // Some recipe callbacks send only the localized label (seeds,
            // crystals and stations outside the dedicated facility group).
            string candidate=null;
            foreach(var pair in cache){
                var entry=pair.Value;
                if(entry==null || entry.disabled)continue;
                bool Matches(string key,string name)=>key?.StartsWith("Pudding",StringComparison.OrdinalIgnoreCase)==true &&
                    !string.IsNullOrEmpty(name) && string.Equals(STRINGS.UI.StripLinkFormatting(name).Trim(),label,StringComparison.OrdinalIgnoreCase);
                if(Matches(pair.Key,entry.name)){
                    if(candidate!=null && candidate!=pair.Key)return;
                    candidate=pair.Key;
                }
                if(entry.subEntries==null)continue;
                foreach(var sub in entry.subEntries){
                    if(sub==null || sub.disabled || !Matches(sub.id,sub.name))continue;
                    if(candidate!=null && candidate!=sub.id)return;
                    candidate=sub.id;
                }
            }
            if(candidate!=null)id=candidate;
        }
    }

    // The navigator marks third-level entries search-only during CategorizeEntries.
    // Restore our own groups before its first blank search, keeping vanilla parents intact.
    [HarmonyPatch(typeof(CodexScreen),"CategorizeEntries")]
    internal static class SlimeNavigator
    {
        internal static int Reveal(Dictionary<string,CodexEntry> cache,string id)
        {
            if(!cache.TryGetValue(CodexCache.FormatLinkID(id),out var root) || !(root is CategoryEntry group))return 0;
            root.searchOnly=false;
            int count=0;
            foreach(var entry in group.entriesInCategory){
                if(entry==null || string.IsNullOrEmpty(entry.id) ||
                    !cache.TryGetValue(entry.id,out var registered) || registered!=entry)continue;
                entry.searchOnly=false;
                count++;
            }
            return count;
        }
        static void Postfix()
        {
            var cache=CodexCache.entries;
            int materials=Reveal(cache,SlimeBook.Category);
            int facilities=Reveal(cache,"PuddingSlimeFacilities");
            Reveal(cache,SlimeFacilityPages.ChemistryGroup);
            int eggs=Reveal(cache,"PuddingSlimeEggs");
            Debug.Log($"[PuddingSlimes] Codex navigation materials={materials} facilities={facilities} eggs={eggs}");
        }
    }

    internal static class SlimeBook
    {
        internal static readonly string Category=CodexCache.FormatLinkID("PuddingSlimeMaterials");
        private static readonly Regex Tokens=new Regex(@"\[([A-Za-z0-9_]+)\]");
        internal static string Link(string id)
        {
            bool native=id==FoamMatter.Foam || Array.IndexOf(SlimeElementGuide.Ids,id)>=0 || FruitKitchen.JuiceIngredient(id);
            string pageId=native?SlimeElementGuide.Page(id):CodexCache.FormatLinkID(id);
            if(CodexCache.entries!=null){
                string name=CodexCache.entries.TryGetValue(pageId,out var loaded)?loaded.name:CodexCache.FindSubEntry(pageId)?.name;
                if(!string.IsNullOrEmpty(name))return STRINGS.UI.FormatAsLink(STRINGS.UI.StripLinkFormatting(name),pageId);
            }
            if(native){
                var element=ElementLoader.FindElementByHash((SimHashes)Hash.SDBMLower(id));
                if(element!=null)return STRINGS.UI.FormatAsLink(STRINGS.UI.StripLinkFormatting(element.name),pageId);
            }
            var obj=Assets.TryGetPrefab(id);
            if(obj==null)
            {
                foreach(var m in SlimeGuide.Materials) if(m.Id==id) return m.Name;
                var kind=Species.Lookup(id);
                if(kind!=null) return kind.Name;
                return SlimeText.Pick("相关物品","Related Items");
            }
            return STRINGS.UI.FormatAsLink(STRINGS.UI.StripLinkFormatting(obj.GetProperName()),pageId);
        }
        internal static string Expand(string text) => Tokens.Replace(text,m=>DewBook.Token(m.Groups[1].Value));
        internal static ContentContainer Section(string title,string text) =>
            new ContentContainer(new List<ICodexWidget>{
                new CodexSpacer(),new CodexText(title,CodexTextStyle.Subtitle),new CodexText(Expand(text))
            },ContentContainer.ContentLayout.Vertical);

        internal static string LightningCharge => SlimeText.Fmt("夜间从电线吸电，每只最高 {0} 瓦，每秒最多补充 {1} 千卡。",
                                                      "At night, each Slime draws up to {0} W from a live wire, restoring up to {1} kcal/s.",VoltRules.Watts,VoltRules.KcalPerSecond);

        // The prefab still uses its detailed electrical status text outside the Codex.
        internal static string Special(Species s)
        {
            if(s.Bubble)return SlimeText.Pick("泡泡史莱姆吃塑料，吐出等质量的泡沫凝胶。成体基础代谢每周期消耗 20 kg 塑料，幼体 2 kg。","Bubble Slimes turn Plastic into an equal mass of Foam Gel. Base consumption is 20 kg per cycle for adults and 2 kg for hatchlings.");
            if(s.Lightning) return LightningCharge+SlimeText.Pick("\n不吃普通食物。\n清晨储能低于 85% 时会气鼓鼓，当天拒绝发电，仍可饮奶、拥抱。","\nIt ignores ordinary food.\nBelow 85% charge at dawn, it sulks and refuses to generate power for the day, but can still drink milk and hug.");
            return CritterIntro(s);
        }

        private static string CritterIntro(Species s)
        {
            switch(s.Key)
            {
                case "Bubble": return SlimeText.Pick("脚下那朵小云是它自己吹的。长大后，它会躲进一颗更大的泡泡里，飘到另一座平台。","It blew that little cloud itself. When grown, it can ride inside a larger bubble to another ledge.");
                case "Resin": return SlimeText.Pick("脂晶史莱姆的口味很古怪，它的胃更是生物压塑机。","The Resin Slime has peculiar tastes. Its stomach is a living plastic press.");
                case "Blue": return SlimeText.Pick("蓝史莱姆是最常见的史莱姆，常在[Vale]的水潭边出没，饿了就吃些米虱和毛刺浆果。","Blue Slimes are the most common of all Slimes. They frequent the pools of [Vale], snacking on Meal Lice and Bristle Berries.");
                case "Verdant": return SlimeText.Pick("翠绿史莱姆喜欢湿润的环境。一株长满米虱的[Mealwood]就能让它饱餐一顿。","Verdant Slimes like damp places. A [Mealwood] laden with Meal Lice makes a fine feast.");
                case "Mud": return SlimeText.Pick("淤泥史莱姆爱吃沼浆果冻。虽然生活在沼泽，它倒是最爱干净。","Mud Slimes love Bog Jelly. For swamp dwellers, they’re remarkably fussy about keeping clean.");
                case "Frost": return SlimeText.Pick("霜晶史莱姆喜欢一个人冷静，他和狐鹿是好朋友。","The Frost Slime likes to chill out on his own. He’s good friends with the Flox.");
                case "Amber": return SlimeText.Pick("孕育自远古的琥珀结晶，伟大的传承。","Born of ancient amber, heir to a magnificent legacy.");
                case "Tidal": return SlimeText.Pick("潮汐史莱姆从小就偏爱咸味，连泡澡也要用盐水。","Tidal Slimes are born with a taste for salt. Even their bathwater has to be salty.");
                case "Mossy": return SlimeText.Pick("毛发旺盛的家伙，只要吃饱喝足，绒苔史莱姆背上就会长出一层纤维。","What a shaggy little thing! Give a Mossy Slime plenty to eat and drink and a coat of fiber will sprout on its back.");
                case "Smooth": return SlimeText.Pick("它有着金属一样的光泽，闪闪发光。","Its glossy coat gleams like polished metal.");
                case "Firefly": return SlimeText.Pick("虽然长着翅膀，却因为太胖飞不起来。\n夜晚，它会成为幽暗洞穴的小小太阳。","It has wings, but it’s too plump to fly.\nAt night, it becomes a tiny sun in the dark caverns.");
                case "ChargedPop": return SlimeText.Pick("由引雷针放电使苦力怕史莱姆转化而来。只吃最喜爱的 TNT，排出等质量的沙子。幼体长大后仍是闪电苦力怕史莱姆，产出的晶体孵出普通苦力怕史莱姆。","A Lightning Rod turns a Creeper Slime into a Lightning Creeper Slime. It eats only its favorite food, TNT, and excretes an equal mass of Sand. Its hatchlings stay charged as they grow. Its crystals hatch ordinary Creeper Slimes.");
                case "Pop": return SlimeText.Pick("由苦力怕史莱姆晶体孵出。吃封装火药或 TNT，最爱 TNT。进食后排出等质量的沙子。\n引雷针收到放电信号时，附近的个体会转化为闪电苦力怕史莱姆。","Hatches from a Creeper Slime Crystal. Eats Packaged Gunpowder or TNT and excretes an equal mass of Sand. Its favorite food is TNT.\nA Lightning Rod discharge turns it into a Lightning Creeper Slime.");
                case "BlazingSteel": return SlimeText.Pick("他的体内滚烫无比，简直像一个微缩高炉！\n有人说他吞下了一整个太阳。","He’s as hot inside as a miniature blast furnace!\nSome say he swallowed an entire sun.");
                case "Gamma": return SlimeText.Pick("伽马史莱姆很喜欢那些有放射性的东西，不过它总是很懒，偶尔给自己放假。","Gamma Slimes love all things radioactive. They’re also rather lazy and occasionally give themselves the day off.");
                case "Pudding": return SlimeText.Pick("谁能拒绝一只软糯可口的小布丁呢？","Who could resist such a soft, scrumptious little pudding?");
                case "Experiment": return SlimeText.Pick("实验体史莱姆什么都想尝一口，胃口大得惊人，像极了某个家伙。\n好在它脾气不错，没什么攻击性。","The Experiment Slime will try a bite of anything. That enormous appetite reminds me of someone…\nFortunately, it’s good-natured and rarely aggressive.");
                case "Starlight": return SlimeText.Pick("神秘的星辉使者，似乎有着改变物理法则的力量。","A mysterious messenger of the stars. It seems to have the power to bend the laws of physics.");
                case "Cat": return SlimeText.Pick("喵呜~把鱼片交出来！\n喵呜，看在生鱼片的份上，这顶帽子送你了喵……","Meow~ Hand over the fish fillets!\nMrrp… Since you brought sashimi, you can have my hat. Meow…");
                case "Lightning": return SlimeText.Pick("被尘封的家伙……\n好眼熟的外形……\n或许来自另一个时空……","Hidden away for ages…\nThat shape looks so familiar…\nPerhaps it came from another time and place…");
                default: return "";
            }
        }

        // Vanilla critters get this row from supplementary Codex data.
        // Keep it inside the subentry so discovery masks and index links follow it.
        internal static void AddCreatureHeading(string name,bool primary,List<ContentContainer> rows)
        {
            if(rows.Count>0 && rows[0].content!=null && rows[0].content.Exists(w=>w is CodexText t && t.style==CodexTextStyle.Title)) return;
            string subtitle=primary ? SlimeText.Pick("可驯化的小动物","Tameable Critter") :
                SlimeText.Pick("小动物变种","Critter Morph");
            rows.Insert(0,new ContentContainer(new List<ICodexWidget>{
                new CodexText(name,CodexTextStyle.Title),
                new CodexText(subtitle,CodexTextStyle.Subtitle),
                new CodexDividerLine()
            },ContentContainer.ContentLayout.Vertical));
        }

        // CodexCache appends the index after the family content, then each variant's page.
        internal static void AddFamilyIntroduction(string name,List<ContentContainer> rows)
        {
            rows.Insert(0,new ContentContainer(new List<ICodexWidget>{
                new CodexText(name,CodexTextStyle.Title),
                new CodexText(SlimeText.Pick("小动物物种","Critter Species"),CodexTextStyle.Subtitle),
                new CodexDividerLine()
            },ContentContainer.ContentLayout.Vertical));
            rows.Insert(1,new ContentContainer(new List<ICodexWidget>{
                new CodexText(SlimeText.Pick("来自外星的可爱生物，蹦蹦跳跳的，虽然看起来很憨厚，却发展出了先进的文明。\n它们能轻易浮在水面上，却完全不会游泳。\n它们总是把家里弄得黏糊糊的！\n喂食它们偏爱的食物，或为它们营造舒适的环境，都能进一步提升幸福度。\n幸福度足够高时，部分驯服的成年史莱姆会变得雀跃，主动拥抱路过的复制人，留下一份神秘礼物。","These adorable aliens bounce everywhere they go. They may look a little goofy, but they’ve built an advanced civilization.\nThey float effortlessly on water, yet they can’t swim at all.\nAnd they always leave the place sticky!\nFavorite foods and comfortable surroundings can make them even happier.\nSome happy, tame adults become Overjoyed, hug a passing Duplicant and leave a mystery gift."))
            },ContentContainer.ContentLayout.Vertical));
        }

        private static string StarterLine(Species s)
        {
            // Match StartFauna.Pair and both starter species in Dewdrop's Slime Vale.
            switch(s.Key)
            {
                case "Blue": return SlimeText.Pick("砂岩或[Vale]开局的初始史莱姆。","A starter Slime in the Sandstone biome and [Vale].");
                case "Verdant": return SlimeText.Pick("森林或[Vale]开局的初始史莱姆。","A starter Slime in the Forest biome and [Vale].");
                case "Mud": return SlimeText.Pick("沼泽开局的初始史莱姆。","A starter Slime in the Swamp biome.");
                case "Frost": return SlimeText.Pick("冰洞开局的初始史莱姆。","A starter Slime in the Ice Caves biome.");
                case "Amber": return SlimeText.Pick("花园开局的初始史莱姆。","A starter Slime in the Garden biome.");
                case "Tidal": return SlimeText.Pick("海滩开局的初始史莱姆。","A starter Slime in the Beach biome.");
                default: return "";
            }
        }

        internal static string Introduction(string id)
        {
            if(id==PrincessConfig.ID) return SlimeText.Pick("娇生惯养的公主殿下，听说从未有人俘获她的芳心。\n她从未出过远门，她很想她的妈妈。","Her Royal Highness has been spoiled since birth. Rumor has it no one has ever won her heart.\nShe’s never been this far from home before. She misses her mom.");
            if(id==QueenConfig.ID) return SlimeText.Pick("胃口挑剔的尊贵女王。为了女儿，甘愿抛弃一整个国家。","Her Majesty is a notoriously picky eater. For her daughter, she’d give up an entire kingdom.");
            var s=Species.Lookup(id);
            if(s==null || s.Id!=id)return "";
            return CritterIntro(s)+(s.Basic?"\n"+StarterLine(s):"");
        }

        private static string Token(string id)=>"["+id.Substring("Pudding".Length)+"]";

        // Generate the same masses as FinishDeath and the royal death handler.
        // The Core is independent of the number of Crystals and is listed only once.
        internal static string DeathProducts(string id)
        {
            if(id==QueenConfig.ID || id==PrincessConfig.ID)
            {
                var royal=Rules.RoyalDrops(id==QueenConfig.ID);
                return SlimeText.Fmt("{0} kg [RoyalGel]\n1 枚[RainbowCore]（{1} kg）",
                    "{0} kg of [RoyalGel]\n1 [RainbowCore] ({1} kg)",royal.Gel,royal.Core);
            }
            var s=Species.Lookup(id);
            if(s==null || s.Id!=id)return "";
            var young=Rules.Drops(true,s.IsPudding,false,Rules.Phase.Growing,0);
            var adult=s.Remains(false,false,Rules.Phase.Growing,0);
            string gel=Token(Goods.DeathGel(s));
            string text=SlimeText.Fmt("幼体　{0} kg {1}","Hatchling    {0} kg of {1}",young.Gel,gel);
            text+="\n"+(s.SplitsAtOldAge
                ?SlimeText.Fmt("成体未分裂　{0} kg {1}","Adult without a split    {0} kg of {1}",adult.Gel,gel)
                :SlimeText.Fmt("成体　{0} kg {1}","Adult    {0} kg of {1}",adult.Gel,gel));
            if(adult.Core>0)
                text+="\n"+SlimeText.Fmt("成体另掉落 1 枚{0}（{1} kg）。","Adults always drop 1 additional {0} ({1} kg).",Token(s.Core),adult.Core);
            return text;
        }

        internal static string SplitProducts(Species s)
        {
            if(s==null || !s.SplitsAtOldAge)return "";
            var lines=new List<string>();
            int last=s.Ultimate?1:4;
            for(int count=1;count<=last;count++)
            {
                var drops=s.Remains(false,true,Rules.Phase.Splitting,count);
                string gel=Token(Goods.DeathGel(s));
                float kg=drops.Eggs*Rules.EggMass;
                if(s.Bubble){
                    lines.Add(SlimeText.Fmt("{0} 枚泡泡史莱姆蛋（{1} kg）＋ {2} kg {3}","{0} x Bubble Slime Egg ({1} kg) + {2} kg of {3}",count,kg,drops.Gel,gel));
                    continue;
                }
                if(s.Lightning){
                    lines.Add(SlimeText.Fmt("{0} 枚闪电史莱姆蛋（{1} kg）＋ {2} kg {3}",
                        "{0} x Lightning Slime Egg ({1} kg) + {2} kg of {3}",
                        count,kg,drops.Gel,gel));
                    continue;
                }
                lines.Add(count==1
                    ?SlimeText.Fmt("1 枚晶体（{0} kg）＋ {1} kg {2}","1 Crystal ({0} kg) + {1} kg of {2}",kg,drops.Gel,gel)
                    :SlimeText.Fmt("{0} 枚晶体（{1} kg）＋ {2} kg {3}","{0} Crystals ({1} kg) + {2} kg of {3}",drops.Eggs,kg,drops.Gel,gel));
            }
            return string.Join("\n",lines);
        }

        private static void AddProducts(string id,Species s,List<ContentContainer> rows)
        {
            // Follow the native creature page: short introduction, then labeled groups.
            rows.Add(Section(STRINGS.CODEX.HEADERS.CRITTERDROPS,DeathProducts(id)));
            if(s==null || !s.SplitsAtOldAge)return;
            var heading=SlimeText.Pick("寿终分裂","End-of-Life Splitting");
            var note=s.Bubble?SlimeText.Pick("野生个体成功分裂留下 1 枚蛋，驯养个体按成年快乐时长留下 2～4 枚。","Wild adults leave 1 egg. Tame adults leave 2–4 according to time spent happy."):s.Lightning
                ?SlimeText.Pick("野生个体成功分裂会留下 1 枚闪电史莱姆蛋。驯养个体在进入最后 1 周期时必须快乐，寿终前储能须超过 90%。成年快乐率不足 50%、达到 50%、达到 90% 时分别留下 2、3、4 枚蛋。\n捆绑、封闭或痛苦时无法开始分裂。分裂开始后停止充放电，提前死亡不留蛋。成体另留 1 枚闪电核心（10 kg）。",
                    "A successful wild split leaves 1 Lightning Slime Egg. Tame adults must be happy when the last cycle begins and exceed 90% charge before death. They leave 2 eggs below 50% adult happiness time, 3 at 50% and 4 at 90%.\nTrussed, confined or miserable Slimes cannot start splitting. Splitting stops electrical work. Early death leaves no eggs. Adults also leave 1 Lightning Core (10 kg).")
                :s.Ultimate
                ?SlimeText.Pick("成功分裂时留下 1 枚同种晶体。","A successful split leaves 1 Crystal of the same species.")
                :SlimeText.Pick("野生个体留下 1 枚同种晶体。驯养个体根据成年后的快乐时长留下 2～4 枚。","Wild adults leave 1 Crystal of their species. Tame adults leave 2–4, depending on time spent happy as adults.");
            var egg=Assets.TryGetPrefab(s.Egg);
            var group=new List<ICodexWidget>{new CodexSpacer(),new CodexText(heading,CodexTextStyle.Subtitle),new CodexText(note)};
            if(egg!=null)
                group.Add(new CodexIndentedLabelWithIcon(STRINGS.UI.FormatAsLink(SlimeEggGuide.Name(s),CodexCache.FormatLinkID(s.Egg)),
                    CodexTextStyle.Body,Def.GetUISprite(egg)));
            group.Add(new CodexText(Expand(SplitProducts(s))));
            rows.Add(new ContentContainer(group,ContentContainer.ContentLayout.Vertical));
        }


        internal static void Creature(string id,List<ContentContainer> rows)
        {
            string detail=Introduction(id);
            if(string.IsNullOrEmpty(detail)) return;
            // The native generator keeps the portrait and diet charts in separate rows.
            var description=rows.Find(row=>row.content.Count==1 && row.content[0] is CodexText);
            if(description!=null && description.content[0] is CodexText body)
                body.text=Expand(detail);
            else rows.Add(new ContentContainer(new List<ICodexWidget>{
                new CodexText(Expand(detail))
            },ContentContainer.ContentLayout.Vertical));
            var s=Species.Lookup(id);
            if(s!=null && s.Lightning)
            {
                rows.Add(Section(SlimeText.Pick("夜间充电","Nighttime Charging"),Special(s)));
                rows.Add(Section(SlimeText.Pick("活动优先级","Activity Priorities"),SlimeText.Pick(
                    "• 白天依次优先照料、产蛋、直饮器、小动物公寓和雀跃拥抱。\n• 空闲时才会给引雷针充能或踩按钮，最后才是闲逛。\n• 夜间优先吸电。充满或找不到可用电线时，才安排其他日常活动。",
                    "• During the day, grooming comes first, then laying eggs, drinking milk, visiting a Critter Condo and seeking hugs.\n• Charging a rod or pressing a button takes precedence only over idling.\n• At night, charging comes first. Other activities resume when full or when no live wire is reachable.")));
                rows.Add(Section(SlimeText.Pick("踩踏与充能","Static Charge"),SlimeText.Pick(
                    "• 每次成功踩下[BigButton]积攒 1 次电荷，跨周期保留。\n• 攒满 100 次后会气鼓鼓，停止踩踏。照料和夜间充电照常。\n• 白天前往最近能到达且未满的[LightningRod]。充能 2 秒后，踩踏计数归零，无需等待引雷针放电。夜间储能不受影响。",
                    "• Each successful press of a [BigButton] adds one static charge. It carries over between cycles.\n• After 100 presses the Slime sulks and stops pressing. It can still be groomed and recharge at night.\n• By day it seeks the nearest reachable [LightningRod] with room. The 2 s transfer resets its counter without draining food energy. It can leave before the rod fires.")));
            }
            if(s?.Bubble==true){
                rows.Add(Section(SlimeText.Pick("变异来源","Mutation Source"),SlimeEggGuide.BubbleHint));
                rows.Add(Section(SlimeText.Pick("饲养与产物","Ranching and products"),Special(s)+SlimeText.Pick("\n• 幼体只在地面弹跳，满 5 周期长大。成体寿命 100 周期，舒适温度 10～45 °C。","\n• Hatchlings hop on the ground until age 5. Lifespan is 100 cycles. Comfortable at 10–45 °C.")));
                rows.Add(Section(SlimeText.Pick("泡泡浴","Bubble Bath"),SlimeText.Pick("• 成体和幼体都会主动寻找浓缩营养液。单格达到满格质量的 35%（423.5 kg）即可在液面或液中泡澡，不消耗液体。\n• 泡澡使幸福度 +2，离开后持续 1 周期。再次接触只刷新时间，效果不叠加。\n• 成体泡沫低于 28 点时，即使泡泡浴效果仍在，也会在落地后主动找池子补满泡沫。找不到合适的池子时，仍可通过进食或休息恢复。幼体不会飞。","• Adults and hatchlings seek Concentrated Nutrient Solution. They can bathe in or on a tile at least 35% full (423.5 kg) without consuming any liquid.\n• Bathing grants +2 Happiness for 1 cycle after leaving. Contact refreshes the duration without stacking.\n• Below 28 Foam, grounded adults seek a bath for an instant refill even while the bonus is active. Without a suitable pool they can still eat or rest to recover. Hatchlings cannot fly.")));
                rows.Add(Section(SlimeText.Pick("泡沫云垫","Foam cloud"),SlimeText.Pick("• 成体可在气体或真空中飞行。选中成体，点击「指定飞行」，选择同一世界内的平台或液面，可飞到步行无法到达的地方。幼体不会飞。\n• 单次飞行水平最多 24 格，最高升至起点上方 5 格，落点最多低于起点 5 格。不能穿墙或潜入液体。\n• 查看「泡沫储量」了解余量。起飞至少需要 28 点，且须足够飞完全程。\n• 泡沫上限 100。每吃 1 kg 塑料恢复 5 点，休息时每秒恢复 0.2 点。起飞消耗 5 点，飞行每秒消耗 1 点，预留 20 点降落。\n• 偶尔在原地吹泡玩耍，不消耗泡沫，也不能抵挡伤害。","• Adults fly in gas or vacuum. Select an adult, choose Fly To and pick a platform or liquid surface in the same world, even beyond walking range. Hatchlings cannot fly.\n• A flight covers up to 24 horizontal tiles and stays within 5 tiles above or below takeoff. Walls and liquids block flight.\n• Check Foam Reserve before flying. Takeoff requires at least 28 Foam and enough for the entire trip.\n• Foam caps at 100. Restore 5 per kg of Plastic or 0.2 per second at rest. Takeoff costs 5, flight costs 1 per second, and 20 are reserved for landing.\n• Play bubbles cost nothing and provide no protection.")));
            }
            if(s?.Key=="Resin"){
                rows.Add(Section(SlimeText.Pick("液体用量","Liquid Intake"),Species.ResinDietHint()));
                rows.Add(Section(SlimeText.Pick("水润与变异","Hydration and Mutation"),SlimeEggGuide.ResinBath+"\n"+SlimeEggGuide.BubbleHint));
            }
            if(s!=null && !s.Ultimate)
                rows.Add(Section(SlimeText.Pick("代谢与繁殖","Metabolism and Breeding"),SlimeText.Fmt(
                    "成体每周期基础消耗 {0:N0} 千卡，上限 {1:N0} 千卡。幼体每周期基础消耗 {2:N0} 千卡，上限 {3:N0} 千卡。\n每次产蛋消耗 {4:N0} 千卡。驯养个体进入最后 1 周期时需快乐，且剩余热量超过上限的 90% 才能开始寿终分裂。",
                    "Adults use {0:N0} kcal per cycle and store {1:N0} kcal. Hatchlings use {2:N0} kcal per cycle and store {3:N0} kcal.\nEach egg costs {4:N0} kcal. Tame adults must be happy at the start of the last cycle and above 90% energy to begin splitting.",
                    s.DailyKcal(false),s.Capacity,s.DailyKcal(true),s.CapacityFor(true),s.EggCost)));
            if(s?.Creeper==true || s?.Key=="Lightning")
                rows.Add(Section(SlimeText.Pick("爆炸免疫","Blast Immunity"),BlastGuide.Immunity));
            if(s?.Creeper==true)
            {
                string diet=s==Species.ChargedPop
                    ? SlimeText.Pick("• 只吃[TNT]，不再吃封装火药。","• Eats only [TNT]. It no longer accepts Packaged Gunpowder.")
                    : SlimeText.Pick("• 吃封装火药或[TNT]。带电后只吃 TNT。","• Eats Packaged Gunpowder or [TNT]. Once charged, it eats only TNT.");
                rows.Add(Section(SlimeText.Pick("食谱与偏好","Diet and Preference"),diet+SlimeText.Pick(
                    "\n• 每千克提供 50 千卡，产出 1 kg 沙子。正常代谢下，成体每周期吃 10 kg，幼体吃 1 kg。\n• 最爱 TNT。消耗完这部分热量前，幸福度 +2。再次进食 TNT 只延长效果。",
                    "\n• Each kilogram supplies 50 kcal and yields 1 kg of Sand. At normal metabolism, adults eat 10 kg per cycle and young eat 1 kg.\n• TNT is a favorite. It grants +2 Happiness until its calories are spent. More TNT extends the effect.")));
                rows.Add(Section(SlimeText.Pick("永久带电","Permanent Charge"),SlimeText.Pick(
                    "• 先让[LightningSlime]给[LightningRod]充能。等它进入半径 4 格内，再把自动化信号由红变绿。放电无伤害，无法穿墙。\n• 幼体长大后仍然带电，繁殖和分裂产生的晶体不会带电。",
                    "• Let a [LightningSlime] charge the [LightningRod]. Switch from red to green when this critter is within 4 tiles. Walls block the harmless discharge.\n• Charged hatchlings stay charged as adults. The crystals they produce or leave behind are uncharged.")));
                rows.Add(Section(SlimeText.Pick("喜悦爆炸","Joyful Bursts"),SlimeText.Pick(
                    "• 成体幸福度为正时定时爆炸。幸福度为 5、10、12 时，间隔分别为 204、132、120 秒。超过 12 按 12 计，降至 0 或以下暂停计时。\n• 逃生等紧急行动优先。准备爆炸时会中断照料、进食和休息。\n• 提前 8 秒寻找可达的爆震发电机或皇家爆震发电机。优先覆盖最多台完好的发电机，台数相同时优先选择可收能总量更高的位置，再按路程就近选择。到点仍在路上时，抵达后引爆。\n• 没有可达的发电机时，在附近随机选点，到点在当前位置引爆。\n• 普通形态释放 100 kJ 爆震能，对周围 1 格内的生物造成 5 点伤害。\n• 带电形态释放 300 kJ 爆震能，对周围 2 格内的生物造成 10 点伤害。\n• 喜悦爆炸不会伤及自身，也不会破坏地形。",
                    "• Adults burst every 204, 132 or 120 s at 5, 10 or 12 Happiness respectively. Happiness above 12 counts as 12. The timer pauses at zero or below.\n• Emergencies such as fleeing take priority. Burst preparation interrupts grooming, feeding and rest.\n• With 8 s left, the Slime seeks a reachable standard or Royal Blast Generator. It covers as many intact generators as possible, breaking ties by total energy they can store, then by shortest path. If still traveling when ready, it bursts on arrival.\n• If none is reachable, it picks a random nearby spot and bursts wherever it is when the timer runs out.\n• An ordinary burst releases 100 kJ and deals 5 damage to creatures within 1 tile.\n• A charged burst releases 300 kJ and deals 10 damage to creatures within 2 tiles.\n• The Slime and surrounding terrain are unharmed.")));
                rows.Add(Section(SlimeText.Pick("暴躁","Agitation"),SlimeText.Pick(
                    "• 成体的幸福度连续低于 −9 超过 30 秒就会自爆。\n• 及时将幸福度恢复到 −9 或以上即可重置计时。\n• 普通型对半径 3 格内的复制人和小动物造成 10 点伤害，带电型对半径 5 格内的目标造成 50 点伤害。",
                    "• An adult self-destructs if its Happiness stays below −9 for more than 30 s.\n• Raising Happiness to −9 or higher resets the timer.\n• An ordinary blast deals 10 damage to Duplicants and critters within 3 tiles. A charged blast deals 50 damage within 5 tiles.")+"\n• "+BlastGuide.Destruction+"\n• "+BlastGuide.AlloyProtection));
            }
            AddProducts(id,s,rows);
            if(s!=null && !s.SplitsAtOldAge && Assets.TryGetPrefab(s.Egg)!=null)
                rows.Add(Section(SlimeText.Pick("孵化指南","Hatching Guide"),
                    STRINGS.UI.FormatAsLink(SlimeEggGuide.Name(s),CodexCache.FormatLinkID(s.Egg))));
        }
    }

    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator_Creatures),"GenerateCreatureDescriptionContainers")]
    internal static class SlimeCreaturePages
    {
        static void Postfix(GameObject creature,List<ContentContainer> containers)
        {
            if(creature==null || (creature.GetComponent<RoyalActor>()==null && creature.GetComponent<SlimeLife>()==null)) return;
            SlimeBook.Creature(creature.PrefabID().ToString(),containers);
        }
    }

    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator),nameof(CodexEntryGenerator.GenerateFoodEntries))]
    internal static class SlimeFoodPages
    {
        static void Postfix(ref Dictionary<string,CodexEntry> __result)
        {
            int count=0,seeds=0;
            foreach(var item in SlimeGuide.Foods)
            {
                // Whole coconuts are CropSeed. The plant pass has already created
                // the seed subentry and vanilla deliberately skips it as food.
                List<ContentContainer> rows;
                if(__result.TryGetValue(item.Key,out var page) || __result.TryGetValue(CodexCache.FormatLinkID(item.Key),out page))
                    rows=page.contentContainers;
                else if(item.Key==Goods.Coconut && CodexCache.FindSubEntry(item.Key) is SubEntry seed && !seed.disabled){
                    rows=seed.contentContainers;
                    seeds++;
                }
                else {Debug.LogWarning("[PuddingSlimes] Missing food article "+item.Key);continue;}
                string source=item.Value;
                if(DewBook.HasFrost && (item.Key==Goods.Gummy || item.Key==Goods.Plain || item.Key==Goods.RoyalFood))source+=SlimeText.Pick("在[RockCrusher]中粉碎 100 kg [FrostRock]可获得 5 kg 蔗糖和 95 kg 沙子。"," A [RockCrusher] turns 100 kg of [FrostRock] into 5 kg of Sucrose and 95 kg of Sand.");
                bool harvest=item.Key==Goods.Cap || item.Key==Goods.Bubbleberry;
                bool feed=!FruitKitchen.IsDish(item.Key) && item.Key!=Goods.TenderCan && item.Key!=Goods.Coconut && item.Key!=FruitPrep.Meat && item.Key!=FruitPrep.Peeled && !harvest;
                if(feed && item.Key!=Goods.Caramel)
                    source+=SlimeText.Pick("\n[PuddingSlime]也可以食用。","\nA [PuddingSlime] can also eat this food.");
                string title=harvest ? SlimeText.Pick("收获与烹饪","Harvesting and Cooking") :
                    feed ? SlimeText.Pick("制作与喂养","Cooking and Feeding") : SlimeText.Pick("制作与保存","Preparation and Storage");
                rows.Add(SlimeBook.Section(title,source));
                count++;
            }
            Debug.Log("[PuddingSlimes] Codex foods "+count+"/"+SlimeGuide.Foods.Count+" seed subentries="+seeds);
        }
    }

    [HarmonyPatchCategory(Entry.AfterLocalization)]
    [HarmonyPatch(typeof(CodexEntryGenerator),nameof(CodexEntryGenerator.GenerateConstructionMaterialEntries))]
    internal static class SlimeConstructionPages
    {
        // The native construction-material grid renders Tag.ProperName directly.
        // Supply a link only for registered members, not for the category itself.
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var native=AccessTools.Method(typeof(GameTagExtensions),"ProperName",new[]{typeof(Tag)});
            var linked=AccessTools.Method(typeof(SlimeConstructionPages),nameof(MemberName));
            foreach(var op in instructions){
                if(op.Calls(native))op.operand=linked;
                yield return op;
            }
        }

        static string MemberName(Tag tag)
        {
            string name=tag.ProperName();
            if(tag.Name?.StartsWith("Pudding",StringComparison.Ordinal)!=true ||
                string.IsNullOrEmpty(name) || name.Contains("<link="))return name;
            var e=ElementLoader.FindElementByTag(tag);
            string key=e==null?CodexCache.FormatLinkID(tag.Name):SlimeElementGuide.TargetKey(e);
            return CodexCache.entries.TryGetValue(key,out var page) && !page.disabled
                ? STRINGS.UI.FormatAsLink(name,key) : name;
        }

        static void Postfix() => SlimeElementGuide.AttachAlloys();
    }

    [HarmonyPatch(typeof(CodexEntryGenerator_Elements),nameof(CodexEntryGenerator_Elements.GenerateEntries))]
    internal static partial class SlimeMaterialPages
    {
        // The UI symbol deliberately stays gold in menus. Only the empty article uses the white world sprite.
        internal static string ArticleClip(string id)=>id==FossilLockerConfig.Battery?"object":"ui";
        static Tuple<Sprite,Color> ArticleImage(string id,GameObject obj)
        {
            var clip=ArticleClip(id);
            if(clip=="object"){
                var bank=Assets.GetAnim("pudding_item_empty_bio_battery_kanim");
                if(bank!=null){
                    var image=Def.GetUISpriteFromMultiObjectAnim(bank,clip,true);
                    if(image!=null)return new Tuple<Sprite,Color>(image,Color.white);
                }
            }
            return Def.GetUISprite(obj);
        }

        static void Postfix(ref Dictionary<string,CodexEntry> __result)
        {
            string key=SlimeBook.Category;
            if(__result.ContainsKey(key) || CodexCache.entries.ContainsKey(key)) return;
            SlimeElementGuide.Attach();
            var pages=new Dictionary<string,CodexEntry>();
            foreach(var m in SlimeGuide.Materials)
            {
                if(Array.IndexOf(BionicParts.Frames,m.Id)>=0)continue;
                var obj=Assets.TryGetPrefab(m.Id);
                if(obj==null){ Debug.LogWarning("[PuddingSlimes] Missing codex prefab "+m.Id);continue; }
                if(CodexCache.entries.TryGetValue(CodexCache.FormatLinkID(m.Id),out var existing)){
                    pages[existing.id]=existing;
                    continue;
                }
                var rows=new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(m.Name,rows);
                var sprite=ArticleImage(m.Id,obj);
                if(sprite.first!=null) CodexEntryGenerator.GenerateImageContainers(new[]{sprite},rows,ContentContainer.ContentLayout.Horizontal);
                rows.Add(new ContentContainer(new List<ICodexWidget>{new CodexText(m.Intro)},ContentContainer.ContentLayout.Vertical));
                rows.Add(SlimeBook.Section(SlimeText.Pick("获取方式","Sources"),m.Source));
                rows.Add(SlimeBook.Section(SlimeText.Pick("用途","Uses"),m.Use));
                if(m.Id.EndsWith("Feed",StringComparison.Ordinal))
                    rows.Add(SlimeBook.Section(SlimeText.Pick("培养皿加工","Culturing"),SlimeText.Pick("以 1 枚完整核心（10 kg）为原料，每批制成 5 份诱变食物，每份 1 kg，提供 500 千卡。[Dish]需 60 秒，[AdvancedDish]需 30 秒。","One full Core (10 kg) makes 5 servings of mutagenic food. Each serving weighs 1 kg and provides 500 kcal. A batch takes 60 seconds in a [Dish] or 30 seconds in an [AdvancedDish].")));
                string gift=SlimeGuide.GiftText(m);
                if(gift!=null) rows.Add(SlimeBook.Section(SlimeText.Pick("公主赠礼","Gifts for the Princess"),gift));
                // Custom elements otherwise get a second entry keyed by the numeric SimHash.
                var element=m.Id==RoyalMaterial.Id ? ElementLoader.FindElementByHash(RoyalMaterial.HashId) :
                    m.Id==TungstenSteel.Id ? ElementLoader.FindElementByHash(TungstenSteel.HashId) :
                    m.Id==NeutronAlloy.Id ? ElementLoader.FindElementByHash(NeutronAlloy.HashId) :
                    m.Id==MemorySteel.Id ? ElementLoader.FindElementByHash(MemorySteel.HashId) :
                    m.Id==Goods.Gel ? ElementLoader.FindElementByHash(SlimeGelMaterial.HashId) :
                    m.Id==Goods.GelCeramic ? ElementLoader.FindElementByHash(GelCeramicMaterial.HashId) :
                    m.Id==FluxMaterial.Id ? ElementLoader.FindElementByHash(FluxMaterial.HashId) : null;
                SlimeElementGuide.Phases(rows,element);
                if(element!=null) CodexEntryGenerator_Elements.GenerateElementDescriptionContainers(element,rows);
                else CodexEntryGenerator_Elements.GenerateMadeAndUsedContainers(obj.PrefabID(),rows);
                var page=new CodexEntry(key,rows,m.Name){parentId=key,icon=sprite.first,iconColor=sprite.second};
                CodexCache.AddEntry(m.Id,page);
                pages.Add(page.id,page);
            }
            GelTransition.Attach();
            int custom=pages.Count;
            // Link existing phase pages without registering them twice or changing their breadcrumbs.
            foreach(string id in SlimeElementGuide.Ids){
                string pageId=SlimeElementGuide.Page(id);
                if(CodexCache.entries.TryGetValue(pageId,out var native))pages[pageId]=native;
            }
            int original=pages.Count;
            ValeChemBook.Attach(pages);
            if(pages.Count==0) return;
            var category=CodexEntryGenerator.GenerateCategoryEntry(key,SlimeText.Pick("史莱姆材料","Slime Materials"),pages);
            category.parentId=category.category=CodexEntryGenerator_Elements.ELEMENTS_ID;
            __result.Add(key,category);
            CodexEntryGenerator.PopulateCategoryEntries(new List<CategoryEntry>{category});
            int frames=Array.FindAll(BionicParts.Frames,id=>CodexCache.FindSubEntry(id) is SubEntry sub && !sub.disabled).Length;
            Debug.Log("[PuddingSlimes] Codex materials "+custom+"/"+(SlimeGuide.Materials.Length-BionicParts.Frames.Length)+" chassis="+frames+"/"+BionicParts.Frames.Length+" native="+(original-custom)+"/"+SlimeElementGuide.Ids.Length);
        }
    }
}
