using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void CollectUpgradeLoot(WorldObject obj, GameItem previousItem)
    {
        switch (obj.ClassName)
        {
            case BuildingClassType.MunicipalCenter:
                CollectDoobersRewards(previousItem.Name, modifiersName: "upgradeLoot");
                break;
            case BuildingClassType.PowerStation:
            case BuildingClassType.Skyscraper:
            case BuildingClassType.Amphitheater:
                CollectDoobersRewards(obj.ItemName, modifiersName: "upgradeLoot");
                break;
            case BuildingClassType.RainbowDecoration:
                CollectDoobersRewards(obj.ItemName, modifiersName: IsQuestSunset(previousItem.SunsetQuest ?? "qf_rainbow") ? "sunsetUpgradeLoot" : "upgradeLoot");
                break;
        }
    }

    private static bool IsQuestSunset(string questName)
    {
        var validatorName = QuestSettingsManager.Instance.GetItem(questName)?.Validate;

        if (string.IsNullOrEmpty(validatorName))
        {
            return false;
        }

        var theme = GameSettingsManager.Instance.GetValidator(validatorName)?.AllOf
            .SelectMany(x => x.Functions)
            .FirstOrDefault(x => x.ForTheme is not null)?.ForTheme;

        return theme is not null && GameSettingsManager.Instance.GetSunset(theme)?.IsSunset(ServerUtils.TimeProvider.GetUtcNow()) == true;
    }
}