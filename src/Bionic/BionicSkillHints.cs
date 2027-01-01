using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static class BionicSkillHints
    {
        internal static string Describe(int tier,int stat,int learned,int assigned,int free)
        {
            var rates=Db.Get().AttributeConverters;
            float rate=stat==1?rates.DiggingSpeed.multiplier:
                stat==2?rates.ConstructionSpeed.multiplier:stat==3?rates.HarvestSpeed.multiplier:
                stat==4?rates.MachinerySpeed.multiplier:stat==BionicRules.Cooking?rates.CookingSpeed.multiplier:
                stat==BionicRules.Research?rates.ResearchSpeed.multiplier:
                stat==BionicRules.Piloting?(rates.PilotingSpeed?.multiplier??.025f):0f;
            return Format(tier,stat,learned,assigned,free,rate,rates.PlantTendSpeed.multiplier);
        }

        static string Percent(float factor)=>(factor*100f).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"%";

        // Report only the attribute contribution. Lighting and equipment bonuses vary by work site.
        internal static string Format(int tier,int stat,int learned,int assigned,int free,float rate,float tending)
        {
            int initial=BionicRules.Initial(tier,stat);
            bool locked=initial<0;
            int level=locked?0:learned+assigned;
            string name=BionicParts.Label(stat);
            string title=locked?name+Pick("  ·  已锁定","  ·  Locked"):
                name+"  "+level+"\n"+SlimeText.Fmt("基础 {0}  +  已分配 {1}",
                                         "Base {0}  +  Allocated {1}",initial,level-initial);
            string effect;
            string each=Percent(rate);
            switch(stat){
                case 0:
                    int capacity=BionicRules.CarryLimit(tier,level-initial);
                    int kg=BionicRules.CarryLimit(tier,1)-BionicRules.CarryLimit(tier,0);
                    effect=SlimeText.Fmt("收集充电站「储存」页勾选的物品及手动标记的清扫物。\n设备供料无需操作技能。\n每点额外力量增加 {0} kg 载重。\n当前载重上限 {1} kg，移动速度不变。",
                               "Collects items selected in Storage and items marked for sweeping.\nDelivery requires no Operating skill.\nEach extra point adds {0} kg of cargo capacity.\nCurrent capacity is {1} kg. Movement speed is fixed.",kg,capacity);
                    break;
                case 1:
                    int limit=BionicRules.DigHardness(tier);
                    effect=SlimeText.Fmt("每点提高挖掘速度 {0}。\n可挖硬度上限为 {1}，由机体等级决定。",
                               "Each point increases digging speed by {0}.\nChassis tier sets the hardness limit at {1}.",each,limit);
                    break;
                case 2:
                    effect=SlimeText.Fmt("每点提高建造和拆除速度 {0}。运送建材的速度不变。",
                               "Each point increases construction and deconstruction speed by {0}. Delivery speed is unchanged.",each);
                    break;
                case 3:
                    effect=SlimeText.Fmt("每点提高收割、拔除和制作微肥的速度 {0}，提高播种、施肥和作物照料速度 {1}，并延长照料效果 10%。",
                               "Each point speeds up harvesting, uprooting and making micronutrient fertilizer by {0}, and planting, fertilizing and tending by {1}. Tending effects last 10% longer per point.",each,Percent(tending));
                    break;
                case BionicRules.Research:
                    effect=SlimeText.Fmt("每点提高研究速度 {0}。当前研究速度 {1}。","Each point increases research speed by {0}. Current research speed is {1}.",each,Percent(1f+level*rate));
                    break;
                case BionicRules.Piloting:
                    effect=SlimeText.Fmt("每点提高火箭飞行速度 {0}。当前飞行速度 {1}。需等级 5、机械 20。","Each point increases rocket speed by {0}. Current flight speed is {1}. Requires level 5 and Machinery 20.",each,Percent(1f+level*rate));
                    break;
                case BionicRules.Cooking:
                    effect=SlimeText.Fmt("每点提高烹饪速度 {0}。可烹制食物、研磨香料、取出熏制品和操作酿酒桶。发酵时间不变。",
                        "Each point increases cooking speed by {0}. Cooks meals, grinds spices, empties smokers and operates fermentation kegs. Fermentation time is unchanged.",each);
                    break;
                default:
                    int weld=BionicRules.SolderingSkill,blast=BionicRules.BlastshotSkill,power=BionicRules.PowerSkill;
                    effect=SlimeText.Fmt("每点提高操作速度 {0}，延长发电机调校效果 2.5%。高级和皇家机体也能翻搅堆肥堆。\n原版焊接台需 {1} 点，爆破弹组装机需 {2} 点，电控站与发电机调校需 {3} 点。钛金焊接台、仿生史莱姆组构仪和修复后的遗迹组构仪可由复制人或皇家机体操作。",
                               "Each point increases operating speed by {0} and extends generator tune-ups by 2.5%. Advanced and Royal units can also turn compost.\nSoldering Station {1} · Blastshot Maker {2} · Power Control Station and tune-ups {3}. Duplicants and Royal units can operate the Titanium Welding Station, Bionic Slime Assembler and repaired Derelict Assembler.",each,weld,blast,power);
                    break;
            }
            if(locked){
                title+="\n"+(stat==2 || stat==BionicRules.Cooking?Pick("中级及以上机体可用。","Requires a Mk II or higher chassis."):
                                     Pick("高级和皇家机体可用。","Requires a Mk III or Royal chassis."))+
                    Pick("可退回已有配点。"," Existing points can be refunded.");
            }
            if(free>=0 && locked)free=0;
            if(free>=0 && !locked)assigned+=learned-initial;
            if(free>=0)effect+="\n"+(free+assigned==0?
                Pick("没有可分配的点数。","No points available for this attribute."):
                SlimeText.Fmt("点击数字输入 0～{0}，回车确认，Esc 取消。",
                    "Type 0–{0}. Enter confirms. Esc cancels.",free+assigned));
            return title+"\n"+effect;
        }
    }
}
