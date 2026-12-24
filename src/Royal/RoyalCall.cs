using Klei.AI;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class RoyalCall : KMonoBehaviour, ISim200ms
    {
        internal static readonly Tag Request=TagManager.Create("PuddingPrincessRequest");
        [Serialize] private bool tame;
        [Serialize] private int affinity;
        // Old saves store whole points in affinity. Preserve that field and add 0..9 tenths.
        [Serialize] private int affinityRemainder;
        [Serialize] private int lastCycle=-1;
        [Serialize] private int coreKgToday=-1;
        // 0.3.9 stored a pending fetch and user selection. Never reissue that order.
        [Serialize] private bool requested;
        [Serialize] private int choice;
        private Storage oldBox;
        private AmountInstance wild,energy;
        private static StatusItem progress;
        private bool showing,storyActor;
        private bool Free => !gameObject.HasTag(GameTags.Stored) && !gameObject.HasTag(GameTags.Trapped) &&
            !gameObject.HasTag(GameTags.Creatures.Bagged) && !gameObject.HasTag(GameTags.Dead);
        internal int EatenToday => RoyalGift.Eaten(GameClock.Instance.GetCycle(),lastCycle,coreKgToday);
        private bool CanEatCore => RoyalGift.Eligible(tame,Free,affinity,EatenToday);
        private bool WantsAttention => Free && tame && (core!=null || booth!=null);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            storyActor=GetComponent<PrincessCare>().StoryActor;
            oldBox=GetComponent<Storage>();
            if(requested || choice!=0) { requested=false; choice=0; }
            wild=Db.Get().Amounts.Wildness.Lookup(gameObject);
            energy=Db.Get().Amounts.Calories.Lookup(gameObject);
            GetComponent<ChoreConsumer>().AddBehaviourPrecondition(Request,x=>((RoyalCall)x).WantsAttention,this);
            Subscribe((int)GameHashes.DeathAnimComplete,_=>{ StopCall(); ClearCore(); Refund(); });
            if(progress==null)
            {
                progress=new StatusItem("PuddingRoyalTrust",SlimeText.Pick("好感度","Affinity"),SlimeText.Pick("温顺后每次吃 1 kg 核心，每周期共可吃 10 kg。","Once tame, the Princess eats Cores in 1 kg bites, up to 10 kg per cycle."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                progress.resolveStringCallback=(s,o)=>((RoyalCall)o).Meter();
                progress.resolveTooltipCallback=(s,o)=>((RoyalCall)o).Hint();
            }
        }

        internal bool ShowAffinity => showing && tame;
        internal float AffinityFraction => Mathf.Clamp01(AffinityTenths/1000f);
        internal string Meter() => SlimeText.Pick("好感度 ","Affinity ")+RoyalGift.Points(AffinityTenths)+" / 100";
        internal string Hint() => SlimeText.Pick("今日核心 ","Cores this cycle ")+EatenToday+" / "+RoyalGift.DailyKg+" kg\n"+FeedingHint();
        private string FeedingHint()
        {
            if(!storyActor && affinity>=100) return SlimeText.Pick("好感度已满。沙盒生成的公主不会触发皇后航程。","Affinity is full. A Princess spawned in Sandbox Mode cannot summon the Queen.");
            if(storyActor)
            {
                if(SaveGame.Instance?.GetComponent<RoyalReunion>()?.Met==true) return SlimeText.Pick("母女已经团圆。","Mother and daughter are together again.");
                if(QueenFlight.Rescued) return SlimeText.Pick("妈妈已经获救，让她们在同一片地面上相见。","Mom is safe! Bring them together on the same level.");
                if(QueenFlight.Called) return SlimeText.Pick("已经和妈妈通过电话。","The Princess has spoken to her mother.");
                if(affinity>=100) return speaking ? SlimeText.Pick("正在和妈妈通话。","Talking to Mom.") :
                    booth!=null ? SlimeText.Pick("公主想请牧民帮她打电话。可提高星际电话亭的优先级。","The Princess needs a Rancher's help to call Mom. Try raising the priority of the Interstellar Phone Booth.") : SlimeText.Pick("请在同一小行星的养殖菜单中建造星际电话亭并接通电源。公主和复制人都要能走到。需要具备养殖技能的牧民。","Build and power an Interstellar Phone Booth under Ranching on this planetoid. Both the Princess and a Duplicant with the Ranching skill must be able to reach it.");
            }
            string note=storyActor ? "" : SlimeText.Pick("\n沙盒公主的好感度不影响剧情。","\nAffinity with a Sandbox Princess has no effect on the story.");
            if(EatenToday>=RoyalGift.DailyKg) return SlimeText.Pick("今日已达到核心摄入上限，下周期可继续。","The Princess has eaten her fill of Cores for this cycle.")+note;
            if(!Free) return SlimeText.Pick("恢复自由活动后才能吃核心。","The Princess needs to move freely before she can eat Cores.")+note;
            if(core!=null && portions.TryGetValue(core.KPrefabID.PrefabTag,out var gift))
                return (AtCore?SlimeText.Pick("准备吃","About to eat "):SlimeText.Pick("正在靠近","Approaching "))+core.gameObject.GetProperName()+
                    SlimeText.Pick("，吃下 1 kg 后好感度 +",". Eating 1 kg will increase Affinity by ")+RoyalGift.Points(gift.AwardTenths(AffinityTenths)-AffinityTenths)+SlimeText.Pick("。",".")+note;
            return SlimeText.Pick("今日还能吃 ","This cycle she can still eat ")+(RoyalGift.DailyKg-EatenToday)+SlimeText.Pick(" kg，每口 1 kg。请将核心放在可达的地面上。\n"," kg in 1 kg bites. Leave Cores on the ground within reach.\n")+
                SlimeText.Pick("每公斤好感度增量\n+0.2　初阶\n+0.5　中阶、荧光、纤维、金属化\n+1　高阶、核能、钢化、彩虹、塑料、高阶金属化\n+2　实验体、星辉\n不接受闪电核心。赠礼不补充热量。","Affinity per kg\n+0.2  Basic\n+0.5  Intermediate, Luminous, Fiber, Metallic\n+1  Advanced, Nuclear, Tempered, Rainbow, Plastic, Advanced Metallic\n+2  Experiment, Starlight\nLightning Cores are not accepted. Gifts provide no calories.")+note;
        }

        // Delay until world placement is valid. Partial old deliveries return as
        // actual debris, without granting trust or consuming the day's allowance.
        private void Refund()
        {
            if(oldBox==null) return;
            if(oldBox.items.Count>0) oldBox.DropAll();
            oldBox=null;
        }

        public void Sim200ms(float dt)
        {
            if(oldBox!=null && Free && Grid.IsValidCell(Grid.PosToCell(this))) Refund();
            if(!tame && wild.value>0) return;
            if(!showing) SlimeGoal.Record(Milestone.Tame);
            tame=true;
            if(wild.value>0) gameObject.GetSMI<WildnessMonitor.Instance>()?.Tame();
            if(!showing)
            {
                GetComponent<KSelectable>().AddStatusItem(progress,this);
                showing=true;
            }
            if(!Free)
            {
                ClearCore();
                StopCall();
                return;
            }
            if(affinity<100) SeekCore(dt);
            else if(storyActor && !eating) TelephoneStep(dt);
        }
        protected override void OnCleanUp()
        {
            speaking=false; // Do not queue hug_pst on a departing Princess.
            ClearCore();
            StopCall();
            base.OnCleanUp();
        }
    }
}
