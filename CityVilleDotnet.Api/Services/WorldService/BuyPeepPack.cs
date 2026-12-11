using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class BuyPeepPack(CityVilleDbContext context) : AmfService<BuyPeepPackRequest>
{
    public override async Task<ASObject> HandlePacket(BuyPeepPackRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id || o.EnergyModifier > 0))
            .Include(x => x.PartyPeeps)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.SeenFlags)
            .Include(x => x.InventoryItems)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.Building.Id);
        var party = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");
        
        player.BuyPartyPeepPack(party);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class BuyPeepPackRequest
{
    [AmfParam(1)] public BuyPeepPackBuildingRequest Building { get; set; } = new();
}

public class BuyPeepPackBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
}
