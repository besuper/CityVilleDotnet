using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class IncreaseMaxEnergy(CityVilleDbContext context) : AmfService<IncreaseMaxEnergyRequest>
{
    public override async Task<ASObject> HandlePacket(IncreaseMaxEnergyRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.ObjectId);

        var gameItem = obj.GetGameItem() ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("increaseMaxEnergy") is null)
        {
            throw new Exception($"No increaseMaxEnergy mechanic found for {obj.ItemName} in game mode {request.GameMode}");
        }

        player.SetOnePlusEnergy(request.GameMode == "OnBuildComplete");

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class IncreaseMaxEnergyRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
}

public class IncreaseMaxEnergyRequestValidator : AbstractValidator<IncreaseMaxEnergyRequest>
{
    public IncreaseMaxEnergyRequestValidator()
    {
        RuleFor(x => x.GameMode).Must(x => x is "OnBuildComplete" or "sellObject");
    }
}
