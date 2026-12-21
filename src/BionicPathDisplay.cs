using HarmonyLib;
using UnityEngine;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    public sealed class BionicPathDisplay:KMonoBehaviour
    {
        private static BionicPathDisplay selected;
        private static readonly BionicPathMap map=new BionicPathMap();
        private float refresh;
        private BionicLeash pilot;
        private KSelectable selectable;
        protected override void OnSpawn(){
            base.OnSpawn();
            pilot=GetComponent<BionicLeash>();
            selectable=GetComponent<KSelectable>();
            Subscribe((int)GameHashes.RefreshUserMenu,Menu);
        }
        protected override void OnCleanUp(){
            if(selected==this)selected=null;
            base.OnCleanUp();
        }
        void Menu(object data){
            bool shown=selected==this;
            var help=pilot.Home==null?
                Pick("未分配充电桩。以当前位置预览地形可达性。","Unassigned. Preview paths from the current cell."):
                Pick("青色为可行路径，金色为跳跃。","Reachable paths in cyan, jumps in gold.")+"\n"+BionicRange.Describe(GetComponent<BionicCharge>().Tier);
            Game.Instance.userMenu.AddButton(gameObject,new KIconButtonMenu.ButtonInfo("action_navigable_regions",
                shown?STRINGS.UI.USERMENUACTIONS.DRAWPATHS.NAME_OFF:STRINGS.UI.USERMENUACTIONS.DRAWPATHS.NAME,
                Toggle,tooltipText:help),.1f);
        }
        void Toggle(){
            selected=selected==this?null:this;
            if(selected!=null && NavPathDrawer.Instance!=null)NavPathDrawer.Instance.ClearNavigator();
            refresh=0;
            Game.Instance.userMenu.Refresh(gameObject);
        }
        internal static void Render(NavPathDrawer drawer){
            var view=selected;
            if(view==null)return;
            if(SelectTool.Instance==null || SelectTool.Instance.selected!=view.selectable || drawer.GetNavigator()!=null){
                selected=null;return;
            }
            int c=Grid.PosToCell(view.gameObject);
            if(!Grid.IsValidCell(c) || ClusterManager.Instance==null || Grid.WorldIdx[c]!=ClusterManager.Instance.activeWorldId)return;
            if(Time.unscaledTime>=view.refresh){
                view.pilot.TracePaths(map);
                view.refresh=Time.unscaledTime+.5f;
            }
            if(drawer.material==null || !drawer.material.SetPass(0))return;
            GL.PushMatrix();GL.Begin(GL.LINES);
            try{
                var cyan=new Color(.2f,1f,.95f,.96f);
                var gold=new Color(1f,.78f,.15f,1f);
                GL.Color(cyan);
                for(int i=0;i<map.cells.Count;i++){
                    var pt=Grid.CellToPosCCC(map.cells[i],Grid.SceneLayer.FXFront2);
                    GL.Vertex(pt-Vector3.up*.075f);GL.Vertex(pt+Vector3.up*.075f);
                }
                for(int j=0;j<map.links.Count;j+=2){
                    var a=Grid.CellToPosCCC(map.links[j],Grid.SceneLayer.FXFront2);
                    var b=Grid.CellToPosCCC(map.links[j+1],Grid.SceneLayer.FXFront2);
                    bool jump=a.x!=b.x && (a.y!=b.y || Mathf.Abs(a.x-b.x)>1);
                    GL.Color(jump?gold:cyan);
                    if(jump){
                        var mid=new Vector3((a.x+b.x)*.5f,Mathf.Max(a.y,b.y)+.1f,a.z);
                        GL.Vertex(a);GL.Vertex(mid);GL.Vertex(mid);GL.Vertex(b);
                    }else{GL.Vertex(a);GL.Vertex(b);}
                }
            }finally{GL.End();GL.PopMatrix();}
        }
    }
    [HarmonyPatch(typeof(NavPathDrawer),"OnPostRender")]
    static class BionicPathRenderPatch
    {
        static void Postfix(NavPathDrawer __instance)=>BionicPathDisplay.Render(__instance);
    }
}
