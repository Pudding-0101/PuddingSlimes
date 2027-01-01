using System;
using Klei.AI;
using KSerialization;
using UnityEngine;
using Phase = Pudding.Slimes.Rules.Phase;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class SlimeLife : KMonoBehaviour, ISim200ms, ISaveLoadable
    {
        [Serialize] private Phase phase;
        [Serialize] private int locked;
        [Serialize] private double happySeconds;
        [Serialize] private float metalKcal;
        [Serialize] private float preferredKcal;
        internal float PreferredKcal => preferredKcal;
        [Serialize] private float moistFor;
        [Serialize] private double richFor;
        private int lastResinBonus=-1;
        [Serialize] private bool pendingNatural, deathStarted, paid;
        [Serialize] private float deathElapsed, loopElapsed;
        private Species species;
        private bool baby;
        private AmountInstance age, energy, wild, waterMeter;
        private AttributeInstance mood;
        private AttributeModifier environmentBonus;
        private static readonly System.Collections.Generic.Dictionary<string,StatusItem> comfortItems=new System.Collections.Generic.Dictionary<string,StatusItem>();
        private StatusItem comfortItem;
        private Guid comfortStatus;
        private CreatureCalorieMonitor.Instance stomach;
        private KBatchedAnimController anim;
        private bool hasEnvironment, payingForEgg, tameRecorded;
        private float lastAge;
        private static StatusItem outlook;
        private static StatusItem waitForNutrition,waitForCharge;
        private Guid nutritionStatus;
        internal bool Splitting => phase == Phase.Splitting;
        internal bool Waiting => phase == Phase.Waiting;
        private bool Wild => wild==null || wild.value>0;
        // Cache the component only. Tags may change during the same simulation tick.
        private KPrefabID heldIdentity;
        private bool Held
        {
            get
            {
                if (!heldIdentity) heldIdentity = GetComponent<KPrefabID>();
                return heldIdentity.HasTag(GameTags.Creatures.Bagged) || heldIdentity.HasTag(GameTags.Stored)
                    || heldIdentity.HasTag(GameTags.Trapped);
            }
        }
        internal bool CanBreed => age!=null && !baby && phase==Phase.Growing &&
            Rules.Reproduces(age.value,species.Life,Wild,mood.GetTotalValue());
        internal bool CanPay => energy!=null && species!=null && energy.value >= species.EggCost*1000f;
        internal string Preview()
        {
            if (Splitting && paid) return SlimeText.Pick("分裂已结束。","Splitting complete.");
            if (Splitting && deathStarted && !pendingNatural) return species.Lightning?SlimeText.Pick("分裂已中断，无法留下闪电史莱姆蛋。","Split interrupted. No Lightning Slime Eggs will remain."):SlimeText.Pick("分裂已中断，无法留下晶体。","Splitting was interrupted. No Crystal will remain.");
            if(species.Ultimate)
            {
                string summary=species.UltimateSummary(gameObject.HasTag(GameTags.Creatures.Wild),baby);
                if(Splitting) summary+=SlimeText.Pick("\n正在分裂，约 ","\nSplitting. About ")+SplitSecondsLeft()+SlimeText.Pick(" 秒后留下晶体。"," s until a Crystal remains.");
                return summary;
            }
            if (baby) return SlimeText.Pick("幼体将在 5 周期时长大。","This hatchling will mature at 5 cycles.");
            if (phase==Phase.Failed) return SlimeText.Pick("准备期开始时不快乐，本次寿终不分裂。","Unhappy when preparations began. This Slime will not split at the end of its life.");
            int n=phase==Phase.Growing ? Rules.ProjectedCount(Wild,happySeconds,age.value,species.Life) : locked;
            if(species.Bubble){
                string state=Splitting?SlimeText.Pick("分裂中","Splitting"):Waiting?SlimeText.Pick("等待进食或获释","Waiting for food or release"):SlimeText.Pick("预计自然寿终分裂","Projected natural split");
                return SlimeText.Fmt("{0} · {1} 枚泡泡史莱姆蛋","{0} · {1} Bubble Slime Egg(s)",state,n);
            }
            if(species.Lightning){
                string eggs=SlimeText.Fmt("{0} 枚闪电史莱姆蛋","{0} x Lightning Slime Egg",n);
                if(Splitting)return SlimeText.Fmt("正在分裂，约 {0} 秒后留下 {1}。","Splitting. In about {0} s this Slime will leave {1}.",SplitSecondsLeft(),eggs);
                if(Waiting)return SlimeText.Fmt("预计留下 {0}。","Expected to leave {0}. ",eggs)+(Held?
                    SlimeText.Pick("等待获释。","Waiting for release."):SlimeText.Pick("等待夜间充电，储能须超过 90%。","Waiting for nighttime charging above 90%."));
                if(Wild)return SlimeText.Pick("野生个体自然寿终分裂时留下 1 枚闪电史莱姆蛋。","A successful wild split leaves 1 Lightning Slime Egg.");
                float elapsed=Mathf.Clamp(age.value-5,0,species.Life-6)*600;
                return SlimeText.Fmt("成年快乐率 {0}%。若满足寿终分裂条件，预计留下 {1}。","Time happy as an adult {0}%. A successful split is projected to leave {1}.",
                    elapsed>0?Math.Min(100,happySeconds*100/elapsed).ToString("0.0"):"0",eggs);
            }
            if (Splitting) return SlimeText.Pick("正在分裂，条件已满足。约 ","Splitting. In about ")+SplitSecondsLeft()+SlimeText.Pick(" 秒后留下 "," s this Slime will leave ")+n+SlimeText.Pick(" 枚同种晶体。"," Crystals of its own kind.");
            if (Waiting) return SlimeText.Pick("预计 ","Expected Crystals  ")+n+SlimeText.Pick(" 枚，条件未满足。",". ")+(Held ? SlimeText.Pick("分裂前等待获释。","Waiting for release before splitting.") : SlimeText.Pick("等待补食，饱食度须超过 90%。","Feed this Slime until it is more than 90% full."));
            if (Wild) return SlimeText.Pick("野生个体仅在自然寿终分裂，预计留下 1 枚同种晶体。","A wild Slime splits only at the end of its natural lifespan, leaving 1 Crystal of its own kind.");
            float span=Mathf.Clamp(age.value-5,0,species.Life-6)*600;
            return SlimeText.Pick("成年快乐率 ","Time spent happy as an adult  ")+(span>0 ? Math.Min(100,happySeconds*100/span).ToString("0.0") : "0")+
                SlimeText.Pick("%。若保持该比例且寿终资格达标，预计留下 ","%. If this holds and the Slime stays eligible, it will leave ")+n+(n==1 ? SlimeText.Pick(" 枚同种晶体。"," Crystal of its own kind.") : SlimeText.Pick(" 枚同种晶体。"," Crystals of its own kind."));
        }
        internal bool EligibleForJoy => species.CanHug && !baby && !Wild && !Splitting && !Held && !deathStarted && !paid;
        internal float Happiness => mood==null ? 0 : mood.GetTotalValue();
        internal bool WantsMeal(float kcal) => Rules.WantsFood(kcal,Waiting,Splitting,
            (species??Species.Lookup(gameObject.PrefabID().Name))?.CapacityFor(baby)*.9f??Rules.FirstMeal);
        internal bool NeedsMeal => !IsElectric && energy!=null && WantsMeal(energy.value/1000f);
        private bool SplitConfined => gameObject.HasTag(GameTags.Creatures.Confined);

        internal static string SplitMasses(Species kind,int count)
        {
            if(kind==null || !kind.SplitsAtOldAge || count<1 || count>(kind.Ultimate?1:4))return "";
            var drops=kind.Remains(false,true,Rules.Phase.Splitting,count);
            string Name(string id)=>STRINGS.UI.StripLinkFormatting(TagManager.GetProperName(new Tag(id)));
            var results=kind.Bubble?SlimeText.Fmt("泡泡史莱姆蛋共 {0} kg，{1} {2} kg","Bubble Slime Eggs {0} kg total, {1} {2} kg",drops.Eggs*Rules.EggMass,Name(Goods.DeathGel(kind)),drops.Gel):kind.Lightning?SlimeText.Fmt("闪电史莱姆蛋共 {0} kg，{1} {2} kg","Lightning Slime Eggs {0} kg total, {1} {2} kg",drops.Eggs*Rules.EggMass,Name(Goods.DeathGel(kind)),drops.Gel):SlimeText.Fmt("晶体共 {0} kg，{1} {2} kg","Crystals {0} kg total, {1} {2} kg",
                drops.Eggs*Rules.EggMass,Name(Goods.DeathGel(kind)),drops.Gel);
            if(drops.Core>0)results+=SlimeText.Fmt("，{0} {1} kg",", {0} {1} kg",Name(kind.Core),drops.Core);
            return results;
        }

        private string SplitOutlook()
        {
            string text=SplitCondition();
            if(baby || paid || phase==Phase.Failed || !species.SplitsAtOldAge || (deathStarted && !pendingNatural))return text;
            int count=phase==Phase.Growing?Rules.ProjectedCount(Wild,happySeconds,age.value,species.Life):locked;
            string masses=SplitMasses(species,count);
            return masses==""?text:text+"\n"+SlimeText.Pick("预计产物　","Expected drops    ")+masses;
        }


        private string SplitCondition()
        {
            if(!Waiting) return Preview();
            string reason=SplitConfined ? SlimeText.Pick("封闭","Confined") : Happiness<=-10f ? SlimeText.Pick("痛苦","Miserable") : null;
            if(reason==null) return Preview();
            if(species.Bubble)return SlimeText.Fmt("当前处于{0}状态，暂不能分裂。","Currently {0}. Splitting is on hold.",reason);
            if(species.Lightning)return SlimeText.Fmt("当前处于{0}状态。寿终前解除并满足其他条件后，可留下 {1} 枚闪电史莱姆蛋。","Currently {0}. If all conditions are met before death, the split can yield {1} Lightning Slime Egg(s).",reason,locked);
            return SlimeText.Pick("当前处于","Currently ")+reason+SlimeText.Pick("状态，暂不能开始分裂。寿终前解除并满足其余条件后，可留下 ",". Cannot start splitting until this clears. If all conditions are met before death, the Slime can leave ")+locked+SlimeText.Pick(" 枚同种晶体。"," Crystals of its own kind.");
        }

        private string Details()
        {
            if(species==null)return "";
            if(species.Lightning)return (baby?"":SplitOutlook()+"\n\n")+SlimeBook.LightningCharge+"\n"+SlimeText.Pick("储能 ","Stored energy ")+(energy.value/1000f).ToString("0")+" / "+species.CapacityFor(baby)+SlimeText.Pick(" 千卡。"," kcal.")+
                (baby?"":SlimeText.Fmt("产蛋消耗 {0:N0} 千卡。"," Laying costs {0:N0} kcal.",species.EggCost)+
                    SlimeText.Fmt("\n踩踏电荷　{0} / {1} 次","\nStatic charge    {0} / {1} presses",staticPresses,StaticCharge.Capacity)+
                    (RanchBusy?SlimeText.Pick("（照料优先）"," (ranching takes priority)"):
                    StaticFull ? (rod ? SlimeText.Pick("（正在给引雷针充能）"," (charging the rod)") :
                        SlimeText.Pick("（等待可用的引雷针）"," (waiting for a free Lightning Rod)")) : ""));
            if(species.Ultimate)return SplitOutlook()+"\n\n"+UltimateDetails();
            var target=gameObject.GetSMI<SolidConsumerMonitor.Instance>()?.targetEdible;
            string meal=target==null ? SlimeText.Pick("尚未选定","None selected") : target.GetProperName();
            if(liquidStand>=0 && LiquidSource(liquidStand,out int source))
                meal=(sipping?SlimeText.Pick("正在吸食","Drinking "):SlimeText.Pick("准备吸食","Preparing to drink "))+Grid.Element[source].name;
            string favourite=string.IsNullOrEmpty(species.Favourite) ? null :
                species.Creeper ? "TNT" : EdiblesManager.GetFoodInfo(species.Favourite)?.Name;
            string pref=favourite==null || Assets.TryGetPrefab(species.Favourite)==null ? "" :
                SlimeText.Pick("\n偏爱","\nPrefers ")+favourite+(species.Key=="Firefly"?SlimeText.Pick("和虫果果酱"," and Grubfruit Preserve"):"")+SlimeText.Pick("，幸福度 +2。剩余偏好热量 ",". +2 Happiness for the next ")+preferredKcal.ToString("0")+SlimeText.Pick(" 千卡。"," kcal of favorite food.");
            string extra=species.Key=="Smooth" ? SlimeText.Pick("\n优质精炼金属剩余热量 ","\nRefined metal calories left ")+metalKcal.ToString("0.0")+SlimeText.Pick(" 千卡"," kcal") :
                species.Key=="Gamma" ? SlimeText.Pick("\n铀矿 / 浓缩铀剩余热量 ","\nUranium Ore / Enriched Uranium remaining ")+oreFuel.ToString("0")+" / "+richFuel.ToString("0")+SlimeText.Pick(" 千卡"," kcal") :
                species.Key=="Firefly" ? SlimeText.Pick("\n日照达标 ","\nTime in adequate light ")+litSeconds.ToString("0.0")+" / "+daySeconds.ToString("0.0")+SlimeText.Pick(" 秒"," s") :
                species.Key=="BlazingSteel" && !baby && batch>0 ? SlimeText.Pick("\n炼钢进度 ","\nSteel production ")+ForgeProgress.ToString("P0")+
                    (HasOxygenGoal && !ForgeReady ? SlimeText.Pick("，正在寻找高温氧气"," · Seeking hot Oxygen") :
                    ForgeProgress>=1 ? SlimeText.Pick("，准备出钢"," · Ready to pour") : ForgeReady ? "" : SlimeText.Pick("，暂停，等待超过 200 °C 的氧气"," · Paused until Oxygen exceeds 200 °C")) : "";
            if(species.Bubble && !baby)extra+=SlimeText.Fmt("\n泡沫储量　{0:0.#}/100","\nFoam reserve  {0:0.#}/100",GetComponent<BubbleFlight>()?.Foam??0);
            if(species.Creeper && !baby)extra+=BurstSummary();
            if(PopCharged) extra+=SlimeText.Pick("\n永久带电。晶体不继承带电状态。","\nPermanently charged. Its crystals do not inherit the charge.");
            return SplitOutlook()+SlimeText.Pick("\n当前取食目标　","\nFood target  ")+meal+pref+extra;
        }
        private static StatusItem electricOutlook;
        private static StatusItem popForm;
        private static StatusItem mossWaterStatus;
        private void InstallStatus()
        {
            if(outlook==null)
            {
                outlook=new StatusItem("PuddingSlimeOutlook",SlimeText.Pick("史莱姆生长与分裂","Slime Growth and Splitting"),"", "",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                outlook.resolveTooltipCallback=(_,data)=>((SlimeLife)data).Details();
                waitForNutrition=new StatusItem("PuddingSlimeFoodNeeded",SlimeText.Pick("营养不足，等待繁殖","Breeding on Hold"),
                    SlimeText.Fmt("至少需要 {0:N0} 千卡才可产出晶体。进食后将继续繁殖。","Needs at least {0:N0} kcal to produce a Crystal. Breeding resumes after feeding.",Rules.EggCost),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
            }
            if(species.Lightning && electricOutlook==null){
                waitForCharge=new StatusItem("PuddingLightningEggCharge",SlimeText.Pick("储能不足，等待产蛋","Waiting for Egg Energy"),
                    SlimeText.Fmt("储能达到 {0:N0} 千卡后可继续产蛋。","Egg laying resumes at {0:N0} kcal.",Rules.EggCost),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                electricOutlook=new StatusItem("PuddingElectricLife",SlimeText.Pick("储能、产蛋与分裂","Charge, Eggs and Splitting"),"","",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                electricOutlook.resolveTooltipCallback=(_,data)=>((SlimeLife)data).Details();
            }
            var selectable=GetComponent<KSelectable>();
            selectable.AddStatusItem(species.Lightning?electricOutlook:outlook,this);
            if(species.Creeper){
                if(popForm==null){
                    popForm=new StatusItem("PuddingPopForm","{Form}","","",
                        StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                    popForm.resolveStringCallback=(_,data)=>((SlimeLife)data).PopCharged
                        ? SlimeText.Pick("永久带电","Permanently Charged") : SlimeText.Pick("普通形态","Uncharged");
                    popForm.resolveTooltipCallback=(_,data)=>((SlimeLife)data).PopCharged
                        ? SlimeText.Pick("成年后每次喜悦爆炸释放 300 kJ。后代不继承带电状态。",
                            "Each joyful burst as an adult releases 300 kJ. Offspring do not inherit the charge.")
                        : SlimeText.Pick("成年后每次喜悦爆炸释放 100 kJ。在引雷针放电范围内可永久带电。",
                            "Each joyful burst as an adult releases 100 kJ. A nearby Lightning Rod discharge grants permanent charge.");
                }
                selectable.AddStatusItem(popForm,this);
            }
            if(species.Key!="Mossy") return;
            if(mossWaterStatus==null)
            {
                mossWaterStatus=new StatusItem("PuddingMossWaterStatus",MossWater.Label,"","",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                mossWaterStatus.resolveStringCallback=(_,data)=>MossWater.Label+" "+MossWater.Value(((SlimeLife)data).water);
                mossWaterStatus.resolveTooltipCallback=(_,data)=>MossWater.Hint(((SlimeLife)data).baby);
            }
            selectable.AddStatusItem(mossWaterStatus,this);
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            string id=gameObject.PrefabID().Name;
            species=Species.Lookup(id);
            baby=id==species.Baby;
            BindBathFlight();
            var a=Db.Get().Amounts;
            age=a.Age.Lookup(gameObject);
            if(species.Key=="Mossy")
            {
                waterMeter=MossWater.Meter.Lookup(gameObject);
                if(waterMeter!=null) waterMeter.value=water;
            }
            energy=a.Calories.Lookup(gameObject);
            // Clamp excess saved reserves before subscriptions. Do not grant a free refill.
            float limit=species.CapacityFor(baby)*1000f;
            if(energy.value>limit)energy.value=limit;
            energy.OnDelta+=OnEnergyDelta;
            wild=a.Wildness.Lookup(gameObject);
            lastAge=age.value;
            mood=gameObject.GetAttributes().Add(Db.Get().CritterAttributes.Happiness);
            anim=GetComponent<KBatchedAnimController>();
            stomach=gameObject.GetSMI<CreatureCalorieMonitor.Instance>();
            FinishChargeMeal();
            SlimeDigestion.Clean(stomach?.stomach);
            PreferredMeal.Sync(gameObject,preferredKcal);
            string comfortName=species.Bubble ? SlimeText.Pick("泡泡浴","Bubble Bath") : species.Key=="Mossy" ? SlimeText.Pick("叶绿素","Chlorophyll") :
                species.Key=="Smooth" ? SlimeText.Pick("金属美餐","Metallic Treat") :
                species.Key=="Firefly" ? SlimeText.Pick("沐浴强光","Basking in Light") :
                species.Key=="Gamma" ? SlimeText.Pick("辐射充沛","Abundant Radiation") :
                species.IsPudding ? SlimeText.Pick("冰凉可口","Chilled to Perfection") : species.Cold ? SlimeText.Pick("适宜的低温","Comfortably Cold") : SlimeText.Pick("水润","Hydrated");
            environmentBonus=new AttributeModifier(mood.Id,species.Bubble?2:1,comfortName);
            if(species.Key=="Mossy" || species.Key=="Smooth" || species.Key=="Firefly" || species.Key=="Gamma")
            {
                if(!comfortItems.TryGetValue(species.Key,out comfortItem))
                {
                    string tip=species.Key=="Mossy" ? SlimeText.Pick("光照达到 200 勒克斯。","At least 200 lux.") :
                        species.Key=="Firefly" ? SlimeText.Pick("白天光照达到 1,500 勒克斯。","At least 1,500 lux during daytime.") :
                        species.Key=="Gamma" ? SlimeText.Pick("辐射达到 500 rad/周期。","At least 500 rads per cycle.") :
                        SlimeText.Pick("体内尚有优质精炼金属提供的热量。","Calories from refined metals remain.");
                    comfortItems[species.Key]=comfortItem=new StatusItem("PuddingComfort"+species.Key,comfortName,
                        tip+SlimeText.Pick("幸福度 +1。"," +1 Happiness."),"",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                }
            }
            Subscribe((int)GameHashes.CaloriesConsumed,OnMeal);
            Subscribe((int)GameHashes.SpawnedFrom,OnMature);
            Subscribe((int)GameHashes.DeathAnimComplete,FinishDeath);
            if(!baby)
            {
                Subscribe((int)GameHashes.LayEgg,OnLaid);
                if(species.Creeper)GetComponent<ChoreConsumer>().AddBehaviourPrecondition(BurstTrip.Work,
                    x=>((SlimeLife)x).BurstGoal>=0,this);
                GetComponent<ChoreConsumer>().AddBehaviourPrecondition(SlimeFactory.Split,
                    o => ((SlimeLife)o).Splitting,this);
            }
            if(species.Lightning){
                var consumer=GetComponent<ChoreConsumer>();
                consumer.AddBehaviourPrecondition(LightningTask.Charge,x=>((SlimeLife)x).PlanPower(true),this);
                consumer.AddBehaviourPrecondition(LightningTask.Work,x=>((SlimeLife)x).PlanPower(false),this);
            }
            if(species.Ultimate) SetupUltimate();
            if(species.Experiment) UpdateHungerFace();
            if(!baby && species.Key=="BlazingSteel")
                GetComponent<ChoreConsumer>().AddBehaviourPrecondition(SlimeSmelt.WorkTag,
                    o=>((SlimeLife)o).ForgeTask,this);
            if(species.Key=="Resin" || species.Key=="Mossy")
                GetComponent<ChoreConsumer>().AddBehaviourPrecondition(SlimeInhale.WorkTag,
                    o=>((SlimeLife)o).CanSeekLiquid,this);
            if (Splitting) EnterSplit();
            if (stomach!=null) stomach.deltaCalorieMetabolismModifier.SetValue(Splitting?1f:0f);
            if(species.SeeksMoisture)
            {
                GetComponent<ChoreConsumer>().AddBehaviourPrecondition(VisitPool.Work,o=>((SlimeLife)o).CanVisit,this);
                scanPool=(Grid.PosToCell(gameObject)%23)*.1f;
            }
            RefreshMood(0);
            InstallStatus();
        }
        [System.Runtime.Serialization.OnSerializing]
        private void SnapshotClip()
        {
            if(anim==null || paid) return;
            if(deathStarted) deathElapsed=anim.GetElapsedTime();
            else if(Venting && anim.CurrentAnim!=null && anim.CurrentAnim.name=="poop") ventElapsed=anim.GetElapsedTime();
            else if(Splitting && anim.CurrentAnim!=null && anim.CurrentAnim.name=="split_loop")
                loopElapsed=anim.GetElapsedTime();
        }
        protected override void OnCleanUp()
        {
            if(IsElectric)StopPower();
            ClearSplitBubble();
            if(energy!=null) energy.OnDelta-=OnEnergyDelta;
            base.OnCleanUp();
        }
        private void OnEnergyDelta(float calories)
        {
            if(calories<0 && oreFuel+richFuel>0)
            {
                float scale=Math.Max(0,1+calories/1000f/(oreFuel+richFuel));
                oreFuel*=scale; richFuel*=scale;
            }
            if(metalKcal>0 && !payingForEgg && !Splitting) metalKcal=MealPreference.Spend(metalKcal,calories);
            if(!payingForEgg && !Splitting) PreferredMeal.Spend(gameObject,ref preferredKcal,calories);
        }

        private void OnMature(object data)
        {
            var child=(data as GameObject)?.GetComponent<SlimeLife>();
            if(child==null || !child.baby) return;
            // BabyMonitor copies the amounts (including age) just before SpawnedFrom.
            SlimeDigestion.Mature(child.stomach?.stomach,stomach?.stomach);
            lastAge=age.value;
            lightningDay=child.lightningDay;grumpy=child.grumpy;
            if(child.PopCharged && species.Key=="Pop")popCharged=true;
            metalKcal=child.metalKcal;
            preferredKcal=child.preferredKcal;
            PreferredMeal.Sync(gameObject,preferredKcal);
            if(species.Ultimate) InheritUltimate(child);
            moistFor=child.moistFor;
            richFor=child.richFor;
            water=child.water;
            if(waterMeter!=null) waterMeter.value=water;
            oreFuel=child.oreFuel;
            richFuel=child.richFuel;
            // Settle any last juvenile meal before adult batches can start.
            if(species.Key=="BlazingSteel") child.FinishJuvenileIron(Grid.PosToCell(gameObject));
            RefreshMood(0);
        }
        private void OnMeal(object data)
        {
            if(!(data is Boxed<CreatureCalorieMonitor.CaloriesConsumedEvent> evt)) return;
            var meal=evt.value;
            Meal(meal.tag.Name,meal.calories/1000f);
            if(species.Bubble && !baby && meal.tag.Name=="Polypropylene")GetComponent<BubbleFlight>()?.Feed(meal.calories/25000f);
            if(species.Key=="Smooth" && Comfort.Refined(meal.tag.Name))
                metalKcal=MealPreference.Credit(metalKcal,true,meal.calories);
            if(meal.calories>0 && preferredKcal<=0 && species.Prefers(meal.tag.Name)) GetComponent<Delight>().Request();
            PreferredMeal.Credit(gameObject,ref preferredKcal,species.Prefers(meal.tag.Name),meal.calories);
        }
        private void OnLaid(object data)
        {
            // LayEgg fires only after vanilla has instantiated the chosen egg.
            if(data is GameObject egg && Species.Lookup(egg.PrefabID().Name)!=null)
            {
                payingForEgg=true;
                try { energy.ApplyDelta(-species.EggCost*1000); }
                finally { payingForEgg=false; }
                egg.GetComponent<PrimaryElement>().Temperature=GetComponent<PrimaryElement>().Temperature;
            }
        }
        private static StatusItem hydrated, dry, bathed, needsBath, resinDry, resinWet, resinRich;
        private Guid moistureStatus;
        private bool specialReady, specialKnown;
        private void ShowMoisture(bool active)
        {
            if(species.Bubble && bathed==null)
            {
                bathed=new StatusItem("PuddingBubbleBath",SlimeText.Pick("泡泡浴","Bubble Bath"),"","",StatusItem.IconType.Info,
                    NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                bathed.resolveTooltipCallback=(_,obj)=>SlimeText.Fmt("幸福度 +2。泡泡浴效果剩余 {0} 秒。","Happiness +2. Bubble Bath lasts another {0} s.",Math.Ceiling(((SlimeLife)obj).moistFor));
                needsBath=new StatusItem("PuddingNeedsBath",SlimeText.Pick("想洗泡泡浴","Wants a Bubble Bath"),"","",StatusItem.IconType.Info,
                    NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                needsBath.resolveTooltipCallback=(_,obj)=>SlimeText.Pick("寻找单格达到满格质量 35% 的浓缩营养液。泡澡后幸福度 +2，持续 1 周期。","Seeks a tile at least 35% full of Concentrated Nutrient Solution. Bathing grants +2 Happiness for 1 cycle.");
            }
            if(species.Key=="Resin" && resinDry==null){
                resinDry=new StatusItem("PuddingResinDry",SlimeText.Pick("未水润","Dry"),SlimeEggGuide.ResinBath,"",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                resinWet=new StatusItem("PuddingResinWet",SlimeText.Pick("初级水润","Basic Hydration"),"","",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                resinRich=new StatusItem("PuddingResinRich",SlimeText.Pick("高级水润","Advanced Hydration"),"","",StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                resinWet.resolveTooltipCallback=(_,obj)=>SlimeText.Fmt("幸福度 +1。初级水润剩余 {0} 秒。","Happiness +1. Basic Hydration lasts another {0} s.",Math.Ceiling(((SlimeLife)obj).moistFor));
                resinRich.resolveTooltipCallback=(_,obj)=>SlimeText.Fmt("幸福度 +2。高级水润剩余 {0} 秒。","Happiness +2. Advanced Hydration lasts another {0} s.",Math.Ceiling(((SlimeLife)obj).richFor))+"\n"+SlimeEggGuide.BubbleHint;
            }
            if(species.Key!="Resin" && !species.Bubble && hydrated==null)
            {
                hydrated=new StatusItem("PuddingHydrated",SlimeText.Pick("水润","Hydrated"),"", "",StatusItem.IconType.Info,
                    NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                hydrated.resolveTooltipCallback=(_,obj)=>SlimeText.Pick("幸福度 +1。离开水面后剩余 ","Happiness +1. Remaining after leaving water  ")+Math.Ceiling(((SlimeLife)obj).moistFor)+SlimeText.Pick(" 秒。"," s.");
                dry=new StatusItem("PuddingDry",SlimeText.Pick("未水润","Dry"),"","",StatusItem.IconType.Info,
                    NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                dry.resolveTooltipCallback=(_,obj)=>SlimeText.Pick("会主动寻找附近单格超过 ","Seeks a nearby tile containing more than ")+(((SlimeLife)obj).species.Key=="Tidal"?SlimeText.Pick("385 kg 的盐水","385 kg of Salt Water"):SlimeText.Pick("350 kg 的清水","350 kg of Water"))+SlimeText.Pick("。接触后幸福度 +1，持续 1 周期。",". Contact grants 1 Happiness for 1 cycle.");
            }
            var select=GetComponent<KSelectable>();
            if(moistureStatus!=Guid.Empty) select.RemoveStatusItem(moistureStatus);
            moistureStatus=select.AddStatusItem(species.Key=="Resin"?(ResinBonus==2?resinRich:active?resinWet:resinDry):species.Bubble?(active?bathed:needsBath):(active?hydrated:dry),this);
        }
        private void RefreshMood(float dt)
        {
            bool good;
            if(species.IsPudding)
            {
                int cell=Grid.PosToCell(gameObject);
                good=Grid.IsValidCell(cell) && Species.CoolDessert(Grid.Temperature[cell]);
            }
            else if(species.IsCat){
                float k=GetComponent<PrimaryElement>().Temperature;
                good=k>=258.15f && k<=273.15f;
            }
            else if(species.Cold) good=Rules.FrostComfort(GetComponent<PrimaryElement>().Temperature);
            else if(species.Key=="Smooth") good=metalKcal>0;
            else if(species.Key=="Mossy" || species.Key=="Firefly" || species.Key=="Gamma")
            {
                int cell=Grid.PosToCell(gameObject);
                good=Grid.IsValidCell(cell) && (species.Key=="Mossy" ? Comfort.Chlorophyll(Grid.LightIntensity[cell]) :
                    species.Key=="Firefly" ? Comfort.Bright(Grid.LightIntensity[cell],GameClock.Instance.IsNighttime()) :
                    Comfort.Irradiated(Grid.Radiation[cell]));
            }
            else if(species.SeeksMoisture)
            {
                TickMoisture(dt);
                good=moistFor>0 || richFor>0;
                if(species.Key=="Resin" && ResinBonus!=lastResinBonus){
                    lastResinBonus=ResinBonus;
                    environmentBonus.SetValue(ResinBonus);
                    ShowMoisture(good);
                }
                else if(moistureStatus==Guid.Empty || good!=hasEnvironment) ShowMoisture(good);
            }
            else return;
            if(dt>0 && good && (!hasEnvironment || refillBath) && !Held && !Splitting) GetComponent<Delight>().Request();
            if(comfortItem!=null && good!=hasEnvironment)
                comfortStatus=GetComponent<KSelectable>().ToggleStatusItem(comfortItem,comfortStatus,good);
            Toggle(ref hasEnvironment,good,environmentBonus);
        }

        private void SpecialReaction()
        {
            bool ready;
            switch(species.Key)
            {
                case "Mossy": ready=water>170;break;
                case "Firefly": ready=!GameClock.Instance.IsNighttime() && Grid.LightIntensity[Grid.PosToCell(gameObject)]>=Comfort.DayLux;break;
                case "Gamma": ready=oreFuel+richFuel>0;break;
                case "BlazingSteel": ready=ForgeReady;break;
                case "Resin": ready=Thriving;break;
                case "Starlight": ready=sunny;break;
                default:return;
            }
            if(specialKnown && !specialReady && ready) GetComponent<Delight>().Request();
            specialKnown=true;
            specialReady=ready;
        }
        private void Toggle(ref bool current,bool next,AttributeModifier mod)
        {
            if(next==current) return;
            current=next;
            if(next) mood.Add(mod); else mood.Remove(mod);
        }
        public void Sim200ms(float dt)
        {
            if(paid) return;
            if(Splitting) UpdateSplitBubble();
            if(deathStarted) return;
            if(!tameRecorded && !Wild)
            {
                tameRecorded=true;
                SlimeGoal.Record(Milestone.Tame);
            }
            RefreshMood(dt);
            if(popCharged && species.Key=="Pop" && !Held && !Splitting && ReplaceChargedPop())return;
            if(species.Creeper && TickPop(dt))return;
            if(!baby)TickRanchCall(dt);
            if(species.Lightning) TickLightning(dt);
            if(species.Ultimate)
            {
                TickUltimate(dt);
                if(species.Experiment) UpdateHungerFace();
            }
            else if(!Splitting && !Held) Adapt(dt);
            if(!Splitting && !Held && Grid.IsValidCell(Grid.PosToCell(gameObject))) SpecialReaction();
            if(baby) return;
            if(!Splitting || nutritionStatus!=Guid.Empty)
            {
                var fertility=Db.Get().Amounts.Fertility.Lookup(gameObject);
                bool blocked=CanBreed && !CanPay && fertility!=null && fertility.value>=fertility.GetMax();
                if(blocked!=(nutritionStatus!=Guid.Empty))
                    nutritionStatus=GetComponent<KSelectable>().ToggleStatusItem(species.Lightning?waitForCharge:waitForNutrition,nutritionStatus,blocked);
            }
            if(Splitting || !species.SplitsAtOldAge) return;
            float years=age.value;
            float happiness=mood.GetTotalValue();
            // Integrate actual age deltas, clipping to the adult interval. Never credit pre-spawn time.
            if (!species.Ultimate && happiness>=1 && years>lastAge)
                happySeconds+=Math.Max(0d, Math.Min(species.Life-1d,years)-Math.Max(5d,lastAge))*Rules.Cycle;
            lastAge=years;
            phase=Rules.Advance(phase,years,species.Life,Wild,happiness,happySeconds,energy.value/1000f,Held,ref locked,
                species.FirstMeal,years>=species.Life-1 && SplitConfined);
            if(Splitting) EnterSplit();
        }

        private void EnterSplit()
        {
            if(species.Lightning)StopPower();
            var capture=GetComponent<Capturable>();
            if(capture!=null){ capture.allowCapture=false; if(capture.IsMarkedForCapture) capture.MarkForCapture(false); }
            var move=GetComponent<Movable>();
            if(move!=null)
            {
                if(move.IsMarkedForMove) move.ClearMove();
                move.tagRequiredForMove=TagManager.Create("PuddingBlockedUntilDeath");
            }
            GetComponent<Navigator>().Stop(false,false);
            gameObject.AddTag(GameTags.Creatures.PausedHunger);
            gameObject.AddTag(GameTags.Creatures.PausedReproduction);
            gameObject.AddTag(SlimeFactory.Split);
            UpdateSplitBubble();
            if(stomach!=null) stomach.deltaCalorieMetabolismModifier.SetValue(1);
            Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }
        internal void ResumeLoop()
        {
            if(Splitting && !deathStarted && loopElapsed>0)
            {
                anim.SetElapsedTime(loopElapsed);
                loopElapsed=0;
            }
        }
        internal void OldAge()
        {
            // The ultimate-species fallback must not bypass the start check.
            // A running split is already committed, even after loading a save.
            if(!deathStarted && !paid && !baby && species.Ultimate && !Splitting &&
                Rules.CanBeginSplit(Happiness,SplitConfined))
            {
                phase=Phase.Splitting;
                locked=1;
            }
            if(!deathStarted && !paid && Splitting) pendingNatural=true;
        }
        internal bool StartDeath()
        {
            deathStarted=true;
            if(species.Experiment) UpdateHungerFace();
            if(species.Ultimate) StopUltimate();
            if(pendingNatural) anim.Play("split_pst");
            else anim.Play("death");
            if(deathElapsed>0) anim.SetElapsedTime(deathElapsed);
            UpdateSplitBubble();
            return false;
        }
        private void FinishDeath(object unused)
        {
            if(paid) return;
            paid=true;
            ClearSplitBubble();
            var loot=species.Remains(baby,pendingNatural,phase,locked);
            var pos=transform.GetPosition();
            float temperature=GetComponent<PrimaryElement>().Temperature;
            int index=0;
            GameObject Spawn(string id,float kg)
            {
                GameObject product=Goods.Drop(id,pos,kg,temperature);
                if(loot.Eggs>0)
                {
                    float x=Mathf.Lerp(-1.45f,1.45f,index++/(float)(loot.Eggs+1));
                    if(GameComps.Fallers.Has(product)) GameComps.Fallers.Remove(product);
                    GameComps.Fallers.Add(product,new Vector2(x,UnityEngine.Random.Range(1.4f,2.2f)));
                }
                return product;
            }
            if(loot.Gel>0)Spawn(Goods.DeathGel(species),loot.Gel);
            for(int i=0;i<loot.Eggs;i++)
            {
                var egg=Spawn(species.Egg,Rules.EggMass);
                Db.Get().Amounts.Wildness.Copy(egg,gameObject);
            }
            if(loot.Core>0) Spawn(species.Core,loot.Core);
        }
    }
}
