using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class CancelContract(CityVilleDbContext context) : AmfService<CancelContractRequest>
{
    public override async Task<ASObject> HandlePacket(CancelContractRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id))
            .ThenInclude(x => x.Workers)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.Building.Id);

        if (obj.ContractName is null)
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Can't cancel object without contract! {obj.WorldFlatId} {obj.ItemName} {obj.ContractName}");
        }

        obj.Plow();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class CancelContractRequest
{
    [AmfParam(1)] public BuildingCancelContractRequest Building { get; set; } = new();
}

public class BuildingCancelContractRequest
{
    [AmfParam("id")] public int Id { get; set; }
}