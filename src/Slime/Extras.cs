using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Klei.AI;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    internal static class Extras
    {
        internal const string Cell="PuddingBioBattery", Fossil="PuddingFossilEgg", Hat="PuddingSantaHat", Powder="PuddingFluoritePowder";
        internal static bool Prehistoric => DlcManager.IsContentSubscribed(DlcManager.DLC4_ID) &&
            Game.IsDlcActiveForCurrentSave(DlcManager.DLC4_ID);
        internal static void AddItems(List<GameObject> list)
        {
            list.Add(BottledCluster.Create());
            foreach(var id in new[]{Hat,Powder}){
                var page=Array.Find(SlimeGuide.Materials,m=>m.Id==id);
                string art="pudding_item_"+id.Substring(7).ToLowerInvariant()+"_kanim";
                if(id==Powder){list.Add(Goods.Loose(id,page.Name,page.Intro,art,1f,DewMaterials.Crystal));continue;}
                var obj=EntityTemplates.CreateLooseEntity(id,page.Name,page.Intro,id==Cell?10f:1f,true,
                    Assets.GetAnim(art),"object",Grid.SceneLayer.Ore,EntityTemplates.CollisionShape.RECTANGLE,.58f,.48f,true);
                if(id==Hat){
                    obj.AddTag(GameTags.Ornament);
                    obj.AddTag(GameTags.PedestalDisplayable);
                    obj.GetComponent<Pickupable>().absorbable=false;
                }else obj.AddTag(GameTags.IndustrialIngredient);
                list.Add(obj);
            }
        }
    }

    // This hook runs only on collection, including lockers rolled before the mod was installed.
    [HarmonyPatch(typeof(SetLocker),nameof(SetLocker.DropContents))]
    internal static class FossilCache
    {
        static void Prefix(SetLocker __instance,ref string[] ___contents){
            if(___contents==null || __instance.gameObject.PrefabID().Name!="SetLocker" ||
               Array.IndexOf(___contents,Extras.Fossil)>=0 || Assets.TryGetPrefab(Extras.Fossil)==null)return;
            var extended=new string[___contents.Length+1];
            ___contents.CopyTo(extended,0);
            extended[extended.Length-1]=Extras.Fossil;
            ___contents=extended;
        }
    }

    [HarmonyPatch(typeof(SpiceGrinder),"InitializeSpices")]
    internal static class Nightglow
    {
        internal const string Icon="PuddingNightglowSpice";
        internal const string Id="PUDDING_NIGHTGLOW_SPICE", Active="PuddingNightglowActive";
        static void Prefix(){
            var db=Db.Get();
            // The grinder looks up Spice.Image in Assets.Sprites on each draw.
            // Refresh the icon even when Db already contains the spice after a reload.
            StationIcons.Get(Icon);
            var bank=db.Spices;
            for(int i=0;i<bank.Count;i++) if(bank[i].Id==Id)return;
            string title=Pick("夜光香料","Nightglow Spice");
            Strings.Add("STRINGS.ITEMS.SPICES."+Id+".NAME",title);
            Strings.Add("STRINGS.ITEMS.SPICES."+Id+".DESC",Pick("夜晚所有职业属性 +5。每摄入 1,000 千卡持续 1 周期，白天继续计时。","All professional attributes gain +5 at night. Each 1,000 kcal consumed grants one cycle, including daytime."));
            // The native Edible code times this marker from the actual amount eaten.
            new Database.Spice(bank,Id,new[]{
                new Database.Spice.Ingredient{IngredientSet=new Tag[]{PuddingGlowcapConfig.Seed},AmountKG=.1f},
                new Database.Spice.Ingredient{IngredientSet=new Tag[]{Extras.Powder},AmountKG=3f}},
                new Color(.30f,.92f,.84f),new Color(.69f,.55f,1f),null,new AttributeModifier("Machinery",0f,title),Icon);
            if(db.effects.TryGet(Active)!=null)return;
            var bonus=new Effect(Active,Pick("夜光加成","Nightglow"),Pick("夜光香料在夜间生效。","Nightglow Spice is active at night."),0f,true,true,false);
            foreach(var a in db.Attributes.resources)
                if(a.IsTrainable && a.IsProfession)bonus.Add(new AttributeModifier(a.Id,5f,title));
            db.effects.Add(bonus);
        }
    }
    [HarmonyPatch(typeof(MinionIdentity),"OnSpawn")]
    static class NightglowAttach
    {
        static void Postfix(MinionIdentity __instance)=>__instance.gameObject.AddOrGet<NightglowClock>();
    }
    public sealed class NightglowClock : KMonoBehaviour,ISim1000ms
    {
        public void Sim1000ms(float dt){
            var fx=GetComponent<Effects>();
            if(fx==null || GameClock.Instance==null)return;
            bool want=fx.HasEffect(Nightglow.Id) && GameClock.Instance.IsNighttime();
            if(want==fx.HasEffect(Nightglow.Active))return;
            if(want)fx.Add(Nightglow.Active,false);else fx.Remove(Nightglow.Active);
        }
    }
}
