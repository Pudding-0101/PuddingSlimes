using System;
using System.Collections.Generic;
using HarmonyLib;
using ProcGenGame;
using TemplateClasses;
using static System.Math;

namespace Pudding.Slimes
{
    // Local coordinates only. The cluster offsets this world and its GameSpawnData after settle.
    [HarmonyPatch(typeof(WorldGen),nameof(WorldGen.RenderToMap))]
    internal static class TitaniumTerrain
    {
        internal const string Moon="expansion1::worlds/PuddingTitaniumMoonlet";
        internal const int W=64,H=96;
        internal const string LockerId="PuddingFossilLocker";
        static readonly int[] Surface={60,60,59,58,57,56,55,56,57,57,57,57,57,57,57,57,57,57,57,57,57,57,57,57,57,57,57,57,56,55,56,58,59,60,60,59,59,58,57,57,56,56,55,55,55,55,55,55,55,55,55,55,55,55,55,56,57,57,56,55,55,56,57,57};
        static readonly int[] Levels={0,8,21,30,41,50,62},Celsius={75,66,46,26,16,-10,-35};
        static readonly (int x,int y,double rx,double ry,float kg,float kelvin)[] Lenses={
            (12,40,7.6,7.3,1.5f,281.15f),(39,48,7.6,3.8,2f,263.15f),
            (54,32,4.6,7.7,2.6f,299.15f),(31,15,13.2,6.2,4f,328.15f)};
        internal static readonly SimHashes Ore=(SimHashes)Hash.SDBMLower("PuddingTitaniumOre"), Gas=(SimHashes)Hash.SDBMLower("PuddingNitrogen");
        internal struct Rock
        {
            internal SimHashes element;
            internal float mass,temp;
            internal Rock(SimHashes id,float kg,float k){element=id;mass=kg;temp=k;}
        }
        internal static bool IsSky(int x,int y)=>x>=2 && x<W-2 && y<H && y>Surface[x];

