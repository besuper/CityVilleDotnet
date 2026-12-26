using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

internal sealed class Build(CityVilleDbContext context) : AmfService<BuildRequest>
{
    public override async Task<ASObject> HandlePacket(BuildRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId || o.EnergyModifier > 0))
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.ObjectId);
        
        var targetItem = GameSettingsManager.Instance.GetItem(obj.TargetBuildingName ?? throw new Exception($"{obj.ItemName} is not under construction"))
            ?? throw new Exception($"Can't find game item for {obj.TargetBuildingName}");

        player.SpendOnMechanicGate(obj, targetItem, "build", request.Params.Energy);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class BuildRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(3)] public BuildParamsRequest Params { get; set; } = new();
}

public class BuildParamsRequest
{
    [AmfParam("energy")] public int Energy { get; set; }
}

public class BuildRequestValidator : AbstractValidator<BuildRequest>
{
    public BuildRequestValidator()
    {
        RuleFor(x => x.Params.Energy).GreaterThan(0);
    }
}
