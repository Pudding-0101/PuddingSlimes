using System;
using System.Collections.Generic;
using System.IO;
using Database;
using HarmonyLib;
using KSerialization;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    [EntityConfigOrder(2)]
    public sealed class QueenConfig : IEntityConfig
    {
        public const string ID="PuddingQueenSlime";
        public GameObject CreatePrefab() => PrincessConfig.Make(true,ID,SlimeText.Pick("史莱姆皇后","Slime Queen"),
            SlimeText.Pick("她循着公主的声音，跨过时空裂缝来到了这里。她只吃缤纷果冻，食量是公主的四倍。储能超过 85% 且幸福度至少为 10 时，每累计 5 周期产出 1 枚彩虹核心。","She followed her daughter's voice through the Temporal Tear. She eats only Rainbow Jelly, four times as much as the Princess. With over 85% energy and at least 10 Happiness, she produces one Rainbow Core every 5 cycles."),
            "pudding_queen_slime_kanim");
        public void OnPrefabInit(GameObject go) => go.GetAttributes().Add(Db.Get().Attributes.MaxUnderwaterTravelCost);
        public void OnSpawn(GameObject go) {}
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class QueenCare : KMonoBehaviour,ISim1000ms
    {
        [Serialize] private bool tame;
        [Serialize] private float crownSeconds;
        private bool tameNoted;
        private AmountInstance wild,energy;
        private AttributeInstance mood;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            var db=Db.Get();
            wild=db.Amounts.Wildness.Lookup(gameObject);
            energy=db.Amounts.Calories.Lookup(gameObject);
            mood=gameObject.GetAttributes().Add(db.CritterAttributes.Happiness);
        }
        internal bool Ready => energy!=null && mood!=null;
        internal float CoreFraction => Mathf.Clamp01(crownSeconds/QueenProduction.Duration);
        private QueenProduction.Pause Pause => QueenProduction.Reasons(RoyalActor.Free(gameObject),
            energy.value,energy.GetMax(),mood.GetTotalValue());
        internal string ProgressLine => QueenProduction.Label(crownSeconds,Pause);
        internal string CoreTooltip()
        {
            if(this==null || !Ready) return "";
            var pause=Pause;
            float capacity=energy.GetMax();
            string info=(SlimeText.English ? $"Rainbow Core   {crownSeconds:N0} / {QueenProduction.Duration:N0} s\n" : $"彩虹核心　{crownSeconds:N0} / {QueenProduction.Duration:N0} 秒\n")+
                (SlimeText.English ? $"Produces 1 Core (10 kg) every 5 active cycles. {Math.Ceiling(QueenProduction.Duration-crownSeconds):N0} s remaining.\n" : $"每累计 5 周期产出 1 枚（10 kg），还需 {Math.Ceiling(QueenProduction.Duration-crownSeconds):N0} 秒。\n")+
                (SlimeText.English ? $"Energy {energy.value/1000f:N1} / {capacity/1000f:N0} kcal. Must exceed {capacity*QueenProduction.EnergyFraction/1000f:N0} kcal (85%).\n" : $"储能 {energy.value/1000f:N1} / {capacity/1000f:N0} 千卡，需超过 {capacity*QueenProduction.EnergyFraction/1000f:N0} 千卡（85%）。\n")+
                (SlimeText.English ? $"Happiness {mood.GetTotalValue():0.##}. Requires at least {QueenProduction.Happiness:0}." : $"幸福度 {mood.GetTotalValue():0.##}，需达到 {QueenProduction.Happiness:0}。")+
                (SlimeText.English ? $"\nRainbow Jelly bonus remaining for {GetComponent<PrincessCare>().PreferredKcal:N1} kcal." : $"\n缤纷果冻偏好热量 {GetComponent<PrincessCare>().PreferredKcal:N1} 千卡。");
            if(pause==QueenProduction.Pause.None) return info+SlimeText.Pick("\n条件已满足，正在生产。","\nAll conditions met. Producing a Core.");
            if((pause&QueenProduction.Pause.Unavailable)!=0) info+=SlimeText.Pick("\n皇后","\nThe Queen ")+RoyalActor.BlockReason(gameObject);
            if((pause&QueenProduction.Pause.LowEnergy)!=0) info+=SlimeText.Pick("\n储能不足，请提供缤纷果冻。","\nLow energy. Offer some Rainbow Jelly.");
            if((pause&QueenProduction.Pause.LowMood)!=0) info+=SlimeText.Pick("\n幸福度不足，请改善照料。","\nLow Happiness. Check the Queen's care.");
            return info+SlimeText.Pick("\n暂停期间保留进度。","\nProgress is saved while paused.");
        }
        public void Sim1000ms(float dt)
        {
            if(!tameNoted && (tame || wild.value<=0))
            {
                SlimeGoal.Record(Milestone.Tame);
                tameNoted=true;
            }
            if(wild.value<=0) tame=true;
            else if(tame) gameObject.GetSMI<WildnessMonitor.Instance>()?.Tame();
            if(QueenProduction.Advance(ref crownSeconds,dt,Pause))
                Goods.Drop("PuddingRainbowCore",transform.GetPosition(),10,GetComponent<PrimaryElement>().Temperature);
        }
    }

    internal sealed class FamilyRequirement : ColonyAchievementRequirement
    {
        public override bool Success() => SaveGame.Instance!=null &&
            SaveGame.Instance.GetComponent<RoyalReunion>()?.Finished==true;
        public override string GetProgress(bool complete) => complete && !FamilyAchievement.Playing
            ? SlimeText.Pick("跨越时空，母女终于再次相拥。","Across time and space, mother and daughter are together at last.") : SlimeAchievements.Unknown;
    }

    [HarmonyPatch(typeof(Db),nameof(Db.Initialize))]
    internal static class FamilyAchievement
    {
        internal const string Id="PuddingRoyalReunion";
        const string Icon="PuddingReunion";
        internal static string Title => SlimeText.Pick("母女团圆","A Family Reunited");
        internal static string Description => SlimeText.Pick("让公主与皇后在新的时空重逢，用一个拥抱结束漫长的等待。","Bring the Princess and the Queen together in a new timeline and end their long wait with a hug.");
        internal static bool Playing
        {
            get
            {
                var reunion=SaveGame.Instance!=null ? SaveGame.Instance.GetComponent<RoyalReunion>() : null;
                return reunion!=null && reunion.Met && !reunion.Finished;
            }
        }
        static void Postfix(Db __instance)
        {
            var list=__instance.ColonyAchievements;
            if(!DlcManager.IsExpansion1Active() || list==null) return;
            SlimeGoal.Register(__instance);
            if(list.TryGet(Id)==null)
            {
                list.Add(new ColonyAchievement(Id,string.Empty,Title,Description,false,
                    new List<ColonyAchievementRequirement>{new FamilyRequirement()},
                    icon:Icon,requiredDlcIds:DlcManager.EXPANSION1));
                Debug.Log("[PuddingSlimes] Registered colony achievement "+Id);
            }
            if(Assets.Sprites==null || Assets.GetSprite(Icon)!=null) return;
            try
            {
                string file=Path.Combine(Path.GetDirectoryName(PrincessCinema.DirectoryPath),Icon+".png");
                if(!File.Exists(file)) return;
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
                if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(file))) return;
                var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f));
                sprite.name=Icon;
                Assets.Sprites[Icon]=sprite;
            }
            catch(Exception e) {Debug.LogWarning("[PuddingSlimes] Reunion icon unavailable: "+e.Message);}
        }
    }

    [HarmonyPatch(typeof(SaveGame),"OnPrefabInit")]
    internal static class ReunionSave
    {
        static void Postfix(SaveGame __instance)
        {
            if(DlcManager.IsExpansion1Active()) __instance.gameObject.AddOrGet<RoyalReunion>();
        }
    }

    // Eligibility depends on contact, never on the actor’s origin.
    public sealed class RoyalActor : KMonoBehaviour
    {
        internal static readonly Tag Hold=TagManager.Create("PuddingRoyalEmbrace");
        private RoyalReunion reunion;
        internal bool Held {get;private set;}
        private KBatchedAnimController art;
        private Color32 original;
        internal static bool Free(GameObject g) => BlockReason(g)==null;
        internal static string BlockReason(GameObject g)
        {
            if(g==null || !g.activeInHierarchy) return SlimeText.Pick("尚未进入活动区域。","has yet to enter the active area.");
            if(g.HasTag(GameTags.Dead) || g.HasTag(GameTags.Dying) || g.HasTag(GameTags.Incapacitated))
                return SlimeText.Pick("已失去行动能力。","is incapacitated.");
            if(g.HasTag(GameTags.Stored)) return SlimeText.Pick("正在被搬运或收纳。","is being carried or stored.");
            if(g.HasTag(GameTags.Trapped) || g.HasTag(GameTags.Creatures.Bagged)) return SlimeText.Pick("被困或已被捆绑。","is trapped or trussed.");
            if(g.HasTag(GameTags.Creatures.Drowning)) return SlimeText.Pick("正在溺水。","is drowning.");
            if(g.HasTag(GameTags.Creatures.StunnedForCapture) || g.HasTag(GameTags.Creatures.StunnedBeingEaten))
                return SlimeText.Pick("正在被捕捉或捕食。","is being captured or eaten.");
            // CreatureFallMonitor.grounded registers Falling even on firm ground.
            // FallStates applies gravity during descent. ShouldFall also covers
            // the tick before that chore starts, including SlimeWaterFall rules.
            if(GameComps.Gravities.Has(g) || g.GetSMI<CreatureFallMonitor.Instance>()?.ShouldFall()==true)
                return SlimeText.Pick("正在坠落或脚下缺少支撑。","is falling or has no solid footing.");
            return null;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            reunion=SaveGame.Instance.GetComponent<RoyalReunion>();
            if(reunion) reunion.Register(this);
            art=GetComponent<KBatchedAnimController>();
            GetComponent<ChoreConsumer>().AddBehaviourPrecondition(Hold,x=>((RoyalActor)x).Held,this);
        }
        internal void StopForHug(bool faceLeft)
        {
            if(Held) return;
            Held=true;
            GetComponent<Navigator>().Stop(false,false);
            GetComponent<Facing>()?.SetFacing(faceLeft);
            gameObject.AddTag(Hold);
            Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
            original=art.TintColour;
            art.TintColour=new Color32(original.r,original.g,original.b,0);
        }
        internal void Release()
        {
            if(!Held) return;
            Held=false;
            if(art!=null && art.TintColour.a==0) art.TintColour=original;
            gameObject.RemoveTag(Hold);
            if(Game.Instance!=null && Game.BrainScheduler!=null)
                Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }
        protected override void OnCleanUp()
        {
            if(reunion) reunion.Unregister(this);
            base.OnCleanUp();
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class RoyalReunion : KMonoBehaviour,ISim200ms
    {
        const string Art="pudding_family_hug_kanim";
        [Serialize] private bool met;
        [Serialize] private float elapsed;
        [Serialize] private bool near,mirror;
        [Serialize] private Ref<KPrefabID> mother,daughter;
        private readonly List<RoyalActor> queens=new List<RoyalActor>();
        private readonly List<RoyalActor> princesses=new List<RoyalActor>();
        private RoyalActor activeQueen,activePrincess;
        private bool reconciled,startedHere;
        private KBatchedAnimController scene;

        internal void Register(RoyalActor actor)
        {
            var actors=actor.gameObject.PrefabID()==QueenConfig.ID ? queens : princesses;
            if(!actors.Contains(actor)) actors.Add(actor);
            ObserveRoyals();
        }
        internal void Unregister(RoyalActor actor)
        {
            queens.Remove(actor);
            princesses.Remove(actor);
        }
        private bool FindPair()
        {
            if(met && (mother!=null || daughter!=null))
            {
                var q=mother?.Get();
                var p=daughter?.Get();
                activeQueen=q ? q.GetComponent<RoyalActor>() : null;
                activePrincess=p ? p.GetComponent<RoyalActor>() : null;
                return Contact(activeQueen,activePrincess);
            }
            foreach(var q in queens)
                foreach(var p in princesses)
                    if(Contact(q,p))
                    {
                        activeQueen=q;
                        activePrincess=p;
                        mother=new Ref<KPrefabID>(q.GetComponent<KPrefabID>());
                        daughter=new Ref<KPrefabID>(p.GetComponent<KPrefabID>());
                        return true;
                    }
            return false;
        }

        // Run after native status and research inventories have loaded. A purchased
        // tech alone is not evidence of a meeting (sandbox can research everything).
        private void Reconcile()
        {
            if(!Game.Instance || !Research.Instance || !SaveGame.Instance) return;
            var tracker=SaveGame.Instance.ColonyAchievementTracker;
            if(!tracker) return;
            if(!tracker.achievements.TryGetValue(FamilyAchievement.Id,out var status))
            {
                if(Db.Get().ColonyAchievements.TryGet(FamilyAchievement.Id)==null) return;
                status=new ColonyAchievementStatus(FamilyAchievement.Id);
                tracker.achievements.Add(FamilyAchievement.Id,status);
            }
            if(ReunionRules.RestoreMet(met,status.success))
            {
                met=true;
                elapsed=ReunionRules.Duration;
            }
            if(!met) {reconciled=true;return;}
            if(Finished && !status.success)
            {
                status.failed=false;
                Game.Instance.Trigger((int)GameHashes.CheckColonyAchievements);
            }
            if(!RoyalKnowledge.Open) RoyalKnowledge.OnReunion();
            reconciled=(!Finished || status.success) && RoyalKnowledge.Open;
        }

        internal bool Met=>met;
        internal bool Finished=>met && elapsed>=ReunionRules.Duration;
        private bool Contact(RoyalActor q,RoyalActor p)
        {
            if(!q || !p || !RoyalActor.Free(q.gameObject) || !RoyalActor.Free(p.gameObject)) return false;
            var a=q.transform.GetPosition();
            var b=p.transform.GetPosition();
            int ca=Grid.PosToCell(a),cb=Grid.PosToCell(b),world=q.GetMyWorldId();
            if(!Grid.IsValidCellInWorld(ca,world) || !Grid.IsValidCellInWorld(cb,world)) return false;
            if(!ReunionRules.Touching(world,p.GetMyWorldId(),a.x-b.x,a.y-b.y,
                Grid.CellRow(ca)==Grid.CellRow(cb))) return false;
            if(q.GetComponent<Health>().hitPoints<=0 || p.GetComponent<Health>().hitPoints<=0) return false;
            if(q.GetComponent<Navigator>().CurrentNavType!=NavType.Floor ||
               p.GetComponent<Navigator>().CurrentNavType!=NavType.Floor) return false;
            for(int c=Math.Min(ca,cb);c<=Math.Max(ca,cb);c++)
                if(Grid.Solid[c] || Grid.HasDoor[c]) return false;
            return true;
        }
        private void Play(RoyalActor q,RoyalActor p)
        {
            if(!Assets.TryGetAnim(Art,out _)) {Debug.LogWarning("[PuddingSlimes] Missing "+Art);End();return;}
            var center=(q.transform.GetPosition()+p.transform.GetPosition())*.5f;
            center.z=Grid.GetLayerZ(Grid.SceneLayer.Creatures);
            scene=FXHelpers.CreateEffect(Art,center,layer:Grid.SceneLayer.Creatures);
            scene.visibilityType=KAnimControllerBase.VisibilityType.OffscreenUpdate;
            scene.forceUseGameTime=true;
            scene.FlipX=mirror;
            scene.Play(near?"embrace_near":"embrace",KAnim.PlayMode.Once);
            scene.SetElapsedTime(elapsed);
            q.StopForHug(mirror);
            p.StopForHug(!mirror);
        }
        private void End()
        {
            elapsed=ReunionRules.Duration;
            ClearScene();
            reconciled=false;
            var tracker=SaveGame.Instance?.ColonyAchievementTracker;
            bool previous=tracker!=null && tracker.achievements.TryGetValue(FamilyAchievement.Id,out var status) && status.success;
            Reconcile();
            if(previous || !activeQueen) return;
            activeQueen.gameObject.AddOrGet<Notifier>().Add(new Notification(FamilyAchievement.Title,NotificationType.MessageImportant,
                (_,data)=>RoyalKnowledge.Open ? SlimeText.Pick("皇后向殖民地传授了皇族知识。现在可以建造史莱姆研究台了。","The Queen has shared Royal Knowledge with the colony. You can now build the Slime Research Station.") :
                SlimeText.Pick("公主终于见到了妈妈。","The Princess is finally back with her mother."),click_focus:activeQueen.transform,clear_on_click:true,show_dismiss_button:true));
        }
        private void ClearScene()
        {
            if(scene) Util.KDestroyGameObject(scene.gameObject);
            scene=null;
            if(activeQueen) activeQueen.Release();
            if(activePrincess) activePrincess.Release();
        }
        public void Sim200ms(float dt)
        {
            if(dt<=0 || !Game.Instance || !Research.Instance) return;
            if(!reconciled) Reconcile();
            CheckMilestones(dt);
            ObserveRoyals();
            if(!met && !reconciled) return;
            if(met && elapsed>=ReunionRules.Duration) return;
            if(startedHere && !scene) {End();return;}
            bool contact=scene ? Contact(activeQueen,activePrincess) : FindPair();
            var q=activeQueen;
            var p=activePrincess;
            var step=ReunionRules.Decide(met,elapsed,contact,scene!=null);
            if(step==ReunionRules.Step.Wait) return;
            if(step==ReunionRules.Step.Finish) {End();return;}
            if(step==ReunionRules.Step.Start)
            {
                float dx=p.transform.GetPosition().x-q.transform.GetPosition().x;
                mirror=dx<0;
                near=Math.Abs(dx)<.95f;
                met=true;
                reconciled=false;
            }
            if(step==ReunionRules.Step.Start || step==ReunionRules.Step.Resume)
            {
                startedHere=true;
                try { Play(q,p); }
                catch(Exception e) {End();Debug.LogWarning("[PuddingSlimes] Reunion animation: "+e);}
                if(step==ReunionRules.Step.Start && !Finished) Reconcile();
                return;
            }
            elapsed+=dt;
            if(elapsed>=ReunionRules.Duration-.001f) End();
        }
        protected override void OnCleanUp()
        {
            ClearScene();
            base.OnCleanUp();
        }
    }
}
