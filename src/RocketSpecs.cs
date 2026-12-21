using System;

namespace Pudding.Slimes
{
    // Mass in kg, travel in starmap cells. The game uses 600 distance units per cell.
    internal static class RocketSpecs
    {
        internal const float DustTank=10f, DustPerHex=.2f, OxygenPerHex=5f;
        internal const float OxygenRatio=OxygenPerHex/DustPerHex, FuelPerDistance=DustPerHex/600f;
        internal const float EnginePower=150f, Watts=2400f, Heat=3000f, MaxTemperature=3200f;
        internal const int MaxHeight=40, EngineBurden=3;
        internal const float DiamondTank=1350f, DiamondPerKg=.025f, MiningRate=15f;
        internal const float OrbitalCapacity=12000f, PodMass=200f;
        internal const float SolidOxygenCapacity=250f;
        internal const string CeramicMaterial="PuddingCeramicMaterial";
        // The native material selector splits '&' into alternatives in one ingredient slot.
        internal const string TankInsulation="SuperInsulator&"+CeramicMaterial;
        internal const string Dust="PuddingStarDust", Alloy="PuddingAlloyMaterial";
        internal const string DustMaterial="PuddingDustMaterial", CoreMaterial="PuddingRainbowMaterial";

        internal sealed class Part
        {
            internal readonly string Id, Name, File, Original, Effect;
            internal readonly int Width,Height,Burden;
            internal readonly float AlloyKg,Capacity;
            internal Part(string key,string name,string original,int w,int h,int burden,float kg,float capacity,string effect)
            {
                Id="PuddingRocket"+key; Name=name; File="pudding_rocket_"+key.ToLowerInvariant();
                if(key=="SolidOxidizer" || key=="SolidOxidizerCeramic") File="pudding_rocket_solid_oxidizer";
                Original=original; Width=w; Height=h; Burden=burden; AlloyKg=kg; Capacity=capacity; Effect=effect;
            }
            internal bool Frozen => this==SolidOxygen || this==CeramicOxygen;
            internal string[] Materials => this==SolidOxygen ? new[]{Alloy,TankInsulation} :
                this==CeramicOxygen ? new[]{Alloy,CeramicMaterial} :
                this==Nosecone ? new[]{Alloy,"Insulator"} :
                this==Habitat ? new[]{Alloy,"Glass"} :
                this==Engine ? new[]{Alloy,DustMaterial,CoreMaterial} :
                this==Drill ? new[]{Alloy,"BuildingGasket"} : new[]{Alloy};
            internal float[] Mass => this==SolidOxygen ? new[]{AlloyKg,100f} :
                this==CeramicOxygen ? new[]{AlloyKg,200f} :
                (this==Habitat || this==Nosecone) ? new[]{AlloyKg,200f} :
                this==Engine ? new[]{AlloyKg,10f,20f} :
                this==Drill ? new[]{AlloyKg,4f} : new[]{AlloyKg};
        }
        internal static readonly Part Solid=new Part("Solid",SlimeText.Pick("强化大型货舱","Reinforced Large Cargo Bay"),"CargoBayCluster",5,5,6,1000,54000,
            SlimeText.Pick("容纳 54 吨固体。保留大型货舱的装卸接口和过滤方式。","Holds 54 t of solids. Uses the same ports and filters as a Large Cargo Bay."));
        internal static readonly Part Liquid=new Part("Liquid",SlimeText.Pick("强化大型液缸货舱","Reinforced Large Liquid Cargo Tank"),"LiquidCargoBayCluster",5,5,5,1000,54000,
            SlimeText.Pick("容纳 54 吨液体。使用液体火箭端口装卸。","Holds 54 t of liquid. Load and unload through liquid rocket ports."));
        internal static readonly Part Gas=new Part("Gas",SlimeText.Pick("强化大型气罐货舱","Reinforced Large Gas Cargo Canister"),"GasCargoBayCluster",5,5,4,1000,22000,
            SlimeText.Pick("容纳 22 吨气体。使用气体火箭端口装卸。","Holds 22 t of gas. Load and unload through gas rocket ports."));
        internal static readonly Part Orbital=new Part("Orbital",SlimeText.Pick("强化环轨货舱","Reinforced Orbital Cargo Module"),"OrbitalCargoModule",3,2,4,400,OrbitalCapacity,
            SlimeText.Pick("从轨道空投固体物资。满载 12 吨，可投放 60 个各 200 千克的包裹。","Drops solid supplies from orbit. A full 12 t load makes 60 payloads of 200 kg each."));
        internal static readonly Part Drill=new Part("Drill",SlimeText.Pick("强化钻头前锥","Reinforced Drillcone"),"NoseconeHarvest",5,4,2,400,DiamondTank,
            SlimeText.Pick("每秒开采 15 千克，每千克消耗 25 克钻石。装满 1,350 千克钻石后最多可采集 54 吨资源。请按矿物状态搭配货舱。","Mines 15 kg/s at a cost of 25 g of Diamond per kg mined. A full 1,350 kg of Diamond yields up to 54 t of resources. Bring cargo modules suited to the states of the materials you plan to collect."));
        internal static readonly Part Engine=new Part("Stardust",SlimeText.Pick("星尘引擎","Stardust Engine"),"HydrogenEngineCluster",7,5,EngineBurden,3000,DustTank,
            SlimeText.Pick("推进功率 150，限高 40 格，飞行时发电 2,400 瓦。每格消耗 200 克星尘和 5 千克固态氧。仅接受固态氧化剂舱供氧。装满 10 千克星尘和 250 千克固态氧可飞 50 格。起降无尾气，仍会加热下方三列九格。","Engine Power 150. Maximum rocket height 40 tiles. Generates 2,400 W in flight. Each hex costs 200 g of Stardust and 5 kg of Solid Oxygen from a Solid Oxidizer Tank. With 10 kg of Stardust and 250 kg of Solid Oxygen, the range is 50 hexes. Launches and landings produce no exhaust but heat the 3 × 9 area below the engine."));
        internal static readonly Part Habitat=new Part("Habitat",SlimeText.Pick("皇家太空员舱","Royal Spacefarer Module"),"HabitatModuleMedium",5,4,6,1500,0,
            SlimeText.Pick("内部宽 14 格、高 12 格，共 168 格，含驾驶台占地。通过舱门进出，沿用太空员舱的乘员指派和气体、液体接口。每枚火箭限装一个指挥舱。","A 14 × 12 interior with 168 tiles, including the control station. Enter through the hatch. Crew assignments and gas and liquid ports work like those on the Spacefarer Module. Only one command module per rocket."));
        // Two independent recipes keep the material mass stable for queued orders and saves.
        internal static readonly Part SolidOxygen=new Part("SolidOxidizer",SlimeText.Pick("固态氧化剂舱","Solid Oxidizer Tank"),"OxidizerTankLiquidCluster",5,2,3,500,SolidOxygenCapacity,
            SlimeText.Pick("隔热层需 100 千克隔热质或 100 千克凝釉瓷。可储存 250 千克固态氧，由复制人或运输轨道装填。星尘引擎每格消耗 5 千克固态氧，装满一舱可供飞行 50 格。","Choose 100 kg of Insulite or 100 kg of Gel-Glazed Ceramic for insulation. Holds up to 250 kg of Solid Oxygen. Duplicants or Conveyor Rails can fill it. A Stardust Engine uses 5 kg per hex, giving a full tank a range of 50 hexes."));
        // Save-only prefab. Retain its original bill for old construction and deconstruction.
        internal static readonly Part CeramicOxygen=new Part("SolidOxidizerCeramic",SolidOxygen.Name,SolidOxygen.Id,5,2,3,500,SolidOxygenCapacity,SolidOxygen.Effect);
        internal const float BatteryLoss=(2f/3f)/10f;
        internal static readonly Part Accumulator=new Part("Battery",SlimeText.Pick("强化蓄电池舱","Reinforced Battery Module"),"BatteryModule",3,2,2,400,3f*100000f,
            SlimeText.Pick("为火箭电网储存 300 千焦电量，每周期自然流失 40 焦。可通过左下方的电力接口连接地面电网。","Stores 300 kJ for the rocket's power grid and loses 40 J per cycle. The power port at the lower left can connect to the colony's grid."));
        // 1/32 J is one float step near 300 kJ. A direct 200 ms debit rounds to zero.
        internal static float LeakStep(ref double carry,float rate,float dt)
        {
            carry+=(double)rate*dt;
            float debit=(float)(Math.Floor(carry*32.0)/32.0);
            carry-=debit;
            return debit;
        }
        internal static readonly Part Nosecone=new Part("Nosecone",SlimeText.Pick("皇家基础前锥","Royal Basic Nosecone"),"NoseconeBasic",5,2,2,400,0,
            SlimeText.Pick("安装在火箭最顶端。尺寸和负担与基础前锥相同。","Fits on top of a rocket. Matches the size and burden of the Basic Nosecone."));
        internal static readonly Part[] Parts={Solid,Liquid,Gas,Orbital,Drill,Engine,Habitat,SolidOxygen,Accumulator,Nosecone};
        internal static bool FrozenTank(string id) => id==SolidOxygen.Id || id==CeramicOxygen.Id;
        internal static float OxygenTake(float available,float remaining) => Math.Max(0f,Math.Min(available,remaining));
        internal static string[] Ids => Array.ConvertAll(Parts,p=>p.Id);

        internal static float Mine(float seconds,float availableDiamond,float deposit) =>
            Math.Max(0f,Math.Min(MiningRate*seconds,Math.Min(availableDiamond/DiamondPerKg,deposit)));
        internal static float HeatAt(int column,int depth) =>
            depth>=1 && depth<=9 && column>=-1 && column<=1 ? Heat/(depth+Math.Abs(column)) : 0f;
        // Storage repeatedly subtracts float masses. Snap only within 10 mg of a whole step.
        internal static float Fuel(float kg)
        {
            float atStep=(float)Math.Round(kg/DustPerHex)*DustPerHex;
            return Math.Abs(kg-atStep)<.00001f ? atStep : kg;
        }

        internal static bool Debit(float distance,float dust,float oxygen,out float dustCost,out float oxygenCost)
        {
            dustCost=oxygenCost=0f;
            float needed=distance*FuelPerDistance;
            if(needed<=0f || Fuel(dust)<needed || oxygen<needed*OxygenRatio) return false;
            dustCost=Math.Abs(dust-needed)<.00001f ? dust : needed;
            oxygenCost=needed*OxygenRatio;
            return true;
        }
    }
}
