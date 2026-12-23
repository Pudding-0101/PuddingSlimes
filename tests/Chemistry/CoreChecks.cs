using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using Pudding.Slimes.Chemistry;

static class CoreChecks
{
    static int count;
    static void Check(bool ok,string note){if(!ok)throw new Exception(note);count++;}
    static bool Near(double a,double b)=>Math.Abs(a-b)<.00001;
    [KSerialization.SerializationConfig(KSerialization.MemberSerialization.OptIn)]
    sealed class Save
    {
        [KSerialization.Serialize] public ChemBatch batch;
        [KSerialization.Serialize] public int modes;
    }
    static ChemBatch RoundTrip(ChemBatch batch)
    {
        var box=new Save{batch=batch,modes=5};
        using var buffer=new MemoryStream();
        using var directory=new MemoryStream();
        using(var data=new BinaryWriter(buffer))KSerialization.Serializer.Serialize(box,data);
        using(var data=new BinaryWriter(directory))KSerialization.Manager.SerializeDirectory(data);
        KSerialization.Manager.Clear();
        KSerialization.Manager.Initialize();
        KSerialization.Manager.DeserializeDirectory(new FastReader(directory.ToArray()));
        var clone=new Save();
        Check(KSerialization.Deserializer.Deserialize(clone,new FastReader(buffer.ToArray())),"deserialize");
        Check(clone.modes==5 && clone.batch!=null && clone.batch!=batch,"routes");
        var c=clone.batch;
        Check(c.Sequence==batch.Sequence && c.Accelerated==batch.Accelerated && c.Recipe==batch.Recipe &&
            c.Stage==batch.Stage && c.Progress==batch.Progress && c.Remaining==batch.Remaining,"batch fields");
        return c;
    }
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
            var file=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
            return File.Exists(file)?Assembly.LoadFrom(file):null;
        };
        Run();
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Run()
    {
        KSerialization.Manager.Initialize();
        var b=new ChemBatch();
        Check(!b.Begin("a",false,-1,()=>true) && !b.Begin("a",false,1,()=>false),"fail reserve");
        Check(b.Begin("settle",true,0,()=>true),"start");
        long id=b.Sequence;
        Check(!b.Begin("late",false,1,()=>true),"duplicate");
        Check(b.Move(id,Phase.Fill,Phase.Process,10),"fill");
        Check(!b.Tick(2,false) && b.Progress==0 && !b.Tick(double.NaN,true),"pause");
        Check(!b.Tick(4,true) && Near(b.Progress,.4),"partial");
        b=RoundTrip(b);
        Check(!b.Move(id,Phase.Process,Phase.Ready,0,()=>true),"early");
        Check(b.Tick(10,true) && b.Progress==1 && !b.Move(id,Phase.Process,Phase.Ready,0,()=>false),"blocked");
        int made=0;
        Check(b.Move(id,Phase.Process,Phase.Ready,0,()=>{
            Check(!b.Move(id,Phase.Process,Phase.Ready,0,()=>true),"reentry");
            made++;return true;
        }),"convert");
        b=RoundTrip(b);
        Check(!b.Move(id,Phase.Process,Phase.Ready,0,()=>{made++;return true;}) && made==1,"once");
        Check(b.Move(id,Phase.Ready,Phase.Drain,0) && b.Move(id,Phase.Drain,Phase.Residue,0),"settled");
        Check(!b.Move(id,Phase.Residue,Phase.Empty,0,()=>false),"residue remains");
        Check(b.Move(id,Phase.Residue,Phase.Empty,0,()=>true),"reset");
        Check(b.Begin("still",false,0,()=>true) && !b.Move(id,Phase.Fill,Phase.Heat,1),"stale callback");
        id=b.Sequence;
        foreach(var x in new[]{Phase.Heat,Phase.Process,Phase.Finish,Phase.Ready,Phase.Drain,Phase.Empty}){
            Check(b.Move(id,b.Stage,x,5,()=>true),"full chain");
            if(x==Phase.Empty)continue;
            b.Tick(2,true);b=RoundTrip(b);Check(b.Tick(3,true),"resume");
        }
        Check(Near(ChemMath.Heat(2,4.179,290,300),83.58),"units");
        Check(Near(ChemMath.Mix(1,1,290,1,3,310),305),"weighted mix");
        Check(ChemMath.TryWarm(5,4,300,100,310,out var k) && k==305,"warm");
        Check(!ChemMath.TryWarm(5,4,300,200,310,out k)&& k==300,"boiling");
        Check(!ChemMath.TryWarm(0,4,300,5,310,out k),"no coolant");
        Check(ChemMath.Intake(10,100,92,5)==3 && ChemMath.Intake(2,100,100)==0,"room");
        Check(ChemMath.Germs(100,2,5)==40 && ChemMath.Germs(101,0,1)==0,"disease");
        Check(ChemMath.Frame(1,193)==192 && ChemMath.Position(192,193)<1,"last frame");
        for(int c=0;c<=8;c++)for(int w=0;w<=16;w++)
            Check(ChemMath.GridFrame(w/16d,c/8d,17,9)==c*17+w,"grid");
        Console.WriteLine("PASS "+count+" checks including 7 KSerialization round trips");
    }
}
