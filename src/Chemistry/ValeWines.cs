using System.Collections.Generic;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes.Chemistry
{
    internal static partial class ValeMatter
    {
        static Material[] AddWines(Material[] source)
        {
            var result=new List<Material>(source);
            foreach(var style in WineSet.All)
            foreach(bool reserve in new[]{false,true})
            {
                int rgb=style.Palette[2];
                string zh=style.Flavor+(reserve?" 已在储酒桶中陈化满 50 周期，金色蜡封标明珍品窖藏。":" 储酒桶封桶后陈化满 50 周期成为珍品窖藏。瓶装和管道内不陈化。");
                string en=style.FlavorEn+(reserve?" A gold wax seal marks this Cellar Reserve, aged for 50 cycles.":" Ages only in a sealed Wine Cask. Becomes Cellar Reserve after 50 cycles. Bottles and pipes do not age wine.");
                result.Add(new Material(style.Element(reserve),style.ZhTitle(reserve),style.Title(reserve),
                    zh+" 酒温超过 50 ℃ 时，等质量转化为污染水。",en+" Above 50 °C this becomes an equal mass of Polluted Water.",style.Bank(reserve),(byte)(rgb>>16),(byte)((rgb>>8)&255),(byte)(rgb&255)));
            }
            return result.ToArray();
        }
        static Fluid[] AddWinePhysics(Fluid[] source)
        {
            var result=new List<Fluid>(source);
            foreach(var w in WineSet.All)
            foreach(bool reserve in new[]{false,true})
                result.Add(new Fluid(w.Element(reserve),"冻结"+w.ZhTitle(reserve),"Frozen "+w.Title(reserve),
                    w.Mass,w.Molar,w.Speed,w.MinFlow,w.Cp,w.K,w.Freeze,50f,0f,w.IceCp,w.IceK,w.Opacity,w.Palette));
            return result.ToArray();
        }
        static void RegisterWineTag()
        {
            string title=Pick("酒液","Wine");
            Strings.Add("STRINGS.MISC.TAGS.PUDDINGCELLARWINE",title);
            TagManager.Create(WineSet.Category,title);
        }
    }
}
