namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        bool hungryFace;
        void UpdateHungerFace()
        {
            // Keep the native eyes and mouth until the wake animation has finished.
            bool next=Comfort.HungryExpression(energy.value,energy.GetMax(),deathStarted,resting,anim?.CurrentAnim?.name);
            if(next==hungryFace) return;
            var controller=GetComponent<SymbolOverrideController>();
            if(controller==null) return;
            const int priority=14;
            if(next)
            {
                if(!Assets.TryGetAnim("pudding_hungry_face_kanim",out var file)) return;
                var build=file.GetData().build;
                var eyes=build.GetSymbol("hungry_eye");
                var mouth=build.GetSymbol("hungry_mouth");
                if(eyes==null || mouth==null) return;
                controller.AddSymbolOverride("eye",eyes,priority);
                controller.AddSymbolOverride("mouth",mouth,priority);
            }
            else
            {
                controller.RemoveSymbolOverride("eye",priority);
                controller.RemoveSymbolOverride("mouth",priority);
            }
            hungryFace=next;
        }
    }
}
