using System;
using System.Collections.Generic;
using KSerialization;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class SlimeJoy : KMonoBehaviour, ISaveLoadable, ISim200ms
    {
        [Serialize] private float cooldown;
        [Serialize] private float remaining;
        private SlimeLife life;
        private SlimeHug reaction;
        private float idleCheck;
        private static StatusItem joyStatus;
        private static StatusItem puddingJoy;
        internal const string DessertHug="PuddingDessertHug";
        internal bool IsDessert => Species.Lookup(gameObject.PrefabID().Name)?.IsPudding==true;
        internal static void RegisterHug(Db db)
        {
            if(db.effects.TryGet(DessertHug)!=null)return;
            string title=SlimeText.Pick("布丁的拥抱","Pudding Hug");
            var effect=new Effect(DessertHug,title,SlimeText.Pick("像一小碗冰凉的布丁，让人精神振奋。","As refreshing as a little bowl of chilled pudding."),Rules.Cycle,true,true,false);
            foreach(var skill in db.Attributes.resources)
                if(skill.IsTrainable && skill.IsProfession)
                    effect.Add(new AttributeModifier(skill.Id,10,title));
            effect.Add(new AttributeModifier(db.Amounts.Stress.deltaAttribute.Id,-20f/Rules.Cycle,title));
            db.effects.Add(effect);
        }
        private Guid status;
        internal bool Available => remaining>0 && life.EligibleForJoy && !life.NeedsMeal;
        // An existing embrace must finish normally, including its single reward.
        internal bool CanStartHug => Available && !life.RanchBusy && !life.CommittedSteel && !life.BlocksHug;
        internal bool Seek => Available && !life.RanchBusy && ((Rules.Cycle-remaining)%180f)<60f &&
            (reaction==null || !reaction.IsReacting);
        internal bool KeepWaiting => Seek && !life.YieldHug;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            life=GetComponent<SlimeLife>();
            GetComponent<ChoreConsumer>().AddBehaviourPrecondition(GameTags.Creatures.WantsAHug,
                arg=>((SlimeJoy)arg).Seek,this);
            if(joyStatus==null) joyStatus=new StatusItem("PuddingJoy",SlimeText.Pick("雀跃","Overjoyed"),SlimeText.Pick("等待路过或同格空闲的复制人。成功拥抱后会送出一份礼物。","Waiting for a passing Duplicant or one idling on the same tile. Gives a gift after a successful hug."),"",
                StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
            if(puddingJoy==null) puddingJoy=new StatusItem("PuddingDessertJoy",SlimeText.Pick("雀跃","Overjoyed"),SlimeText.Pick("等待路过或同格空闲的复制人。拥抱后获得一个周期的「布丁的拥抱」。","Waiting for a passing Duplicant or one idling on the same tile. A hug grants Pudding Hug for 1 cycle."),"",
                StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
        }
        public void Sim200ms(float dt)
        {
            float slice=Mathf.Max(0,dt-cooldown);
            cooldown=Mathf.Max(0,cooldown-dt);
            if(remaining>0)
            {
                remaining=Mathf.Max(0,remaining-dt);
                if(life.Splitting) remaining=0;
            }
            else if(slice>0 && life.EligibleForJoy && life.Happiness>=8 &&
                    UnityEngine.Random.value<Rules.JoyProbability(life.Happiness,slice))
            {
                cooldown=remaining=Rules.Cycle;
            }
            if(remaining>0 && status==Guid.Empty) status=GetComponent<KSelectable>().AddStatusItem(IsDessert?puddingJoy:joyStatus,this);
            if(remaining<=0 && status!=Guid.Empty) status=GetComponent<KSelectable>().RemoveStatusItem(status);
            if(!Available) { Clear(); return; }
            if(life.RanchBusy) return;
            if(reaction==null)
            {
                reaction=new SlimeHug(gameObject,this);
                if(!Available) { Clear(); return; }
            }
            if(reaction.IsReacting || (idleCheck-=dt)>0f) return;
            idleCheck=1f;
            if(GetComponent<Navigator>().IsMoving()) return;
            int cell=Grid.PosToCell(gameObject);
            if(!Grid.IsValidCell(cell)) return;
            // Native transition polling never runs for a stationary duplicant.
            var live=Components.LiveMinionIdentities.Items;
            for(int i=0;i<live.Count;i++)
            {
                var id=live[i];
                if(id==null || Grid.PosToCell(id.gameObject)!=cell) continue;
                if(reaction.TryIdle(id.gameObject)) break;
            }
        }
        private void Clear()
        {
            var old=reaction;
            reaction=null;
            old?.Cleanup();
        }
        protected override void OnCleanUp() {Clear();base.OnCleanUp();}
        internal bool Finish()
        {
            if(!Available) return false;
            // Commit first: no pending item exists in the critter or in a save before this point.
            remaining=0;
            var s=Species.Lookup(gameObject.PrefabID().Name);
            if(s.IsPudding)return true;
            if(s.IsCat){
                Goods.Drop(Extras.Hat,transform.GetPosition(),1f,GetComponent<PrimaryElement>().Temperature);
                gameObject.GetSMI<AnimInterruptMonitor.Instance>()?.PlayAnim("gift");
                return true;
            }
            if(s.Key=="Mossy") Goods.Drop("BasicFabric",transform.GetPosition(),.1f,GetComponent<PrimaryElement>().Temperature);
            var choices=new List<Gift>();
            int total=0;
            foreach(var gift in Gift.Pool(s.Key))
            {
                if(!Enum.TryParse(gift.Material,out SimHashes hash)) continue;
                var element=ElementLoader.FindElementByHash(hash);
                if(element==null || !element.IsSolid) continue;
                var prefab=Assets.TryGetPrefab(element.tag);
                if(prefab==null || !Game.IsCorrectDlcActiveForCurrentSave(prefab.GetComponent<KPrefabID>())) continue;
                choices.Add(gift);
                total+=gift.Weight;
            }
            if(total>0)
            {
                var chosen=Gift.Pick(choices.ToArray(),UnityEngine.Random.Range(0,total));
                var element=ElementLoader.FindElementByHash((SimHashes)Enum.Parse(typeof(SimHashes),chosen.Material));
                Vector3 pos=transform.GetPosition();
                pos.z=Grid.GetLayerZ(Grid.SceneLayer.Ore);
                element.substance.SpawnResource(pos,chosen.Kg,GetComponent<PrimaryElement>().Temperature,byte.MaxValue,0);
            }
            gameObject.GetSMI<AnimInterruptMonitor.Instance>()?.PlayAnim("gift");
            return true;
        }
    }

    public sealed class JoyWait : GameStateMachine<JoyWait,JoyWait.Instance,IStateMachineTarget,JoyWait.Def>
    {
        public sealed class Def : BaseDef {}
        public new sealed class Instance : GameInstance
        {
            public Instance(Chore<Instance> chore,Def def) : base(chore,def)
            {
                chore.AddPrecondition(ChorePreconditions.instance.CheckBehaviourPrecondition,GameTags.Creatures.WantsAHug);
            }
        }
        public State seeking, waiting, done;
        public override void InitializeStates(out BaseState start)
        {
            start=seeking;
            seeking.MoveTo(SelectFloor,waiting,done)
                .Transition(done,s=>!s.GetComponent<SlimeJoy>().KeepWaiting,UpdateRate.SIM_200ms);
            waiting.PlayAnim("excited_loop",KAnim.PlayMode.Loop)
                .Transition(done,s=>!s.GetComponent<SlimeJoy>().KeepWaiting,UpdateRate.SIM_200ms);
            done.BehaviourComplete(GameTags.Creatures.WantsAHug);
        }
        private static int SelectFloor(Instance smi)
        {
            var q=PathFinderQueries.floorCellQuery.Reset(1,1);
            smi.GetComponent<Navigator>().RunQuery(q);
            int n=q.result_cells.Count;
            return n==0 ? Grid.PosToCell(smi.gameObject) : q.result_cells[UnityEngine.Random.Range(0,n)];
        }
    }
}
