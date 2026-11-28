using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class ClearWithered(CityVilleDbContext context) : AmfService<ClearWitheredRequest>
{
    public override async Task<ASObject> HandlePacket(ClearWitheredRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id))
            .ThenInclude(x => x.Workers)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.Building.Id);

        if (!obj.IsWithered())
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Plot is not withered! {obj.WorldFlatId} {obj.ItemName} {obj.ContractName}");
        }

        var gameItem = GameSettingsManager.Instance.GetItem(obj.GetItemName()) ?? throw new Exception($"Can't find game item for {obj.GetItemName()}");

        var refund = (int)((gameItem.Cost ?? 0) * GameSettingsManager.Instance.GetSettings().WitherRefundMultiplier);

        if (refund > 0)
        {
            player.AddCoins(refund);
        }

        obj.Plow();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class ClearWitheredRequest
{
    [AmfParam(1)] public BuildingClearWitheredRequest Building { get; set; } = new();
}

public class BuildingClearWitheredRequest
{
    [AmfParam("id")] public int Id { get; set; }
}