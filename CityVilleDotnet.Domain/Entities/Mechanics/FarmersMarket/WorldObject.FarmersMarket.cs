using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Utils;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    // BaseOpenMechanic::openNow
    public void OpenFarmersMarket(int duration, string? counter)
    {
        var now = ServerUtils.GetCurrentUtcDateTime();

        if (HarvestEndTime > now)
        {
            throw new DomainException(GameErrorType.InvalidState, $"{ItemName} is already open");
        }

        HarvestEndTime = now.AddSeconds(duration);

        if (counter is not null)
        {
            IncrementMechanicCounter(counter);
        }
    }

    // BaseOpenMechanic::resetOpenReadyState
    public void CloseFarmersMarket()
    {
        HarvestEndTime = null;
    }
}
