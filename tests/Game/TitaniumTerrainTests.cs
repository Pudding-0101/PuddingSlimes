using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Globalization;
using ProcGenGame;
using Pudding.Slimes;
using System.Collections.Generic;

class TitaniumTerrainTests
{
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            var p=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(p)?Assembly.LoadFrom(p):null;
        };
        Run(args.Length>1?args[1]:null);
    }
    static void Check(bool condition,string why){if(!condition)throw new Exception(why);}
    static void Run(string folder)
    {
        Check(TitaniumSky.Matches(TitaniumTerrain.Moon,64,96) &&
            !TitaniumSky.Matches("expansion1::worlds/NiobiumMoonlet",64,96) &&
            !TitaniumSky.Matches(null,64,96) && !TitaniumSky.Matches(TitaniumTerrain.Moon,64,97),"exact moon only");
        var original=TitaniumTerrain.Generate(7126,Array.Empty<string>(),null);
        int repaired=0;
        for(int x=0;x<64;x++){
            int surface=95;
            while(surface>0 && original[64*surface+x].element==SimHashes.Vacuum)surface--;
            for(int y=0;y<96;y++){
                var id=original[64*y+x].element;
                Check(!TitaniumSky.Blocked(x,y,id,false),"original terrain retained");
                bool sky=x>=2 && x<=61 && y>surface;
                Check(TitaniumSky.Blocked(x,y,SimHashes.Unobtanium,false)==sky,"simulated obstruction");
                if(!sky)continue;
                Check(!TitaniumSky.Blocked(x,y,SimHashes.Unobtanium,true) &&
                    !TitaniumSky.Blocked(x,y,SimHashes.MaficRock,false) &&
                    !TitaniumSky.Blocked(x,y,SimHashes.Vacuum,false),"occupied, other material or second load");
                repaired++;
            }
        }
        Check(repaired>2000 && !TitaniumSky.Blocked(55,6,SimHashes.Unobtanium,false),"protect vent");
        Console.WriteLine("PASS titanium sky: "+repaired+" injected obstructions, boundaries, buildings and reload");
        var data=new GameSpawnData();
        TitaniumTerrain.InstallLab(data);
        Check(data.buildings.Count==181 && data.otherEntities.Count==26,"entity count");
        Check(!data.otherEntities.Any(o=>o.id=="PropGravitasToolShelf" || o.id=="PropGravitasJar1" || o.id=="PropGravitasJar2"),"remove jars and tool shelf");
        Check(data.otherEntities.Single(o=>o.id=="PropGravitasDisplay4").location_x==31,"upper display only");
        Check(data.otherEntities.Any(o=>o.id=="PropGravitasShelf" && o.location_x==33 && o.location_y==33),"keep sample shelf");
        Check(data.buildings.Count(o=>o.id=="TilePOI")==65,"POI shell");
        Check(data.buildings.Count(o=>o.id=="POIDoorInternal")==3,"internal doors");
        for(int y=31;y<=37;y++)
            Check(data.otherEntities.Count(o=>o.id=="PropLadder" && o.location_x==32 && o.location_y==y)==1,"ladder");
        var locker=data.otherEntities.Single(o=>o.id=="PuddingFossilLocker");
        Check(locker.location_x==41 && locker.location_y==31 && locker.type==TemplateClasses.Prefab.Type.Other,"locker marker");
        Check(data.otherEntities.Count(o=>o.location_x==41 && (o.location_y==31 || o.location_y==32))==1,"no duplicate locker props");
        Check(data.buildings.Any(o=>o.id=="TilePOI" && o.location_x==41 && o.location_y==30),"locker floor");
        Check(data.buildings.Any(o=>o.id=="POIDoorInternal" && o.location_x==42 && o.location_y==31),"locker left of door");
        Console.WriteLine("PASS one fossil locker at (41,31), clear 1x2 footprint and supported floor");
        Check(data.otherEntities.Any(o=>o.id=="PropGravitasRobitcTable" && o.location_x==44),"repair bay");
        Check(data.otherEntities.Any(o=>o.id=="PropGravitasLabTable" && o.location_x==34),"sample bench");
        var lab=data.buildings.Single(o=>o.id=="PuddingDerelictAssembler");
        Check(lab.location_x==37 && lab.location_y==31,"lab origin");
        var vent=data.otherEntities.Single(o=>o.id.StartsWith("GeyserGeneric_"));
        Check(vent.id=="GeyserGeneric_pudding_titanium_nitrogen" && vent.location_x==55 && vent.location_y==7,"vent");
        for(int col=36;col<40;col++)Check(data.buildings.Any(o=>o.id=="TilePOI" && o.location_x==col && o.location_y==30),"foundation");
        Check(data.buildings.All(o=>o.location_x!=41 || (o.location_y!=31 && o.location_y!=32)),"locker space");
        string[] traits={"MetalPoor","","MetalRich"};
        if(folder!=null){
            var density=new float[64*96];
            foreach(var line in File.ReadLines(Path.Combine(folder,"fixture-7126.csv"))){
                var a=line.Split(',');density[int.Parse(a[0])]=float.Parse(a[2]);
            }
            foreach(var id in traits){
                var map=TitaniumTerrain.Generate(7126,new[]{id},density);
                int n=0;
                foreach(var line in File.ReadLines(Path.Combine(folder,(id==""?"":id+"-")+"cells.csv")).Skip(1)){
                    var a=line.Split(',');int cell=int.Parse(a[0])+int.Parse(a[1])*64;var rock=map[cell];
                    string name=rock.element==TitaniumTerrain.Gas?"PuddingNitrogen":rock.element==TitaniumTerrain.Ore?"PuddingTitaniumOre":rock.element.ToString();
                    Check(name==a[2] && Math.Abs(rock.mass-float.Parse(a[3]))<.011f && Math.Abs(rock.temp-float.Parse(a[4]))<.011f,"reference cell "+cell);
                    n++;
                }
                Check(n==6144,"reference size");
            }
            Console.WriteLine("PASS titanium reference seed 7126, 18432 cells");
        }
        var rng=new Random(1337);
        for(int seed=0;seed<128;seed++){
            int previous=0;
            var density=new float[64*96];
            for(int i=0;i<density.Length;i++)density[i]=(float)rng.NextDouble();
            for(int j=0;j<3;j++){
                var map=TitaniumTerrain.Generate(seed,new[]{"traits/"+traits[j]},density);
                Check(map[41+31*64].element==SimHashes.Vacuum && map[41+32*64].element==SimHashes.Vacuum,"locker footprint free of terrain");
                int total=map.Where(c=>c.element==TitaniumTerrain.Ore).Sum(c=>(int)Math.Round(c.mass*100));
                Check(total>=new[]{18000,19000,21000}[j]*100 && total<=new[]{19000,21000,22000}[j]*100 && total>=previous,"budget");
                previous=total;
                for(int y=30;y<=40;y++)for(int x=27;x<=47;x++)Check(map[x+y*64].element==SimHashes.Vacuum,"lab");
                for(int y=50;y<=53;y++)for(int x=8;x<=17;x++)Check(map[x+y*64].element==TitaniumTerrain.Ore,"sample");
                for(int x=54;x<=57;x++)Check(map[x+6*64].element==SimHashes.Unobtanium,"vent footing");
                var gas=new HashSet<int>(Enumerable.Range(0,map.Length).Where(i=>map[i].element==TitaniumTerrain.Gas));
                int count=0;
                while(gas.Count>0){
                    var q=new Queue<int>();
                    int start=gas.First();gas.Remove(start);q.Enqueue(start);count++;
                    while(q.Count>0){
                        int i=q.Dequeue();
                        foreach(int near in new[]{i-1,i+1,i-64,i+64}){
                            Check(map[near].element!=SimHashes.Vacuum,"nitrogen leak");
                            if(gas.Remove(near))q.Enqueue(near);
                        }
                    }
                }
                Check(count==4,"pocket count "+seed+": "+count);
            }
        }
        Console.WriteLine("PASS 384 titanium maps, 4 sealed gas pockets, 18-22 t, one assembler and one vent");
    }
}
