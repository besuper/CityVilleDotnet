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

internal sealed class SocialInventory(CityVilleDbContext context) : AmfService<SocialInventoryRequest>
{
    public override async Task<ASObject> HandlePacket(SocialInventoryRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects.Where(o => o.HasHeart || o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.ObjectId);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("socialInventory") is null)
        {
            throw new Exception($"No socialInventory mechanic found for {obj.ItemName} in game mode {request.GameMode}");
        }

        if (request.Params.Operation == "transferFromSource")
        {
            player.PlaceHeart(obj);
        }
        else
        {
            obj.RemoveHeart();
        }

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class SocialInventoryRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public SocialInventoryParamsRequest Params { get; set; } = new();
}

public class SocialInventoryParamsRequest
{
    [AmfParam("operation")] public string Operation { get; set; } = string.Empty;
}

public class SocialInventoryRequestValidator : AbstractValidator<SocialInventoryRequest>
{
    public SocialInventoryRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Params.Operation).Must(x => x is "transferFromSource" or "transferToSource");
    }
}
