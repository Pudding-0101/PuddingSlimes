using Database;
using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
using V=Pudding.Slimes.ValeRules;

namespace Pudding.Slimes
{
    // Keep the automatic building scanner away from an unpriced recipe.
#if PUDDING_VALE_STATUE
    public sealed class ValeStatueConfig : ValeStatueBase {}
    [HarmonyPatch(typeof(GeneratedBuildings),nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class ValeFurniture
    {
        static void Prefix()=>ValeStatueBase.Menu();
    }
    [HarmonyPatch(typeof(Db),nameof(Db.Initialize))]
    internal static class ValeArt
    {
        static void Postfix(Db __instance)=>ValeStatueBase.Stages(__instance);
    }
#endif
    public abstract class ValeStatueBase : IBuildingConfig
    {
        const string File="pudding_gelstone_statue_kanim";
        internal static void Menu()
        {
            if(!V.StatueReady)throw new System.InvalidOperationException("Complete Vale sculpture settings before enabling");
            string k="STRINGS.BUILDINGS.PREFABS."+V.Statue.ToUpperInvariant()+".";
            Strings.Add(k+"NAME",Pick("史莱姆雕像","Slime Sculpture"));
            Strings.Add(k+"DESC",Pick("凝胶岩里藏着一张笑脸。","A smile waits inside the Gelstone."));
            Strings.Add(k+"EFFECT",Pick("雕刻完成后，附近的垂露铃会开花。",
                "Once carved, the sculpture makes nearby Dewbells bloom."));
            ModUtil.AddBuildingToPlanScreen("Furniture",V.Statue,"sculptures","Sculpture");
            TUNING.BUILDINGS.PLANSUBCATEGORYSORTING[V.Statue]="sculptures";
        }
        internal static void Stages(Db db)
        {
            if(!V.StatueReady)return;
            var statuses=db.ArtableStatuses;
            var arts=Db.GetArtableStages();
            var qualities=new[]{statuses.LookingUgly,statuses.LookingOkay,statuses.LookingGreat};
            var names=new[]{Pick("蓝史莱姆","Blue Slime"),Pick("流萤史莱姆","Firefly Slime"),Pick("圣诞猫猫","Jinglepaws")};
            for(int i=0;i<3;i++){
                var clip=V.Carving(i+1);
                string id=V.Statue+"_"+clip;
                if(arts.TryGet(id)!=null)continue;
                arts.Add(id,names[i],Pick("一座凝胶岩雕成的史莱姆。","A Slime carved from Gelstone."),
                    PermitRarity.Universal,File,clip,V.CarvingBonuses[i],i==2,qualities[i].Id,
                    V.Statue,clip,DlcManager.EXPANSION1,null);
            }
            if(V.StatueTech.Length==0)return;
            var tech=db.Techs.Get(V.StatueTech);
            if(!tech.unlockedItemIDs.Contains(V.Statue))tech.AddUnlockedItemIDs(V.Statue);
        }
        public override BuildingDef CreateBuildingDef()
        {
            var def=BuildingTemplates.CreateBuildingDef(V.Statue,1,2,File,V.StatueHP.Value,V.CarveBuildSeconds.Value,
                new[]{V.StoneKg.Value},
                new[]{Dewdrop.Rock},V.StoneMeltingK.Value,BuildLocationRule.OnFloor,
                new EffectorValues{amount=V.StoneDecor.Value,radius=V.StatueRadius.Value},TUNING.NOISE_POLLUTION.NONE);
            def.DefaultAnimState="off";
            def.Overheatable=false;
            return def;
        }
        public override void ConfigureBuildingTemplate(GameObject go,Tag prefab_tag)
        {
            var art=go.AddOrGet<Sculpture>();
            art.defaultAnimName="off";
            art.allowUserSelection=false;
            art.onlyWorkableWhenOperational=false;
            go.AddOrGet<ValeCarving>();
        }
        public override void DoPostConfigureComplete(GameObject go){}
    }
}
