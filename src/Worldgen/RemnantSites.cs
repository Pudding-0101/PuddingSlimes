using System;
using System.Collections.Generic;
using HarmonyLib;
using ProcGenGame;
using TemplateClasses;
using UnityEngine;

namespace Pudding.Slimes
{
    internal static partial class Remnant
    {
        internal static void Sites(GameSpawnData data)
        {
            // Keep the equipment and anchor points from the titanium laboratory.
            // Trim its empty tile and wallpaper layers only for the fractured start.
            var old=new GameSpawnData();
            TitaniumTerrain.InstallLab(old);
            var delta=new Vector2I(LabX-37,LabY-30);
            foreach(var b in old.buildings){
                int x=b.location_x,y=b.location_y;
                if(b.id=="TilePOI" || b.id=="GlassTile"){
                    if((y==40 && (x<33 || x==36 || x>42)) ||
                       (x==46 && y>=37) || (x==47 && y>=34) ||
                       (x==29 && y>=38) || (y==36 && x>=46) ||
                       (y==30 && x==46))continue;
                }
                if(b.id=="PropGravitasWall" && ((x<=32 && y>=37 && y-x>=6) ||
                   (x>=43 && y>=37) || (x>=45 && y>=32) || (x<=29 && y>=34) ||
                   (x==36 && y==32) || (x==43 && y==35)))continue;
                data.buildings.Add(b.Clone(delta));
            }
            foreach(var p in old.otherEntities)
                if(!p.id.StartsWith("GeyserGeneric_",StringComparison.Ordinal))data.otherEntities.Add(p.Clone(delta));
            void Prop(string id,int x,int y,SimHashes e,float t)=>
                data.otherEntities.Add(new Prefab(id,Prefab.Type.Other,x,y,e,273.15f+t));
            Prefab Put(string id,int x,int y,SimHashes e,float t){
                var b=new Prefab(id,Prefab.Type.Building,x,y,e,273.15f+t);
                data.buildings.Add(b);
                return b;
            }
            Prop(BionicParts.Frames[0],DroneX,DroneY,SimHashes.Creature,22);
            Prop(TinVolcano.Prefab,TinX,TinY,SimHashes.IgneousRock,60);
            Prop("GeyserGeneric_"+TitaniumVent.Id,VentX,VentY,SimHashes.IgneousRock,60);
            // Existing 3x3 oxygen pocket to the right of the pod. No template edits.
            Prop(RemnantArchiveConfig.ID,X+4,Y,SimHashes.Unobtanium,21);
            Put("LaunchPad",X,PadY,SimHashes.Iron,10);
            Put("ClusterTelescope",X-10,PadY,SimHashes.IronOre,10);
            Put("GasReservoir",X+10,PadY,SimHashes.IronOre,10);
            foreach(int dx in new[]{-7,-6,5,6})
                Put("GasConduit",X+dx,PadY,SimHashes.IgneousRock,10);
            void Slab(int x,int y,float c,bool window=false)=>
                Put(window?"GlassTile":"TilePOI",x,y,window?SimHashes.Glass:SimHashes.MaficRock,c);
            void Back(int x,int y,float c)=>Put("PropGravitasWall",x,y,SimHashes.Granite,c);
            // Lab entrance has two separated steps and a torn landing.
            foreach(int i in new[]{-16,-15,-13,-12,-11})Slab(LabX+i,LabY+(i==-13?1:0),22);
            // Freezer cellar, missing floor, cracked skylight, burst coolant pipes.
            int sx=StoreX,sy=StoreY;
            for(int i=-11;i<=7;i++){
                if(i!=-6 && i!=5 && i!=6)Slab(sx+i,sy,-20);
                if((i>=-10 && i<=-6) || (i>=-3 && i<=3))Slab(sx+i,sy+5,-20,i==-2||i==0);
                for(int j=1;j<=4;j++)
                    if(i>=-10 && i<=5 && !(i<=-7 && i+j<-6) && !(i>=2 && i+j>6) &&
                       !(i==-5 && j>=3) && !(i==-6 && j>=2))Back(sx+i,sy+j,-20);
            }
            for(int i=-10;i<=-4;i++)Slab(sx+i,sy-3,-20);
            for(int j=-2;j<=1;j++)Prop("PropLadder",sx-6,sy+j,SimHashes.Polypropylene,-20);
            for(int j=1;j<=3;j++)Slab(sx-11,sy+j,-20,j==2);
            Slab(sx+6,sy-1,-20);
            Prop("PropLight",sx-8,sy+4,SimHashes.Steel,-20);
            Prop("PropLight",sx-1,sy+4,SimHashes.Steel,-20);
            Put("StorageLocker",sx-8,sy+1,SimHashes.IgneousRock,-20);
            for(int i=-4;i<=2;i+=6)
                Put("Refrigerator",sx+i,sy+1,SimHashes.Copper,-20)
                    .AssignStorage(new StorageItem("FieldRation",2,253.15f,SimHashes.Creature,null,0,false));
            Prop("PropGravitasShelf",sx+4,sy+1,SimHashes.Iron,-20);
            foreach(int i in new[]{-7,-6,-5,-4,-2,-1})Put("LiquidConduit",sx+i,sy+4,SimHashes.IgneousRock,-20);
            // Hot transfer bay with a broken gantry and exposed oxylite.
            int mx=MineX,my=MineY;
            for(int i=-11;i<=10;i++){
                if(i!=-6 && i!=0)Slab(mx+i,my,MineC);
                if(i>=-10 && i<=-4)Slab(mx+i,my+5,MineC,i==-7);
                if(i>=2 && i<=7 && i!=5)Slab(mx+i,my+6,MineC);
                if(i>=3 && i<=6)Slab(mx+i,my+9,MineC,i==4);
                for(int j=1;j<=4;j++)
                    if((i>=-10 && i<=-4 && j<=i+13) || (i>=-2 && i<=5 && j>i-3))Back(mx+i,my+j,MineC);
            }
            for(int j=5;j<=8;j++)Prop("PropLadder",mx+5,my+j,SimHashes.Polypropylene,MineC);
            for(int j=1;j<=4;j++)Slab(mx-11,my+j,MineC,j==3);
            Prop("PropLight",mx-9,my+4,SimHashes.Steel,MineC);
            Prop("PropLight",mx+4,my+8,SimHashes.Steel,MineC);
            Put("SolidTransferArm",mx-3,my+4,SimHashes.Iron,MineC);
            Put("StorageLocker",mx-9,my+1,SimHashes.IgneousRock,MineC)
                .AssignStorage(new StorageItem(SlimeField.TitaniumOre,250,MineC+273.15f,TitaniumTerrain.Ore,null,0,true));
            for(int i=-6;i<=4;i++)if(i!=0)Put("SolidConduit",mx+i,my+1,SimHashes.IronOre,MineC);
            Prop("PropGravitasRobitcTable",mx+2,my+1,SimHashes.Iron,MineC);
        }

