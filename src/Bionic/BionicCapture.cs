using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;
using static Pudding.Slimes.SlimeText;

namespace Pudding.Slimes
{
    // The chassis owns its locomotion. Native Capturable + Baggable run the
    // rancher's work, while this component handles the body's side of it.
    public sealed partial class BionicCharge
    {
        private Capturable capture;
        private Baggable bag;
        private Movable mover;
        private string restraint;
        [Serialize] private float tiedTime;
        private float freeing;
        // A click rebuilds the menu before the next TransportTick, even while paused.
        // Only actual capture/trussing and the release animation lock the power control.
        private bool CaptureLocksPower => freeing>0 || restraint=="trussed" ||
            (capture!=null && (capture.IsMarkedForCapture || bag.wrangled ||
                gameObject.HasTag(GameTags.Creatures.Bagged) ||
                gameObject.HasTag(GameTags.Creatures.StunnedForCapture)));
        internal bool InTransit => restraint!=null || CaptureLocksPower;

        void InitCapture()
        {
            capture=GetComponent<Capturable>();
            mover=GetComponent<Movable>();
            bag=GetComponent<Baggable>();
            var clear=GetComponent<Clearable>();
            clear.isClearable=false;
            // A migrated save can have the serialized flag but no restored clear
            // handle. Its disabled MarkForClear never acquired a priority reference.
            AccessTools.Field(typeof(Clearable),"isMarkedForClear")?.SetValue(clear,false);
            GetComponent<KPrefabID>().RemoveTag(GameTags.Garbage);
            clear.RefreshClearableStatus(true);
            if(mover.IsMarkedForMove && !bag.wrangled && !gameObject.HasTag(GameTags.Stored))
                mover.OnClickCancel();
        }

        string TransportLabel()=>freeing>0 ? Pick("解除捆绑","Being released") :
            bag.wrangled ? Pick("已捆绑 · 等待迁移","Trussed · Awaiting relocation") :
            Pick("等待捕获","Awaiting wrangling");

        bool TransportTick(float dt)
        {
            if(capture==null || anim==null)return false;
            bool stored=gameObject.HasTag(GameTags.Stored);
            bool tied=bag.wrangled || gameObject.HasTag(GameTags.Creatures.Bagged);
            if(gameObject.HasTag(GameTags.Creatures.Deliverable)!=tied){
                if(tied)gameObject.AddTag(GameTags.Creatures.Deliverable);
                else gameObject.RemoveTag(GameTags.Creatures.Deliverable);
            }
            if(stored)return true;
            if(tied && !mover.IsMarkedForMove && (tiedTime+=dt)>=300f){
                bag.Free();
                gameObject.RemoveTag(GameTags.Creatures.Deliverable);
                tied=false;
            }
            if(!tied)tiedTime=0;
            string next=tied?"trussed":gameObject.HasTag(GameTags.Creatures.StunnedForCapture)?"capture":
                capture.IsMarkedForCapture?"capture_wait":null;
            if(next!=null){
                if(next!=restraint){
                    motion?.StopAction(false);
                    if(face=="queue_loop")anim.FlipX=preQueueFlip;
                    restraint=next;freeing=0;
                    anim.ClearQueue();
                    anim.Play(next,KAnim.PlayMode.Loop);
                }
                return true;
            }
            if(restraint!=null){
                bool release=restraint=="trussed";
                restraint=null;
                anim.ClearQueue();
                face=BionicRules.Face(false,!PoweredOff && HasEnergy?joules:0);
                asleep=face=="sleep_loop";
                if(release){
                    freeing=.48f;
                    anim.Play("escape");
                    anim.Queue(face,KAnim.PlayMode.Loop);
                    return true;
                }else anim.Play(face,KAnim.PlayMode.Loop);
                // Orders can also be cancelled with a tool, without clicking a menu button.
                Game.Instance?.userMenu?.Refresh(gameObject);
            }
            if(freeing<=0)return false;
            freeing=Mathf.Max(0,freeing-dt);
            if(freeing<=0)Game.Instance?.userMenu?.Refresh(gameObject);
            return true;
        }
    }

