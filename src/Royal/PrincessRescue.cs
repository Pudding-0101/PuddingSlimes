using System.Collections.Generic;
using Klei.AI;
using KSerialization;
using UnityEngine;
using Status = STRINGS.CREATURES.STATUSITEMS;

namespace Pudding.Slimes
{
    [EntityConfigOrder(2)]
    public sealed class PrincessConfig : IEntityConfig
    {
        public const string ID="PuddingPrincessSlime";
        internal const string Gel="PuddingRoyalGel";
        private const string Anim="pudding_princess_slime_kanim";
        private static string Name => SlimeText.Pick("公主史莱姆","Slime Princess");
        private static string Description => SlimeText.Pick("来自史莱姆皇族的公主。以缤纷果冻为食，进食后产出皇家凝胶。温顺后会自行寻找地上的核心，每口 1 kg，每周期合计最多吃 10 kg。她不会衰老或繁殖。","A princess of the Slime royal family. She eats Rainbow Jelly and produces Royal Gel. Once tame, she seeks out Cores on the ground and eats 1 kg at a time, up to 10 kg per cycle. She never ages or reproduces.");

        public GameObject CreatePrefab() => Make(false,ID,Name,Description,Anim);
        internal static GameObject Make(bool queen,string id,string name,string description,string anim)
        {
            if(!Assets.TryGetAnim(anim,out var art) || !EdiblesManager.TryGetFoodInfo(Goods.RoyalFood,out var jelly))
            {
                Debug.LogError("[PuddingSlimes] Missing royal animation or jelly. Rescue remains pending.");
                return null;
            }
            SlimePortraits.Register(art,anim);
            string traitId=id+"BaseTrait";
            string key="STRINGS.CREATURES.SPECIES."+id.ToUpperInvariant();
            Strings.Add(key+".NAME",name);
            Strings.Add(key+".DESC",description);
            var go=EntityTemplates.CreatePlacedEntity(id,name,description,queen?400:100,art,"idle_loop",
                Grid.SceneLayer.Creatures,queen?2:1,queen?2:1,new EffectorValues(5,2),defaultTemperature:293.15f);
            EntityTemplates.ExtendEntityToBasicCreature(false,go,anim,initialTraitID:traitId,
                NavGridName:queen?SlimeSurfaceGrids.Large:SlimeSurfaceGrids.Small,
                moveSpeed:1f,onDeathDropID:null,onDeathDropCount:0f,
                warningLowTemperature:283.15f,warningHighTemperature:313.15f,
                lethalLowTemperature:228.15f,lethalHighTemperature:373.15f);
            // Only share the metabolism hook. No SlimeLife, fertility or fission.
            go.AddTag(SlimeFactory.Marker);
            go.AddOrGet<SlimeSurface>();
            go.AddTag(GameTags.Creatures.Walker);
            go.GetComponent<KPrefabID>().prefabSpawnFn += SlimeHop.Attach;
            go.AddOrGet<Pickupable>().sortOrder=TUNING.CREATURES.SORTING.CRITTER_ORDER["Hatch"]+(queen?41:40);
            go.AddOrGet<Trappable>();
            go.AddOrGetDef<CreatureFallMonitor.Def>();
            go.AddOrGetDef<ThreatMonitor.Def>();
            EntityTemplates.CreateAndRegisterBaggedCreature(go,true,true);
            EntityTemplates.ExtendEntityToWildCreature(go,queen?24:12);
            // RanchedStates reads this monitor's Navigator during ChoreConsumer.OnSpawn.
            // Royals don't use ExtendEntityToFertileCreature, which adds it for other adults.
            go.AddOrGetDef<RanchableMonitor.Def>();
            go.RemoveDef<AgeMonitor.Def>();
            go.GetComponent<Modifiers>().initialAmounts.Remove(Db.Get().Amounts.Age.Id);
            go.AddOrGet<PrincessCare>();
            go.AddOrGet<Delight>();
            go.AddOrGet<RoyalActor>();
            if(queen) go.AddOrGet<QueenCare>();
            else
            {
                var box=go.AddOrGet<Storage>();
                box.capacityKg=10;
                // Old saves may contain a delivered gift. RoyalCall returns it on load.
                box.showInUI=false;
                box.allowItemRemoval=false;
                box.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>{Storage.StoredItemModifier.Hide});
                go.AddOrGet<RoyalCall>();
            }

