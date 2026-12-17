using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void RefreshMechanicPack(WorldObject obj)
    {
        var item = GameSettingsManager.Instance.GetItem(obj.ItemName);

        obj.SetMechanicPack(item?.GetMechanicPackName(x => IsMechanicPackFuncValid(x, obj)));
    }

    private bool IsMechanicPackFuncValid(ValidateFunc func, WorldObject obj)
    {
        return func.Name switch
        {
            "isAfterDate" => func.IsAfterDate(ServerUtils.TimeProvider.GetUtcNow()),
            "isLevelAtLeast" => Level >= func.Level,
            "isNotItem" => obj.ItemName != func.ItemName,
            "isQuestFinished" => Quests.Any(x => x.Name == func.ForQuest && x.QuestType is QuestType.Completed or QuestType.Expired),
            "playerHasNotFlag" => !Flags.Any(x => x.Name == func.Flag && x.Value > 0),
            "playerHasCoupon" => Coupons.Any(x => x.Name == func.CouponName && (x.WorldFlatId is null || (func.CheckObjectId && x.WorldFlatId == obj.WorldFlatId))),
            _ => false
        };
    }
}