        static bool At(GameObject go,int x,int y){
            if(!go || !ClusterManager.Instance)return false;
            int cell=Grid.PosToCell(go);
            if(!Grid.IsValidCell(cell))return false;
            var world=ClusterManager.Instance.GetWorld(Grid.WorldIdx[cell]);
            return world!=null && world.worldName==Dewdrop.Wreck &&
                cell==Grid.XYToCell(world.WorldOffset.x+x,world.WorldOffset.y+y);
        }
        internal static bool IsDrone(GameObject go)=>At(go,DroneX,DroneY);
        internal static bool IsArm(GameObject go)=>At(go,MineX-3,MineY+4);
    }

    // Only the template instance gets the initial state. Normal manufacture, load,
    // charging and the player-controlled shutdown switch keep their existing rules.
    [HarmonyPatch(typeof(TemplateLoader),nameof(TemplateLoader.PlaceOtherEntities))]
    internal static class RemnantSurvivor
    {
        static void Postfix(Prefab prefab,ref GameObject __result){
            if(prefab.id==BionicParts.Frames[0] && __result &&
               (Remnant.IsDrone(__result) || SlimeDebugTemplates.IsRemnantEquipment(prefab)))
                __result.GetComponent<BionicCharge>()?.RescueState();
        }
    }
    public sealed partial class BionicCharge
    {
        internal void RescueState(){joules=0f;asleep=true;UpdateFace();}
    }

    [HarmonyPatch(typeof(TemplateLoader),nameof(TemplateLoader.PlaceBuilding))]
    internal static class RemnantMiningArm
    {
        static void Postfix(Prefab prefab,ref GameObject __result){
            if(prefab.id=="SolidTransferArm" && __result &&
               (Remnant.IsArm(__result) || SlimeDebugTemplates.IsRemnantEquipment(prefab)))
                __result.GetComponent<BuildingHP>()?.DoDamage(10);
        }
    }
}
