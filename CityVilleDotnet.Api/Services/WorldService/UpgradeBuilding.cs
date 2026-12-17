using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class UpgradeBuilding(CityVilleDbContext context) : AmfService<UpgradeBuildingRequest>
{
    public override async Task<ASObject> HandlePacket(UpgradeBuildingRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.SeenFlags)
            .Include(x => x.InventoryItems)
            .Include(x => x.Coupons)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.PreyGroups)
            .Include(x => x.GlobalTableOverrides)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.Building.Id);

        var gameItem = obj.GetGameItem() ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Upgrade is null)
        {
            throw new Exception("The game item doesn't contains upgrade item");
        }

        // TODO: Check if crew members are purchased
        // TODO: Check requirements (population, ...)

        var requiredLevel = gameItem.Upgrade.GetRequiredLevel();

        if (requiredLevel > 0 && player.Level < requiredLevel)
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Required level is {requiredLevel}");
        }

        var requiredUpgradeActions = gameItem.Upgrade.GetRequiredUpgradeActions();

        if (requiredUpgradeActions > 0 && (obj.UpgradeActionCount ?? 0) < requiredUpgradeActions)
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Not enough upgrade actions! Required {requiredUpgradeActions}");
        }

        var preyGroup = GameSettingsManager.Instance.GetPreyGroupByHubName(obj.ItemName);

        if (preyGroup is not null && player.GetNumPreysCaptured(preyGroup.Id) < gameItem.Upgrade.GetRequiredSpecialPrey())
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage("Not enough captured preys!");
        }

        var newItemName = gameItem.Upgrade.IsRandom ? player.RollUpgradeItemName(obj) : gameItem.Upgrade.Name;

        // By default, upgrade mechanic has a gate linked with a gateName; sometimes not and use pre_upgrade as fallback
        var upgradeGateName = gameItem.GetGameEventMechanic("upgrade")?.GateName ?? (obj.ClassName == BuildingClassType.Municipal ? "pre_upgrade" : null);

        var keysItem = obj.ClassName == BuildingClassType.CustomResidence ? obj.GetLastFloorItem() : gameItem;
        
        var gateKeyCount = upgradeGateName is null ? 0 : keysItem.GetInventoryGateKeys(upgradeGateName).Count;
        var isCouponGate = gameItem.GetGates().Any(x => x.Name == upgradeGateName && x.Type == "coupon");

        // No inventory gate, just remove the cash
        if (gateKeyCount == 0 && !isCouponGate && gameItem.Upgrade.CashCost is not null && preyGroup is null)
        {
            player.RemoveCash(Convert.ToInt32(gameItem.Upgrade.CashCost));
        }

        // If the item has an inventory gate, we remove the items
        if (upgradeGateName is not null)
        {
            foreach (var consumed in player.ConsumeInventoryGate(keysItem, upgradeGateName))
            {
                context.Set<InventoryItem>().Remove(consumed);
            }

            foreach (var used in player.UseCouponGate(gameItem, upgradeGateName))
            {
                context.Set<Coupon>().Remove(used);
            }

            var usedCrewBonus = player.UseCrewBonus(obj, gameItem, upgradeGateName);

            if (usedCrewBonus is not null)
            {
                context.Set<InventoryItem>().Remove(usedCrewBonus);
            }
        }

        obj.UpgradeBuilding(gameItem.GetFirstDeriveItem(gameItem), newItemName);

        if (obj.ClassName == BuildingClassType.Corporation)
        {
            player.OnAddCorporation(GameSettingsManager.Instance.GetItem(newItemName) ?? throw new Exception($"Can't find game item for {newItemName}"));
        }

        player.HandleQuestsProgress("upgradeItemByName", itemName: gameItem.Name);
        player.RemoveObjectTableOverrides(obj.WorldFlatId);
        player.CollectUpgradeLoot(obj, gameItem);
        
        world.CalculatePopulation();

        // The client unlocks the hub level locally without always sending unlockHubGate
        if (preyGroup is not null)
        {
            player.GetOrCreatePreyGroup(preyGroup.Id).UnlockGate(world.GetHubLevel(preyGroup));
        }

        if (gameItem.Upgrade.MysteryCollectionManager is not null)
        {
            foreach (var consumed in player.GrantMysteryCollectibleToken(newItemName))
            {
                context.Set<InventoryItem>().Remove(consumed);
            }
        }

        player.GiveUpgradeRewards(gameItem.Upgrade?.Rewards?.Rewards ?? []);
        player.GivePartyUpgradeRewards(gameItem);

        if (gameItem.MechanicPacks is not null)
        {
            await context.Entry(player).Collection(x => x.Quests).Query().LoadAsync(cancellationToken);
            await context.Entry(player).Collection(x => x.Flags).LoadAsync(cancellationToken);

            player.RefreshMechanicPack(obj);
        }

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class UpgradeBuildingRequest
{
    [AmfParam(1)] public BuildingUpgradeBuildingRequest Building { get; set; } = new();
}

public class BuildingUpgradeBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
}