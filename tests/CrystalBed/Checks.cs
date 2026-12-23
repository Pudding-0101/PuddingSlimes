using System;
using Pudding.Slimes.Chemistry;
using Stage = Pudding.Slimes.Chemistry.CrystalBedMotion.Stage;

// Only for the isolated controller tests. Never include these mocks in the mod.
public static class KAnim { public enum PlayMode { Once, Loop } }
public sealed class KBatchedAnimController
{
    public string name;
    public KBatchedAnimController CurrentAnim => name == null ? null : this;
    public float Speed, Position;
    public int Starts, Seeks;
    public KAnim.PlayMode Mode;
    public float GetPlaySpeed() => Speed;
    public void Play(string next, KAnim.PlayMode mode, float speed)
    { Starts++; name=next; Speed=speed; Mode=mode; Position=0; }
    public void SetPositionPercent(float position) { Seeks++; Position=position; }
}
static class Checks
{
    static int count;
    static void Check(bool test)
    {
        count++;
        if(!test)throw new Exception("Failed at "+count);
    }

    static void Verify(bool king, bool royal)
    {
        var motion = new CrystalBedMotion(king);
        var k = new KBatchedAnimController();
        var label = royal ? "royal" : "slime";
        if (!king && royal)
        {
            foreach(Stage s in Enum.GetValues(typeof(Stage))) Check(!motion.Show(k,s,true));
            Check(k.Starts==0); return;
        }
        Check(motion.Show(k, Stage.Empty) && k.name=="idle" && k.Speed==1);
        Check(motion.Show(k, Stage.Empty) && k.Starts==1);
        foreach (var stage in new[]{Stage.Growing,Stage.Harvest})
        {
            int n=stage==Stage.Growing ? 97 : 33;
            string clip=(stage==Stage.Growing?"growth_":"harvest_")+label;
            int plays=k.Starts;
            for(int i=0;i<n;i++)
            {
                double u=(double)i/(n-1);
                Check(motion.Show(k,stage,royal,u));
                Check(k.name==clip && k.Mode==KAnim.PlayMode.Once && k.Speed==0);
                Check(k.Starts==plays+1 && (int)(k.Position*n)==i);
                int seek=k.Seeks;
                Check(motion.Show(k,stage,royal,u) && k.Seeks==seek);
            }
            Check(!motion.Show(k,stage,royal,double.NaN));
            Check(!motion.Show(k,stage,royal,1.01));
            Check(motion.Show(k,Stage.Mature,royal) && k.name=="ready_"+label && k.Speed==1);
        }
        Check(motion.Show(k,Stage.Off) && k.name=="off" && k.Speed==0);
        var loaded = new KBatchedAnimController();
        Check(motion.Show(loaded,Stage.Growing,royal,.25) && (int)(loaded.Position*97)==24);
    }
    static void Main()
    {
        Verify(false,false);
        Verify(false,true);
        Verify(true,false);
        Verify(true,true);
        Check(!CrystalBedStep.TryPlan(1,1,1,1,1,1,out _));
        Check(!CrystalBedStep.TryPlan(.7,0,1,1,1,1,out _));
        Check(CrystalBedStep.TryPlan(.2,.5,10,5,3,3,out var step) &&
            step.GelKg==3 && step.ConcentrateKg==1.5 && step.NextProgress==.5);
        Check(CrystalBedStep.TryPlan(.5,.6,10,5,10,10,out step) &&
            step.GelKg==5 && step.ConcentrateKg==2.5 && step.NextProgress==1);
        foreach(double bad in new[]{-1,0,double.NaN,double.PositiveInfinity,double.NegativeInfinity})
        {
            Check(!CrystalBedStep.TryPlan(.25,bad,10,4,1,1,out _));
            Check(!CrystalBedStep.TryPlan(.25,.1,bad,4,1,1,out _));
            Check(!CrystalBedStep.TryPlan(.25,.1,10,bad,1,1,out _));
            Check(!CrystalBedStep.TryPlan(.25,.1,10,4,bad,1,out _));
            Check(!CrystalBedStep.TryPlan(.25,.1,10,4,1,bad,out _));
        }
        Random random=new Random(4242);
        for(int i=0;i<4096;i++)
        {
            double p=random.NextDouble(), dt=random.NextDouble();
            double ga=random.NextDouble(), ca=random.NextDouble();
            Check(CrystalBedStep.TryPlan(p,dt,25,9,ga,ca,out var result));
            double advance=result.NextProgress-p;
            Check(advance>0 && result.NextProgress<=1 && advance-dt<1e-14);
            Check(result.GelKg<=ga && result.ConcentrateKg<=ca);
            Check(Math.Abs(result.GelKg-advance*25)<1e-13 && Math.Abs(result.ConcentrateKg-advance*9)<1e-13);
        }
        Console.WriteLine("PASS "+count+" checks of stage selection, frame scrubbing and joint debit planning.");
    }
}
