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
            string Temp(string input)=>SlimeText.Fmt("• 酒温 > 50 ℃　1 kg {0} → 1 kg {1}。\n• 只看酒本身的温度。恰好 50 ℃ 不变质。\n• 变质后失去酒龄和窖藏等级，冷却无法复原。",
                                           "• Wine > 50 °C　1 kg of {0} → 1 kg of {1}.\n• Only the wine’s own temperature counts. Exactly 50 °C is safe.\n• Spoilage permanently removes age and grade. Cooling cannot undo it.",input,dirty);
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
            var training=SlimeText.Fmt("• 分离　1 份{0} + 1 kg {1} → 2 kg {2}。\n• 扩培　200 g 新鲜{2} + 300 g 蔗糖 + 700 g {1} → 1 kg {2} + 200 g 二氧化碳。\n• {3}　分离 600 秒，扩培 300 秒。\n• {4}　分离 300 秒，扩培 150 秒。\n• 新酵母全部落地。",
                             "• Isolate　1 {0} + 1 kg of {1} → 2 kg of {2}.\n• Propagate　200 g of fresh {2} + 300 g of Sucrose + 700 g of {1} → 1 kg of {2} + 200 g of Carbon Dioxide.\n• {3}　600 s to isolate, 300 s to propagate.\n• {4}　300 s to isolate, 150 s to propagate.\n• All fresh yeast drops on the ground.",cap,n,y,L("PuddingDish"),L("PuddingAdvancedDish"));
            Add(yeast,Pick("分离与扩培","Isolation and Culture"),training+SlimeText.Fmt(
                "\n• {0}按主料质量的 1% 接种，每 10 kg 主料需 100 g 活性酵母。",
                "\n• Inoculate the {0} with 1% Active Yeast by mass, or 100 g per 10 kg of ingredients.",keg));
            foreach(var id in new[]{Goods.Cap,"PuddingDish","PuddingAdvancedDish"})On(id,cook,training);
            Add(must,phase,Temp(L(BrewingGoods.Must)));
            string press=L(PrepTableConfig.ID),juicing=Pick("榨汁","Juicing"),waterLink=L("Water");
            On(PrepTableConfig.ID,Pick("液体管道","Liquid Pipes"),Pick(
                "• 操作　复制人剥皮、开壳。四种榨汁配方备齐原料和清水后自动运行。\n• 进水　右下白口接清水，断管后可送瓶装水。\n• 出汁　左下绿口按订单顺序排汁，断管时装瓶落地。\n• 堵管　保留余量，排空后继续榨汁。",
                "• Duplicants peel and crack fruit. All four juicing orders run automatically once supplied.\n• Water enters at the lower right. Disconnect for bottled deliveries.\n• The lower left outlet drains juice in order. Disconnect it for bottled output.\n• A blockage holds the remainder. Juicing resumes once it drains."));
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
                Add(page,Pick("提取蔗糖","Recovering Sucrose"),SlimeText.Fmt("• 每 100 kg {0}可分离出 {1} kg {2}。\n• 降至 {5}　余下 {3} kg 变成{4}。\n• 升至 {7}　余下部分变成{6}。\n• 融冰或冷凝只能得到{8}，无法还原酿酒原料。",
                                                               "• Each 100 kg of {0} yields {1} kg of {2}.\n• At {5}, the remaining {3} kg becomes {4}.\n• At {7}, the remainder becomes {6}.\n• Thawing or condensation recovers only {8}, not the original ingredient.",L(output),sweet,sugar,100-sweet,plainIce,cold,steam,hot,waterLink));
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
                "\n• 原料　椰汁和果浆用瓶装配送，白口只收清水。\n• 操作　复制人每批调制 15 秒，消耗 1 个椰壳。\n• 成品　4 份饮品落在台旁。",
                "\n• Deliver juice and pulps in bottles. Only Water enters the inlet.\n• A Duplicant takes 15 s and uses 1 Coconut Shell per batch.\n• 4 edible servings drop beside the table."));
            Add(Find(pages,BrewingGoods.CoconutJuice,true),drinks,dew);
            Add(berry,drinks,punch);
            Add(lemon,drinks,both);
            On(FruitPrep.Shell,Pick("烹饪与调饮","Cooking and Drinks"),SlimeText.Fmt("燃气灶　1 份{0} + 1 个{1} + 5 kg {2} → 1 份{3}。\n",
                                                                      "Gas Range　1 serving of {0} + 1 {1} + 5 kg of {2} → 1 {3}.\n",L(FruitPrep.Meat),shell,L(Goods.CaramelGel),L(FruitKitchen.Toast))+both);
            string[] ingredients={b+" 10 kg",l+" 9 kg + "+sugar+" 1 kg",
                juice+" 9 kg + "+sugar+" 1 kg",L(BrewingGoods.Wort)+" 10 kg",b+" 5 kg + "+l+" 5 kg"};
            string fill=SlimeText.Fmt("• 装填　主料 10～50 kg，含蔗糖。另加 1% 活性酵母。达标后由厨师接种。\n• 全速　每千克 0.08 周期。10、25、50 kg 分别需 0.8、2、4 周期。\n• 低温、高温或超压会延长发酵时间。\n• 产热　全速 {0} DTU/s，半速 {1} DTU/s。暂停、待出酒或封桶陈化时不产热。\n• 出酒　每瓶 2 kg，或选右下绿口。管道模式下断管或堵管会保留余酒。\n• 以下配方按 10 kg 主料计算。",
                            "• Load 10–50 kg including sugar, plus 1% Active Yeast. A cook inoculates the batch at the target mass.\n• Full speed　0.08 cycles/kg. Batches of 10, 25 and 50 kg take 0.8, 2 and 4 cycles.\n• Heat, cold or excess pressure slows fermentation.\n• Heat　{0} DTU/s at full speed, {1} DTU/s at half speed. None while paused, waiting to drain or aging.\n• Choose 2 kg bottles or the lower right outlet. Pipe mode holds wine if disconnected or blocked.\n• Recipes below use 10 kg of main ingredients.",FermentRule.FullHeatDtu,FermentRule.FullHeatDtu/2);
            var menu=new List<string>();var reverse=new List<string>();var reserves=new List<string>();
            for(int i=0;i<WineSet.All.Length;i++){
                var w=WineSet.All[i];
                string normal=L(w.Id),special=L(w.Reserve);
                string recipe=ingredients[i]+" + "+y+" 100 g → "+normal+" 10 kg + CO₂ 100 g";
                string rest=SlimeText.Fmt("• 在{0}封桶满 50 周期　1 kg {1} → 1 kg {2}。\n• 提前取出的仍为普通酒。",
                                "• Seal in a {0} for 50 cycles　1 kg of {1} → 1 kg of {2}.\n• Early draws remain regular wine.",cask,normal,special);
                menu.Add(recipe);reserves.Add(rest);
                foreach(bool reserve in new[]{false,true}){
                    var id=w.Element(reserve);string ice="PuddingFrozen"+id.Substring(7);
                    var liquid=Find(pages,id,true);var solid=Find(pages,ice,true);
                    string cold=SlimeText.Fmt("冰点 {0} ℃　{1} 1 kg ⇄ {2} 1 kg",
                                    "Freezing point {0} °C    1 kg {1} ⇄ 1 kg {2}",N(w.Freeze),L(id),L(ice));
                    string uses=SlimeText.Fmt("• {0}每批装 10～50 kg 主料，另加 1% 活性酵母。\n• 全速每千克需 0.08 周期。下例用 10 kg，需 0.8 周期。\n",
                                    "• Load a {0} with 10–50 kg of ingredients plus 1% Active Yeast.\n• At full speed, allow 0.08 cycles per kg. The 10 kg batch below takes 0.8 cycles.\n",keg);
                    Add(liquid,cook,uses+recipe);Add(liquid,age,rest);Add(liquid,phase,cold+"\n"+Temp(L(id)));
                    Add(liquid,DrinkBuffs.Name(i),SlimeText.Fmt(
                        "• 在{4}饮用　{0}，士气 +{1}，持续 {2}。\n• 微醺　前 {3} 秒艺术 +5，走路可能滑倒。",
                        "• Finish a glass at the {4} for {0} and +{1} Morale for {2}.\n• Tipsy for the first {3} s. Gain +5 Creativity but risk slipping when walking.",
                        DrinkBuffs.Benefit(i,reserve),DrinkBuffs.Morale(reserve),
                        reserve?Pick("3 周期","3 cycles"):Pick("1 周期","1 cycle"),DrinkBuffs.TipsySeconds(reserve),L(TavernConfig.ID)));
                    int price=TradeTerms.Value(TradeTerms.WineKey(i,reserve));
                    Add(liquid,Pick("贸易报价","Sale Price"),
                        SlimeText.Fmt("• {1}　每 10 kg 售 {0} 贸易点。\n• 配送　接左上液管或送瓶装酒。",
                            "• Sell 10 kg at the {1} for {0} trade points.\n• Use the upper left liquid inlet or deliver bottles.",price,L(TradeStationConfig.ID)));
                    Add(solid,phase,cold+"\n"+Pick("融化后保留原酒的品种和等级。","Thawing preserves the wine's variety and grade.")+"\n"+Temp(L(id)));
                    reverse.Add(L(id)+Pick("（对应冻酒 "," (frozen form ")+L(ice)+Pick("）",")"));
                }
            }
            On(KegConfig.ID,Pick("原料输入","Ingredient Supply"),SlimeText.Fmt("• 左下白口　只收订单尚缺的{0}、{1}、{2}或{3}。多余或不符的液体留在管内。\n• 莓柠果酒　两种果浆各占主料一半，可先后送入同一白口。\n• 人工配送　断开白口后可送瓶装原料。{4}和{5}始终单独配送。\n• 右下绿口可独立切换出酒方式。",
                                                                 "• Lower left inlet　Only needed {0}, {1}, {2} or {3} enters. Other liquid stays in the pipe.\n• For Berry Lemon Wine, feed equal masses of both pulps through the same inlet in sequence.\n• Disconnect the inlet for bottles. Always deliver {4} and {5} separately.\n• Set the lower right outlet mode independently.",b,l,juice,L(BrewingGoods.Wort),sugar,y));
            On(KegConfig.ID,Pick("桶压与泄压","Keg Pressure"),KegPressure.Guidance);
            On(KegConfig.ID,cook,fill+"\n"+string.Join("\n",menu));On(CaskConfig.ID,age,string.Join("\n",reserves));
            On(CaskConfig.ID,Pick("管道入酒","Piped Wine"),Pick(
                "• 选定普通酒，点击「允许配送」。\n• 接管　左下白口只收选定酒款，到达封桶比例即停。其他酒款、珍品和超量酒液留在管内。\n• 断管　改送瓶装酒。接管时暂停人工配送。\n• 停止续入或取酒都会暂停两种进料方式。\n• 酒温超过 50 ℃ 变为污染水。",
                "• Select a regular wine and click Allow deliveries.\n• Lower left inlet　Stops at the seal level. Other wines, reserves and excess stay in the pipe.\n• Connecting a pipe suspends bottle deliveries. Disconnect to resume them.\n• Stopping refills or drawing wine pauses both supply modes.\n• Above 50 °C the wine turns into Polluted Water."));
            On(CaskConfig.ID,Pick("陈化完成后","After aging"),Pick(
                "• 在选酒面板为每个桶设置出酒方式，默认手动取酒。自动输出只处理珍品窖藏。\n• 自动装瓶　每瓶最多 2 kg，装好后落在桶旁。\n• 管道输出　右下绿口每秒最多输出 10 kg。断管、堵管或管内酒种不符时暂停，恢复后继续。改选自动装瓶可取出剩余珍品。\n• 自动装瓶或管道输出全部完成后，储酒桶恢复接收同款普通酒。达到设定比例后自动封桶，重新陈化 50 周期。手动取空后需再次允许配送。",
                "• Choose an output per cask in the wine panel. Manual draw is the default. Only Cellar Reserve leaves automatically.\n• Bottle　Drop bottles of up to 2 kg beside the cask.\n• Pipe　The lower right outlet sends up to 10 kg/s. A missing, blocked or incompatible pipe pauses output until clear. Select Bottle to dispense the remainder.\n• After automatic bottling or pipe output empties the cask, it accepts the same standard wine again. At the target fill it seals for another 50 cycles. After a manual draw empties the cask, allow deliveries again."));
            On(CaskConfig.ID,Pick("容量与取酒","Capacity and Bottling"),Pick("• 容量　100 kg。封桶比例 1%～100%，默认 100%。\n• 封桶　达到设定比例自动封桶。装入普通酒后可点「封桶陈化」提前封桶。\n• 陈化　封桶后停收管道和瓶装酒，开始计时。新比例下批生效。\n• 取酒　每瓶 2 kg，余量单独装瓶。提前取出的按普通价出售，余酒继续陈化。\n• 续入　清空后才能重新配送。新批次从零计时。","• Capacity　100 kg. Set the seal level from 1% to 100% (default 100%).\n• Seals at the target level. With regular wine inside, use Seal and Age to seal early.\n• Sealing stops both inputs and starts aging. Later adjustments affect the next batch.\n• Draw 2 kg bottles plus any remainder. Early draws sell at base price. Wine left inside keeps aging.\n• Empty the cask before refilling. Each batch starts at zero."));
            Add(berry,cook,menu[0]+"\n"+menu[4]);Add(lemon,cook,menu[1]+"\n"+menu[4]);
            Add(Find(pages,BrewingGoods.Wort,true),cook,menu[3]);
            Add(Find(pages,BrewingGoods.CoconutJuice,true),cook,menu[2]);
            On(KegConfig.ID,phase,Temp(L(BrewingGoods.Must)));
            On(TavernConfig.ID,Pick("共同举杯","Raise a Toast"),Pick(
                "• 备酒　选择酒种和品质，允许瓶装配送。吧台最多储酒 5 kg。\n• 入座　休息时可独饮，最多三人同饮。\n• 每杯 15 秒，喝完扣除 500 g。中途取消不耗酒，也不获得效果。",
                "• Select a variety and grade. Allow bottled deliveries. The counter holds 5 kg.\n• During downtime, Duplicants can drink alone or in groups of up to three.\n• Each glass takes 15 s and uses 500 g on completion. Cancelling costs no wine and grants no benefits."));
            On(TavernConfig.ID,Pick("余韵","Lingering Finish"),Pick(
                "• 普通酒　士气 +2，持续 1 周期。\n• 珍品窖藏　士气 +4，持续 3 周期。\n• 个人余韵结束时，酒种专属效果消退，才可再次饮酒。",
                "• Regular wine　+2 Morale for 1 cycle.\n• Cellar Reserve　+4 Morale for 3 cycles.\n• Each Duplicant must wait for the finish and the wine’s special effect to end before drinking again."));
            On(TavernConfig.ID,Pick("欢聚一堂","Good Company"),Pick(
                "• 两人碰杯额外获得 +1 士气，三人 +2。\n• 按本杯同时举杯的最多人数计算，持续 1 周期，不叠加。",
                "• Two drinkers gain +1 extra Morale, three gain +2.\n• The largest group toasting together counts. The bonus lasts 1 cycle and does not stack."));
            On(TavernConfig.ID,Pick("微醺","Tipsy"),Pick(
                "• 艺术 +5　普通酒持续 60 秒，珍品窖藏持续 120 秒。\n• 平地行走也可能滑倒，防滑措施仍有效。",
                "• Gain +5 Creativity for 60 s after regular wine or 120 s after reserve.\n• Walking on flat ground can cause slips. Slip protection still works."));
            if(CodexCache.entries.TryGetValue(ElementKey("DirtyWater"),out var water))
                Add(water,phase,Pick("以下酒类自身超过 50 ℃ 时，每 1 kg 转为 1 kg 污染水。\n",
                    "Above 50 °C, 1 kg of any of the following converts to 1 kg of Polluted Water.\n")+string.Join("\n",reverse)+"\n"+L(BrewingGoods.Must));
        }
    }
}
