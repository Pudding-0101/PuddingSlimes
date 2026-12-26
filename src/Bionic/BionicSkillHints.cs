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
                stat==4?rates.MachinerySpeed.multiplier:0f;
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
                name+"  "+level+"\n"+Pick($"基础 {initial}  +  成长 {learned-initial}  +  芯片 {assigned}",
                    $"Base {initial}  +  Growth {learned-initial}  +  Chips {assigned}");
            string effect;
            string each=Percent(rate);
            switch(stat){
                case 0:
                    int capacity=BionicRules.CarryLimit(tier,level-initial);
                    int kg=BionicRules.CarryLimit(tier,1)-BionicRules.CarryLimit(tier,0);
                    effect=Pick($"收集充电站「储存」页勾选的物品及手动标记的清扫物。\n设备供料无需操作技能。\n每点额外力量增加 {kg} kg 载重。\n当前载重上限 {capacity} kg，移动速度不变。",
                        $"Collects items selected in Storage and items marked for sweeping.\nDelivery requires no Operating skill.\nEach extra point adds {kg} kg of cargo capacity.\nCurrent capacity is {capacity} kg. Movement speed is fixed.");
                    break;
                case 1:
                    int limit=BionicRules.DigHardness(tier);
                    effect=Pick($"每点提高挖掘速度 {each}。\n可挖硬度上限为 {limit}，由机体等级决定。",
                        $"Each point increases digging speed by {each}.\nChassis tier sets the hardness limit at {limit}.");
                    break;
                case 2:
                    effect=Pick($"每点提高建造速度 {each}。运送建材的速度不变。",
                        $"Each point increases construction speed by {each}. Delivery speed is unchanged.");
                    break;
                case 3:
                    effect=Pick($"每点提高收割、拔除和制作微肥的速度 {each}，提高播种、施肥和作物照料速度 {Percent(tending)}，并延长照料效果 10%。",
                        $"Each point speeds up harvesting, uprooting and making micronutrient fertilizer by {each}, and planting, fertilizing and tending by {Percent(tending)}. Tending effects last 10% longer per point.");
                    break;
                default:
                    int weld=BionicRules.SolderingSkill,blast=BionicRules.BlastshotSkill,power=BionicRules.PowerSkill;
                    effect=Pick($"每点提高操作速度 {each}，延长发电机调校效果 2.5%。\n原版焊接台需 {weld} 点，爆破弹组装机需 {blast} 点，电控站与发电机调校需 {power} 点。钛金焊接台和史莱姆组构仪仅由复制人操作。",
                        $"Each point increases operating speed by {each} and extends generator tune-ups by 2.5%.\nSoldering Station {weld} · Blastshot Maker {blast} · Power Control Station and tune-ups {power}. Only Duplicants can operate the Titanium Welder and Slime Assemblers.");
                    break;
            }
            if(locked){
                title+="\n"+(stat==2?Pick("中级及以上机体可用。","Requires a Mk II or III chassis."):
                                     Pick("仅高级机体可用。","Requires a Mk III chassis."))+
                    Pick("芯片配点在本机不生效。"," Chip points have no effect on this chassis.");
            }
            if(free>=0)effect+="\n"+(free+assigned==0?
                Pick("没有可分配的点数。","No points available for this attribute."):
                Pick($"点击数字输入 0～{free+assigned}，回车确认，Esc 取消。",
                     $"Type 0–{free+assigned}. Enter confirms. Esc cancels."));
            return title+"\n"+effect;
        }
    }
}
