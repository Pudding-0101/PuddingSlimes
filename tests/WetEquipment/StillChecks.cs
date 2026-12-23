using System;
using static Pudding.Slimes.Chemistry.ChemLayouts;

public class EnergyConsumer:KMonoBehaviour {public float BaseWattageRating;}
public static class Hash {
    public static int SDBMLower(string id){
        int h=0;unchecked{foreach(char c in id.ToLowerInvariant())h=c+(h<<6)+(h<<16)-h;}
        return h;
    }
}
namespace Pudding.Slimes{
    static class SlimeText {internal static string Pick(string zh,string en)=>en;}
}
namespace Pudding.Slimes.Chemistry{
    static class ValeGoods {
        internal static string[] Tiers={"I","II","III"},GradesZh=new string[6],GradesEn=new string[6];
    }
    public sealed partial class WetSeparation {
        // Construct the pre-2.8 start state for in-flight save regression tests.
        bool StartStill()
        {
            if(ports.Stored(Feed)<100 || !EmptyProducts())return false;
            if(!ReadHeat(ports.Tank(Feed),WetIds.FeedHash.CreateTag(),100,out double initial)){
                waitMaterials=true;return false;
            }
            var w=ElementLoader.FindElementByHash(SimHashes.Water);
            var c=ElementLoader.FindElementByHash(WetIds.RichHash);
            if(!LiquidAt(w,OutK) || !LiquidAt(c,OutK)){
                waitMaterials=true;return false;
            }
            double final=(95d*w.specificHeatCapacity+5d*c.specificHeatCapacity)*OutK;
            double supplied=WetChemSettings.HeaterKDTUPerSecond*
                ((double)WetChemSettings.HeatSeconds+WetChemSettings.DistillSeconds);
            // Reject an impossible batch rather than setting products to 95 C
            // without a configured heating budget and a positive coolant load.
            double transfer=initial+supplied-final;
            if(!(transfer>0) || double.IsInfinity(transfer)){waitHeat=true;return false;}
            return Batch.Begin(WetIds.Distill,false,49d/24,()=>{exchangeRemaining=transfer;return true;});
        }
        void LoadExtractBatch(){
            var r=Recipe;
            Check(EmptyProducts() && EssenceHeat(r) &&
                essence.Begin(new RichExtract(r.Tier,r.Agent,r.SolventKg,r.EssenceKg),
                    2,HeatTime,SeparateTime,CoolTime,lot=>true),"prepare historical essence batch");
            Gates();
        }
        static void ExerciseStill(){
            Setup(true).TestPipePacing();
            Setup(true).TestFullLoop(false);
            Setup(true).TestFullLoop(true);
            Setup(true).TestWarmCircuit();
            var first=Setup(true);
            first.TestCooling();
            Setup(true).TestCoolingBoundary();
            Setup(true).TestChanging();
            CheckCondenser();
            Setup(false).AlcoholSettling();
            Setup(true).AlcoholStill();
            Setup(true).ContinuousNutrient();
            Setup(true).ContinuousEssence();
            Setup(true).LongRunStill();
            int rows=0;
            foreach(var order in ExtractOrder.AllOrders()){
                Setup(true).TestExtract(order);
                Setup(true).StreamExtract(order);
                rows++;
            }
            Check(rows==315,"81 current and 234 saved recipes");
            Console.WriteLine("PASS still: 315 current/legacy extract combinations, pipe matching, cooling, pause, restart and drain");
        }
        // The network advances once per second. A just-dispensed packet stays on
        // the outlet through all five controller ticks, even on an empty return.
        void StreamExtract(ExtractOrder order)
        {
            ChooseRecipe(order);
            var flow=Game.Instance.liquidConduitFlow;
            var feed=ports.Tank(Feed);
            var slurry=ports.Tank(Concentrate);
            var agent=ports.Tank(Water);
            feed.AddLiquid(order.RichId,order.Charge,303.15f,1,33);
            for(int i=0;i<70;i++){
                flow.packets.Clear();
                flow.AddElement(ports.Cell(CoolIn),SimHashes.Water,2,290);
                flow.Tick(.2f);Tick();
                if(i==0)Check(ports.Stored(Concentrate)>0 && ports.Stored(Water)>0 && residue.ExactMassStored()>0 &&
                    power.IsActive && essence.State==Phase.Empty,"no batch delay");
                if(i==24){
                    float held=ports.Stored(Feed);
                    power.IsOperational=false;Tick(4);
                    Check(ports.Stored(Feed)==held && !power.IsActive,"stream power stop");
                    power.IsOperational=true;
                    ConfigureFeed();
                }
                if(i<69)Check(slurry.dropped==0 && agent.dropped==0 && residue.dropped==0,"hold partial bottles");
            }
            string key=order.Id+" retained "+ports.Stored(Feed)+" published "+slurry.dropped+"/"+agent.dropped+"/"+residue.dropped;
            Check(Math.Abs(slurry.dropped-order.EssenceKg)<.0001 && Math.Abs(agent.dropped-order.RecoveredKg)<.0001 &&
                Math.Abs(residue.dropped-order.RecoveredKg)<.0001 && ports.Stored(Feed)<.0001 &&
                ports.Stored(Concentrate)<.0001 && ports.Stored(Water)<.0001 && residue.ExactMassStored()<.0001,
                "14s streaming yield "+key);
        }
        void LongRunStill(){
            float heat=WetChemSettings.HeatSeconds,separate=WetChemSettings.DistillSeconds;
            float powerLimit=WetChemSettings.HeaterKDTUPerSecond;
            WetChemSettings.HeatSeconds=20;WetChemSettings.DistillSeconds=40;
            WetChemSettings.HeaterKDTUPerSecond=800;
            ResetFlow();
            var flow=Game.Instance.liquidConduitFlow;
            ports.Select(Water,Route.Pipe);
            var rng=new Random(24);
            double added=0,sent=0;
            for(int i=0;i<10000;i++){
                float feed=.035f+(float)rng.NextDouble()*.12f;
                added+=feed;
                ports.Tank(Feed).AddLiquid(SimHashes.Feed,feed,300);
                flow.packets.Clear();
                flow.AddElement(ports.Cell(CoolIn),SimHashes.Water,2,i%7==2?369.9f:290);
                flow.Tick(.2f);sent+=flow.GetContents(ports.Cell(Water)).mass;
                Tick();
                Check(ports.Stored(Feed)<1,"low-flow still continues "+i);
            }
            double processed=added-ports.Stored(Feed);
            Check(Math.Abs(sent+ports.Stored(Water)-processed*.95)<.01 &&
                Math.Abs(ports.Tank(Concentrate).dropped+ports.Stored(Concentrate)-processed*.05)<.01,
                "long-run pipe and bottle balance");
            WetChemSettings.HeatSeconds=heat;WetChemSettings.DistillSeconds=separate;
            WetChemSettings.HeaterKDTUPerSecond=powerLimit;
        }
        static void CheckCondenser(){
            foreach(bool alcohol in new[]{false,true}){
                double phase=alcohol?351.5:372.5,boil=alcohol?357.15:378.15,freeze=alcohol?159.05:272.5;
                double vapor=alcohol?2.148:4.179,liquid=alcohol?2.46:4.179;
                double limit=Math.Min(368.15,phase);
                foreach(double inlet in new[]{120d,278.15,293.15,315.15,limit-.01,limit+.1})
                foreach(double kg in new[]{.0001,.1,1,10}){
                    double part=1,cold=kg*4.179;
                    bool ok=Condenser(95,vapor,liquid,boil,phase,freeze,cold,inlet,368.15,ref part,out var heat,out var water);
                    if(inlet>=limit){Check(!ok && heat==0,"hot coolant bypass");continue;}
                    Check(ok && part>0 && part<=1 && water>freeze && water<limit,"liquid phase limits");
                    double expected=95*part*((boil-phase)*vapor+(phase-water)*liquid);
                    Check(Math.Abs(heat-expected)<.00002*95*part*liquid,"two phase heat balance");
                    double returned=inlet+heat/cold;
                    Check(returned<limit && (Math.Abs(water-returned)<.0001 ||
                        (water<freeze+.003 && returned<water)),"equilibrium or frost bypass");
                    if(kg<.01)Check(part<1,"little coolant throttles steam");
                }
            }
        }
        void AlcoholSettling(){
            solution.AddLiquid(SimHashes.Diluted,10,300);
            ChooseBase(true);
            Check(EthanolBase && solution.dropped==10 && ports.Material(SettledLiquid)==SimHashes.AlcoholFeed,
                "return incompatible solution when changing base");
            solution.AddLiquid(SimHashes.AlcoholGel,102,300);Tick();
            ChooseBase(false);
            Check(EthanolBase && !BaseEditable,"in-flight settlement is locked");
            Until(Phase.Drain);
            var pe=ports.Tank(SettledLiquid).items[0].GetComponent<PrimaryElement>();
            Check(pe.ElementID==SimHashes.AlcoholFeed && pe.Mass==80 && sediment.ExactMassStored()==22 &&
                Math.Abs(pe.Temperature-300)<.001,"ethanol settlement preserves input temperature");
            Until(Phase.Empty);
            ChooseBase(false);
            Check(!EthanolBase && ports.Material(SettledLiquid)==SimHashes.Feed,"settler changes back when drained");
        }
        void AlcoholStill(){
            var flow=Game.Instance.liquidConduitFlow;
            ChooseBase(true);
            Check(EthanolBase && ports.Material(Feed)==SimHashes.AlcoholFeed &&
                ports.Material(Water)==SimHashes.Ethanol,"ethanol feed and return identity");
            ports.Tank(Feed).AddLiquid(SimHashes.AlcoholFeed,80,293.15f);
            for(int i=0;i<400 && ports.Stored(Feed)>0;i++){
                flow.packets.Clear();flow.AddElement(ports.Cell(CoolIn),SimHashes.Water,2,293.15f);
                flow.Tick(.2f);Tick();
            }
            Check(ports.Stored(Feed)==0 && Math.Abs(ports.Stored(Concentrate)-4)<.001 &&
                Math.Abs(ports.Stored(Water)-76)<.001,"80 kg yields 4 + 76 kg");
            var c=ports.Tank(Concentrate).items[0].GetComponent<PrimaryElement>();
            var e=ports.Tank(Water).items[0].GetComponent<PrimaryElement>();
            Check(c.ElementID==SimHashes.Concentrate && Math.Abs(c.Temperature-357.15)<.001 &&
                e.ElementID==SimHashes.Ethanol && e.Temperature>293.15f && e.Temperature<351.5f,
                "boiling concentrate / cooled ethanol");
            ChooseBase(false);
            Check(!EthanolBase && ports.Material(Water)==SimHashes.Water && ports.Stored(Water)==0 &&
                ports.Stored(Concentrate)==0,"release partial bottles before switching back");
        }
        void ContinuousNutrient(){
            var flow=Game.Instance.liquidConduitFlow;
            int input=ports.Cell(CoolIn),output=ports.Cell(CoolOut);
            var feed=ports.Tank(Feed);
            ports.Select(Concentrate,Route.Pipe);
            ports.Select(Water,Route.Pipe);
            void Pulse(float coolant,float k){
                flow.packets.Clear();
                if(coolant>0)flow.AddElement(input,SimHashes.Water,coolant,k);
                flow.Tick(.2f);Tick();
            }
            feed.AddLiquid(SimHashes.Feed,1,300);
            Pulse(0,300);
            Check(waitCooling && ports.Stored(Feed)==1 && !power.IsActive,"no cooling, no partial charge spent");
            Pulse(2,371);
            Check(waitCooling && coolingStop==CoolingStop.TooHot && ports.Stored(Feed)==1 &&
                ports.Stored(CoolOut)==2,"hot cooling bypass");
            Pulse(.1f,369);
            float first=ports.Stored(Concentrate),second=ports.Stored(Water);
            Check(first>0 && second>0 && coolingRate<1 && workRate<1 && power.IsActive &&
                Math.Abs(19*first-second)<.000001 && Math.Abs(first+second+ports.Stored(Feed)-1)<.000001,"cooling-limited 5/95");
            float productK=ports.Tank(Water).items[0].GetComponent<PrimaryElement>().Temperature;
            Check(Math.Abs(ports.Tank(Concentrate).items[0].GetComponent<PrimaryElement>().Temperature-378.15f)<.001,
                "continuous concentrate at feed boiling point");
            Check(productK>369 && productK<370 && Math.Abs(productK-
                ports.Tank(CoolOut).items[0].GetComponent<PrimaryElement>().Temperature)<.001,
                "continuous condensate at limited cooling temperature");
            float left=ports.Stored(Feed);
            flow.packets.Clear();
            flow.AddElement(output,SimHashes.Water,10,290);
            flow.AddElement(input,SimHashes.Water,2,290);flow.Tick(.2f);Tick();
            Check(coolingStop==CoolingStop.ReturnFull && ports.Stored(Feed)==left && !power.IsActive,
                "no heat or conversion while return blocked");
            Check(flow.GetContents(ports.Cell(Concentrate)).mass==first &&
                flow.GetContents(ports.Cell(Water)).mass==second,"partial products already piped");
            Pulse(0,290);
            Check(ports.Stored(Feed)==0 && power.IsActive && ports.Stored(Water)>0,"cold coolant resumes partial");
            Pulse(2,290);
            Check(!power.IsActive && ports.Stored(CoolOut)==2 &&
                ports.Tank(CoolOut).items[0].GetComponent<PrimaryElement>().Temperature==290,"unheated idle coolant");
            ports.Tank(Water).AddLiquid(SimHashes.Water,95,368.15f);
            feed.AddLiquid(SimHashes.Feed,100,300);
            flow.packets.Clear();flow.AddElement(ports.Cell(Water),SimHashes.Water,10,290);
            flow.AddElement(input,SimHashes.Water,2,290);flow.Tick(.2f);Tick();
            Check(!power.IsActive && ports.Stored(Feed)==100 && ports.Stored(CoolOut)==2,
                "blocked product keeps coolant circulating");
            Pulse(2,290);
            Check(power.IsActive && ports.Stored(Feed)<100 && ports.Stored(Feed)>=97.89f,"product room limits both outputs");
        }
        void ContinuousEssence(){
            var r=new ExtractOrder(2,1,3);
            ChooseRecipe(r);
            var flow=Game.Instance.liquidConduitFlow;
            ports.Select(Feed,Route.Pipe);
            ports.Select(Concentrate,Route.Pipe);
            ports.Select(Water,Route.Pipe);
            flow.AddElement(ports.Cell(Feed),r.RichId,.5f,303.15f);
            flow.AddElement(ports.Cell(CoolIn),SimHashes.Water,2,290);
            flow.Tick(.2f);Tick();
            Check(power.IsActive && ports.Stored(Feed)==0 && residue.ExactMassStored()>0 &&
                residue.dropped==0 && Math.Abs(ports.Stored(Water)-residue.ExactMassStored())<1e-6,
                "fractional essence and waste");
            Check(Math.Abs(ports.Tank(Concentrate).items[0].GetComponent<PrimaryElement>().Temperature-303.15f)<.001,
                "continuous slurry temperature");
            float residual=residue.ExactMassStored();
            var next=new ExtractOrder(2,1,4);
            flow.packets.Clear();
            flow.AddElement(ports.Cell(Feed),next.RichId,1,303.15f);
            flow.Tick(.2f);Tick();
            Check(Recipe.Same(next) && residue.ExactMassStored()==residual && residue.dropped==0,
                "change concentration with same downstream products");
            flow.Tick(.2f);
            ChooseRecipe(default);
            Check(residue.dropped==residual && EmptyProducts() && ports.Stored(Feed)==0,
                "operator recipe change returns unfinished products");
        }

