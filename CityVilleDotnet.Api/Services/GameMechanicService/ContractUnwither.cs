using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class ContractUnwither(CityVilleDbContext context) : AmfService<ContractUnwitherRequest>
{
    public override async Task<ASObject> HandlePacket(ContractUnwitherRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .Include(x => x.VisitorHelpOrders.Where(o => o.SenderId == request.Params.VisitorId))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.ObjectId);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("contractUnwither") is null)
        {
            throw new Exception($"No contractUnwither mechanic found for {obj.ItemName} in game mode {request.GameMode}");
        }

        obj.UnwitherMechanicContract();

        var emptyOrder = player.RedeemVisitorHelpTarget(request.Params.VisitorId, obj.WorldFlatId);

        if (emptyOrder is not null)
        {
            context.Set<VisitorHelpOrder>().Remove(emptyOrder);
        }

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class ContractUnwitherRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public ContractUnwitherParamsRequest Params { get; set; } = new();
}

public class ContractUnwitherParamsRequest
{
    [AmfParam("visitorId")] public string VisitorId { get; set; } = string.Empty;
}

public class ContractUnwitherRequestValidator : AbstractValidator<ContractUnwitherRequest>
{
    public ContractUnwitherRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Params.VisitorId).NotEmpty().MaximumLength(16);
    }
}
