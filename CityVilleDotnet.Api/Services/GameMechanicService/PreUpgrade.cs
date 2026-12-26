using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

internal sealed class PreUpgrade(CityVilleDbContext context) : AmfService<PreUpgradeRequest>
{
    public override async Task<ASObject> HandlePacket(PreUpgradeRequest request, Guid playerId, CancellationToken cancellationToken)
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
        var gameItem = obj.GetGameItem() ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        player.SpendOnMechanicGate(obj, gameItem, "pre_upgrade", request.Params.Energy ?? request.Params.Amount ?? 0);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class PreUpgradeRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(3)] public PreUpgradeParamsRequest Params { get; set; } = new();
}

public class PreUpgradeParamsRequest
{
    [AmfParam("energy")] public int? Energy { get; set; }
    [AmfParam("amount")] public int? Amount { get; set; }
}

public class PreUpgradeRequestValidator : AbstractValidator<PreUpgradeRequest>
{
    public PreUpgradeRequestValidator()
    {
        RuleFor(x => x.Params).Must(x => (x.Energy ?? x.Amount) > 0);
    }
}
