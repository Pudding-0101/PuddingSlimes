using System;
using System.Collections.Generic;
using Pudding.Slimes;
using Phase = Pudding.Slimes.Rules.Phase;

static class RulesTests
{
    static int total;
    static void Assert(bool result, string message)
    {
        total++;
        if(!result) throw new Exception(message);
    }
    static void UltimateTests()
    {
        foreach(var s in Species.All)
        {
            Assert(!s.Prefers("") && !s.Prefers("PuddingRainbowCore"),"no empty or gift bonus "+s.Key);
            if(s.Favourite!="") Assert(s.Prefers(s.Favourite) && (s.Creeper ? s.Eats(s.Favourite) : s.Edible(s.Favourite)),"preferred diet "+s.Key);
        }
        var firefly=Species.Lookup("PuddingFireflySlime");
        Assert(firefly.Prefers("FruitCake") && firefly.Prefers("WormSuperFood"),"firefly favourites");
        Assert(firefly.Edible("GrilledPrickleFruit") && !firefly.Prefers("GrilledPrickleFruit"),"grilled fruit stays edible");
        Assert(MealPreference.RoyalJelly=="PuddingRainbowJelly" && MealPreference.Bonus==2,"royal jelly mood");
        float stock=MealPreference.Credit(0,true,125000f);
        Assert(stock==125 && MealPreference.Credit(stock,false,100000)==125,"real calories only");
        stock=MealPreference.Credit(stock,true,375000f);
        Assert(stock==500 && MealPreference.Credit(stock,true,0)==500,"accumulate without empty meals");
        Assert(MealPreference.Spend(stock,-125000f)==375 && MealPreference.Spend(stock,125000f)==500,"only metabolism reduces reserve");
        Assert(MealPreference.Spend(stock,-600000f)==0,"food effect expires");
        var queen=Rules.RoyalDrops(true);
        var princess=Rules.RoyalDrops(false);
        Assert(queen.Eggs==0 && queen.Core==10 && queen.Gel==390,"queen rainbow core and gel");
        Assert(princess.Eggs==0 && princess.Core==10 && princess.Gel==90,"princess rainbow core and gel");
        var ready=QueenProduction.Reasons(true,34000004f,40000000,10);
        var blocked=QueenProduction.Reasons(true,34000000,40000000,10);
        var low=QueenProduction.Reasons(true,36000000,40000000,-2);
        Assert(ready==QueenProduction.Pause.None && blocked==QueenProduction.Pause.LowEnergy,"strict 85% and inclusive mood 10");
        Assert(low==QueenProduction.Pause.LowMood && QueenProduction.Label(0,low).Contains("0% · 幸福度不足"),"queen status at -2");
        Assert(QueenProduction.Reasons(false,34000000,40000000,-2)==(blocked|low|QueenProduction.Pause.Unavailable),"multiple reasons");
        float clock=0;
        Assert(!QueenProduction.Advance(ref clock,1500,ready) && QueenProduction.Label(clock,ready).Contains("50%"),"halfway");
        Assert(!QueenProduction.Advance(ref clock,9000,low) && clock==1500,"paused progress saved");
        Assert(!QueenProduction.Advance(ref clock,1499,ready) && QueenProduction.Label(clock,ready).Contains("99.9%"),"before drop");
        Assert(QueenProduction.Advance(ref clock,1,ready) && clock==0,"one drop in five active cycles");
        Assert(!QueenProduction.Advance(ref clock,1,ready) && clock==1,"no repeat on next tick");
        Assert(QueenProduction.Advance(ref clock,3000,ready) && clock==1,"retain overflow");
        var star=Species.Lookup("PuddingStarlightSlime");
        var tree=Species.Lookup("PuddingExperimentSlime");
        Assert(star.Star && tree.Experiment && tree.Space==24 && star.Space==24 && star.Life==150 && tree.Life==150,"ultimate species");
        Assert(star.Capacity==5000 && tree.Size(false)==2 && tree.Size(true)==1 && star.Size(false)==1,"ultimate size");
        foreach(bool wild in new[]{true,false}) {
            foreach(var form in new[]{star,tree})
            {
                string info=form.UltimateSummary(wild,false);
                Assert(info.Contains(wild?"野生":"温顺") && !info.Contains(wild?"温顺":"野生"),"actual tame state");
                Assert(info.Contains("究极阶") && info.Contains("固定留下 1 枚") && info.Contains(form.Name),"breeding explanation");
            }
            Assert(!Rules.Reproduces(40,150,wild,15),"ultimate breeding disabled");
            int count=0;
            var p=Rules.Advance(Phase.Growing,149,150,wild,-15,0,0,false,ref count);
            Assert(p==Phase.Waiting && count==1,"miserable ultimate waits");
            p=Rules.Advance(p,149.5,150,wild,-9,0,0,false,ref count);
            Assert(p==Phase.Splitting && count==1,"ultimate end");
            Assert(Rules.Drops(false,false,true,p,count).Eggs==1&&Rules.Drops(false,false,false,p,count).Eggs==0,"natural only");
        }
        Assert(UltimateRules.Bite(12,0,false)==5 && UltimateRules.Bite(2,0,false)==2 && UltimateRules.Bite(9,29,false)==1 && UltimateRules.Bite(5,30,false)==0,"bite limits");
        Assert(UltimateRules.Resin(18000)==180 && UltimateRules.Resin(60000)==600 && UltimateRules.Resin(120000)==1200,"resin examples");
        double saved=UltimateRules.AfterVent(80+UltimateRules.Resin(20000));
        Assert(saved==180 && UltimateRules.CanVent(saved),"pending second discharge after save");
        double restored=UltimateRules.AfterVent(saved);
        Assert(restored==80 && !UltimateRules.CanVent(restored) && UltimateRules.AfterVent(restored)==80,"one discharge per 100 kg");
        double timer=0;
        Assert(!UltimateRules.Rest(false,true,false,9,ref timer) && !UltimateRules.Rest(false,true,true,1,ref timer) && timer==0,"sleep interrupted");
        Assert(UltimateRules.Rest(false,true,false,10,ref timer) && UltimateRules.Rest(true,true,true,4,ref timer) && !UltimateRules.Rest(true,true,true,1,ref timer),"sleep and wake");
        Assert(UltimateRules.ExposeCore(200,99999,400)==200 && UltimateRules.ExposeCore(200,100000,400)==600,"core sunlight");
        Assert(UltimateRules.RateText(UltimateRules.StarRate(false,false,20000,3999))=="+2 千卡/秒","day readout");
        Assert(UltimateRules.RateText(UltimateRules.StarRate(false,true,100000,3999))=="-13.33 千卡/秒","night readout");
        Assert(UltimateRules.StarRate(false,false,19999,3999)==0 && UltimateRules.StarRate(false,false,30000,5000)==0 &&
            UltimateRules.StarRate(false,true,0,0)==0 && UltimateRules.StarRate(true,false,40000,3000)==0,"no false gains");
        foreach(bool night in new[]{false,true})
        foreach(int light in new[]{0,19999,20000,100000})
        {
            double charge=3999,lit=0,progress=0;
            double expected=UltimateRules.StarRate(false,night,light,charge);
            UltimateRules.SkyStep(night,true,true,light,.2,ref charge,ref lit,ref progress);
            Assert(Math.Abs(charge-3999-.2*expected)<.00001,"display agrees with live 200ms delta");
        }
        Assert(UltimateRules.SunKcal*500==UltimateRules.NightKcal && UltimateRules.DaySeconds*UltimateRules.SunKcal-UltimateRules.NightKcal==50,"star energy break-even");
        Assert(star.DailyKcal(false)==0 && star.DailyKcal(true)==0,"no second metabolism");
        double e=3900,day=0,pct=0;
        void Step(bool night,bool adult,bool clear,int lux,double dt) => UltimateRules.SkyStep(night,adult,clear,lux,dt,ref e,ref day,ref pct);
        Step(false,true,true,19999,525);
        Assert(e==3900 && day==0,"dim daylight");
        Step(false,true,true,20000,525);Step(true,true,true,100000,75);
        Assert(Math.Abs(pct-.1)<1e-8 && e==3950,"daily budget");
        pct=0;day=262.5;e=5000;Step(true,true,true,0,75);
        Assert(Math.Abs(pct-.05)<1e-8,"half day");
        pct=0;e=3600;day=525;Step(true,true,true,0,75);
        Assert(Math.Abs(pct-.01)<1e-8 && e==2600,"threshold crossing");
        pct=0;e=5000;Step(true,true,false,0,75);Step(true,false,true,0,75);
        Assert(pct==0 && e==3000,"no reward when covered or young");
        e=4000;
        for(int d=0;d<10;d++){
            day=0;
            for(int i=0;i<2625;i++)Step(false,true,true,30000,.2);
            for(int i=0;i<375;i++)Step(true,true,true,0,.2);
            Assert((pct==1)==(d==9),"ten full nights");
        }
        foreach(var name in new[]{null,"","0","Water","Oxygen","Tungsten, Diamond","Unknown"})
            Assert(!UltimateRules.ValidMeteorElement(name),"invalid saved meteor payload");
        foreach(bool dlc in new[]{false,true}){
            var totals=new Dictionary<string,int>();double kg=0;
            for(int i=0;i<100;i++){
                var g=UltimateRules.Meteor(i,dlc);kg+=g.Kg;
                Assert(g.Material=="PuddingStarDust" || UltimateRules.ValidMeteorElement(g.Material),"valid meteor payload");
                totals.TryGetValue(g.Material,out int old);totals[g.Material]=old+1;
            }
            Assert(totals["PuddingStarDust"]==5 && totals["Niobium"]==(dlc?15:25) && totals.ContainsKey("Iridium")==dlc,"DLC pool");
            Assert(kg==9250,"meteor mass");
        }
    }
    static void HopTests()
    {
        Assert(HopTiming.LongTicks>HopTiming.Hz && HopTiming.LongTicks+HopTiming.RestTicks<2*HopTiming.Hz,"slower pose, faster travel");
        Assert(HopTiming.RestTicks >= HopTiming.Hz/2 && HopTiming.BusyRestTicks > 0,"rest after landing");
        Assert(HopTiming.Progress(HopTiming.Midpoint-1,HopTiming.LongTicks)<.5f &&
            HopTiming.Progress(HopTiming.Midpoint,HopTiming.LongTicks)>=.5f,"handoff at midpoint");
        foreach (int direction in new[]{-1,1})
        foreach (int cells in new[]{1,2})
        foreach (float initial in new[]{100.5f,1024.5f,4096.5f})
        {
            float x=initial;
            int duration=cells==1?HopTiming.ShortTicks:HopTiming.LongTicks;
            int segment=0;
            for(int tick=1; tick<=duration; ++tick)
            {
                float target=initial+direction*(segment+1);
                float progress=HopTiming.Progress(tick,duration);
                bool finish=tick==(cells==2 && segment==0 ? HopTiming.Midpoint : duration);
                float speed=HopTiming.Speed((target-x)*direction,1f,progress*cells-segment,finish);
                x+=direction*speed/HopTiming.Hz;
                Assert((direction*(x-target)>0)==finish,"native step ends on intended tick");
                if(finish){x=target;segment++;}
                Assert(Math.Abs(x-(initial+direction*cells*progress))<.02f,"no foot slide or midair pause");
            }
            Assert(segment==cells && x==initial+direction*cells,"exact cell center");
        }
    }
    static void SplitStartTests()
    {
        Assert(!Rules.CanBeginSplit(-10,false) && !Rules.CanBeginSplit(15,true) &&
               Rules.CanBeginSplit(-9.99f,false),"pain vs glum, and separate confinement");
        foreach(var species in Species.All)
        foreach(bool wild in new[]{true,false})
        {
            int n=0;
            int life=species.Life;
            double time=life-1;
            var p=Rules.Advance(Phase.Growing,time,life,wild,12,0,species.Capacity,false,ref n,species.FirstMeal,true);
            int locked=n;
            Assert(p==Phase.Waiting && n==(wild||species.Ultimate?1:2),"confined at entry "+species.Key);
            foreach(var pair in new[]{(-10f,false),(-20f,true),(15f,true)})
            {
                p=Rules.Advance(p,time+.1,life,wild,pair.Item1,1e6,species.Capacity,false,ref n,species.FirstMeal,pair.Item2);
                Assert(p==Phase.Waiting && n==locked,"still waiting with original count");
                Assert(Rules.Drops(false,species.IsPudding,true,p,n).Eggs==0,"blocked at death");
            }
            p=Rules.Advance(p,time+.2,life,wild,12,1e6,species.Capacity,true,ref n,species.FirstMeal,false);
            Assert(p==Phase.Waiting,"release needed");
            p=Rules.Advance(p,time+.3,life,wild,-9,1e6,species.Capacity,false,ref n,species.FirstMeal,false);
            Assert(p==Phase.Splitting && n==locked,"resume without reroll");
            p=Rules.Advance(p,time+.5,life,wild,-30,0,0,false,ref n,species.FirstMeal,true);
            Assert(p==Phase.Splitting && n==locked,"no interruption after start");
            Assert(Rules.Drops(false,species.IsPudding,true,p,n).Eggs==locked,"natural death still yields crystals");
            Assert(Rules.Drops(false,species.IsPudding,false,p,n).Eggs==0,"premature death unchanged");
        }
    }

