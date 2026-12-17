using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class ContractBoost(CityVilleDbContext context) : AmfService<ContractBoostRequest>
{
    public override async Task<ASObject> HandlePacket(ContractBoostRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .Include(x => x.VisitorHelpOrders.Where(o => o.SenderId == request.Params.VisitorId))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.ObjectId);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("contractBoost") is null)
        {
            throw new Exception($"No contractBoost mechanic found for {obj.ItemName} in game mode {request.GameMode}");
        }

        obj.BoostMechanicContract();

        var emptyOrder = player.RedeemVisitorHelpTarget(request.Params.VisitorId, obj.WorldFlatId);

        if (emptyOrder is not null)
        {
            context.Set<VisitorHelpOrder>().Remove(emptyOrder);
        }

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class ContractBoostRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public ContractBoostParamsRequest Params { get; set; } = new();
}

public class ContractBoostParamsRequest
{
    [AmfParam("visitorId")] public string VisitorId { get; set; } = string.Empty;
}

public class ContractBoostRequestValidator : AbstractValidator<ContractBoostRequest>
{
    public ContractBoostRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Params.VisitorId).NotEmpty().MaximumLength(16);
    }
}
