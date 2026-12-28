using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using KSerialization;
using Part=ComplexRecipe.RecipeElement;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    // All five recipes measure liquids and sugar in kilograms. Yeast occupies a separate allowance.
    internal static class KegBatch
    {
        internal const int Min=10,Max=50;
        internal const float MaxCharge=Max+Max/100f;
        internal static float Capacity(float stored)=>Math.Max(MaxCharge,stored);
        internal const string SliderKey="STRINGS.UI.PUDDING_KEG.FILL",HintKey="STRINGS.UI.PUDDING_KEG.TIP";
        internal static int ClampKg(float value)=>!(value>=Min)?Min:value>=Max?Max:(int)Math.Round(value,MidpointRounding.AwayFromZero);
        internal static float Yeast(double main)=>(float)(main/100d);
        internal static double Days(double main)=>main*2d/25d;
        static Part P(string id,float amount)=>new Part(id,amount,Part.TemperatureOperation.AverageTemperature,false);
        internal static Part[] Ingredients(int kind,int kg)
        {
            var yeast=P(BrewingGoods.Yeast,Yeast(kg));
            switch(kind){
                case 0:return new[]{P(BrewingGoods.Berry,kg),yeast};
                case 1:case 2:return new[]{P(kind==1?BrewingGoods.Lemon:BrewingGoods.CoconutJuice,kg*9/10f),P("Sucrose",kg/10f),yeast};
                case 3:return new[]{P(BrewingGoods.Wort,kg),yeast};
                case 4:return new[]{P(BrewingGoods.Berry,kg/2f),P(BrewingGoods.Lemon,kg/2f),yeast};
                default:throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
        internal static Part[] Result(int kind,int kg)=>new[]{P(WineSet.All[kind].Id,kg)};
        internal static string Description(int kg)=>SlimeText.Fmt("主料 {0} kg，另加 {1} g 活性酵母。全速发酵 {2:0.##} 周期，正常排出 {1} g 二氧化碳。可装瓶或接管出酒。超过 50 ℃ 变成污染水。",
                                                        "{0} kg of ingredients plus {1} g of Active Yeast. Ferments in {2:0.##} cycles at full speed, venting {1} g of CO₂. Bottle or pipe the wine. Spoils above 50 °C.",kg,kg*10,Days(kg));
        static readonly MethodInfo Clone=AccessTools.Method(typeof(object),"MemberwiseClone");
        internal static int Style(ComplexRecipe r)=>Array.FindIndex(WineSet.All,w=>r.results[0].material==(Tag)w.Id);
        internal static ComplexRecipe Copy(ComplexRecipe model,int kg)
        {
            var r=(ComplexRecipe)Clone.Invoke(model,null);
            int i=Style(model);
            if(i>=0){Resize(r,i,kg);SlimeRecipeRibbon.Mark(r);}
            return r;
        }
        internal static void Resize(ComplexRecipe r,int i,int kg)
        {
            r.ingredients=Ingredients(i,kg);
            r.results=Result(i,kg);
            r.description=Description(kg);
        }
    }

    public sealed partial class WineKeg:ISingleSliderControl
    {
        [Serialize] int fill=KegBatch.Min;
        [Serialize] int cursor;
        [Serialize] double initialKg;
        [Serialize] bool pipe;
        int applied;
        ComplexRecipe[] orders;
        double GasBudget=>initialKg>0?initialKg/100d:FermentRule.Gas;
        double Days=>initialKg>0?KegBatch.Days(initialKg):FermentRule.LegacyDays[batch];
        public string SliderTitleKey=>KegBatch.SliderKey;
        public string SliderUnits=>" kg";
        public int SliderDecimalPlaces(int index)=>0;
        public float GetSliderMin(int index)=>KegBatch.Min;
        public float GetSliderMax(int index)=>KegBatch.Max;
        public float GetSliderValue(int index)=>KegBatch.ClampKg(fill);
        public string GetSliderTooltipKey(int index)=>KegBatch.HintKey;
        public string GetSliderTooltip(int index)=>SlimeText.Fmt("备齐 {0} kg 主料和 {1} g 酵母后接种。全速需 {2:0.##} 周期。已开始接种的批次不变。",
                                                       "Wait for {0} kg of ingredients and {1} g of yeast. {2:0.##} cycles at full speed. A batch already under way is unaffected.",fill,fill*10,KegBatch.Days(fill));
        public void SetSliderValue(float kg,int index)
        {
            int target=KegBatch.ClampKg(kg);
            if(fill==target)return;
            fill=target;
            ApplyFill();
        }
        void SetupBatches()
        {
            fill=KegBatch.ClampKg(fill);
            var models=GetRecipes();
            orders=Array.ConvertAll(models,r=>KegBatch.Copy(r,fill));
            // The native fabrication queue stores IDs, but its working recipe array must belong to this keg.
            AccessTools.Field(typeof(ComplexFabricator),"recipe_list").SetValue(this,orders);
            applied=fill;
            if(cursor<0 || cursor>=orders.Length)cursor=0;
            // Before native OnSpawn transfers unstarted orders back to the inlet, allow
            // room for old deliveries. An already fermenting batch retains initialKg.
            inStorage.capacityKg=KegBatch.Capacity(inStorage.ExactMassStored()+buildStorage.ExactMassStored());
            buildStorage.capacityKg=KegBatch.MaxCharge;
            outStorage.capacityKg=KegBatch.Capacity(outStorage.ExactMassStored());
        }
        void ApplyFill()
        {
            if(orders==null || applied==fill || CurrentWorkingOrder!=null)return;
            for(int i=DebugFetchLists.Count-1;i>=0;i--){
                var task=DebugFetchLists[i];DebugFetchLists.RemoveAt(i);task.Cancel("Changed keg target");
            }
            foreach(var r in orders){
                int kind=KegBatch.Style(r);
                if(kind>=0)KegBatch.Resize(r,kind,fill);
            }
            applied=fill;
            SetQueueDirty();
        }
        // Manual delivery, inlet and inoculation must all refer to the same order.
        ComplexRecipe QueuedBatch()
        {
            if(orders==null || batch>=0 || CurrentWorkingOrder!=null || outStorage==null || outStorage.ExactMassStored()>0)return null;
            for(int n=0;n<orders.Length;n++){
                var candidate=orders[(cursor+n)%orders.Length];
                if(IsRecipeQueued(candidate))return candidate;
            }
            return null;
        }
        internal bool Next(ComplexRecipe recipe)=>QueuedBatch()?.id==recipe.id;
        public override void Sim1000ms(float dt)
        {
            ApplyFill();
            if(batch<0 && CurrentWorkingOrder==null && inStorage.items.Count>0){
                // Release stuck deliveries after cancelling, switching or shrinking the next order.
                var next=QueuedBatch();
                for(int i=inStorage.items.Count-1;i>=0;i--){
                    if(i>=inStorage.items.Count)continue;
                    var item=inStorage.items[i];
                    if(item==null)continue;
                    var tag=item.PrefabID();
                    var part=next==null?null:Array.Find(next.ingredients,p=>p.material==tag);
                    if(part==null)inStorage.Drop(item);
                    else{
                        float extra=inStorage.GetAmountAvailable(tag)-part.amount;
                        if(extra>.0001f)inStorage.DropSome(tag,extra);
                    }
                }
            }
            // Shrink temporary legacy space only after surplus was returned or the tap drained.
            if(inStorage.capacityKg>KegBatch.MaxCharge && inStorage.ExactMassStored()<=KegBatch.MaxCharge)
                inStorage.capacityKg=KegBatch.MaxCharge;
            if(outStorage.capacityKg>KegBatch.MaxCharge && outStorage.ExactMassStored()<=KegBatch.MaxCharge)
                outStorage.capacityKg=KegBatch.MaxCharge;
            base.Sim1000ms(dt);
            RefreshKegShortage();
        }
        string Filling()
        {
            var recipe=CurrentWorkingOrder??QueuedBatch();
            if(recipe==null)return SlimeText.Fmt("起酿 {0} kg · 等待订单","Fill {0} kg · Awaiting order",fill);
            var bin=CurrentWorkingOrder==null?inStorage:buildStorage;
            float stocked=0,yeast=0;
            foreach(var part in recipe.ingredients){
                float have=Math.Min(bin.GetAmountAvailable(part.material),part.amount);
                if(part.material==(Tag)BrewingGoods.Yeast)yeast=have;
                else stocked+=have;
            }
            var w=WineSet.All[KegBatch.Style(recipe)];
            return Pick(w.Name,w.En)+" · "+(CurrentWorkingOrder==null?FeedStatus(recipe):Pick("接种","Inoculating"))+
                $" {stocked:0.##}/{applied} kg · "+Pick("酵母 ","Yeast ")+$"{yeast*1000:0}/{applied*10} g · "+
                $"{KegBatch.Days(applied):0.##}"+Pick(" 周期"," cycles");
        }
    }

    // ComplexFabricator normally stages two orders for every recipe. Reserve only the next
    // order at a keg so a second variety cannot use up its single batch of ingredients.
    [HarmonyPatch(typeof(ComplexFabricator),nameof(ComplexFabricator.GetRecipePrefetchCount))]
    internal static class KegPrefetch
    {
        static void Postfix(ComplexFabricator __instance,ComplexRecipe __0,ref int __result)
        {
            if(__instance is WineKeg keg && __result>0)__result=keg.Next(__0)?1:0;
        }
    }
}
