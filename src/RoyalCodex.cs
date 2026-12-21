using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    [Flags]
    internal enum RoyalSight { None=0, Princess=1, Queen=2, Both=Princess|Queen }

    public sealed partial class RoyalReunion
    {
        // Discovery is local to the save and survives the animal's death.
        // Real rescues and a completed reunion can also restore pre-discovery saves.
        [Serialize] private bool sawPrincess;
        [Serialize] private bool sawQueen;

        static bool VisibleActor(List<RoyalActor> actors)
        {
            foreach(var actor in actors)
            {
                if(!actor || !actor.gameObject.activeInHierarchy || actor.gameObject.HasTag(GameTags.Stored)) continue;
                int cell=Grid.PosToCell(actor.gameObject);
                if(Grid.IsValidCell(cell) && Grid.IsVisible(cell)) return true;
            }
            return false;
        }

        internal RoyalSight ObserveRoyals()
        {
            if(sawPrincess && sawQueen) return RoyalSight.Both;
            var flight=GetComponent<PrincessFlight>();
            if(!sawPrincess) sawPrincess=met || flight?.PrincessRescued==true || VisibleActor(princesses);
            if(!sawQueen) sawQueen=met || flight?.QueenRescued==true || VisibleActor(queens);
            return (sawPrincess ? RoyalSight.Princess : 0) | (sawQueen ? RoyalSight.Queen : 0);
        }
    }

    // CodexCache flattens each SubEntry into the family page. Keep the original
    // widgets for this cache only and update both lists without rebuilding other mods' pages.
    internal sealed class RoyalCodex
    {
        const string Unknown="？";
        readonly CodexEntry family;
        readonly List<Action<RoyalSight>> apply=new List<Action<RoyalSight>>();
        readonly List<SubEntry> royals=new List<SubEntry>();
        RoyalSight? previous;
        static RoyalCodex current;
        static readonly System.Reflection.FieldInfo converter=AccessTools.Field(typeof(CodexConversionPanel),"Converter");

        internal static RoyalSight References(string text)
        {
            if(string.IsNullOrEmpty(text)) return RoyalSight.None;
            if(text.Contains("Together in the Stable") || text.Contains("A Family Reunited") || text.Contains("母女团圆") || text.Contains("母女共处")) return RoyalSight.Both;
            var need=RoyalSight.None;
            if(text.Contains("Princess") || text.Contains("公主") || text.IndexOf(PrincessConfig.ID,StringComparison.OrdinalIgnoreCase)>=0)
                need|=RoyalSight.Princess;
            if(text.Contains("Queen") || text.Contains("皇后") || text.Contains("星后") || text.IndexOf(QueenConfig.ID,StringComparison.OrdinalIgnoreCase)>=0)
                need|=RoyalSight.Queen;
            return need;
        }

        internal RoyalCodex(CodexEntry page,Dictionary<string,CodexEntry> entries,Sprite unknown)
        {
            family=page;
            foreach(var entry in page.subEntries)
            {
                var who=References(entry.id);
                if(who==RoyalSight.None || entry.contentContainers.Count==0) continue;
                royals.Add(entry);
                BindActor(entry,who,unknown);
            }
            // The index and articles share the same parent. Only the index has
            // links to both royal children in separate widgets.
            foreach(var row in page.contentContainers)
            {
                if(row.content==null) continue;
                bool index=row.content.Count>=page.subEntries.Count &&
                    row.content.Exists(w=>w is CodexText t && IsIndexLink(t.text));
                if(index) BindIndex(row);
                else BindReferences(row,unknown);
            }
            foreach(var pair in entries)
            {
                if(pair.Value==page || pair.Value.contentContainers==null) continue;
                if(!RelatedPage(pair.Key)) continue;
                foreach(var row in pair.Value.contentContainers) BindReferences(row,unknown);
            }
        }

        static bool RelatedPage(string id) => !string.IsNullOrEmpty(id) &&
            (id.IndexOf("PUDDING",StringComparison.OrdinalIgnoreCase)>=0 ||
             id.StartsWith("CRITTERCATEGORY",StringComparison.OrdinalIgnoreCase));

        bool IsIndexLink(string text)
        {
            if(string.IsNullOrEmpty(text)) return false;
            foreach(var entry in royals)
                if(text==STRINGS.UI.FormatAsLink(entry.name,entry.id)) return true;
            return false;
        }

        void BindIndex(ContentContainer index)
        {
            foreach(var widget in index.content)
            {
                if(!(widget is CodexText label)) continue;
                string original=label.text;
                if(label.style==CodexTextStyle.Subtitle)
                {
                    apply.Add(seen=>{
                        int hidden=0;
                        foreach(var sub in royals) if((References(sub.id)&seen)==0) hidden++;
                        int total=family.subEntries.Count;
                        label.text=hidden==0 ? original : string.Format(STRINGS.CODEX.HEADERS.SUBENTRIES,total-hidden,total);
                    });
                    continue;
                }
                foreach(var actor in royals)
                {
                    if(original!=STRINGS.UI.FormatAsLink(actor.name,actor.id)) continue;
                    var need=References(actor.id);
                    apply.Add(seen=>label.text=(seen&need)!=0 ? original : STRINGS.UI.FormatAsLink(Unknown,actor.id));
                }
            }
        }

        void BindActor(SubEntry entry,RoyalSight who,Sprite unknown)
        {
            var original=entry.contentContainers;
            string name=entry.name,sort=entry.sortString;
            var icon=entry.icon;
            var mask=new List<ContentContainer>{new ContentContainer(new List<ICodexWidget>{
                new CodexImage(96,96,unknown),new CodexText(Unknown,CodexTextStyle.Subtitle)
            },ContentContainer.ContentLayout.Vertical)};
            apply.Add(seen=>{
                bool visible=(seen&who)!=0;
                entry.name=visible ? name : Unknown;
                entry.sortString=visible ? sort : Unknown;
                entry.icon=visible ? icon : unknown;
                var next=visible ? original : mask;
                if(entry.contentContainers==next) return;
                var rows=family.contentContainers;
                int at=rows.IndexOf(entry.contentContainers[0]);
                if(at>=0)
                {
                    foreach(var row in entry.contentContainers) rows.Remove(row);
                    rows.InsertRange(at,next);
                }
                entry.contentContainers=next;
            });
        }

        void BindReferences(ContentContainer row,Sprite unknown)
        {
            if(row?.content==null) return;
            var widgets=row.content;
            for(int j=0;j<widgets.Count;j++)
            {
                int i=j;
                var original=widgets[i];
                RoyalSight need;
                if(original is CodexText text) need=References(text.text);
                else if(original is CodexTextWithTooltip tip) need=References(tip.text)|References(tip.tooltip);
                else if(original is CodexIndentedLabelWithIcon item) need=References(item.label?.text);
                else if(original is CodexLabelWithIcon icon) need=References(icon.label?.text);
                else if(original is CodexConversionPanel panel && converter?.GetValue(panel) is GameObject source && source)
                    need=References(source.PrefabID().ToString());
                else continue;
                if(need==RoyalSight.None) continue;
                ICodexWidget hidden=new CodexText(Unknown);
                if(original is CodexIndentedLabelWithIcon || original is CodexLabelWithIcon || original is CodexConversionPanel)
                    hidden=new CodexIndentedLabelWithIcon(Unknown,CodexTextStyle.Body,new Tuple<Sprite,Color>(unknown,Color.white));
                apply.Add(seen=>widgets[i]=(seen&need)==need ? original : hidden);
            }
        }

        internal void Show(RoyalSight seen,Dictionary<SubEntry,GameObject> buttons)
        {
            if(previous==seen) return;
            foreach(var update in apply) update(seen);
            previous=seen;
            if(buttons==null) return;
            foreach(var entry in royals)
                if(buttons.TryGetValue(entry,out var button) && button)
                {
                    var label=button.GetComponentInChildren<LocText>(true);
                    if(label) label.text=entry.name;
                }
        }

        internal static void Reset()
        {
            current=null;
            var entries=CodexCache.entries;
            if(entries==null || !entries.TryGetValue(CodexCache.FormatLinkID(SlimeFamily.Id.ToString()),out var page)) return;
            current=new RoyalCodex(page,entries,Assets.GetSprite("unknown"));
            // Save components can finish loading after the menu has initialized.
            current.Show(RoyalSight.None,null);
        }

        static RoyalSight Discoveries()
        {
            var save=SaveGame.Instance;
            var record=save ? save.GetComponent<RoyalReunion>() : null;
            return record ? record.ObserveRoyals() : RoyalSight.None;
        }

        internal static void Refresh(Dictionary<SubEntry,GameObject> buttons)
        {
            current?.Show(Discoveries(),buttons);
        }

        internal static void Reopen(CodexScreen screen)
        {
            // Reopening the management menu can reuse the rendered article without
            // running either ChangeArticle or FilterSearch. Refresh only an affected page.
            if(current!=null && screen.gameObject.activeInHierarchy &&
                RelatedPage(screen.activeEntryID) && current.previous!=Discoveries())
                screen.ChangeArticle(screen.activeEntryID);
        }
    }

    [HarmonyPatch(typeof(CodexCache),nameof(CodexCache.CodexCacheInit))]
    internal static class RoyalCodexInit
    {
        static void Postfix() => RoyalCodex.Reset();
    }
    [HarmonyPatch(typeof(CodexScreen),nameof(CodexScreen.ChangeArticle))]
    internal static class RoyalCodexArticle
    {
        static void Prefix(Dictionary<SubEntry,GameObject> ___subEntryButtons) => RoyalCodex.Refresh(___subEntryButtons);
    }
    [HarmonyPatch(typeof(CodexScreen),"FilterSearch")]
    internal static class RoyalCodexSearch
    {
        static void Prefix(Dictionary<SubEntry,GameObject> ___subEntryButtons) => RoyalCodex.Refresh(___subEntryButtons);
    }
    [HarmonyPatch(typeof(ManagementMenu),nameof(ManagementMenu.ToggleScreen))]
    internal static class RoyalCodexReopen
    {
        static void Postfix(ManagementMenu.ScreenData screenData)
        {
            if(screenData?.screen is CodexScreen screen) RoyalCodex.Reopen(screen);
        }
    }
}
