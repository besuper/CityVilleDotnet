namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void CollectCustomResidenceRewards(WorldObject residence)
    {
        foreach (var slot in residence.Slots.OrderBy(x => x.SlotIndex))
        {
            CollectDoobersRewards(slot.ItemName);
        }

        CollectDoobersRewards(residence.GetItemName());
    }
}
