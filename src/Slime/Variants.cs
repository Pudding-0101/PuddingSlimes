using System;
using System.Collections.Generic;
using KSerialization;
using Klei.AI;
using UnityEngine;

namespace Pudding.Slimes
{
    static class Variants
    {
        // Apply after the game derives the prefab's initial temperature from the original midpoint.
        internal static void ConfigureColdTolerance(Species species, CritterTemperatureMonitor.Def climate)
        {
            if(species.Key!="Resin")return;
            climate.temperatureColdUncomfortable=273.15f+Species.ResinComfortMinC;
            climate.temperatureColdDeadly=273.15f+Species.ResinSurvivalMinC;
        }

        public static void Configure(GameObject go,Species s,bool baby,List<Diet.Info> diet)
        {
            void Feed(string food,float kg,string output=null,float ratio=0)
                => diet.Add(new Diet.Info(new HashSet<Tag>{food},output==null ? Tag.Invalid : (Tag)output,500000f/kg,ratio));
            switch(s.Key)
            {
                case "ChargedPop": case "Pop":
                    // Neither explosive is a duplicant food. Register solid diet entries directly.
                    foreach(string feed in s.Crops)
                        diet.Add(new Diet.Info(new HashSet<Tag>{feed},nameof(SimHashes.Sand),
                            Species.CreeperKcalPerKg*1000f,1f,
                            eat_anims:s.Prefers(feed)?PreferredMeal.Anims:null));
                    break;
                case "Lightning": case "Cat": case "Experiment": case "Starlight": case "Pudding": break;
                case "Bubble": Feed("Polypropylene",20,"PuddingFoamGel",1f); break;
                case "Mossy": Feed("Dirt",20); Feed("PuddingPlasticFeed",1); break;
                case "Resin":
                    foreach(string liquid in s.Crops)
                        diet.Add(new Diet.Info(new HashSet<Tag>{liquid},Tag.Invalid,
                            Species.ResinCaloriesPerKg(liquid==nameof(SimHashes.PhytoOil)),0f));
                    break;
                case "Smooth":
                    string[] ores={"Cuprite","IronOre","GoldAmalgam","AluminumOre","Cobaltite","NickelOre","ZincOre","Wolframite","Galena","Cinnabar",SlimeField.TinOre,SlimeField.TitaniumOre};
                    string[] metals={"Copper","Iron","Gold","Aluminum","Cobalt","Nickel","Zinc","Tungsten","Lead","Mercury",FieldMinerals.Tin,BionicParts.Titanium};
                    for(int i=0;i<ores.Length;i++)
                    {
                        Feed(ores[i],100,metals[i],.6f);
                        if(Comfort.Refined(metals[i])) Feed(metals[i],50,"PuddingRefinedGel",.5f);
                    }
                    foreach(string poor in new[]{"DepletedUranium","Lead","SolidMercury"}) Feed(poor,50,"PuddingPoorGel",.3f);
                    Feed("PuddingSteelFeed",1); break;
                case "BlazingSteel": Feed("IronOre",100); break;
                case "Firefly":
                    Feed("Phosphorite",10);
                    if(!baby) Light(go,0);
                    break;
                case "Gamma":
                    Feed("UraniumOre",30,"DepletedUranium",.2f);
                    Feed("EnrichedUranium",3,"DepletedUranium",.9f);
                    if(!baby) Radiation(go,6,0);
                    break;
                default:
                    Feed("PuddingFiberFeed",1,Goods.Gel,10);
                    Feed("PuddingMetalFeed",1,Goods.Gel,10);
                    break;
            }
            if(!baby && (s.Key=="Mossy" || s.Key=="Resin"))
            {
                var scale=go.AddOrGetDef<ScaleGrowthMonitor.Def>();
                if(s.Key=="Mossy")
                {
                    scale.symbolNames=new HashedString[] { "scale_0", "scale_1", "scale_2", "scale_3", "scale_4" };
                    scale.levelCount=6;
                }
                else
                {
                    scale.symbolNames=Array.Empty<HashedString>();
                    scale.levelCount=1;
                }
                scale.defaultGrowthRate=1f/(s.Key=="Mossy"?2400:3000);
                scale.itemDroppedOnShear=s.Key=="Mossy"?"BasicFabric":"Polypropylene";
                scale.dropMass=s.Key=="Mossy"?4:250;
            }
        }
        public static void Light(GameObject go,int lux)
        {
            var l=go.AddOrGet<Light2D>();
            l.Color=new Color(.76f,1f,.48f);
            l.Range=5;
            l.shape=LightShape.Circle;
            l.Lux=lux;
        }
        public static void Radiation(GameObject go,short radius,float rads) =>
            ConfigureSource(go.AddOrGet<RadiationEmitter>(),radius,rads,1f);