        static float Temp(int x,int y,double u){
            int k=1;while(y>Levels[k])k++;
            double a=(y-Levels[k-1])/(double)(Levels[k]-Levels[k-1]);
            return 273.15f+(float)Round(Celsius[k-1]+a*(Celsius[k]-Celsius[k-1])+2.5*Sin(x*.17+u)*Sin(y*.19),1);
        }
        internal static Rock[] Generate(int seed,string[] traits,float[] density){
            var map=new Rock[W*H];
            var trials=new List<TitaniumOreBudget.Candidate>();
            var seams=new List<(double score,int i)>();
            double phase=seed*.61803398875,u=2*PI*(phase-Floor(phase));
            TitaniumOreBudget.Candidate Grade(int i){
                var d=density!=null && i<density.Length?density[i]:.5f;
                return new TitaniumOreBudget.Candidate(i,Surface[i%W]-i/W,float.IsNaN(d)?.5:Min(1,Max(0,d)));
            }
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                int i=x+y*W,sy=Surface[x];
                if(y>sy || (x>=27&&x<=47&&y>=30&&y<=40)){
                    map[i]=new Rock(SimHashes.Vacuum,0,0);continue;
                }
                float t=Temp(x,y,u);
                if(x<2||x>61||y<2){map[i]=new Rock(SimHashes.Unobtanium,20000,t);continue;}
                if(x>=52&&x<=59&&y>=5&&y<=12){
                    map[i]=y==6&&x>=54&&x<=57?new Rock(SimHashes.Unobtanium,20000,t):new Rock(SimHashes.Obsidian,1000,t);
                    continue;
                }
                if(x>=24&&x<=26&&y>=31&&y<=57){map[i]=new Rock(SimHashes.IgneousRock,1840,t);continue;}
                if(y>=sy-3){
                    map[i]=y==sy&&!(x>=8&&x<=27)&&!(x>=43&&x<=55)?new Rock(SimHashes.Regolith,1000,t):new Rock(SimHashes.MaficRock,1600,t);
                    continue;
                }
                map[i]=y<7+2*Sin(x*.32+u)?new Rock(SimHashes.Obsidian,1000,t):
                    new Rock(Cos(.245*x+.17*y)+.63*Sin(.37*y-.09*x+u)>.08?SimHashes.Granite:SimHashes.IgneousRock,1840,t);
                double ring=100;
                for(int k=0;k<Lenses.Length;k++){
                    var lens=Lenses[k];
                    double dx=(x-lens.x)/lens.rx,dy=(y-lens.y)/lens.ry,r=Sqrt(dx*dx+dy*dy),ang=Atan2(dy,dx);
                    ring=Min(ring,Abs(r-1.24)*Min(lens.rx,lens.ry));
                    if(x<3||x>60||(k==0&&y>47)||(k==2&&x<50)||(k==1&&(y<43||y>52)))continue;
                    if(r<=1+.075*Sin(3*ang+u)+.059*Cos(5*ang-u)+.04*Cos(8*ang)){
                        map[i]=new Rock(Gas,lens.kg,lens.kelvin);break;
                    }
                }
                if(map[i].element==Gas)continue;
                if(x>=8&&x<=17&&y>=50&&y<=53){trials.Add(Grade(i));continue;}
                if(y<4 || ((x==22||x==23)&&y>=30) || (x>=26&&x<=48&&y>=29&&y<=41))continue;
                double score=Min(Min(.95*ring+.72,.56*Abs(x-(11+.46*y+4*Sin(.21*y+u)))),
                    Min(.62*Abs(x-(40+.27*y+5*Cos(.18*y+u))),.91*Abs(y-(9+.15*x+4*Sin(.22*x+u)))));
                score+=.56*Sin(x*.98+y*.44+u)+.4*Cos(y*1.12-.44*x)+.22*Sin(1.89*(x+y)+u)+.5*Cos(x*.29-y*.27+u);
                seams.Add((score,i));
            }
            seams.Sort();
            foreach(var entry in seams)trials.Add(Grade(entry.i));
            foreach(var d in TitaniumOreBudget.Allocate(seed,traits,trials))map[d.Cell]=new Rock(Ore,d.Kg,map[d.Cell].temp);
            return map;
        }
        internal static void InstallLab(GameSpawnData data){
            void Place(string id,int x,int y,SimHashes material=SimHashes.Granite)=>
                data.buildings.Add(new Prefab(id,Prefab.Type.Building,x,y,material,295.15f));
            // Two decks, stepped shoulders. Solid structure and background panels use
            // separate layers. Keep the assembler and its locker clear.
            void Prop(string id,int x,int y,SimHashes material=SimHashes.Granite)=>
                data.otherEntities.Add(new Prefab(id,Prefab.Type.Other,x,y,material,295.15f));
            void Brick(int x,int y,bool glass=false){
                if(glass)Place("GlassTile",x,y,SimHashes.Glass);
                else Place("TilePOI",x,y,SimHashes.MaficRock);
            }
            void Panel(int x,int y)=>Place("PropGravitasWall",x,y);
            for(int x=27;x<=47;x++){
                Brick(x,30);
                if(x!=32)Brick(x,36,x==37||x==38);
            }
            for(int x=30;x<=45;x++)Brick(x,40,x>=35&&x<=37);
            for(int y=37;y<=39;y++){
                Brick(29,y,y<39);
                Brick(46,y,y<39);
                if(y==39)Brick(38,y);
            }
            Brick(30,39); Brick(45,39);
            for(int y=33;y<=35;y++){
                Brick(27,y);
                Brick(30,y,y<35);
                Brick(42,y,y<35);
            }
            for(int y=31;y<=35;y++)Brick(47,y,y==33||y==34);
            Place("ManualPressureDoor",27,31,SimHashes.IronOre);
            Place("POIDoorInternal",30,31,SimHashes.Cuprite);
            Place("POIDoorInternal",42,31,SimHashes.Cuprite);
            Place("POIDoorInternal",38,37,SimHashes.Cuprite);
            for(int y=31;y<=37;y++)Prop("PropLadder",32,y,SimHashes.Polypropylene);

            // Main bay. The large laboratory panels are 2x3, anchored bottom left.
            for(int x=28;x<=46;x++){
                if(x==30||x==42)continue;
                for(int y=31;y<=35;y++){
                    if(y>=33 && ((x>=33&&x<=36)||(x>=39&&x<=40)||(x>=44&&x<=45)))continue;
                    if(x==41 && y<=32)continue;
                    Panel(x,y);
                }
            }
            foreach(int x in new[]{33,44})Place("PropGravitasLabWall",x,33,SimHashes.MaficRock);
            foreach(int x in new[]{35,39})Place("PropGravitasLabWindow",x,33,SimHashes.Glass);
            Place("PuddingDerelictAssembler",37,31,SimHashes.Iron);
            // Use the native reveal queue, including while the simulation is paused.
            Prop(LockerId,41,31,SimHashes.Unobtanium);
            Prop("PropGravitasFireExtinguisher",28,31);
            Prop("PropGravitasHandScanner",29,33);
            Prop("PropGravitasShelf",33,33);
            Prop("PropGravitasRobitcTable",44,31); // spelling in the vanilla prefab
            foreach(int x in new[]{29,35,39,44})Prop("PropLight",x,35,SimHashes.Steel);

            // Upper sample bench and observation office.
            for(int x=30;x<=45;x++)for(int y=37;y<=39;y++){
                if(x==38 || (y==39&&(x==30||x==45)))continue;
                if((x>=34&&x<=35)||(x>=40&&x<=42&&y>=38))continue;
                Panel(x,y);
            }
            Place("PropGravitasLabWall",34,37,SimHashes.MaficRock);
            Place("PropGravitasLabWindowHorizontal",41,38,SimHashes.Glass);
            Prop("PropGravitasDisplay4",31,37);
            Prop("PropGravitasLabTable",34,37);
            Prop("PropDesk",40,37,SimHashes.Steel);
            Prop("PropFacilityChairFlip",42,37);
            Prop("PropClock",43,39,SimHashes.Unobtanium);
            Prop("PropTallPlant",44,37,SimHashes.Polypropylene);
            foreach(int x in new[]{33,37,40})Prop("PropLight",x,39,SimHashes.Steel);
            data.otherEntities.Add(new Prefab("GeyserGeneric_pudding_titanium_nitrogen",Prefab.Type.Other,55,7,SimHashes.IgneousRock,338.85f));
        }
        static void Postfix(WorldGen __instance,ref WorldgenSimData simData,ref HashSet<int> borderCells,ref bool __result){
            if(!__result || __instance.Settings.world.filePath!=TitaniumTerrain.Moon)return;
            if(Grid.WidthInCells!=W || Grid.HeightInCells!=H)throw new InvalidOperationException("Titanium moon must be 64x96");
            var layout=Generate(__instance.data.globalTerrainSeed,__instance.Settings.GetWorldTraitIDs(),__instance.DensityMap);
            borderCells.Clear();
            __instance.skipPlacingTemplates=true;
            __instance.POISpawners=null;
            simData.Init(W*H);
            for(int i=0;i<layout.Length;i++){
                var tile=layout[i];
                simData.cells[i].SetValues(ElementLoader.GetElementIndex(tile.element),tile.temp,tile.mass);
                simData.diseaseCells[i].diseaseIdx=byte.MaxValue;
            }
            InstallLab(__instance.SpawnData);
        }
    }
    // The terrain pass already paints vacuum. Check the final, offset simulation
    // grid once after world load, including worlds from existing saves.
    [HarmonyPatch(typeof(WorldContainer),"OnSpawn")]
    internal static class TitaniumSky
    {
        internal static bool Matches(string path,int width,int height)=>
            path==TitaniumTerrain.Moon && width==TitaniumTerrain.W && height==TitaniumTerrain.H;

        internal static bool Blocked(int x,int y,SimHashes id,bool occupied)=>
            id==SimHashes.Unobtanium && !occupied && TitaniumTerrain.IsSky(x,y);

        static void Postfix(WorldContainer __instance)
        {
            if(!Matches(__instance.worldName,__instance.Width,__instance.Height))return;
            UIScheduler.Instance.ScheduleNextFrame("PuddingTitaniumSky",delegate {
                if(__instance==null || ClusterManager.Instance==null || __instance.id<0 ||
                   ClusterManager.Instance.GetWorld(__instance.id)!=__instance)return;
                var origin=__instance.WorldOffset;
                int cleared=0;
                for(int x=2;x<TitaniumTerrain.W-2;x++)
                for(int y=TitaniumTerrain.H-1;TitaniumTerrain.IsSky(x,y);y--){
                    int cell=Grid.XYToCell(origin.x+x,origin.y+y);
                    if(!Grid.IsValidCell(cell) || Grid.WorldIdx[cell]!=__instance.id ||
                        Grid.Element[cell]?.id!=SimHashes.Unobtanium)continue;
                    bool occupied=Grid.Objects[cell,(int)ObjectLayer.FoundationTile]!=null ||
                        Grid.Objects[cell,(int)ObjectLayer.Building]!=null;
                    if(!Blocked(x,y,Grid.Element[cell].id,occupied))continue;
                    SimMessages.ReplaceElement(cell,SimHashes.Vacuum,CellEventLogger.Instance.TemplateLoader,0f,0f);
                    cleared++;
                }
                if(cleared>0)UnityEngine.Debug.Log("[PuddingSlimes] Titanium sky cleared "+cleared+" neutronium cells in world "+__instance.id);
            });
        }
    }

    [HarmonyPatch(typeof(WorldGen),"SpawnMobsAndTemplates")]
    internal static class SterileTitaniumMoon
    {
        static bool Prefix(WorldGen __instance)=>__instance.Settings.world.filePath!=TitaniumTerrain.Moon;
    }
}

