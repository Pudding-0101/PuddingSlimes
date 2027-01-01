using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed partial class BubbleFlight
    {
        internal static readonly Tag Order=TagManager.Create("PuddingBubbleFlyTo");
        static StatusItem reserve;
        int orderedCell=Grid.InvalidCell,previewCell=Grid.InvalidCell,previewOrigin=Grid.InvalidCell,previewFrame=-1;
        float orderTime;
        bool previewOK;
        internal bool Choosing {get;private set;}
        bool CanOrder=>Done && Free && !life.RanchBusy && foam>=Rules.TakeoffFoam && Landing(Grid.PosToCell(gameObject));
        bool Pending=>orderedCell!=Grid.InvalidCell && CanOrder;

        void InstallFlightControls()
        {
            if(reserve==null){
                reserve=new StatusItem("PuddingFoamReserve",Pick("泡沫储量","Foam Reserve"),"","",
                    StatusItem.IconType.Info,NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
                reserve.resolveStringCallback=(_,data)=>Fmt("泡沫储量　{0:0.#}/100","Foam Reserve  {0:0.#}/100",((BubbleFlight)data).Foam);
                reserve.resolveTooltipCallback=(_,data)=>Pick("起飞需至少 28 点。起飞消耗 5 点，飞行每秒消耗 1 点，预留 20 点降落。\n吃塑料或休息可以恢复。低于 28 点时会主动寻找浓缩营养液泡澡，立即补满。",
                    "Takeoff requires at least 28 Foam. It costs 5 to launch and 1 per second in flight, with 20 reserved for landing.\nEat Plastic or rest to recover. Below 28, seek a bath in Concentrated Nutrient Solution for a full refill.");
            }
            GetComponent<KSelectable>().AddStatusItem(reserve,this);
            GetComponent<ChoreConsumer>().AddBehaviourPrecondition(Order,o=>((BubbleFlight)o).Pending,this);
            Subscribe((int)GameHashes.RefreshUserMenu,FlightMenu);
        }
        void FlightMenu(object data)
        {
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo("action_control",
                Pick("指定飞行","Fly To"),Choose,
                tooltipText:Pick("选择平台或液面作为落点。可在真空飞行，水平最多 24 格，上下各限 5 格。至少需要 28 点泡沫。","Choose a platform or liquid surface. Flight works in vacuum, up to 24 tiles across and 5 up or down. Requires at least 28 Foam.")));
        }
        void Choose()
        {
            if(!nav || !MoveToLocationTool.Instance)return;
            MoveToLocationTool.Instance.Activate(nav);
            Choosing=true;
            previewFrame=-1;
        }
        internal void StopChoosing()=>Choosing=false;

        internal bool Preview(int cell)
        {
            if(!CanOrder || !Grid.IsWorldValidCell(cell))return false;
            int origin=Grid.PosToCell(gameObject);
            if(previewFrame!=Time.frameCount || previewCell!=cell || previewOrigin!=origin){
                previewOrigin=origin;previewFrame=Time.frameCount;previewCell=cell;
                previewOK=Route(origin,cell);
            }
            return previewOK;
        }

        internal void RequestFlight(int cell)
        {
            if(!CanOrder || !Grid.IsWorldValidCell(cell) || !Route(Grid.PosToCell(gameObject),cell))return;
            orderedCell=cell;
            orderTime=12;
            Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }
    }

    // Only the adult's explicit Fly To picker uses these paths. Do not change
    // Navigator.CanReach or the Movable delivery tool used for bagged critters.
    [HarmonyPatch(typeof(MoveToLocationTool),nameof(MoveToLocationTool.CanMoveTo))]
    internal static class BubblePreview
    {
        static void Postfix(Navigator ___targetNavigator,int __0,ref bool __result)
        {
            if(!___targetNavigator)return;
            var flight=___targetNavigator.GetComponent<BubbleFlight>();
            if(flight && flight.Choosing)__result=flight.Preview(__0);
        }
    }
    [HarmonyPatch(typeof(MoveToLocationTool),"SetMoveToLocation")]
    internal static class BubbleDestination
    {
        static bool Prefix(Navigator ___targetNavigator,int __0)
        {
            if(!___targetNavigator)return true;
            var flight=___targetNavigator.GetComponent<BubbleFlight>();
            if(!flight || !flight.Choosing)return true;
            flight.RequestFlight(__0);
            return false;
        }
    }
    [HarmonyPatch(typeof(MoveToLocationTool),"OnDeactivateTool")]
    internal static class BubblePickerExit
    {
        static void Prefix(Navigator ___targetNavigator)
        {
            if(___targetNavigator)___targetNavigator.GetComponent<BubbleFlight>()?.StopChoosing();
        }
    }
}
