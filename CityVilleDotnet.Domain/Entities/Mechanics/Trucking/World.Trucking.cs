using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Domain.Entities;

public partial class World
{
    public void CountTruckDispatch(WorldObject truck)
    {
        var depots = Objects.Where(x => x.ParentMacroObjectId is not null && x.ParentMacroObjectId == truck.ParentMacroObjectId && GameSettingsManager.Instance.GetItem(x.ItemName)?.HasKeyword("Premium_Storage") == true);

        foreach (var depot in depots)
        {
            depot.CountUpgradeAction();
        }
    }
}