            var a=Db.Get().Amounts;
            var trait=Db.Get().CreateTrait(traitId,name,description,null,false,null,true,true);
            float dailyCalories=queen?4000000f:1000000f;
            trait.Add(new AttributeModifier(a.Calories.maxAttribute.Id,dailyCalories*Rules.ReserveCycles,name));
            trait.Add(new AttributeModifier(a.Calories.deltaAttribute.Id,-dailyCalories/Rules.Cycle,name));
            trait.Add(new AttributeModifier(a.HitPoints.maxAttribute.Id,queen?100:25,name));
            // ONI measures calories per kg in cal, conversion by consumed mass.
            float calories=jelly.CaloriesPerUnit;
            var food=new Diet.Info(new HashSet<Tag>{Goods.RoyalFood},Gel,calories,calories/(queen?80000f:200000f),
                eat_anims:PreferredMeal.Anims);
            BaseHatchConfig.SetupDiet(go,new List<Diet.Info>{food},1000000f,1f);
            if(queen)go.AddOrGetDef<SolidConsumerMonitor.Def>().possibleEatPositionOffsets=
                new[]{Vector3.zero,Vector3.left};
            var table=new ChoreTable.Builder()
                .Add(new DeathStates.Def()).Add(new AnimInterruptStates.Def())
                .Add(new TrappedStates.Def()).Add(new BaggedStates.Def())
                .Add(new FallStates.Def()).Add(new StunnedStates.Def()).Add(new DrowningStates.Def())
                .Add(new PlayAnimsStates.Def(RoyalActor.Hold,true,"idle_loop",SlimeText.Pick("母女团圆","A Family Reunited"),SlimeText.Pick("终于又能抱在一起了。","Back in each other's arms at last.")))
                .Add(new DebugGoToStates.Def()).Add(new FleeStates.Def()).PushInterruptGroup()
                .Add(new FixedCaptureStates.Def()).Add(new RanchedStates.Def())
                .Add(new EatStates.Def()).Add(new DelightStates.Def())
                .Add(SlimeFacility.Drink(go,queen,false))
                .Add(new PoopStates.Def(art,Status.EXPELLING_SOLID.NAME,Status.EXPELLING_SOLID.TOOLTIP,false))
                .Add(new CritterCondoStates.Def()).PopInterruptGroup()
                .Add(new RoyalCallStates.Def(),!queen).Add(new IdleStates.Def());
            EntityTemplates.AddCreatureBrain(go,table,SlimeFamily.Id,null);
            if(go.GetDef<RanchableMonitor.Def>()!=null && go.GetComponent<Navigator>()!=null &&
                go.GetComponent<ChoreConsumer>()!=null && go.GetDef<FertilityMonitor.Def>()==null &&
                go.GetDef<AgeMonitor.Def>()==null)
                Debug.Log("[PuddingSlimes] Royal ranching ready: "+id);
            else
                Debug.LogError("[PuddingSlimes] Incomplete royal prefab: "+id);
            if(!queen) PrincessWreck.TryRescue=TryRescue;
            return go;
        }

