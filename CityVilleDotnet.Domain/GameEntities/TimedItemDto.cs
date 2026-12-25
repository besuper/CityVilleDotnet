using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.EnumExtensions;

namespace CityVilleDotnet.Domain.GameEntities;

public static class TimedItemDtoMapper
{
    public static Dictionary<string, object[]> ToTimedItemDto(this Player model)
    {
        var timedItems = new Dictionary<string, object[]>();

        if (model.IsDoubleXpActive())
        {
            AddTimedItem(timedItems, TimedItemType.DoubleXp, model.DoubleXpEndsAt);
        }

        if (model.IsFastEnergyActive())
        {
            AddTimedItem(timedItems, TimedItemType.FastEnergy, model.FastEnergyEndsAt);
        }

        return timedItems;
    }

    private static void AddTimedItem(Dictionary<string, object[]> timedItems, TimedItemType type, long endsAt)
    {
        var timedType = type.ToDescriptionString();
        var item = GameSettingsManager.Instance.GetItemByTimedType(timedType) ?? throw new Exception($"Can't find timed item {timedType}");

        timedItems[timedType] = [endsAt - (item.SecondsActive ?? 0), endsAt, item.EnergyRegeneration ?? 0, item.Name];
    }
}
