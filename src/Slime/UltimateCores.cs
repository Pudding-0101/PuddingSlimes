using System;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Pudding.Slimes
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class Starfall : KMonoBehaviour,ISaveLoadable
    {
        const string Id="PuddingResourceComet";
        [Serialize] string material;
        [Serialize] float kg;
        [Serialize] bool delivered;
        internal static GameObject Create()
        {
            var go=EntityTemplates.CreateEntity(Id,SlimeText.Pick("星辉流星","Starlight Meteor"));
            go.AddOrGet<SaveLoadRoot>();
            go.AddOrGet<LoopingSounds>();
            go.AddOrGet<PrimaryElement>();
            var a=go.AddOrGet<KBatchedAnimController>();
            a.AnimFiles=new[]{Assets.GetAnim("meteor_sand_kanim")};
            a.isMovable=true;
            a.initialAnim="fall_loop";a.initialMode=KAnim.PlayMode.Loop;
            go.AddOrGet<KCircleCollider2D>().radius=.5f;
            go.AddTag(GameTags.HideFromSpawnTool);
            go.transform.localScale=new Vector3(.32f,.32f,1);
            var m=go.AddOrGet<MiniComet>();
            m.flyingSoundID=2;
            m.explosionEffectHash=SpawnFXHashes.MeteorImpactDust;
            m.impactSound="MeteorDamage_Rock";
            m.explosionOreCount=new Vector2I(0,0);
            go.AddOrGet<Starfall>();
            return go;
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            var m=GetComponent<MiniComet>();
            m.explosionOreCount=new Vector2I(0,0);
            m.OnImpact+=Land;
            var a=GetComponent<KBatchedAnimController>();
            a.TintColour=new Color32(207,164,255,255);
            a.Rotation=Mathf.Atan2(m.Velocity.x,-m.Velocity.y)*Mathf.Rad2Deg;
        }
        internal static bool Launch(GameObject caller)
        {
            int cell=Grid.PosToCell(caller);
            var world=caller.GetMyWorld();
            if(!Grid.IsValidCell(cell) || Grid.ExposedToSunlight[cell]==0 || world==null || world.IsModuleInterior)return false;
            var goal=caller.transform.GetPosition();
            var y=world.WorldOffset.y+world.Height-1f;
            if(y<=goal.y+.1f)return false;
            float dx=Math.Min(6f,(y-goal.y)*.12f);
            float x=Mathf.Clamp(goal.x+(UnityEngine.Random.value<.5f?-dx:dx),world.WorldOffset.x+1,world.WorldOffset.x+world.Width-1);
            var pos=new Vector3(x,y,Grid.GetLayerZ(Grid.SceneLayer.FXFront2));
            if(!Grid.IsValidCellInWorld(Grid.PosToCell(pos),caller.GetMyWorldId()))return false;
            bool dlc=Game.IsDlcActiveForCurrentSave(DlcManager.DLC4[0]);
            var item=UltimateRules.Meteor(UnityEngine.Random.Range(0,100),dlc);
            var go=Util.KInstantiate(Assets.GetPrefab(Id),pos);
            var payload=go.GetComponent<Starfall>();
            payload.material=item.Material;payload.kg=item.Kg;
            var pe=go.GetComponent<PrimaryElement>();
            pe.SetElement(item.Material=="PuddingStarDust"?SimHashes.Regolith:(SimHashes)Enum.Parse(typeof(SimHashes),item.Material));
            pe.Mass=item.Kg;pe.Temperature=293.15f;
            go.GetComponent<MiniComet>().Velocity=new Vector2(goal.x-x,goal.y-y).normalized*13f;
            go.SetActive(true);
            return true;
        }
        private void Land()
        {
            if(delivered || !(kg>0) || float.IsInfinity(kg))return;
            var pos=transform.GetPosition()+Vector3.up*1.03f;
            pos.z=Grid.GetLayerZ(Grid.SceneLayer.Ore);
            if(material=="PuddingStarDust"){
                delivered=Goods.Drop(material,pos,kg,293.15f)!=null;
                return;
            }
            var element=UltimateRules.ValidMeteorElement(material) && Enum.TryParse<SimHashes>(material,out var hash)
                ?ElementLoader.FindElementByHash(hash):null;
            if(element==null || element.substance==null){
                Debug.LogWarning("[PuddingSlimes] Starfall material '"+material+"' is unavailable; dropping Regolith instead");
                element=ElementLoader.FindElementByHash(SimHashes.Regolith);
            }
            if(element==null || element.substance==null){
                Debug.LogWarning("[PuddingSlimes] Starfall fallback element Regolith is unavailable; leaving meteor undelivered");
                return;
            }
            element.substance.SpawnResource(pos,kg,293.15f,byte.MaxValue,0);
            delivered=true;
        }
    }
}
