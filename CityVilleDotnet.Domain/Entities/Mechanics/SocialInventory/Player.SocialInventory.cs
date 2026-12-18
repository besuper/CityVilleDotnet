using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    private int GetHeartCapacity()
    {
        return GameSettingsManager.Instance.GetSocialLevels().FirstOrDefault(x => x.Num == SocialLevel)?.HeartCapacity ?? 0;
    }

    public int GetAvailableHearts(List<World> otherWorlds)
    {
        var placedHearts = Worlds.Concat(otherWorlds).SelectMany(w => w.Objects).Count(o => o.HasHeart);

        return Math.Max(0, GetHeartCapacity() - placedHearts);
    }

    public void PlaceHeart(WorldObject obj)
    {
        if (GetAvailableHearts([]) <= 0)
        {
            throw new DomainException(GameErrorType.InvalidState, "No heart left in the social inventory");
        }

        obj.PlaceHeart();

        HandleQuestsProgress("placeHeart");
    }

    public void HelpNeighborHeart(WorldObject neighborObject, string? rewards)
    {
        if (!neighborObject.HasHeart)
        {
            return;
        }

        neighborObject.RemoveHeart();

        var settings = GameSettingsManager.Instance.GetSettings();

        foreach (var reward in (rewards ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            switch (reward)
            {
                case "Coin":
                    AddCoins((int)(settings.FriendHelpDefaultCoinReward * settings.FriendHelpSocialMultiplier));
                    break;
                case "Goods":
                    AddGoods((int)(settings.FriendHelpDefaultGoodsReward * settings.FriendHelpSocialMultiplier));
                    break;
            }
        }
    }
}
