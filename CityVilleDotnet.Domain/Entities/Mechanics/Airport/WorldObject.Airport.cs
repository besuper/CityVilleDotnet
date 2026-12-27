using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public List<Traveler> Travelers { get; private set; } = [];

    public bool CanAddTraveler()
    {
        return State is WorldObjectState.Planted or WorldObjectState.Grown
               && ContractName is not null
               && Travelers.Count < GameSettingsManager.Instance.GetItem(ContractName)?.NumFriendHelpers;
    }

    public void AddTraveler(Traveler traveler)
    {
        if (!CanAddTraveler())
        {
            throw new DomainException(GameErrorType.InvalidState, $"Can't add a traveler to {ItemName}");
        }

        Travelers.Add(traveler);
    }

    public bool HasFriendTravelers()
    {
        return Travelers.Any(x => x.FriendSnuid is not null);
    }

    public string GetTravelerFeedName()
    {
        return $"{ContractName}_traveler";
    }

    // Airplane::getUnroundedCashCostToMakeReady, with the contract's Item::discountedGrowTime
    private double AirplaneCostToMakeReady(double growTimeDiscount)
    {
        if (State != WorldObjectState.Planted || PlantTime is null) return 0;

        var settings = GameSettingsManager.Instance.GetSettings();
        var contract = GameSettingsManager.Instance.GetItem(GetItemName());
        var growTime = contract?.GrowTime ?? 0;

        if (contract?.HasDiscountedGrowTime() == true)
        {
            growTime -= growTime * growTimeDiscount;
        }
        var timeLeftMs = Math.Round(growTime * settings.InGameDaySeconds * 1000.0 * settings.GrowMultiplier) - (ServerUtils.GetCurrentTime() - PlantTime.Value);

        return Math.Max(timeLeftMs / 3600000.0 / (growTime * 24 * settings.GrowMultiplier * 2) + 0.5, 0.501);
    }

    // Airplane::allowInstantReady
    public bool AllowsInstantReady()
    {
        return ClassName is not (BuildingClassType.Airplane or BuildingClassType.Heliport) ||GameSettingsManager.Instance.GetItem(ItemName)?.HasKeyword("noInstantReady") != true;
    }
}