    static void Main()
    {
        Assert(!Comfort.Chlorophyll(199) && Comfort.Chlorophyll(200),"chlorophyll");
        Assert(!Comfort.Bright(1499,false) && Comfort.Bright(1500,false) && !Comfort.Bright(10000,true),"daylight");
        Assert(!Comfort.Irradiated(499) && Comfort.Irradiated(500),"gamma comfort");
        Assert(Comfort.Hungry(899,1000) && !Comfort.Hungry(900,1000) && !Comfort.Hungry(1000,1000),"drool threshold");
        foreach(var clip in new[]{"sleep_pre","sleep_loop","sleep_pst"})
            Assert(!Comfort.HungryExpression(0,1000,false,false,clip),"native dormant face "+clip);
        Assert(!Comfort.HungryExpression(0,1000,false,true,null),"saved dormancy before animation");
        Assert(!Comfort.HungryExpression(0,1000,false,true,"idle_loop"),"enter dormancy immediately");
        Assert(Comfort.HungryExpression(0,1000,false,false,"idle_loop"),"wake restores hunger");
        Assert(!Comfort.HungryExpression(0,1000,true,false,"death"),"death clears hunger");
        foreach(string tag in new[]{"Copper","Iron","Gold","Aluminum","Cobalt","Nickel","Zinc","Tungsten","PuddingTin","PuddingTitanium"}) Assert(Comfort.Refined(tag),tag);
        foreach(string tag in new[]{"Lead","SolidMercury","DepletedUranium","IronOre","PuddingTinOre","PuddingTitaniumOre","PuddingSteelFeed"}) Assert(!Comfort.Refined(tag),tag);
        int Land(int[] ground,bool[] wet,int size,int prefer=0) =>
            LandingSite.Choose(ground,wet,size,prefer,(x,y)=>true);
        var dry=new bool[20];
        var coast=new[]{38,38,38,38,38,38,-1,120,120,120,120,120,120,-1,150,150,150,150,150,-1};
        Assert(Land(coast,dry,6)==9,"highest full six-wide shelf, not narrow peak");
        Assert(Land(coast,dry,3)==15,"princess uses three-wide footprint");
        var water=new bool[20];water[8]=true;
        Assert(Land(coast,water,6)==2,"dry land beats wet");
        Assert(LandingSite.Choose(coast,dry,6,0,(x,y)=>x!=9)==2,"blocked footprint");
        Assert(Land(new[]{6,6,6,6,6},dry,6)==-1,"no six-wide site");
        Assert(Land(new[]{6,6,6,6,6,6,6,6},dry,6,4)==4,"tie preserves descent");
        Assert(Land(new[]{5,6,6,6,5,6},dry,6)==2,"one-step terrain fallback");
        Assert(Land(new[]{4,4,7,4,4,4},dry,6)==-1,"no single pillar");
        var terrace=new[]{10,11,12,12,11,10};
        Assert(Land(terrace,dry,6)==2,"two successive steps on either side");
        Assert(Land(new[]{10,10,12,12,11,10},dry,6)==-1,"two-cell vertical cliff");
        Assert(Land(new[]{10,11,12,11,10,9},dry,6)==-1,"three steps exceed span");
        Assert(Land(new[]{10,11,12,13,14,15},dry,6)==-1,"ascending staircase");
        Assert(Land(new[]{10,11,11,12,11,10},dry,6)==-1,"anchor must be supported at crest");
        Assert(Land(new[]{10,12,11},dry,3)==-1,"small pod keeps the one-step limit");
        Assert(Land(new[]{10,11,12,12,11,10,-1,5,5,5,5,5,5},dry,6)==9,"flat dry land first");
        var tide=new bool[13];tide[7]=true;
        Assert(Land(new[]{10,11,12,12,11,10,-1,5,5,5,5,5,5},tide,6)==2,"dry terrace before wet flat ground");
        Assert(Land(coast,Array.ConvertAll(coast,h=>true),6)==9,"highest wide seabed if no land");
        SplitStartTests();
        HopTests();
        var jingle=Species.Lookup("PuddingCatSlime");
        Assert(jingle.IsCat && jingle.GelForFood(500)==0 && jingle.Core=="PuddingMidCore","cat no excretion, retains core");
        Assert(!jingle.Eats("PuddingTenderCan") && !Species.Lookup("PuddingPuddingSlime").Eats("PuddingTenderCan"),"can is not a dessert or raw meat");
        var spark=Species.Lookup("PuddingLightningSlime");
        Assert(spark.SplitsAtOldAge && spark.Egg=="PuddingLightningSlimeCrystal","lightning uses existing hatchable egg");
        foreach(int sparkPercent in new[]{0,49,50,89,90,100}){
            int sparkEggs=0;
            var sparkPhase=Rules.Advance(Phase.Growing,99,100,false,1,94*600*sparkPercent/100,2250,false,ref sparkEggs,spark.FirstMeal);
            Assert(sparkPhase==Phase.Waiting && sparkEggs==(sparkPercent>=90?4:sparkPercent>=50?3:2),"charge boundary and happiness "+sparkPercent);
            sparkPhase=Rules.Advance(sparkPhase,99.9,100,false,1,0,2251,false,ref sparkEggs,spark.FirstMeal);
            var sparkLoot=Rules.Drops(false,false,true,sparkPhase,sparkEggs);
            Assert(sparkPhase==Phase.Splitting && sparkLoot.Eggs==sparkEggs && sparkLoot.Gel+10*sparkEggs==90 && sparkLoot.Core==10,"lightning mass "+sparkPercent);
            Assert(Rules.Drops(false,false,false,sparkPhase,sparkEggs).Eggs==0,"early death leaves no lightning sparkEggs");
        }
        int wildSpark=0;
        Assert(Rules.Advance(Phase.Growing,99,100,true,0,0,0,false,ref wildSpark)==Phase.Splitting && wildSpark==1,"wild lightning split");
        Assert(spark.Lightning && spark.Life==100 && spark.Space==16 && !spark.Prefers("") && !spark.Eats("Dirt") && !spark.SeeksMoisture && spark.Core=="PuddingLightningCore","lightning type");
        int dawn=-1;bool sulking=false;
        Assert(LightningDay.Update(false,1,4249999,5000000,ref dawn,ref sulking),"below 85");
        Assert(LightningDay.Update(false,1,5000000,5000000,ref dawn,ref sulking),"sticky strike");
        Assert(!LightningDay.Update(true,1,0,5000000,ref dawn,ref sulking),"night");
        Assert(!LightningDay.Update(false,2,4250000,5000000,ref dawn,ref sulking),"exact 85");
        Assert(!LightningDay.Update(false,2,1000,5000000,ref dawn,ref sulking),"day drain");
        {
            double left=1,expected=0;
            for(int attempt=1;attempt<=50;attempt++){
                expected+=left;
                int wins=0;
                for(int roll=0;roll<100;roll++)
                    if(PopTrial.Success(attempt-1,roll))wins++;
                Assert(wins==attempt*2,"per-egg chance on attempt "+attempt);
                left*=1-wins/100d;
                if(attempt==9)Assert(Math.Abs(1-left-.6182933)<.00001,"nine independent events");
            }
            Assert(left==0 && Math.Abs(expected-8.54312703934395)<1e-10,"mean and guarantee");
            Assert(PopTrial.Token=="PuddingTNT" && PopTrial.BatchKg==90,"TNT mass per batch");
            Assert(PopTrial.Chance(-10)==2 && PopTrial.Chance(int.MaxValue)==100,"counter bounds");
            Assert(Species.Lookup(PopTrial.Input)?.Key=="BlazingSteel","source crystal identity");
            var pop=Species.Lookup(PopTrial.Output);
            Assert(pop.GelForFood(500)==0 && pop.Crops.Length==2 && pop.Eats(PopTrial.Powder) && !pop.Prefers(PopTrial.Powder) &&
                pop.Eats(PopTrial.Token) && pop.Prefers(PopTrial.Token),"Creeper eats both, prefers TNT");
            Assert(pop!=null && !pop.Basic && !pop.Ultimate && pop.Targets.Length==0,"no starter or alternate recipe");
        }
        var chargedPop=Species.Lookup("PuddingChargedPopSlime");
        Assert(chargedPop==Species.ChargedPop && chargedPop==Species.Lookup(chargedPop.Baby) &&
            Species.Lookup(chargedPop.Egg).Key=="Pop" && chargedPop.Creeper && !chargedPop.CanHug &&
            chargedPop.Crops.Length==1 && chargedPop.Eats(PopTrial.Token) && chargedPop.Prefers(PopTrial.Token) &&
            !chargedPop.Eats(PopTrial.Powder) && !chargedPop.Eats("Sulfur") && !chargedPop.Eats("RefinedCarbon") && !chargedPop.Eats("PuddingPotash") &&
            chargedPop.GelForFood(500)==0 && Species.CreeperKcalPerKg==50f && chargedPop.Life==100,"independent charged creeper with ordinary offspring");
        var bubble=Species.Lookup("PuddingBubbleSlime");
        Assert(bubble.Bubble && bubble.Eats("Polypropylene") && !bubble.Eats("Dirt") && bubble.Life==100,"bubble diet and life");
        for(int i=0;i<=4;i++){
            var drops=bubble.Remains(false,true,Phase.Splitting,i);
            Assert(drops.Gel>=0 && drops.Gel+drops.Core+10*drops.Eggs==50,"bubble mass");
        }
        Assert(Species.All.Length==19 && Species.Lookup("PuddingPopSlimeCrystal")?.Key=="Pop", "ranch species including both ultimates");
        UltimateTests();
        Assert(Math.Abs(SmoothTemperature.Birth-323.15f)<.001f,"smooth 50 C spawn");
        Assert(Math.Abs((SmoothTemperature.ComfortLow+SmoothTemperature.ComfortHigh)/2f-SmoothTemperature.Birth)<.001f,"smooth native midpoint");
        Assert(Math.Abs(SmoothTemperature.ComfortLow-233.15f)<.001f && Math.Abs(SmoothTemperature.ComfortHigh-413.15f)<.001f,"smooth comfort");
        Assert(Math.Abs(SmoothTemperature.LethalLow-163.15f)<.001f && Math.Abs(SmoothTemperature.LethalHigh-713.15f)<.001f,"smooth survival");
        var dessert=Species.Lookup("PuddingPuddingSlimeCrystal");
        Assert(dessert!=null && dessert.IsPudding && !dessert.Basic && dessert.Core==null && dessert.Life==100,"dessert identity");
        Assert(dessert.Anim=="pudding_pudding_slime" && dessert.Targets.Length==0,"dessert asset and breeding");
        Assert(dessert.DailyKcal(true)==100 && dessert.DailyKcal(false)==1000 && dessert.Capacity==5000,"pudding nutrition");
        Assert(dessert.FirstMeal==4500 && dessert.EggCost==2000 && dessert.GelForFood(6000)==30 && dessert.GelForFood(5000)==25,"pudding gel");
        Assert(!Rules.WantsFood(4500,false,false,dessert.FirstMeal)&&Rules.WantsFood(4499,false,false,dessert.FirstMeal),"dessert hunger");
        Assert(Species.CoolDessert(273.15f)&&Species.CoolDessert(278.15f)&&!Species.CoolDessert(272.15f)&&!Species.CoolDessert(279.15f),"cool dessert");
        Assert(dessert.Edible("PuddingPlainCustard")&&dessert.Edible("PuddingCaramelCustard")&&dessert.Edible("BerryPie")&&!dessert.Eats("Dirt"),"desserts only");
        int frozen=0;
        var step=Rules.Advance(Phase.Growing,99,100,false,5,0,4500,false,ref frozen,dessert.FirstMeal);
        Assert(step==Phase.Waiting&&frozen==2,"dessert split threshold");
        Assert(Rules.Advance(step,99.1,100,false,5,0,4501,false,ref frozen,dessert.FirstMeal)==Phase.Splitting,"dessert split start");
        foreach(var s in Species.All)
        {
            foreach(string key in s.Targets)
            {
                var child=Species.Lookup("Pudding"+key+"SlimeCrystal");
                Assert(child!=null && child.Life==s.Life+(s.Key=="Resin" && key=="Bubble"?0:25),"tier "+key);
            }
            Assert(s.Eats("PuddingFiberFeed")==s.Basic,"fiber eligibility");
            Assert(s.Eats("PuddingMetalFeed")==s.Basic,"metal eligibility");
            Assert(s.Life==50 || s.Life==75 || s.Life==100 || s.Life==150,"life");
            Assert(Rules.ProjectedCount(false,(s.Life-6)*600*.89,s.Life-1,s.Life)==(s.Ultimate?1:3),"age window "+s.Key);
        }
        void Route(string parent,string input,string expected,float delta)
        {
            var s=Species.Lookup("Pudding"+parent+"Slime");
            Assert(Math.Abs(s.Mutation(input,500,out string result)-delta)<1e-6 && result==expected,"route "+input);
            Assert(Math.Abs(s.Mutation(input,250,out result)-delta*.5)<1e-6,"half "+input);
        }
        Route("Blue","PuddingFiberFeed","Mossy",.10f);
        Route("Tidal","PuddingMetalFeed","Smooth",.10f);
        Route("Mossy","PuddingPlasticFeed","Resin",.10f);
        Assert(60f*500f/Species.PlasticMealKg(true)==250f,"60 kg phyto oil yields 250 kcal");
        Assert(Species.PlasticMealKg(true)==2f*Species.PlasticMealKg(false),"phyto oil requires twice the nectar mass per meal");
        Assert(60f*500f/Species.PlasticMealKg(false)==500f,"nectar and natural resin unchanged");
        var plasticDiet=Species.Lookup("PuddingResinSlime").Crops;
        Assert(new HashSet<string>(plasticDiet).SetEquals(new[]{"PhytoOil","SugarWater","NaturalResin"}),"plastic slime liquid diet");
        Assert(Array.IndexOf(plasticDiet,"Resin")<0,"sap is not natural resin");
        Route("Smooth","IronOre","BlazingSteel",.01f);
        Route("Smooth","Iron","BlazingSteel",.03f);
        Route("Smooth","PuddingSteelFeed","BlazingSteel",.10f);
        Route("Gamma","PuddingMetalFeed",null,0);
        foreach(int reference in new[]{Species.FireflyReferenceLux,Species.GammaReferenceRadsPerCycle}){
            Assert(Species.Exposure(0,reference,600)==0,"zero exposure");
            double weak=Species.Exposure(1,reference,600);
            Assert(weak>0 && weak<.01,"even weak exposure accumulates");
            Assert(Math.Abs(Species.Exposure(reference,reference,600)-.01)<1e-9,"one mutation step per cycle at reference");
        }
        Assert(Math.Abs(Species.Exposure(10000,10000,600)-.01)<1e-9,"light");
        Assert(Math.Abs(Species.Exposure(300,100,300)-.01)<1e-9,"radiation");
        Assert(ReunionRules.Touching(2,2,1.5f,.2f,true),"first contact");
        Assert(ReunionRules.Touching(2,2,-1.5f,0,true),"mirror");
        Assert(!ReunionRules.Touching(-1,-1,0,0,true),"invalid world");
        Assert(ReunionRules.RestoreMet(false,true),"completed achievement restores missing meeting");
        Assert(!ReunionRules.RestoreMet(true,true),"preserve mid-animation save");
        Assert(!ReunionRules.RestoreMet(true,false),"preserve meeting while tracker catches up");
        Assert(!ReunionRules.RestoreMet(false,false),"new save still needs contact");
        Assert(!ReunionRules.Touching(2,3,0,0,true),"different worlds");
        Assert(!ReunionRules.Touching(2,2,0,0,false),"different floors");
        Assert(!ReunionRules.Touching(2,2,1.501f,0,true),"too far");
        Assert(!ReunionRules.Touching(2,2,1,.201f,true),"vertical separation");
        Assert(ReunionRules.Decide(false,0,false,false)==ReunionRules.Step.Wait,"no meeting");
        Assert(ReunionRules.Decide(false,0,true,false)==ReunionRules.Step.Start,"first meeting");
        Assert(ReunionRules.Decide(true,0,true,false)==ReunionRules.Step.Resume,"saved at first frame");
        Assert(ReunionRules.Decide(true,2.2f,true,false)==ReunionRules.Step.Resume,"restore without second reward");
        Assert(ReunionRules.Decide(true,2.2f,true,true)==ReunionRules.Step.Continue,"playing");
        Assert(ReunionRules.Decide(true,2.2f,false,true)==ReunionRules.Step.Finish,"interrupted");
        Assert(ReunionRules.Decide(true,4.8f,true,false)==ReunionRules.Step.Wait,"no replay");
        var unique = new HashSet<string>();
        foreach(var s in Species.All) {
            Assert(unique.Add(s.Id) && unique.Add(s.Egg) && unique.Add(s.Baby),"duplicate id");
            Assert(Species.Lookup(s.Egg)==s && Species.Lookup(s.Baby)==s,"lookup");
            Assert((s.Favourite=="" || s.Eats(s.Favourite)) && s.Eats("Meat")==s.IsCat,"diet");
            foreach(var food in Species.Forage) Assert(s.Eats(food)==s.Basic,"forage");
            bool starter=s.Key=="Blue" || s.Key=="Verdant" || s.Key=="Mud" ||
                         s.Key=="Frost" || s.Key=="Amber" || s.Key=="Tidal";
            foreach(string id in new[]{s.Id,s.Baby}){
                var eater=Species.Lookup(id);
                Assert(eater.Edible("PuddingStickyTuber")==starter && !eater.Prefers("PuddingStickyTuber"),
                    "sticky tuber is ordinary starter food "+id);
                if(starter)Assert(eater.GelForFood(800)==16,"normal tuber conversion "+id);
            }
            Assert(s.SplitsAtOldAge,"natural split eligibility "+s.Key);
            var pool=Gift.Pool(s.Key);
            int offset=0;
            foreach(var item in pool)
            {
                Assert(item.Kg>0 && item.Weight>0,"positive reward");
                for(int i=0;i<item.Weight;i++)
                    Assert(Gift.Pick(pool,offset++).Material==item.Material,"gift interval");
            }
            Assert(s.CanHug==(s.Key!="Pop" && !s.Ultimate),"hug eligibility "+s.Key);
            Assert(offset==(s.IsPudding||!s.CanHug||s.Lightning||s.Bubble||s.IsCat?0:100),"gift pool total");
        }
        Assert(Species.All[0].Eats("PrickleFruit") && !Species.All[1].Eats("PrickleFruit"), "crop restriction");
        Assert(!Rules.WantsFood(2250,false,false) && Rules.WantsFood(2250,true,false),"90% boundary");
        Assert(!Rules.WantsFood(1,true,true) && !Rules.WantsFood(2251,true,false),"no extra food");
        Assert(Rules.GelKg(300+400)==14 && Rules.GelKg(500)==10,"gel per kcal");
        Assert(Rules.DailyKcal(true)*10==Rules.DailyKcal(false),"young metabolism");
        foreach(var kind in Species.Creatures){
            foreach(bool baby in new[]{false,true}){
                float day=kind.Star ? UltimateRules.NightKcal : kind.DailyKcal(baby);
                Assert(kind.CapacityFor(baby)==5*day,"five cycles "+kind.Key+" baby="+baby);
            }
            if(kind.Ultimate)continue;
            Assert(kind.EggCost==2000 && kind.Capacity>=kind.EggCost,"fixed egg debit "+kind.Key);
            int locked=0;
            float spent=kind.Capacity-kind.EggCost;
            var phase=Rules.Advance(Phase.Growing,kind.Life-1,kind.Life,false,1,0,spent,false,ref locked,kind.FirstMeal);
            Assert(phase==Phase.Waiting,"no split without refill after lay "+kind.Key);
            Assert(Rules.Advance(phase,kind.Life-.5,kind.Life,false,1,0,kind.FirstMeal,false,ref locked,kind.FirstMeal)==Phase.Waiting,"strict 90% "+kind.Key);
            Assert(Rules.Advance(phase,kind.Life-.5,kind.Life,false,1,0,kind.FirstMeal+1,false,ref locked,kind.FirstMeal)==Phase.Splitting,"replenished "+kind.Key);
        }
        Assert(CoreExchange.Amount(1,1)==1 && CoreExchange.Amount(10,10)==10,"equal mass core conversion");
        Assert(CoreExchange.Amount(.99f,.99f)==0 && CoreExchange.Amount(10,.9f)==0,"one kg minimum");
        Assert(CoreExchange.Amount(10,6.5f)==6.5f && CoreExchange.Amount(2,3)==2,"no reserved mass");
        Assert(!Rules.Moisture(350,false) && Rules.Moisture(350.1f,false),"water");
        Assert(!Rules.Moisture(385,true) && Rules.Moisture(385.1f,true),"salt water");
        Assert(Rules.FrostComfort(243.15f) && Rules.FrostComfort(259.15f) && !Rules.FrostComfort(260),"frost");
        foreach(int years in new[]{50,75,100}) {
            int n=0; double t=(years-6)*600;
            Assert(Rules.Count(false,t*.5-.01,years)==2 && Rules.Count(false,t*.5,years)==3,"half");
            Assert(Rules.Count(false,t*.9-.01,years)==3 && Rules.Count(false,t*.9,years)==4,"90%");
            Assert(!Rules.Reproduces(years-1,years,false,8) && !Rules.Reproduces(12,years,true,13),"window");
            Assert(Rules.Reproduces(5,years,false,-9) && !Rules.Reproduces(5,years,false,-10),"misery");
            var phase=Rules.Advance(Phase.Growing,years-1,years,false,1,t*.5,2250,false,ref n);
            Assert(phase==Phase.Waiting && n==3,"exactly 90% waits");
            Assert(Rules.Advance(phase,years,years,false,9,t,5000,false,ref n)==Phase.Waiting,"late meal");
            phase=Rules.Advance(phase,years-.8,years,false,-9,t,2250.1f,false,ref n);
            Assert(phase==Phase.Splitting && n==3,"snapshot");
            Assert(Rules.Drops(false,false,false,phase,n).Eggs==0,"attack cancels eggs");
            phase=Rules.Advance(Phase.Growing,years-1,years,false,0,t,5000,false,ref n);
            Assert(Rules.Advance(phase,years-.5,years,false,13,t,5000,false,ref n)==Phase.Failed,"no reroll");
            phase=Rules.Advance(Phase.Growing,years-1,years,true,-10,0,0,true,ref n);
            Assert(phase==Phase.Waiting && n==1, "carried");
            Assert(Rules.Advance(phase,years-.1,years,true,-10,0,0,false,ref n)==Phase.Waiting,"miserable wild waits");
            Assert(Rules.Advance(phase,years-.1,years,true,-9,0,0,false,ref n)==Phase.Splitting,"wild glum can start");
        }
        for(int n=0;n<=4;n++) foreach(bool pudding in new[]{true,false}) foreach(bool baby in new[]{true,false})
        foreach(bool natural in new[]{true,false}) {
            var a=Rules.Drops(baby,pudding,natural,Phase.Splitting,n);
            Assert(a.Eggs*10+a.Gel+a.Core==(baby?10:100),"mass");
            Assert((!baby && natural)||a.Eggs==0,"no accidental egg");
            Assert(!(baby||pudding)||a.Core==0,"no core");
        }
        Assert(Rules.Count(false,80000,150)==1,"ultimate");
        Assert(Rules.ProjectedCount(false,0,5)==2 && Rules.ProjectedCount(true,0,5)==1,"age five");
        Assert(Rules.ProjectedCount(false,2700,10)==4 && Rules.Count(false,2700,50)==2,"forecast vs snapshot");
        Assert(Math.Abs(Rules.JoyProbability(13,600)-.4)<1e-9,"joy cap");
        Assert(Math.Abs(Math.Pow(1-Rules.JoyProbability(8,1),600)-.8)<1e-9,"time step");
        Console.WriteLine("PASS: "+total+" rule checks");
        BalanceTests.Run();
    }
}
