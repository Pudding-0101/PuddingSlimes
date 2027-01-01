using System;
using System.Collections.Generic;
using HarmonyLib;
using TUNING;
using UnityEngine;
using Item=ComplexRecipe.RecipeElement;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal enum PulseDrive { Blast, Electric }

    internal sealed class PulseOrder
    {
        internal const string Nitride="PuddingTitaniumNitride";
        internal static readonly PulseOrder Culture=new PulseOrder(PulseDrive.Blast,PopTrial.AttemptKg,
            new[]{new Item(PopTrial.Input,1)},new[]{new Item(PopTrial.Output,1)},PopTrial.Seconds,
            Pick("按成功产出的晶体数下单。TNT 库存低于 100 kg 时请求补至 200 kg，备足 10 kg 即可开始，每轮消耗 10 kg TNT，首次成功率 2%，每次失败增加 2 个百分点并重试。TNT 不足时暂停，补足后继续。每枚成品直接落地。",
                "Queue the number of crystals to produce. Below 100 kg of TNT, the reactor requests a refill to 200 kg. Each attempt can start with just 10 kg and consumes that amount. Success starts at 2% and rises by 2 percentage points per failure. Retries pause until enough TNT arrives. Each crystal drops on the floor."));
        internal static readonly PulseOrder[] Catalog={
            new PulseOrder(PulseDrive.Electric,1,new[]{new Item(BionicParts.Titanium,77),new Item(VentMatter.Gas,23)},
                new[]{new Item(Nitride,100)},40,Pick("用电脉冲使钛与瓶装氮气反应，合成氮化钛。","Use an electric pulse to react Titanium with bottled Nitrogen and produce Titanium Nitride.")),
            new PulseOrder(PulseDrive.Electric,1,new[]{new Item("PuddingRoyalGel",10),new Item(Solvents.PlantOil,40)},
                new[]{new Item(Solvents.Royal,50)},30,Pick("用电击催化节省皇家凝胶，产量可供一批萃取。","Use less Royal Gel to make enough solvent for one extraction.")),
            new PulseOrder(PulseDrive.Electric,3,new[]{new Item(TungstenSteel.Id,700),new Item("Katairite",200),new Item("Diamond",100)},
                new[]{new Item(NeutronAlloy.Id,1000)},300,NeutronAlloy.Description)
        };
        internal const string FullCell="PuddingChargedBioBattery";
        internal readonly string Id,Clip;
        readonly Item[] inputs,outputs;
        readonly float seconds;
        readonly string description;

        internal PulseOrder(PulseDrive drive,float cost,Item[] feed,Item[] products,float seconds,string description)
        {
            if(drive!=PulseDrive.Blast && drive!=PulseDrive.Electric)
                throw new ArgumentOutOfRangeException(nameof(drive));
            bool electric=drive==PulseDrive.Electric;
            if(!Positive(cost) || (electric && cost!=Math.Floor(cost)))
                throw new ArgumentOutOfRangeException(nameof(cost));
            if(!Positive(seconds))throw new ArgumentOutOfRangeException(nameof(seconds));
            this.seconds=seconds;
            this.description=description;
            Clip=electric?"pulse_arc":"pulse_blast";
            inputs=Copy(feed,1);
            outputs=Copy(products,electric?1:0);
            // The manifest describes one attempt. Culture keeps the live input
            // across failures and completes the native order only on success.
            inputs[feed.Length]=new Item(electric?FullCell:PopTrial.Token,cost);
            if(electric)outputs[products.Length]=new Item(FossilLockerConfig.Battery,cost);
            Id=ComplexRecipeManager.MakeRecipeID(PulseReactorConfig.ID,inputs,outputs);
        }

        static bool Positive(float number)=>number>0 && !float.IsInfinity(number);
        static Item[] Copy(Item[] items,int extra)
        {
            if(items==null || items.Length==0)throw new ArgumentException(nameof(items));
            var reserved=new HashSet<Tag>{PopTrial.Token,FullCell,FossilLockerConfig.Battery};
            foreach(var item in items)
                if(item==null || !item.material.IsValid || !Positive(item.amount) || !reserved.Add(item.material))
                    throw new ArgumentException("Invalid, duplicate or reserved material in pulse order.");
            var copy=new Item[items.Length+extra];
            Array.Copy(items,copy,items.Length);
            return copy;
        }

        internal void Register()
        {
            if(ComplexRecipeManager.Get().GetRecipe(Id)!=null)return;
            var recipe=new ComplexRecipe(Id,inputs,outputs){
                time=seconds,description=description,nameDisplay=ComplexRecipe.RecipeNameDisplay.Result,
                fabricators=new List<Tag>{PulseReactorConfig.ID}};
            if(this==Culture){
                recipe.sortOrder=100;
                recipe.requiredTech=BlastMenu.Tech;
                recipe.nameDisplay=ComplexRecipe.RecipeNameDisplay.Custom;
                recipe.customName=Pick("培养苦力怕晶体","Culture Creeper Crystal");
                recipe.customSpritePrefabID=PopTrial.Output;
            }
            SlimeRecipeRibbon.Mark(recipe);
        }

        internal static PulseOrder Find(ComplexRecipe order)
        {
            if(order!=null)
                foreach(var spec in Catalog)if(order.id==spec.Id)return spec;
            return null;
        }
    }

    internal static class PulseMenu
    {
        internal static void RegisterBuildings()
        {
            const string key="STRINGS.BUILDINGS.PREFABS.PUDDINGPULSEREACTOR.";
            Strings.Add(key+"NAME",Pick("脉冲反应釜","Pulse Reactor"));
            Strings.Add(key+"DESC",Pick("舱盖扣紧后，复制人就可以放心地眨眼了。","Once the hatch locks, it's safe for Duplicants to blink."));
            Strings.Add(key+"EFFECT",Instructions);
            SlimeBuildMenu.AddChemical(PulseReactorConfig.ID);
        }
        internal static string Instructions=>Fmt("• 电击配方消耗满-生物电池，完成后返还等量空电池。\n• 在配方中选择「培养苦力怕晶体」，设置产量或持续生产。每枚成品需要 1 枚炽钢史莱姆晶体。\n• 每轮 {0} 秒，完成时消耗 {1} kg TNT。首次成功率 2%，每次失败增加 2 个百分点并自动重试。\n• 每成功一次立即掉出 1 枚晶体。TNT 不足会暂停，补足后继续。取消订单退回原料并保留失败次数。\n• 爆震仅限舱内，无法用于发电。",
            "• Electric recipes return one empty cell per charged cell used.\n• Choose Culture Creeper Crystal and set a quantity or select continuous production. Each crystal requires one Blazing Steel Slime Crystal.\n• Each {0} s attempt costs {1} kg of TNT on completion. The first attempt has a 2% chance. Each failure adds 2 percentage points and starts a retry.\n• Each success drops one crystal. Culture pauses until enough TNT arrives. Cancel to return unused materials and keep the failure count.\n• The sealed blast cannot power generators.",
            PopTrial.Seconds,PopTrial.AttemptKg);
    }

    public sealed class PulseReactorConfig:IBuildingConfig
    {
        public const string ID="PuddingPulseReactor";
        internal const int Width=4,Height=3;
        public override BuildingDef CreateBuildingDef()
        {
            var def=BuildingTemplates.CreateBuildingDef(ID,Width,Height,"pudding_pulse_reactor_kanim",100,60f,
                new[]{800f,200f},new[]{Construction.HighStrengthAlloy,"Ceramic&"+RocketSpecs.CeramicMaterial+"&SuperInsulator"},
                1600f,BuildLocationRule.OnFloor,BUILDINGS.DECOR.NONE,NOISE_POLLUTION.NONE);
            def.AudioCategory="Metal";
            def.RequiresPowerInput=true;
            def.PowerInputOffset=new CellOffset(0,0);
            def.LogicInputPorts=LogicOperationalController.CreateSingleInputPortList(new CellOffset(1,0));
            def.EnergyConsumptionWhenActive=480f;
            def.SelfHeatKilowattsWhenActive=8f;
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            Prioritizable.AddRef(go);
            go.AddOrGet<BuildingComplete>().isManuallyOperated=false;
            foreach(var spec in PulseOrder.Catalog)spec.Register();
            PulseOrder.Culture.Register();
            go.AddOrGet<DropAllWorkable>();
            var f=go.AddOrGet<PulseFabricator>();
            f.duplicantOperated=false;
            f.allowManualFluidDelivery=true;
            f.showProgressBar=true;
            f.storeProduced=false;
            f.sideScreenStyle=ComplexFabricatorSideScreen.StyleSetting.ListQueueHybrid;
            f.outputOffset=new Vector3(.5f,.5f,0);
            go.AddOrGet<ComplexFabricatorWorkable>();
            go.AddOrGet<FabricatorIngredientStatusManager>();
            go.AddOrGet<CopyBuildingSettings>();
            BuildingTemplates.CreateComplexFabricatorStorage(go,f);
        }
        public override void DoPostConfigureComplete(GameObject go)
        {
            go.AddOrGet<LogicOperationalController>();
            go.AddOrGet<PulseCulture>().Install();
        }
    }

    public sealed class PulseFabricator:ComplexFabricator,ISim200ms
    {
        KBatchedAnimController view;
        PulseOrder current;
        PulseCulture culture;
        bool playing;
        internal static bool IsCulture(ComplexRecipe recipe)=>recipe!=null && recipe.id==PulseOrder.Culture.Id;
        protected override bool HasIngredients(ComplexRecipe recipe,Storage storage)=>
            IsCulture(recipe) ? culture!=null && !IsCulture(CurrentWorkingOrder) && culture.Ready(storage)
                              : PulseOrder.Find(recipe)!=null && base.HasIngredients(recipe,storage);

        protected override void OnSpawn()
        {
            culture=GetComponent<PulseCulture>();
            base.OnSpawn();
            culture?.Bind(this);
            view=GetComponent<KBatchedAnimController>();
            RefreshMotion();
        }

        // Keep both inputs visible to native fetching. A failed attempt spends
        // only TNT. Native fetches replenish the reserve without moving the crystal.
        protected override void TransferCurrentRecipeIngredientsForBuild()
        {
            if(!IsCulture(CurrentWorkingOrder))base.TransferCurrentRecipeIngredientsForBuild();
        }
        protected override List<GameObject> SpawnOrderProduct(ComplexRecipe recipe)
        {
            if(!IsCulture(recipe))return base.SpawnOrderProduct(recipe);
            return new List<GameObject>{culture.DropCrystal()};
        }
        public override void CompleteWorkingOrder()
        {
            // Never allow an external work-completion callback to skip the roll.
            if(!IsCulture(CurrentWorkingOrder))base.CompleteWorkingOrder();
        }
        public new void Sim200ms(float dt)
        {
            culture?.RefreshInput();
            if(!IsCulture(CurrentWorkingOrder)){
                base.Sim200ms(dt);
                RefreshMotion();
                return;
            }
            current=null;
            if(culture.Tick())base.CompleteWorkingOrder();
        }

        // The 72-frame electric clip closes seamlessly after three seconds.
        // Fit whole cycles to the order. Only entering, pausing or resuming
        // seeks the native player. Animation events never advance production.
        internal static int ArcCycles(float seconds)=>Math.Max(1,(int)Math.Round(seconds/3d));
        internal static float ArcPhase(float progress,int cycles)
        {
            double elapsed=(double)progress*cycles;
            return (float)(elapsed-Math.Floor(elapsed));
        }

        void RefreshMotion()
        {
            if(view==null || IsCulture(CurrentWorkingOrder))return;
            var spec=PulseOrder.Find(CurrentWorkingOrder);
            if(spec==null){
                current=null;
                string idle=operational.IsOperational?"idle":"off";
                if(view.CurrentAnim?.name!=idle)view.Play(idle,KAnim.PlayMode.Loop);
                return;
            }
            bool running=operational.IsOperational;
            bool same=current==spec && view.CurrentAnim?.name==spec.Clip;
            if(same && playing==running)return;
            float seconds=CurrentWorkingOrder.time;
            int cycles=ArcCycles(seconds);
            float phase=same?view.GetPositionPercent():ArcPhase(GetPercentComplete(),cycles);
            current=spec;
            playing=running;
            view.Play(spec.Clip,KAnim.PlayMode.Loop,running?3f*cycles/seconds:0f);
            view.SetPositionPercent(phase);
        }
    }

    // Only the fetch calculation needs a larger quantity. Keep the recipe,
    // readiness check and consumption at one attempt. The native queue handles
    // stock subtraction, pending deliveries, cancellation and material needs.
    [HarmonyPatch(typeof(ComplexFabricator),"UpdateOpenOrders")]
    internal static class PulseStock
    {
        // Only opening a new delivery observes the low-water mark. A bionic
        // already filling a native order may finish it up to the full reserve.
        internal static float Target(float held)=>held<PulseCultureSupply.ReserveKg/2f?PulseCultureSupply.ReserveKg:held;
        static float OpenAmount(Item item,ComplexFabricator machine)
        {
            if(machine is PulseFabricator && item.material==PopTrial.Token)
                return Target(machine.inStorage?.GetAmountAvailable(item.material)??0f);
            return item.amount;
        }

        internal static float FetchAmount(Item item,ComplexFabricator machine)
        {
            return machine is PulseFabricator && item.material==PopTrial.Token
                ? PulseCultureSupply.ReserveKg : item.amount;
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var amount=AccessTools.PropertyGetter(typeof(Item),nameof(Item.amount));
            var fetch=AccessTools.Method(typeof(PulseStock),nameof(OpenAmount));
            foreach(var code in instructions){
                if(code.Calls(amount)){
                    yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_0).MoveLabelsFrom(code);
                    code.opcode=System.Reflection.Emit.OpCodes.Call;
                    code.operand=fetch;
                }
                yield return code;
            }
        }
    }

    [HarmonyPatch(typeof(ComplexFabricator),nameof(ComplexFabricator.GetRecipePrefetchCount))]
    internal static class PulseCultureSupply
    {
        internal const int ReserveKg=200;
        static void Postfix(ComplexFabricator __instance,ComplexRecipe __0,ref int __result)
        {
            // Even the last working order may need more attempts. Never preload
            // a second live crystal or stop replenishing TNT before success.
            if(__instance is PulseFabricator && PulseFabricator.IsCulture(__0))
                __result=__instance.IsRecipeQueued(__0)?1:0;
        }
    }
}
