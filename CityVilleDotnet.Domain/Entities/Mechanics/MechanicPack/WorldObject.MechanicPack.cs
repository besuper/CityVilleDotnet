using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public string? MechanicPackName { get; private set; }

    public void SetMechanicPack(string? packName)
    {
        MechanicPackName = packName;
    }

    public GameItem? GetGameItem()
    {
        return GameSettingsManager.Instance.GetItem(ItemName)?.WithMechanicPack(MechanicPackName);
    }
}
