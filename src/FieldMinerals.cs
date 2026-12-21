using System.Collections.Generic;
using ElementData;
using UnityEngine;
using HarmonyLib;
using static Pudding.Slimes.SlimeText;
namespace Pudding.Slimes
{
    internal static class FieldMinerals
    {
        internal const string Tin="PuddingTin", Steam="PuddingTinGas";
        internal static readonly string[] Ids={SlimeField.TinOre,Tin,SlimeField.MoltenTin,Steam,SlimeField.TitaniumOre,SlimeField.Fluorite};
        static readonly SimHashes[] Bases={SimHashes.IronOre,SimHashes.Iron,SimHashes.MoltenIron,SimHashes.IronGas,SimHashes.IronOre,SimHashes.Granite};
        static string Key(string id)=>"STRINGS.ELEMENTS."+id.ToUpperInvariant()+".";
        internal static void Register(SubstanceTable table,Dictionary<SimHashes,Tag> tags){
            string[] zh={"锡矿","锡","熔融锡","气态锡","钛矿","萤石"};
            string[] en={"Tin Ore","Tin","Molten Tin","Tin Vapor","Titanium Ore","Fluorite"};
            string[] desc={"带着银白色斑点的金属矿石，可提炼出锡。","柔软的银白色金属，熔点较低。","流动的液态锡，冷却后凝固。","锡受热汽化产生的金属蒸气。","富含钛的矿石，精炼后可用于组构仿生史莱姆。","带有蓝紫色晶面的原料矿物。"};
            string[] eng={"A silver-flecked ore that can be refined into Tin.","A soft silver metal with a low melting point.","Liquid tin that solidifies as it cools.","Metal vapor from intensely heated tin.","Refine this ore into Titanium for bionic slimes.","A raw mineral with blue-violet crystal facets."};
            for(int i=0;i<Ids.Length;i++){
                string id=Ids[i],title=Pick(zh[i],en[i]);
                var hash=(SimHashes)Hash.SDBMLower(id);
                Strings.Add(Key(id)+"NAME",title);Strings.Add(Key(id)+"DESC",Pick(desc[i],eng[i]));
                tags[hash]=TagManager.Create(id,title);
                if(table.GetSubstance(hash)!=null)continue;
                var src=table.GetSubstance(Bases[i]);
                var color=i==5?new Color32(149,132,233,255):i==4?new Color32(157,139,179,255):new Color32(176,210,217,255);
                table.GetList().Add(ModUtil.CreateSubstance(id,i==2?Element.State.Liquid:i==3?Element.State.Gas:Element.State.Solid,
                    src.anim,src.material,color,color,color));
            }
        }
        internal static void Entries(List<ElementEntry> entries){
            var copy=AccessTools.Method(typeof(object),"MemberwiseClone");
            for(int i=0;i<Ids.Length;i++){
                string id=Ids[i];
                if(entries.Exists(e=>e.elementId==id))continue;
                var original=entries.Find(e=>e.elementId==Bases[i].ToString());
                var e=(ElementEntry)copy.Invoke(original,null);
                e.elementId=id;e.localizationID=Key(id)+"NAME";e.description=Key(id)+"DESC";e.dlcId="";
                e.defaultTemperature=i==2?900:i==3?3100:295;
                e.specificHeatCapacity=i==5?.83f:i==4?.52f:.23f;
                e.thermalConductivity=new[]{4f,67f,30f,1f,4f,1.6f}[i];
                e.molarMass=new[]{150.71f,118.71f,118.71f,118.71f,79.87f,78f}[i];
                if(i==0 || i==4){
                    e.refinedMetalTarget=i==0?Tin:BionicParts.Titanium;
                    e.highTemp=i==0?1500:2116;
                    e.highTempTransitionTarget=i==0?SlimeField.MoltenTin:"PuddingMoltenTitanium";
                }else if(i==5){
                    e.tags=new[]{"BuildableAny","Plumbable"};
                    e.defaultMass=480;e.highTemp=1883f;e.highTempTransitionTarget="Magma";e.lightAbsorptionFactor=.65f;
                }else{
                    if(i>1){e.lowTemp=i==2?505:2875;e.lowTempTransitionTarget=Ids[i-1];}
                    if(i<3){e.highTemp=i==1?505:2875;e.highTempTransitionTarget=Ids[i+1];}
                }
                entries.Add(e);
            }
        }
    }
}
