using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class BuyGate(CityVilleDbContext context) : AmfService<BuyGateRequest>
{
    public override async Task<ASObject> HandlePacket(BuyGateRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.Building.Id);
        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");
        var gate = gameItem.GetGates().FirstOrDefault(x => x.Name == request.Params[0] && x.Type == "resource") ?? throw new Exception($"Can't find resource gate {request.Params[0]} for {obj.ItemName}");

        player.BuyResourceGate(obj, gate);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class BuyGateRequest
{
    [AmfParam(1)] public BuyGateBuildingRequest Building { get; set; } = new();
    [AmfParam(3)] public string[] Params { get; set; } = [];
}

public class BuyGateBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
}

public class BuyGateRequestValidator : AbstractValidator<BuyGateRequest>
{
    public BuyGateRequestValidator()
    {
        RuleFor(x => x.Params).NotEmpty();
        RuleForEach(x => x.Params).NotEmpty().MaximumLength(64);
    }
}
