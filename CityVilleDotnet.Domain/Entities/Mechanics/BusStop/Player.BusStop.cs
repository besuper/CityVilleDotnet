using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void PayBusStopHarvest(WorldObject busStop, GameItem busStopItem)
    {
        if ((busStop.Visits ?? 0) < busStop.GetBusStopCustomersReq())
        {
            throw new DomainException(GameErrorType.InvalidState, $"Bus stop {busStop.WorldFlatId} is not full");
        }

        RemoveGoods(busStopItem.CommodityRequired ?? 0);
    }
}