    internal static partial class SlimeMaterialPages
    {
        private static void AddChassisGuide(List<ContentContainer> rows,SlimeGuide.Material m,int tier)
        {
            rows.Add(SlimeBook.Section(Pick("工作能力","Abilities"),m.Use+Fmt(
                "\n• 可挖硬度上限为 {0}，能跳过一格宽的空隙。\n• 占用 {1} 点负载，有 {2} 个[Biochip]槽。",
                "\n• Digs up to hardness {0} and jumps across one-tile gaps.\n• Load cost {1} · [Biochip] slots {2}.",BionicRules.DigHardness(tier),BionicRules.Load(tier),BionicRules.Slots(tier))));
            rows.Add(SlimeBook.Section(Pick("组装材料","Assembly"),m.Source));
            rows.Add(SlimeBook.Section(Pick("工作分配","Job Assignment"),
                Pick("• 在[BionicStation]的「配置」页分配机体。未分配时不接任务。\n• 在「储存」页勾选要收集的物品。开启「供应」后，它会清扫、补货，也会给窑炉等设备送原料。\n• 关闭「操作」不影响供料。",
                    "• Assign it to a [BionicStation] in Config. Unassigned units take no jobs.\n• Choose items to collect in Storage. Enable Supply to sweep, restock buildings and deliver ingredients to machines such as the Kiln.\n• Supply still works with Operating turned off.")));
            rows.Add(SlimeBook.Section(Pick("活动范围与门禁","Range and Access"),
                BionicRange.Describe(tier)+Pick(
                    "\n• 在门禁的「机器人」分组中按机体档次设置方向。横置门的左箭头允许上行，右箭头允许下行。\n• 机体能打开设为自动的气动门和气闸。",
                    "\n• Set door access by chassis tier under Robots. On horizontal doors, the left arrow allows travel up and the right arrow allows travel down.\n• It opens Pneumatic Doors and airlocks set to Auto.")));
            rows.Add(SlimeBook.Section(Pick("取料","Supply Sources"),
                Pick("• 先找绑定的充电站和地面，再查找可达的存储箱、智能存储箱、存储砖和允许手动取物的运输存放器。",
                    "• It checks its station and the floor first, then reachable Storage Bins, Smart Storage Bins, Storage Tiles and Conveyor Receptacles that allow manual pickup.")+
                (tier==4?Pick("\n• 可从装瓶器取料、操作手压泵并为 TNT 投放器补货。","\n• Uses bottlers and Pitcher Pumps and resupplies the TNT dispenser."):tier>=2?Pick("\n• 需要瓶装液体或气体时，会从已装满的液体或气体装瓶器按需取用。它不会使用手压泵。",
                    "\n• It takes only the amount requested from full Liquid or Gas Bottlers. It cannot use a Pitcher Pump."):"")));
            rows.Add(SlimeBook.Section(Pick("搬运","Hauling"),
                Fmt("• 基础载重 {0} kg。每多 1 点力量，载重增加 10 kg。\n• 同工种、同优先级的订单可合并取用同种物料，按各处缺口配送，余料带回站内。\n• 满载或装不下下一整堆时返站卸货。",
                    "• Base capacity is {0} kg. Each extra point of Strength adds 10 kg.\n• Orders with the same job type, priority and material can share a trip. Each stop gets what it needs. Leftovers return to the station.\n• It unloads when full or when another whole stack won't fit.",BionicRules.CarryLimit(tier,0))));
            if(tier>=2)rows.Add(SlimeBook.Section(Pick("建造","Building"),
                Pick("• 能新建和替换建筑、砖块、背景墙、梯子、管道、运输轨道、电线、自动化线路和运输管道。\n• 打开「建造」后也会拆除已标记的建筑。取消拆除标记即可撤回任务。\n• 需要专门技能的工地由复制人施工。",
                    "• It builds and replaces structures, tiles, backwalls, ladders, pipes, conveyor rails, wires, automation networks and transit tubes.\n• Enable Building to dismantle marked structures. Cancel the deconstruction order to withdraw the task.\n• Jobs requiring specialist skills go to Duplicants.")));
            if(tier>=2)rows.Add(SlimeBook.Section(Pick("烹饪","Cooking"),
                Pick("• 开启「烹饪」后，可操作食物压制器、敲蛋桌、电动烤炉、燃气灶、油炸锅、寿司台、备餐台和香料研磨器。\n• 熏炉自动熏制，机体负责取出成品。酿酒桶可接种、重封、按指令泄压和出酒，发酵时间不变。\n• 若游戏提供伽马射线烤炉或三层蛋糕制作任务，也能接单。可用设备取决于已启用的内容。送料由「供应」单独控制。",
                    "• Enable Cooking to run the Microbe Musher, Egg Cracker, Electric Grill, Gas Range, Deep Fryer, Sushi Bar, Prep Table and Spice Grinder.\n• The Smoker works automatically. The chassis empties it and can inoculate, reseal, vent on request and draw from a Fermentation Keg. Fermentation time stays the same.\n• Gamma Ray Oven and Triple Decker Cake orders are supported when available. Supply controls ingredient delivery separately.")));
            if(tier==4){
                rows.Add(SlimeBook.Section(Pick("研究与化学","Science and Chemistry"),
                    Pick("研究优先级可在「仿生技能」的研究行调节，0 为停用。先选择课题，再备好材料。支持研究站、超级计算机、材料研究终端、轨道研究、[RoyalLab]、望远镜及分析设备。开启操作后可执行基础和高级化学订单、收晶及组装任务。自动设备仍按自身流程运行。",
                        "Set research priority in Bionic Skills. Zero disables it. Select a project and supply the station. Supports research stations, supercomputers, materials and orbital research, the [RoyalLab], scopes and analysis. Enable Operating for chemistry, crystal harvesting and assembly. Automated processes run independently.")));
                rows.Add(SlimeBook.Section(Pick("驾驶火箭","Rocket Piloting"),
                    Pick("需要等级 5、机械 20。空载时在「仿生技能」的驾驶行点选火箭，再点击「登舰」。火箭需要控制台且未分配驾驶员。登舰后按正常流程发射。每格及起降各耗 6 千焦，发射另预留 24 千焦。着陆后选择解除驾驶。","Requires level 5 and Machinery 20. In Bionic Skills, select an unpiloted rocket with a control station and click Board while unloaded. Launch normally after boarding. Budget 6 kJ per hex, launch and landing plus a 24 kJ reserve. End duty after landing.")));
            }
            if(tier>=3){
                rows.Add(SlimeBook.Section(Pick("农业","Farming"),
                    Pick("• 开启「农业」后，它会播种、施肥、收割，也会拔除标记过的植物。\n• 每块可达的农田取一枚对应种子，余种送回充电站。\n• 在温室里，它会给农业站送肥料，制作微肥并照料作物。",
                        "• Enable Farming to plant, fertilize, harvest and uproot plants marked for removal.\n• It takes one matching seed per reachable plot and returns extras to the station.\n• In a Greenhouse it supplies the Farm Station with Fertilizer, makes Micronutrient Fertilizer and tends crops.")));
                rows.Add(SlimeBook.Section(Pick("可操作设备","Supported Machines"),
                    Pick("开启「操作」后，机体会翻搅需要照料的堆肥堆。其他设备请先安排生产。可用设备取决于已启用的内容，管线和辐射粒子仍需正常供应。\n• 精炼加工　碎石机、金属精炼器、玻璃熔炉、分子熔炉、钻石压机、胶合板压机、泥浆分离器、植物粉碎机。\n• 制造供能　工作台、纺织机、太空服锻造台、人力辐射粒子发生器。\n• [SlimeWorkbench]、[SlimeAssembler]和修好的[DerelictAssembler]可由复制人或皇家机体操作。高级机体只能为这三台设备供料。",
                        "Enable Operating to turn compost heaps when needed. Queue orders for other machines. Available machines depend on enabled content. Supply any required utilities and Radbolts.\n• Processing — Rock Crusher, Metal Refinery, Glass Forge, Molecular Forge, Diamond Press, Plywood Press, Sludge Press and Plant Pulverizer.\n• Production and power — Crafting Station, Textile Loom, Exosuit Forge and Manual Radbolt Generator.\n• Duplicants and Royal units can operate the [SlimeWorkbench], [SlimeAssembler] and repaired [DerelictAssembler]. Mk III units can only deliver supplies to these three machines.")));
                rows.Add(SlimeBook.Section(Pick("机械属性要求","Machinery Requirements"),
                    Fmt("成长和芯片提供的机械属性都算在内。\n• {0} 点　操作原版焊接台。\n• {1} 点　操作爆破弹组装机。\n• {2} 点　在发电厂内用电控站制作微芯片，调校发电机。",
                        "Both training and chip bonuses count.\n• {0} points — Operate the Soldering Station.\n• {1} points — Operate the Blastshot Maker.\n• {2} points — Make Microchips at a Power Control Station and tune generators in a Power Plant.",
                        BionicRules.SolderingSkill,BionicRules.BlastshotSkill,BionicRules.PowerSkill)));
            }
            rows.Add(SlimeBook.Section(Pick("任务优先级","Job Priorities"),
                Pick("• 先看紧急程度，再依次比较工种优先级、建筑优先级（1–9）、任务类型和路程。\n• 供料沿用目标建筑的优先级。禁用的工种始终不接单。\n• 在「仿生技能」中调整芯片配送优先级（1～9，默认 5）。左键提高，右键降低。已有配送任务同步更新。",
                    "• It checks urgency first, then personal priority, building priority (1–9), job type and travel cost.\n• Deliveries use the destination’s priority. Disabled jobs stay off even during alerts.\n• In Bionic Skills, left-click Chip delivery priority to raise it or right-click to lower it (1–9, default 5). Existing deliveries update immediately.")));
            rows.Add(SlimeBook.Section(Pick("充电与警报","Charging and Alerts"),
                Pick("• 电量低于 20% 时必须返站。空闲时，电量低于 90% 才会主动返站充电。充满后继续工作。\n• 黄色警报（!!）不会打断充电或排队。\n• 红色警报期间，开机的机体只要还有电，就会离站执行能接且可达的任务，途中可能耗尽电量。",
                    "• Below 20% it must return to charge. When idle it tops up only below 90%. It resumes work at full charge.\n• Yellow Alert (!!) leaves charging and queues uninterrupted.\n• During Red Alert, a powered-on unit with any charge leaves the dock or queue for a reachable, eligible job. It may run out of power on the way.")));
            rows.Add(SlimeBook.Section(Pick("属性点","Attribute Points"),
                SlimeText.Fmt("每升一级获得 {1} 点，每枚已装芯片增加 10 点。在仿生技能面板统一分配，满级满槽共 {0} 点。点击数字输入配点，减号可退点。拆下芯片时，其配点随芯片保留。",
                    "Each level adds {1} point(s) and each installed chip adds 10. Allocate up to {0} points at full level with all slots filled. Type a value or use the minus button to refund points. Removed chips keep their allocations.",BionicRules.Growth(tier,10)+BionicRules.Slots(tier)*10,BionicRules.Growth(tier,1))));
            rows.Add(SlimeBook.Section(Pick("升级","Leveling Up"),
                Pick("• 从 0 级升到 1 级需工作 600 秒。此后每级多需 300 秒。最高 10 级。\n• 接单后赶路、取放货物和负重运输都算工时。\n• 空手返站、待机、充电和休眠不计工时。",
                    "• Level 0 to 1 takes 600 seconds of work. Each next level takes 300 seconds longer. Maximum level 10.\n• Travel to jobs, loading, unloading and hauling count as work.\n• Empty returns, idle time, charging and sleep do not.")));
            rows.Add(SlimeBook.Section(Pick("停机与搬迁","Shutdown and Relocation"),
                Pick("• 选中机体，点击「关机」即可原地停止工作和充电。电量、货物和充电站绑定都会保留。点击「唤醒」才会恢复运行。\n• 清扫无法搬走机体。让有捕获技能的复制人先捕获它，再选中捆绑的机体指定目的地。搬迁时暂停工作，释放后恢复。",
                    "• Select Shut Down to stop work and charging in place. It keeps its charge, cargo and station assignment until you select Wake Up.\n• Sweep cannot move a chassis. Have a Duplicant with the wrangling skill wrangle it, then select the trussed unit and choose a destination. Work resumes on release.")));
        }

