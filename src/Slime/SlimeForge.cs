using System;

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
        static bool HotOxygen(int c) => Grid.IsWorldValidCell(c) && Grid.Temperature[c]>473.15f &&
            Grid.Element[c].id==SimHashes.Oxygen && Grid.Mass[c]>0;
        bool ForgeAllowed => !baby && !paid && !deathStarted && !Splitting && !Held && batch>0;
        bool ForgeReady => ForgeAllowed && oxygen<batch*.04f && HotOxygen(Grid.PosToCell(gameObject));
        internal bool CanForge => ForgeReady && !RanchBusy;
        internal void StartForging()
        {
            forging=true;
            forgeRequested=false;
            forgeCursor=ForgeProgress;
            anim.SetPositionPercent(Math.Min(.9999f,forgeCursor));
        }
        internal bool AdvanceForging(float dt)
        {
            if(!forging || !ForgeAllowed || anim.CurrentAnim?.name!="smelt_full" || RanchBusy) return false;
            // Smooth 200 ms gas callbacks at the clip's 30 Hz, without showing
            // unearned progress. Keep the last frame until the product is spawned.
            float confirmed=ForgeProgress;
            forgeCursor=Math.Min(confirmed,forgeCursor+dt/10f);
            anim.SetPositionPercent(Math.Min(.9999f,forgeCursor));
            return pending || confirmed>=1 || HotOxygen(Grid.PosToCell(gameObject));
        }
        internal void StopForging() { forging=forgeRequested=false; }
        void Forge(int cell,float dt)
        {
            if(baby) {FinishJuvenileIron(cell);return;}
            if(pending || (queued<=0 && batch<=0)) return;
            // Only the outstanding oxygen callback may finish during grooming.
            // Do not process queued ore at the station or pour there.
            if(RanchBusy) {forgeRequested=false;return;}
            bool hot=HotOxygen(cell);
            if(batch==0)
            {
                if(!hot)
                {
                    ElementLoader.FindElementByHash(SimHashes.Iron).substance.SpawnResource(
                        transform.GetPosition(),.9f*queued,GetComponent<PrimaryElement>().Temperature,byte.MaxValue,0);
                    queued=0;
                    return;
                }
                batch=queued; queued=0;
            }
            if(oxygen<batch*.04f)
            {
                if(!hot) {forgeRequested=false;return;}
                if(!forging)
                {
                    if(!forgeRequested)
                    {
                        forgeRequested=true;
                        Game.BrainScheduler.PrioritizeBrain(GetComponent<CreatureBrain>());
                    }
                    return;
                }
                pending=true;
                var h=Game.Instance.massConsumedCallbackManager.Add((result,data)=>{
                    if(this==null) return;
                    pending=false;
                    if(result.mass>0) oxygen+=result.mass;
                },null,"SlimeSteel");
                SimMessages.ConsumeMass(cell,SimHashes.Oxygen,Math.Min(batch*.004f*dt,batch*.04f-oxygen),1,h.index);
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
