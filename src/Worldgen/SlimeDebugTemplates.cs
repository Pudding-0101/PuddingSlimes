using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ProcGenGame;
using TemplateClasses;
using static Pudding.Slimes.SlimeText;
using Cell = TemplateClasses.Cell;

namespace Pudding.Slimes
{
    // Only the selected entry is built. No debug-only template is registered in the
    // world generator, written to StreamingAssets, or added to the global template cache.
    internal static class SlimeDebugTemplates
    {
        internal const string Root="PuddingSlimes::";
        const string Bases="bases", Sites="poi", Vents="geysers", Rooms="interiors";
        internal static string[] Folders=>new[]{Bases,Sites,Vents,Rooms};
        internal static string Caption(string name)
        {
            switch(name){
                case Bases:return Pick("起始基地","bases");
                case Sites:return Pick("固定结构","poi");
                case Vents:return Pick("间歇泉与火山","geysers");
                case Rooms:return Pick("火箭内部","interiors");
                default:return "Slime";
            }
        }

        internal sealed class Entry
        {
            internal readonly string Key,Label;
            internal readonly Func<TemplateContainer> Create;
            internal Entry(string key,string label,Func<TemplateContainer> create)
            {
                Key=key;Label=label;Create=create;
            }
        }

        internal static IEnumerable<Entry> List(string folder,Func<string,TemplateContainer> read)
        {
            Entry File(string path,string title)=>new Entry(path,title,()=>read(path));
            const string titanium="GeyserGeneric_"+TitaniumVent.Id;
            switch(folder){
                case Bases:
                    yield return File(Dewdrop.ValeBase,Pick("小凝露星","Little Dewdrop"));
                    yield return File(Dewdrop.ClassicValeBase,Pick("凝露星（经典）","Dewdrop (Classic)"));
                    yield return new Entry("remnant_base",Pick("富钛星残骸基地","Remnant Base"),()=>RemnantBase(read(Dewdrop.ValeBase)));
                    break;
                case Sites:
                    yield return new Entry("lab",Pick("富钛星组构实验室","Titanium Lab"),
                        ()=>Crop(true,37,35,10,5));
                    yield return new Entry("remnant_lab",Pick("残骸组构实验室","Ruined Lab"),
                        ()=>Crop(false,Remnant.LabX-3,Remnant.LabY+5,13,5));
                    yield return new Entry("freezer",Pick("残骸冷藏库","Cold Storage"),
                        ()=>Crop(false,Remnant.StoreX,Remnant.StoreY+1,12,5));
                    yield return new Entry("mine",Pick("残骸自动矿场","Automated Mine"),
                        ()=>Crop(false,Remnant.MineX,Remnant.MineY+4,12,6));
                    yield return new Entry("launch",Pick("残骸废弃发射场","Abandoned Launch Site"),
                        ()=>Crop(false,Remnant.X,Remnant.PadY+2,12,3));
                    yield return new Entry("landing",Pick("凝露星碎片降落台","Shard Landing Pad"),Landing);
                    yield return File(Dewdrop.Spring,Pick("硫磺海椰树泉池","Sulfur Sea Oasis"));
                    yield return new Entry("archive",Pick("应急技术档案库","Research Archive"),
                        ()=>Fixture(RemnantArchiveConfig.ID));
                    yield return new Entry("assembler",Pick("遗迹组构仪与储物柜","Assembler and Locker"),
                        ()=>Fixture(BionicParts.Ruin));
                    yield return new Entry("locker",Pick("尘封储物柜","Dusty Locker"),
                        ()=>Fixture(FossilLockerConfig.ID));
                    break;
                case Vents:
                    yield return new Entry("tin",Pick("锡火山","Tin Volcano"),()=>Vent(TinVolcano.Prefab));
                    yield return new Entry("titanium",Pick("钛氮喷孔","Titanium-Nitrogen Vent"),()=>Vent(titanium));
                    yield return new Entry("seawater",Pick("含硫海水泉","Sulfurous Seawater Geyser"),
                        ()=>Vent("GeyserGeneric_"+Dewdrop.SpringId));
                    yield return File(Dewdrop.SeaVent+"steam",Pick("硫磺海蒸汽喷孔","Sea Steam Vent"));
                    yield return File(Dewdrop.SeaVent+"chlorine_gas",Pick("硫磺海氯气喷孔","Sea Chlorine Vent"));
                    yield return File(Dewdrop.SeaVent+"methane",Pick("硫磺海天然气喷孔","Sea Natural Gas Vent"));
                    yield return File(Dewdrop.SeaVent+"hot_hydrogen",Pick("硫磺海氢气喷孔","Sea Hydrogen Vent"));
                    yield return new Entry("buried_titanium",Pick("富钛星埋藏钛氮喷孔","Buried Titanium Vent"),
                        ()=>Crop(true,55,9,3,4));
                    yield return new Entry("remnant_tin",Pick("残骸埋藏锡火山","Remnant Tin Volcano"),
                        ()=>Crop(false,Remnant.TinX,Remnant.TinY+2,8,5));
                    yield return new Entry("remnant_titanium",Pick("残骸埋藏钛氮喷孔","Remnant Titanium Vent"),
                        ()=>Crop(false,Remnant.VentX,Remnant.VentY+2,8,5));
                    break;
                case Rooms:
                    yield return File(RoyalHabitatConfig.Interior,Pick("皇家太空员舱","Royal Spacefarer Module"));
                    break;
            }
        }