        internal static void AddChassis(CodexEntry family)
        {
            foreach(var m in SlimeGuide.Materials){
                int index=Array.IndexOf(BionicParts.Frames,m.Id);
                if(index<0 || family.subEntries.Exists(x=>string.Equals(x.id,m.Id,StringComparison.OrdinalIgnoreCase)))continue;
                var obj=Assets.TryGetPrefab(m.Id);
                if(obj==null)continue;
                var rows=new List<ContentContainer>();
                CodexEntryGenerator.GenerateTitleContainers(m.Name,rows);
                var sprite=Def.GetUISprite(obj);
                if(sprite.first!=null)CodexEntryGenerator.GenerateImageContainers(new[]{sprite},rows,ContentContainer.ContentLayout.Horizontal);
                rows.Add(new ContentContainer(new List<ICodexWidget>{new CodexText(m.Intro)},ContentContainer.ContentLayout.Vertical));
                AddChassisGuide(rows,m,index+1);
                CodexEntryGenerator_Elements.GenerateMadeAndUsedContainers(obj.PrefabID(),rows);
                family.subEntries.Add(new SubEntry(m.Id,SlimeFamily.Id.ToString(),rows,m.Name){
                    icon=sprite.first,iconColor=sprite.second,layoutPriority=10+index});
            }
        }
    }
}
