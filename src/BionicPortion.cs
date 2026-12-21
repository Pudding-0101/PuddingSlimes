namespace Pudding.Slimes
{
    public sealed partial class BionicCargo
    {
        internal bool HoldsSupply(Pickupable item)=>item!=null && !item.wasAbsorbed && hold!=null &&
            item.storage==hold && hold.items.Contains(item.gameObject);

        internal Pickupable TakeForPlot(Pickupable item)=>Extract(item,1f,true);
        internal Pickupable TakePortion(Pickupable item,float kg)=>Extract(item,kg,false);

        // Pickupable.Take(full stack) first calls Storage.Remove. That unlists
        // the stack but can leave its storage reference pointing at the hold.
        // Drop must see the original list entry to send OnStore(null).
        private Pickupable Extract(Pickupable item,float limit,bool seed)
        {
            if(!HoldsSupply(item) || !(limit>0))return null;
            float available=seed?item.TotalAmount:item.PrimaryElement.Mass;
            if(!(available>0) || (seed && available<1))return null;
            Pickupable part;
            if(available<=limit){
                hold.Drop(item.gameObject);
                part=item;
            }else{
                if(item.OnTake==null)return null;
                part=seed?item.TakeUnit(1):item.Take(limit);
            }
            if(part==null || part.wasAbsorbed)return null;
            if(part.storage!=null || (seed?part.TotalAmount!=1:
                !(part.PrimaryElement.Mass>0 && part.PrimaryElement.Mass<=limit+.0001f))){
                KeepPortion(part);
                return null;
            }
            return part;
        }

        internal void KeepPortion(Pickupable part)
        {
            // Don't duplicate merged stacks or take ownership from a new receiver.
            if(part==null || part.wasAbsorbed || part.PrimaryElement.Mass<=0 ||
                (part.storage!=null && part.storage!=hold) || hold.items.Contains(part.gameObject))return;
            Absorb(part.gameObject);
        }
    }
}
