using System.Collections.Generic;
using Pudding.Slimes.Chemistry;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static partial class ValeChemBook
    {
        static void Cellar(Dictionary<string,CodexEntry> pages)
        {
            string phase=Pick("相变 · 转化配方","Phase Change · Conversion");
            string dirty=Link("DirtyWater");
            string Temp(string input)=>SlimeText.Fmt("酒温 > 50 ℃　{0} 1 kg → {1} 1 kg\n恰好 50 ℃ 不变质。只看酒本身的温度，转化后失去酒龄和窖藏等级。冷却无法复原。",
                                           "Wine > 50 °C    1 kg {0} → 1 kg {1}\nAt exactly 50 °C it is stable. Only the wine's own temperature matters. Age and grade are lost permanently.",input,dirty);
            void Add(CodexEntry page,string title,string text)
            {
                if(page!=null && !page.disabled)page.contentContainers.Add(Block(title,text));
            }
            void On(string id,string title,string text)
            {
                if(CodexCache.entries.TryGetValue(Key(id),out var page))Add(page,title,text);
            }
            string L(string id)=>Link(id);
            var yeast=Find(pages,BrewingGoods.Yeast,false);
            var must=Find(pages,BrewingGoods.Must,false);
            var berry=Find(pages,BrewingGoods.Berry,true);
            var lemon=Find(pages,BrewingGoods.Lemon,true);
            foreach(var w in WineSet.All)
                foreach(bool reserve in new[]{false,true}){
                    string id=w.Element(reserve);
                    Find(pages,id,true);Find(pages,"PuddingFrozen"+id.Substring(7),true);
                }
            string y=L(BrewingGoods.Yeast),n=L(WetIds.Nutrient),cap=L(Goods.Cap);
            string b=L(BrewingGoods.Berry),l=L(BrewingGoods.Lemon),keg=L(KegConfig.ID),cask=L(CaskConfig.ID);
            string cook=Pick("酿造","Brewing"),age=Pick("陈化","Aging");
            var training=SlimeText.Fmt("{0} 1 份 + {1} 1 kg → {2} 2 kg\n新鲜{2} 200 g + 蔗糖 300 g + {1} 700 g → {2} 1 kg + 二氧化碳 200 g\n普通培养皿分离需 600 秒，扩培需 300 秒。高级培养皿分别需 300 秒和 150 秒。新酵母全部落地。",
                             "1 {0} + 1 kg {1} → 2 kg {2}\n200 g fresh {2} + 300 g Sucrose + 700 g {1} → 1 kg {2} + 200 g Carbon Dioxide\nIsolation and propagation take 600 and 300 s, or 300 and 150 s in an Advanced Culture Dish. All fresh yeast drops.",cap,n,y);
            Add(yeast,Pick("分离与扩培","Isolation and Culture"),training);
            foreach(var id in new[]{Goods.Cap,"PuddingDish","PuddingAdvancedDish"})On(id,cook,training);
            Add(must,phase,Temp(L(BrewingGoods.Must)));
            string press=L(PrepTableConfig.ID),juicing=Pick("榨汁","Juicing"),waterLink=L("Water");
            On(PrepTableConfig.ID,Pick("液体管道","Liquid Pipes"),Pick(
                "剥皮和开壳需要复制人操作。四种榨汁配方在原料和清水备齐后自动运行。右下白口输入清水，未接管时可送瓶装水。左下绿口按订单顺序输出四种汁液，未接管时装瓶落地。堵管时保留余量，排空后继续榨汁。",
                "A Duplicant handles peeling and cracking. All four juicing recipes run automatically once supplied. Pipe Water into the lower right inlet or deliver bottles if unconnected. The lower left outlet drains each batch before the next. A blocked pipe retains the remainder. Disconnect the outlet for bottles."));
            string sugar=L("Sucrose"),plainIce=L("Ice"),steam=L("Steam");
            void Juice(string input,string output,CodexEntry page,string kg,string result){
                string row=SlimeText.Fmt("{0}　{1} × 1（{2} kg）+ {3} {2} kg → {5} {4} kg（自动榨汁，10 秒）",
                               "{0}    1 {1} ({2} kg) + {2} kg {3} → {4} kg {5} (automatic, 10 s)",press,L(input),kg,waterLink,result,L(output));
                Add(page,juicing,row);On(input,juicing,row);On(PrepTableConfig.ID,juicing,row);
                var liquid=Matter(output);
                if(liquid==null || liquid.lowTempTransitionOreID!=SimHashes.Sucrose ||
                    liquid.highTempTransitionOreID!=SimHashes.Sucrose)return;
                int sweet=(int)System.Math.Round(liquid.lowTempTransitionOreMassConversion*100);
                string cold=GameUtil.GetFormattedTemperature(liquid.lowTemp);
                string hot=GameUtil.GetFormattedTemperature(liquid.highTemp);
                Add(page,Pick("提取蔗糖","Recovering Sucrose"),SlimeText.Fmt("每 100 kg {0}可分离出 {1} kg {2}。降温至 {5} 时，余下的 {3} kg 变为{4}。加热至 {7} 时则变为{6}。\n融冰或冷凝蒸汽只能得到{8}，无法还原酿酒原料。",
                                                               "Each 100 kg of {0} yields {1} kg of {2}. The remaining {3} kg becomes {4} at {5} or {6} at {7}.\nMelting the ice or condensing the steam returns {8} only. The brewing ingredient is lost.",L(output),sweet,sugar,100-sweet,plainIce,cold,steam,hot,waterLink));
            }
            Juice(Goods.Bubbleberry,BrewingGoods.Berry,berry,"1","2");
            Juice(FruitPrep.Peeled,BrewingGoods.Lemon,lemon,"0.8","1.6");
            Juice(FruitPrep.Meat,BrewingGoods.CoconutJuice,Find(pages,BrewingGoods.CoconutJuice,true),"2","4");
            Juice("ColdWheatSeed",BrewingGoods.Wort,Find(pages,BrewingGoods.Wort,true),"1","2");
            string juice=L(BrewingGoods.CoconutJuice);
            string drinks=Pick("调制饮品","Mixing Drinks"),shell=L(FruitPrep.Shell);
            string Serve(string id,string inputs)=>SlimeText.Fmt("{0}　{1} + {2} × 1 → {3} × 4",
                                                       "{0}    {1} + 1 {2} → 4 {3}",press,inputs,shell,L(id));
            string dew=Serve(FruitKitchen.Dew,$"{juice} 2.4 kg + {l} 1.6 kg");
            string punch=Serve(FruitKitchen.Punch,$"{b} 2 kg + {l} 1.6 kg + {waterLink} 0.4 kg");
            string both=dew+"\n"+punch;
            On(PrepTableConfig.ID,drinks,both+Pick(
                "\n复制人操作，每批 15 秒。椰汁和果浆用瓶装配送，白口只收清水。每批消耗 1 个椰壳，4 份成品落在台旁。",
                "\nA Duplicant takes 15 s per batch. Deliver juice and pulps in bottles. The inlet accepts only Water. Each batch uses one Coconut Shell and drops four edible servings."));
            Add(Find(pages,BrewingGoods.CoconutJuice,true),drinks,dew);
            Add(berry,drinks,punch);
            Add(lemon,drinks,both);
            On(FruitPrep.Shell,Pick("烹饪与调饮","Cooking and Drinks"),SlimeText.Fmt("在燃气灶上用 1 份{0}、1 个{1}和 5 kg {2}制作 1 份{3}。\n",
                                                                      "At a Gas Range, bake one serving of {0} in one {1} with 5 kg of {2} for one {3}.\n",L(FruitPrep.Meat),shell,L(Goods.CaramelGel),L(FruitKitchen.Toast))+both);
            string[] ingredients={b+" 10 kg",l+" 9 kg + "+sugar+" 1 kg",
                juice+" 9 kg + "+sugar+" 1 kg",L(BrewingGoods.Wort)+" 10 kg",b+" 5 kg + "+l+" 5 kg"};
            string fill=SlimeText.Fmt("每批可装入 10～50 kg 主料，蔗糖计入主料，另加主料质量 1% 的活性酵母。达到目标后由厨师接种。全速每千克需 0.08 周期，10、25、50 kg 分别需 0.8、2、4 周期。低温、高温或超压会延长用时。全速发酵时桶身自产热 {0} DTU/s，半速时为 {1} DTU/s。暂停、等待出酒和封桶陈化期间不产热。下列配方按 10 kg 计算。成品可按 2 kg 装瓶，或选择右下绿口输出。未接管或堵管时保留余酒。",
                            "Set the batch size to 10–50 kg. Sugar counts toward the charge. Supply 1% extra Active Yeast. A cook inoculates the full charge. At full speed, 10, 25 and 50 kg take 0.8, 2 and 4 cycles. Temperature and pressure may delay completion. The keg produces {0} DTU/s at full speed and {1} DTU/s at half speed. No heat is produced while paused, waiting to be tapped or aging in a cask. Recipes below use 10 kg. Choose 2 kg bottles or the lower right outlet. Wine stays inside if the pipe is missing or blocked.",FermentRule.FullHeatDtu,FermentRule.FullHeatDtu/2);
            var menu=new List<string>();var reverse=new List<string>();var reserves=new List<string>();
            for(int i=0;i<WineSet.All.Length;i++){
                var w=WineSet.All[i];
                string normal=L(w.Id),special=L(w.Reserve);
                string recipe=ingredients[i]+" + "+y+" 100 g → "+normal+" 10 kg + CO₂ 100 g";
                string rest=SlimeText.Fmt("在{0}封桶后陈化满 50 周期，{1} 1 kg → {2} 1 kg。提前取出仍为普通酒。",
                                "After 50 cycles in a sealed {0}, 1 kg {1} → 1 kg {2}. Early draws remain standard wine.",cask,normal,special);
                menu.Add(recipe);reserves.Add(rest);
                foreach(bool reserve in new[]{false,true}){
                    var id=w.Element(reserve);string ice="PuddingFrozen"+id.Substring(7);
                    var liquid=Find(pages,id,true);var solid=Find(pages,ice,true);
                    string cold=SlimeText.Fmt("冰点 {0} ℃　{1} 1 kg ⇄ {2} 1 kg",
                                    "Freezing point {0} °C    1 kg {1} ⇄ 1 kg {2}",N(w.Freeze),L(id),L(ice));
                    string uses=SlimeText.Fmt("在{0}中每批投入 10～50 kg 主料。每千克主料全速发酵 0.08 周期，另加 1% 活性酵母。下例按 10 kg 计算，需 0.8 周期。\n",
                                    "Brew 10–50 kg in a {0}. Add 1% Active Yeast. Allow 0.08 cycles per kg at full speed. This 10 kg batch takes 0.8 cycles.\n",keg);
                    Add(liquid,cook,uses+recipe);Add(liquid,age,rest);Add(liquid,phase,cold+"\n"+Temp(L(id)));
                    Add(liquid,DrinkBuffs.Name(i),SlimeText.Fmt(
                        "在吧台喝完一杯，{0}，士气 +{1}。持续 {2}。前 {3} 秒微醺，艺术 +5，走路可能滑倒。",
                        "Finish a glass at the bar for {0} and +{1} Morale for {2}. Tipsy for the first {3} s, with +5 Creativity and a chance of slipping while walking.",
                        DrinkBuffs.Benefit(i,reserve),DrinkBuffs.Morale(reserve),
                        reserve?Pick("3 周期","3 cycles"):Pick("1 周期","1 cycle"),DrinkBuffs.TipsySeconds(reserve)));
                    int price=TradeTerms.Value(TradeTerms.WineKey(i,reserve));
                    Add(liquid,Pick("贸易报价","Sale Price"),
                        SlimeText.Fmt("在无限贸易站出售，每 10 kg 获得 {0} 贸易点。可用左上液管或瓶装配送。",
                            "Sell 10 kg for {0} credits at the Infinite Trading Post. Use the upper left pipe or deliver bottles.",price));
                    Add(solid,phase,cold+"\n"+Pick("融化后保留原酒的品种和等级。","Thawing preserves the wine's variety and grade.")+"\n"+Temp(L(id)));
                    reverse.Add(L(id)+Pick("（对应冻酒 "," (frozen form ")+L(ice)+Pick("）",")"));
                }
            }
            On(KegConfig.ID,Pick("原料输入","Ingredient Supply"),SlimeText.Fmt("左下白口只接收当前订单尚缺的{0}、{1}、{2}或{3}。莓柠果酒的两种果浆共用白口，各占主料的一半，可先后送入。多余或不符的液体会留在管内。断开白口后可送瓶装原料。{4}和{5}仍需单独配送。右下绿口的出酒方式可独立切换。",
                                                                 "The lower left inlet accepts only the missing {0}, {1}, {2} or {3} for this order. For Berry Lemon Wine, send equal parts of the two pulps in sequence. Excess or incompatible liquid stays in the pipe. Disconnect the inlet for bottled deliveries. Deliver {4} and {5} separately. The lower right wine outlet is controlled independently.",b,l,juice,L(BrewingGoods.Wort),sugar,y));
            On(KegConfig.ID,Pick("桶压与泄压","Keg Pressure"),KegPressure.Guidance);
            On(KegConfig.ID,cook,fill+"\n"+string.Join("\n",menu));On(CaskConfig.ID,age,string.Join("\n",reserves));
            On(CaskConfig.ID,Pick("管道入酒","Piped Wine"),Pick(
                "选择普通酒并点击「允许配送」。左下白口只接收选定酒款，达到封桶比例即停止。其他酒款、珍品窖藏和多余的酒液会留在管内。接管后暂停人工配送，断管后改送瓶装酒。停止续入或取酒会暂停两种进料方式。酒温超过 50 ℃ 会变成污染水。",
                "Select a standard wine and click Allow deliveries. The lower left inlet accepts that wine up to the seal target. Other wines, reserves and excess wine stay in the pipe. Disconnect for bottled delivery. Pausing refills or drawing wine stops both routes. Wine above 50 °C turns into Polluted Water."));
            On(CaskConfig.ID,Pick("容量与取酒","Capacity and Bottling"),Pick("每桶最多 100 kg，封桶比例可设为 1%～100%，默认 100%。达到设定比例后自动封桶。已有普通酒时也可点击「封桶陈化」，按当前酒量立即封桶。封桶后停止管道和瓶装进料，开始陈化。封桶后修改比例只用于下一批。\n每瓶 2 kg，余量单独装瓶。提前取出的酒按普通价出售，桶内余酒继续陈化，清空后才可重新配送。不同批次的陈化时间不累加。","Holds 100 kg. Choose a 1%–100% fill level (default 100%). The cask seals at that level. To seal a partial batch, press Seal and Age. Sealing stops both piped and bottled refills and starts aging. Changing it after sealing only affects the next batch.\nDraws use 2 kg bottles and one partial bottle if needed. Early draws sell at base price. The rest continues aging. Empty the cask before refilling. A new batch starts at zero."));
            Add(berry,cook,menu[0]+"\n"+menu[4]);Add(lemon,cook,menu[1]+"\n"+menu[4]);
            Add(Find(pages,BrewingGoods.Wort,true),cook,menu[3]);
            Add(Find(pages,BrewingGoods.CoconutJuice,true),cook,menu[2]);
            On(KegConfig.ID,phase,Temp(L(BrewingGoods.Must)));
            On(TavernConfig.ID,Pick("共同举杯","Raise a Toast"),Pick(
                "选择酒种和品质，允许配送瓶装酒。吧台可存 5 kg。休息时，最多三名复制人可一同饮酒。独自入座也能饮用。每杯需 15 秒，喝完才消耗 500 g。中途取消不耗酒，也不获得效果。",
                "Choose a wine and grade, then allow bottled deliveries. The counter holds 5 kg. One to three Duplicants may drink here during downtime. A glass takes 15 s. Only a finished glass consumes 500 g and grants effects."));
            On(TavernConfig.ID,Pick("余韵","Lingering Finish"),Pick(
                "普通酒士气 +2，持续 1 周期。珍品窖藏士气 +4，持续 3 周期。各酒种的专属效果与余韵同时结束。每名复制人须等自己的余韵消退，才能再次饮用任何酒。",
                "Regular wine grants +2 Morale for 1 cycle. Reserve grants +4 for 3 cycles. The benefit specific to the wine lasts just as long. Each guest must wait for the finish to fade before drinking any wine again."));
            On(TavernConfig.ID,Pick("欢聚一堂","Good Company"),Pick(
                "两人碰杯，士气额外 +1。三人碰杯，额外 +2。按本杯共同举杯的最多人数计算，持续 1 周期，不叠加。",
                "A toast between two grants +1 extra Morale. Three guests get +2 each. Only the largest toast for this glass counts. Lasts 1 cycle."));
            On(TavernConfig.ID,Pick("微醺","Tipsy"),Pick(
                "喝完普通酒后 60 秒内、珍品窖藏后 120 秒内，艺术 +5。平地行走时也可能滑倒。防滑措施仍然有效。",
                "Gain +5 Creativity for 60 s after regular wine or 120 s after reserve. Even ordinary floors can be slippery while walking. Slip protection still works."));
            if(CodexCache.entries.TryGetValue(ElementKey("DirtyWater"),out var water))
                Add(water,phase,Pick("以下酒类自身超过 50 ℃ 时，每 1 kg 转为 1 kg 污染水。\n",
                    "Above 50 °C, 1 kg of any of the following converts to 1 kg of Polluted Water.\n")+string.Join("\n",reverse)+"\n"+L(BrewingGoods.Must));
        }
    }
}
