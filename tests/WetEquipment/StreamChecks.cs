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
                var go=Make(out var p,out var a);
                a.Spawn();a.ChooseRecipe(o);
                var power=go.GetComponent<Operational>();
                Check(a.Order.Same(o) && p.Material(2)==o.RichId,"current order and port");
                Check(p.Delivery(0).refillMass==50 && p.Delivery(1).refillMass==25 &&
                    !p.Delivery(0).FillToCapacity && !p.Delivery(1).FillToCapacity,
                    "bottle thresholds follow both feeds for every extraction recipe");
                p.Tank(0).AddLiquid(o.FeedId,100,300,1,300);
                a.Sim200ms(.2f);
                Check(!power.IsActive && p.Stored(0)==100,"requires both inputs");
                p.Tank(1).AddLiquid(o.Liquid,50,300,1,150);
                if(o.Quality!=0){
                    a.Sim200ms(.2f);
                    Check(!power.IsActive && p.Stored(1)==50,"no production without catalyst");
                    a.GetComponents<Storage>()[4].AddLiquid(WetIds.HashOf(o.Catalyst),1,300);
                }
                for(int i=0;i<150;i++){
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
                    if(i<149)Check(p.Tank(2).dropped==0 && p.Tank(3).dropped==0 && p.Stored(2)>0,"hold until full");
                }
                Check(p.Stored(0)==0 && p.Stored(1)==0 && p.Stored(2)==0 && p.Stored(3)==0,"30s full charge");
                Check(p.Tank(2).dropped==o.Charge && p.Tank(3).dropped==150-o.Charge,"two complete bottles");
                a.Sim200ms(.2f);
                Check(!power.IsActive && p.Tank(2).dropped==o.Charge,"no repeat");
                Check(a.GetComponents<Storage>()[4].ExactMassStored()==(o.Quality==0?0:.5f),"500 g catalyst per 100 kg solution only when selected");
            }
            {
                var go=Make(out var p,out var a);
                a.Spawn();
                var order=new ExtractOrder(1,0,1);
                a.ChooseRecipe(order);
                var slot=a.GetComponents<Storage>()[4];
                slot.AddLiquid(WetIds.HashOf(order.Catalyst),.125f,300);
                a.Sim200ms(.2f);
                Check(slot.ExactMassStored()==.125f,"idle keeps catalyst");
                p.Tank(0).AddLiquid(order.FeedId,100,300);
                p.Tank(1).AddLiquid(order.Liquid,50,300);
                p.Select(2,Route.Pipe);
                p.Tank(2).AddLiquid(order.RichId,order.Charge,300);
                a.Sim200ms(.2f);
                Check(slot.ExactMassStored()==.125f && p.Stored(0)==100,"blocked outlet keeps catalyst");
                p.Tank(2).items.Clear();
                for(int i=0;i<50;i++)a.Sim200ms(.2f);
                Check(slot.ExactMassStored()==0 && p.Stored(0)==75 && p.Stored(1)==37.5f,"last 125 g catalyze exactly 25 kg");
                Check(!go.GetComponent<Operational>().IsActive,"depleted catalyst stops extraction");
                a.Spawn();
                slot.AddLiquid(WetIds.HashOf(order.Catalyst),.5f,300);
                for(int i=0;i<115;i++)a.Sim200ms(.2f);
                Check(p.Stored(0)==0 && slot.ExactMassStored()==.125f,"refill finishes remaining feed after reload");
                a.ChooseRecipe(new ExtractOrder(1,0,0));
                Check(slot.dropped==.125f,"only unspent crystal returns on switching");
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
                Check(Near(flow.GetContents(p.Cell(2)).mass,.06) && Near(flow.GetContents(p.Cell(3)).mass,.24),
                    "fractional charge pipes immediately");
                flow.packets.Clear();
                p.Tank(0).AddLiquid(order.FeedId,99.2f,300);
                p.Tank(1).AddLiquid(order.Liquid,50,300);
                flow.AddElement(p.Cell(2),SimHashes.Water,10,300);
                for(int i=0;i<151;i++){a.Sim200ms(.2f);flow.Tick(.2f);flow.packets.Remove(p.Cell(3));}
                Check(p.Stored(2)==30 && p.Stored(3)==0,"one outlet full");
                p.Tank(0).AddLiquid(order.FeedId,5,300);p.Tank(1).AddLiquid(order.Liquid,2.5f,300);
                a.Sim200ms(.2f);
                Check(p.Stored(0)==5 && !go.GetComponent<Operational>().IsActive,"backpressure blocks both debits");
                flow.packets.Clear();flow.Tick(.2f);a.Sim200ms(.2f);
                Check(p.Stored(2)>28 && p.Stored(0)<5,"resume when space available");
                float held=p.Stored(2),waste=p.Stored(3);
                p.Select(2,Route.Bottle);
                a.ChooseRecipe(new ExtractOrder(3,1,0));
                Check(p.Tank(2).dropped==held && p.Tank(3).dropped==waste && p.Stored(0)==0 &&
                    p.Stored(1)==0 && p.Stored(2)==0 && p.Stored(3)==0,"change returns real remnants once");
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
                    float dose=.02f+(float)random.NextDouble()*.59f;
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
                Check(Math.Abs(sent+p.Stored(2)-.30*(added-p.Stored(0)))<.01 &&
                    Math.Abs(p.Tank(3).dropped+p.Stored(3)-1.20*(added-p.Stored(0)))<.02,
                    "mixed routes long-run mass");
            }
            Console.WriteLine("PASS 81 continuous recipes, partial inputs, interrupted flow, ports, switching, 5 kg/s combined");
        }
    }
}
