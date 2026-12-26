using System;
using System.Collections.Generic;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // WorldContainer.Biomes folds all subworlds from one directory into a single row.
    // GeneratedBiomes retains the individual paths, including in existing colonies.
    internal static class DewdropBiomeRows
    {
        internal const string DepthsPage="BIOMEPUDDINGMELT";
        static readonly string[] tokens={"puddingvalley","puddingglimmer","puddingfrosting",
            "puddingsulfursea","puddingwasteland","puddingmelt"};

        internal static List<string> Display(List<string> rows,List<string> generated)
        {
            if(rows==null)return null;
            int index=rows.FindIndex(s=>string.Equals(s,"slime",StringComparison.OrdinalIgnoreCase));
            if(index<0)return rows;
            int mask=0;
            if(generated!=null)foreach(var path in generated){
                if(string.IsNullOrEmpty(path))continue;
                int region=SlimeBiomeCards.Region(path);
                if(region==-1)region=6;
                if(region>=1 && region<=tokens.Length)mask|=1<<(region-1);
            }
            // Old saves without a subworld list still have the starter valley.
            if(generated==null || generated.Count==0)mask=1;
            // A world trait can also add the native wasteland. Its own page
            // already links the Dewdrop variant, so keep just the native row.
            if(rows.Exists(s=>string.Equals(s,"wasteland",StringComparison.OrdinalIgnoreCase)))mask&=~(1<<4);
            var result=new List<string>(rows.Count+tokens.Length);
            var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string s in rows){
                if(string.Equals(s,"slime",StringComparison.OrdinalIgnoreCase)){
                    for(int i=0;i<tokens.Length;i++)
                        if((mask&(1<<i))!=0 && seen.Add(tokens[i]))result.Add(tokens[i]);
                }else if(!string.IsNullOrEmpty(s) && seen.Add(s))result.Add(s);
            }
            return result;
        }

        internal static string DepthsTitle=>Pick("熔胶深层","Molten Gel Depths");
        internal static string DepthsText=>Pick("深渊晶石封住熔融金属和高温金属蒸气。开掘前请做好隔热。",
            "Abyssalite seals in molten metals and hot metal vapors. Insulate before digging.");
        internal static void Register()
        {
            void Row(int n,string name,string text)
            {
                string token=tokens[n], upper=token.ToUpperInvariant();
                string key="STRINGS.SUBWORLDS."+upper+".";
                Strings.Add(key+"NAME",name);
                Strings.Add(key+"DESC",text);
                if(Assets.Sprites==null)return;
                var sprite=SlimeBiomeCards.Picture("BIOME"+upper);
                if(sprite!=null)Assets.Sprites["biomeIconP"+token.Substring(1)]=sprite;
            }
            Row(0,Pick("史莱姆湿谷","Slime Vale"),Pick("凝胶岩环绕着清水潭。蓝史莱姆和翠绿史莱姆在水边觅食。",
                "Gelstone rims freshwater pools where Blue and Verdant Slimes forage."));
            Row(1,Pick("流光洞窟","Glimmer Grotto"),Pick("萤石沿岩缝结晶，流萤史莱姆在荧光菇间穿行。",
                "Fluorite lines the crevices. Firefly Slimes drift among Glowcaps."));
            Row(2,Pick("糖霜丘陵","Frosting Hills"),Pick("冰雪覆盖着糖霜岩，冰息萝卜生长在寒冷的岩隙里。",
                "Snow covers Frosting Stone. Wheezeworts grow in the icy crevices."));
            Row(3,Pick("硫磺海","Sulfur Sea"),Pick("沉积岩围住含硫海水。泥岸生长着绒囊蒲，沙岸上可见椰子树。",
                "Sedimentary rock holds pools of Sulfurous Seawater. Puffpods grow in the mud and Coconut Palms on the sand."));
            Row(4,Strings.Get("STRINGS.SUBWORLDS.WASTELAND.NAME").String,Pick("糖霜岩夹在泥土与硫之间，甜素甲虫在虫果芽间觅食。",
                "Frosting Stone lies between dirt and sulfur. Sweetles forage among Grubfruit Plants."));
            Row(5,DepthsTitle,DepthsText);
        }
    }
}