        internal static void NuclearSource(RadiationEmitter emitter)
        {
            // A constant emitter needs five 200 ms steps of coverage per second.
            // At vanilla speed 1 a radius of 4 leaves one step dark every second.
            const short radius=4;
            ConfigureSource(emitter,radius,CoreLife.RadsPerKg,radius/5f);
        }
        static void ConfigureSource(RadiationEmitter r,short radius,float rads,float speed)
        {
            r.emitType=RadiationEmitter.RadiationEmitterType.Constant;
            r.radiusProportionalToRads=false;
            r.emitRadiusX=r.emitRadiusY=radius;
            r.emitSpeed=speed;
            r.emitRate=1f;
            r.emitRads=rads;
        }
    }
    public sealed partial class SlimeLife
    {
        [Serialize] double exposure;
        [Serialize] float water=180,oreFuel,richFuel;
        [Serialize] double daySeconds,litSeconds;
        [Serialize] int workedNights;
        [Serialize] bool lastNight,nightOk,working,initializedScales;
        [Serialize] float batch,oxygen,queued;
        bool pending;
        AttributeModifier darkness;
        static readonly Tag bubbleEgg=new Tag("PuddingBubbleSlimeCrystal");
        internal static float BubbleTransfer(float parentWeight,float delta) =>
            parentWeight<=delta+.000001f ? parentWeight : delta;
        bool ShiftToBubble(float delta)
        {
            var fertility=gameObject.GetSMI<FertilityMonitor.Instance>();
            if(fertility?.breedingChances==null)return false;
            FertilityMonitor.BreedingChance parent=null,child=null;
            foreach(var chance in fertility.breedingChances){
                if(chance.egg==bubbleEgg)child=chance;
                else if(chance.egg==species.Egg)parent=chance;
            }
            if(parent==null)return false;
            if(child==null){
                child=new FertilityMonitor.BreedingChance{egg=bubbleEgg,weight=0};
                fertility.breedingChances.Add(child);
            }
            // AddBreedingChance normalizes all weights. Transfer from the parent
            // first so each minute really adds one percentage point.
            float transfer=BubbleTransfer(parent.weight,delta);
            if(transfer>0){
                parent.weight-=transfer;
                fertility.AddBreedingChance(bubbleEgg,transfer);
            }
            return true;
        }
        void Increase(string key,float amount)
        {
            gameObject.GetSMI<FertilityMonitor.Instance>()?.AddBreedingChance("Pudding"+key+"SlimeCrystal",amount);
        }
        void Evolve(string tag,float kcal)
        {
            float delta=species.Mutation(tag,kcal,out string target);
            if(delta>0) Increase(target,delta);
        }
        void Meal(string tag,float kcal)
        {
            if(kcal<=0) return;
            if(!baby) Evolve(tag,kcal);
            if(species.Key=="Gamma")
            {
                if(tag=="UraniumOre") oreFuel+=kcal;
                if(tag=="EnrichedUranium") richFuel+=kcal;
            }
            if(species.Key=="BlazingSteel") queued+=kcal/5;
        }
        internal bool DayRest => !GameClock.Instance.IsNighttime() && !NeedsMeal && !Held && !Splitting &&
            !gameObject.HasTag(GameTags.Creatures.WantsToEat) && !SlimeFacility.ReadyToDrink(gameObject);
        internal bool Nocturnal => species!=null && (species.Key=="Firefly" || species.Key=="Gamma");
        void Adapt(float dt)
        {
            int cell=Grid.PosToCell(gameObject);
            if(!Grid.IsValidCell(cell)) return;
            string key=species.Key;
            if(key=="BlazingSteel") Forge(cell,dt);
            if(key=="Resin" || key=="Mossy") Absorb(cell,dt,key=="Mossy");
            if(baby) return;
            if(species.Basic || key=="Firefly")
            {
                exposure+=species.Basic ? Species.Exposure(Grid.LightIntensity[cell],Species.FireflyReferenceLux,dt) :
                    Species.Exposure(Grid.Radiation[cell],Species.GammaReferenceRadsPerCycle,dt);
                while(exposure>=.01)
                {
                    Increase(species.Basic?"Firefly":"Gamma",.01f);
                    exposure-=.01;
                }
            }
            if(key!="Firefly" && key!="Gamma") return;
            bool night=GameClock.Instance.IsNighttime();
            if(night!=lastNight)
            {
                if(night) nightOk=daySeconds>0 && litSeconds>=daySeconds*.9;
                else
                {
                    daySeconds=litSeconds=0;
                    if(workedNights==3) workedNights=0;
                    else if(working) workedNights++;
                    working=false;
                }
                lastNight=night;
            }
            if(key=="Firefly")
            {
                bool bright=Grid.LightIntensity[cell]>=Comfort.DayLux;
                if(!night) { daySeconds+=dt; if(bright) litSeconds+=dt; }
                if(darkness==null) { darkness=new AttributeModifier(mood.Id,0,SlimeText.Pick("日照不足","Insufficient Daylight")); mood.Add(darkness); }
                darkness.SetValue(night ? (nightOk?0:-3) : (bright?0:-10));
                var l=GetComponent<Light2D>();
                int lux=night && nightOk && Thriving ? (preferredKcal>0?12000:10000) : 0;
                if(l.Lux!=lux) { l.Lux=lux; l.FullRefresh(); }
            }
            else
            {
                var r=GetComponent<RadiationEmitter>();
                float fuel=oreFuel+richFuel;
                float rate=night && workedNights<3 && Thriving && fuel>0 ? 1000*(oreFuel*.2f+richFuel)/fuel : 0;
                if(rate>0) working=true;
                if(Math.Abs(r.emitRads-rate)>.001f || (rate==0 && r.emitRads>0))
                { r.emitRads=rate; r.SetEmitting(rate>0); if(rate>0) r.Refresh(); }
            }
        }
        internal bool Thriving => energy!=null && energy.value>energy.GetMax()*.85f && Happiness > -10 && !Held && !Splitting;
        internal bool Grows => Thriving && (species.Key!="Mossy" || water>170);
        void Absorb(int cell,float dt,bool moss)
        {
            if(moss)
            {
                water=Math.Max(0,water-dt*(baby?2:20)/600);
                if(waterMeter!=null) waterMeter.value=water;
            }
            if(!baby && !initializedScales)
            {
                var amount=Db.Get().Amounts.ScaleGrowth.Lookup(gameObject);
                if(amount!=null) {amount.value=amount.GetMax()*.5f; initializedScales=true;}
            }
            TickLiquid(cell,dt,moss);
        }
    }
    [HarmonyLib.HarmonyPatch(typeof(CreatureSleepMonitor),"ShouldSleep")]
    static class DaySleep
    {
        static void Postfix(CreatureSleepMonitor.Instance __0,ref bool __result)
        {
            var life=Own.Of(__0.gameObject);
            if(life!=null && life.Nocturnal) __result=life.DayRest;
        }
    }
    [HarmonyLib.HarmonyPatch(typeof(CreatureSleepStates),"ShouldWakeUp")]
    static class NightWake
    {
        static void Postfix(CreatureSleepStates.Instance __0,ref bool __result)
        {
            var life=Own.Of(__0.gameObject);
            if(life!=null && life.Nocturnal) __result=!life.DayRest;
        }
    }
    [HarmonyLib.HarmonyPatch(typeof(ScaleGrowthMonitor),"IsInCorrectAtmosphere")]
    static class GrowthGate
    {
        static void Postfix(ScaleGrowthMonitor.Instance __0,ref bool __result)
        {
            var life=Own.Of(__0.gameObject);
            if(life!=null) __result=life.Grows;
        }
    }
}