        private static bool TryRescue(GameObject wreck)
        {
            var flight=PrincessFlight.Current;
            if(wreck==null || flight==null || !flight.CanRescue) return false;
            int cell=Grid.PosToCell(wreck);
            if(!Grid.IsValidCell(cell) || Grid.Solid[cell]) return false;
            int outlet=PodLayout.Outlet(wreck);
            if(!Grid.IsValidCellInWorld(outlet,wreck.GetMyWorldId()) || Grid.Solid[outlet]) return false;
            var prefab=Assets.TryGetPrefab(ID);
            if(prefab==null) return false;
            var princess=Util.KInstantiate(prefab,Grid.CellToPosCBC(outlet,Grid.SceneLayer.Creatures));
            if(princess==null) return false;
            princess.GetComponent<PrincessCare>().MarkRescued();
            princess.SetActive(true);
            return true;
        }

        public void OnPrefabInit(GameObject go)
        {
            go.GetAttributes().Add(Db.Get().Attributes.MaxUnderwaterTravelCost);
        }
        public void OnSpawn(GameObject go) {}
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class PrincessCare : KMonoBehaviour, ISim200ms
    {
        [Serialize] private bool paid;
        [Serialize] private float preferredKcal;
        internal float PreferredKcal => preferredKcal;
        // This component is present in pre-0.3.6 saves, where every royal
        // came from a wreck. Newly placed sandbox actors remain independent.
        private enum Origin { Unknown, Rescue, Sandbox }
        [Serialize] private Origin origin;
        internal bool StoryActor => origin == Origin.Rescue;
        internal void MarkRescued() => origin = Origin.Rescue;
        [System.Runtime.Serialization.OnDeserialized]
        private void RestoreOrigin()
        {
            if (origin == Origin.Unknown) MarkRescued();
        }
        private AmountInstance calories;
        private AttributeInstance mood;
        private AttributeModifier hunger;
        private bool applied;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if (origin == Origin.Unknown) origin = Origin.Sandbox;
            calories=Db.Get().Amounts.Calories.Lookup(gameObject);
            if(calories.value>calories.GetMax())calories.value=calories.GetMax();
            mood=gameObject.GetAttributes().Add(Db.Get().CritterAttributes.Happiness);
            hunger=new AttributeModifier(mood.Id,-10f,SlimeText.Pick("饥饿","Hungry"));
            calories.OnDelta+=SpendMeal;
            Subscribe((int)GameHashes.CaloriesConsumed,OnMeal);
            PreferredMeal.Sync(gameObject,preferredKcal);
            Subscribe((int)GameHashes.DeathAnimComplete,Drop);
        }
        private void OnMeal(object data)
        {
            if(!(data is Boxed<CreatureCalorieMonitor.CaloriesConsumedEvent> evt)) return;
            var meal=evt.value;
            if(meal.tag==Goods.RoyalFood && meal.calories>0 && preferredKcal<=0) GetComponent<Delight>().Request();
            PreferredMeal.Credit(gameObject,ref preferredKcal,meal.tag==Goods.RoyalFood,meal.calories);
        }
        private void SpendMeal(float delta) => PreferredMeal.Spend(gameObject,ref preferredKcal,delta);
        protected override void OnCleanUp()
        {
            if(calories!=null) calories.OnDelta-=SpendMeal;
            base.OnCleanUp();
        }
        public void Sim200ms(float dt)
        {
            UpdateFamily();
            // Vanilla's OutOfCaloriesTame supplies the penalty and countdown
            // after taming. Add only the missing wild penalty.
            bool empty=calories.value<=0 && gameObject.HasTag(GameTags.Creatures.Wild);
            if(applied==empty) return;
            applied=empty;
            if(empty) mood.Add(hunger); else mood.Remove(hunger);
        }
        private void Drop(object data)
        {
            if(paid) return;
            paid=true;
            var pos=transform.GetPosition();
            float temp=GetComponent<PrimaryElement>().Temperature;
            var loot=Rules.RoyalDrops(gameObject.PrefabID()==QueenConfig.ID);
            Goods.Drop(PrincessConfig.Gel,pos,loot.Gel,temp);
            if(loot.Core>0) Goods.Drop("PuddingRainbowCore",pos,loot.Core,temp);
        }
    }
}

