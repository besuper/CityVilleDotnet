using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    private const string ItemCapFlagPrefix = "itemCap_";

    public void CollectCappedHarvestRewards(GameItem item, MechanicItem mechanic, double coinMultiplier)
    {
        var rewardName = mechanic.CustomKey ?? "permits";
        var flagName = mechanic.CustomKey is null ? "permitCenterCount" : $"{ItemCapFlagPrefix}{mechanic.CustomKey}:{mechanic.Domain}";
        
        var givenCount = Flags.FirstOrDefault(x => x.Name == flagName)?.Value ?? 0;
        var modifiersName = IsBelowHarvestCap(item, mechanic, givenCount) ? mechanic.SpecialRandomModifiers : mechanic.DefaultRandomModifiers;

        var previousAmount = CountInventoryItem(rewardName);

        CollectDoobersRewards(item.Name, coinMultiplier: coinMultiplier, modifiersName: modifiersName);

        var addedAmount = CountInventoryItem(rewardName) - previousAmount;

        if (addedAmount > 0)
        {
            SetFlag(flagName, givenCount + addedAmount);
        }
    }

    public int GetPermitCenterCount()
    {
        return Flags.FirstOrDefault(x => x.Name == "permitCenterCount")?.Value ?? 0;
    }

    public Dictionary<string, int> GetItemCapCounts()
    {
        return Flags
            .Where(x => x.Name.StartsWith(ItemCapFlagPrefix))
            .ToDictionary(x => x.Name[ItemCapFlagPrefix.Length..], x => x.Value);
    }

    private static bool IsBelowHarvestCap(GameItem item, MechanicItem mechanic, int givenCount)
    {
        if (mechanic.ValidateSpecial is null)
        {
            return true;
        }

        var validator = GameSettingsManager.Instance.GetValidator(mechanic.ValidateSpecial) ?? item.GetValidation(mechanic.ValidateSpecial);

        return validator?.IsValid(x => givenCount < (mechanic.Value > 0 ? mechanic.Value : int.Parse(x.Value ?? "0"))) != false;
    }
}