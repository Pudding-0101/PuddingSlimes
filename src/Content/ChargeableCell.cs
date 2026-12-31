using System.Collections.Generic;
using UnityEngine;

namespace Pudding.Slimes
{
    public sealed class ChargeableCell : KMonoBehaviour
    {
        static readonly HashSet<ChargeableCell> cells=new HashSet<ChargeableCell>();
        protected override void OnSpawn(){base.OnSpawn();cells.Add(this);}
        protected override void OnCleanUp(){cells.Remove(this);base.OnCleanUp();}

        internal static void ChargeNearest(int center)
        {
            Pickupable best=null;
            int distance=int.MaxValue;
            var origin=Grid.CellToXY(center);
            foreach(var cell in cells){
                if(!cell)continue;
                var stack=cell.GetComponent<Pickupable>();
                if(!stack || stack.wasAbsorbed || stack.ReservedAmount>0 || stack.PrimaryElement.Units<1f)continue;
                var bin=stack.storage;
                if(bin && (!bin.GetComponent<BuildingComplete>() || bin.GetComponent<ComplexFabricator>()))continue;
                if(!bin && cell.gameObject.HasTag(GameTags.Stored))continue;
                int tile=Grid.PosToCell(bin?bin.gameObject:cell.gameObject);
                if(!StaticCharge.Reaches(center,tile))continue;
                var at=Grid.CellToXY(tile);
                int dx=at.x-origin.x,dy=at.y-origin.y,d=dx*dx+dy*dy;
                if(d<distance){best=stack;distance=d;}
            }
            if(!best || !Assets.TryGetPrefab(Chemistry.PulseOrder.FullCell))return;
            var storage=best.storage;
            var pos=storage?storage.transform.GetPosition():best.transform.GetPosition();
            var one=best.TakeUnit(1f);
            if(!one)return;
            if(one.PrimaryElement.Units!=1f){
                if(storage && !one.storage)storage.Store(one.gameObject,true);
                return;
            }
            var pe=one.PrimaryElement;
            var full=Goods.Drop(Chemistry.PulseOrder.FullCell,pos,pe.Mass,pe.Temperature);
            full.GetComponent<PrimaryElement>().AddDisease(pe.DiseaseIdx,pe.DiseaseCount,"Bio Battery");
            cells.Remove(one.GetComponent<ChargeableCell>());
            if(one.storage)one.storage.ConsumeIgnoringDisease(one.gameObject);
            else Util.KDestroyGameObject(one.gameObject);
            if(storage)storage.Store(full,true);
        }
    }
}
