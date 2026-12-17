namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    // Support NeighborVisitRewardMechanic
    public bool CollectNeighborVisitRewards(WorldObject building)
    {
        var gameItem = building.GetGameItem();
        var mechanic = gameItem?.GetGameEventMechanic("visitors");

        if (gameItem is null || mechanic is null)
        {
            return false;
        }

        ProcessModifiers(gameItem, mechanic.RandomModifiers?.Modifiers ?? [], []);

        foreach (var reward in mechanic.Rewards)
        {
            switch (reward.Type)
            {
                case "rep":
                    AddSocialXp(reward.Amount);
                    break;
                case "coin":
                    AddCoins(reward.Amount);
                    break;
                case "goods":
                    AddGoods(reward.Amount);
                    break;
                case "premium_goods":
                    AddPremiumGoods(reward.Amount);
                    break;
                case "xp":
                    AddXp(reward.Amount);
                    break;
            }
        }

        return true;
    }
}
