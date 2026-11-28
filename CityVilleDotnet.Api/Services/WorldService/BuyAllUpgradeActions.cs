using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class BuyAllUpgradeActions(CityVilleDbContext context) : AmfService<BuyAllUpgradeActionsRequest>
{
    public override async Task<ASObject> HandlePacket(BuyAllUpgradeActionsRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.Building.Id);

        var upgrade = GameSettingsManager.Instance.GetItem(obj.ItemName)?.Upgrade ?? throw new Exception($"Can't find upgrade for {obj.ItemName}");
        var requiredUpgradeActions = upgrade.GetRequiredUpgradeActions();

        // UpgradesUtil::calculateCashCostAllUpgradeActions, businessUpgradeCost is 1
        player.RemoveCash(Math.Max(requiredUpgradeActions - (obj.UpgradeActionCount ?? 0), 0));
        obj.SetUpgradeAction(requiredUpgradeActions);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class BuyAllUpgradeActionsRequest
{
    [AmfParam(1)] public BuyAllUpgradeActionsBuildingRequest Building { get; set; } = new();
}

public class BuyAllUpgradeActionsBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
}