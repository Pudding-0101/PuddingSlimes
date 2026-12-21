using System.Collections.Generic;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // Freight never shares a Storage with the booster sockets.
    public sealed partial class BionicCargo : KMonoBehaviour
    {
        private Storage hold;
        // The cargo is internal. Only the chassis and its intake effects travel.
        private readonly List<KAnimControllerBase> freightArt=new List<KAnimControllerBase>();
        private bool freightChanged=true;
        private BionicMotion motion;
        private BionicLeash leash;
        private BionicCharge battery;
        internal bool Loaded=>hold!=null && hold.items.Count>0;
        internal static bool Fits(float batch,float free)=>batch>0 && batch<=free;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            var stores=GetComponents<Storage>();
            hold=stores[1];
            hold.OnStorageChange+=FreightChanged;
            motion=GetComponent<BionicMotion>();
            leash=GetComponent<BionicLeash>();
            battery=GetComponent<BionicCharge>();
            Subscribe((int)GameHashes.RefreshUserMenu,Menu);
        }
        protected override void OnCleanUp()
        {
            if(hold!=null)hold.OnStorageChange-=FreightChanged;
            base.OnCleanUp();
        }
        private void FreightChanged(GameObject item)=>freightChanged=true;
        private void LateUpdate()
        {
            if(hold==null)return;
            // Storage.Hide covers normal inserts. Check for controllers re-enabled
            // after OnStore or loading. Never mask a released or transferred item.
            var items=hold.items;
            if(freightChanged || freightArt.Count!=items.Count){
                freightChanged=false;
                freightArt.Clear();
                foreach(var item in items)
                    freightArt.Add(item==null?null:item.GetComponent<KAnimControllerBase>());
            }
            for(int i=0;i<freightArt.Count;i++){
                var art=freightArt[i];
                if(art!=null && art.enabled && art.gameObject==items[i])art.enabled=false;
            }
        }
        private GameObject Absorb(GameObject item)=>hold.Store(item,hide_popups:true);
        // Small per-session sample, never log during planning or on movement ticks.
        static int farmReceipts,crusherReceipts;
        internal void TraceDelivery(GameObject target,Tag material,float before,float after,bool? fertilized)
        {
            if(fertilized.HasValue){
                if(farmReceipts>=6)return;
                farmReceipts++;
            }else{
                if(crusherReceipts>=4)return;
                crusherReceipts++;
            }
            Debug.Log($"[PuddingSlimes] Bionic delivery {material} -> {target.PrefabID()} cell={Grid.PosToCell(target)} kg={before:0.###}->{after:0.###}"+
                (fertilized.HasValue?" fertilized="+fertilized.Value:""));
        }
        private bool Ready=>battery.ReadyToMove && !motion.Busy && !leash.BlockWork && !gameObject.HasTag(GameTags.Stored);
        private void Menu(object data)
        {
            if(!Ready || FindTarget()==null) return;
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo("action_sweep",
                Pick("吸取清扫物","Collect Sweep Item"),Collect,
                tooltipText:Pick("吸取两格内已标记清扫且未被预订的整堆物品。","Collect one unreserved stack marked for sweeping within two cells.")));
        }
        internal float Carried=>hold==null?0:hold.MassStored();
        internal bool Full=>Loaded && FreeCapacity()<=0;
        internal string LoadLabel(){
            if(hold==null || battery==null || leash==null)return "";
            FreeCapacity();
            return Pick("载重 ","Cargo ")+Carried.ToString("0.##")+" / "+hold.capacityKg.ToString("0")+" kg";
        }
        float FreeCapacity()
        {
            var slots=GetComponent<BionicSlots>();
            int tier=battery.Tier;
            int extra=leash.Skill(0)-slots.InitialAttribute(0);
            hold.capacityKg=BionicRules.CarryLimit(tier,extra);
            return hold.RemainingCapacity();
        }
        internal bool CanTake(Pickupable p,int here)
        {
            if(p==null || p.wasAbsorbed || p.storage!=null || leash.TakenByOther(p) ||
                !p.gameObject.activeInHierarchy || !p.gameObject.HasTag(GameTags.Garbage) ||
                p.gameObject.HasTag(GameTags.Stored) || p.gameObject.HasTag(GameTags.Creature) ||
                p.gameObject.HasTag(GameTags.Egg) || p.GetComponent<BionicSlots>()!=null ||
                !Fits(p.PrimaryElement.Mass,FreeCapacity())) return false;
            int there=Grid.PosToCell(p.gameObject);
            if(!Grid.IsValidCell(there) || !Grid.AreCellsInSameWorld(here,there) ||
                Grid.Solid[there] || !leash.InReach(there)) return false;
            Grid.CellToXY(here,out int x,out int y);
            Grid.CellToXY(there,out int u,out int v);
            return Mathf.Abs(x-u)+Mathf.Abs(y-v)<=2 && Grid.FastTestLineOfSightSolid(x,y,u,v);
        }
        private Pickupable FindTarget()
        {
            int here=Grid.PosToCell(gameObject);
            for(int radius=0;radius<=2;radius++)
            for(int dx=-radius;dx<=radius;dx++)
            for(int dy=-radius;dy<=radius;dy++){
                if(Mathf.Abs(dx)+Mathf.Abs(dy)!=radius) continue;
                int c=here+dx+dy*Grid.WidthInCells;
                if(!Grid.IsValidCell(c)) continue;
                var go=Grid.Objects[c,(int)ObjectLayer.Pickupables];
                var first=go?go.GetComponent<Pickupable>():null;
                for(var n=first?.objectLayerListItem;n!=null;n=n.nextItem)
                    if(CanTake(n.pickupable,here)) return n.pickupable;
            }
            return null;
        }
        private void Collect()=>CollectTarget(FindTarget());
        internal void CollectTarget(Pickupable p)
        {
            if(!Ready || !CanTake(p,Grid.PosToCell(gameObject))) return;
            bool left=p.transform.position.x<transform.position.x;
            if(!motion.BeginWork("pickup",left)) return;
            // Claim on the same simulation tick as the last reservation/LOS check.
            Absorb(p.gameObject);
        }
        internal bool SeedFreight=>Loaded && hold.items[0]!=null && hold.items[0].HasTag(GameTags.Seed);
        internal int SeedLimit(Pickupable p){
            if(Loaded || hold==null || p.TotalAmount<1 || (p.TotalAmount>1 && p.OnTake==null))return 0;
            float mass=p.PrimaryElement.MassPerUnit;
            return mass<=0?0:(int)Mathf.Min(p.TotalAmount,FreeCapacity()/mass);
        }
        internal Pickupable PickSeed(Pickupable source,int count)
        {
            if(count<1 || count>SeedLimit(source))return null;
            var batch=source.TakeUnit(count);
            if(batch==null)return null;
            var stored=Absorb(batch.gameObject)?.GetComponent<Pickupable>();
            return HoldsSupply(stored) && stored.TotalAmount==count?stored:null;
        }
        internal float AmountFor(Pickupable p,float demand)
            =>Mathf.Min(p.UnreservedFetchAmount,Mathf.Min(demand,FreeCapacity()));
        internal bool CanSplit(Pickupable p,float demand)
        {
            if(Loaded || p==null || p.wasAbsorbed)return false;
            var pe=p.PrimaryElement;
            float limit=AmountFor(p,demand);
            return limit>0 && pe.Mass>0 && (limit>=pe.Mass ||
                (p.OnTake!=null && (pe.MassPerUnit==1f || pe.MassPerUnit<=limit)));
        }
        internal Pickupable PickSupply(Pickupable source,float demand)
        {
            if(!CanSplit(source,demand))return null;
            bool bottled=source.targetWorkable is Bottler;
            float amount=AmountFor(source,demand);
            var part=source.Take(amount);
            if(part==null)return null;
            var stored=Absorb(part.gameObject)?.GetComponent<Pickupable>();
            if(bottled && stored!=null){
                // Match Bottler.OnCompleteWork on the transferred portion only.
                stored.targetWorkable=stored;
                stored.RemoveTag(stored.PrimaryElement.Element.IsGas?GameTags.GasSource:GameTags.LiquidSource);
                stored.GetSMI<FetchableMonitor.Instance>()?.SetForceUnfetchable(false);
            }
            return stored;
        }
        internal bool Unload(Storage dest,bool animate)
        {
            if(leash.CarryingSupply || !Loaded || motion.Busy || !battery.Visible || gameObject.HasTag(GameTags.Stored) ||
                dest==null || Grid.PosToCell(dest.gameObject)!=Grid.PosToCell(gameObject)
                || !Fits(hold.MassStored(),dest.RemainingCapacity())) return false;
            foreach(var item in hold.items)
                if(item==null || item.GetComponent<Pickupable>()?.storage!=hold) return false;
            // Dedicated receiver accepts all freight. No yielding between check and commit.
            hold.Transfer(dest);
            if(Loaded) return false;
            if(animate && Ready)motion.BeginWork("putdown",false);
            return true;
        }
    }
}
