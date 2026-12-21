using System;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class RainbowExposure : KMonoBehaviour, ISim1000ms, ISaveLoadable
    {
        [Serialize] double seconds;
        private static StatusItem status;
        private bool converted;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            // EntitySplitter enables merging during prefab initialization. A partly lit core must keep its own clock.
            var pickup=GetComponent<Pickupable>();
            pickup.absorbable=false;
            pickup.CanAbsorb=other=>false;
            if(status==null)
            {
                status=new StatusItem("PuddingSunCore",SlimeText.Pick("星辉转化","Starlight Conversion"),"","",StatusItem.IconType.Info,
                    NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                status.resolveStringCallback=(_,o)=>((RainbowExposure)o).Progress();
                status.resolveTooltipCallback=(_,o)=>SlimeText.Pick("完整彩虹核心重 10 kg。可用量达到 1 kg 即可等量转化。光照达到 100,000 勒克斯时累计转化时间。已照射 ","A full Rainbow Core weighs 10 kg. Both conversions accept at least 1 kg and preserve mass. Time accumulates at 100,000 Lux or more. Exposure ")+
                    ((RainbowExposure)o).seconds.ToString("0")+SlimeText.Pick(" / 600 秒。也可送给实验体 52B 换取实验体核心。"," / 600 s. Alternatively, feed this Core to Experiment 52B for an Experiment Core.");
            }
            GetComponent<KSelectable>().AddStatusItem(status,this);
        }
        private string Progress()
        {
            int cell=Grid.PosToCell(this);
            string reason=gameObject.HasTag(GameTags.Stored)?SlimeText.Pick("已收纳","Stored"):
                GetComponent<PrimaryElement>().Mass<1?SlimeText.Pick("不足 1 kg","Below 1 kg"):
                !Available?SlimeText.Pick("可用量不足 1 kg","Less than 1 kg available"):
                !Grid.IsValidCell(cell) || Grid.LightIntensity[cell]<100000?SlimeText.Pick("光照不足","Insufficient light"):SlimeText.Pick("照射中","Exposed");
            return SlimeText.English ? $"Starlight Conversion {seconds:0}/600 s · {reason}" : $"星辉转化 {seconds:0}/600 秒 · {reason}";
        }
        // Use available mass only. Sunlight and 52B share the same conversion lock.
        internal bool ConversionLocked => converted;
        private float FreeKg => converted || !gameObject.activeInHierarchy || gameObject.HasTag(GameTags.Stored) ? 0f :
            CoreExchange.Amount(GetComponent<PrimaryElement>().Mass,GetComponent<Pickupable>().UnreservedFetchAmount);
        internal bool Available => FreeKg>0;
        internal bool Exchange(string id,Vector3 pos)
        {
            float kg=FreeKg;
            if(kg<=0)return false;
            var element=GetComponent<PrimaryElement>();
            var temp=element.Temperature;
            // Lock this object before spawning, including when both callbacks run in one tick.
            converted=true;
            Goods.Drop(id,pos,kg,temp);
            if(element.Mass>kg)
            {
                element.Mass-=kg;
                seconds=0;
                converted=false;
            }
            else gameObject.DeleteObject();
            return true;
        }
        public void Sim1000ms(float dt)
        {
            if(!Available)return;
            int cell=Grid.PosToCell(this);
            if(!Grid.IsValidCell(cell))return;
            seconds=UltimateRules.ExposeCore(seconds,Grid.LightIntensity[cell],dt);
            if(seconds>=600)Exchange("PuddingStarlightCore",transform.GetPosition());
        }
    }

    // Use the tree's own detection box and eating states. A core is never added to the edible food list.
    [HarmonyPatch(typeof(SapTree.StatesInstance),"CheckForFood")]
    static class TreeFindCore
    {
        static readonly System.Reflection.FieldInfo target=AccessTools.Field(typeof(SapTree),"foodItem");
        static readonly System.Reflection.FieldInfo area=AccessTools.Field(typeof(SapTree.StatesInstance),"feedExtents");
        internal static SapTree.TargetParameter Target(SapTree.StatesInstance tree) =>
            (SapTree.TargetParameter)target.GetValue(tree.sm);
        internal static Extents Bounds(SapTree.StatesInstance tree) => (Extents)area.GetValue(tree);
        internal static bool Inside(SapTree.StatesInstance tree,GameObject item)
        {
            var point=Grid.PosToXY(item.transform.GetPosition());
            var e=Bounds(tree);
            return point.x>=e.x && point.x<e.x+e.width && point.y>=e.y && point.y<e.y+e.height;
        }
        // Vanilla clears non-edible targets every second, before the bite can finish.
        static bool Prefix(SapTree.StatesInstance __instance)
        {
            var item=Target(__instance).Get(__instance);
            return !item || !item.TryGetComponent<RainbowExposure>(out var core) ||
                !core.Available || !Inside(__instance,item);
        }
        static void Postfix(SapTree.StatesInstance __instance)
        {
            if(Target(__instance).Get(__instance)!=null)return;
            var g=GameScenePartitioner.Instance;
            var box=Bounds(__instance);
            var state=new Search{tree=__instance};
            g.VisitEntries(box,g.pickupablesLayer,Visit,ref state);
            if(state.found)Target(__instance).Set(state.found,__instance);
        }
        struct Search { public SapTree.StatesInstance tree; public GameObject found; }
        static Util.IterationInstruction Visit(object thing,ref Search state)
        {
            var obj=thing as Pickupable;
            if(obj)
            {
                var core=obj.GetComponent<RainbowExposure>();
                if(core && core.Available && Inside(state.tree,obj.gameObject)){ state.found=obj.gameObject;return Util.IterationInstruction.Halt; }
            }
            return Util.IterationInstruction.Continue;
        }
    }
    [HarmonyPatch(typeof(SapTree.StatesInstance),"EatFoodItem")]
    static class TreeEatCore
    {
        static bool Prefix(SapTree.StatesInstance __instance)
        {
            var slot=TreeFindCore.Target(__instance);
            var item=slot.Get(__instance);
            if(!item){slot.Set(null,__instance);return false;}
            var core=item.GetComponent<RainbowExposure>();
            if(!core)return true;
            slot.Set(null,__instance);
            if(TreeFindCore.Inside(__instance,item))
                core.Exchange("PuddingExperimentCore",item.transform.GetPosition());
            return false;
        }
    }

}
