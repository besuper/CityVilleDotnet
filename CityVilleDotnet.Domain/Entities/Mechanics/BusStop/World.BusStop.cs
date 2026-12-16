using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Domain.Entities;

public partial class World
{
    public bool IsWithinAnyBusStopAoe(WorldObject merchant)
    {
        return Objects
            .Where(x => x.StoredInId is null && x.IsBusStop())
            .Any(busStop => IsWithinBusStopAoe(merchant, busStop));
    }

    private static bool IsWithinBusStopAoe(WorldObject merchant, WorldObject busStop)
    {
        var radius = GameSettingsManager.Instance.GetItem(busStop.ItemName)?.BusStopAoeRadius ?? 0;

        if (radius <= 0)
        {
            return false;
        }

        var (merchantX, merchantY) = GetCenter(merchant);
        var (busStopX, busStopY) = GetCenter(busStop);

        return double.Hypot(merchantX - busStopX, merchantY - busStopY) <= radius;
    }
}