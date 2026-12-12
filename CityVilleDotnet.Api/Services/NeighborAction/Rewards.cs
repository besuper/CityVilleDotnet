using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.NeighborAction;

internal sealed class Rewards(CityVilleDbContext context) : AmfService<RewardsRequest>
{
    public override async Task<ASObject> HandlePacket(RewardsRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var visitor = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.EnergyModifier > 0))
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Flags)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var visitedWorld = visitor.VisitedWorldType;

        var owner = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.HotelGuests.Where(g => g.HotelId == request.ObjectId))
            .Include(x => x.Worlds.Where(w => w.Type == visitedWorld))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId))
            .FirstOrDefaultAsync(x => x.Snuid == request.Action.Neighbor, cancellationToken) ?? throw new Exception($"Hotel owner {request.Action.Neighbor} not found");

        var hotel = owner.GetWorldByType(visitedWorld)?.GetBuildingByClientId(request.ObjectId) ?? throw new Exception($"Can't load world {visitedWorld}");
        
        var gameItem = GameSettingsManager.Instance.GetItem(hotel.ItemName) ?? throw new Exception("Can't find hotel game item");
        var floor = gameItem.GetHotelFloor(request.Action.FloorId) ?? throw new DomainException(GameErrorType.InvalidData);
        
        visitor.CollectDoobersRewards(hotel.ItemName, modifiersName: string.IsNullOrEmpty(floor.RandomModifier) ? null : floor.RandomModifier);
        
        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class RewardsRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(3)] public RewardsActionRequest Action { get; set; } = new();
}

public class RewardsActionRequest
{
    [AmfParam("neighbor")] public int Neighbor { get; set; }
    [AmfParam("floorId")] public int FloorId { get; set; }
}