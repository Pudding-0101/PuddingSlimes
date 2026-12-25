using System;
using Pudding.Slimes.Chemistry;

static partial class TowerChecks
{
    static bool Near(double a,double b)=>Math.Abs(a-b)<1e-10;
    static void TestMedia()
    {
        string[] ids={Solvents.Ethanol,Solvents.PlantOil,Solvents.Royal};
        double[] rates={.3,.55,.80};
        int perfect=0;
        for(int tier=1;tier<=3;tier++)
        for(int i=0;i<ids.Length;i++)
        for(int slot=-4;slot<=4;slot++)
        {
            bool royal=slot<0;
            int q=Math.Abs(slot);
            string crystal=q==0?null:Extraction.Crystal(royal,q);
            var e=new ExtractorBatch();
            Check(e.StartGraded(CoreFeed.Fresh(tier,1),ids[i],crystal,.1,0,0,0,
                kg=>kg==(q==0?0:.1)),"solvent and crystal accepted");
            double expected=rates[i]+(royal?4+q:q)*.025;
            bool complete=ids[i]==Solvents.Royal && royal && q==4;
            Check(complete ? e.Rate==1 : e.Rate<=.975,"only perfect royal with royal solvent reaches 100%");
            if(e.Rate==1)perfect++;
            Check(Near(e.Rate,expected) && Near(e.ExtractKg,100*expected) &&
                Near(e.RaffinateKg,150-100*expected),"150 kg charge and scaled bonus");
            RichExtract lot=null;
            for(int k=0;k<3;k++)Check(e.TickGraded(e.Ticket,1,true,(a,b)=>{lot=a;return true;}),"transfer");
            Check(lot.TryDistill(out var result) && result.Tier==tier && result.Medium==ids[i] &&
                Near(result.RecoveredKg,45*expected) && Near(result.Raffinate.Kg,45*expected) && Near(result.SlurryKg,10*expected),"still balance");
            foreach(string medium in ids)
            for(int t=1;t<=3;t++)
                Check(lot.CanMix(new RichExtract(t,medium,90,10))==(t==tier && medium==ids[i]),"mix by tier and solvent");
        }
        Check(perfect==3,"one perfect pairing per core tier");
        var batch=new ExtractorBatch();
        Check(!batch.StartGraded(CoreFeed.Fresh(1,1),"PuddingOrganicSolvent",null,null,0,0,0,
            x=>throw new Exception("retired solvent reserved")),"retired solvent rejected");
        Check(!batch.Start("fixture",10,1,1,Solvents.PlantOil,null,null,0,0,0,
            x=>throw new Exception("incorrect solvent charge")),"invalid solvent charge");
        var left=new RichExtract(3,Solvents.PlantOil,1.8,.2);
        var right=new RichExtract(3,Solvents.PlantOil,1.8,.2);
        foreach(var bad in new[]{new RichExtract(3,Solvents.PlantOil,2,.75),new RichExtract(1,Solvents.PlantOil,1.8,.2),new RichExtract(3,Solvents.Ethanol,1.8,.2)})
        {
            var dest=bad;
            Check(!RichExtract.Transfer(ref left,ref dest,1) && dest==bad && Near(left.Kg,2),"incompatible untouched");
        }
        foreach(double amount in new[]{-1,0,2.01,double.NaN,double.PositiveInfinity})
            Check(!RichExtract.Transfer(ref left,ref right,amount) && Near(left.Kg,2) && Near(right.Kg,2),"bad transfer");
        Check(RichExtract.Transfer(ref left,ref right,left.Kg) && left==null && Near(right.Kg,4),"matching concentrations");
        right=Load(new Save{plan=new TowerConstruction(),rich=right}).rich;
        Check(RichExtract.Transfer(ref right,ref left,.8) && Near(right.Kg,3.2) && Near(left.Kg,.8),"partial pipe");
        Check(left.TryDistill(out var x) && right.TryDistill(out var y) && Near(x.SlurryKg,.08) &&
            Near(x.RecoveredKg,.36) && Near(x.SlurryKg+y.SlurryKg,.4) &&
            Near(x.RecoveredKg+y.RecoveredKg,1.8) && Near(x.Raffinate.Kg+y.Raffinate.Kg,1.8),"split conservation");
    }
    static void TestEssence()
    {
        int before=count,oldSaves=saves;
        TestMedia();
        foreach(double? f in new double?[]{null,-.1,0,1.01,double.NaN,double.PositiveInfinity})
            Check(CoreFeed.Fresh(1,f)==null,"no missing or invalid powder assay");
        foreach(int t in new[]{-1,0,4})
            Check(CoreFeed.Fresh(t,1)==null && !new RichExtract(t,Solvents.PlantOil,2,.5).TryDistill(out _),"invalid tier");
        Check(!new RichExtract(1," ",2,1).TryDistill(out _) &&
            !new RichExtract(1,Solvents.PlantOil,0,1).TryDistill(out _) &&
            !new RichExtract(1,Solvents.PlantOil,1,double.NaN).TryDistill(out _),"bad lot");

        foreach(int tier in new[]{1,2,3})
        foreach(double assay in new[]{.25,1})
        {
            var box=new Save{plan=new TowerConstruction(),extractor=new ExtractorBatch(),still=new EssenceStillBatch()};
            var e=box.extractor;
            int reserves=0,commits=0,charges=0,distilled=0;
            bool Reserve(double kg){reserves++;return kg==0;}
            bool Transfer(RichExtract a,CoreFeed b){box.rich=a;box.spent=b;commits++;return true;}
            var feed=CoreFeed.Fresh(tier,assay);
            Check(feed.Kg==100 && feed.EssenceKg==10*assay,"assay is of powder, not water");
            Check(!e.StartGraded(feed,null,null,null,1,2,3,Reserve) &&
                !e.StartGraded(feed,"unknown",null,null,1,2,3,Reserve) &&
                !e.StartGraded(feed,Solvents.PlantOil,"invalid",.1,1,2,3,Reserve) &&
                reserves==0,"invalid run never charges");
            Check(e.StartGraded(feed,Solvents.PlantOil,null,null,1,2,3,Reserve),"first run");
            long t=e.Ticket;
            Check(!e.Tick(t,1,true,(a,b,r)=>true) && !e.TickGraded(t,9,false,Transfer),"retain identity");
            Check(e.TickGraded(t,1,true,Transfer),"fill");
            box=Load(box);e=box.extractor;
            Check(e.TickGraded(t,2,true,Transfer) && !e.TickGraded(t,3,true,(a,b)=>false),"blocked transfer");
            box=Load(box);e=box.extractor;
            Check(e.TickGraded(t,1,true,Transfer) && e.TickGraded(t,1,true,Transfer) &&
                !e.Finish(t,0,1) && e.Finish(t,0,0) && commits==1 && reserves==1,"single first pass");
            box=Load(box);e=box.extractor;
            var a=box.rich;var b=box.spent;
            Check(a.Tier==tier && b.Tier==0 && a.Medium==Solvents.PlantOil && Near(a.Kg+b.Kg,150) &&
                Near(a.EssenceKg,5.5*assay) && b.EssenceKg==0,"sealed output survives reload");
            Check(b.IsRaffinate && !b.CanExtract && b.Recipe==null && Near(b.Kg,150-55*assay),
                "extractor output is entirely waste");
            Check(!e.StartGraded(b,Solvents.Ethanol,null,null,0,0,0,Reserve) &&
                !e.StartGraded(b,Solvents.PlantOil,Extraction.Crystal(true,4),.25,0,0,0,Reserve) &&
                reserves==1,"waste cannot consume solvent or crystal");
            Check(!e.Start("Raffinate/"+tier,b.Kg,.35*assay,2,Solvents.PlantOil,null,null,0,0,0,Reserve) &&
                !e.Start("PuddingRaffinate",b.Kg,.35*assay,2,Solvents.PlantOil,null,null,0,0,0,Reserve) &&
                reserves==1,"old waste recipe rejected before reservation");

            // A second fresh batch cannot change the first sealed bottle.
            var other=CoreFeed.Fresh(tier%3+1,assay);
            Check(e.StartGraded(other,Solvents.Ethanol,null,null,0,0,0,Reserve),"another fresh batch");
            Check(!e.TickGraded(t,1,true,Transfer),"stale ticket");
            t=e.Ticket;
            for(int k=0;k<4;k++)Check(e.TickGraded(t,1,true,Transfer),"second batch");
            Check(e.Finish(t,0,0) && commits==2 && reserves==2 && box.rich.Medium==Solvents.Ethanol &&
                box.rich.Tier==other.Tier && Near(box.rich.EssenceKg,3*assay) &&
                box.spent.EssenceKg==0 && Near(box.rich.Kg+box.spent.Kg,150),"second batch balance");

            var still=box.still;
            bool Charge(RichExtract input){charges++;return input==a;}
            StillYield output=default;
            bool Commit(StillYield result){output=result;distilled++;return true;}
            Check(!still.Begin(null,1,2,3,1,Charge) && !still.Begin(a,1,2,double.NaN,1,Charge) &&
                still.Begin(a,1,2,3,1,Charge) && !still.Begin(box.rich,1,2,3,1,Charge) && charges==1,"one lot per run");
            long s=still.Ticket;
            Check(!still.Tick(s+1,1,true,true,Commit) && !still.Tick(s,1,false,true,Commit) &&
                still.Tick(s,1,true,true,Commit),"ticket and power");
            Check(!still.Tick(s,2,true,false,Commit) && still.Progress==0 && still.Tick(s,2,true,true,Commit),"heat gate");
            Check(!still.Tick(s,1,true,true,Commit) && Near(still.Progress,1d/3),"partial evaporation");
            box=Load(box);still=box.still;
            Check(!still.Tick(s,3,true,false,Commit) && Near(still.Progress,1d/3) &&
                still.Tick(s,2,true,true,Commit),"resume after cooling");
            Check(!still.Tick(s,1,true,true,x=>false) && still.State==Phase.Finish,"blocked raffinate");
            box=Load(box);still=box.still;
            Check(still.Tick(s,1,true,true,Commit) && still.State==Phase.Ready,"distill");
            box=Load(box);still=box.still;
            Check(still.Tick(s,1,true,true,Commit) && !still.Tick(s,1,true,true,Commit) &&
                !still.Finish(s,0,0,.1) && !still.Finish(s,0,.1,0) && !still.Finish(s,.1,0,0) &&
                still.Finish(s,0,0,0) && !still.Finish(s,0,0,0) && distilled==1,"drain once");
            Check(output.Medium==Solvents.PlantOil && output.Tier==tier && Near(output.RecoveredKg,24.75*assay) &&
                Near(output.Raffinate.Kg,24.75*assay) && Near(output.SlurryKg,a.EssenceKg) &&
                Near(output.SlurryKg+output.RecoveredKg+output.Raffinate.Kg,a.Kg),"half solvent, all essence");
            var blank=output.Raffinate;
            Check(blank.IsRaffinate && !blank.CanExtract && blank.EssenceKg==0 &&
                !e.StartGraded(blank,Solvents.PlantOil,null,null,1,1,1,Reserve) &&
                reserves==2,"spent solvent carries no extractable essence");
            Check(CoreFeed.Pool(feed,blank)==null && CoreFeed.Pool(b,box.spent).EssenceKg==0,
                "only waste pools across tiers");
            Check(!CoreFeed.Pool(blank,blank).CanExtract && Near(CoreFeed.Pool(blank,blank).Kg,49.5*assay),
                "pooling blank raffinate cannot regenerate essence");
            var pool=CoreFeed.Pool(blank,b);
            Check(pool.Tier==0 && Near(pool.Kg,150-output.SlurryKg-output.RecoveredKg) && pool.EssenceKg==0 &&
                Near(CoreFeed.Pool(b,blank).Kg,pool.Kg),"pooling adds mass, never essence");
            Check(Near(output.RecoveredKg+output.SlurryKg+pool.Kg,150),"combined mass balance");
            Check(!e.StartGraded(pool,Solvents.PlantOil,null,null,0,0,0,Reserve) &&
                reserves==2 && e.State==Phase.Empty,"pooled waste rejected");
            Check(EssenceRecipe.SlurryTier(output.SlurryElement)==tier &&
                output.SlurryElement==(SimHashes)global::Hash.SDBMLower("PuddingSlimeEssence"+tier),
                "distill to one registered liquid by tier without pre-allocating fractions");
            Check(box.rich.TryDistill(out var second) && Near(second.RecoveredKg,13.5*assay) && Near(second.Raffinate.Kg,13.5*assay) &&
                second.Medium==Solvents.Ethanol &&
                Near(output.SlurryKg+second.SlurryKg,8.5*assay) && second.Raffinate.EssenceKg==0,
                "second solvent and total balance");
        }
        Check(!new ExtractorBatch().Start("fixture",10,1,2,Solvents.PlantOil,null,null,0,0,0,x=>true),"unsupported ratio");
        Check(CoreFeed.Waste(double.NaN)==null && CoreFeed.Waste(0)==null,"invalid waste");
        var full=new ExtractorBatch();
        Check(full.StartGraded(CoreFeed.Fresh(2,1),Solvents.Royal,Extraction.Crystal(true,4),
            .25,0,0,0,kg=>kg==.25),"catalyst");
        for(int i=0;i<3;i++)Check(full.TickGraded(full.Ticket,1,true,(a,b)=>a.EssenceKg==10 &&
            b.Kg==50 && !b.CanExtract && b.EssenceKg==0),"exhausted feed");
        Console.WriteLine("PASS "+(count-before)+" graded extraction and 50% still assertions, "+
            (saves-oldSaves)+" KSerialization round trips (included in total)");
    }
}
