using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public long DoubleXpEndsAt { get; private set; }
    public long FastEnergyEndsAt { get; private set; }

    public bool IsDoubleXpActive()
    {
        return ServerUtils.GetCurrentTimeSeconds() < DoubleXpEndsAt;
    }

    public bool IsFastEnergyActive()
    {
        return ServerUtils.GetCurrentTimeSeconds() < FastEnergyEndsAt;
    }

    public InventoryItem? ActivateTimedItem(GameItem item, bool fromInventory)
    {
        var timedType = EnumExtensions.EnumExtensions.ParseFromDescription<TimedItemType>(item.TimedType ?? string.Empty);

        if (timedType == TimedItemType.DoubleXp ? IsDoubleXpActive() : IsFastEnergyActive())
        {
            throw new DomainException(GameErrorType.InvalidState, $"Timed item {item.Name} is already active");
        }

        var secondsActive = item.SecondsActive ?? throw new DomainException(GameErrorType.InvalidData, $"Timed item {item.Name} has no duration");

        InventoryItem? removedItem = null;

        if (fromInventory)
        {
            removedItem = RemoveItem(item.Name);
        }
        else
        {
            RemoveCash(item.Cash ?? throw new DomainException(GameErrorType.InvalidData, $"Timed item {item.Name} has no price"));
        }

        var endsAt = ServerUtils.GetCurrentTimeSeconds() + secondsActive;

        if (timedType == TimedItemType.DoubleXp)
        {
            DoubleXpEndsAt = endsAt;
        }
        else
        {
            // grant the energy already regenerated at the normal rate
            UpdateEnergy();
            FastEnergyEndsAt = endsAt;
        }

        return removedItem;
    }
}
