using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.NeighborAction;

internal sealed class SocialInventory(CityVilleDbContext context) : AmfService<SocialInventoryRequest>
{
    public override async Task<ASObject> HandlePacket(SocialInventoryRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var visitor = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var visitedWorld = visitor.VisitedWorldType;

        var owner = await context.Set<Player>()
            .Include(x => x.Worlds.Where(w => w.Type == visitedWorld))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId))
            .FirstOrDefaultAsync(x => x.Snuid == request.Params.Neighbor, cancellationToken) ?? throw new Exception($"Neighbor {request.Params.Neighbor} not found");

        var obj = owner.GetWorldByType(visitedWorld)?.GetBuildingById(request.ObjectId) ?? throw new Exception($"Can't find object {request.ObjectId} in world {visitedWorld}");

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        var mechanic = gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("socialInventory")
                       ?? throw new Exception($"No socialInventory mechanic found for {obj.ItemName} in game mode {request.GameMode}");

        visitor.HelpNeighborHeart(obj, mechanic.RewardTypes);

        if (request.GameMode == "GMVisit")
        {
            visitor.HandleQuestsProgress("helpHeart");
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
    [AmfParam("neighbor")] public int Neighbor { get; set; }
}

public class SocialInventoryRequestValidator : AbstractValidator<SocialInventoryRequest>
{
    public SocialInventoryRequestValidator()
    {
        RuleFor(x => x.GameMode).Must(x => x is "GMVisit" or "postGMVisit");
    }
}
