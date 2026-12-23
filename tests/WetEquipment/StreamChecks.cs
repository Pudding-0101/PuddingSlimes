using System;
using System.Reflection;
using UnityEngine;

public class StatusItem {}
namespace Pudding.Slimes.Chemistry
{
    public class TowerConstruction
    {
        public bool IsBuilt(int floor)=>false;
        public bool IsTop(int floor)=>false;
    }
    static class TrialFacilities
    {
        internal static ManualDeliveryKG Delivery(GameObject go,Storage s,string id){
            var delivery=go.AddComponent<ManualDeliveryKG>();
            delivery.SetStorage(s);
            return delivery;
        }
        internal static void Status(GameObject go,ref StatusItem item,string id,string label,string tip,
            Func<string,object,string> format,object data){}
    }

    public sealed partial class WetSeparation
    {
        static void ExerciseExtraction()
        {
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            void Put(LocalExtraction a,string name,object value)=>typeof(LocalExtraction).GetField(name,fields).SetValue(a,value);
            bool Near(double a,double b)=>Math.Abs(a-b)<.00015;
            GameObject Make(out ChemPorts p,out LocalExtraction machine)
            {
                Game.Instance=new Game();
                var go=new GameObject();
                go.AddComponent<Building>();go.AddComponent<Operational>();go.AddComponent<KBatchedAnimController>();
                p=new ExtractOrder(1,0,0).Recipe.Extractor(go,10);
                machine=go.AddComponent<LocalExtraction>();machine.Install();p.Spawn();
                return go;
            }
            foreach(var o in ExtractOrder.AllOrders()){
                if(o.OldScale)continue;
                var go=Make(out var p,out var a);
                a.Spawn();a.ChooseRecipe(o);
                var power=go.GetComponent<Operational>();
                Check(a.Order.Same(o) && p.Material(2)==o.RichId,"current order and port");
                p.Tank(0).AddLiquid(o.FeedId,100,300,1,300);
                a.Sim200ms(.2f);
                Check(!power.IsActive && p.Stored(0)==100,"requires both inputs");
                p.Tank(1).AddLiquid(o.Liquid,50,300,1,150);
                if(o.Quality!=0){
                    a.Sim200ms(.2f);
                    Check(!power.IsActive && p.Stored(1)==50,"no production without catalyst");
                    a.GetComponents<Storage>()[4].AddLiquid(WetIds.HashOf(o.Catalyst),1,300);
                }
                for(int i=0;i<110;i++){
                    if(i==36){
                        float before=p.Stored(0);
                        power.IsOperational=false;a.Sim200ms(.2f);
                        Check(before==p.Stored(0) && !power.IsActive,"unpowered consumes nothing");
                        power.IsOperational=true;
                        a.Spawn(); // rebind restored inventories without resetting the fractional clock
                        Check(a.Order.Same(o),"unchanged four-grade selection");
                    }
                    a.Sim200ms(.2f);
                    Check(power.IsActive && Near(p.Stored(0),p.Stored(1)*2),"two to one");
                    if(i<109)Check(p.Tank(2).dropped==0 && p.Tank(3).dropped==0 && p.Stored(2)>0,"hold until full");
                }
                Check(p.Stored(0)==0 && p.Stored(1)==0 && p.Stored(2)==0 && p.Stored(3)==0,"22s full charge");
                Check(p.Tank(2).dropped==o.Charge && p.Tank(3).dropped==150-o.Charge,"two complete bottles");
                a.Sim200ms(.2f);
                Check(!power.IsActive && p.Tank(2).dropped==o.Charge,"no repeat");
                Check(a.GetComponents<Storage>()[4].ExactMassStored()==(o.Quality==0?0:1),"catalyst reusable");
            }
            {
                var go=Make(out var p,out var a);
                a.Spawn();
                var order=a.Order;
                var flow=Game.Instance.liquidConduitFlow;
                for(int k=0;k<4;k++)p.Select(k,Route.Pipe);
                flow.AddElement(p.Cell(0),order.FeedId,1,300);
                flow.AddElement(p.Cell(1),order.Liquid,.1f,300);
                flow.Tick(.2f);a.Sim200ms(.2f);
                Check(Near(p.Stored(0),.8) && p.Stored(1)==0,"starved solvent limits both");
                flow.Tick(.2f);
                Check(Near(flow.GetContents(p.Cell(2)).mass,.106) && Near(flow.GetContents(p.Cell(3)).mass,.194),
                    "fractional charge pipes immediately");
                flow.packets.Clear();
                p.Tank(0).AddLiquid(order.FeedId,99.2f,300);
                p.Tank(1).AddLiquid(order.Liquid,50,300);
                flow.AddElement(p.Cell(2),SimHashes.Water,10,300);
                for(int i=0;i<111;i++){a.Sim200ms(.2f);flow.Tick(.2f);flow.packets.Remove(p.Cell(3));}
                Check(p.Stored(2)==53 && p.Stored(3)==0,"one outlet full");
                p.Tank(0).AddLiquid(order.FeedId,5,300);p.Tank(1).AddLiquid(order.Liquid,2.5f,300);
                a.Sim200ms(.2f);
                Check(p.Stored(0)==5 && !go.GetComponent<Operational>().IsActive,"backpressure blocks both debits");
                flow.packets.Clear();flow.Tick(.2f);a.Sim200ms(.2f);
                Check(p.Stored(2)>51 && p.Stored(0)<5,"resume when space available");
                float held=p.Stored(2),waste=p.Stored(3);
                p.Select(2,Route.Bottle);
                a.ChooseRecipe(new ExtractOrder(3,1,0));
                Check(p.Tank(2).dropped==held && p.Tank(3).dropped==waste && p.Stored(0)==0 &&
                    p.Stored(1)==0 && p.Stored(2)==0 && p.Stored(3)==0,"change returns real remnants once");
            }
            foreach(bool small in new[]{false,true}){
                Make(out var p,out var a);
                var old=new ExtractOrder(1,1,11,small,!small);
                Put(a,"agent",1);Put(a,"quality",11);
                var batch=new ExtractorBatch();
                Check(batch.StartGraded(CoreFeed.Fresh(1,1,small),old.Agent,old.Catalyst,1,0,0,0,kg=>true),"prepare saved batch");
                typeof(ExtractorBatch).GetField("rate",fields).SetValue(batch,old.Rate);
                Put(a,"batch",batch);
                p.Tank(0).AddLiquid(old.FeedId,old.FeedKg,300);p.Tank(1).AddLiquid(old.Liquid,(float)old.SolventKg,300);
                a.Spawn();
                Check(a.Order.Same(old) && !a.RecipeEditable,"preserve old active job");
                for(int i=0;i<7;i++)a.Sim200ms(.2f);
                Check(a.RecipeEditable && !a.Order.OldScale && a.Order.Quality==7 && Near(p.Tank(2).dropped,old.Charge)
                    && Near(p.Tank(3).dropped,old.Split.RaffinateMass),"drain at old yield then migrate once");
            }
            {
                Make(out var p,out var a);
                a.Spawn();
                var r=a.Order;
                var flow=Game.Instance.liquidConduitFlow;
                p.Select(2,Route.Pipe);
                var random=new Random(42);
                double added=0,sent=0;
                for(int i=0;i<12000;i++){
                    float dose=.02f+(float)random.NextDouble()*.81f;
                    added+=dose;
                    p.Tank(0).AddLiquid(r.FeedId,dose,300);
                    p.Tank(1).AddLiquid(r.Liquid,dose*.5f,300);
                    if(i%400==0)a.Spawn();
                    a.Sim200ms(.2f);
                    flow.Tick(.2f);
                    sent+=flow.GetContents(p.Cell(2)).mass;
                    flow.packets.Clear();
                    Check(p.Stored(0)<1 && p.Stored(1)<.5f,"thin stream not wedged "+i);
                }
                Check(Math.Abs(sent+p.Stored(2)-.53*(added-p.Stored(0)))<.01 &&
                    Math.Abs(p.Tank(3).dropped+p.Stored(3)-.97*(added-p.Stored(0)))<.02,
                    "mixed routes long-run mass");
            }
            Console.WriteLine("PASS 81 continuous recipes, partial inputs, interrupted flow, ports, switching, migration");
        }
    }
}
