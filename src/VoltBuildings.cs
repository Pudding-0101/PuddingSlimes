using KSerialization;
using TUNING;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    public sealed class BigButtonConfig:IBuildingConfig
    {
        public const string ID="PuddingBigButton";
        public override BuildingDef CreateBuildingDef()
        {
            var b=BuildingTemplates.CreateBuildingDef(ID,2,1,"pudding_big_button_kanim",30,30,
                new[]{200f,50f},new[]{"RefinedMetal","Polypropylene"},1600,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            b.GeneratorWattageRating=VoltRules.Output;
            b.GeneratorBaseCapacity=VoltRules.Output;
            b.RequiresPowerOutput=true;
            b.PowerOutputOffset=new CellOffset(0,0);
            b.ViewMode=OverlayModes.Power.ID;
            b.AudioCategory="Metal";
            b.SceneLayer=Grid.SceneLayer.BuildingBack;
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag tag){}
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<Generator>().powerDistributionOrder=10;
            go.AddOrGet<BigButton>();
        }
    }
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class BigButton:KMonoBehaviour,ISim200ms
    {
        internal static int Count;
        internal int Cell{get;private set;}
        private Operational op;
        private Generator source;
        private KBatchedAnimController art;
        [Serialize] private float remaining;
        protected override void OnSpawn()
        {
            base.OnSpawn();Count++;Cell=Grid.PosToCell(gameObject);
            op=GetComponent<Operational>();source=GetComponent<Generator>();art=GetComponent<KBatchedAnimController>();
            art.Play("on",KAnim.PlayMode.Loop);
        }
        protected override void OnCleanUp(){Count--;base.OnCleanUp();}
        internal bool Ready {
            get {
                if(!op||!source||!op.IsOperational||source.CircuitID==ushort.MaxValue)return false;
                var cm=Game.Instance.circuitManager;
                var id=source.CircuitID;
                var batteries=cm.GetBatteriesOnCircuit(id);
                if(batteries!=null)foreach(var battery in batteries)if(battery && battery.PercentFull<.9999f)return true;
                var transformers=cm.GetTransformersOnCircuit(id);
                if(transformers!=null)foreach(var input in transformers)if(input && input.PercentFull<.9999f)return true;
                return cm.GetWattsUsedByCircuit(id)>0 ||
                    cm.GetConsumersOnCircuit(id)?.Exists(x=>x!=null && x.WattsUsed>0)==true;
            }
        }
        // Both rigs start on frame zero, including the 20 frames before contact.
        internal void BeginJump()=>art.Play("working_loop",KAnim.PlayMode.Loop);
        internal void EndJump(){if(art)art.Play("on",KAnim.PlayMode.Loop);}
        internal bool Press()
        {
            if(!Ready)return false;
            remaining=Mathf.Min(remaining,.2f)+VoltRules.Period;

            return true;
        }
        public void Sim200ms(float dt)
        {
            if(remaining<=0 || !Ready){
                remaining=0;
                if(op.IsActive)op.SetActive(false);
                return;
            }
            if(!op.IsActive)op.SetActive(true);
            float elapsed=Mathf.Min(dt,remaining);
            source.GenerateJoules(elapsed*VoltRules.Output);
            remaining=Mathf.Max(0,remaining-elapsed);
        }
    }

    public sealed class FossilLockerConfig:IEntityConfig
    {
        internal const string ID=TitaniumTerrain.LockerId,Egg="PuddingFossilEgg",Battery="PuddingBioBattery";
        internal static GameObject Counted(string key,string name,string desc,string anim,float kg)
        {
            var go=EntityTemplates.CreateLooseEntity(key,name,desc,kg,true,Assets.GetAnim(anim),"object",
                Grid.SceneLayer.Ore,EntityTemplates.CollisionShape.RECTANGLE,.6f,.6f,true,element:SimHashes.Creature);
            go.AddTag(GameTags.IndustrialIngredient);
            go.AddOrGet<EntitySplitter>();
            go.AddOrGet<SimpleMassStatusItem>();
            return go;
        }
        public GameObject CreatePrefab()
        {
            var go=EntityTemplates.CreatePlacedEntity(ID,Pick("尘封储物柜","Dusty Locker"),
                Pick("翻找这座遗迹中的旧柜子。","Rummage through the old locker."),100f,
                Assets.GetAnim("pudding_fossil_locker_kanim"),"on",Grid.SceneLayer.Building,1,2,
                new EffectorValues(0,0),element:SimHashes.Unobtanium);
            var work=go.AddOrGet<Workable>();
            work.synchronizeAnims=false;
            work.resetProgressOnStop=true;
            go.AddOrGet<SetLocker>().overrideAnim="anim_interacts_clothingfactory_kanim";
            OnPrefabInit(go);
            return go;
        }
        public void OnPrefabInit(GameObject go)
        {
            go.GetComponent<OccupyArea>().objectLayers=new[]{ObjectLayer.Building};
            var locker=go.GetComponent<SetLocker>();
            locker.possible_contents_ids=new[]{new[]{Egg}};
            locker.numDataBanks=new int[0];
            locker.dropOnDeconstruct=false;
        }
        public void OnSpawn(GameObject go){}
    }
    // One persistent anchor on each original derelict assembler, including old saves.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class FossilAnchor:KMonoBehaviour,ISim1000ms
    {
        [Serialize] bool placed;
        private int attempts;
        static readonly int[] offsets={4,5,6,7,-3,-4};

        protected override void OnSpawn()
        {
            base.OnSpawn();
            // Wait for the native building/prop pass, not for the first unpaused sim tick.
            if(!placed)UIScheduler.Instance.ScheduleNextFrame("PuddingCheckFossilLocker",delegate {
                if(this!=null && !placed)EnsureLocker();
            });
        }

        public void Sim1000ms(float dt)
        {
            if(!placed && attempts++%5==0)EnsureLocker();
        }

        void EnsureLocker()
        {
            int origin=Grid.PosToCell(gameObject);
            if(!Grid.IsValidCell(origin))return;
            // A four-cell building can have a half-cell pivot. Use the actual lab
            // coordinates on the titanium moon, independent of its cluster offset.
            var world=ClusterManager.Instance?.GetWorld(Grid.WorldIdx[origin]);
            if(world==null)return;
            if(world.worldName==TitaniumTerrain.Moon){
                var offset=world.WorldOffset;
                int lab=Grid.XYToCell(offset.x+37,offset.y+31);
                if(!Grid.IsValidCell(lab)||Grid.Objects[lab,(int)ObjectLayer.Building]!=gameObject)return;
                origin=lab;
            }
            int target=Grid.OffsetCell(origin,new CellOffset(4,0));
            if(!Grid.IsValidCell(target) || Grid.WorldIdx[target]!=Grid.WorldIdx[origin])return;
            // Older saves could place the locker in a fallback slot. Check all slots
            // before filling the original one, including already rummaged lockers.
            foreach(int dx in offsets){
                int cell=Grid.OffsetCell(origin,new CellOffset(dx,0));
                if(!Grid.IsValidCell(cell) || Grid.WorldIdx[cell]!=Grid.WorldIdx[origin])continue;
                var existing=Grid.Objects[cell,(int)ObjectLayer.Building];
                if(existing && existing.PrefabID()==FossilLockerConfig.ID){placed=true;return;}
            }
            var spawner=SaveGame.Instance?.worldGenSpawner;
            if(spawner==null)return;
            foreach(var entry in spawner.GetSpawnables()){
                if(entry.cell!=target || entry.spawnInfo.id!=FossilLockerConfig.ID)continue;
                // The native queue owns this site, even if it is still behind fog.
                if(entry.isSpawned)placed=true;
                return;
            }
            // Legacy unplaced anchor only. Never overwrite player construction or
            // use an alternate tile just because the original space is occupied.
            int above=Grid.CellAbove(target),below=Grid.CellBelow(target);
            if(!Grid.IsValidCell(above)||!Grid.IsValidCell(below)||
               Grid.Objects[target,(int)ObjectLayer.Building]||Grid.Objects[above,(int)ObjectLayer.Building]||
               Grid.IsSolidCell(target)||Grid.IsSolidCell(above)||!Grid.IsSolidCell(below))return;
            var prefab=Assets.GetPrefab(FossilLockerConfig.ID);
            if(!prefab)return;
            var go=Util.KInstantiate(prefab,Grid.CellToPosCBC(target,Grid.SceneLayer.Building));
            if(!go)return;
            go.SetActive(true);
            placed=true;
            Debug.Log("[PuddingSlimes] Restored missing fossil locker at "+target);
        }
    }
}
