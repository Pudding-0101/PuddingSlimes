using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // The chassis owns its locomotion. Native Capturable + Baggable run the
    // rancher's work, while this component handles the body's side of it.
    public sealed partial class BionicCharge
    {
        private Capturable capture;
        private Baggable bag;
        private Movable mover;
        private string restraint;
        [Serialize] private float tiedTime;
        private float freeing;
        // A click rebuilds the menu before the next TransportTick, even while paused.
        // Only actual capture/trussing and the release animation lock the power control.
        private bool CaptureLocksPower => freeing>0 || restraint=="trussed" ||
            (capture!=null && (capture.IsMarkedForCapture || bag.wrangled ||
                gameObject.HasTag(GameTags.Creatures.Bagged) ||
                gameObject.HasTag(GameTags.Creatures.StunnedForCapture)));
        internal bool InTransit => restraint!=null || CaptureLocksPower;

        void InitCapture()
        {
            capture=GetComponent<Capturable>();
            mover=GetComponent<Movable>();
            bag=GetComponent<Baggable>();
            var clear=GetComponent<Clearable>();
            clear.isClearable=false;
            // A migrated save can have the serialized flag but no restored clear
            // handle. Its disabled MarkForClear never acquired a priority reference.
            AccessTools.Field(typeof(Clearable),"isMarkedForClear")?.SetValue(clear,false);
            GetComponent<KPrefabID>().RemoveTag(GameTags.Garbage);
            clear.RefreshClearableStatus(true);
            if(mover.IsMarkedForMove && !bag.wrangled && !gameObject.HasTag(GameTags.Stored))
                mover.OnClickCancel();
        }

        string TransportLabel()=>freeing>0 ? Pick("解除捆绑","Being released") :
            bag.wrangled ? Pick("已捆绑 · 等待迁移","Trussed · Awaiting relocation") :
            Pick("等待捕获","Awaiting wrangling");

        bool TransportTick(float dt)
        {
            if(capture==null || anim==null)return false;
            bool stored=gameObject.HasTag(GameTags.Stored);
            bool tied=bag.wrangled || gameObject.HasTag(GameTags.Creatures.Bagged);
            if(gameObject.HasTag(GameTags.Creatures.Deliverable)!=tied){
                if(tied)gameObject.AddTag(GameTags.Creatures.Deliverable);
                else gameObject.RemoveTag(GameTags.Creatures.Deliverable);
            }
            if(stored)return true;
            if(tied && !mover.IsMarkedForMove && (tiedTime+=dt)>=300f){
                bag.Free();
                gameObject.RemoveTag(GameTags.Creatures.Deliverable);
                tied=false;
            }
            if(!tied)tiedTime=0;
            string next=tied?"trussed":gameObject.HasTag(GameTags.Creatures.StunnedForCapture)?"capture":
                capture.IsMarkedForCapture?"capture_wait":null;
            if(next!=null){
                if(next!=restraint){
                    motion?.StopAction(false);
                    if(face=="queue_loop")anim.FlipX=preQueueFlip;
                    restraint=next;freeing=0;
                    anim.ClearQueue();
                    anim.Play(next,KAnim.PlayMode.Loop);
                }
                return true;
            }
            if(restraint!=null){
                bool release=restraint=="trussed";
                restraint=null;
                anim.ClearQueue();
                face=BionicRules.Face(false,!PoweredOff && HasEnergy?joules:0);
                asleep=face=="sleep_loop";
                if(release){
                    freeing=.48f;
                    anim.Play("escape");
                    anim.Queue(face,KAnim.PlayMode.Loop);
                    return true;
                }else anim.Play(face,KAnim.PlayMode.Loop);
                // Orders can also be cancelled with a tool, without clicking a menu button.
                Game.Instance?.userMenu?.Refresh(gameObject);
            }
            if(freeing<=0)return false;
            freeing=Mathf.Max(0,freeing-dt);
            if(freeing<=0)Game.Instance?.userMenu?.Refresh(gameObject);
            return true;
        }
    }

    internal static partial class SlimeMaterialPages
    {
        internal static void AddChassis(CodexEntry family)
        {
            foreach(var m in SlimeGuide.Materials){
                int index=Array.IndexOf(BionicParts.Frames,m.Id);
                if(index<0 || family.subEntries.Exists(x=>string.Equals(x.id,m.Id,StringComparison.OrdinalIgnoreCase)))continue;
                var obj=Assets.TryGetPrefab(m.Id);
                if(obj==null)continue;
                var rows=new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(m.Name,rows);
                var sprite=Def.GetUISprite(obj);
                if(sprite.first!=null)CodexEntryGenerator.GenerateImageContainers(new[]{sprite},rows,ContentContainer.ContentLayout.Horizontal);
                rows.Add(new ContentContainer(new List<ICodexWidget>{new CodexText(m.Intro)},ContentContainer.ContentLayout.Vertical));
                rows.Add(SlimeBook.Section(Pick("组装","Assembly"),m.Source));
                rows.Add(SlimeBook.Section(Pick("工作与充电","Work and Charging"),m.Use));
                rows.Add(SlimeBook.Section(Pick("捕获与迁移","Wrangling and Relocation"),
                    Pick("机体不接受清扫指令。请让掌握捕获技能的复制人先捕获机体，再对已捆绑的机体选择移动目的地。迁移期间暂停作业，释放后恢复。","Chassis cannot be swept. Have a rancher wrangle the unit, then choose a destination for the trussed unit. Work pauses during relocation and resumes after release.")));
                CodexEntryGenerator_Elements.GenerateMadeAndUsedContainers(obj.PrefabID(),rows);
                family.subEntries.Add(new SubEntry(m.Id,SlimeFamily.Id.ToString(),rows,m.Name){
                    icon=sprite.first,iconColor=sprite.second,layoutPriority=10+index});
            }
        }
    }
}
