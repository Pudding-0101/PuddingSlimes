using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using TemplateClasses;
using ProcGenGame;
using Pudding.Slimes;

class StartFaunaTests
{
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=>{
            var file=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(file)?Assembly.LoadFrom(file):null;
        };
        Run(args[1]);
    }
    static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
    static Prefab At(string id,int x)=>new Prefab(id,Prefab.Type.Other,x,12,(SimHashes)0);
    static void Run(string table)
    {
        var method=typeof(WorldGen).GetMethod("SpawnMobsAndTemplates",BindingFlags.NonPublic|BindingFlags.Instance);
        Check(method!=null && method.GetParameters().Any(p=>p.Name=="simData" && p.ParameterType.IsByRef),"Harmony target");
        foreach(string custom in new[]{"expansion1::worlds/PuddingDewdrop","expansion1::worlds/PuddingDewdropClassic","expansion1::worlds/PuddingTitaniumMoonlet","mod::worlds/ForestDefault",null})
            Check(!StartFauna.Eligible(true,custom),"custom planet");
        int worlds=0;
        foreach(string line in File.ReadLines(table)){
            var row=line.Split(' ');
            if(row.Length<2||row[1]=="")continue;
            Check(StartFauna.Eligible(true,row[0]) && !StartFauna.Eligible(false,row[0]),"world "+row[0]);
            Check(StartFauna.Pair(row[1],out var animal,out var slime) && Species.All.Any(s=>s.Id==slime && s.Basic),row[1]);
            worlds++;
        }
        Check(worlds==44,"stock starts");
        Console.WriteLine("PASS {0} stock world definitions, non-start and custom exclusions, Harmony target",worlds);
        string[] cases={
            "subworlds/sandstone/SandstoneStart Hatch Blue",
            "subworlds/forest/ForestStart Squirrel Verdant",
            "expansion1::subworlds/swamp/SwampStart Staterpillar Mud",
            "dlc2::subworlds/icecaves/IceCavesStart WoodDeer Frost",
            "dlc4::subworlds/garden/GardenStart Stego Amber",
            "dlc5::subworlds/beach/BeachStart Crab Tidal"};
        foreach(string spec in cases){
            string[] row=spec.Split(' ');
            string region=row[0],native=row[1],slime="Pudding"+row[2]+"Slime";
            bool Valid(int x,int y)=>x>=5 && y==12;
            var list=new List<Prefab>{At(native,100),At(native,1),At("Pacu",6),At("LightBug",7)};
            Check(StartFauna.Split(list,1,region,0,Valid)==0,"no free spawn");
            list.Add(At(native,8));
            Check(StartFauna.Split(list,1,"other",0,Valid)==0,"unknown biome");
            Check(StartFauna.Split(list,1,region,0,Valid)==1 && list[4].id==slime,"sparse minimum");
            Check(list[0].id==native && list[1].id==native && list[2].id=="Pacu" && list[3].id=="LightBug","template, terrain, fish, insect");
            int total=0;
            for(int seed=-2048;seed<2048;seed++){
                var a=Enumerable.Range(10,11).Select(x=>At(native,x)).ToList();
                var b=Enumerable.Range(10,11).Reverse().Select(x=>At(native,x)).ToList();
                int n=StartFauna.Split(a,0,region,seed,Valid);
                Check(n>=2 && n<=3 && StartFauna.Split(b,0,region,seed,Valid)==n,"quota");
                Check(a.Count==11 && a.Count(p=>p.id==slime)==n && a.Count(p=>p.id==native)==11-n,"conservation");
                Check(a.Select((p,i)=>p.location_x==10+i && p.location_y==12 && p.id==b[10-i].id).All(v=>v),"stable cells");
                Check(StartFauna.Split(a,0,region,seed,Valid)==0,"duplicate pass");
                total+=n;
            }
            double ratio=total/45056.0;
            Check(Math.Abs(ratio-.25)<.005,"weight");
            Console.WriteLine("PASS {0} -> {1}: {2}/45056 ({3:P2}), 4096 simulated batches",native,slime,total,ratio);
        }
    }
}
