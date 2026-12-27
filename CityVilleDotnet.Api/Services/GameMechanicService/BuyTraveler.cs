using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class BuyTraveler(CityVilleDbContext context) : AmfService<BuyTravelerRequest>
{
    public override async Task<ASObject> HandlePacket(BuyTravelerRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .ThenInclude(x => x.Travelers)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var plane = player.GetWorld().GetBuildingByClientId(request.ObjectId);

        if (plane.GetGameItem()?.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("buyTraveler") is null)
        {
            throw new Exception($"No buyTraveler mechanic found for {plane.ItemName} in game mode {request.GameMode}");
        }

        var contract = GameSettingsManager.Instance.GetItem(plane.GetItemName()) ?? throw new Exception($"Can't find game item for {plane.GetItemName()}");

        player.BuyTraveler(plane, contract);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class BuyTravelerRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
}

public class BuyTravelerRequestValidator : AbstractValidator<BuyTravelerRequest>
{
    public BuyTravelerRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
    }
}
