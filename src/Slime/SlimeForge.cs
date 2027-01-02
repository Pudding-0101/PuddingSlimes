using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Pudding.Slimes
{
    public sealed partial class SlimeLife
    {
        // The juvenile diet still yields ordinary iron. A legacy save may have
        // a partly oxygenated batch. Return its oxygen once without producing steel.
        void FinishJuvenileIron(int cell)
        {
            float ore=queued+batch;
            if(ore<=0 && oxygen<=0) return;
            float temp=GetComponent<PrimaryElement>().Temperature;
            if(ore>0) ElementLoader.FindElementByHash(SimHashes.Iron).substance.SpawnResource(
                transform.GetPosition(),.9f*ore,temp,byte.MaxValue,0);
            if(oxygen>0) SimMessages.AddRemoveSubstance(cell,SimHashes.Oxygen,CellEventLogger.Instance.ElementEmitted,
                oxygen,temp,byte.MaxValue,0);
            queued=batch=oxygen=0;
        }
        // Only batch, queued and oxygen persist. The chore and its cursor are
        // reconstructed from the confirmed mass, including on older saves.
        bool forging,forgeRequested;
        float forgeCursor;
        float ForgeProgress => batch>0 ? Math.Min(1,oxygen/(batch*.04f)) : 0;
        bool forgeTaskActive;
        internal void BeginForgeTask(){forgeTaskActive=true;}
        internal void DropOxygenGoal(){oxygenStand=-1;}
        int oxygenStand=-1;
        float scanDelay,roomDelay;
        int retrySeconds=1;
        bool scheduled;
        OxygenQuery oxygenSearch;
        void ResetOxygenScan(){
            scheduled=false;
            retrySeconds=1;
            scanDelay=roomDelay=0;
            confirmingIron=false;
        }
        bool confirmingIron;
        internal int OxygenStand=>oxygenStand;
        static int OxygenAt(int c)
        {
            if(!Grid.IsWorldValidCell(c) || Grid.Solid[c])return -1;
            int width=Grid.WidthInCells,source=-1;
            for(int i=0;i<5;i++){
                int p=i==0?c:i==1?c+width:i==2?c-width:i==3?c-1:c+1;
                if(!Grid.IsWorldValidCell(p) || (i>=3 && p/width!=c/width) ||
                    Grid.WorldIdx[p]!=Grid.WorldIdx[c] || Grid.Solid[p] ||
                    Grid.Element[p].id!=SimHashes.Oxygen || Grid.Temperature[p]<=473.15f || Grid.Mass[p]<=0)continue;
                if(source<0 || Grid.Mass[p]>Grid.Mass[source])source=p;
            }
            return source;
        }
        // Share only positive stand candidates. Room membership never proves that
        // an individual can reach a stand, or that nothing exists outside the room.
        sealed class RoomOxygen
        {
            static readonly ConditionalWeakTable<CavityInfo,RoomOxygen> cache=new ConditionalWeakTable<CavityInfo,RoomOxygen>();
            readonly List<int> stands=new List<int>();
            float last=-1f;
            public RoomOxygen(){}
            internal static int Find(int origin,Navigator nav){
                var room=Game.Instance.roomProber?.GetCavityForCell(origin);
                if(room==null || room.dirty || room.cells==null || room.cells.Count>128)return -1;
                var data=cache.GetOrCreateValue(room);
                float now=GameClock.Instance.GetTime();
                if(now<data.last || now-data.last>=.999f){
                    data.last=now;
                    data.stands.Clear();
                    foreach(int c in room.cells)if(OxygenAt(c)>=0)data.stands.Add(c);
                }
                int best=-1,cost=int.MaxValue;
                foreach(int c in data.stands){
                    if(!Grid.IsWorldValidCell(c) || Grid.WorldIdx[c]!=Grid.WorldIdx[origin])continue;
                    int distance=nav.GetNavigationCost(c);
                    if(distance>=0 && distance<cost && OxygenAt(c)>=0){best=c;cost=distance;}
                }
                return best;
            }
        }
        sealed class OxygenQuery:PathFinderQuery
        {
            int origin;
            internal bool visited;
            internal int stand=-1;
            internal void Reset(int origin){this.origin=origin;visited=false;stand=-1;}
            public override bool IsMatch(int cell,int parent,int cost){
                // Native navigation visits accessible stands in increasing path cost.
                if(!Grid.IsWorldValidCell(cell) || Grid.WorldIdx[cell]!=Grid.WorldIdx[origin] || Grid.Solid[cell])return false;
                visited=true;
                if(OxygenAt(cell)>=0){
                    stand=cell;
                    return true;
                }
                return false;
            }
        }
        internal bool CommittedSteel=>batch>0 && !baby;
        bool ForgeAllowed=>!baby && !paid && !deathStarted && !Splitting && !Held;
        bool ForgeReady=>ForgeAllowed && (batch>0?oxygen<batch*.04f:queued>0) && OxygenAt(Grid.PosToCell(gameObject))>=0;
        // Let the native food search run even when a committed batch has no oxygen.
        // Never require a full stomach to process ore when there is no food to eat.
        bool ForgeMeal=>NeedsMeal && gameObject.GetSMI<SolidConsumerMonitor.Instance>()?.targetEdible!=null;
        bool ForgeYield=>RanchBusy || ForgeMeal;
        internal bool CanForge=>ForgeReady && !ForgeYield;
        internal bool HasOxygenGoal=>oxygenStand>=0 && OxygenAt(oxygenStand)>=0;
        internal bool ForgeTask=>ForgeAllowed && (batch>0 || queued>0) && !ForgeYield &&
            (ForgeReady || HasOxygenGoal || (batch>0 && !NeedsMeal && oxygen<batch*.04f));
        internal void EndForgeTask(){forgeTaskActive=false;StopForging();oxygenStand=-1;ResetOxygenScan();}
        void RequestForge(){
            if(forgeRequested || forgeTaskActive || !ForgeTask)return;
            forgeRequested=true;
            Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
        }
        internal void StartForging()
        {
            if(batch<=0){batch=queued;queued=0;}
            oxygenStand=-1;
            ResetOxygenScan();
            forging=true;
            forgeRequested=false;
            forgeCursor=ForgeProgress;
            anim.SetPositionPercent(Math.Min(.9999f,forgeCursor));
        }
        internal bool AdvanceForging(float dt)
        {
            if(!forging || !ForgeAllowed || ForgeYield || anim.CurrentAnim?.name!="smelt_full" || batch<=0) return false;
            // Smooth 200 ms gas callbacks at the clip's 30 Hz, without showing
            // unearned progress. Keep the last frame until the product is spawned.
            float confirmed=ForgeProgress;
            forgeCursor=Math.Min(confirmed,forgeCursor+dt/10f);
            anim.SetPositionPercent(Math.Min(.9999f,forgeCursor));
            return pending || confirmed>=1 || OxygenAt(Grid.PosToCell(gameObject))>=0;
        }
        internal void StopForging() { forging=forgeRequested=false; }
        void Forge(int cell,float dt)
        {
            if(baby) {FinishJuvenileIron(cell);return;}
            if(pending || (queued<=0 && batch<=0)) return;
            if(!ForgeAllowed || ForgeYield){forgeRequested=confirmingIron=false;return;}
            if(batch<=0 || oxygen<batch*.04f)
            {
                int source=OxygenAt(cell);
                if(source<0){
                    if(forging)return;
                    if(!HasOxygenGoal){
                        oxygenStand=-1;
                        if(!scheduled){
                            scheduled=true;
                            scanDelay=Math.Abs(gameObject.GetInstanceID()%5)*.2f;
                        }else scanDelay-=dt;
                        roomDelay-=dt;
                        if(scanDelay>.001f && roomDelay>.001f){if(batch>0)RequestForge();return;}
                        var nav=GetComponent<Navigator>();
                        if(nav==null || nav.NavGrid==null || !Grid.IsWorldValidCell(cell) || Grid.Solid[cell]){
                            confirmingIron=false;
                            return;
                        }
                        if(roomDelay<=.001f){
                            roomDelay=1f;
                            oxygenStand=RoomOxygen.Find(cell,nav);
                        }
                        if(oxygenStand<0){
                            if(scanDelay>.001f){if(batch>0)RequestForge();return;}
                            var query=oxygenSearch ?? (oxygenSearch=new OxygenQuery());
                            query.Reset(cell);
                            nav.RunQuery(query);
                            oxygenStand=query.stand;
                            scanDelay=retrySeconds;
                            if(!query.visited){confirmingIron=false;return;}
                            // Only a committed batch can back off. Iron always needs
                            // two completed, independent path searches a second apart.
                            if(batch>0 && oxygenStand<0)retrySeconds=Math.Min(8,retrySeconds*2);
                        }
                    }
                    if(batch>0 || oxygenStand>=0){
                        if(oxygenStand>=0)ResetOxygenScan();
                        confirmingIron=false;
                        RequestForge();
                        return;
                    }
                    // Never settle a meal on a transient miss or during a failed walk.
                    if(forgeTaskActive){confirmingIron=false;return;}
                    if(!confirmingIron){confirmingIron=true;return;}
                    ResetOxygenScan();
                    ElementLoader.FindElementByHash(SimHashes.Iron).substance.SpawnResource(
                        transform.GetPosition(),.9f*queued,GetComponent<PrimaryElement>().Temperature,byte.MaxValue,0);
                    queued=0;
                    forgeRequested=false;
                    return;
                }
                confirmingIron=false;
                if(!forging){RequestForge();return;}
                pending=true;
                var h=Game.Instance.massConsumedCallbackManager.Add((result,data)=>{
                    if(this==null) return;
                    pending=false;
                    if(result.mass>0) oxygen+=result.mass;
                },null,"SlimeSteel");
                float take=Math.Min(Grid.Mass[source],Math.Min(batch*.004f*dt,batch*.04f-oxygen));
                SimMessages.ConsumeMass(source,SimHashes.Oxygen,take,1,1,h.index);
                return;
            }
            float temp=GetComponent<PrimaryElement>().Temperature;
            ElementLoader.FindElementByHash(SimHashes.Steel).substance.SpawnResource(
                transform.GetPosition(),.9f*batch-.375f*oxygen,temp,byte.MaxValue,0);
            SimMessages.AddRemoveSubstance(cell,SimHashes.CarbonDioxide,CellEventLogger.Instance.ElementEmitted,1.375f*oxygen,temp,byte.MaxValue,0);
            StopForging();
            batch=oxygen=0;
        }
    }
}
