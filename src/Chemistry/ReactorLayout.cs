using UnityEngine;

namespace Pudding.Slimes.Chemistry
{
    internal static class ReactorLayout
    {
        internal const int Size=4;
        // The native footprint spans x=-1..2, or -2..1 after FlipH. The game
        // rotates both footprint and port offsets around the same anchor.
        internal readonly struct Pipe
        {
            internal readonly ConduitType Kind;
            internal readonly bool Input;
            internal readonly CellOffset Offset;
            internal readonly int OutletNumber;
            internal Pipe(ConduitType kind,bool input,int x,int y,int outletNumber=0)
            {
                Kind=kind;Input=input;Offset=new CellOffset(x,y);OutletNumber=outletNumber;
            }

            internal int Cell(Building building)=>Grid.OffsetCell(building.NaturalBuildingCell(),
                building.GetRotatedOffset(Offset));
        }

        internal static readonly Pipe[] Pipes={
            new Pipe(ConduitType.Gas,true,-1,3),      // First reactant
            new Pipe(ConduitType.Gas,true,-1,2),      // Second reactant
            new Pipe(ConduitType.Gas,false,2,3),      // Gaseous product
            new Pipe(ConduitType.Liquid,false,2,1,1), // Liquid product
            new Pipe(ConduitType.Liquid,true,-1,0),   // Coolant
            new Pipe(ConduitType.Liquid,false,2,0,2), // Coolant return
            new Pipe(ConduitType.Liquid,true,-1,1)    // Clean process water
        };

        internal static void Configure(BuildingDef def)
        {
            def.PermittedRotations=PermittedRotations.FlipH;
            def.RequiresPowerInput=true;
            def.PowerInputOffset=new CellOffset(1,0);
            def.EnergyConsumptionWhenActive=(float)ReactorCycle.RatedWatts;
            def.SelfHeatKilowattsWhenActive=16f;
            ReactorAutomation.Configure(def);
        }

        internal static void Install(GameObject go)
        {
            ChemLayouts.Preview(go);
            foreach(var pipe in Pipes){
                var info=new ConduitPortInfo(pipe.Kind,pipe.Offset);
                if(pipe.Input)go.AddComponent<ConduitSecondaryInput>().portInfo=info;
                else go.AddComponent<ConduitSecondaryOutput>().portInfo=info;
            }
        }

        // BuildingCellVisualizer passes the unrotated prefab offset to AddPort.
        internal static int LiquidOutletNumber(CellOffset offset)
        {
            foreach(var pipe in Pipes)
                if(pipe.OutletNumber!=0 && pipe.Offset.x==offset.x && pipe.Offset.y==offset.y)
                    return pipe.OutletNumber;
            return 0;
        }
    }
}
