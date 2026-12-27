using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Common.GameWorlds;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public sealed class LoadWorld(CityVilleDbContext context, ILogger<LoadWorld> logger) : AmfService<LoadWorldRequest>
{
    public override async Task<ASObject> HandlePacket(LoadWorldRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        logger.LogDebug("LoadWorld for user {UserId} targeting {TargetUserId} world {WorldType}", playerId, request.TargetUsedId, request.Type);

        var firstTimeLoaded = await GameWorldFactory.EnsureCreatedAsync(context, playerId, request.TargetUsedId, request.Type, cancellationToken);

        var playerToLoad = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.StorageItems)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.SupplyResources)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.Travelers)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.MapRects)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.IncentivizedExpansions)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.MacroObjects)
            .Include(x => x.Worlds.Where(w => w.Type == request.Type))
            .ThenInclude(w => w.TrainOrder)
            .ThenInclude(o => o!.Workers)
            .Include(x => x.Coupons)
            .Include(x => x.HotelGuests)
            .FirstOrDefaultAsync(x => x.Snuid == request.TargetUsedId, cancellationToken);

        if (playerToLoad is null)
            throw new Exception($"Unable to find player with Player.Uid {request.TargetUsedId}");

        if (playerToLoad.GetWorldByType(request.Type) is null)
            throw new Exception($"World {request.Type} does not exist for this player");

        playerToLoad.SwitchWorld(request.Type);

        if (playerToLoad.Id == playerId)
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // We don't save the switch world when visiting a friend, but we have to switch it because ToDto use GetWorld
            context.ChangeTracker.Clear();

            var visitor = await context.Set<Player>().FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Unable to find player");

            visitor.VisitWorld(request.Type);

            await context.SaveChangesAsync(cancellationToken);
        }
        
        var otherWorlds = await context.Set<World>()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(w => w.Objects)
            .Include(w => w.IncentivizedExpansions)
            .Where(w => w.Player!.Id == playerToLoad.Id && w.Type != request.Type)
            .ToListAsync(cancellationToken);

        var dtoUser = playerToLoad.ToDto(otherWorlds);

        var response = AmfConverter.Convert(dtoUser.UserInfo) as ASObject;
        response!["franchises"] = new List<object>();
        response["firstTimeLoaded"] = firstTimeLoaded;
        response["ugc"] = AmfConverter.Convert(playerToLoad.ToUgcMapDto());
        response["orders"] = AmfConverter.Convert(playerToLoad.ToHotelOrdersDto(request.Type));

        return new CityVilleResponse().Data(response);
    }
}

public class LoadWorldRequest
{
    [AmfParam(0)] public int TargetUsedId { get; set; }
    [AmfParam(1)] public WorldType Type { get; set; }
}
