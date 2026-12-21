// Exercise the production discovery and reversible page updates outside Unity.
using System;
using System.Collections.Generic;
using System.Linq;
using Pudding.Slimes;
using UnityEngine;
namespace HarmonyLib {
    class HarmonyPatch:Attribute {public HarmonyPatch(Type t,string method){}}
    static class AccessTools {public static System.Reflection.FieldInfo Field(Type t,string n)=>t.GetField(n);}
}
namespace KSerialization {class Serialize:Attribute{}}
namespace UnityEngine {
    class Sprite{}
    class Color {public static Color white=new Color();}
    public class Obj {public static implicit operator bool(Obj x)=>x!=null;}
    class GameObject:Obj {
        public string id; public bool activeInHierarchy=true,stored,visible;
        public LocText label=new LocText();
        public T GetComponentInChildren<T>(bool unused) where T:class=>label as T;
        public string PrefabID()=>id;
        public bool HasTag(int t)=>stored;
    }
}
class LocText:Obj {public string text;}
class GameTags {public const int Stored=1;}
class Grid {
    public static int PosToCell(GameObject g)=>g.visible?1:0;
    public static bool IsValidCell(int c)=>c>=0;
    public static bool IsVisible(int c)=>c==1;
}
class RoyalActor:Obj {public GameObject gameObject=new GameObject();}
class PrincessFlight {public bool PrincessRescued,QueenRescued;}
class SaveGame:Obj {
    public static SaveGame Instance;
    public RoyalReunion record=new RoyalReunion();
    public T GetComponent<T>() where T:class=>record as T;
}
namespace Pudding.Slimes {
    public sealed partial class RoyalReunion:Obj {
        internal bool met;
        internal PrincessFlight flight=new PrincessFlight();
        internal List<RoyalActor> princesses=new List<RoyalActor>(),queens=new List<RoyalActor>();
        T GetComponent<T>() where T:class=>flight as T;
        internal RoyalReunion Reload()=>new RoyalReunion{sawPrincess=this.sawPrincess,sawQueen=this.sawQueen};
    }
}
class PrincessConfig {public const string ID="PuddingPrincessSlime";}
class QueenConfig {public const string ID="PuddingQueenSlime";}
class SlimeFamily {public const string Id="PuddingSlimeSpecies";}
class Assets {public static Sprite unknown=new Sprite();public static Sprite GetSprite(string id)=>id=="unknown"?unknown:null;}
namespace STRINGS {
    class UI {public static string FormatAsLink(string text,string id)=>"<link=\""+id.ToUpperInvariant()+"\">"+text+"</link>";}
    class CODEX {public class HEADERS {public const string SUBENTRIES="条目（{0}/{1}）";}}
}
class ManagementMenu {
    public class ScreenData {public object screen=null;}
    public void ToggleScreen(ScreenData screenData){}
}
class CodexScreen {
    public GameObject gameObject=new GameObject();
    public string activeEntryID=SlimeFamily.Id;
    public int changes;
    public void ChangeArticle(string id){changes++;}
}
class CodexCache {
    public static Dictionary<string,CodexEntry> entries=new Dictionary<string,CodexEntry>();
    public static string FormatLinkID(string id)=>id.ToUpperInvariant();
    public static void CodexCacheInit(){}
}
class CodexEntry {
    public List<SubEntry> subEntries=new List<SubEntry>();
    public List<ContentContainer> contentContainers=new List<ContentContainer>();
}
class SubEntry {
    public string id,name,sortString;public Sprite icon=new Sprite();
    public List<ContentContainer> contentContainers=new List<ContentContainer>();
}
interface ICodexWidget{}
class ContentContainer {
    public enum ContentLayout{Vertical}
    public List<ICodexWidget> content;
    public ContentContainer(List<ICodexWidget> w,ContentLayout layout){content=w;}
}
enum CodexTextStyle {Body,Subtitle}
class CodexText:ICodexWidget {
    public string text;public CodexTextStyle style;
    public CodexText(string s,CodexTextStyle k=0){text=s;style=k;}
}
class CodexImage:ICodexWidget {
    public Sprite sprite;
    public CodexImage(int w,int h,Sprite image){sprite=image;}
}
class CodexTextWithTooltip:ICodexWidget {public string text="",tooltip="";}
class CodexLabelWithIcon:ICodexWidget {public CodexText label=new CodexText("");}
class CodexIndentedLabelWithIcon:ICodexWidget {
    public CodexText label;public Sprite sprite;
    public CodexIndentedLabelWithIcon(string s,CodexTextStyle style,Tuple<Sprite,Color> pair){label=new CodexText(s,style);sprite=pair.Item1;}
}
class CodexConversionPanel:ICodexWidget {public GameObject Converter;}
static class RoyalCodexTests {
    static int n;
    static void Check(bool result,string label){if(!result)throw new Exception(label);n++;}
    static ContentContainer Row(params ICodexWidget[] w)=>new ContentContainer(w.ToList(),ContentContainer.ContentLayout.Vertical);
    static void Main(){
        var f=new CodexEntry();
        var index=Row(new CodexText("条目（17/17）",CodexTextStyle.Subtitle));
        f.contentContainers.Add(index);
        SubEntry Add(string id,string name){
            var e=new SubEntry{id=id,name=name,sortString=name};
            index.content.Add(new CodexText(STRINGS.UI.FormatAsLink(name,id)));
            e.contentContainers.Add(Row(new CodexImage(96,96,e.icon)));
            e.contentContainers.Add(Row(new CodexText(name+"专属说明")));
            if(id==QueenConfig.ID||id==PrincessConfig.ID)e.contentContainers.Add(Row(new CodexText("母女团圆")));
            f.contentContainers.AddRange(e.contentContainers);f.subEntries.Add(e);
            return e;
        }
        for(int i=0;i<15;i++) Add("id"+i,"普通"+i);
        var p=Add(PrincessConfig.ID,"公主史莱姆");var q=Add(QueenConfig.ID,"史莱姆皇后");
        var originals=f.contentContainers.ToArray();
        var buttons=new Dictionary<SubEntry,GameObject>{{p,new GameObject()},{q,new GameObject()}};
        var links=Row(new CodexText("公主赠礼"),new CodexText(STRINGS.UI.FormatAsLink("史莱姆皇后",q.id)),
            new CodexConversionPanel{Converter=new GameObject{id=p.id}},
            new CodexIndentedLabelWithIcon("史莱姆皇后",0,Tuple.Create(q.icon,Color.white)));
        CodexCache.entries[SlimeFamily.Id.ToUpperInvariant()]=f;
        CodexCache.entries["PUDDINGRAINBOWJELLY"]=new CodexEntry{contentContainers={links}};
        RoyalCodex.Reset();
        // The native UI creates search buttons from the current subentry names.
        foreach(var b in buttons)b.Value.label.text=b.Key.name;
        void Verify(bool princess,bool queen){
            RoyalCodex.Refresh(buttons);
            int count=15+(princess?1:0)+(queen?1:0);
            Check(((CodexText)index.content[0]).text=="条目（"+count+"/17）","index total");
            foreach(var e in new[]{p,q}){
                bool visible=e==p?princess:queen;
                string expected=visible?(e==p?"公主史莱姆":"史莱姆皇后"):"？";
                Check(e.name==expected && e.sortString==expected && buttons[e].label.text==expected,"search result");
                Check(((CodexText)index.content[e==p?16:17]).text==STRINGS.UI.FormatAsLink(expected,e.id),"index link");
                Check((e.icon==Assets.unknown)==!visible && ((CodexImage)e.contentContainers[0].content[0]).sprite==e.icon,"portrait");
                Check(e.contentContainers.Count==(visible?3:1) && e.contentContainers.All(c=>f.contentContainers.Contains(c)),"shared anchors");
            }
            var all=string.Concat(f.contentContainers.Skip(1).SelectMany(c=>c.content).OfType<CodexText>().Select(t=>t.text));
            Check(all.Contains("公主")==princess && all.Contains("皇后")==queen,"no hidden descriptions");
            Check(all.Contains("母女团圆")== (princess&&queen),"joint story");
            Check((((CodexText)links.content[0]).text=="？")==!princess && (((CodexText)links.content[1]).text=="？")==!queen,"item links");
            Check((links.content[2] is CodexConversionPanel)==princess && (((CodexIndentedLabelWithIcon)links.content[3]).sprite==Assets.unknown)==!queen,"native diagrams");
            Check(f.contentContainers.Count==33+2*(count-15),"no leftover rows");
            if(princess&&queen)Check(f.contentContainers.SequenceEqual(originals),"original order restored");
        }
        Verify(false,false);
        var save=SaveGame.Instance=new SaveGame();
        var visitor=new RoyalActor(); save.record.princesses.Add(visitor); Verify(false,false);
        visitor.gameObject.visible=true; visitor.gameObject.stored=true; Verify(false,false);
        visitor.gameObject.stored=false;
        var screen=new CodexScreen();
        screen.gameObject.activeInHierarchy=false;RoyalCodex.Reopen(screen);
        Check(screen.changes==0,"ignore hidden screen");
        screen.gameObject.activeInHierarchy=true;screen.activeEntryID="HOME";RoyalCodex.Reopen(screen);
        Check(screen.changes==0,"unrelated pages untouched");
        screen.activeEntryID=SlimeFamily.Id;RoyalCodex.Reopen(screen);
        Check(screen.changes==1,"refresh cached species page");
        Verify(true,false);
        RoyalCodex.Reopen(screen);Check(screen.changes==1,"stable page not reloaded");
        save.record.princesses.Clear();save.record=save.record.Reload();Verify(true,false);
        save.record.queens.Add(new RoyalActor{gameObject={visible=true}});Verify(true,true);
        var other=SaveGame.Instance=new SaveGame();Verify(false,false);
        other.record.queens.Add(new RoyalActor{gameObject={visible=true}});Verify(false,true);
        SaveGame.Instance=save;Verify(true,true);
        SaveGame.Instance=new SaveGame();SaveGame.Instance.record.flight.PrincessRescued=true;Verify(true,false);
        SaveGame.Instance.record.flight.QueenRescued=true;Verify(true,true);
        SaveGame.Instance=new SaveGame();SaveGame.Instance.record.met=true;Verify(true,true);
        Console.WriteLine("PASS "+n+" royal discovery checks (save changes, portraits, links, search, diagrams and reunion)");
    }
}
