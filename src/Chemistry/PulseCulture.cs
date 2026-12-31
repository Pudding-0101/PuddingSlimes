using System.Collections.Generic;
using KSerialization;
using Klei.AI;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // The native recipe queue counts finished crystals. Only the live crystal
    // owns its failed attempts. Partial work survives a power loss or save.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PulseCulture:KMonoBehaviour,ISaveLoadable
    {
        [Serialize] bool ordered; // Old one-shot switch, consumed once on load.
        [Serialize] int ticks;
        [SerializeField] Storage slot,fuel;
        PulseFabricator reactor;
        ComplexRecipe recipe;
        Operational power;
        KBatchedAnimController view;
        AttributeModifier preserve;
        AmountInstance viability;
        bool available;
        static StatusItem status;
        bool Requested=>recipe!=null && reactor.IsRecipeQueued(recipe);

        // Retain both storage components in their original order for old saves.
        // Neither has a second delivery controller. All fetches use inStorage.
        internal void Install()
        {
            slot=Bin(PopTrial.Input,Rules.EggMass);
            fuel=Bin(PopTrial.Token,PopTrial.AttemptKg);
        }

        Storage Bin(Tag material,float kg)
        {
            var bin=ChemLayouts.Bin(gameObject,kg);
            bin.storageFilters=new List<Tag>{material};
            bin.allowItemRemoval=false;
            return bin;
        }

        internal void Bind(PulseFabricator target)
        {
            reactor=target;
            recipe=reactor.GetRecipe(PulseOrder.Culture.Id);
            bool migrate=ordered && recipe!=null && !Requested;
            ordered=false;
            if(migrate || Requested){
                if(slot.items.Count>0)slot.Transfer(reactor.inStorage);
                if(fuel.items.Count>0)fuel.Transfer(reactor.inStorage);
                if(migrate)reactor.SetRecipeQueueCount(recipe,1);
                reactor.SetQueueDirty();
            }else{
                ticks=0;
                if(slot.items.Count>0)slot.DropAll();
                if(fuel.items.Count>0)fuel.DropAll();
            }
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            power=GetComponent<Operational>();
            view=GetComponent<KBatchedAnimController>();
            available=Assets.TryGetPrefab(PopTrial.Input)!=null && Assets.TryGetPrefab(PopTrial.Output)!=null;
            preserve=new AttributeModifier(Db.Get().Amounts.Viability.deltaAttribute.Id,1f/60f,
                Pick("晶体保育","Crystal Preservation"));
            TrialFacilities.Status(gameObject,ref status,"PuddingPulseCulture",Pick("晶体培养","Crystal culture"),
                PulseMenu.Instructions,(_,obj)=>((PulseCulture)obj).Describe(),this);
        }

        void Keep(GameObject egg)
        {
            var next=egg==null?null:Db.Get().Amounts.Viability.Lookup(egg);
            if(viability==next)return;
            if(viability!=null)viability.deltaAttribute.Remove(preserve);
            viability=next;
            if(next!=null)next.deltaAttribute.Add(preserve);
        }
        protected override void OnCleanUp()
        {
            Keep(null);
            base.OnCleanUp();
        }

        internal bool Ready(Storage input)
        {
            if(!available || input.GetAmountAvailable(PopTrial.Token)<PopTrial.AttemptKg)return false;
            var egg=input.FindFirst(PopTrial.Input);
            return egg!=null && egg.GetComponent<PopProgress>()!=null && egg.GetComponent<PrimaryElement>().Units==1;
        }

        internal void RefreshInput()
        {
            var egg=Requested?reactor.inStorage.FindFirst(PopTrial.Input):null;
            Keep(egg);
            if(!egg)ticks=0;
        }

        internal string Describe()
        {
            if(!available || recipe==null)return Pick("晶体不可用","Crystal unavailable");
            if(!Requested)return Pick("未安排晶体培养","No crystal culture queued");
            var egg=reactor.inStorage.FindFirst(PopTrial.Input);
            if(!egg)return Pick("等待炽钢史莱姆晶体","Waiting for a Blazing Steel Slime Crystal");
            var saved=egg.GetComponent<PopProgress>();
            if(!saved)return Pick("晶体不可用","Crystal unavailable");
            float kg=reactor.inStorage.GetAmountAvailable(PopTrial.Token);
            string phase=kg<PopTrial.AttemptKg?Pick("TNT 不足，已暂停培养","Culture paused · Not enough TNT"):
                !power.IsOperational?Pick("培养暂停","Culture paused"):
                !PulseFabricator.IsCulture(reactor.CurrentWorkingOrder)?Pick("等待培养","Culture queued"):
                Pick("培养中","Culturing");
            return phase+Fmt(" · 本轮 {0:0}% · 成功率 {1}%\n已失败 {2} 次 · TNT {3:0.##} / {4} kg",
                " · {0:0}% complete · {1}% chance\n{2} failed attempts · TNT {3:0.##} / {4} kg",
                100f*ticks/PopTrial.Ticks,PopTrial.Chance(saved.failures),saved.failures,kg,PulseCultureSupply.ReserveKg);
        }

        void Pose(bool running)
        {
            if(ticks==0 && !running){
                CellarBuildings.Play(gameObject,power.IsOperational?"idle":"off");
                return;
            }
            // Each cycle is 72 frames at 24 fps. Seek after a save or a power interruption.
            float speed=running?3f/PopTrial.Seconds:0f;
            if(view.CurrentAnim?.name!="pulse_blast" || view.GetPlaySpeed()!=speed || ticks==0){
                view.Play("pulse_blast",KAnim.PlayMode.Once,speed);
                view.SetPositionPercent((float)ticks/PopTrial.Ticks);
            }
        }

        internal bool Tick()
        {
            var input=reactor.inStorage;
            var egg=input.FindFirst(PopTrial.Input);
            var state=egg?egg.GetComponent<PopProgress>():null;
            bool loaded=state!=null && egg.GetComponent<PrimaryElement>().Units==1;
            float kg=input.GetAmountAvailable(PopTrial.Token);
            bool run=loaded && power.IsOperational && kg>=PopTrial.AttemptKg;
            bool success=false;
            if(PopTrial.Advance(ref ticks,Requested,loaded,run && power.IsActive,kg)){
                run=false;
                input.ConsumeAndGetDisease(PopTrial.Token,PopTrial.AttemptKg,out float spent,out _,out float temperature);
                reactor.SetQueueDirty();
                if(spent==PopTrial.AttemptKg)
                    success=PopTrial.Settle(ref state.failures,spent,UnityEngine.Random.Range(0,100));
                else if(spent>0)
                    Goods.Drop(PopTrial.Token,transform.GetPosition(),spent,temperature);
            }
            if(power.IsActive!=run)power.SetActive(run);
            reactor.OrderProgress=(float)ticks/PopTrial.Ticks;
            Pose(run);
            return success;
        }

        internal GameObject DropCrystal()
        {
            var egg=reactor.inStorage.FindFirst(PopTrial.Input);
            Keep(null);
            float kelvin=egg.GetComponent<PrimaryElement>().Temperature;
            float? wild=Db.Get().Amounts.Wildness.Lookup(egg)?.value;
            reactor.inStorage.ConsumeIgnoringDisease(egg);
            var result=Goods.Drop(PopTrial.Output,transform.GetPosition()+reactor.outputOffset,Rules.EggMass,kelvin);
            var next=Db.Get().Amounts.Wildness.Lookup(result);
            if(wild.HasValue && next!=null)next.value=wild.Value;
            return result;
        }
    }
}
