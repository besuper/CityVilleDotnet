using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public void UnlockTruck(WorldObject depot)
    {
        if (State != WorldObjectState.Locked)
        {
            return;
        }

        var isUnlocked = GameSettingsManager.Instance.GetItem(depot.ItemName)?.Level switch
        {
            2 => X >= depot.X && Y < depot.Y,
            3 => X < depot.X && Y >= depot.Y,
            4 => X > depot.X && Y >= depot.Y,
            _ => false
        };

        if (isUnlocked)
        {
            State = WorldObjectState.Plowed;
        }
    }
}