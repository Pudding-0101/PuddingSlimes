using System;
using System.Collections.Generic;
using System.Globalization;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class FadingCore : KMonoBehaviour, ISim1000ms, ISaveLoadable
    {
        // Retain the old field so an existing stack keeps its actual age on upgrade.
        [Serialize] private float elapsed;
        [Serialize] private List<float> lifetimeKg;
        private CoreLife life;
        private PrimaryElement element;
        private Light2D lightSource;
        private RadiationEmitter radiation;
        private bool nuclear,finished,ready;
        private static StatusItem durability,output;
        private int inspected=-1;

        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            // The absorber has already received the kg when AbsorbedBy fires.
            Subscribe((int)GameHashes.AbsorbedBy,AbsorbedBy);
            Subscribe((int)GameHashes.SplitFromChunk,SplitFrom);
            Subscribe((int)GameHashes.SelectObject,SelectionChanged);
        }
        private void SelectionChanged(object data) { inspected=-1; }
        private void Ensure(float initialKg)
        {
            if(life!=null) return;
            element=GetComponent<PrimaryElement>();
            nuclear=gameObject.PrefabID()=="PuddingNuclearCore";
            if(lifetimeKg==null) lifetimeKg=new List<float>();
            life=new CoreLife(nuclear,lifetimeKg);
            life.Restore(initialKg,elapsed);
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            if(finished) return;
            Ensure(GetComponent<PrimaryElement>().Mass);
            if(nuclear) radiation=GetComponent<RadiationEmitter>();
            else lightSource=GetComponent<Light2D>();
            ready=true;
            Apply(true);
            if(durability==null)
            {
                durability=Status("PuddingCoreLife",SlimeText.Pick("核心耐久","Core Lifetime"));
                durability.resolveStringCallback=(_,o)=>((FadingCore)o).LifeText();
                output=Status("PuddingCoreOutput",SlimeText.Pick("核心强度","Core Output"));
                output.resolveStringCallback=(_,o)=>((FadingCore)o).OutputText();
            }
            var sel=GetComponent<KSelectable>();
            sel.AddStatusItem(durability,this);
            sel.AddStatusItem(output,this);
        }
        private static StatusItem Status(string id,string label)
        {
            var item=new StatusItem(id,label,"","",StatusItem.IconType.Info,
                NotificationType.Neutral,false,default(HashedString),showWorldIcon:false);
            item.resolveTooltipCallback=(_,o)=>((FadingCore)o).Hint();
            return item;
        }

        private void AbsorbedBy(object data)
        {
            var other=data as GameObject;
            if(finished || !other || !other.TryGetComponent<FadingCore>(out var to) || to==this) return;
            float added=GetComponent<PrimaryElement>().Mass;
            float total=other.GetComponent<PrimaryElement>().Mass;
            Ensure(added);
            to.Ensure(Math.Max(0,total-added));
            // Keep the two ages distinct, including when one stack is already spent.
            life.Match(added);
            to.life.Match(Math.Max(0,total-added));
            life.Take(added,to.life);
            finished=true;
            Apply(true);
            to.inspected=-1;
            to.Apply();
        }
        private void SplitFrom(object data)
        {
            var source=data as Pickupable;
            if(!source || !source.TryGetComponent<FadingCore>(out var from) || from==this) return;
            float taken=GetComponent<PrimaryElement>().Mass;
            float before=source.PrimaryElement.Mass+taken;
            from.Ensure(before);
            from.life.Match(before);
            Ensure(0);
            lifetimeKg.Clear();
            from.life.Take(taken,life);
            from.inspected=inspected=-1;
            from.Apply();
            Apply();
        }

        private void Apply(bool force=false)
        {
            elapsed=life.Lifetime-life.First;
            if(!ready) return;
            if(nuclear)
            {
                float rate=finished?0:life.Rads;
                if(!radiation || (!force && radiation.emitRads==rate)) return;
                radiation.emitRads=rate;
                // This marks the native component dirty even if it was already on.
                // The sim publishes it on the next registered tick, never on handle -1.
                radiation.SetEmitting(rate>0);
            }
            else
            {
                int brightness=finished?0:life.Lux;
                if(!lightSource || (!force && lightSource.Lux==brightness)) return;
                lightSource.Lux=brightness;
                lightSource.FullRefresh();
            }
        }
        public void Sim1000ms(float dt)
        {
            if(finished || !ready) return;
            float kg=element.Mass;
            // Also handle non-split mass changes made by crafting or other consumers.
            if(kg!=life.Total) { life.Match(kg); inspected=-1; }
            life.Advance(dt);
            float expired=Math.Min(kg,life.Expired);
            if(expired<=0 || gameObject.HasTag(GameTags.Stored))
            {
                Apply();
                return;
            }
            float temp=element.Temperature;
            life.Take(expired,null);
            inspected=-1;
            finished=expired>=kg;
            if(!finished) element.Mass=kg-expired;
            Apply();
            Goods.Drop(nuclear?"PuddingHighCore":"PuddingMidCore",transform.GetPosition(),expired,temp);
            if(finished) gameObject.DeleteObject();
        }

        private static string Number(float n) => n.ToString("#,0.##",CultureInfo.InvariantCulture);
        private string OutputText() => nuclear ? SlimeText.Pick("整堆辐射 ","Stack radiation ")+Number(life.Rads)+SlimeText.Pick(" 拉德/周期"," rads/cycle") :
            SlimeText.Pick("整堆亮度 ","Stack brightness ")+Number(life.Lux)+SlimeText.Pick(" 勒克斯"," lux");
        private string LifeText()
        {
            if(inspected>=0 && inspected<life.Portions)
                return SlimeText.Pick("第 ","Portion ")+(inspected+1)+"/"+life.Portions+SlimeText.Pick(" 份耐久 "," · Time left ")+life.Duration(life.RemainingAt(inspected));
            return (life.Count>1?SlimeText.Pick("最早到期 ","First expiry "):SlimeText.Pick("耐久 ","Time left "))+life.Duration(life.First);
        }
        private string Hint()
        {
            string text=LifeText()+"\n"+OutputText()+SlimeText.Pick("，有效质量 ",", active mass ")+Number(life.Active)+SlimeText.Pick(" kg。\n"," kg.\n")+
                (nuclear?SlimeText.Pick("每千克每周期 250 拉德，半径 4 格。","Each kg emits 250 rads per cycle within 4 tiles."):SlimeText.Pick("每千克 1,800 勒克斯，范围 5 格。","Each kg emits 1,800 lux within 5 tiles."));
            if(life.Count>1) text+=SlimeText.Pick("\n分批到期，最长剩余 ","\nBatches expire separately. Last expiry in ")+life.Duration(life.Last)+SlimeText.Pick("。",".");
            if(life.Expired>0) text+=SlimeText.Pick("\n已失活 ","\nInactive mass ")+Number(life.Expired)+SlimeText.Pick(" kg，离开储存后转化。"," kg. Converts when removed from storage.");
            if(life.Portions>1) text+=SlimeText.Pick("\n按住 Shift 并点击核心，按每 1 kg 查看剩余耐久。完整一枚重 10 kg。","\nShift-click the Core to check the time left on each 1 kg portion. A full Core weighs 10 kg.");
            return text;
        }
        internal bool NextPortion()
        {
            if(!ready || finished || life.Portions<=1) return false;
            if(++inspected<life.Portions) return true;
            inspected=-1;
            return false;
        }
        internal void Overview() { inspected=-1; }
    }
}
