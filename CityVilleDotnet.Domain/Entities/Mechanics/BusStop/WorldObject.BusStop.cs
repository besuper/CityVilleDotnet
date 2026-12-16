using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public bool IsBusStop()
    {
        return ClassName == BuildingClassType.BusStop;
    }

    public int GetBusStopCustomersReq()
    {
        return GameSettingsManager.Instance.GetItem(ItemName)?.CustomerCapacity ?? 0;
    }

    public void AddBusStopCustomer()
    {
        if (!IsBusStop())
        {
            throw new Exception($"{ItemName} is not a bus stop");
        }

        Visits = Math.Min((Visits ?? 0) + 1, GetBusStopCustomersReq());
    }
}
