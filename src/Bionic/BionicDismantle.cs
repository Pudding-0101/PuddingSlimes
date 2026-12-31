using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    public sealed partial class BionicSlots
    {
        private bool dismantling;
        private ConfirmDialogScreen dismantleDialog;

        private bool CanDismantle()
        {
            if (dismantling || !Active.Contains(this) || !gameObject.activeInHierarchy ||
                gameObject.HasTag(GameTags.Stored) || !Grid.IsValidCell(Grid.PosToCell(gameObject))) return false;
            var battery = GetComponent<BionicCharge>();
            return battery != null && battery.Visible && GetComponent<RoyalPilot>()?.Seat==null;
        }

        private void DismantleMenu(object data)
        {
            if (!CanDismantle()) return;
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo(
                "action_deconstruct",Pick("拆毁","Dismantle"),AskDismantle,
                tooltipText:Pick("原地放下正在搬运的物品。已安装的芯片单独卸下并保留配点。制造机体消耗的材料、定级核心和电池不返还。",
                    "Drop items currently being transported. Installed Biochips are removed with their settings intact. Materials, the grade core and batteries used to build the chassis are not refunded.")));
        }

        private void AskDismantle()
        {
            if (this == null || !CanDismantle() || dismantleDialog != null) return;
            var screens = GameScreenManager.Instance;
            dismantleDialog = (ConfirmDialogScreen)screens.StartScreen(
                ScreenPrefabs.Instance.ConfirmDialogScreen.gameObject,screens.ssOverlayCanvas);
            var dialog = dismantleDialog;
            var name = STRINGS.UI.StripLinkFormatting(gameObject.GetProperName());
            dialog.PopupConfirmDialog(
                SlimeText.Fmt("确定拆毁「{0}」吗？\n\n货舱中尚未送达的物品会落在原地。\n已安装的芯片会单独卸下，保留配点。\n制造机体消耗的建材、定级核心和生物电池不返还。机体经验和技能点会永久丢失。",
                    "Dismantle {0}?\n\nItems still in the cargo hold will drop here.\nInstalled Biochips are removed separately and keep their settings.\nMaterials, the grade core and batteries used to build the chassis, experience and skill points will be lost.",name),
                () => {
                    if (this == null || !ReferenceEquals(dismantleDialog,dialog)) return;
                    dismantleDialog = null;
                    Dismantle();
                },
                () => { if (this != null && ReferenceEquals(dismantleDialog,dialog)) dismantleDialog = null; },
                title_text:Pick("拆毁仿生史莱姆","Dismantle Bionic Slime"),
                confirm_text:Pick("拆毁","Dismantle"),cancel_text:Pick("取消","Cancel"));
        }

        private void Dismantle()
        {
            if (!CanDismantle()) return;
            var stores = GetComponents<Storage>();
            if (modules == null || stores.Length < 2 || stores[0] != modules || stores[1] == null) return;
            var here = Grid.CellToPosCCC(Grid.PosToCell(gameObject), Grid.SceneLayer.Ore);
            dismantling = true;
            try {
                // Do not let an empty socket create a new delivery during OnStorageChanged.
                requestedSlots = 0;
                for(int i=0;i<SlotCount;i++)if(At(i)!=null)At(i).Socket=-1;
                wanted = 0;
                filter?.FilterChanged();
                GetComponent<BionicLeash>()?.StopForDismantle();
                foreach (var post in BionicCharger.Posts)
                    if (post != null) post.ReleaseForDismantle(this);
                // Only the two live inventories are recoverable. Never reconstruct a recipe.
                stores[1].DropAll(here, do_disease_transfer:false);
                modules.DropAll(here, do_disease_transfer:false);
                if (stores[1].items.Count != 0 || modules.items.Count != 0) {
                    dismantling = false;
                    return;
                }
                var tool = SelectTool.Instance;
                if (tool != null && tool.selected == GetComponent<KSelectable>()) tool.Select(null);
                Active.Remove(this);
                Util.KDestroyGameObject(gameObject);
            }
            catch {
                dismantling = false;
                throw;
            }
        }
    }

    public sealed partial class BionicLeash
    {
        internal void StopForDismantle() => ReleaseJob();
    }

    public sealed partial class BionicCharger
    {
        private void ClearDockForDismantle()
        {
            Unplug();
            occupant = null;
            if (power != null && power.IsActive) power.SetActive(false);
        }

        internal void ReleaseForDismantle(BionicSlots frame)
        {
            if (occupant == frame) ClearDockForDismantle();
        }
    }
}
