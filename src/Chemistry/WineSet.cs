using System;

namespace Pudding.Slimes.Chemistry
{
    // The element ID carries the final grade through pipes, bottles, ice and saves.
    // Fractions of a cycle are counted in seconds; never use rounded UI values as input.
    internal static class WineSet
    {
        internal const double Day=600d, Cap=50d*Day;
        internal const float BottleKg=2f,CaskKg=1000f;
        internal static float Portion(float remaining)=>Math.Min(remaining,BottleKg);
        internal static int PortionGerms(int count,float kg,float left)=>
            kg>=left?count:(int)Math.Floor(count*((double)kg/left));
        internal const float SpoilK=323.15f;
        internal static bool Hot(float materialK)=>materialK>SpoilK;
        internal const string Category="PuddingCellarWine";
        internal static double Clamp(double seconds)=>seconds>0d?Math.Min(Cap,seconds):0d;
        internal static double Advance(double seconds,double dt,bool inCask)=>
            Clamp(Clamp(seconds)+(inCask && dt>0d ? dt:0d));
        internal static double Mix(double kg,double age,double addKg,double addAge)
        {
            if(!(addKg>0d))return kg>0d?Clamp(age):0;
            if(!(kg>0d))return Clamp(addAge);
            if(Clamp(age)==Cap && Clamp(addAge)==Cap)return Cap;
            return Clamp((kg*Clamp(age)+addKg*Clamp(addAge))/(kg+addKg));
        }
        internal static bool Mature(double seconds)=>Clamp(seconds)>=Cap;

        internal sealed class Style
        {
            internal readonly string Id,Reserve,Name,En,Flavor,FlavorEn;
            internal readonly float Mass,Molar,Speed,MinFlow,Cp,K,Freeze,IceCp,IceK,Opacity;
            internal readonly int[] Palette;
            internal Style(string key,string name,string en,string zhDesc,string enDesc,float mass,float molar,
                float speed,float flow,float cp,float k,float freeze,float iceCp,float iceK,
                float opacity,params int[] palette)
            {
                Id="PuddingWine"+key;Reserve=Id+"Reserve";Name=name;En=en;Flavor=zhDesc;FlavorEn=enDesc;
                Mass=mass;Molar=molar;Speed=speed;MinFlow=flow;Cp=cp;K=k;Freeze=freeze;
                IceCp=iceCp;IceK=iceK;Opacity=opacity;Palette=palette;
            }
            internal string Element(bool reserve)=>reserve?Reserve:Id;
            internal string ZhTitle(bool reserve)=>reserve?"珍品窖藏·"+Name:Name;
            internal string Title(bool reserve)=>reserve?"Cellar Reserve: "+En:En;
            internal string Bank(bool reserve)=>Element(reserve).Substring(7).ToLowerInvariant();
        }

        // Gameplay coefficients in ONI units. Palette is ordered surface to deep.
        internal static readonly Style[] All={
            new Style("Berry","泡泡莓气泡酒","Sparkling Bubbleberry","细泡沿着瓶壁上升，双莓酒标下透出紫红色。","Tiny bubbles rise through purple berry wine.",
                1015,19.4f,108,.025f,3.96f,.54f,-4.5f,1.98f,1.89f,.34f,
                0xffd4e3,0xec9abf,0xb86194,0x844573,0x522e58),
            new Style("Lemon","柠檬轻酿","Light Lemon Wine","酒色明亮，带着清新的柠檬香。","A clear, pale gold wine with a bright citrus aroma.",
                1005,18.9f,119,.012f,4.02f,.56f,-3f,2.02f,1.96f,.20f,
                0xfff5bf,0xffdf78,0xecad37,0xc47d27,0x915023),
            new Style("Coconut","鲜椰酒","Young Coconut Wine","乳青色的酒液里有淡淡的椰香。","A pale green wine with a delicate coconut aroma.",
                1025,20.1f,88,.065f,3.86f,.48f,-4f,1.92f,1.65f,.43f,
                0xe1ffef,0xb9ecd1,0x80c6ae,0x4d9a8f,0x2a6669),
            new Style("Wheat","冰霜麦啤","Sleet Wheat Ale","深琥珀色的麦啤，泡沫细密。","A deep amber ale with a fine, creamy head.",
                1012,19.1f,101,.035f,3.99f,.55f,-3.5f,2f,1.87f,.38f,
                0xffdfaf,0xe59b63,0xb95f38,0x8b3e2a,0x55232b),
            new Style("Blend","莓柠果酒","Berry Lemon Wine","泡泡莓的甜味衬出柠檬的酸香。","Sweet bubbleberries complement the tart lemon juice.",
                1018,19.7f,104,.03f,3.93f,.52f,-5.5f,1.96f,1.80f,.31f,
                0xffd8c3,0xff9585,0xd84958,0xa03349,0x68233d)
        };
        internal static Style Find(string id)
        {
            foreach(var w in All)if(w.Id==id || w.Reserve==id)return w;
            return null;
        }
    }
}
