using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class BuyUpgradeAction(CityVilleDbContext context) : AmfService<BuyUpgradeActionRequest>
{
    public override async Task<ASObject> HandlePacket(BuyUpgradeActionRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();

        var obj = world.GetBuildingByClientId(request.Building.Id);
        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Upgrade is null)
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"The game item doesn't contains upgrade item! {obj.WorldFlatId} {obj.ItemName}");
        }

        var requiredUpgradeActions = gameItem.Upgrade.GetRequiredUpgradeActions();

        var totalCost = Math.Max(requiredUpgradeActions - (obj.UpgradeActionCount ?? 0), 0);

        player.RemoveCash(totalCost);

        obj.SetUpgradeAction(requiredUpgradeActions);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class BuyUpgradeActionRequest
{
    [AmfParam(1)] public BuyUpgradeActionBuildingRequest Building { get; set; } = new();
}

public class BuyUpgradeActionBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
}