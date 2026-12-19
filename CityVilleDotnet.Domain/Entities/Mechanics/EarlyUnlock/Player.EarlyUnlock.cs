using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public List<EarlyUnlock> EarlyUnlocks { get; set; } = [];

    public void UnlockEarlyFeature(string name)
    {
        if (EarlyUnlocks.Any(x => x.Name == name))
        {
            throw new DomainException(GameErrorType.InvalidState, $"Feature {name} is already early unlocked");
        }

        var setting = GameSettingsManager.Instance.GetEarlyUnlock(name) ?? throw new DomainException(GameErrorType.InvalidData, $"Unknown early unlock {name}");

        RemoveCash(setting.GetCashCost(GameSettingsManager.Instance.GetExperiments()));

        if (setting.BonusItem is not null)
        {
            AddItem(setting.BonusItem);
        }

        EarlyUnlocks.Add(new EarlyUnlock(name));
    }
}