        void TestPipePacing(){
            var flow=Game.Instance.liquidConduitFlow;
            int input=ports.Cell(CoolIn),output=ports.Cell(CoolOut);
            ports.Tank(Feed).AddLiquid(SimHashes.Feed,100,300);
            Check(StartStill(),"prepare historical nutrient batch");Gates();Until(Phase.Heat);
            void Pulse(float take){
                if(take>0 && flow.GetContents(output).mass>0)flow.RemoveElement(output,take);
                flow.AddElement(input,SimHashes.Water,10,369);
                flow.Tick();
                Tick(5);
            }
            Pulse(10);
            Check(ports.Stored(CoolOut)==10 && Batch.Progress>0,"prime in one network second");
            for(int i=0;i<8;i++){
                double at=Batch.Progress;
                Pulse(10);
                Check(flow.GetContents(output).mass==10 && ports.Stored(CoolOut)==10 &&
                    !waitCooling && Batch.Progress>at,"no false blockage after a full return at second "+(i+1));
            }
            double stop=Batch.Progress;
            Pulse(0);Pulse(0);
            Check(Batch.Progress==stop && coolingStop==CoolingStop.ReturnFull && !power.IsActive &&
                ports.Stored(CoolIn)==10 && ports.Stored(CoolOut)==10,"real downstream backup holds heat and coolant");
            Pulse(3);
            Check(Batch.Progress>stop && ports.Stored(CoolIn)==7 && ports.Stored(CoolOut)==10,
                "partial acceptance makes room for exactly 3 kg");
            Pulse(10);
            Check(!waitCooling && ports.Stored(CoolIn)==0 && ports.Stored(CoolOut)==10,
                "resume after downstream flow returns");
        }
        void TestFullLoop(bool extract){
            var flow=Game.Instance.liquidConduitFlow;
            int input=ports.Cell(CoolIn),output=ports.Cell(CoolOut);
            if(extract)ChooseRecipe(new ExtractOrder(3,2,8));
            var feed=ports.Tank(Feed);
            int started=0;
            for(int i=0;i<48;i++){
                if(i>1)flow.RemoveElement(output,10);
                if(i>=3 && RecipeEditable && started<2 && feed.ExactMassStored()==0){
                    feed.AddLiquid(ports.Material(Feed),feed.capacityKg,extract?303.15f:300f);
                    started++;
                }
                Check(flow.AddElement(input,SimHashes.Water,10,290,1,100)==10,"no inlet backlog");
                flow.Tick();
                if(i>0){
                    var packet=flow.GetContents(output);
                    Check(packet.mass==10 && packet.element==SimHashes.Water && packet.diseaseCount==100 &&
                        packet.temperature>=290 && packet.temperature<370,"uninterrupted pipe at second "+i);
                    if(i<=2)Check(packet.temperature==290 && !power.IsActive,"idle return unchanged");
                }
                Tick(5);
                Check(!waitCooling && ports.Stored(CoolOut)==10 && ports.Stored(CoolIn)==0,
                    "full loop across "+(extract?essence.State:Batch.Stage)+" at "+i);
            }
            Check(started==2 && RecipeEditable && feed.ExactMassStored()==0 &&
                Math.Abs(ports.Tank(Concentrate).dropped-(extract?20:10))<.001 &&
                Math.Abs(ports.Tank(Water).dropped-(extract?50:190))<.001,"two full continuous charges");
        }
        void TestWarmCircuit(){
            float oldLimit=WetChemSettings.CoolantLimitK;
            WetChemSettings.CoolantLimitK=368.15f;
            try{
                var flow=Game.Instance.liquidConduitFlow;
                int input=ports.Cell(CoolIn),output=ports.Cell(CoolOut);
                ports.Tank(Feed).AddLiquid(SimHashes.Feed,100,300);
                Check(StartStill(),"prepare historical nutrient batch");Gates();Until(Phase.Heat);
                double initial=exchangeRemaining;
                for(int i=0;i<60;i++){
                    if(i>1)flow.RemoveElement(output,10);
                    flow.AddElement(input,SimHashes.Water,10,368.05f);
                    flow.Tick();
                    if(i>0){
                        var packet=flow.GetContents(output);
                        Check(packet.mass==10 && packet.temperature<368.15f && packet.temperature>368.05f,
                            "warm return below 95 C at second "+i);
                    }
                    Tick(5);
                    Check(!waitCooling && coolingRate>0 && coolingRate<1 && power.IsActive &&
                        ports.Stored(CoolOut)==10,"full flow at limited cooling capacity");
                }
                Check(Math.Abs(initial-exchangeRemaining-600*4*(368.149-368.05))<.10,"warm coolant heat accounting");
                power.IsOperational=false;
                Tick();flow.RemoveElement(output,10);flow.AddElement(input,SimHashes.Water,10,290);flow.Tick();Tick(5);
                Check(flow.GetContents(input).mass==10 && flow.GetContents(output).mass==0 &&
                    !power.IsActive && ports.Stored(CoolOut)==10,"disabled still keeps stored coolant");
                power.IsOperational=true;Tick();flow.Tick();Tick(5);
                Check(flow.GetContents(output).mass==10 && ports.Stored(CoolOut)==10 &&
                    !waitCooling && coolingRate==1,"resumed with cold feed");
                flow.RemoveElement(output,10);flow.AddElement(output,SimHashes.Oil,1,300);
                flow.AddElement(input,SimHashes.Water,10,290);flow.Tick();Tick(5);
                Check(coolingStop==CoolingStop.ReturnFull && ports.Stored(CoolOut)==10 &&
                    ports.Stored(CoolIn)==10 && flow.GetContents(output).element==SimHashes.Oil,
                    "different liquid cannot be mixed into the return");
            }finally{WetChemSettings.CoolantLimitK=oldLimit;}
        }
        void TestCoolingBoundary(){
            var bin=ports.Tank(CoolIn);
            bin.AddLiquid(SimHashes.Water,2,300);
            double tail=.000002;
            Check(Exchange(ref tail,20,.2f,out var heat) && heat>0 && Math.Abs(heat-.00004)<.000002 &&
                coolingRate==1 && ports.Stored(CoolIn)==0 && ports.Stored(CoolOut)==2,
                "tiny final heat slice completes without interrupting circulation");
            var hot=Setup(true);
            hot.ports.Tank(CoolIn).AddLiquid(SimHashes.Water,2,371);
            double step=.2;
            Check(!hot.Exchange(ref step,20,.2f,out var loss) && loss==0 &&
                hot.coolingStop==CoolingStop.TooHot && hot.ports.Stored(CoolOut)==2 &&
                hot.ports.Stored(CoolIn)==0,"hot packet returns unheated");
        }
        void TestCooling(){
            var flow=Game.Instance.liquidConduitFlow;
            int input=ports.Cell(CoolIn),output=ports.Cell(CoolOut);
            Check(Recipe.Tier==0 && RecipeEditable,"nutrient mode");
            ports.Select(Feed,Route.Pipe);
            flow.AddElement(input,SimHashes.Water,2,365);
            flow.Tick(.2f);
            Check(ports.Stored(CoolIn)==2,"coolant prefill");
            for(int i=0;i<50;i++){
                flow.AddElement(ports.Cell(Feed),SimHashes.Feed,2,300);
                flow.Tick(.2f);
            }
            Check(ports.Stored(Feed)==100,"pipe nutrient");
            Check(StartStill(),"prepare historical nutrient batch");Gates();Until(Phase.Heat);
            flow.Tick(.2f);
            Check(ports.Stored(CoolIn)==0 && flow.GetContents(output).mass==2 &&
                flow.GetContents(output).temperature==365,"prefill returns unheated during fill");
            flow.RemoveElement(output,2);
            flow.AddElement(input,SimHashes.Water,2,365);
            flow.Tick(.2f);
            flow.missing=output;Tick();
            Check(coolingStop==CoolingStop.NoReturn && !power.IsActive && Batch.Progress==0,"return not connected");
            flow.missing=input;Tick();
            Check(coolingStop==CoolingStop.NoInlet && Batch.Progress==0,"inlet not connected");
            flow.missing=-1;
            flow.AddElement(output,SimHashes.Water,10,300);Tick();
            Check(coolingStop==CoolingStop.ReturnFull && Batch.Progress==0 && ports.Stored(CoolIn)==2,"return blocked");
            flow.packets.Clear();
            ports.Tank(CoolOut).AddLiquid(SimHashes.Water,1,300);
            double before=exchangeRemaining;
            Tick();
            Check(Batch.Progress>0 && Batch.Progress<.1 && workRate>0 && workRate<1 &&
                power.IsActive && consumer.BaseWattageRating<960 && ports.Stored(CoolOut)==3,"fractional cooling with partial return");
            Check(Math.Abs((before-exchangeRemaining)-2*4*(369.999-365))<.002,"debit real heat");
            Check(Math.Abs(Batch.Progress*2-.2*workRate)<.00001,"time matches cooling");
            double progress=Batch.Progress;
            Tick();Check(Batch.Progress==progress && !power.IsActive && waitCooling,"empty input");
            flow.packets.Clear();flow.AddElement(input,SimHashes.Water,.1f,300);flow.Tick(.2f);
            Tick();Check(Batch.Progress>progress && workRate<1,"small packet still advances");
            power.IsOperational=false;Tick();
            Check(!power.IsActive,"no consumption during outage");
        }
        void TestChanging(){
            var old=new ExtractOrder(2,1,6,true);
            ChooseRecipe(new ExtractOrder(2,1,1));
            var bin=ports.Tank(Feed);
            bin.AddLiquid(old.RichId,1,303.15f);
            ConfigureFeed();
            Check(Recipe.Same(old) && bin.ExactMassStored()==1,"recover saved partial old bottle");
            ChooseRecipe(old);
            Check(bin.dropped==0,"same selection retains partial");
            ChooseRecipe(default);
            Check(bin.dropped==1 && ports.Material(Feed)==WetIds.FeedHash && bin.capacityKg==100 &&
                ports.Tank(Water).capacityKg==95 && ports.Tank(Concentrate).capacityKg==5,"change returns partial and resets capacities");
            ChooseRecipe(old);
            var other=new ExtractOrder(2,2,6);
            var flow=Game.Instance.liquidConduitFlow;
            ports.Select(Feed,Route.Pipe);
            flow.AddElement(ports.Cell(Feed),other.RichId,2,303.15f);
            Tick();flow.Tick(.2f);
            Check(ports.Stored(Feed)==0 && Recipe.Same(old),"wrong solvent stays in pipe");
            flow.packets.Clear();
            bin.AddLiquid(old.RichId,.5f,303.15f);
            flow.AddElement(ports.Cell(Feed),new ExtractOrder(2,1,4).RichId,1,303.15f);
            Tick();flow.Tick(.2f);
            Check(Recipe.Same(old) && ports.Stored(Feed)==.5f,"partial tank cannot retarget");
        }
        void TestExtract(ExtractOrder r){
            var flow=Game.Instance.liquidConduitFlow;
            ChooseRecipe(new ExtractOrder(r.Tier,r.Solvent,0,!r.Legacy));
            ports.Select(Feed,Route.Pipe);
            ports.Select(Concentrate,Route.Pipe);
            ports.Select(Water,Route.Pipe);
            var feed=ports.Tank(Feed);
            flow.AddElement(ports.Cell(Feed),r.RichId,2,303.15f);Tick();
            Check(Recipe.Compatible(r) && feed.capacityKg==r.Charge && residue.capacityKg==(float)r.RecoveredKg,"recognize actual recipe");
            flow.Tick(.2f);Tick();
            Check(ports.Stored(Feed)==2 && RecipeEditable,"partial pipe");
            feed.AddLiquid(r.RichId,r.Charge-2,303.15f,1,21);
            LoadExtractBatch();Check(!RecipeEditable && essence.State==Phase.Fill,"lock filled extract");
            ChooseRecipe(default);
            Check(Recipe.Compatible(r),"no switch during operation");
            bool paused=false;
            for(int i=0;i<110 && essence.State!=Phase.Drain;i++){
                flow.packets.Clear();flow.AddElement(ports.Cell(CoolIn),SimHashes.Water,2,290);
                flow.Tick(.2f);Tick();
                if(!paused && essence.State==Phase.Process){
                    double at=essence.Progress;
                    power.IsOperational=false;Tick(4);
                    Check(essence.Progress==at && !power.IsActive,"power cut");
                    legacyExtract=false;ConfigureFeed();
                    Check(Recipe.Compatible(r) && essence.Progress==at,"saved batch controls legacy");
                    power.IsOperational=true;paused=true;
                }
            }
            Check(essence.State==Phase.Drain && paused && ports.Stored(Feed)==0,"consume once");
            Check(ports.Stored(Concentrate)==(float)r.EssenceKg && ports.Stored(Water)==(float)r.RecoveredKg &&
                residue.ExactMassStored()==(float)r.RecoveredKg,"products");
            Check(Math.Abs(ports.Stored(Concentrate)+ports.Stored(Water)+residue.ExactMassStored()-r.Charge)<.00001,"mass");
            var anim=GetComponent<KBatchedAnimController>();
            Check(anim.CurrentAnim.name=="drain_grid" && anim.cursor<.004,"both output gauges start full");
            flow.packets.Clear();flow.Tick(.2f);Tick();
            float left=ports.Stored(Concentrate),right=ports.Stored(Water);
            Check(residue.dropped==(float)r.RecoveredKg && residue.ExactMassStored()==0,"bottled waste");
            if(left+right>0){
                Check(essence.State==Phase.Drain,"wait for both outputs");
                ports.Select(Concentrate,Route.Bottle);ports.Select(Water,Route.Bottle);Tick();
            }
            Check(ports.Tank(Concentrate).dropped==left && ports.Tank(Water).dropped==right && RecipeEditable,"only residual bottled");
            Tick(4);Check(residue.dropped==(float)r.RecoveredKg && essence.Ticket==1,"no replay");
        }
    }
}