        static TemplateContainer RemnantBase(TemplateContainer source)
        {
            if(source==null)return null;
            var pod=RemnantStamp.StartingPod(source);
            pod.otherEntities=new List<Prefab>(source.otherEntities);
            pod.otherEntities.Add(new Prefab(RemnantArchiveConfig.ID,Prefab.Type.Other,4,0,SimHashes.Unobtanium,294.15f));
            return pod;
        }

        // TemplateLoader receives the original Prefab references. Mark only the two
        // copies that need a starting state away from their normal world coordinates.
        static readonly ConditionalWeakTable<Prefab,object> remnantEquipment=new ConditionalWeakTable<Prefab,object>();
        internal static bool IsRemnantEquipment(Prefab p)=>remnantEquipment.TryGetValue(p,out _);

        // Select a single site from the same terrain and spawn lists as worldgen.
        // A fixed sample seed keeps the stamp repeatable without consuming game RNG.
        static TemplateContainer Crop(bool moon,int cx,int cy,int rx,int ry)
        {
            var data=new GameSpawnData();
            if(moon)TitaniumTerrain.InstallLab(data);else Remnant.Sites(data);
            var terrain=moon?TitaniumTerrain.Generate(0,Array.Empty<string>(),null):Remnant.Paint(0,Array.Empty<string>());
            int width=moon?TitaniumTerrain.W:Remnant.W;
            var cells=new List<Cell>();
            for(int y=-ry;y<=ry;y++)for(int x=-rx;x<=rx;x++){
                var c=terrain[cx+x+(cy+y)*width];
                cells.Add(new Cell(x,y,c.element,c.temp,c.mass,null,0));
            }
            var offset=new Vector2I(-cx,-cy);
            List<Prefab> Local(List<Prefab> entries)=>entries.FindAll(p=>
                Math.Abs(p.location_x-cx)<=rx && Math.Abs(p.location_y-cy)<=ry).ConvertAll(p=>p.Clone(offset));
            var buildings=Local(data.buildings);
            var entities=Local(data.otherEntities);
            if(!moon){
                foreach(var b in buildings)if(b.id=="SolidTransferArm")remnantEquipment.Add(b,new object());
                foreach(var p in entities)if(p.id==BionicParts.Frames[0])remnantEquipment.Add(p,new object());
            }
            return Stamp(cells,buildings,entities);
        }

        static TemplateContainer Stamp(List<Cell> cells,List<Prefab> buildings,List<Prefab> entities)
        {
            var stamp=new TemplateContainer();
            stamp.Init(cells,buildings,null,null,entities);
            return stamp;
        }

        static List<Cell> Platform(int left,int right,int top,SimHashes floor,float kg,float temp)
        {
            var cells=new List<Cell>();
            for(int x=left;x<=right;x++){
                cells.Add(new Cell(x,-2,floor,temp,kg,null,0));
                for(int y=-1;y<=top;y++)cells.Add(new Cell(x,y,SimHashes.Vacuum,0,0,null,0));
            }
            return cells;
        }

        static TemplateContainer Vent(string id)=>Stamp(Platform(-1,2,2,SimHashes.Unobtanium,20000,333.15f),
            null,new List<Prefab>{new Prefab(id,Prefab.Type.Other,0,-1,SimHashes.IgneousRock,333.15f)});

        static TemplateContainer Landing()=>Stamp(Platform(-6,6,2,SimHashes.MaficRock,1600,280),
            new List<Prefab>{new Prefab("LaunchPad",Prefab.Type.Building,0,-1,SimHashes.Iron,293.15f)},null);

        static TemplateContainer Fixture(string id)
        {
            bool pair=id==BionicParts.Ruin;
            int radius=pair?3:id==RemnantArchiveConfig.ID?1:0;
            var cells=Platform(-radius,radius,pair?2:1,SimHashes.MaficRock,1600,295.15f);
            var objects=new List<Prefab>{new Prefab(pair?FossilLockerConfig.ID:id,Prefab.Type.Other,
                pair?3:0,-1,SimHashes.Unobtanium,295.15f)};
            return Stamp(cells,pair?new List<Prefab>{new Prefab(id,Prefab.Type.Building,-1,-1,SimHashes.Iron,295.15f)}:null,objects);
        }
    }
}
