using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class BuildFloor(CityVilleDbContext context) : AmfService<BuildFloorRequest>
{
    public override async Task<ASObject> HandlePacket(BuildFloorRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        // TODO: Check if this transaction is only used for headquarters
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.ClassName == request.Building.ClassName))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.Building.Id);

        obj.UpgradeHeadquarterFloor();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class BuildFloorRequest
{
    [AmfParam(1)] public BuildFloorBuildingRequest Building { get; set; } = new();
}

public class BuildFloorBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
    [AmfParam("className")] public BuildingClassType ClassName { get; set; } = new();
}