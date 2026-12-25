using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Pudding.Slimes.Chemistry;

static partial class TowerChecks
{
    static int count,saves;
    static readonly Dictionary<string,int> clips=new Dictionary<string,int>();
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);count++;}
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            string f=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(f)?Assembly.LoadFrom(f):null;
        };
        foreach(var line in File.ReadAllLines(args[1])){
            var a=line.Split('\t');
            if(a.Length>=4 && a[0].StartsWith("pudding_"))clips.Add(a[0]+"_kanim/"+a[1],int.Parse(a[3]));
        }
        Run();
    }

    [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
    sealed class Save
    {
        [KSerialization.Serialize] public TowerConstruction plan;
        [KSerialization.Serialize] public ExtractorBatch extractor;
        [KSerialization.Serialize] public EssenceReserve retained;
        [KSerialization.Serialize] public EssenceStillBatch still;
        [KSerialization.Serialize] public RichExtract rich;
        [KSerialization.Serialize] public CoreFeed spent;
        [KSerialization.Serialize] public int outletCell;
        [KSerialization.Serialize] public int selectedExportFloor;
        [KSerialization.Serialize] public string resident;
    }
    static Save Load(Save old)
    {
        using var bytes=new MemoryStream();
        using var directory=new MemoryStream();
        using(var w=new BinaryWriter(bytes))KSerialization.Serializer.Serialize(old,w);
        using(var w=new BinaryWriter(directory))KSerialization.Manager.SerializeDirectory(w);
        KSerialization.Manager.Clear();
        KSerialization.Manager.Initialize();
        KSerialization.Manager.DeserializeDirectory(new FastReader(directory.ToArray()));
        var save=new Save();
        Check(KSerialization.Deserializer.Deserialize(save,new FastReader(bytes.ToArray())),"deserialize");
        var a=old.plan;var b=save.plan;
        Check(a!=b && a.Progress==b.Progress && a.Ticket==b.Ticket && a.Floors==b.Floors &&
            a.Height==b.Height && a.TopOffset==b.TopOffset && a.PendingFloor==b.PendingFloor && a.PendingHeight==b.PendingHeight && a.Stage==b.Stage,"persistent state");
        Check(save.outletCell==old.outletCell && save.selectedExportFloor==old.selectedExportFloor &&
            save.resident==old.resident,"host state");
        saves++;
        return save;
    }

    static void Validate(TowerPose p)
    {
        Check(clips.TryGetValue(p.Bank+"/"+p.Clip,out int size) && size==p.Frames,"clip "+p.Clip);
        Check(p.Frame>=0 && p.Frame<size && (!p.Loop || size==48),"frame "+p.Clip);
    }
    static void Poses(TowerConstruction s)
    {
        for(int i=1;i<=s.Floors;i++)foreach(TowerVisual stage in Enum.GetValues(typeof(TowerVisual))){
            foreach(double x in new[]{0d,.5,1}){
                Check(TowerMotion.TryTower(s,i,false,stage,x,out TowerPose pose),"floor");
                Validate(pose);
                Check(pose.Bank==(i==1?TowerMotion.Base:TowerMotion.Tier),"bank");
                Check(pose.Clip.EndsWith("_lower")==!s.IsTop(i),"bridge");
                Check(TowerMotion.TryTower(s,i,true,stage,x,out pose)==s.IsTop(i),"one cap");
                if(i==s.Floors){Validate(pose);Check(pose.Bank==TowerMotion.Cap,"cap");}
            }
        }
        Check(!TowerMotion.TryTower(s,s.Floors+1,false,TowerVisual.Start,1,out _),"pending not built");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run()
    {
        KSerialization.Manager.Initialize();
        TestEssence();
        TestFractionation();
        var box=new Save{plan=new TowerConstruction(),outletCell=1895,selectedExportFloor=1,resident="fixture"};
        {
        var e=box.extractor=new ExtractorBatch();
        int reserves=0,commits=0;
        bool Reserve(double kg){reserves++;return kg==.25;}
        bool Commit(double a,double b,double rest){commits++;return a+b==150 && rest==0;}
        string crystal=Extraction.Crystal(true,4);
        Check(!e.Start("fixture",100,5,50,Solvents.Royal,crystal,null,1,2,3,Reserve),"no guessed charge");
        Check(e.Start("fixture",100,5,50,Solvents.Royal,crystal,.25,1,2,3,Reserve),"reserve");
        long ticket=e.Ticket;
        Check(!e.Tick(ticket,9,false,Commit) && e.State==Phase.Fill,"no power");
        Check(e.Tick(ticket,1,true,Commit) && e.State==Phase.Process,"fill");
        box=Load(box);e=box.extractor;
        Check(e.Catalyst==crystal && e.Rate==1 && e.Tick(ticket,2,true,Commit),"saved mix");
        Check(!e.Tick(ticket,3,true,(a,b,r)=>false) && e.State==Phase.Finish,"blocked");
        Check(e.Tick(ticket,1,true,Commit) && e.State==Phase.Ready,"single output");
        box=Load(box);e=box.extractor;
        Check(e.Tick(ticket,1,true,Commit) && e.State==Phase.Drain,"saved discharge");
        Check(e.Pose(true,1,2,out var pose) && pose.Frames>0,"partial drain");
        Check(!e.Finish(ticket,1,0) && !e.Finish(ticket+1,0,0) && !e.Finish(ticket,0,2),"both outputs");
        Check(e.Finish(ticket,0,0) && !e.Finish(ticket,0,0) && commits==1 && reserves==1,"exactly once");
        }
        var s=box.plan;
        Check(s.CanHost(1,true) && !s.CanHost(0,false) && !s.CanHost(2,false),"first floor");
        Check(!s.Initialize(1) && s.Initialize(2) && !s.Initialize(5) && s.Height==2,"height");
        var cells=new HashSet<int>();
        Check(s.TrySite(104,100,5,-2,6,2,c=>cells.Add(c),out int site) &&
              site==304 && cells.Count==12 && cells.Contains(302) && cells.Contains(407) &&
              !cells.Contains(502),"exactly one footprint and no reserved upper storeys");
        foreach(int blocker in cells)
            Check(!s.TrySite(104,100,5,-2,6,2,c=>c!=blocker,out _),"blocked cell");
        Check(!s.TrySite(101,100,5,-2,6,2,c=>true,out _) &&
              !s.TrySite(197,100,5,-2,6,2,c=>true,out _) &&
              !s.TrySite(104,100,4,-2,6,2,c=>true,out _),"no world wrap");
        Check(!s.TryQueue(3,2,2,true,out _) && !s.TryQueue(2,3,2,true,out _) &&
            !s.TryQueue(2,2,1,true,out _) && !s.TryQueue(2,2,2,false,out _),"invalid construction");
        int refunds=0,installs=0;
        Check(s.TryQueue(2,2,2,true,out long stale) && s.CanBeginBatch,"delivery");
        Check(!s.Cancel(stale,()=>false) && s.Cancel(stale,()=>{refunds++;return true;}),"cancel");
        Check(!s.Cancel(stale,()=>{refunds++;return true;}) && refunds==1 && s.Floors==1,"no duplicate release");
        box=Load(box);s=box.plan;
        Check(s.TryQueue(2,2,2,true,out long abandon) && s.SuppliesReady(abandon) &&
            s.BeginAssembly(abandon,true,true) && s.Report(abandon,.8,true),"partial construction");
        box=Load(box);s=box.plan;
        Check(s.Cancel(abandon,()=>{refunds++;return true;}) && !s.Report(abandon,1,true) &&
            !s.Complete(abandon,true,true,()=>{installs++;return true;}) && !s.Cancel(abandon,()=>{refunds++;return true;}),
            "cancel partial work retains original tower");
        box=Load(box);s=box.plan;
        Check(refunds==2 && installs==0 && s.CanBeginBatch && s.Height==2 && s.Floors==1 &&
            s.TopOffset==0 && s.Progress==0 && !s.Matches(abandon,2,2),"persist cancelled order");
        stale=abandon;
        int height=2;
        Poses(s);
        for(int i=2;i<=8;i++){
            int rise=i%3+2;
            Check(s.TryQueue(i,height,rise,true,out long ticket) && ticket>stale,"next adjacent");
            Check(s.CanBeginBatch && s.Floors==i-1 && !s.CanHost(i,false),"pending");
            Check(!s.TrySite(104,100,100,-2,6,2,c=>true,out _),"one preview at a time");
            Check(!s.TryQueue(i,height,rise,true,out _) && !s.SuppliesReady(stale),"no duplicate");
            box=Load(box);s=box.plan;
            Check(s.Matches(ticket,i,height) && !s.Matches(ticket,i,height+1) && !s.Matches(stale,i,height),"rebind");
            Check(s.SuppliesReady(ticket) && !s.CanBeginBatch && !s.SuppliesReady(ticket),"stop intake");
            Check(!s.BeginAssembly(ticket,false,true) && !s.BeginAssembly(ticket,true,false),"blocked");
            box=Load(box);s=box.plan;
            Check(s.BeginAssembly(ticket,true,true) && !s.BeginAssembly(ticket,true,true),"begin once");
            Check(!s.Report(ticket,double.NaN,true) && !s.Report(ticket,1.1,true) && s.Report(ticket,.41,true),"progress");
            Check(!s.Complete(ticket,true,true,()=>true) && !s.Report(ticket,.71,false),"interrupted");
            box=Load(box);s=box.plan;
            Check(!s.Report(ticket,.41,true) && !s.Report(ticket,.01,true) && s.Progress==.41,"no repeated work");
            Check(s.Report(ticket,1,true) && !s.Complete(ticket,true,false,()=>true) &&
                !s.Complete(ticket,false,true,()=>true) && !s.Complete(ticket,true,true,()=>false),"late block");
            box=Load(box);s=box.plan;
            Check(s.Complete(ticket,true,true,()=>{
                Check(!s.Complete(ticket,true,true,()=>true) && !s.Cancel(ticket,()=>true),"no reentry");
                installs++;return true;
            }),"install");
            height+=rise;
            box=Load(box);s=box.plan;
            Check(!s.Complete(ticket,true,true,()=>{installs++;return true;}) && installs==i-1,"no double cost");
            Check(s.CanBeginBatch && s.Stage==TowerWork.None && s.Height==height && s.Floors==i &&
                s.TopOffset==height-rise,"finished");
            Check(s.CanHost(1,true) && !s.CanHost(i,true) && s.CanHost(i,false),"host policy");
            Check(box.outletCell==1895 && box.selectedExportFloor==1 && box.resident=="fixture","preserve route");
            Poses(s);stale=ticket;
        }
        foreach(ExtractorVisual stage in Enum.GetValues(typeof(ExtractorVisual)))foreach(bool stopped in new[]{false,true}){
            for(int i=0;i<=48;i++){
                Check(TowerMotion.TryExtractor(stage,stopped,i/48d,0,0,out TowerPose p),"pose");
                Validate(p);
                if(p.Frames==49 && stage!=ExtractorVisual.Ready)Check(p.Frame==i,"hold position");
            }
        }
        foreach(bool stopped in new[]{false,true})for(int x=0;x<=12;x++)for(int y=0;y<=12;y++){
            Check(TowerMotion.TryDrain(stopped,24,24-2*x,36,36-3*y,out TowerPose p),"drain");
            Validate(p);
            Check(p.Frame==13*y+x,"grid");
        }
        Check(TowerMotion.TryDrain(false,0,0,5,5,out TowerPose a) && a.Frame==12,"zero yield");
        Check(!TowerMotion.TryDrain(false,0,1,5,5,out _) && !TowerMotion.TryDrain(false,1,0,double.NaN,0,out _),"bad load");
        Check(!TowerMotion.TryExtractor(ExtractorVisual.Fill,false,double.NaN,0,0,out _),"invalid phase");
        Console.WriteLine("PASS "+count+" assertions, "+saves+" real KSerialization round trips, "+installs+" unique installs, "+clips.Count+" clips in animation manifest");
    }
}
