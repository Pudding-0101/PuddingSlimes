using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using TUNING;
using UnityEngine;
using Item = ComplexRecipe.RecipeElement;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static class BionicParts
    {
        internal const string Bench="PuddingSlimeWorkbench", Assembly="PuddingSlimeAssembler",
            Ruin="PuddingDerelictAssembler", Titanium="PuddingTitanium";
        internal static readonly string[] GradeCores={Goods.Core,"PuddingMidCore","PuddingHighCore"};
        internal static readonly string[] Frames={"PuddingBionicI","PuddingBionicII","PuddingBionicIII","PuddingBionicIV"};
        internal const int LegacyModules=5;
        internal static readonly string[] Stats={"Strength","Digging","Construction","Botany","Machinery","Cooking","Research","Piloting"};
        static readonly string[] Labels={"力量","挖掘","建造","农业","机械","烹饪","研究","驾驶"};
        internal const string Chip="PuddingBiochip", Flux="PuddingFlux";
        internal static string ChipName=>Pick("生物芯片","Biochip");
        internal static string Body(int tier)=>"pudding_bionic_slime_"+tier+"_kanim";
        internal static string Module(int i)=>"PuddingBoost"+Stats[i];
        internal static string Label(int i)=>Pick(Labels[i],Stats[i]);
        internal static string FrameName(int i)=>i==3?Pick("皇家仿生史莱姆机体","Royal Bionic Slime Chassis"):Pick(new[]{"初级","中级","高级"}[i]+"仿生史莱姆机体","Bionic Slime Chassis Mk "+(i+1));
        internal static Tag BoostTag=>TagManager.Create("PuddingBoostModule",ChipName);
        internal static int Tier(Tag id)
        {
            for(int i=0;i<Frames.Length;i++) if(id==Frames[i]) return i+1;
            return 0;
        }
        internal static void AddItems(List<GameObject> items)
        {
            VentMatter.BindArt();
            // Keep old prefab IDs loadable. Only the canonical ID has a recipe.
            for(int i=-1;i<LegacyModules;i++){
                var mod=Goods.Loose(i<0?Chip:Module(i),ChipName,
                    Pick("每枚增加 10 点，可在机体面板统一分配。拆下保留配点。","Pool 10 work points per chip on the chassis. Removing it preserves its settings."),
                    Goods.MaterialArt(Chip),1f);
                mod.GetComponent<EntitySplitter>().maxStackSize=1f;
                mod.GetComponent<Pickupable>().absorbable=false;
                mod.AddOrGet<BiochipAllocation>();
                mod.AddTag(BoostTag);
                // Old saves still resolve the five legacy IDs and their allocations.
                if(i>=0)mod.AddTag(GameTags.HideFromSpawnTool);
                items.Add(mod);
            }
            for(int i=0;i<Frames.Length;i++){
                string name=FrameName(i);
                var frame=EntityTemplates.CreateLooseEntity(Frames[i],name,
                    Pick("可跳上或跳下一格台阶。请在充电站配置中勾选机体。芯片槽数量为 ","Can jump up or down one tile. Assign at a charging station. Chip slots: ")+BionicRules.Slots(i+1),
                    Mass(i),true,Assets.GetAnim(Body(i+1)),"object",
                    Grid.SceneLayer.Creatures,EntityTemplates.CollisionShape.RECTANGLE,.8f,.8f,false);
                // Register the native critter mover exactly once, rather than the loose-item mover.
                frame.AddTag(GameTags.Creature);
                frame.AddTag(GameTags.Robot);
                frame.AddOrGet<Pickupable>();
                frame.AddOrGet<Clearable>().isClearable=false;
                EntityTemplates.CreateAndRegisterBaggedCreature(frame,true,true);
                frame.GetComponent<Movable>().tagRequiredForMove=GameTags.Creatures.Bagged;
                frame.GetComponent<Pickupable>().absorbable=false;
                frame.AddOrGet<UserNameable>();
                // AddRef(GameObject) silently skips frames without a Prioritizable.
                frame.AddOrGet<Prioritizable>().AddRef();
                var s=frame.AddOrGet<Storage>();
                s.storageFilters=new List<Tag>{BoostTag};
                s.fetchCategory=Storage.FetchCategory.GeneralStorage;
                s.capacityKg=BionicRules.Slots(i+1);
                s.ShouldSaveItems=true;
                s.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>{Storage.StoredItemModifier.Hide});
                s.storageFullMargin=0;
                s.allowItemRemoval=false;
                s.showInUI=true;
                frame.AddOrGet<BionicSlots>();
                frame.AddOrGet<BionicCharge>();
                frame.AddOrGet<BionicLeash>();
                frame.AddOrGet<BionicPathDisplay>();
                frame.AddOrGet<BionicMotion>();
                var freight=frame.AddComponent<Storage>();
                freight.capacityKg=BionicRules.CarryLimit(i+1,0);
                freight.showInUI=true;
                freight.allowItemRemoval=false;
                freight.ShouldSaveItems=true;
                freight.SetDefaultStoredItemModifiers(new List<Storage.StoredItemModifier>{Storage.StoredItemModifier.Hide});
                frame.AddOrGet<BionicCargo>();
                if(i==3){
                    frame.AddOrGet<RoyalOperator>();
                    frame.AddOrGet<RoyalPilot>();
                }
                items.Add(frame);
            }
        }
        static float Mass(int i)=>i==3?1310:205*(1<<i)+40*(i+1)+10;
        internal static void Recipes()
        {
            Recipe(Bench,new[]{new Item(Titanium,20),new Item("PuddingLightningCore",10),new Item(Flux,10)},
                FossilLockerConfig.Battery,20,Pick("用助焊剂焊接钛制接点，将一枚闪电核心制成可充电的生物电池。","Use Soldering Flux to solder the titanium contacts of a rechargeable cell powered by one Lightning Core."),LegacyModules);
            Recipe(Bench,new[]{new Item(Titanium,.75f),new Item(TungstenSteel.Id,.25f),
                new Item(VentMatter.Gas,1f),new Item(Flux,.5f)},Chip,15,
                Pick("用助焊剂清除焊盘上的氧化物，通入瓶装氮气保护焊点。每枚可分配 10 点，不改变移速或工作权限。","Soldering Flux removes oxides from the pads. Bottled nitrogen protects the joints. Assign 10 points without changing speed or job access."),0);
            for(int i=0;i<3;i++){
                Recipe(Assembly,new[]{new Item(Titanium,100*(1<<i)),
                    new Item(Goods.Gel,50*(1<<i)),new Item("Polypropylene",50*(1<<i)),
                    new Item("Glass",5*(1<<i)),new Item(FossilLockerConfig.Battery,i+1),new Item(GradeCores[i],10)},Frames[i],60*(i+1),
                    Pick("消耗对应等级的核心 1 枚（10 kg）。芯片槽和负载各为 ","Requires one matching core (10 kg). Chip slots and load: ")+(i+1),i);
            }
            Recipe(Assembly,new[]{new Item(Titanium,600),new Item(RoyalMaterial.Id,200),
                new Item("Polypropylene",200),new Item("PuddingRoyalGel",100),new Item("Glass",40),
                new Item(FossilLockerConfig.Battery,4),new Item("PuddingRainbowCore",10)},Frames[3],240,
                Pick("皇家机体占用 6 点负载，可安装 5 枚芯片，可操作研究、化学设备和驾驶火箭。",
                    "Uses 6 load and accepts 5 chips. Operates research and chemistry equipment and pilots rockets."),3);
        }
        static void Recipe(string machine,Item[] input,string product,float time,string desc,int index)
        {
            var result=new[]{new Item(product,1,Item.TemperatureOperation.AverageTemperature)};
            string id=ComplexRecipeManager.MakeRecipeID(machine,input,result);
            if(ComplexRecipeManager.Get().GetRecipe(id)!=null) return;
            if(machine==Bench && input[input.Length-1].material==Flux){
                // Both legacy orders ended in Slime Gel. Resolve saved IDs without registering a second recipe.
                var previous=(Item[])input.Clone();
                int last=previous.Length-1;
                previous[last]=new Item(Goods.Gel,input[last].amount);
                ComplexRecipeManager.Get().AddObsoleteIDMapping(ComplexRecipeManager.MakeRecipeID(machine,previous,result),id);
            }
            if(machine==Assembly && index<3){
                // Pre-R31 orders used the same list without its last ingredient.
                var previous=new Item[input.Length-1];
                System.Array.Copy(input,previous,previous.Length);
                ComplexRecipeManager.Get().AddObsoleteIDMapping(ComplexRecipeManager.MakeRecipeID(machine,previous,result),id);
            }
            SlimeRecipeRibbon.Mark(new ComplexRecipe(id,input,result){time=time,description=desc,sortOrder=index,
                nameDisplay=ComplexRecipe.RecipeNameDisplay.Result,fabricators=machine==Assembly?new List<Tag>{machine,Ruin}:new List<Tag>{machine}});
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed partial class BionicSlots : KMonoBehaviour,IUserControlledCapacity,ISim1000ms
    {
        private FilteredStorage filter;
        private static StatusItem attributes;
        private string Describe()
        {
            var text=new System.Text.StringBuilder(Pick("机体移动速度固定，驾驶属性仅提升火箭飞行速度。","Chassis movement speed is fixed. Piloting increases rocket flight speed only."));
            for(int i=0;i<BionicParts.Stats.Length;i++){
                int initial=InitialAttribute(i);
                if(initial<0) continue;
                int bonus=GetComponent<BionicLeash>().Skill(i)-initial;
                text.Append("\n").Append(BionicParts.Label(i)).Append(" ").Append(initial+bonus);
                if(bonus>0) text.Append(" (").Append(initial).Append(" + ").Append(bonus).Append(")");
            }
            text.Append("\n").Append(GetComponent<BionicCargo>()?.LoadLabel());
            text.Append(Pick("（每点额外力量增加 10 kg）"," (+10 kg per extra Strength)"));
            return text.ToString();
        }
        private Storage modules;
        private int tier;
        internal static readonly HashSet<BionicSlots> Active=new HashSet<BionicSlots>();
        public float MinCapacity=>0;
        internal int SlotCount=>BionicRules.Slots(tier);
        internal int LoadCost=>BionicRules.Load(tier);
        public float MaxCapacity=>SlotCount;
        // Keep the old target count for R31 save migration.
        [Serialize] private int requestedSlots=-1;
        [Serialize] private int wanted=-1;
        public float UserMaxCapacity {get=>wanted<0?0:Mathf.Min(wanted,SlotCount);set{}}
        private readonly BiochipAllocation[] sockets=new BiochipAllocation[BionicRules.MaxSlots];
        internal int Installed {get;private set;}
        internal bool Ordered(int i)=>(requestedSlots & (1<<i))!=0 && At(i)==null;
        internal bool Pending=>wanted>Installed;
        internal void SyncChips(){
            if(modules==null || tier<1 || tier>4)return;
            if(requestedSlots<0)requestedSlots=wanted>0?(1<<Mathf.Min(SlotCount,wanted))-1:0;
            System.Array.Clear(sockets,0,sockets.Length);
            Installed=0;
            // Respect persisted positions before filling the requested empty slots.
            for(int pass=0;pass<2;pass++){
                foreach(var obj in modules.items){
                    if(obj==null || !obj.TryGetComponent<BiochipAllocation>(out var chip) ||
                        obj.GetComponent<PrimaryElement>().Mass<1f)continue;
                    int at=chip.Socket;
                    if(at>=0 && at<SlotCount && sockets[at]==chip)continue;
                    if(pass==0){
                        if(at<0 || at>=SlotCount || sockets[at]!=null || (requestedSlots&(1<<at))==0)continue;
                    }else{
                        at=-1;
                        for(int i=0;i<SlotCount;i++)if(sockets[i]==null){
                            if(at<0)at=i;
                            if((requestedSlots&(1<<i))!=0){at=i;break;}
                        }
                        if(at<0)break;
                    }
                    chip.Socket=at;
                    sockets[at]=chip;
                    requestedSlots|=1<<at;
                    Installed++;
                }
            }
            wanted=0;
            for(int i=0;i<SlotCount;i++)if((requestedSlots&(1<<i))!=0)wanted++;
        }
        internal int FreePoints {
            get {
                int total=0;
                for(int n=0;n<SlotCount;n++)total+=At(n)?.Free??0;
                return total;
            }
        }
        int[][] ChipAllocations(){
            SyncChips();
            var chips=new int[Installed][];
            int k=0;
            for(int n=0;n<SlotCount;n++)if(At(n)!=null)chips[k++]=At(n).Allocation;
            return chips;
        }
        internal bool AdjustPool(int stat,int delta)=>
            Pudding.Design.Biochip.Rules.AdjustPool(ChipAllocations(),stat,delta);
        internal void ToggleSocket(int i){
            if(i<0 || i>=SlotCount || filter==null || dismantling)return;
            SyncChips();
            var chip=At(i);
            if(chip!=null){
                requestedSlots&=~(1<<i);
                wanted--;
                chip.Socket=-1;
                filter.FilterChanged();
                modules.Drop(chip.gameObject);
            }else requestedSlots^=1<<i;
            SyncChips();
            if(Pending)GetComponent<TreeFilterable>().AddTagToFilter(TagManager.Create(BionicParts.Chip));
            filter.FilterChanged();
        }
        // Old saves can hold two or three kg in one entity. Split only existing mass.
        public void Sim1000ms(float dt){
            if(modules==null || dismantling)return;
            SyncChips();
            if(modules.MassStored()<2f || Installed>=SlotCount)return;
            for(int i=0;i<modules.items.Count && i<SlotCount;i++){
                var obj=modules.items[i];
                if(obj==null || !obj.TryGetComponent<BiochipAllocation>(out var original))continue;
                var stack=obj.GetComponent<Pickupable>();
                if(stack==null || stack.PrimaryElement.Mass<2f || stack.ReservedAmount>0)continue;
                var part=stack.Take(1f);
                if(part==null || part==stack)return;
                var chip=part.GetComponent<BiochipAllocation>();
                if(chip!=null)chip.ResetSplitPoints();
                modules.Store(part.gameObject,true);
                SyncChips();
                filter.FilterChanged();
                return;
            }
        }
        public float AmountStored=>modules.MassStored();
        public bool WholeValues=>true;
        public LocString CapacityUnits=>Pick("槽","slots");
        public bool ControlEnabled()=>false;
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            modules=GetComponent<Storage>();
            tier=BionicParts.Tier(gameObject.PrefabID());
            filter=new FilteredStorage(this,null,this,false,Db.Get().ChoreTypes.StorageFetch);
            filter.SetHasMeter(false);
            var tree=GetComponent<TreeFilterable>();
            tree.showUserMenu=false;
            tree.filterByStorageCategoriesOnSpawn=false;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            tier=BionicParts.Tier(gameObject.PrefabID());
            var tree=GetComponent<TreeFilterable>();
            tree.showUserMenu=false;
            tree.shouldShowNoDiscoveredTags=false;
            modules.capacityKg=SlotCount;
            modules.ShouldSaveItems=true;
            SyncChips();
            Active.Add(this);
            Subscribe((int)GameHashes.RefreshUserMenu, DismantleMenu);
            if(attributes==null){
                attributes=new StatusItem("PuddingBionicStats",Pick("机体属性","Chassis Attributes"),
                    Pick("基础属性与已分配的属性点。","Base attributes and allocated points."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                attributes.resolveStringCallback=(_,data)=>Pick("移动速度 100%（固定）","Movement speed 100% (fixed)");
                attributes.resolveTooltipCallback=(_,data)=>((BionicSlots)data).Describe();
            }
            GetComponent<KSelectable>().AddStatusItem(attributes,this);
            filter.SetRequiredTag(BionicParts.BoostTag);
            tree.AddTagToFilter(TagManager.Create(BionicParts.Chip));
            filter.FilterChanged();
        }
        public int InitialAttribute(int stat)=>BionicRules.Initial(tier,stat);
        public float MovementMultiplier=>BionicRules.MovementMultiplier;
        public int FixedBonus(int stat)
        {
            return InitialAttribute(stat)<0?0:Assigned(stat);
        }
        internal int Assigned(int stat){
            int sum=0;
            for(int n=0;n<SlotCount;n++){
                var chip=At(n);
                if(chip==null)continue;
                sum+=chip.Value(stat);
            }
            return sum;
        }
        internal BiochipAllocation At(int index)=>index<0 || index>=SlotCount?null:sockets[index];
        protected override void OnCleanUp()
        {
            Active.Remove(this);
            filter?.CleanUp();
            base.OnCleanUp();
        }
    }

    public sealed class SlimeAssemblyMachine : ComplexFabricator
    {
        static readonly HashSet<SlimeAssemblyMachine> machines=new HashSet<SlimeAssemblyMachine>();
        internal static int RecipeTier(ComplexRecipe recipe)=>recipe==null?0:BionicParts.Tier(recipe.results[0].material);
        internal static int Cost(ComplexRecipe recipe)=>BionicRules.Load(RecipeTier(recipe));
        internal static int Built{
            get{
                int used=0;
                foreach(var frame in BionicSlots.Active)if(frame!=null)used+=frame.LoadCost;
                return used;
            }
        }
        // A working order is included in the native queue count until its product spawns.
        static int Committed(SlimeAssemblyMachine skip,ComplexRecipe omitted){
            int used=Built;
            foreach(var m in machines){
                if(m==null)continue;
                foreach(var r in m.GetRecipes()){
                    if(m==skip && (omitted==null || r==omitted))continue;
                    used+=Cost(r)*System.Math.Max(0,m.GetRecipeQueueCount(r));
                }
            }
            return used;
        }
        internal static int TotalLoad=>Committed(null,null);
        internal int Limit(ComplexRecipe r,int count)=>BionicRules.LimitOrder(Committed(this,r),RecipeTier(r),count);
        internal void Normalize(Dictionary<string,int> counts){
            int used=Committed(this,null);
            // Keep an already started order first, including when copying settings.
            var current=CurrentWorkingOrder;
            if(current!=null && counts[current.id]>0)used+=Cost(current);
            foreach(var r in GetRecipes()){
                int active=r==current && counts[r.id]>0?1:0;
                int allowed=BionicRules.LimitOrder(used,RecipeTier(r),counts[r.id]-active);
                counts[r.id]=active+allowed;
                used+=allowed*Cost(r);
            }
        }
        protected override void OnSpawn(){
            base.OnSpawn();
            machines.Add(this);
            SetQueueDirty();
        }
        protected override bool HasIngredients(ComplexRecipe recipe,Storage storage)
            => BionicRules.Fits(Built,RecipeTier(recipe)) && base.HasIngredients(recipe,storage);
        protected override void TransferCurrentRecipeIngredientsForBuild(){
            base.TransferCurrentRecipeIngredientsForBuild();
            GetComponent<StationMotion>().SelectTier(RecipeTier(CurrentWorkingOrder));
        }
        private KBatchedAnimController product;
        protected override List<GameObject> SpawnOrderProduct(ComplexRecipe recipe)
        {
            var outputs=base.SpawnOrderProduct(recipe);
            product=null;
            if(outputs!=null) foreach(var obj in outputs)
                if(obj!=null && obj.GetComponent<BionicSlots>()!=null)
                    product=obj.GetComponent<KBatchedAnimController>();
            return outputs;
        }
        public override void CompleteWorkingOrder()
        {
            if(CurrentWorkingOrder==null || !BionicRules.Fits(Built,RecipeTier(CurrentWorkingOrder)))return;
            base.CompleteWorkingOrder();
            if(product!=null)GetComponent<StationMotion>().PlayRelease(product);
            product=null;
        }
        protected override void OnCleanUp(){
            machines.Remove(this);
            base.OnCleanUp();
        }
    }

    public sealed class AssemblyMonitor : KMonoBehaviour, ISim1000ms
    {
        private static StatusItem status,full;
        private SlimeAssemblyMachine machine;
        private int lastBuilt=-1;
        private bool? warning;
        private float normalCapacity;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            machine=GetComponent<SlimeAssemblyMachine>();
            normalCapacity=machine.inStorage.capacityKg;
            if(status==null){
                status=new StatusItem("PuddingBionicLoad",Pick("仿生负载","Bionic Load"),
                    Pick("全星群的仿生负载上限为 20 点，已造好的机体和排队或组装中的订单都占用负载。初级 1 点、中级 2 点、高级 3 点、皇家 6 点。","Built chassis and orders in the queue or under assembly share a 20-point limit across all worlds. Each tier I chassis uses 1 point, tier II uses 2, tier III uses 3 and royal uses 6."),"",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                status.resolveStringCallback=(_,data)=>Pick("仿生负载 ","Bionic Load ")+SlimeAssemblyMachine.TotalLoad+" / "+BionicRules.MaxLoad;
            }
            if(full==null){
                full=new StatusItem("PuddingBionicFull",Pick("仿生负载已满","Bionic Load Full"),
                    Pick("无法负载更多仿生体。已预留的订单会继续生产。取消订单或拆毁机体可释放负载。","No additional chassis can be queued. Reserved orders can finish. Cancel an order or dismantle a chassis to free capacity."),
                    "",StatusItem.IconType.Exclamation,NotificationType.BadMinor,false,default(HashedString),showWorldIcon:true);
                full.resolveStringCallback=(_,data)=>Pick("仿生负载已满 ","Bionic Load Full ")+SlimeAssemblyMachine.TotalLoad+" / "+BionicRules.MaxLoad;
            }
            Sim1000ms(0);
        }
        public void Sim1000ms(float dt){
            int built=SlimeAssemblyMachine.Built;
            if(lastBuilt!=built){
                lastBuilt=built;
                machine.SetQueueDirty();
            }
            bool atLimit=SlimeAssemblyMachine.TotalLoad>=BionicRules.MaxLoad;
            if(warning!=atLimit){
                var selectable=GetComponent<KSelectable>();
                selectable.ToggleStatusItem(status,!atLimit,this);
                selectable.ToggleStatusItem(full,atLimit,this);
                warning=atLimit;
            }
            // Material already in buildStorage can finish. Block further deliveries
            // when the last reserved chassis is in production and no batch remains.
            bool blocked=built+SlimeAssemblyMachine.Cost(machine.CurrentWorkingOrder)>=BionicRules.MaxLoad;
            machine.inStorage.capacityKg=blocked?machine.inStorage.MassStored():normalCapacity;
        }
    }

    public sealed class SlimeBenchConfig : SlimeStationConfig { protected override string Id=>BionicParts.Bench; }
    public sealed class SlimeAssemblerConfig : SlimeStationConfig { protected override string Id=>BionicParts.Assembly; }
    public sealed class BrokenAssemblerConfig : SlimeStationConfig { protected override string Id=>BionicParts.Ruin; }

    public abstract class SlimeStationConfig : IBuildingConfig
    {
        protected abstract string Id {get;}
        bool Bench=>Id==BionicParts.Bench;
        public override BuildingDef CreateBuildingDef()
        {
            var b=BuildingTemplates.CreateBuildingDef(Id,Bench?3:4,Bench?2:4,
                Bench?"pudding_slime_workbench_kanim":"pudding_slime_assembler_kanim",100,40f,
                new[]{Bench?200f:400f,50f},new[]{"RefinedMetal","Plastic"},1600f,BuildLocationRule.OnFloor,
                noise:NOISE_POLLUTION.NONE,decor:BUILDINGS.DECOR.NONE);
            b.RequiresPowerInput=true;
            b.EnergyConsumptionWhenActive=Bench?120:480;
            b.POIUnlockable=Id==BionicParts.Assembly;
            b.ShowInBuildMenu=Id!=BionicParts.Ruin;
            b.Repairable=true;
            b.AudioCategory="Metal";
            return b;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<DropAllWorkable>();
            go.AddOrGet<BuildingComplete>().isManuallyOperated=true;
            ComplexFabricator f=Bench?(ComplexFabricator)go.AddOrGet<TitaniumWelder>():go.AddOrGet<SlimeAssemblyMachine>();
            f.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
            f.duplicantOperated=true;
            if(Bench)f.allowManualFluidDelivery=true;
            f.outputOffset=Bench?new Vector3(1,1,0):Vector3.zero;
            go.AddOrGet<FabricatorIngredientStatusManager>();
            go.AddOrGet<CopyBuildingSettings>();
            var work=go.AddOrGet<ComplexFabricatorWorkable>();
            BuildingTemplates.CreateComplexFabricatorStorage(go,f);
            work.overrideAnims=new[]{Assets.GetAnim("anim_interacts_musher_kanim")};
            StationMotion.ConfigureWorker(work);
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<StationMotion>();
            if(!Bench){
                if(go.GetComponent<SymbolOverrideController>()==null) SymbolOverrideControllerUtil.AddToPrefab(go);
                go.AddOrGet<AssemblyMonitor>();
            }
            if(Id==BionicParts.Ruin){go.AddOrGet<AssemblerRestoration>();go.AddOrGet<FossilAnchor>();}
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class AssemblerRestoration : KMonoBehaviour, ISim1000ms
    {
        [Serialize] bool damaged,restored;
        BuildingHP hp;
        static readonly Operational.Flag Ready=new Operational.Flag("PuddingAssemblerRestored",Operational.Flag.Type.Requirement);
        protected override void OnSpawn()
        {
            base.OnSpawn();
            hp=GetComponent<BuildingHP>();
            GetComponent<Operational>().SetFlag(Ready,restored);
            if(!damaged && !restored){
                hp.DoDamage(99);
                damaged=hp.NeedsRepairs;
            }
        }
        public void Sim1000ms(float dt)
        {
            if(restored || !damaged || hp.NeedsRepairs || Research.Instance==null) return;
            var item=Db.Get().TechItems.TryGet(BionicParts.Assembly);
            if(item?.ParentTech==null || !item.isPOIUnlock) return;
            var tech=Research.Instance.GetOrAdd(item.ParentTech);
            if(!tech.UnlockedPOITechIds.Contains(BionicParts.Assembly))
                tech.UnlockPOITech(BionicParts.Assembly);
            restored=tech.UnlockedPOITechIds.Contains(BionicParts.Assembly);
            if(restored){
                GetComponent<Operational>().SetFlag(Ready,true);
                Game.Instance.Trigger((int)GameHashes.ResearchComplete,item.ParentTech);
            }
        }
    }
}

